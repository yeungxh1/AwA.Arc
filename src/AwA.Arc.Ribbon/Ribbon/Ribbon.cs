using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Office-style adaptive Ribbon component: optional <see cref="QuickAccessToolBar"/> (above or below),
/// optional Application/File button, tab strip with contextual tab groups and gliding active indicator,
/// progressive collapse layout engine (<see cref="RibbonResponsiveLayout"/>), minimize/expand toggle
/// (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.
/// </summary>
public sealed partial class Ribbon : Component
{
    private readonly ControllableState<int> _selectedIndex = new();
    private readonly ControllableState<bool> _isMinimized = new();
    private readonly ControllableState<RibbonQuickAccessPlacement> _qaPlacement = new();
    private readonly State<IReadOnlyList<string>?> _localPinnedIds = new((IReadOnlyList<string>?)null);
    private readonly State<bool> _minimizedFlyoutOpen = new(false);
    private readonly State<bool> _appMenuOpen = new(false);
    private readonly State<bool> _tabOverflowOpen = new(false);
    private readonly State<bool> _keyTipModeActive = new(false);
    private readonly State<string> _keyTipPrefix = new(string.Empty);
    private readonly State<bool> _keyTipTabScope = new(false);
    private readonly State<double> _measuredWidth = new(double.PositiveInfinity);
    private readonly State<double> _measuredTabStripWidth = new(double.PositiveInfinity);
    private readonly State<(float Left, float Width, bool Ready)> _indicator = new((0f, 0f, false));
    private readonly State<int> _tabDirection = new(0);
    private readonly Ref<Element> _indicatorRef = new();
    private readonly Dictionary<string, double> _measuredTabWidths = new(StringComparer.Ordinal);
    private float _appliedIndicatorLeft;
    private float _appliedIndicatorWidth;
    private float _lastStripWidth = float.NaN;
    private float _lastTabRelLeft = float.NaN;
    private float _lastTabWidth = float.NaN;
    private string? _lastMeasuredTabKey;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _tabStripRef = new();
    private readonly Ref<Element> _contentHostRef = new();
    private Dictionary<string, Ref<Element>>? _tabHeaderRefs;

    private string? _lastClickedTabId;
    private TimeSpan _lastClickTime;
    private bool _hasLastClickTime;
    private bool _suppressNextDoubleTap;

    /// <summary>Ordered tabs displayed in the ribbon.</summary>
    public IReadOnlyList<RibbonTab> Tabs { get; set; } = Array.Empty<RibbonTab>();

    /// <summary>Controlled selected tab index.</summary>
    public int? SelectedIndex { get; set; }

    /// <summary>Initial uncontrolled selected tab index (default <c>0</c>).</summary>
    public int DefaultSelectedIndex { get; set; }

    /// <summary>Optional controlled selected tab identifier (takes precedence over <see cref="SelectedIndex"/> when set).</summary>
    public string? SelectedTabId { get; set; }

    /// <summary>Invoked whenever the selected tab changes.</summary>
    public Action<RibbonSelectionChangedEventArgs>? OnSelectionChanged { get; set; }

    /// <summary>Invoked whenever the selected tab index changes.</summary>
    public Action<int>? OnSelectedIndexChange { get; set; }

    /// <summary>Invoked whenever any command across the ribbon, a collapsed group popup, or the Quick Access Toolbar runs.</summary>
    public Action<RibbonItemInvokedEventArgs>? OnItemInvoked { get; set; }

    /// <summary>Controlled minimized (collapsed to tab row) state.</summary>
    public bool? IsMinimized { get; set; }

    /// <summary>Initial uncontrolled minimized state (default <c>false</c>).</summary>
    public bool DefaultIsMinimized { get; set; }

    /// <summary>Invoked whenever <see cref="IsMinimized"/> changes.</summary>
    public Action<bool>? OnIsMinimizedChange { get; set; }

    /// <summary>Shows the integrated <see cref="QuickAccessToolBar"/> (default <c>true</c>).</summary>
    public bool ShowQuickAccessToolBar { get; set; } = true;

    /// <summary>Controlled placement of the <see cref="QuickAccessToolBar"/>.</summary>
    public RibbonQuickAccessPlacement? QuickAccessPlacement { get; set; }

    /// <summary>Initial uncontrolled placement of the <see cref="QuickAccessToolBar"/> (default <see cref="RibbonQuickAccessPlacement.Above"/>).</summary>
    public RibbonQuickAccessPlacement DefaultQuickAccessPlacement { get; set; } = RibbonQuickAccessPlacement.Above;

    /// <summary>Invoked when the user switches the Quick Access Toolbar between Above and Below the ribbon.</summary>
    public Action<RibbonQuickAccessPlacement>? OnQuickAccessPlacementChange { get; set; }

    /// <summary>Controlled list of command IDs pinned to the Quick Access Toolbar.</summary>
    public IReadOnlyList<string>? PinnedCommandIds { get; set; }

    /// <summary>Initial uncontrolled pinned command IDs.</summary>
    public IReadOnlyList<string>? DefaultPinnedCommandIds { get; set; }

    /// <summary>Invoked whenever commands are pinned or unpinned on the Quick Access Toolbar.</summary>
    public Action<IReadOnlyList<string>>? OnPinnedCommandIdsChange { get; set; }

    /// <summary>Optional always-visible commands rendered at the start of the Quick Access Toolbar.</summary>
    public IReadOnlyList<RibbonCommandItem>? QuickAccessStaticItems { get; set; }

    /// <summary>Optional label for the Application / File button at the start of the tab row (e.g. <c>"File"</c>).</summary>
    public string? ApplicationButtonLabel { get; set; }

    /// <summary>Optional Office-style KeyTip badge displayed on the Application / File button (e.g. <c>"F"</c>).</summary>
    public string? ApplicationButtonKeyTip { get; set; }

    /// <summary>Optional icon displayed inside the Application / File button.</summary>
    public SvgDocument? ApplicationButtonIcon { get; set; }

    /// <summary>Click handler invoked when the Application / File button is pressed.</summary>
    public Action? OnApplicationButtonClick { get; set; }

    /// <summary>Optional menu items opened in a dropdown when clicking the Application / File button.</summary>
    public IReadOnlyList<RibbonMenuItem>? ApplicationMenuItems { get; set; }

    /// <summary>Callback invoked when an entry in <see cref="ApplicationMenuItems"/> is selected.</summary>
    public Action<RibbonMenuItem>? OnApplicationMenuSelect { get; set; }

    /// <summary>Optional custom content placed at the start of the tab row (after the Application button).</summary>
    public Node? LeftContent { get; set; }

    /// <summary>Optional custom content placed at the trailing end of the tab row (before the minimize toggle).</summary>
    public Node? RightContent { get; set; }

    /// <summary>
    /// Optional explicit available width (in logical px) for the progressive collapse layout solver.
    /// When <c>null</c>, the ribbon measures its own mounted width via <see cref="Ref{Element}"/>.
    /// </summary>
    public double? AvailableWidth { get; set; }

    /// <summary>Spacing between adjacent groups in logical pixels (default <c>8</c>).</summary>
    public double GroupSpacing { get; set; } = RibbonLayoutMetrics.DefaultGroupSpacing;

    /// <summary>Optional custom layout metrics passed to <see cref="RibbonResponsiveLayout"/>.</summary>
    public RibbonLayoutMetrics? LayoutMetrics { get; set; }

    /// <summary>Shows Office-style <see cref="RibbonCommandItem.KeyTip"/> badges on commands when <c>true</c>.</summary>
    public bool ShowKeyTips { get; set; }

    /// <summary>True when interactive Alt KeyTip navigation mode is currently active.</summary>
    public bool IsKeyTipModeActive => _keyTipModeActive.Peek();

    /// <summary>Current accumulated KeyTip character prefix (uppercase).</summary>
    public string ActiveKeyTipPrefix => _keyTipPrefix.Peek();

