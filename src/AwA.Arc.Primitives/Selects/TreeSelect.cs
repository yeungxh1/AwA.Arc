using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Selection mode for <see cref="TreeSelect"/>.</summary>
public enum TreeSelectMode
{
    /// <summary>Clicking a node selects it and closes the dropdown.</summary>
    Single,

    /// <summary>Every row shows a three-state checkbox; checking a parent checks its enabled descendants.</summary>
    Multiple,
}

/// <summary>Which checked nodes <see cref="TreeSelect"/> reports in <see cref="TreeSelectMode.Multiple"/> mode.</summary>
public enum TreeSelectCheckStrategy
{
    /// <summary>Reports only checked leaf nodes.</summary>
    Leaves,

    /// <summary>Reports a fully checked parent in place of its subtree.</summary>
    Parents,

    /// <summary>Reports every fully checked node (parents and leaves).</summary>
    All,
}

/// <summary>Hierarchical node item for <see cref="TreeSelect"/>.</summary>
public sealed record TreeSelectNode(
    string Value,
    string Label,
    SvgDocument? Icon = null,
    bool IsEnabled = true,
    IReadOnlyList<TreeSelectNode>? Children = null)
{
    /// <summary>When true, marks this node as expandable for async lazy loading even when <see cref="Children"/> is initially empty.</summary>
    public bool HasChildren { get; init; }
}

/// <summary>
/// Arc tree select: dropdown over a collapsible hierarchy supporting single selection (with optional
/// <see cref="LeafOnly"/> and <see cref="ShowFullPath"/>) or multi-select with cascading three-state checkboxes
/// (<c>aria-checked</c> true/mixed/false), async lazy loading with loading/error states,
/// search match highlight &amp; scroll-to-match positioning, and full tree keyboard navigation.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Active lazy-load CancellationTokenSources are disposed in OnUnmount.")]
public sealed partial class TreeSelect : Component
{
    private const string ContentClass =
        "z-50 min-w-[max(16rem,var(--aw-popper-anchor-width,0px))] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private InputValue<string?> _valueProp;
    private InputValue<IReadOnlyList<string>?> _valuesProp;
    private ControllableState<string> _singleValue => field ??= new(StringComparer.Ordinal);
    private ControllableState<IReadOnlyList<string>> _multiValues => field ??= new(TreeValueListComparer.Instance);
    private State<bool> _open => field ??= new(false);
    private State<string> _query => field ??= new("");
    private State<Dictionary<string, bool>> _expandedOverrides => field ??= new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private State<Dictionary<string, IReadOnlyList<TreeSelectNode>>> _loadedChildren => field ??= new(() => new Dictionary<string, IReadOnlyList<TreeSelectNode>>(StringComparer.Ordinal));
    private State<HashSet<string>> _loadingNodes => field ??= new(() => new HashSet<string>(StringComparer.Ordinal));
    private State<Dictionary<string, string>> _loadErrors => field ??= new(() => new Dictionary<string, string>(StringComparer.Ordinal));
    private State<string?> _focusedValue => field ??= new((string?)null);
    private State<int> _activeMatchIndex => field ??= new(0);

    private Ref<Element> _searchRef => field ??= new();
    private ScrollController _treeScrollController => field ??= new();
    private ArcListHighlight _highlight => field ??= new();
    private Dictionary<string, CancellationTokenSource> _loadCts => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, Ref<Element>> _rowRefs => field ??= new(StringComparer.Ordinal);
    private List<FlatTreeRow> _visibleRows => field ??= new();
    private List<string> _matchingValues => field ??= new();
    private string? _pendingScrollToValue;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Root tree nodes.</summary>
    public IReadOnlyList<TreeSelectNode> Nodes { get; set; } = Array.Empty<TreeSelectNode>();

    /// <summary>Optional async lazy loader invoked when expanding a node with <see cref="TreeSelectNode.HasChildren"/>.</summary>
    public Func<TreeSelectNode, CancellationToken, Task<IReadOnlyList<TreeSelectNode>>>? LoadChildrenAsync { get; set; }

    /// <summary>Single or Multiple selection mode (default Single).</summary>
    public TreeSelectMode SelectionMode { get; set; } = TreeSelectMode.Single;

    /// <summary>Strategy controlling which checked values are emitted in Multiple mode.</summary>
    public TreeSelectCheckStrategy CheckStrategy { get; set; } = TreeSelectCheckStrategy.Leaves;

    /// <summary>Controlled selected node value (Single mode).</summary>
    public string? Value
    {
        get => _valueProp.Value;
        set => _valueProp.Assign(value, IsMounted);
    }

    /// <summary>Default selected value when uncontrolled (Single mode).</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the single selected value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Controlled selected node values (Multiple mode).</summary>
    public IReadOnlyList<string>? Values
    {
        get => _valuesProp.Value;
        set => _valuesProp.Assign(value, IsMounted);
    }

    /// <summary>Default selected values when uncontrolled (Multiple mode).</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Callback invoked when the multi-selected values change.</summary>
    public Action<IReadOnlyList<string>>? ValuesChanged { get; set; }

