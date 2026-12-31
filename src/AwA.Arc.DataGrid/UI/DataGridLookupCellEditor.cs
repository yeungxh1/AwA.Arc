using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Internal inline cell editor host that mounts the standalone <see cref="Lookup"/> component from
/// <c>AwA.Arc.Primitives</c>, opens its Dropdown or Modal surface immediately, caches remote items
/// for display resolution, commits atomic selections, and detects cancel/Escape/outside-click closes.
/// </summary>
internal sealed partial class DataGridLookupCellEditor : Component
{
    private readonly Ref<Element> _wrapperRef = new();
    private UIRoot? _attachedRoot;
    private Lookup? _lookup;
    private bool _openedOnce;
    private bool _wasOpen;
    private bool _commitSucceeded;
    private bool _validationFailed;
    private bool _initialTextApplied;
    private string _lastReportedSingleKey = string.Empty;
    private bool _hasReportedSingleKey;

    public required DataGridRow Row { get; set; }

    public required DataGridColumn Column { get; set; }

    public required DataGridLookupEditorOptions Options { get; set; }

    public object? CurrentValue { get; set; }

    public string? InitialTypedText { get; set; }

    public bool HasValidationError { get; set; }

    public IReadOnlyList<string>? RecentKeys { get; set; }

    public Action<IReadOnlyList<string>>? RecentKeysChanged { get; set; }

    public IReadOnlyList<string>? FavoriteKeys { get; set; }

    public Action<IReadOnlyList<string>>? FavoriteKeysChanged { get; set; }

    public required Func<LookupItem?, string, bool, DataGridValidationResult> OnCommitSingle { get; set; }

    public required Func<IReadOnlyList<LookupItem>, IReadOnlyList<string>, bool, DataGridValidationResult> OnCommitMultiple { get; set; }

    public required Action OnCancel { get; set; }

    protected override void OnMount()
    {
        _attachedRoot = Root;
        if (_attachedRoot is not null)
        {
            _attachedRoot.LayoutCompleted += HandleLayoutCompleted;
        }
    }

    protected override void OnUnmount()
    {
        if (_attachedRoot is not null)
        {
            _attachedRoot.LayoutCompleted -= HandleLayoutCompleted;
            _attachedRoot = null;
        }
        _lookup = null;
    }

