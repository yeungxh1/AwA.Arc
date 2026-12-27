using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.Layout;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Imperative controller for <see cref="VirtualizingList"/> providing scroll-into-view,
/// synchronous offset lookup, variable-height measurement inspection, and dynamic re-measurement hooks.
/// </summary>
public sealed class VirtualizingListController
{
    private VirtualizingList? _list;

    internal void Attach(VirtualizingList list) => _list = list;

    internal void Detach(VirtualizingList list)
    {
        if (ReferenceEquals(_list, list))
        {
            _list = null;
        }
    }

    /// <summary>Current realized index range (visible + overscan).</summary>
    public VirtualRange VisibleRange => _list?.VisibleRange ?? default;

    /// <summary>Total virtualized content size along the scrolling axis in logical pixels.</summary>
    public double TotalSize => _list?.TotalSize ?? 0;

    /// <summary>Number of rows currently mounted in the DOM.</summary>
    public int RealizedCount => _list?.RealizedCount ?? 0;

    /// <summary>Returns true when <paramref name="index"/> has been measured (always true in fixed-height mode).</summary>
    public bool IsItemMeasured(int index) => _list?.IsItemMeasured(index) ?? false;

    /// <summary>Returns the current size (measured if available, otherwise estimated) for <paramref name="index"/>.</summary>
    public double GetItemSize(int index) => _list?.GetItemSize(index) ?? 0;

    /// <summary>Computes the main-axis scroll offset that brings <paramref name="index"/> into view.</summary>
    public double GetOffsetForIndex(int index, ScrollAlignment alignment = ScrollAlignment.Nearest)
        => _list?.GetOffsetForIndex(index, alignment) ?? 0;

    /// <summary>Synchronously jumps the scroll position to bring <paramref name="index"/> into view.</summary>
    public void JumpToIndex(int index, ScrollAlignment alignment = ScrollAlignment.Nearest)
        => _list?.JumpToIndex(index, alignment);

    /// <summary>Scrolls to bring <paramref name="index"/> into view using optional animation.</summary>
    public Task ScrollToIndex(
        int index,
        ScrollAlignment alignment = ScrollAlignment.Nearest,
        ScrollAnimation? animation = null)
        => _list?.ScrollToIndex(index, alignment, animation) ?? Task.CompletedTask;

    /// <summary>Records an explicit measured size for <paramref name="index"/> and updates layout.</summary>
    public void MeasureItem(int index, double size) => _list?.MeasureItem(index, size);

    /// <summary>Clears all cached row measurements so every visible row is re-measured on the next layout pass.</summary>
    public void InvalidateAllHeights() => _list?.InvalidateAllHeights();

    /// <summary>Notifies the virtualizer that <paramref name="count"/> items were inserted at <paramref name="index"/> so subsequent cached measurements shift cleanly.</summary>
    public void NotifyItemsInserted(int index, int count) => _list?.NotifyItemsInserted(index, count);

    /// <summary>Notifies the virtualizer that <paramref name="count"/> items were removed starting at <paramref name="index"/>.</summary>
    public void NotifyItemsRemoved(int index, int count) => _list?.NotifyItemsRemoved(index, count);
}

/// <summary>
/// Variable-height virtualized list for AwA.Arc with a measure-on-realize contract.
/// Estimates unmeasured rows via <see cref="EstimateItemHeight"/> or <see cref="EstimatedItemHeight"/>,
/// measures each realized row after layout, automatically re-measures rows whose height changes,
/// anchors scroll position when rows above the viewport resize, and integrates Arc's themeable <see cref="Scrollbar"/>.
/// </summary>
public sealed partial class VirtualizingList : Component
{
    private readonly struct RowBinding(int index, Ref<Element> reference)
    {
        public int Index { get; } = index;
        public Ref<Element> Reference { get; } = reference;
    }

    private Virtualizer _virtualizer => field ??= new(0);
    private ScrollController _ownedScroller => field ??= new() { ScrollbarWidth = ScrollbarWidth.None };
    private Ref<Element> _viewportRef => field ??= new();
    private ArcScrollAreaScope _scrollScope => field ??= new();
    private readonly List<RowBinding> _realizedRows = new(32);

    private UIRoot? _attachedRoot;
    private ScrollController? _attachedScroller;
    private VirtualizingListController? _attachedController;
    private VirtualRange _lastRange;
    private bool _hasRange;
    private double _pendingAdjustment;
    private double _lastCrossAxisSize = double.NaN;
    private int _realizedCount;

