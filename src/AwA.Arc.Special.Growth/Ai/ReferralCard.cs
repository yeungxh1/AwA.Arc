using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// SaaS give-and-get referral reward card (1:1 fidelity rebuild of official <c>TKCode.Arc.ReferralCard</c>
/// with extreme performance: retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/>
/// loop, strictly 0 per-frame DOM rebuilds, and 0 idle timers when settled or unmounted).
/// </summary>
public sealed partial class ReferralCard : Component
{
    private static readonly ReferralShareChannel[] s_channels =
        [ReferralShareChannel.Post, ReferralShareChannel.Network, ReferralShareChannel.Email];

    private static readonly ReferralMilestone s_defaultMilestone =
        new(5, "3 months free Pro", "Applied automatically to your next invoice");

    private sealed class RuntimeState
    {
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element>[] ShareSurfaceRefs = [new(), new(), new()];
        public readonly Ref<Element> EmailFrameRef = new();
        public readonly Ref<Element> ChipSurfaceRef = new();
        public readonly Ref<Element> EmailInputRef = new();
        public readonly Ref<Element> SendBtnRef = new();
        public readonly Ref<Element> SendSurfaceRef = new();
        public readonly Ref<Element> HintSurfaceRef = new();
        public readonly Ref<Element> FunnelSurfaceRef = new();
        public readonly Ref<Element> MilestoneSurfaceRef = new();
        public readonly Ref<Element> ListSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly ReferralGlyphCache Glyphs = new();
        public readonly ReferralCopyMorphEngine CopyEngine = new();
        public readonly ReferralShareButtonEngine[] ShareEngines =
        [
            new(ReferralShareChannel.Post),
            new(ReferralShareChannel.Network),
            new(ReferralShareChannel.Email),
        ];
        public readonly ReferralSendButtonEngine SendEngine = new();
        public readonly ReferralChipStripEngine ChipEngine = new();
        public readonly ReferralHintEngine HintEngine = new();
        public readonly ReferralFunnelEngine FunnelEngine = new();
        public readonly ReferralMilestoneEngine MilestoneEngine = new();
        public readonly ReferralListEngine ListEngine = new();

        public readonly List<ReferralEntry> Items = new(16);
        public readonly List<ReferralChipItem> Chips = new(12);
        public readonly List<PendingStageStep> PendingStages = new(4);

