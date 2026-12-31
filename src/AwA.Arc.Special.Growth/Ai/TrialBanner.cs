using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Trial status banner, sidebar card, or compact header pill with popover
/// (1:1 fidelity rebuild of official <c>TKCode.Arc.TrialBanner</c> with strictly 0 per-frame DOM rebuilds
/// and 0 idle timers when settled or unmounted).
/// <para>
/// Features a critically damped countdown ring (<c>0.24 s</c>, zero bounce), crossfading copy &amp; center marks
/// (<c>100 ms</c> out / <c>160 ms</c> in + <c>2 px</c> rise), bounce-free <c>0.33 s</c> stage surface morph between
/// Banner, Card, and Pill faces, responsive <c>&lt; 600 px</c> compact row layout, calendar-aware <see cref="TimeProvider"/>
/// days &amp; snooze menu, async <see cref="AddPaymentHandler"/> checkout with busy spinner &amp; error recovery,
/// and Light/Dark OKLCH palette compliance.
/// </para>
/// </summary>
public sealed partial class TrialBanner : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Default trial features shown in Card variant when <see cref="Features"/> is null.</summary>
    public static readonly IReadOnlyList<TrialFeature> DefaultFeatures =
    [
        new("SAML single sign-on", "14 seats", "sso"),
        new("Unlimited AI agent runs", "Shared pool", "agents"),
        new("90-day audit log retention", "Compliance", "audit"),
    ];

    // ---- Element refs (imperative zero-rebuild updates) ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageShellRef = new();
    private readonly Ref<Element> _bannerFaceRef = new();
    private readonly Ref<Element> _bannerRowRef = new();
    private readonly Ref<Element> _bannerLeadRef = new();
    private readonly Ref<Element> _bannerRingRef = new();
    private readonly Ref<Element> _bannerCopyRef = new();
    private readonly Ref<Element> _bannerActionsRef = new();
    private readonly Ref<Element> _bannerPrimaryBtnRef = new();
    private readonly Ref<Element> _bannerPrimaryLabelRef = new();
    private readonly Ref<Element> _bannerCompareBtnRef = new();
    private readonly Ref<Element> _bannerSnoozeBtnRef = new();
    private readonly Ref<Element> _bannerDismissBtnRef = new();

    private readonly Ref<Element> _popoverHostRef = new();
    private readonly Ref<Element> _cardFaceRef = new();
    private readonly Ref<Element> _cardRingRef = new();
    private readonly Ref<Element> _cardCopyRef = new();
    private readonly Ref<Element> _cardFeaturesSectionRef = new();
    private readonly Ref<Element> _cardLeadRef = new();
    private readonly Ref<Element> _cardPrimaryBtnRef = new();
    private readonly Ref<Element> _cardPrimaryLabelRef = new();
    private readonly Ref<Element> _cardCompareBtnRef = new();
    private readonly Ref<Element> _cardSnoozeBtnRef = new();
    private readonly Ref<Element> _cardDismissBtnRef = new();
    private readonly Ref<Element> _cardNoteRef = new();

    private readonly Ref<Element> _pillFaceRef = new();
    private readonly Ref<Element> _pillBtnRef = new();
    private readonly Ref<Element> _pillRingRef = new();
    private readonly Ref<Element> _pillLabelRef = new();

    private readonly Ref<Element> _snoozeMenuRef = new();
    private readonly Ref<Element> _snoozeOptTomorrowRef = new();
    private readonly Ref<Element> _snoozeOptThreeDaysRef = new();
    private readonly Ref<Element> _snoozeOptWarningRef = new();
    private readonly Ref<Element> _snoozeOptWarningLabelRef = new();

    private readonly Ref<Element> _announcerRef = new();

    private readonly List<Ref<Element>> _featureIconRefs = new(4);
    private readonly List<Ref<Element>> _featureLabelRefs = new(4);
    private readonly List<TrialBannerFeatureIconEngine> _featureIconEngines = new(4);

    // ---- Retained DrawingSurface engines ----
    private readonly TrialBannerGlyphCache _glyphs = new();
    private readonly TrialBannerRingEngine _bannerRing = new(
        (float)TrialBannerToken.BannerRingSize,
        (float)TrialBannerToken.BannerRingThickness,
        (float)TrialBannerToken.BannerDaysFontSize,
        (float)TrialBannerToken.BannerGlyphSize,
        showCenterText: true);
    private readonly TrialBannerRingEngine _cardRing = new(
        (float)TrialBannerToken.CardRingSize,
        (float)TrialBannerToken.CardRingThickness,
        (float)TrialBannerToken.CardDaysFontSize,
        (float)TrialBannerToken.CardGlyphSize,
        showCenterText: true);
    private readonly TrialBannerRingEngine _pillRing = new(
        (float)TrialBannerToken.PillRingSize,
        (float)TrialBannerToken.PillRingThickness,
        0f,
        (float)TrialBannerToken.PillGlyphSize,
        showCenterText: false);

    private readonly TrialBannerCopyEngine _bannerCopy = new();
    private readonly TrialBannerCopyEngine _cardCopy = new();
    private readonly TrialBannerSingleLineEngine _cardLead = new(
        (float)TrialBannerToken.FeatureFontSize, FontWeight.Normal, center: false, useMutedColor: true);
    private readonly TrialBannerSingleLineEngine _cardNote = new(
        (float)TrialBannerToken.NoteFontSize, FontWeight.Normal, center: true, useMutedColor: true);
    private readonly TrialBannerSingleLineEngine _pillLabel = new(
        (float)TrialBannerToken.PillFontSize, FontWeight.Medium, center: false, useMutedColor: false);
    private readonly TrialBannerSingleLineEngine _bannerPrimaryLabel = new(
        (float)TrialBannerToken.ActionFontSize, FontWeight.Medium, center: true, useMutedColor: false);
    private readonly TrialBannerSingleLineEngine _cardPrimaryLabel = new(
        (float)TrialBannerToken.ActionFontSize, FontWeight.Medium, center: true, useMutedColor: false);
    private readonly TrialBannerSingleLineEngine _snoozeWarningLabel = new(
        13f, FontWeight.Normal, center: false, useMutedColor: false);
    private readonly TrialBannerStageEngine _stage = new();

    // ---- Cached paint & clock delegates (zero per-frame closure allocs) ----
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _themeChangedAction;

    // ---- Runtime state (never triggers DOM rebuild) ----
    private TrialBannerVariant _variant = TrialBannerVariant.Card;
    private int? _daysLeft = 4;
    private DateTimeOffset? _endsAt;
    private bool _upgraded;
    private bool _collapsed;
    private TrialBannerCollapse _collapseTo = TrialBannerCollapse.Pill;
    private TrialStatus _status = TrialStatus.Warning;
    private TrialBillingPhase _phase = TrialBillingPhase.Idle;
    private string? _note;
    private bool _popoverOpen;
    private bool _snoozeMenuOpen;
    private bool _isCompact;
    private double? _measuredWidth;
    private double? _compactWidthOverride;
    private string? _lastAnnouncement;

    private bool _simulatedBillingActive;
    private double _simulatedBillingRemaining;
    private bool _noteTimerActive;
    private double _noteRemaining;
    private CancellationTokenSource? _billingCts;

    private IDisposable? _animLoop;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _initialized;
    private bool _unmounted;
    private int _buildCount;
    public TrialBanner()
    {
        _stepFrameAction = StepFrame;
        _themeChangedAction = OnThemeChanged;
    }

    // ---- Backward-compatible public API ----

    /// <summary>Presentation variant: Banner (slim row), Card (sidebar card with features), or Pill (header pill + popover).</summary>
    public TrialBannerVariant Variant { get; set; } = TrialBannerVariant.Card;

    /// <summary>The plan being trialed (e.g. "Pro").</summary>
    public string Plan { get; set; } = "Pro";

    /// <summary>The workspace name shown in expired and upgraded copy.</summary>
    public string Workspace { get; set; } = "Arc Studio";

    /// <summary>Whole days left from your billing provider; 0 or less shows Expired. Null counts from <see cref="EndsAt"/> (or empty trial if both null).</summary>
    public int? DaysLeft { get; set; } = 4;

    /// <summary>The trial's total length in days. The ring shows <see cref="DaysLeft"/> of this total.</summary>
    public int TrialDays { get; set; } = 14;

    /// <summary>The last N days switch to the warning tone and name the end day.</summary>
    public int WarnAt { get; set; } = 5;

    /// <summary>Features highlighted as expiring at the end of the trial (defaults to <see cref="DefaultFeatures"/> when null).</summary>
    public IReadOnlyList<TrialFeature>? Features { get; set; }

    /// <summary>Shows the dismiss button.</summary>
    public bool IsDismissible { get; set; } = true;

    /// <summary>Invoked when the user triggers Add payment.</summary>
    public Action? OnAddPayment { get; set; }

    /// <summary>Invoked when the user clicks Compare plans. When null, a short simulated note is shown.</summary>
    public Action? OnComparePlans { get; set; }

    /// <summary>Invoked with the number of snoozed days (1, 3, or days until warning).</summary>
    public Action<int>? OnSnoozeDays { get; set; }

    /// <summary>Invoked when the user dismisses the banner.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Optional extra CSS classes on the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- 1:1 TKCode.Arc TrialBanner extensions ----

    /// <summary>When the trial ends (used for date copy, and days left when <see cref="DaysLeft"/> is null).</summary>
    public DateTimeOffset? EndsAt { get; set; }

    /// <summary>Short loss phrase for the banner's second line (e.g. "SAML SSO and 14 seats").</summary>
    public string LossSummary { get; set; } = string.Empty;

    /// <summary>Initial upgraded state (whether a payment method is already on file).</summary>
    public bool IsUpgraded { get; set; }

    /// <summary>Initial folded state after a dismiss or snooze.</summary>
    public bool IsCollapsed { get; set; }

    /// <summary>After a dismiss or snooze: fold into the trial pill, or render nothing.</summary>
    public TrialBannerCollapse CollapseTo { get; set; } = TrialBannerCollapse.Pill;

    /// <summary>Shows the snooze menu button.</summary>
    public bool IsSnoozable { get; set; } = true;

    /// <summary>
    /// Opens checkout or billing portal. Return once a payment method is on file to enter Upgraded;
    /// throw to show checkout error with Try again. Null simulates checkout over <see cref="SimulatedBillingDuration"/>.
    /// </summary>
    public Func<CancellationToken, Task>? AddPaymentHandler { get; set; }

    /// <summary>Clock used for local calendar days from <see cref="EndsAt"/> and snooze dates.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>Every word the banner shows or announces; null uses the active localization catalogs.</summary>
    private TrialBannerLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public TrialBannerLabels Labels
    {
        get => _labelsOverride ?? TrialBannerLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>How long simulated checkout takes when <see cref="AddPaymentHandler"/> is null (default 900 ms).</summary>
    public TimeSpan SimulatedBillingDuration { get; set; } = TimeSpan.FromMilliseconds(TrialBannerToken.SimulatedBillingMs);

    /// <summary>How long a simulated note stays visible before auto-clearing (default 2400 ms).</summary>
    public TimeSpan NoteDuration { get; set; } = TimeSpan.FromMilliseconds(TrialBannerToken.NoteDurationMs);

    /// <summary>Optional width override for responsive <c>CompactBelow</c> (600 px) layout testing.</summary>
    public double? CompactWidthOverride { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.Current"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when Manage billing is clicked in the Upgraded state. When null, a simulated note is shown.</summary>
    public Action? OnManageBilling { get; set; }

    /// <summary>Invoked when a snooze option is chosen, with the option and local-midnight end instant.</summary>
    public Action<TrialSnoozedEventArgs>? OnSnoozed { get; set; }

    /// <summary>Invoked when the trial transitions into <see cref="TrialStatus.Upgraded"/>.</summary>
    public Action? OnUpgraded { get; set; }

    /// <summary>Invoked once mounted with this component instance.</summary>
    public Action<TrialBanner>? OnReady { get; set; }

    // ---- Public live state ----

    /// <summary>Current resolved trial status.</summary>
    public TrialStatus Status => _status;

    /// <summary>Whether there is a trial to show (days left, end date, or upgraded).</summary>
    public bool HasTrial => _daysLeft is not null || _endsAt is not null || _upgraded;

    /// <summary>Whether the Pill variant's card popover is currently open.</summary>
    public bool IsPopoverOpen => _popoverOpen;

    /// <summary>Whether the Snooze dropdown menu is currently open.</summary>
    public bool IsSnoozeMenuOpen => _snoozeMenuOpen;

    /// <summary>Most recent polite live-region announcement.</summary>
    public string? Announcement => _lastAnnouncement;

    // ---- Internal telemetry hooks ----

    internal int BuildCount => _buildCount;
    internal bool HasActiveAnimationLoop => _animLoop is not null;
    internal bool HasActiveTimers => _animLoop is not null || _simulatedBillingActive || _noteTimerActive;
    internal TrialBillingPhase Phase => _phase;
    internal string? Note => _note;
    internal TrialBannerFace ActiveFace => _stage.ActiveFace;
    internal double RingFill => _bannerRing.CurrentFill;
    internal double CardRingFill => _cardRing.CurrentFill;
    internal double PillRingFill => _pillRing.CurrentFill;
    internal double StageRadius => _stage.CurrentRadius;
    internal bool IsCompact => _isCompact;
    internal int RingPaintCount => _bannerRing.PaintCount + _cardRing.PaintCount + _pillRing.PaintCount;
    internal int CopyPaintCount => _bannerCopy.PaintCount + _cardCopy.PaintCount + _pillLabel.PaintCount;

    private ArcMotionLevel EffectiveMotionLevel =>
        MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private static ArcDesignTokens CurrentTokens => ArcThemeManager.PeekTokens();

    private TrialBannerLabels EffectiveLabels =>
        _labelsOverride ?? TrialBannerLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    // ---- Imperative zero-rebuild API ----

    /// <summary>Updates <see cref="DaysLeft"/> imperatively with 0 DOM rebuilds.</summary>
    public void SetDaysLeft(int? daysLeft)
    {
        _daysLeft = daysLeft;
        Refresh(animate: true);
    }

    /// <summary>Updates <see cref="EndsAt"/> imperatively with 0 DOM rebuilds.</summary>
    public void SetEndsAt(DateTimeOffset? endsAt)
    {
        _endsAt = endsAt;
        Refresh(animate: true);
    }

    /// <summary>Switches <see cref="Variant"/> imperatively with 0 DOM rebuilds and 0.33 s stage morph.</summary>
    public void SetVariant(TrialBannerVariant variant)
    {
        if (_variant == variant) return;
        if (_workspaceExample)
        {
            _collapsed = false;
            _upgraded = false;
            _simulatedBillingActive = false;
            _phase = TrialBillingPhase.Idle;
            _billingCts?.Cancel();
            ClearNoteInternal(refresh: false);
            _lastAnnouncement = null;
        }
        _variant = variant;
        if (variant != TrialBannerVariant.Pill)
        {
            _popoverOpen = false;
        }
        _snoozeMenuOpen = false;
        Refresh(animate: true);
    }

    /// <summary>Updates upgraded state imperatively with 0 DOM rebuilds.</summary>
    public void SetUpgraded(bool upgraded)
    {
        _upgraded = upgraded;
        if (upgraded && _phase != TrialBillingPhase.Idle)
        {
            _phase = TrialBillingPhase.Idle;
            _simulatedBillingActive = false;
        }
        Refresh(animate: true);
    }

    /// <summary>Folds or unfolds the banner imperatively with 0 DOM rebuilds.</summary>
    public void SetCollapsed(bool collapsed)
    {
        _collapsed = collapsed;
        if (collapsed)
        {
            _popoverOpen = false;
            _snoozeMenuOpen = false;
        }
        Refresh(animate: true);
    }

    /// <summary>Updates <see cref="CollapseTo"/> behavior imperatively with 0 DOM rebuilds.</summary>
    public void SetCollapseTo(TrialBannerCollapse collapseTo)
    {
        _collapseTo = collapseTo;
        Refresh(animate: true);
    }

    /// <summary>Updates compact breakpoint width override imperatively with 0 DOM rebuilds.</summary>
    public void SetCompactWidth(double? width)
    {
        _compactWidthOverride = width;
        if (_workspaceView is { } workspace)
            workspace.Measure(0);
        else
            ApplyWidth(width ?? _measuredWidth);
    }

    private void ApplyWidth(double? width)
    {
        bool nextCompact = width.HasValue && TrialBannerToken.IsCompact(width.Value);
        if (_isCompact != nextCompact)
        {
            _isCompact = nextCompact;
            Refresh(animate: false);
        }
    }

    /// <summary>Opens or closes the card popover in <see cref="TrialBannerVariant.Pill"/> variant.</summary>
    public void ToggleDetails()
    {
        if (_variant != TrialBannerVariant.Pill || _collapsed) return;
        _popoverOpen = !_popoverOpen;
        if (!_popoverOpen)
        {
            _snoozeMenuOpen = false;
        }
        Refresh(animate: true);
    }

    /// <summary>Opens or closes the Snooze options dropdown menu.</summary>
    public void ToggleSnoozeMenu()
    {
        if (!HasTrial || _status == TrialStatus.Upgraded || !IsSnoozable) return;
        _snoozeMenuOpen = !_snoozeMenuOpen;
        SyncSnoozeMenuImperative();
    }

    /// <summary>Closes the Snooze options dropdown menu.</summary>
    public void CloseSnoozeMenu()
    {
        if (!_snoozeMenuOpen) return;
        _snoozeMenuOpen = false;
        SyncSnoozeMenuImperative();
    }

    /// <summary>Recounts days from <see cref="EndsAt"/> against <see cref="TimeProvider"/> (e.g. at local midnight).</summary>
    public void NotifyMidnight() => Refresh(animate: true);

    /// <summary>Starts checkout via <see cref="AddPaymentHandler"/> or simulated 900 ms flow.</summary>
    public Task AddPaymentAsync()
    {
        if (!HasTrial || _phase == TrialBillingPhase.Busy || _upgraded)
        {
            return Task.CompletedTask;
        }

        _snoozeMenuOpen = false;
        ClearNoteInternal(refresh: false);
        OnAddPayment?.Invoke();

        var handler = AddPaymentHandler;
        if (handler is null)
        {
            if (SimulatedBillingDuration <= TimeSpan.Zero)
            {
                CompleteUpgrade(simulated: true);
                return Task.CompletedTask;
            }

            _phase = TrialBillingPhase.Busy;
            _simulatedBillingActive = true;
            _simulatedBillingRemaining = SimulatedBillingDuration.TotalSeconds;
            if (_workspaceExample) Announce("Opening billing. Simulated, no card is charged.");
            Refresh(animate: true);
            EnsureAnimationLoop();
            return Task.CompletedTask;
        }

        return RunPaymentHandlerAsync(handler);
    }

    private async Task RunPaymentHandlerAsync(Func<CancellationToken, Task> handler)
    {
        var cts = new CancellationTokenSource();
        _billingCts = cts;
        _phase = TrialBillingPhase.Busy;
        Refresh(animate: true);
        EnsureAnimationLoop();

        try
        {
            await handler(cts.Token);
            if (_unmounted || cts.IsCancellationRequested)
            {
                _phase = TrialBillingPhase.Idle;
                return;
            }
            CompleteUpgrade(simulated: false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            _phase = TrialBillingPhase.Idle;
            if (!_unmounted)
            {
                Refresh(animate: true);
            }
        }
        catch (Exception)
        {
            if (!_unmounted)
            {
                _phase = TrialBillingPhase.Failed;
                var labels = EffectiveLabels;
                Announce(labels.AnnounceFailed);
                Refresh(animate: true);
            }
        }
        finally
        {
            if (ReferenceEquals(_billingCts, cts))
            {
                _billingCts = null;
            }
            cts.Dispose();
        }
    }

    private void CompleteUpgrade(bool simulated)
    {
        _simulatedBillingActive = false;
        _simulatedBillingRemaining = 0.0;
        _phase = TrialBillingPhase.Idle;
        _upgraded = true;
        var labels = EffectiveLabels;
        Announce(labels.AnnounceUpgraded(Plan, simulated));
        Refresh(animate: true);
        OnUpgraded?.Invoke();
    }

    /// <summary>Raises <see cref="OnComparePlans"/>; when unhandled, shows a 2.4 s simulated note.</summary>
    public void RequestComparePlans()
    {
        _snoozeMenuOpen = false;
        if (OnComparePlans is { } cb)
        {
            cb();
            SyncSnoozeMenuImperative();
            return;
        }
        var labels = EffectiveLabels;
        ShowNote(labels.PlansNote);
    }

    /// <summary>Raises <see cref="OnManageBilling"/>; when unhandled, shows a 2.4 s simulated note.</summary>
    public void RequestManageBilling()
    {
        _snoozeMenuOpen = false;
        if (OnManageBilling is { } cb)
        {
            cb();
            SyncSnoozeMenuImperative();
            return;
        }
        var labels = EffectiveLabels;
        ShowNote(labels.BillingNote);
    }

    /// <summary>Dismisses the banner, announces dismissal, and folds according to <see cref="CollapseTo"/>.</summary>
    public void Dismiss()
    {
        _snoozeMenuOpen = false;
        var labels = EffectiveLabels;
        OnDismiss?.Invoke();
        Announce(labels.AnnounceDismissed);
        Fold();
    }

    /// <summary>Snoozes the banner for the chosen option, raises callbacks, announces, and folds.</summary>
    public void Snooze(TrialSnoozeOption option)
    {
        _snoozeMenuOpen = false;
        var clock = TimeProvider ?? TimeProvider.System;
        var labels = EffectiveLabels;
        var (days, _, _) = TrialBannerMath.Resolve(_daysLeft, _endsAt, clock);
        var until = TrialBannerMath.SnoozeUntil(option, days, WarnAt, clock);
        int snoozeDays = TrialBannerMath.SnoozeDaysCount(option, days, WarnAt);

        OnSnoozed?.Invoke(new TrialSnoozedEventArgs(option, until));
        OnSnoozeDays?.Invoke(snoozeDays);
        var date = TrialBannerMath.LocalDate(until, clock);
        Announce(_workspaceExample && OnSnoozed is null && OnSnoozeDays is null
            ? "Snoozed until " + date.ToString("ddd, MMM d", CultureInfo.InvariantCulture) + ". Simulated, nothing was saved."
            : labels.AnnounceSnoozed(labels.Date(date)));
        Fold();
    }

    /// <summary>Clears any active simulated note immediately.</summary>
    public void ClearNote() => ClearNoteInternal(refresh: true);

    private void ClearNoteInternal(bool refresh)
    {
        _noteTimerActive = false;
        _noteRemaining = 0.0;
        if (_note is null) return;
        _note = null;
        if (refresh)
        {
            Refresh(animate: true);
        }
    }

    private void ShowNote(string text)
    {
        _note = text;
        Announce(text);
        if (NoteDuration > TimeSpan.Zero)
        {
            _noteTimerActive = true;
            _noteRemaining = NoteDuration.TotalSeconds;
        }
        Refresh(animate: true);
        EnsureAnimationLoop();
    }

    private void Fold()
    {
        if (_variant == TrialBannerVariant.Pill)
        {
            _popoverOpen = false;
            if (_collapseTo == TrialBannerCollapse.None)
            {
                _collapsed = true;
            }
            Refresh(animate: true);
            return;
        }
        _collapsed = true;
        Refresh(animate: true);
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _unmounted = false;
        ArcThemeManager.Changed += _themeChangedAction;

        if (!_initialized)
        {
            SyncInitialProps();
        }
        Refresh(animate: false);
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        ArcThemeManager.Changed -= _themeChangedAction;
        StopAnimationLoop();
        _simulatedBillingActive = false;
        _noteTimerActive = false;
        _billingCts?.Cancel();
        _glyphs.Clear();
    }

    private void SyncInitialProps()
    {
        _initialized = true;
        _variant = Variant;
        _daysLeft = DaysLeft;
        _endsAt = EndsAt;
        _upgraded = IsUpgraded;
        _collapsed = IsCollapsed;
        _collapseTo = CollapseTo;
        _compactWidthOverride = CompactWidthOverride;
        _isCompact = _compactWidthOverride.HasValue && TrialBannerToken.IsCompact(_compactWidthOverride.Value);

        var clock = TimeProvider ?? TimeProvider.System;
        var (days, _, ended) = TrialBannerMath.Resolve(_daysLeft, _endsAt, clock);
        var status = !HasTrial ? TrialStatus.Active : TrialBannerMath.StatusOf(days, ended, WarnAt, _upgraded);
        _status = status;
        _stage.Initialize(TargetFace(), status);
    }

    // ---- Single-pass Build (BuildCount == 1 strictly) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? TrialBannerLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        if (!_initialized)
        {
            SyncInitialProps();
        }

        if (_workspaceExample)
        {
            Refresh(animate: false);
            return new WorkspaceView { Owner = this };
        }

        var features = Features ?? DefaultFeatures;
        var labels = EffectiveLabels;

        _featureIconRefs.Clear();
        _featureLabelRefs.Clear();
        _featureIconEngines.Clear();

        // 1. Banner face (slim horizontal row, responsive compact < 600 px)
        var bannerRingSurface = new DrawingSurface(ctx =>
            _bannerRing.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, _glyphs))
        {
            Ref = _bannerRingRef,
            Width = (float)TrialBannerToken.BannerRingSize,
            Height = (float)TrialBannerToken.BannerRingSize,
            Style = "width: 32px; height: 32px;",
            Class = "block shrink-0",
        };

        var bannerCopySurface = new DrawingSurface(ctx =>
            _bannerCopy.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _bannerCopyRef,
            Style = "width: 100%; height: 38px;",
            Class = "block flex-1 min-w-0",
        };

        var bannerPrimaryLabelSurface = new DrawingSurface(ctx =>
            _bannerPrimaryLabel.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _bannerPrimaryLabelRef,
            Width = 148f,
            Height = (float)TrialBannerToken.ActionHeight,
            Style = "width: 148px; height: 30px;",
            Class = "block",
        };

        var bannerPrimaryBtn = new UIButton
        {
            Ref = _bannerPrimaryBtnRef,
            Class = "inline-flex h-[30px] items-center justify-center rounded-control px-3 text-[13px] font-medium cursor-pointer shrink-0",
            OnClick = _ => OnPrimaryClick(),
            Children = [bannerPrimaryLabelSurface],
        };
        bannerPrimaryBtn.Attributes["type"] = "button";
        bannerPrimaryBtn.Attributes["data-face-action"] = "banner-primary";

        var bannerCompareBtn = new UIButton
        {
            Ref = _bannerCompareBtnRef,
            Class = "inline-flex h-[30px] items-center justify-center rounded-control border border-border-subtle bg-transparent px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer shrink-0",
            OnClick = _ => RequestComparePlans(),
            Children = [new UIText(labels.ComparePlans)],
        };
        bannerCompareBtn.Attributes["type"] = "button";
        bannerCompareBtn.Attributes["data-face-action"] = "banner-compare";

        var bannerActions = new Div
        {
            Ref = _bannerActionsRef,
            Class = "flex items-center gap-2 shrink-0",
            Children = [bannerCompareBtn, bannerPrimaryBtn],
        };

        var bannerSnoozeBtn = BuildToolButton(_bannerSnoozeBtnRef, ArcIcons.Clock, labels.Snooze, "banner-snooze", ToggleSnoozeMenu);
        var bannerDismissBtn = BuildToolButton(_bannerDismissBtnRef, ArcIcons.X, labels.Dismiss, "banner-dismiss", Dismiss);

        var bannerTools = new Div
        {
            Class = "flex items-center gap-0.5 shrink-0",
            Children = [bannerSnoozeBtn, bannerDismissBtn],
        };

        var bannerLead = new Div
        {
            Ref = _bannerLeadRef,
            Class = "flex min-w-0 items-center gap-3",
            Children = [bannerRingSurface, bannerCopySurface],
        };
        var bannerRow = new Div
        {
            Ref = _bannerRowRef,
            Class = "flex items-center gap-3 w-full",
            Children = [bannerLead, bannerActions, bannerTools],
        };

        var bannerFace = new Div
        {
            Ref = _bannerFaceRef,
            Class = "w-full",
            Style = "padding: 10px 10px 10px 12px; min-height: 56px;",
            Children = [bannerRow],
        };
        bannerFace.Attributes["data-face"] = "banner";

        // 2. Card face (sidebar card up to 340 px, also reused inside Pill's 300 px popover)
        var cardRingSurface = new DrawingSurface(ctx =>
            _cardRing.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, _glyphs))
        {
            Ref = _cardRingRef,
            Width = (float)TrialBannerToken.CardRingSize,
            Height = (float)TrialBannerToken.CardRingSize,
            Style = "width: 44px; height: 44px;",
            Class = "block shrink-0",
        };

        var cardCopySurface = new DrawingSurface(ctx =>
            _cardCopy.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _cardCopyRef,
            Style = "width: 100%; height: 38px;",
            Class = "block flex-1 min-w-0",
        };

        var cardSnoozeBtn = BuildToolButton(_cardSnoozeBtnRef, ArcIcons.Clock, labels.Snooze, "card-snooze", ToggleSnoozeMenu);
        var cardDismissBtn = BuildToolButton(_cardDismissBtnRef, ArcIcons.X, labels.Dismiss, "card-dismiss", Dismiss);

        var cardHeader = new Div
        {
            Class = "flex items-start gap-3 w-full",
            Children =
            [
                cardRingSurface,
                new Div { Class = "flex-1 min-w-0 py-0.5", Children = [cardCopySurface] },
                new Div { Class = "flex items-center gap-0.5 shrink-0", Children = [cardSnoozeBtn, cardDismissBtn] },
            ],
        };

        var cardLeadSurface = new DrawingSurface(ctx =>
            _cardLead.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _cardLeadRef,
            Style = "width: 100%; height: 18px;",
            Class = "block",
        };

        var featureRows = new NodeList(features.Count);
        for (int i = 0; i < features.Count; i++)
        {
            var feat = features[i];
            var iconRef = new Ref<Element>();
            var labelRef = new Ref<Element>();
            var iconEngine = new TrialBannerFeatureIconEngine(feat.Icon);
            _featureIconRefs.Add(iconRef);
            _featureLabelRefs.Add(labelRef);
            _featureIconEngines.Add(iconEngine);

            var capturedEngine = iconEngine;
            var iconSurface = new DrawingSurface(ctx =>
                capturedEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, _glyphs))
            {
                Ref = iconRef,
                Width = (float)TrialBannerToken.FeatureIconSize,
                Height = (float)TrialBannerToken.FeatureIconSize,
                Style = "width: 14px; height: 14px; margin-top: 2px;",
                Class = "block shrink-0",
            };

            var rowTextChildren = new NodeList(2)
            {
                new Span
                {
                    Ref = labelRef,
                    Class = "text-[13px] leading-[18px] text-foreground",
                    Children = [new UIText(feat.Label)],
                },
            };
            if (!string.IsNullOrEmpty(feat.Detail))
            {
                rowTextChildren.Add(new Span
                {
                    Class = "text-[13px] leading-[18px] text-muted ml-2",
                    Children = [new UIText(feat.Detail)],
                });
            }

            var featRow = new Div
            {
                Key = feat.Id ?? ("feat-" + i.ToString(CultureInfo.InvariantCulture)),
                Class = "flex items-start gap-2",
                Children =
                [
                    iconSurface,
                    new Div { Class = "flex-1 min-w-0", Children = rowTextChildren },
                ],
            };
            featureRows.Add(featRow);
        }

        var cardFeaturesSection = new Div
        {
            Ref = _cardFeaturesSectionRef,
            Class = "flex flex-col gap-2",
            Children = [cardLeadSurface, new Div { Class = "flex flex-col gap-2", Children = featureRows }],
        };
        cardFeaturesSection.Attributes["data-slot"] = "arc-trial-banner-features";

        var cardPrimaryLabelSurface = new DrawingSurface(ctx =>
            _cardPrimaryLabel.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _cardPrimaryLabelRef,
            Style = "width: 100%; height: 30px;",
            Class = "block",
        };

        var cardPrimaryBtn = new UIButton
        {
            Ref = _cardPrimaryBtnRef,
            Class = "inline-flex h-[30px] w-full items-center justify-center rounded-control px-3 text-[13px] font-medium cursor-pointer",
            OnClick = _ => OnPrimaryClick(),
            Children = [cardPrimaryLabelSurface],
        };
        cardPrimaryBtn.Attributes["type"] = "button";
        cardPrimaryBtn.Attributes["data-face-action"] = "card-primary";

        var cardCompareBtn = new UIButton
        {
            Ref = _cardCompareBtnRef,
            Class = "inline-flex h-[30px] w-full items-center justify-center rounded-control border border-border-subtle bg-transparent px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => RequestComparePlans(),
            Children = [new UIText(labels.ComparePlans)],
        };
        cardCompareBtn.Attributes["type"] = "button";
        cardCompareBtn.Attributes["data-face-action"] = "card-compare";

        var cardNoteSurface = new DrawingSurface(ctx =>
            _cardNote.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _cardNoteRef,
            Style = "width: 100%; height: 16px;",
            Class = "block",
        };

        var cardActions = new Div
        {
            Class = "flex flex-col gap-1.5 w-full",
            Children = [cardPrimaryBtn, cardCompareBtn, cardNoteSurface],
        };

        var cardFace = new Div
        {
            Ref = _cardFaceRef,
            Class = "flex flex-col gap-3.5 w-full",
            Style = "padding: 16px; max-width: 340px;",
            Children = [cardHeader, cardFeaturesSection, cardActions],
        };
        cardFace.Attributes["data-face"] = "card";

        // 3. Pill face (30 px capsule: 18 px ring + crossfading label)
        var pillRingSurface = new DrawingSurface(ctx =>
            _pillRing.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens, _glyphs))
        {
            Ref = _pillRingRef,
            Width = (float)TrialBannerToken.PillRingSize,
            Height = (float)TrialBannerToken.PillRingSize,
            Style = "width: 18px; height: 18px;",
            Class = "block shrink-0",
        };

        var pillLabelSurface = new DrawingSurface(ctx =>
            _pillLabel.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _pillLabelRef,
            Width = 104f,
            Height = (float)TrialBannerToken.PillHeight,
            Style = "width: 104px; height: 30px;",
            Class = "block",
        };

        var pillBtn = new UIButton
        {
            Ref = _pillBtnRef,
            Class = "inline-flex h-[30px] items-center gap-[7px] rounded-pill bg-transparent pl-1.5 pr-3 text-xs font-medium text-foreground hover:bg-surface-muted/60 cursor-pointer",
            OnClick = _ => OnPillClick(),
            Children = [pillRingSurface, pillLabelSurface],
        };
        pillBtn.Attributes["type"] = "button";
        pillBtn.Attributes["data-slot"] = "arc-trial-banner-pill";

        var pillFace = new Div
        {
            Ref = _pillFaceRef,
            Class = "inline-flex",
            Children = [pillBtn],
        };
        pillFace.Attributes["data-face"] = "pill";

        // 4. Stage shell (one morphing surface behind the active face)
        var popoverHost = new Div
        {
            Ref = _popoverHostRef,
            Class = "w-full",
            Children = [cardFace],
        };
        popoverHost.Attributes["data-slot"] = "arc-trial-banner-popover";

        var stageShell = new Div
        {
            Ref = _stageShellRef,
            Class = "relative border border-border bg-surface shadow-resting overflow-hidden",
            Children = [bannerFace, pillFace, popoverHost],
        };
        stageShell.Attributes["data-slot"] = "arc-trial-banner-stage";

        // 5. Snooze dropdown menu (3 dynamic options, toggled imperatively)
        var snoozeMenu = BuildSnoozeMenu(labels);

        // 6. Polite live region
        var announcer = new Div
        {
            Ref = _announcerRef,
            Style = "position: absolute; width: 1px; height: 1px; overflow: hidden; opacity: 0; pointer-events: none;",
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-trial-banner-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            Class = "relative flex flex-col items-start w-full",
            OnKeyDown = OnRootKeyDown,
            Children =
            [
                stageShell,
                snoozeMenu,
                announcer,
                new DrawingSurface
                {
                    Class = "pointer-events-none absolute inset-x-0 top-0 h-px",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Width <= 0) return;
                        _measuredWidth = box.Width;
                        if (!_compactWidthOverride.HasValue) ApplyWidth(box.Width);
                    },
                },
            ],
        };
        root.Attributes["role"] = "region";

        return ArcSpecialAiParts.Style(root, "arc-trial-banner", null, Class, Rest);
    }

    private UIButton BuildToolButton(Ref<Element> elRef, AwAUI.Svg.SvgDocument icon, string label, string faceAction, Action onClick)
    {
        var btn = new UIButton
        {
            Ref = elRef,
            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcSpecialAiParts.Glyph(icon, "size-4")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        btn.Attributes["data-face-action"] = faceAction;
        return btn;
    }

    private Div BuildSnoozeMenu(TrialBannerLabels labels)
    {
        var optTomorrow = BuildSnoozeRow(
            _snoozeOptTomorrowRef,
            ArcIcons.Clock,
            new UIText(labels.SnoozeTomorrow),
            TrialSnoozeOption.Tomorrow);

        var optThreeDays = BuildSnoozeRow(
            _snoozeOptThreeDaysRef,
            ArcIcons.Clock,
            new UIText(labels.SnoozeThreeDays),
            TrialSnoozeOption.ThreeDays);

        var warningLabelSurface = new DrawingSurface(ctx =>
            _snoozeWarningLabel.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), CurrentTokens))
        {
            Ref = _snoozeOptWarningLabelRef,
            Style = "width: 210px; height: 20px;",
            Class = "block",
        };

        var optWarning = BuildSnoozeRow(
            _snoozeOptWarningRef,
            ArcIcons.Bell,
            warningLabelSurface,
            TrialSnoozeOption.UntilWarning);

        var menu = new Div
        {
            Ref = _snoozeMenuRef,
            Class = "mt-1.5 flex flex-col gap-0.5 rounded-panel border border-border bg-surface p-1 shadow-resting",
            Style = "display: none; min-width: 220px;",
            Children = [optTomorrow, optThreeDays, optWarning],
        };
        menu.Attributes["role"] = "menu";
        menu.Attributes["aria-label"] = labels.Snooze;
        menu.Attributes["data-slot"] = "arc-trial-banner-snooze-menu";
        return menu;
    }

    private UIButton BuildSnoozeRow(Ref<Element> elRef, AwAUI.Svg.SvgDocument icon, Node content, TrialSnoozeOption option)
    {
        var btn = new UIButton
        {
            Ref = elRef,
            Class = "flex w-full items-center gap-2 rounded-control px-2.5 py-1.5 text-[13px] text-foreground hover:bg-surface-muted cursor-pointer text-left",
            OnClick = _ => Snooze(option),
            Children = [ArcSpecialAiParts.Glyph(icon, "size-4 shrink-0 text-secondary"), content],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "menuitem";
        btn.Attributes["data-slot"] = "arc-trial-banner-snooze-option";
        btn.Attributes["data-option"] = option.ToString();
        return btn;
    }

    // ---- Interactions ----

    private void OnPrimaryClick()
    {
        if (_status == TrialStatus.Upgraded)
        {
            RequestManageBilling();
        }
        else
        {
            _ = AddPaymentAsync();
        }
    }

    private void OnPillClick()
    {
        if (_variant == TrialBannerVariant.Pill && !_collapsed)
        {
            ToggleDetails();
            return;
        }
        _collapsed = false;
        Refresh(animate: true);
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (_snoozeMenuOpen)
            {
                CloseSnoozeMenu();
            }
            else if (_popoverOpen)
            {
                _popoverOpen = false;
                Refresh(animate: true);
            }
        }
    }

    // ---- Core imperative refresh (0 DOM rebuilds) ----

    private TrialBannerFace TargetFace()
    {
        if (_variant == TrialBannerVariant.Pill)
        {
            return _collapsed && _collapseTo == TrialBannerCollapse.None
                ? TrialBannerFace.None
                : TrialBannerFace.Pill;
        }
        if (_collapsed)
        {
            return _collapseTo == TrialBannerCollapse.Pill
                ? TrialBannerFace.Pill
                : TrialBannerFace.None;
        }
        return _variant == TrialBannerVariant.Card
            ? TrialBannerFace.Card
            : TrialBannerFace.Banner;
    }

    private void Refresh(bool animate)
    {
        if (_unmounted) return;

        var clock = TimeProvider ?? TimeProvider.System;
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;

        var (days, endDate, ended) = TrialBannerMath.Resolve(_daysLeft, _endsAt, clock);
        bool empty = !HasTrial;
        var status = empty
            ? TrialStatus.Active
            : TrialBannerMath.StatusOf(days, ended, WarnAt, _upgraded);
        _status = status;

        var targetFace = TargetFace();
        _stage.Sync(targetFace, status, animate, motion);

        string plan = Plan ?? string.Empty;
        string loss = LossSummary ?? string.Empty;
        string workspace = string.IsNullOrWhiteSpace(Workspace) ? labels.DefaultWorkspace : Workspace;
        string daysText = labels.Days(days);
        string dateText = labels.Date(endDate);
        string endDay = TrialBannerMath.EndDay(days, endDate, labels);

        string? message = _phase switch
        {
            TrialBillingPhase.Busy => labels.Opening,
            TrialBillingPhase.Failed => labels.Failed,
            _ => _note,
        };
        bool isError = _phase == TrialBillingPhase.Failed;
        bool isBusy = _phase == TrialBillingPhase.Busy;

        if (_workspaceExample)
        {
            SyncWorkspace(days, endDate, daysText, dateText, endDay, status, empty, animate, motion);
            return;
        }

        // Banner copy
        var (bannerTitle, bannerDetail) = status switch
        {
            _ when empty => (labels.EmptyTitle, string.Empty),
            TrialStatus.Warning => (labels.WarningTitle(plan, endDay), labels.WarningDetail(days, loss)),
            TrialStatus.Expired => (labels.ExpiredTitle(plan), labels.ExpiredDetail(workspace, loss)),
            TrialStatus.Upgraded => (labels.UpgradedTitle(plan), labels.UpgradedDetail(workspace, loss)),
            _ => (labels.ActiveTitle(daysText, plan), labels.ActiveDetail(loss, dateText)),
        };
        _bannerCopy.Sync(bannerTitle, message ?? bannerDetail, _isCompact, isError, animate, motion);

        // Card copy
        string cardHeading = empty ? labels.EmptyTitle : labels.Region(plan);
        string cardDetail = status switch
        {
            _ when empty => string.Empty,
            TrialStatus.Warning => labels.CardWarning(TrialBannerMath.Capitalize(endDay), dateText),
            TrialStatus.Expired => labels.CardExpired(dateText),
            TrialStatus.Upgraded => labels.CardUpgraded(plan),
            _ => labels.CardActive(daysText, dateText),
        };
        string cardLead = status switch
        {
            _ when empty => string.Empty,
            TrialStatus.Expired => labels.LostLead(workspace),
            TrialStatus.Upgraded => labels.KeptLead(workspace),
            _ => labels.KeepLead,
        };
        _cardCopy.Sync(cardHeading, cardDetail, compactWrap: false, detailIsError: false, animate, motion);
        _cardLead.Sync(cardLead, animate, motion);
        _cardNote.Sync(message ?? string.Empty, animate, motion, busy: false, isPrimaryFilled: false, isError: isError);

        // Pill copy
        string pillText = status switch
        {
            _ when empty => labels.EmptyPill,
            TrialStatus.Warning => labels.PillWarning(endDay),
            TrialStatus.Expired => labels.PillExpired,
            TrialStatus.Upgraded => labels.PillUpgraded(plan),
            _ => labels.PillActive(daysText),
        };
        _pillLabel.Sync(pillText, animate, motion);

        // Primary CTA label + spinner
        bool upgraded = status == TrialStatus.Upgraded;
        string primaryText = upgraded
            ? labels.ManageBilling
            : _phase == TrialBillingPhase.Failed
                ? labels.TryAgain
                : labels.AddPayment;
        _bannerPrimaryLabel.Sync(primaryText, animate, motion, busy: isBusy, isPrimaryFilled: !upgraded);
        _cardPrimaryLabel.Sync(primaryText, animate, motion, busy: isBusy, isPrimaryFilled: !upgraded);

        // Rings (0.24 s bounce-free spring)
        double ringFill = empty ? 0.0 : TrialBannerMath.RingValue(status, days, TrialDays);
        _bannerRing.Sync(ringFill, status, days, empty, animate, motion);
        _cardRing.Sync(ringFill, status, days, empty, animate, motion);
        _pillRing.Sync(ringFill, status, days, empty, animate, motion);

        // Feature row icons & text tones
        for (int i = 0; i < _featureIconEngines.Count; i++)
        {
            _featureIconEngines[i].SetStatus(status);
            InvalidateSurface(_featureIconRefs[i]);
            if (_featureLabelRefs[i].Current is { } lblEl)
            {
                var tokens = CurrentTokens;
                lblEl.SetStyleOverride("color",
                    ArcSpecialAiParts.CssColor(status == TrialStatus.Expired ? tokens.TextSecondary : tokens.Foreground));
            }
        }

        // Snooze warning option date label
        var warnDate = labels.Date(TrialBannerMath.WarningStarts(days, WarnAt, clock));
        _snoozeWarningLabel.Sync(labels.SnoozeUntilWarning(warnDate), animate: false, motion);

        // Apply imperative DOM attributes & styles
        SyncDomImperative(targetFace, status, empty, upgraded, isBusy, primaryText, pillText, labels, plan);
        SyncSnoozeMenuImperative();
        InvalidateAllSurfaces();
        EnsureAnimationLoop();
    }

    private void SyncDomImperative(
        TrialBannerFace targetFace,
        TrialStatus status,
        bool empty,
        bool upgraded,
        bool isBusy,
        string primaryText,
        string pillText,
        TrialBannerLabels labels,
        string plan)
    {
        var tokens = CurrentTokens;
        bool folded = _variant != TrialBannerVariant.Pill && _collapsed;
        bool showCardInPopover = targetFace == TrialBannerFace.Pill && _variant == TrialBannerVariant.Pill && _popoverOpen;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("aria-label", empty ? labels.EmptyTitle : labels.Region(plan));
            rootEl.SetAttributeOverride("data-variant", _variant.ToString());
            rootEl.SetAttributeOverride("data-status", status.ToString());
            rootEl.SetAttributeOverride("data-phase", _phase.ToString());
            rootEl.SetAttributeOverride("data-folded", folded ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact", _isCompact ? "true" : "false");
            rootEl.SetAttributeOverride("data-popover", showCardInPopover ? "true" : "false");
            rootEl.SetStyleOverride("display", targetFace == TrialBannerFace.None ? "none" : "flex");
        }

        ApplyStageSurfaceImperative(targetFace, showCardInPopover);

        // Compact banner row layout (< 600 px)
        if (_bannerRowRef.Current is { } rowEl)
        {
            rowEl.SetStyleOverride("flex-wrap", _isCompact ? "wrap" : "nowrap");
            rowEl.SetStyleOverride("row-gap", _isCompact ? "10px" : "0px");
        }
        if (_bannerLeadRef.Current is { } lead)
        {
            lead.SetStyleOverride("width", _isCompact ? "100%" : "0px");
            lead.SetStyleOverride("flex-grow", _isCompact ? "0" : "1");
        }
        if (_bannerCopyRef.Current is { } bCopyEl)
        {
            bCopyEl.SetStyleOverride("height", _isCompact ? "56px" : "38px");
        }
        if (_bannerActionsRef.Current is { } bActEl)
        {
            bActEl.SetStyleOverride("max-width", "100%");
            bActEl.SetStyleOverride("flex-wrap", _isCompact ? "wrap" : "nowrap");
        }

        // Card features section visibility (hidden when empty)
        var features = Features ?? DefaultFeatures;
        if (_cardFeaturesSectionRef.Current is { } featSecEl)
        {
            featSecEl.SetStyleOverride("display", (!empty && features.Count > 0) ? "flex" : "none");
        }

        // Action buttons styling & active data-slot routing (so FindBySlot always hits the visible face!)
        bool bannerActive = targetFace == TrialBannerFace.Banner;
        bool cardActive = targetFace == TrialBannerFace.Card || showCardInPopover;

        var clock = TimeProvider ?? TimeProvider.System;
        var (days, _, _) = TrialBannerMath.Resolve(_daysLeft, _endsAt, clock);
        var snoozeOpts = TrialBannerMath.SnoozeOptions(status, days, WarnAt);
        bool showSnooze = !empty && IsSnoozable && snoozeOpts.Count > 0;

        SyncFaceActions(
            _bannerPrimaryBtnRef, _bannerCompareBtnRef, _bannerSnoozeBtnRef, _bannerDismissBtnRef,
            isActiveFace: bannerActive, empty, upgraded, isBusy, showSnooze, primaryText, labels, tokens);
        SyncFaceActions(
            _cardPrimaryBtnRef, _cardCompareBtnRef, _cardSnoozeBtnRef, _cardDismissBtnRef,
            isActiveFace: cardActive, empty, upgraded, isBusy, showSnooze, primaryText, labels, tokens);

        if (_pillBtnRef.Current is { } pillEl)
        {
            string pillAria = (empty ? labels.EmptyTitle : labels.Region(plan) + ", " + pillText) + ". " + labels.OpenDetails;
            pillEl.SetAttributeOverride("aria-label", pillAria);
            pillEl.SetAttributeOverride("aria-expanded", showCardInPopover ? "true" : "false");
        }
    }

    private void SyncFaceActions(
        Ref<Element> primaryRef,
        Ref<Element> compareRef,
        Ref<Element> snoozeRef,
        Ref<Element> dismissRef,
        bool isActiveFace,
        bool empty,
        bool upgraded,
        bool isBusy,
        bool showSnooze,
        string primaryText,
        TrialBannerLabels labels,
        ArcDesignTokens tokens)
    {
        if (primaryRef.Current is { } pEl)
        {
            pEl.SetStyleOverride("display", empty ? "none" : "inline-flex");
            pEl.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(upgraded ? tokens.SurfaceMuted : tokens.Accent));
            pEl.SetStyleOverride("color", ArcSpecialAiParts.CssColor(upgraded ? tokens.Foreground : tokens.AccentForeground));
            pEl.SetStyleOverride("border", upgraded ? "1px solid " + ArcSpecialAiParts.CssColor(tokens.Border) : "none");
            pEl.SetStyleOverride("opacity", isBusy ? "0.85" : "1");
            pEl.SetAttributeOverride("aria-label", primaryText);
            pEl.SetAttributeOverride("aria-busy", isBusy ? "true" : "false");
            pEl.SetAttributeOverride("data-slot", isActiveFace ? "arc-trial-banner-primary" : "arc-trial-banner-primary-hidden");
        }
        if (compareRef.Current is { } cEl)
        {
            cEl.SetStyleOverride("display", (!empty && !upgraded) ? "inline-flex" : "none");
            cEl.SetAttributeOverride("aria-label", labels.ComparePlans);
            cEl.SetAttributeOverride("data-slot", isActiveFace ? "arc-trial-banner-compare" : "arc-trial-banner-compare-hidden");
        }
        if (snoozeRef.Current is { } sEl)
        {
            sEl.SetStyleOverride("display", showSnooze ? "inline-flex" : "none");
            sEl.SetAttributeOverride("aria-expanded", _snoozeMenuOpen ? "true" : "false");
            sEl.SetAttributeOverride("data-slot", isActiveFace ? "arc-trial-banner-snooze" : "arc-trial-banner-snooze-hidden");
        }
        if (dismissRef.Current is { } dEl)
        {
            dEl.SetStyleOverride("display", IsDismissible ? "inline-flex" : "none");
            dEl.SetAttributeOverride("data-slot", isActiveFace ? "arc-trial-banner-dismiss" : "arc-trial-banner-dismiss-hidden");
        }
    }

    private void ApplyStageSurfaceImperative(TrialBannerFace targetFace, bool showCardInPopover)
    {
        var tokens = CurrentTokens;
        var bg = _stage.CurrentSurfaceColor(tokens);
        double radius = _stage.CurrentRadius;

        if (_stageShellRef.Current is { } shellEl)
        {
            shellEl.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(bg));
            shellEl.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(tokens.Border));
            shellEl.SetStyleOverride("border-radius", showCardInPopover
                ? "18px"
                : FormattableString.Invariant($"{radius:0.##}px"));
            shellEl.SetStyleOverride("width", targetFace switch
            {
                TrialBannerFace.Banner => "100%",
                TrialBannerFace.Card => "100%",
                TrialBannerFace.Pill when showCardInPopover => "300px",
                _ => "auto",
            });
            shellEl.SetStyleOverride("max-width", targetFace switch
            {
                TrialBannerFace.Card => "340px",
                TrialBannerFace.Pill when showCardInPopover => "300px",
                _ => "100%",
            });
        }

        // Face visibility & crossfade opacity (Banner, Pill, Card/Popover)
        double activeOp = _stage.ActiveOpacity;
        double leavingOp = _stage.LeavingOpacity;

        ApplyFaceVisibility(_bannerFaceRef, TrialBannerFace.Banner, targetFace, activeOp, leavingOp);
        ApplyFaceVisibility(_pillFaceRef, TrialBannerFace.Pill, targetFace, activeOp, leavingOp);

        if (_popoverHostRef.Current is { } popEl)
        {
            bool showCardDirectly = targetFace == TrialBannerFace.Card || _stage.LeavingFace == TrialBannerFace.Card;
            bool visible = showCardDirectly || showCardInPopover;
            double op = showCardInPopover
                ? 1.0
                : targetFace == TrialBannerFace.Card
                    ? activeOp
                    : leavingOp;
            popEl.SetStyleOverride("display", visible ? "block" : "none");
            popEl.SetStyleOverride("opacity", FormattableString.Invariant($"{op:0.###}"));
            popEl.SetStyleOverride("border-top", showCardInPopover ? "1px solid " + ArcSpecialAiParts.CssColor(tokens.BorderSubtle) : "none");
        }
    }

    private void ApplyFaceVisibility(
        Ref<Element> faceRef,
        TrialBannerFace face,
        TrialBannerFace targetFace,
        double activeOp,
        double leavingOp)
    {
        if (faceRef.Current is not { } el) return;
        bool isTarget = targetFace == face;
        bool isLeaving = _stage.LeavingFace == face && leavingOp > 0.01;
        bool visible = isTarget || isLeaving;
        double op = isTarget ? activeOp : leavingOp;

        el.SetStyleOverride("display", visible ? (face == TrialBannerFace.Pill ? "inline-flex" : "block") : "none");
        el.SetStyleOverride("opacity", FormattableString.Invariant($"{op:0.###}"));
        el.SetStyleOverride("pointer-events", isTarget ? "auto" : "none");
    }

    private void SyncSnoozeMenuImperative()
    {
        if (_workspaceExample)
        {
            _workspaceView?.Refresh();
            return;
        }
        if (_snoozeMenuRef.Current is not { } menuEl) return;

        var clock = TimeProvider ?? TimeProvider.System;
        var (days, _, _) = TrialBannerMath.Resolve(_daysLeft, _endsAt, clock);
        var options = TrialBannerMath.SnoozeOptions(_status, days, WarnAt);
        bool visible = _snoozeMenuOpen && HasTrial && IsSnoozable && options.Count > 0;

        menuEl.SetStyleOverride("display", visible ? "flex" : "none");

        bool hasTomorrow = false;
        bool hasThreeDays = false;
        bool hasUntilWarning = false;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i] == TrialSnoozeOption.Tomorrow) hasTomorrow = true;
            else if (options[i] == TrialSnoozeOption.ThreeDays) hasThreeDays = true;
            else if (options[i] == TrialSnoozeOption.UntilWarning) hasUntilWarning = true;
        }

        _snoozeOptTomorrowRef.Current?.SetStyleOverride("display", hasTomorrow ? "flex" : "none");
        _snoozeOptThreeDaysRef.Current?.SetStyleOverride("display", hasThreeDays ? "flex" : "none");
        _snoozeOptWarningRef.Current?.SetStyleOverride("display", hasUntilWarning ? "flex" : "none");
        if (hasUntilWarning)
        {
            InvalidateSurface(_snoozeOptWarningLabelRef);
        }
    }

    private void Announce(string text)
    {
        _lastAnnouncement = text;
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    // ---- Unified UIClock animation loop (0 timers when settled/unmounted) ----

    private void OnThemeChanged(ArcThemeState _)
    {
        if (_unmounted) return;
        _glyphs.Clear();
        Refresh(animate: false);
    }

    private bool NeedsAnimationLoop()
    {
        if (_simulatedBillingActive || _noteTimerActive) return true;
        if (_phase == TrialBillingPhase.Busy && EffectiveMotionLevel == ArcMotionLevel.Full) return true;
        if (_stage.IsAnimating) return true;
        if (_bannerRing.IsAnimating || _cardRing.IsAnimating || _pillRing.IsAnimating) return true;
        if (_bannerCopy.IsAnimating || _cardCopy.IsAnimating) return true;
        if (_cardLead.IsAnimating || _cardNote.IsAnimating || _pillLabel.IsAnimating) return true;
        if (_bannerPrimaryLabel.IsAnimating || _cardPrimaryLabel.IsAnimating) return true;
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_unmounted || _animLoop is not null || !NeedsAnimationLoop())
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null) return;
        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopAnimationLoop()
    {
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        if (_unmounted) return;

        var clock = Root?.Clock;
        if (clock is null) return;

        var now = clock.Now;
        double dt = _hasLastFrameTime ? Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, 0.1) : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;

        var motion = EffectiveMotionLevel;

        // 1. Simulated billing 900 ms timer
        if (_simulatedBillingActive)
        {
            _simulatedBillingRemaining -= dt;
            if (_simulatedBillingRemaining <= 0.0)
            {
                CompleteUpgrade(simulated: true);
            }
        }

        // 2. Simulated note 2400 ms timer
        if (_noteTimerActive)
        {
            _noteRemaining -= dt;
            if (_noteRemaining <= 0.0)
            {
                ClearNoteInternal(refresh: true);
            }
        }

        // 3. Step stage morph & color transition
        if (_stage.Step(dt, motion))
        {
            var face = TargetFace();
            bool showCardInPopover = face == TrialBannerFace.Pill && _variant == TrialBannerVariant.Pill && _popoverOpen;
            if (_workspaceExample) _workspaceView?.StepStage();
            else ApplyStageSurfaceImperative(face, showCardInPopover);
        }

        // 4. Step retained DrawingSurface engines
        if (_bannerRing.Step(dt, motion)) InvalidateSurface(_bannerRingRef);
        if (_cardRing.Step(dt, motion)) InvalidateSurface(_cardRingRef);
        if (_pillRing.Step(dt, motion)) InvalidateSurface(_pillRingRef);
        if (_bannerCopy.Step(dt, motion)) InvalidateSurface(_bannerCopyRef);
        if (_cardCopy.Step(dt, motion)) InvalidateSurface(_cardCopyRef);
        if (_cardLead.Step(dt, motion)) InvalidateSurface(_cardLeadRef);
        if (_cardNote.Step(dt, motion)) InvalidateSurface(_cardNoteRef);
        if (_pillLabel.Step(dt, motion)) InvalidateSurface(_pillLabelRef);
        if (_bannerPrimaryLabel.Step(dt, motion)) InvalidateSurface(_bannerPrimaryLabelRef);
        if (_cardPrimaryLabel.Step(dt, motion)) InvalidateSurface(_cardPrimaryLabelRef);

        // A timer completion can synchronously call Refresh, which starts the next frame.
        if (_animLoop is not null || _unmounted) return;
        if (NeedsAnimationLoop())
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_bannerRingRef);
        InvalidateSurface(_cardRingRef);
        InvalidateSurface(_pillRingRef);
        InvalidateSurface(_bannerCopyRef);
        InvalidateSurface(_cardCopyRef);
        InvalidateSurface(_cardLeadRef);
        InvalidateSurface(_cardNoteRef);
        InvalidateSurface(_pillLabelRef);
        InvalidateSurface(_bannerPrimaryLabelRef);
        InvalidateSurface(_cardPrimaryLabelRef);
        InvalidateSurface(_snoozeOptWarningLabelRef);
    }

    private static void InvalidateSurface(Ref<Element> r)
    {
        if (r.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }
}
