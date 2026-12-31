using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Reusable multi-column lookup control supporting both dropdown and modal table pickers,
/// search across code/name/mnemonic (with custom pinyin/initial matcher callback),
/// debounced cancellable async loading, local and remote pagination, single/multi-select,
/// recent items, favorites toggle, optional quick-create action/slot, and full keyboard/ARIA support.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Debounce timer and CancellationTokenSource are disposed in OnUnmount.")]
public sealed partial class Lookup : Component
{
    private static readonly AttributeDictionary s_loadingAttributes = new() { ["data-slot"] = "arc-lookup-loading" };

    private static readonly LookupColumn[] s_defaultColumns =
    [
        new("code", "Code", Width: "110px"),
        new("name", "Name"),
        new("mnemonic", "Mnemonic", Width: "96px"),
    ];

    private const string DropdownContentClass =
        "z-50 min-w-[max(26rem,var(--aw-popper-anchor-width,0px))] max-w-[min(46rem,var(--aw-popper-available-width,100vw))] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private string _gridId => field ??= ArcParts.NextId("arc-lookup-grid");
    private InputValue<string?> _valueProp;
    private InputValue<IReadOnlyList<string>?> _valuesProp;
    private ControllableState<string> _singleValue => field ??= new(StringComparer.Ordinal);
    private ControllableState<IReadOnlyList<string>> _multiValues => field ??= new(StringListComparer.Instance);
    private ControllableState<IReadOnlyList<string>> _recentKeys => field ??= new(StringListComparer.Instance);
    private ControllableState<IReadOnlyList<string>> _favoriteKeys => field ??= new(StringListComparer.Instance);

    private State<bool> _open => field ??= new(false);
    private State<LookupMode> _activeSurface => field ??= new(LookupMode.Dropdown);
    private State<string> _query => field ??= new("");
    private State<int> _pageIndex => field ??= new(0);
    private State<int> _activeRowIndex => field ??= new(0);
    private State<LookupFilterTab> _filterTab => field ??= new(LookupFilterTab.All);
    private State<string> _modalDraftSingle => field ??= new("");
    private State<List<string>> _modalDraftMulti => field ??= new(() => new List<string>());

    private State<IReadOnlyList<LookupItem>> _remoteItems => field ??= new(() => Array.Empty<LookupItem>());
    private State<int> _remoteTotal => field ??= new(0);
    private State<bool> _loading => field ??= new(false);
    private State<string?> _loadError => field ??= new((string?)null);
    private State<string> _announcement => field ??= new("");
    private State<long> _refreshRevision => field ??= new(0);

    private Ref<Element> _searchRef => field ??= new();
    private Ref<Element> _triggerRef => field ??= new();
    private Dictionary<string, LookupItem> _knownItems => field ??= new(StringComparer.Ordinal);

    private IDisposable? _debounceTimer;
    private CancellationTokenSource? _loadCts;
    private long _requestVersion;
    private IReadOnlyDictionary<string, string?> _appliedContext = LookupContextUtility.Empty;
    private bool _contextInitialized;
    private long _contextGeneration;
    private long _handledContextGeneration;
    private long _remoteDataContextGeneration;
    private string _lastSingle = "";
    private IReadOnlyList<string> _lastMulti = Array.Empty<string>();
    private IReadOnlyList<string> _lastRecent = Array.Empty<string>();
    private IReadOnlyList<string> _lastFavorites = Array.Empty<string>();
    private bool _lastOpen;
    private bool _readyNotified;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Local item source (used when <see cref="LoadAsync"/> is null, and to resolve labels/recent/favorites).</summary>
    public IReadOnlyList<LookupItem> Items { get; set; } = Array.Empty<LookupItem>();

    /// <summary>Table columns (defaults to Code, Name, Mnemonic).</summary>
    public IReadOnlyList<LookupColumn>? Columns { get; set; }

    /// <summary>Optional async remote page loader with debounce and <see cref="CancellationToken"/> support.</summary>
    public LookupAsyncLoader? LoadAsync { get; set; }

    /// <summary>Optional contextual filter key/value pairs passed to <see cref="LoadAsync"/> and <see cref="ContextFilter"/>.</summary>
    public IReadOnlyDictionary<string, string?>? QueryContext { get; set; }

    /// <summary>Optional local contextual filter predicate evaluated against the active <see cref="QueryContext"/> snapshot.</summary>
    public Func<LookupItem, IReadOnlyDictionary<string, string?>, bool>? ContextFilter { get; set; }

    /// <summary>Policy governing existing selections and modal drafts when <see cref="QueryContext"/> changes (default <see cref="LookupContextChangePolicy.Keep"/>).</summary>
    public LookupContextChangePolicy ContextChangePolicy { get; set; } = LookupContextChangePolicy.Keep;

    /// <summary>Optional custom mnemonic/pinyin-initials match callback (OR'd with default code/name/mnemonic match).</summary>
    public Func<LookupItem, string, bool>? MnemonicMatcher { get; set; }

    /// <summary>Surface presentation mode: Dropdown or Modal.</summary>
    public LookupMode Mode { get; set; } = LookupMode.Dropdown;

    /// <summary>When in Dropdown mode, shows a button allowing the user to expand the picker into a Modal dialog.</summary>
    public bool AllowExpandToModal { get; set; } = true;

    /// <summary>Single or Multiple selection mode.</summary>
    public LookupSelectionMode SelectionMode { get; set; } = LookupSelectionMode.Single;

    /// <summary>Controlled selected item key (Single mode).</summary>
    public string? Value
    {
        get => _valueProp.Value;
        set => _valueProp.Assign(value, IsMounted);
    }

    /// <summary>Default selected item key when uncontrolled (Single mode).</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when single selection changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Callback invoked with the selected <see cref="LookupItem"/> (or null when cleared) in Single mode.</summary>
    public Action<LookupItem?>? ItemSelected { get; set; }

    /// <summary>Controlled selected keys (Multiple mode).</summary>
    public IReadOnlyList<string>? Values
    {
        get => _valuesProp.Value;
        set => _valuesProp.Assign(value, IsMounted);
    }

    /// <summary>Default selected keys when uncontrolled (Multiple mode).</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Callback invoked when multi-selection changes.</summary>
    public Action<IReadOnlyList<string>>? ValuesChanged { get; set; }

    /// <summary>Controlled recent item keys.</summary>
    public IReadOnlyList<string>? RecentKeys { get; set; }

    /// <summary>Initial recent item keys when uncontrolled.</summary>
    public IReadOnlyList<string>? DefaultRecentKeys { get; set; }

    /// <summary>Callback invoked when recent items update.</summary>
    public Action<IReadOnlyList<string>>? RecentKeysChanged { get; set; }

    /// <summary>Maximum number of recent items tracked (default 5).</summary>
    public int MaxRecentItems { get; set; } = 5;

    /// <summary>Shows the Recent filter tab (default true).</summary>
    public bool ShowRecent { get; set; } = true;

    /// <summary>Controlled favorite item keys.</summary>
    public IReadOnlyList<string>? FavoriteKeys { get; set; }

