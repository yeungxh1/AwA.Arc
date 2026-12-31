using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Support conversation card showing an AI-to-human escalation (1:1 fidelity rebuild of official
/// <c>TKCode.Arc.AgentHandoff</c>) built on retained <see cref="DrawingSurface"/> layers and imperative
/// style/attribute overrides driven by a single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds
/// and 0 idle timers:
/// <list type="bullet">
///   <item>Header with crossfading 32×32 assistant mark / person initials avatar, pulsing transfer ring, title &amp; optional muted subtitle, and crossfading status pill with 450°/s spinner.</item>
///   <item>Fixed-height scrollable thread (<c>role="log"</c>) with keyboard scrolling (Arrows, PageUp/PageDown, Home/End) and smart auto-pinning to the newest message.</item>
///   <item>24 px left timeline rail connecting assistant step, handoff card (with provider mark, glowing transfer beam, and 1.6 s travelling Accent dot while transferring), person join step, and resolution step.</item>
///   <item>Wrapped message bubbles with 140 ms per-chunk streaming fade-in on <see cref="DrawingSurface"/>, 1.8 s shimmering Thinking line, and 1.2 s staggered breathing typing dots.</item>
///   <item>Handoff card with crossfading status title, Cancel / Try again actions, connected specialist row, and spring-animated collapsible context summary drawer.</item>
///   <item>Built-in <see cref="AgentHandoffSimulation"/> scripted replay, responsive &lt; 400 px compact mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class AgentHandoff : Component
{
    /// <summary>Below this card width header/thread/composer tighten and bubbles widen to 92%.</summary>
    public const double CompactWidth = AgentHandoffTokens.CompactWidth;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_defaultTransferDelay = TimeSpan.FromMilliseconds(1400);

    private static readonly AgentHandoffMessage[] s_defaultMessages =
    [
        new("m1", AgentHandoffSender.User, "You", "We were double-charged on invoice #INV-4821 after upgrading seats.", "10:14"),
        new("m2", AgentHandoffSender.Assistant, "Arc Support AI", "I checked invoice #INV-4821 and confirmed two $240 charges within 4 minutes. Refunds over $200 require a billing specialist—would you like me to hand this off with full context?", "10:14"),
    ];

    private static readonly AgentHandoffSummaryField[] s_defaultSummaryFields =
    [
        new("Workspace", "Northwind Labs (Pro)"),
        new("Invoice", "#INV-4821 · $240 duplicate"),
        new("Verification", "Billing admin confirmed"),
        new("Priority", "High · Refund approval"),
    ];

    private static readonly AgentHandoffSummary s_defaultSummary = new(
        "Duplicate $240 charge on invoice #INV-4821 after upgrading seats; refund over $200 requires specialist approval.",
        s_defaultSummaryFields);

    internal sealed class RowRuntime
    {
        public required string Key { get; init; }
        public required AgentHandoffRowKind Kind { get; init; }
        public AgentHandoffPlannedRow Planned { get; set; }

        public readonly AgentHandoffGutterEngine GutterEngine = new();
        public AgentHandoffStreamTextEngine? StreamEngine;
        public AgentHandoffTypingEngine? TypingEngine;

        public readonly Ref<Element> RowRef = new();
        public readonly Ref<Element> GutterSurfaceRef = new();
        public readonly Ref<Element> BubbleWrapRef = new();
        public readonly Ref<Element> StreamSurfaceRef = new();
        public readonly Ref<Element> TypingSurfaceRef = new();

        public double FadeElapsed = AgentHandoffMotion.RowFadeSec;
        public bool IsFading;

        public Action<DrawingSurfacePaintContext>? PaintGutter;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureStream;
        public Action<DrawingSurfacePaintContext>? PaintStream;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureTyping;
        public Action<DrawingSurfacePaintContext>? PaintTyping;
    }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerSurfaceRef = new();
    private readonly Ref<Element> _threadRef = new();
    private readonly Ref<Element> _rowsWrapRef = new();
    private readonly Ref<Element> _replayRef = new();
    private readonly Ref<Element> _cardTitleSurfaceRef = new();
    private readonly Ref<Element> _summaryToggleRef = new();
    private readonly Ref<Element> _summaryChevronRef = new();
    private readonly Ref<Element> _summaryDrawerRef = new();
    private readonly Ref<Element> _composerWrapRef = new();
    private readonly Ref<Element> _inputRef = new();
    private readonly Ref<Element> _sendBtnRef = new();
    private readonly Ref<Element> _liveRef = new();

    private readonly ScrollController _scrollController = new();
    private readonly AgentHandoffIconCache _icons = new();
    private readonly AgentHandoffHeaderEngine _headerEngine = new();
    private readonly AgentHandoffCardTitleEngine _cardTitleEngine = new();
    private readonly AgentHandoffChevronEngine _chevronEngine = new(expanded: true);

    private AgentHandoffSpringScalar _summaryDrawerSpring;
    private AgentHandoffSpringScalar _threadHeightSpring;

    private readonly Dictionary<string, RowRuntime> _rowMap = new(24, StringComparer.Ordinal);
    private readonly List<AgentHandoffPlannedRow> _plan = new(24);
    private readonly List<string> _builtRowKeys = new(24);
    private readonly List<AgentHandoffMessage> _uncontrolledMessages = new(8);
    private readonly List<AgentHandoffMessage> _uncontrolledAgentMessages = new(8);
    private readonly List<string> _announcements = new(16);

    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<ScrollEvent> _onScrolled;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureHeader;
    private readonly Action<DrawingSurfacePaintContext> _paintHeader;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureCardTitle;
    private readonly Action<DrawingSurfacePaintContext> _paintCardTitle;
    private readonly Action<DrawingSurfacePaintContext> _paintChevron;

    // Backing fields for public properties
    private AgentHandoffStage? _stageProp;
    private AgentHandoffStage _uncontrolledStage = AgentHandoffStage.Assistant;
    private AgentHandoffTyping _typingProp;
    private AgentHandoffSummary? _summaryProp;
    private bool _summaryExplicit;
    private IReadOnlyList<AgentHandoffSummaryField>? _summaryFieldsProp;
    private bool _isSummaryExpanded = true;
    private string? _titleProp = "Billing Support";
    private string? _subtitleProp;
    private string _assistantName = "Arc Support AI";
    private string? _assistantModel = "claude-sonnet";
    private SvgDocument? _assistantMark;
    private Color? _assistantMarkColor;
    private string _humanAgentName = "Elena Park";
    private string _humanAgentRole = "Billing Specialist";
    private AgentHandoffAgent? _agentProp;
    private string _providerName = "Help desk";
    private SvgDocument? _providerMark;
    private Color? _providerMarkColor;
    private string? _replyEstimate = "Usually replies in < 1 min";
    private IReadOnlyList<AgentHandoffMessage>? _messagesProp;
    private IReadOnlyList<AgentHandoffMessage>? _agentMessagesProp;
    private bool _showsComposer = true;
    private bool _allowsRequestHuman = true;
    private bool _allowsCancelTransfer = true;
    private bool _allowsRetry = true;
    private string? _placeholderProp;
    private string? _noticeProp;
    private AgentHandoffSimulation? _simulationProp;
    private AgentHandoffSimulation? _attachedSimulation;
    private AgentHandoffLabels? _labels;
    private float _cardHeight = AgentHandoffTokens.CardHeight;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state
    private string _draft = string.Empty;
    private bool _isCompact;
    private float _lastCardWidth = AgentHandoffTokens.CardMaxWidth;
    private bool _pinned = true;
    private double _ownScrollOffset = double.NaN;
    private bool _themeSubscribed;
    private bool _readyFired;
    private bool _rowsBuiltOnce;
    private AgentHandoffStage? _announcedStage;
    private string? _announcedNotice;
    private string? _pendingAnnouncement;
    private string _lastAnnouncement = string.Empty;
    private int _buildCount;

    // Built-structure snapshot for minimal invalidation
    private AgentHandoffStage _builtStage;
    private bool _builtShowsComposer;
    private bool _builtAllowsCancel;
    private bool _builtAllowsRetry;
    private bool _builtHasSummary;
    private string? _builtCardDetail;
    private string? _builtPersonKey;
    private int _builtSummaryHash;

    // Clocks & timers
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private IDisposable? _transferTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    public AgentHandoff()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = OnThemeChanged;
        _onScrolled = OnThreadScrolled;
        _measureHeader = ctx => OrderSupport ? new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : AgentHandoffTokens.CardMaxWidth, 64f) : _headerEngine.Measure(ctx.AvailableWidth);
        _paintHeader = PaintHeaderSurface;
        _measureCardTitle = ctx => _cardTitleEngine.Measure(ctx.AvailableWidth);
        _paintCardTitle = PaintCardTitleSurface;
        _paintChevron = PaintChevronSurface;
        _summaryDrawerSpring.Jump(1.0);
        _threadHeightSpring.Jump(0.0);
        _scrollController.Scrolled += _onScrolled;
    }

    protected override bool PropsEqual(Component other) => other is AgentHandoff o
        && _stageProp == o._stageProp
        && _typingProp == o._typingProp
        && _summaryExplicit == o._summaryExplicit
        && ReferenceEquals(_summaryProp, o._summaryProp)
        && ReferenceEquals(_summaryFieldsProp, o._summaryFieldsProp)
        && _isSummaryExpanded == o._isSummaryExpanded
        && string.Equals(_titleProp, o._titleProp, StringComparison.Ordinal)
        && string.Equals(_subtitleProp, o._subtitleProp, StringComparison.Ordinal)
        && string.Equals(_assistantName, o._assistantName, StringComparison.Ordinal)
        && string.Equals(_assistantModel, o._assistantModel, StringComparison.Ordinal)
        && ReferenceEquals(_assistantMark, o._assistantMark)
        && _assistantMarkColor == o._assistantMarkColor
        && string.Equals(_humanAgentName, o._humanAgentName, StringComparison.Ordinal)
        && string.Equals(_humanAgentRole, o._humanAgentRole, StringComparison.Ordinal)
        && ReferenceEquals(_agentProp, o._agentProp)
        && string.Equals(_providerName, o._providerName, StringComparison.Ordinal)
        && ReferenceEquals(_providerMark, o._providerMark)
        && _providerMarkColor == o._providerMarkColor
        && string.Equals(_replyEstimate, o._replyEstimate, StringComparison.Ordinal)
        && ReferenceEquals(_messagesProp, o._messagesProp)
        && ReferenceEquals(_agentMessagesProp, o._agentMessagesProp)
        && _showsComposer == o._showsComposer
        && _allowsRequestHuman == o._allowsRequestHuman
        && _allowsCancelTransfer == o._allowsCancelTransfer
        && _allowsRetry == o._allowsRetry
        && string.Equals(_placeholderProp, o._placeholderProp, StringComparison.Ordinal)
        && string.Equals(_noticeProp, o._noticeProp, StringComparison.Ordinal)
        && ReferenceEquals(_simulationProp, o._simulationProp)
        && ReferenceEquals(_labels, o._labels)
        && _cardHeight == o._cardHeight
        && _motionLevelOverride == o._motionLevelOverride
        && OnSend == o.OnSend
        && OnHumanRequested == o.OnHumanRequested
        && OnCancelTransfer == o.OnCancelTransfer
        && OnRetry == o.OnRetry
        && OnStageChanged == o.OnStageChanged
        && OnSummaryExpandedChanged == o.OnSummaryExpandedChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (AgentHandoff)other;
        bool needRefresh = false;
        bool needAnim = false;
        bool needSimUpdate = false;
        bool needHeader = false;
        bool needMarkers = false;
        bool needComposer = false;
        bool needAnnounce = false;

        if (_stageProp != o._stageProp) { _stageProp = o._stageProp; needSimUpdate = true; needRefresh = true; needAnim = true; }
        if (_typingProp != o._typingProp) { _typingProp = o._typingProp; needRefresh = true; needAnim = true; }
        if (o._summaryExplicit != _summaryExplicit || !ReferenceEquals(_summaryProp, o._summaryProp))
        {
            _summaryExplicit = o._summaryExplicit;
            _summaryProp = o._summaryProp;
            needRefresh = true;
        }
        if (!ReferenceEquals(_summaryFieldsProp, o._summaryFieldsProp)) { _summaryFieldsProp = o._summaryFieldsProp; needRefresh = true; }
        if (_isSummaryExpanded != o._isSummaryExpanded) SetSummaryExpanded(o._isSummaryExpanded, animate: IsMounted);
        if (!string.Equals(_titleProp, o._titleProp, StringComparison.Ordinal)) { _titleProp = o._titleProp; needHeader = true; }
        if (!string.Equals(_subtitleProp, o._subtitleProp, StringComparison.Ordinal)) { _subtitleProp = o._subtitleProp; needHeader = true; }
        if (!string.Equals(_assistantName, o._assistantName, StringComparison.Ordinal)) { _assistantName = o._assistantName; needRefresh = true; }
        if (!string.Equals(_assistantModel, o._assistantModel, StringComparison.Ordinal)) { _assistantModel = o._assistantModel; needRefresh = true; }
        if (!ReferenceEquals(_assistantMark, o._assistantMark)) { _assistantMark = o._assistantMark; needMarkers = true; }
        if (_assistantMarkColor != o._assistantMarkColor) { _assistantMarkColor = o._assistantMarkColor; needMarkers = true; }
        if (!string.Equals(_humanAgentName, o._humanAgentName, StringComparison.Ordinal)) { _humanAgentName = o._humanAgentName; needRefresh = true; }
        if (!string.Equals(_humanAgentRole, o._humanAgentRole, StringComparison.Ordinal)) { _humanAgentRole = o._humanAgentRole; needRefresh = true; }
        if (!ReferenceEquals(_agentProp, o._agentProp)) { _agentProp = o._agentProp; needRefresh = true; needAnim = true; }
        if (!string.Equals(_providerName, o._providerName, StringComparison.Ordinal)) { _providerName = o._providerName; needRefresh = true; }
        if (!ReferenceEquals(_providerMark, o._providerMark)) { _providerMark = o._providerMark; needMarkers = true; }
        if (_providerMarkColor != o._providerMarkColor) { _providerMarkColor = o._providerMarkColor; needMarkers = true; }
        if (!string.Equals(_replyEstimate, o._replyEstimate, StringComparison.Ordinal)) { _replyEstimate = o._replyEstimate; needRefresh = true; }
        if (!ReferenceEquals(_messagesProp, o._messagesProp)) { _messagesProp = o._messagesProp; needRefresh = true; needAnim = true; }
        if (!ReferenceEquals(_agentMessagesProp, o._agentMessagesProp)) { _agentMessagesProp = o._agentMessagesProp; needRefresh = true; needAnim = true; }
        if (_showsComposer != o._showsComposer) { _showsComposer = o._showsComposer; needRefresh = true; }
        if (_allowsRequestHuman != o._allowsRequestHuman) { _allowsRequestHuman = o._allowsRequestHuman; needRefresh = true; needAnim = true; }
        if (_allowsCancelTransfer != o._allowsCancelTransfer) { _allowsCancelTransfer = o._allowsCancelTransfer; needRefresh = true; }
        if (_allowsRetry != o._allowsRetry) { _allowsRetry = o._allowsRetry; needRefresh = true; }
        if (!string.Equals(_placeholderProp, o._placeholderProp, StringComparison.Ordinal)) { _placeholderProp = o._placeholderProp; needComposer = true; }
        if (!string.Equals(_noticeProp, o._noticeProp, StringComparison.Ordinal)) { _noticeProp = o._noticeProp; needAnnounce = true; }
        if (!ReferenceEquals(_simulationProp, o._simulationProp)) { _simulationProp = o._simulationProp; needSimUpdate = true; needRefresh = true; needAnim = true; }
        if (!ReferenceEquals(_labels, o._labels)) { _labels = o._labels; needRefresh = true; }
        CardHeight = o._cardHeight;
        MotionLevelOverride = o._motionLevelOverride;
        OnSend = o.OnSend;
        OnHumanRequested = o.OnHumanRequested;
        OnCancelTransfer = o.OnCancelTransfer;
        OnRetry = o.OnRetry;
        OnStageChanged = o.OnStageChanged;
        OnSummaryExpandedChanged = o.OnSummaryExpandedChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;

        if (IsMounted)
        {
            if (needSimUpdate) UpdateSimulationAttachment();
            if (needRefresh) RefreshAll(animate: needAnim);
            else
            {
                if (needMarkers) SyncHeaderAndMarkersImperative();
                else if (needHeader) SyncHeaderImperative(animate: false);
                if (needComposer) SyncComposerImperative();
                if (needAnnounce) AnnounceIfNeeded(DisplayedStage);
            }
        }
    }

    // ------------------------------------------------------------------ Public Properties (100% backward compatible + TKCode.Arc 1:1)

    /// <summary>Conversation stage; leave null to run uncontrolled or play <see cref="Simulation"/>.</summary>
    public AgentHandoffStage? Stage
    {
        get => _stageProp;
        set
        {
            if (_stageProp == value) return;
            _stageProp = value;
            if (IsMounted)
            {
                UpdateSimulationAttachment();
                RefreshAll(animate: true);
            }
        }
    }

    /// <summary>Who is typing: Assistant shows shimmering Thinking line, Agent shows breathing typing dots.</summary>
    public AgentHandoffTyping Typing
    {
        get => _typingProp;
        set
        {
            if (_typingProp == value) return;
            _typingProp = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Structured summary passed from the assistant to the specialist (issue + facts).</summary>
    public AgentHandoffSummary? Summary
    {
        get => _summaryProp;
        set
        {
            _summaryExplicit = true;
            if (ReferenceEquals(_summaryProp, value)) return;
            _summaryProp = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Key-value metadata rows for the collapsible handoff summary (legacy &amp; shorthand API).</summary>
    public IReadOnlyList<AgentHandoffSummaryField>? SummaryFields
    {
        get => _summaryFieldsProp;
        set
        {
            _summaryFieldsProp = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Whether the summary section inside the handoff card is expanded.</summary>
    public bool IsSummaryExpanded
    {
        get => _isSummaryExpanded;
        set
        {
            if (_isSummaryExpanded == value) return;
            SetSummaryExpanded(value, animate: IsMounted);
        }
    }

    /// <summary>Header title (defaults to <c>"Billing Support"</c>; setting null falls back to <see cref="AgentHandoffLabels.Title"/>).</summary>
    public string? Title
    {
        get => _titleProp;
        set
        {
            if (string.Equals(_titleProp, value, StringComparison.Ordinal)) return;
            _titleProp = value;
            if (IsMounted) SyncHeaderImperative(animate: false);
        }
    }

    /// <summary>Optional muted subtitle line rendered under the header title.</summary>
    public string? Subtitle
    {
        get => _subtitleProp;
        set
        {
            if (string.Equals(_subtitleProp, value, StringComparison.Ordinal)) return;
            _subtitleProp = value;
            if (IsMounted) SyncHeaderImperative(animate: false);
        }
    }

    /// <summary>Assistant name on the first timeline step.</summary>
    public string AssistantName
    {
        get => _assistantName;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_assistantName, next, StringComparison.Ordinal)) return;
            _assistantName = next;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Model name shown muted after <see cref="AssistantName"/>; null hides it.</summary>
    public string? AssistantModel
    {
        get => _assistantModel;
        set
        {
            if (string.Equals(_assistantModel, value, StringComparison.Ordinal)) return;
            _assistantModel = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Custom SVG mark for the assistant (defaults to <see cref="ArcIcons.Sparkles"/>).</summary>
    public SvgDocument? AssistantMark
    {
        get => _assistantMark;
        set
        {
            if (ReferenceEquals(_assistantMark, value)) return;
            _assistantMark = value;
            if (IsMounted) SyncHeaderAndMarkersImperative();
        }
    }

    /// <summary>Optional custom color for the assistant mark (defaults to Accent).</summary>
    public Color? AssistantMarkColor
    {
        get => _assistantMarkColor;
        set
        {
            if (_assistantMarkColor == value) return;
            _assistantMarkColor = value;
            if (IsMounted) SyncHeaderAndMarkersImperative();
        }
    }

    /// <summary>Human specialist name (legacy shorthand; overridden when <see cref="Agent"/> is set).</summary>
    public string HumanAgentName
    {
        get => _humanAgentName;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_humanAgentName, next, StringComparison.Ordinal)) return;
            _humanAgentName = next;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Human specialist role (legacy shorthand; overridden when <see cref="Agent"/> is set).</summary>
    public string HumanAgentRole
    {
        get => _humanAgentRole;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_humanAgentRole, next, StringComparison.Ordinal)) return;
            _humanAgentRole = next;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Structured specialist profile shown on the join step, handoff card, and header once connected.</summary>
    public AgentHandoffAgent? Agent
    {
        get => _agentProp;
        set
        {
            if (ReferenceEquals(_agentProp, value)) return;
            _agentProp = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Help desk or provider name the conversation escalates to.</summary>
    public string ProviderName
    {
        get => _providerName;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_providerName, next, StringComparison.Ordinal)) return;
            _providerName = next;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Custom SVG mark for the provider on the handoff card's timeline row (defaults to <see cref="ArcIcons.Inbox"/>).</summary>
    public SvgDocument? ProviderMark
    {
        get => _providerMark;
        set
        {
            if (ReferenceEquals(_providerMark, value)) return;
            _providerMark = value;
            if (IsMounted) SyncHeaderAndMarkersImperative();
        }
    }

    /// <summary>Optional custom color for the provider mark.</summary>
    public Color? ProviderMarkColor
    {
        get => _providerMarkColor;
        set
        {
            if (_providerMarkColor == value) return;
            _providerMarkColor = value;
            if (IsMounted) SyncHeaderAndMarkersImperative();
        }
    }

    /// <summary>Typical reply wait shown on the handoff card while transferring.</summary>
    public string? ReplyEstimate
    {
        get => _replyEstimate;
        set
        {
            if (string.Equals(_replyEstimate, value, StringComparison.Ordinal)) return;
            _replyEstimate = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Assistant conversation messages before the handoff card.</summary>
    public IReadOnlyList<AgentHandoffMessage>? Messages
    {
        get => _messagesProp;
        set
        {
            _messagesProp = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Messages after the handoff card (waiting notes and conversation with the human specialist).</summary>
    public IReadOnlyList<AgentHandoffMessage>? AgentMessages
    {
        get => _agentMessagesProp;
        set
        {
            _agentMessagesProp = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Shows the bottom message composer.</summary>
    public bool ShowsComposer
    {
        get => _showsComposer;
        set
        {
            if (_showsComposer == value) return;
            _showsComposer = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Shows the "Talk to a person" quick-reply pill under the assistant's last finished answer.</summary>
    public bool AllowsRequestHuman
    {
        get => _allowsRequestHuman;
        set
        {
            if (_allowsRequestHuman == value) return;
            _allowsRequestHuman = value;
            if (IsMounted) RefreshAll(animate: true);
        }
    }

    /// <summary>Shows the Cancel button on the handoff card while transferring.</summary>
    public bool AllowsCancelTransfer
    {
        get => _allowsCancelTransfer;
        set
        {
            if (_allowsCancelTransfer == value) return;
            _allowsCancelTransfer = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Shows the Try again button on the handoff card when unavailable.</summary>
    public bool AllowsRetry
    {
        get => _allowsRetry;
        set
        {
            if (_allowsRetry == value) return;
            _allowsRetry = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Custom composer placeholder; null follows the current stage dynamically.</summary>
    public string? Placeholder
    {
        get => _placeholderProp;
        set
        {
            if (string.Equals(_placeholderProp, value, StringComparison.Ordinal)) return;
            _placeholderProp = value;
            if (IsMounted) SyncComposerImperative();
        }
    }

    /// <summary>One-off screen-reader notice announced once each time its value changes.</summary>
    public string? Notice
    {
        get => _noticeProp;
        set
        {
            if (string.Equals(_noticeProp, value, StringComparison.Ordinal)) return;
            _noticeProp = value;
            if (IsMounted) AnnounceIfNeeded(DisplayedStage);
        }
    }

    /// <summary>Scripted simulation played while <see cref="Stage"/> is unset.</summary>
    public AgentHandoffSimulation? Simulation
    {
        get => _simulationProp;
        set
        {
            if (ReferenceEquals(_simulationProp, value)) return;
            _simulationProp = value;
            if (IsMounted)
            {
                UpdateSimulationAttachment();
                RefreshAll(animate: true);
            }
        }
    }

    /// <summary>Localizable strings, formatters, and screen-reader announcements.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentHandoffLabels Labels
    {
        get => _labels ?? AgentHandoffLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted) RefreshAll(animate: false);
        }
    }

    /// <summary>Fixed height of the card in logical pixels (defaults to 600 px, matching official Arc).</summary>
    public float CardHeight
    {
        get => _cardHeight;
        set
        {
            float clamped = MathF.Max(220f, value);
            if (MathF.Abs(_cardHeight - clamped) < 0.25f) return;
            _cardHeight = clamped;
            if (_rootRef.Current is { } root)
            {
                root.SetStyleOverride("height", FormattableString.Invariant($"{_cardHeight:0.##}px"));
            }
        }
    }

    /// <summary>Optional per-instance motion override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted) OnMotionLevelChanged();
        }
    }

    // Callbacks
    public Action<string>? OnSend { get; set; }
    public Action? OnHumanRequested { get; set; }
    public Action? OnCancelTransfer { get; set; }
    public Action? OnRetry { get; set; }
    public Action<AgentHandoffStage>? OnStageChanged { get; set; }
    public Action<bool>? OnSummaryExpandedChanged { get; set; }
    public Action<AgentHandoff>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public / Internal Inspection & Commands

    /// <summary>True when driven by an active <see cref="Simulation"/> (<see cref="Stage"/> is null).</summary>
    public bool IsSimulated => _stageProp is null && _simulationProp is not null;

    private bool OrderSupport => IsSimulated && _simulationProp?.OrderSupport == true;

    /// <summary>The active stage on screen.</summary>
    public AgentHandoffStage DisplayedStage
        => _stageProp ?? (IsSimulated ? _attachedSimulation?.Stage : _uncontrolledStage) ?? AgentHandoffStage.Assistant;

    /// <summary>Effective typing indicator on screen.</summary>
    public AgentHandoffTyping DisplayedTyping
        => IsSimulated ? _attachedSimulation?.Typing ?? AgentHandoffTyping.None : _typingProp;

    /// <summary>Effective summary on screen.</summary>
    public AgentHandoffSummary? DisplayedSummary
    {
        get
        {
            if (IsSimulated) return _attachedSimulation?.Summary;
            if (_summaryProp is not null) return _summaryProp;
            if (_summaryFieldsProp is not null)
            {
                if (_summaryFieldsProp.Count == 0) return null;
                var s = new AgentHandoffSummary();
                for (int i = 0; i < _summaryFieldsProp.Count; i++) s.Fields.Add(_summaryFieldsProp[i]);
                return s;
            }
            return _summaryExplicit ? null : s_defaultSummary;
        }
    }

    /// <summary>Effective specialist profile on screen.</summary>
    public AgentHandoffAgent? DisplayedAgent
    {
        get
        {
            if (IsSimulated) return _attachedSimulation?.Agent;
            if (_agentProp is not null) return _agentProp;
            if (!string.IsNullOrWhiteSpace(_humanAgentName))
            {
                return new AgentHandoffAgent(_humanAgentName, _humanAgentRole);
            }
            return null;
        }
    }

    /// <summary>Effective composer placeholder text.</summary>
    public string DisplayedPlaceholder => _placeholderProp ?? DisplayedStage switch
    {
        AgentHandoffStage.Transferring => EffectiveLabels.PlaceholderTransferring,
        AgentHandoffStage.Resolved when OrderSupport => "Reply to " + AgentFirstName,
        AgentHandoffStage.Connected or AgentHandoffStage.Resolved => EffectiveLabels.PlaceholderAgent(AgentFirstName),
        AgentHandoffStage.Unavailable => EffectiveLabels.PlaceholderUnavailable,
        _ => EffectiveLabels.PlaceholderAssistant,
    };

    /// <summary>True when card width is below <see cref="CompactWidth"/> (400 px).</summary>
    public bool IsCompact => _isCompact;

    /// <summary>Current bubble max-width fraction (0.80 regular, 0.92 compact).</summary>
    public double BubbleFraction => _isCompact ? AgentHandoffTokens.BubbleFractionCompact : AgentHandoffTokens.BubbleFraction;

    /// <summary>True while the thread auto-scrolls to follow newly appended messages.</summary>
    public bool IsPinned => _pinned;

    // Internal test hooks
    internal int BuildCount => _buildCount;
    internal bool IsClockRunning => _frameTimer is not null;
    internal AgentHandoffSimulation? PlayingSimulation => _attachedSimulation;
    internal IReadOnlyList<AgentHandoffPlannedRow> PlannedRows => _plan;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal string LastAnnouncement => _lastAnnouncement;
    internal AgentHandoffHeaderEngine HeaderEngine => _headerEngine;
    internal AgentHandoffCardTitleEngine CardTitleEngine => _cardTitleEngine;
    internal AgentHandoffChevronEngine ChevronEngine => _chevronEngine;
    internal ScrollController ThreadScroller => _scrollController;
    internal double SummaryDrawerFactor => _summaryDrawerSpring.Value;
    internal RowRuntime? GetRowRuntime(string key) => _rowMap.TryGetValue(key, out var r) ? r : null;

    internal (AgentHandoffStatusKind Kind, string Text) DisplayedStatus => DisplayedStage switch
    {
        AgentHandoffStage.Transferring => (AgentHandoffStatusKind.Transferring, EffectiveLabels.Transferring),
        AgentHandoffStage.Connected => (AgentHandoffStatusKind.Connected, EffectiveLabels.With(AgentFirstName)),
        AgentHandoffStage.Resolved => (AgentHandoffStatusKind.Resolved, EffectiveLabels.Resolved),
        AgentHandoffStage.Unavailable => (AgentHandoffStatusKind.Unavailable, EffectiveLabels.Unavailable),
        _ => (AgentHandoffStatusKind.Assistant, EffectiveLabels.AssistantStatus),
    };

    internal void AdvanceVisuals(double seconds)
    {
        StepEngines(Math.Max(0.0, seconds), EffectiveMotionLevel);
    }

    /// <summary>Sends the composer's trimmed draft text (no-op if empty/whitespace).</summary>
    public void SendComposer()
    {
        string text = _draft.Trim();
        if (text.Length == 0)
        {
            return;
        }
        _draft = string.Empty;
        if (_inputRef.Current is InputElement inp)
        {
            ArcSpecialAiParts.SyncInput(inp, string.Empty);
        }
        SyncComposerImperative();
        _pinned = true;

        if (IsSimulated)
        {
            _attachedSimulation?.Send(text);
        }
        else if (_stageProp is null)
        {
            AppendUncontrolledUserMessage(text);
        }

        OnSend?.Invoke(text);
        PinToEnd();
    }

    /// <summary>Scrolls the thread to the newest message and re-pins it.</summary>
    public void ScrollToNewest()
    {
        _pinned = true;
        PinToEnd();
    }

    /// <summary>Triggers human escalation (same as clicking "Talk to a person").</summary>
    public void RequestHuman()
    {
        _pinned = true;
        if (IsSimulated)
        {
            _attachedSimulation?.RequestHuman(OrderSupport ? null : EffectiveLabels.TalkToPerson);
        }
        else if (_stageProp is null)
        {
            StopTransferTimer();
            SetUncontrolledStage(AgentHandoffStage.Transferring);
            if (Root?.Clock is { } clock)
            {
                _transferTimer = clock.Schedule(s_defaultTransferDelay, () =>
                {
                    _transferTimer = null;
                    if (!IsMounted || _stageProp is not null || IsSimulated) return;
                    SetUncontrolledStage(AgentHandoffStage.Connected);
                    _uncontrolledAgentMessages.Add(new AgentHandoffMessage(
                        ArcSpecialAiParts.NextId("hm"),
                        AgentHandoffSender.Human,
                        AgentFullName,
                        "Hi! I reviewed the summary from Arc AI and issued the $240 refund for #INV-4821. You'll see it back on your card in 2–3 business days.",
                        "10:16"));
                    RefreshAll(animate: true);
                });
            }
        }

        OnHumanRequested?.Invoke();
    }

    /// <summary>Cancels an in-flight transfer (same as clicking "Cancel").</summary>
    public void CancelTransfer()
    {
        StopTransferTimer();
        if (IsSimulated)
        {
            _attachedSimulation?.CancelTransfer();
        }
        else if (_stageProp is null)
        {
            _uncontrolledAgentMessages.Clear();
            SetUncontrolledStage(AgentHandoffStage.Assistant);
        }
        OnCancelTransfer?.Invoke();
    }

    /// <summary>Retries an unavailable transfer (same as clicking "Try again").</summary>
    public void RetryTransfer()
    {
        if (IsSimulated)
        {
            _attachedSimulation?.Retry();
        }
        else if (_stageProp is null)
        {
            RequestHuman();
        }
        OnRetry?.Invoke();
    }

    /// <summary>Toggles the collapsible summary drawer without rebuilding the DOM.</summary>
    public void ToggleSummary()
    {
        SetSummaryExpanded(!_isSummaryExpanded, animate: IsMounted);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        UpdateSimulationAttachment();
        RefreshAll(animate: false);
        SyncRootAttributes();
        SyncComposerImperative();
        SyncSummaryDrawerImperative();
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
        StopTransferTimer();
        DetachSimulation();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;
    private AgentHandoffLabels EffectiveLabels =>
        _labels ?? AgentHandoffLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private bool IsDark => ArcThemeManager.Current.Appearance == ArcAppearance.Dark;

    private string AgentFullName => DisplayedAgent is { Name.Length: > 0 } a ? a.Name : EffectiveLabels.AgentFallback;
    private string AgentFirstName => DisplayedAgent is { Name.Length: > 0 } a ? a.FirstName : EffectiveLabels.AgentFallback;
    private bool DisplayedShowsComposer => IsSimulated || _showsComposer;
    private bool DisplayedAllowsRequestHuman => IsSimulated || _allowsRequestHuman;
    private bool DisplayedAllowsCancel => IsSimulated || _allowsCancelTransfer;
    private bool DisplayedAllowsRetry => IsSimulated || _allowsRetry;

    private IReadOnlyList<AgentHandoffMessage> ResolveMessages()
    {
        if (IsSimulated)
        {
            return _attachedSimulation?.Messages ?? Array.Empty<AgentHandoffMessage>();
        }
        if (_messagesProp is not null)
        {
            return _messagesProp;
        }
        if (_uncontrolledMessages.Count == 0)
        {
            return s_defaultMessages;
        }
        var combined = new List<AgentHandoffMessage>(s_defaultMessages.Length + _uncontrolledMessages.Count);
        combined.AddRange(s_defaultMessages);
        combined.AddRange(_uncontrolledMessages);
        return combined;
    }

    private IReadOnlyList<AgentHandoffMessage> ResolveAgentMessages()
    {
        if (IsSimulated)
        {
            return _attachedSimulation?.AgentMessages ?? Array.Empty<AgentHandoffMessage>();
        }
        if (_agentMessagesProp is not null)
        {
            return _agentMessagesProp;
        }
        return _uncontrolledAgentMessages;
    }

    private void SetUncontrolledStage(AgentHandoffStage next)
    {
        if (_uncontrolledStage == next) return;
        _uncontrolledStage = next;
        OnStageChanged?.Invoke(next);
        if (IsMounted)
        {
            RefreshAll(animate: true);
        }
    }

    private void AppendUncontrolledUserMessage(string text)
    {
        var stage = DisplayedStage;
        var userMsg = new AgentHandoffMessage(ArcSpecialAiParts.NextId("um"), AgentHandoffSender.User, "You", text, "Now");
        if (stage == AgentHandoffStage.Assistant)
        {
            _uncontrolledMessages.Add(userMsg);
        }
        else
        {
            _uncontrolledAgentMessages.Add(userMsg);
            if (stage == AgentHandoffStage.Connected)
            {
                _uncontrolledAgentMessages.Add(new AgentHandoffMessage(
                    ArcSpecialAiParts.NextId("hr"),
                    AgentHandoffSender.Human,
                    AgentFullName,
                    "Got it—I've attached your confirmation receipt to the ticket as well.",
                    "Now"));
            }
        }
        if (IsMounted)
        {
            RefreshAll(animate: true);
        }
    }

    private void StopTransferTimer()
    {
        _transferTimer?.Dispose();
        _transferTimer = null;
    }

    private void UpdateSimulationAttachment()
    {
        if (_attachedSimulation is not null && !ReferenceEquals(_attachedSimulation, _simulationProp))
        {
            DetachSimulation();
        }
        if (_stageProp is null && IsMounted && _simulationProp is { } sim)
        {
            if (_attachedSimulation is null)
            {
                _attachedSimulation = sim;
                sim.IsReduced = EffectiveMotionLevel != ArcMotionLevel.Full;
                sim.Changed += OnSimulationChanged;
                sim.StreamingChunkEmitted += OnSimulationStreamingChunk;
                _announcedStage = null;
                sim.Start();
                _pendingAnnouncement = EffectiveLabels.SimulatedNotice;
                _announcedStage = AgentHandoffStage.Assistant;
                AnnounceIfNeeded(AgentHandoffStage.Assistant);
            }
        }
        else if (_stageProp is not null && _attachedSimulation is not null)
        {
            DetachSimulation();
        }
    }

    private void DetachSimulation()
    {
        if (_attachedSimulation is null) return;
        _viewport?.Cancel();
        _attachedSimulation.Changed -= OnSimulationChanged;
        _attachedSimulation.StreamingChunkEmitted -= OnSimulationStreamingChunk;
        _attachedSimulation.Stop();
        _attachedSimulation = null;
    }

    private void OnSimulationChanged(object? sender, EventArgs e)
    {
        if (!IsMounted) return;
        RefreshAll(animate: true);
    }

    /// <summary>
    /// Fast path for simulation streaming chunks: updates the bubble's <see cref="AgentHandoffStreamTextEngine"/>
    /// in place with 0 DOM rebuilds while streaming; only triggers structural sync when streaming finishes
    /// (so "Talk to a person" can appear if appropriate).
    /// </summary>
    private void OnSimulationStreamingChunk(AgentHandoffMessage updated, bool finished)
    {
        if (!IsMounted) return;
        string msgKey = "msg:" + updated.Id;
        if (!_rowMap.TryGetValue(msgKey, out var row))
        {
            msgKey = "amsg:" + updated.Id;
            _rowMap.TryGetValue(msgKey, out row);
        }

        if (row?.StreamEngine is { } stream)
        {
            stream.Show(updated.Text, fade: !finished || EffectiveMotionLevel == ArcMotionLevel.Full, EffectiveMotionLevel);
            if (row.StreamSurfaceRef.Current is DrawingSurfaceElement el)
            {
                el.InvalidateLayout();
                el.InvalidatePaint();
            }
            if (row.BubbleWrapRef.Current is { } bw)
            {
                bw.SetAttributeOverride("aria-label", updated.Text);
            }
            if (_pinned)
            {
                PinToEnd();
            }
        }

        if (finished)
        {
            RefreshAll(animate: true);
        }
        else
        {
            UpdateClock();
        }
    }

    // ------------------------------------------------------------------ Build (structural DOM only — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? AgentHandoffLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var stage = DisplayedStage;
        var labels = EffectiveLabels;
        var summary = DisplayedSummary;

        SyncPlanAndEngines(stage, animate: false);
        SyncHeaderEngineOnly(stage, animate: false);
        SyncCardTitleEngineOnly(stage, animate: false);

        _builtStage = stage;
        _builtShowsComposer = DisplayedShowsComposer;
        _builtAllowsCancel = DisplayedAllowsCancel;
        _builtAllowsRetry = DisplayedAllowsRetry;
        _builtHasSummary = summary is not null;
        _builtCardDetail = ResolveCardDetail(stage, labels);
        _builtPersonKey = ResolvePersonKey(stage);
        _builtSummaryHash = ComputeSummaryHash(summary);

        _builtRowKeys.Clear();
        for (int i = 0; i < _plan.Count; i++)
        {
            _builtRowKeys.Add(_plan[i].Key);
        }

        // 1. Header DrawingSurface (32x32 crossfading mark/avatar + pulsing ring + title/subtitle + crossfading status pill)
        var headerSurface = new DrawingSurface(_paintHeader)
        {
            Ref = _headerSurfaceRef,
            Measure = _measureHeader,
            ClipToBounds = false,
            Class = "block w-full shrink-0 select-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0f)
                {
                    UpdateCardWidth(box.Width);
                }
            },
        };
        headerSurface.Attributes["data-slot"] = "arc-agent-handoff-header";

        // 2. Thread rows (timeline gutter + content)
        var rowNodes = new NodeList(_plan.Count);
        for (int i = 0; i < _plan.Count; i++)
        {
            var planned = _plan[i];
            var runtime = EnsureRowRuntime(planned);
            rowNodes.Add(BuildRowNode(runtime, i, stage, labels, summary));
        }

        string threadPadClass = _isCompact
            ? "flex w-full flex-col px-2.5 pt-3 pb-1.5"
            : "flex w-full flex-col px-4 pt-4 pb-2";

        var rowsWrap = new Div
        {
            Ref = _rowsWrapRef,
            Class = threadPadClass,
            Children = rowNodes,
        };

        var threadScroller = new Div
        {
            Ref = _threadRef,
            AriaLabel = labels.Thread,
            TabIndex = 0,
            ScrollController = _scrollController,
            Class = "min-h-0 flex-1 overflow-y-auto overflow-x-hidden focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            OnKeyDown = OnThreadKeyDown,
            Children = [rowsWrap],
        };
        threadScroller.Attributes["role"] = "log";
        threadScroller.Attributes["data-slot"] = "arc-agent-handoff-thread";

        // 3. Optional Composer
        var shellChildren = new NodeList(4) { headerSurface, threadScroller };
        if (OrderSupport)
        {
            rowsWrap.Class = _isCompact ? "flex w-full flex-col pl-2.5 pr-4 py-4" : "flex w-full flex-col pl-[14px] pr-5 py-5";
            var replay = new UIButton
            {
                Ref = _replayRef,
                AriaLabel = "Replay the demo",
                Style = _isCompact ? "width:32px;right:8px;" : "width:40px;right:12px;",
                Class = "absolute top-4 inline-flex h-8 items-center justify-center rounded-[12px] bg-transparent hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    _pinned = true;
                    SetSummaryExpanded(true, animate: false);
                    _attachedSimulation?.Start();
                    UpdateClock();
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 text-secondary")],
            };
            replay.Attributes["data-slot"] = "arc-agent-handoff-replay";
            shellChildren = [new Div { Class = "relative h-16 w-full shrink-0", Children = [headerSurface, replay] }, threadScroller];
        }
        if (DisplayedShowsComposer)
        {
            var input = new UIInput
            {
                Ref = _inputRef,
                Value = _draft,
                Placeholder = DisplayedPlaceholder,
                AriaLabel = labels.Composer,
                Class = "h-9 min-w-0 flex-1 rounded-[10px] border border-border bg-surface-muted/40 px-3 text-sm text-foreground placeholder:text-muted outline-none transition-colors focus:border-border-strong focus:bg-surface",
                OnInput = e =>
                {
                    _draft = e.Value;
                    SyncComposerImperative();
                },
                OnKeyDown = OnInputKeyDown,
                OnSubmit = _ => SendComposer(),
            };
            input.Attributes["data-slot"] = "arc-agent-handoff-input";

            bool canSend = !string.IsNullOrWhiteSpace(_draft);
            var sendBtn = new UIButton
            {
                Ref = _sendBtnRef,
                Disabled = !canSend,
                AriaLabel = labels.Send,
                Class = "inline-flex size-9 shrink-0 cursor-pointer items-center justify-center rounded-pill border-0 bg-accent text-accent-foreground transition-colors hover:bg-accent-strong disabled:opacity-40 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => SendComposer(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.ArrowUp, "size-[18px] pointer-events-none")],
            };
            sendBtn.Attributes["type"] = "button";
            sendBtn.Attributes["data-slot"] = "arc-agent-handoff-send";

            var composer = new Div
            {
                Ref = _composerWrapRef,
                Class = _isCompact
                    ? "flex shrink-0 items-center gap-2 border-t border-border-subtle p-2.5"
                    : "flex shrink-0 items-center gap-2 border-t border-border-subtle p-3",
                Children = [input, sendBtn],
            };
            composer.Attributes["data-slot"] = "arc-agent-handoff-composer";
            if (OrderSupport)
            {
                input.Class = "h-8 min-w-0 flex-1 border-0 bg-transparent px-[11px] text-[13px] text-foreground placeholder:text-muted outline-none";
                sendBtn.Class = "inline-flex size-8 shrink-0 cursor-pointer items-center justify-center rounded-[13px] border-0 bg-foreground text-background hover:opacity-90 disabled:opacity-50";
                sendBtn.Children = [ArcSpecialAiParts.Glyph(ArcIcons.ArrowUp, "size-4 pointer-events-none")];
                composer.Class = "mx-3 mb-3 mt-3 flex shrink-0 items-center gap-2 rounded-[14px] border border-border p-1 focus-within:border-border-strong";
            }
            shellChildren.Add(composer);
        }

        // 4. Screen-reader live region
        var live = new Div
        {
            Ref = _liveRef,
            Role = Role.Status,
            Class = "sr-only",
            Children = [new UIText(_lastAnnouncement)],
        };
        live.Attributes["aria-live"] = "polite";
        live.Attributes["aria-atomic"] = "true";
        live.Attributes["data-slot"] = "arc-agent-handoff-live";
        shellChildren.Add(live);

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant($"height:{_cardHeight:0.##}px;"),
            Children = shellChildren,
        };
        root.Attributes["data-stage"] = StageAttribute(stage);
        root.Attributes["data-compact"] = _isCompact ? "true" : "false";
        root.Attributes["data-simulated"] = IsSimulated ? "true" : "false";
        root.Attributes["data-motion"] = MotionAttribute(EffectiveMotionLevel);

        _rowsBuiltOnce = true;

        return ArcSpecialAiParts.Style(
            root,
            "arc-agent-handoff",
            OrderSupport ? "flex w-full max-w-[560px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground"
                : "flex w-full max-w-[560px] flex-col overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    private Div BuildRowNode(
        RowRuntime runtime,
        int index,
        AgentHandoffStage stage,
        AgentHandoffLabels labels,
        AgentHandoffSummary? summary)
    {
        var planned = _plan[index];
        // Left 24px retained timeline gutter DrawingSurface
        var gutter = new DrawingSurface(runtime.PaintGutter!)
        {
            Ref = runtime.GutterSurfaceRef,
            Measure = static ctx => new Size(AgentHandoffTokens.GutterWidth, float.IsFinite(ctx.AvailableHeight) && ctx.AvailableHeight > 0f ? ctx.AvailableHeight : AgentHandoffTokens.MarkerSize),
            ClipToBounds = false,
            Class = "block w-6 shrink-0 self-stretch select-none",
        };
        gutter.Attributes["data-slot"] = "arc-agent-handoff-gutter";
        gutter.Attributes["aria-hidden"] = "true";

        Node content = planned.Kind switch
        {
            AgentHandoffRowKind.AssistantStep when OrderSupport => OrderStep(_assistantName, _assistantModel, "14:02"),
            AgentHandoffRowKind.JoinStep when OrderSupport => OrderStep(labels.Joined(AgentFullName), DisplayedAgent?.Role, DisplayedAgent?.JoinedAt),
            AgentHandoffRowKind.ResolvedStep when OrderSupport => OrderStep("Resolved", "by " + AgentFullName, null),
            AgentHandoffRowKind.AssistantStep => BuildStepContent(_assistantName, _assistantModel),
            AgentHandoffRowKind.JoinStep => BuildStepContent(labels.Joined(AgentFullName), JoinMeta(DisplayedAgent)),
            AgentHandoffRowKind.ResolvedStep => BuildStepContent(labels.ResolvedStep, null),
            AgentHandoffRowKind.Message => BuildBubbleContent(runtime, planned.Message!),
            AgentHandoffRowKind.AssistantTyping or AgentHandoffRowKind.LateAssistantTyping or AgentHandoffRowKind.AgentTyping => BuildTypingContent(runtime, planned.Kind, labels),
            AgentHandoffRowKind.Suggestion => BuildSuggestionContent(labels),
            AgentHandoffRowKind.Card => BuildHandoffCardContent(stage, labels, summary),
            _ => new Div(),
        };

        string? fadeStyle = runtime.IsFading
            ? FormattableString.Invariant($"opacity:{Math.Clamp(runtime.FadeElapsed / AgentHandoffMotion.RowFadeSec, 0.0, 1.0):0.###};")
            : null;

        var rowDiv = new Div
        {
            Key = planned.Key,
            Ref = runtime.RowRef,
            Style = fadeStyle,
            Class = "flex w-full items-stretch",
            Children =
            [
                gutter,
                new Div
                {
                    Class = OrderSupport
                        ? "ml-[14px] flex min-w-0 flex-1 flex-col " + OrderRowSpacing(index)
                        : "ml-2.5 flex min-w-0 flex-1 flex-col pb-3",
                    Children = [content],
                },
            ],
        };
        rowDiv.Attributes["data-slot"] = "arc-agent-handoff-row";
        rowDiv.Attributes["data-row-kind"] = planned.Kind.ToString().ToLowerInvariant();
        return rowDiv;
    }

    // Put the gap below the preceding row so the gutter stays continuous. A quick
    // request can produce two consecutive customer messages before a reply arrives.
    private string OrderRowSpacing(int index)
    {
        if (index + 1 == _plan.Count) return string.Empty;
        var current = _plan[index];
        var next = _plan[index + 1];
        if (next.IsMarker) return "pb-4";
        if (current.IsMarker) return "pb-2";
        return current.Message is { } message && message.From == next.Message?.From ? "pb-1" : "pb-3";
    }

    private string BubbleWidth => OrderSupport ? (_isCompact ? "88%" : "85%") : _isCompact ? "92%" : "80%";

    private static Div OrderStep(string title, string? detail, string? time)
    {
        var step = new Div
        {
            Class = "flex h-7 items-center gap-1.5 text-xs leading-4",
            Children =
            [
                new UIText(title) { Class = "shrink-0 font-medium text-foreground" },
                new UIText(detail ?? string.Empty) { Class = "min-w-0 flex-1 truncate text-muted" },
            ],
        };
        if (!string.IsNullOrEmpty(time))
            step.Children.Add(new UIText(time) { Class = "shrink-0 text-muted" });
        step.Attributes["data-slot"] = "arc-agent-handoff-step";
        return step;
    }

    private static Div BuildStepContent(string title, string? meta)
    {
        var items = new NodeList(3)
        {
            new Span(title) { Class = "font-medium text-foreground" },
        };
        if (!string.IsNullOrEmpty(meta))
        {
            items.Add(new Span(" \u00B7 ") { Class = "text-muted" });
            items.Add(new Span(meta!) { Class = "text-muted" });
        }

        string line = string.IsNullOrEmpty(meta) ? title : title + " \u00B7 " + meta;
        var step = new Div
        {
            AriaLabel = line,
            Class = "flex min-h-6 items-center truncate text-[13px] leading-6",
            Children = items,
        };
        step.Attributes["data-slot"] = "arc-agent-handoff-step";
        return step;
    }

    private Div BuildBubbleContent(RowRuntime runtime, AgentHandoffMessage msg)
    {
        bool isCustomer = msg.From == AgentHandoffSender.Customer;
        bool isAgent = msg.From == AgentHandoffSender.Agent;

        var streamSurface = new DrawingSurface(runtime.PaintStream!)
        {
            Ref = runtime.StreamSurfaceRef,
            Measure = runtime.MeasureStream!,
            ClipToBounds = false,
            Class = "block max-w-full select-none",
        };

        string bubbleClass = isCustomer
            ? "rounded-[16px] border border-transparent bg-accent px-3 py-2 text-accent-foreground"
            : isAgent
                ? "rounded-[16px] border border-border bg-surface px-3 py-2 text-foreground"
                : "rounded-[16px] border border-transparent bg-surface-muted px-3 py-2 text-foreground";

        if (OrderSupport)
        {
            bubbleClass = "rounded-[14px] px-3 py-2 " + (isCustomer ? "bg-accent text-accent-foreground" : "bg-surface-muted text-foreground");
        }
        string maxWPercent = BubbleWidth;
        var bubbleBox = new Div
        {
            Ref = runtime.BubbleWrapRef,
            AriaLabel = msg.Text,
            Style = "max-width:" + maxWPercent + ";",
            Class = bubbleClass,
            Children = [streamSurface],
        };
        bubbleBox.Attributes["data-slot"] = "arc-agent-handoff-bubble";
        bubbleBox.Attributes["data-sender"] = msg.From.ToString().ToLowerInvariant();

        var colChildren = new NodeList(2) { bubbleBox };
        if (!string.IsNullOrEmpty(msg.Time))
        {
            colChildren.Add(new UIText(msg.Time!)
            {
                Class = "mx-1 mt-1 text-[11px] leading-[14px] text-muted",
            });
        }

        return new Div
        {
            Class = isCustomer ? "flex w-full flex-col items-end" : "flex w-full flex-col items-start",
            Children = colChildren,
        };
    }

    private Div BuildTypingContent(RowRuntime runtime, AgentHandoffRowKind kind, AgentHandoffLabels labels)
    {
        bool isAgent = kind == AgentHandoffRowKind.AgentTyping;
        string aria = isAgent ? labels.IsTyping(AgentFirstName) : labels.Thinking;

        var surface = new DrawingSurface(runtime.PaintTyping!)
        {
            Ref = runtime.TypingSurfaceRef,
            Measure = runtime.MeasureTyping!,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = aria,
            Class = "block self-start select-none",
        };
        surface.Attributes["data-slot"] = "arc-agent-handoff-typing";
        surface.Attributes["data-typing-kind"] = isAgent ? "agent" : "assistant";

        return new Div
        {
            Class = "flex w-full items-start",
            Children = [surface],
        };
    }

    private Div BuildSuggestionContent(AgentHandoffLabels labels)
    {
        var btn = new UIButton
        {
            AriaLabel = labels.TalkToPerson,
            Class = "inline-flex h-[30px] cursor-pointer items-center gap-1.5 rounded-pill border border-border-strong bg-surface px-3 text-[13px] font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => RequestHuman(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.User, "size-3.5 text-secondary pointer-events-none"),
                new UIText(labels.TalkToPerson),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-agent-handoff-transfer";
        if (OrderSupport)
        {
            btn.Class = "inline-flex h-8 cursor-pointer items-center gap-2 rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted";
            btn.Children = [ArcSpecialAiParts.Glyph(AiMarks.Headset, "size-4"), new UIText(labels.TalkToPerson)];
            return new Div { Class = "flex w-full justify-end", Children = [btn] };
        }

        return new Div
        {
            Class = "flex w-full items-start",
            Children = [btn],
        };
    }

    private Div BuildHandoffCardContent(AgentHandoffStage stage, AgentHandoffLabels labels, AgentHandoffSummary? summary)
    {
        var cardChildren = new NodeList(3);

        // Top row: crossfading status title + detail line + optional Cancel/Try again button
        var titleSurface = new DrawingSurface(_paintCardTitle)
        {
            Ref = _cardTitleSurfaceRef,
            Measure = _measureCardTitle,
            ClipToBounds = false,
            Class = "block h-5 w-full select-none",
        };

        var titleColChildren = new NodeList(2) { titleSurface };
        string? detail = ResolveCardDetail(stage, labels);
        if (!string.IsNullOrEmpty(detail))
        {
            titleColChildren.Add(new UIText(detail!)
            {
                Class = OrderSupport ? "truncate text-xs leading-4 text-muted" : "ml-[22px] mt-0.5 text-xs leading-4 text-muted",
            });
        }

        var topRowChildren = new NodeList(2)
        {
            new Div { Class = "flex min-w-0 flex-1 flex-col", Children = titleColChildren },
        };

        if (stage == AgentHandoffStage.Transferring && DisplayedAllowsCancel)
        {
            var cancelBtn = new UIButton(labels.Cancel)
            {
                AriaLabel = labels.Cancel,
                Class = OrderSupport ? "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-[12px] border border-border bg-surface px-3 text-[13px] font-medium hover:bg-surface-muted"
                    : "ml-2 inline-flex h-7 shrink-0 cursor-pointer items-center justify-center rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => CancelTransfer(),
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-agent-handoff-cancel";
            topRowChildren.Add(cancelBtn);
        }
        else if (stage == AgentHandoffStage.Unavailable && DisplayedAllowsRetry)
        {
            var retryBtn = new UIButton(labels.TryAgain)
            {
                AriaLabel = labels.TryAgain,
                Class = OrderSupport ? "inline-flex h-8 shrink-0 cursor-pointer items-center justify-center rounded-[12px] border border-foreground bg-foreground px-3 text-[13px] font-medium text-background hover:opacity-90"
                    : "ml-2 inline-flex h-7 shrink-0 cursor-pointer items-center justify-center rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => RetryTransfer(),
            };
            retryBtn.Attributes["type"] = "button";
            retryBtn.Attributes["data-slot"] = "arc-agent-handoff-retry";
            topRowChildren.Add(retryBtn);
        }

        cardChildren.Add(new Div
        {
            Class = OrderSupport ? "flex min-h-[62px] w-full items-center justify-between gap-3 py-3 pl-4 pr-3"
                : "flex w-full items-start justify-between gap-2",
            Children = topRowChildren,
        });

        // Person row once connected or resolved
        if (!OrderSupport && stage is AgentHandoffStage.Connected or AgentHandoffStage.Resolved)
        {
            var agent = DisplayedAgent;
            string personName = AgentFullName;
            string? personRole = agent?.Role;
            var tokens = ArcThemeManager.PeekTokens();
            var (bg, fg, ring) = AgentHandoffTokens.AvatarPalette(personName, tokens, IsDark);

            var avatarBadge = new Div
            {
                Style = FormattableString.Invariant(
                    $"background-color:{ArcSpecialAiParts.CssColor(bg)};color:{ArcSpecialAiParts.CssColor(fg)};border-color:{ArcSpecialAiParts.CssColor(ring)};"),
                Class = "flex size-7 shrink-0 items-center justify-center rounded-pill border text-[11px] font-semibold select-none",
                Children = [new UIText(AgentHandoffAgent.ComputeInitials(personName))],
            };

            var infoChildren = new NodeList(2)
            {
                new UIText(personName) { Class = "truncate text-sm font-medium leading-5 text-foreground" },
            };
            if (!string.IsNullOrEmpty(personRole))
            {
                infoChildren.Add(new UIText(personRole!) { Class = "truncate text-xs leading-4 text-muted" });
            }

            cardChildren.Add(new Div
            {
                Class = "flex items-center gap-2.5",
                Children =
                [
                    avatarBadge,
                    new Div { Class = "flex min-w-0 flex-1 flex-col", Children = infoChildren },
                ],
            });
        }

        // Collapsible context summary section
        if (summary is not null)
        {
            string toggleAria = labels.SummaryShared + ", " + (_isSummaryExpanded ? labels.HideSummary : labels.ShowSummary);

            var chevronSurface = new DrawingSurface(_paintChevron)
            {
                Ref = _summaryChevronRef,
                Measure = static _ => new Size(14f, 14f),
                ClipToBounds = false,
                Class = "block size-3.5 shrink-0 pointer-events-none",
            };

            var toggleBtn = new UIButton
            {
                Ref = _summaryToggleRef,
                AriaLabel = toggleAria,
                Class = "flex h-8 w-full cursor-pointer items-center justify-between gap-2 rounded-[8px] border-0 bg-transparent px-0 text-left text-xs font-medium text-secondary transition-colors hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => ToggleSummary(),
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 items-center gap-2",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.FileText, "size-3.5 shrink-0 pointer-events-none"),
                            new UIText(labels.SummaryShared) { Class = "truncate" },
                        ],
                    },
                    chevronSurface,
                ],
            };
            if (OrderSupport)
            {
                toggleBtn.Class = "flex h-8 w-full cursor-pointer items-center justify-center gap-2 rounded-[8px] bg-transparent text-[13px] font-medium text-secondary hover:text-foreground";
                toggleBtn.Children = [new UIText(labels.SummaryShared), chevronSurface];
            }
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-expanded"] = _isSummaryExpanded ? "true" : "false";
            toggleBtn.Attributes["data-slot"] = "arc-agent-handoff-summary-toggle";

            var bodyItems = new NodeList(2);
            if (!string.IsNullOrEmpty(summary.Issue))
            {
                bodyItems.Add(new UIText(summary.Issue)
                {
                    Class = "text-[13px] leading-5 text-secondary",
                });
            }

            if (summary.Fields.Count > 0)
            {
                var fieldRows = new NodeList(summary.Fields.Count);
                for (int i = 0; i < summary.Fields.Count; i++)
                {
                    var f = summary.Fields[i];
                    fieldRows.Add(new Div
                    {
                        Key = "sf-" + i.ToString(CultureInfo.InvariantCulture),
                        Class = OrderSupport ? "flex items-baseline gap-3 text-xs leading-4" : "flex items-baseline gap-2 text-xs leading-4",
                        Children =
                        [
                            new UIText(f.Label) { Class = OrderSupport ? "w-16 shrink-0 truncate text-muted" : "w-[84px] shrink-0 truncate text-muted" },
                            new UIText(f.Value) { Class = "min-w-0 flex-1 text-foreground" },
                        ],
                    });
                }
                bodyItems.Add(new Div { Class = "flex flex-col gap-1", Children = fieldRows });
            }

            double factor = _summaryDrawerSpring.Value;
            string drawerStyle = FormatSummaryDrawerStyle(factor);
            var drawer = new Div
            {
                Ref = _summaryDrawerRef,
                Style = drawerStyle,
                Class = "overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = OrderSupport ? "flex shrink-0 flex-col gap-3 px-4 pb-4" : "flex flex-col gap-2 py-0.5",
                        Children = bodyItems,
                    },
                ],
            };
            drawer.Attributes["data-slot"] = "arc-agent-handoff-summary-body";
            drawer.Attributes["data-expanded"] = _isSummaryExpanded ? "true" : "false";

            cardChildren.Add(new Div
            {
                Class = OrderSupport ? "flex flex-col" : "flex flex-col border-t border-border-subtle pt-1",
                Children = [toggleBtn, drawer],
            });
        }

        var card = new Div
        {
            Class = OrderSupport ? "flex w-full flex-col overflow-hidden rounded-[14px] border border-border bg-surface"
                : "flex w-full flex-col gap-2 rounded-[14px] border border-border bg-surface-raised px-3.5 py-3",
            Children = cardChildren,
        };
        card.Attributes["data-slot"] = "arc-agent-handoff-summary";
        card.Attributes["data-expanded"] = _isSummaryExpanded ? "true" : "false";
        return card;
    }

    // ------------------------------------------------------------------ Imperative Sync (0 DOM rebuilds when structure unchanged!)

    private void RefreshAll(bool animate)
    {
        var stage = DisplayedStage;
        var labels = EffectiveLabels;
        var summary = DisplayedSummary;

        bool structureChanged = SyncPlanAndEngines(stage, animate);
        SyncHeaderImperative(animate);
        SyncCardTitleImperative(animate);
        SyncComposerImperative();
        SyncSummaryDrawerImperative();
        SyncRootAttributes();
        AnnounceIfNeeded(stage);

        string? cardDetail = ResolveCardDetail(stage, labels);
        string? personKey = ResolvePersonKey(stage);
        int summaryHash = ComputeSummaryHash(summary);

        if (structureChanged
            || _builtStage != stage
            || _builtShowsComposer != DisplayedShowsComposer
            || _builtAllowsCancel != DisplayedAllowsCancel
            || _builtAllowsRetry != DisplayedAllowsRetry
            || _builtHasSummary != (summary is not null)
            || !string.Equals(_builtCardDetail, cardDetail, StringComparison.Ordinal)
            || !string.Equals(_builtPersonKey, personKey, StringComparison.Ordinal)
            || _builtSummaryHash != summaryHash)
        {
            Invalidate();
        }

        if (_pinned)
        {
            PinToEnd();
        }
        UpdateClock();
    }

    private bool SyncPlanAndEngines(AgentHandoffStage stage, bool animate)
    {
        var msgs = ResolveMessages();
        var agentMsgs = ResolveAgentMessages();
        AgentHandoffPlanner.Plan(_plan, stage, msgs, agentMsgs, DisplayedTyping, DisplayedAllowsRequestHuman);

        bool structureChanged = _plan.Count != _builtRowKeys.Count;
        var keep = new HashSet<string>(_plan.Count, StringComparer.Ordinal);
        var motion = EffectiveMotionLevel;
        var labels = EffectiveLabels;

        for (int i = 0; i < _plan.Count; i++)
        {
            var planned = _plan[i];
            keep.Add(planned.Key);
            if (!structureChanged && !string.Equals(_builtRowKeys[i], planned.Key, StringComparison.Ordinal))
            {
                structureChanged = true;
            }

            bool isNew = !_rowMap.ContainsKey(planned.Key);
            var runtime = EnsureRowRuntime(planned);

            // Detect sender change on an existing message ID -> rebuild row
            if (!isNew && planned.Kind == AgentHandoffRowKind.Message
                && runtime.Planned.Message is { } prevMsg
                && planned.Message is { } nextMsg
                && prevMsg.From != nextMsg.From)
            {
                structureChanged = true;
            }

            runtime.Planned = planned;
            SyncRowRuntimeEngines(runtime, planned, labels, motion, isNew && _rowsBuiltOnce && animate);
        }

        // Prune removed rows
        if (_rowMap.Count > keep.Count)
        {
            List<string>? dead = null;
            foreach (var k in _rowMap.Keys)
            {
                if (!keep.Contains(k))
                {
                    dead ??= new List<string>(4);
                    dead.Add(k);
                }
            }
            if (dead is not null)
            {
                for (int i = 0; i < dead.Count; i++) _rowMap.Remove(dead[i]);
            }
        }

        return structureChanged;
    }

    private RowRuntime EnsureRowRuntime(AgentHandoffPlannedRow planned)
    {
        if (_rowMap.TryGetValue(planned.Key, out var existing))
        {
            return existing;
        }

        var rt = new RowRuntime
        {
            Key = planned.Key,
            Kind = planned.Kind,
            Planned = planned,
        };
        rt.PaintGutter = ctx => rt.GutterEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            ArcThemeManager.PeekTokens(),
            IsDark,
            EffectiveMotionLevel,
            _icons);

        if (planned.Kind == AgentHandoffRowKind.Message)
        {
            rt.StreamEngine = new AgentHandoffStreamTextEngine();
            rt.MeasureStream = ctx => rt.StreamEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, BubbleTextColor(rt.Planned.Message?.From ?? AgentHandoffSender.Assistant));
            rt.PaintStream = ctx => rt.StreamEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), BubbleTextColor(rt.Planned.Message?.From ?? AgentHandoffSender.Assistant));
        }
        else if (planned.Kind is AgentHandoffRowKind.AssistantTyping or AgentHandoffRowKind.LateAssistantTyping or AgentHandoffRowKind.AgentTyping)
        {
            rt.TypingEngine = new AgentHandoffTypingEngine { IsAgent = planned.Kind == AgentHandoffRowKind.AgentTyping };
            rt.MeasureTyping = ctx => rt.TypingEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, ArcThemeManager.PeekTokens());
            rt.PaintTyping = ctx => rt.TypingEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        }

        _rowMap[planned.Key] = rt;
        return rt;
    }

    private void SyncRowRuntimeEngines(
        RowRuntime rt,
        AgentHandoffPlannedRow planned,
        AgentHandoffLabels labels,
        ArcMotionLevel motion,
        bool fadeIn)
    {
        var g = rt.GutterEngine;
        g.Simple = OrderSupport;
        bool wasTravelling = g.IsTravelling;
        g.LineAbove = planned.LineAbove;
        g.LineBelow = planned.LineBelow;
        g.IsCard = planned.Kind == AgentHandoffRowKind.Card;
        g.IsPending = planned.IsPending;
        g.IsTravelling = planned.IsTravelling;
        g.HasMarker = planned.IsMarker;

        if (planned.IsTravelling && !wasTravelling)
        {
            g.ResetTravel();
        }

        switch (planned.Kind)
        {
            case AgentHandoffRowKind.AssistantStep:
                g.IsPersonMarker = false;
                g.MarkerGlyph = _assistantMark ?? ArcIcons.Sparkles;
                g.ExplicitGlyphColor = _assistantMarkColor;
                g.IsAccentMarker = true;
                g.IsSuccessMarker = false;
                break;

            case AgentHandoffRowKind.Card:
                g.IsPersonMarker = false;
                g.MarkerGlyph = _providerMark ?? ArcIcons.Inbox;
                g.ExplicitGlyphColor = _providerMarkColor;
                g.IsAccentMarker = false;
                g.IsSuccessMarker = false;
                break;

            case AgentHandoffRowKind.JoinStep:
                g.IsPersonMarker = true;
                g.PersonName = AgentFullName;
                g.IsAccentMarker = false;
                g.IsSuccessMarker = false;
                break;

            case AgentHandoffRowKind.ResolvedStep:
                g.IsPersonMarker = false;
                g.MarkerGlyph = OrderSupport ? ArcIcons.Check : ArcIcons.CircleCheck;
                g.ExplicitGlyphColor = null;
                g.IsAccentMarker = false;
                g.IsSuccessMarker = true;
                break;
        }

        (rt.GutterSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (rt.StreamEngine is { } stream && planned.Message is { } msg)
        {
            stream.MessageSize = OrderSupport ? 13f : AgentHandoffTokens.MessageFontSize;
            string prevShown = stream.Shown;
            stream.Show(msg.Text, fade: msg.IsStreaming, motion);
            if (!string.Equals(prevShown, stream.Shown, StringComparison.Ordinal))
            {
                if (rt.StreamSurfaceRef.Current is DrawingSurfaceElement sel)
                {
                    sel.InvalidateLayout();
                    sel.InvalidatePaint();
                }
                if (rt.BubbleWrapRef.Current is { } bw)
                {
                    bw.SetAttributeOverride("aria-label", msg.Text);
                }
            }
        }

        if (rt.TypingEngine is { } typing)
        {
            typing.IsAgent = planned.Kind == AgentHandoffRowKind.AgentTyping;
            typing.Text = typing.IsAgent ? labels.IsTyping(AgentFirstName) : labels.Thinking;
            if (rt.TypingSurfaceRef.Current is DrawingSurfaceElement tel)
            {
                tel.SetAttributeOverride("aria-label", typing.Text);
                tel.InvalidateLayout();
                tel.InvalidatePaint();
            }
        }

        if (fadeIn && motion == ArcMotionLevel.Full)
        {
            rt.FadeElapsed = 0.0;
            rt.IsFading = true;
        }
    }

    private Color BubbleTextColor(AgentHandoffSender sender)
    {
        var tokens = ArcThemeManager.PeekTokens();
        return sender == AgentHandoffSender.Customer ? tokens.AccentForeground : tokens.Foreground;
    }

    private void SyncHeaderEngineOnly(AgentHandoffStage stage, bool animate)
    {
        var labels = EffectiveLabels;
        var (kind, text) = DisplayedStatus;
        bool isPerson = stage is AgentHandoffStage.Connected or AgentHandoffStage.Resolved;
        string title = _titleProp ?? labels.Title;
        _headerEngine.Branded = OrderSupport;
        _headerEngine.Sync(
            title,
            _subtitleProp,
            isPerson,
            AgentFullName,
            _assistantMark ?? ArcIcons.Sparkles,
            _assistantMarkColor,
            kind,
            text,
            _isCompact,
            EffectiveMotionLevel,
            animate);
    }

    private void SyncHeaderImperative(bool animate)
    {
        SyncHeaderEngineOnly(DisplayedStage, animate);
        if (_headerSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidateLayout();
            el.InvalidatePaint();
        }
        UpdateClock();
    }

    private void SyncHeaderAndMarkersImperative()
    {
        SyncHeaderImperative(animate: false);
        foreach (var rt in _rowMap.Values)
        {
            SyncRowRuntimeEngines(rt, rt.Planned, EffectiveLabels, EffectiveMotionLevel, fadeIn: false);
        }
    }

    private void SyncCardTitleEngineOnly(AgentHandoffStage stage, bool animate)
    {
        var labels = EffectiveLabels;
        var (kind, title) = stage switch
        {
            AgentHandoffStage.Transferring => (AgentHandoffStatusKind.Transferring, labels.CardTransferring),
            AgentHandoffStage.Connected => (AgentHandoffStatusKind.Connected, labels.CardConnected(AgentFirstName, _providerName)),
            AgentHandoffStage.Resolved => (AgentHandoffStatusKind.Resolved, labels.CardResolved(AgentFirstName)),
            _ => (AgentHandoffStatusKind.Unavailable, labels.CardUnavailable),
        };
        _cardTitleEngine.Simple = OrderSupport;
        if (OrderSupport && stage is AgentHandoffStage.Connected or AgentHandoffStage.Resolved)
        {
            kind = AgentHandoffStatusKind.Resolved;
            title = labels.CardConnected(AgentFullName, _providerName);
        }
        _cardTitleEngine.SetTitle(kind, title, EffectiveMotionLevel, animate);
    }

    private void SyncCardTitleImperative(bool animate)
    {
        SyncCardTitleEngineOnly(DisplayedStage, animate);
        (_cardTitleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SetSummaryExpanded(bool expanded, bool animate)
    {
        _isSummaryExpanded = expanded;
        var motion = EffectiveMotionLevel;
        _chevronEngine.SetExpanded(expanded, motion, animate);
        _summaryDrawerSpring.AnimateTo(expanded ? 1.0 : 0.0, AgentHandoffMotion.ThreadSpring, animate && motion == ArcMotionLevel.Full, restDelta: 0.005);

        SyncSummaryDrawerImperative();
        OnSummaryExpandedChanged?.Invoke(expanded);
        UpdateClock();
    }

    private void SyncSummaryDrawerImperative()
    {
        var labels = EffectiveLabels;
        if (_summaryToggleRef.Current is { } toggleEl)
        {
            toggleEl.SetAttributeOverride("aria-expanded", _isSummaryExpanded ? "true" : "false");
            toggleEl.SetAttributeOverride("aria-label", labels.SummaryShared + ", " + (_isSummaryExpanded ? labels.HideSummary : labels.ShowSummary));
        }
        (_summaryChevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ApplySummaryDrawerStyle();
    }

    private void ApplySummaryDrawerStyle()
    {
        if (_summaryDrawerRef.Current is not { } drawerEl) return;
        double f = Math.Clamp(_summaryDrawerSpring.Value, 0.0, 1.0);
        drawerEl.SetAttributeOverride("data-expanded", _isSummaryExpanded ? "true" : "false");
        if (f <= 0.004)
        {
            drawerEl.SetStyleOverride("display", "none");
            drawerEl.SetStyleOverride("max-height", "0px");
            drawerEl.SetStyleOverride("opacity", "0");
        }
        else if (f >= 0.996 && !_summaryDrawerSpring.IsAnimating)
        {
            drawerEl.SetStyleOverride("display", "block");
            drawerEl.SetStyleOverride("max-height", "600px");
            drawerEl.SetStyleOverride("opacity", "1");
        }
        else
        {
            drawerEl.SetStyleOverride("display", "block");
            // Use the content's actual height so the drawer moves throughout the spring,
            // including when narrow summary fields wrap onto an extra line.
            double height = OrderSupport && drawerEl.Children.Count > 0 && drawerEl.Children[0].BoundingRect.Height is > 0 and var measured
                ? measured : 360;
            drawerEl.SetStyleOverride("max-height", FormattableString.Invariant($"{f * height:0.##}px"));
            drawerEl.SetStyleOverride("opacity", FormattableString.Invariant($"{f:0.###}"));
        }
    }

    private static string FormatSummaryDrawerStyle(double factor)
    {
        double f = Math.Clamp(factor, 0.0, 1.0);
        if (f <= 0.004) return "display:none;max-height:0px;opacity:0;";
        if (f >= 0.996) return "display:block;max-height:600px;opacity:1;";
        return FormattableString.Invariant($"display:block;max-height:{f * 360.0:0.##}px;opacity:{f:0.###};");
    }

    private void SyncComposerImperative()
    {
        var labels = EffectiveLabels;
        if (_inputRef.Current is { } inp)
        {
            inp.SetAttributeOverride("placeholder", DisplayedPlaceholder);
            inp.SetAttributeOverride("aria-label", labels.Composer);
        }
        if (_sendBtnRef.Current is { } sendEl)
        {
            bool empty = string.IsNullOrWhiteSpace(_draft);
            sendEl.SetAttributeOverride("aria-label", labels.Send);
            sendEl.SetAttributeOverride("disabled", empty ? "true" : null);
            sendEl.SetStyleOverride("opacity", empty ? (OrderSupport ? "0.52" : "0.4") : "1");
        }
    }

    private void SyncRootAttributes()
    {
        if (_rootRef.Current is not { } root) return;
        root.SetAttributeOverride("data-stage", StageAttribute(DisplayedStage));
        root.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
        root.SetAttributeOverride("data-simulated", IsSimulated ? "true" : "false");
        root.SetAttributeOverride("data-motion", MotionAttribute(EffectiveMotionLevel));
    }

    private void AnnounceIfNeeded(AgentHandoffStage stage)
    {
        if (_pendingAnnouncement is { } pending)
        {
            _pendingAnnouncement = null;
            EmitAnnouncement(pending);
        }

        if (_announcedStage is null)
        {
            _announcedStage = stage;
        }
        else if (_announcedStage != stage)
        {
            _announcedStage = stage;
            var labels = EffectiveLabels;
            EmitAnnouncement(stage switch
            {
                AgentHandoffStage.Transferring => labels.AnnounceTransferring,
                AgentHandoffStage.Connected => labels.AnnounceConnected(AgentFullName),
                AgentHandoffStage.Resolved => labels.AnnounceResolved,
                AgentHandoffStage.Unavailable => labels.AnnounceUnavailable,
                _ => labels.AnnounceAssistant,
            });
        }

        string? notice = IsSimulated ? _attachedSimulation?.Notice : _noticeProp;
        if (!string.Equals(notice, _announcedNotice, StringComparison.Ordinal))
        {
            _announcedNotice = notice;
            if (!string.IsNullOrEmpty(notice))
            {
                EmitAnnouncement(notice!);
            }
        }
    }

    private void EmitAnnouncement(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        if (_liveRef.Current is { } liveEl)
        {
            liveEl.SetAttributeOverride("data-announcement", text);
        }
    }

    // ------------------------------------------------------------------ Responsive Compact Breakpoint (0 DOM rebuilds)

    private void UpdateCardWidth(float width)
    {
        if (!(width > 0f)) return;
        _lastCardWidth = width;
        bool nextCompact = width < CompactWidth;
        if (nextCompact == _isCompact) return;

        _isCompact = nextCompact;
        SyncHeaderImperative(animate: false);
        SyncRootAttributes();

        if (_rowsWrapRef.Current is { } rowsEl)
        {
            rowsEl.SetStyleOverride("padding-left", _isCompact ? "10px" : OrderSupport ? "14px" : "16px");
            rowsEl.SetStyleOverride("padding-right", OrderSupport ? (_isCompact ? "16px" : "20px") : _isCompact ? "10px" : "16px");
            rowsEl.SetStyleOverride("padding-top", OrderSupport ? (_isCompact ? "16px" : "20px") : _isCompact ? "12px" : "16px");
            rowsEl.SetStyleOverride("padding-bottom", OrderSupport ? (_isCompact ? "16px" : "20px") : _isCompact ? "6px" : "8px");
        }
        if (_replayRef.Current is { } replay)
        {
            replay.SetStyleOverride("right", _isCompact ? "8px" : "12px");
            replay.SetStyleOverride("width", _isCompact ? "32px" : "40px");
        }
        if (_composerWrapRef.Current is { } compEl)
        {
            compEl.SetStyleOverride("padding", OrderSupport ? "4px" : _isCompact ? "10px" : "12px");
        }
        string maxW = BubbleWidth;
        foreach (var rt in _rowMap.Values)
        {
            if (rt.BubbleWrapRef.Current is { } bw)
            {
                bw.SetStyleOverride("max-width", maxW);
            }
            if (rt.StreamSurfaceRef.Current is DrawingSurfaceElement sel)
            {
                sel.InvalidateLayout();
                sel.InvalidatePaint();
            }
        }
    }

    // ------------------------------------------------------------------ Thread Scroll Pinning & Keyboard Navigation

    private void OnThreadScrolled(ScrollEvent e)
    {
        double max = _scrollController.MaxOffset.Y;
        double offset = _scrollController.OffsetY;
        if (!(Math.Abs(offset - _ownScrollOffset) < 0.5))
        {
            _pinned = max - offset < 24.0;
        }
    }

    private void PinToEnd()
    {
        double max = _scrollController.MaxOffset.Y;
        if (max <= 0.0) return;
        _ownScrollOffset = max;
        _scrollController.JumpTo(_scrollController.OffsetX, max);
    }

    private void OnThreadKeyDown(KeyEvent e)
    {
        double offset = _scrollController.OffsetY;
        double max = _scrollController.MaxOffset.Y;
        double page = Math.Max(40.0, _scrollController.ViewportSize.Height * 0.85);
        double? target = e.Key switch
        {
            "ArrowUp" => offset - 40.0,
            "ArrowDown" => offset + 40.0,
            "PageUp" => offset - page,
            "PageDown" => offset + page,
            "Home" => 0.0,
            "End" => max,
            _ => null,
        };
        if (target is not { } y) return;
        e.PreventDefault();
        double clamped = Math.Clamp(y, 0.0, max);
        _pinned = max - clamped < 24.0;
        _scrollController.JumpTo(_scrollController.OffsetX, clamped);
    }

    private void OnInputKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) && e.Modifiers == KeyModifiers.None)
        {
            e.PreventDefault();
            SendComposer();
        }
    }

    // ------------------------------------------------------------------ Paint Callbacks

    private void PaintHeaderSurface(DrawingSurfacePaintContext ctx)
        => _headerEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), IsDark, EffectiveMotionLevel, _icons);

    private void PaintCardTitleSurface(DrawingSurfacePaintContext ctx)
        => _cardTitleEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel, _icons);

    private void PaintChevronSurface(DrawingSurfacePaintContext ctx)
        => _chevronEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons);

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 idle timers!)

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        if (_attachedSimulation is { HasPendingWork: true }) return true;

        var motion = EffectiveMotionLevel;
        if (_headerEngine.IsAnimating(motion)) return true;
        if (_cardTitleEngine.IsAnimating(motion)) return true;
        if (_chevronEngine.IsAnimating) return true;
        if (_summaryDrawerSpring.IsAnimating) return true;
        if (_threadHeightSpring.IsAnimating) return true;

        foreach (var rt in _rowMap.Values)
        {
            if (rt.IsFading
                || rt.GutterEngine.IsAnimating(motion)
                || (rt.StreamEngine is { IsAnimating: true })
                || (rt.TypingEngine is { } te && te.IsAnimating(motion)))
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateClock()
    {
        if (!NeedsClock())
        {
            StopClock();
            return;
        }
        if (_frameTimer is not null) return;
        if (Root?.Clock is not { } clock) return;

        _lastClock = clock.Now;
        _hasClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && IsSimulated && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        // The fixed Transferring example also paints a looping travel beam.
        // An actual handoff has its own deadline, independent of this paint loop.
        if (DemoViewport.Enabled &&
            (_attachedSimulation is not null || _stageProp == AgentHandoffStage.Transferring) &&
            !_summaryDrawerSpring.IsAnimating && !_threadHeightSpring.IsAnimating &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        if (_attachedSimulation is { HasPendingWork: true } sim)
        {
            sim.Advance(dt);
        }

        StepEngines(dt, EffectiveMotionLevel);
        // A newly laid-out row changes the scroll extent after the original change notification.
        if (_pinned && _scrollController.MaxOffset.Y - _scrollController.OffsetY > .5)
            PinToEnd();

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            if (_frameTimer is null)
            {
                _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StepEngines(double dt, ArcMotionLevel motion)
    {
        if (_headerEngine.Step(dt, motion))
        {
            (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_cardTitleEngine.Step(dt, motion))
        {
            (_cardTitleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_chevronEngine.Step(dt))
        {
            (_summaryChevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_summaryDrawerSpring.Step(dt))
        {
            ApplySummaryDrawerStyle();
        }
        _threadHeightSpring.Step(dt);

        foreach (var rt in _rowMap.Values)
        {
            if (rt.GutterEngine.Step(dt, motion))
            {
                (rt.GutterSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (rt.StreamEngine is { } stream && stream.Step(dt, motion))
            {
                (rt.StreamSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (rt.TypingEngine is { } typing && typing.Step(dt, motion))
            {
                (rt.TypingSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
            if (rt.IsFading)
            {
                rt.FadeElapsed += dt;
                if (rt.FadeElapsed >= AgentHandoffMotion.RowFadeSec || motion != ArcMotionLevel.Full)
                {
                    rt.FadeElapsed = AgentHandoffMotion.RowFadeSec;
                    rt.IsFading = false;
                    rt.RowRef.Current?.SetStyleOverride("opacity", "1");
                }
                else
                {
                    float op = (float)AgentHandoffTokens.StandardEase(rt.FadeElapsed / AgentHandoffMotion.RowFadeSec);
                    rt.RowRef.Current?.SetStyleOverride("opacity", FormattableString.Invariant($"{op:0.###}"));
                }
            }
        }
    }

    private void OnThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        _icons.Clear();
        if (_attachedSimulation is not null)
        {
            _attachedSimulation.IsReduced = EffectiveMotionLevel != ArcMotionLevel.Full;
        }
        OnMotionLevelChanged();
        (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_cardTitleSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_summaryChevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        foreach (var rt in _rowMap.Values)
        {
            (rt.GutterSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (rt.StreamSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            (rt.TypingSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnMotionLevelChanged()
    {
        var motion = EffectiveMotionLevel;
        if (_attachedSimulation is not null)
        {
            _attachedSimulation.IsReduced = motion != ArcMotionLevel.Full;
        }
        if (motion == ArcMotionLevel.Off)
        {
            _headerEngine.Snap();
            _cardTitleEngine.Snap();
            _chevronEngine.Snap();
            _summaryDrawerSpring.Jump(_isSummaryExpanded ? 1.0 : 0.0);
            ApplySummaryDrawerStyle();
            foreach (var rt in _rowMap.Values)
            {
                rt.StreamEngine?.Snap();
                if (rt.IsFading)
                {
                    rt.IsFading = false;
                    rt.FadeElapsed = AgentHandoffMotion.RowFadeSec;
                    rt.RowRef.Current?.SetStyleOverride("opacity", "1");
                }
            }
        }
        SyncRootAttributes();
        UpdateClock();
    }

    // ------------------------------------------------------------------ Helpers

    private string? ResolveCardDetail(AgentHandoffStage stage, AgentHandoffLabels labels) => stage switch
    {
        AgentHandoffStage.Transferring => string.IsNullOrEmpty(_replyEstimate)
            ? null
            : _replyEstimate!.StartsWith("Usually", StringComparison.OrdinalIgnoreCase)
              || _replyEstimate.StartsWith("Typical", StringComparison.OrdinalIgnoreCase)
                ? _replyEstimate
                : labels.TypicalReply(_replyEstimate),
        AgentHandoffStage.Connected or AgentHandoffStage.Resolved => labels.ViaProvider(_providerName),
        AgentHandoffStage.Unavailable => labels.UnavailableHint,
        _ => null,
    };

    private string? ResolvePersonKey(AgentHandoffStage stage)
    {
        if (stage is not (AgentHandoffStage.Connected or AgentHandoffStage.Resolved)) return null;
        var a = DisplayedAgent;
        return AgentFullName + "|" + (a?.Role ?? string.Empty) + "|" + (a?.JoinedAt ?? string.Empty);
    }

    private static string? JoinMeta(AgentHandoffAgent? agent)
    {
        if (agent is null) return null;
        string? role = string.IsNullOrEmpty(agent.Role) ? null : agent.Role;
        string? time = string.IsNullOrEmpty(agent.JoinedAt) ? null : agent.JoinedAt;
        return role is not null && time is not null ? role + " \u00B7 " + time : role ?? time;
    }

    private static int ComputeSummaryHash(AgentHandoffSummary? summary)
    {
        if (summary is null) return 0;
        var hc = new HashCode();
        hc.Add(summary.Issue, StringComparer.Ordinal);
        hc.Add(summary.Fields.Count);
        for (int i = 0; i < summary.Fields.Count; i++)
        {
            hc.Add(summary.Fields[i].Label, StringComparer.Ordinal);
            hc.Add(summary.Fields[i].Value, StringComparer.Ordinal);
        }
        return hc.ToHashCode();
    }

    private static string StageAttribute(AgentHandoffStage stage) => stage switch
    {
        AgentHandoffStage.Assistant => "assistant",
        AgentHandoffStage.Transferring => "transferring",
        AgentHandoffStage.Connected => "connected",
        AgentHandoffStage.Resolved => "resolved",
        AgentHandoffStage.Unavailable => "unavailable",
        _ => "assistant",
    };

    private static string MotionAttribute(ArcMotionLevel level) => level switch
    {
        ArcMotionLevel.Full => "full",
        ArcMotionLevel.Reduced => "reduced",
        _ => "off",
    };
}
