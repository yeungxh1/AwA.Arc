using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Single proportional segment inside an Arc Pro <see cref="SplitBar"/>.</summary>
public sealed record SplitBarSegment(
    string Id,
    string Label,
    double Value,
    Color? Color = null)
{
    /// <summary>When true, the segment starts switched off (takes no room in the bar and reads "Off" in the legend).</summary>
    public bool IsHidden { get; init; }
}

/// <summary>Arguments passed to <see cref="SplitBar.OnSegmentInvoked"/> when a segment is clicked or activated via Enter/Space.</summary>
public sealed class SplitBarSegmentInvokeEventArgs
{
    public SplitBarSegmentInvokeEventArgs(SplitBarSegment segment, int index, double share)
    {
        Segment = segment;
        Index = index;
        Share = share;
    }

    /// <summary>The segment that was clicked or chosen with Enter/Space.</summary>
    public SplitBarSegment Segment { get; }

    /// <summary>Its zero-based index among non-leaving segments.</summary>
    public int Index { get; }

    /// <summary>Its base share of the bar (0..1).</summary>
    public double Share { get; }

    /// <summary>Set to true to prevent Enter/Space on the track from toggling the segment off.</summary>
    public bool Handled { get; set; }
}

/// <summary>
/// Arc Pro 100% proportional split bar matching official <c>TKCode.Arc.SplitBar</c> 1:1:
/// OKLab-mixed translucent segment fills (42% resting / 62% highlighted) with 3px solid trailing caps,
/// 2px inner gaps and rounded outer track ends, damped-harmonic hover widening (+4.5% min boost or label fit
/// with proportional sibling give-way), inside-bar crossfading labels, collision-avoided outside label lane
/// with cubic Bezier S-curve leader lines, 3-line blur-crossfading odometer readout, interactive toggleable
/// legend with last-visible refusal shake, full keyboard navigation, and Reduced/Off motion compliance.
/// Track, outside leader lane, and rolling readout paint natively on retained <see cref="DrawingSurface"/>s
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class SplitBar : Component
{
    private const float DefaultTrackWidth = 540f;

    private readonly SplitBarEngine _engine = new();
    private readonly SplitBarRenderer _renderer = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _trackHostRef = new();
    private readonly Ref<Element> _trackSurfaceRef = new();
    private readonly Ref<Element> _readoutSurfaceRef = new();

    // Isolated child-component ticks (NEVER read in SplitBar.Build so BuildCount stays constant!)
    private readonly State<int> _readoutTextTick = new(0);
    private readonly State<int> _legendTick = new(0);
    private readonly State<int> _statusTick = new(0);

    // Imperative overlay & legend refs (updated via SetAttributeOverride / SetStyleOverride — ZERO DOM rebuilds!)
    private Ref<Element>[] _segOverlayRefs = [];
    private Ref<Element>[] _legendBtnRefs = [];
    private Ref<Element>[] _legendShakeRefs = [];

    // Animation loop & cached delegates
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private double _lastMeasuredTrackWidth = DefaultTrackWidth;
    private bool _hasMeasuredWidth;
    private bool _hasBoundTextEngine;
    private double _lastAppliedLaneHeight = -1.0;
    private double _lastMeasuredReadoutWidth = -1.0;
    private Action? _onTickDelegate;
    private Func<string?>? _readoutLiveTextGetter;
    private Func<string?>? _statusLiveTextGetter;
    private bool _trackFocused;
    private bool _focusVisible;
    private int _trackPaintVersion;
    private int _readoutPaintVersion;

    // Prop snapshot tracking (plain fields — zero State writes in Build!)
    private bool _initialized;
    private IReadOnlyList<SplitBarSegment>? _lastSegmentsRef;
    private int _lastSegmentsCount = -1;
    private int _lastDataHash;
    private int? _lastPropHighlight;
    private bool _hasLastPropHighlight;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;

    private Action<DrawingSurfacePaintContext>? _paintTrackDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _measureTrackDelegate;
    private Action<Rect, float>? _trackBoxChangedDelegate;
    private Action<DrawingSurfacePaintContext>? _paintReadoutDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _measureReadoutDelegate;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>Heading above the bar (also the accessible name); null omits the heading.</summary>
    public string? Title { get; set; }

    /// <summary>Subtitle line under <see cref="Title"/>; null omits it.</summary>
    public string? Description { get; set; }

    /// <summary>Unit word appended after values in the readout and screen-reader announcements (e.g. "sessions").</summary>
    public string? Unit { get; set; }

    /// <summary>Label shown in the readout when no segment is highlighted (default "Total").</summary>
    public string TotalLabel { get; set; } = "Total";

    /// <summary>
    /// Full capacity the bar represents. <see cref="double.NaN"/> (default) uses the sum of visible segments;
    /// a finite total larger than the visible sum leaves the remainder empty and named <see cref="RemainderLabel"/>.
    /// </summary>
    public double Total { get; set; } = double.NaN;

    /// <summary>Legend label for the empty remainder when <see cref="Total"/> exceeds the visible sum; null hides it from the legend.</summary>
    public string? RemainderLabel { get; set; } = "Remaining";

    /// <summary>Decimal digits for formatted values (0..6, default 0). Shares always show 1 decimal.</summary>
    public int ValueDecimals { get; set; }

    /// <summary>Optional prefix before every formatted value (e.g. "$").</summary>
    public string? ValuePrefix { get; set; }

    /// <summary>Optional suffix after every formatted value (e.g. " GB").</summary>
    public string? ValueSuffix { get; set; }

    /// <summary>Optional custom value formatter (overrides <see cref="ValueDecimals"/>/<see cref="ValuePrefix"/>/<see cref="ValueSuffix"/>).</summary>
    public Func<double, string>? FormatValueFunc { get; set; }

    /// <summary>Proportional segments in display order (matched by stable <see cref="SplitBarSegment.Id"/> across updates).</summary>
    public IReadOnlyList<SplitBarSegment> Segments { get; set; } = Array.Empty<SplitBarSegment>();

    /// <summary>Shows the interactive toggleable legend below the bar (default true).</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Shows the rolling readout beside the heading (default true).</summary>
    public bool ShowReadout { get; set; } = true;

    /// <summary>Shows share percentages in the legend (default true); false displays formatted values instead.</summary>
    public bool ShowsPercent { get; set; } = true;

    /// <summary>Optional controlled highlighted segment index (-1 for none, null for uncontrolled hover/keyboard).</summary>
    public int? HighlightedIndex { get; set; }

    /// <summary>Optional fixed track width in logical pixels; 0 fills the container responsively.</summary>
    public float Width { get; set; }

    /// <summary>When true, omits the default card border/background/padding container for seamless embedding.</summary>
    public bool Frameless { get; set; }

    /// <summary>Raised when a segment or legend entry is clicked.</summary>
    public Action<SplitBarSegment>? OnSegmentClick { get; set; }

    /// <summary>Raised when a segment is clicked or activated via Enter/Space on the track (supports <see cref="SplitBarSegmentInvokeEventArgs.Handled"/>).</summary>
    public Action<SplitBarSegmentInvokeEventArgs>? OnSegmentInvoked { get; set; }

    /// <summary>Raised when the highlighted segment index changes (-1 when cleared).</summary>
    public Action<int>? OnHighlightedIndexChanged { get; set; }

    /// <summary>Raised when a segment is toggled hidden or visible: <c>(segment, isHidden)</c>.</summary>
    public Action<SplitBarSegment, bool>? OnHiddenChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Inspection Surface -----------------------------------------

    /// <summary>Number of times <see cref="Build"/> has executed (remains constant across hover/animation ticks).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the track <see cref="DrawingSurface"/> has painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Currently highlighted segment index (-1 when none).</summary>
    public int CurrentHighlightedIndex => _engine.HighlightedIndex;

    /// <summary>Target base shares (0..1) for each non-leaving segment (0 when hidden).</summary>
    public IReadOnlyList<double> Shares => _engine.GetTargetShares();

    /// <summary>Live animated display shares (0..1) on the current clock frame.</summary>
    public IReadOnlyList<double> CurrentShares => _engine.GetCurrentShares();

    /// <summary>Target display share (including hover widening) for the non-leaving segment at <paramref name="index"/>.</summary>
    public double GetTargetShare(int index) => _engine.SlotAt(index)?.TargetShare ?? 0.0;

    /// <summary>Sum of all currently visible segments.</summary>
    public double VisibleSum => _engine.Sum;

    /// <summary>Empty remainder share (0..1) when <see cref="Total"/> exceeds <see cref="VisibleSum"/>.</summary>
    public double RemainderShare => _engine.RemainderShare;

    /// <summary>Current animated height of the outside label lane in pixels (0 when all labels fit inside).</summary>
    public double LaneHeight => _engine.LaneHeight;

    /// <summary>True while the animation clock loop is active or any spring/tween is in motion.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>Active readout line index (0 = Total, 1 or 2 = highlighted segment ping-pong lines).</summary>
    public int ReadoutLine => _engine.ReadoutLine;

    /// <summary>Current live readout text summary.</summary>
    public string ReadoutText => _engine.ReadoutSummaryText;

    /// <summary>Most recent polite live-region announcement (keyboard reading, toggle, or last-visible refusal).</summary>
    public string? LastAnnouncement => _engine.LastAnnouncement;

    /// <summary>Accessible summary of the track.</summary>
    public string TrackAccessibleName => _engine.TrackAccessibleName();

    /// <summary>Returns true if the segment with <paramref name="id"/> is currently hidden.</summary>
    public bool IsSegmentHidden(string id) => _engine.IsSegmentHidden(id);

    /// <summary>Current horizontal refusal-shake offset (px) of the legend entry for <paramref name="id"/>.</summary>
    public double GetLegendShakeOffset(string id) => _engine.GetLegendShakeOffset(id);

    /// <summary>Current label placement mode (<see cref="SplitBarLabelMode"/>) of the segment with <paramref name="id"/>.</summary>
    public SplitBarLabelMode GetLabelMode(string id) => _engine.GetLabelMode(id);

    /// <summary>Live drawn pixel rectangles of all non-leaving segments.</summary>
    public IReadOnlyList<Rect> GetSegmentRects()
    {
        double w = EffectiveTrackWidth();
        var span = _engine.GetPartRects(w);
        var list = new Rect[span.Length];
        span.CopyTo(list);
        return list;
    }

    /// <summary>Live outside lane X position (px) for the non-leaving segment at <paramref name="index"/>.</summary>
    public double GetLaneX(int index)
        => _engine.SlotAt(index) is { } s ? s.OutsideX.Value(_engine.Wall) : 0.0;

    /// <summary>Measured lane label width (px) for the non-leaving segment at <paramref name="index"/>.</summary>
    public double GetLaneWidth(int index)
        => _engine.SlotAt(index) is { } s && !double.IsNaN(s.LaneWidth) ? s.LaneWidth : 0.0;

    /// <summary>Returns the current active slot count including shrinking leaving slots.</summary>
    public int ActiveSlotCount => _engine.Slots.Count;

    /// <summary>Programmatically highlights the segment at <paramref name="index"/> (-1 clears) without rebuilding the DOM.</summary>
    public void SetHighlightedIndex(int index)
        => ApplyHighlight(index, fromKeyboard: false, raiseEvent: true);

    /// <summary>Programmatically toggles a segment by <paramref name="id"/>; returns false when refused (last visible).</summary>
    public bool ToggleSegment(string id)
    {
        int idx = _engine.IndexOfId(id);
        return idx >= 0 && ToggleSegment(idx);
    }

    /// <summary>Programmatically toggles the segment at <paramref name="index"/>; returns false when refused (last visible).</summary>
    public bool ToggleSegment(int index)
        => ExecuteToggle(index);

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        bool fullMotion = motionLevel == ArcMotionLevel.Full;
        bool motionChanged = _initialized && motionLevel != _lastMotionLevel;
        _lastMotionLevel = motionLevel;

        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        var segments = Segments ?? Array.Empty<SplitBarSegment>();
        int dataHash = ComputeDataHash(segments);
        bool dataChanged = !_initialized
            || !ReferenceEquals(_lastSegmentsRef, segments)
            || _lastSegmentsCount != segments.Count
            || _lastDataHash != dataHash;

        _lastSegmentsRef = segments;
        _lastSegmentsCount = segments.Count;
        _lastDataHash = dataHash;

        // Sync engine configuration
        _engine.Title = Title;
        _engine.Unit = Unit;
        _engine.TotalLabel = TotalLabel;
        _engine.Total = Total;
        _engine.RemainderLabel = RemainderLabel;
        _engine.ValueDecimals = Math.Clamp(ValueDecimals, 0, 6);
        _engine.ValuePrefix = ValuePrefix;
        _engine.ValueSuffix = ValueSuffix;
        _engine.ShowsPercent = ShowsPercent;
        _engine.FormatValueFunc = FormatValueFunc;

        if (Width > 0f && !_hasMeasuredWidth)
        {
            _lastMeasuredTrackWidth = Width;
            _engine.OnBarWidthChanged(Width, first: !_initialized, _renderer, fullMotion);
        }

        if (dataChanged)
        {
            _engine.Sync(segments, _renderer, fullMotion);
            _initialized = true;
            _trackPaintVersion++;
            _readoutPaintVersion++;
        }
        else if (motionChanged && !fullMotion)
        {
            _engine.SettleAll(out _);
            StopLoop();
            _trackPaintVersion++;
            _readoutPaintVersion++;
        }
        else if (themeChanged)
        {
            _trackPaintVersion++;
            _readoutPaintVersion++;
        }

        // Sync optional controlled HighlightedIndex
        if (HighlightedIndex.HasValue || (_hasLastPropHighlight && HighlightedIndex != _lastPropHighlight))
        {
            if (!_hasLastPropHighlight || HighlightedIndex != _lastPropHighlight)
            {
                _lastPropHighlight = HighlightedIndex;
                _hasLastPropHighlight = HighlightedIndex.HasValue;
                if (HighlightedIndex.HasValue)
                {
                    _engine.SetHighlightedIndex(HighlightedIndex.Value, fromKeyboard: false, _renderer, fullMotion);
                    _trackPaintVersion++;
                    _readoutPaintVersion++;
                }
            }
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            return null;
        });

        EnsureOverlayRefCapacity(segments.Count);

        var rootChildren = new NodeList(4);

        // 1. Header row (Title / Description left, retained 3-line blur-crossfade odometer readout right)
        bool hasHeading = !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description);
        bool hasReadout = ShowReadout && segments.Count > 0;
        if (hasHeading || hasReadout)
        {
            var headerChildren = new NodeList(2);

            if (hasHeading)
            {
                var leftStack = new NodeList(2);
                if (!string.IsNullOrEmpty(Title))
                {
                    leftStack.Add(new UIText(Title)
                    {
                        Class = "text-[15px] font-medium leading-[21px] text-foreground truncate",
                    });
                }
                if (!string.IsNullOrEmpty(Description))
                {
                    leftStack.Add(new UIText(Description)
                    {
                        Class = "text-[13px] leading-[18.2px] text-muted",
                    });
                }
                headerChildren.Add(new Div { Class = "flex min-w-0 flex-col gap-0.5", Children = leftStack });
            }
            else
            {
                headerChildren.Add(new Div { Class = "flex-1" });
            }

            if (hasReadout)
            {
                _paintReadoutDelegate ??= PaintReadoutSurface;
                _measureReadoutDelegate ??= MeasureReadoutSurface;

                var readoutSurface = new DrawingSurface(_paintReadoutDelegate)
                {
                    Ref = _readoutSurfaceRef,
                    Measure = _measureReadoutDelegate,
                    PaintVersion = _readoutPaintVersion,
                    ClipToBounds = false,
                    Class = "block shrink-0 pointer-events-none select-none",
                };
                readoutSurface.Attributes["data-slot"] = "arc-split-bar-readout";
                readoutSurface.Attributes["aria-hidden"] = "true";

                _readoutLiveTextGetter ??= () =>
                {
                    _ = _readoutTextTick.Value;
                    return _engine.ReadoutSummaryText;
                };
                var readoutLiveText = new UIText
                {
                    BindContent = _readoutLiveTextGetter,
                    Class = "sr-only pointer-events-none",
                };
                readoutLiveText.Attributes["data-slot"] = "arc-split-bar-readout-text";

                var readoutWrap = new Div
                {
                    Class = "relative flex shrink-0 items-end justify-end",
                    Children =
                    [
                        readoutSurface,
                        readoutLiveText,
                    ],
                };
                headerChildren.Add(readoutWrap);
            }

            var header = new Div
            {
                Class = "flex flex-wrap items-end justify-between gap-x-4 gap-y-2",
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-split-bar-header";
            rootChildren.Add(header);
        }

        // 2. Focusable Track + Outside Label Lane DrawingSurface + Segment A11y/Hit Overlays
        _paintTrackDelegate ??= PaintTrackSurface;
        _measureTrackDelegate ??= MeasureTrackSurface;
        _trackBoxChangedDelegate ??= OnTrackBoxChanged;

        var trackSurface = new DrawingSurface(_paintTrackDelegate)
        {
            Ref = _trackSurfaceRef,
            Measure = _measureTrackDelegate,
            PaintVersion = _trackPaintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _trackBoxChangedDelegate,
            Class = "block w-full select-none cursor-default",
            OnPointerMove = OnTrackPointerMove,
            OnPointerDown = OnTrackPointerDown,
            OnPointerLeave = OnTrackPointerLeave,
        };
        if (Width > 0f)
        {
            trackSurface.Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", Width);
        }
        trackSurface.Attributes["data-slot"] = "arc-split-bar-surface";

        var trackChildren = new NodeList(segments.Count + 1);
        trackChildren.Add(trackSurface);

        // Pointer-events-none segment overlays aligned to each visible segment so FindAllBySlot("arc-split-bar-segment"),
        // MoveTo(segs[i]), and GetAttribute("data-highlighted") work 1:1 with zero per-frame DOM rebuilds!
        double cursorPct = 0.0;
        int visibleIdx = 0;
        for (int i = 0; i < _engine.Slots.Count; i++)
        {
            var slot = _engine.Slots[i];
            if (slot.IsLeaving) continue;

            double pct = slot.IsHidden ? 0.0 : slot.TargetShare * 100.0;
            double realPct = slot.IsHidden ? 0.0 : slot.BaseShare * 100.0;
            bool isHighlighted = _engine.HighlightedIndex == visibleIdx;

            var overlay = new Span
            {
                Key = "seg-" + slot.Segment.Id,
                Ref = _segOverlayRefs[visibleIdx],
                Class = "pointer-events-none absolute top-0 h-[44px]",
                Style = FormattableString.Invariant($"left: {cursorPct:0.###}%; width: {pct:0.###}%;"),
            };
            overlay.Attributes["data-slot"] = "arc-split-bar-segment";
            overlay.Attributes["data-segment-id"] = slot.Segment.Id;
            overlay.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";
            overlay.Attributes["aria-label"] = string.Format(
                CultureInfo.InvariantCulture,
                "{0}: {1} ({2:0.0}%)",
                slot.Segment.Label, _engine.FormatWithUnit(Math.Max(0.0, slot.Segment.Value)), realPct);

            trackChildren.Add(overlay);
            cursorPct += pct;
            visibleIdx++;
        }

        var trackHost = new Div
        {
            Ref = _trackHostRef,
            TabIndex = _engine.IsEmpty ? null : 0,
            Class = "relative w-full outline-none",
            OnFocus = OnTrackFocus,
            OnBlur = OnTrackBlur,
            OnKeyDown = OnTrackKeyDown,
            Children = trackChildren,
        };
        trackHost.Attributes["data-slot"] = "arc-split-bar-track";
        trackHost.Attributes["role"] = "group";
        trackHost.Attributes["aria-label"] = _engine.TrackAccessibleName();
        rootChildren.Add(trackHost);

        // 3. Isolated Interactive Toggleable Legend (zero SplitBar.BuildCount rebuilds on toggle/hover/shake!)
        if (ShowLegend && segments.Count > 0)
        {
            rootChildren.Add(new SplitBarLegendView
            {
                Owner = this,
                Tick = _legendTick,
            });
        }

        // 4. Polite live region (sr-only)
        _statusLiveTextGetter ??= () =>
        {
            _ = _statusTick.Value;
            return _engine.LastAnnouncement ?? string.Empty;
        };
        var statusLiveText = new UIText
        {
            BindContent = _statusLiveTextGetter,
            Class = "sr-only pointer-events-none",
        };
        statusLiveText.Attributes["data-slot"] = "arc-split-bar-status";
        statusLiveText.Attributes["aria-live"] = "polite";
        rootChildren.Add(statusLiveText);

        var root = new Div
        {
            Ref = _rootRef,
            Children = rootChildren,
        };
        root.Attributes["data-empty"] = _engine.IsEmpty ? "true" : "false";
        root.Attributes["data-highlighted"] = _engine.HighlightedIndex >= 0 ? "true" : "false";
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = Title ?? "Split bar";

        string defaultRootClass = Frameless
            ? "flex w-full flex-col gap-3 text-foreground"
            : "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground";

        return ArcProParts.Style(root, "arc-split-bar", defaultRootClass, Class, Rest);
    }

    // ---- Surface Measure & Paint Callbacks ----------------------------------------------------

    private Size MeasureTrackSurface(DrawingSurfaceMeasureContext ctx)
    {
        if (ctx.TextEngine is not null && _renderer.BindTextEngine(ctx.TextEngine))
        {
            _hasBoundTextEngine = true;
            _engine.ResetTextMeasurements(_renderer, IsFullMotion, instant: true);
        }

        float w = Width > 0f
            ? Width
            : float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 4f
                ? ctx.AvailableWidth
                : (float)_lastMeasuredTrackWidth;

        if (!_hasMeasuredWidth && w > 4f)
        {
            _lastMeasuredTrackWidth = w;
            _engine.OnBarWidthChanged(w, first: true, _renderer, IsFullMotion);
        }

        double totalH = _engine.ComputeTrackTotalHeight();
        _lastAppliedLaneHeight = _engine.LaneHeight;
        return new Size(w, (float)Math.Ceiling(totalH));
    }

    private void OnTrackBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 4f) return;
        bool first = !_hasMeasuredWidth;
        if (!first && Math.Abs(box.Width - _lastMeasuredTrackWidth) <= 0.25) return;

        _hasMeasuredWidth = true;
        _lastMeasuredTrackWidth = box.Width;
        _engine.OnBarWidthChanged(box.Width, first, _renderer, IsFullMotion);
        SyncSegmentOverlayPositions();
        InvalidateTrack(layoutChanged: Math.Abs(_engine.LaneHeight - _lastAppliedLaneHeight) > 0.25);
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
    }

    private void PaintTrackSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        if (ctx.TextEngine is not null && _renderer.BindTextEngine(ctx.TextEngine))
        {
            bool firstBind = !_hasBoundTextEngine;
            _hasBoundTextEngine = true;
            _engine.ResetTextMeasurements(_renderer, IsFullMotion, instant: firstBind);
            if (Math.Abs(_engine.LaneHeight - _lastAppliedLaneHeight) > 0.25)
            {
                InvalidateTrack(layoutChanged: true);
            }
        }

        var tokens = ArcThemeManager.PeekTokens();
        _renderer.PaintTrack(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            _engine,
            tokens,
            showFocusRing: _trackFocused && _focusVisible);
    }

    private Size MeasureReadoutSurface(DrawingSurfaceMeasureContext ctx)
    {
        var size = _renderer.MeasureReadout(ctx.TextEngine, _engine);
        _lastMeasuredReadoutWidth = size.Width;
        return size;
    }

    private void PaintReadoutSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        _renderer.PaintReadout(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _engine, tokens);
    }

    // ---- Pointer & Keyboard Interaction (ZERO SplitBar DOM Rebuilds!) -------------------------

    private Point ToTrackLocal(PointerEvent e)
    {
        if (_trackSurfaceRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width > 0f)
            {
                return new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
            }
        }
        return e.Position;
    }

    private void OnTrackPointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        var pt = ToTrackLocal(e);
        int hit = _engine.HitTest(pt.X, pt.Y, EffectiveTrackWidth());
        if (hit >= 0 || !_engine.IsKeyboardHighlight)
        {
            ApplyHighlight(hit, fromKeyboard: false, raiseEvent: true);
        }
    }

    private void OnTrackPointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch) return;
        if (!_engine.IsKeyboardHighlight)
        {
            ApplyHighlight(-1, fromKeyboard: false, raiseEvent: true);
        }
    }

    private void OnTrackPointerDown(PointerEvent e)
    {
        var pt = ToTrackLocal(e);
        if (pt.Y > SplitBarTokens.BarHeight + 2.0 * SplitBarTokens.HighlightLift) return;

        _focusVisible = false;
        _trackHostRef.Current?.Focus();

        int index = _engine.HitTest(pt.X, pt.Y, EffectiveTrackWidth());
        if (index >= 0)
        {
            ApplyHighlight(index, fromKeyboard: false, raiseEvent: true);
            InvokeSegment(index);
        }
        else if (e.PointerType == PointerType.Touch)
        {
            ApplyHighlight(-1, fromKeyboard: false, raiseEvent: true);
        }
    }

    private void OnTrackFocus(FocusEvent e)
    {
        _trackFocused = true;
        _focusVisible = true;
        InvalidateTrack(layoutChanged: false);
    }

    private void OnTrackBlur(FocusEvent e)
    {
        _trackFocused = false;
        _focusVisible = false;
        if (_engine.IsKeyboardHighlight)
        {
            ApplyHighlight(-1, fromKeyboard: false, raiseEvent: true);
        }
        InvalidateTrack(layoutChanged: false);
    }

    private void OnTrackKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || _engine.IsEmpty) return;

        int? next = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => _engine.StepKeyboard(+1, fromEnd: false),
            "ArrowLeft" or "ArrowUp" => _engine.StepKeyboard(-1, fromEnd: false),
            "Home" => _engine.StepKeyboard(+1, fromEnd: true),
            "End" => _engine.StepKeyboard(-1, fromEnd: true),
            _ => null,
        };

        if (next is { } target)
        {
            _focusVisible = true;
            if (target >= 0)
            {
                ApplyHighlight(target, fromKeyboard: true, raiseEvent: true);
                BumpStatusLiveRegion();
            }
            e.PreventDefault();
            return;
        }

        int cur = _engine.HighlightedIndex;
        if ((e.Key == "Enter" || e.Key == " ") && cur >= 0)
        {
            bool handled = InvokeSegment(cur);
            if (!handled && ExecuteToggle(cur))
            {
                _engine.SetKeyboardAnchor(cur);
            }
            e.PreventDefault();
            return;
        }

        if (e.Key == "Escape" && cur >= 0)
        {
            ApplyHighlight(-1, fromKeyboard: false, raiseEvent: true);
            e.PreventDefault();
        }
    }

    private bool InvokeSegment(int index)
    {
        var slot = _engine.SlotAt(index);
        if (slot is null) return false;
        var args = new SplitBarSegmentInvokeEventArgs(slot.Segment, index, slot.BaseShare);
        OnSegmentInvoked?.Invoke(args);
        OnSegmentClick?.Invoke(slot.Segment);
        return args.Handled;
    }

    internal void HandleLegendHover(int index, bool entering)
    {
        if (entering)
        {
            if (_engine.SlotAt(index) is { IsHidden: false })
            {
                ApplyHighlight(index, fromKeyboard: false, raiseEvent: true);
            }
        }
        else if (_engine.HighlightedIndex == index)
        {
            ApplyHighlight(-1, fromKeyboard: false, raiseEvent: true);
        }
    }

    internal void HandleLegendClick(int index)
    {
        var seg = _engine.SlotAt(index)?.Segment;
        ExecuteToggle(index);
        if (seg is not null)
        {
            OnSegmentClick?.Invoke(seg);
        }
    }

    private void ApplyHighlight(int index, bool fromKeyboard, bool raiseEvent)
    {
        bool changed = _engine.SetHighlightedIndex(index, fromKeyboard, _renderer, IsFullMotion);
        if (!changed) return;

        int resolved = _engine.HighlightedIndex;

        // Imperatively update root, segment overlay, and legend item highlight attributes — ZERO DOM rebuilds!
        _rootRef.Current?.SetAttributeOverride("data-highlighted", resolved >= 0 ? "true" : "false");
        SyncSegmentHighlightAttributes(resolved);
        SyncLegendHighlightVisuals(resolved);

        // Update isolated 1-node sr-only readout text so header.TextContent immediately reflects the hovered segment
        _readoutTextTick.Value = _readoutTextTick.Peek() + 1;

        InvalidateTrack(layoutChanged: Math.Abs(_engine.LaneHeight - _lastAppliedLaneHeight) > 0.25);
        var nextReadoutSize = _renderer.MeasureReadout(null, _engine);
        bool readoutWidthChanged = _lastMeasuredReadoutWidth < 0.0 || Math.Abs(nextReadoutSize.Width - _lastMeasuredReadoutWidth) > 0.5;
        InvalidateReadout(layoutChanged: readoutWidthChanged);

        if (_engine.IsMoving)
        {
            EnsureLoop();
        }

        if (raiseEvent)
        {
            OnHighlightedIndexChanged?.Invoke(resolved);
        }
    }

    private bool ExecuteToggle(int index)
    {
        bool toggled = _engine.Toggle(
            index,
            _renderer,
            IsFullMotion,
            out var segment,
            out bool newHidden,
            out bool refused);

        BumpStatusLiveRegion();

        if (refused)
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            return false;
        }

        if (!toggled) return false;

        // Update root/track accessible attributes & overlays imperatively
        _rootRef.Current?.SetAttributeOverride("data-empty", _engine.IsEmpty ? "true" : "false");
        _rootRef.Current?.SetAttributeOverride("data-highlighted", _engine.HighlightedIndex >= 0 ? "true" : "false");
        _trackHostRef.Current?.SetAttributeOverride("aria-label", _engine.TrackAccessibleName());
        SyncSegmentHighlightAttributes(_engine.HighlightedIndex);
        SyncSegmentOverlayPositions();

        // Refresh isolated legend + sr-only readout text (SplitBar.BuildCount stays CONSTANT!)
        _legendTick.Value = _legendTick.Peek() + 1;
        _readoutTextTick.Value = _readoutTextTick.Peek() + 1;

        InvalidateTrack(layoutChanged: Math.Abs(_engine.LaneHeight - _lastAppliedLaneHeight) > 0.25);
        InvalidateReadout(layoutChanged: true);

        if (_engine.IsMoving)
        {
            EnsureLoop();
        }

        if (segment is not null)
        {
            OnHiddenChanged?.Invoke(segment, newHidden);
        }
        return true;
    }

    // ---- Imperative Visual Sync (ZERO DOM Rebuilds!) ------------------------------------------

    private void SyncSegmentHighlightAttributes(int highlightedIndex)
    {
        int count = Math.Min(_segOverlayRefs.Length, _engine.VisibleSlotCount);
        for (int i = 0; i < count; i++)
        {
            _segOverlayRefs[i].Current?.SetAttributeOverride("data-highlighted", i == highlightedIndex ? "true" : "false");
        }
    }

    private void SyncSegmentOverlayPositions()
    {
        double cursorPct = 0.0;
        int visibleIdx = 0;
        var slots = _engine.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot.IsLeaving) continue;
            double pct = slot.IsHidden ? 0.0 : slot.TargetShare * 100.0;
            if (visibleIdx < _segOverlayRefs.Length && _segOverlayRefs[visibleIdx].Current is { } el)
            {
                el.SetStyleOverride("left", FormattableString.Invariant($"{cursorPct:0.###}%"));
                el.SetStyleOverride("width", FormattableString.Invariant($"{pct:0.###}%"));
            }
            cursorPct += pct;
            visibleIdx++;
        }
    }

    private void SyncLegendHighlightVisuals(int highlightedIndex)
    {
        var tokens = ArcThemeManager.PeekTokens();
        string hlBg = SplitBarColors.ToCss(tokens.SurfaceMuted);
        int visibleIdx = 0;
        var slots = _engine.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot.IsLeaving) continue;
            if (visibleIdx < _legendBtnRefs.Length && _legendBtnRefs[visibleIdx].Current is { } btn)
            {
                bool isHl = visibleIdx == highlightedIndex && !slot.IsHidden;
                bool isDim = highlightedIndex >= 0 && !isHl && !slot.IsHidden;
                btn.SetAttributeOverride("data-highlighted", isHl ? "true" : "false");
                btn.SetStyleOverride("background-color", isHl ? hlBg : "transparent");
                btn.SetStyleOverride("opacity", slot.IsHidden ? "0.55" : isDim ? "0.5" : "1");
            }
            visibleIdx++;
        }
    }

    private void ApplyShakeTransforms()
    {
        int visibleIdx = 0;
        var slots = _engine.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot.IsLeaving) continue;
            if (visibleIdx < _legendShakeRefs.Length && _legendShakeRefs[visibleIdx].Current is { } el)
            {
                double dx = slot.ShakeOffset;
                el.SetStyleOverride("transform", Math.Abs(dx) > 0.01
                    ? FormattableString.Invariant($"translateX({dx:0.##}px)")
                    : "none");
            }
            visibleIdx++;
        }
    }

    private void BumpStatusLiveRegion()
    {
        _statusTick.Value = _statusTick.Peek() + 1;
    }

    // ---- UIClock Animation Loop (Stops Immediately on Settle & Unmount!) ----------------------

    private bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    private double EffectiveTrackWidth()
    {
        if (Width > 0f) return Width;
        if (_trackSurfaceRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 4f) return box.Width;
        }
        return _lastMeasuredTrackWidth;
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _onTickDelegate ??= OnTick;
        _loopTimer = clock.Schedule(SplitBarMotionSpecs.FrameInterval, _onTickDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > SplitBarMotionSpecs.MaxFrameDt) dt = SplitBarMotionSpecs.MaxFrameDt;

        bool full = IsFullMotion;
        bool readoutWasMoving = _engine.IsReadoutMoving || _engine.SumRoll.IsMoving(_engine.Wall);
        bool moving = _engine.Step(dt, full, out bool shakesChanged);

        if (shakesChanged)
        {
            ApplyShakeTransforms();
        }

        bool laneChanged = Math.Abs(_engine.LaneHeight - _lastAppliedLaneHeight) > 0.25;
        InvalidateTrack(layoutChanged: laneChanged);

        if (readoutWasMoving || _engine.IsReadoutMoving || _engine.SumRoll.IsMoving(_engine.Wall))
        {
            InvalidateReadout(layoutChanged: false);
        }

        if (moving && Root?.Clock is { } nextClock)
        {
            _onTickDelegate ??= OnTick;
            _loopTimer = nextClock.Schedule(SplitBarMotionSpecs.FrameInterval, _onTickDelegate);
        }
    }

    private void InvalidateTrack(bool layoutChanged)
    {
        _trackPaintVersion++;
        if (_trackSurfaceRef.Current is DrawingSurfaceElement dse)
        {
            if (layoutChanged)
            {
                dse.InvalidateLayout();
            }
            else
            {
                dse.InvalidatePaint();
            }
        }
    }

    private void InvalidateReadout(bool layoutChanged)
    {
        _readoutPaintVersion++;
        if (_readoutSurfaceRef.Current is DrawingSurfaceElement dse)
        {
            if (layoutChanged)
            {
                dse.InvalidateLayout();
            }
            else
            {
                dse.InvalidatePaint();
            }
        }
    }

    private void EnsureOverlayRefCapacity(int count)
    {
        if (_segOverlayRefs.Length < count)
        {
            int next = Math.Max(count, 8);
            var segs = new Ref<Element>[next];
            var btns = new Ref<Element>[next];
            var shakes = new Ref<Element>[next];
            for (int i = 0; i < next; i++)
            {
                segs[i] = i < _segOverlayRefs.Length ? _segOverlayRefs[i] : new Ref<Element>();
                btns[i] = i < _legendBtnRefs.Length ? _legendBtnRefs[i] : new Ref<Element>();
                shakes[i] = i < _legendShakeRefs.Length ? _legendShakeRefs[i] : new Ref<Element>();
            }
            _segOverlayRefs = segs;
            _legendBtnRefs = btns;
            _legendShakeRefs = shakes;
        }
    }

    private int ComputeDataHash(IReadOnlyList<SplitBarSegment> segments)
    {
        var hc = new HashCode();
        hc.Add(segments.Count);
        hc.Add(Total);
        hc.Add(RemainderLabel, StringComparer.Ordinal);
        hc.Add(ValueDecimals);
        hc.Add(ValuePrefix, StringComparer.Ordinal);
        hc.Add(ValueSuffix, StringComparer.Ordinal);
        hc.Add(Unit, StringComparer.Ordinal);
        hc.Add(TotalLabel, StringComparer.Ordinal);
        hc.Add(ShowsPercent);
        for (int i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            if (s is null) continue;
            hc.Add(s.Id, StringComparer.Ordinal);
            hc.Add(s.Label, StringComparer.Ordinal);
            hc.Add(s.Value);
            hc.Add(s.Color);
            hc.Add(s.IsHidden);
        }
        return hc.ToHashCode();
    }

    // ---- Legend View Builder (called inside isolated SplitBarLegendView) ----------------------

    internal Node BuildLegendNode()
    {
        var tokens = ArcThemeManager.Tokens;
        var slots = _engine.Slots;
        int highlightedIndex = _engine.HighlightedIndex;
        int visibleCount = _engine.VisibleSlotCount;
        EnsureOverlayRefCapacity(visibleCount);

        bool showRemainder = _engine.RemainderShare > 0.0005 && _engine.RemainderLabel is not null;
        var items = new NodeList(visibleCount + (showRemainder ? 1 : 0));

        int visibleIdx = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot.IsLeaving) continue;

            int capturedIdx = visibleIdx;
            var seg = slot.Segment;
            bool isHidden = slot.IsHidden;
            bool isHl = highlightedIndex == visibleIdx && !isHidden;
            bool isDim = highlightedIndex >= 0 && !isHl && !isHidden;

            Color capColor = seg.Color ?? SplitBarColors.SeriesColor(tokens, slot.ColorIndex);
            Color fillColor = SplitBarColors.Mix(capColor, tokens.Surface, SplitBarTokens.FillMix);

            var swatch = new Span
            {
                Class = ArcProParts.Cn(
                    "relative inline-block size-3 shrink-0 overflow-hidden rounded-[3px]",
                    isHidden ? "border-[1.5px] border-border-strong bg-transparent" : null),
                Style = isHidden ? "" : "background-color: " + SplitBarColors.ToCss(fillColor) + ";",
                Children = isHidden
                    ? []
                    :
                    [
                        new Span
                        {
                            Class = "absolute top-0 right-0 bottom-0 w-[3px]",
                            Style = "background-color: " + SplitBarColors.ToCss(capColor) + ";",
                        },
                    ],
            };

            string valueText = isHidden
                ? "Off"
                : _engine.ShowsPercent
                    ? SplitBarEngine.FormatShare(slot.BaseShare)
                    : _engine.FormatValue(Math.Max(0.0, seg.Value));

            var labelGroup = new Span
            {
                Ref = _legendShakeRefs[visibleIdx],
                Class = "inline-flex items-center gap-2",
                Style = Math.Abs(slot.ShakeOffset) > 0.01
                    ? FormattableString.Invariant($"transform: translateX({slot.ShakeOffset:0.##}px);")
                    : "",
                Children =
                [
                    swatch,
                    new UIText(seg.Label)
                    {
                        Class = ArcProParts.Cn(
                            "text-[13px] leading-[18.2px]",
                            isHidden ? "line-through text-muted" : "text-secondary"),
                    },
                ],
            };

            var itemBtn = new UIButton
            {
                Key = "leg-" + seg.Id,
                Ref = _legendBtnRefs[visibleIdx],
                Class = ArcProParts.Cn(
                    "inline-flex min-h-[32px] items-center gap-2 rounded-[10px] border-0 pl-2 pr-2.5 py-1.5 text-[13px] cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHl ? "text-foreground" : "hover:bg-surface-muted/70 text-foreground"),
                Style = FormattableString.Invariant(
                    $"background-color: {(isHl ? SplitBarColors.ToCss(tokens.SurfaceMuted) : "transparent")}; opacity: {(isHidden ? "0.55" : isDim ? "0.5" : "1")};"),
                OnPointerEnter = _ => HandleLegendHover(capturedIdx, entering: true),
                OnPointerLeave = _ => HandleLegendHover(capturedIdx, entering: false),
                OnClick = _ => HandleLegendClick(capturedIdx),
                Children =
                [
                    labelGroup,
                    new UIText(valueText)
                    {
                        Class = ArcProParts.Cn(
                            "min-w-[34px] text-left text-[13px] leading-[18.2px] tabular-nums",
                            isHidden ? "text-muted" : "text-foreground"),
                    },
                ],
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["aria-pressed"] = isHidden ? "false" : "true";
            itemBtn.Attributes["aria-label"] = isHidden
                ? $"{seg.Label}, hidden"
                : $"{seg.Label}, {SplitBarEngine.FormatShare(slot.BaseShare)}";
            itemBtn.Attributes["data-slot"] = "arc-split-bar-legend-item";
            itemBtn.Attributes["data-segment-id"] = seg.Id;
            itemBtn.Attributes["data-highlighted"] = isHl ? "true" : "false";
            itemBtn.Attributes["data-off"] = isHidden ? "true" : "false";
            items.Add(itemBtn);
            visibleIdx++;
        }

        if (showRemainder)
        {
            double remVal = _engine.RemainderShare * _engine.Scale;
            string remText = _engine.ShowsPercent
                ? SplitBarEngine.FormatShare(_engine.RemainderShare)
                : _engine.FormatValue(remVal);

            var remSwatch = new Span
            {
                Class = "relative inline-block size-3 shrink-0 rounded-[3px] border-[1.5px] border-border-strong bg-transparent",
            };

            var remItem = new Div
            {
                Key = "leg-__remainder",
                Class = "inline-flex min-h-[32px] items-center gap-2 rounded-[10px] pl-2 pr-2.5 py-1.5 text-[13px] cursor-default select-none",
                Children =
                [
                    remSwatch,
                    new UIText(_engine.RemainderLabel!) { Class = "text-[13px] leading-[18.2px] text-secondary" },
                    new UIText(remText) { Class = "min-w-[34px] text-left text-[13px] leading-[18.2px] tabular-nums text-foreground" },
                ],
            };
            remItem.Attributes["data-slot"] = "arc-split-bar-remainder";
            remItem.Attributes["aria-hidden"] = "true";
            items.Add(remItem);
        }

        var legend = new Div
        {
            Class = "flex flex-wrap items-center gap-x-1 gap-y-0.5 -ml-2",
            Children = items,
        };
        legend.Attributes["data-slot"] = "arc-split-bar-legend";
        return legend;
    }

    // ---- Isolated Micro-Components (keep SplitBar.BuildCount constant!) -----------------------

    private sealed partial class SplitBarLegendView : Component
    {
        public SplitBar? Owner { get; set; }
        public State<int>? Tick { get; set; }

        protected override Node Build()
        {
            _ = Tick?.Value;
            return Owner is not null ? Owner.BuildLegendNode() : new Fragment();
        }
    }
}
