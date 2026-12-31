using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Privacy-preserving AI guardrail &amp; PII redaction workbench (1:1 port of official <c>TKCode.Arc.PiiRedaction</c>)
/// rebuilt on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with
/// strictly zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Zero-reflection <c>[GeneratedRegex]</c> <see cref="PiiRedactor"/> detecting names (explicit + introductions),
///     emails, phone numbers, Luhn-valid payment cards, SSNs, API keys, and IPv4 addresses.</item>
///   <item>Interactive category filter cells (<c>Name</c>, <c>Email</c>, <c>Phone</c>, <c>Card</c>, plus <c>SSN</c>,
///     <c>API Key</c>, <c>IP</c>) that toggle detection per category in place with rolling redacted-count badge.</item>
///   <item>Staggered 120 ms scan mark tinting, colored <c>[TOKEN]</c> pills or animated black-bar / <c>[REDACTED]</c>
///     wipe-over, crossfading <c>Show original</c> switch, and click-to-temporarily-peek individual redacted spans.</item>
///   <item>3-node <c>You → PII guard → Model</c> flow strip with 460 ms ease-in-out travelling dots, 3–6 word chunked
///     streaming reply with 160 ms per-chunk fades, and local value restoration with colored mark highlights.</item>
///   <item>Copy redacted prompt → Check spring morph, <see cref="AutoPlay"/> loop, Light/Dark OKLCH palette,
///     and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class PiiRedaction : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly PiiRedactionSimulation s_defaultSimulation = PiiRedactionSimulation.CreateDefault();

    private static readonly PiiType[] s_allTypes =
    [
        PiiType.Name,
        PiiType.Email,
        PiiType.Phone,
        PiiType.Card,
        PiiType.Ssn,
        PiiType.ApiKey,
        PiiType.IpAddress,
    ];

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> CountBadgeSurfaceRef = new();
        public readonly Ref<Element> SimulatedTagRef = new();
        public readonly Ref<Element> MessageLabelSurfaceRef = new();
        public readonly AiTabStop ToggleBtnRef = new();
        public readonly Ref<Element> ToggleSurfaceRef = new();
        public readonly Ref<Element> MessageBoxRef = new();
        public readonly Ref<Element> EditorWrapRef = new();
        public readonly Ref<Element> EditorRef = new();
        public readonly Ref<Element> EditorMeasureRef = new();
        public readonly Ref<Element> MessageHeading = new();
        public readonly Ref<Element> ReplyHeading = new();
        public readonly Ref<Element> Footer = new();
        public readonly Ref<Element> ReplyState = new();
        public readonly Ref<Element> Returning = new();
        public readonly Ref<Element>[] ActionIcons = [new(), new(), new(), new()];
        public readonly Ref<Element> MessageSurfaceRef = new();
        public readonly Ref<Element> CellsWrapRef = new();
        public readonly Ref<Element>[] CellBtnRefs = [new(), new(), new(), new(), new(), new(), new()];
        public readonly Ref<Element>[] CellSurfaceRefs = [new(), new(), new(), new(), new(), new(), new()];
        public readonly Ref<Element> FlowSurfaceRef = new();
        public readonly Ref<Element> ReplyBoxRef = new();
        public readonly Ref<Element> ReplyModelTextRef = new();
        public readonly Ref<Element> ReplySurfaceRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly AiTabStop ResetBtnRef = new();
        public readonly Ref<Element> PrimaryBtnRef = new();
        public readonly Ref<Element> PrimarySurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly PiiRedactionCountBadgeEngine CountBadge = new();
        public readonly PiiRedactionLabelEngine MessageLabel = new();
        public readonly PiiRedactionSwitchEngine ShowOriginalSwitch = new();
        public readonly PiiRedactionMessageEngine MessageEngine = new();
        public readonly PiiRedactionCellEngine[] CellEngines =
        [
            new(), new(), new(), new(), new(), new(), new(),
        ];
        public readonly PiiRedactionFlowEngine FlowEngine = new();
        public readonly PiiRedactionReplyEngine ReplyEngine = new();
        public readonly PiiRedactionStatusEngine StatusEngine = new();
        public readonly PiiRedactionCopyEngine CopyEngine = new();
        public readonly PiiRedactionPrimaryButtonEngine PrimaryEngine = new();

        public readonly HashSet<PiiType> EnabledTypes =
        [
            PiiType.Name,
            PiiType.Email,
            PiiType.Phone,
            PiiType.Card,
            PiiType.Ssn,
            PiiType.ApiKey,
            PiiType.IpAddress,
        ];
        public readonly PiiRedactionCellState[] CellStates = new PiiRedactionCellState[PiiRedactor.TypeCount];

        // Cached delegates (zero repaint / zero per-frame closure allocations)
        public Action OnFrameTickAction = null!;
        public Action<DrawingSurfacePaintContext> PaintCountBadge = null!;
        public Action<DrawingSurfacePaintContext> PaintMessageLabel = null!;
        public Action<DrawingSurfacePaintContext> PaintToggle = null!;
        public Action<DrawingSurfacePaintContext> PaintMessage = null!;
        public Action<DrawingSurfacePaintContext>[] PaintCells = new Action<DrawingSurfacePaintContext>[PiiRedactor.TypeCount];
        public Action<DrawingSurfacePaintContext> PaintFlow = null!;
        public Action<DrawingSurfacePaintContext> PaintReply = null!;
        public Action<DrawingSurfacePaintContext> PaintStatus = null!;
        public Action<DrawingSurfacePaintContext> PaintCopy = null!;
        public Action<DrawingSurfacePaintContext> PaintPrimary = null!;
        public Func<PiiType, Color> ColorForCurrentTokens = null!;
        public ArcDesignTokens? CurrentPaintTokens;

        // Cached style/attribute values to avoid redundant CSS parse/restyle/layout
        public string? LastSimTagDisplay;
        public string? LastToggleChecked;
        public string? LastToggleDisabled;
        public string? LastEditorDisplay;
        public string? LastMessageDisplay;
        public int LastMessageMinHeight = -1;
        public int InlineLayout = -1;
        public string? LastCopyDisplay;
        public string? LastCopyOpacity;
        public string? LastCopyDisabled;
        public string? LastResetOpacity;
        public string? LastResetPointerEvents;
        public string? LastResetHidden;
        public string? LastPrimaryOpacity;
        public string? LastPrimaryDisabled;
        public string? LastRootPhase;
        public string? LastRootSimulated;
        public string? LastRootWorking;
        public readonly string?[] LastCellDisplay = new string?[PiiRedactor.TypeCount];
        public readonly string?[] LastCellPressed = new string?[PiiRedactor.TypeCount];
        public readonly string?[] LastCellAriaLabel = new string?[PiiRedactor.TypeCount];
        public bool? LastCompactStyle;
        public bool? LastNarrowStyle;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.OnFrameTickAction = OnFrameTick;
        rt.ColorForCurrentTokens = type => ColorFor(type, rt.CurrentPaintTokens!);
        rt.PaintCountBadge = ctx => rt.CountBadge.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        rt.PaintMessageLabel = ctx => rt.MessageLabel.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        rt.PaintToggle = ctx => rt.ShowOriginalSwitch.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        rt.PaintMessage = ctx =>
        {
            var tokens = PaintTokens;
            rt.CurrentPaintTokens = tokens;
            rt.MessageEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                tokens,
                Root?.TextEngine,
                rt.ColorForCurrentTokens);
        };
        for (int i = 0; i < s_allTypes.Length; i++)
        {
            int idx = i;
            var type = s_allTypes[i];
            rt.PaintCells[i] = ctx =>
            {
                var tokens = PaintTokens;
                rt.CellEngines[idx].Paint(
                    ctx.DrawingContext,
                    new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                    tokens,
                    Root?.TextEngine,
                    ColorFor(type, tokens));
            };
        }
        rt.PaintFlow = ctx => rt.FlowEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        rt.PaintReply = ctx =>
        {
            var tokens = PaintTokens;
            rt.CurrentPaintTokens = tokens;
            rt.ReplyEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                tokens,
                Root?.TextEngine,
                rt.ColorForCurrentTokens);
        };
        rt.PaintStatus = ctx => rt.StatusEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        rt.PaintCopy = ctx => rt.CopyEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        rt.PaintPrimary = ctx => rt.PrimaryEngine.Paint(
            ctx.DrawingContext,
            new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
            PaintTokens,
            Root?.TextEngine);
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _countBadgeSurfaceRef => Rt.CountBadgeSurfaceRef;
    private Ref<Element> _simulatedTagRef => Rt.SimulatedTagRef;
    private Ref<Element> _messageLabelSurfaceRef => Rt.MessageLabelSurfaceRef;
    private AiTabStop _toggleBtnRef => Rt.ToggleBtnRef;
    private Ref<Element> _toggleSurfaceRef => Rt.ToggleSurfaceRef;
    private Ref<Element> _messageBoxRef => Rt.MessageBoxRef;
    private Ref<Element> _editorWrapRef => Rt.EditorWrapRef;
    private Ref<Element> _editorRef => Rt.EditorRef;
    private Ref<Element> _messageSurfaceRef => Rt.MessageSurfaceRef;
    private Ref<Element> _cellsWrapRef => Rt.CellsWrapRef;
    private Ref<Element>[] _cellBtnRefs => Rt.CellBtnRefs;
    private Ref<Element>[] _cellSurfaceRefs => Rt.CellSurfaceRefs;
    private Ref<Element> _flowSurfaceRef => Rt.FlowSurfaceRef;
    private Ref<Element> _replyBoxRef => Rt.ReplyBoxRef;
    private Ref<Element> _replyModelTextRef => Rt.ReplyModelTextRef;
    private Ref<Element> _replySurfaceRef => Rt.ReplySurfaceRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private AiTabStop _resetBtnRef => Rt.ResetBtnRef;
    private Ref<Element> _primaryBtnRef => Rt.PrimaryBtnRef;
    private Ref<Element> _primarySurfaceRef => Rt.PrimarySurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private PiiRedactionCountBadgeEngine _countBadge => Rt.CountBadge;
    private PiiRedactionLabelEngine _messageLabel => Rt.MessageLabel;
    private PiiRedactionSwitchEngine _showOriginalSwitch => Rt.ShowOriginalSwitch;
    private PiiRedactionMessageEngine _messageEngine => Rt.MessageEngine;
    private PiiRedactionCellEngine[] _cellEngines => Rt.CellEngines;
    private PiiRedactionFlowEngine _flowEngine => Rt.FlowEngine;
    private PiiRedactionReplyEngine _replyEngine => Rt.ReplyEngine;
    private PiiRedactionStatusEngine _statusEngine => Rt.StatusEngine;
    private PiiRedactionCopyEngine _copyEngine => Rt.CopyEngine;
    private PiiRedactionPrimaryButtonEngine _primaryEngine => Rt.PrimaryEngine;

    private HashSet<PiiType> _enabledTypes => Rt.EnabledTypes;
    private PiiRedactionCellState[] _cellStates => Rt.CellStates;

    private string _message = string.Empty;
    private bool _showOriginal;
    private PiiMaskStyle _maskStyle = PiiMaskStyle.Token;
    private PiiRedactionPhase _phase = PiiRedactionPhase.Redacted;
    private PiiRedactionResult? _result;
    private string? _rawReply;
    private string? _restoredReply;
    private List<PiiRestoredRange>? _restoredRanges;
    private string? _error;
    private PiiRedactionStep _failedStep;
    private bool _stopped;
    private bool _tookOver;
    private bool _isNarrow;
    private bool _isCompact;
    private double? _containerWidthOverride;
    private bool _initialized;

    // Deterministic UIClock-driven sequence state
    private enum FlowStage
    {
        None = 0,
        ScanStagger = 1,
        ScanFinalWait = 2,
        SendHopOut = 3,
        SendGuardHold = 4,
        SendHopIn = 5,
        ThinkingWait = 6,
        StreamHopIn = 7,
        StreamChunks = 8,
        StreamFinalFade = 9,
        RestoreHold = 10,
        RestoreHopOut = 11,
        AutoPlayLead = 12,
        AutoPlayBeat = 13,
        AutoPlayRest = 14,
    }

    private FlowStage _stage = FlowStage.None;
    private double _stageElapsed;
    private int _scanEntityIndex;
    private int _streamChunkIndex;
    private int _runId;
    private CancellationTokenSource? _asyncCts;

    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private Action<ArcThemeState>? _onThemeChanged;
    private TimeSpan _lastTick;
    private bool _hasLastTick;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>Initial user message to scan and redact. Null uses <see cref="Simulation"/> or the default preset.</summary>
    public string? Message { get; set; }

    /// <summary>Known customer/user names to flag in addition to built-in detectors.</summary>
    public IReadOnlyList<string>? Names { get; set; }

    /// <summary>Custom async detector replacing the built-in <see cref="PiiRedactor"/>.</summary>
    public Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>? Detector { get; set; }

    /// <summary>Custom async model sender receiving the safe prompt and returning a raw reply with placeholders.</summary>
    public Func<string, CancellationToken, Task<string>>? Sender { get; set; }

    /// <summary>Model name shown on the flow strip and above the reply.</summary>
    public string ModelName
    {
        get => field ?? Simulation?.ModelName ?? "Claude Sonnet 4";
        set;
    }

    /// <summary>Allows editing the message inline before a scan.</summary>
    public bool IsEditable { get; set; } = true;

    /// <summary>Initial state of the Show original / Masked toggle.</summary>
    public bool ShowOriginal { get; set; }

    /// <summary>Pre-authored simulation played when <see cref="Message"/> / <see cref="Sender"/> are not supplied.</summary>
    public PiiRedactionSimulation? Simulation { get; set; }

    /// <summary>
    /// Automatically loops Scan → Send → Stream → Restore → Reset under <c>Full</c> motion until user interaction.
    /// Defaults to false unless explicitly enabled.
    /// </summary>
    public bool AutoPlay { get; set; }

    /// <summary>
    /// Optional initial workflow phase. Null defaults to <see cref="PiiRedactionPhase.Idle"/> when
    /// <see cref="AutoPlay"/> is true or the message is empty, and <see cref="PiiRedactionPhase.Redacted"/> otherwise.
    /// </summary>
    public PiiRedactionPhase? InitialPhase { get; set; }

    /// <summary>Visual mask style for redacted spans (<see cref="PiiMaskStyle.Token"/> or <see cref="PiiMaskStyle.BlackBar"/>).</summary>
    public PiiMaskStyle MaskStyle { get; set; } = PiiMaskStyle.Token;

    /// <summary>Whether to show the Copy → Check button in the footer.</summary>
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>Whether to show the extended category cells (SSN, API Key, IP) even when none are detected.</summary>
    public bool ShowExtendedCategories { get; set; }

    /// <summary>All strings and format functions shown or announced by the card.</summary>
    private PiiRedactionLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public PiiRedactionLabels Labels
    {
        get => _labelsOverride ?? PiiRedactionLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional custom category colors (default to Arc design series tokens).</summary>
    public Color? NameColor { get; set; }
    public Color? EmailColor { get; set; }
    public Color? PhoneColor { get; set; }
    public Color? CardColor { get; set; }
    public Color? SsnColor { get; set; }
    public Color? ApiKeyColor { get; set; }
    public Color? IpAddressColor { get; set; }

    /// <summary>Optional motion level override for isolated demos and tests.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when a prompt is redacted.</summary>
    public Action<PiiRedactionResult>? OnRedacted { get; set; }

    /// <summary>Invoked when a model reply has local entities restored.</summary>
    public Action<string>? OnReplyRestored { get; set; }

    /// <summary>Invoked with full raw + restored + simulated metadata when a reply is restored.</summary>
    public Action<PiiReplyRestoredInfo>? OnReplyRestoredDetail { get; set; }

    /// <summary>Invoked when the redaction phase changes.</summary>
    public Action<PiiRedactionPhase>? OnPhaseChanged { get; set; }

    /// <summary>Invoked with (oldPhase, newPhase) on every phase transition.</summary>
    public Action<PiiRedactionPhase, PiiRedactionPhase>? OnPhaseTransition { get; set; }

    /// <summary>Invoked when the Copy button is activated with the copied safe prompt.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked once when mounted, exposing the live component instance.</summary>
    public Action<PiiRedaction>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override bool PropsEqual(Component other)
    {
        if (other is not PiiRedaction o) return false;
        return string.Equals(Message, o.Message, StringComparison.Ordinal)
            && ReferenceEquals(Names, o.Names)
            && ReferenceEquals(Detector, o.Detector)
            && ReferenceEquals(Sender, o.Sender)
            && string.Equals(ModelName, o.ModelName, StringComparison.Ordinal)
            && IsEditable == o.IsEditable
            && ShowOriginal == o.ShowOriginal
            && PiiRedactionSimulation.ContentEquals(Simulation, o.Simulation)
            && AutoPlay == o.AutoPlay
            && InitialPhase == o.InitialPhase
            && MaskStyle == o.MaskStyle
            && ShowCopyButton == o.ShowCopyButton
            && ShowExtendedCategories == o.ShowExtendedCategories
            && ReferenceEquals(_labelsOverride, o._labelsOverride)
            && NameColor == o.NameColor
            && EmailColor == o.EmailColor
            && PhoneColor == o.PhoneColor
            && CardColor == o.CardColor
            && SsnColor == o.SsnColor
            && ApiKeyColor == o.ApiKeyColor
            && IpAddressColor == o.IpAddressColor
            && MotionLevelOverride == o.MotionLevelOverride
            && Equals(OnRedacted, o.OnRedacted)
            && Equals(OnReplyRestored, o.OnReplyRestored)
            && Equals(OnReplyRestoredDetail, o.OnReplyRestoredDetail)
            && Equals(OnPhaseChanged, o.OnPhaseChanged)
            && Equals(OnPhaseTransition, o.OnPhaseTransition)
            && Equals(OnCopy, o.OnCopy)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (PiiRedaction)other;
        Message = o.Message;
        Names = o.Names;
        Detector = o.Detector;
        Sender = o.Sender;
        ModelName = o.ModelName;
        IsEditable = o.IsEditable;
        ShowOriginal = o.ShowOriginal;
        Simulation = o.Simulation;
        AutoPlay = o.AutoPlay;
        InitialPhase = o.InitialPhase;
        MaskStyle = o.MaskStyle;
        ShowCopyButton = o.ShowCopyButton;
        ShowExtendedCategories = o.ShowExtendedCategories;
        _labelsOverride = o._labelsOverride;
        NameColor = o.NameColor;
        EmailColor = o.EmailColor;
        PhoneColor = o.PhoneColor;
        CardColor = o.CardColor;
        SsnColor = o.SsnColor;
        ApiKeyColor = o.ApiKeyColor;
        IpAddressColor = o.IpAddressColor;
        MotionLevelOverride = o.MotionLevelOverride;
        OnRedacted = o.OnRedacted;
        OnReplyRestored = o.OnReplyRestored;
        OnReplyRestoredDetail = o.OnReplyRestoredDetail;
        OnPhaseChanged = o.OnPhaseChanged;
        OnPhaseTransition = o.OnPhaseTransition;
        OnCopy = o.OnCopy;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Read-only state & internal test hooks ----

    /// <summary>Current workflow phase.</summary>
    public PiiRedactionPhase Phase => _phase;

    /// <summary>The safe prompt once redacted, or null before a scan.</summary>
    public string? SafePrompt => HasSafePrompt ? _result?.SafePrompt : null;

    /// <summary>The locally restored reply once complete, or null.</summary>
    public string? Reply => _phase == PiiRedactionPhase.Done ? _restoredReply : null;

    /// <summary>The entities of the last redaction, in source order.</summary>
    public IReadOnlyList<PiiEntity> Entities => _result?.Entities ?? [];

    /// <summary>Whether the reply is simulated (no <see cref="Sender"/> provided).</summary>
    public bool IsSimulated => Sender is null;

    /// <summary>Whether the original message is currently displayed instead of the safe prompt.</summary>
    public bool IsShowingOriginal => _showOriginal;

    /// <summary>Current mask style.</summary>
    public PiiMaskStyle CurrentMaskStyle => _maskStyle;

    internal int BuildCount { get; private set; }
    internal bool HasActiveLoop => _frameTimer is not null;
    internal bool HasTakenOver => _tookOver;
    internal bool IsAutoPlaying => _stage is FlowStage.AutoPlayLead or FlowStage.AutoPlayBeat or FlowStage.AutoPlayRest;
    internal bool IsNarrow => _isNarrow;
    internal bool IsCompact => _isCompact;
    internal string? LastAnnouncement { get; private set; }
    internal string StatusText => _statusEngine.Text;
    internal string PrimaryLabelText => _primaryEngine.Label;
    internal string MessageLabelText => _messageLabel.Text;
    internal int MaskedCount => _countBadge.Count;
    internal bool IsCopied => _copyEngine.IsCopied;
    internal double CopyMorphProgress => _copyEngine.MorphProgress;
    internal int PeekedEntityIndex => _messageEngine.PeekEntityIndex;
    internal PiiRedactionMessageEngine MessageEngine => _messageEngine;
    internal PiiRedactionFlowEngine FlowEngine => _flowEngine;
    internal PiiRedactionReplyEngine ReplyEngine => _replyEngine;
    internal PiiRedactionCountBadgeEngine CountBadgeEngine => _countBadge;
    internal PiiRedactionCopyEngine CopyEngine => _copyEngine;
    internal PiiRedactionCellEngine CellEngine(PiiType type) => _cellEngines[(int)type];
    internal bool IsCategoryEnabled(PiiType type) => _enabledTypes.Contains(type);
    internal bool ForceNextScanFail { get; set; }
    internal bool ForceNextSendFail { get; set; }

    internal double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (IsMounted)
            {
                UpdateResponsiveBreakpoints(value ?? MeasureRootWidth());
            }
        }
    }

    private PiiRedactionLabels EffectiveLabels =>
        _labelsOverride ?? PiiRedactionLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<string> EffectiveNames =>
        Names is { Count: > 0 } ? Names : (Simulation?.Names ?? s_defaultSimulation.Names ?? []);

    private ArcDesignTokens PaintTokens => InlinePreview ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    private bool InlinePreview => Simulation?.InlinePreview == true;
    private string EffectiveModelName =>
        !string.IsNullOrWhiteSpace(ModelName)
            ? ModelName
            : (Simulation?.ModelName ?? s_defaultSimulation.ModelName ?? EffectiveLabels.Model);

    private bool HasSafePrompt =>
        _result is not null
        && _phase is not (PiiRedactionPhase.Idle or PiiRedactionPhase.Scanning)
        && !(_phase == PiiRedactionPhase.Error && _failedStep == PiiRedactionStep.Scan);

    private bool ShowsEditor =>
        _phase == PiiRedactionPhase.Idle
        || (_phase == PiiRedactionPhase.Error && _failedStep == PiiRedactionStep.Scan);

    private static bool IsWorking(PiiRedactionPhase phase) => phase is PiiRedactionPhase.Scanning
        or PiiRedactionPhase.Sending
        or PiiRedactionPhase.Thinking
        or PiiRedactionPhase.Streaming
        or PiiRedactionPhase.Restoring;

    // ---- Public Imperative Actions ----

    /// <summary>Scans the current message and marks/redacts detected PII entities. Stops AutoPlay.</summary>
    public void Scan()
    {
        TakeOver();
        StartScanCore();
    }

    /// <summary>Sends the safe prompt along the guard flow and restores the reply. Stops AutoPlay.</summary>
    public void Send()
    {
        TakeOver();
        StartSendCore();
    }

    /// <summary>Stops an in-flight scan or send, returning to Idle or Redacted.</summary>
    public void Stop()
    {
        TakeOver();
        StopCore();
    }

    /// <summary>Resets back to the editable message field.</summary>
    public void Reset()
    {
        TakeOver();
        ResetCore();
        if (InlinePreview && IsEditable) Rt.EditorRef.Current?.Focus();
    }

    /// <summary>Toggles between the safe redacted prompt and the marked original message.</summary>
    public void ToggleShowOriginal()
    {
        if (!HasSafePrompt) return;
        TakeOver();
        _showOriginal = !_showOriginal;
        RefreshView(instant: false);
        EnsureLoop();
    }

    /// <summary>Switches between <see cref="PiiMaskStyle.Token"/> and <see cref="PiiMaskStyle.BlackBar"/>.</summary>
    public void SetMaskStyle(PiiMaskStyle style)
    {
        if (_maskStyle == style) return;
        TakeOver();
        _maskStyle = style;
        _messageEngine.SetMaskStyle(style, EffectiveMotionLevel);
        InvalidateSurface(_messageSurfaceRef);
        EnsureLoop();
    }

    /// <summary>Toggles a PII category filter on or off and immediately updates redaction if already scanned.</summary>
    public void ToggleCategory(PiiType type)
    {
        TakeOver();
        if (!_enabledTypes.Remove(type))
        {
            _enabledTypes.Add(type);
        }

        if (HasSafePrompt)
        {
            RecomputeRedactionInPlace();
        }
        else
        {
            RefreshCells(instant: false);
        }

        RefreshView(instant: false);
        EnsureLoop();
    }

    /// <summary>Temporarily peeks (or re-masks) a single redacted entity span by index.</summary>
    public bool PeekEntity(int index)
    {
        if (!HasSafePrompt || _showOriginal) return false;
        TakeOver();
        bool peeked = _messageEngine.TogglePeek(index);
        if (InlinePreview) (_messageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        InvalidateSurface(_messageSurfaceRef);
        EnsureLoop();
        return peeked;
    }

    /// <summary>Copies the safe redacted prompt and triggers the Copy → Check spring morph.</summary>
    public void CopySafePrompt()
    {
        string? safe = SafePrompt;
        if (string.IsNullOrEmpty(safe)) return;
        TakeOver();
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(safe);
        OnCopy?.Invoke(safe);
        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateSurface(_copySurfaceRef);
        Announce(EffectiveLabels.Copied);
        EnsureLoop();
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        EnsureInitialized();

        _onThemeChanged = _ =>
        {
            if (!IsMounted) return;
            InvalidateAllSurfaces();
        };
        ArcThemeManager.Changed += _onThemeChanged;

        UpdateResponsiveBreakpoints(_containerWidthOverride ?? MeasureRootWidth());
        RefreshView(instant: true);
        OnReady?.Invoke(this);

        if (AutoPlay && !_tookOver && EffectiveMotionLevel == ArcMotionLevel.Full && _message.Trim().Length > 0)
        {
            _stage = FlowStage.AutoPlayLead;
            _stageElapsed = 0.0;
            EnsureLoop();
        }
        else if (NeedsAnimationLoop())
        {
            EnsureLoop();
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        CancelAsync();
        if (_onThemeChanged is not null)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _onThemeChanged = null;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        var sim = Simulation ?? s_defaultSimulation;
        _message = Message ?? sim.Message ?? string.Empty;
        Rt.ShowOriginalSwitch.Large = InlinePreview;
        Rt.MessageEngine.Compact = Rt.ReplyEngine.Compact = Rt.FlowEngine.Compact = InlinePreview;
        for (int i = 0; i < Rt.CellEngines.Length; i++)
            Rt.CellEngines[i].CompactType = InlinePreview ? (PiiType)i : null;
        _showOriginal = ShowOriginal;
        _maskStyle = MaskStyle;

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            _cellStates[i] = PiiRedactionCellState.NotChecked;
        }

        var initial = InitialPhase ?? (AutoPlay || string.IsNullOrWhiteSpace(_message)
            ? PiiRedactionPhase.Idle
            : PiiRedactionPhase.Redacted);

        _replyEngine.SetPlaceholderAndReserve(EffectiveLabels.ReplyPlaceholder, sim.RestoredReply(out var reserved));
        Rt.MessageEngine.ReservedPreview = InlinePreview && _message == sim.Message ? reserved : null;

        if (initial == PiiRedactionPhase.Redacted && !string.IsNullOrWhiteSpace(_message))
        {
            var matches = PiiRedactor.Detect(_message, EffectiveNames, _enabledTypes);
            _result = PiiRedactor.Redact(_message, matches);
            _phase = PiiRedactionPhase.Redacted;
            ApplyCompletedCellStates(_result.Entities);
            _messageEngine.SetData(_message, _result, _maskStyle, marksInitiallyShown: true);
            _countBadge.Update(_result.Entities.Count, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: false);
        }
        else
        {
            _phase = PiiRedactionPhase.Idle;
            _result = null;
            _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
            _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: false);
        }
    }

    // ---- Core Flow State Machine ----

    private void TakeOver()
    {
        if (_tookOver) return;
        _viewport?.Cancel();
        _tookOver = true;
        if (_stage is FlowStage.AutoPlayLead or FlowStage.AutoPlayBeat or FlowStage.AutoPlayRest)
        {
            _stage = FlowStage.None;
            _stageElapsed = 0.0;
        }
    }

    private void CancelAsync()
    {
        _runId++;
        if (_asyncCts is not null)
        {
            _asyncCts.Cancel();
            _asyncCts.Dispose();
            _asyncCts = null;
        }
    }

    private void SetPhase(PiiRedactionPhase next)
    {
        var old = _phase;
        if (old == next) return;
        _phase = next;
        OnPhaseChanged?.Invoke(next);
        OnPhaseTransition?.Invoke(old, next);
        RefreshView(instant: false);

        string status = StatusFor(next);
        if (next == PiiRedactionPhase.Done && IsSimulated)
        {
            status += ". " + EffectiveLabels.SimulatedNotice;
        }
        Announce(status);
    }

    private void StartScanCore()
    {
        if (!ShowsEditor) return;
        if (string.IsNullOrWhiteSpace(_message)) return;

        CancelAsync();
        int runId = _runId;
        _stopped = false;
        _error = null;
        _failedStep = PiiRedactionStep.None;
        _result = null;
        _stage = FlowStage.None;
        _stageElapsed = 0.0;

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            _cellStates[i] = _enabledTypes.Contains((PiiType)i)
                ? PiiRedactionCellState.Checking
                : PiiRedactionCellState.Disabled;
        }

        SetPhase(PiiRedactionPhase.Scanning);

        if (ForceNextScanFail)
        {
            ForceNextScanFail = false;
            FailCore(PiiRedactionStep.Scan, "Detector service unavailable");
            return;
        }

        if (Detector is { } detector)
        {
            _asyncCts = new CancellationTokenSource();
            var ct = _asyncCts.Token;
            _ = RunAsyncDetector(detector, _message, runId, ct);
            EnsureLoop();
            return;
        }

        var matches = PiiRedactor.Detect(_message, EffectiveNames, _enabledTypes);
        CompleteDetection(matches);
    }

    private async Task RunAsyncDetector(
        Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>> detector,
        string message,
        int runId,
        CancellationToken ct)
    {
        try
        {
            var matches = await detector(message, ct);
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            CompleteDetection(matches ?? []);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            FailCore(PiiRedactionStep.Scan, ex.Message);
        }
    }

    private void CompleteDetection(IReadOnlyList<PiiMatch> matches)
    {
        var result = PiiRedactor.Redact(_message, matches);
        _result = result;
        _messageEngine.SetData(_message, result, _maskStyle, marksInitiallyShown: EffectiveMotionLevel != ArcMotionLevel.Full);

        if (EffectiveMotionLevel != ArcMotionLevel.Full || result.Entities.Count == 0 || Root?.Clock is null)
        {
            FinishScanImmediately(result);
            return;
        }

        // Stagger entity marks 120ms apart starting with entity 0 immediately
        _scanEntityIndex = 0;
        RevealScanEntity(0);
        _scanEntityIndex = 1;
        _stage = _scanEntityIndex < result.Entities.Count ? FlowStage.ScanStagger : FlowStage.ScanFinalWait;
        _stageElapsed = 0.0;
        RefreshView(instant: false);
        EnsureLoop();
    }

    private void RevealScanEntity(int index)
    {
        if (_result is null || index < 0 || index >= _result.Entities.Count) return;
        var entity = _result.Entities[index];
        _messageEngine.StartMarkTint(index, EffectiveMotionLevel);

        int slot = (int)entity.Type;
        var prev = _cellStates[slot];
        var list = new List<string>(prev.Tokens.Count + 1);
        for (int i = 0; i < prev.Tokens.Count; i++) list.Add(prev.Tokens[i]);
        if (!list.Contains(entity.Token)) list.Add(entity.Token);
        _cellStates[slot] = new PiiRedactionCellState(PiiRedactionCellKind.Found, list);
        RefreshCells(instant: false);
        _countBadge.Update(index + 1, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        InvalidateSurface(_countBadgeSurfaceRef);
        InvalidateSurface(_messageSurfaceRef);
    }

    private void FinishScanImmediately(PiiRedactionResult result)
    {
        _messageEngine.FinishAllMarks();
        if (_maskStyle == PiiMaskStyle.BlackBar)
        {
            _messageEngine.TriggerWipe(EffectiveMotionLevel);
        }
        ApplyCompletedCellStates(result.Entities);
        _countBadge.Update(result.Entities.Count, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        SetPhase(PiiRedactionPhase.Redacted);
        OnRedacted?.Invoke(result);

        if (AutoPlay && !_tookOver && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _stage = FlowStage.AutoPlayBeat;
            _stageElapsed = 0.0;
        }
        EnsureLoop();
    }

    private void StartSendCore()
    {
        if (_result is null
            || !(_phase == PiiRedactionPhase.Redacted
                 || (_phase == PiiRedactionPhase.Error && _failedStep == PiiRedactionStep.Send)))
        {
            return;
        }

        CancelAsync();
        _stopped = false;
        _error = null;
        _failedStep = PiiRedactionStep.None;
        ClearReplyCore(instant: false);

        OnRedacted?.Invoke(_result);
        SetPhase(PiiRedactionPhase.Sending);

        if (ForceNextSendFail)
        {
            ForceNextSendFail = false;
            FailCore(PiiRedactionStep.Send, "Model endpoint timed out");
            return;
        }

        if (EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _flowEngine.SetActive(PiiFlowActiveNode.You);
            _flowEngine.SetOutConnector(visible: true, progress: 0.0, reversed: false);
            _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
            _stage = FlowStage.SendHopOut;
            _stageElapsed = 0.0;
            InvalidateSurface(_flowSurfaceRef);
            EnsureLoop();
        }
        else
        {
            EnterThinkingStage();
        }
    }

    private void EnterThinkingStage()
    {
        _flowEngine.SetOutConnector(visible: false, progress: 0.0, reversed: false);
        _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
        _flowEngine.SetActive(PiiFlowActiveNode.Model);
        SetPhase(PiiRedactionPhase.Thinking);

        if (Sender is { } sender && _result is not null)
        {
            int runId = _runId;
            _asyncCts = new CancellationTokenSource();
            var ct = _asyncCts.Token;
            _ = RunAsyncSender(sender, _result.SafePrompt, runId, ct);
            EnsureLoop();
            return;
        }

        if (Root?.Clock is null)
        {
            string raw = SimulatedReply(_result?.Entities ?? []);
            EnterStreamingStage(raw);
            return;
        }

        _stage = FlowStage.ThinkingWait;
        _stageElapsed = 0.0;
        EnsureLoop();
    }

    private async Task RunAsyncSender(
        Func<string, CancellationToken, Task<string>> sender,
        string safePrompt,
        int runId,
        CancellationToken ct)
    {
        try
        {
            string raw = await sender(safePrompt, ct) ?? string.Empty;
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            EnterStreamingStage(raw);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested || runId != _runId || !IsMounted) return;
            FailCore(PiiRedactionStep.Send, ex.Message);
        }
    }

    private void EnterStreamingStage(string raw)
    {
        _rawReply = raw;
        _restoredReply = PiiRedactor.RestoreWithRanges(raw, _result?.Entities, out _restoredRanges);
        _replyEngine.PrepareReply(_rawReply, _restoredReply, _restoredRanges);
        _flowEngine.SetActive(PiiFlowActiveNode.Guard);
        SetPhase(PiiRedactionPhase.Streaming);

        if (EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _flowEngine.SetInConnector(visible: true, progress: 0.0, reversed: true);
            _stage = FlowStage.StreamHopIn;
            _stageElapsed = 0.0;
            _streamChunkIndex = 0;
            InvalidateSurface(_flowSurfaceRef);
            EnsureLoop();
        }
        else
        {
            _replyEngine.RevealAllChunks();
            EnterRestoringStage();
        }
    }

    private void EnterRestoringStage()
    {
        _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
        _flowEngine.SetActive(PiiFlowActiveNode.Guard);
        SetPhase(PiiRedactionPhase.Restoring);

        if (EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _stage = FlowStage.RestoreHold;
            _stageElapsed = 0.0;
            EnsureLoop();
        }
        else
        {
            FinishReplyCore();
        }
    }

    private void FinishReplyCore()
    {
        _flowEngine.ClearFlow();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        SetPhase(PiiRedactionPhase.Done);

        string restored = _restoredReply ?? string.Empty;
        string raw = _rawReply ?? string.Empty;
        OnReplyRestored?.Invoke(restored);
        OnReplyRestoredDetail?.Invoke(new PiiReplyRestoredInfo(raw, restored, IsSimulated));

        if (AutoPlay && !_tookOver && EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            _stage = FlowStage.AutoPlayRest;
            _stageElapsed = 0.0;
        }
        EnsureLoop();
    }

    private void FailCore(PiiRedactionStep step, string? message)
    {
        CancelAsync();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        _flowEngine.ClearFlow();
        _messageEngine.FinishAllMarks();
        _failedStep = step;
        _error = string.IsNullOrWhiteSpace(message) ? EffectiveLabels.Failed : message;

        if (step == PiiRedactionStep.Scan)
        {
            _result = null;
            ResetCellsToNotChecked();
            _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
            _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        }
        else
        {
            ClearReplyCore(instant: false);
        }

        SetPhase(PiiRedactionPhase.Error);
        EnsureLoop();
    }

    private void StopCore()
    {
        var phase = _phase;
        if (!IsWorking(phase)) return;

        CancelAsync();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        _flowEngine.ClearFlow();
        _messageEngine.FinishAllMarks();
        _stopped = true;

        if (phase == PiiRedactionPhase.Scanning)
        {
            _result = null;
            ResetCellsToNotChecked();
            _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
            _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
            SetPhase(PiiRedactionPhase.Idle);
        }
        else
        {
            ClearReplyCore(instant: false);
            SetPhase(PiiRedactionPhase.Redacted);
        }

        RefreshView(instant: false);
        EnsureLoop();
    }

    private void ResetCore()
    {
        CancelAsync();
        _stage = FlowStage.None;
        _stageElapsed = 0.0;
        _flowEngine.ClearFlow();
        _messageEngine.FinishAllMarks();
        _stopped = false;
        _error = null;
        _failedStep = PiiRedactionStep.None;
        _result = null;
        if (!InlinePreview) _showOriginal = false;
        _copyEngine.Reset();
        ResetCellsToNotChecked();
        ClearReplyCore(instant: false);
        _messageEngine.SetData(_message, null, _maskStyle, marksInitiallyShown: false);
        _countBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
        SetPhase(PiiRedactionPhase.Idle);
        RefreshView(instant: false);
        EnsureLoop();
    }

    private void RecomputeRedactionInPlace()
    {
        var matches = PiiRedactor.Detect(_message, EffectiveNames, _enabledTypes);
        _result = PiiRedactor.Redact(_message, matches);
        _messageEngine.SetData(_message, _result, _maskStyle, marksInitiallyShown: true);
        ApplyCompletedCellStates(_result.Entities);
        _countBadge.Update(_result.Entities.Count, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: true);
    }

    private void ClearReplyCore(bool instant)
    {
        _rawReply = null;
        _restoredReply = null;
        _restoredRanges = null;
        _replyEngine.Clear(EffectiveMotionLevel, instant);
        InvalidateSurface(_replySurfaceRef);
    }

    private void ResetCellsToNotChecked()
    {
        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            _cellStates[i] = _enabledTypes.Contains((PiiType)i)
                ? PiiRedactionCellState.NotChecked
                : PiiRedactionCellState.Disabled;
        }
        RefreshCells(instant: false);
    }

    private void ApplyCompletedCellStates(IReadOnlyList<PiiEntity> entities)
    {
        var found = new List<string>?[PiiRedactor.TypeCount];
        for (int i = 0; i < entities.Count; i++)
        {
            var e = entities[i];
            int slot = (int)e.Type;
            found[slot] ??= [];
            if (!found[slot]!.Contains(e.Token))
            {
                found[slot]!.Add(e.Token);
            }
        }

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            if (!_enabledTypes.Contains((PiiType)i))
            {
                _cellStates[i] = PiiRedactionCellState.Disabled;
            }
            else if (found[i] is { Count: > 0 } tokens)
            {
                _cellStates[i] = new PiiRedactionCellState(PiiRedactionCellKind.Found, tokens);
            }
            else
            {
                _cellStates[i] = PiiRedactionCellState.None;
            }
        }
        RefreshCells(instant: false);
    }

    private string SimulatedReply(IReadOnlyList<PiiEntity> entities)
    {
        var sim = Simulation ?? s_defaultSimulation;
        return sim.Reply is { Length: > 0 } reply && string.Equals(_message, sim.Message, StringComparison.Ordinal)
            ? reply
            : PiiRedactionSimulation.StandInReply(entities);
    }

    // ---- Frame Loop (strictly zero idle timers) ----

    private bool NeedsAnimationLoop()
    {
        var level = EffectiveMotionLevel;
        if (_stage != FlowStage.None) return true;
        if (_countBadge.IsAnimating) return true;
        if (_messageLabel.IsAnimating) return true;
        if (_showOriginalSwitch.IsAnimating) return true;
        if (_messageEngine.IsAnimating) return true;
        if (_flowEngine.IsAnimating(level)) return true;
        if (_replyEngine.IsAnimating) return true;
        if (_statusEngine.IsAnimating(level)) return true;
        if (_copyEngine.IsAnimating(level)) return true;
        for (int i = 0; i < _cellEngines.Length; i++)
        {
            if (_cellEngines[i].IsAnimating(level)) return true;
        }
        return false;
    }

    private void EnsureLoop()
    {
        if (!IsMounted) return;
        if (!NeedsAnimationLoop())
        {
            StopLoop();
            return;
        }
        if (_frameTimer is not null) return;
        var clock = Root?.Clock;
        if (clock is null) return;

        _lastTick = clock.Now;
        _hasLastTick = true;
        _frameTimer = clock.Schedule(s_frameInterval, Rt.OnFrameTickAction);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTick = false;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            return;
        }
        if (!DemoViewport.Enabled && AutoPlay && !_tookOver && AiVisibleTimer.WaitIfHidden(_rootRef, Rt.OnFrameTickAction, out _frameTimer, minimum: .25f))
        {
            _hasLastTick = false;
            return;
        }

        if (DemoViewport.Enabled && AutoPlay && !_tookOver && IsSimulated && Detector is null &&
            (_viewport ??= new(_rootRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            if (_hasLastTick)
            {
                double delta = (clock.Now - _lastTick).TotalSeconds;
                if (delta > 0.0) dt = Math.Min(delta, 0.1);
            }
            _lastTick = clock.Now;
            _hasLastTick = true;
        }

        var level = EffectiveMotionLevel;

        StepFlowStage(dt, level);

        var rt = Rt;
        if (rt.CountBadge.Step(dt, level)) InvalidateSurface(rt.CountBadgeSurfaceRef);
        if (rt.MessageLabel.Step(dt, level)) InvalidateSurface(rt.MessageLabelSurfaceRef);
        if (rt.ShowOriginalSwitch.Step(dt, level)) InvalidateSurface(rt.ToggleSurfaceRef);
        int previousPeek = rt.MessageEngine.PeekEntityIndex;
        if (rt.MessageEngine.Step(dt, level)) InvalidateSurface(rt.MessageSurfaceRef);
        if (InlinePreview && previousPeek != rt.MessageEngine.PeekEntityIndex)
            (rt.MessageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        if (rt.FlowEngine.Step(dt, level)) InvalidateSurface(rt.FlowSurfaceRef);
        if (rt.ReplyEngine.Step(dt, level)) InvalidateSurface(rt.ReplySurfaceRef);
        if (rt.StatusEngine.Step(dt, level)) InvalidateSurface(rt.StatusSurfaceRef);
        if (rt.CopyEngine.Step(dt, level)) InvalidateSurface(rt.CopySurfaceRef);

        for (int i = 0; i < rt.CellEngines.Length; i++)
        {
            if (rt.CellEngines[i].Step(dt, level))
            {
                InvalidateSurface(rt.CellSurfaceRefs[i]);
            }
        }

        if (_frameTimer is null && NeedsAnimationLoop() && clock is not null)
        {
            _frameTimer = clock.Schedule(s_frameInterval, rt.OnFrameTickAction);
        }
    }

    private void StepFlowStage(double dt, ArcMotionLevel level)
    {
        if (_stage == FlowStage.None) return;
        _stageElapsed += dt;

        switch (_stage)
        {
            case FlowStage.ScanStagger:
                if (_result is null)
                {
                    _stage = FlowStage.None;
                    break;
                }
                while (_stageElapsed >= (InlinePreview ? .202 : PiiRedactionToken.MarkStaggerSeconds) && _scanEntityIndex < _result.Entities.Count)
                {
                    _stageElapsed -= (InlinePreview ? .202 : PiiRedactionToken.MarkStaggerSeconds);
                    RevealScanEntity(_scanEntityIndex++);
                }
                if (_scanEntityIndex >= _result.Entities.Count)
                {
                    _stage = FlowStage.ScanFinalWait;
                    _stageElapsed = 0.0;
                }
                break;

            case FlowStage.ScanFinalWait:
                if (_stageElapsed >= PiiRedactionToken.LayerInSeconds)
                {
                    if (_result is not null) FinishScanImmediately(_result);
                    else _stage = FlowStage.None;
                }
                break;

            case FlowStage.SendHopOut:
                {
                    double p = Math.Clamp(_stageElapsed / (InlinePreview ? .19 : PiiRedactionToken.HopDurationSeconds), 0.0, 1.0);
                    _flowEngine.SetOutConnector(visible: true, progress: p, reversed: false);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        _flowEngine.SetOutConnector(visible: false, progress: 0.0, reversed: false);
                        _flowEngine.SetActive(PiiFlowActiveNode.Guard);
                        _stage = FlowStage.SendGuardHold;
                        _stageElapsed = 0.0;
                    }
                    break;
                }

            case FlowStage.SendGuardHold:
                if (_stageElapsed >= (InlinePreview ? .05 : PiiRedactionToken.GuardHoldSeconds))
                {
                    _flowEngine.SetInConnector(visible: true, progress: 0.0, reversed: false);
                    _stage = FlowStage.SendHopIn;
                    _stageElapsed = 0.0;
                    InvalidateSurface(_flowSurfaceRef);
                }
                break;

            case FlowStage.SendHopIn:
                {
                    double p = Math.Clamp(_stageElapsed / (InlinePreview ? .19 : PiiRedactionToken.HopDurationSeconds), 0.0, 1.0);
                    _flowEngine.SetInConnector(visible: true, progress: p, reversed: false);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        EnterThinkingStage();
                    }
                    break;
                }

            case FlowStage.ThinkingWait:
                if (_stageElapsed >= (InlinePreview ? .6 : PiiRedactionToken.SimulatedThinkingSeconds))
                {
                    string raw = SimulatedReply(_result?.Entities ?? []);
                    EnterStreamingStage(raw);
                }
                break;

            case FlowStage.StreamHopIn:
                {
                    double p = Math.Clamp(_stageElapsed / (InlinePreview ? .19 : PiiRedactionToken.HopDurationSeconds), 0.0, 1.0);
                    _flowEngine.SetInConnector(visible: true, progress: p, reversed: true);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        _flowEngine.SetInConnector(visible: false, progress: 0.0, reversed: false);
                        _stage = FlowStage.StreamChunks;
                        _stageElapsed = 0.0;
                        _replyEngine.RevealNextChunk(level);
                        _streamChunkIndex = 1;
                        InvalidateSurface(_replySurfaceRef);
                    }
                    break;
                }

            case FlowStage.StreamChunks:
                while (_stageElapsed >= (InlinePreview ? .046 : PiiRedactionToken.ChunkIntervalSeconds)
                       && _streamChunkIndex < _replyEngine.TotalChunks)
                {
                    _stageElapsed -= (InlinePreview ? .046 : PiiRedactionToken.ChunkIntervalSeconds);
                    _replyEngine.RevealNextChunk(level);
                    _streamChunkIndex++;
                    InvalidateSurface(_replySurfaceRef);
                }
                if (_streamChunkIndex >= _replyEngine.TotalChunks)
                {
                    _stage = FlowStage.StreamFinalFade;
                    _stageElapsed = 0.0;
                }
                break;

            case FlowStage.StreamFinalFade:
                if (_stageElapsed >= PiiRedactionToken.ChunkFadeSeconds)
                {
                    EnterRestoringStage();
                }
                break;

            case FlowStage.RestoreHold:
                if (_stageElapsed >= PiiRedactionToken.RestoreHoldSeconds)
                {
                    _flowEngine.SetOutConnector(visible: true, progress: 0.0, reversed: true);
                    _stage = FlowStage.RestoreHopOut;
                    _stageElapsed = 0.0;
                    InvalidateSurface(_flowSurfaceRef);
                }
                break;

            case FlowStage.RestoreHopOut:
                {
                    double p = Math.Clamp(_stageElapsed / (InlinePreview ? .19 : PiiRedactionToken.HopDurationSeconds), 0.0, 1.0);
                    _flowEngine.SetOutConnector(visible: true, progress: p, reversed: true);
                    InvalidateSurface(_flowSurfaceRef);
                    if (p >= 1.0)
                    {
                        FinishReplyCore();
                    }
                    break;
                }

            case FlowStage.AutoPlayLead:
                if (_tookOver || !AutoPlay || level != ArcMotionLevel.Full)
                {
                    _stage = FlowStage.None;
                    break;
                }
                if (_stageElapsed >= (InlinePreview ? .88 : PiiRedactionToken.AutoPlayLeadSeconds))
                {
                    _stage = FlowStage.None;
                    StartScanCore();
                }
                break;

            case FlowStage.AutoPlayBeat:
                if (_tookOver || !AutoPlay || level != ArcMotionLevel.Full)
                {
                    _stage = FlowStage.None;
                    break;
                }
                if (_stageElapsed >= (InlinePreview ? .65 : PiiRedactionToken.AutoPlayBeatSeconds))
                {
                    _stage = FlowStage.None;
                    StartSendCore();
                }
                break;

            case FlowStage.AutoPlayRest:
                if (_tookOver || !AutoPlay || level != ArcMotionLevel.Full)
                {
                    _stage = FlowStage.None;
                    break;
                }
                if (_stageElapsed >= (InlinePreview ? 2.75 : PiiRedactionToken.AutoPlayRestSeconds))
                {
                    ResetCore();
                    if (AutoPlay && !_tookOver && level == ArcMotionLevel.Full)
                    {
                        _stage = FlowStage.AutoPlayLead;
                        _stageElapsed = 0.0;
                    }
                }
                break;
        }
    }

    // ---- Imperative View Synchronization (0 DOM Rebuilds) ----

    private static void SetStyleIfChanged(Element el, string prop, string value, ref string? last)
    {
        if (string.Equals(last, value, StringComparison.Ordinal)) return;
        last = value;
        el.SetStyleOverride(prop, value);
    }

    private static void SetAttrIfChanged(Element el, string name, string value, ref string? last)
    {
        if (string.Equals(last, value, StringComparison.Ordinal)) return;
        last = value;
        el.SetAttributeOverride(name, value);
    }

    private void RefreshView(bool instant)
    {
        var rt = Rt;
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;
        bool editorShown = ShowsEditor;
        bool showRedacted = HasSafePrompt && !_showOriginal;
        bool showOriginal = !editorShown && !showRedacted;

        // Simulated tag visibility
        if (rt.SimulatedTagRef.Current is { } simTag)
        {
            SetStyleIfChanged(simTag, "display", IsSimulated && !_isCompact ? "inline-flex" : "none", ref rt.LastSimTagDisplay);
        }

        // Message section label
        string msgLabel = !HasSafePrompt ? labels.Message : _showOriginal ? labels.Original : labels.SafePrompt;
        rt.MessageLabel.SetText(msgLabel, level, instant);
        InvalidateSurface(rt.MessageLabelSurfaceRef);

        // Show original switch
        rt.ShowOriginalSwitch.Update(_showOriginal, HasSafePrompt, labels.ShowOriginal, level, animate: !instant);
        InvalidateSurface(rt.ToggleSurfaceRef);
        if (rt.ToggleBtnRef.Current is { } toggleBtn)
        {
            rt.ToggleBtnRef.SetTabStop(HasSafePrompt);
            SetAttrIfChanged(toggleBtn, "aria-checked", _showOriginal ? "true" : "false", ref rt.LastToggleChecked);
            SetAttrIfChanged(toggleBtn, "aria-disabled", HasSafePrompt ? "false" : "true", ref rt.LastToggleDisabled);
        }

        // Editor vs Message DrawingSurface visibility
        if (rt.EditorWrapRef.Current is { } editorWrap)
        {
            SetStyleIfChanged(editorWrap, "display", editorShown && IsEditable ? "block" : "none", ref rt.LastEditorDisplay);
        }
        if (rt.MessageSurfaceRef.Current is { } msgSurf)
        {
            SetStyleIfChanged(msgSurf, "display", editorShown && IsEditable ? "none" : "block", ref rt.LastMessageDisplay);
            int minH = InlinePreview ? 0 : (int)Math.Round(Math.Max(PiiRedactionToken.MessageMinHeight, rt.MessageEngine.NaturalHeight));
            if (rt.LastMessageMinHeight != minH)
            {
                rt.LastMessageMinHeight = minH;
                msgSurf.SetStyleOverride("min-height", FormattableString.Invariant($"{minH}px"));
            }
        }

        rt.MessageEngine.SetLayers(
            showOriginal: showOriginal,
            showRedacted: showRedacted,
            level: level,
            instant: instant || editorShown || _phase == PiiRedactionPhase.Scanning);
        InvalidateSurface(rt.MessageSurfaceRef);

        // Cells & extended category visibility
        RefreshCells(instant);

        // Flow strip
        rt.FlowEngine.Guarded = HasSafePrompt;
        rt.FlowEngine.SetLabels(labels.You, labels.Title, EffectiveModelName);
        InvalidateSurface(rt.FlowSurfaceRef);

        // Reply layers
        bool streaming = _phase == PiiRedactionPhase.Streaming && _rawReply is not null;
        bool restored = _restoredReply is not null && _phase is PiiRedactionPhase.Restoring or PiiRedactionPhase.Done;
        bool placeholder = !streaming && !restored;
        rt.ReplyEngine.SetLayerTargets(placeholder, streaming, restored, level, instant);
        InvalidateSurface(rt.ReplySurfaceRef);

        // Footer status
        string status = StatusFor(_phase);
        if (InlinePreview)
        {
            rt.ReplyEngine.SetPlaceholder(_phase == PiiRedactionPhase.Thinking ? "Thinking" : labels.ReplyPlaceholder);
            if (IsSimulated && _phase == PiiRedactionPhase.Done && !_isCompact) status += "   " + labels.Simulated;
        }
        rt.StatusEngine.Update(_phase, _stopped, status, level, instant);
        rt.StatusSurfaceRef.Current?.SetAttributeOverride("aria-label", status);
        rt.MessageSurfaceRef.Current?.SetAttributeOverride("aria-label", showRedacted ? SafePrompt ?? string.Empty : _message);
        InvalidateSurface(rt.StatusSurfaceRef);

        // Copy button
        rt.CopyEngine.Update(labels.Copy, labels.Copied, HasSafePrompt);
        InvalidateSurface(rt.CopySurfaceRef);
        if (rt.CopyBtnRef.Current is { } copyBtn)
        {
            SetStyleIfChanged(copyBtn, "display", ShowCopyButton ? "inline-flex" : "none", ref rt.LastCopyDisplay);
            SetStyleIfChanged(copyBtn, "opacity", HasSafePrompt ? "1" : "0.45", ref rt.LastCopyOpacity);
            SetAttrIfChanged(copyBtn, "aria-disabled", HasSafePrompt ? "false" : "true", ref rt.LastCopyDisabled);
        }

        // Reset button
        bool resettable = _phase != PiiRedactionPhase.Idle && (!InlinePreview || !IsWorking(_phase));
        if (rt.ResetBtnRef.Current is { } resetBtn)
        {
            rt.ResetBtnRef.SetTabStop(resettable);
            SetStyleIfChanged(resetBtn, "opacity", resettable ? "1" : "0", ref rt.LastResetOpacity);
            SetStyleIfChanged(resetBtn, "pointer-events", resettable ? "auto" : "none", ref rt.LastResetPointerEvents);
            if (InlinePreview)
            {
                resetBtn.SetStyleOverride("display", resettable ? "inline-flex" : "none");
            }
            SetAttrIfChanged(resetBtn, "aria-hidden", resettable ? "false" : "true", ref rt.LastResetHidden);
        }

        // Primary button
        bool primaryEnabled = _phase != PiiRedactionPhase.Idle || _message.Trim().Length > 0;
        rt.PrimaryEngine.Update(PrimaryLabel(_phase), primaryEnabled);
        InvalidateSurface(rt.PrimarySurfaceRef);
        if (rt.PrimaryBtnRef.Current is { } primaryBtn)
        {
            SetStyleIfChanged(primaryBtn, "opacity", primaryEnabled ? "1" : "0.5", ref rt.LastPrimaryOpacity);
            primaryBtn.SetAttributeOverride("aria-label", PrimaryLabel(_phase));
            if (InlinePreview)
            {
                bool done = _phase is PiiRedactionPhase.Done or PiiRedactionPhase.Error;
                bool busy = IsWorking(_phase);
                int icon = busy ? 1 : done ? 3 : _phase == PiiRedactionPhase.Idle ? 0 : 2;
                for (int i = 0; i < rt.ActionIcons.Length; i++)
                    rt.ActionIcons[i].Current?.SetStyleOverride("display", i == icon ? "flex" : "none");
                primaryBtn.SetStyleOverride("background-color", busy || done ? "transparent" : null);
                primaryBtn.SetStyleOverride("color", busy || done ? ArcSpecialAiParts.CssColor(PaintTokens.Foreground) : null);
                rt.PrimaryEngine.Plain = busy || done;
                rt.PrimarySurfaceRef.Current?.SetStyleOverride("width", done ? "65px" : "34px");
                rt.ReplyState.Current?.SetStyleOverride("display", _phase == PiiRedactionPhase.Done ? "flex" : "none");
                rt.Returning.Current?.SetStyleOverride("display", streaming ? "flex" : "none");
                (rt.MessageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                (rt.ReplySurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            }
            SetAttrIfChanged(primaryBtn, "aria-disabled", primaryEnabled ? "false" : "true", ref rt.LastPrimaryDisabled);
        }

        // Root data attributes
        if (rt.RootRef.Current is { } rootEl)
        {
            string phaseStr = PhaseAttributeName(_phase);
            SetAttrIfChanged(rootEl, "data-phase", phaseStr, ref rt.LastRootPhase);
            SetAttrIfChanged(rootEl, "data-simulated", IsSimulated ? "true" : "false", ref rt.LastRootSimulated);
            SetAttrIfChanged(rootEl, "data-working", IsWorking(_phase) ? "true" : "false", ref rt.LastRootWorking);
        }
    }

    private static string PhaseAttributeName(PiiRedactionPhase phase) => phase switch
    {
        PiiRedactionPhase.Idle => "idle",
        PiiRedactionPhase.Scanning => "scanning",
        PiiRedactionPhase.Redacted => "redacted",
        PiiRedactionPhase.Sending => "sending",
        PiiRedactionPhase.Thinking => "thinking",
        PiiRedactionPhase.Streaming => "streaming",
        PiiRedactionPhase.Restoring => "restoring",
        PiiRedactionPhase.Done => "done",
        PiiRedactionPhase.Error => "error",
        _ => phase.ToString().ToLowerInvariant(),
    };

    private void RefreshCells(bool instant)
    {
        var rt = Rt;
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;

        bool anyExtended = ShowExtendedCategories;
        if (!anyExtended)
        {
            for (int i = 4; i < PiiRedactor.TypeCount; i++)
            {
                if (rt.CellStates[i].Kind == PiiRedactionCellKind.Found || !rt.EnabledTypes.Contains((PiiType)i))
                {
                    anyExtended = true;
                    break;
                }
            }
        }

        for (int i = 0; i < PiiRedactor.TypeCount; i++)
        {
            var type = (PiiType)i;
            var state = rt.CellStates[i];
            string valText = state.Kind switch
            {
                PiiRedactionCellKind.Checking => labels.Checking,
                PiiRedactionCellKind.Found => labels.Tokens(state.Tokens),
                PiiRedactionCellKind.None => labels.NoneFound,
                PiiRedactionCellKind.Disabled => labels.FilterOff,
                _ => labels.NotChecked,
            };

            rt.CellEngines[i].Update(labels.LabelFor(type), valText, state.Kind, level, instant);
            InvalidateSurface(rt.CellSurfaceRefs[i]);

            if (rt.CellBtnRefs[i].Current is { } btn)
            {
                bool visible = i < 4 || anyExtended;
                SetStyleIfChanged(btn, "display", visible ? "block" : "none", ref rt.LastCellDisplay[i]);
                SetAttrIfChanged(btn, "aria-pressed", rt.EnabledTypes.Contains(type) ? "true" : "false", ref rt.LastCellPressed[i]);
                string aria = labels.LabelFor(type) + ", " + valText;
                SetAttrIfChanged(btn, "aria-label", aria, ref rt.LastCellAriaLabel[i]);
            }
        }
    }

    private void UpdateResponsiveBreakpoints(double width)
    {
        if (width <= 0.0) return;
        var rt = Rt;
        if (InlinePreview)
        {
            UpdateInlineLayout(width);
            return;
        }
        _isNarrow = width < PiiRedactionToken.NarrowWidth;
        _isCompact = width < PiiRedactionToken.CompactWidth;

        if (rt.RootRef.Current is { } rootEl && rt.LastCompactStyle != _isCompact)
        {
            rt.LastCompactStyle = _isCompact;
            rootEl.SetStyleOverride("padding", _isCompact ? "14px" : "20px");
            rootEl.SetStyleOverride("gap", _isCompact ? "10px" : "14px");
        }
        if (rt.CellsWrapRef.Current is { } cellsEl && rt.LastNarrowStyle != _isNarrow)
        {
            rt.LastNarrowStyle = _isNarrow;
            cellsEl.SetStyleOverride(
                "grid-template-columns",
                _isNarrow ? "repeat(2, minmax(0, 1fr))" : "repeat(4, minmax(0, 1fr))");
        }
        if (rt.SimulatedTagRef.Current is { } simTag)
        {
            SetStyleIfChanged(simTag, "display", IsSimulated && !_isCompact ? "inline-flex" : "none", ref rt.LastSimTagDisplay);
        }
    }

    private void UpdateInlineLayout(double width)
    {
        var rt = Rt;
        if (rt.RootRef.Current is not { } root || width < 2) return;
        bool inset = width < 315;
        bool stack = width < 370;
        _isCompact = width < 435;
        _isNarrow = width < 555;
        int layout = (inset ? 1 : 0) | (stack ? 2 : 0) | (_isCompact ? 4 : 0) | (_isNarrow ? 8 : 0);
        if (rt.InlineLayout == layout) return;
        rt.InlineLayout = layout;
        root.SetStyleOverride("padding", inset ? "8px" : "16px");
        string heading = _isNarrow ? "44px" : "28px";
        rt.MessageHeading.Current?.SetStyleOverride("height", heading);
        rt.ReplyHeading.Current?.SetStyleOverride("height", heading);
        rt.ShowOriginalSwitch.SmallText = rt.MessageLabel.SmallText = _isNarrow;
        rt.ToggleBtnRef.Current?.SetStyleOverride("height", heading);
        InvalidateSurface(rt.ToggleSurfaceRef);
        InvalidateSurface(rt.MessageLabelSurfaceRef);
        rt.CellsWrapRef.Current?.SetStyleOverride("grid-template-columns", _isNarrow ? "repeat(2, minmax(0, 1fr))" : "repeat(4, minmax(0, 1fr))");
        rt.CellsWrapRef.Current?.SetStyleOverride("row-gap", _isNarrow ? "10px" : "8px");
        rt.FlowEngine.HideYou = _isCompact;
        InvalidateSurface(rt.FlowSurfaceRef);
        rt.Footer.Current?.SetStyleOverride("flex-direction", stack ? "column" : "row");
        rt.Footer.Current?.SetStyleOverride("align-items", stack ? "stretch" : "center");
        rt.StatusSurfaceRef.Current?.SetStyleOverride("flex-shrink", stack ? "0" : "1");
        rt.ResetBtnRef.Current?.SetStyleOverride("height", _isNarrow ? "44px" : "32px");
        rt.PrimaryBtnRef.Current?.SetStyleOverride("height", _isNarrow ? "44px" : "32px");
        if (_phase == PiiRedactionPhase.Done) RefreshView(instant: true);
    }

    private double MeasureRootWidth()
    {
        var rect = _rootRef.Current?.GetBoundingClientRect() ?? default;
        return rect.Width > 1f ? rect.Width : PiiRedactionToken.CardMaxWidth;
    }

    private void Announce(string text)
    {
        LastAnnouncement = text;
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private Color ColorFor(PiiType type, ArcDesignTokens tokens)
        => PiiRedactionToken.TypeColor(
            type,
            tokens,
            NameColor,
            EmailColor,
            PhoneColor,
            CardColor,
            SsnColor,
            ApiKeyColor,
            IpAddressColor);

    private string PrimaryLabel(PiiRedactionPhase phase) => phase switch
    {
        PiiRedactionPhase.Idle => EffectiveLabels.Scan,
        PiiRedactionPhase.Redacted => EffectiveLabels.Send,
        PiiRedactionPhase.Done => EffectiveLabels.RunAgain,
        PiiRedactionPhase.Error => EffectiveLabels.Retry,
        _ => EffectiveLabels.Stop,
    };

    private string StatusFor(PiiRedactionPhase phase)
    {
        var labels = EffectiveLabels;
        return phase switch
        {
            PiiRedactionPhase.Idle => _stopped ? labels.ScanStopped ?? labels.Stopped : labels.Ready,
            PiiRedactionPhase.Scanning => labels.Scanning,
            PiiRedactionPhase.Redacted when _stopped => labels.Stopped,
            PiiRedactionPhase.Redacted => Entities.Count == 0 ? labels.NothingFound : labels.Redacted(Entities.Count),
            PiiRedactionPhase.Sending => labels.Sending,
            PiiRedactionPhase.Thinking => labels.Thinking(EffectiveModelName),
            PiiRedactionPhase.Streaming => labels.Streaming(EffectiveModelName),
            PiiRedactionPhase.Restoring => labels.Restoring,
            PiiRedactionPhase.Done => labels.Done,
            _ => string.IsNullOrWhiteSpace(_error) ? labels.Failed : _error!,
        };
    }

    private void OnPrimaryActionClick()
    {
        TakeOver();
        switch (_phase)
        {
            case PiiRedactionPhase.Idle:
                StartScanCore();
                break;
            case PiiRedactionPhase.Redacted:
                StartSendCore();
                break;
            case PiiRedactionPhase.Done:
                ResetCore();
                StartScanCore();
                break;
            case PiiRedactionPhase.Error:
                if (_failedStep == PiiRedactionStep.Send) StartSendCore();
                else StartScanCore();
                break;
            default:
                StopCore();
                break;
        }
    }

    private void OnMessageSurfaceClick(PointerEvent e)
    {
        if (!HasSafePrompt || _showOriginal) return;
        var rect = _messageSurfaceRef.Current?.GetBoundingClientRect() ?? default;
        var local = rect.Width > 1f
            ? new Point(e.Position.X - rect.X, e.Position.Y - rect.Y)
            : e.Position;
        int hit = _messageEngine.HitTestEntity(local);
        if (hit >= 0)
        {
            PeekEntity(hit);
        }
    }

    private static void InvalidateSurface(Ref<Element> r)
        => (r.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_countBadgeSurfaceRef);
        InvalidateSurface(_messageLabelSurfaceRef);
        InvalidateSurface(_toggleSurfaceRef);
        InvalidateSurface(_messageSurfaceRef);
        for (int i = 0; i < _cellSurfaceRefs.Length; i++) InvalidateSurface(_cellSurfaceRefs[i]);
        InvalidateSurface(_flowSurfaceRef);
        InvalidateSurface(_replySurfaceRef);
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_copySurfaceRef);
        InvalidateSurface(_primarySurfaceRef);
    }

    // ---- Build (runs ONCE per mount -> 0 per-frame DOM rebuilds) ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? PiiRedactionLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureInitialized();

        var rt = Rt;
        var labels = EffectiveLabels;

        // 1. Header: Shield glyph + Title + Rolling count badge + Simulated tag
        var countBadgeSurface = new DrawingSurface(rt.PaintCountBadge)
        {
            Ref = rt.CountBadgeSurfaceRef,
            Class = "h-[22px] w-[78px] shrink-0",
            Role = Role.Image,
            AriaLabel = rt.CountBadge.Text,
        };
        countBadgeSurface.Attributes["data-slot"] = "arc-pii-redaction-count";

        var simulatedTag = new Span
        {
            Ref = rt.SimulatedTagRef,
            Class = "inline-flex h-[22px] items-center rounded-pill bg-surface-muted px-2 text-[11px] font-medium text-secondary",
            Children = [new UIText(labels.Simulated)],
        };
        simulatedTag.Attributes["data-slot"] = "arc-pii-redaction-simulated";

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.ShieldCheck, "size-[18px] shrink-0 text-accent"),
                        new UIText(labels.Title) { Class = "truncate text-[15px] font-medium text-foreground" },
                        countBadgeSurface,
                    ],
                },
                simulatedTag,
            ],
        };

        // 2. Message section: Label + Show original switch + Editable input / Retained message surface
        var messageLabelSurface = new DrawingSurface(rt.PaintMessageLabel)
        {
            Ref = rt.MessageLabelSurfaceRef,
            Class = "h-[24px] w-[140px] shrink-0",
            Role = Role.Image,
            AriaLabel = rt.MessageLabel.Text,
        };

        var toggleSurface = new DrawingSurface(rt.PaintToggle)
        {
            Ref = rt.ToggleSurfaceRef,
            Class = "h-[24px] w-[124px] shrink-0 pointer-events-none",
            Role = Role.Image,
            AriaLabel = labels.ShowOriginal,
        };

        var toggleBtn = rt.ToggleBtnRef.Render("original", HasSafePrompt, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                Class = "inline-flex items-center bg-transparent p-0 border-0 cursor-pointer outline-none",
                OnClick = _ => ToggleShowOriginal(),
                Children = [toggleSurface],
            };
            inner.Attributes["data-slot"] = "arc-pii-redaction-toggle";
            inner.Attributes["role"] = "switch";
            inner.Attributes["aria-checked"] = _showOriginal ? "true" : "false";
            inner.Attributes["aria-label"] = labels.ShowOriginal;
            return inner;
        });

        var editor = new TextArea
        {
            Ref = rt.EditorRef,
            Value = _message,
            Placeholder = labels.Placeholder,
            Class = "w-full min-h-[66px] resize-none border-0 bg-transparent p-0 text-[13.5px] leading-[22px] text-foreground outline-none",
            OnInput = e =>
            {
                TakeOver();
                _message = e.Value ?? string.Empty;
                (rt.EditorMeasureRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                _result = null;
                rt.ReplyEngine.Clear(EffectiveMotionLevel, instant: true);
                rt.CountBadge.Update(0, EffectiveLabels.MaskedBadge, EffectiveMotionLevel, animate: false);
                RefreshView(instant: true);
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" && (e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta)))
                {
                    e.PreventDefault();
                    Scan();
                    if (InlinePreview) rt.PrimaryBtnRef.Current?.Focus();
                }
            },
        };
        editor.Attributes["data-slot"] = "arc-pii-redaction-input";

        var editorWrap = new Div
        {
            Ref = rt.EditorWrapRef,
            Class = "w-full",
            Children = [editor],
        };

        if (InlinePreview)
        {
            editor.Class = "absolute inset-0 h-full w-full resize-none border-0 bg-transparent p-0 text-[13px] leading-[19px] text-foreground outline-none";
            editor.Style = "min-height:0;resize:none";
            editor.Attributes["aria-label"] = labels.Message;
            editor.OnFocus = _ => TakeOver();
            editorWrap.Class = "relative w-full";
            editorWrap.Children =
            [
                new DrawingSurface
                {
                    Ref = rt.EditorMeasureRef,
                    Class = "block w-full pointer-events-none",
                    Measure = ctx => rt.MessageEngine.MeasureInline(ctx, _message),
                },
                editor,
            ];
        }

        var messageSurface = new DrawingSurface(rt.PaintMessage)
        {
            Ref = rt.MessageSurfaceRef,
            Class = "w-full min-h-[66px] cursor-pointer select-none",
            Role = Role.Image,
            AriaLabel = labels.SafePrompt,
            OnPointerDown = OnMessageSurfaceClick,
        };
        messageSurface.Attributes["data-slot"] = "arc-pii-redaction-message";

        var messageBox = new Div
        {
            Ref = rt.MessageBoxRef,
            Class = "rounded-[14px] border border-border-subtle bg-surface-muted px-[14px] py-[12px]",
            Children = [editorWrap, messageSurface],
        };

        var messageSection = new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Ref = rt.MessageHeading,
                    Class = "flex h-[28px] items-center justify-between gap-2",
                    Children = [messageLabelSurface, toggleBtn],
                },
                messageBox,
            ],
        };

        // 3. Category filter cells (4 core + 3 extended)
        var cellNodes = new NodeList();
        for (int i = 0; i < s_allTypes.Length; i++)
        {
            int captureIndex = i;
            var captureType = s_allTypes[i];

            var cellSurface = new DrawingSurface(rt.PaintCells[captureIndex])
            {
                Ref = rt.CellSurfaceRefs[captureIndex],
                Class = InlinePreview ? "h-[38px] w-full pointer-events-none" : "h-[52px] w-full pointer-events-none",
                Role = Role.Image,
                AriaLabel = labels.LabelFor(captureType),
            };

            var cellBtn = new UIButton
            {
                Key = "pii-cell-" + captureType.ToString().ToLowerInvariant(),
                TabIndex = InlinePreview ? -1 : null,
                Ref = rt.CellBtnRefs[captureIndex],
                Class = InlinePreview ? "w-full h-[38px] p-0 border-0 bg-transparent cursor-pointer text-left"
                    : "w-full h-[52px] p-0 border-0 bg-transparent cursor-pointer outline-none text-left",
                OnClick = _ => ToggleCategory(captureType),
                Children = [cellSurface],
            };
            cellBtn.Attributes["data-slot"] = "arc-pii-redaction-cell";
            cellBtn.Attributes["data-pii-type"] = captureType.ToString().ToLowerInvariant();
            cellNodes.Add(cellBtn);
        }

        var cellsGrid = new Div
        {
            Ref = rt.CellsWrapRef,
            Class = "grid grid-cols-4 gap-2",
            Children = cellNodes,
        };
        cellsGrid.Attributes["data-slot"] = "arc-pii-redaction-cells";

        // 4. 3-node flow strip: You —— PII guard —— Model
        var flowSurface = new DrawingSurface(rt.PaintFlow)
        {
            Ref = rt.FlowSurfaceRef,
            Class = "h-[32px] w-full pointer-events-none",
            Role = Role.Image,
            AriaLabel = labels.You + " → " + labels.Title + " → " + EffectiveModelName,
        };
        flowSurface.Attributes["data-slot"] = "arc-pii-redaction-flow";

        // 5. Reply box
        var replySurface = new DrawingSurface(rt.PaintReply)
        {
            Ref = rt.ReplySurfaceRef,
            Class = "w-full min-h-[54px]",
            Role = Role.Image,
            AriaLabel = EffectiveModelName,
        };

        var replyBox = new Div
        {
            Ref = rt.ReplyBoxRef,
            Class = "flex flex-col gap-1.5 rounded-[14px] border border-border-subtle px-[14px] py-[12px]",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0 text-accent"),
                        new UIText(EffectiveModelName)
                        {
                            Ref = rt.ReplyModelTextRef,
                            Class = "truncate text-xs font-medium text-secondary",
                        },
                    ],
                },
                replySurface,
            ],
        };
        replyBox.Attributes["data-slot"] = "arc-pii-redaction-reply";

        // 6. Footer: Status + Copy → Check + Reset + Primary action
        var statusSurface = new DrawingSurface(rt.PaintStatus)
        {
            Ref = rt.StatusSurfaceRef,
            Class = "h-[28px] min-w-[140px] flex-1",
            Role = Role.Image,
            AriaLabel = StatusFor(_phase),
        };
        statusSurface.Attributes["data-slot"] = "arc-pii-redaction-status";

        var copySurface = new DrawingSurface(rt.PaintCopy)
        {
            Ref = rt.CopySurfaceRef,
            Class = "h-[24px] w-[62px] pointer-events-none",
            Role = Role.Image,
            AriaLabel = labels.Copy,
        };

        var copyBtn = new UIButton
        {
            Ref = rt.CopyBtnRef,
            Class = "inline-flex h-[32px] items-center justify-center rounded-control border border-border-subtle bg-surface-muted/60 px-2.5 cursor-pointer outline-none",
            OnClick = _ => CopySafePrompt(),
            Children = [copySurface],
        };
        copyBtn.Attributes["data-slot"] = "arc-pii-redaction-copy";
        copyBtn.Attributes["aria-label"] = labels.Copy;

        var resetBtn = rt.ResetBtnRef.Render("reset", _phase != PiiRedactionPhase.Idle && (!InlinePreview || !IsWorking(_phase)), enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                Style = InlinePreview ? "width:61px;" : null,
                Class = InlinePreview
                    ? "inline-flex h-8 shrink-0 items-center justify-center bg-transparent text-[13px] text-secondary hover:text-foreground cursor-pointer"
                    : "inline-flex h-[32px] min-w-[68px] items-center justify-center rounded-control border border-border-subtle bg-transparent px-3 text-xs font-medium text-secondary hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => Reset(),
                Children = [new UIText(labels.Reset)],
            };
            inner.Attributes["data-slot"] = "arc-pii-redaction-reset";
            return inner;
        });

        var primarySurface = new DrawingSurface(rt.PaintPrimary)
        {
            Ref = rt.PrimarySurfaceRef,
            Class = "h-[24px] w-[80px] pointer-events-none",
            Role = Role.Image,
            AriaLabel = PrimaryLabel(_phase),
        };

        var primaryBtn = new UIButton
        {
            Ref = rt.PrimaryBtnRef,
            Class = "inline-flex h-[32px] min-w-[104px] items-center justify-center rounded-control bg-accent px-3 cursor-pointer outline-none",
            OnClick = _ => OnPrimaryActionClick(),
            Children = [primarySurface],
        };
        primaryBtn.Attributes["data-slot"] = "arc-pii-redaction-send";
        primaryBtn.Attributes["aria-label"] = PrimaryLabel(_phase);

        var footer = new Div
        {
            Class = "flex min-h-[36px] flex-wrap items-center justify-between gap-2",
            Children =
            [
                statusSurface,
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children = [copyBtn, resetBtn, primaryBtn],
                },
            ],
        };

        var announcer = new Div { Ref = rt.AnnouncerRef, Class = "sr-only" };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";

        var root = new Div
        {
            Ref = rt.RootRef,
            OnKeyDown = e =>
            {
                if (!InlinePreview && e.Key == "Escape" && IsWorking(_phase))
                {
                    e.PreventDefault();
                    Stop();
                }
            },
            Children =
            [
                header,
                messageSection,
                cellsGrid,
                flowSurface,
                replyBox,
                footer,
                announcer,
            ],
        };
        root.Attributes["aria-label"] = labels.CardName;
        if (InlinePreview)
        {
            messageSection.Class = "flex flex-col gap-2";
            messageLabelSurface.Class = "h-6 w-[112px] shrink-0";
            toggleSurface.Class = "h-6 w-[137px] shrink-0 pointer-events-none";
            messageBox.Class = "rounded-[14px] bg-surface-muted px-[14px] py-3";
            messageSurface.Class = "block w-full cursor-pointer";
            messageSurface.Measure = ctx => rt.MessageEngine.MeasureInline(ctx, _message);
            cellsGrid.Class = "grid grid-cols-4 gap-2 -mt-1";
            rt.ShowOriginalSwitch.Compact = rt.MessageLabel.Compact = rt.StatusEngine.Compact = true;
            rt.PrimaryEngine.Compact = true;
            flowSurface.Class = "h-7 w-full pointer-events-none";
            replyBox.Class = "flex flex-col gap-2";
            replySurface.Class = "block w-full";
            replySurface.Measure = rt.ReplyEngine.MeasureInline;
            replyBox.Children =
            [
                new Div
                {
                    Ref = rt.ReplyHeading,
                    Class = "flex h-7 items-center gap-2 text-[13px] text-secondary",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(AiMarks.Claude, "size-4 shrink-0"),
                        new UIText(EffectiveModelName) { Class = "min-w-0 flex-1 truncate" },
                        new Div
                        {
                            Ref = rt.ReplyState,
                            Class = "flex items-center gap-1.5 text-xs",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 text-success"), new UIText("Restored")],
                        },
                        new UIText("With placeholders") { Ref = rt.Returning, Class = "shrink-0 text-xs" },
                    ],
                },
                new Div
                {
                    Class = "rounded-[14px] bg-surface-muted px-[14px] py-3",
                    Children = [replySurface],
                },
            ];
            footer.Ref = rt.Footer;
            footer.Class = "flex items-center justify-between gap-3 border-t border-border-subtle pt-4";
            footer.Children = [statusSurface, new Div
            {
                Class = "ml-auto flex shrink-0 items-center gap-2",
                Children = [copyBtn, resetBtn, primaryBtn],
            }];
            statusSurface.Class = "w-full min-w-0";
            statusSurface.Style = "height:19px";
            primaryBtn.Class = "inline-flex h-8 items-center justify-center gap-1.5 rounded-[12px] border border-border bg-accent px-3 text-accent-foreground hover:opacity-90 cursor-pointer";
            primarySurface.Class = "h-6 w-[34px] pointer-events-none";
            primaryBtn.Children = [];
            int index = 0;
            foreach (var mark in new[] { ArcIcons.ScanText, ArcIcons.Square, ArcIcons.Send, AiMarks.Regenerate })
            {
                primaryBtn.Children.Add(new Div
                {
                    Ref = rt.ActionIcons[index],
                    Class = "size-4 shrink-0 items-center justify-center",
                    Children = [index == 1
                        ? new Div { Class = "size-2 rounded-[2px] bg-foreground" }
                        : ArcSpecialAiParts.Glyph(mark, "size-4")],
                });
                index++;
            }
            primaryBtn.Children.Add(primarySurface);
            root.Children =
            [
                messageSection, cellsGrid, flowSurface, replyBox, footer, announcer,
                new DrawingSurface
                {
                    Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Width > 0) UpdateInlineLayout(_containerWidthOverride ?? box.Width + 2);
                    },
                },
            ];
        }

        return ArcSpecialAiParts.Style(
            root,
            "arc-pii-redaction",
            InlinePreview
                ? "relative flex w-full max-w-[640px] flex-col gap-4 rounded-[24px] border border-border bg-surface p-4"
                : "flex w-full max-w-[640px] flex-col gap-[14px] rounded-[20px] border border-border bg-surface p-[20px] shadow-resting",
            Class,
            Rest);
    }
}