    // Option cache to avoid redundant Virtualizer.SetOptions calls
    private bool _optionsInitialized;
    private double? _optFixedSize;
    private double _optEstimatedSize;
    private bool _optHasPerItemEstimate;
    private double _optGap;
    private double _optPadding;
    private int _optOverscan;
    private bool _optHorizontal;
    private bool _optAdjustScroll;
    private Func<int, double>? _estimateDelegate;

    /// <summary>Total number of items when using <see cref="ItemBuilder"/>.</summary>
    public int ItemCount { get; set; }

    /// <summary>Factory producing the visual node for item <c>index</c>.</summary>
    public Func<int, Node>? ItemBuilder { get; set; }

    /// <summary>Optional stable key selector for row identity across updates (defaults to item index).</summary>
    public Func<int, object>? ItemKey { get; set; }

    /// <summary>Optional pre-built node list used when <see cref="ItemBuilder"/> is null.</summary>
    public IReadOnlyList<Node>? Items { get; set; }

    /// <summary>
    /// Fallback logical pixel size assumed for rows that have not yet been measured in variable-height mode (default 48).
    /// </summary>
    public double EstimatedItemHeight { get; set; } = 48.0;

    /// <summary>
    /// Optional cheap per-item main-axis size estimator called before a row has been measured for the first time.
    /// Non-finite or non-positive values fall back to <see cref="EstimatedItemHeight"/>.
    /// </summary>
    public Func<int, double>? EstimateItemHeight { get; set; }

    /// <summary>
    /// Optional fixed main-axis item size in logical pixels. Leave <c>null</c> (default) for variable-height measure-on-realize mode.
    /// </summary>
    public double? FixedItemHeight { get; set; }

    /// <summary>Spacing between consecutive items in logical pixels (default 0).</summary>
    public double RowGap { get; set; }

    /// <summary>Padding at the start and end of the virtualized list in logical pixels (default 0).</summary>
    public double Padding { get; set; }

    /// <summary>Number of extra rows mounted before and after the visible viewport (default 3).</summary>
    public int Overscan { get; set; } = 3;

    /// <summary>Scrolling axis (<see cref="ScrollOrientation.Vertical"/> or <see cref="ScrollOrientation.Horizontal"/>).</summary>
    public ScrollOrientation Orientation { get; set; } = ScrollOrientation.Vertical;

    /// <summary>Adjusts scroll offset when items above the viewport finish measuring or change height so visible content stays anchored (default true).</summary>
    public bool AdjustScrollOnMeasure { get; set; } = true;

    /// <summary>Visibility mode for the themed Arc overlay scrollbar (default <see cref="ScrollbarVisibility.Auto"/>).</summary>
    public ScrollbarVisibility Scrollbars { get; set; } = ScrollbarVisibility.Auto;

    /// <summary>Size preset for the themed Arc overlay scrollbar (<see cref="ScrollbarSize.Default"/> or <see cref="ScrollbarSize.Touch"/>).</summary>
    public ScrollbarSize ScrollbarSize { get; set; } = ScrollbarSize.Default;

    /// <summary>Optional text direction override for horizontal RTL scrolling.</summary>
    public Direction? Dir { get; set; }

    /// <summary>Optional external scroll controller; an owned controller is used when null.</summary>
    public ScrollController? ScrollController { get; set; }

    /// <summary>Optional imperative controller for scroll-into-view, diagnostics, and height invalidation.</summary>
    public VirtualizingListController? Controller { get; set; }

    /// <summary>Invoked whenever the realized virtual range changes.</summary>
    public Action<VirtualRange>? VisibleRangeChanged { get; set; }