        // Cached DrawingSurface delegates (zero spurious repaints on parent rebuild!)
        public Action<DrawingSurfacePaintContext> PaintCopy = null!;
        public readonly Action<DrawingSurfacePaintContext>[] PaintShare = new Action<DrawingSurfacePaintContext>[3];
        public Action<DrawingSurfacePaintContext> PaintChip = null!;
        public Func<DrawingSurfaceMeasureContext, Size> MeasureChip = null!;
        public Action<DrawingSurfacePaintContext> PaintSend = null!;
        public Action<DrawingSurfacePaintContext> PaintHint = null!;
        public Action<DrawingSurfacePaintContext> PaintFunnel = null!;
        public Action<DrawingSurfacePaintContext> PaintMilestone = null!;
        public Action<DrawingSurfacePaintContext> PaintList = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.PaintCopy = ctx => rt.CopyEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, rt.Glyphs);
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            rt.PaintShare[i] = ctx => rt.ShareEngines[idx].Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, rt.Glyphs);
        }
        rt.PaintChip = ctx => rt.ChipEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), rt.Chips, CurrentTokens, rt.Glyphs);
        rt.MeasureChip = ctx => rt.ChipEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, rt.Chips);
        rt.PaintSend = ctx => rt.SendEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens);
        rt.PaintHint = ctx => rt.HintEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, rt.Glyphs, EffectiveMotionLevel);
        rt.PaintFunnel = ctx => rt.FunnelEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens);
        rt.PaintMilestone = ctx => rt.MilestoneEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, rt.Glyphs, EffectiveMotionLevel);
        rt.PaintList = ctx => rt.ListEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, rt.Glyphs, EffectiveMotionLevel);
        return rt;
    }

    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element>[] _shareSurfaceRefs => Rt.ShareSurfaceRefs;
    private Ref<Element> _emailFrameRef => Rt.EmailFrameRef;
    private Ref<Element> _chipSurfaceRef => Rt.ChipSurfaceRef;
    private Ref<Element> _emailInputRef => Rt.EmailInputRef;
    private Ref<Element> _sendBtnRef => Rt.SendBtnRef;
    private Ref<Element> _sendSurfaceRef => Rt.SendSurfaceRef;
    private Ref<Element> _hintSurfaceRef => Rt.HintSurfaceRef;
    private Ref<Element> _funnelSurfaceRef => Rt.FunnelSurfaceRef;
    private Ref<Element> _milestoneSurfaceRef => Rt.MilestoneSurfaceRef;
    private Ref<Element> _listSurfaceRef => Rt.ListSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private ReferralGlyphCache _glyphs => Rt.Glyphs;
    private ReferralCopyMorphEngine _copyEngine => Rt.CopyEngine;
    private ReferralShareButtonEngine[] _shareEngines => Rt.ShareEngines;
    private ReferralSendButtonEngine _sendEngine => Rt.SendEngine;
    private ReferralChipStripEngine _chipEngine => Rt.ChipEngine;
    private ReferralHintEngine _hintEngine => Rt.HintEngine;
    private ReferralFunnelEngine _funnelEngine => Rt.FunnelEngine;
    private ReferralMilestoneEngine _milestoneEngine => Rt.MilestoneEngine;
    private ReferralListEngine _listEngine => Rt.ListEngine;

    private List<ReferralEntry> _items => Rt.Items;
    private List<ReferralChipItem> _chips => Rt.Chips;
    private string _emailDraft = string.Empty;
    private bool _itemsReady;
    private bool _sending;
    private int? _shownPaid;
    private bool _milestoneFired;
    private string? _lastAnnouncement;
    private int _localIds;
    private int _buildCount;
    private bool _mounted;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Single UIClock loop & deterministic simulation schedulers
    private IDisposable? _frameHandle;
    private DemoViewport? _viewport;
    private TimeSpan? _lastFrameTime;
    private Action? _stepFrameAction;
    private bool _inFrame;
    private CancellationTokenSource? _sendCts;

    private sealed class PendingStageStep
    {
        public string Id = string.Empty;
        public ReferralStage NextStage;
        public double RemainingSeconds;
    }

    private sealed class PendingSimulatedSend
    {
        public List<string> Emails = [];
        public double RemainingSeconds;
        public TaskCompletionSource Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private List<PendingStageStep> _pendingStages => Rt.PendingStages;
    private PendingSimulatedSend? _pendingSimSend;
    private int _simBeatIndex;
    private double _simBeatRemaining;
    private bool _simProgramRunning;
    private bool _simProgramStarted;

    // Backing fields for properties with default values
    private string _inviteLink = "https://arc.app/r/maya-84k2";
    private ReferralCardSimulation? _simulation;
    private bool _simulationExplicit;
    private ReferralCardSimulation? _defaultSimulation;
    private int _reward = 20;
    private int _maxInvites = 10;

    private ReferralCardSimulation? EffectiveSimulation =>
        _simulationExplicit ? _simulation : (_defaultSimulation ??= ReferralCardSimulation.CreateDefault());

    protected override bool PropsEqual(Component other)
    {
        if (other is not ReferralCard o) return false;
        return _northwind == o._northwind
            && string.Equals(Title, o.Title, StringComparison.Ordinal)
            && string.Equals(Description, o.Description, StringComparison.Ordinal)
            && string.Equals(_inviteLink, o._inviteLink, StringComparison.Ordinal)
            && ReferenceEquals(Referrals, o.Referrals)
            && Equals(Milestone, o.Milestone)
            && Equals(OnCopyLink, o.OnCopyLink)
            && Equals(OnShare, o.OnShare)
            && Equals(OnInvite, o.OnInvite)
            && Equals(OnMilestoneReached, o.OnMilestoneReached)
            && _reward == o._reward
            && string.Equals(Currency, o.Currency, StringComparison.Ordinal)
            && string.Equals(ShareMessage, o.ShareMessage, StringComparison.Ordinal)
            && string.Equals(EmailSubject, o.EmailSubject, StringComparison.Ordinal)
            && string.Equals(PostShareUrlFormat, o.PostShareUrlFormat, StringComparison.Ordinal)
            && string.Equals(NetworkShareUrlFormat, o.NetworkShareUrlFormat, StringComparison.Ordinal)
            && _maxInvites == o._maxInvites
            && Simulate == o.Simulate
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || ReferralCardSimulation.ContentEquals(_simulation, o._simulation))
            && Equals(InviteHandler, o.InviteHandler)
            && ReferenceEquals(_labelsOverride, o._labelsOverride)
            && ShowMilestone == o.ShowMilestone
            && MotionLevelOverride == o.MotionLevelOverride
            && Equals(OnShareRequested, o.OnShareRequested)
            && Equals(OnInvitesSent, o.OnInvitesSent)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (ReferralCard)other;
        _northwind = o._northwind;
        Title = o.Title;
        Description = o.Description;
        _inviteLink = o._inviteLink;
        Referrals = o.Referrals;
        Milestone = o.Milestone;
        OnCopyLink = o.OnCopyLink;
        OnShare = o.OnShare;
        OnInvite = o.OnInvite;
        OnMilestoneReached = o.OnMilestoneReached;
        _reward = o._reward;
        Currency = o.Currency;
        ShareMessage = o.ShareMessage;
        EmailSubject = o.EmailSubject;
        PostShareUrlFormat = o.PostShareUrlFormat;
        NetworkShareUrlFormat = o.NetworkShareUrlFormat;
        _maxInvites = o._maxInvites;
        Simulate = o.Simulate;
        _simulation = o._simulation;
        _simulationExplicit = o._simulationExplicit;
        InviteHandler = o.InviteHandler;
        _labelsOverride = o._labelsOverride;
        ShowMilestone = o.ShowMilestone;
        MotionLevelOverride = o.MotionLevelOverride;
        OnShareRequested = o.OnShareRequested;
        OnInvitesSent = o.OnInvitesSent;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Backward-compatible public API ----

    /// <summary>Heading text. When null, computed from <see cref="Reward"/> and <see cref="Labels"/> ("Give $20, get $20").</summary>
    public string? Title { get; set; }

    /// <summary>Subtitle under the heading. When null, computed from <see cref="Reward"/> and <see cref="Labels"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Shareable invite URL. The domain renders muted and the code in full foreground color.</summary>
    public string InviteLink
    {
        get => _inviteLink;
        set => _inviteLink = value ?? string.Empty;
    }

    /// <summary>Alias for <see cref="InviteLink"/> matching official <c>TKCode.Arc.ReferralCard.Link</c>.</summary>
    public string Link
    {
        get => _inviteLink;
        set => _inviteLink = value ?? string.Empty;
    }

    /// <summary>Explicit referrals list (newest first). When null, shows <see cref="Simulation"/> or empty state.</summary>
    public IReadOnlyList<ReferralEntry>? Referrals { get; set; }

    /// <summary>Bonus milestone unlocked after reaching a target count of earned referrals.</summary>
    public ReferralMilestone? Milestone { get; set; }

    /// <summary>Invoked when the user copies the invite link.</summary>
    public Action<string>? OnCopyLink { get; set; }

    /// <summary>Invoked when a share channel button is clicked.</summary>
    public Action<ReferralShareChannel, string>? OnShare { get; set; }

    /// <summary>Invoked for each email address sent via the invite composer.</summary>
    public Action<string>? OnInvite { get; set; }

    /// <summary>Invoked once when earned referrals cross the milestone goal.</summary>
    public Action<ReferralMilestone>? OnMilestoneReached { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- 1:1 TKCode.Arc ReferralCard extensions ----

    /// <summary>Credit each side earns in whole currency units (default 20 → "$20"). Set 0 to omit amounts.</summary>
    public int Reward
    {
        get => _reward;
        set => _reward = Math.Max(0, value);
    }

    /// <summary>ISO 4217 currency code used to format <see cref="Reward"/> and earned totals (default "USD").</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>Optional message accompanying the link in share channels.</summary>
    public string? ShareMessage { get; set; }

    /// <summary>Optional email subject when sharing via <see cref="ReferralShareChannel.Email"/>.</summary>
    public string? EmailSubject { get; set; }

    /// <summary>URL template for <see cref="ReferralShareChannel.Post"/> supporting <c>{url}</c> and <c>{text}</c>.</summary>
    public string? PostShareUrlFormat { get; set; }

    /// <summary>URL template for <see cref="ReferralShareChannel.Network"/> supporting <c>{url}</c> and <c>{text}</c>.</summary>
    public string? NetworkShareUrlFormat { get; set; }

    /// <summary>Maximum number of email chips allowed in a single invite batch (default 10).</summary>
    public int MaxInvites
    {
        get => _maxInvites;
        set => _maxInvites = Math.Max(1, value);
    }

    /// <summary>Whether to play simulation beats and advance simulated sends through funnel stages. Null defaults to true when using <see cref="Simulation"/>.</summary>
    public bool? Simulate { get; set; }

    /// <summary>Simulation program shown while <see cref="Referrals"/> is null. Set explicitly to null for an empty card.</summary>
    public ReferralCardSimulation? Simulation
    {
        get => EffectiveSimulation;
        set
        {
            _simulation = value;
            _simulationExplicit = true;
        }
    }

    /// <summary>Async invite handler. When null, sends are simulated on the <see cref="UIClock"/>.</summary>
    public Func<IReadOnlyList<string>, CancellationToken, Task>? InviteHandler { get; set; }

    /// <summary>Localized strings and screen-reader announcements; null uses the active localization catalogs.</summary>
    private ReferralCardLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ReferralCardLabels Labels
    {
        get => _labelsOverride ?? ReferralCardLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Shows or hides the milestone bar section (default true).</summary>
    public bool ShowMilestone { get; set; } = true;

    /// <summary>Optional per-instance motion level override (<see cref="ArcMotionLevel.Full"/>, <see cref="ArcMotionLevel.Reduced"/>, or <see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Raised when a share button is clicked with a ready URL; set <see cref="ReferralShareEventArgs.Handled"/> to mark as handled.</summary>
    public Action<ReferralShareEventArgs>? OnShareRequested { get; set; }

    /// <summary>Raised after an invite batch is sent (or simulated).</summary>
    public Action<ReferralInvitesEventArgs>? OnInvitesSent { get; set; }

    /// <summary>Invoked once mounted with this component instance.</summary>
    public Action<ReferralCard>? OnReady { get; set; }

    /// <summary>Builds a channel share URL matching official <c>TKCode.Arc.ReferralCard.BuildShareUrl</c>.</summary>
    public static string BuildShareUrl(
        ReferralShareChannel channel,
        string link,
        string? message = null,
        string? urlFormat = null,
        string? subject = null) =>
        ReferralCardFormat.ShareUrl(channel, link, message, urlFormat, subject);

    // ---- Internal state & test inspection hooks ----

    internal int BuildCount => _buildCount;
    internal bool HasActiveLoop => _frameHandle is not null;
    internal bool IsCopied => _copyEngine.IsCopied;
    internal bool IsSending => _sending;
    internal string? LastAnnouncement => _lastAnnouncement;
    internal ReferralCardSimulation? ShownSimulation => Referrals is null ? EffectiveSimulation : null;
    internal bool Simulates => Simulate ?? ShownSimulation is not null;
    internal string RewardText => ReferralCardFormat.Money(Reward, Currency);
    internal string DisplayedTitle => Title ?? (Reward > 0 ? EffectiveLabels.Title(RewardText) : EffectiveLabels.TitleWithoutReward);
    internal string DisplayedDescription => Description ?? (Reward > 0 ? EffectiveLabels.Description(RewardText) : EffectiveLabels.DescriptionWithoutReward);
    internal IReadOnlyList<ReferralEntry> Items { get { EnsureItems(); return _items; } }
    internal IReadOnlyList<ReferralChipItem> Chips => _chips;
    internal IReadOnlyList<string> ChipEmails
    {
        get
        {
            var list = new List<string>(_chips.Count);
            for (int i = 0; i < _chips.Count; i++) list.Add(_chips[i].Email);
            return list;
        }
    }
    internal (ReferralCardHintKind Kind, string Text) Hint => (_hintEngine.Kind, _hintEngine.Text);
    internal (int Invited, int SignedUp, long EarnedTotal) Funnel
    {
        get
        {
            var (invited, signed, earned) = ReferralCardFormat.Count(Items);
            return (invited, signed, (long)earned * Reward);
        }
    }
    internal int Paid => ReferralCardFormat.Count(Items).Earned;
    internal ReferralMilestone? EffectiveMilestone => ShowMilestone ? (Milestone ?? s_defaultMilestone) : null;
    internal bool IsUnlocked => EffectiveMilestone is { } m && Paid >= Math.Max(1, m.Goal);
    internal ReferralCopyMorphEngine CopyEngine => _copyEngine;
    internal ReferralFunnelEngine FunnelEngine => _funnelEngine;
    internal ReferralMilestoneEngine MilestoneEngine => _milestoneEngine;
    internal ReferralListEngine ListEngine => _listEngine;
    internal ReferralHintEngine HintEngine => _hintEngine;
    internal ReferralSendButtonEngine SendEngine => _sendEngine;

    private ReferralCardLabels EffectiveLabels =>
        _labelsOverride ?? ReferralCardLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    private ArcDesignTokens CurrentTokens => _northwind ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();

    protected override void OnMount()
    {
        _mounted = true;
        EnsureItems();
        SyncAllEngines(animate: false);
        StartSimulationBeatsIfNeeded();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        StopLoop();
        _sendCts?.Cancel();
        _sendCts?.Dispose();
        _sendCts = null;
        _pendingSimSend?.Completion.TrySetCanceled();
        _pendingSimSend = null;
        _pendingStages.Clear();
        _simProgramRunning = false;
        _copyEngine.Reset();
        for (int i = 0; i < _shareEngines.Length; i++) _shareEngines[i].Reset();
        _sendEngine.Reset();
        _listEngine.Reset();
        _glyphs.Clear();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? ReferralCardLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureItems();
        var labels = EffectiveLabels;

        _copyEngine.Compact = _funnelEngine.Compact = _milestoneEngine.Compact =
            _listEngine.Compact = _sendEngine.Compact = _northwind;
        foreach (var share in _shareEngines) share.Compact = _northwind;
        if (_northwind && _hintEngine.Kind == ReferralCardHintKind.Idle)
            _hintEngine.Set(ReferralCardHintKind.Idle, labels.HintIdle, false, EffectiveMotionLevel);
        _copyEngine.SetLabels(labels.Copy, labels.Copied);
        _sendEngine.SetLabel(labels.Send);
        SyncAllEngines(animate: false);

        if (_northwind) return new NorthwindView { Owner = this };
        return BuildCard(labels, NorthwindLayout.Wide);
    }

    private Node BuildCard(ReferralCardLabels labels, NorthwindLayout layout)
    {
        bool narrow = layout != NorthwindLayout.Wide;
        bool mobile = layout is NorthwindLayout.Mobile or NorthwindLayout.Stacked;
        bool stacked = layout == NorthwindLayout.Stacked;
        _listEngine.SetCompactLayout(mobile, stacked);

        // 1. Header: Gift mark (40x40 AccentSubtle badge) + Title + Description
        var header = _northwind ? new Div
        {
            Class = "flex w-full flex-col gap-1",
            Children =
            [
                new UIText(DisplayedTitle) { Class = "text-[15px] leading-[17px] font-medium text-foreground" },
                new UIText(DisplayedDescription)
                {
                    Class = "max-w-[377px] text-[13px] leading-5 text-secondary",
                    Style = "letter-spacing:0.21px; text-wrap:balance;",
                },
            ],
        } : new Div
        {
            Class = "flex items-start gap-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex size-10 shrink-0 items-center justify-center rounded-[12px] bg-accent-subtle text-accent",
                    Children = [ArcSpecialAiParts.Glyph(ReferralGlyphCache.Gift, "size-5 shrink-0")],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-1",
                    Children =
                    [
                        new UIText(DisplayedTitle) { Class = "text-[18px] leading-[24px] font-semibold text-foreground" },
                        new UIText(DisplayedDescription) { Class = "text-[13px] leading-[20px] text-secondary" },
                    ],
                },
            ],
        };

        // 2. Invite link field (muted domain + foreground code + Copy -> Check morph button) + 3 Share buttons
        var (domain, code) = ReferralCardFormat.SplitLink(InviteLink);
        var linkText = new Div
        {
            Class = "flex min-w-0 flex-1 items-center overflow-hidden text-[13px] font-mono font-medium",
            Children =
            [
                !string.IsNullOrEmpty(domain)
                    ? new UIText(domain) { Class = "truncate text-muted" }
                    : null,
                new UIText(code) { Class = "shrink-0 text-foreground" },
            ],
        };

        var copySurface = new DrawingSurface(Rt.PaintCopy)
        {
            Ref = _copySurfaceRef,
            Class = "h-9 w-[86px] pointer-events-none",
            Role = Role.Image,
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex h-9 w-[86px] shrink-0 items-center justify-center rounded-[8px] bg-transparent p-0 cursor-pointer outline-none",
            OnClick = _ => TriggerCopy(),
            OnPointerDown = _ => { _copyEngine.Press(EffectiveMotionLevel); RequestLoop(); },
            OnPointerUp = _ => { _copyEngine.Release(EffectiveMotionLevel); RequestLoop(); },
            OnPointerEnter = _ => { _copyEngine.SetHovered(true); Invalidate(_copySurfaceRef); },
            OnPointerLeave = _ => { _copyEngine.SetHovered(false); _copyEngine.Release(EffectiveMotionLevel); RequestLoop(); },
            Children = [copySurface],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["aria-label"] = labels.CopyLink;
        copyBtn.Attributes["data-slot"] = "arc-referral-card-copy";

        var linkField = new Div
        {
            Class = "flex h-11 min-w-0 flex-1 items-center gap-2 rounded-control bg-surface-muted pl-3 pr-1",
            Children = [linkText, copyBtn],
        };

        var shareRow = new Div
        {
            Class = "flex shrink-0 items-center gap-2",
            Children =
            [
                BuildShareButton(0, ReferralShareChannel.Post, labels.SharePost),
                BuildShareButton(1, ReferralShareChannel.Network, labels.ShareNetwork),
                BuildShareButton(2, ReferralShareChannel.Email, labels.ShareEmail),
            ],
        };

        if (_northwind)
        {
            linkText.Class = "flex min-w-0 flex-1 items-center overflow-hidden " + (stacked ? "text-xs" : "text-[13px]");
            copySurface.Class = "h-8 w-full pointer-events-none";
            copyBtn.Class = "inline-flex h-8 shrink-0 items-center justify-center rounded-[12px] cursor-pointer";
            copyBtn.Style = stacked ? "width:91px" : "width:100px";
            linkField.Class = "flex h-[38px] min-w-0 items-center gap-1 rounded-[14px] border border-border bg-surface-muted pr-1 " +
                (stacked ? "pl-2 w-full" : narrow ? "pl-3 w-full" : "pl-4 flex-1");
            shareRow.Class = "flex items-center gap-2 " + (narrow ? "w-full" : "w-[130px] shrink-0");
        }
        var linkSection = _northwind ? new Div
        {
            Class = narrow ? "mt-4 flex flex-col gap-2" : "mt-4 flex items-center gap-2",
            Children = [linkField, shareRow],
        } : new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new UIText(labels.LinkLabel) { Class = "text-[12px] font-medium text-secondary" },
                new Div { Class = "flex flex-wrap items-center gap-2", Children = [linkField, shareRow] },
            ],
        };

        // 3. Invite by email composer: retained chip strip + real UIInput + retained Send button + crossfading Hint
        var chipSurface = new DrawingSurface(Rt.PaintChip)
        {
            Ref = _chipSurfaceRef,
            Measure = Rt.MeasureChip,
            Class = "w-full cursor-pointer",
            Role = Role.Image,
            OnPointerDown = e =>
            {
                if (_sending) return;
                float left = _chipSurfaceRef.Current is { } el ? el.GetBoundingClientRect().Left : 0f;
                float top = _chipSurfaceRef.Current is { } el2 ? el2.GetBoundingClientRect().Top : 0f;
                int hit = _chipEngine.HitTestRemove(e.Position.X - left, e.Position.Y - top);
                if (hit >= 0)
                {
                    RemoveChipAt(hit);
                }
            },
        };
        chipSurface.Attributes["data-slot"] = "arc-referral-card-chips";

        var emailInput = new UIInput
        {
            Ref = _emailInputRef,
            Value = _emailDraft,
            Placeholder = labels.EmailPlaceholder,
            Class = "h-9 min-w-[140px] flex-1 bg-transparent px-2 text-[13px] text-foreground placeholder:text-muted outline-none",
            OnInput = e => HandleEmailInput(e.Value ?? string.Empty),
            OnKeyDown = HandleEmailKeyDown,
            OnSubmit = _ => HandleEmailEnter(),
            OnBlur = _ =>
            {
                if (!_sending && !string.IsNullOrWhiteSpace(_emailDraft))
                {
                    CommitDraft();
                }
            },
        };
        emailInput.Attributes["data-slot"] = "arc-referral-card-email";
        emailInput.Attributes["aria-label"] = labels.EmailLabel;

        var emailFrame = new Div
        {
            Ref = _emailFrameRef,
            Class = "flex min-h-11 min-w-0 flex-1 flex-col justify-center gap-1 rounded-control border border-border bg-surface px-1.5 py-1 transition-colors",
            Children = [chipSurface, emailInput],
        };

        var sendSurface = new DrawingSurface(Rt.PaintSend)
        {
            Ref = _sendSurfaceRef,
            Class = "h-11 w-[78px] pointer-events-none",
            Role = Role.Image,
        };
        sendSurface.Attributes["aria-hidden"] = "true";

        var sendBtn = new UIButton
        {
            Ref = _sendBtnRef,
            Class = "inline-flex h-11 w-[78px] shrink-0 items-center justify-center rounded-[10px] bg-transparent p-0 cursor-pointer outline-none",
            OnClick = ev => { _ = SendAsync(); },
            OnPointerEnter = _ => { _sendEngine.SetHovered(true); Invalidate(_sendSurfaceRef); },
            OnPointerLeave = _ => { _sendEngine.SetHovered(false); Invalidate(_sendSurfaceRef); },
            Children = [sendSurface],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["aria-label"] = labels.Send;
        sendBtn.Attributes["data-slot"] = "arc-referral-card-send";

        var hintSurface = new DrawingSurface(Rt.PaintHint)
        {
            Ref = _hintSurfaceRef,
            Class = "h-5 w-full pointer-events-none",
            Role = Role.Image,
        };
        hintSurface.Attributes["data-slot"] = "arc-referral-card-hint";

        if (_northwind)
        {
            sendSurface.Class = "w-full h-[38px] pointer-events-none";
            sendBtn.Class = "inline-flex h-[38px] shrink-0 cursor-pointer rounded-[14px] " + (stacked ? "w-[66px]" : mobile ? "w-[76px]" : "w-[84px]");
            hintSurface.Attributes["id"] = HintId;
            hintSurface.Attributes["aria-label"] = _hintEngine.Text;
            hintSurface.Attributes["aria-live"] = "polite";
        }
        var emailSection = _northwind ? new Div
        {
            Class = "mt-3 flex flex-col gap-2",
            Children =
            [
                new Div { Class = "flex w-full items-center gap-2", Children = [NorthwindComposer(emailInput, stacked), sendBtn] },
                new Div { Class = "w-full px-1", Children = [hintSurface] },
            ],
        } : new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new UIText(labels.EmailLabel) { Class = "text-[12px] font-medium text-secondary" },
                new Div { Class = "flex items-start gap-2", Children = [emailFrame, sendBtn] },
                hintSurface,
            ],
        };

        // 4. Hairline divider
        var hairline = new Div { Class = "h-px w-full bg-border-subtle" };

        // 5. Rolling odometer funnel (Invited / Signed up / Earned)
        var funnelSurface = new DrawingSurface(Rt.PaintFunnel)
        {
            Ref = _funnelSurfaceRef,
            Class = "h-[48px] w-full pointer-events-none",
            Role = Role.Image,
        };
        funnelSurface.Attributes["data-slot"] = "arc-referral-card-funnel";

        // 6. Segmented milestone bar + status line
        Node? milestoneNode = null;
        if (EffectiveMilestone is not null)
        {
            var milestoneSurface = new DrawingSurface(Rt.PaintMilestone)
            {
                Ref = _milestoneSurfaceRef,
                Class = "h-[46px] w-full pointer-events-none",
                Role = Role.Image,
            };
            milestoneSurface.Attributes["data-slot"] = "arc-referral-card-progress";
            milestoneSurface.Attributes["aria-label"] = labels.MilestoneName;
            if (_northwind)
            {
                milestoneSurface.Class = narrow ? "mt-4 h-[54px] w-full" : "mt-4 h-[34px] w-full";
                milestoneSurface.Attributes["role"] = "progressbar";
                milestoneSurface.Attributes["aria-valuemin"] = "0";
                milestoneSurface.Attributes["aria-valuemax"] = EffectiveMilestone.Goal.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            milestoneNode = milestoneSurface;
        }

        // 7. Fixed-height friends status list (214px)
        var listSurface = new DrawingSurface(Rt.PaintList)
        {
            Ref = _listSurfaceRef,
            Class = "h-[214px] w-full",
            Role = Role.Image,
            OnWheel = e =>
            {
                _listEngine.ScrollBy(e.DeltaY * 0.6f);
                Invalidate(_listSurfaceRef);
            },
        };
        listSurface.Attributes["data-slot"] = "arc-referral-card-list";
        listSurface.Attributes["aria-label"] = labels.ListLabel;

        var listSection = new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new UIText(labels.ListLabel) { Class = "text-[12px] font-medium text-secondary" },
                listSurface,
            ],
        };

        // Polite live announcer (visually hidden)
        var announcer = new Div { Ref = _announcerRef, Class = "sr-only" };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-referral-card-status";

        if (_northwind)
        {
            hairline.Class = "mt-4 w-full h-px bg-border-subtle";
            funnelSurface.Class = narrow ? "mt-[18px] h-[42px] w-full" : "mt-5 h-[42px] w-full";
            listSurface.Class = stacked ? "mt-4 h-[204px] w-full" : "mt-4 h-[156px] w-full";
        }

        var children = new NodeList(8)
        {
            header,
            linkSection,
            emailSection,
            hairline,
            funnelSurface,
            milestoneNode,
            _northwind ? listSurface : listSection,
            announcer,
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Ref = Rt.RootRef,
                Children = children,
                Style = layout == NorthwindLayout.Medium ? "padding:18px" : null,
            },
            "arc-referral-card",
            _northwind
                ? "flex w-full max-w-[560px] flex-col rounded-[24px] border border-border bg-surface " + (mobile ? "p-4" : narrow ? "" : "p-5")
                : "flex w-full max-w-[560px] flex-col gap-5 rounded-[20px] border border-border bg-surface p-6 shadow-resting",
            Class,
            Rest);
    }

    private UIButton BuildShareButton(int index, ReferralShareChannel channel, string label)
    {
        var surface = new DrawingSurface(Rt.PaintShare[index])
        {
            Ref = _shareSurfaceRefs[index],
            Class = _northwind ? "w-full h-[38px] pointer-events-none" : "size-11 pointer-events-none",
            Role = Role.Image,
        };
        surface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Class = _northwind
                ? "inline-flex min-w-0 flex-1 h-[38px] items-center justify-center rounded-[14px] cursor-pointer"
                : "inline-flex size-11 shrink-0 items-center justify-center rounded-[10px] bg-transparent p-0 cursor-pointer outline-none",
            OnClick = _ => Share(channel),
            OnPointerDown = _ => { _shareEngines[index].Press(EffectiveMotionLevel); RequestLoop(); },
            OnPointerUp = _ => { _shareEngines[index].Release(EffectiveMotionLevel); RequestLoop(); },
            OnPointerEnter = _ => { _shareEngines[index].SetHovered(true); Invalidate(_shareSurfaceRefs[index]); },
            OnPointerLeave = _ => { _shareEngines[index].SetHovered(false); _shareEngines[index].Release(EffectiveMotionLevel); RequestLoop(); },
            Children = [surface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["data-slot"] = "arc-referral-card-share";
        return btn;
    }

    // ---- Interactions ----

    internal void TriggerCopy()
    {
        var labels = EffectiveLabels;
        string link = InviteLink ?? string.Empty;
        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        _copyBtnRef.Current?.SetAttributeOverride("aria-label", labels.Copied);
        Announce(labels.LinkCopied);
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(link);
        OnCopyLink?.Invoke(link);
        Invalidate(_copySurfaceRef);
        RequestLoop();
    }

    internal void Share(ReferralShareChannel channel)
    {
        var labels = EffectiveLabels;
        string link = InviteLink ?? string.Empty;
        string? format = channel switch
        {
            ReferralShareChannel.Post => PostShareUrlFormat,
            ReferralShareChannel.Network => NetworkShareUrlFormat,
            _ => null,
        };
        string url = ReferralCardFormat.ShareUrl(channel, link, ShareMessage, format, EmailSubject);
        var args = new ReferralShareEventArgs(channel, url, link, ShareMessage);
        OnShareRequested?.Invoke(args);
        OnShare?.Invoke(channel, link);

        string channelName = channel switch
        {
            ReferralShareChannel.Network => labels.ShareNetwork,
            ReferralShareChannel.Email => labels.ShareEmail,
            _ => labels.SharePost,
        };
        string announcement = args.Handled ? labels.Shared(channelName) : labels.ShareSimulated;
        if (_northwind && !args.Handled)
        {
            announcement = channel switch
            {
                ReferralShareChannel.Post => "Opened an X post draft. Simulated, nothing was posted.",
                ReferralShareChannel.Network => "Opened a LinkedIn post draft. Simulated, nothing was posted.",
                _ => "Opened an email draft. Simulated, nothing was sent.",
            };
        }
        Announce(announcement);

        int idx = Array.IndexOf(s_channels, channel);
        if (idx >= 0)
        {
            _shareEngines[idx].TriggerConfirmed(EffectiveMotionLevel);
            Invalidate(_shareSurfaceRefs[idx]);
            RequestLoop();
        }
    }

    internal bool IsShareConfirmed(ReferralShareChannel channel)
    {
        int idx = Array.IndexOf(s_channels, channel);
        return idx >= 0 && _shareEngines[idx].IsConfirmed;
    }

    internal void SetEmailDraft(string value)
    {
        _emailDraft = value ?? string.Empty;
        ArcSpecialAiParts.SyncInput(_emailInputRef.Current, _emailDraft);
    }

    private void HandleEmailInput(string value)
    {
        if (_sending)
        {
            ArcSpecialAiParts.SyncInput(_emailInputRef.Current, _emailDraft);
            return;
        }
        if (_northwind && _hintEngine.Kind is ReferralCardHintKind.Error or ReferralCardHintKind.Sent)
            SetHint(ReferralCardHintKind.Idle, null);
        if (value.IndexOfAny(ReferralCardFormat.Separators) >= 0)
        {
            if (_northwind)
            {
                _emailDraft = value;
                CommitDraft();
                return;
            }
            _emailDraft = string.Empty;
            ArcSpecialAiParts.SyncInput(_emailInputRef.Current, string.Empty);
            AddAddresses(ReferralCardFormat.Split(value));
            return;
        }
        _emailDraft = value;
    }

    private void HandleEmailKeyDown(KeyEvent e)
    {
        if (_sending) return;
        if (e.PhysicalKey == PhysicalKey.Enter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            HandleEmailEnter();
            e.PreventDefault();
        }
        else if ((e.PhysicalKey == PhysicalKey.Tab || string.Equals(e.Key, "Tab", StringComparison.Ordinal))
            && (e.Modifiers & KeyModifiers.Shift) == 0 && !string.IsNullOrWhiteSpace(_emailDraft))
        {
            CommitDraft();
            e.PreventDefault();
        }
        else if ((e.PhysicalKey == PhysicalKey.Backspace || string.Equals(e.Key, "Backspace", StringComparison.Ordinal))
            && _emailDraft.Length == 0 && _chips.Count > 0)
        {
            RemoveChipAt(_chips.Count - 1);
            e.PreventDefault();
        }
    }

    private void HandleEmailEnter()
    {
        if (_sending) return;
        if (!string.IsNullOrWhiteSpace(_emailDraft))
        {
            CommitDraft();
        }
        else
        {
            _ = SendAsync();
        }
    }

    internal void CommitDraft()
    {
        string draft = _emailDraft;
        if (_northwind && !ValidateDraft(draft)) return;
        _emailDraft = string.Empty;
        ArcSpecialAiParts.SyncInput(_emailInputRef.Current, string.Empty);
        AddAddresses(ReferralCardFormat.Split(draft));
    }

    internal int AddAddresses(IReadOnlyList<string> addresses)
    {
        EnsureItems();
        var labels = EffectiveLabels;
        string? error = null;
        int added = 0;

        for (int i = 0; i < addresses.Count; i++)
        {
            string address = addresses[i];
            if (ContainsChip(address))
            {
                error ??= labels.ErrorDuplicate(address);
                continue;
            }
            if (ContainsItemEmail(address))
            {
                error ??= labels.ErrorAlreadyInvited(address);
                continue;
            }
            if (_chips.Count >= MaxInvites)
            {
                error = labels.ErrorLimit(MaxInvites);
                break;
            }
            bool valid = ReferralCardFormat.IsEmail(address);
            _chips.Add(new ReferralChipItem(address, valid));
            added++;
            if (!valid)
            {
                error ??= labels.ErrorInvalid(address);
            }
        }

        if (error is not null)
        {
            SetHint(ReferralCardHintKind.Error, error);
        }
        else if (added > 0 || _hintEngine.Kind != ReferralCardHintKind.Error)
        {
            SetHint(_chips.Count > 0 ? ReferralCardHintKind.Ready : ReferralCardHintKind.Idle, null);
        }

        if (added > 0)
        {
            InvalidateChipStrip();
        }
        return added;
    }

    internal void RemoveChipAt(int index)
    {
        if (_sending || index < 0 || index >= _chips.Count) return;
        _chips.RemoveAt(index);

        ReferralChipItem? invalid = null;
        for (int i = 0; i < _chips.Count; i++)
        {
            if (!_chips[i].IsValid)
            {
                invalid = _chips[i];
                break;
            }
        }

        if (invalid is not null)
        {
            SetHint(ReferralCardHintKind.Error, EffectiveLabels.ErrorInvalid(invalid.Email));
        }
        else
        {
            SetHint(_chips.Count > 0 ? ReferralCardHintKind.Ready : ReferralCardHintKind.Idle, null);
        }
        InvalidateChipStrip();
    }

    internal async Task SendAsync()
    {
        if (_sending) return;
        if (!string.IsNullOrWhiteSpace(_emailDraft))
        {
            CommitDraft();
            if (_northwind && !string.IsNullOrWhiteSpace(_emailDraft)) return;
        }

        var labels = EffectiveLabels;
        if (_chips.Count == 0)
        {
            if (_hintEngine.Kind != ReferralCardHintKind.Error)
            {
                SetHint(ReferralCardHintKind.Error, labels.ErrorEmpty);
            }
            return;
        }

        for (int i = 0; i < _chips.Count; i++)
        {
            if (!_chips[i].IsValid)
            {
                SetHint(ReferralCardHintKind.Error, labels.ErrorFixChips);
                return;
            }
        }

        var emails = new List<string>(_chips.Count);
        for (int i = 0; i < _chips.Count; i++) emails.Add(_chips[i].Email);

        var handler = InviteHandler;
        SetSendingState(true);
        SetHint(ReferralCardHintKind.Sending, labels.HintSending(emails.Count));

        if (handler is not null)
        {
            var cts = new CancellationTokenSource();
            _sendCts = cts;
            try
            {
                await handler(emails, cts.Token);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                FinishCustomSend(cts);
                SetHint(_chips.Count > 0 ? ReferralCardHintKind.Ready : ReferralCardHintKind.Idle, null);
                return;
            }
            catch (Exception ex)
            {
                FinishCustomSend(cts);
                SetHint(ReferralCardHintKind.Error, string.IsNullOrWhiteSpace(ex.Message) ? labels.ErrorSend : ex.Message);
                return;
            }
            FinishCustomSend(cts);
            CompleteSend(emails, simulated: false);
            return;
        }

        // Simulated send driven deterministically on UIClock
        var sim = new PendingSimulatedSend
        {
            Emails = emails,
            RemainingSeconds = EffectiveMotionLevel == ArcMotionLevel.Off ? 0.0 :
                _northwind ? .7 : ReferralCardToken.SimulatedSendSeconds,
        };
        _pendingSimSend = sim;
        if (sim.RemainingSeconds <= 0.0)
        {
            _pendingSimSend = null;
            SetSendingState(false);
            CompleteSend(emails, simulated: true);
            sim.Completion.TrySetResult();
            return;
        }

        RequestLoop();
        await sim.Completion.Task;
    }

    private void FinishCustomSend(CancellationTokenSource cts)
    {
        if (ReferenceEquals(_sendCts, cts))
        {
            _sendCts = null;
        }
        cts.Dispose();
        SetSendingState(false);
    }

    private void CompleteSend(List<string> emails, bool simulated)
    {
        var labels = EffectiveLabels;
        _chips.Clear();
        InvalidateChipStrip();

        EnsureItems();
        var now = DateTimeOffset.Now;
        var fresh = new List<ReferralEntry>(emails.Count);
        for (int i = 0; i < emails.Count; i++)
        {
            fresh.Add(new ReferralEntry("local-" + (++_localIds), emails[i], ReferralStage.Invited, null, _northwind ? "Invited just now" : "Just now")
            {
                InvitedAt = now,
            });
        }
        _items.InsertRange(0, fresh);

        if (!_northwind) _sendEngine.TriggerSentCheck(EffectiveMotionLevel);
        Invalidate(_sendSurfaceRef);
        SetHint(ReferralCardHintKind.Sent, simulated ? labels.HintSimulated(emails.Count) : labels.HintSent(emails.Count));
        _listEngine.ScrollToTop();
        SyncAllEngines(animate: true);

        for (int i = 0; i < emails.Count; i++)
        {
            OnInvite?.Invoke(emails[i]);
        }
        OnInvitesSent?.Invoke(new ReferralInvitesEventArgs(emails, simulated));

        if (simulated && Simulates && fresh.Count > 0)
        {
            double stepDelay = PaceSeconds(ReferralCardToken.SimulatedStageStepSeconds);
            _pendingStages.Add(new PendingStageStep
            {
                Id = fresh[0].Id,
                NextStage = ReferralStage.SignedUp,
                RemainingSeconds = stepDelay,
            });
            RequestLoop();
        }
    }

    private void SetSendingState(bool sending)
    {
        _sending = sending;
        _northwindView?.Refresh();
        _sendEngine.SetSending(sending);
        _sendBtnRef.Current?.SetAttributeOverride("aria-busy", sending ? "true" : "false");
        Invalidate(_sendSurfaceRef);
        if (sending) RequestLoop();
    }

    // ---- Items & Engine Synchronization ----

    private void EnsureItems()
    {
        if (_itemsReady) return;
        _itemsReady = true;
        _items.Clear();
        if (Referrals is { } explicitList)
        {
            for (int i = 0; i < explicitList.Count; i++)
            {
                if (explicitList[i] is { } item) _items.Add(item);
            }
        }
        else if (EffectiveSimulation is { } sim)
        {
            for (int i = 0; i < sim.Referrals.Count; i++)
            {
                if (sim.Referrals[i] is { } item) _items.Add(item);
            }
        }
    }

    internal bool ReplaceItem(ReferralEntry next)
    {
        EnsureItems();
        int idx = -1;
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, next.Id, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }
        if (idx < 0) return false;
        _items[idx] = next;
        SyncAllEngines(animate: true);
        return true;
    }

    private void SyncAllEngines(bool animate)
    {
        EnsureItems();
        var labels = EffectiveLabels;
        var level = EffectiveMotionLevel;

        var (invited, signed, earnedCount) = ReferralCardFormat.Count(_items);
        long earnedTotal = (long)earnedCount * Reward;
        if (_northwind) SyncDescriptions(invited, signed, earnedCount, earnedTotal);

        if (_funnelEngine.SetValues(invited, signed, earnedTotal, Currency, labels, animate, level))
        {
            Invalidate(_funnelSurfaceRef);
        }

        if (EffectiveMilestone is { } milestone)
        {
            int goal = Math.Max(1, milestone.Goal);
            bool unlocked = earnedCount >= goal;
            string lineText = unlocked
                ? labels.MilestoneUnlocked(milestone.Reward)
                : labels.MilestoneToGo(goal - earnedCount, milestone.Reward);

            if (_milestoneEngine.Set(
                ReferralCardFormat.Segments(goal),
                ReferralCardFormat.Filled(earnedCount, goal),
                unlocked,
                lineText,
                _northwind ? $"{Math.Min(earnedCount, goal)} of {goal}" : milestone.Detail,
                animate,
                level))
            {
                Invalidate(_milestoneSurfaceRef);
            }

            if (_shownPaid is { } before && before < goal && unlocked && !_milestoneFired)
            {
                _milestoneFired = true;
                Announce(labels.MilestoneAnnouncement(milestone.Reward));
                OnMilestoneReached?.Invoke(milestone);
            }
            _shownPaid = earnedCount;
        }

        if (_listEngine.Sync(_items, stage => StageWord(stage, labels), entry => DateWord(entry, labels), labels.ListEmpty, animate, level))
        {
            Invalidate(_listSurfaceRef);
        }

        if (animate && AnyEngineAnimating())
        {
            RequestLoop();
        }
    }

    private void SetHint(ReferralCardHintKind kind, string? text)
    {
        var labels = EffectiveLabels;
        string resolved = kind switch
        {
            ReferralCardHintKind.Ready => labels.HintReady(_chips.Count),
            ReferralCardHintKind.Idle => labels.HintIdle,
            _ => text ?? string.Empty,
        };

        bool isError = kind == ReferralCardHintKind.Error;
        if (_northwind)
        {
            _hintSeconds = kind == ReferralCardHintKind.Sent ? 4.2 : 0;
            _emailInputRef.Current?.SetAttributeOverride("aria-invalid", isError ? "true" : "false");
            _hintSurfaceRef.Current?.SetAttributeOverride("aria-label", resolved);
            if (_hintSeconds > 0) RequestLoop();
        }
        if (_emailFrameRef.Current is { } frame)
        {
            var tokens = CurrentTokens;
            frame.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(isError ? tokens.Danger : tokens.Border));
        }

        if (_hintEngine.Set(kind, resolved, animate: _mounted, EffectiveMotionLevel))
        {
            Invalidate(_hintSurfaceRef);
            if (_hintEngine.IsAnimating) RequestLoop();
        }

        if (kind is ReferralCardHintKind.Error or ReferralCardHintKind.Sent or ReferralCardHintKind.Sending)
        {
            Announce(resolved);
        }
    }

    private void Announce(string text)
    {
        _lastAnnouncement = text;
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private string StageWord(ReferralStage stage, ReferralCardLabels labels) => stage switch
    {
        ReferralStage.SignedUp => labels.StageSignedUp,
        ReferralStage.Earned => Reward > 0 ? labels.StageEarned(RewardText) : labels.Earned,
        _ => labels.StageInvited,
    };

    private static string DateWord(ReferralEntry entry, ReferralCardLabels labels)
    {
        if (!string.IsNullOrEmpty(entry.InvitedLabel)) return entry.InvitedLabel;
        if (entry.InvitedAt is { } dt) return labels.Date(dt);
        return string.Empty;
    }

    private bool ContainsChip(string email)
    {
        for (int i = 0; i < _chips.Count; i++)
        {
            if (string.Equals(_chips[i].Email, email, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private bool ContainsItemEmail(string email)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Email, email, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    // ---- Simulation Beats & Single UIClock Loop ----

    private double PaceSeconds(double seconds) => EffectiveMotionLevel switch
    {
        ArcMotionLevel.Off => 0.0,
        ArcMotionLevel.Reduced => seconds * 0.5,
        _ => seconds,
    };

    private void StartSimulationBeatsIfNeeded()
    {
        if (_simProgramStarted || !Simulates || ShownSimulation is not { Beats.Count: > 0 } sim)
        {
            return;
        }
        _simProgramStarted = true;
        _simBeatIndex = 0;
        _simBeatRemaining = PaceSeconds(sim.Beats[0].Delay.TotalSeconds);
        _simProgramRunning = true;
        if (_simBeatRemaining <= 0.0 && EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            // Under Off motion, apply beats cleanly on next tick or immediately
            RunImmediateBeats(sim);
            return;
        }
        RequestLoop();
    }

    private void RunImmediateBeats(ReferralCardSimulation sim)
    {
        _simProgramRunning = false;
        for (int i = 0; i < sim.Beats.Count; i++)
        {
            var beat = sim.Beats[i];
            MoveTo(beat.Id, beat.Stage, beat.Name);
        }
    }

    private bool MoveTo(string id, ReferralStage stage, string? name)
    {
        EnsureItems();
        ReferralEntry? current = null;
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, id, StringComparison.Ordinal))
            {
                current = _items[i];
                break;
            }
        }
        if (current is null) return false;

        var next = current.WithStage(stage);
        if (name is not null && string.IsNullOrWhiteSpace(next.Name))
        {
            next = next.WithName(name);
        }
        Announce(EffectiveLabels.StageAnnouncement(ReferralCardFormat.Who(next), StageWord(stage, EffectiveLabels)));
        return ReplaceItem(next);
    }

    private bool AnyEngineAnimating()
    {
        var level = EffectiveMotionLevel;
        if (_copyEngine.IsAnimating(level)) return true;
        for (int i = 0; i < _shareEngines.Length; i++)
        {
            if (_shareEngines[i].IsAnimating(level)) return true;
        }
        if (_sendEngine.IsAnimating) return true;
        if (_hintSeconds > 0 || _hintEngine.IsAnimating) return true;
        if (_funnelEngine.IsAnimating) return true;
        if (_milestoneEngine.IsAnimating) return true;
        if (_listEngine.IsAnimating) return true;
        if (_pendingSimSend is not null) return true;
        if (_pendingStages.Count > 0) return true;
        if (_simProgramRunning) return true;
        return false;
    }

    private void RequestLoop()
    {
        if (!_mounted || _inFrame || _frameHandle is not null) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _lastFrameTime = clock.Now;
        _stepFrameAction ??= StepFrame;
        _frameHandle = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _frameHandle?.Dispose();
        _frameHandle = null;
        _lastFrameTime = null;
    }

    private void StepFrame()
    {
        _frameHandle = null;
        if (!_mounted) return;
        // Only defer the sample beats. Sending and user-initiated stage changes keep their deadlines.
        if (DemoViewport.Enabled && _simProgramRunning && OnMilestoneReached is null &&
            !IsSending && _pendingSimSend is null && _pendingStages.Count == 0 && !_copyEngine.IsCopied &&
            (_viewport ??= new(Rt.RootRef, RequestLoop)).WaitIfHidden(Root))
        {
            _lastFrameTime = null;
            return;
        }
        if (!DemoViewport.Enabled && Simulates && AiVisibleTimer.WaitIfHidden(Rt.RootRef, _stepFrameAction ??= StepFrame, out _frameHandle))
        {
            _lastFrameTime = null;
            return;
        }
        _inFrame = true;
        try
        {
            StepFrameCore();
        }
        finally
        {
            _inFrame = false;
        }
    }

    private void StepFrameCore()
    {
        var clock = Root?.Clock;
        TimeSpan now = clock?.Now ?? TimeSpan.Zero;

        double dt = _lastFrameTime is { } prev
            ? Math.Clamp((now - prev).TotalSeconds, 0.0, 0.05)
            : 1.0 / 60.0;
        if (dt <= 0.0) dt = 1.0 / 60.0;
        _lastFrameTime = now;

        var level = EffectiveMotionLevel;

        if (_hintSeconds > 0 && (_hintSeconds -= dt) <= 0)
            SetHint(ReferralCardHintKind.Idle, null);

        // 1. Step simulated send delay
        if (_pendingSimSend is { } simSend)
        {
            simSend.RemainingSeconds -= dt;
            if (simSend.RemainingSeconds <= 0.0)
            {
                _pendingSimSend = null;
                SetSendingState(false);
                CompleteSend(simSend.Emails, simulated: true);
                simSend.Completion.TrySetResult();
            }
        }

        // 2. Step simulated invite stage progression
        for (int i = _pendingStages.Count - 1; i >= 0; i--)
        {
            var step = _pendingStages[i];
            step.RemainingSeconds -= dt;
            if (step.RemainingSeconds <= 0.0)
            {
                _pendingStages.RemoveAt(i);
                if (MoveTo(step.Id, step.NextStage, null) && step.NextStage == ReferralStage.SignedUp)
                {
                    _pendingStages.Add(new PendingStageStep
                    {
                        Id = step.Id,
                        NextStage = ReferralStage.Earned,
                        RemainingSeconds = PaceSeconds(_northwind ? 2 : ReferralCardToken.SimulatedStageStepSeconds),
                    });
                }
            }
        }

        // 3. Step simulation program beats
        if (_simProgramRunning && ShownSimulation is { Beats.Count: > 0 } sim)
        {
            _simBeatRemaining -= dt;
            if (_simBeatRemaining <= 0.0)
            {
                var beat = sim.Beats[_simBeatIndex];
                MoveTo(beat.Id, beat.Stage, beat.Name);
                _simBeatIndex++;
                if (_simBeatIndex < sim.Beats.Count)
                {
                    _simBeatRemaining = PaceSeconds(sim.Beats[_simBeatIndex].Delay.TotalSeconds);
                }
                else
                {
                    _simProgramRunning = false;
                }
            }
        }

        // 4. Step all retained DrawingSurface engines
        bool wasCopied = _copyEngine.IsCopied;
        if (_copyEngine.Step(dt, level))
        {
            if (wasCopied && !_copyEngine.IsCopied)
            {
                _copyBtnRef.Current?.SetAttributeOverride("aria-label", EffectiveLabels.CopyLink);
            }
            Invalidate(_copySurfaceRef);
        }

        for (int i = 0; i < _shareEngines.Length; i++)
        {
            if (_shareEngines[i].Step(dt, level))
            {
                Invalidate(_shareSurfaceRefs[i]);
            }
        }

        if (_sendEngine.Step(dt, level)) Invalidate(_sendSurfaceRef);
        if (_hintEngine.Step(dt, level)) Invalidate(_hintSurfaceRef);
        if (_funnelEngine.Step(dt, level)) Invalidate(_funnelSurfaceRef);
        if (_milestoneEngine.Step(dt, level)) Invalidate(_milestoneSurfaceRef);
        if (_listEngine.Step(dt, level)) Invalidate(_listSurfaceRef);

        // 5. Continue only while work remains; strictly 0 idle timers when settled
        if (AnyEngineAnimating())
        {
            if (clock is not null)
            {
                _frameHandle = clock.Schedule(s_frameInterval, _stepFrameAction!);
            }
        }
        else
        {
            _lastFrameTime = null;
        }
    }

    private void InvalidateChipStrip()
    {
        _northwindView?.Refresh();
        if (_chipSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidateLayout();
            el.InvalidatePaint();
        }
    }

    private static void Invalidate(Ref<Element> surfaceRef)
        => (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
}
