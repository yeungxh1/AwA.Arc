using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A live collaborative document where an AI agent edits like a teammate (1:1 fidelity rebuild of official
/// <c>TKCode.Arc.AgentCursor</c>) built on retained <see cref="DrawingSurface"/> layers driven by a single
/// <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Header with overlapping agent &amp; collaborator avatars, crossfading status icon + shimmering label,
///     and interactive Pause / Take over / Ask / Stop / Run again / Retry controls.</item>
///   <item>Retained document surface (<see cref="AgentCursorDocumentEngine"/>) with title, meta, headings and paragraphs,
///     bounce-free 0.24 s height springs, rounded per-line drag-selection sweep &amp; change tints, quadratic-bezier wavy
///     typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret,
///     and direct click-to-take-over live keyboard editing.</item>
///   <item>Card-spanning multiplayer cursor overlay (<see cref="AgentCursorOverlayEngine"/>) with quadratic Bezier arc
///     flights, velocity-preserving spring follow, teammate idle drift, presence scale/fade out of the header avatar,
///     luminance-adaptive pill tags, and automatic right-edge left-flip.</item>
///   <item>Floating bottom review bar rising 8 px over 200 ms with Undo &amp; Accept changes, compact &lt; 480 px mode,
///     Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class AgentCursor : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly AgentCursorAgent s_noAgent = new(string.Empty);
    private static readonly AgentCursorCollaborator s_noCollaborator = new(string.Empty);

    // Element refs (imperative updates -> 0 per-frame DOM rebuilds)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerSurfaceRef = new();
    private readonly Ref<Element> _pauseBtnRef = new();
    private readonly Ref<Element> _pauseLabelSurfaceRef = new();
    private readonly Ref<Element> _takeOverBtnRef = new();
    private readonly Ref<Element> _takeOverLabelSurfaceRef = new();
    private readonly Ref<Element> _actionBtnRef = new();
    private readonly Ref<Element> _actionLabelSurfaceRef = new();
    private readonly Ref<Element> _docSurfaceRef = new();
    private readonly Ref<Element> _overlaySurfaceRef = new();
    private readonly Ref<Element> _reviewBarRef = new();
    private readonly Ref<Element> _reviewTextSurfaceRef = new();
    private readonly Ref<Element> _undoBtnRef = new();
    private readonly Ref<Element> _undoLabelSurfaceRef = new();
    private readonly Ref<Element> _acceptBtnRef = new();
    private readonly Ref<Element> _acceptLabelSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained DrawingSurface engines
    private readonly AgentCursorHeaderEngine _header = new();
    private readonly AgentCursorDocumentEngine _doc = new();
    private readonly AgentCursorOverlayEngine _overlay = new();
    private readonly AgentCursorLabelEngine _pauseLabel = new(12f, FontWeight.Medium);
    private readonly AgentCursorLabelEngine _takeOverLabel = new(12f, FontWeight.Medium);
    private readonly AgentCursorLabelEngine _actionLabel = new(12f, FontWeight.Medium);
    private readonly AgentCursorLabelEngine _reviewLabel = new(13f, FontWeight.Medium);
    private readonly AgentCursorLabelEngine _undoLabel = new(12f, FontWeight.Medium);
    private readonly AgentCursorLabelEngine _acceptLabel = new(12f, FontWeight.Medium);

    // Cached delegates (zero per-build allocations)
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureHeader;
    private readonly Action<DrawingSurfacePaintContext> _paintHeader;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDoc;
    private readonly Action<DrawingSurfacePaintContext> _paintDoc;
    private readonly Action<DrawingSurfacePaintContext> _paintOverlay;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measurePauseLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintPauseLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureTakeOverLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintTakeOverLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureActionLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintActionLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureReviewLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintReviewLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureUndoLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintUndoLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureAcceptLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintAcceptLabel;

    // Public property backing fields
    private IReadOnlyList<AgentCursorBlock>? _blocksProp;
    private IReadOnlyList<AgentCursorEdit>? _editsProp;
    private Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>? _runProp;
    private AgentCursorSimulation? _simulation;
    private bool _simulationExplicit;
    private AgentCursorSimulation? _defaultSimulation;
    private string? _metaProp;
    private bool _metaExplicit;
    private AgentCursorAgent? _agentProp;
    private string? _agentNameProp;
    private bool _agentNameExplicit;
    private AgentCursorCollaborator? _collaboratorProp;
    private string? _collaboratorNameProp;
    private bool _collaboratorNameExplicit;
    private bool _isCollaboratorVisible = true;
    private bool _autoPlay = true;
    private bool? _loopProp;
    private double _speed = 1.0;
    private bool? _isSimulatedProp;
    private AgentCursorLabels? _labels;
    private bool _showPlaybackControls = true;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    private static readonly ArcDesignTokens s_defaultTokens = ArcDesignTokens.Compute(ArcThemeState.Default);
    private static readonly AgentCursorPalette s_defaultPalette = new(s_defaultTokens);

    // Runtime state
    private ArcDesignTokens _tokens = s_defaultTokens;
    private AgentCursorPalette _palette = s_defaultPalette;
    private AgentCursorPhase _phase = AgentCursorPhase.Idle;
    private int _pendingChanges;
    private int _shownChanges;
    private bool _isCompact;
    private float _stageWidth = AgentCursorTokens.CardMaxWidth;
    private bool _isPointerOver;
    private bool _isFocusWithin;
    private bool _isPaused;
    private bool _isTakenOver;
    private bool _actionIsPrimary;
    private bool _initialized;
    private bool _readyFired;
    private bool _themeSubscribed;
    private bool _unmounting;

    private string _statusText = string.Empty;
    private SvgDocument _statusGlyph = ArcIcons.Sparkles;
    private bool _statusShimmers;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = new(16);

    private int _buildCount;

    public AgentCursor()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;

        _measureHeader = ctx => _header.Measure(ctx.AvailableWidth);
        _paintHeader = ctx => _header.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _palette, EffectiveMotionLevel);

        _measureDoc = ctx => _doc.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintDoc = ctx => _doc.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, AgentColor, _palette, EffectiveMotionLevel);

        _paintOverlay = ctx => _overlay.Paint(ctx.DrawingContext, ctx.TextEngine, _palette);

        _measurePauseLabel = ctx => _pauseLabel.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintPauseLabel = ctx => _pauseLabel.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _palette.Foreground);

        _measureTakeOverLabel = ctx => _takeOverLabel.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintTakeOverLabel = ctx => _takeOverLabel.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _isTakenOver ? _tokens.AccentForeground : _palette.Foreground);

        _measureActionLabel = ctx => _actionLabel.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintActionLabel = ctx => _actionLabel.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _actionIsPrimary ? _tokens.AccentForeground : _palette.Foreground);

        _measureReviewLabel = ctx => _reviewLabel.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintReviewLabel = ctx => _reviewLabel.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, LaunchBrief ? _palette.TextSecondary : _palette.Foreground);

        _measureUndoLabel = ctx => _undoLabel.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintUndoLabel = ctx => _undoLabel.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _palette.TextSecondary);

        _measureAcceptLabel = ctx => _acceptLabel.Measure(ctx.TextEngine, ctx.AvailableWidth);
        _paintAcceptLabel = ctx => _acceptLabel.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, _tokens.AccentForeground);

        _overlay.AgentFlight.Moved += OnAgentMoved;
    }

    protected override bool PropsEqual(Component other) => other is AgentCursor o
        && ReferenceEquals(_blocksProp, o._blocksProp)
        && ReferenceEquals(_editsProp, o._editsProp)
        && _runProp == o._runProp
        && _simulationExplicit == o._simulationExplicit
        && ReferenceEquals(_simulation, o._simulation)
        && _metaExplicit == o._metaExplicit
        && string.Equals(_metaProp, o._metaProp, StringComparison.Ordinal)
        && Equals(_agentProp, o._agentProp)
        && _agentNameExplicit == o._agentNameExplicit
        && string.Equals(_agentNameProp, o._agentNameProp, StringComparison.Ordinal)
        && Equals(_collaboratorProp, o._collaboratorProp)
        && _collaboratorNameExplicit == o._collaboratorNameExplicit
        && string.Equals(_collaboratorNameProp, o._collaboratorNameProp, StringComparison.Ordinal)
        && _isCollaboratorVisible == o._isCollaboratorVisible
        && _autoPlay == o._autoPlay
        && _loopProp == o._loopProp
        && EqualityComparer<double>.Default.Equals(_speed, o._speed)
        && _isSimulatedProp == o._isSimulatedProp
        && ReferenceEquals(_labels, o._labels)
        && _showPlaybackControls == o._showPlaybackControls
        && _motionLevelOverride == o._motionLevelOverride
        && EqualityComparer<double?>.Default.Equals(_containerWidthOverride, o._containerWidthOverride)
        && OnPhaseChanged == o.OnPhaseChanged
        && OnPhaseTransition == o.OnPhaseTransition
        && OnAccepted == o.OnAccepted
        && OnUndone == o.OnUndone
        && OnUndoneDocument == o.OnUndoneDocument
        && OnDocumentEdited == o.OnDocumentEdited
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AgentCursor)other;
        if (!ReferenceEquals(_blocksProp, o._blocksProp)) Blocks = o._blocksProp;
        if (!ReferenceEquals(_editsProp, o._editsProp)) Edits = o._editsProp;
        Run = o._runProp;
        if (o._simulationExplicit)
        {
            Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
            if (IsMounted && _initialized) OnSimulationChanged();
        }
        if (o._metaExplicit) Meta = o._metaProp;
        else if (_metaExplicit)
        {
            _metaExplicit = false;
            _metaProp = null;
            if (IsMounted && _initialized) OnDocumentInputChanged();
        }
        Agent = o._agentProp;
        if (o._agentNameExplicit) AgentName = o._agentNameProp ?? string.Empty;
        else if (_agentNameExplicit)
        {
            _agentNameExplicit = false;
            _agentNameProp = null;
            if (IsMounted && _initialized) { ApplyIdentityAndColors(); RefreshStatus(); RefreshChrome(); }
        }
        Collaborator = o._collaboratorProp;
        if (o._collaboratorNameExplicit) CollaboratorName = o._collaboratorNameProp ?? string.Empty;
        else if (_collaboratorNameExplicit)
        {
            _collaboratorNameExplicit = false;
            _collaboratorNameProp = null;
            if (IsMounted && _initialized) { ApplyIdentityAndColors(); RefreshStatus(); RefreshChrome(); }
        }
        IsCollaboratorVisible = o._isCollaboratorVisible;
        AutoPlay = o._autoPlay;
        Loop = o._loopProp;
        Speed = o._speed;
        IsSimulated = o._isSimulatedProp;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        ShowPlaybackControls = o._showPlaybackControls;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        OnPhaseChanged = o.OnPhaseChanged;
        OnPhaseTransition = o.OnPhaseTransition;
        OnAccepted = o.OnAccepted;
        OnUndone = o.OnUndone;
        OnUndoneDocument = o.OnUndoneDocument;
        OnDocumentEdited = o.OnDocumentEdited;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Document blocks (Title, Heading, Paragraph with stable ids); null uses the active <see cref="Simulation"/> or shows empty.</summary>
    public IReadOnlyList<AgentCursorBlock>? Blocks
    {
        get => _blocksProp;
        set
        {
            _blocksProp = value;
            if (IsMounted && _initialized)
            {
                OnDocumentInputChanged();
                ApplyIdentityAndColors();
                RefreshChrome();
                RefreshStatus();
            }
        }
    }

    /// <summary>Edits to play in order (Rewrite, Insert, Fix); ignored when <see cref="Run"/> is set.</summary>
    public IReadOnlyList<AgentCursorEdit>? Edits
    {
        get => _editsProp;
        set
        {
            _editsProp = value;
            if (IsMounted && _initialized)
            {
                ApplyIdentityAndColors();
                RefreshChrome();
                RefreshStatus();
            }
        }
    }

    /// <summary>Async delegate fetching edits from a live agent; token cancels on Stop; failures show Retry.</summary>
    public Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>? Run
    {
        get => _runProp;
        set => _runProp = value;
    }

    /// <summary>
    /// Built-in simulation played when no <see cref="Blocks"/>, <see cref="Edits"/> or <see cref="Run"/> are supplied.
    /// Defaults to <see cref="AgentCursorSimulation.CreateDefault"/>; set explicitly to <c>null</c> for an empty document.
    /// </summary>
    public AgentCursorSimulation? Simulation
    {
        get => _simulationExplicit ? _simulation : (_defaultSimulation ??= AgentCursorSimulation.CreateDefault());
        set
        {
            bool changed = !_simulationExplicit || !ReferenceEquals(_simulation, value);
            _simulationExplicit = true;
            _simulation = value;
            if (changed && IsMounted && _initialized)
            {
                OnSimulationChanged();
            }
        }
    }

    /// <summary>Muted line under the title (owner / target date). Null uses the simulation's meta line.</summary>
    public string? Meta
    {
        get => _metaExplicit ? _metaProp : EffectiveMeta;
        set
        {
            _metaExplicit = true;
            if (string.Equals(_metaProp, value, StringComparison.Ordinal)) return;
            _metaProp = value;
            if (IsMounted && _initialized)
            {
                OnDocumentInputChanged();
            }
        }
    }

    /// <summary>Agent identity (name, 24×24 SVG mark, cursor/tint color). Null uses the simulation's agent.</summary>
    public AgentCursorAgent? Agent
    {
        get => _agentProp;
        set
        {
            if (Equals(_agentProp, value)) return;
            _agentProp = value;
            if (IsMounted && _initialized)
            {
                ApplyIdentityAndColors();
                RefreshStatus();
                RefreshChrome();
            }
        }
    }

    /// <summary>Display name of the agent (backward-compatible string property; overrides <see cref="Agent"/> name if explicitly set).</summary>
    public string AgentName
    {
        get => ResolveAgentName();
        set
        {
            _agentNameExplicit = true;
            if (string.Equals(_agentNameProp, value, StringComparison.Ordinal)) return;
            _agentNameProp = value;
            if (IsMounted && _initialized)
            {
                ApplyIdentityAndColors();
                RefreshStatus();
                RefreshChrome();
            }
        }
    }

    /// <summary>Human collaborator shown as a second cursor with initials and first name.</summary>
    public AgentCursorCollaborator? Collaborator
    {
        get => _collaboratorProp;
        set
        {
            if (Equals(_collaboratorProp, value)) return;
            _collaboratorProp = value;
            if (IsMounted && _initialized)
            {
                ApplyIdentityAndColors();
                RefreshStatus();
                RefreshChrome();
            }
        }
    }

    /// <summary>Display name of the collaborator (backward-compatible string property).</summary>
    public string CollaboratorName
    {
        get => _collaboratorNameExplicit ? (_collaboratorNameProp ?? string.Empty) : EffectiveCollaborator.Name;
        set
        {
            _collaboratorNameExplicit = true;
            if (string.Equals(_collaboratorNameProp, value, StringComparison.Ordinal)) return;
            _collaboratorNameProp = value;
            if (IsMounted && _initialized)
            {
                ApplyIdentityAndColors();
                RefreshStatus();
                RefreshChrome();
            }
        }
    }

    /// <summary>Whether the collaborator cursor and avatar are shown.</summary>
    public bool IsCollaboratorVisible
    {
        get => _isCollaboratorVisible;
        set
        {
            if (_isCollaboratorVisible == value) return;
            _isCollaboratorVisible = value;
            if (IsMounted && _initialized)
            {
                ApplyIdentityAndColors();
                RefreshStatus();
                RefreshChrome();
            }
        }
    }

    /// <summary>Starts the run automatically on mount; when false, the header offers an Ask button.</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted && _initialized)
            {
                RefreshChrome();
                StartAutoPlay();
            }
        }
    }

    /// <summary>Replays the run after the teammate accepts in Full motion. Null loops only while a Simulation plays.</summary>
    public bool? Loop
    {
        get => _loopProp;
        set => _loopProp = value;
    }

    /// <summary>Playback speed multiplier for cursor travel, streaming and pauses (must be &gt; 0).</summary>
    public double Speed
    {
        get => _speed;
        set => _speed = double.IsFinite(value) && value > 0.0 ? value : 1.0;
    }

    /// <summary>Appends "Simulated, nothing was saved" to announcements. Null follows PlayingSimulation.</summary>
    public bool? IsSimulated
    {
        get => _isSimulatedProp;
        set => _isSimulatedProp = value;
    }

    /// <summary>Localized labels and format functions for every visible string and announcement.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentCursorLabels Labels
    {
        get => _labels ?? AgentCursorLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted && _initialized)
            {
                RefreshStatus(animate: false);
                RefreshChrome();
            }
        }
    }

    /// <summary>Shows interactive Pause/Resume and Take over buttons in the header alongside Stop/Replay.</summary>
    public bool ShowPlaybackControls
    {
        get => _showPlaybackControls;
        set
        {
            if (_showPlaybackControls == value) return;
            _showPlaybackControls = value;
            if (IsMounted && _initialized)
            {
                RefreshChrome();
            }
        }
    }

    /// <summary>Per-instance motion level override (<see cref="ArcMotionLevel.Full"/>/<see cref="ArcMotionLevel.Reduced"/>/<see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted && _initialized)
            {
                SyncAllSurfaces();
                UpdateFrameClock();
            }
        }
    }

    /// <summary>Optional container width override for responsive testing.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (value.HasValue && value.Value > 0.0)
            {
                UpdateStageWidth((float)value.Value);
            }
        }
    }

    /// <summary>Raised when <see cref="Phase"/> changes (backward-compatible callback).</summary>
    public Action<AgentCursorPhase>? OnPhaseChanged { get; set; }

    /// <summary>Raised with both old and new phases when <see cref="Phase"/> changes (1:1 TKCode.Arc PhaseChanged).</summary>
    public Action<AgentCursorPhaseChange>? OnPhaseTransition { get; set; }

    /// <summary>Raised with the edited document blocks when changes are accepted.</summary>
    public Action<IReadOnlyList<AgentCursorBlock>>? OnAccepted { get; set; }

    /// <summary>Raised when changes are undone (backward-compatible callback).</summary>
    public Action? OnUndone { get; set; }

    /// <summary>Raised with the restored document blocks when changes are undone (1:1 TKCode.Arc Undone).</summary>
    public Action<IReadOnlyList<AgentCursorBlock>>? OnUndoneDocument { get; set; }

    /// <summary>Raised when the user edits document text directly in Take-over mode.</summary>
    public Action<IReadOnlyList<AgentCursorBlock>>? OnDocumentEdited { get; set; }

    /// <summary>Raised once after mount with the mounted component instance.</summary>
    public Action<AgentCursor>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Read-only state & diagnostics

    public AgentCursorPhase Phase => _phase;
    public int PendingChanges => _pendingChanges;
    public bool IsPaused => _isPaused;
    public bool IsTakenOver => _isTakenOver;
    public bool IsCompact => _isCompact;
    public bool IsPlaying => _script is not null;
    public bool IsReviewBarShown => _barShown;
    public string StatusText => _statusText;
    public bool StatusShimmers => _statusShimmers;

    /// <summary>Active simulation when no app-provided Blocks, Edits or Run exist.</summary>
    public AgentCursorSimulation? PlayingSimulation =>
        _blocksProp is null && _editsProp is null && _runProp is null ? Simulation : null;

    private bool LaunchBrief => PlayingSimulation is { LaunchBrief: true };

    public bool EffectiveSimulated => _isSimulatedProp ?? PlayingSimulation is not null;

    public bool EffectiveLoop => (_loopProp ?? PlayingSimulation is not null) && EffectiveMotionLevel == ArcMotionLevel.Full;

    public bool TeammateShown => _isCollaboratorVisible && !string.IsNullOrWhiteSpace(EffectiveCollaborator.Name);

    public ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Current document snapshot on screen.</summary>
    public IReadOnlyList<AgentCursorBlock> CurrentDocument() => _doc.CurrentDocument();

    // Internal test/inspection properties
    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _frameTimer is not null;
    internal IReadOnlyList<AgentCursorLiveBlock> LiveBlocks => _doc.Blocks;
    internal AgentCursorFlight AgentFlight => _overlay.AgentFlight;
    internal AgentCursorFlight TeammateFlight => _overlay.TeammateFlight;
    internal AgentCursorDocumentEngine DocumentEngine => _doc;
    internal AgentCursorOverlayEngine OverlayEngine => _overlay;
    internal AgentCursorHeaderEngine HeaderEngine => _header;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal string ReviewText => _reviewLabel.Text;
    internal string ActionText => _actionLabel.Text;
    internal bool IsActionVisible => ComputeActionLabel() is not null;

    internal AgentCursorAgent EffectiveAgent
    {
        get
        {
            var baseAgent = _agentProp ?? PlayingSimulation?.Agent ?? s_noAgent;
            if (_agentNameExplicit)
            {
                return baseAgent with { Name = _agentNameProp ?? string.Empty };
            }
            return baseAgent;
        }
    }

    internal AgentCursorCollaborator EffectiveCollaborator
    {
        get
        {
            if (_collaboratorProp is not null) return _collaboratorProp;
            if (_collaboratorNameExplicit) return new AgentCursorCollaborator(_collaboratorNameProp ?? string.Empty);
            return PlayingSimulation?.Collaborator ?? s_noCollaborator;
        }
    }

    internal IReadOnlyList<AgentCursorBlock> EffectiveBlocks =>
        _blocksProp is not null ? _blocksProp : PlayingSimulation?.Blocks ?? [];

    internal IReadOnlyList<AgentCursorEdit> EffectiveEdits =>
        _editsProp is not null ? _editsProp : _blocksProp is null ? PlayingSimulation?.Edits ?? [] : [];

    internal string? EffectiveMeta =>
        _metaExplicit ? _metaProp : PlayingSimulation?.Meta;

    internal Color AgentColor => EffectiveAgent.MarkColor ?? _palette.Accent;
    internal Color TeammateColor => EffectiveCollaborator.Color ?? _palette.Series2;

    private AgentCursorLabels EffectiveLabels =>
        _labels ?? AgentCursorLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private string ResolveAgentName()
    {
        string name = EffectiveAgent.Name;
        return string.IsNullOrWhiteSpace(name) ? EffectiveLabels.Agent : name;
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        _unmounting = false;
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _onThemeChanged;
        }
        RefreshThemeTokens();
        EnsureInitialized();
        if (_containerWidthOverride.HasValue && _containerWidthOverride.Value > 0.0)
        {
            UpdateStageWidth((float)_containerWidthOverride.Value);
        }
        ApplyIdentityAndColors();
        RefreshChrome();
        RefreshStatus(animate: false);
        SyncRootAttributes();
        SyncReviewBarStyles();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }

        StartAutoPlay();
        UpdateFrameClock();
    }

    protected override void OnUnmount()
    {
        _unmounting = true;
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _onThemeChanged;
        }
        EndScript();
        StopFrameClock();
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        RefreshThemeTokens();
        LoadDocument(EffectiveBlocks);
        ApplyIdentityAndColors();
        RefreshStatus(animate: false);
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (_unmounting) return;
        RefreshThemeTokens();
        ApplyIdentityAndColors();
        RefreshChrome();
        RefreshStatus(animate: false);
        SyncAllSurfaces();
        UpdateFrameClock();
    }

    private void RefreshThemeTokens()
    {
        _tokens = ArcThemeManager.PeekTokens();
        _palette = new AgentCursorPalette(_tokens);
    }

    // ------------------------------------------------------------------ Build (single structural pass -> 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? AgentCursorLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        EnsureInitialized();
        RefreshThemeTokens();
        ApplyIdentityAndColors();
        RefreshStatus(animate: false);

        // 1. Header DrawingSurface (avatars + crossfading shimmering status line)
        var headerSurface = new DrawingSurface(_paintHeader)
        {
            Ref = _headerSurfaceRef,
            Measure = _measureHeader,
            ClipToBounds = false,
            Class = "block flex-1 min-w-0 h-[28px] select-none",
        };
        headerSurface.Attributes["data-slot"] = "arc-agent-cursor-header";

        // Header interactive controls (pre-mounted once, toggled imperatively)
        var pauseBtn = CreatePillButton(
            _pauseBtnRef,
            _pauseLabelSurfaceRef,
            _measurePauseLabel,
            _paintPauseLabel,
            "arc-agent-cursor-pause",
            _ => TogglePause(),
            "border border-border bg-surface text-foreground hover:bg-surface-muted");

        var takeOverBtn = CreatePillButton(
            _takeOverBtnRef,
            _takeOverLabelSurfaceRef,
            _measureTakeOverLabel,
            _paintTakeOverLabel,
            "arc-agent-cursor-takeover",
            _ =>
            {
                if (_isTakenOver) HandBack();
                else TakeOver();
            },
            "border border-border bg-surface text-foreground hover:bg-surface-muted");

        var actionBtn = CreatePillButton(
            _actionBtnRef,
            _actionLabelSurfaceRef,
            _measureActionLabel,
            _paintActionLabel,
            "arc-agent-cursor-action",
            _ => OnActionClick(),
            "border border-border bg-surface text-foreground hover:bg-surface-muted");

        var headerControls = new Div
        {
            Class = "flex items-center gap-1.5 shrink-0",
            Children = [pauseBtn, takeOverBtn, actionBtn],
        };

        var headerBar = new Div
        {
            Class = LaunchBrief ? "flex h-14 items-center gap-2 border-b border-border-subtle pl-4 pr-3" : "flex items-center gap-2.5 border-b border-border-subtle pl-4 pr-3 py-3",
            Children = [headerSurface, headerControls],
        };

        // 2. Document DrawingSurface (all blocks, selection sweep, change tints, wavy flag, chunk fades, live caret)
        var docSurface = new DrawingSurface(_paintDoc)
        {
            Ref = _docSurfaceRef,
            Measure = _measureDoc,
            ClipToBounds = false,
            Role = Role.Group,
            AriaLabel = labels.Document,
            TabIndex = LaunchBrief ? -1 : 0,
            Class = "block w-full select-none outline-none cursor-text",
            OnPointerDown = OnDocumentPointerDown,
            OnKeyDown = OnDocumentKeyDown,
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0f && !_containerWidthOverride.HasValue)
                {
                    UpdateStageWidth(box.Width);
                }
            },
        };
        docSurface.Attributes["data-slot"] = "arc-agent-cursor-document";

        // 3. Floating bottom review bar (rises 8px + fades over 200ms imperatively)
        var reviewLabelSurface = new DrawingSurface(_paintReviewLabel)
        {
            Ref = _reviewTextSurfaceRef,
            Measure = _measureReviewLabel,
            ClipToBounds = false,
            Class = "block shrink min-w-0 mr-1.5 select-none",
        };
        reviewLabelSurface.Attributes["data-slot"] = "arc-agent-cursor-review-text";

        var undoBtn = CreatePillButton(
            _undoBtnRef,
            _undoLabelSurfaceRef,
            _measureUndoLabel,
            _paintUndoLabel,
            "arc-agent-cursor-undo",
            _ => Undo(),
            "border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground");

        var acceptBtn = CreatePillButton(
            _acceptBtnRef,
            _acceptLabelSurfaceRef,
            _measureAcceptLabel,
            _paintAcceptLabel,
            "arc-agent-cursor-accept",
            _ => Accept(),
            "border-0 bg-accent text-accent-foreground hover:bg-accent-strong");

        var reviewPill = new Div
        {
            Ref = _reviewBarRef,
            Role = Role.Toolbar,
            AriaLabel = labels.Review,
            Class = LaunchBrief ? "pointer-events-auto inline-flex h-[42px] max-w-full items-center gap-1.5 rounded-[17px] border border-border bg-surface pl-3 pr-1 shadow-resting" : "pointer-events-auto inline-flex h-[44px] max-w-full items-center gap-1.5 rounded-pill border border-border bg-surface-raised pl-3.5 pr-1.5 shadow-floating",
            Style = "opacity:0;transform:translateY(8px);pointer-events:none;display:none;",
            Children = [reviewLabelSurface, undoBtn, acceptBtn],
        };
        reviewPill.Attributes["data-slot"] = "arc-agent-cursor-review-bar";

        var reviewWrap = new Div
        {
            Class = "pointer-events-none absolute inset-x-4 bottom-4 z-10 flex justify-center",
            Children = [reviewPill],
        };

        // 4. Card-spanning multiplayer cursor overlay (agent + collaborator cursors)
        var overlaySurface = new DrawingSurface(_paintOverlay)
        {
            Ref = _overlaySurfaceRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 z-20 block",
        };
        overlaySurface.Attributes["aria-hidden"] = "true";
        overlaySurface.Attributes["data-slot"] = "arc-agent-cursor-overlay";

        // 5. Polite live region announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-agent-cursor-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Region,
            AriaLabel = labels.Document,
            OnPointerEnter = _ => _isPointerOver = true,
            OnPointerLeave = _ => _isPointerOver = false,
            OnFocusIn = _ => _isFocusWithin = true,
            OnFocusOut = _ => _isFocusWithin = false,
            Children = [headerBar, docSurface, reviewWrap, overlaySurface, announcer],
        };
        ApplyInitialRootAttributes(root);

        return ArcSpecialAiParts.Style(
            root,
            "arc-agent-cursor",
            LaunchBrief ? "relative flex w-full max-w-[680px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground"
                : "relative flex w-full max-w-[680px] flex-col overflow-hidden rounded-[26px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private UIButton CreatePillButton(
        Ref<Element> buttonRef,
        Ref<Element> labelRef,
        Func<DrawingSurfaceMeasureContext, Size> measure,
        Action<DrawingSurfacePaintContext> paint,
        string slot,
        Action<PointerEvent> onClick,
        string variantClasses)
    {
        var labelSurface = new DrawingSurface(paint)
        {
            Ref = labelRef,
            Measure = measure,
            ClipToBounds = false,
            Class = "pointer-events-none block select-none",
        };

        var btn = new UIButton
        {
            Ref = buttonRef,
            Class = ArcSpecialAiParts.Cn(
                LaunchBrief ? "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-[13px] px-3 text-[13px] font-medium transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring"
                    : "inline-flex h-[30px] shrink-0 cursor-pointer items-center justify-center rounded-pill px-3 text-xs font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                variantClasses),
            OnClick = onClick,
            Children = [labelSurface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    // ------------------------------------------------------------------ Chrome, status & imperative sync

    private void ApplyIdentityAndColors()
    {
        var agent = EffectiveAgent;
        var teammate = EffectiveCollaborator;
        Color agentColor = AgentColor;
        Color teammateColor = TeammateColor;

        _header.LaunchBrief = LaunchBrief;
        _overlay.AgentFlight.Pointer.LaunchBrief = _overlay.TeammateFlight.Pointer.LaunchBrief = LaunchBrief;
        _acceptLabel.Mark = LaunchBrief ? ArcIcons.Check : null;
        _undoLabel.Mark = LaunchBrief ? ArcIcons.Undo2 : null;
        _reviewLabel.Mark = LaunchBrief ? AiMarks.Claude : null;
        _reviewLabel.MarkColor = LaunchBrief ? agentColor : null;
        _reviewLabel.SetTypography(LaunchBrief ? 12f : 13f, LaunchBrief ? FontWeight.Normal : FontWeight.Medium);
        _actionLabel.SetTypography(LaunchBrief ? 13f : 12f, FontWeight.Medium);
        _undoLabel.SetTypography(LaunchBrief ? 13f : 12f, FontWeight.Medium);
        _acceptLabel.SetTypography(LaunchBrief ? 13f : 12f, FontWeight.Medium);
        _header.SetIdentity(
            agent.Mark ?? ArcIcons.Sparkles,
            agentColor,
            teammateColor,
            AgentCursorText.Initials(teammate.Name),
            TeammateShown);

        _overlay.AgentFlight.Pointer.Color = agentColor;
        _overlay.AgentFlight.Pointer.Label = ResolveAgentName();

        _overlay.TeammateFlight.Pointer.Color = teammateColor;
        _overlay.TeammateFlight.Pointer.Label = AgentCursorText.FirstName(teammate.Name);
        _overlay.TeammateFlight.Pointer.Initials = AgentCursorText.Initials(teammate.Name);
        if (!TeammateShown)
        {
            _overlay.TeammateFlight.SetShown(false, EffectiveMotionLevel);
        }

        RefreshReviewText();
        InvalidateHeaderPaint();
        InvalidateDocPaint();
        InvalidateOverlayPaint();
    }

    private string? ComputeActionLabel() => _phase switch
    {
        AgentCursorPhase.Idle => _autoPlay ? null : EffectiveLabels.Ask(ResolveAgentName()),
        AgentCursorPhase.Thinking or AgentCursorPhase.Editing => EffectiveLabels.Stop,
        AgentCursorPhase.Review => null,
        AgentCursorPhase.Error => EffectiveLabels.Retry,
        _ => EffectiveLabels.RunAgain,
    };

    private void RefreshChrome()
    {
        bool busy = _phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing;
        string? actionText = ComputeActionLabel();
        _actionIsPrimary = _phase == AgentCursorPhase.Idle;

        if (_actionBtnRef.Current is { } actionEl)
        {
            if (actionText is null)
            {
                actionEl.SetStyleOverride("display", "none");
            }
            else
            {
                actionEl.SetStyleOverride("display", "inline-flex");
                actionEl.SetAttributeOverride("aria-label", actionText);
                if (_actionIsPrimary)
                {
                    actionEl.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(_tokens.Accent));
                    actionEl.SetStyleOverride("border-color", "transparent");
                }
                else
                {
                    actionEl.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(_tokens.Surface));
                    actionEl.SetStyleOverride("border-color", LaunchBrief ? "transparent" : ArcSpecialAiParts.CssColor(_tokens.Border));
                }
            }
        }
        _actionLabel.Mark = LaunchBrief ? busy ? ArcIcons.Square : ArcIcons.RotateCcw : null;
        _actionLabel.Text = actionText ?? string.Empty;
        InvalidateLabelSurface(_actionLabelSurfaceRef);

        // Pause / Resume button (visible while busy when ShowPlaybackControls is enabled and not compact)
        bool showPause = _showPlaybackControls && busy && !_isTakenOver && !_isCompact;
        string pauseText = _isPaused ? EffectiveLabels.Resume : EffectiveLabels.Pause;
        if (_pauseBtnRef.Current is { } pauseEl)
        {
            pauseEl.SetStyleOverride("display", showPause ? "inline-flex" : "none");
            pauseEl.SetAttributeOverride("aria-label", pauseText);
            pauseEl.SetAttributeOverride("aria-pressed", _isPaused ? "true" : "false");
        }
        _pauseLabel.Text = pauseText;
        InvalidateLabelSurface(_pauseLabelSurfaceRef);

        // Take over / Hand back button (visible when busy or in review or taken over, if ShowPlaybackControls & blocks exist)
        bool showTakeOver = _showPlaybackControls && _doc.Blocks.Count > 0 && !_isCompact
            && (busy || _phase == AgentCursorPhase.Review || _isTakenOver);
        string takeOverText = _isTakenOver ? EffectiveLabels.Resume : EffectiveLabels.TakeOver;
        if (_takeOverBtnRef.Current is { } toEl)
        {
            toEl.SetStyleOverride("display", showTakeOver ? "inline-flex" : "none");
            toEl.SetAttributeOverride("aria-label", takeOverText);
            toEl.SetAttributeOverride("aria-pressed", _isTakenOver ? "true" : "false");
            if (_isTakenOver)
            {
                toEl.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(_tokens.Accent));
                toEl.SetStyleOverride("border-color", "transparent");
            }
            else
            {
                toEl.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(_tokens.Surface));
                toEl.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(_tokens.Border));
            }
        }
        _takeOverLabel.Text = takeOverText;
        InvalidateLabelSurface(_takeOverLabelSurfaceRef);

        // Review bar buttons
        _undoLabel.Text = EffectiveLabels.Undo;
        _acceptLabel.Text = LaunchBrief ? EffectiveLabels.AcceptShort : EffectiveLabels.Accept;
        if (_undoBtnRef.Current is { } undoEl) undoEl.SetAttributeOverride("aria-label", EffectiveLabels.Undo);
        if (_acceptBtnRef.Current is { } acceptEl) acceptEl.SetAttributeOverride("aria-label", _acceptLabel.Text);
        InvalidateLabelSurface(_undoLabelSurfaceRef);
        InvalidateLabelSurface(_acceptLabelSurfaceRef);

        if (_docSurfaceRef.Current is { } docEl)
        {
            docEl.SetAttributeOverride("aria-label", EffectiveLabels.Document);
            docEl.SetAttributeOverride("aria-busy", busy && !_isPaused && !_isTakenOver ? "true" : "false");
        }
        if (_reviewBarRef.Current is { } rbEl)
        {
            rbEl.SetAttributeOverride("aria-label", EffectiveLabels.Review);
        }

        RefreshReviewText();
        SyncRootAttributes();
    }

    private void RefreshReviewText()
    {
        int count = Math.Max(_pendingChanges, _shownChanges);
        string text = LaunchBrief
            ? string.Format(CultureInfo.InvariantCulture, EffectiveLabels.Edits, count) + (_isCompact ? "" : " " + EffectiveLabels.By(ResolveAgentName()))
            : _isCompact ? EffectiveLabels.Changes(count)
            : EffectiveLabels.Changes(count) + " " + EffectiveLabels.By(ResolveAgentName());
        if (!string.Equals(_reviewLabel.Text, text, StringComparison.Ordinal))
        {
            _reviewLabel.Text = text;
            InvalidateLabelSurface(_reviewTextSurfaceRef);
        }
    }

    private void RefreshStatus(bool animate = true)
    {
        string text;
        SvgDocument glyph;
        Color? tone;
        bool working;

        if (_isTakenOver)
        {
            text = EffectiveLabels.TakenOver;
            glyph = ArcIcons.PenLine;
            tone = null;
            working = false;
        }
        else if (_isPaused && _phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing)
        {
            text = EffectiveLabels.Paused;
            glyph = ArcIcons.Pause;
            tone = _palette.TextMuted;
            working = false;
        }
        else
        {
            string agentName = ResolveAgentName();
            (text, glyph, tone, working) = _phase switch
            {
                AgentCursorPhase.Thinking when LaunchBrief => (EffectiveLabels.ReadDoc, ArcIcons.ScanText, (Color?)null, true),
                AgentCursorPhase.Accepted when LaunchBrief => (string.Format(CultureInfo.InvariantCulture, EffectiveLabels.AcceptedEdits, _finishedEdits), ArcIcons.Check, _palette.Success, false),
                AgentCursorPhase.Undone when LaunchBrief => (string.Format(CultureInfo.InvariantCulture, EffectiveLabels.UndidEdits, _finishedEdits), ArcIcons.Undo2, _palette.TextMuted, false),
                AgentCursorPhase.Stopped when LaunchBrief && _pendingChanges == 0 => (EffectiveLabels.BeforeEdits, ArcIcons.Square, _palette.TextMuted, false),
                AgentCursorPhase.Review when LaunchBrief => (string.Format(CultureInfo.InvariantCulture, EffectiveLabels.ReviewReady, _pendingChanges), ArcIcons.SquarePen, _palette.TextMuted, false),
                AgentCursorPhase.Error when LaunchBrief => (EffectiveLabels.Dropped, ArcIcons.CircleAlert, _palette.Danger, false),
                AgentCursorPhase.Idle => (EffectiveLabels.Idle(agentName), EffectiveAgent.Mark ?? ArcIcons.Sparkles, (Color?)null, false),
                AgentCursorPhase.Thinking => (EffectiveLabels.Reading(agentName), ArcIcons.ScanText, null, true),
                AgentCursorPhase.Editing => (_editStatus ?? EffectiveLabels.Rewriting, ArcIcons.PenLine, null, true),
                AgentCursorPhase.Review => (EffectiveLabels.Ready(_pendingChanges), ArcIcons.ListChecks, null, false),
                AgentCursorPhase.Accepted => (_acceptedBy is { } who ? EffectiveLabels.AcceptedBy(who) : EffectiveLabels.Accepted, ArcIcons.Check, _palette.Success, false),
                AgentCursorPhase.Undone => (EffectiveLabels.Reverted, ArcIcons.Undo2, _palette.TextMuted, false),
                AgentCursorPhase.Stopped => (EffectiveLabels.Stopped, ArcIcons.Square, _palette.TextMuted, false),
                AgentCursorPhase.Empty => (EffectiveLabels.Empty, ArcIcons.CircleCheck, _palette.TextMuted, false),
                _ => (EffectiveLabels.Error, ArcIcons.CircleAlert, _palette.Danger, false),
            };
        }

        _statusText = text;
        _statusGlyph = glyph;
        _statusShimmers = working;
        _header.SetStatus(text, glyph, tone, working, EffectiveMotionLevel, animate && _doc.TextEngine is not null);
        InvalidateHeaderPaint();
    }

    private void SetPhase(AgentCursorPhase next)
    {
        var old = _phase;
        if (old == next)
        {
            RefreshStatus();
            return;
        }
        _phase = next;
        RefreshChrome();
        RefreshStatus();
        if (!string.IsNullOrEmpty(_statusText))
        {
            Announce(_statusText);
        }
        OnPhaseChanged?.Invoke(next);
        OnPhaseTransition?.Invoke(new AgentCursorPhaseChange(old, next));
    }

    private void Announce(string text)
    {
        string msg = EffectiveSimulated ? text + ". " + EffectiveLabels.Simulated : text;
        _lastAnnouncement = msg;
        _announcements.Add(msg);
        if (_announcements.Count > 64)
        {
            _announcements.RemoveAt(0);
        }
        _announcerRef.Current?.SetAttributeOverride("aria-label", msg);
    }

    private void UpdateStageWidth(float width)
    {
        if (width <= 0f) return;
        _stageWidth = width;
        _overlay.SetStageWidth(width);

        bool compact = width < AgentCursorTokens.CompactWidth;
        if (compact != _isCompact)
        {
            _isCompact = compact;
            _doc.SetCompact(compact);
            RefreshChrome();
            InvalidateDocLayoutAndPaint();
        }

        _overlay.AgentFlight.Reanchor();
        if (_overlay.TeammateFlight.IsShown)
        {
            _overlay.TeammateFlight.Reanchor();
        }
        else if (_script is not null || _phase != AgentCursorPhase.Idle)
        {
            ShowTeammate();
        }
        InvalidateOverlayPaint();
    }

    private void ApplyInitialRootAttributes(Div root)
    {
        root.Attributes["data-phase"] = PhaseAttribute(_phase);
        root.Attributes["data-compact"] = _isCompact ? "true" : "false";
        root.Attributes["data-busy"] = _phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing ? "true" : "false";
        root.Attributes["data-review"] = _barShown ? "true" : "false";
        root.Attributes["data-paused"] = _isPaused ? "true" : "false";
        root.Attributes["data-taken-over"] = _isTakenOver ? "true" : "false";
        root.Attributes["data-simulated"] = EffectiveSimulated ? "true" : "false";
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is not { } root) return;
        root.SetAttributeOverride("data-phase", PhaseAttribute(_phase));
        root.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
        root.SetAttributeOverride("data-busy", _phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing ? "true" : "false");
        root.SetAttributeOverride("data-review", _barShown ? "true" : "false");
        root.SetAttributeOverride("data-paused", _isPaused ? "true" : "false");
        root.SetAttributeOverride("data-taken-over", _isTakenOver ? "true" : "false");
        root.SetAttributeOverride("data-simulated", EffectiveSimulated ? "true" : "false");
    }

    private static string PhaseAttribute(AgentCursorPhase phase) => phase switch
    {
        AgentCursorPhase.Idle => "idle",
        AgentCursorPhase.Thinking => "thinking",
        AgentCursorPhase.Editing => "editing",
        AgentCursorPhase.Review => "review",
        AgentCursorPhase.Accepted => "accepted",
        AgentCursorPhase.Undone => "reverted",
        AgentCursorPhase.Stopped => "stopped",
        AgentCursorPhase.Empty => "empty",
        AgentCursorPhase.Error => "error",
        _ => "idle",
    };

    private void InvalidateHeaderPaint()
        => (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateDocPaint()
        => (_docSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateDocLayoutAndPaint()
    {
        if (_docSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidateLayout();
            el.InvalidatePaint();
        }
    }

    private void InvalidateOverlayPaint()
        => (_overlaySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static void InvalidateLabelSurface(Ref<Element> surfaceRef)
    {
        if (surfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidateLayout();
            el.InvalidatePaint();
        }
    }

    private void SyncAllSurfaces()
    {
        InvalidateHeaderPaint();
        InvalidateDocLayoutAndPaint();
        InvalidateOverlayPaint();
        InvalidateLabelSurface(_pauseLabelSurfaceRef);
        InvalidateLabelSurface(_takeOverLabelSurfaceRef);
        InvalidateLabelSurface(_actionLabelSurfaceRef);
        InvalidateLabelSurface(_reviewTextSurfaceRef);
        InvalidateLabelSurface(_undoLabelSurfaceRef);
        InvalidateLabelSurface(_acceptLabelSurfaceRef);
        SyncReviewBarStyles();
    }
}