    /// <summary>In Single mode, only leaf nodes can be selected; clicking a parent toggles expansion.</summary>
    public bool LeafOnly { get; set; }

    /// <summary>In Single mode, shows the full ancestor path in the trigger instead of only the selected node label.</summary>
    public bool ShowFullPath { get; set; }

    /// <summary>Separator placed between path segments when <see cref="ShowFullPath"/> is true.</summary>
    public string PathSeparator { get; set; } = " / ";

    /// <summary>Initial auto-expand depth (0 = collapsed, 1 = roots open, -1 = expand all).</summary>
    public int ExpandDepth { get; set; } = 1;

    /// <summary>Maximum chips shown in Multiple mode before folding into "+N".</summary>
    public int MaxVisibleChips { get; set; } = 2;

    /// <summary>Enables live search input inside the dropdown (default true).</summary>
    public bool IsSearchable { get; set; } = true;

    /// <summary>Shows a clear button when a selection exists (default true).</summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>Placeholder displayed when nothing is selected.</summary>
    public string Placeholder { get; set; } = "Select an option";

    /// <summary>Search input placeholder.</summary>
    public string SearchPlaceholder { get; set; } = "Search tree...";

    /// <summary>Control height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => CancelLoads();

    private void CancelLoads()
    {
        foreach (var kv in _loadCts)
        {
            try { kv.Value.Cancel(); }
            finally { kv.Value.Dispose(); }
        }
        _loadCts.Clear();
    }

    protected override bool CanAdoptProps(Component other) =>
        other is TreeSelect next && _valueProp.IsSpecified == next._valueProp.IsSpecified
            && _valuesProp.IsSpecified == next._valuesProp.IsSpecified;

