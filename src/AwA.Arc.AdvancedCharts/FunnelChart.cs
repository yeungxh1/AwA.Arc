using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// A tapered conversion funnel with the drop-off at each step. Every step is a column with its name, count, retention
/// and drop-off; the band's thickness follows the count. <see cref="View"/> shows the total, a gapped split by segment,
/// or one segment rescaled to the full band, and the band morphs between them on a closed-form physical spring. Dots
/// stream through the band and leave at each step with that step's real drop-off. Below 420 pixels of width
/// <see cref="FunnelOrientation.Auto"/> runs top to bottom.
/// All vector, typography, rolling digits, flow particles, column highlight, and floating tooltip rendering execute
/// directly on <see cref="DrawingSurface"/> via <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame
/// DOM rebuilds.
/// </summary>
public sealed partial class FunnelChart : Component
{
    /// <summary>Below this width <see cref="FunnelOrientation.Auto"/> runs top to bottom.</summary>
    internal const double VerticalBelowWidth = 420.0;

    private const float DefaultWidth = 560f;

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _plotFocusRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly FunnelRenderer _renderer = new();
    private readonly FunnelFlowSim _sim = new();
    private readonly FunnelSpringArray _band = new();
    private readonly State<int> _controlsVersion = new(0);
    private readonly State<int> _layoutVersion = new(0);

    private FunnelModel _model = new([], []);
    private double[] _targets = [0.0];
    private double[] _paintBandBuffer = [0.0];
    private FunnelRollSlot[] _counts = [];
    private FunnelRollSlot[] _rates = [];
    private FunnelRollSlot[] _drops = [];

    private FunnelScalarSpring _highlightAt = new(0.0);
    private FunnelEaseTween _highlightOpacity = new(0.0);
    private FunnelScalarSpring _roll = new(1.0);
    private FunnelEaseTween _revealFade = new(1.0);
    private FunnelPointSpring _tipPosition;
    private FunnelEaseTween _tipPresence = new(0.0);

    private readonly List<FunnelTooltipRow> _tipRows = new();
    private Size _tipSize;
    private Rect? _tipBox;
    private string? _tipSignature;
    private bool _tipOpen;

    private FunnelRenderer.LayoutMetrics _metrics;
    private float _surfaceWidth = DefaultWidth;
    private bool _hasMeasuredWidth;
    private bool _primed;
    private bool _revealed;
    private bool _focusVisible;
    private bool _touchDown;
    private int? _activeIndex;
    private string _internalView = FunnelModel.TotalView;
    private bool _internalFlow = true;
    private bool _internalFlowSet;
    private bool _internalViewSet;
    private int _paintVersion;

    // Snapshots to detect prop changes cleanly during Build()
    private IReadOnlyList<FunnelStage>? _lastStagesRef;
    private int _lastStagesCount = -1;
    private IReadOnlyList<FunnelSegment>? _lastSegmentsRef;
    private int _lastSegmentsCount = -1;
    private string _lastResolvedView = FunnelModel.TotalView;
    private string? _lastUnit;
    private Func<double, string>? _lastFormatter;
    private int? _lastControlledActiveIndex;
    private bool _hasLastControlledActiveIndex;
    private FunnelOrientation _lastOrientation;
    private float _lastBandHeight;
    private float _lastSplitGap;
    private bool _lastFlowEnabled;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private TextEngine? _lastTextEngine;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- Public API (100% backwards-compatible + full official TKCode.Arc API) --------------------------------

    /// <summary>Optional card title rendered above the funnel (legacy convenience property).</summary>
    public string? Title { get; set; }

    /// <summary>Optional card subtitle rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>What the funnel measures, such as "Quillpad signups this quarter"; names the chart for assistive technology.</summary>
    public string? Label { get; set; }

    /// <summary>Unit after each count, such as "chats" or "sessions" (default: none).</summary>
    public string? Unit { get; set; }

    /// <summary>The steps from first to last.</summary>
    public IReadOnlyList<FunnelStage> Stages { get; set; } = Array.Empty<FunnelStage>();

    /// <summary>Optional parts of the audience; each stage then lists one count per segment.</summary>
    public IReadOnlyList<FunnelSegment>? Segments { get; set; }

    /// <summary>
    /// Controlled view: <c>total</c>, <c>split</c> for a gapped band per segment, or a segment key that isolates and
    /// rescales that segment. When null, uses <see cref="DefaultView"/> and internal interactive selection.
    /// </summary>
    public string? View { get; set; }

    /// <summary>Initial uncontrolled view (default <c>"total"</c>).</summary>
    public string DefaultView { get; set; } = FunnelModel.TotalView;

    /// <summary>Streams dots through the band; they leave at each step with its real drop-off. Off under reduced motion.</summary>
    public bool? IsFlowEnabled { get; set; }

    /// <summary>Legacy alias for <see cref="IsFlowEnabled"/> (default true).</summary>
    public bool Flow { get; set; } = true;

    /// <summary>Which way the funnel runs; <see cref="FunnelOrientation.Auto"/> goes top to bottom below 420px.</summary>
    public FunnelOrientation Orientation { get; set; } = FunnelOrientation.Auto;

    /// <summary>Thickness of the band at the first step when running left to right (default 200).</summary>
    public float? BandHeight { get; set; }

    /// <summary>Legacy band height alias (default 200).</summary>
    public float Height { get; set; } = 200f;

    /// <summary>Optional fixed width in logical pixels; 0 fills the container responsively.</summary>
    public float Width { get; set; }

    /// <summary>Formats counts (default: grouped, one decimal at most, then <see cref="Unit"/>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Controlled active step index, or null for uncontrolled hover/keyboard reading.</summary>
    public int? ActiveIndex { get; set; }

