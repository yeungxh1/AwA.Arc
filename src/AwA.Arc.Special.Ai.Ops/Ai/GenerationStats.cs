using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Live AI generation telemetry strip (1:1 port of official <c>TKCode.Arc.GenerationStats</c>) built on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Model mark (custom SVG or rounded monogram), truncated model name, crossfading status glyph + word
///     (<c>Waiting</c>, <c>Streaming</c>, <c>Done in 4.18s</c>, <c>Stopped at 1.90s</c>, <c>Failed</c>, <c>Idle</c>)
///     with 0.8 s quarter-arc spinner, 330 ms self-drawing Done checkmark, and Details disclosure button.</item>
///   <item>Four hairline-separated cells (<c>First token</c>, <c>Speed</c> with 56×20 EMA-smoothed sparkline,
///     <c>Output</c>, <c>Cost</c>) with 100 ms linear-gliding tabular digits (<c>tnum</c>) and monotonic width
///     reservation; collapses to a 2×2 grid below 600 px and icon-only Details + hidden Rate column below 440 px.</item>
///   <item>Quiet wrapping <see cref="GenerationStatsVariant.Inline"/> strip variant for under chat messages.</item>
///   <item>Expandable breakdown with two-segment pill latency bar (<c>First token</c>, <c>Generation</c>, <c>Total</c>),
///     6-row token/rate/cost table, footnote, and AOT-safe JSON copy button.</item>
///   <item>Deterministic multi-run <see cref="GenerationStatsSimulation"/> with error + retry recovery, Light/Dark
///     OKLCH palette, <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance, and zero idle timers when settled.</item>
/// </list>
/// </summary>
public sealed partial class GenerationStats : Component
{
    /// <summary>Everything shown, computed once per refresh from app data (or the simulation) and the clock.</summary>
    internal readonly record struct Readout(
        GenerationStatus Status,
        GenerationModel? Model,
        GenerationUsage Usage,
        GenerationPricing? Pricing,
        string? Error,
        double? TtftMs,
        bool TtftLive,
        double? TotalMs,
        double? SpeedValue,
        double? CostUsd);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly GenerationUsage s_noUsage = new();

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> HeadSurfaceRef = new();
        public readonly Ref<Element> InlineModelSurfaceRef = new();
        public readonly Ref<Element> InlineStatusSurfaceRef = new();
        public readonly Ref<Element> DetailsBtnRef = new();
        public readonly Ref<Element> DetailsSurfaceRef = new();
        public readonly Ref<Element> CellLinesSurfaceRef = new();
        public readonly Ref<Element> TtftCellRef = new();
        public readonly Ref<Element> SpeedCellRef = new();
        public readonly Ref<Element> OutputCellRef = new();
        public readonly Ref<Element> CostCellRef = new();
        public readonly Ref<Element> TtftSurfaceRef = new();
        public readonly Ref<Element> SpeedSurfaceRef = new();
        public readonly Ref<Element> OutputSurfaceRef = new();
        public readonly Ref<Element> CostSurfaceRef = new();
        public readonly Ref<Element> SparklineSurfaceRef = new();
        public readonly Ref<Element> BreakdownSurfaceRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> RetryBtnRef = new();
        public readonly Ref<Element> ErrorTextRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly GenerationStatsHeaderEngine Header = new();
        public readonly GenerationStatsNumberEngine Ttft = new();
        public readonly GenerationStatsNumberEngine Speed = new();
        public readonly GenerationStatsNumberEngine Output = new();
        public readonly GenerationStatsNumberEngine Cost = new();
        public readonly GenerationStatsSparklineEngine Sparkline = new();
        public readonly GenerationStatsCellLinesEngine CellLines = new();
        public readonly GenerationStatsBreakdownEngine Breakdown = new();
        public readonly GenerationStatsDetailsButtonEngine DetailsBtn = new();
        public readonly GenerationStatsCopyIconEngine CopyIcon = new();

        public readonly Dictionary<(string Text, float Size, float MaxW), TextLayout> CellTextCache = new(24);
        public readonly List<double> Samples = new(GenerationStatsFormat.MaxSpeedSamples);
        public readonly List<string> Announcements = [];

        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
        public Action OnSimChanged = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureCardHead = null!;
        public Action<DrawingSurfacePaintContext> PaintCardHead = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureInlineModel = null!;
        public Action<DrawingSurfacePaintContext> PaintInlineModel = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureInlineStatus = null!;
        public Action<DrawingSurfacePaintContext> PaintInlineStatus = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureDetailsBtn = null!;
        public Action<DrawingSurfacePaintContext> PaintDetailsBtn = null!;
        public Action<DrawingSurfacePaintContext> PaintCellLines = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureTtftCell = null!;
        public Action<DrawingSurfacePaintContext> PaintTtftCell = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureSpeedCell = null!;
        public Action<DrawingSurfacePaintContext> PaintSpeedCell = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureOutputCell = null!;
        public Action<DrawingSurfacePaintContext> PaintOutputCell = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureCostCell = null!;
        public Action<DrawingSurfacePaintContext> PaintCostCell = null!;
        public Action<DrawingSurfacePaintContext> PaintSparkline = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureInlineTtft = null!;
        public Action<DrawingSurfacePaintContext> PaintInlineTtft = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureInlineSpeed = null!;
        public Action<DrawingSurfacePaintContext> PaintInlineSpeed = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureInlineOutput = null!;
        public Action<DrawingSurfacePaintContext> PaintInlineOutput = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureInlineCost = null!;
        public Action<DrawingSurfacePaintContext> PaintInlineCost = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureBreakdown = null!;
        public Action<DrawingSurfacePaintContext> PaintBreakdown = null!;
        public Action<DrawingSurfacePaintContext> PaintCopyIcon = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.CellLines.IsGrid = _narrow;
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;
        rt.OnSimChanged = OnDataChanged;

        rt.MeasureCardHead = ctx => rt.Header.MeasureCardHead(ctx.AvailableWidth);
        rt.PaintCardHead = PaintCardHeadSurface;
        rt.MeasureInlineModel = ctx => rt.Header.MeasureInlineModel(ctx.TextEngine);
        rt.PaintInlineModel = PaintInlineModelSurface;
        rt.MeasureInlineStatus = ctx => rt.Header.MeasureInlineStatus(ctx.TextEngine);
        rt.PaintInlineStatus = PaintInlineStatusSurface;
        rt.MeasureDetailsBtn = ctx => rt.DetailsBtn.Measure(ctx.TextEngine);
        rt.PaintDetailsBtn = PaintDetailsBtnSurface;
        rt.PaintCellLines = PaintCellLinesSurface;

        rt.MeasureTtftCell = MeasureCardCell;
        rt.PaintTtftCell = PaintTtftCellSurface;
        rt.MeasureSpeedCell = MeasureCardCell;
        rt.PaintSpeedCell = PaintSpeedCellSurface;
        rt.MeasureOutputCell = MeasureCardCell;
        rt.PaintOutputCell = PaintOutputCellSurface;
        rt.MeasureCostCell = MeasureCardCell;
        rt.PaintCostCell = PaintCostCellSurface;
        rt.PaintSparkline = PaintSparklineSurface;

        rt.MeasureInlineTtft = ctx => MeasureInlineMetric(ctx.TextEngine, rt.Ttft, EffectiveLabels.ToFirstToken);
        rt.PaintInlineTtft = ctx => PaintInlineMetric(ctx, rt.Ttft, EffectiveLabels.ToFirstToken);
        rt.MeasureInlineSpeed = ctx => MeasureInlineMetric(ctx.TextEngine, rt.Speed, null);
        rt.PaintInlineSpeed = ctx => PaintInlineMetric(ctx, rt.Speed, null);
        rt.MeasureInlineOutput = ctx => MeasureInlineMetric(ctx.TextEngine, rt.Output, EffectiveLabels.TokensUnit);
        rt.PaintInlineOutput = ctx => PaintInlineMetric(ctx, rt.Output, EffectiveLabels.TokensUnit);
        rt.MeasureInlineCost = ctx => MeasureInlineMetric(ctx.TextEngine, rt.Cost, null);
        rt.PaintInlineCost = ctx => PaintInlineMetric(ctx, rt.Cost, null);

        rt.MeasureBreakdown = ctx => rt.Breakdown.Measure(ctx.TextEngine, ctx.AvailableWidth);
        rt.PaintBreakdown = PaintBreakdownSurface;
        rt.PaintCopyIcon = PaintCopyIconSurface;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _headSurfaceRef => Rt.HeadSurfaceRef;
    private Ref<Element> _inlineModelSurfaceRef => Rt.InlineModelSurfaceRef;
    private Ref<Element> _inlineStatusSurfaceRef => Rt.InlineStatusSurfaceRef;
    private Ref<Element> _detailsBtnRef => Rt.DetailsBtnRef;
    private Ref<Element> _detailsSurfaceRef => Rt.DetailsSurfaceRef;
    private Ref<Element> _cellLinesSurfaceRef => Rt.CellLinesSurfaceRef;
    private Ref<Element> _ttftCellRef => Rt.TtftCellRef;
    private Ref<Element> _speedCellRef => Rt.SpeedCellRef;
    private Ref<Element> _outputCellRef => Rt.OutputCellRef;
    private Ref<Element> _costCellRef => Rt.CostCellRef;
    private Ref<Element> _ttftSurfaceRef => Rt.TtftSurfaceRef;
    private Ref<Element> _speedSurfaceRef => Rt.SpeedSurfaceRef;
    private Ref<Element> _outputSurfaceRef => Rt.OutputSurfaceRef;
    private Ref<Element> _costSurfaceRef => Rt.CostSurfaceRef;
    private Ref<Element> _sparklineSurfaceRef => Rt.SparklineSurfaceRef;
    private Ref<Element> _breakdownSurfaceRef => Rt.BreakdownSurfaceRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _retryBtnRef => Rt.RetryBtnRef;
    private Ref<Element> _errorTextRef => Rt.ErrorTextRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private GenerationStatsHeaderEngine _header => Rt.Header;
    private GenerationStatsNumberEngine _ttft => Rt.Ttft;
    private GenerationStatsNumberEngine _speed => Rt.Speed;
    private GenerationStatsNumberEngine _output => Rt.Output;
    private GenerationStatsNumberEngine _cost => Rt.Cost;
    private GenerationStatsSparklineEngine _sparkline => Rt.Sparkline;
    private GenerationStatsCellLinesEngine _cellLines => Rt.CellLines;
    private GenerationStatsBreakdownEngine _breakdown => Rt.Breakdown;
    private GenerationStatsDetailsButtonEngine _detailsBtn => Rt.DetailsBtn;
    private GenerationStatsCopyIconEngine _copyIcon => Rt.CopyIcon;