    /// <summary>Initial favorite item keys when uncontrolled.</summary>
    public IReadOnlyList<string>? DefaultFavoriteKeys { get; set; }

    /// <summary>Callback invoked when favorite items toggle.</summary>
    public Action<IReadOnlyList<string>>? FavoriteKeysChanged { get; set; }

    /// <summary>Shows star toggles and the Favorites filter tab (default true).</summary>
    public bool ShowFavorites { get; set; } = true;

    /// <summary>Debounce delay in milliseconds for async searches (default 150ms; 0 runs immediately).</summary>
    public int DebounceMs { get; set; } = 150;

    /// <summary>Items per page (default 10; 0 or negative disables paging in local mode).</summary>
    public int PageSize { get; set; } = 10;

    /// <summary>Maximum chips shown in Multiple mode trigger before folding into "+N".</summary>
    public int MaxVisibleChips { get; set; } = 2;

    /// <summary>Shows clear button when a selection exists.</summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>Optional quick-create button label (displayed when <see cref="OnQuickCreate"/> is set).</summary>
    public string QuickCreateLabel { get; set; } = "Create new";

    /// <summary>Optional callback invoked with the current search query when quick-create is clicked.</summary>
    public Action<string>? OnQuickCreate { get; set; }

    /// <summary>Optional custom quick-create node factory receiving the current search query.</summary>
    public Func<string, Node>? QuickCreateSlot { get; set; }

