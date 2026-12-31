using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Compact live expandable agent status pill and panel (1:1 fidelity rebuild of official
/// <c>TKCode.Arc.Special.Ai.AgentStatus</c>) built on retained <see cref="DrawingSurface"/> layers and imperative
/// style/attribute overrides driven by a single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and
/// 0 idle timers:
/// <list type="bullet">
///   <item>40 px pill with 24 px live orb (track, 86.4° arc spinning at 400°/s with OKLab pause crossfade, 440 ms closed ring draw-in for Done/Failed, spring-scaled Mark / stroked Check / stroked Cross / Stop glyphs, NeedsInput dot + single 900 ms ping), rolling activity labels with 2.4 s shimmer sweep and 24 px right-edge fade, and tabular live elapsed clock.</item>
///   <item>Smooth spring-expanding panel (≥ 384 px wide, 20→22 px radius morph, 200 ms delayed body reveal) with agent meta header, 3 px segmented step progress bar (480 ms fill tweens), wrapped step list with active shimmer, tense-change fade, eviction fade, Smooth spring row sliding, live per-step durations, and contextual Pause / Resume / Stop / Approve / Deny / Retry / Open run buttons.</item>
///   <item>Event-driven <see cref="AgentRunSimulation"/> with Coding &amp; Research scenarios, Light/Dark OKLCH palette, responsive &lt; 400 px compact mode, Escape-to-collapse, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class AgentStatus : Component
{
    private readonly record struct LabelInfo(
        string Key,
        string Text,
        string? Count,
        SvgDocument? Icon,
        AgentStatusLabelTone Tone,
        string Spoken,
        string FullText);

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_clockTickInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan s_openedConfirmDuration = TimeSpan.FromMilliseconds(1600);
    private static readonly AgentStatusModel s_defaultAgent = new();

    // Retained element refs (0 per-frame DOM rebuilds!)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _clipRef = new();
    private readonly Ref<Element> _rowRef = new();
    private readonly Ref<Element> _headRef = new();
    private readonly Ref<Element> _faceSurfaceRef = new();
    private readonly Ref<Element> _inlineActionsRef = new();
    private readonly Ref<Element> _inlineDenyRef = new();
    private readonly Ref<Element> _inlineDenyLabelRef = new();
    private readonly Ref<Element> _inlineApproveRef = new();
    private readonly Ref<Element> _inlineApproveLabelRef = new();
    private readonly Ref<Element> _inlineRetryRef = new();
    private readonly Ref<Element> _inlineRetryLabelRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly Ref<Element> _metaSurfaceRef = new();
    private readonly Ref<Element> _segmentsSurfaceRef = new();
    private readonly Ref<Element> _stepListSurfaceRef = new();
    private readonly Ref<Element> _emptySurfaceRef = new();
    private readonly Ref<Element> _footerRef = new();
    private readonly Ref<Element> _pauseBtnRef = new();
    private readonly Ref<Element> _resumeBtnRef = new();
    private readonly Ref<Element> _approveBtnRef = new();
    private readonly Ref<Element> _retryBtnRef = new();
    private readonly Ref<Element> _stopBtnRef = new();
    private readonly Ref<Element> _denyBtnRef = new();
    private readonly Ref<Element> _openRunBtnRef = new();
    private readonly Ref<Element> _openRunNormalRef = new();
    private readonly Ref<Element> _openRunNormalLabelRef = new();
    private readonly Ref<Element> _openRunOpenedRef = new();
    private readonly Ref<Element> _openRunOpenedLabelRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained drawing engines & caches
    private readonly AgentStatusIconCache _icons = new();
    private readonly AgentStatusFaceEngine _face = new();
    private readonly AgentStatusSegmentsEngine _segments = new();
    private readonly AgentStatusStepListEngine _stepList = new();
    private readonly AgentStatusRunClock _clock = new();
    private readonly IAgentStatusScheduler _uiScheduler;

    private AgentStatusCachedText _metaAgentCache;
    private AgentStatusCachedText _metaCounterCache;
    private AgentStatusCachedText _emptyTextCache;

    // Animated panel/pill geometry values
    private AgentStatusValue _pillWidthValue = new(120.0);
    private AgentStatusValue _openValue = new(0.0);
    private AgentStatusValue _panelHeightValue = new(AgentStatusTokens.PillHeight);
    private AgentStatusValue _bodyOpacityValue = new(0.0);
    private AgentStatusValue _actionsOpacityValue = new(0.0);

    // Delegates cached once to avoid allocations
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly EventHandler _onSimChanged;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureFace;
    private readonly Action<DrawingSurfacePaintContext> _paintFace;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureMeta;
    private readonly Action<DrawingSurfacePaintContext> _paintMeta;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureSegments;
    private readonly Action<DrawingSurfacePaintContext> _paintSegments;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureStepList;
    private readonly Action<DrawingSurfacePaintContext> _paintStepList;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureEmpty;
    private readonly Action<DrawingSurfacePaintContext> _paintEmpty;

    // Public property backing fields
    private AgentStatusRunState? _statusProp;
    private string? _agentNameProp;
    private bool _agentNameExplicit;
    private string _modelName = "claude-sonnet";
    private string? _activityStringProp;
    private AgentStatusActivity? _currentActivityProp;
    private IReadOnlyList<AgentStatusStep>? _stepsProp;
    private AgentStatusModel? _agentProp;
    private DateTimeOffset? _startedAtProp;
    private DateTimeOffset? _endedAtProp;
    private TimeSpan? _settleAfter = TimeSpan.FromSeconds(4);
    private AgentStatusPanelAlignment _panelAlignment = AgentStatusPanelAlignment.Center;
    private bool? _isExpandedProp;
    private bool _defaultExpanded;
    private int _maxSteps = 5;
    private string? _noticeProp;
    private AgentStatusActions _actions = AgentStatusActions.All;
    private AgentStatusLabels? _labels;
    private AgentRunSimulation? _simulation;
    private IAgentStatusScheduler? _schedulerProp;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state
    private bool _expanded;
    private bool _expandedInitialized;
    private bool _bodyVisible;
    private bool _actionsShown;
    private bool _opened;
    private bool _headHovered;
    private bool _compact;
    private float _availableWidth = float.NaN;
    private float _panelWidth = AgentStatusTokens.PanelMinWidth;
    private bool _sized;
    private bool _statusSeen;
    private AgentStatusRunState _lastStatus;
    private bool _settled;
    private AgentStatusRunState _display = AgentStatusRunState.Idle;
    private string? _lastKey;
    private string? _lastNotice;
    private int _lastNoticeVersion;
    private string _metaAgentText = "Agent";
    private string _metaCounterText = string.Empty;
    private string _emptyText = string.Empty;
    private bool _showEmpty;
    private bool _hasSteps;
    private bool _themeSubscribed;
    private bool _simSubscribed;
    private bool _readyFired;
    private bool _refreshing;
    private int _buildCount;

    // Clocks & timers
    private double _animNow;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private double _tickAccum;
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private bool _frameTimerIsFast;
    private IDisposable? _settleTimer;
    private IDisposable? _openedTimer;

    private readonly List<string> _announcements = new(16);
    private readonly List<AgentStatusStep> _shownScratch = new(8);

    private Action<PointerEvent>? _onHeadClick;
    private Action<PointerEvent>? _onHeadEnter;
    private Action<PointerEvent>? _onHeadLeave;
    private Action<PointerEvent>? _onDenyClick;
    private Action<PointerEvent>? _onApproveClick;
    private Action<PointerEvent>? _onRetryClick;
    private Action<PointerEvent>? _onPauseClick;
    private Action<PointerEvent>? _onResumeClick;
    private Action<PointerEvent>? _onStopClick;
    private Action<PointerEvent>? _onOpenRunClick;

    private string _lastAppliedPillW = string.Empty;
    private string _lastAppliedPillH = string.Empty;
    private string _lastAppliedSurfR = string.Empty;
    private string _lastAppliedClipR = string.Empty;
    private string _lastAppliedBodyOp = string.Empty;
    private string _lastAppliedActOp = string.Empty;
    private string _lastAppliedAlign = string.Empty;
    private bool _lastAppliedFloating;
    private bool _hasAppliedFloating;
    private string? _lastTickTimerText;
    private bool _lastTickShowsElapsed;

    public AgentStatus()
    {
        _uiScheduler = new AgentStatusUiClockScheduler(() => Root?.Clock);
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _onSimChanged = (_, _) => Refresh(animate: true);
        _stepList.TimeText = FormatStepTime;

        _measureFace = MeasureFaceSurface;
        _paintFace = PaintFaceSurface;
        _measureMeta = static ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 20f ? ctx.AvailableWidth : 358f, 16f);
        _paintMeta = PaintMetaSurface;
        _measureSegments = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 20f ? ctx.AvailableWidth : 358f, _hasSteps ? AgentStatusTokens.SegmentHeight : 0f);
        _paintSegments = PaintSegmentsSurface;
        _measureStepList = MeasureStepListSurface;
        _paintStepList = PaintStepListSurface;
        _measureEmpty = MeasureEmptySurface;
        _paintEmpty = PaintEmptySurface;
    }

    protected override bool PropsEqual(Component other) => other is AgentStatus o
        && _statusProp == o._statusProp
        && _agentNameExplicit == o._agentNameExplicit
        && string.Equals(_agentNameProp, o._agentNameProp, StringComparison.Ordinal)
        && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
        && string.Equals(_activityStringProp, o._activityStringProp, StringComparison.Ordinal)
        && Equals(_currentActivityProp, o._currentActivityProp)
        && ReferenceEquals(_stepsProp, o._stepsProp)
        && Equals(_agentProp, o._agentProp)
        && _startedAtProp == o._startedAtProp
        && _endedAtProp == o._endedAtProp
        && _settleAfter == o._settleAfter
        && _panelAlignment == o._panelAlignment
        && _defaultExpanded == o._defaultExpanded
        && _isExpandedProp == o._isExpandedProp
        && _maxSteps == o._maxSteps
        && string.Equals(_noticeProp, o._noticeProp, StringComparison.Ordinal)
        && _actions == o._actions
        && ReferenceEquals(_labels, o._labels)
        && ReferenceEquals(_simulation, o._simulation)
        && ReferenceEquals(_schedulerProp, o._schedulerProp)
        && _motionLevelOverride == o._motionLevelOverride
        && OnStatusChanged == o.OnStatusChanged
        && OnAction == o.OnAction
        && OnApprove == o.OnApprove
        && OnDeny == o.OnDeny
        && OnPause == o.OnPause
        && OnResume == o.OnResume
        && OnStop == o.OnStop
        && OnRetry == o.OnRetry
        && OnOpenRun == o.OnOpenRun
        && OnExpandedChanged == o.OnExpandedChanged
        && OnSettled == o.OnSettled
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AgentStatus)other;
        bool needRefresh = false;
        bool needAnim = false;
        bool needAlign = false;
        bool needMotion = false;
        bool simChanged = false;

        if (_statusProp != o._statusProp) { _statusProp = o._statusProp; needRefresh = true; needAnim = true; }
        if (_agentNameExplicit != o._agentNameExplicit || !string.Equals(_agentNameProp, o._agentNameProp, StringComparison.Ordinal))
        {
            _agentNameExplicit = o._agentNameExplicit;
            _agentNameProp = o._agentNameProp;
            needRefresh = true;
        }
        _modelName = o._modelName;
        if (!string.Equals(_activityStringProp, o._activityStringProp, StringComparison.Ordinal)) { _activityStringProp = o._activityStringProp; needRefresh = true; needAnim = true; }
        if (!Equals(_currentActivityProp, o._currentActivityProp)) { _currentActivityProp = o._currentActivityProp; needRefresh = true; needAnim = true; }
        if (!ReferenceEquals(_stepsProp, o._stepsProp)) { _stepsProp = o._stepsProp; needRefresh = true; needAnim = true; }
        if (!Equals(_agentProp, o._agentProp)) { _agentProp = o._agentProp; needRefresh = true; }
        if (_startedAtProp != o._startedAtProp) { _startedAtProp = o._startedAtProp; needRefresh = true; }
        if (_endedAtProp != o._endedAtProp) { _endedAtProp = o._endedAtProp; needRefresh = true; }
        if (_settleAfter != o._settleAfter) { _settleAfter = o._settleAfter; needRefresh = true; }
        if (_panelAlignment != o._panelAlignment) { _panelAlignment = o._panelAlignment; needAlign = true; }
        _defaultExpanded = o._defaultExpanded;
        if (_isExpandedProp != o._isExpandedProp)
        {
            _isExpandedProp = o._isExpandedProp;
            if (IsMounted && _isExpandedProp.HasValue)
            {
                SetExpandedInternal(_isExpandedProp.Value, animate: true, notify: false);
            }
        }
        if (_maxSteps != o._maxSteps) { _maxSteps = o._maxSteps; needRefresh = true; needAnim = true; }
        if (!string.Equals(_noticeProp, o._noticeProp, StringComparison.Ordinal)) { _noticeProp = o._noticeProp; needRefresh = true; }
        if (_actions != o._actions) { _actions = o._actions; needRefresh = true; }
        if (!ReferenceEquals(_labels, o._labels)) { _labels = o._labels; needRefresh = true; }
        if (!ReferenceEquals(_simulation, o._simulation))
        {
            DetachSimulation();
            _simulation = o._simulation;
            simChanged = true;
            needRefresh = true;
            needAnim = true;
        }
        _schedulerProp = o._schedulerProp;
        if (_motionLevelOverride != o._motionLevelOverride) { _motionLevelOverride = o._motionLevelOverride; needMotion = true; }

        OnStatusChanged = o.OnStatusChanged;
        OnAction = o.OnAction;
        OnApprove = o.OnApprove;
        OnDeny = o.OnDeny;
        OnPause = o.OnPause;
        OnResume = o.OnResume;
        OnStop = o.OnStop;
        OnRetry = o.OnRetry;
        OnOpenRun = o.OnOpenRun;
        OnExpandedChanged = o.OnExpandedChanged;
        OnSettled = o.OnSettled;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;

        if (IsMounted)
        {
            if (simChanged) AttachSimulation();
            if (needMotion) { ApplyMotionLevel(); UpdateClock(); }
            if (needRefresh) Refresh(animate: needAnim);
            else if (needAlign) ApplyAlignmentImperative();
        }
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Controlled run state. Setting it (or Activity/StartedAt/Steps) takes precedence over <see cref="Simulation"/>.</summary>
    public AgentStatusRunState? Status
    {
        get => _statusProp;
        set
        {
            if (_statusProp == value) return;
            _statusProp = value;
            if (IsMounted) Refresh(animate: true);
        }
    }

    /// <summary>Backward-compatible agent display name. Prefer <see cref="Agent"/> for custom icon mark and tint.</summary>
    public string AgentName
    {
        get => _agentNameExplicit ? (_agentNameProp ?? string.Empty) : EffectiveAgentName;
        set
        {
            _agentNameExplicit = true;
            if (string.Equals(_agentNameProp, value, StringComparison.Ordinal)) return;
            _agentNameProp = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>Backward-compatible model name property.</summary>
    public string ModelName
    {
        get => _modelName;
        set => _modelName = value ?? string.Empty;
    }

    /// <summary>Backward-compatible activity headline string. For icon + live count support, use <see cref="CurrentActivity"/>.</summary>
    public string? Activity
    {
        get => _activityStringProp;
        set
        {
            if (string.Equals(_activityStringProp, value, StringComparison.Ordinal)) return;
            _activityStringProp = value;
            if (IsMounted) Refresh(animate: true);
        }
    }

    /// <summary>Structured current activity (label, optional 24×24 SVG icon, optional live count "8 of 12").</summary>
    public AgentStatusActivity? CurrentActivity
    {
        get => _currentActivityProp;
        set
        {
            if (Equals(_currentActivityProp, value)) return;
            _currentActivityProp = value;
            if (IsMounted) Refresh(animate: true);
        }
    }

    /// <summary>All steps of the run (including Pending so the segmented progress bar knows the total).</summary>
    public IReadOnlyList<AgentStatusStep>? Steps
    {
        get => _stepsProp;
        set
        {
            if (ReferenceEquals(_stepsProp, value)) return;
            _stepsProp = value;
            if (IsMounted) Refresh(animate: true);
        }
    }

    /// <summary>Agent identity (name, optional 24×24 SVG mark, optional tint color).</summary>
    public AgentStatusModel? Agent
    {
        get => _agentProp;
        set
        {
            if (Equals(_agentProp, value)) return;
            _agentProp = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>When the run started; active timer counts from here excluding paused and failed stretches.</summary>
    public DateTimeOffset? StartedAt
    {
        get => _startedAtProp;
        set
        {
            if (_startedAtProp == value) return;
            _startedAtProp = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>When the run ended; defaults to the instant Completed/Stopped was observed.</summary>
    public DateTimeOffset? EndedAt
    {
        get => _endedAtProp;
        set
        {
            if (_endedAtProp == value) return;
            _endedAtProp = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>How long after Completed or Stopped the pill settles back to Ready (4 s by default; null keeps result).</summary>
    public TimeSpan? SettleAfter
    {
        get => _settleAfter;
        set
        {
            if (_settleAfter == value) return;
            _settleAfter = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>Which edge of the pill the open panel grows from.</summary>
    public AgentStatusPanelAlignment PanelAlignment
    {
        get => _panelAlignment;
        set
        {
            if (_panelAlignment == value) return;
            _panelAlignment = value;
            if (IsMounted) ApplyAlignmentImperative();
        }
    }

    /// <summary>Whether the panel starts expanded on initial mount (default false).</summary>
    public bool DefaultExpanded
    {
        get => _defaultExpanded;
        set => _defaultExpanded = value;
    }

    /// <summary>Controlled expanded state; leave null to manage expansion via <see cref="Expand"/>/<see cref="Collapse"/>/<see cref="Toggle"/>.</summary>
    public bool? IsExpanded
    {
        get => _isExpandedProp;
        set
        {
            if (_isExpandedProp == value) return;
            _isExpandedProp = value;
            if (IsMounted && value.HasValue)
            {
                SetExpandedInternal(value.Value, animate: true, notify: false);
            }
        }
    }

    /// <summary>How many latest non-pending steps the panel lists (default 5; minimum 1).</summary>
    public int MaxSteps
    {
        get => _maxSteps;
        set
        {
            int clamped = Math.Max(1, value);
            if (_maxSteps == clamped) return;
            _maxSteps = clamped;
            if (IsMounted) Refresh(animate: true);
        }
    }

    /// <summary>One-off polite announcement notice appended to the status announcement.</summary>
    public string? Notice
    {
        get => _noticeProp;
        set
        {
            if (string.Equals(_noticeProp, value, StringComparison.Ordinal)) return;
            _noticeProp = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>Flags choosing which action buttons may be shown when applicable to the state.</summary>
    public AgentStatusActions Actions
    {
        get => _actions;
        set
        {
            if (_actions == value) return;
            _actions = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>Localization and formatting labels.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentStatusLabels Labels
    {
        get => _labels ?? AgentStatusLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted) Refresh(animate: false);
        }
    }

    /// <summary>Optional scripted simulation driving the pill while no host data is provided.</summary>
    public AgentRunSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (ReferenceEquals(_simulation, value)) return;
            DetachSimulation();
            _simulation = value;
            if (IsMounted)
            {
                AttachSimulation();
                Refresh(animate: true);
            }
        }
    }

    /// <summary>Optional deterministic scheduler (tests pass <see cref="AgentStatusManualScheduler"/>; live UI uses <see cref="UIClock"/>).</summary>
    public IAgentStatusScheduler? Scheduler
    {
        get => _schedulerProp;
        set => _schedulerProp = value;
    }

    /// <summary>Optional motion level override (defaults to theme's <see cref="ArcThemeState.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                ApplyMotionLevel();
                UpdateClock();
            }
        }
    }

    public Action<AgentStatusRunState>? OnStatusChanged { get; set; }
    public Action<AgentStatusActionEvent>? OnAction { get; set; }
    public Action? OnApprove { get; set; }
    public Action? OnDeny { get; set; }
    public Action? OnPause { get; set; }
    public Action? OnResume { get; set; }
    public Action? OnStop { get; set; }
    public Action? OnRetry { get; set; }
    public Action? OnOpenRun { get; set; }
    public Action<bool>? OnExpandedChanged { get; set; }
    public Action? OnSettled { get; set; }
    public Action<AgentStatus>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Opens the step detail panel.</summary>
    public void Expand() => SetExpandedInternal(true, animate: true, notify: true);

    /// <summary>Closes the step detail panel.</summary>
    public void Collapse() => SetExpandedInternal(false, animate: true, notify: true);

    /// <summary>Toggles the step detail panel open or closed.</summary>
    public void Toggle() => SetExpandedInternal(!EffectiveExpanded, animate: true, notify: true);

    // ------------------------------------------------------------------ Internal test hooks

    internal int BuildCount => _buildCount;
    internal AgentStatusRunState DisplayState => _display;
    internal bool IsExpandedState => EffectiveExpanded;
    internal bool IsCompact => _compact;
    internal bool IsClockRunning => _frameTimer is not null;
    internal bool HasPendingSettleTimer => _settleTimer is not null;
    internal bool HasPendingOpenTimer => _openedTimer is not null;
    internal double OpenProgress => _openValue.Value(_animNow);
    internal double PillWidthTarget => _pillWidthValue.Target;
    internal double PanelWidth => _panelWidth;
    internal AgentStatusFaceEngine Face => _face;
    internal AgentStatusSegmentsEngine Segments => _segments;
    internal AgentStatusStepListEngine StepList => _stepList;
    internal IReadOnlyList<string> Announcements => _announcements;

    internal void InvokeAction(AgentStatusActions action) => HandleAction(action);
    internal void SettleNow() => Settle();
    internal void TickNow() => TickClock();

    // ------------------------------------------------------------------ Effective helpers

    private IAgentStatusScheduler ActiveScheduler => _schedulerProp ?? _uiScheduler;
    private AgentStatusLabels EffectiveLabels =>
        _labels ?? AgentStatusLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool EffectiveExpanded => _isExpandedProp ?? _expanded;

    private bool HasHostData() =>
        _statusProp.HasValue
        || _currentActivityProp is not null
        || _activityStringProp is not null
        || _startedAtProp.HasValue
        || (_stepsProp is { Count: > 0 });

    private AgentRunSimulation? ActiveSim => _simulation is not null && !HasHostData() ? _simulation : null;

    private ArcDesignTokens StatusTokens => ActiveSim?.Scenario.IsExample == true
        ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    private AgentStatusRunState EffectiveStatus => ActiveSim?.Status ?? _statusProp ?? AgentStatusRunState.Idle;

    private AgentStatusActivity? EffectiveActivity
    {
        get
        {
            if (ActiveSim is { } sim) return sim.Activity;
            if (_currentActivityProp is not null) return _currentActivityProp;
            if (_activityStringProp is not null) return new AgentStatusActivity(_activityStringProp);
            return null;
        }
    }

    private IReadOnlyList<AgentStatusStep> EffectiveSteps => ActiveSim is { } sim ? sim.Steps : (_stepsProp ?? []);

    private AgentStatusModel EffectiveAgent => _agentProp ?? ActiveSim?.Agent ?? s_defaultAgent;

    private string EffectiveAgentName
    {
        get
        {
            if (_agentProp is { Name.Length: > 0 } explicitAgent) return explicitAgent.Name;
            if (_agentNameExplicit && !string.IsNullOrEmpty(_agentNameProp)) return _agentNameProp;
            if (ActiveSim is { Agent.Name.Length: > 0 } sim) return sim.Agent.Name;
            return EffectiveLabels.DefaultAgentName;
        }
    }

    private DateTimeOffset? EffectiveStartedAt => ActiveSim is { } sim ? sim.StartedAt : _startedAtProp;
    private DateTimeOffset? EffectiveEndedAt => ActiveSim is { } sim ? sim.EndedAt : _endedAtProp;
    private string? EffectiveNotice => ActiveSim is { } sim ? sim.Notice : _noticeProp;

    private static bool IsLiveState(AgentStatusRunState state)
        => state is AgentStatusRunState.Running or AgentStatusRunState.WaitingApproval or AgentStatusRunState.Paused;

    private bool InlineVisible()
    {
        if (EffectiveExpanded) return false;
        return _display switch
        {
            AgentStatusRunState.WaitingApproval => (_actions & (AgentStatusActions.Approve | AgentStatusActions.Deny)) != 0,
            AgentStatusRunState.Failed => (_actions & AgentStatusActions.Retry) != 0,
            _ => false,
        };
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        if (!_expandedInitialized)
        {
            _expandedInitialized = true;
            _expanded = _isExpandedProp ?? _defaultExpanded;
        }

        AttachSimulation();
        ApplyMotionLevel();
        Refresh(animate: false);

        if (EffectiveExpanded)
        {
            SnapPanelOpen();
        }
        else
        {
            SnapPanelClosed();
        }

        UpdateClock();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopClock();
        StopSettle();
        StopOpened();
        DetachSimulation();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void AttachSimulation()
    {
        if (_simulation is null || _simSubscribed) return;
        _simulation.BindHostScheduler(ActiveScheduler);
        _simulation.Changed += _onSimChanged;
        _simSubscribed = true;
    }

    private void DetachSimulation()
    {
        if (_simulation is null || !_simSubscribed) return;
        _simulation.Changed -= _onSimChanged;
        _simSubscribed = false;
    }

    private void HandleThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        _icons.Clear();
        _hasAppliedFloating = false;
        ApplyMotionLevel();
        ApplyGeometryImperative();
        RepaintAllSurfaces();
        UpdateClock();
    }

    private void ApplyMotionLevel()
    {
        var level = EffectiveMotionLevel;
        _face.SetMotionLevel(level);
        _segments.SetMotionLevel(level);
        _stepList.SetMotionLevel(level);
        if (level == ArcMotionLevel.Off)
        {
            _pillWidthValue.Jump(_pillWidthValue.Target);
            _openValue.Jump(_openValue.Target);
            _panelHeightValue.Jump(_panelHeightValue.Target);
            _bodyOpacityValue.Jump(_bodyOpacityValue.Target);
            _actionsOpacityValue.Jump(_actionsOpacityValue.Target);
            ApplyGeometryImperative();
        }
    }

    // ------------------------------------------------------------------ Core state refresh (0 DOM rebuilds!)

    private void Refresh(bool animate)
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            if (IsMounted && ActiveSim is { IsStarted: false } sim)
            {
                sim.BindHostScheduler(ActiveScheduler);
                sim.Start();
            }
            RefreshCore(animate);
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void RefreshCore(bool animate)
    {
        var labels = EffectiveLabels;
        var now = ActiveScheduler.UtcNow;
        var status = EffectiveStatus;
        var prevDisplay = _display;

        if (!_statusSeen || status != _lastStatus)
        {
            _statusSeen = true;
            _lastStatus = status;
            _settled = false;
            StopSettle();
        }

        _clock.SetStartedAt(EffectiveStartedAt);
        _clock.EndedAt = EffectiveEndedAt;
        _clock.Observe(status, now);

        bool finished = status is AgentStatusRunState.Completed or AgentStatusRunState.Stopped;
        if (finished && !_settled && _settleTimer is null && IsMounted && _settleAfter is { } after)
        {
            StartSettle(after);
        }

        _display = _settled && finished ? AgentStatusRunState.Idle : status;

        var agent = EffectiveAgent;
        _face.SetMark(agent.Mark, agent.MarkColor);

        var elapsed = _clock.Elapsed(now);
        var info = ComputeLabel(labels, elapsed);
        bool inline = InlineVisible();
        string timerText = labels.FormatTimer(elapsed);
        bool showsElapsed = IsLiveState(_display);

        bool canAnimate = animate && IsMounted;
        _face.SetState(_display, canAnimate);
        _face.SetLabel(info.Key, info.Text, info.Count, info.Icon, info.Tone, canAnimate);
        _face.SetTimer(timerText, showsElapsed && !(_compact && inline), canAnimate);

        if (_headRef.Current is { } headEl)
        {
            headEl.SetAttributeOverride("aria-label", labels.PillName(EffectiveAgentName, info.FullText, showsElapsed ? timerText : null));
            headEl.SetAttributeOverride("aria-expanded", EffectiveExpanded ? "true" : "false");
        }

        Announce(labels, info);
        UpdateButtonsImperative(canAnimate);
        UpdateBodyData(canAnimate);
        UpdateSizesImperative(canAnimate);
        SyncRootAttributesImperative();
        RepaintAllSurfaces();
        UpdateClock();

        if (_statusSeen && prevDisplay != _display && ActiveSim is not null)
        {
            OnStatusChanged?.Invoke(_display);
        }
    }

    private LabelInfo ComputeLabel(AgentStatusLabels labels, TimeSpan elapsed)
    {
        var activity = EffectiveActivity;
        switch (_display)
        {
            case AgentStatusRunState.Running:
            {
                string text = activity?.Label is { Length: > 0 } label ? label : labels.Working;
                string? count = activity is { HasProgress: true } ? labels.Count(activity.ProgressValue!.Value, activity.ProgressTotal!.Value) : null;
                return new LabelInfo("working:" + text, text, count, activity?.Icon, AgentStatusLabelTone.Live, text, count is null ? text : text + " " + count);
            }
            case AgentStatusRunState.WaitingApproval:
            {
                string text = activity?.Label is { Length: > 0 } label ? label : labels.NeedsInput;
                return new LabelInfo("needs:" + text, text, null, activity?.Icon, AgentStatusLabelTone.Plain, text, text);
            }
            case AgentStatusRunState.Paused:
                return new LabelInfo("paused", labels.Paused, null, ArcIcons.Pause, AgentStatusLabelTone.Quiet, labels.Paused, labels.Paused);
            case AgentStatusRunState.Completed:
            {
                string? outcome = activity?.Label;
                string text = labels.DoneIn(labels.FormatTotal(elapsed), outcome);
                string spoken = labels.DoneInSpoken(labels.FormatTotalSpoken(elapsed), outcome);
                return new LabelInfo("done", text, null, null, AgentStatusLabelTone.Plain, spoken, text);
            }
            case AgentStatusRunState.Failed:
            {
                string text = activity?.Label is { Length: > 0 } label ? label : labels.Failed;
                return new LabelInfo("failed:" + text, text, null, null, AgentStatusLabelTone.Plain, text, text);
            }
            case AgentStatusRunState.Stopped:
            {
                string text = labels.StoppedAfter(labels.FormatTotal(elapsed));
                string spoken = labels.StoppedAfterSpoken(labels.FormatTotalSpoken(elapsed));
                return new LabelInfo("stopped", text, null, null, AgentStatusLabelTone.Quiet, spoken, text);
            }
            default:
                return new LabelInfo("ready", labels.Ready, null, null, AgentStatusLabelTone.Quiet, labels.Ready, labels.Ready);
        }
    }

    private void Announce(AgentStatusLabels labels, LabelInfo info)
    {
        string? notice = EffectiveNotice;
        int version = ActiveSim?.NoticeVersion ?? 0;
        bool noticeChanged = !string.IsNullOrEmpty(notice) && (!string.Equals(notice, _lastNotice, StringComparison.Ordinal) || version != _lastNoticeVersion);
        bool keyChanged = _lastKey is not null && !string.Equals(info.Key, _lastKey, StringComparison.Ordinal);

        if (_lastKey is not null && (keyChanged || noticeChanged))
        {
            string message = labels.Announcement(EffectiveAgentName, info.Spoken, noticeChanged ? notice : null);
            _announcements.Add(message);
            if (_announcements.Count > 64) _announcements.RemoveAt(0);
            if (_announcerRef.Current is { } ann)
            {
                ann.SetAttributeOverride("data-announcement", message);
                ann.SetAttributeOverride("aria-label", message);
            }
        }
        _lastKey = info.Key;
        _lastNotice = notice;
        _lastNoticeVersion = version;
    }

    private void UpdateBodyData(bool animate)
    {
        var labels = EffectiveLabels;
        string agentName = EffectiveAgentName;
        var all = EffectiveSteps;
        _hasSteps = all.Count > 0;

        _shownScratch.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].State != AgentStatusStepState.Pending)
            {
                _shownScratch.Add(all[i]);
            }
        }
        if (_shownScratch.Count > _maxSteps)
        {
            _shownScratch.RemoveRange(0, _shownScratch.Count - _maxSteps);
        }

        var states = all.Count > 0 ? new AgentStatusStepState[all.Count] : [];
        int finished = 0;
        int current = -1;
        for (int i = 0; i < all.Count; i++)
        {
            var s = all[i].State;
            states[i] = s;
            if (s is AgentStatusStepState.Done or AgentStatusStepState.Skipped)
            {
                finished++;
            }
            else if (current < 0 && s is AgentStatusStepState.Active or AgentStatusStepState.Waiting or AgentStatusStepState.Failed)
            {
                current = i;
            }
        }

        _metaAgentText = agentName;
        bool live = _display is AgentStatusRunState.Running or AgentStatusRunState.WaitingApproval or AgentStatusRunState.Paused or AgentStatusRunState.Failed;
        _metaCounterText = all.Count == 0
            ? string.Empty
            : live
                ? labels.StepOf(current >= 0 ? current + 1 : Math.Min(all.Count, finished + 1), all.Count)
                : labels.StepsFinished(finished, all.Count);

        string progressValueText = labels.ProgressValueText(finished, all.Count);
        _segments.SetStates(states, finished, progressValueText, animate && _bodyVisible);
        if (_segmentsSurfaceRef.Current is { } segEl)
        {
            segEl.SetAttributeOverride("aria-label", labels.RunProgress);
            segEl.SetAttributeOverride("aria-valuetext", progressValueText);
            segEl.SetAttributeOverride("aria-valuemin", "0");
            segEl.SetAttributeOverride("aria-valuemax", all.Count.ToString(CultureInfo.InvariantCulture));
            segEl.SetAttributeOverride("aria-valuenow", finished.ToString(CultureInfo.InvariantCulture));
            segEl.SetStyleOverride("display", _hasSteps ? "block" : "none");
        }

        _stepList.IsPaused = _display == AgentStatusRunState.Paused;
        _stepList.SetSteps(_shownScratch, animate && _bodyVisible && _bodyOpacityValue.Value(_animNow) > 0.05);

        _showEmpty = _shownScratch.Count == 0;
        _emptyText = labels.EmptyPanel(agentName);

        if (_stepListSurfaceRef.Current is { } stepsEl)
        {
            stepsEl.SetStyleOverride("display", _showEmpty ? "none" : "block");
            stepsEl.SetAttributeOverride("aria-label", _stepList.BuildAccessibleSummary());
            (stepsEl as DrawingSurfaceElement)?.InvalidateLayout();
        }
        if (_emptySurfaceRef.Current is { } emptyEl)
        {
            emptyEl.SetStyleOverride("display", _showEmpty ? "block" : "none");
            emptyEl.SetAttributeOverride("aria-label", _emptyText);
            (emptyEl as DrawingSurfaceElement)?.InvalidateLayout();
        }
        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetAttributeOverride("aria-label", labels.RunDetails(agentName));
        }

        RetargetPanelHeightImperative(animate);
    }

    private void UpdateButtonsImperative(bool animate)
    {
        var state = _display;
        var actions = _actions;
        bool inline = InlineVisible();

        bool showInlineDeny = inline && state == AgentStatusRunState.WaitingApproval && (actions & AgentStatusActions.Deny) != 0;
        bool showInlineApprove = inline && state == AgentStatusRunState.WaitingApproval && (actions & AgentStatusActions.Approve) != 0;
        bool showInlineRetry = inline && state == AgentStatusRunState.Failed && (actions & AgentStatusActions.Retry) != 0;
        bool anyInline = showInlineDeny || showInlineApprove || showInlineRetry;

        SetButtonVisible(_inlineDenyRef, showInlineDeny);
        SetButtonVisible(_inlineApproveRef, showInlineApprove);
        SetButtonVisible(_inlineRetryRef, showInlineRetry);
        ApplyCompactButtonStyle(_inlineDenyRef, _inlineDenyLabelRef, inline: true);
        ApplyCompactButtonStyle(_inlineApproveRef, _inlineApproveLabelRef, inline: true);
        ApplyCompactButtonStyle(_inlineRetryRef, _inlineRetryLabelRef, inline: true);

        if (_inlineActionsRef.Current is { } inlineWrap)
        {
            if (anyInline)
            {
                inlineWrap.SetStyleOverride("display", "flex");
                if (!_actionsShown)
                {
                    if (animate && EffectiveMotionLevel != ArcMotionLevel.Off)
                    {
                        _actionsOpacityValue.Jump(0.0);
                        _actionsOpacityValue.Tween(1.0, _animNow, 0.14, AgentStatusEase.Standard);
                        inlineWrap.SetStyleOverride("opacity", "0");
                    }
                    else
                    {
                        _actionsOpacityValue.Jump(1.0);
                        inlineWrap.SetStyleOverride("opacity", "1");
                    }
                }
            }
            else
            {
                inlineWrap.SetStyleOverride("display", "none");
                _actionsOpacityValue.Jump(0.0);
            }
        }
        _actionsShown = anyInline;

        bool showPause = state == AgentStatusRunState.Running && (actions & AgentStatusActions.Pause) != 0;
        bool showResume = state == AgentStatusRunState.Paused && (actions & AgentStatusActions.Resume) != 0;
        bool showApprove = state == AgentStatusRunState.WaitingApproval && (actions & AgentStatusActions.Approve) != 0;
        bool showRetry = state == AgentStatusRunState.Failed && (actions & AgentStatusActions.Retry) != 0;
        bool showStop = state is AgentStatusRunState.Running or AgentStatusRunState.Paused && (actions & AgentStatusActions.Stop) != 0;
        bool showDeny = state == AgentStatusRunState.WaitingApproval && (actions & AgentStatusActions.Deny) != 0;
        bool showOpen = (actions & AgentStatusActions.OpenRun) != 0;

        // Preserve keyboard focus across role swaps (Pause <-> Resume) or return focus to head if a focused button hides.
        var focused = Root?.FocusManager.FocusedElement;
        if (focused is not null)
        {
            if (ReferenceEquals(focused, _pauseBtnRef.Current) && !showPause && showResume)
            {
                _resumeBtnRef.Current?.Focus();
            }
            else if (ReferenceEquals(focused, _resumeBtnRef.Current) && !showResume && showPause)
            {
                _pauseBtnRef.Current?.Focus();
            }
            else if ((ReferenceEquals(focused, _pauseBtnRef.Current) && !showPause)
                || (ReferenceEquals(focused, _resumeBtnRef.Current) && !showResume)
                || (ReferenceEquals(focused, _approveBtnRef.Current) && !showApprove)
                || (ReferenceEquals(focused, _retryBtnRef.Current) && !showRetry)
                || (ReferenceEquals(focused, _stopBtnRef.Current) && !showStop)
                || (ReferenceEquals(focused, _denyBtnRef.Current) && !showDeny)
                || (ReferenceEquals(focused, _inlineApproveRef.Current) && !showInlineApprove)
                || (ReferenceEquals(focused, _inlineDenyRef.Current) && !showInlineDeny)
                || (ReferenceEquals(focused, _inlineRetryRef.Current) && !showInlineRetry))
            {
                _headRef.Current?.Focus();
            }
        }

        SetButtonVisible(_pauseBtnRef, showPause);
        SetButtonVisible(_resumeBtnRef, showResume);
        SetButtonVisible(_approveBtnRef, showApprove);
        SetButtonVisible(_retryBtnRef, showRetry);
        SetButtonVisible(_stopBtnRef, showStop);
        SetButtonVisible(_denyBtnRef, showDeny);
        SetButtonVisible(_openRunBtnRef, showOpen);

        if (_openRunNormalRef.Current is { } normSpan)
        {
            normSpan.SetStyleOverride("display", _opened ? "none" : "inline-flex");
        }
        if (_openRunOpenedRef.Current is { } openSpan)
        {
            openSpan.SetStyleOverride("display", _opened ? "inline-flex" : "none");
        }
        ApplyCompactButtonStyle(_openRunBtnRef, _openRunNormalLabelRef, inline: false);
        ApplyCompactButtonStyle(_openRunBtnRef, _openRunOpenedLabelRef, inline: false);
        if (_openRunBtnRef.Current is { } openBtn)
        {
            var labels = EffectiveLabels;
            openBtn.SetAttributeOverride("aria-label", _opened ? labels.Opened : labels.OpenRun);
        }

        bool anyFooter = showPause || showResume || showApprove || showRetry || showStop || showDeny || showOpen;
        if (_footerRef.Current is { } footerEl)
        {
            footerEl.SetStyleOverride("display", anyFooter ? "flex" : "none");
        }
    }

    private static void SetButtonVisible(Ref<Element> btnRef, bool visible)
    {
        if (btnRef.Current is { } el)
        {
            el.SetStyleOverride("display", visible ? "inline-flex" : "none");
        }
    }

    private void ApplyCompactButtonStyle(Ref<Element> btnRef, Ref<Element> labelRef, bool inline)
    {
        if (labelRef.Current is { } lbl)
        {
            lbl.SetStyleOverride("display", _compact ? "none" : "inline");
        }
        if (btnRef.Current is { } btn)
        {
            if (_compact)
            {
                float sz = inline ? AgentStatusTokens.InlineButtonHeight : AgentStatusTokens.PanelButtonHeight;
                btn.SetStyleOverride("width", FormattableString.Invariant($"{sz:0}px"));
                btn.SetStyleOverride("padding-left", "0px");
                btn.SetStyleOverride("padding-right", "0px");
            }
            else
            {
                btn.SetStyleOverride("width", "auto");
                btn.SetStyleOverride("padding-left", "12px");
                btn.SetStyleOverride("padding-right", "12px");
            }
        }
    }

    // ------------------------------------------------------------------ Geometry & expand/collapse springs

    private void UpdateAvailableWidth()
    {
        float avail = float.NaN;
        if (_rootRef.Current?.Parent is { } parent)
        {
            float pw = parent.GetBoundingClientRect().Width;
            if (pw > 10f && float.IsFinite(pw))
            {
                avail = pw;
            }
        }
        if (float.IsFinite(avail) && (float.IsNaN(_availableWidth) || MathF.Abs(avail - _availableWidth) > 0.5f))
        {
            _availableWidth = avail;
            bool nextCompact = avail < AgentStatusTokens.CompactBreakpoint;
            if (nextCompact != _compact)
            {
                _compact = nextCompact;
                RefreshCore(animate: false);
            }
            else
            {
                UpdateSizesImperative(animate: false);
            }
        }
    }

    private float ComputeInlineWidth()
    {
        if (!_actionsShown) return 0f;
        int count = 0;
        float w = 8f; // 4px margin left + right
        if (_display == AgentStatusRunState.WaitingApproval)
        {
            if ((_actions & AgentStatusActions.Deny) != 0)
            {
                w += _compact ? 30f : 74f;
                count++;
            }
            if ((_actions & AgentStatusActions.Approve) != 0)
            {
                w += _compact ? 30f : 92f;
                count++;
            }
        }
        else if (_display == AgentStatusRunState.Failed && (_actions & AgentStatusActions.Retry) != 0)
        {
            w += _compact ? 30f : 76f;
            count++;
        }
        if (count > 1) w += 4f * (count - 1);
        return count > 0 ? w : 0f;
    }

    private float ComputePanelWidth()
    {
        // The two demo runs keep a stable 384px panel while the pill changes to a longer label.
        float width = ActiveSim?.Scenario.IsExample == true
            ? AgentStatusTokens.PanelMinWidth
            : MathF.Max(AgentStatusTokens.PanelMinWidth, (float)_pillWidthValue.Target);
        return float.IsFinite(_availableWidth) ? MathF.Min(_availableWidth, width) : width;
    }

    private float ComputePanelHeight()
    {
        // 2px border + 38px head row + body padding (6 top + 12 bottom = 18)
        float bodyHeight = AgentStatusTokens.BodyPadTop + AgentStatusTokens.BodyPadBottom;
        // Progress header: 2px margin-top + 16px meta + (8px gap + 3px segments if steps exist)
        bodyHeight += 2f + 16f + (_hasSteps ? 8f + AgentStatusTokens.SegmentHeight : 0f);
        // Gap + steps/empty area
        float contentH = _showEmpty ? 40f : MathF.Max(AgentStatusTokens.StepRowMinHeight, _stepList.ListHeight);
        bodyHeight += AgentStatusTokens.BodyGap + contentH;
        // Footer (32px) if any footer button is visible
        bool anyFooter = (_actions & AgentStatusActions.OpenRun) != 0
            || (_display == AgentStatusRunState.Running && (_actions & (AgentStatusActions.Pause | AgentStatusActions.Stop)) != 0)
            || (_display == AgentStatusRunState.Paused && (_actions & (AgentStatusActions.Resume | AgentStatusActions.Stop)) != 0)
            || (_display == AgentStatusRunState.WaitingApproval && (_actions & (AgentStatusActions.Approve | AgentStatusActions.Deny)) != 0)
            || (_display == AgentStatusRunState.Failed && (_actions & AgentStatusActions.Retry) != 0);
        if (anyFooter)
        {
            bodyHeight += AgentStatusTokens.BodyGap + AgentStatusTokens.PanelButtonHeight;
        }
        return 2f + AgentStatusTokens.RowHeight + bodyHeight;
    }

    private void UpdateSizesImperative(bool animate)
    {
        float natural = 2f + _face.NaturalWidth + ComputeInlineWidth();
        float target = float.IsFinite(_availableWidth) ? MathF.Min(natural, MathF.Max(80f, _availableWidth)) : natural;

        if (!_sized || !animate || EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _sized = true;
            _pillWidthValue.Jump(target);
        }
        else if (Math.Abs(_pillWidthValue.Target - target) > 0.25)
        {
            _pillWidthValue.Spring(target, _animNow, AgentStatusTokens.QuickSpring);
        }

        if (EffectiveExpanded)
        {
            _panelWidth = ComputePanelWidth();
        }
        RetargetPanelHeightImperative(animate);
        ApplyGeometryImperative();
    }

    private void RetargetPanelHeightImperative(bool animate)
    {
        if (!_bodyVisible) return;
        float h = ComputePanelHeight();
        if (Math.Abs(_panelHeightValue.Target - h) <= 0.25) return;
        if (animate && EffectiveExpanded && _openValue.Value(_animNow) > 0.98 && EffectiveMotionLevel != ArcMotionLevel.Off)
        {
            _panelHeightValue.Spring(h, _animNow, AgentStatusTokens.SmoothSpring);
        }
        else
        {
            _panelHeightValue.Jump(h);
        }
    }

    private void SetExpandedInternal(bool expanded, bool animate, bool notify)
    {
        if (EffectiveExpanded == expanded && _expandedInitialized)
        {
            return;
        }
        _expandedInitialized = true;
        _expanded = expanded;
        if (_isExpandedProp.HasValue)
        {
            _isExpandedProp = expanded;
        }
        if (notify)
        {
            OnExpandedChanged?.Invoke(expanded);
        }
        if (!IsMounted) return;

        bool doAnim = animate && EffectiveMotionLevel != ArcMotionLevel.Off;
        if (expanded)
        {
            _panelWidth = ComputePanelWidth();
            _bodyVisible = true;
            if (_bodyRef.Current is { } bodyEl)
            {
                bodyEl.SetStyleOverride("display", "flex");
            }
            UpdateBodyData(animate: false);
            _panelHeightValue.Jump(ComputePanelHeight());
            if (doAnim)
            {
                _bodyOpacityValue.Jump(0.0);
                _openValue.Spring(1.0, _animNow, AgentStatusTokens.SmoothSpring);
                _bodyOpacityValue.Tween(1.0, _animNow, 0.20, AgentStatusEase.Standard, delay: 0.08);
            }
            else
            {
                _openValue.Jump(1.0);
                _bodyOpacityValue.Jump(1.0);
            }
        }
        else
        {
            if (doAnim)
            {
                _bodyOpacityValue.Tween(0.0, _animNow, 0.075, AgentStatusEase.Standard);
                _openValue.Spring(0.0, _animNow, AgentStatusTokens.SmoothSpring);
            }
            else
            {
                _openValue.Jump(0.0);
                _bodyOpacityValue.Jump(0.0);
                _bodyVisible = false;
                if (_bodyRef.Current is { } bodyEl)
                {
                    bodyEl.SetStyleOverride("display", "none");
                }
            }
        }

        RefreshCore(animate: doAnim);
    }

    private void SnapPanelOpen()
    {
        _panelWidth = ComputePanelWidth();
        _bodyVisible = true;
        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetStyleOverride("display", "flex");
            bodyEl.SetStyleOverride("opacity", "1");
        }
        UpdateBodyData(animate: false);
        _panelHeightValue.Jump(ComputePanelHeight());
        _openValue.Jump(1.0);
        _bodyOpacityValue.Jump(1.0);
        ApplyGeometryImperative();
    }

    private void SnapPanelClosed()
    {
        _bodyVisible = false;
        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetStyleOverride("display", "none");
            bodyEl.SetStyleOverride("opacity", "0");
        }
        _openValue.Jump(0.0);
        _bodyOpacityValue.Jump(0.0);
        ApplyGeometryImperative();
    }

    private void ApplyGeometryImperative()
    {
        double p = Math.Clamp(_openValue.Value(_animNow), 0.0, 1.0);
        double pill = Math.Max(80.0, _pillWidthValue.Value(_animNow));
        double w = pill + (_panelWidth - pill) * p;
        double targetH = Math.Max(AgentStatusTokens.PillHeight, _panelHeightValue.Value(_animNow));
        double h = AgentStatusTokens.PillHeight + (targetH - AgentStatusTokens.PillHeight) * p;
        double surfRadius = AgentStatusTokens.PillCornerRadius + (AgentStatusTokens.PanelCornerRadius - AgentStatusTokens.PillCornerRadius) * p;
        double clipRadius = AgentStatusTokens.HeadCornerRadius + (AgentStatusTokens.ClipOpenCornerRadius - AgentStatusTokens.HeadCornerRadius) * p;

        if (_surfaceRef.Current is { } surf)
        {
            string wStr = FormattableString.Invariant($"{w:0.##}px");
            if (!string.Equals(wStr, _lastAppliedPillW, StringComparison.Ordinal))
            {
                _lastAppliedPillW = wStr;
                surf.SetStyleOverride("width", wStr);
            }
            string hStr = FormattableString.Invariant($"{h:0.##}px");
            if (!string.Equals(hStr, _lastAppliedPillH, StringComparison.Ordinal))
            {
                _lastAppliedPillH = hStr;
                surf.SetStyleOverride("height", hStr);
            }
            string srStr = FormattableString.Invariant($"{surfRadius:0.##}px");
            if (!string.Equals(srStr, _lastAppliedSurfR, StringComparison.Ordinal))
            {
                _lastAppliedSurfR = srStr;
                surf.SetStyleOverride("border-radius", srStr);
            }
            bool floating = p > 0.01;
            if (!_hasAppliedFloating || floating != _lastAppliedFloating)
            {
                _hasAppliedFloating = true;
                _lastAppliedFloating = floating;
                surf.SetAttributeOverride("data-floating", floating ? "true" : "false");
                var tokens = StatusTokens;
                surf.SetStyleOverride("box-shadow", floating
                    ? tokens.ShadowFloating
                    : tokens.ShadowResting);
            }
        }
        if (_clipRef.Current is { } clip)
        {
            string crStr = FormattableString.Invariant($"{clipRadius:0.##}px");
            if (!string.Equals(crStr, _lastAppliedClipR, StringComparison.Ordinal))
            {
                _lastAppliedClipR = crStr;
                clip.SetStyleOverride("border-radius", crStr);
            }
        }
        if (_bodyRef.Current is { } body)
        {
            double bo = Math.Clamp(_bodyOpacityValue.Value(_animNow), 0.0, 1.0);
            string boStr = FormattableString.Invariant($"{bo:0.###}");
            if (!string.Equals(boStr, _lastAppliedBodyOp, StringComparison.Ordinal))
            {
                _lastAppliedBodyOp = boStr;
                body.SetStyleOverride("opacity", boStr);
            }
            if (!EffectiveExpanded && bo <= 0.002 && p <= 0.01 && _bodyVisible)
            {
                _bodyVisible = false;
                body.SetStyleOverride("display", "none");
            }
        }
        if (_inlineActionsRef.Current is { } actionsEl && _actionsShown)
        {
            double ao = Math.Clamp(_actionsOpacityValue.Value(_animNow), 0.0, 1.0);
            string aoStr = FormattableString.Invariant($"{ao:0.###}");
            if (!string.Equals(aoStr, _lastAppliedActOp, StringComparison.Ordinal))
            {
                _lastAppliedActOp = aoStr;
                actionsEl.SetStyleOverride("opacity", aoStr);
            }
        }
        ApplyAlignmentImperative();
    }

    private void ApplyAlignmentImperative()
    {
        if (_rootRef.Current is not { } root) return;
        string align = _panelAlignment switch
        {
            AgentStatusPanelAlignment.Start => "flex-start",
            AgentStatusPanelAlignment.End => "flex-end",
            _ => "center",
        };
        if (!string.Equals(align, _lastAppliedAlign, StringComparison.Ordinal))
        {
            _lastAppliedAlign = align;
            root.SetStyleOverride("align-items", align);
        }
    }

    private void SyncRootAttributesImperative()
    {
        if (_rootRef.Current is not { } root) return;
        root.SetAttributeOverride("data-status", StatusAttribute(_display));
        root.SetAttributeOverride("data-expanded", EffectiveExpanded ? "true" : "false");
        root.SetAttributeOverride("data-compact", _compact ? "true" : "false");
        root.SetAttributeOverride("data-simulated", ActiveSim is not null ? "true" : "false");
    }

    // ------------------------------------------------------------------ Actions & timers

    private void HandleAction(AgentStatusActions action)
    {
        if (action == AgentStatusActions.None) return;

        var state = _display;
        OnAction?.Invoke(new AgentStatusActionEvent(action, state));

        switch (action)
        {
            case AgentStatusActions.Pause:
                OnPause?.Invoke();
                ActiveSim?.Pause();
                break;
            case AgentStatusActions.Resume:
                OnResume?.Invoke();
                ActiveSim?.Resume();
                break;
            case AgentStatusActions.Stop:
                OnStop?.Invoke();
                ActiveSim?.Stop();
                break;
            case AgentStatusActions.Approve:
                OnApprove?.Invoke();
                ActiveSim?.Approve();
                break;
            case AgentStatusActions.Deny:
                OnDeny?.Invoke();
                ActiveSim?.Deny();
                break;
            case AgentStatusActions.Retry:
                OnRetry?.Invoke();
                ActiveSim?.Retry();
                break;
            case AgentStatusActions.OpenRun:
                OnOpenRun?.Invoke();
                ActiveSim?.OpenRun();
                ConfirmOpened();
                break;
        }
    }

    private void ConfirmOpened()
    {
        _opened = true;
        StopOpened();
        _openedTimer = ActiveScheduler.Schedule(s_openedConfirmDuration, EndOpened);
        UpdateButtonsImperative(animate: false);
        UpdateSizesImperative(animate: true);
    }

    private void EndOpened()
    {
        StopOpened();
        _opened = false;
        if (!IsMounted) return;
        UpdateButtonsImperative(animate: false);
        UpdateSizesImperative(animate: true);
    }

    private void StopOpened()
    {
        _openedTimer?.Dispose();
        _openedTimer = null;
    }

    private void StartSettle(TimeSpan after)
    {
        StopSettle();
        _settleTimer = ActiveScheduler.Schedule(after, Settle);
    }

    private void StopSettle()
    {
        _settleTimer?.Dispose();
        _settleTimer = null;
    }

    private void Settle()
    {
        if (!IsMounted || _settled || EffectiveStatus is not (AgentStatusRunState.Completed or AgentStatusRunState.Stopped))
        {
            return;
        }
        _settled = true;
        StopSettle();
        Refresh(animate: true);
        OnSettled?.Invoke();
    }

    private void TickClock()
    {
        if (!IsMounted) return;
        var labels = EffectiveLabels;
        var now = ActiveScheduler.UtcNow;
        var elapsed = _clock.Elapsed(now);
        string timerText = labels.FormatTimer(elapsed);
        bool showsElapsed = IsLiveState(_display);

        bool timerChanged = !string.Equals(timerText, _lastTickTimerText, StringComparison.Ordinal) || showsElapsed != _lastTickShowsElapsed;
        _lastTickTimerText = timerText;
        _lastTickShowsElapsed = showsElapsed;

        if (_face.SetTimer(timerText, showsElapsed && !(_compact && InlineVisible()), canAnimate: true))
        {
            (_faceSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (timerChanged && _headRef.Current is { } headEl)
        {
            var info = ComputeLabel(labels, elapsed);
            headEl.SetAttributeOverride("aria-label", labels.PillName(EffectiveAgentName, info.FullText, showsElapsed ? timerText : null));
        }
        if (EffectiveExpanded || _bodyVisible)
        {
            if (_stepList.RefreshTimes())
            {
                (_stepListSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
    }

    private string? FormatStepTime(AgentStatusStep step)
    {
        var labels = EffectiveLabels;
        switch (step.State)
        {
            case AgentStatusStepState.Done:
                if (step.Duration is { } duration) return labels.FormatStepDuration(duration);
                return step.Detail;
            case AgentStatusStepState.Active:
            case AgentStatusStepState.Waiting:
                if (step.StartedAt is { } started)
                {
                    var now = ActiveScheduler.UtcNow;
                    var end = _clock.End is { } e && e < now ? e : now;
                    return labels.FormatLiveStepDuration(_clock.ActiveBetween(started, end));
                }
                return step.Detail;
            default:
                return null;
        }
    }

    // ------------------------------------------------------------------ Single UIClock loop (0 idle timers!)

    private bool NeedsFastAnimationLoop()
    {
        if (EffectiveMotionLevel == ArcMotionLevel.Off) return false;
        return _face.NeedsLoop
            || _segments.NeedsLoop
            || _stepList.NeedsLoop
            || _pillWidthValue.IsMoving(_animNow, 0.25, 0.5)
            || _openValue.IsMoving(_animNow)
            || _panelHeightValue.IsMoving(_animNow, 0.25, 0.5)
            || _bodyOpacityValue.IsMoving(_animNow)
            || _actionsOpacityValue.IsMoving(_animNow);
    }

    private bool NeedsLiveClockTick()
        => _display is AgentStatusRunState.Running or AgentStatusRunState.WaitingApproval;

    private void UpdateClock()
    {
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            StopClock();
            return;
        }
        bool fast = NeedsFastAnimationLoop();
        bool liveTick = NeedsLiveClockTick();
        if (!fast && !liveTick)
        {
            StopClock();
            return;
        }
        if (_frameTimer is not null && _frameTimerIsFast == fast)
        {
            return;
        }
        _frameTimer?.Dispose();
        _frameTimerIsFast = fast;
        if (!_hasClock)
        {
            _lastClock = clock.Now;
            _hasClock = true;
        }
        _frameTimer = clock.Schedule(fast ? s_frameInterval : s_clockTickInterval, _stepFrameAction);
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
        _tickAccum = 0.0;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock) return;

        if (DemoViewport.Enabled &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
        {
            _hasClock = false;
            return;
        }

        var now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : 0.016;
        _lastClock = now;
        _hasClock = true;
        dt = Math.Clamp(dt, 0.0, 0.1);
        _animNow += dt;

        UpdateAvailableWidth();

        bool faceActive = _face.Step(dt);
        bool segActive = _segments.Step(dt);
        bool stepActive = _stepList.Step(dt);

        if (faceActive || _face.NeedsLoop)
        {
            (_faceSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (segActive || _segments.NeedsLoop)
        {
            (_segmentsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (stepActive || _stepList.NeedsLoop)
        {
            (_stepListSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_pillWidthValue.IsMoving(_animNow, 0.25, 0.5)
            || _openValue.IsMoving(_animNow)
            || _panelHeightValue.IsMoving(_animNow, 0.25, 0.5)
            || _bodyOpacityValue.IsMoving(_animNow)
            || _actionsOpacityValue.IsMoving(_animNow)
            || (_bodyVisible && !EffectiveExpanded))
        {
            ApplyGeometryImperative();
        }

        if (NeedsLiveClockTick())
        {
            _tickAccum += dt;
            if (_tickAccum >= 0.25)
            {
                _tickAccum = 0.0;
                TickClock();
            }
        }

        UpdateClock();
    }

    private void RepaintAllSurfaces()
    {
        (_faceSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_segmentsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_stepListSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_emptySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Surface Measure & Paint callbacks

    private Size MeasureFaceSurface(DrawingSurfaceMeasureContext ctx)
    {
        var size = _face.Measure(ctx.TextEngine, ctx.AvailableWidth);
        if (IsMounted && Math.Abs(_pillWidthValue.Target - (2f + _face.NaturalWidth + ComputeInlineWidth())) > 0.5)
        {
            UpdateSizesImperative(animate: _sized);
        }
        return size;
    }

    private void PaintFaceSurface(DrawingSurfacePaintContext ctx)
    {
        UpdateAvailableWidth();
        var tokens = StatusTokens;
        Color fadeBg = _headHovered && !EffectiveExpanded ? tokens.SurfaceMuted : tokens.Surface;
        _face.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), tokens, _icons, fadeBg);
    }

    private void PaintMetaSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = StatusTokens;
        float w = ctx.ContentBox.Width;
        if (w <= 1f) return;

        float counterW = 0f;
        TextLayout? counterLayout = null;
        if (!string.IsNullOrEmpty(_metaCounterText))
        {
            counterLayout = _metaCounterCache.Get(ctx.TextEngine, _metaCounterText, AgentStatusTokens.MetaFontSize, AgentStatusTokens.MetaLineHeight, float.PositiveInfinity, 0f, tabular: true, singleLine: true);
            counterW = counterLayout.Width;
        }

        float nameMaxW = MathF.Max(20f, w - 4f - (counterW > 0f ? counterW + 12f : 0f));
        var nameLayout = _metaAgentCache.Get(ctx.TextEngine, _metaAgentText, AgentStatusTokens.MetaFontSize, AgentStatusTokens.MetaLineHeight, nameMaxW, 0f, tabular: true, singleLine: true);
        nameLayout.Paint(ctx.DrawingContext, new Point(2f, 0f), new Paint(tokens.TextMuted));

        if (counterLayout is not null)
        {
            counterLayout.Paint(ctx.DrawingContext, new Point(w - 2f - counterW, 0f), new Paint(tokens.TextMuted));
        }
    }

    private void PaintSegmentsSurface(DrawingSurfacePaintContext ctx)
        => _segments.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), StatusTokens);

    private Size MeasureStepListSurface(DrawingSurfaceMeasureContext ctx)
    {
        float avail = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 20f ? ctx.AvailableWidth : MathF.Max(200f, _panelWidth - 26f);
        var sz = _stepList.Measure(ctx.TextEngine, avail);
        RetargetPanelHeightImperative(animate: false);
        return sz;
    }

    private void PaintStepListSurface(DrawingSurfacePaintContext ctx)
        => _stepList.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), StatusTokens, _icons);

    private Size MeasureEmptySurface(DrawingSurfaceMeasureContext ctx)
    {
        if (!_showEmpty) return new Size(0f, 0f);
        float avail = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 20f ? ctx.AvailableWidth : MathF.Max(200f, _panelWidth - 26f);
        var layout = _emptyTextCache.Get(ctx.TextEngine, _emptyText, AgentStatusTokens.LabelFontSize, AgentStatusTokens.LabelLineHeight, avail, 0f, tabular: false, singleLine: false);
        return new Size(avail, MathF.Max(20f, layout.Height));
    }

    private void PaintEmptySurface(DrawingSurfacePaintContext ctx)
    {
        if (!_showEmpty || string.IsNullOrEmpty(_emptyText)) return;
        var tokens = StatusTokens;
        var layout = _emptyTextCache.Get(ctx.TextEngine, _emptyText, AgentStatusTokens.LabelFontSize, AgentStatusTokens.LabelLineHeight, ctx.ContentBox.Width, 0f, tabular: false, singleLine: false);
        layout.Paint(ctx.DrawingContext, default, new Paint(tokens.TextMuted));
    }

    // ------------------------------------------------------------------ Keyboard handling

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (!EffectiveExpanded) return;
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            Collapse();
            _headRef.Current?.Focus();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    // ------------------------------------------------------------------ Build (single-pass retained tree)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? AgentStatusLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;

        var faceSurface = new DrawingSurface(_paintFace)
        {
            Ref = _faceSurfaceRef,
            Measure = _measureFace,
            Role = Role.Image,
            ClipToBounds = false,
            Class = "block h-[38px] w-full select-none pointer-events-none",
        };
        faceSurface.Attributes["data-slot"] = "arc-agent-status-face";

        _onHeadClick ??= _ => Toggle();
        _onHeadEnter ??= _ =>
        {
            _headHovered = true;
            (_faceSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        };
        _onHeadLeave ??= _ =>
        {
            _headHovered = false;
            (_faceSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        };
        _onDenyClick ??= _ => HandleAction(AgentStatusActions.Deny);
        _onApproveClick ??= _ => HandleAction(AgentStatusActions.Approve);
        _onRetryClick ??= _ => HandleAction(AgentStatusActions.Retry);
        _onPauseClick ??= _ => HandleAction(AgentStatusActions.Pause);
        _onResumeClick ??= _ => HandleAction(AgentStatusActions.Resume);
        _onStopClick ??= _ => HandleAction(AgentStatusActions.Stop);
        _onOpenRunClick ??= _ => HandleAction(AgentStatusActions.OpenRun);

        var headBtn = new UIButton
        {
            Ref = _headRef,
            Class = "flex h-[38px] min-w-0 flex-1 cursor-pointer items-center border-0 bg-transparent p-0 text-left rounded-[19px] transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            OnClick = _onHeadClick,
            OnPointerEnter = _onHeadEnter,
            OnPointerLeave = _onHeadLeave,
            Children = [faceSurface],
        };
        headBtn.Attributes["type"] = "button";
        headBtn.Attributes["data-slot"] = "arc-agent-status-toggle";
        headBtn.Attributes["aria-expanded"] = EffectiveExpanded ? "true" : "false";

        var inlineDeny = BuildActionButton(_inlineDenyRef, _inlineDenyLabelRef, "arc-agent-status-inline-deny", labels.Deny, ArcIcons.X, primary: false, inline: true, _onDenyClick);
        var inlineApprove = BuildActionButton(_inlineApproveRef, _inlineApproveLabelRef, "arc-agent-status-inline-approve", labels.Approve, ArcIcons.Check, primary: true, inline: true, _onApproveClick);
        var inlineRetry = BuildActionButton(_inlineRetryRef, _inlineRetryLabelRef, "arc-agent-status-inline-retry", labels.Retry, ArcIcons.RotateCcw, primary: true, inline: true, _onRetryClick);

        var inlineActions = new Div
        {
            Ref = _inlineActionsRef,
            Style = "display:none;",
            Class = "mx-1 flex shrink-0 items-center gap-1",
            Children = [inlineDeny, inlineApprove, inlineRetry],
        };
        inlineActions.Attributes["data-slot"] = "arc-agent-status-inline-actions";

        var topRow = new Div
        {
            Ref = _rowRef,
            Class = "flex h-[38px] w-full items-center",
            Children = [headBtn, inlineActions],
        };

        var metaSurface = new DrawingSurface(_paintMeta)
        {
            Ref = _metaSurfaceRef,
            Measure = _measureMeta,
            ClipToBounds = false,
            Class = "block h-4 w-full select-none",
        };
        metaSurface.Attributes["data-slot"] = "arc-agent-status-meta";

        var segmentsSurface = new DrawingSurface(_paintSegments)
        {
            Ref = _segmentsSurfaceRef,
            Measure = _measureSegments,
            Role = Role.ProgressBar,
            AriaLabel = labels.RunProgress,
            ClipToBounds = false,
            Class = "block h-[3px] w-full select-none",
        };
        segmentsSurface.Attributes["data-slot"] = "arc-agent-status-segments";

        var progressBlock = new Div
        {
            Class = "flex w-full flex-col gap-2 pt-0.5",
            Children = [metaSurface, segmentsSurface],
        };

        var stepListSurface = new DrawingSurface(_paintStepList)
        {
            Ref = _stepListSurfaceRef,
            Measure = _measureStepList,
            Role = Role.List,
            ClipToBounds = true,
            Class = "block w-full select-none",
        };
        stepListSurface.Attributes["data-slot"] = "arc-agent-status-steps";

        var emptySurface = new DrawingSurface(_paintEmpty)
        {
            Ref = _emptySurfaceRef,
            Measure = _measureEmpty,
            ClipToBounds = false,
            Style = "display:none;",
            Class = "block w-full select-none",
        };
        emptySurface.Attributes["data-slot"] = "arc-agent-status-empty";

        var stepsWrap = new Div
        {
            Class = "flex w-full flex-col",
            Children = [stepListSurface, emptySurface],
        };

        // Footer buttons (mounted once, toggled imperatively with 0 DOM rebuilds)
        var pauseBtn = BuildActionButton(_pauseBtnRef, null, "arc-agent-status-pause", labels.Pause, ArcIcons.Pause, primary: false, inline: false, _onPauseClick);
        var resumeBtn = BuildActionButton(_resumeBtnRef, null, "arc-agent-status-resume", labels.Resume, ArcIcons.Play, primary: true, inline: false, _onResumeClick);
        var approveBtn = BuildActionButton(_approveBtnRef, null, "arc-agent-status-approve", labels.Approve, ArcIcons.Check, primary: true, inline: false, _onApproveClick);
        var retryBtn = BuildActionButton(_retryBtnRef, null, "arc-agent-status-retry", labels.Retry, ArcIcons.RotateCcw, primary: true, inline: false, _onRetryClick);
        var stopBtn = BuildActionButton(_stopBtnRef, null, "arc-agent-status-stop", labels.Stop, ArcIcons.Square, primary: false, inline: false, _onStopClick);
        var denyBtn = BuildActionButton(_denyBtnRef, null, "arc-agent-status-deny", labels.Deny, ArcIcons.X, primary: false, inline: false, _onDenyClick);

        var openNormalLabel = new Span(labels.OpenRun) { Ref = _openRunNormalLabelRef };
        var openNormal = new Span
        {
            Ref = _openRunNormalRef,
            Class = "inline-flex items-center gap-2",
            Children = [openNormalLabel, ArcSpecialAiParts.Glyph(ArcIcons.ArrowUpRight, "size-4 shrink-0 pointer-events-none")],
        };
        var openConfirmedLabel = new Span(labels.Opened) { Ref = _openRunOpenedLabelRef };
        var openConfirmed = new Span
        {
            Ref = _openRunOpenedRef,
            Style = "display:none;",
            Class = "inline-flex items-center gap-2",
            Children = [openConfirmedLabel, ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-4 shrink-0 pointer-events-none")],
        };

        var openRunBtn = new UIButton
        {
            Ref = _openRunBtnRef,
            Style = "display:none;",
            AriaLabel = labels.OpenRun,
            Class = "inline-flex h-8 cursor-pointer items-center justify-center rounded-[13px] border-0 bg-transparent px-3 text-[13px] font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _onOpenRunClick,
            Children = [openNormal, openConfirmed],
        };
        openRunBtn.Attributes["type"] = "button";
        openRunBtn.Attributes["data-slot"] = "arc-agent-status-open-run";

        var footerLeft = new Div
        {
            Class = "flex items-center gap-1.5",
            Children = [pauseBtn, resumeBtn, approveBtn, retryBtn, stopBtn, denyBtn],
        };
        var footer = new Div
        {
            Ref = _footerRef,
            Class = "flex h-8 w-full items-center justify-between gap-2",
            Children = [footerLeft, openRunBtn],
        };
        footer.Attributes["data-slot"] = "arc-agent-status-footer";

        bool initExpanded = _isExpandedProp ?? _defaultExpanded;
        var body = new Div
        {
            Ref = _bodyRef,
            Style = initExpanded ? "display:flex;opacity:1;" : "display:none;opacity:0;",
            Class = "w-full flex-col gap-3 px-3 pt-1.5 pb-3",
            Children = [progressBlock, stepsWrap, footer],
        };
        body.Attributes["data-slot"] = "arc-agent-status-body";

        var clip = new Div
        {
            Ref = _clipRef,
            Class = "flex w-full flex-col overflow-hidden rounded-[19px]",
            Children = [topRow, body],
        };

        var surface = new Div
        {
            Ref = _surfaceRef,
            Class = "flex min-w-0 max-w-full flex-col rounded-[20px] border border-border bg-surface text-foreground shadow-resting",
            OnKeyDown = OnSurfaceKeyDown,
            Children = [clip],
        };
        surface.Attributes["data-slot"] = "arc-agent-status-surface";

        var announcer = new Div
        {
            Ref = _announcerRef,
            Style = "position:absolute;width:1px;height:1px;overflow:hidden;opacity:0;pointer-events:none;",
        };
        announcer.Attributes["data-slot"] = "arc-agent-status-announcer";
        announcer.Attributes["aria-live"] = "polite";

        string alignClass = _panelAlignment switch
        {
            AgentStatusPanelAlignment.Start => "items-start",
            AgentStatusPanelAlignment.End => "items-end",
            _ => "items-center",
        };

        var root = new Div
        {
            Ref = _rootRef,
            Children = [surface, announcer],
        };
        root.Attributes["data-status"] = StatusAttribute(_display);
        root.Attributes["data-expanded"] = initExpanded ? "true" : "false";
        root.Attributes["data-compact"] = _compact ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-agent-status",
            "relative flex min-w-0 max-w-full flex-col " + alignClass,
            Class,
            Rest);
    }

    private const string InlinePrimaryBtnClass = "inline-flex h-[30px] rounded-[15px] px-3 shrink-0 cursor-pointer items-center justify-center gap-2 text-xs font-medium transition-colors border border-accent bg-accent text-accent-foreground hover:bg-accent-strong focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
    private const string InlineSecondaryBtnClass = "inline-flex h-[30px] rounded-[15px] px-3 shrink-0 cursor-pointer items-center justify-center gap-2 text-xs font-medium transition-colors border border-border bg-surface text-foreground hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
    private const string PanelPrimaryBtnClass = "inline-flex h-8 rounded-[13px] px-3 shrink-0 cursor-pointer items-center justify-center gap-2 text-[13px] font-medium transition-colors border border-accent bg-accent text-accent-foreground hover:bg-accent-strong focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";
    private const string PanelSecondaryBtnClass = "inline-flex h-8 rounded-[13px] px-3 shrink-0 cursor-pointer items-center justify-center gap-2 text-[13px] font-medium transition-colors border border-border bg-surface text-foreground hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring";

    private static UIButton BuildActionButton(
        Ref<Element> btnRef,
        Ref<Element>? labelRef,
        string slot,
        string label,
        SvgDocument icon,
        bool primary,
        bool inline,
        Action<PointerEvent> onClick)
    {
        var labelSpan = labelRef is not null ? new Span(label) { Ref = labelRef } : new Span(label);
        string btnClass = inline
            ? (primary ? InlinePrimaryBtnClass : InlineSecondaryBtnClass)
            : (primary ? PanelPrimaryBtnClass : PanelSecondaryBtnClass);

        var btn = new UIButton
        {
            Ref = btnRef,
            Style = "display:none;",
            AriaLabel = label,
            Class = btnClass,
            OnClick = onClick,
            Children =
            [
                ArcSpecialAiParts.Glyph(icon, "size-4 shrink-0 pointer-events-none"),
                labelSpan,
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static string StatusAttribute(AgentStatusRunState state) => state switch
    {
        AgentStatusRunState.Running => "working",
        AgentStatusRunState.WaitingApproval => "needs-input",
        AgentStatusRunState.Paused => "paused",
        AgentStatusRunState.Completed => "done",
        AgentStatusRunState.Failed => "failed",
        AgentStatusRunState.Stopped => "stopped",
        _ => "idle",
    };
}