    private TextEngine? _cellLabelEngine;
    private Dictionary<(string Text, float Size, float MaxW), TextLayout> _cellTextCache => Rt.CellTextCache;

    private List<double> _samples => Rt.Samples;
    private List<string> _announcements => Rt.Announcements;

    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action _onSimChanged => Rt.OnSimChanged;
    private Func<DrawingSurfaceMeasureContext, Size> _measureCardHead => Rt.MeasureCardHead;
    private Action<DrawingSurfacePaintContext> _paintCardHead => Rt.PaintCardHead;
    private Func<DrawingSurfaceMeasureContext, Size> _measureInlineModel => Rt.MeasureInlineModel;
    private Action<DrawingSurfacePaintContext> _paintInlineModel => Rt.PaintInlineModel;
    private Func<DrawingSurfaceMeasureContext, Size> _measureInlineStatus => Rt.MeasureInlineStatus;
    private Action<DrawingSurfacePaintContext> _paintInlineStatus => Rt.PaintInlineStatus;
    private Func<DrawingSurfaceMeasureContext, Size> _measureDetailsBtn => Rt.MeasureDetailsBtn;
    private Action<DrawingSurfacePaintContext> _paintDetailsBtn => Rt.PaintDetailsBtn;
    private Action<DrawingSurfacePaintContext> _paintCellLines => Rt.PaintCellLines;
    private Func<DrawingSurfaceMeasureContext, Size> _measureTtftCell => Rt.MeasureTtftCell;
    private Action<DrawingSurfacePaintContext> _paintTtftCell => Rt.PaintTtftCell;
    private Func<DrawingSurfaceMeasureContext, Size> _measureSpeedCell => Rt.MeasureSpeedCell;
    private Action<DrawingSurfacePaintContext> _paintSpeedCell => Rt.PaintSpeedCell;
    private Func<DrawingSurfaceMeasureContext, Size> _measureOutputCell => Rt.MeasureOutputCell;
    private Action<DrawingSurfacePaintContext> _paintOutputCell => Rt.PaintOutputCell;
    private Func<DrawingSurfaceMeasureContext, Size> _measureCostCell => Rt.MeasureCostCell;
    private Action<DrawingSurfacePaintContext> _paintCostCell => Rt.PaintCostCell;
    private Action<DrawingSurfacePaintContext> _paintSparkline => Rt.PaintSparkline;
    private Func<DrawingSurfaceMeasureContext, Size> _measureInlineTtft => Rt.MeasureInlineTtft;
    private Action<DrawingSurfacePaintContext> _paintInlineTtft => Rt.PaintInlineTtft;
    private Func<DrawingSurfaceMeasureContext, Size> _measureInlineSpeed => Rt.MeasureInlineSpeed;
    private Action<DrawingSurfacePaintContext> _paintInlineSpeed => Rt.PaintInlineSpeed;
    private Func<DrawingSurfaceMeasureContext, Size> _measureInlineOutput => Rt.MeasureInlineOutput;
    private Action<DrawingSurfacePaintContext> _paintInlineOutput => Rt.PaintInlineOutput;
    private Func<DrawingSurfaceMeasureContext, Size> _measureInlineCost => Rt.MeasureInlineCost;
    private Action<DrawingSurfacePaintContext> _paintInlineCost => Rt.PaintInlineCost;
    private Func<DrawingSurfaceMeasureContext, Size> _measureBreakdown => Rt.MeasureBreakdown;
    private Action<DrawingSurfacePaintContext> _paintBreakdown => Rt.PaintBreakdown;
    private Action<DrawingSurfacePaintContext> _paintCopyIcon => Rt.PaintCopyIcon;

    // Backing fields for public properties
    private GenerationStatus? _status;
    private GenerationStatsVariant _variant = GenerationStatsVariant.Card;
    private GenerationModel? _model;
    private string _modelName = "Claude Sonnet 4";
    private bool _modelNameExplicit;
    private DateTimeOffset? _startedAt;
    private GenerationUsage? _usage;
    private GenerationPricing? _pricing;
    private IReadOnlyList<double>? _speedSamples;
    private string? _errorText;
    private bool _allowsRetry = true;
    private bool _isExpanded;
    private readonly Ref<Element> _detailsClip = new();
    private float _detailsProgress;
    private float _detailsHeight;
    private object? _note;
    private GenerationStatsSimulation? _simulation;
    private bool _simulationExplicit;
    private GenerationStatsSimulation? _defaultSimulation;
    private GenerationStatsLabels? _customLabels;
    private bool _autoPlay = true;
    private bool _isPaused;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    // Runtime state
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private bool _inStepFrame;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _simSubscribed;
    private bool _shown;
    private bool _narrow;
    private bool _compact;
    private bool _stackedHead;
    private bool _interacted;
    private bool _simulatedSaid;
    private bool _renderedErrorVisible;
    private int _runId;
    private int _buildCount;
    private GenerationStatus? _lastStatus;
    private long _lastOutput;
    private long _lastSampledOutput;
    private DateTimeOffset? _lastSampledAt;
    private DateTimeOffset? _firstTokenAt;
    private double? _measuredSpeed;
    private double? _smoothed;
    private double _sampleInterval = GenerationStatsFormat.SampleInterval.TotalSeconds;
    private double _sinceSample;
    private string? _announcedKey;
    private string _lastAnnouncement = string.Empty;
    private string _copyJson = string.Empty;