    protected override Node Build()
    {
        DataGridLookupEditorOptions opts = Options;
        bool isMultiple = opts.SelectionMode == LookupSelectionMode.Multiple;
        string currentSingleKey = isMultiple ? string.Empty : DataGridLookupEditorOptions.ValueToKey(CurrentValue);
        if (!_hasReportedSingleKey)
        {
            _lastReportedSingleKey = currentSingleKey;
            _hasReportedSingleKey = true;
        }

        IReadOnlyList<string> currentMultiKeys = isMultiple
            ? opts.DecodeMultiValues(CurrentValue)
            : Array.Empty<string>();

        LookupAsyncLoader? wrappedLoader = opts.LoadAsync is { } userLoader
            ? async (query, ct) =>
            {
                LookupPageResult result = await userLoader(query, ct).ConfigureAwait(true);
                opts.RememberItems(result.Items);
                return result;
            }
            : null;

        IReadOnlyList<LookupItem> itemsForLookup = ResolveItemsForLookup(opts, isMultiple, currentSingleKey, currentMultiKeys);

        var lookup = new Lookup
        {
            Items = itemsForLookup,
            Columns = opts.Columns,
            LoadAsync = wrappedLoader,
            MnemonicMatcher = opts.MnemonicMatcher,
            Mode = opts.Mode,
            AllowExpandToModal = opts.AllowExpandToModal,
            SelectionMode = opts.SelectionMode,
            RecentKeys = RecentKeys,
            RecentKeysChanged = RecentKeysChanged,
            MaxRecentItems = opts.MaxRecentItems,
            ShowRecent = opts.ShowRecent,
            FavoriteKeys = FavoriteKeys,
            FavoriteKeysChanged = FavoriteKeysChanged,
            ShowFavorites = opts.ShowFavorites,
            DebounceMs = opts.DebounceMs,
            PageSize = opts.PageSize,
            MaxVisibleChips = opts.MaxVisibleChips,
            IsClearable = opts.IsClearable,
            QuickCreateLabel = opts.QuickCreateLabel,
            OnQuickCreate = opts.OnQuickCreate,
            QuickCreateSlot = opts.QuickCreateSlot,
            Placeholder = opts.Placeholder,
            SearchPlaceholder = opts.SearchPlaceholder,
            EmptyText = opts.EmptyText,
            ModalTitle = opts.ModalTitle,
            Size = ControlSize.Small,
            Class = ArcDataGridParts.Cn(
                "h-7 min-h-0 px-2 text-xs",
                HasValidationError ? "border-danger arc-dg-shake" : "border-accent"),
            OnReady = HandleLookupReady,
        };

        if (isMultiple)
        {
            lookup.Values = currentMultiKeys;
            lookup.ValuesChanged = HandleMultiValuesChanged;
        }
        else
        {
            lookup.Value = currentSingleKey;
            lookup.ValueChanged = HandleSingleValueChanged;
            lookup.ItemSelected = HandleSingleItemSelected;
        }

        var wrapper = new Div
        {
            Ref = _wrapperRef,
            Class = "relative flex w-full min-w-0 items-center",
            OnPointerDown = e => e.StopPropagation(),
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && _lookup is not { IsOpen: true })
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    OnCancel();
                }
            },
            Children = [lookup],
        };
        wrapper.Attributes["data-slot"] = "arc-datagrid-lookup-editor";
        return wrapper;
    }

    private IReadOnlyList<LookupItem> ResolveItemsForLookup(
        DataGridLookupEditorOptions opts,
        bool isMultiple,
        string currentSingleKey,
        IReadOnlyList<string> currentMultiKeys)
    {
        if (opts.LoadAsync is null)
        {
            return opts.Items ?? Array.Empty<LookupItem>();
        }

        if (opts.Items is { Count: > 0 } local)
        {
            return local;
        }

        // Seed Lookup's known-item cache with any already-resolved items (current selection, recent, favorites)
        // so the trigger and Recent/Favorites tabs show rich labels even before the first remote page returns.
        List<LookupItem>? seeded = null;
        HashSet<string>? seen = null;

        void TryAddKey(string? key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (opts.ResolveItem(key) is { } found)
            {
                seen ??= new HashSet<string>(StringComparer.Ordinal);
                if (seen.Add(found.Key))
                {
                    seeded ??= new List<LookupItem>();
                    seeded.Add(found);
                }
            }
        }

        if (isMultiple)
        {
            for (int i = 0; i < currentMultiKeys.Count; i++) TryAddKey(currentMultiKeys[i]);
        }
        else
        {
            TryAddKey(currentSingleKey);
        }

        if (RecentKeys is { Count: > 0 } recent)
        {
            for (int i = 0; i < recent.Count; i++) TryAddKey(recent[i]);
        }
        if (FavoriteKeys is { Count: > 0 } favs)
        {
            for (int i = 0; i < favs.Count; i++) TryAddKey(favs[i]);
        }

        return seeded is { Count: > 0 } ? seeded : Array.Empty<LookupItem>();
    }

    private void HandleLookupReady(Lookup lookup)
    {
        _lookup = lookup;
        if (_openedOnce)
        {
            return;
        }

        _openedOnce = true;
        _wasOpen = true;
        lookup.Open(Options.Mode);
    }

    private void HandleSingleValueChanged(string nextKey)
    {
        _lastReportedSingleKey = nextKey ?? string.Empty;
        _hasReportedSingleKey = true;
    }

    private void HandleSingleItemSelected(LookupItem? item)
    {
        string key;
        bool isCleared;
        if (item is not null)
        {
            Options.RememberItem(item);
            key = item.Key;
            isCleared = false;
        }
        else if (_lastReportedSingleKey.Length == 0)
        {
            key = string.Empty;
            isCleared = true;
        }
        else
        {
            key = _lastReportedSingleKey;
            item = Options.ResolveItem(key);
            isCleared = false;
        }

        DataGridValidationResult result = OnCommitSingle(item, key, isCleared);
        if (result.IsValid)
        {
            _commitSucceeded = true;
            _validationFailed = false;
            _lookup?.Close();
        }
        else
        {
            _commitSucceeded = false;
            _validationFailed = true;
            _lastReportedSingleKey = DataGridLookupEditorOptions.ValueToKey(CurrentValue);
        }
    }

    private void HandleMultiValuesChanged(IReadOnlyList<string> keys)
    {
        IReadOnlyList<string> effectiveKeys = keys ?? Array.Empty<string>();
        var items = new List<LookupItem>(effectiveKeys.Count);
        for (int i = 0; i < effectiveKeys.Count; i++)
        {
            if (Options.ResolveItem(effectiveKeys[i]) is { } found)
            {
                items.Add(found);
            }
        }

        bool closeAfterCommit = _lookup?.ActiveSurface == LookupMode.Modal;
        DataGridValidationResult result = OnCommitMultiple(items, effectiveKeys, closeAfterCommit);
        if (result.IsValid)
        {
            _validationFailed = false;
            if (closeAfterCommit)
            {
                _commitSucceeded = true;
            }
        }
        else
        {
            _validationFailed = true;
            _commitSucceeded = false;
        }
    }

    private void HandleLayoutCompleted(UIRoot root)
    {
        if (!IsMounted || _lookup is null)
        {
            return;
        }

        if (_lookup.IsOpen)
        {
            if (!_wasOpen)
            {
                _validationFailed = false;
            }
            _wasOpen = true;
            if (!_initialTextApplied && !string.IsNullOrEmpty(InitialTypedText))
            {
                if (root.FocusManager.FocusedElement is Element el &&
                    string.Equals(el.GetAttribute("data-slot"), "arc-lookup-search", StringComparison.Ordinal))
                {
                    _initialTextApplied = true;
                    root.Input.DispatchTextInput(InitialTypedText);
                }
            }
            return;
        }

        if (!_wasOpen)
        {
            return;
        }

        _wasOpen = false;
        if (_commitSucceeded)
        {
            return;
        }

        if (_validationFailed)
        {
            FocusTriggerElement();
            return;
        }

        OnCancel();
    }

    private void FocusTriggerElement()
    {
        if (_wrapperRef.Current is not { IsAttached: true } wrapper)
        {
            return;
        }
        Element? trigger = FindDescendantBySlot(wrapper, "arc-lookup-trigger");
        (trigger ?? wrapper).Focus();
    }

    private static Element? FindDescendantBySlot(Element root, string slot)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            if (root.Children[i] is not Element child) continue;
            if (string.Equals(child.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                return child;
            }
            if (FindDescendantBySlot(child, slot) is { } nested)
            {
                return nested;
            }
        }
        return null;
    }
}