    /// <summary>True when KeyTip mode has drilled into the active tab's command &amp; launcher scope.</summary>
    public bool IsKeyTipTabScoped => _keyTipTabScope.Peek();

    /// <summary>Enters interactive KeyTip navigation mode (equivalent to pressing <c>Alt</c>).</summary>
    public void EnterKeyTipMode()
    {
        _keyTipPrefix.Value = string.Empty;
        _keyTipTabScope.Value = false;
        _keyTipModeActive.Value = true;
    }

    /// <summary>Exits interactive KeyTip navigation mode and clears any partial prefix.</summary>
    public void ExitKeyTipMode()
    {
        if (_keyTipPrefix.Peek().Length > 0) _keyTipPrefix.Value = string.Empty;
        if (_keyTipTabScope.Peek()) _keyTipTabScope.Value = false;
        if (_keyTipModeActive.Peek()) _keyTipModeActive.Value = false;
    }

    /// <summary>
    /// Processes a single character key in KeyTip mode, performing prefix matching and multi-character dispatch.
    /// Returns <c>true</c> if the key matched an exact target or partial prefix.
    /// </summary>
    public bool ProcessKeyTipKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length != 1)
        {
            return false;
        }
        char ch = key[0];
        if (!char.IsLetterOrDigit(ch))
        {
            return false;
        }
        if (!_keyTipModeActive.Peek())
        {
            return false;
        }
        var tabs = Tabs ?? Array.Empty<RibbonTab>();
        int resolvedIndex = ResolveSelectedIndex(tabs);
        return DispatchKeyTipChar(char.ToUpperInvariant(ch), tabs, resolvedIndex);
    }

    /// <summary>Additional Tailwind classes merged onto the ribbon root.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the ribbon root.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _tabHeaderRefs?.Clear();
        _tabHeaderRefs = null;
        _measuredTabWidths.Clear();
    }

    private Ref<Element> GetTabHeaderRef(string tabKey)
    {
        _tabHeaderRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_tabHeaderRefs.TryGetValue(tabKey, out var r))
        {
            r = new Ref<Element>();
            _tabHeaderRefs[tabKey] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tabs = Tabs ?? Array.Empty<RibbonTab>();
        int resolvedIndex = ResolveSelectedIndex(tabs);
        RibbonTab? activeTab = resolvedIndex >= 0 && resolvedIndex < tabs.Count ? tabs[resolvedIndex] : null;
        string activeTabKey = activeTab is not null ? TabKeyOf(activeTab, resolvedIndex) : "";

        bool minimized = _isMinimized.Sync(IsMinimized, DefaultIsMinimized, OnIsMinimizedChange);
        bool flyoutOpen = minimized && _minimizedFlyoutOpen.Value && activeTab is not null;
        bool keyTipMode = _keyTipModeActive.Value;
        bool effectiveShowKeyTips = ShowKeyTips || keyTipMode;
        string keyTipPrefix = keyTipMode ? _keyTipPrefix.Value : string.Empty;
        bool keyTipTabScope = keyTipMode && _keyTipTabScope.Value;
        var qaPlacement = _qaPlacement.Sync(QuickAccessPlacement, DefaultQuickAccessPlacement, OnQuickAccessPlacementChange);
        IReadOnlyList<string> pinnedIds = ResolvePinnedIds();
        var catalog = CollectCommandCatalog(tabs);

        double effectiveWidth = AvailableWidth is { } explicitW && !double.IsNaN(explicitW)
            ? Math.Max(0.0, explicitW)
            : _measuredWidth.Value;
        double effectiveStripWidth = AvailableWidth is { } explicitStripW && !double.IsNaN(explicitStripW)
            ? ComputeEstimatedTabStripBudget(explicitStripW)
            : _measuredTabStripWidth.Value;

        RibbonResponsiveLayoutResult? activeLayout = activeTab is not null
            ? RibbonResponsiveLayout.Solve(activeTab.Groups, effectiveWidth, GroupSpacing, LayoutMetrics)
            : null;

        // Track width, tab-header widths for overflow dropdown, and gliding tab indicator via mounted Element refs after layout
        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;

                if (AvailableWidth is null && _rootRef.Current is { IsAttached: true } rootEl)
                {
                    var rect = rootEl.BoundingRect;
                    if (rect.IsFinite && rect.Width > 0f)
                    {
                        double contentW = Math.Max(0.0, rect.Width - 16.0);
                        double prevW = _measuredWidth.Peek();
                        if (double.IsInfinity(prevW) || Math.Abs(prevW - contentW) > 1.0)
                        {
                            _measuredWidth.Value = contentW;
                        }
                    }
                }

                if (_tabStripRef.Current is not { IsAttached: true } stripEl)
                {
                    return;
                }

                if (_tabHeaderRefs is not null)
                {
                    foreach (var kv in _tabHeaderRefs)
                    {
                        if (kv.Value.Current is { IsAttached: true } hEl && hEl.BoundingRect.IsFinite && hEl.BoundingRect.Width > 0f)
                        {
                            _measuredTabWidths[kv.Key] = hEl.BoundingRect.Width;
                        }
                    }
                }

                var stripRect = stripEl.BoundingRect;
                if (AvailableWidth is null && stripRect.IsFinite && stripRect.Width > 0f)
                {
                    double prevStripW = _measuredTabStripWidth.Peek();
                    if (double.IsInfinity(prevStripW) || Math.Abs(prevStripW - stripRect.Width) > 1.0)
                    {
                        _measuredTabStripWidth.Value = stripRect.Width;
                    }
                }

                bool showIndicator = !string.IsNullOrEmpty(activeTabKey) && (!minimized || flyoutOpen);
                if (!showIndicator || _tabHeaderRefs is null
                    || !_tabHeaderRefs.TryGetValue(activeTabKey, out var tabRef)
                    || tabRef.Current is not { IsAttached: true } tabEl)
                {
                    if (_indicator.Peek().Ready)
                    {
                        _indicator.Value = (0f, 0f, false);
                    }
                    return;
                }

                var tabRect = tabEl.BoundingRect;
                if (!stripRect.IsFinite || !tabRect.IsFinite || tabRect.Width <= 0f)
                {
                    return;
                }

                float relLeft = tabRect.Left - stripRect.Left;
                if (string.Equals(_lastMeasuredTabKey, activeTabKey, StringComparison.Ordinal)
                    && _indicator.Peek().Ready
                    && Math.Abs(_lastStripWidth - stripRect.Width) <= 0.25f
                    && Math.Abs(_lastTabRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastTabWidth - tabRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredTabKey = activeTabKey;
                _lastStripWidth = stripRect.Width;
                _lastTabRelLeft = relLeft;
                _lastTabWidth = tabRect.Width;

                float borderLeft = stripEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float inset = 8f;
                float left = relLeft - borderLeft + inset;
                float width = Math.Max(0f, tabRect.Width - inset * 2f);
                _appliedIndicatorLeft = left;
                _appliedIndicatorWidth = width;
                var prev = _indicator.Peek();
                if (prev.Ready && _indicatorRef.Current is { IsAttached: true } indEl)
                {
                    indEl.SetStyleOverrides([
                        new("transform", FormattableString.Invariant($"translateX({left:0.##}px)")),
                        new("width", FormattableString.Invariant($"{width:0.##}px")),
                    ]);
                    return;
                }
                if (!prev.Ready || Math.Abs(prev.Left - left) > 0.5f || Math.Abs(prev.Width - width) > 0.5f)
                {
                    _indicator.Value = (left, width, true);
                }
            }

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => Measure();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(Measure);
                Measure();
                return () => root.LayoutCompleted -= onLayout;
            }

            Measure();
            return null;
        }, activeTabKey, minimized, flyoutOpen, tabs.Count, AvailableWidth);

        var rootChildren = new NodeList(4);

        // 1. Optional QuickAccessToolBar ABOVE
        if (ShowQuickAccessToolBar && qaPlacement == RibbonQuickAccessPlacement.Above)
        {
            rootChildren.Add(BuildQuickAccessRow(catalog, pinnedIds, qaPlacement, isBelow: false));
        }

        // 2. Tab Row (Application/File button + LeftContent + Tabs with contextual banners + Overflow dropdown + RightContent + Minimize toggle)
        var tabRow = BuildTabRow(
            tabs,
            resolvedIndex,
            activeTab,
            minimized,
            flyoutOpen,
            effectiveStripWidth,
            effectiveShowKeyTips,
            keyTipPrefix,
            keyTipTabScope);

        if (minimized)
        {
            // Wrap tab row as anchor for minimized flyout popup
            var flyoutAttrs = ArcRibbonParts.AttributesFor(
                "arc-ribbon-minimized-flyout",
                "z-50 w-full min-w-[320px] rounded-b-panel border border-border bg-surface-raised px-2 py-1.5 shadow-floating outline-none arc-ribbon-flyout",
                null,
                null);
            flyoutAttrs["data-state"] = flyoutOpen ? "open" : "closed";

            string? flyoutWidthStyle = _rootRef.Current is { IsAttached: true } re && re.BoundingRect.Width > 0f
                ? FormattableString.Invariant($"width: {re.BoundingRect.Width:0.##}px;")
                : AvailableWidth is { } aw && aw > 0
                    ? FormattableString.Invariant($"width: {aw:0.##}px;")
                    : null;

            rootChildren.Add(new PopoverPrimitive.Root
            {
                Key = "ribbon-minimized-popover",
                Open = flyoutOpen,
                OnOpenChange = next =>
                {
                    _minimizedFlyoutOpen.Value = next;
                    if (!next)
                    {
                        FocusTabHeader(activeTabKey);
                    }
                },
                Children =
                [
                    new PopoverPrimitive.Anchor
                    {
                        AsChild = true,
                        Children = [tabRow],
                    },
                    new PopoverPrimitive.Portal
                    {
                        Children =
                        [
                            new PopoverPrimitive.Content
                            {
                                Side = Side.Bottom,
                                Align = PopperAlign.Start,
                                SideOffset = 2f,
                                CollisionPadding = 8f,
                                Attributes = flyoutAttrs,
                                Children =
                                [
                                    new Div
                                    {
                                        Style = flyoutWidthStyle,
                                        OnKeyDown = e =>
                                        {
                                            if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                                            {
                                                e.PreventDefault();
                                                _minimizedFlyoutOpen.Value = false;
                                                FocusTabHeader(activeTabKey);
                                            }
                                        },
                                        Children =
                                        [
                                            activeTab is not null && activeLayout is not null
                                                ? BuildGroupsSurface(
                                                    activeTab,
                                                    activeLayout,
                                                    pinnedIds,
                                                    isMinimizedFlyout: true,
                                                    showCommandKeyTips: effectiveShowKeyTips && (keyTipTabScope || !keyTipMode || ShowKeyTips),
                                                    keyTipPrefix: keyTipMode ? keyTipPrefix : null)
                                                : new Div { Class = "h-[96px]" },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            });
        }
        else
        {
            rootChildren.Add(tabRow);

            // 3. Expanded command surface
            var contentArea = new Div
            {
                Ref = _contentHostRef,
                Role = Role.TabPanel,
                Class = "relative flex min-h-[100px] w-full items-stretch overflow-x-auto border-t border-border-subtle bg-surface px-2 py-1",
                Children =
                [
                    activeTab is not null && activeLayout is not null
                        ? BuildGroupsSurface(
                            activeTab,
                            activeLayout,
                            pinnedIds,
                            isMinimizedFlyout: false,
                            showCommandKeyTips: effectiveShowKeyTips && (keyTipTabScope || !keyTipMode || ShowKeyTips),
                            keyTipPrefix: keyTipMode ? keyTipPrefix : null)
                        : new Div { Class = "h-[96px]" },
                ],
            };
            contentArea.Attributes["data-slot"] = "arc-ribbon-content";
            if (activeTab is not null)
            {
                contentArea.Attributes["data-active-tab"] = activeTab.Id;
                contentArea.Attributes["aria-label"] = activeTab.Header;
            }
            rootChildren.Add(contentArea);
        }

        // 4. Optional QuickAccessToolBar BELOW
        if (ShowQuickAccessToolBar && qaPlacement == RibbonQuickAccessPlacement.Below)
        {
            rootChildren.Add(BuildQuickAccessRow(catalog, pinnedIds, qaPlacement, isBelow: true));
        }

        var root = ArcRibbonParts.Style(
            new Div
            {
                Ref = _rootRef,
                Role = Role.Region,
                OnKeyDown = e => HandleRootKeyDown(e, tabs, resolvedIndex, minimized, flyoutOpen, activeTabKey),
                Children = rootChildren,
            },
            "arc-ribbon",
            "relative flex w-full flex-col rounded-panel border border-border bg-surface text-foreground shadow-resting select-none",
            Class,
            Rest);

        root.Attributes["aria-label"] = "Ribbon";
        root.Attributes["data-minimized"] = minimized ? "true" : "false";
        root.Attributes["data-state"] = flyoutOpen ? "open" : (minimized ? "minimized" : "expanded");
        root.Attributes["data-qat-placement"] = qaPlacement == RibbonQuickAccessPlacement.Below ? "below" : "above";
        root.Attributes["data-keytip-mode"] = keyTipMode ? "active" : "inactive";
        root.Attributes["data-keytip-scope"] = keyTipTabScope ? "tab" : "root";
        if (!string.IsNullOrEmpty(keyTipPrefix))
        {
            root.Attributes["data-keytip-prefix"] = keyTipPrefix;
        }
        if (activeTab is not null)
        {
            root.Attributes["data-selected-tab"] = activeTab.Id;
        }

        return root;
    }

    private Node BuildQuickAccessRow(
        IReadOnlyList<RibbonCommandItem> catalog,
        IReadOnlyList<string> pinnedIds,
        RibbonQuickAccessPlacement placement,
        bool isBelow)
    {
        var bar = new QuickAccessToolBar
        {
            Key = isBelow ? "ribbon-qat-below" : "ribbon-qat-above",
            PinnedCommandIds = pinnedIds,
            AvailableCommands = catalog,
            StaticItems = QuickAccessStaticItems ?? Array.Empty<RibbonCommandItem>(),
            Placement = placement,
            OnPinnedCommandIdsChange = UpdatePinnedIds,
            OnPlacementChange = next => _qaPlacement.Set(next),
            OnItemInvoked = args => OnItemInvoked?.Invoke(args),
        };

        var row = new Div
        {
            Class = isBelow
                ? "flex w-full items-center border-t border-border-subtle bg-surface-muted/40 px-1.5 py-0.5 rounded-b-panel"
                : "flex w-full items-center border-b border-border-subtle bg-surface-muted/40 px-1.5 py-0.5 rounded-t-panel",
            Children = [bar],
        };
        row.Attributes["data-slot"] = isBelow ? "arc-ribbon-qat-below" : "arc-ribbon-qat-above";
        return row;
    }

    private double ComputeEstimatedTabStripBudget(double ribbonWidth)
    {
        double budget = ribbonWidth - 48.0; // padding + minimize toggle
        if (HasApplicationButton())
        {
            string label = string.IsNullOrWhiteSpace(ApplicationButtonLabel) ? "File" : ApplicationButtonLabel!;
            budget -= Math.Max(48.0, label.Length * 7.2 + 28.0);
        }
        if (LeftContent is not null) budget -= 48.0;
        if (RightContent is not null) budget -= 48.0;
        return Math.Max(0.0, budget);
    }

    private bool HasApplicationButton()
        => !string.IsNullOrWhiteSpace(ApplicationButtonLabel)
           || ApplicationMenuItems is { Count: > 0 }
           || OnApplicationButtonClick is not null;

    private double EstimateTabHeaderWidth(RibbonTab tab, int index)
    {
        string key = TabKeyOf(tab, index);
        if (_measuredTabWidths.TryGetValue(key, out double measured) && measured > 0.0)
        {
            return measured;
        }
        int len = string.IsNullOrEmpty(tab.Header) ? 0 : tab.Header.Length;
        return Math.Max(48.0, len * 7.2 + 26.0);
    }

    private (List<int> VisibleIndices, List<int> OverflowIndices) PartitionTabsForWidth(
        IReadOnlyList<RibbonTab> tabs,
        int selectedIndex,
        double availableStripWidth)
    {
        var visible = new List<int>(tabs.Count);
        var overflow = new List<int>();

        var allVisible = new List<int>(tabs.Count);
        double totalWidth = 0.0;
        for (int i = 0; i < tabs.Count; i++)
        {
            if (!tabs[i].IsVisible) continue;
            allVisible.Add(i);
            totalWidth += EstimateTabHeaderWidth(tabs[i], i) + (allVisible.Count > 1 ? 2.0 : 0.0);
        }

        if (allVisible.Count == 0 || double.IsInfinity(availableStripWidth) || double.IsNaN(availableStripWidth) || totalWidth <= availableStripWidth)
        {
            return (allVisible, overflow);
        }

        const double OverflowButtonWidth = 34.0;
        double budget = Math.Max(0.0, availableStripWidth - OverflowButtonWidth);
        double used = 0.0;

        // First pass: greedily fit visible tabs left-to-right.
        for (int v = 0; v < allVisible.Count; v++)
        {
            int idx = allVisible[v];
            double w = EstimateTabHeaderWidth(tabs[idx], idx) + (visible.Count > 0 ? 2.0 : 0.0);
            if (visible.Count == 0 || used + w <= budget)
            {
                visible.Add(idx);
                used += w;
            }
            else
            {
                overflow.Add(idx);
            }
        }

        // Ensure the currently selected tab stays visible in the strip when possible.
        if (selectedIndex >= 0 && overflow.Contains(selectedIndex))
        {
            overflow.Remove(selectedIndex);
            double selW = EstimateTabHeaderWidth(tabs[selectedIndex], selectedIndex) + 2.0;
            while (visible.Count > 0 && used + selW > budget)
            {
                int displaced = visible[^1];
                visible.RemoveAt(visible.Count - 1);
                used -= EstimateTabHeaderWidth(tabs[displaced], displaced) + (visible.Count > 0 ? 2.0 : 0.0);
                overflow.Insert(0, displaced);
            }
            visible.Add(selectedIndex);
            visible.Sort();
        }

        return (visible, overflow);
    }

    private Node BuildTabRow(
        IReadOnlyList<RibbonTab> tabs,
        int selectedIndex,
        RibbonTab? activeTab,
        bool minimized,
        bool flyoutOpen,
        double availableStripWidth,
        bool showKeyTips,
        string keyTipPrefix,
        bool keyTipTabScope)
    {
        var (visibleIndices, overflowIndices) = PartitionTabsForWidth(tabs, selectedIndex, availableStripWidth);
        bool showRootKeyTips = showKeyTips && !keyTipTabScope;

        bool hasAnyContextual = false;
        for (int v = 0; v < visibleIndices.Count; v++)
        {
            if (tabs[visibleIndices[v]].IsContextual)
            {
                hasAnyContextual = true;
                break;
            }
        }

        var tabStripChildren = new NodeList(visibleIndices.Count + 2);

        // Group consecutive visible contextual tabs under shared contextual group header banners
        int vIdx = 0;
        while (vIdx < visibleIndices.Count)
        {
            int tabIdx = visibleIndices[vIdx];
            var tab = tabs[tabIdx];

            if (tab.IsContextual)
            {
                string ctxName = tab.ContextualGroup!;
                string? ctxAccent = tab.ContextualAccent;
                var groupButtons = new NodeList();

                while (vIdx < visibleIndices.Count
                    && tabs[visibleIndices[vIdx]].IsContextual
                    && string.Equals(tabs[visibleIndices[vIdx]].ContextualGroup, ctxName, StringComparison.Ordinal))
                {
                    int curIdx = visibleIndices[vIdx];
                    groupButtons.Add(BuildTabButton(tabs, curIdx, tabs[curIdx], curIdx == selectedIndex, minimized, flyoutOpen, showRootKeyTips, keyTipPrefix));
                    vIdx++;
                }

                string accentColor = string.IsNullOrWhiteSpace(ctxAccent) ? "var(--arc-accent)" : ctxAccent!;
                var banner = new Div
                {
                    Class = "flex h-[16px] items-center justify-center rounded-t-[4px] px-2 text-[10px] font-semibold tracking-wide text-accent-foreground",
                    Style = "background-color: " + accentColor + ";",
                    Children = [new UIText(ctxName) { Class = "truncate leading-none" }],
                };
                banner.Attributes["data-slot"] = "arc-ribbon-contextual-banner";

                var ctxContainer = new Div
                {
                    Key = "ctx-" + ctxName,
                    Class = "inline-flex flex-col items-stretch rounded-t-[5px] border-x border-t border-border-subtle/70 bg-surface-muted/40",
                    Style = "border-top-color: " + accentColor + ";",
                    Children =
                    [
                        banner,
                        new Div { Class = "inline-flex items-center gap-0.5 px-0.5", Children = groupButtons },
                    ],
                };
                ctxContainer.Attributes["data-slot"] = "arc-ribbon-contextual-group";
                ctxContainer.Attributes["data-contextual-group"] = ctxName;
                tabStripChildren.Add(ctxContainer);
            }
            else
            {
                var btn = BuildTabButton(tabs, tabIdx, tab, tabIdx == selectedIndex, minimized, flyoutOpen, showRootKeyTips, keyTipPrefix);
                if (hasAnyContextual)
                {
                    tabStripChildren.Add(new Div
                    {
                        Key = "wrap-" + TabKeyOf(tab, tabIdx),
                        Class = "inline-flex flex-col justify-end self-end",
                        Children = [btn],
                    });
                }
                else
                {
                    tabStripChildren.Add(btn);
                }
                vIdx++;
            }
        }

        // Gliding active tab underline indicator
        var indicator = _indicator.Value;
        if (indicator.Ready && activeTab is not null && (!minimized || flyoutOpen))
        {
            float indLeft = _appliedIndicatorWidth > 0f ? _appliedIndicatorLeft : indicator.Left;
            float indWidth = _appliedIndicatorWidth > 0f ? _appliedIndicatorWidth : indicator.Width;
            string indicatorStyle = string.Concat(
                "transform: translateX(",
                indLeft.ToString("0.##", CultureInfo.InvariantCulture),
                "px); width: ",
                indWidth.ToString("0.##", CultureInfo.InvariantCulture),
                "px;",
                !string.IsNullOrWhiteSpace(activeTab.ContextualAccent)
                    ? " background-color: " + activeTab.ContextualAccent + ";"
                    : "");

            var indicatorEl = new Span
            {
                Key = "__arc-ribbon-indicator",
                Ref = _indicatorRef,
                Class = "pointer-events-none absolute bottom-0 left-0 z-10 h-[2px] rounded-pill bg-accent arc-ribbon-indicator",
                Style = indicatorStyle,
            };
            indicatorEl.Attributes["aria-hidden"] = "true";
            indicatorEl.Attributes["data-slot"] = "arc-ribbon-indicator";
            tabStripChildren.Add(indicatorEl);
        }

        var tabStrip = new Div
        {
            Ref = _tabStripRef,
            Role = Role.TabList,
            Class = overflowIndices.Count > 0
                ? "relative inline-flex flex-1 min-w-0 items-end gap-0.5 overflow-hidden"
                : "relative inline-flex flex-1 min-w-0 items-end gap-0.5 overflow-x-auto",
            Children = tabStripChildren,
        };
        tabStrip.Attributes["aria-label"] = "Ribbon Tabs";
        tabStrip.Attributes["aria-orientation"] = "horizontal";
        tabStrip.Attributes["data-slot"] = "arc-ribbon-tab-strip";

        var rowChildren = new NodeList(6);

        if (HasApplicationButton())
        {
            rowChildren.Add(BuildApplicationButton(showRootKeyTips, keyTipPrefix));
        }

        if (LeftContent is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "inline-flex shrink-0 items-center self-end pb-1",
                Children = [LeftContent],
            });
        }

        rowChildren.Add(tabStrip);

        if (overflowIndices.Count > 0)
        {
            rowChildren.Add(BuildTabOverflowDropdown(tabs, overflowIndices, selectedIndex, minimized));
        }

        if (RightContent is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "inline-flex shrink-0 items-center self-end pb-1",
                Children = [RightContent],
            });
        }

        rowChildren.Add(BuildMinimizeToggleButton(minimized));

        var tabRow = new Div
        {
            Class = "flex w-full items-end gap-1.5 bg-surface px-2 pt-1",
            Children = rowChildren,
        };
        tabRow.Attributes["data-slot"] = "arc-ribbon-tab-row";
        return tabRow;
    }

    private Node BuildTabOverflowDropdown(
        IReadOnlyList<RibbonTab> tabs,
        List<int> overflowIndices,
        int selectedIndex,
        bool minimized)
    {
        bool open = _tabOverflowOpen.Value;

        var triggerBtn = new UIButton
        {
            Class = ArcRibbonParts.Cn(
                "mb-1 inline-flex size-[26px] shrink-0 items-center justify-center rounded-control border border-transparent bg-transparent text-secondary hover:border-border-subtle hover:bg-surface-muted hover:text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
                open ? "border-border bg-surface-muted text-foreground" : null),
            Children = [ArcRibbonParts.Glyph(ArcIcons.Ellipsis, "size-4 pointer-events-none")],
        };
        triggerBtn.Attributes["type"] = "button";
        triggerBtn.Attributes["aria-label"] = "More tabs";
        triggerBtn.Attributes["aria-haspopup"] = "menu";
        triggerBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        triggerBtn.Attributes["data-slot"] = "arc-ribbon-tab-overflow-button";
        triggerBtn.Attributes["data-overflow-count"] = overflowIndices.Count.ToString(CultureInfo.InvariantCulture);

        var menuItems = new NodeList(overflowIndices.Count);
        for (int i = 0; i < overflowIndices.Count; i++)
        {
            int tabIdx = overflowIndices[i];
            var tab = tabs[tabIdx];
            bool isSelected = tabIdx == selectedIndex;
            bool disabled = !tab.CanSelect;

            var rowChildren = new NodeList(3);
            rowChildren.Add(isSelected
                ? ArcRibbonParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent pointer-events-none")
                : new Span { Class = "size-3.5 shrink-0" });
            rowChildren.Add(new UIText(tab.Header) { Class = "flex-1 truncate text-left text-xs font-medium" });
            if (!string.IsNullOrWhiteSpace(tab.KeyTip))
            {
                rowChildren.Add(new Span(tab.KeyTip.Trim().ToUpperInvariant())
                {
                    Class = "ml-2 shrink-0 rounded-[3px] border border-border bg-surface-muted px-1 py-px text-[9px] font-semibold text-muted",
                });
            }

            var itemBtn = new UIButton
            {
                Key = "ov-" + TabKeyOf(tab, tabIdx),
                Role = Role.MenuItem,
                Disabled = disabled,
                Class = ArcRibbonParts.MenuItemBaseClass,
                OnClick = e =>
                {
                    if (disabled || e.DefaultPrevented) return;
                    _tabOverflowOpen.Value = false;
                    SelectTab(tabs, tabIdx);
                    if (minimized)
                    {
                        _minimizedFlyoutOpen.Value = true;
                    }
                },
                Children = rowChildren,
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["data-slot"] = "arc-ribbon-tab-overflow-item";
            itemBtn.Attributes["data-tab-id"] = tab.Id;
            if (isSelected) itemBtn.Attributes["data-checked"] = "true";
            menuItems.Add(itemBtn);
        }

        var menuAttrs = ArcRibbonParts.AttributesFor(
            "arc-ribbon-tab-overflow-menu",
            ArcRibbonParts.MenuSurfaceClass,
            null,
            null);
        menuAttrs["role"] = "menu";

        return new PopoverPrimitive.Root
        {
            Key = "ribbon-tab-overflow-root",
            Open = open,
            OnOpenChange = next => _tabOverflowOpen.Value = next,
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    AsChild = true,
                    Children = [ArcRibbonParts.WrapTooltip(triggerBtn, "More tabs")],
                },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.End,
                            SideOffset = 4f,
                            CollisionPadding = 10f,
                            Attributes = menuAttrs,
                            Children = [new Div { Class = "flex flex-col gap-0.5", Children = menuItems }],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildApplicationButton(bool showKeyTips, string keyTipPrefix)
    {
        string label = string.IsNullOrWhiteSpace(ApplicationButtonLabel) ? "File" : ApplicationButtonLabel!;
        var items = ApplicationMenuItems;
        bool hasMenu = items is { Count: > 0 };
        bool open = _appMenuOpen.Value && hasMenu;

        var btnChildren = new NodeList(3);
        if (ApplicationButtonIcon is not null)
        {
            btnChildren.Add(ArcRibbonParts.Glyph(ApplicationButtonIcon, "size-3.5 shrink-0 pointer-events-none"));
        }
        btnChildren.Add(new UIText(label) { Class = "text-xs font-semibold leading-none" });
        if (showKeyTips && ArcRibbonParts.ShouldShowKeyTip(ApplicationButtonKeyTip, keyTipPrefix))
        {
            btnChildren.Add(ArcRibbonParts.BuildKeyTipBadge(ApplicationButtonKeyTip!, keyTipPrefix));
        }

        var appBtn = new UIButton
        {
            Class = "relative mb-1 inline-flex h-[26px] shrink-0 items-center gap-1.5 rounded-control border-0 bg-accent px-3 text-accent-foreground hover:bg-accent-strong transition-colors outline-none select-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                OnApplicationButtonClick?.Invoke();
            },
            Children = btnChildren,
        };
        appBtn.Attributes["type"] = "button";
        appBtn.Attributes["data-slot"] = "arc-ribbon-app-button";
        if (!string.IsNullOrEmpty(ApplicationButtonKeyTip))
        {
            appBtn.Attributes["data-keytip"] = ApplicationButtonKeyTip;
        }

        if (!hasMenu)
        {
            return appBtn;
        }

        appBtn.Attributes["aria-haspopup"] = "menu";
        appBtn.Attributes["aria-expanded"] = open ? "true" : "false";

        var itemNodes = ArcRibbonParts.BuildMenuItemNodes(
            items!,
            selected =>
            {
                _appMenuOpen.Value = false;
                OnApplicationMenuSelect?.Invoke(selected);
                OnItemInvoked?.Invoke(new RibbonItemInvokedEventArgs(
                    itemId: selected.Id,
                    label: selected.Label,
                    menuItem: selected,
                    source: "application-menu"));
            });

        var menuAttrs = ArcRibbonParts.AttributesFor(
            "arc-ribbon-app-menu",
            ArcRibbonParts.MenuSurfaceClass,
            null,
            null);
        menuAttrs["role"] = "menu";

        return new PopoverPrimitive.Root
        {
            Key = "ribbon-app-menu-root",
            Open = open,
            OnOpenChange = next => _appMenuOpen.Value = next,
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    AsChild = true,
                    Children = [appBtn],
                },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 4f,
                            CollisionPadding = 10f,
                            Attributes = menuAttrs,
                            Children = [new Div { Class = "flex flex-col gap-0.5", Children = itemNodes }],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildTabButton(
        IReadOnlyList<RibbonTab> tabs,
        int index,
        RibbonTab tab,
        bool isSelected,
        bool minimized,
        bool flyoutOpen,
        bool showKeyTips,
        string keyTipPrefix)
    {
        string tabKey = TabKeyOf(tab, index);
        var headerRef = GetTabHeaderRef(tabKey);
        bool visuallyActive = isSelected && (!minimized || flyoutOpen);

        var tabChildren = new NodeList(2)
        {
            new UIText(tab.Header) { Class = "whitespace-nowrap leading-none" },
        };
        if (showKeyTips && ArcRibbonParts.ShouldShowKeyTip(tab.KeyTip, keyTipPrefix))
        {
            tabChildren.Add(ArcRibbonParts.BuildKeyTipBadge(tab.KeyTip!, keyTipPrefix));
        }

        var tabBtn = new UIButton
        {
            Key = tabKey,
            Ref = headerRef,
            Role = Role.Tab,
            Disabled = !tab.IsEnabled,
            TabIndex = isSelected ? 0 : -1,
            Class = ArcRibbonParts.Cn(
                "relative inline-flex h-[30px] shrink-0 items-center justify-center rounded-t-control border-0 bg-transparent px-3 text-xs font-medium transition-colors outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40",
                visuallyActive
                    ? "font-semibold text-foreground"
                    : "text-secondary hover:bg-surface-muted/70 hover:text-foreground"),
            OnClick = e =>
            {
                if (!tab.CanSelect || e.DefaultPrevented) return;
                HandleTabClick(tabs, index, tab, isSelected, minimized, flyoutOpen);
            },
            OnDoubleTap = e =>
            {
                if (!tab.CanSelect || e.DefaultPrevented) return;
                if (_suppressNextDoubleTap)
                {
                    _suppressNextDoubleTap = false;
                    return;
                }
                ToggleMinimized(minimized);
            },
            OnKeyDown = e => HandleTabHeaderKeyDown(e, tabs, index, minimized),
            Children = tabChildren,
        };

        tabBtn.Attributes["type"] = "button";
        tabBtn.Attributes["aria-selected"] = visuallyActive ? "true" : "false";
        tabBtn.Attributes["data-slot"] = "arc-ribbon-tab";
        tabBtn.Attributes["data-tab-id"] = tab.Id;
        tabBtn.Attributes["data-state"] = visuallyActive ? "active" : "inactive";
        if (!string.IsNullOrEmpty(tab.KeyTip))
        {
            tabBtn.Attributes["data-keytip"] = tab.KeyTip;
        }
        if (tab.IsContextual)
        {
            tabBtn.Attributes["data-contextual"] = "true";
        }

        return tabBtn;
    }

    private Node BuildMinimizeToggleButton(bool minimized)
    {
        string label = minimized ? "Expand the Ribbon" : "Collapse the Ribbon";
        var btn = new UIButton
        {
            Class = "mb-1 inline-flex size-[26px] shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                ToggleMinimized(minimized);
            },
            Children =
            [
                ArcRibbonParts.Glyph(
                    minimized ? ArcIcons.ChevronDown : ArcIcons.ChevronUp,
                    "size-4 pointer-events-none"),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["data-slot"] = "arc-ribbon-minimize-button";
        btn.Attributes["data-minimized"] = minimized ? "true" : "false";

        return ArcRibbonParts.WrapTooltip(btn, label + " (Ctrl+F1)");
    }

    private Node BuildGroupsSurface(
        RibbonTab tab,
        RibbonResponsiveLayoutResult layout,
        IReadOnlyList<string> pinnedIds,
        bool isMinimizedFlyout,
        bool showCommandKeyTips,
        string? keyTipPrefix)
    {
        var groups = tab.Groups ?? Array.Empty<RibbonGroup>();
        var groupNodes = new NodeList(groups.Count);

        for (int i = 0; i < groups.Count; i++)
        {
            var g = groups[i];
            var assignedVariant = i < layout.Assignments.Count
                ? layout.Assignments[i].Variant
                : RibbonGroupVariant.Large;
            bool isLast = i == groups.Count - 1;

            groupNodes.Add(new RibbonGroup
            {
                Key = string.IsNullOrEmpty(g.Id) ? "grp-" + i.ToString(CultureInfo.InvariantCulture) : g.Id,
                Id = g.Id,
                Header = g.Header,
                Icon = g.Icon,
                CollapsePriority = g.CollapsePriority,
                CanCollapse = g.CanCollapse,
                DialogLauncherCallback = g.DialogLauncherCallback,
                DialogLauncherKeyTip = g.DialogLauncherKeyTip,
                Items = g.Items,
                Variant = assignedVariant,
                ShowKeyTips = showCommandKeyTips,
                KeyTipPrefix = keyTipPrefix,
                ShowTrailingDivider = !isLast,
                LayoutMetrics = LayoutMetrics,
                IsPinnedToQuickAccess = key => QuickAccessToolBar.IsPinned(pinnedIds, key),
                OnToggleQuickAccessPin = key =>
                {
                    var next = QuickAccessToolBar.TogglePinnedCommand(PeekPinnedIds(), key);
                    UpdatePinnedIds(next);
                },
                OnItemInvoked = args =>
                {
                    if (isMinimizedFlyout && args.Command?.Kind != RibbonCommandKind.Toggle)
                    {
                        _minimizedFlyoutOpen.Value = false;
                    }
                    OnItemInvoked?.Invoke(args);
                },
            });
        }

        int dir = _tabDirection.Value;
        string animClass = !isMinimizedFlyout && dir != 0
            ? (dir > 0 ? "arc-ribbon-tab-next" : "arc-ribbon-tab-prev")
            : "";

        var panel = new Div
        {
            Key = "panel-" + tab.Id,
            Class = ArcRibbonParts.Cn("flex min-h-[96px] items-stretch", animClass),
            Style = FormattableString.Invariant($"gap: {Math.Max(0.0, GroupSpacing):0.##}px;"),
            Children = groupNodes,
        };
        panel.Attributes["data-slot"] = "arc-ribbon-groups";
        return panel;
    }

    private void HandleTabClick(
        IReadOnlyList<RibbonTab> tabs,
        int index,
        RibbonTab tab,
        bool wasSelected,
        bool minimized,
        bool flyoutOpen)
    {
        string tabKey = TabKeyOf(tab, index);

        // Rapid double-click detection fallback (in case synthetic clicks are dispatched without DoubleTap gesture)
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastClickTime
                && string.Equals(_lastClickedTabId, tabKey, StringComparison.Ordinal)
                && (now - _lastClickTime) <= TimeSpan.FromMilliseconds(350))
            {
                _hasLastClickTime = false;
                _lastClickedTabId = null;
                _suppressNextDoubleTap = true;
                SelectTab(tabs, index);
                ToggleMinimized(minimized);
                return;
            }

            _lastClickedTabId = tabKey;
            _lastClickTime = now;
            _hasLastClickTime = true;
        }

        SelectTab(tabs, index);

        if (minimized)
        {
            _minimizedFlyoutOpen.Value = !(wasSelected && flyoutOpen);
        }
    }

    private void HandleTabHeaderKeyDown(KeyEvent e, IReadOnlyList<RibbonTab> tabs, int currentIndex, bool minimized)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None)
        {
            return;
        }

        int target = e.Key switch
        {
            "ArrowLeft" => FindNextSelectableTab(tabs, currentIndex, -1),
            "ArrowRight" => FindNextSelectableTab(tabs, currentIndex, 1),
            "Home" => FindNextSelectableTab(tabs, -1, 1),
            "End" => FindNextSelectableTab(tabs, tabs.Count, -1),
            _ => -2,
        };

        if (target != -2)
        {
            e.PreventDefault();
            if (target >= 0)
            {
                SelectTab(tabs, target);
                FocusTabHeader(TabKeyOf(tabs[target], target));
            }
            return;
        }

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (minimized)
                {
                    _minimizedFlyoutOpen.Value = true;
                }
                else
                {
                    FocusFirstCommand(_contentHostRef.Current);
                }
                break;

            case "Enter":
            case " ":
                if (minimized)
                {
                    e.PreventDefault();
                    _minimizedFlyoutOpen.Value = true;
                }
                break;

            case "Escape":
                if (minimized && _minimizedFlyoutOpen.Peek())
                {
                    e.PreventDefault();
                    _minimizedFlyoutOpen.Value = false;
                }
                break;
        }
    }

    private void HandleRootKeyDown(
        KeyEvent e,
        IReadOnlyList<RibbonTab> tabs,
        int selectedIndex,
        bool minimized,
        bool flyoutOpen,
        string activeTabKey)
    {
        if (e.DefaultPrevented)
        {
            return;
        }

        // Ctrl+F1 toggles minimized ribbon
        if (string.Equals(e.Key, "F1", StringComparison.OrdinalIgnoreCase)
            && (e.Modifiers & KeyModifiers.Control) != 0)
        {
            e.PreventDefault();
            ToggleMinimized(minimized);
            return;
        }

        // Standalone Alt toggles interactive KeyTip mode
        bool isAltKey = string.Equals(e.Key, "Alt", StringComparison.OrdinalIgnoreCase)
            || string.Equals(e.Key, "AltLeft", StringComparison.OrdinalIgnoreCase)
            || string.Equals(e.Key, "AltRight", StringComparison.OrdinalIgnoreCase);
        if (isAltKey && (e.Modifiers & ~KeyModifiers.Alt) == KeyModifiers.None)
        {
            e.PreventDefault();
            if (_keyTipModeActive.Peek())
            {
                ExitKeyTipMode();
            }
            else
            {
                EnterKeyTipMode();
            }
            return;
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (_keyTipModeActive.Peek())
            {
                e.PreventDefault();
                string prefix = _keyTipPrefix.Peek();
                if (prefix.Length > 0)
                {
                    _keyTipPrefix.Value = prefix.Substring(0, prefix.Length - 1);
                }
                else if (_keyTipTabScope.Peek())
                {
                    _keyTipTabScope.Value = false;
                }
                else
                {
                    ExitKeyTipMode();
                    FocusTabHeader(activeTabKey);
                }
                return;
            }
            if (flyoutOpen)
            {
                e.PreventDefault();
                _minimizedFlyoutOpen.Value = false;
            }
            FocusTabHeader(activeTabKey);
            return;
        }

        // KeyTip multi-character sequence dispatch while KeyTip mode is active
        if (_keyTipModeActive.Peek()
            && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) == 0
            && e.Key is { Length: 1 } keyText
            && char.IsLetterOrDigit(keyText[0]))
        {
            e.PreventDefault();
            DispatchKeyTipChar(char.ToUpperInvariant(keyText[0]), tabs, selectedIndex);
            return;
        }

        // Up/Down arrow roving between stacked Small/Medium buttons within a column
        if (e.Modifiers == KeyModifiers.None
            && (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)
                || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
            && _contentHostRef.Current is { IsAttached: true } vertHost
            && e.Target is { } vertTarget
            && vertHost.IsInclusiveAncestorOf(vertTarget))
        {
            var columnEl = FindAncestorColumn(vertTarget, vertHost);
            if (columnEl is not null)
            {
                var colCommands = new List<Element>();
                CollectFocusableCommands(columnEl, colCommands);
                int cur = colCommands.IndexOf(vertTarget);
                if (cur >= 0 && colCommands.Count > 1)
                {
                    e.PreventDefault();
                    int step = string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ? 1 : -1;
                    int next = ((cur + step) % colCommands.Count + colCommands.Count) % colCommands.Count;
                    colCommands[next].Focus();
                    return;
                }
            }
        }

        // Left/Right arrow roving between enabled commands inside the expanded command surface
        if (e.Modifiers == KeyModifiers.None
            && (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal)
                || string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
            && _contentHostRef.Current is { IsAttached: true } host
            && e.Target is { } target
            && host.IsInclusiveAncestorOf(target))
        {
            var commands = new List<Element>();
            CollectFocusableCommands(host, commands);
            int cur = commands.IndexOf(target);
            if (cur >= 0 && commands.Count > 1)
            {
                e.PreventDefault();
                int step = string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) ? 1 : -1;
                int next = ((cur + step) % commands.Count + commands.Count) % commands.Count;
                commands[next].Focus();
            }
        }
    }

    private static Element? FindAncestorColumn(Element start, Element boundary)
    {
        Element? cur = start.Parent;
        while (cur is not null && !ReferenceEquals(cur, boundary))
        {
            if (string.Equals(cur.GetAttribute("data-slot"), "arc-ribbon-column", StringComparison.Ordinal))
            {
                return cur;
            }
            cur = cur.Parent;
        }
        return null;
    }

    private bool DispatchKeyTipChar(char ch, IReadOnlyList<RibbonTab> tabs, int selectedIndex)
    {
        string nextPrefix = _keyTipPrefix.Peek() + ch;
        bool inTabScope = _keyTipTabScope.Peek();

        var rootCandidates = new List<KeyTipTarget>();
        var commandCandidates = new List<KeyTipTarget>();

        if (!inTabScope)
        {
            if (HasApplicationButton() && !string.IsNullOrWhiteSpace(ApplicationButtonKeyTip))
            {
                rootCandidates.Add(KeyTipTarget.ForApp(ApplicationButtonKeyTip.Trim().ToUpperInvariant()));
            }
            for (int i = 0; i < tabs.Count; i++)
            {
                var tab = tabs[i];
                if (tab.CanSelect && !string.IsNullOrWhiteSpace(tab.KeyTip))
                {
                    rootCandidates.Add(KeyTipTarget.ForTab(tab.KeyTip.Trim().ToUpperInvariant(), i));
                }
            }
        }

        if (selectedIndex >= 0 && selectedIndex < tabs.Count && tabs[selectedIndex].Groups is { } activeGroups)
        {
            for (int g = 0; g < activeGroups.Count; g++)
            {
                var grp = activeGroups[g];
                if (grp.DialogLauncherCallback is not null && !string.IsNullOrWhiteSpace(grp.DialogLauncherKeyTip))
                {
                    commandCandidates.Add(KeyTipTarget.ForLauncher(grp.DialogLauncherKeyTip.Trim().ToUpperInvariant(), grp));
                }
                if (grp.Items is null) continue;
                for (int i = 0; i < grp.Items.Count; i++)
                {
                    var item = grp.Items[i];
                    if (item.IsVisible && item.IsEnabled && item.Kind != RibbonCommandKind.Separator
                        && !string.IsNullOrWhiteSpace(item.KeyTip))
                    {
                        commandCandidates.Add(KeyTipTarget.ForCommand(item.KeyTip.Trim().ToUpperInvariant(), item));
                    }
                }
            }
        }

        bool hasRootExact = TryFindExact(rootCandidates, nextPrefix, out var rootExact);
        bool hasRootLonger = HasStrictPrefix(rootCandidates, nextPrefix);
        bool hasCmdExact = TryFindExact(commandCandidates, nextPrefix, out var cmdExact);
        bool hasCmdLonger = HasStrictPrefix(commandCandidates, nextPrefix);

        // If any longer prefix match exists in the active scope, accumulate and wait for the next key.
        if (hasRootLonger || (inTabScope && hasCmdLonger) || (!hasRootExact && hasCmdLonger))
        {
            _keyTipPrefix.Value = nextPrefix;
            return true;
        }

        if (hasRootExact)
        {
            InvokeKeyTipTarget(rootExact, tabs);
            return true;
        }

        if (hasCmdExact)
        {
            InvokeKeyTipTarget(cmdExact, tabs);
            return true;
        }

        return false;
    }

    private void InvokeKeyTipTarget(KeyTipTarget target, IReadOnlyList<RibbonTab> tabs)
    {
        switch (target.Kind)
        {
            case KeyTipTargetKind.ApplicationButton:
                ExitKeyTipMode();
                if (ApplicationMenuItems is { Count: > 0 })
                {
                    _appMenuOpen.Value = true;
                }
                OnApplicationButtonClick?.Invoke();
                break;

            case KeyTipTargetKind.Tab:
                SelectTab(tabs, target.TabIndex);
                _keyTipPrefix.Value = string.Empty;
                _keyTipTabScope.Value = true;
                if (target.TabIndex >= 0 && target.TabIndex < tabs.Count)
                {
                    FocusTabHeader(TabKeyOf(tabs[target.TabIndex], target.TabIndex));
                }
                break;

            case KeyTipTargetKind.DialogLauncher:
                ExitKeyTipMode();
                target.Group?.DialogLauncherCallback?.Invoke();
                break;

            case KeyTipTargetKind.Command:
                ExitKeyTipMode();
                if (target.Command is { } cmd)
                {
                    if (cmd.Kind == RibbonCommandKind.Toggle)
                    {
                        cmd.ChangeChecked(!cmd.IsChecked);
                    }
                    cmd.OnClick?.Invoke();
                    OnItemInvoked?.Invoke(new RibbonItemInvokedEventArgs(
                        itemId: cmd.Id,
                        label: cmd.Label,
                        command: cmd,
                        source: "keytip"));
                }
                break;
        }
    }

    private static bool TryFindExact(List<KeyTipTarget> targets, string keyTip, out KeyTipTarget match)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            if (string.Equals(targets[i].KeyTip, keyTip, StringComparison.OrdinalIgnoreCase))
            {
                match = targets[i];
                return true;
            }
        }
        match = default;
        return false;
    }

    private static bool HasStrictPrefix(List<KeyTipTarget> targets, string prefix)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            string kt = targets[i].KeyTip;
            if (kt.Length > prefix.Length && kt.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private enum KeyTipTargetKind
    {
        ApplicationButton,
        Tab,
        DialogLauncher,
        Command,
    }

    private readonly record struct KeyTipTarget(
        KeyTipTargetKind Kind,
        string KeyTip,
        int TabIndex = -1,
        RibbonGroup? Group = null,
        RibbonCommandItem? Command = null)
    {
        public static KeyTipTarget ForApp(string keyTip) => new(KeyTipTargetKind.ApplicationButton, keyTip);
        public static KeyTipTarget ForTab(string keyTip, int tabIndex) => new(KeyTipTargetKind.Tab, keyTip, TabIndex: tabIndex);
        public static KeyTipTarget ForLauncher(string keyTip, RibbonGroup group) => new(KeyTipTargetKind.DialogLauncher, keyTip, Group: group);
        public static KeyTipTarget ForCommand(string keyTip, RibbonCommandItem command) => new(KeyTipTargetKind.Command, keyTip, Command: command);
    }

    private static void FocusFirstCommand(Element? root)
    {
        if (root is null) return;
        var commands = new List<Element>();
        CollectFocusableCommands(root, commands);
        if (commands.Count > 0)
        {
            commands[0].Focus();
        }
    }

    private static void CollectFocusableCommands(Element root, List<Element> list)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            var child = root.Children[i];
            if (string.Equals(child.Tag, "button", StringComparison.OrdinalIgnoreCase) && !child.IsDisabled)
            {
                list.Add(child);
                continue;
            }
            CollectFocusableCommands(child, list);
        }
    }

    private void ToggleMinimized(bool currentMinimized)
    {
        bool next = !currentMinimized;
        _isMinimized.Set(next);
        if (!next)
        {
            _minimizedFlyoutOpen.Value = false;
        }
    }

    private void SelectTab(IReadOnlyList<RibbonTab> tabs, int newIndex)
    {
        if (newIndex < 0 || newIndex >= tabs.Count || !tabs[newIndex].CanSelect)
        {
            return;
        }

        int oldIndex = ResolveSelectedIndex(tabs);
        if (oldIndex == newIndex)
        {
            return;
        }

        var oldTab = oldIndex >= 0 && oldIndex < tabs.Count ? tabs[oldIndex] : null;
        var newTab = tabs[newIndex];

        _tabDirection.Value = oldIndex < 0 ? 0 : Math.Sign(newIndex - oldIndex);
        _selectedIndex.Set(newIndex);
        OnSelectionChanged?.Invoke(new RibbonSelectionChangedEventArgs(oldIndex, newIndex, oldTab, newTab));
    }

    private int ResolveSelectedIndex(IReadOnlyList<RibbonTab> tabs)
    {
        if (tabs.Count == 0)
        {
            return -1;
        }

        if (!string.IsNullOrEmpty(SelectedTabId))
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                if (string.Equals(tabs[i].Id, SelectedTabId, StringComparison.Ordinal) && tabs[i].CanSelect)
                {
                    return i;
                }
            }
        }

        int candidate = _selectedIndex.Sync(SelectedIndex, DefaultSelectedIndex, OnSelectedIndexChange);
        if (candidate >= 0 && candidate < tabs.Count && tabs[candidate].CanSelect)
        {
            return candidate;
        }

        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].CanSelect)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindNextSelectableTab(IReadOnlyList<RibbonTab> tabs, int from, int step)
    {
        int count = tabs.Count;
        if (count == 0) return -1;

        for (int i = 1; i <= count; i++)
        {
            int index = ((from + step * i) % count + count) % count;
            if (tabs[index].CanSelect)
            {
                return index;
            }
        }
        return -1;
    }

    private void FocusTabHeader(string tabKey)
    {
        if (string.IsNullOrEmpty(tabKey) || _tabHeaderRefs is null)
        {
            return;
        }
        if (_tabHeaderRefs.TryGetValue(tabKey, out var r))
        {
            r.Current?.Focus();
        }
    }

    private IReadOnlyList<string> ResolvePinnedIds()
    {
        if (PinnedCommandIds is not null)
        {
            return PinnedCommandIds;
        }
        return _localPinnedIds.Value ?? DefaultPinnedCommandIds ?? Array.Empty<string>();
    }

    private IReadOnlyList<string> PeekPinnedIds()
    {
        if (PinnedCommandIds is not null)
        {
            return PinnedCommandIds;
        }
        return _localPinnedIds.Peek() ?? DefaultPinnedCommandIds ?? Array.Empty<string>();
    }

    private void UpdatePinnedIds(IReadOnlyList<string> next)
    {
        if (PinnedCommandIds is null)
        {
            _localPinnedIds.Value = next;
        }
        OnPinnedCommandIdsChange?.Invoke(next);
    }

    private static List<RibbonCommandItem> CollectCommandCatalog(IReadOnlyList<RibbonTab> tabs)
    {
        var list = new List<RibbonCommandItem>();
        for (int t = 0; t < tabs.Count; t++)
        {
            var groups = tabs[t].Groups;
            if (groups is null) continue;
            for (int g = 0; g < groups.Count; g++)
            {
                var items = groups[g].Items;
                if (items is null) continue;
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item.Kind != RibbonCommandKind.Separator && item.CanPinToQuickAccess)
                    {
                        list.Add(item);
                    }
                }
            }
        }
        return list;
    }

    private static string TabKeyOf(RibbonTab tab, int index)
        => string.IsNullOrEmpty(tab.Id)
            ? "tab-" + index.ToString(CultureInfo.InvariantCulture)
            : tab.Id;
}