    /// <summary>Message shown when the first step of the current view is zero or there are no stages (default "No data").</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>Space in pixels between split bands (default 6).</summary>
    public float SplitGap { get; set; } = 6f;

    /// <summary>Height in pixels of one step when running vertically (default 100).</summary>
    public float VerticalRowHeight { get; set; } = 100f;

    /// <summary>Space in pixels between stage labels and the band (default 10).</summary>
    public float HeaderGap { get; set; } = 10f;

    /// <summary>Radius in pixels of the flowing dots (default 2.5).</summary>
    public float DotRadius { get; set; } = 2.5f;

    /// <summary>Corner radius in pixels of the gliding column highlight (default 12).</summary>
    public float HighlightRadius { get; set; } = 12f;

    /// <summary>When true, swells the band out of its center line on initial mount (0.9 s spring).</summary>
    public bool AnimateReveal { get; set; }

    /// <summary>When true, renders built-in view and flow pill controls above the chart (default false).</summary>
    public bool ShowControls { get; set; }

    /// <summary>Shows the floating tabular tooltip when hovering or focusing funnel stages (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Shows a segment color legend beneath the funnel when segments are configured (default false).</summary>
    public bool ShowLegend { get; set; }

    /// <summary>Invoked when a stage column is clicked or activated via Enter/Space.</summary>
    public Action<FunnelStage>? OnStageClick { get; set; }

    /// <summary>Invoked when the focused/hovered step changes.</summary>
    public Action<FunnelActiveIndexChangedEventArgs>? OnActiveIndexChanged { get; set; }

    /// <summary>Raised when the step being read changes.</summary>
    public event EventHandler<FunnelActiveIndexChangedEventArgs>? ActiveIndexChanged;

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Test Inspection Surface -----------------------------------------------------------------

    public int BuildCount { get; private set; }

    public FunnelModel Model => _model;

    public string ResolvedView => _model.ResolveView(EffectiveView);

    public bool IsEmptyView => _model.IsEmpty(ResolvedView);

    public bool IsVertical => _metrics.IsVertical;

    public bool IsMorphing => _band.IsAnimating;

    public bool IsFlowRunning => _loopTimer is not null && EffectiveFlowActive;

    public int? CurrentActiveIndex => _activeIndex;

    public Rect? TooltipBox => _tipBox;

    public bool IsTooltipOpen => _tipOpen;

    public double TooltipPresence => _tipPresence.Value;

    public double HighlightOpacity => _highlightOpacity.Value;

    public double HighlightAt => _highlightAt.Value;

    public bool IsHighlightShown => _highlightOpacity.Target > 0.5;

    public double SplitAmount => _band.Length > 0 ? _band[_band.Length - 1] : 0.0;

    public FunnelFlowSim FlowSim => _sim;

    public static void EvaluateEdges(ReadOnlySpan<double> band, int stageCount, int layer, double along, out double low, out double high)
        => FunnelRenderer.EvaluateEdges(band, stageCount, layer, along, out low, out high);

    public double LayerThickness(int layer, int stage)
    {
        if (_model.StageCount == 0 || _band.Length != _model.SpringLength)
        {
            return 0.0;
        }
        int index = FunnelModel.SpringIndex(layer, stage, _model.StageCount);
        return _band[index + 1] - _band[index];
    }

    public double LayerGap(int upper, int stage)
    {
        int count = _model.StageCount;
        if (count == 0 || _band.Length != _model.SpringLength)
        {
            return 0.0;
        }
        return _band[FunnelModel.SpringIndex(upper + 1, stage, count)] - _band[FunnelModel.SpringIndex(upper, stage, count) + 1];
    }

    public string CountText(int stage) => stage >= 0 && stage < _counts.Length ? _counts[stage].CurrentText : string.Empty;

    public string RateText(int stage) => stage >= 0 && stage < _rates.Length ? _rates[stage].CurrentText : string.Empty;

    public string DropText(int stage) => stage >= 0 && stage < _drops.Length ? _drops[stage].CurrentText : string.Empty;