    /// <summary>Invoked whenever a row's measured height/width is recorded or changes.</summary>
    public Action<int, double>? ItemMeasured { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer list container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional Tailwind classes merged onto the inner scrolling viewport.</summary>
    public string? ViewportClass { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current realized range.</summary>
    public VirtualRange VisibleRange => _hasRange ? _lastRange : _virtualizer.GetRange();

    /// <summary>Total virtualized extent along the scroll axis.</summary>
    public double TotalSize => _virtualizer.TotalSize;

    /// <summary>Number of rows currently mounted.</summary>
    public int RealizedCount => _realizedCount;

    /// <summary>Underlying virtualizer state.</summary>
    public Virtualizer Virtualizer => _virtualizer;

    private ScrollController EffectiveScroller => ScrollController ?? _ownedScroller;

    private bool IsHorizontal => Orientation == ScrollOrientation.Horizontal;

    private int ResolveCount()
        => ItemBuilder is not null ? Math.Max(0, ItemCount) : (Items?.Count ?? 0);

    public bool IsItemMeasured(int index)
    {
        if ((uint)index >= (uint)_virtualizer.Count) return false;
        return _virtualizer.IsMeasured(index);
    }

    public double GetItemSize(int index)
    {
        if ((uint)index >= (uint)_virtualizer.Count) return 0;
        return _virtualizer.GetItem(index).Size;
    }

    public double GetOffsetForIndex(int index, ScrollAlignment alignment = ScrollAlignment.Nearest)
    {
        EnsureConfigured(ResolveCount());
        SyncViewport();
        if (_virtualizer.Count == 0) return 0;
        return _virtualizer.GetOffsetForIndex(Math.Clamp(index, 0, _virtualizer.Count - 1), alignment);
    }

    public void JumpToIndex(int index, ScrollAlignment alignment = ScrollAlignment.Nearest)
    {
        int count = ResolveCount();
        EnsureConfigured(count);
        if (count <= 0) return;
        SyncViewport();
        double target = _virtualizer.GetOffsetForIndex(Math.Clamp(index, 0, count - 1), alignment);
        var scroller = EffectiveScroller;
        if (IsHorizontal) scroller.JumpTo(target, scroller.OffsetY);
        else scroller.JumpTo(scroller.OffsetX, target);
        SyncViewport();
        if (IsMounted) Invalidate();
    }

    public Task ScrollToIndex(
        int index,
        ScrollAlignment alignment = ScrollAlignment.Nearest,
        ScrollAnimation? animation = null)
    {
        int count = ResolveCount();
        EnsureConfigured(count);
        if (count <= 0) return Task.CompletedTask;
        SyncViewport();
        return VirtualizerScrolling.ScrollToIndex(
            _virtualizer,
            EffectiveScroller,
            Math.Clamp(index, 0, count - 1),
            alignment,
            animation);
    }

    public void MeasureItem(int index, double size)
    {
        if ((uint)index >= (uint)_virtualizer.Count) return;
        double adjustment = _virtualizer.Measure(index, size);
        if (adjustment != 0) _pendingAdjustment += adjustment;
        ItemMeasured?.Invoke(index, size);
        if (IsMounted) Invalidate();
    }

    public void InvalidateAllHeights()
    {
        _virtualizer.ResetMeasurements();
        if (IsMounted) Invalidate();
    }

    public void NotifyItemsInserted(int index, int count)
    {
        if (count <= 0 || index < 0 || index > _virtualizer.Count) return;
        _virtualizer.InsertItems(index, count);
        if (IsMounted) Invalidate();
    }

    public void NotifyItemsRemoved(int index, int count)
    {
        if (count <= 0 || index < 0 || index + count > _virtualizer.Count) return;
        _virtualizer.RemoveItems(index, count);
        if (IsMounted) Invalidate();
    }

    protected override void OnMount()
    {
        _attachedRoot = Root;
        if (_attachedRoot is not null)
        {
            _attachedRoot.LayoutCompleted += OnLayoutCompleted;
        }
        RebindScroller(EffectiveScroller);
    }

    protected override void OnUnmount()
    {
        if (_attachedRoot is not null)
        {
            _attachedRoot.LayoutCompleted -= OnLayoutCompleted;
            _attachedRoot = null;
        }
        RebindScroller(null);
        _attachedController?.Detach(this);
        _attachedController = null;
        _realizedRows.Clear();
        _pendingAdjustment = 0;
        _lastCrossAxisSize = double.NaN;
    }

    private void RebindScroller(ScrollController? next)
    {
        if (ReferenceEquals(_attachedScroller, next)) return;
        if (_attachedScroller is not null)
        {
            _attachedScroller.Scrolled -= OnScrolled;
        }
        _attachedScroller = next;
        if (_attachedScroller is not null)
        {
            _attachedScroller.Scrolled += OnScrolled;
        }
    }

    private void OnScrolled(ScrollEvent _)
    {
        if (!IsMounted) return;
        SyncViewport();
        var next = _virtualizer.GetRange();
        if (!_hasRange
            || next.StartIndex != _lastRange.StartIndex
            || next.EndIndex != _lastRange.EndIndex
            || next.OverscanStartIndex != _lastRange.OverscanStartIndex
            || next.OverscanEndIndex != _lastRange.OverscanEndIndex)
        {
            Invalidate();
        }
    }

    private double EstimateAt(int index)
    {
        if (EstimateItemHeight is { } fn)
        {
            double value = fn(index);
            if (value > 0 && !double.IsInfinity(value) && !double.IsNaN(value))
            {
                return value;
            }
        }
        return _optEstimatedSize;
    }

    private void EnsureConfigured(int count)
    {
        bool horizontal = IsHorizontal;
        double? fixedSize = FixedItemHeight is double fs && fs > 0 && !double.IsInfinity(fs) ? fs : null;
        double estimated = EstimatedItemHeight > 0 && !double.IsInfinity(EstimatedItemHeight) ? EstimatedItemHeight : 48.0;
        bool hasPerItemEstimate = !fixedSize.HasValue && EstimateItemHeight is not null;
        double gap = RowGap > 0 && !double.IsInfinity(RowGap) ? RowGap : 0;
        double pad = Padding > 0 && !double.IsInfinity(Padding) ? Padding : 0;
        int overscan = Math.Max(0, Overscan);
        bool adjustScroll = AdjustScrollOnMeasure;

        if (!_optionsInitialized
            || _optFixedSize != fixedSize
            || !_optEstimatedSize.Equals(estimated)
            || _optHasPerItemEstimate != hasPerItemEstimate
            || !_optGap.Equals(gap)
            || !_optPadding.Equals(pad)
            || _optOverscan != overscan
            || _optHorizontal != horizontal
            || _optAdjustScroll != adjustScroll)
        {
            _optionsInitialized = true;
            _optFixedSize = fixedSize;
            _optEstimatedSize = estimated;
            _optHasPerItemEstimate = hasPerItemEstimate;
            _optGap = gap;
            _optPadding = pad;
            _optOverscan = overscan;
            _optHorizontal = horizontal;
            _optAdjustScroll = adjustScroll;

            _virtualizer.SetOptions(new VirtualizerOptions
            {
                ItemSize = fixedSize,
                EstimatedItemSize = estimated,
                EstimateSize = hasPerItemEstimate ? _estimateDelegate ??= EstimateAt : null,
                Gap = gap,
                PaddingStart = pad,
                PaddingEnd = pad,
                Overscan = overscan,
                Lanes = 1,
                Horizontal = horizontal,
                AdjustScrollOnMeasure = adjustScroll,
            });
        }

        _virtualizer.SetCount(count);
    }

    private void SyncViewport()
    {
        var scroller = EffectiveScroller;
        bool horizontal = IsHorizontal;
        double along = horizontal ? scroller.OffsetX : scroller.OffsetY;
        double viewport = horizontal ? scroller.ViewportSize.Width : scroller.ViewportSize.Height;
        if (viewport <= 0 && _viewportRef.Current is { IsAttached: true } el)
        {
            var rect = el.GetBoundingClientRect();
            viewport = horizontal ? rect.Width : rect.Height;
        }
        double limit = viewport > 0
            ? (horizontal ? scroller.MaxOffset.X : scroller.MaxOffset.Y)
            : _virtualizer.MaxScrollOffset;
        _virtualizer.ScrollOffset = Math.Max(0, Math.Min(along, limit));
        _virtualizer.ViewportSize = Math.Max(0, viewport);
    }

    private void OnLayoutCompleted(UIRoot root)
    {
        if (!IsMounted || !ReferenceEquals(_attachedRoot, root)) return;

        // If cross-axis viewport size changed in variable-height mode (e.g., container resized so wrapped text
        // changes height), drop stale measurements so realized rows re-measure cleanly.
        if (!_virtualizer.IsFixedSize && _viewportRef.Current is { IsAttached: true } vp)
        {
            var rect = vp.GetBoundingClientRect();
            double cross = IsHorizontal ? rect.Height : rect.Width;
            if (cross > 0.5)
            {
                if (!double.IsNaN(_lastCrossAxisSize) && Math.Abs(_lastCrossAxisSize - cross) > 0.5)
                {
                    _lastCrossAxisSize = cross;
                    _virtualizer.ResetMeasurements();
                    InvalidateFromLayout();
                    return;
                }
                _lastCrossAxisSize = cross;
            }
        }

        if (MeasureRealizedRows())
        {
            return;
        }

        SyncViewport();
        var next = _virtualizer.GetRange();
        if (!_hasRange
            || next.StartIndex != _lastRange.StartIndex
            || next.EndIndex != _lastRange.EndIndex
            || next.OverscanStartIndex != _lastRange.OverscanStartIndex
            || next.OverscanEndIndex != _lastRange.OverscanEndIndex)
        {
            InvalidateFromLayout();
            return;
        }

        if (_pendingAdjustment != 0)
        {
            double adjustment = _pendingAdjustment;
            _pendingAdjustment = 0;
            VirtualizerScrolling.ApplyAdjustment(_virtualizer, EffectiveScroller, adjustment);
        }
    }

    private bool MeasureRealizedRows()
    {
        if (_virtualizer.IsFixedSize || _realizedRows.Count == 0) return false;
        int versionBefore = _virtualizer.Version;
        bool horizontal = IsHorizontal;

        for (int i = 0; i < _realizedRows.Count; i++)
        {
            var binding = _realizedRows[i];
            if ((uint)binding.Index >= (uint)_virtualizer.Count) continue;
            if (binding.Reference.Current is not { IsAttached: true, IsRendered: true } el) continue;
            double measured = horizontal ? el.BoundingRect.Width : el.BoundingRect.Height;
            if (double.IsNaN(measured) || double.IsInfinity(measured) || measured <= 0) continue;

            double previous = _virtualizer.GetItem(binding.Index).Size;
            bool wasMeasured = _virtualizer.IsMeasured(binding.Index);
            double adjustment = _virtualizer.Measure(binding.Index, measured);
            if (adjustment != 0) _pendingAdjustment += adjustment;
            if (!wasMeasured || Math.Abs(previous - measured) > 0.01)
            {
                ItemMeasured?.Invoke(binding.Index, measured);
            }
        }

        if (_virtualizer.Version == versionBefore) return false;
        InvalidateFromLayout();
        return true;
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        var scroller = EffectiveScroller;
        bool horizontal = IsHorizontal;
        double viewport = horizontal ? scroller.ViewportSize.Width : scroller.ViewportSize.Height;
        double pageStep = Math.Max(48, viewport * 0.85);
        double lineStep = Math.Max(24, _optEstimatedSize);
        double current = horizontal ? scroller.OffsetX : scroller.OffsetY;
        double max = horizontal ? scroller.MaxOffset.X : scroller.MaxOffset.Y;
        if (max <= 0.5) return;

        double? next = e.Key switch
        {
            "PageDown" => Math.Clamp(current + pageStep, 0, max),
            "PageUp" => Math.Clamp(current - pageStep, 0, max),
            "Home" => 0,
            "End" => max,
            "ArrowDown" when !horizontal => Math.Clamp(current + lineStep, 0, max),
            "ArrowUp" when !horizontal => Math.Clamp(current - lineStep, 0, max),
            "ArrowRight" when horizontal => Math.Clamp(current + lineStep, 0, max),
            "ArrowLeft" when horizontal => Math.Clamp(current - lineStep, 0, max),
            _ => null,
        };

        if (next is { } target && Math.Abs(target - current) > 0.5)
        {
            e.PreventDefault();
            if (horizontal) scroller.JumpTo(target, scroller.OffsetY);
            else scroller.JumpTo(scroller.OffsetX, target);
        }
    }

    protected override Node Build()
    {
        if (!ReferenceEquals(_attachedController, Controller))
        {
            _attachedController?.Detach(this);
            _attachedController = Controller;
            _attachedController?.Attach(this);
        }

        var scroller = EffectiveScroller;
        RebindScroller(scroller);

        int count = ResolveCount();
        EnsureConfigured(count);
        SyncViewport();

        bool horizontal = IsHorizontal;
        bool fixedSize = _virtualizer.IsFixedSize;
        double pad = Math.Max(0, Padding);

        var range = _virtualizer.GetRange();
        bool rangeChanged = !_hasRange
            || range.StartIndex != _lastRange.StartIndex
            || range.EndIndex != _lastRange.EndIndex
            || range.OverscanStartIndex != _lastRange.OverscanStartIndex
            || range.OverscanEndIndex != _lastRange.OverscanEndIndex;
        _lastRange = range;
        _hasRange = true;
        if (rangeChanged)
        {
            VisibleRangeChanged?.Invoke(range);
        }

        var items = _virtualizer.GetVirtualItems();
        _realizedRows.Clear();
        _realizedCount = items.Count;

        var rowNodes = new NodeList(items.Count);
        string setSize = count.ToString(CultureInfo.InvariantCulture);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if ((uint)item.Index >= (uint)count) continue;

            Node content = ItemBuilder is not null
                ? ItemBuilder(item.Index)
                : Items is not null && item.Index < Items.Count
                    ? Items[item.Index]
                    : new Fragment();

            Ref<Element>? rowRef = null;
            if (!fixedSize)
            {
                rowRef = new Ref<Element>();
                _realizedRows.Add(new RowBinding(item.Index, rowRef));
            }

            string rowStyle = horizontal
                ? FormattableString.Invariant(
                    $"position: absolute; top: {Px(pad)}; bottom: {Px(pad)}; inset-inline-start: {Px(item.Start)};{(fixedSize ? $" width: {Px(item.Size)};" : "")} box-sizing: border-box;")
                : FormattableString.Invariant(
                    $"position: absolute; left: {Px(pad)}; right: {Px(pad)}; top: {Px(item.Start)};{(fixedSize ? $" height: {Px(item.Size)};" : "")} box-sizing: border-box;");

            var row = new Div
            {
                Key = ItemKey is not null ? ItemKey(item.Index) : Node.BoxKey(item.Index),
                Ref = rowRef,
                Role = Role.ListItem,
                Style = rowStyle,
                Children = [content],
            };
            row.Attributes["data-slot"] = "arc-virtualizing-list-item";
            row.Attributes["data-index"] = item.Index.ToString(CultureInfo.InvariantCulture);
            row.Attributes["aria-posinset"] = (item.Index + 1).ToString(CultureInfo.InvariantCulture);
            row.Attributes["aria-setsize"] = setSize;
            rowNodes.Add(row);
        }

        double totalSize = _virtualizer.TotalSize;
        var extent = new Div
        {
            Style = horizontal
                ? FormattableString.Invariant($"position: relative; width: {Px(totalSize)}; height: 100%;")
                : FormattableString.Invariant($"position: relative; height: {Px(totalSize)}; width: 100%;"),
            Children = rowNodes,
        };
        extent.Attributes["data-slot"] = "arc-virtualizing-list-extent";

        bool renderCustomBar = Scrollbars != ScrollbarVisibility.Hidden;
        _scrollScope.Controller = scroller;
        _scrollScope.Viewport = _viewportRef;
        _scrollScope.Visibility = Scrollbars;
        _scrollScope.Size = ScrollbarSize;
        _scrollScope.Dir = Dir;
        _scrollScope.HasBothTracks = false;
        _scrollScope.VerticalEnabled = !horizontal;
        _scrollScope.HorizontalEnabled = horizontal;

        var viewport = new Div
        {
            Ref = _viewportRef,
            ScrollController = scroller,
            Role = Role.List,
            TabIndex = 0,
            OnKeyDown = OnKeyDown,
            Class = ArcParts.Cn(
                "size-full min-h-0 min-w-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                renderCustomBar ? "scrollbar-none" : null,
                horizontal ? "overflow-x-auto overflow-y-hidden" : "overflow-x-hidden overflow-y-auto",
                ViewportClass),
            Children = [extent],
        };
        viewport.Attributes["data-slot"] = "arc-virtualizing-list-viewport";

        var rootChildren = new NodeList(2) { viewport };
        if (renderCustomBar)
        {
            rootChildren.Add(new Scrollbar
            {
                Key = "__arc-virtual-list-bar",
                Orientation = horizontal ? ScrollOrientation.Horizontal : ScrollOrientation.Vertical,
            });
        }

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-virtualizing-list",
            "relative overflow-hidden",
            Class,
            Rest);
        root.Attributes["data-orientation"] = horizontal ? "horizontal" : "vertical";
        root.Attributes["data-mode"] = fixedSize ? "fixed" : "variable";
        if (Dir is { } d)
        {
            root.Attributes["dir"] = d == Direction.Rtl ? "rtl" : "ltr";
        }
        root.OnPointerEnter = EventComposition.Chain(root.OnPointerEnter, _ => _scrollScope.SetHovered(true));
        root.OnPointerLeave = EventComposition.Chain(root.OnPointerLeave, _ => _scrollScope.SetHovered(false));

        return Provide(_scrollScope, root);
    }

    private static string Px(double value) => value.ToString("0.##", CultureInfo.InvariantCulture) + "px";
}