    public string Placeholder { get; set; } = "Select record...";
    public string SearchPlaceholder { get; set; } = "Search code, name, mnemonic...";
    public string EmptyText { get; set; } = "No matching records.";
    public string ModalTitle { get; set; } = "Select Record";
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public Action<Lookup>? OnReady { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True while the dropdown or modal picker is open.</summary>
    public bool IsOpen => _open.Peek();

    /// <summary>True while an async lookup query is in flight.</summary>
    public bool IsLoading => _loading.Peek();

    /// <summary>Active surface mode (Dropdown or Modal).</summary>
    public LookupMode ActiveSurface => _activeSurface.Peek();

    /// <summary>Opens the lookup using <paramref name="surface"/> (defaults to <see cref="Mode"/>).</summary>
    public void Open(LookupMode? surface = null)
    {
        if (Disabled) return;
        bool contextChanged = SyncContextSnapshot();
        if (contextChanged)
        {
            _handledContextGeneration = _contextGeneration;
            InvalidateRemoteResults();
            ApplyContextChangePolicy(Items ?? Array.Empty<LookupItem>(), _appliedContext);
        }
        var targetSurface = surface ?? Mode;
        _activeSurface.Value = targetSurface;
        _modalDraftSingle.Value = _lastSingle;
        _modalDraftMulti.Value = new List<string>(_lastMulti);
        _pageIndex.Value = 0;
        _activeRowIndex.Value = 0;
        _open.Value = true;
        if (LoadAsync is not null)
        {
            ScheduleRemoteQuery(_query.Peek(), 0, immediate: true);
        }
    }

    /// <summary>Closes the lookup and cancels any pending async query or debounce timer.</summary>
    public void Close()
    {
        CancelPendingLoad();
        if (_open.Peek())
        {
            _open.Value = false;
        }
        _query.Value = "";
        _filterTab.Value = LookupFilterTab.All;
        _pageIndex.Value = 0;
    }

    /// <summary>
    /// Cancels any in-flight remote query, invalidates stale remote results, resets paging to page 0,
    /// and triggers an immediate reload if the picker is open (or reloads on next open if closed).
    /// </summary>
    public void Reload()
    {
        bool contextChanged = SyncContextSnapshot();
        if (contextChanged)
        {
            _handledContextGeneration = _contextGeneration;
        }

        CancelPendingLoad();
        InvalidateRemoteResults();
        ResetPagingState();

        if (contextChanged)
        {
            ApplyContextChangePolicy(Items ?? Array.Empty<LookupItem>(), _appliedContext);
        }

        _refreshRevision.Value = _refreshRevision.Peek() + 1;

        if (!Disabled && _open.Peek() && LoadAsync is not null && _filterTab.Peek() == LookupFilterTab.All)
        {
            ScheduleRemoteQuery(_query.Peek(), 0, immediate: true);
        }
    }

    /// <summary>Refreshes lookup results (alias for <see cref="Reload"/>).</summary>
    public void Refresh() => Reload();

    protected override void OnUnmount()
    {
        CancelPendingLoad();
    }

    protected override bool CanAdoptProps(Component other) =>
        other is Lookup next && _valueProp.IsSpecified == next._valueProp.IsSpecified
            && _valuesProp.IsSpecified == next._valuesProp.IsSpecified;

    protected override Node Build()
    {
        _buildCount++;
        _ = _refreshRevision.Value;

        var localItems = Items ?? Array.Empty<LookupItem>();
        IndexKnownItems(localItems);

        SyncContextSnapshot();
        var activeContext = _appliedContext;
        long contextGeneration = _contextGeneration;
        bool hasPendingContextChange = _handledContextGeneration != contextGeneration;

        var rawRemoteItems = _remoteItems.Value;
        int rawRemoteTotal = _remoteTotal.Value;
        bool remoteDataStale = _remoteDataContextGeneration != contextGeneration;
        var remoteItems = remoteDataStale ? Array.Empty<LookupItem>() : rawRemoteItems;
        int remoteTotal = remoteDataStale ? 0 : rawRemoteTotal;
        if (!remoteDataStale)
        {
            IndexKnownItems(remoteItems);
        }

        var columns = Columns is { Count: > 0 } cols ? cols : s_defaultColumns;
        bool isMultiple = SelectionMode == LookupSelectionMode.Multiple;
        bool open = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                Close();
            }
            return null;
        }, Disabled);
        var surface = _activeSurface.Value;
        string query = _query.Value;
        string trimmed = query.Trim();
        var tab = _filterTab.Value;
        int pageIndex = hasPendingContextChange ? 0 : Math.Max(0, _pageIndex.Value);
        int pageSize = PageSize;
        bool isRemote = LoadAsync is not null && tab == LookupFilterTab.All;

        string singleSelected = _singleValue.Sync(_valueProp.IsSpecified, Value ?? "", DefaultValue, ValueChanged);
        var multiSelected = _multiValues.Sync(_valuesProp.IsSpecified, Values ?? Array.Empty<string>(), DefaultValues ?? Array.Empty<string>(), ValuesChanged);
        var recentKeys = _recentKeys.Sync(RecentKeys is not null, RecentKeys ?? Array.Empty<string>(), DefaultRecentKeys ?? Array.Empty<string>(), RecentKeysChanged);
        var favoriteKeys = _favoriteKeys.Sync(FavoriteKeys is not null, FavoriteKeys ?? Array.Empty<string>(), DefaultFavoriteKeys ?? Array.Empty<string>(), FavoriteKeysChanged);
        _lastSingle = singleSelected;
        _lastMulti = multiSelected;
        _lastRecent = recentKeys;
        _lastFavorites = favoriteKeys;
        var favSet = new HashSet<string>(favoriteKeys, StringComparer.Ordinal);

        UseEffect(() =>
        {
            if (_handledContextGeneration != _contextGeneration)
            {
                HandleQueryContextChanged();
            }
            return null;
        }, contextGeneration);

        UseEffect(() =>
        {
            if (!_readyNotified)
            {
                _readyNotified = true;
                OnReady?.Invoke(this);
            }
            if (open && !_lastOpen)
            {
                _searchRef.Current?.Focus();
            }
            _lastOpen = open;
            return null;
        }, open);

        var trigger = BuildTrigger(isMultiple, open, surface, singleSelected, multiSelected);

        if (!open)
        {
            return trigger;
        }

        bool isLoading = _loading.Value || (isRemote && hasPendingContextChange);
        string? rawLoadError = _loadError.Value;
        string? loadError = remoteDataStale ? null : rawLoadError;

        var (pageItems, totalCount, totalPages, clampedPage) = ResolveCurrentPage(
            localItems,
            remoteItems,
            remoteTotal,
            isRemote,
            tab,
            recentKeys,
            favSet,
            activeContext,
            trimmed,
            pageIndex,
            pageSize);

        int activeRow = pageItems.Count == 0 ? -1 : Math.Clamp(_activeRowIndex.Value, 0, pageItems.Count - 1);
        var pickerBody = BuildPickerBody(
            columns,
            pageItems,
            totalCount,
            totalPages,
            clampedPage,
            activeRow,
            query,
            tab,
            isRemote,
            isLoading,
            loadError,
            isMultiple,
            surface,
            singleSelected,
            multiSelected,
            recentKeys.Count,
            favoriteKeys.Count,
            favSet);

        if (surface == LookupMode.Modal)
        {
            return new Fragment
            {
                Children =
                [
                    trigger,
                    new DialogPrimitive.Root
                    {
                        Open = true,
                        Modal = true,
                        OnOpenChange = next => { if (!next) Close(); },
                        Children =
                        [
                            new DialogPrimitive.Portal
                            {
                                Children =
                                [
                                    new DialogPrimitive.Overlay
                                    {
                                        Attributes = ArcParts.AttributesFor(
                                            "arc-lookup-backdrop",
                                            "fixed inset-0 z-50 bg-scrim data-[state=open]:animate-arc-backdrop-in",
                                            null,
                                            null),
                                    },
                                    new DialogPrimitive.Content
                                    {
                                        Attributes = ArcParts.AttributesFor(
                                            "arc-lookup-modal",
                                            "fixed top-1/2 left-1/2 z-50 flex w-full max-w-[min(780px,calc(100%-2rem))] max-h-[85vh] -translate-x-1/2 -translate-y-1/2 " +
                                            "flex-col overflow-hidden rounded-surface border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
                                            "data-[state=open]:animate-arc-dialog-in",
                                            null,
                                            null),
                                        OnOpenAutoFocus = e =>
                                        {
                                            e.PreventDefault();
                                            _searchRef.Current?.Focus();
                                        },
                                        OnEscapeKeyDown = e =>
                                        {
                                            e.PreventDefault();
                                            Close();
                                            _triggerRef.Current?.Focus();
                                        },
                                        Children =
                                        [
                                            new Div
                                            {
                                                Class = "flex items-center justify-between border-b border-border-subtle px-5 py-3.5",
                                                Children =
                                                [
                                                    new DialogPrimitive.Title
                                                    {
                                                        Attributes = ArcParts.AttributesFor("arc-lookup-modal-title", "text-base font-semibold text-foreground", null, null),
                                                        Children = [new UIText(ModalTitle)],
                                                    },
                                                    ArcParts.IconButton(ArcIcons.X, "Close lookup", _ => Close(), "size-8 rounded-pill"),
                                                ],
                                            },
                                            pickerBody,
                                            BuildModalFooter(isMultiple),
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }

        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-lookup-content" };
        return new PopoverPrimitive.Root
        {
            Open = true,
            OnOpenChange = next =>
            {
                if (!next) Close();
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 4,
                            Class = DropdownContentClass,
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                _searchRef.Current?.Focus();
                            },
                            Children = [pickerBody],
                        },
                    ],
                },
            ],
        };
    }

    private ElementNode BuildTrigger(
        bool isMultiple,
        bool open,
        LookupMode surface,
        string singleSelected,
        IReadOnlyList<string> multiSelected)
    {
        var valueArea = new Div { Class = "flex min-w-0 flex-1 flex-wrap items-center gap-1" };
        bool hasSelection;
        if (!isMultiple)
        {
            if (singleSelected.Length > 0)
            {
                hasSelection = true;
                string label = _knownItems.TryGetValue(singleSelected, out var item)
                    ? (item.Code.Length > 0 ? item.Code + " · " + item.Name : item.Name)
                    : singleSelected;
                valueArea.Children.Add(new UIText(label) { Class = "truncate text-foreground" });
            }
            else
            {
                hasSelection = false;
                valueArea.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
            }
        }
        else
        {
            hasSelection = multiSelected.Count > 0;
            if (!hasSelection)
            {
                valueArea.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
            }
            else
            {
                int show = Math.Min(multiSelected.Count, Math.Max(0, MaxVisibleChips));
                for (int i = 0; i < show; i++)
                {
                    string key = multiSelected[i];
                    string label = _knownItems.TryGetValue(key, out var item) ? item.Name : key;
                    var chip = new Div
                    {
                        Key = "chip-" + key,
                        Class = "inline-flex max-w-[150px] items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted py-0.5 pr-1 pl-2 text-xs font-medium text-foreground",
                        Children = [new UIText(label) { Class = "truncate" }],
                    };
                    chip.Attributes["data-slot"] = "arc-lookup-chip";
                    if (!Disabled)
                    {
                        string captured = key;
                        var rm = new UIButton
                        {
                            Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-control-track hover:text-foreground cursor-pointer",
                            OnClick = e =>
                            {
                                e.StopPropagation();
                                RemoveMultiKey(captured);
                            },
                            Children = [ArcParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
                        };
                        rm.Attributes["type"] = "button";
                        rm.Attributes["aria-label"] = "Remove " + label;
                        chip.Children.Add(rm);
                    }
                    valueArea.Children.Add(chip);
                }
                if (multiSelected.Count > show)
                {
                    valueArea.Children.Add(new Span("+" + (multiSelected.Count - show).ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "inline-flex items-center rounded-pill bg-accent-subtle px-2 py-0.5 text-xs font-medium tabular-nums text-accent",
                    });
                }
            }
        }

        var trailing = new Div { Class = "flex shrink-0 items-center gap-1" };
        if (IsClearable && hasSelection && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear selection",
                e =>
                {
                    e.StopPropagation();
                    if (isMultiple)
                    {
                        _multiValues.Set(Array.Empty<string>());
                    }
                    else
                    {
                        _singleValue.Set("");
                        ItemSelected?.Invoke(null);
                    }
                },
                "size-5 rounded-pill");
            clearBtn.Attributes["data-slot"] = "arc-lookup-clear";
            trailing.Children.Add(clearBtn);
        }
        trailing.Children.Add(ArcParts.Glyph(
            Mode == LookupMode.Modal ? ArcIcons.Search : ArcIcons.ChevronDown,
            ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", open && surface == LookupMode.Dropdown ? "rotate-180 text-foreground" : null)));

        var trigger = ArcParts.Style(
            new Div
            {
                Ref = _triggerRef,
                Role = Role.ComboBox,
                TabIndex = Disabled ? -1 : 0,
                Children = [valueArea, trailing],
                OnClick = e =>
                {
                    if (Disabled || e.DefaultPrevented) return;
                    if (open) Close();
                    else Open(Mode);
                },
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    if (e.Key is "ArrowDown" or "ArrowUp" or "Enter" or " ")
                    {
                        e.PreventDefault();
                        if (!open) Open(Mode);
                    }
                },
            },
            "arc-lookup-trigger",
            ArcParts.Cn(
                "inline-flex w-full min-w-0 items-center justify-between gap-2 rounded-control border border-border bg-surface text-left transition-colors hover:border-border-strong outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                ArcParts.SizeInputHeightClass(Size),
                Disabled ? "pointer-events-none opacity-50" : null),
            Class,
            Rest);
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["aria-haspopup"] = Mode == LookupMode.Modal ? "dialog" : "grid";
        if (open) trigger.Attributes["aria-controls"] = _gridId;
        trigger.Attributes["data-state"] = open ? "open" : "closed";
        trigger.Attributes["data-mode"] = Mode.ToString().ToLowerInvariant();
        return trigger;
    }

    private Node BuildPickerBody(
        IReadOnlyList<LookupColumn> columns,
        IReadOnlyList<LookupItem> pageItems,
        int totalCount,
        int totalPages,
        int pageIndex,
        int activeRow,
        string query,
        LookupFilterTab tab,
        bool isRemote,
        bool isLoading,
        string? loadError,
        bool isMultiple,
        LookupMode surface,
        string singleSelected,
        IReadOnlyList<string> multiSelected,
        int recentCount,
        int favCount,
        HashSet<string> favSet)
    {
        var activeKeyList = surface == LookupMode.Modal
            ? (isMultiple ? (IReadOnlyList<string>)_modalDraftMulti.Value : Array.Empty<string>())
            : multiSelected;
        var selectedMultiSet = new HashSet<string>(activeKeyList, StringComparer.Ordinal);
        string activeSingle = surface == LookupMode.Modal ? _modalDraftSingle.Value : singleSelected;

        // 1. Search bar + optional expand-to-modal button
        var searchInput = new UIInput
        {
            Ref = _searchRef,
            Value = query,
            Placeholder = SearchPlaceholder,
            Class = "h-9 min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e => HandleQueryChange(e.Value),
            OnKeyDown = e => HandlePickerKeyDown(e, pageItems, totalPages, pageIndex, activeRow, isMultiple, surface, query),
        };
        searchInput.Attributes["data-slot"] = "arc-lookup-search";
        searchInput.Attributes["aria-autocomplete"] = "list";
        searchInput.Attributes["aria-controls"] = _gridId;
        if (activeRow >= 0 && activeRow < pageItems.Count)
        {
            searchInput.Attributes["aria-activedescendant"] = _gridId + "-row-" + activeRow.ToString(CultureInfo.InvariantCulture);
        }

        var searchChildren = new NodeList
        {
            ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"),
            searchInput,
        };
        if (isLoading)
        {
            searchChildren.Add(new ArcSpinner
            {
                Class = "size-4 shrink-0 text-accent pointer-events-none",
                Rest = s_loadingAttributes,
            });
        }
        if (query.Length > 0)
        {
            searchChildren.Add(ArcParts.IconButton(ArcIcons.X, "Clear search", _ =>
            {
                HandleQueryChange("");
                _searchRef.Current?.Focus();
            }, "size-6 rounded-pill"));
        }
        if (surface == LookupMode.Dropdown && AllowExpandToModal)
        {
            var expandBtn = ArcParts.IconButton(ArcIcons.Maximize2, "Open modal lookup", _ =>
            {
                _modalDraftSingle.Value = singleSelected;
                _modalDraftMulti.Value = new List<string>(multiSelected);
                _activeSurface.Value = LookupMode.Modal;
            }, "size-7 rounded-pill");
            expandBtn.Attributes["data-slot"] = "arc-lookup-expand-modal";
            searchChildren.Add(expandBtn);
        }

        var searchBar = new Div
        {
            Class = "flex items-center gap-2 border-b border-border px-3 py-1",
            Children = searchChildren,
        };

        var root = new Div { Class = "flex min-h-0 flex-1 flex-col" };
        root.Children.Add(searchBar);

        // 2. Scope tabs: All / Recent / Favorites
        if (ShowRecent || ShowFavorites)
        {
            var tabs = new Div { Role = Role.TabList, Class = "flex items-center gap-1 border-b border-border-subtle bg-surface-muted/40 px-3 py-1.5" };
            tabs.Attributes["data-slot"] = "arc-lookup-tabs";
            tabs.Children.Add(BuildFilterTabButton("All", LookupFilterTab.All, tab));
            if (ShowRecent)
            {
                tabs.Children.Add(BuildFilterTabButton($"Recent ({recentCount.ToString(CultureInfo.InvariantCulture)})", LookupFilterTab.Recent, tab));
            }
            if (ShowFavorites)
            {
                tabs.Children.Add(BuildFilterTabButton($"Favorites ({favCount.ToString(CultureInfo.InvariantCulture)})", LookupFilterTab.Favorites, tab));
            }
            root.Children.Add(tabs);
        }

        // 3. Multi-column grid table
        var gridChildren = new NodeList();
        var headerCells = new NodeList();
        if (isMultiple)
        {
            var checkCol = new Div { Class = "w-8 shrink-0" };
            checkCol.Attributes["role"] = "columnheader";
            headerCells.Add(checkCol);
        }
        for (int c = 0; c < columns.Count; c++)
        {
            var col = columns[c];
            var h = new Div
            {
                Class = ArcParts.Cn(
                    "truncate text-xs font-semibold text-muted",
                    col.Width is null ? "min-w-0 flex-1" : "shrink-0",
                    col.AlignEnd ? "text-right" : "text-left"),
                Style = col.Width is not null ? "width: " + col.Width + ";" : null,
                Children = [new UIText(col.Header)],
            };
            h.Attributes["role"] = "columnheader";
            h.Attributes["aria-colindex"] = (c + 1).ToString(CultureInfo.InvariantCulture);
            headerCells.Add(h);
        }
        if (ShowFavorites)
        {
            var favCol = new Div { Class = "w-8 shrink-0" };
            favCol.Attributes["role"] = "columnheader";
            favCol.Attributes["aria-label"] = "Favorite";
            headerCells.Add(favCol);
        }
        var headerRow = new Div
        {
            Role = Role.Row,
            Class = "flex items-center gap-2 border-b border-border-subtle bg-surface-muted/60 px-3 py-2",
            Children = headerCells,
        };
        headerRow.Attributes["data-slot"] = "arc-lookup-header";
        gridChildren.Add(headerRow);

        if (!string.IsNullOrEmpty(loadError))
        {
            var retryBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ScheduleRemoteQuery(query, pageIndex, immediate: true),
                Children = [new UIText("Retry")],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-lookup-retry";

            var errBox = new Div
            {
                Role = Role.Alert,
                Class = "flex items-center justify-between gap-3 px-4 py-5 text-sm text-danger",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children = [ArcParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 pointer-events-none"), new UIText(loadError) { Class = "truncate" }],
                    },
                    retryBtn,
                ],
            };
            errBox.Attributes["data-slot"] = "arc-lookup-error";
            gridChildren.Add(errBox);
        }
        else if (pageItems.Count == 0)
        {
            var empty = new Div
            {
                Class = "py-8 text-center text-sm text-muted",
                Children = [new UIText(isLoading ? "Loading..." : EmptyText)],
            };
            empty.Attributes["data-slot"] = "arc-lookup-empty";
            gridChildren.Add(empty);
        }
        else
        {
            var rowsContainer = new Div { Class = ArcParts.Cn("flex flex-col divide-y divide-border-subtle overflow-y-auto overscroll-contain", surface == LookupMode.Modal ? "max-h-[46vh]" : "max-h-64") };
            for (int r = 0; r < pageItems.Count; r++)
            {
                var item = pageItems[r];
                int rowIdx = r;
                bool isSelected = isMultiple
                    ? selectedMultiSet.Contains(item.Key)
                    : string.Equals(activeSingle, item.Key, StringComparison.Ordinal);
                bool isActive = r == activeRow;
                bool isFav = favSet.Contains(item.Key);

                var cells = new NodeList();
                if (isMultiple)
                {
                    var box = new Span
                    {
                        Class = ArcParts.Cn(
                            "inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors",
                            isSelected ? "border-control-on bg-control-on text-control-glyph" : "border-border-strong bg-surface"),
                        Children = isSelected ? [ArcParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")] : [],
                    };
                    box.Attributes["aria-checked"] = isSelected ? "true" : "false";
                    cells.Add(new Div { Class = "flex w-8 shrink-0 items-center justify-center", Children = [box] });
                }

                for (int c = 0; c < columns.Count; c++)
                {
                    var col = columns[c];
                    string text = col.ValueAccessor is not null ? col.ValueAccessor(item) : item.GetField(col.Key);
                    var cell = new Div
                    {
                        Class = ArcParts.Cn(
                            "truncate text-sm",
                            col.Width is null ? "min-w-0 flex-1" : "shrink-0",
                            col.AlignEnd ? "text-right tabular-nums" : "text-left",
                            c == 0 ? "font-medium tabular-nums text-foreground" : "text-secondary"),
                        Style = col.Width is not null ? "width: " + col.Width + ";" : null,
                        Children = [new UIText(text)],
                    };
                    cell.Attributes["role"] = "gridcell";
                    cell.Attributes["aria-colindex"] = (c + 1).ToString(CultureInfo.InvariantCulture);
                    cells.Add(cell);
                }

                if (ShowFavorites)
                {
                    string capturedKey = item.Key;
                    var starBtn = new UIButton
                    {
                        Class = ArcParts.Cn(
                            "inline-flex size-7 shrink-0 items-center justify-center rounded-pill transition-colors outline-none hover:bg-surface-muted cursor-pointer",
                            isFav ? "text-warning" : "text-muted hover:text-foreground"),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            ToggleFavorite(capturedKey);
                        },
                        Children = [ArcParts.Glyph(ArcIcons.Star, "size-3.5 pointer-events-none")],
                    };
                    starBtn.Attributes["type"] = "button";
                    starBtn.Attributes["aria-label"] = isFav ? "Remove from favorites" : "Add to favorites";
                    starBtn.Attributes["aria-pressed"] = isFav ? "true" : "false";
                    starBtn.Attributes["data-slot"] = "arc-lookup-favorite-toggle";
                    cells.Add(new Div { Class = "flex w-8 shrink-0 items-center justify-center", Children = [starBtn] });
                }

                var rowBtn = new UIButton
                {
                    Id = _gridId + "-row-" + r.ToString(CultureInfo.InvariantCulture),
                    Key = item.Key,
                    Role = Role.Row,
                    Disabled = !item.IsEnabled,
                    Class = ArcParts.Cn(
                        "flex w-full items-center gap-2 px-3 py-2 text-left transition-colors outline-none cursor-pointer disabled:pointer-events-none disabled:opacity-45",
                        isSelected ? "bg-accent-subtle/60" : isActive ? "bg-surface-muted" : "hover:bg-surface-muted"),
                    OnPointerEnter = _ =>
                    {
                        if (item.IsEnabled) _activeRowIndex.Value = rowIdx;
                    },
                    OnClick = _ => HandleRowClick(item, isMultiple, surface),
                    Children = cells,
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-lookup-row";
                rowBtn.Attributes["data-key"] = item.Key;
                rowBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                rowBtn.Attributes["aria-rowindex"] = (pageIndex * Math.Max(1, PageSize) + r + 2).ToString(CultureInfo.InvariantCulture);
                if (isActive) rowBtn.Attributes["data-active"] = "true";
                rowsContainer.Children.Add(rowBtn);
            }
            gridChildren.Add(rowsContainer);
        }

        var grid = new Div
        {
            Id = _gridId,
            Role = Role.Grid,
            Class = "flex min-h-0 flex-1 flex-col",
            Children = gridChildren,
        };
        grid.Attributes["data-slot"] = "arc-lookup-grid";
        if (isMultiple) grid.Attributes["aria-multiselectable"] = "true";
        root.Children.Add(grid);

        // 4. Footer: pagination + quick create
        bool showPager = totalPages > 1 || totalCount > 0;
        bool hasQuickCreate = QuickCreateSlot is not null || OnQuickCreate is not null;
        if (showPager || hasQuickCreate)
        {
            var barChildren = new NodeList();
            if (hasQuickCreate)
            {
                Node qcNode;
                if (QuickCreateSlot is not null)
                {
                    qcNode = QuickCreateSlot(query);
                }
                else
                {
                    var qcBtn = new UIButton
                    {
                        Class = "inline-flex h-7 items-center gap-1.5 rounded-control px-2.5 text-xs font-medium text-accent hover:bg-accent-subtle cursor-pointer",
                        OnClick = _ =>
                        {
                            string q = _query.Peek();
                            OnQuickCreate?.Invoke(q);
                        },
                        Children =
                        [
                            ArcParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none"),
                            new UIText(string.IsNullOrEmpty(query.Trim()) ? QuickCreateLabel : QuickCreateLabel + " \"" + query.Trim() + "\""),
                        ],
                    };
                    qcBtn.Attributes["type"] = "button";
                    qcBtn.Attributes["data-slot"] = "arc-lookup-quick-create";
                    qcNode = qcBtn;
                }
                barChildren.Add(qcNode);
            }
            else
            {
                barChildren.Add(new Span(totalCount.ToString(CultureInfo.InvariantCulture) + " items") { Class = "text-xs tabular-nums text-muted" });
            }

            if (totalPages > 1)
            {
                var prevBtn = ArcParts.IconButton(
                    ArcIcons.ChevronLeft,
                    "Previous page",
                    _ => ChangePage(Math.Max(0, pageIndex - 1), isRemote, query),
                    "size-7 rounded-pill",
                    disabled: pageIndex <= 0);
                prevBtn.Attributes["data-slot"] = "arc-lookup-prev-page";

                var nextBtn = ArcParts.IconButton(
                    ArcIcons.ChevronRight,
                    "Next page",
                    _ => ChangePage(Math.Min(totalPages - 1, pageIndex + 1), isRemote, query),
                    "size-7 rounded-pill",
                    disabled: pageIndex >= totalPages - 1);
                nextBtn.Attributes["data-slot"] = "arc-lookup-next-page";

                var pager = new Div
                {
                    Class = "flex items-center gap-1",
                    Children =
                    [
                        prevBtn,
                        new Span($"{(pageIndex + 1).ToString(CultureInfo.InvariantCulture)} / {totalPages.ToString(CultureInfo.InvariantCulture)}")
                        {
                            Class = "px-1.5 text-xs font-medium tabular-nums text-secondary",
                        },
                        nextBtn,
                    ],
                };
                pager.Attributes["data-slot"] = "arc-lookup-pagination";
                barChildren.Add(pager);
            }

            root.Children.Add(new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle px-3 py-2",
                Children = barChildren,
            });
        }

        string announce = _announcement.Value;
        if (announce.Length > 0)
        {
            var live = new Span(announce) { Class = "sr-only" };
            live.Attributes["role"] = "status";
            live.Attributes["aria-live"] = "polite";
            root.Children.Add(live);
        }

        return root;
    }

    private Node BuildModalFooter(bool isMultiple)
    {
        var cancelBtn = new UIButton
        {
            Class = "inline-flex h-9 items-center justify-center rounded-control border border-border bg-surface px-4 text-sm font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => Close(),
            Children = [new UIText("Cancel")],
        };
        cancelBtn.Attributes["type"] = "button";
        cancelBtn.Attributes["data-slot"] = "arc-lookup-modal-cancel";

        var confirmBtn = new UIButton
        {
            Class = "inline-flex h-9 items-center justify-center rounded-control bg-foreground px-4 text-sm font-medium text-background hover:opacity-90 cursor-pointer",
            OnClick = _ => CommitModalDraft(isMultiple),
            Children = [new UIText("Confirm")],
        };
        confirmBtn.Attributes["type"] = "button";
        confirmBtn.Attributes["data-slot"] = "arc-lookup-modal-confirm";

        return new Div
        {
            Class = "flex items-center justify-end gap-2 border-t border-border-subtle px-5 py-3",
            Children = [cancelBtn, confirmBtn],
        };
    }

    private UIButton BuildFilterTabButton(string label, LookupFilterTab tab, LookupFilterTab activeTab)
    {
        bool active = tab == activeTab;
        var btn = new UIButton
        {
            Role = Role.Tab,
            Class = ArcParts.Cn(
                "inline-flex h-6 items-center rounded-pill px-2.5 text-xs font-medium transition-colors outline-none cursor-pointer",
                active ? "bg-surface text-foreground shadow-resting" : "text-secondary hover:text-foreground"),
            OnClick = _ =>
            {
                _filterTab.Value = tab;
                _pageIndex.Value = 0;
                _activeRowIndex.Value = 0;
                if (tab == LookupFilterTab.All && LoadAsync is not null)
                {
                    ScheduleRemoteQuery(_query.Peek(), 0, immediate: true);
                }
            },
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-selected"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-lookup-tab";
        btn.Attributes["data-tab"] = tab.ToString().ToLowerInvariant();
        return btn;
    }

    private void HandleQueryChange(string nextQuery)
    {
        _query.Value = nextQuery;
        _pageIndex.Value = 0;
        _activeRowIndex.Value = 0;
        if (LoadAsync is not null && _filterTab.Peek() == LookupFilterTab.All)
        {
            ScheduleRemoteQuery(nextQuery, 0, immediate: false);
        }
    }

    private void ChangePage(int nextPage, bool isRemote, string query)
    {
        _pageIndex.Value = nextPage;
        _activeRowIndex.Value = 0;
        if (isRemote)
        {
            ScheduleRemoteQuery(query, nextPage, immediate: true);
        }
    }

    private void HandlePickerKeyDown(
        KeyEvent e,
        IReadOnlyList<LookupItem> pageItems,
        int totalPages,
        int pageIndex,
        int activeRow,
        bool isMultiple,
        LookupMode surface,
        string query)
    {
        bool isRemote = LoadAsync is not null && _filterTab.Peek() == LookupFilterTab.All;
        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (pageItems.Count > 0) _activeRowIndex.Value = Math.Min(pageItems.Count - 1, activeRow + 1);
                break;
            case "ArrowUp":
                e.PreventDefault();
                if (pageItems.Count > 0) _activeRowIndex.Value = Math.Max(0, activeRow - 1);
                break;
            case "Home":
                e.PreventDefault();
                if (pageItems.Count > 0) _activeRowIndex.Value = 0;
                break;
            case "End":
                e.PreventDefault();
                if (pageItems.Count > 0) _activeRowIndex.Value = pageItems.Count - 1;
                break;
            case "PageDown":
                if (pageIndex < totalPages - 1)
                {
                    e.PreventDefault();
                    ChangePage(pageIndex + 1, isRemote, query);
                }
                break;
            case "PageUp":
                if (pageIndex > 0)
                {
                    e.PreventDefault();
                    ChangePage(pageIndex - 1, isRemote, query);
                }
                break;
            case "Enter":
                e.PreventDefault();
                if (activeRow >= 0 && activeRow < pageItems.Count && pageItems[activeRow].IsEnabled)
                {
                    var item = pageItems[activeRow];
                    HandleRowClick(item, isMultiple, surface);
                    if (surface == LookupMode.Modal && !isMultiple)
                    {
                        CommitModalDraft(isMultiple: false);
                    }
                }
                break;
            case "Escape":
                e.PreventDefault();
                if (query.Length > 0) HandleQueryChange("");
                else
                {
                    Close();
                    _triggerRef.Current?.Focus();
                }
                break;
        }
    }

    private void HandleRowClick(LookupItem item, bool isMultiple, LookupMode surface)
    {
        if (!item.IsEnabled) return;
        _knownItems[item.Key] = item;

        if (surface == LookupMode.Modal)
        {
            if (isMultiple)
            {
                var next = new List<string>(_modalDraftMulti.Peek());
                if (!next.Remove(item.Key)) next.Add(item.Key);
                _modalDraftMulti.Value = next;
            }
            else
            {
                _modalDraftSingle.Value = item.Key;
            }
            return;
        }

        if (isMultiple)
        {
            var next = new List<string>(_lastMulti);
            if (!next.Remove(item.Key))
            {
                next.Add(item.Key);
                RecordRecent(item.Key);
            }
            var arr = next.ToArray();
            _lastMulti = arr;
            _multiValues.Set(arr);
        }
        else
        {
            _lastSingle = item.Key;
            _singleValue.Set(item.Key);
            RecordRecent(item.Key);
            ItemSelected?.Invoke(item);
            Close();
        }
    }

    private void CommitModalDraft(bool isMultiple)
    {
        if (isMultiple)
        {
            var draft = _modalDraftMulti.Peek().ToArray();
            _lastMulti = draft;
            _multiValues.Set(draft);
            for (int i = 0; i < draft.Length; i++) RecordRecent(draft[i]);
        }
        else
        {
            string key = _modalDraftSingle.Peek();
            _lastSingle = key;
            _singleValue.Set(key);
            if (key.Length > 0)
            {
                RecordRecent(key);
                _knownItems.TryGetValue(key, out var item);
                ItemSelected?.Invoke(item);
            }
            else
            {
                ItemSelected?.Invoke(null);
            }
        }
        Close();
    }

    private void RemoveMultiKey(string key)
    {
        var current = _lastMulti;
        var next = new List<string>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            if (!string.Equals(current[i], key, StringComparison.Ordinal)) next.Add(current[i]);
        }
        var arr = next.ToArray();
        _lastMulti = arr;
        _multiValues.Set(arr);
    }

    private void ToggleFavorite(string key)
    {
        var current = _lastFavorites;
        var next = new List<string>(current.Count + 1);
        bool removed = false;
        for (int i = 0; i < current.Count; i++)
        {
            if (string.Equals(current[i], key, StringComparison.Ordinal)) removed = true;
            else next.Add(current[i]);
        }
        if (!removed) next.Add(key);
        var arr = next.ToArray();
        _lastFavorites = arr;
        _favoriteKeys.Set(arr);
    }

    private void RecordRecent(string key)
    {
        if (MaxRecentItems <= 0 || string.IsNullOrEmpty(key)) return;
        var current = _lastRecent;
        var next = new List<string>(Math.Min(MaxRecentItems, current.Count + 1)) { key };
        for (int i = 0; i < current.Count && next.Count < MaxRecentItems; i++)
        {
            if (!string.Equals(current[i], key, StringComparison.Ordinal)) next.Add(current[i]);
        }
        var arr = next.ToArray();
        _lastRecent = arr;
        _recentKeys.Set(arr);
    }

    private void ScheduleRemoteQuery(string rawQuery, int pageIndex, bool immediate)
    {
        if (LoadAsync is not { } loader) return;
        CancelPendingLoad();
        long version = ++_requestVersion;
        string trimmed = rawQuery.Trim();

        if (!immediate && DebounceMs > 0 && Root?.Clock is { } clock)
        {
            _debounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(DebounceMs), () =>
            {
                _debounceTimer = null;
                if (IsMounted && _requestVersion == version)
                {
                    StartRemoteLoad(loader, trimmed, pageIndex, version);
                }
            });
            return;
        }

        StartRemoteLoad(loader, trimmed, pageIndex, version);
    }

    private void StartRemoteLoad(LookupAsyncLoader loader, string trimmed, int pageIndex, long version)
    {
        if (!_contextInitialized)
        {
            _appliedContext = LookupContextUtility.Snapshot(QueryContext);
            _contextInitialized = true;
        }

        var contextSnapshot = _appliedContext;
        long contextGeneration = _contextGeneration;
        var cts = new CancellationTokenSource();
        _loadCts = cts;
        _loading.Value = true;
        _loadError.Value = null;
        _ = ExecuteRemoteLoadAsync(loader, trimmed, pageIndex, version, contextGeneration, contextSnapshot, cts);
    }

    private async Task ExecuteRemoteLoadAsync(
        LookupAsyncLoader loader,
        string trimmed,
        int pageIndex,
        long version,
        long contextGeneration,
        IReadOnlyDictionary<string, string?> contextSnapshot,
        CancellationTokenSource cts)
    {
        var token = cts.Token;
        try
        {
            var query = new LookupQuery(trimmed, pageIndex, Math.Max(0, PageSize), contextSnapshot);
            var result = await loader(query, token).ConfigureAwait(true);
            if (!IsMounted || _requestVersion != version || _contextGeneration != contextGeneration || token.IsCancellationRequested)
            {
                return;
            }

            var items = result.Items ?? Array.Empty<LookupItem>();
            IndexKnownItems(items);
            _remoteDataContextGeneration = contextGeneration;
            _remoteItems.Value = items;
            _remoteTotal.Value = Math.Max(0, result.TotalCount);
            _loading.Value = false;
            _loadError.Value = null;
            _announcement.Value = Math.Max(0, result.TotalCount).ToString(CultureInfo.InvariantCulture) + " results loaded.";
        }
        catch (Exception ex)
        {
            if (!IsMounted || _requestVersion != version || _contextGeneration != contextGeneration || token.IsCancellationRequested)
            {
                return;
            }

            _loading.Value = false;
            _loadError.Value = ex.Message;
            _announcement.Value = "Failed to load records: " + ex.Message;
        }
        finally
        {
            if (_requestVersion == version && ReferenceEquals(_loadCts, cts))
            {
                _loadCts = null;
            }
            cts.Dispose();
        }
    }

    private void CancelPendingLoad()
    {
        _requestVersion++;
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        var cts = _loadCts;
        _loadCts = null;
        if (cts is not null)
        {
            try { cts.Cancel(); }
            finally { cts.Dispose(); }
        }
        if (_loading.Peek()) _loading.Value = false;
    }

    private bool SyncContextSnapshot()
    {
        if (!_contextInitialized)
        {
            _appliedContext = LookupContextUtility.Snapshot(QueryContext);
            _contextInitialized = true;
            return false;
        }

        if (LookupContextUtility.AreEqual(_appliedContext, QueryContext))
        {
            return false;
        }

        _appliedContext = LookupContextUtility.Snapshot(QueryContext);
        _contextGeneration++;
        return true;
    }

    private void HandleQueryContextChanged()
    {
        _handledContextGeneration = _contextGeneration;
        CancelPendingLoad();
        InvalidateRemoteResults();
        ResetPagingState();
        ApplyContextChangePolicy(Items ?? Array.Empty<LookupItem>(), _appliedContext);

        if (!Disabled && _open.Peek() && LoadAsync is not null && _filterTab.Peek() == LookupFilterTab.All)
        {
            ScheduleRemoteQuery(_query.Peek(), 0, immediate: true);
        }
    }

    private void InvalidateRemoteResults()
    {
        _remoteDataContextGeneration = _contextGeneration;
        if (_remoteItems.Peek().Count > 0)
        {
            _remoteItems.Value = Array.Empty<LookupItem>();
        }
        if (_remoteTotal.Peek() != 0)
        {
            _remoteTotal.Value = 0;
        }
        if (_loadError.Peek() is not null)
        {
            _loadError.Value = null;
        }
    }

    private void ResetPagingState()
    {
        if (_pageIndex.Peek() != 0)
        {
            _pageIndex.Value = 0;
        }
        if (_activeRowIndex.Peek() != 0)
        {
            _activeRowIndex.Value = 0;
        }
    }

    private void ApplyContextChangePolicy(
        IReadOnlyList<LookupItem> localItems,
        IReadOnlyDictionary<string, string?> activeContext)
    {
        var policy = ContextChangePolicy;
        if (policy == LookupContextChangePolicy.Keep)
        {
            return;
        }

        bool clearAll = policy == LookupContextChangePolicy.ClearAll;

        string currentSingle = _lastSingle;
        if (SelectionMode == LookupSelectionMode.Single && currentSingle.Length > 0)
        {
            if (clearAll || !IsKeyValidForContext(currentSingle, localItems, activeContext))
            {
                _lastSingle = "";
                _singleValue.Set("");
                ItemSelected?.Invoke(null);
            }
        }

        string draftSingle = _modalDraftSingle.Peek();
        if (draftSingle.Length > 0 && (clearAll || !IsKeyValidForContext(draftSingle, localItems, activeContext)))
        {
            _modalDraftSingle.Value = "";
        }

        var currentMulti = _lastMulti;
        if (SelectionMode == LookupSelectionMode.Multiple && currentMulti.Count > 0)
        {
            if (clearAll)
            {
                _lastMulti = Array.Empty<string>();
                _multiValues.Set(Array.Empty<string>());
            }
            else
            {
                List<string>? retained = null;
                for (int i = 0; i < currentMulti.Count; i++)
                {
                    string key = currentMulti[i];
                    if (IsKeyValidForContext(key, localItems, activeContext))
                    {
                        retained?.Add(key);
                    }
                    else if (retained is null)
                    {
                        retained = new List<string>(currentMulti.Count - 1);
                        for (int j = 0; j < i; j++) retained.Add(currentMulti[j]);
                    }
                }

                if (retained is not null)
                {
                    var next = retained.Count == 0 ? Array.Empty<string>() : retained.ToArray();
                    _lastMulti = next;
                    _multiValues.Set(next);
                }
            }
        }

        var draftMulti = _modalDraftMulti.Peek();
        if (draftMulti.Count > 0)
        {
            if (clearAll)
            {
                _modalDraftMulti.Value = new List<string>();
            }
            else
            {
                List<string>? retainedDraft = null;
                for (int i = 0; i < draftMulti.Count; i++)
                {
                    string key = draftMulti[i];
                    if (IsKeyValidForContext(key, localItems, activeContext))
                    {
                        retainedDraft?.Add(key);
                    }
                    else if (retainedDraft is null)
                    {
                        retainedDraft = new List<string>(draftMulti.Count - 1);
                        for (int j = 0; j < i; j++) retainedDraft.Add(draftMulti[j]);
                    }
                }

                if (retainedDraft is not null)
                {
                    _modalDraftMulti.Value = retainedDraft;
                }
            }
        }
    }

    private bool IsKeyValidForContext(
        string key,
        IReadOnlyList<LookupItem> localItems,
        IReadOnlyDictionary<string, string?> activeContext)
    {
        if (string.IsNullOrEmpty(key)) return false;

        if (LoadAsync is null)
        {
            for (int i = 0; i < localItems.Count; i++)
            {
                if (string.Equals(localItems[i].Key, key, StringComparison.Ordinal))
                {
                    return MatchesContext(localItems[i], activeContext);
                }
            }
            return false;
        }

        if (ContextFilter is not null && _knownItems.TryGetValue(key, out var known))
        {
            return ContextFilter(known, activeContext);
        }

        return false;
    }

    private bool MatchesContext(LookupItem item, IReadOnlyDictionary<string, string?> activeContext)
        => ContextFilter is null || ContextFilter(item, activeContext);

    private void IndexKnownItems(IReadOnlyList<LookupItem> items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            _knownItems[items[i].Key] = items[i];
        }
    }

    private (IReadOnlyList<LookupItem> PageItems, int TotalCount, int TotalPages, int PageIndex) ResolveCurrentPage(
        IReadOnlyList<LookupItem> localItems,
        IReadOnlyList<LookupItem> remoteItems,
        int remoteTotal,
        bool isRemote,
        LookupFilterTab tab,
        IReadOnlyList<string> recentKeys,
        HashSet<string> favSet,
        IReadOnlyDictionary<string, string?> activeContext,
        string trimmedQuery,
        int pageIndex,
        int pageSize)
    {
        if (isRemote)
        {
            int effectiveSize = pageSize > 0 ? pageSize : Math.Max(1, remoteItems.Count);
            int pages = Math.Max(1, (int)Math.Ceiling(remoteTotal / (double)effectiveSize));
            return (remoteItems, remoteTotal, pages, Math.Clamp(pageIndex, 0, pages - 1));
        }

        List<LookupItem> source = new();
        if (tab == LookupFilterTab.Recent)
        {
            for (int i = 0; i < recentKeys.Count; i++)
            {
                if (_knownItems.TryGetValue(recentKeys[i], out var item)
                    && MatchesContext(item, activeContext)
                    && MatchesQuery(item, trimmedQuery))
                {
                    source.Add(item);
                }
            }
        }
        else if (tab == LookupFilterTab.Favorites)
        {
            foreach (var key in favSet)
            {
                if (_knownItems.TryGetValue(key, out var item)
                    && MatchesContext(item, activeContext)
                    && MatchesQuery(item, trimmedQuery))
                {
                    source.Add(item);
                }
            }
        }
        else
        {
            for (int i = 0; i < localItems.Count; i++)
            {
                if (MatchesContext(localItems[i], activeContext) && MatchesQuery(localItems[i], trimmedQuery))
                {
                    source.Add(localItems[i]);
                }
            }
        }

        int total = source.Count;
        if (pageSize <= 0 || total <= pageSize)
        {
            return (source, total, 1, 0);
        }

        int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        int clamped = Math.Clamp(pageIndex, 0, totalPages - 1);
        int start = clamped * pageSize;
        int count = Math.Min(pageSize, total - start);
        var slice = new LookupItem[count];
        for (int i = 0; i < count; i++) slice[i] = source[start + i];
        return (slice, total, totalPages, clamped);
    }

    private bool MatchesQuery(LookupItem item, string query)
    {
        if (query.Length == 0) return true;
        if (item.MatchesDefault(query)) return true;
        return MnemonicMatcher is not null && MnemonicMatcher(item, query);
    }

    private sealed class StringListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly StringListComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++) hash.Add(obj[i], StringComparer.Ordinal);
            return hash.ToHashCode();
        }
    }
}