    /// <summary>Accessible summary: every step's count with both retention rates.</summary>
    public string Summary
    {
        get
        {
            string name = Label ?? Title ?? string.Empty;
            if (IsEmptyView)
            {
                return string.IsNullOrEmpty(name) ? $"{EmptyLabel}." : $"{name}. {EmptyLabel}.";
            }
            var steps = new string[_model.StageCount];
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = Describe(i);
            }
            return string.IsNullOrEmpty(name) ? $"{string.Join("; ", steps)}." : $"{name}. {string.Join("; ", steps)}.";
        }
    }

    /// <summary>The spoken reading of the active step, or null.</summary>
    public string? Reading => _activeIndex is { } idx && IsValidIndex(idx) ? Describe(idx) : null;

    /// <summary>Programmatically focuses a step (or clears with null) without rebuilding the DOM.</summary>
    public void SetActiveIndex(int? index) => ApplyActiveIndex(index, raiseEvent: true);

    /// <summary>Programmatically switches the uncontrolled view and triggers the spring band morph.</summary>
    public void SetView(string view)
    {
        _internalViewSet = true;
        _internalView = string.IsNullOrEmpty(view) ? FunnelModel.TotalView : view;
        if (View is null && _primed)
        {
            SyncViewChange();
            if (ShowControls)
            {
                _controlsVersion.Value = _controlsVersion.Peek() + 1;
            }
        }
    }

    // ---- Effective Helpers ------------------------------------------------------------------------------------

    private string EffectiveView => View ?? (_internalViewSet ? _internalView : DefaultView);

    private float EffectiveBandHeight => MathF.Max(40f, BandHeight ?? Height);

    private bool EffectiveFlowFlag => IsFlowEnabled ?? (_internalFlowSet ? _internalFlow : Flow);

    private bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    private bool EffectiveFlowActive => EffectiveFlowFlag && IsFullMotion && _revealed && !IsEmptyView;

    private double GapFraction
    {
        get
        {
            double thickness = _metrics.Thickness > 0.0 ? _metrics.Thickness : Math.Max(1.0, EffectiveBandHeight);
            return Math.Max(0.0, SplitGap) / thickness;
        }
    }

    private string FormatCount(double value) => FunnelFormatting.FormatCount(value, ValueFormatter, Unit);

    private static string StageName(FunnelStage stage) => string.IsNullOrEmpty(stage.Label) ? stage.Key : stage.Label;

    private string Describe(int index)
    {
        string view = ResolvedView;
        string count = FormatCount(_model.CountAt(view, index));
        string prev = FunnelFormatting.Percent(_model.FromPrevious(view, index), 1);
        string first = FunnelFormatting.Percent(_model.FromFirst(view, index), 1);
        return $"Step {index + 1} of {_model.StageCount}, {StageName(_model.Stages[index])}: {count}, {prev} of the previous step, {first} of the first step";
    }

    private bool IsValidIndex(int? index) => index is { } i && i >= 0 && i < _model.StageCount && !IsEmptyView;

    // ---- Lifecycle --------------------------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        _ = _controlsVersion.Value;
        _ = _layoutVersion.Value;

        var stages = Stages ?? Array.Empty<FunnelStage>();
        var segments = Segments ?? Array.Empty<FunnelSegment>();

        if (!_internalViewSet)
        {
            _internalView = DefaultView;
        }
        if (!_internalFlowSet)
        {
            _internalFlow = Flow;
        }

        bool fullMotion = motionLevel == ArcMotionLevel.Full;
        bool motionChanged = _primed && motionLevel != _lastMotionLevel;
        _lastMotionLevel = motionLevel;

        bool dataChanged = !_primed
            || !ReferenceEquals(_lastStagesRef, stages)
            || _lastStagesCount != stages.Count
            || !ReferenceEquals(_lastSegmentsRef, segments)
            || _lastSegmentsCount != segments.Count;

        bool layoutPropChanged = !_primed
            || _lastOrientation != Orientation
            || MathF.Abs(_lastBandHeight - EffectiveBandHeight) > 0.5f
            || MathF.Abs(_lastSplitGap - SplitGap) > 0.01f;

        bool formatChanged = _primed
            && (!string.Equals(_lastUnit, Unit, StringComparison.Ordinal) || !ReferenceEquals(_lastFormatter, ValueFormatter));

        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);

        _lastStagesRef = stages;
        _lastStagesCount = stages.Count;
        _lastSegmentsRef = segments;
        _lastSegmentsCount = segments.Count;
        _lastOrientation = Orientation;
        _lastBandHeight = EffectiveBandHeight;
        _lastSplitGap = SplitGap;
        _lastUnit = Unit;
        _lastFormatter = ValueFormatter;
        _lastTokens = tokens;

        float width = Width > 0f ? MathF.Max(160f, Width) : (_hasMeasuredWidth ? _surfaceWidth : DefaultWidth);
        _metrics = FunnelRenderer.ComputeMetrics(width, stages.Count, Orientation, EffectiveBandHeight, VerticalRowHeight, HeaderGap);

        if (dataChanged)
        {
            RebuildModel(stages, segments, fullMotion);
        }
        else
        {
            string resolved = ResolvedView;
            if (!string.Equals(_lastResolvedView, resolved, StringComparison.Ordinal))
            {
                _lastResolvedView = resolved;
                ShowCurrentData(FunnelMotionSpecs.MorphSpring, allowRoll: fullMotion, fullMotion: fullMotion);
            }
            else if (layoutPropChanged)
            {
                RefreshTargets(fullMotion);
            }
        }

        if (formatChanged)
        {
            _tipSignature = null;
            SyncNumbers(roll: false);
            SyncTooltip(tokens, fullMotion);
        }

        if (themeChanged)
        {
            _tipSignature = null;
            if (_activeIndex is not null)
            {
                SyncTooltip(tokens, fullMotion);
            }
            _paintVersion++;
        }

        // Sync controlled ActiveIndex if caller explicitly provides one
        if (ActiveIndex.HasValue || (_hasLastControlledActiveIndex && ActiveIndex != _lastControlledActiveIndex))
        {
            if (!_hasLastControlledActiveIndex || ActiveIndex != _lastControlledActiveIndex)
            {
                _lastControlledActiveIndex = ActiveIndex;
                _hasLastControlledActiveIndex = ActiveIndex.HasValue;
                ApplyActiveIndex(ActiveIndex, raiseEvent: false);
            }
        }

        bool flowNow = EffectiveFlowActive;
        if (motionChanged || flowNow != _lastFlowEnabled)
        {
            _lastFlowEnabled = flowNow;
            if (!fullMotion)
            {
                _band.Snap();
                _roll.Jump(1.0);
                _revealFade.Jump(1.0);
                ClearSlotRolls();
                if (_activeIndex is { } idx && IsValidIndex(idx))
                {
                    _highlightAt.Jump(idx);
                    _highlightOpacity.Jump(1.0);
                }
                else
                {
                    _highlightOpacity.Jump(0.0);
                }
            }
            UpdateFlow();
        }

        UseEffect(() =>
        {
            if (NeedsAnimationLoop())
            {
                EnsureLoop();
            }
            return null;
        });

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = _metrics.Height,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = "block w-full select-none cursor-default",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        if (Width > 0f)
        {
            float wPx = MathF.Max(160f, Width);
            surface.Width = wPx;
            surface.Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", wPx, _metrics.Height);
        }
        else
        {
            surface.Style = string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", _metrics.Height);
        }
        surface.Attributes["data-slot"] = "arc-funnel-surface";

        // Semantic accessibility stage descriptors (zero visual footprint, rebuilt only when Stages change)
        var srStages = new NodeList(_model.StageCount);
        for (int i = 0; i < _model.StageCount; i++)
        {
            var st = _model.Stages[i];
            var marker = new Span
            {
                Key = st.Key,
                Class = "sr-only pointer-events-none",
            };
            marker.Attributes["data-slot"] = "arc-funnel-stage";
            marker.Attributes["data-stage-key"] = st.Key;
            marker.Attributes["data-stage-index"] = i.ToString(CultureInfo.InvariantCulture);
            marker.Attributes["aria-label"] = Describe(i);
            srStages.Add(marker);
        }

        var plotContainer = new Div
        {
            Ref = _plotFocusRef,
            TabIndex = IsEmptyView ? null : 0,
            Class = "relative w-full outline-none",
            OnKeyDown = OnPlotKeyDown,
            OnFocus = OnPlotFocus,
            OnBlur = OnPlotBlur,
            Children = [surface, new Div { Class = "sr-only", Children = srStages }],
        };
        plotContainer.Attributes["data-slot"] = "arc-funnel-plot";
        plotContainer.Attributes["role"] = "group";
        plotContainer.Attributes["aria-label"] = BuildAccessibleLabel();
        plotContainer.Attributes["aria-live"] = "polite";

        bool hasHeader = !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description);
        var children = new NodeList(3);

        if (hasHeader || ShowControls)
        {
            children.Add(BuildOptionalHeader(tokens, hasHeader));
        }

        children.Add(plotContainer);

        if (ShowLegend && _model.Segments.Count > 0)
        {
            var legItems = new NodeList(_model.Segments.Count);
            for (int k = 0; k < _model.Segments.Count; k++)
            {
                var seg = _model.Segments[k];
                Color col = seg.Color ?? AdvChartParts.SeriesColor(tokens, k);
                var dot = new Span
                {
                    Class = "size-2.5 rounded-[3px] shrink-0",
                    Style = $"background-color: {AdvChartExport.ToHex(col)};",
                };
                dot.Attributes["aria-hidden"] = "true";
                legItems.Add(new Div
                {
                    Class = "inline-flex items-center gap-1.5 text-xs text-secondary",
                    Children = [dot, new UIText(seg.Label)],
                });
            }
            var legend = new Div
            {
                Class = "mt-2 flex flex-wrap items-center gap-x-4 gap-y-1",
                Children = legItems,
            };
            legend.Attributes["data-slot"] = "arc-funnel-legend";
            children.Add(legend);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Children = children,
        };
        if (Width > 0f)
        {
            root.Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", MathF.Max(160f, Width));
        }

        string defaultRootClass = hasHeader
            ? "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground"
            : "flex w-full flex-col text-foreground";

        var styled = AdvChartParts.Style(root, "arc-funnel-chart", defaultRootClass, Class, Rest);
        styled.Attributes["data-view"] = ResolvedView;
        styled.Attributes["data-orientation"] = _metrics.IsVertical ? "vertical" : "horizontal";
        styled.Attributes["data-flow"] = EffectiveFlowActive ? "true" : "false";
        return styled;
    }

    private Node BuildOptionalHeader(ArcDesignTokens tokens, bool hasHeader)
    {
        var row = new Div { Class = "flex flex-wrap items-center justify-between gap-2" };

        if (hasHeader)
        {
            var left = new Div { Class = "flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title))
            {
                left.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                left.Children.Add(new UIText(Description) { Class = "text-xs text-secondary" });
            }
            row.Children.Add(left);
        }

        if (ShowControls)
        {
            var right = new Div { Class = "flex flex-wrap items-center gap-2" };
            string currentView = ResolvedView;

            if (_model.Segments.Count >= 2 && View is null)
            {
                var pills = new NodeList(_model.Segments.Count + 2);
                pills.Add(BuildControlPill(FunnelModel.TotalView, "Total", currentView));
                pills.Add(BuildControlPill(FunnelModel.SplitView, "Split", currentView));
                for (int k = 0; k < _model.Segments.Count; k++)
                {
                    pills.Add(BuildControlPill(_model.Segments[k].Key, _model.Segments[k].Label, currentView));
                }
                right.Children.Add(new Div
                {
                    Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5",
                    Children = pills,
                });
            }

            bool flowOn = EffectiveFlowFlag;
            var flowBtn = new UIButton
            {
                Class = AdvChartParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    flowOn
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-surface text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _internalFlowSet = true;
                    _internalFlow = !flowOn;
                    UpdateFlow();
                    _controlsVersion.Value = _controlsVersion.Peek() + 1;
                },
                Children =
                [
                    new Span { Class = AdvChartParts.Cn("size-1.5 rounded-pill", flowOn ? "bg-accent" : "bg-muted") },
                    new UIText("Flow"),
                ],
            };
            flowBtn.Attributes["type"] = "button";
            flowBtn.Attributes["aria-pressed"] = flowOn ? "true" : "false";
            flowBtn.Attributes["data-slot"] = "arc-funnel-flow-toggle";
            right.Children.Add(flowBtn);

            row.Children.Add(right);
        }

        return row;
    }

    private UIButton BuildControlPill(string key, string label, string activeView)
    {
        bool active = string.Equals(key, activeView, StringComparison.Ordinal);
        var btn = new UIButton(label)
        {
            Key = key,
            Class = AdvChartParts.Cn(
                "h-6 rounded-pill border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
            OnClick = _ => SetView(key),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-funnel-view";
        return btn;
    }

    private string BuildAccessibleLabel()
    {
        string baseName = Label ?? Title ?? "Funnel chart";
        return Reading is { } r ? $"{baseName}. {r}" : $"{baseName}. Arrow keys move between the steps.";
    }

    // ---- Model & Spring State ---------------------------------------------------------------------------------

    private void RebuildModel(IReadOnlyList<FunnelStage> stages, IReadOnlyList<FunnelSegment> segments, bool fullMotion)
    {
        bool wasPrimed = _primed;
        var previous = _model;
        _model = new FunnelModel(stages, segments);
        ReshapeBand(previous);

        _primed = true;
        _lastResolvedView = ResolvedView;

        if (!wasPrimed)
        {
            _revealed = true;
            _model.FillTargets(_targets, EffectiveView, GapFraction);
            if (AnimateReveal && fullMotion)
            {
                _revealFade.Jump(0.0);
                _revealFade.AnimateTo(1.0, FunnelMotionSpecs.RevealFadeSeconds, allowMotion: true);
                _band.AnimateTo(_targets, FunnelMotionSpecs.RevealSpring, allowMotion: true);
            }
            else
            {
                _revealFade.Jump(1.0);
                _band.Jump(_targets);
            }
            SyncNumbers(roll: false);
            UpdateFlow();
        }
        else
        {
            ShowCurrentData(FunnelMotionSpecs.MorphSpring, allowRoll: fullMotion, fullMotion: fullMotion);
        }
    }

    private void ReshapeBand(FunnelModel previous)
    {
        var model = _model;
        _targets = new double[model.SpringLength];
        _paintBandBuffer = new double[model.SpringLength];
        _band.Reshape(model.SpringLength, (oldValues, oldVelocities, values, velocities) =>
        {
            if (oldValues.Length == 0)
            {
                return;
            }
            int oldStages = previous.StageCount;
            for (int k = 0; k < model.LayerCount; k++)
            {
                int oldLayer = FindOldLayer(previous, model, k);
                if (oldLayer < 0)
                {
                    continue;
                }
                for (int i = 0; i < model.StageCount; i++)
                {
                    int oldStage = FindOldStage(previous, model, i);
                    if (oldStage < 0)
                    {
                        continue;
                    }
                    int from = FunnelModel.SpringIndex(oldLayer, oldStage, oldStages);
                    int to = FunnelModel.SpringIndex(k, i, model.StageCount);
                    values[to] = oldValues[from];
                    values[to + 1] = oldValues[from + 1];
                    velocities[to] = oldVelocities[from];
                    velocities[to + 1] = oldVelocities[from + 1];
                }
            }
            values[^1] = oldValues[^1];
            velocities[^1] = oldVelocities[^1];
        });
    }

    private static int FindOldLayer(FunnelModel previous, FunnelModel model, int layer)
    {
        if (model.Segments.Count == 0 || previous.Segments.Count == 0)
        {
            return layer == 0 && previous.LayerCount > 0 ? 0 : -1;
        }
        for (int k = 0; k < previous.Segments.Count; k++)
        {
            if (string.Equals(previous.Segments[k].Key, model.Segments[layer].Key, StringComparison.Ordinal))
            {
                return k;
            }
        }
        return -1;
    }

    private static int FindOldStage(FunnelModel previous, FunnelModel model, int stage)
    {
        for (int i = 0; i < previous.StageCount; i++)
        {
            if (string.Equals(previous.Stages[i].Key, model.Stages[stage].Key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void SyncViewChange()
    {
        bool full = IsFullMotion;
        _lastResolvedView = ResolvedView;
        ShowCurrentData(FunnelMotionSpecs.MorphSpring, allowRoll: full, fullMotion: full);
        InvalidateSurface();
        if (NeedsAnimationLoop())
        {
            EnsureLoop();
        }
    }

    private void ShowCurrentData(in SpringSpec spring, bool allowRoll, bool fullMotion)
    {
        if (_activeIndex is { } active && !IsValidIndex(active))
        {
            _activeIndex = null;
        }
        _model.FillTargets(_targets, EffectiveView, GapFraction);
        if (_revealed)
        {
            _band.AnimateTo(_targets, spring, fullMotion);
        }
        _tipSignature = null;
        SyncNumbers(roll: allowRoll && fullMotion && _revealed);
        SyncHighlight(fullMotion);
        SyncTooltip(ArcThemeManager.PeekTokens(), fullMotion);
        UpdateFlow();
        InvalidateSurface();
        if (NeedsAnimationLoop())
        {
            EnsureLoop();
        }
    }

    private void RefreshTargets(bool fullMotion)
    {
        _model.FillTargets(_targets, EffectiveView, GapFraction);
        if (!_revealed)
        {
            return;
        }
        if (_band.IsAnimating && fullMotion)
        {
            _band.AnimateTo(_targets, FunnelMotionSpecs.MorphSpring, allowMotion: true);
        }
        else
        {
            _band.Jump(_targets);
        }
    }

    private void SyncNumbers(bool roll)
    {
        int count = _model.StageCount;
        bool resized = _counts.Length != count;
        if (resized)
        {
            _counts = new FunnelRollSlot[count];
            _rates = new FunnelRollSlot[count];
            _drops = new FunnelRollSlot[count];
            roll = false;
        }
        if (count == 0)
        {
            return;
        }

        string view = ResolvedView;
        bool empty = _model.IsEmpty(view);
        bool changed = false;

        for (int i = 0; i < count; i++)
        {
            double value = empty ? 0.0 : _model.CountAt(view, i);
            double rate = empty ? 0.0 : _model.FromPrevious(view, i);
            double drop = empty ? 0.0 : _model.DropOff(view, i);
            string countText = FormatCount(value);
            string rateText = FunnelFormatting.Percent(rate);
            string dropText = i == 0 ? string.Empty : "\u2193 " + FormatCount(drop);

            changed |= _counts[i].Set(countText, value, roll);
            changed |= _rates[i].Set(rateText, rate, roll);
            changed |= _drops[i].Set(dropText, drop, roll);
        }

        if (changed && roll)
        {
            _roll.Jump(0.0);
            _roll.AnimateTo(1.0, allowMotion: true);
        }
        else if (!roll)
        {
            _roll.Jump(1.0);
        }
    }

    private void ClearSlotRolls()
    {
        for (int i = 0; i < _counts.Length; i++)
        {
            _counts[i].ClearRoll();
            _rates[i].ClearRoll();
            _drops[i].ClearRoll();
        }
    }

    private void UpdateFlow()
    {
        _sim.SetModel(_model, ResolvedView);
        if (EffectiveFlowActive)
        {
            _sim.WarmUp();
            EnsureLoop();
        }
        else if (!NeedsAnimationLoop())
        {
            StopLoop();
        }
        InvalidateSurface();
    }

    // ---- Pointer & Keyboard Interaction (ZERO DOM rebuilds!) --------------------------------------------------

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (Width > 0f || box.Width <= 4f)
        {
            return;
        }
        if (MathF.Abs(box.Width - _surfaceWidth) <= 0.5f && _hasMeasuredWidth)
        {
            return;
        }
        bool wasVertical = _metrics.IsVertical;
        double oldThickness = _metrics.Thickness;
        float oldHeight = _metrics.Height;

        _surfaceWidth = box.Width;
        _hasMeasuredWidth = true;
        _metrics = FunnelRenderer.ComputeMetrics(box.Width, _model.StageCount, Orientation, EffectiveBandHeight, VerticalRowHeight, HeaderGap);

        if (Math.Abs(_metrics.Thickness - oldThickness) > 0.25)
        {
            RefreshTargets(IsFullMotion);
        }
        if (_activeIndex is not null)
        {
            SyncTooltip(ArcThemeManager.PeekTokens(), IsFullMotion);
        }

        if (wasVertical != _metrics.IsVertical || MathF.Abs(_metrics.Height - oldHeight) > 0.5f)
        {
            _layoutVersion.Value = _layoutVersion.Peek() + 1;
        }
        else
        {
            InvalidateSurface();
        }
    }

    private Point ToSurfaceLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width > 0f)
            {
                return new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
            }
        }
        return e.Position;
    }

    private int IndexAt(Point local)
    {
        if (_model.StageCount <= 0)
        {
            return 0;
        }
        double pos = _metrics.IsVertical ? local.Y : local.X;
        double extent = _metrics.ColumnExtent <= 0.0 ? 1.0 : _metrics.ColumnExtent;
        return (int)FunnelFormatting.Clamp(Math.Floor(pos / extent), 0.0, Math.Max(0, _model.StageCount - 1));
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (IsEmptyView)
        {
            return;
        }
        if (e.PointerType != PointerType.Touch || _touchDown)
        {
            ApplyActiveIndex(IndexAt(ToSurfaceLocal(e)), raiseEvent: true);
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (IsEmptyView)
        {
            return;
        }
        _touchDown = e.PointerType == PointerType.Touch;
        int idx = IndexAt(ToSurfaceLocal(e));
        ApplyActiveIndex(idx, raiseEvent: true);
        if (idx >= 0 && idx < _model.StageCount)
        {
            OnStageClick?.Invoke(_model.Stages[idx]);
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        _touchDown = false;
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_touchDown)
        {
            _touchDown = false;
            ApplyActiveIndex(null, raiseEvent: true);
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType != PointerType.Touch)
        {
            ApplyActiveIndex(null, raiseEvent: true);
        }
    }

    private void OnPlotFocus(FocusEvent e)
    {
        _focusVisible = true;
        if (_activeIndex is null && !IsEmptyView)
        {
            ApplyActiveIndex(0, raiseEvent: true);
        }
        InvalidateSurface();
    }

    private void OnPlotBlur(FocusEvent e)
    {
        _focusVisible = false;
        ApplyActiveIndex(null, raiseEvent: true);
        InvalidateSurface();
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || IsEmptyView)
        {
            return;
        }
        int last = _model.StageCount - 1;
        switch (e.Key)
        {
            case "ArrowRight":
            case "ArrowDown":
                _focusVisible = true;
                ApplyActiveIndex(_activeIndex is { } next ? Math.Min(next + 1, last) : 0, raiseEvent: true);
                e.PreventDefault();
                break;
            case "ArrowLeft":
            case "ArrowUp":
                _focusVisible = true;
                ApplyActiveIndex(_activeIndex is { } prev ? Math.Max(prev - 1, 0) : 0, raiseEvent: true);
                e.PreventDefault();
                break;
            case "Home":
                _focusVisible = true;
                ApplyActiveIndex(0, raiseEvent: true);
                e.PreventDefault();
                break;
            case "End":
                _focusVisible = true;
                ApplyActiveIndex(last, raiseEvent: true);
                e.PreventDefault();
                break;
            case "Enter":
            case " ":
                if (_activeIndex is { } active && IsValidIndex(active))
                {
                    OnStageClick?.Invoke(_model.Stages[active]);
                    e.PreventDefault();
                }
                break;
            case "Escape" when _activeIndex is not null:
                ApplyActiveIndex(null, raiseEvent: true);
                e.PreventDefault();
                break;
        }
    }

    private void ApplyActiveIndex(int? index, bool raiseEvent)
    {
        int? normalized = IsValidIndex(index) ? index : null;
        if (_activeIndex == normalized)
        {
            return;
        }
        _activeIndex = normalized;

        bool full = IsFullMotion;
        SyncHighlight(full);
        SyncTooltip(ArcThemeManager.PeekTokens(), full);
        InvalidateSurface();
        if (NeedsAnimationLoop())
        {
            EnsureLoop();
        }

        if (raiseEvent)
        {
            string view = ResolvedView;
            var args = normalized is { } idx
                ? new FunnelActiveIndexChangedEventArgs(
                    idx,
                    _model.Stages[idx],
                    _model.CountAt(view, idx),
                    _model.FromPrevious(view, idx),
                    _model.FromFirst(view, idx))
                : new FunnelActiveIndexChangedEventArgs(null, null, 0.0, 0.0, 0.0);
            OnActiveIndexChanged?.Invoke(args);
            ActiveIndexChanged?.Invoke(this, args);
        }
    }

    private void SyncHighlight(bool fullMotion)
    {
        bool valid = IsValidIndex(_activeIndex);
        if (valid)
        {
            bool wasShown = _highlightOpacity.Target > 0.001 || _highlightOpacity.Value > 0.001;
            if (fullMotion && wasShown)
            {
                _highlightAt.AnimateTo(_activeIndex!.Value, allowMotion: true);
            }
            else
            {
                _highlightAt.Jump(_activeIndex!.Value);
            }
        }
        _highlightOpacity.AnimateTo(valid ? 1.0 : 0.0, FunnelMotionSpecs.FastTweenSeconds, fullMotion);
    }

    private void SyncTooltip(ArcDesignTokens tokens, bool fullMotion)
    {
        if (!ShowTooltip || _activeIndex is not { } index || !IsValidIndex(index) || _metrics.Width <= 0f)
        {
            _tipBox = null;
            if (_tipOpen)
            {
                _tipOpen = false;
                _tipPresence.AnimateTo(0.0, FunnelMotionSpecs.FastTweenSeconds, fullMotion);
            }
            return;
        }

        string view = ResolvedView;
        string signature = $"{index}|{view}|{(tokens.IsDark ? 1 : 0)}|{Unit}|{ValueFormatter?.GetHashCode() ?? 0}";
        if (!string.Equals(signature, _tipSignature, StringComparison.Ordinal))
        {
            _tipSignature = signature;
            _tipRows.Clear();
            float xs = FunnelRenderer.TypeXS;
            float sm = FunnelRenderer.TypeSM;

            _tipRows.Add(new FunnelTooltipRow(
                LeftText: StageName(_model.Stages[index]),
                RightText: null,
                LeftSize: xs,
                RightSize: xs,
                LeftWeight: FontWeight.Normal,
                RightWeight: FontWeight.Normal,
                LeftColor: tokens.TextSecondary,
                RightColor: tokens.Foreground,
                RightTabular: false,
                Swatch: null,
                MarginTop: 0.0,
                MinHeight: xs * 1.5));

            _tipRows.Add(new FunnelTooltipRow(
                LeftText: "Count",
                RightText: FormatCount(_model.CountAt(view, index)),
                LeftSize: xs,
                RightSize: sm,
                LeftWeight: FontWeight.Normal,
                RightWeight: FontWeight.Medium,
                LeftColor: tokens.TextMuted,
                RightColor: tokens.Foreground,
                RightTabular: true,
                Swatch: null,
                MarginTop: 2.0,
                MinHeight: sm * 1.4));

            _tipRows.Add(new FunnelTooltipRow(
                LeftText: "From previous",
                RightText: FunnelFormatting.Percent(_model.FromPrevious(view, index), 1),
                LeftSize: xs,
                RightSize: xs,
                LeftWeight: FontWeight.Normal,
                RightWeight: FontWeight.Normal,
                LeftColor: tokens.TextMuted,
                RightColor: tokens.Foreground,
                RightTabular: true,
                Swatch: null,
                MarginTop: 0.0,
                MinHeight: xs * 1.5));

            _tipRows.Add(new FunnelTooltipRow(
                LeftText: "From first",
                RightText: FunnelFormatting.Percent(_model.FromFirst(view, index), 1),
                LeftSize: xs,
                RightSize: xs,
                LeftWeight: FontWeight.Normal,
                RightWeight: FontWeight.Normal,
                LeftColor: tokens.TextMuted,
                RightColor: tokens.Foreground,
                RightTabular: true,
                Swatch: null,
                MarginTop: 0.0,
                MinHeight: xs * 1.5));

            if (index > 0)
            {
                _tipRows.Add(new FunnelTooltipRow(
                    LeftText: "Dropped",
                    RightText: "\u2193 " + FormatCount(_model.DropOff(view, index)),
                    LeftSize: xs,
                    RightSize: xs,
                    LeftWeight: FontWeight.Normal,
                    RightWeight: FontWeight.Normal,
                    LeftColor: tokens.TextMuted,
                    RightColor: tokens.Foreground,
                    RightTabular: true,
                    Swatch: null,
                    MarginTop: 0.0,
                    MinHeight: xs * 1.5));
            }

            if (string.Equals(view, FunnelModel.SplitView, StringComparison.Ordinal))
            {
                for (int k = 0; k < _model.Segments.Count; k++)
                {
                    _tipRows.Add(new FunnelTooltipRow(
                        LeftText: _model.Segments[k].Label,
                        RightText: FormatCount(_model.LayerCountAt(k, index)),
                        LeftSize: xs,
                        RightSize: xs,
                        LeftWeight: FontWeight.Normal,
                        RightWeight: FontWeight.Normal,
                        LeftColor: tokens.TextMuted,
                        RightColor: tokens.Foreground,
                        RightTabular: true,
                        Swatch: FunnelRenderer.LayerColor(tokens, _model, k, 1.0),
                        MarginTop: k == 0 ? 4.0 : 0.0,
                        MinHeight: xs * 1.5));
                }
            }

            _tipSize = _renderer.MeasureTooltip(_lastTextEngine, _tipRows);
        }

        var box = PlaceTooltip(index, _tipSize);
        _tipBox = box;
        var targetOrigin = new Point(box.X, box.Y);
        if ((!_tipOpen && _tipPresence.Value <= 0.001) || !fullMotion)
        {
            _tipPosition.Jump(targetOrigin);
        }
        else
        {
            _tipPosition.AnimateTo(targetOrigin, allowMotion: true);
        }
        if (!_tipOpen)
        {
            _tipOpen = true;
            _tipPresence.AnimateTo(1.0, FunnelMotionSpecs.FastTweenSeconds, fullMotion);
        }
    }

    /// <summary>Beside the column, flipped to the other side near an edge, and always inside the chart.</summary>
    private Rect PlaceTooltip(int index, Size size)
    {
        const double gap = 10.0;
        var column = _metrics.ColumnRect(index);
        double x;
        double y;
        if (_metrics.IsVertical)
        {
            x = 0.0;
            y = column.Top - size.Height - gap;
            if (y < 0.0)
            {
                y = column.Bottom + gap;
            }
        }
        else
        {
            x = column.Right + gap;
            if (x + size.Width > _metrics.Width)
            {
                x = column.Left - gap - size.Width;
            }
            y = _metrics.BandCenter - size.Height * 0.5;
        }
        return new Rect(
            (float)FunnelFormatting.Clamp(x, 0.0, Math.Max(0.0, _metrics.Width - size.Width)),
            (float)FunnelFormatting.Clamp(y, 0.0, Math.Max(0.0, _metrics.Height - size.Height)),
            size.Width,
            size.Height);
    }

    // ---- Animation & Flow Frame Loop (InvalidatePaint ONLY — ZERO DOM Rebuilds!) ------------------------------

    private bool NeedsAnimationLoop() =>
        _band.IsAnimating
        || _highlightAt.IsAnimating
        || _highlightOpacity.IsAnimating
        || _roll.IsAnimating
        || _revealFade.IsAnimating
        || _tipPosition.IsAnimating
        || _tipPresence.IsAnimating
        || EffectiveFlowActive;

    private Action? _onTickDelegate;

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _onTickDelegate ??= OnTick;
        _loopTimer = clock.Schedule(FunnelMotionSpecs.FrameInterval, _onTickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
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

        if (DemoViewport.Enabled && EffectiveFlowActive &&
            (_viewport ??= new(_rootRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001)
        {
            dt = 1.0 / 60.0;
        }
        else if (dt > FunnelMotionSpecs.MaxFrameDt)
        {
            dt = FunnelMotionSpecs.MaxFrameDt;
        }

        bool any = false;
        any |= _band.Advance(dt);
        any |= _highlightAt.Advance(FunnelMotionSpecs.SnappySpring, dt, posEps: 0.001, velEps: 0.005);
        any |= _highlightOpacity.Advance(dt);
        bool rollMoved = _roll.Advance(FunnelMotionSpecs.RollSpring, dt, posEps: 0.001, velEps: 0.005);
        if (!rollMoved && _roll.Value >= 0.999)
        {
            ClearSlotRolls();
        }
        any |= rollMoved;
        any |= _revealFade.Advance(dt);
        any |= _tipPosition.Advance(FunnelMotionSpecs.SnappySpring, dt);
        any |= _tipPresence.Advance(dt);

        if (EffectiveFlowActive)
        {
            _sim.Step(dt);
            any = true;
        }

        InvalidateSurface();

        if (any && NeedsAnimationLoop() && Root?.Clock is { } nextClock)
        {
            _onTickDelegate ??= OnTick;
            _loopTimer = nextClock.Schedule(FunnelMotionSpecs.FrameInterval, _onTickDelegate);
        }
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- Surface Paint ----------------------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var textEngine = ctx.TextEngine;
        if (textEngine is not null)
        {
            _lastTextEngine = textEngine;
        }

        // Recompute tooltip dimensions once TextEngine is available if first measured before mount
        if (_activeIndex is { } idx && IsValidIndex(idx) && textEngine is not null && _tipRows.Count > 0)
        {
            var measured = _renderer.MeasureTooltip(textEngine, _tipRows);
            if (MathF.Abs(measured.Width - _tipSize.Width) > 0.5f || MathF.Abs(measured.Height - _tipSize.Height) > 0.5f)
            {
                _tipSize = measured;
                var box = PlaceTooltip(idx, _tipSize);
                _tipBox = box;
                if (!_tipPosition.IsAnimating)
                {
                    _tipPosition.Jump(new Point(box.X, box.Y));
                }
            }
        }

        var span = _band.Values;
        if (_paintBandBuffer.Length != span.Length)
        {
            _paintBandBuffer = new double[span.Length];
        }
        span.CopyTo(_paintBandBuffer);

        var paintState = new FunnelRenderer.PaintState
        {
            Tokens = tokens,
            Model = _model,
            Metrics = _metrics,
            BandValues = _paintBandBuffer,
            IsRevealed = _revealed,
            RevealFade = _revealFade.Value,
            IsEmptyView = IsEmptyView,
            EmptyLabel = EmptyLabel,
            HighlightAt = _highlightAt.Value,
            HighlightOpacity = _highlightOpacity.Value,
            HighlightRadius = HighlightRadius,
            RollProgress = _roll.Value,
            Counts = _counts,
            Rates = _rates,
            Drops = _drops,
            DrawFlow = EffectiveFlowActive,
            FlowSim = _sim,
            DotRadius = DotRadius,
            ShowFocusRing = _focusVisible && !IsEmptyView,
            TooltipRows = _tipRows,
            TooltipOrigin = _tipPosition.Value,
            TooltipSize = _tipSize,
            TooltipPresence = _tipPresence.Value,
        };

        _renderer.Paint(ctx.DrawingContext, textEngine, in paintState);
    }
}