    protected override Node Build()
    {
        _buildCount++;
        var roots = Nodes ?? Array.Empty<TreeSelectNode>();
        bool isMultiple = SelectionMode == TreeSelectMode.Multiple;
        bool open = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                _open.Value = false;
                _query.Value = "";
                CancelLoads();
                if (_loadingNodes.Peek().Count > 0) _loadingNodes.Value = new(StringComparer.Ordinal);
            }
            return null;
        }, Disabled);
        string query = _query.Value;
        string trimmed = query.Trim();

        string singleSelected = _singleValue.Sync(_valueProp.IsSpecified, Value ?? "", DefaultValue, ValueChanged);
        var multiRaw = _multiValues.Sync(
            _valuesProp.IsSpecified,
            Values ?? Array.Empty<string>(),
            DefaultValues ?? Array.Empty<string>(),
            ValuesChanged);

        var loadedMap = _loadedChildren.Value;
        var loadingSet = _loadingNodes.Value;
        var errorMap = _loadErrors.Value;

        // Build lookup map & expand checked leaves set for multi-mode (including lazy-loaded descendants)
        var nodeMap = new Dictionary<string, TreeSelectNode>(StringComparer.Ordinal);
        var pathMap = new Dictionary<string, string>(StringComparer.Ordinal);
        IndexNodes(roots, "", PathSeparator, loadedMap, nodeMap, pathMap);

        var checkedLeaves = new HashSet<string>(StringComparer.Ordinal);
        if (isMultiple)
        {
            for (int i = 0; i < multiRaw.Count; i++)
            {
                if (nodeMap.TryGetValue(multiRaw[i], out var node))
                {
                    CollectEnabledLeaves(node, loadedMap, checkedLeaves);
                }
            }
        }

        UseEffect(() =>
        {
            if (open && IsSearchable)
            {
                _searchRef.Current?.Focus();
            }
            if (open && _pendingScrollToValue is { } scrollTarget)
            {
                _pendingScrollToValue = null;
                Root?.RequestAfterLayout(() => ScrollNodeIntoView(scrollTarget));
            }
            return null;
        }, open, IsSearchable, _activeMatchIndex.Value, trimmed);

        // Trigger display
        var valueArea = new Div { Class = "flex min-w-0 flex-1 flex-wrap items-center gap-1" };
        bool hasSelection = false;
        if (!isMultiple)
        {
            if (singleSelected.Length > 0 && nodeMap.TryGetValue(singleSelected, out var selNode))
            {
                hasSelection = true;
                string display = ShowFullPath && pathMap.TryGetValue(singleSelected, out var fullPath)
                    ? fullPath
                    : selNode.Label;
                valueArea.Children.Add(new UIText(display) { Class = "truncate text-foreground" });
            }
            else
            {
                valueArea.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
            }
        }
        else
        {
            var reported = CollectReportedNodes(roots, loadedMap, checkedLeaves, CheckStrategy);
            hasSelection = reported.Count > 0;
            if (!hasSelection)
            {
                valueArea.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
            }
            else
            {
                int maxChips = Math.Max(0, MaxVisibleChips);
                int show = Math.Min(reported.Count, maxChips);
                for (int i = 0; i < show; i++)
                {
                    var item = reported[i];
                    var chip = new Div
                    {
                        Key = item.Value,
                        Class = "inline-flex max-w-[140px] items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted py-0.5 pr-1 pl-2 text-xs font-medium text-foreground",
                        Children = [new UIText(item.Label) { Class = "truncate" }],
                    };
                    chip.Attributes["data-slot"] = "arc-tree-select-chip";
                    if (!Disabled)
                    {
                        var capturedNode = item;
                        var rm = new UIButton
                        {
                            Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-control-track hover:text-foreground cursor-pointer",
                            OnClick = e =>
                            {
                                e.StopPropagation();
                                ToggleMultipleNode(roots, loadedMap, capturedNode, checkedLeaves, forceUncheck: true);
                            },
                            Children = [ArcParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
                        };
                        rm.Attributes["type"] = "button";
                        rm.Attributes["aria-label"] = "Remove " + item.Label;
                        chip.Children.Add(rm);
                    }
                    valueArea.Children.Add(chip);
                }
                if (reported.Count > show)
                {
                    valueArea.Children.Add(new Span("+" + (reported.Count - show).ToString(CultureInfo.InvariantCulture))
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
                    if (isMultiple) _multiValues.Set(Array.Empty<string>());
                    else _singleValue.Set("");
                },
                "size-5 rounded-pill");
            clearBtn.Attributes["data-slot"] = "arc-tree-select-clear";
            trailing.Children.Add(clearBtn);
        }
        trailing.Children.Add(ArcParts.Glyph(
            ArcIcons.ChevronDown,
            ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", open ? "rotate-180 text-foreground" : null)));

        var trigger = ArcParts.Style(
            new Div
            {
                Role = Role.ComboBox,
                TabIndex = Disabled ? -1 : 0,
                Children = [valueArea, trailing],
                OnClick = e =>
                {
                    if (Disabled || e.DefaultPrevented) return;
                    _open.Value = !open;
                    if (!open) _query.Value = "";
                },
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    if (!open && e.Key is "ArrowDown" or "ArrowUp")
                    {
                        e.PreventDefault();
                        _open.Value = true;
                    }
                },
            },
            "arc-tree-select-trigger",
            ArcParts.Cn(
                "inline-flex w-full min-w-0 items-center justify-between gap-2 rounded-control border border-border bg-surface text-left transition-colors hover:border-border-strong outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                ArcParts.SizeInputHeightClass(Size),
                Disabled ? "pointer-events-none opacity-50" : null),
            Class,
            Rest);
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-state"] = open ? "open" : "closed";

        var popupChildren = new NodeList();
        _visibleRows.Clear();
        _matchingValues.Clear();
        _rowRefs.Clear();

        if (open)
        {
            var rows = new NodeList();
            var overrides = _expandedOverrides.Value;
            RenderNodes(roots, null, 0, trimmed, overrides, loadedMap, loadingSet, errorMap, isMultiple, singleSelected, checkedLeaves, rows);

            int matchCount = _matchingValues.Count;
            int activeMatch = matchCount == 0 ? 0 : Math.Clamp(_activeMatchIndex.Value, 0, matchCount - 1);

            if (IsSearchable)
            {
                var searchInput = new UIInput
                {
                    Ref = _searchRef,
                    Value = query,
                    Placeholder = SearchPlaceholder,
                    Class = "h-8 min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                    OnInput = e =>
                    {
                        _query.Value = e.Value;
                        _activeMatchIndex.Value = 0;
                        string q = e.Value.Trim();
                        if (q.Length > 0)
                        {
                            string? first = FindFirstMatchingValue(roots, loadedMap, q);
                            if (first is not null)
                            {
                                _focusedValue.Value = first;
                                _pendingScrollToValue = first;
                            }
                        }
                    },
                    OnKeyDown = e => HandleTreeKeyDown(e, fromSearchInput: true, roots, loadedMap, checkedLeaves, isMultiple, query),
                };
                searchInput.Attributes["data-slot"] = "arc-tree-select-search";

                var searchRowChildren = new NodeList
                {
                    ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                    searchInput,
                };
                if (trimmed.Length > 0 && matchCount > 0)
                {
                    var badge = new Span($"{(activeMatch + 1).ToString(CultureInfo.InvariantCulture)}/{matchCount.ToString(CultureInfo.InvariantCulture)}")
                    {
                        Class = "shrink-0 rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium tabular-nums text-secondary",
                    };
                    badge.Attributes["data-slot"] = "arc-tree-select-match-count";
                    searchRowChildren.Add(badge);

                    var prevMatch = ArcParts.IconButton(ArcIcons.ChevronUp, "Previous match", _ => JumpToMatch(activeMatch - 1), "size-6 rounded-pill");
                    prevMatch.Attributes["data-slot"] = "arc-tree-select-match-prev";
                    searchRowChildren.Add(prevMatch);

                    var nextMatch = ArcParts.IconButton(ArcIcons.ChevronDown, "Next match", _ => JumpToMatch(activeMatch + 1), "size-6 rounded-pill");
                    nextMatch.Attributes["data-slot"] = "arc-tree-select-match-next";
                    searchRowChildren.Add(nextMatch);
                }

                popupChildren.Add(new Div
                {
                    Class = "flex items-center gap-1.5 border-b border-border px-3 py-1",
                    Children = searchRowChildren,
                });
            }

            NodeList treeChildren;
            if (rows.Count > 0)
            {
                treeChildren = new NodeList(rows.Count + 1);
                treeChildren.Add(_highlight.BuildGlider("rounded-[10px]"));
                treeChildren.AddRange(rows);
            }
            else
            {
                treeChildren = [new UIText("No matching items.") { Class = "py-6 text-center text-sm text-muted" }];
            }

            var treeList = new Div
            {
                Ref = _highlight.ContainerRef,
                Role = Role.Tree,
                ScrollController = _treeScrollController,
                Class = "relative isolate flex max-h-64 flex-col gap-0.5 overflow-y-auto overscroll-contain p-1.5 outline-none",
                OnPointerLeave = _ => _highlight.Hide(),
                OnKeyDown = e => HandleTreeKeyDown(e, fromSearchInput: false, roots, loadedMap, checkedLeaves, isMultiple, query),
                Children = treeChildren,
            };
            treeList.Attributes["data-slot"] = "arc-tree-select-tree";
            if (isMultiple) treeList.Attributes["aria-multiselectable"] = "true";
            popupChildren.Add(treeList);
        }

        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-tree-select-content" };

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                _open.Value = next;
                if (!next)
                {
                    _query.Value = "";
                    _highlight.Reset();
                }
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
                            Class = ContentClass,
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                if (IsSearchable) _searchRef.Current?.Focus();
                            },
                            Children = popupChildren,
                        },
                    ],
                },
            ],
        };
    }

    private void RenderNodes(
        IReadOnlyList<TreeSelectNode> nodes,
        string? parentValue,
        int depth,
        string query,
        Dictionary<string, bool> overrides,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> loadingSet,
        Dictionary<string, string> errorMap,
        bool isMultiple,
        string singleSelected,
        HashSet<string> checkedLeaves,
        NodeList output)
    {
        string? focusedVal = _focusedValue.Value;
        string? activeMatchVal = query.Length > 0 && _activeMatchIndex.Value >= 0
            ? _focusedValue.Value
            : null;
        int visibleSiblings = nodes.Count;

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (query.Length > 0 && !SubtreeMatches(node, loadedMap, query))
            {
                continue;
            }

            var effectiveChildren = GetEffectiveChildren(node, loadedMap);
            bool loadedAlready = loadedMap.ContainsKey(node.Value);
            bool isLazy = node.HasChildren && !loadedAlready;
            bool isLoading = loadingSet.Contains(node.Value);
            bool hasError = errorMap.TryGetValue(node.Value, out var errText);
            bool hasChildren = effectiveChildren.Count > 0 || (isLazy && LoadChildrenAsync is not null);
            bool isExpanded = query.Length > 0 || (overrides.TryGetValue(node.Value, out bool custom)
                ? custom
                : (ExpandDepth < 0 || depth < ExpandDepth));

            bool isMatch = query.Length > 0 &&
                (node.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                 node.Value.Contains(query, StringComparison.OrdinalIgnoreCase));
            if (isMatch)
            {
                _matchingValues.Add(node.Value);
            }
            bool isActiveMatch = isMatch && string.Equals(activeMatchVal, node.Value, StringComparison.Ordinal);

            var (isChecked, isIndeterminate) = isMultiple
                ? ComputeCheckState(node, loadedMap, checkedLeaves)
                : (string.Equals(node.Value, singleSelected, StringComparison.Ordinal), false);

            var firstChildVal = effectiveChildren.Count > 0 ? effectiveChildren[0].Value : null;
            _visibleRows.Add(new FlatTreeRow(node, parentValue, depth, hasChildren, isExpanded, isLazy, firstChildVal));

            var rowChildren = new NodeList();
            if (hasChildren)
            {
                var capturedToggleNode = node;
                bool nextExp = !isExpanded;
                var chev = new UIButton
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded text-muted hover:text-foreground cursor-pointer",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        SetNodeExpanded(capturedToggleNode, nextExp);
                    },
                    Children = isLoading
                        ? [new ArcSpinner { Class = "size-3.5 text-accent pointer-events-none" }]
                        : [ArcParts.Glyph(ArcIcons.ChevronRight, ArcParts.Cn("size-3.5 arc-chevron pointer-events-none", isExpanded ? "rotate-90" : null))],
                };
                chev.Attributes["type"] = "button";
                chev.Attributes["aria-label"] = isExpanded ? "Collapse" : "Expand";
                chev.Attributes["data-slot"] = "arc-tree-select-toggle";
                rowChildren.Add(chev);
            }
            else
            {
                rowChildren.Add(new Div { Class = "size-5 shrink-0" });
            }

            if (isMultiple)
            {
                string checkState = isIndeterminate ? "mixed" : isChecked ? "true" : "false";
                var box = new Span
                {
                    Class = ArcParts.Cn(
                        "inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors",
                        (isChecked || isIndeterminate)
                            ? "border-control-on bg-control-on text-control-glyph"
                            : "border-border-strong bg-surface"),
                    Children = isIndeterminate
                        ? [ArcParts.Glyph(ArcIcons.Minus, "size-2.5 pointer-events-none")]
                        : isChecked
                            ? [ArcParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")]
                            : [],
                };
                box.Attributes["data-slot"] = "arc-tree-select-checkbox";
                box.Attributes["data-state"] = isIndeterminate ? "indeterminate" : isChecked ? "checked" : "unchecked";
                box.Attributes["aria-checked"] = checkState;
                rowChildren.Add(box);
            }

            if (node.Icon is not null)
            {
                rowChildren.Add(ArcParts.Glyph(node.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
            }

            rowChildren.Add(BuildHighlightedLabel(
                node.Label,
                query,
                ArcParts.Cn("min-w-0 flex-1 truncate text-left text-sm", isChecked ? "font-medium text-foreground" : "text-foreground")));

            if (!isMultiple && isChecked)
            {
                rowChildren.Add(ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-accent pointer-events-none"));
            }

            int indentPx = depth * 16 + 8;
            var captured = node;
            var rowRef = new Ref<Element>();
            _rowRefs[node.Value] = rowRef;
            bool isFocused = string.Equals(focusedVal, node.Value, StringComparison.Ordinal) ||
                (focusedVal is null && _visibleRows.Count == 1);

            var rowBtn = new UIButton
            {
                Key = node.Value,
                Ref = rowRef,
                Role = Role.TreeItem,
                TabIndex = isFocused ? 0 : -1,
                Disabled = !node.IsEnabled && !hasChildren,
                Class = ArcParts.Cn(
                    "relative z-10 flex w-full min-h-[34px] items-center gap-2 rounded-[10px] py-1.5 pr-2.5 text-left transition-colors outline-none select-none cursor-pointer",
                    !node.IsEnabled ? "opacity-45" : null,
                    isActiveMatch ? "ring-1 ring-accent bg-accent-subtle/80" : isChecked && !isMultiple ? "bg-accent-subtle/60" : null),
                Style = "padding-left: " + indentPx.ToString(CultureInfo.InvariantCulture) + "px;",
                OnPointerEnter = _ =>
                {
                    if (captured.IsEnabled || hasChildren) _highlight.MoveTo(rowRef.Current, isScrollable: true);
                },
                OnFocusIn = _ =>
                {
                    _focusedValue.Value = captured.Value;
                    if (captured.IsEnabled || hasChildren) _highlight.MoveTo(rowRef.Current, isScrollable: true);
                },
                OnClick = _ => ActivateNode(captured, hasChildren, isExpanded, loadedMap, checkedLeaves, isMultiple),
                Children = rowChildren,
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["data-slot"] = "arc-tree-select-row";
            rowBtn.Attributes["data-value"] = node.Value;
            rowBtn.Attributes["aria-level"] = (depth + 1).ToString(CultureInfo.InvariantCulture);
            rowBtn.Attributes["aria-posinset"] = (i + 1).ToString(CultureInfo.InvariantCulture);
            rowBtn.Attributes["aria-setsize"] = visibleSiblings.ToString(CultureInfo.InvariantCulture);
            rowBtn.Attributes["aria-selected"] = isChecked ? "true" : "false";
            if (isMultiple)
            {
                rowBtn.Attributes["aria-checked"] = isIndeterminate ? "mixed" : isChecked ? "true" : "false";
            }
            if (hasChildren) rowBtn.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
            if (isMatch) rowBtn.Attributes["data-match"] = "true";
            if (isActiveMatch) rowBtn.Attributes["data-active-match"] = "true";
            output.Add(rowBtn);

            if (hasChildren && isExpanded)
            {
                if (isLoading)
                {
                    var loadRow = new Div
                    {
                        Key = node.Value + "__loading",
                        Role = Role.Status,
                        Class = "flex items-center gap-2 py-1.5 pr-2.5 text-xs text-muted",
                        Style = "padding-left: " + ((depth + 1) * 16 + 28).ToString(CultureInfo.InvariantCulture) + "px;",
                        Children = [new ArcSpinner { Class = "size-3 text-accent pointer-events-none" }, new UIText("Loading...")],
                    };
                    loadRow.Attributes["data-slot"] = "arc-tree-select-loading";
                    output.Add(loadRow);
                }
                else if (hasError)
                {
                    var retryTarget = node;
                    var retryBtn = new UIButton
                    {
                        Class = "ml-1 underline text-accent hover:text-accent-strong cursor-pointer",
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            StartLoadChildren(retryTarget);
                        },
                        Children = [new UIText("Retry")],
                    };
                    retryBtn.Attributes["type"] = "button";
                    retryBtn.Attributes["data-slot"] = "arc-tree-select-retry";

                    var errRow = new Div
                    {
                        Key = node.Value + "__error",
                        Role = Role.Alert,
                        Class = "flex items-center gap-1.5 py-1.5 pr-2.5 text-xs text-danger",
                        Style = "padding-left: " + ((depth + 1) * 16 + 28).ToString(CultureInfo.InvariantCulture) + "px;",
                        Children = [ArcParts.Glyph(ArcIcons.CircleAlert, "size-3 shrink-0 pointer-events-none"), new UIText(errText ?? "Failed to load."), retryBtn],
                    };
                    errRow.Attributes["data-slot"] = "arc-tree-select-error";
                    output.Add(errRow);
                }
                else if (effectiveChildren.Count > 0)
                {
                    RenderNodes(effectiveChildren, node.Value, depth + 1, query, overrides, loadedMap, loadingSet, errorMap, isMultiple, singleSelected, checkedLeaves, output);
                }
            }
        }
    }

    private void ActivateNode(
        TreeSelectNode target,
        bool hasChildren,
        bool isExpanded,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> checkedLeaves,
        bool isMultiple)
    {
        if (isMultiple)
        {
            if (target.IsEnabled)
            {
                ToggleMultipleNode(Nodes ?? Array.Empty<TreeSelectNode>(), loadedMap, target, checkedLeaves, forceUncheck: false);
            }
        }
        else if (LeafOnly && hasChildren)
        {
            SetNodeExpanded(target, !isExpanded);
        }
        else if (target.IsEnabled)
        {
            _singleValue.Set(target.Value);
            _open.Value = false;
            _query.Value = "";
        }
    }

    private void HandleTreeKeyDown(
        KeyEvent e,
        bool fromSearchInput,
        IReadOnlyList<TreeSelectNode> roots,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> checkedLeaves,
        bool isMultiple,
        string query)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            if (query.Length > 0) _query.Value = "";
            else _open.Value = false;
            return;
        }

        if (_visibleRows.Count == 0) return;
        int curIdx = FindVisibleRowIndex(_focusedValue.Peek());
        if (curIdx < 0) curIdx = 0;
        var curRow = _visibleRows[curIdx];

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                FocusRowIndex(Math.Min(_visibleRows.Count - 1, curIdx + 1));
                break;
            case "ArrowUp":
                e.PreventDefault();
                FocusRowIndex(Math.Max(0, curIdx - 1));
                break;
            case "Home":
                e.PreventDefault();
                FocusRowIndex(0);
                break;
            case "End":
                e.PreventDefault();
                FocusRowIndex(_visibleRows.Count - 1);
                break;
            case "ArrowRight" when !fromSearchInput:
                e.PreventDefault();
                if (curRow.HasChildren && !curRow.IsExpanded)
                {
                    SetNodeExpanded(curRow.Node, true);
                }
                else if (curRow.IsExpanded && curRow.FirstChildValue is { } childVal)
                {
                    int childIdx = FindVisibleRowIndex(childVal);
                    if (childIdx >= 0) FocusRowIndex(childIdx);
                }
                break;
            case "ArrowLeft" when !fromSearchInput:
                e.PreventDefault();
                if (curRow.HasChildren && curRow.IsExpanded)
                {
                    SetNodeExpanded(curRow.Node, false);
                }
                else if (curRow.ParentValue is { } parentVal)
                {
                    int parentIdx = FindVisibleRowIndex(parentVal);
                    if (parentIdx >= 0) FocusRowIndex(parentIdx);
                }
                break;
            case "Enter":
                e.PreventDefault();
                ActivateNode(curRow.Node, curRow.HasChildren, curRow.IsExpanded, loadedMap, checkedLeaves, isMultiple);
                break;
            case " " when !fromSearchInput:
                e.PreventDefault();
                if (isMultiple)
                {
                    if (curRow.Node.IsEnabled)
                    {
                        ToggleMultipleNode(roots, loadedMap, curRow.Node, checkedLeaves, forceUncheck: false);
                    }
                }
                else
                {
                    ActivateNode(curRow.Node, curRow.HasChildren, curRow.IsExpanded, loadedMap, checkedLeaves, isMultiple: false);
                }
                break;
        }
    }

    private void FocusRowIndex(int index)
    {
        if ((uint)index >= (uint)_visibleRows.Count) return;
        string val = _visibleRows[index].Node.Value;
        _focusedValue.Value = val;
        if (_rowRefs.TryGetValue(val, out var rowRef) && rowRef.Current is { } el)
        {
            el.Focus();
            ScrollNodeIntoView(val);
        }
        else
        {
            _pendingScrollToValue = val;
        }
    }

    private void JumpToMatch(int nextIndex)
    {
        if (_matchingValues.Count == 0) return;
        int wrapped = ((nextIndex % _matchingValues.Count) + _matchingValues.Count) % _matchingValues.Count;
        string targetVal = _matchingValues[wrapped];
        _activeMatchIndex.Value = wrapped;
        _focusedValue.Value = targetVal;
        _pendingScrollToValue = targetVal;
        ScrollNodeIntoView(targetVal);
    }

    private void ScrollNodeIntoView(string value)
    {
        if (!_rowRefs.TryGetValue(value, out var rowRef) || rowRef.Current is not { IsAttached: true } rowEl) return;
        if (_highlight.ContainerRef.Current is not { IsAttached: true } containerEl) return;
        var cRect = containerEl.BoundingRect;
        var rRect = rowEl.BoundingRect;
        if (!cRect.IsFinite || !rRect.IsFinite || cRect.Height <= 0f) return;

        double offset = _treeScrollController.OffsetY;
        double relTop = rRect.Top - cRect.Top + offset;
        double relBottom = relTop + rRect.Height;
        double viewTop = offset;
        double viewBottom = offset + cRect.Height;

        if (relTop < viewTop)
        {
            _treeScrollController.JumpTo(0, Math.Max(0, relTop));
        }
        else if (relBottom > viewBottom)
        {
            _treeScrollController.JumpTo(0, Math.Max(0, relBottom - cRect.Height));
        }
    }

    private int FindVisibleRowIndex(string? value)
    {
        if (string.IsNullOrEmpty(value)) return -1;
        for (int i = 0; i < _visibleRows.Count; i++)
        {
            if (string.Equals(_visibleRows[i].Node.Value, value, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private void SetNodeExpanded(TreeSelectNode node, bool expanded)
    {
        var copy = new Dictionary<string, bool>(_expandedOverrides.Peek(), StringComparer.Ordinal)
        {
            [node.Value] = expanded,
        };
        _expandedOverrides.Value = copy;

        if (expanded &&
            node.HasChildren &&
            (node.Children is not { Count: > 0 }) &&
            !_loadedChildren.Peek().ContainsKey(node.Value) &&
            !_loadingNodes.Peek().Contains(node.Value) &&
            LoadChildrenAsync is not null)
        {
            StartLoadChildren(node);
        }
    }

    private void StartLoadChildren(TreeSelectNode node)
    {
        if (LoadChildrenAsync is not { } loader) return;
        if (_loadCts.Remove(node.Value, out var prev))
        {
            try { prev.Cancel(); }
            finally { prev.Dispose(); }
        }

        var cts = new CancellationTokenSource();
        _loadCts[node.Value] = cts;

        var errors = new Dictionary<string, string>(_loadErrors.Peek(), StringComparer.Ordinal);
        errors.Remove(node.Value);
        _loadErrors.Value = errors;

        var loading = new HashSet<string>(_loadingNodes.Peek(), StringComparer.Ordinal) { node.Value };
        _loadingNodes.Value = loading;

        _ = LoadChildrenCoreAsync(node, loader, cts);
    }

    private async Task LoadChildrenCoreAsync(
        TreeSelectNode node,
        Func<TreeSelectNode, CancellationToken, Task<IReadOnlyList<TreeSelectNode>>> loader,
        CancellationTokenSource cts)
    {
        try
        {
            var children = await loader(node, cts.Token).ConfigureAwait(true);
            if (!IsMounted || cts.IsCancellationRequested) return;

            var loaded = new Dictionary<string, IReadOnlyList<TreeSelectNode>>(_loadedChildren.Peek(), StringComparer.Ordinal)
            {
                [node.Value] = children ?? Array.Empty<TreeSelectNode>(),
            };
            _loadedChildren.Value = loaded;

            var loading = new HashSet<string>(_loadingNodes.Peek(), StringComparer.Ordinal);
            loading.Remove(node.Value);
            _loadingNodes.Value = loading;
        }
        catch (Exception ex)
        {
            if (!IsMounted || cts.IsCancellationRequested) return;
            var loading = new HashSet<string>(_loadingNodes.Peek(), StringComparer.Ordinal);
            loading.Remove(node.Value);
            _loadingNodes.Value = loading;

            var errors = new Dictionary<string, string>(_loadErrors.Peek(), StringComparer.Ordinal)
            {
                [node.Value] = ex.Message,
            };
            _loadErrors.Value = errors;
        }
        finally
        {
            if (_loadCts.TryGetValue(node.Value, out var current) && ReferenceEquals(current, cts))
            {
                _loadCts.Remove(node.Value);
            }
            cts.Dispose();
        }
    }

    private void ToggleMultipleNode(
        IReadOnlyList<TreeSelectNode> roots,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        TreeSelectNode target,
        HashSet<string> checkedLeaves,
        bool forceUncheck)
    {
        var nextLeaves = new HashSet<string>(checkedLeaves, StringComparer.Ordinal);
        var (wasChecked, _) = ComputeCheckState(target, loadedMap, checkedLeaves);
        bool shouldCheck = !forceUncheck && !wasChecked;

        if (shouldCheck)
        {
            CollectEnabledLeaves(target, loadedMap, nextLeaves);
        }
        else
        {
            RemoveEnabledLeaves(target, loadedMap, nextLeaves);
        }

        var reported = CollectReportedNodes(roots, loadedMap, nextLeaves, CheckStrategy);
        var nextValues = new string[reported.Count];
        for (int i = 0; i < reported.Count; i++)
        {
            nextValues[i] = reported[i].Value;
        }
        _multiValues.Set(nextValues);
    }

    private static Node BuildHighlightedLabel(string label, string query, string textClass)
    {
        if (query.Length == 0)
        {
            return new UIText(label) { Class = textClass };
        }

        int pos = label.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (pos < 0)
        {
            return new UIText(label) { Class = textClass };
        }

        var parts = new NodeList();
        int cursor = 0;
        while (pos >= 0)
        {
            if (pos > cursor)
            {
                parts.Add(new Span(label[cursor..pos]));
            }
            var mark = new MarkElement(label.Substring(pos, query.Length))
            {
                Class = "rounded-[2px] bg-accent-subtle px-0.5 font-semibold text-accent",
            };
            mark.Attributes["data-slot"] = "arc-tree-select-match";
            parts.Add(mark);
            cursor = pos + query.Length;
            pos = label.IndexOf(query, cursor, StringComparison.OrdinalIgnoreCase);
        }
        if (cursor < label.Length)
        {
            parts.Add(new Span(label[cursor..]));
        }

        return new Span { Class = textClass, Children = parts };
    }

    private static IReadOnlyList<TreeSelectNode> GetEffectiveChildren(
        TreeSelectNode node,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap)
    {
        if (node.Children is { Count: > 0 }) return node.Children;
        if (loadedMap.TryGetValue(node.Value, out var loaded)) return loaded;
        return Array.Empty<TreeSelectNode>();
    }

    private static string? FindFirstMatchingValue(
        IReadOnlyList<TreeSelectNode> nodes,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        string query)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            if (n.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                n.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return n.Value;
            }
            var children = GetEffectiveChildren(n, loadedMap);
            if (children.Count > 0)
            {
                var found = FindFirstMatchingValue(children, loadedMap, query);
                if (found is not null) return found;
            }
        }
        return null;
    }

    private static void IndexNodes(
        IReadOnlyList<TreeSelectNode> nodes,
        string prefix,
        string sep,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        Dictionary<string, TreeSelectNode> map,
        Dictionary<string, string> paths)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            string path = prefix.Length == 0 ? n.Label : prefix + sep + n.Label;
            map[n.Value] = n;
            paths[n.Value] = path;
            var children = GetEffectiveChildren(n, loadedMap);
            if (children.Count > 0)
            {
                IndexNodes(children, path, sep, loadedMap, map, paths);
            }
        }
    }

    private static bool SubtreeMatches(
        TreeSelectNode node,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        string query)
    {
        if (node.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            node.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        var children = GetEffectiveChildren(node, loadedMap);
        for (int i = 0; i < children.Count; i++)
        {
            if (SubtreeMatches(children[i], loadedMap, query)) return true;
        }
        return false;
    }

    private static void CollectEnabledLeaves(
        TreeSelectNode node,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> leaves)
    {
        var children = GetEffectiveChildren(node, loadedMap);
        if (children.Count == 0)
        {
            if (node.IsEnabled) leaves.Add(node.Value);
            return;
        }
        for (int i = 0; i < children.Count; i++)
        {
            CollectEnabledLeaves(children[i], loadedMap, leaves);
        }
    }

    private static void RemoveEnabledLeaves(
        TreeSelectNode node,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> leaves)
    {
        var children = GetEffectiveChildren(node, loadedMap);
        if (children.Count == 0)
        {
            if (node.IsEnabled) leaves.Remove(node.Value);
            return;
        }
        for (int i = 0; i < children.Count; i++)
        {
            RemoveEnabledLeaves(children[i], loadedMap, leaves);
        }
    }

    private static (bool Checked, bool Indeterminate) ComputeCheckState(
        TreeSelectNode node,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> checkedLeaves)
    {
        var children = GetEffectiveChildren(node, loadedMap);
        if (children.Count == 0)
        {
            return (checkedLeaves.Contains(node.Value), false);
        }

        int total = 0;
        int checkedCount = 0;
        bool anyIndeterminate = false;
        for (int i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var grand = GetEffectiveChildren(child, loadedMap);
            if (!child.IsEnabled && grand.Count == 0) continue;
            total++;
            var (c, ind) = ComputeCheckState(child, loadedMap, checkedLeaves);
            if (c) checkedCount++;
            if (ind) anyIndeterminate = true;
        }
        if (total == 0) return (checkedLeaves.Contains(node.Value), false);
        if (checkedCount == total && !anyIndeterminate) return (true, false);
        if (checkedCount > 0 || anyIndeterminate) return (false, true);
        return (false, false);
    }

    private static List<TreeSelectNode> CollectReportedNodes(
        IReadOnlyList<TreeSelectNode> nodes,
        Dictionary<string, IReadOnlyList<TreeSelectNode>> loadedMap,
        HashSet<string> checkedLeaves,
        TreeSelectCheckStrategy strategy)
    {
        var result = new List<TreeSelectNode>();
        void Visit(IReadOnlyList<TreeSelectNode> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var node = list[i];
                var children = GetEffectiveChildren(node, loadedMap);
                bool hasChildren = children.Count > 0;
                var (isChecked, _) = ComputeCheckState(node, loadedMap, checkedLeaves);
                if (!hasChildren)
                {
                    if (isChecked) result.Add(node);
                    continue;
                }

                if (strategy == TreeSelectCheckStrategy.Parents && isChecked)
                {
                    result.Add(node);
                    continue;
                }

                if (strategy == TreeSelectCheckStrategy.All && isChecked)
                {
                    result.Add(node);
                }
                Visit(children);
            }
        }
        Visit(nodes);
        return result;
    }

    private sealed record FlatTreeRow(
        TreeSelectNode Node,
        string? ParentValue,
        int Depth,
        bool HasChildren,
        bool IsExpanded,
        bool IsLazy,
        string? FirstChildValue);

    private sealed class MarkElement : ElementNode
    {
        public MarkElement(string text)
        {
            Children = [new UIText(text)];
        }

        protected override Element CreateElement() => new("mark");
    }

    private sealed class TreeValueListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly TreeValueListComparer Instance = new();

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