    public GenerationStats()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not GenerationStats o) return false;
        return _status == o._status
            && _variant == o._variant
            && ModelEquals(_model, o._model)
            && _modelNameExplicit == o._modelNameExplicit
            && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
            && _startedAt == o._startedAt
            && Equals(_usage, o._usage)
            && Equals(_pricing, o._pricing)
            && DoublesEqual(_speedSamples, o._speedSamples)
            && string.Equals(_errorText, o._errorText, StringComparison.Ordinal)
            && _allowsRetry == o._allowsRetry
            && _isExpanded == o._isExpanded
            && Equals(_note, o._note)
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || ReferenceEquals(_simulation, o._simulation))
            && ReferenceEquals(_customLabels, o._customLabels)
            && _autoPlay == o._autoPlay
            && _isPaused == o._isPaused
            && _motionLevelOverride == o._motionLevelOverride
            && _containerWidthOverride == o._containerWidthOverride
            && Equals(Clock, o.Clock)
            && Equals(OnDetailsToggled, o.OnDetailsToggled)
            && Equals(OnRetry, o.OnRetry)
            && Equals(OnCopyJson, o.OnCopyJson)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (GenerationStats)other;
        Status = o._status;
        Variant = o._variant;
        if (!ModelEquals(_model, o._model)) Model = o._model;
        if (o._modelNameExplicit) ModelName = o._modelName;
        else { _modelName = "Claude Sonnet 4"; _modelNameExplicit = false; }
        StartedAt = o._startedAt;
        Usage = o._usage;
        Pricing = o._pricing;
        if (!DoublesEqual(_speedSamples, o._speedSamples)) SpeedSamples = o._speedSamples;
        ErrorText = o._errorText;
        AllowsRetry = o._allowsRetry;
        IsExpanded = o._isExpanded;
        Note = o._note;
        if (o._simulationExplicit)
        {
            if (!_simulationExplicit || !ReferenceEquals(_simulation, o._simulation)) Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
        }
        if (!ReferenceEquals(_customLabels, o._customLabels)) Labels = o._customLabels;
        AutoPlay = o._autoPlay;
        IsPaused = o._isPaused;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        Clock = o.Clock;
        OnDetailsToggled = o.OnDetailsToggled;
        OnRetry = o.OnRetry;
        OnCopyJson = o.OnCopyJson;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    private static bool ModelEquals(GenerationModel? a, GenerationModel? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return string.Equals(a.Name, b.Name, StringComparison.Ordinal)
            && string.Equals(a.Provider, b.Provider, StringComparison.Ordinal)
            && string.Equals(a.Id, b.Id, StringComparison.Ordinal)
            && ReferenceEquals(a.Mark, b.Mark)
            && a.MarkColor == b.MarkColor;
    }

    private static bool DoublesEqual(IReadOnlyList<double>? a, IReadOnlyList<double>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ Public API (100% backward-compatible + 1:1 TKCode.Arc)

    /// <summary>Explicit status. When null, plays <see cref="Simulation"/> (or shows Idle when Simulation is null).</summary>
    public GenerationStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            if (IsMounted)
            {
                if (IsSample)
                {
                    ResetRun();
                    EffectiveSimulation!.Restart();
                    SettleIfStill();
                }
                OnDataChanged();
            }
        }
    }

    /// <summary>Card or compact inline strip layout.</summary>
    public GenerationStatsVariant Variant
    {
        get => _variant;
        set
        {
            if (_variant == value) return;
            _variant = value;
            if (_rt is not null) _rt.Header.ResetStatusKey();
            if (IsMounted)
            {
                Refresh(instant: true);
                Invalidate();
            }
        }
    }

    /// <summary>The model that answered: its name, provider key, API id, and optional SVG mark.</summary>
    public GenerationModel? Model
    {
        get => _model;
        set
        {
            if (ReferenceEquals(_model, value)) return;
            _model = value;
            if (IsMounted && !IsSample) OnDataChanged();
        }
    }

    /// <summary>
    /// Backward-compatible model display name. Setting this explicitly takes effect whenever <see cref="Model"/> is null.
    /// </summary>
    public string ModelName
    {
        get => _model?.Name ?? (_modelNameExplicit ? _modelName : "Claude Sonnet 4");
        set
        {
            _modelName = value ?? string.Empty;
            _modelNameExplicit = true;
            if (IsMounted && !IsSample) OnDataChanged();
        }
    }

    /// <summary>When the request was sent. While waiting, TTFT counts live from here; while streaming, total latency does.</summary>
    public DateTimeOffset? StartedAt
    {
        get => _startedAt;
        set
        {
            if (_startedAt == value) return;
            _startedAt = value;
            if (IsMounted && !IsSample) OnDataChanged();
        }
    }

    /// <summary>Explicit token usage and timing metrics for the response.</summary>
    public GenerationUsage? Usage
    {
        get => _usage;
        set
        {
            if (Equals(_usage, value)) return;
            _usage = value;
            if (IsMounted && !IsSample) OnDataChanged();
        }
    }

    /// <summary>Per-million-token pricing in USD. Leave null when usage carries a provider cost (hides Rate column).</summary>
    public GenerationPricing? Pricing
    {
        get => _pricing;
        set
        {
            if (Equals(_pricing, value)) return;
            _pricing = value;
            if (IsMounted && !IsSample) OnDataChanged();
        }
    }

    /// <summary>Optional throughput samples (tokens/sec, oldest first) replacing the measured sparkline series.</summary>
    public IReadOnlyList<double>? SpeedSamples
    {
        get => _speedSamples;
        set
        {
            if (ReferenceEquals(_speedSamples, value)) return;
            _speedSamples = value;
            if (IsMounted)
            {
                Refresh(instant: false);
            }
        }
    }

    /// <summary>Error message shown in the error row when <see cref="Status"/> is <see cref="GenerationStatus.Error"/>.</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted && !IsSample) OnDataChanged();
        }
    }

    /// <summary>Shows the Retry button in the error row (default true).</summary>
    public bool AllowsRetry
    {
        get => _allowsRetry;
        set
        {
            if (_allowsRetry == value) return;
            _allowsRetry = value;
            if (IsMounted)
            {
                Refresh(instant: false);
                if (_renderedErrorVisible) Invalidate();
            }
        }
    }

    /// <summary>Whether the breakdown (latency bar + token usage table) is expanded.</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value) return;
            SetExpandedInternal(value, fromUser: false);
        }
    }

    /// <summary>Optional footnote under the breakdown (string or <see cref="Node"/>). Defaults to simulated note during simulation.</summary>
    public object? Note
    {
        get => _note;
        set
        {
            if (Equals(_note, value)) return;
            _note = value;
            if (IsMounted && _isExpanded) Invalidate();
        }
    }

    /// <summary>
    /// Simulated runs played while <see cref="Status"/> is null. Defaults to <see cref="GenerationStatsSimulation.CreateDefault"/>;
    /// set explicitly to <see langword="null"/> for an idle strip with dashes.
    /// </summary>
    public GenerationStatsSimulation? Simulation
    {
        get => EffectiveSimulation;
        set
        {
            var old = EffectiveSimulation;
            if (_simSubscribed && old is not null)
            {
                old.Changed -= _onSimChanged;
                _simSubscribed = false;
            }

            _simulation = value;
            _simulationExplicit = true;

            if (_simulation is not null)
            {
                _simulation.Hold = _isExpanded;
                if (IsMounted)
                {
                    _simulation.Changed += _onSimChanged;
                    _simSubscribed = true;
                }
            }

            if (IsMounted && _status is null)
            {
                ResetRun();
                SettleIfStill();
                OnDataChanged();
            }
        }
    }

    /// <summary>Localization and copy labels for all visible and spoken text.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public GenerationStatsLabels Labels
    {
        get => _customLabels ?? GenerationStatsLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_customLabels, value)) return;
            _customLabels = value;
            if (IsMounted)
            {
                _ = _customLabels is null ? GenerationStatsLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
                _header.ResetStatusKey();
                Refresh(instant: false);
                InvalidateAllLayouts();
            }
        }
    }

    /// <summary>Automatically plays simulated runs on mount when <see cref="Status"/> is null (default true).</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted) UpdateClock();
        }
    }

    /// <summary>Pauses all live clock and simulation updates; stops the frame loop completely while paused.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value) return;
            _isPaused = value;
            if (IsMounted) UpdateClock();
        }
    }

    /// <summary>Optional motion level override (<c>Full</c>, <c>Reduced</c>, <c>Off</c>); null follows <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted) HandleMotionChanged();
        }
    }

    /// <summary>Optional explicit strip width in pixels for deterministic responsive breakpoint layout.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (value is > 0)
            {
                UpdateBreakpoints((float)value.Value);
            }
        }
    }

    /// <summary>Optional clock source for live TTFT/duration calculation (tests replace this; simulation uses its own virtual clock).</summary>
    public Func<DateTimeOffset>? Clock { get; set; }

    /// <summary>Invoked when the user expands or collapses the breakdown table.</summary>
    public Action<bool>? OnDetailsToggled { get; set; }

    /// <summary>Invoked when the user clicks Retry on a failed response.</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Invoked when the user copies the breakdown JSON payload.</summary>
    public Action<string>? OnCopyJson { get; set; }

    /// <summary>Invoked once mounted (useful for imperative control and testing).</summary>
    public Action<GenerationStats>? OnReady { get; set; }

    /// <summary>Raised when the user toggles Details (not when <see cref="IsExpanded"/> is set in code).</summary>
    public event EventHandler<GenerationStatsDetailsToggledEventArgs>? DetailsToggled;

    /// <summary>Raised when the user clicks Retry on a failed response.</summary>
    public event EventHandler? RetryRequested;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Clears the live speed series and reserved tabular widths, as at the start of a new request.</summary>
    public void Reset()
    {
        ResetRun();
        Refresh(instant: true);
        UpdateClock();
    }

    // ------------------------------------------------------------------ Internal inspection & test hooks

    /// <summary>Interactive usage and cost tour with four simulated providers and automatic details.</summary>
    public static GenerationStats CreateExample() => new()
    {
        Simulation = GenerationStatsSimulation.CreateTour(),
        Labels = new GenerationStatsLabels
        {
            Output = "Output tokens", SimulatedNote = "Simulated usage and rates",
            Rate = static price => price + "/M",
        },
    };

    private ArcDesignTokens StatsTokens => IsTour
        ? ArcSpecialAiParts.ExampleTokens
            with { Series2 = ArcSpecialAiParts.WithAlpha(ArcThemeManager.PeekTokens().Foreground, .30f) }
        : ArcThemeManager.PeekTokens();

    private bool IsTour => _status is null && _simulation is { Tour: true };
    internal bool IsSample => _status is null && EffectiveSimulation is not null;

    internal GenerationStatus DisplayedStatus => _status ?? EffectiveSimulation?.Status ?? GenerationStatus.Idle;

    internal IReadOnlyList<double> DisplayedSamples => _speedSamples ?? _samples;

    internal DateTimeOffset Now => IsSample ? EffectiveSimulation!.Now : Clock?.Invoke() ?? DateTimeOffset.UtcNow;

    internal GenerationStatsLabels EffectiveLabels =>
        _customLabels ?? GenerationStatsLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    internal int BuildCount => _buildCount;

    internal bool IsClockActive => _timer is not null;

    internal bool IsNarrow => _narrow;

    internal bool IsCompact => _compact;

    internal bool IsErrorVisible => DisplayedStatus == GenerationStatus.Error;

    internal GenerationStatsHeaderEngine HeaderEngine => _header;
    internal GenerationStatsNumberEngine TtftNumber => _ttft;
    internal GenerationStatsNumberEngine SpeedNumber => _speed;
    internal GenerationStatsNumberEngine OutputNumber => _output;
    internal GenerationStatsNumberEngine CostNumber => _cost;
    internal GenerationStatsSparklineEngine SparklineEngine => _sparkline;
    internal GenerationStatsCellLinesEngine CellLinesEngine => _cellLines;
    internal GenerationStatsBreakdownEngine BreakdownEngine => _breakdown;
    internal GenerationStatsDetailsButtonEngine DetailsButtonEngine => _detailsBtn;
    internal IReadOnlyList<GenerationStatsTableRow> TableRows => _breakdown.TableRows;
    internal string CopyJsonValue => _copyJson;
    internal IReadOnlyList<string> AnnouncementHistory => _announcements;
    internal string LastAnnouncement => _lastAnnouncement;

    private GenerationStatsSimulation? EffectiveSimulation
    {
        get
        {
            if (_simulationExplicit)
            {
                return _simulation;
            }
            if (_status is not null)
            {
                return null;
            }
            return _defaultSimulation ??= GenerationStatsSimulation.CreateDefault();
        }
    }

    private GenerationModel? ResolvedAppModel
    {
        get
        {
            if (_model is not null) return _model;
            if (_modelNameExplicit && !string.IsNullOrWhiteSpace(_modelName))
            {
                return new GenerationModel(_modelName);
            }
            return null;
        }
    }

    private GenerationUsage DisplayedUsage => IsSample ? EffectiveSimulation!.Usage : _usage ?? s_noUsage;

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        if (_containerWidthOverride is > 0)
        {
            UpdateBreakpoints((float)_containerWidthOverride.Value, triggerBuild: false);
        }

        var sim = EffectiveSimulation;
        if (sim is not null)
        {
            sim.Hold = _isExpanded;
            if (!_simSubscribed)
            {
                sim.Changed += _onSimChanged;
                _simSubscribed = true;
            }
        }

        if (IsSample)
        {
            if (EffectiveMotionLevel != ArcMotionLevel.Full && sim!.Status != GenerationStatus.Done)
            {
                sim.Settle();
            }
            if (!_simulatedSaid)
            {
                _simulatedSaid = true;
                Announce(EffectiveLabels.SimulatedAnnouncement);
            }
        }

        Refresh(instant: true);
        SyncRootAttributes();
        UpdateClock();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        var sim = EffectiveSimulation;
        if (_simSubscribed && sim is not null)
        {
            sim.Changed -= _onSimChanged;
            _simSubscribed = false;
        }
        _header.Snap();
        _ttft.Snap();
        _speed.Snap();
        _output.Snap();
        _cost.Snap();
        _detailsBtn.Snap();
    }

    // ------------------------------------------------------------------ Core Data & Refresh Logic (1:1 TKCode.Arc)

    /// <summary>Computes the current readout from app data (or simulation) and clock.</summary>
    internal Readout Read()
    {
        bool sample = IsSample;
        GenerationStatus status = DisplayedStatus;
        GenerationUsage usage = DisplayedUsage;
        GenerationStatsSimulation? sim = sample ? EffectiveSimulation : null;
        GenerationPricing? pricing = sim is not null ? sim.Run.Pricing : _pricing;
        DateTimeOffset? started = sim is not null ? sim.StartedAt : _startedAt;
        string? error = sim is not null ? sim.Error : _errorText;
        GenerationModel? model = sim is not null ? sim.Run.Model : ResolvedAppModel;

        double? elapsed = started is { } s ? Math.Max(0.0, (Now - s).TotalMilliseconds) : null;
        bool live = status is GenerationStatus.Waiting or GenerationStatus.Streaming;
        double? ttft = usage.Ttft?.TotalMilliseconds;
        bool ttftLive = false;
        if (ttft is null && status == GenerationStatus.Waiting && elapsed is not null)
        {
            ttft = elapsed;
            ttftLive = true;
        }

        double? total = usage.Duration?.TotalMilliseconds ?? (live ? elapsed : null);
        double? speed = usage.TokensPerSecond;
        if (speed is null)
        {
            speed = status switch
            {
                GenerationStatus.Streaming => _measuredSpeed,
                GenerationStatus.Done or GenerationStatus.Stopped or GenerationStatus.Error =>
                    GenerationStatsFormat.DeriveSpeed(usage.OutputTokens, ttft, usage.Duration?.TotalMilliseconds) ?? _measuredSpeed,
                _ => null,
            };
        }

        double? cost = GenerationStatsFormat.TotalCost(usage, pricing);
        return new Readout(status, model, usage, pricing, error, ttft, ttftLive, total, speed, cost);
    }

    /// <summary>One logical frame of <paramref name="seconds"/>: simulation, live clock, speed sampling, and retained visual stepping.</summary>
    internal void Step(double seconds)
    {
        var motion = EffectiveMotionLevel;

        if (IsSample && _autoPlay && motion == ArcMotionLevel.Full)
        {
            var sim = EffectiveSimulation!;
            sim.Advance(seconds);
            if (sim.Tour && !_interacted)
                SetExpandedInternal(sim.ShowDetails, fromUser: false);
        }

        var status = DisplayedStatus;
        if (status == GenerationStatus.Streaming && _speedSamples is null)
        {
            _sinceSample += seconds;
            if (_sinceSample >= _sampleInterval)
            {
                _sinceSample -= _sampleInterval;
                SampleSpeed();
            }
        }

        if (status is GenerationStatus.Waiting or GenerationStatus.Streaming)
        {
            RefreshLive();
        }

        // Step retained visual engines (ZERO DOM rebuilds)
        bool headDirty = _header.Step(seconds, motion);
        if (headDirty)
        {
            InvalidateHeaderPaint();
        }

        if (_ttft.Step(seconds, motion)) InvalidateTtftPaint();
        if (_speed.Step(seconds, motion)) InvalidateSpeedPaint();
        if (_output.Step(seconds, motion)) InvalidateOutputPaint();
        if (_cost.Step(seconds, motion)) InvalidateCostPaint();

        if (_detailsBtn.Step(seconds, motion)) InvalidateDetailsPaint();
        if (IsTour && _detailsProgress != (_isExpanded ? 1 : 0))
        {
            _detailsProgress = motion == ArcMotionLevel.Full
                ? Math.Clamp(_detailsProgress + (float)seconds * (_isExpanded ? 3.8f : -5.2f), 0, 1)
                : _isExpanded ? 1 : 0;
            SyncDetailsClip();
            if (!_isExpanded && _detailsProgress == 0) Invalidate();
        }

        bool wasCopied = _copyIcon.IsCopied;
        if (_copyIcon.Step(seconds) || wasCopied != _copyIcon.IsCopied)
        {
            InvalidateCopyPaint();
            SyncCopyAriaLabel();
        }
    }

    /// <summary>Adds a smoothed speed reading when the output grew since the last reading.</summary>
    internal void SampleSpeed()
    {
        if (_measuredSpeed is not { } measured || _lastOutput <= _lastSampledOutput)
        {
            return;
        }
        // The numeric readout is the average for the run. The demo chart shows the
        // pace of the latest batch, otherwise the average flattens every fluctuation.
        if (IsTour && (_lastSampledAt ?? _firstTokenAt) is { } start)
        {
            var now = Now;
            double elapsed = (now - start).TotalSeconds;
            if (elapsed <= 0) return;
            measured = (_lastOutput - _lastSampledOutput) / elapsed;
            _lastSampledAt = now;
        }
        _lastSampledOutput = _lastOutput;
        _smoothed = GenerationStatsFormat.Smooth(_smoothed, measured);
        if (GenerationStatsFormat.AddSample(_samples, _smoothed.Value))
        {
            _sampleInterval *= 2.0;
        }
        if (_sparkline.SetSamples(DisplayedSamples))
        {
            InvalidateSparklinePaint();
        }
    }

    private void ResetRun()
    {
        _runId++;
        _samples.Clear();
        _smoothed = null;
        _measuredSpeed = null;
        _firstTokenAt = null;
        _lastOutput = 0;
        _lastSampledOutput = 0;
        _lastSampledAt = null;
        _sampleInterval = GenerationStatsFormat.SampleInterval.TotalSeconds;
        _sinceSample = 0.0;
        _announcedKey = null;

        _ttft.Release();
        _speed.Release();
        _output.Release();
        _cost.Release();
        _sparkline.SetSamples(DisplayedSamples);
        InvalidateAllSurfaces();
    }

    private void OnDataChanged()
    {
        var status = DisplayedStatus;
        var usage = DisplayedUsage;
        long output = usage.OutputTokens ?? 0;

        bool restarted = status is GenerationStatus.Waiting or GenerationStatus.Idle
                         && _lastStatus is not (GenerationStatus.Waiting or GenerationStatus.Idle or null);
        if (restarted || output < _lastOutput)
        {
            ResetRun();
        }

        _lastStatus = status;
        if (status == GenerationStatus.Streaming)
        {
            DateTimeOffset? started = IsSample ? EffectiveSimulation!.StartedAt : _startedAt;
            _firstTokenAt ??= started is { } s && usage.Ttft is { } ttft ? s + ttft : Now;
            if (output > _lastOutput)
            {
                double seconds = (Now - _firstTokenAt.Value).TotalSeconds;
                if (seconds > 0.05)
                {
                    _measuredSpeed = output / seconds;
                }
            }
        }
        _lastOutput = output;

        Refresh(instant: false);
        UpdateClock();
    }

    private void RefreshLive()
    {
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        var readout = Read();
        if (readout.TtftLive)
        {
            var number = GenerationStatsFormat.Latency(readout.TtftMs!.Value);
            if (_ttft.Show(number, labels.NoValue, motion, IsMounted, live: true, instant: false))
            {
                InvalidateTtftPaint();
                SyncCellAriaLabels(readout);
            }
        }
        if (_isExpanded)
        {
            _breakdown.UpdateLatency(labels, readout.TtftMs, readout.TtftLive, readout.TotalMs);
            InvalidateBreakdownPaint();
        }
    }

    private void Refresh(bool instant)
    {
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        var readout = Read();
        bool first = !_shown;
        _shown = true;
        bool effectiveInstant = instant || first;

        string modelName = readout.Model is { Name.Length: > 0 } m ? m.Name : labels.UnknownModel;
        bool settled = readout.Status is GenerationStatus.Done or GenerationStatus.Stopped;
        string statusText = GenerationStatsFormat.StatusLabel(labels, readout.Status, settled ? readout.Usage.Duration?.TotalMilliseconds : null);

        _header.Tour = _breakdown.Tour = _sparkline.Tour = _detailsBtn.Tour = IsTour;
        _header.Stacked = _stackedHead;
        _header.Update(readout.Model, modelName, readout.Status, statusText, motion, effectiveInstant);

        bool detailsChanged = _detailsBtn.Update(labels.Details, _isExpanded, _compact, motion, effectiveInstant);
        if (detailsChanged)
        {
            (_detailsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }

        // Four counting cells (100ms linear glide under Full motion)
        _ttft.Show(readout.TtftMs is { } ttft ? GenerationStatsFormat.Latency(ttft) : null,
            labels.NoValue, motion, IsMounted, live: readout.TtftLive, instant: effectiveInstant);
        _speed.Show(readout.SpeedValue is { } speed ? GenerationStatsFormat.Speed(speed, IsTour ? null : labels.SpeedUnit) : null,
            labels.NoValue, motion, IsMounted, live: false, instant: effectiveInstant);
        _output.Show(readout.Usage.OutputTokens is { } output ? GenerationStatsFormat.Tokens(output, null) : null,
            labels.NoValue, motion, IsMounted, live: false, instant: effectiveInstant);
        _cost.Show(readout.CostUsd is { } cost ? GenerationStatsFormat.Cost(cost, labels.Currency) : null,
            labels.NoValue, motion, IsMounted, live: false, instant: effectiveInstant);

        _sparkline.SetSamples(DisplayedSamples);
        _cellLines.IsGrid = _narrow;

        // Always keep breakdown & copied JSON synchronized when expanded (zero DOM rebuilds)
        if (_isExpanded)
        {
            _breakdown.UpdateLatency(labels, readout.TtftMs, readout.TtftLive, readout.TotalMs);
            _breakdown.UpdateTable(labels, readout.Usage, readout.Pricing, readout.CostUsd, _compact);
            _copyJson = GenerationStatsFormat.Json(
                readout.Model,
                readout.Status,
                readout.Usage,
                readout.Pricing,
                readout.TtftMs,
                readout.Usage.Duration?.TotalMilliseconds,
                readout.SpeedValue,
                readout.CostUsd,
                readout.Error);
        }

        InvalidateAllSurfaces();
        if (_variant == GenerationStatsVariant.Inline)
        {
            InvalidateInlineMetricLayouts();
        }

        // Discrete structural sync ONLY if error row open/closed state actually flipped
        bool errorVisible = readout.Status == GenerationStatus.Error;
        if (IsMounted && errorVisible != _renderedErrorVisible)
        {
            Invalidate();
        }
        else if (errorVisible && _errorTextRef.Current is { } errEl)
        {
            string errMsg = string.IsNullOrWhiteSpace(readout.Error) ? labels.DefaultError : readout.Error!;
            errEl.SetAttributeOverride("data-error-text", errMsg);
        }

        SyncRootAttributes(readout, modelName);
        TryAnnounceSettled(readout, modelName);
    }

    private void SettleIfStill()
    {
        if (IsSample && IsMounted && EffectiveMotionLevel != ArcMotionLevel.Full && EffectiveSimulation!.Status != GenerationStatus.Done)
        {
            EffectiveSimulation.Settle();
        }
    }

    private void SetExpandedInternal(bool expanded, bool fromUser)
    {
        if (_isExpanded == expanded) return;
        _isExpanded = expanded;
        if (EffectiveSimulation is { } sim)
        {
            sim.Hold = expanded && (fromUser || _interacted || !sim.Tour);
        }
        if (fromUser)
        {
            _interacted = true;
            OnDetailsToggled?.Invoke(expanded);
            DetailsToggled?.Invoke(this, new GenerationStatsDetailsToggledEventArgs(expanded));
        }
        if (IsMounted)
        {
            Refresh(instant: false);
            Invalidate();
            UpdateClock();
        }
    }

    private void HandleRetryClick()
    {
        _interacted = true;
        if (IsSample)
        {
            EffectiveSimulation!.Retry();
        }
        OnRetry?.Invoke();
        RetryRequested?.Invoke(this, EventArgs.Empty);
        UpdateClock();
    }

    private void HandleCopyClick()
    {
        _interacted = true;
        var readout = Read();
        string json = GenerationStatsFormat.Json(
            readout.Model,
            readout.Status,
            readout.Usage,
            readout.Pricing,
            readout.TtftMs,
            readout.Usage.Duration?.TotalMilliseconds,
            readout.SpeedValue,
            readout.CostUsd,
            readout.Error);
        _copyJson = json;
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(json);
        }
        _copyIcon.TriggerCopied();
        InvalidateCopyPaint();
        SyncCopyAriaLabel();
        OnCopyJson?.Invoke(json);
        UpdateClock();
    }

    private void TryAnnounceSettled(Readout readout, string modelName)
    {
        if (readout.Status is not (GenerationStatus.Done or GenerationStatus.Stopped or GenerationStatus.Error))
        {
            return;
        }
        string key = _runId.ToString(CultureInfo.InvariantCulture) + "|" + ((int)readout.Status).ToString(CultureInfo.InvariantCulture);
        if (string.Equals(_announcedKey, key, StringComparison.Ordinal))
        {
            return;
        }
        _announcedKey = key;
        if (IsSample && !_interacted)
        {
            return;
        }
        var labels = EffectiveLabels;
        string? time = readout.Usage.Duration?.TotalMilliseconds is { } total ? GenerationStatsFormat.LatencyText(total) : null;
        string text = readout.Status switch
        {
            GenerationStatus.Done => labels.DoneAnnouncement(
                modelName,
                time,
                readout.Usage.OutputTokens is { } o ? GenerationStatsFormat.TokensText(o) : null,
                readout.SpeedValue is { } s ? GenerationStatsFormat.SpeedText(s) : null,
                readout.CostUsd is { } c ? GenerationStatsFormat.CostText(c, labels.Currency) : null),
            GenerationStatus.Stopped => labels.StoppedAnnouncement(modelName, time),
            _ => labels.FailedAnnouncement(modelName, string.IsNullOrWhiteSpace(readout.Error) ? labels.DefaultError : readout.Error!),
        };
        Announce(text);
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (Zero Idle Timers)

    private bool WantsFrameLoop()
    {
        if (!IsMounted || _isPaused)
        {
            return false;
        }

        var motion = EffectiveMotionLevel;

        // 1. Transient visual animations
        if ((IsTour && _detailsProgress != (_isExpanded ? 1 : 0))
            || _header.IsAnimating(motion)
            || _ttft.IsGliding
            || _speed.IsGliding
            || _output.IsGliding
            || _cost.IsGliding
            || _detailsBtn.IsAnimating
            || _copyIcon.IsCopied)
        {
            return true;
        }

        // 2. Live data clock
        if (IsSample)
        {
            var sim = EffectiveSimulation!;
            if (!_autoPlay || motion != ArcMotionLevel.Full || sim.IsFinished)
            {
                return false;
            }
            // When held open on a settled or failed run, no simulation progress happens until user collapses/retries
            if (sim.Hold && sim.Status is GenerationStatus.Done or GenerationStatus.Error)
            {
                return false;
            }
            return true;
        }

        return DisplayedStatus is GenerationStatus.Waiting or GenerationStatus.Streaming;
    }

    private void UpdateClock()
    {
        if (_inStepFrame)
        {
            return;
        }
        if (WantsFrameLoop())
        {
            if (_timer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && IsSample && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && IsSample && _autoPlay && !_copyIcon.IsCopied &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.25)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        _inStepFrame = true;
        try
        {
            Step(dt);
        }
        finally
        {
            _inStepFrame = false;
        }

        if (IsMounted && WantsFrameLoop())
        {
            if (_timer is null)
            {
                _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        HandleMotionChanged();
        InvalidateAllSurfaces();
    }

    private void HandleMotionChanged()
    {
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            _header.Snap();
            _ttft.Snap();
            _speed.Snap();
            _output.Snap();
            _cost.Snap();
            _detailsBtn.Snap();
            if (IsSample && EffectiveSimulation!.Status != GenerationStatus.Done)
            {
                EffectiveSimulation.Settle();
            }
        }
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private bool ApplyBreakpoints(float width)
    {
        // The preview queries its inner width, excluding both 1px card borders.
        float content = IsTour ? width - 2 : width;
        bool narrow = IsTour ? content <= GenerationStatsTokens.WideWidth : content < GenerationStatsTokens.WideWidth;
        bool compact = IsTour ? content <= GenerationStatsTokens.CompactWidth : content < GenerationStatsTokens.CompactWidth;
        bool stacked = IsTour && content <= 350;
        if (_narrow == narrow && _compact == compact && _stackedHead == stacked) return false;
        _narrow = narrow;
        _compact = compact;
        _stackedHead = stacked;
        if (_rt is not null) _rt.CellLines.IsGrid = narrow;
        return true;
    }

    private void UpdateBreakpoints(float width, bool triggerBuild = true)
    {
        if (width > 0 && ApplyBreakpoints(width) && IsMounted)
        {
            Refresh(instant: true);
            if (triggerBuild)
            {
                Invalidate();
            }
        }
    }

    // ------------------------------------------------------------------ Build (DOM constructed ONCE; 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _customLabels is null ? GenerationStatsLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var labels = EffectiveLabels;
        if (_containerWidthOverride is > 0)
        {
            ApplyBreakpoints((float)_containerWidthOverride.Value);
        }

        bool errorVisible = DisplayedStatus == GenerationStatus.Error;
        _renderedErrorVisible = errorVisible;

        if (!_shown)
        {
            Refresh(instant: true);
        }
        else
        {
            Refresh(instant: false);
        }

        var readout = Read();
        string modelName = readout.Model is { Name.Length: > 0 } m ? m.Name : labels.UnknownModel;
        errorVisible = readout.Status == GenerationStatus.Error;
        _renderedErrorVisible = errorVisible;

        var detailsButton = BuildDetailsButton(labels);
        var children = new NodeList(4);

        if (_variant == GenerationStatsVariant.Card)
        {
            children.Add(BuildCardFace(readout, labels, detailsButton));
        }
        else
        {
            children.Add(BuildInlineFace(labels, detailsButton));
        }

        if (errorVisible)
        {
            children.Add(BuildErrorRow(readout, labels));
        }

        if (_isExpanded || (IsTour && _detailsProgress > 0))
        {
            var panel = BuildBreakdownPanel(labels);
            if (IsTour)
            {
                panel.Class += " relative shrink-0";
                panel.Children.Add(new DrawingSurface
                {
                    Class = "absolute inset-0 pointer-events-none",
                    OnContentBoxChanged = (box, _) =>
                    {
                        _detailsHeight = box.Height + 1;
                        SyncDetailsClip();
                    },
                });
                var clip = new Div
                {
                    Ref = _detailsClip,
                    Class = "flex w-full flex-col overflow-hidden",
                    Children = [panel],
                };
                if (_detailsProgress < 1) clip.Style = "height: 0px;";
                children.Add(clip);
            }
            else children.Add(panel);
        }

        // Screen reader polite live region
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Role = Role.Status,
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-generation-stats-announcer";
        children.Add(announcer);

        string rootClasses = _variant == GenerationStatsVariant.Inline
            ? "flex w-full flex-col bg-transparent"
            : IsTour ? "flex w-full max-w-[640px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground"
            : "flex w-full flex-col overflow-hidden rounded-[16px] border border-border bg-surface text-foreground";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = labels.Group(modelName),
            OnPointerDown = _ => _interacted = true,
            OnKeyDown = _ => _interacted = true,
            Children = children,
        };
        if (_containerWidthOverride is > 0)
        {
            root.Style = FormattableString.Invariant($"width: {_containerWidthOverride.Value:0}px; max-width: 100%;");
        }

        root.Attributes["data-variant"] = _variant == GenerationStatsVariant.Inline ? "inline" : "card";
        root.Attributes["data-status"] = GenerationStatsFormat.StatusKey(readout.Status);
        root.Attributes["data-expanded"] = _isExpanded ? "true" : "false";
        root.Attributes["data-narrow"] = _narrow ? "true" : "false";
        root.Attributes["data-compact"] = _compact ? "true" : "false";
        root.Attributes["data-error"] = errorVisible ? "true" : "false";
        root.Attributes["data-sample"] = IsSample ? "true" : "false";

        return ArcSpecialAiParts.Style(root, "arc-generation-stats", rootClasses, Class, Rest);
    }

    private Div BuildCardFace(Readout readout, GenerationStatsLabels labels, UIButton detailsButton)
    {
        var headSurface = new DrawingSurface(_paintCardHead)
        {
            Ref = _headSurfaceRef,
            Measure = _measureCardHead,
            ClipToBounds = false,
            Role = Role.Status,
            AriaLabel = _header.CurrentStatusText,
            Class = "block min-w-0 flex-1 select-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (_containerWidthOverride is null)
                {
                    float stripW = _rootRef.Current is { } r && r.BoundingRect.IsFinite && r.BoundingRect.Width > 0f
                        ? r.BoundingRect.Width
                        : box.Width + GenerationStatsTokens.HeadPadLeft + GenerationStatsTokens.HeadPadRight + 96f;
                    UpdateBreakpoints(stripW);
                }
            },
        };
        headSurface.Attributes["data-slot"] = "arc-generation-stats-head";

        var headRow = new Div
        {
            Style = IsTour ? (_stackedHead ? "height: 56px; padding: 8px 8px 0 16px;"
                : _compact ? "height: 48px; padding: 8px 8px 0 16px;" : "height: 48px; padding: 8px 8px 0 18px;")
                : FormattableString.Invariant(
                $"height: {GenerationStatsTokens.HeadHeight:0}px; padding-left: {GenerationStatsTokens.HeadPadLeft:0}px; padding-right: {GenerationStatsTokens.HeadPadRight:0}px;"),
            Class = IsTour ? (_stackedHead ? "flex w-full items-start" : "flex w-full items-center") : "flex w-full items-center gap-2",
            Children = [headSurface, detailsButton],
        };

        var divider = new Div { Class = "h-px w-full bg-border-subtle" };

        var cellLinesSurface = new DrawingSurface(_paintCellLines)
        {
            Ref = _cellLinesSurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block h-full w-full",
        };
        cellLinesSurface.Attributes["aria-hidden"] = "true";

        var ttftCell = BuildMetricCell(
            _ttftCellRef,
            "arc-generation-stats-cell-ttft",
            labels.Cell(labels.FirstToken, _ttft.DisplayText),
            new DrawingSurface(_paintTtftCell)
            {
                Ref = _ttftSurfaceRef,
                Measure = _measureTtftCell,
                ClipToBounds = false,
                Class = "block w-full select-none",
            });

        var sparklineSurface = new DrawingSurface(_paintSparkline)
        {
            Ref = _sparklineSurfaceRef,
            Width = GenerationStatsTokens.SparklineWidth,
            Height = GenerationStatsTokens.SparklineHeight,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = labels.Speed,
            Class = IsTour ? "shrink-0 self-end mb-0.5 block select-none" : "ml-2 shrink-0 self-end mb-[3px] block select-none",
        };
        sparklineSurface.Attributes["data-slot"] = "arc-generation-stats-sparkline";

        var speedCell = BuildMetricCell(
            _speedCellRef,
            "arc-generation-stats-cell-speed",
            labels.Cell(labels.Speed, _speed.DisplayText),
            new Div
            {
                Class = IsTour ? "flex w-full items-end" : "flex w-full items-end justify-between",
                Children =
                [
                    new DrawingSurface(_paintSpeedCell)
                    {
                        Ref = _speedSurfaceRef,
                        Measure = _measureSpeedCell,
                        ClipToBounds = false,
                        Class = IsTour ? "block w-[74px] shrink-0 select-none" : "block min-w-0 flex-1 select-none",
                    },
                    sparklineSurface,
                ],
            });

        var outputCell = BuildMetricCell(
            _outputCellRef,
            "arc-generation-stats-cell-output",
            labels.Cell(labels.Output, _output.DisplayText),
            new DrawingSurface(_paintOutputCell)
            {
                Ref = _outputSurfaceRef,
                Measure = _measureOutputCell,
                ClipToBounds = false,
                Class = "block w-full select-none",
            });

        var costCell = BuildMetricCell(
            _costCellRef,
            "arc-generation-stats-cell-cost",
            labels.Cell(labels.Cost, _cost.DisplayText),
            new DrawingSurface(_paintCostCell)
            {
                Ref = _costSurfaceRef,
                Measure = _measureCostCell,
                ClipToBounds = false,
                Class = "block w-full select-none",
            });

        var cellsGrid = new Div
        {
            Class = !_narrow ? "grid w-full grid-cols-4" : IsTour ? "grid w-full grid-cols-2 gap-y-3.5" : "grid w-full grid-cols-2",
            Children = [ttftCell, speedCell, outputCell, costCell],
        };
        cellsGrid.Attributes["data-slot"] = "arc-generation-stats-cells";

        var cellsWrapper = new Div
        {
            Class = IsTour ? (_compact ? "relative w-full px-4 pt-2 pb-4" : "relative w-full px-[18px] pt-2 pb-4") : "relative w-full",
            Children = IsTour ? [cellsGrid] : [cellsGrid, cellLinesSurface],
        };

        return new Div
        {
            Class = "flex w-full flex-col",
            Children = IsTour ? [headRow, cellsWrapper] : [headRow, divider, cellsWrapper],
        };
    }

    private Div BuildMetricCell(Ref<Element> cellRef, string slot, string ariaLabel, Node content)
    {
        var cell = new Div
        {
            Ref = cellRef,
            AriaLabel = ariaLabel,
            Style = IsTour ? slot switch
            {
                "arc-generation-stats-cell-ttft" => "padding-right: 16px;",
                "arc-generation-stats-cell-output" when _narrow => "padding-right: 16px;",
                "arc-generation-stats-cell-cost" => "border-left: 1px solid var(--arc-border-subtle); padding-left: 16px;",
                _ when _narrow => "border-left: 1px solid var(--arc-border-subtle); padding-left: 16px;",
                _ => "border-left: 1px solid var(--arc-border-subtle); padding: 0 16px;",
            }
                : FormattableString.Invariant(
                $"padding: {GenerationStatsTokens.CellPadY:0}px {GenerationStatsTokens.CellPadX:0}px;"),
            Class = "min-w-0",
            Children = [content],
        };
        cell.Attributes["data-slot"] = slot;
        return cell;
    }

    private Div BuildInlineFace(GenerationStatsLabels labels, UIButton detailsButton)
    {
        var modelSurface = new DrawingSurface(_paintInlineModel)
        {
            Ref = _inlineModelSurfaceRef,
            Measure = _measureInlineModel,
            ClipToBounds = false,
            Class = "block shrink-0 select-none",
            OnContentBoxChanged = (_, _) =>
            {
                if (_containerWidthOverride is null && _rootRef.Current is { } r && r.BoundingRect.IsFinite && r.BoundingRect.Width > 0f)
                {
                    UpdateBreakpoints(r.BoundingRect.Width);
                }
            },
        };

        var statusSurface = new DrawingSurface(_paintInlineStatus)
        {
            Ref = _inlineStatusSurfaceRef,
            Measure = _measureInlineStatus,
            ClipToBounds = false,
            Role = Role.Status,
            AriaLabel = _header.CurrentStatusText,
            Class = "block shrink-0 select-none",
        };

        var ttftSurface = new DrawingSurface(_paintInlineTtft)
        {
            Ref = _ttftSurfaceRef,
            Measure = _measureInlineTtft,
            ClipToBounds = false,
            Class = "block shrink-0 select-none",
        };
        ttftSurface.Attributes["data-slot"] = "arc-generation-stats-cell-ttft";

        var speedSurface = new DrawingSurface(_paintInlineSpeed)
        {
            Ref = _speedSurfaceRef,
            Measure = _measureInlineSpeed,
            ClipToBounds = false,
            Class = "block shrink-0 select-none",
        };
        speedSurface.Attributes["data-slot"] = "arc-generation-stats-cell-speed";

        var outputSurface = new DrawingSurface(_paintInlineOutput)
        {
            Ref = _outputSurfaceRef,
            Measure = _measureInlineOutput,
            ClipToBounds = false,
            Class = "block shrink-0 select-none",
        };
        outputSurface.Attributes["data-slot"] = "arc-generation-stats-cell-output";

        var costSurface = new DrawingSurface(_paintInlineCost)
        {
            Ref = _costSurfaceRef,
            Measure = _measureInlineCost,
            ClipToBounds = false,
            Class = "block shrink-0 select-none",
        };
        costSurface.Attributes["data-slot"] = "arc-generation-stats-cell-cost";

        var row = new Div
        {
            Class = "flex w-full flex-wrap items-center gap-x-2 gap-y-1",
            Children =
            [
                modelSurface,
                statusSurface,
                ttftSurface,
                speedSurface,
                outputSurface,
                costSurface,
                detailsButton,
            ],
        };
        row.Attributes["data-slot"] = "arc-generation-stats-inline";
        return row;
    }

    private UIButton BuildDetailsButton(GenerationStatsLabels labels)
    {
        var surface = new DrawingSurface(_paintDetailsBtn)
        {
            Ref = _detailsSurfaceRef,
            Measure = _measureDetailsBtn,
            ClipToBounds = false,
            Class = "block select-none pointer-events-none",
        };

        var btn = new UIButton
        {
            Ref = _detailsBtnRef,
            AriaLabel = _isExpanded ? labels.HideDetails : labels.ShowDetails,
            Class = IsTour ? "inline-flex h-8 min-w-8 shrink-0 items-center justify-center rounded-[13px] bg-transparent p-0 cursor-pointer select-none"
                : "inline-flex h-7 min-w-7 shrink-0 items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SetExpandedInternal(!_isExpanded, fromUser: true),
            OnPointerEnter = _ => { _detailsBtn.IsHovered = true; InvalidateDetailsPaint(); },
            OnPointerLeave = _ => { _detailsBtn.IsHovered = false; InvalidateDetailsPaint(); },
            OnKeyDown = e =>
            {
                if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    SetExpandedInternal(!_isExpanded, fromUser: true);
                }
            },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-expanded"] = _isExpanded ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-generation-stats-toggle";
        btn.Attributes["data-compact"] = _compact ? "true" : "false";
        return btn;
    }

    private Div BuildErrorRow(Readout readout, GenerationStatsLabels labels)
    {
        string errMsg = string.IsNullOrWhiteSpace(readout.Error) ? labels.DefaultError : readout.Error!;
        var rowChildren = new NodeList(3)
        {
            ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 text-danger pointer-events-none"),
            new UIText(errMsg)
            {
                Ref = _errorTextRef,
                Class = "min-w-0 flex-1 text-[13px] text-secondary",
            },
        };

        if (_allowsRetry)
        {
            var retryBtn = new UIButton
            {
                Ref = _retryBtnRef,
                AriaLabel = labels.Retry,
                Style = FormattableString.Invariant($"height: {GenerationStatsTokens.ActionHeight:0}px; padding: 0 {GenerationStatsTokens.ActionPadX:0}px;"),
                Class = "inline-flex shrink-0 items-center justify-center rounded-pill border border-border bg-surface-muted text-xs font-medium text-foreground hover:bg-control-track cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => HandleRetryClick(),
                OnKeyDown = e =>
                {
                    if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        HandleRetryClick();
                    }
                },
                Children = [new UIText(labels.Retry)],
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-generation-stats-replay";
            rowChildren.Add(retryBtn);
        }

        string panelClass = _variant == GenerationStatsVariant.Inline
            ? "mt-2 flex w-full items-center gap-2.5 rounded-[14px] border border-border bg-surface"
            : "flex w-full items-center gap-2.5 border-t border-border-subtle";

        var errorRow = new Div
        {
            Style = FormattableString.Invariant(
                $"padding: {GenerationStatsTokens.ErrorPadY:0}px {GenerationStatsTokens.ErrorPadRight:0}px {GenerationStatsTokens.ErrorPadY:0}px {GenerationStatsTokens.ErrorPadLeft:0}px;"),
            Class = panelClass,
            Children = rowChildren,
        };
        errorRow.Attributes["data-slot"] = "arc-generation-stats-error";
        return errorRow;
    }

    private Div BuildBreakdownPanel(GenerationStatsLabels labels)
    {
        var breakdownSurface = new DrawingSurface(_paintBreakdown)
        {
            Ref = _breakdownSurfaceRef,
            Measure = _measureBreakdown,
            ClipToBounds = false,
            Role = Role.Group,
            AriaLabel = labels.TokenUsage,
            Class = "block w-full select-none",
        };

        var copySurface = new DrawingSurface(_paintCopyIcon)
        {
            Ref = _copySurfaceRef,
            Width = GenerationStatsTokens.ActionHeight,
            Height = GenerationStatsTokens.ActionHeight,
            ClipToBounds = false,
            Class = "block select-none pointer-events-none",
        };

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            AriaLabel = _copyIcon.IsCopied ? labels.CopiedJson : labels.CopyJson,
            Class = "inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => HandleCopyClick(),
            OnPointerEnter = _ => { _copyIcon.IsHovered = true; InvalidateCopyPaint(); },
            OnPointerLeave = _ => { _copyIcon.IsHovered = false; InvalidateCopyPaint(); },
            OnKeyDown = e =>
            {
                if (e.Modifiers == KeyModifiers.None && e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    HandleCopyClick();
                }
            },
            Children = [copySurface],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["title"] = labels.CopyJson;
        copyBtn.Attributes["data-slot"] = "arc-generation-stats-copy";

        object? effectiveNote = _note ?? (IsSample ? labels.SimulatedNote : null);
        Node noteNode = effectiveNote switch
        {
            Node n => new Div { Class = "min-w-0 flex-1 text-xs text-muted", Children = [n] },
            string s when !string.IsNullOrEmpty(s) => new UIText(s) { Class = "min-w-0 flex-1 text-xs text-muted" },
            _ => new Div { Class = "min-w-0 flex-1" },
        };

        var footerRow = new Div
        {
            Class = "flex w-full items-center justify-between gap-3",
            Children = [noteNode, copyBtn],
        };

        string panelClass = _variant == GenerationStatsVariant.Inline
            ? "mt-2 flex w-full flex-col gap-3.5 rounded-[14px] border border-border bg-surface"
            : "flex w-full flex-col gap-3.5 border-t border-border-subtle";

        var panel = new Div
        {
            Style = IsTour ? (_compact ? "padding: 16px 16px 10px;" : "padding: 16px 18px 10px;") : FormattableString.Invariant(
                $"padding: {GenerationStatsTokens.BreakdownPadTop:0}px {GenerationStatsTokens.BreakdownPadX:0}px {GenerationStatsTokens.BreakdownPadBottom:0}px {GenerationStatsTokens.BreakdownPadX:0}px;"),
            Class = panelClass,
            Children = [breakdownSurface, footerRow],
        };
        panel.Attributes["data-slot"] = "arc-generation-stats-breakdown";
        return panel;
    }

    // ------------------------------------------------------------------ Surface Measure & Paint Delegates (Zero DOM Rebuilds)

    private Size MeasureCardCell(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f ? ctx.AvailableWidth : 120f;
        // label (16) + 4px gap + value (26) = 46px
        float h = IsTour ? 42f : 16f + GenerationStatsTokens.CellGap + GenerationStatsTokens.CellValueHeight;
        return new Size(w, h);
    }

    private void PaintCardHeadSurface(DrawingSurfacePaintContext ctx)
    {
        _header.PaintCardHead(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens,
            EffectiveMotionLevel);
    }

    private void PaintInlineModelSurface(DrawingSurfacePaintContext ctx)
    {
        _header.PaintInlineModel(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens);
    }

    private void PaintInlineStatusSurface(DrawingSurfacePaintContext ctx)
    {
        _header.PaintInlineStatus(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens,
            EffectiveMotionLevel);
    }

    private void PaintDetailsBtnSurface(DrawingSurfacePaintContext ctx)
    {
        _detailsBtn.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens);
    }

    private void PaintCellLinesSurface(DrawingSurfacePaintContext ctx)
    {
        _cellLines.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens.BorderSubtle);
    }

    private void PaintTtftCellSurface(DrawingSurfacePaintContext ctx)
        => PaintCardCell(ctx, EffectiveLabels.FirstToken, _ttft);

    private void PaintSpeedCellSurface(DrawingSurfacePaintContext ctx)
        => PaintCardCell(ctx, EffectiveLabels.Speed, _speed);

    private void PaintOutputCellSurface(DrawingSurfacePaintContext ctx)
        => PaintCardCell(ctx, EffectiveLabels.Output, _output);

    private void PaintCostCellSurface(DrawingSurfacePaintContext ctx)
        => PaintCardCell(ctx, EffectiveLabels.Cost, _cost);

    private void PaintCardCell(DrawingSurfacePaintContext ctx, string label, GenerationStatsNumberEngine number)
    {
        var tokens = StatsTokens;
        float w = ctx.ContentBox.Width;
        var labelLayout = GetCellTextLayout(ctx.TextEngine, label, GenerationStatsTokens.CellLabelFontSize, w);
        labelLayout.Paint(ctx.DrawingContext, new Point(0f, 0f), new Paint(tokens.TextMuted));

        float valTop = IsTour ? 18f : 16f + GenerationStatsTokens.CellGap;
        float drawn = number.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Rect(0f, valTop, w, IsTour ? 24 : GenerationStatsTokens.CellValueHeight),
            IsTour ? 14f : GenerationStatsTokens.CellValueFontSize,
            FontWeight.Medium,
            tokens.Foreground);
        if (IsTour && ReferenceEquals(number, _speed))
        {
            var unit = GetCellTextLayout(ctx.TextEngine, EffectiveLabels.SpeedUnit.Trim(), 13, float.PositiveInfinity);
            unit.Paint(ctx.DrawingContext, new Point(drawn + 4, valTop + 12 - unit.Height * .5f), new Paint(tokens.TextSecondary));
        }
    }

    private void SyncDetailsClip()
    {
        if (_detailsClip.Current is not { } clip) return;
        float eased = 1 - MathF.Pow(1 - _detailsProgress, 3);
        clip.SetStyleOverride("height", _detailsProgress >= 1 ? "auto" : FormattableString.Invariant($"{eased * _detailsHeight:0.##}px"));
        clip.SetStyleOverride("opacity", FormattableString.Invariant($"{eased:0.###}"));
    }

    private void PaintSparklineSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = StatsTokens;
        Color stroke = DisplayedStatus == GenerationStatus.Error ? tokens.Danger : tokens.Accent;
        _sparkline.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), stroke);
    }

    private Size MeasureInlineMetric(TextEngine engine, GenerationStatsNumberEngine number, string? unitSuffix)
    {
        var dotLayout = GetCellTextLayout(engine, "·", GenerationStatsTokens.InlineFontSize, float.PositiveInfinity);
        var numSize = number.Measure(engine, GenerationStatsTokens.InlineFontSize, FontWeight.Normal, 24f);
        float unitW = string.IsNullOrEmpty(unitSuffix)
            ? 0f
            : GetCellTextLayout(engine, unitSuffix, GenerationStatsTokens.InlineFontSize, float.PositiveInfinity).Width;
        return new Size(MathF.Ceiling(dotLayout.Width + 8f + numSize.Width + unitW), 24f);
    }

    private void PaintInlineMetric(DrawingSurfacePaintContext ctx, GenerationStatsNumberEngine number, string? unitSuffix)
    {
        var tokens = StatsTokens;
        float h = ctx.ContentBox.Height;
        float cy = h * 0.5f;

        var dotLayout = GetCellTextLayout(ctx.TextEngine, "·", GenerationStatsTokens.InlineFontSize, float.PositiveInfinity);
        dotLayout.Paint(ctx.DrawingContext, new Point(0f, cy - dotLayout.Height * 0.5f), new Paint(tokens.TextMuted));

        float numX = dotLayout.Width + 8f;
        float drawnW = number.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Rect(numX, 0f, MathF.Max(1f, ctx.ContentBox.Width - numX), h),
            GenerationStatsTokens.InlineFontSize,
            FontWeight.Normal,
            tokens.TextSecondary);

        if (!string.IsNullOrEmpty(unitSuffix))
        {
            var unitLayout = GetCellTextLayout(ctx.TextEngine, unitSuffix, GenerationStatsTokens.InlineFontSize, float.PositiveInfinity);
            unitLayout.Paint(ctx.DrawingContext, new Point(numX + MathF.Max(drawnW, number.ReservedWidth), cy - unitLayout.Height * 0.5f), new Paint(tokens.TextSecondary));
        }
    }

    private void PaintBreakdownSurface(DrawingSurfacePaintContext ctx)
    {
        _breakdown.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens);
    }

    private void PaintCopyIconSurface(DrawingSurfacePaintContext ctx)
    {
        _copyIcon.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            StatsTokens);
    }

    private TextLayout GetCellTextLayout(TextEngine engine, string text, float fontSize, float maxWidth)
    {
        if (!ReferenceEquals(_cellLabelEngine, engine))
        {
            _cellLabelEngine = engine;
            _cellTextCache.Clear();
        }
        float quantW = float.IsFinite(maxWidth) ? MathF.Floor(maxWidth) : -1f;
        var key = (text, fontSize, quantW);
        if (_cellTextCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = GenerationStatsTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = float.IsFinite(maxWidth) ? "…" : null,
        };
        var layout = engine.CreateLayout(text, para, float.IsFinite(maxWidth) ? maxWidth : float.PositiveInfinity);
        if (_cellTextCache.Count > 48) _cellTextCache.Clear();
        _cellTextCache[key] = layout;
        return layout;
    }

    // ------------------------------------------------------------------ Zero-DOM-Rebuild Attribute & Paint Sync

    private void SyncRootAttributes(Readout? readoutOverride = null, string? modelNameOverride = null)
    {
        var labels = EffectiveLabels;
        var readout = readoutOverride ?? Read();
        string modelName = modelNameOverride ?? (readout.Model is { Name.Length: > 0 } m ? m.Name : labels.UnknownModel);

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("aria-label", labels.Group(modelName));
            rootEl.SetAttributeOverride("data-variant", _variant == GenerationStatsVariant.Inline ? "inline" : "card");
            rootEl.SetAttributeOverride("data-status", GenerationStatsFormat.StatusKey(readout.Status));
            rootEl.SetAttributeOverride("data-expanded", _isExpanded ? "true" : "false");
            rootEl.SetAttributeOverride("data-narrow", _narrow ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact", _compact ? "true" : "false");
            rootEl.SetAttributeOverride("data-error", readout.Status == GenerationStatus.Error ? "true" : "false");
            rootEl.SetAttributeOverride("data-sample", IsSample ? "true" : "false");
        }

        if (_headSurfaceRef.Current is { } headEl)
        {
            headEl.SetAttributeOverride("aria-label", _header.CurrentStatusText);
        }
        if (_inlineStatusSurfaceRef.Current is { } inlineStatusEl)
        {
            inlineStatusEl.SetAttributeOverride("aria-label", _header.CurrentStatusText);
        }
        if (_detailsBtnRef.Current is { } detEl)
        {
            detEl.SetAttributeOverride("aria-label", _isExpanded ? labels.HideDetails : labels.ShowDetails);
            detEl.SetAttributeOverride("aria-expanded", _isExpanded ? "true" : "false");
            detEl.SetAttributeOverride("data-compact", _compact ? "true" : "false");
        }

        SyncCellAriaLabels(readout);
        SyncCopyAriaLabel();
    }

    private void SyncCellAriaLabels(Readout _)
    {
        var labels = EffectiveLabels;
        _ttftCellRef.Current?.SetAttributeOverride("aria-label", labels.Cell(labels.FirstToken, _ttft.Target?.Text ?? labels.NoValue));
        _speedCellRef.Current?.SetAttributeOverride("aria-label", labels.Cell(labels.Speed, _speed.Target?.Text ?? labels.NoValue));
        _outputCellRef.Current?.SetAttributeOverride("aria-label", labels.Cell(labels.Output, _output.Target?.Text ?? labels.NoValue));
        _costCellRef.Current?.SetAttributeOverride("aria-label", labels.Cell(labels.Cost, _cost.Target?.Text ?? labels.NoValue));
    }

    private void SyncCopyAriaLabel()
    {
        var labels = EffectiveLabels;
        _copyBtnRef.Current?.SetAttributeOverride("aria-label", _copyIcon.IsCopied ? labels.CopiedJson : labels.CopyJson);
    }

    private void InvalidateHeaderPaint()
    {
        (_headSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_inlineModelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_inlineStatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateTtftPaint() => (_ttftSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateSpeedPaint() => (_speedSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateOutputPaint() => (_outputSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCostPaint() => (_costSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateSparklinePaint() => (_sparklineSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateDetailsPaint() => (_detailsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateBreakdownPaint() => (_breakdownSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateCopyPaint() => (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateInlineMetricLayouts()
    {
        (_inlineModelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_inlineStatusSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_ttftSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_speedSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_outputSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_costSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
    }

    private void InvalidateAllLayouts()
    {
        (_detailsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_breakdownSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        if (_variant == GenerationStatsVariant.Inline)
        {
            InvalidateInlineMetricLayouts();
        }
        InvalidateAllSurfaces();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateHeaderPaint();
        (_cellLinesSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        InvalidateTtftPaint();
        InvalidateSpeedPaint();
        InvalidateOutputPaint();
        InvalidateCostPaint();
        InvalidateSparklinePaint();
        InvalidateDetailsPaint();
        InvalidateBreakdownPaint();
        InvalidateCopyPaint();
    }
}
