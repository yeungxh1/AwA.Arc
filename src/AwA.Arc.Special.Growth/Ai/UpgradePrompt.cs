using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Contextual SaaS quota-limit upgrade card (1:1 fidelity rebuild of official <c>TKCode.Arc.UpgradePrompt</c>)
/// engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Retained <see cref="DrawingSurface"/> header (36 px tinted badge with pop-swapped glyph, 18/24 semibold title, 2-line 14/20 description crossfading in place).</item>
///   <item>Retained <see cref="DrawingSurface"/> usage quota meter with 8 px clipped pill bar animating on <c>FillSpring (0.5 s, bounce 0)</c> so the rounded end never stretches, settling to the new plan limit in <c>Success</c> green upon upgrade.</item>
///   <item>Retained <see cref="DrawingSurface"/> rolling price odometer (<c>PriceRoll = Spring(0.30 s, bounce 0)</c>) with tabular numerals and per-digit vertical reel clip, paired with a bounce-free spring gliding Monthly ↔ Yearly billing toggle and automatic savings badge.</item>
///   <item>Constant-height overlapping grid cell for Offer / Success / Reminder body and footer panels (100 ms exit, 100 ms delay + 160 ms enter with 4 px rise) so the card never changes size across states.</item>
///   <item>Async <see cref="UpgradeHandler"/> with rotating <c>LoaderCircle</c> spinner, cancellation on unmount/reset, error recovery (<c>Try again</c>) in the reserved billing-note slot, deterministic <see cref="UIClock"/> simulation, Light/Dark OKLCH parity, and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class UpgradePrompt : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly UpgradePromptPlan s_defaultPlan = new(
        "Pro",
        24m,
        19m,
        2000.0,
        [
            new("f-1", "2,000 AI credits every month"),
            new("f-2", "Priority frontier reasoning models"),
            new("f-3", "Unlimited workspace workflows & webhooks"),
        ],
        CurrencySymbol: "$",
        Limits:
        [
            new("AI credits", "2,000 / month"),
            new("Reasoning models", "Priority frontier"),
            new("Workflows & webhooks", "Unlimited"),
        ]);

    private static readonly UpgradePromptPlan s_noPlan = new(
        string.Empty,
        0m,
        0m,
        0.0,
        [],
        CurrencySymbol: "$",
        Limits: []);

    // ---- Element Refs (imperative zero-DOM-rebuild updates) ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerSurfaceRef = new();
    private readonly Ref<Element> _meterBlockRef = new();
    private readonly Ref<Element> _meterSurfaceRef = new();
    private readonly Ref<Element> _hairlineRef = new();
    private readonly Ref<Element> _bodyHostRef = new();
    private readonly Ref<Element> _priceRowRef = new();
    private readonly Ref<Element> _priceSurfaceRef = new();
    private readonly Ref<Element> _toggleWrapRef = new();
    private readonly Ref<Element> _togglePillSurfaceRef = new();
    private readonly AiTabStop _monthlyBtnRef = new();
    private readonly AiTabStop _yearlyBtnRef = new();
    private readonly Ref<Element> _noteErrorSurfaceRef = new();
    private readonly Ref<Element> _offerBodyRef = new();
    private readonly Ref<Element> _successBodyRef = new();
    private readonly Ref<Element> _successNoteSurfaceRef = new();
    private readonly Ref<Element> _reminderBodyRef = new();
    private readonly Ref<Element> _offerFooterRef = new();
    private readonly Ref<Element> _successFooterRef = new();
    private readonly Ref<Element> _reminderFooterRef = new();
    private readonly Ref<Element> _laterBtnRef = new();
    private readonly Ref<Element> _upgradeBtnRef = new();
    private readonly Ref<Element> _upgradeCtaSurfaceRef = new();
    private readonly Ref<Element> _continueBtnRef = new();
    private readonly Ref<Element> _reopenBtnRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // ---- Retained Rendering Engines ----
    private readonly UpgradePromptIconCache _iconCache = new();
    private readonly UpgradePromptHeaderEngine _headerEngine = new();
    private readonly UpgradePromptMeterEngine _meterEngine = new();
    private readonly UpgradePromptPriceEngine _priceEngine = new();
    private readonly UpgradePromptTogglePillEngine _togglePillEngine = new();
    private readonly UpgradePromptNoteErrorEngine _noteErrorEngine = new();
    private readonly UpgradePromptUpgradeCtaEngine _ctaEngine = new();
    private readonly UpgradePromptSuccessNoteEngine _successNoteEngine = new();
    private readonly UpgradePromptPanelChannel _bodyPanels = new();
    private readonly UpgradePromptPanelChannel _footerPanels = new();

    // ---- Cached Delegates (zero per-frame allocations) ----
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintHeaderAction;
    private readonly Action<DrawingSurfacePaintContext> _paintMeterAction;
    private readonly Action<DrawingSurfacePaintContext> _paintPriceAction;
    private readonly Action<DrawingSurfacePaintContext> _paintTogglePillAction;
    private readonly Action<DrawingSurfacePaintContext> _paintNoteErrorAction;
    private readonly Action<DrawingSurfacePaintContext> _paintUpgradeCtaAction;
    private readonly Action<DrawingSurfacePaintContext> _paintSuccessNoteAction;

    // ---- Backing fields for public properties ----
    private double _used = 480.0;
    private double _limit = 500.0;
    private string _unit = "AI credits";
    private string _resetsOn = "Nov 1";
    private UpgradePromptPlan? _plan;
    private bool _planExplicit;
    private UpgradePromptInterval _interval = UpgradePromptInterval.Yearly;
    private string? _title;
    private string? _description;
    private UpgradePromptLabels? _labels;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    // ---- Internal Mutable State (never triggers per-frame DOM rebuilds!) ----
    private UpgradePromptState _state = UpgradePromptState.Offer;
    private string? _errorMessage;
    private UpgradePromptSelection? _lastSelection;
    private bool _lastSimulated;
    private CancellationTokenSource? _upgradeCts;
    private double _simRemaining;
    private UpgradePromptSelection? _simSelection;
    private TaskCompletionSource? _simTcs;

    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private int _buildCount;
    private bool _isNarrow;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = [];

    private bool _exports;
    private readonly Ref<Element> _billingInfo = new();
    private ArcDesignTokens PreviewTokens => ArcSpecialAiParts.ExampleTokens;

    /// <summary>Export quota demo. Billing, reminders and activation are simulated locally.</summary>
    public static UpgradePrompt CreateExports() => new()
    {
        _exports = true,
        Used = 50,
        Limit = 50,
        Unit = "exports",
        ResetsOn = "Nov 1",
        Description = "Free exports reset Nov 1.",
        Interval = UpgradePromptInterval.Yearly,
        Plan = new UpgradePromptPlan("Pro", 20, 16, 2_000,
            [
                new("exports", "2,000 exports a month"),
                new("domains", "Custom domains with SSL"),
                new("support", "Priority support from the team"),
            ],
            Limits:
            [
                new("Exports", "2,000 a month"),
                new("Domains", "Unlimited"),
                new("Support", "Priority"),
            ]),
        Labels = new UpgradePromptLabels
        {
            SuccessDescription = "Your new limits are active.",
            MeterCount = static (used, limit) => $"{used} of {limit}",
            SavePercent = static percent => $"−{percent}%",
            BilledYearly = static amount => $"{amount} billed yearly.",
            BilledMonthly = "Billed monthly. Cancel anytime.",
            Upgrading = "Upgrading",
            ReminderLine = static _ => "We'll remind you Nov 1",
            ReminderHint = static _ => "Your exports renew then. Your existing work stays available, and you can switch to Pro at any time.",
        },
    };

    public UpgradePrompt()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _paintHeaderAction = PaintHeader;
        _paintMeterAction = PaintMeter;
        _paintPriceAction = PaintPrice;
        _paintTogglePillAction = PaintTogglePill;
        _paintNoteErrorAction = PaintNoteError;
        _paintUpgradeCtaAction = PaintUpgradeCta;
        _paintSuccessNoteAction = PaintSuccessNote;
    }

    // ---- Public Properties (100% backward compatible + 1:1 TKCode.Arc API) ----

    /// <summary>How much of the limit is used (default 480).</summary>
    public double Used
    {
        get => _used;
        set
        {
            if (Math.Abs(_used - value) < 1e-9) return;
            _used = value;
            if (IsMounted) RefreshImperative(animate: true);
        }
    }

    /// <summary>The current plan's limit (default 500). At or over it the meter reads Limit reached.</summary>
    public double Limit
    {
        get => _limit;
        set
        {
            if (Math.Abs(_limit - value) < 1e-9) return;
            _limit = value;
            if (IsMounted) RefreshImperative(animate: true);
        }
    }

    /// <summary>What is counted, plural ("AI credits", "seats", "generations").</summary>
    public string Unit
    {
        get => _unit;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_unit, next, StringComparison.Ordinal)) return;
            _unit = next;
            if (IsMounted) RefreshImperative(animate: true);
        }
    }

    /// <summary>When the current limit resets ("Nov 1").</summary>
    public string ResetsOn
    {
        get => _resetsOn;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_resetsOn, next, StringComparison.Ordinal)) return;
            _resetsOn = next;
            if (IsMounted) RefreshImperative(animate: true);
        }
    }

    /// <summary>
    /// The plan offered. When unset, defaults to a curated Pro plan for plug-and-play usage;
    /// set explicitly to <c>null</c> to display the 1:1 empty card ("No plan to offer").
    /// </summary>
    public UpgradePromptPlan? Plan
    {
        get => _plan;
        set
        {
            bool changed = !ReferenceEquals(_plan, value) || !_planExplicit;
            _plan = value;
            _planExplicit = true;
            if (changed && IsMounted)
            {
                RefreshImperative(animate: false);
            }
        }
    }

    /// <summary>The billing interval (Yearly by default).</summary>
    public UpgradePromptInterval Interval
    {
        get => _interval;
        set => SetInterval(value, animate: true);
    }

    /// <summary>Replaces the limit title of the offer. Null writes it from the usage.</summary>
    public string? Title
    {
        get => _title;
        set
        {
            if (string.Equals(_title, value, StringComparison.Ordinal)) return;
            _title = value;
            if (IsMounted) RefreshImperative(animate: true);
        }
    }

    /// <summary>Replaces the line under the offer's title. Null writes it from the plan and reset date.</summary>
    public string? Description
    {
        get => _description;
        set
        {
            if (string.Equals(_description, value, StringComparison.Ordinal)) return;
            _description = value;
            if (IsMounted) RefreshImperative(animate: true);
        }
    }

    /// <summary>Every word the prompt shows or announces; null uses the active localization catalogs.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public UpgradePromptLabels Labels
    {
        get => _labels ?? UpgradePromptLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted) RefreshImperative(animate: false);
        }
    }

    /// <summary>
    /// Async handler started when upgrading with <see cref="CurrentSelection"/>. Complete when the plan is active;
    /// throw to display the exception's message under the price with <c>Try again</c>. Null simulates an upgrade
    /// lasting <see cref="SimulatedDuration"/> that charges nothing.
    /// </summary>
    public Func<UpgradePromptSelection, CancellationToken, Task>? UpgradeHandler { get; set; }

    /// <summary>Duration of the built-in simulated upgrade when <see cref="UpgradeHandler"/> is null (default 1.1 s).</summary>
    public TimeSpan SimulatedDuration { get; set; } = TimeSpan.FromMilliseconds(1100);

    /// <summary>Raised when the billing interval button is clicked.</summary>
    public Action<UpgradePromptInterval>? OnIntervalChanged { get; set; }

    /// <summary>Backward-compatible callback invoked when an upgrade starts.</summary>
    public Action<UpgradePromptPlan, UpgradePromptInterval>? OnUpgrade { get; set; }

    /// <summary>Raised once the upgrade succeeds, after entering <see cref="UpgradePromptState.Success"/>.</summary>
    public Action<UpgradePromptSelection>? OnUpgraded { get; set; }

    /// <summary>Raised when <see cref="UpgradeHandler"/> throws.</summary>
    public Action<UpgradePromptSelection, Exception>? OnUpgradeFailed { get; set; }

    /// <summary>Raised by Maybe later when entering <see cref="UpgradePromptState.Reminder"/>.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Raised by Continue on the success state (resets to offer unless <see cref="KeepSuccessOnContinue"/> is true).</summary>
    public Action? OnContinue { get; set; }

    /// <summary>When true, clicking Continue invokes <see cref="OnContinue"/> without resetting back to Offer.</summary>
    public bool KeepSuccessOnContinue { get; set; }

    /// <summary>Optional callback invoked after mount with this instance (useful for imperative control &amp; tests).</summary>
    public Action<UpgradePrompt>? OnReady { get; set; }

    /// <summary>Overrides the global <see cref="ArcMotionLevel"/> for this card.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotion == ArcMotionLevel.Off)
                {
                    SnapAllAnimations();
                }
                RefreshImperative(animate: false);
            }
        }
    }

    /// <summary>Optional explicit width override (in px) for deterministic narrow-breakpoint testing (&lt; 420 px).</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (IsMounted) ApplyResponsiveBreakpoint();
        }
    }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only State & Inspection API ----

    /// <summary>Current presentation state (Offer, Processing, Error, Success, Reminder).</summary>
    public UpgradePromptState State => _state;

    /// <summary>The message of the last failed upgrade while in <see cref="UpgradePromptState.Error"/>, otherwise null.</summary>
    public string? ErrorMessage => _errorMessage;

    /// <summary>True when <see cref="Plan"/> was explicitly set to null (empty card state).</summary>
    public bool IsEmpty => _planExplicit && _plan is null;

    /// <summary>The plan shown on screen (<see cref="Plan"/>, default Pro plan when unset, or an empty stand-in when explicitly null).</summary>
    public UpgradePromptPlan ShownPlan => IsEmpty ? s_noPlan : (_plan ?? s_defaultPlan);

    /// <summary>What Upgrade would start now: the plan, interval, today's charge, and ISO currency code.</summary>
    public UpgradePromptSelection CurrentSelection
    {
        get
        {
            var plan = ShownPlan;
            return new UpgradePromptSelection(
                plan,
                _interval,
                UpgradePromptFormat.Charge(plan, _interval),
                UpgradePromptFormat.CurrencyCode(plan.EffectiveCurrency));
        }
    }

    /// <summary>True when the card width is below the 420 px narrow breakpoint.</summary>
    public bool IsNarrow => _isNarrow;

    // ---- Internal Inspection Properties for Fidelity & Performance Tests ----

    internal int BuildCount => _buildCount;
    internal bool HasActiveLoop => _frameTimer is not null;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal UpgradePromptHeaderEngine HeaderEngine => _headerEngine;
    internal UpgradePromptMeterEngine MeterEngine => _meterEngine;
    internal UpgradePromptPriceEngine PriceEngine => _priceEngine;
    internal UpgradePromptTogglePillEngine TogglePillEngine => _togglePillEngine;
    internal UpgradePromptNoteErrorEngine NoteErrorEngine => _noteErrorEngine;
    internal UpgradePromptUpgradeCtaEngine CtaEngine => _ctaEngine;
    internal UpgradePromptSuccessNoteEngine SuccessNoteEngine => _successNoteEngine;
    internal UpgradePromptPanelChannel BodyPanels => _bodyPanels;
    internal UpgradePromptPanelChannel FooterPanels => _footerPanels;

    private ArcMotionLevel EffectiveMotion => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private UpgradePromptLabels EffectiveLabels =>
        _labels ?? UpgradePromptLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    // ---- Public Imperative Commands (1:1 TKCode.Arc) ----

    /// <summary>Switches the billing interval with smooth pill glide &amp; rolling price odometer (0 DOM rebuilds).</summary>
    public void SetInterval(UpgradePromptInterval interval, bool animate = true)
    {
        if (_interval == interval) return;
        _interval = interval;
        if (IsMounted)
        {
            RefreshImperative(animate);
        }
    }

    /// <summary>
    /// Starts the upgrade with <see cref="CurrentSelection"/>: enters <see cref="UpgradePromptState.Processing"/>,
    /// runs <see cref="UpgradeHandler"/> (or deterministic <see cref="UIClock"/> simulation), and settles into
    /// <see cref="UpgradePromptState.Success"/> or <see cref="UpgradePromptState.Error"/> with 0 DOM rebuilds.
    /// </summary>
    public async Task UpgradeAsync()
    {
        if (IsEmpty || _state is UpgradePromptState.Processing or UpgradePromptState.Success)
        {
            return;
        }

        var selection = CurrentSelection;
        var handler = UpgradeHandler;
        OnUpgrade?.Invoke(selection.Plan, selection.Interval);

        var cts = new CancellationTokenSource();
        _upgradeCts = cts;
        _errorMessage = null;
        SetStateInternal(UpgradePromptState.Processing, animate: true);
        Announce(handler is null
            ? EffectiveLabels.AnnounceSimulating(selection.Plan.Name)
            : EffectiveLabels.AnnounceUpgrading(selection.Plan.Name));

        if (handler is null)
        {
            double durSec = Math.Max(0.0, SimulatedDuration.TotalSeconds);
            if (durSec <= 0.0 || Root?.Clock is null)
            {
                if (_upgradeCts == cts) _upgradeCts = null;
                cts.Dispose();
                CompleteUpgradeSuccess(selection, simulated: true);
                return;
            }

            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _simRemaining = durSec;
            _simSelection = selection;
            _simTcs = tcs;
            EnsureLoopIfNeeded();
            await tcs.Task;
            return;
        }

        try
        {
            await handler(selection, cts.Token);
            cts.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            if (_upgradeCts == cts) _upgradeCts = null;
            cts.Dispose();
            if (_state == UpgradePromptState.Processing)
            {
                SetStateInternal(UpgradePromptState.Offer, animate: false);
            }
            return;
        }
        catch (Exception ex)
        {
            if (_upgradeCts == cts) _upgradeCts = null;
            cts.Dispose();
            _errorMessage = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.GenericError : ex.Message;
            SetStateInternal(UpgradePromptState.Error, animate: true);
            Announce(EffectiveLabels.AnnounceFailed(_errorMessage));
            OnUpgradeFailed?.Invoke(selection, ex);
            return;
        }

        if (_upgradeCts == cts) _upgradeCts = null;
        cts.Dispose();
        CompleteUpgradeSuccess(selection, simulated: false);
    }

    /// <summary>Maybe later: raises <see cref="OnDismiss"/> and transitions to <see cref="UpgradePromptState.Reminder"/>.</summary>
    public void Dismiss()
    {
        if (IsEmpty || _state is UpgradePromptState.Processing or UpgradePromptState.Success or UpgradePromptState.Reminder)
        {
            return;
        }
        _errorMessage = null;
        SetStateInternal(UpgradePromptState.Reminder, animate: true);
        Announce(EffectiveLabels.AnnounceReminder(_resetsOn));
        OnDismiss?.Invoke();
    }

    /// <summary>See Pro again: returns from <see cref="UpgradePromptState.Reminder"/> to <see cref="UpgradePromptState.Offer"/>.</summary>
    public void ShowOffer()
    {
        if (_state != UpgradePromptState.Reminder)
        {
            return;
        }
        SetStateInternal(UpgradePromptState.Offer, animate: true);
    }

    /// <summary>Resets back to <see cref="UpgradePromptState.Offer"/> from any state, cancelling any running upgrade.</summary>
    public void Reset()
    {
        AbortUpgrade();
        _errorMessage = null;
        _lastSelection = null;
        _lastSimulated = false;
        SetStateInternal(UpgradePromptState.Offer, animate: true);
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        RefreshImperative(animate: false);
        ApplyResponsiveBreakpoint();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        AbortUpgrade();
        StopLoop();
        _priceEngine.DisposeLayouts();
        _iconCache.Clear();
    }

    // ---- Single-Pass Build (BuildCount == 1 across all interactions & frames!) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? UpgradePromptLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var plan = ShownPlan;
        var labels = EffectiveLabels;
        int savePct = UpgradePromptFormat.SavingPercent(plan);
        var tokens = ArcThemeManager.PeekTokens();
        _headerEngine.Compact = _meterEngine.Compact = _priceEngine.Compact = _togglePillEngine.Compact = _exports;
        string markTileCss = ArcSpecialAiParts.CssColor(UpgradePromptTokens.MarkTileFill(tokens));

        // 1. Header DrawingSurface
        var headerSurface = new DrawingSurface(_paintHeaderAction)
        {
            Ref = _headerSurfaceRef,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.HeaderHeight:0}px;"),
        };
        headerSurface.Attributes["data-slot"] = "arc-upgrade-prompt-header";
        headerSurface.Attributes["role"] = "img";
        headerSurface.Attributes["aria-label"] = IsEmpty ? labels.EmptyTitle : labels.Region(plan.Name);

        // 2. Meter block (DrawingSurface)
        var meterSurface = new DrawingSurface(_paintMeterAction)
        {
            Ref = _meterSurfaceRef,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.MeterSurfaceHeight:0}px;"),
        };
        var meterBlock = new Div
        {
            Ref = _meterBlockRef,
            Class = "w-full",
            Children = [meterSurface],
        };
        meterBlock.Attributes["data-slot"] = "arc-upgrade-prompt-meter";
        meterBlock.Attributes["role"] = "progressbar";

        // 3. Hairline divider
        var hairline = new Div
        {
            Ref = _hairlineRef,
            Class = "h-px w-full bg-border-subtle",
        };
        hairline.Attributes["aria-hidden"] = "true";

        // 4. Offer Body Panel
        var priceSurface = new DrawingSurface(_paintPriceAction)
        {
            Ref = _priceSurfaceRef,
            Class = "block flex-1 min-w-[140px]",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.PriceSurfaceHeight:0}px;"),
        };
        priceSurface.Attributes["data-slot"] = "arc-upgrade-prompt-price";
        priceSurface.Attributes["role"] = "img";

        var togglePillSurface = new DrawingSurface(_paintTogglePillAction)
        {
            Ref = _togglePillSurfaceRef,
            Class = "pointer-events-none absolute inset-0",
        };
        togglePillSurface.Attributes["aria-hidden"] = "true";

        const string billingStyle = "relative z-10 inline-flex h-[30px] shrink-0 items-center justify-center rounded-[10px] text-[13px] font-medium cursor-pointer outline-none transition-colors ";
        var monthlyBtn = _monthlyBtnRef.Render("monthlyBtn", _interval == UpgradePromptInterval.Monthly, active =>
        {
            var inner = new UIButton
            {
                OnKeyDown = OnBillingKeyDown,
                Class = _exports ? billingStyle + "w-[76px]" : "relative z-10 inline-flex items-center justify-center rounded-full px-2.5 py-1 text-[12px] font-medium transition-colors cursor-pointer bg-transparent border-0",
                OnClick = _ => HandleIntervalClick(UpgradePromptInterval.Monthly),
                Children = [new UIText(labels.Monthly)],
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["aria-pressed"] = active ? "true" : "false";
            return inner;
        });

        var yearlyChildren = new NodeList { new UIText(labels.Yearly) };
        if (savePct > 0)
        {
            var badge = new Span
            {
                Class = "ml-1.5 inline-flex items-center rounded-full bg-accent-subtle px-1.5 py-0.5 text-[10px] font-semibold text-accent leading-none",
                Children = [new UIText(labels.SavePercent(savePct))],
            };
            if (_exports) badge.Class = "ml-1.5 text-[12px] font-medium text-accent";
            yearlyChildren.Add(badge);
        }
        var yearlyBtn = _yearlyBtnRef.Render("yearlyBtn", _interval == UpgradePromptInterval.Yearly, active =>
        {
            var inner = new UIButton
            {
                OnKeyDown = OnBillingKeyDown,
                Class = _exports ? billingStyle + "w-[104px]" : "relative z-10 inline-flex items-center justify-center rounded-full px-2.5 py-1 text-[12px] font-medium transition-colors cursor-pointer bg-transparent border-0",
                OnClick = _ => HandleIntervalClick(UpgradePromptInterval.Yearly),
                Children = yearlyChildren,
            };
            inner.Attributes["type"] = "button";
            inner.Attributes["aria-pressed"] = active ? "true" : "false";
            return inner;
        });

        // IMPORTANT: data-slot="arc-upgrade-prompt-interval" strictly has Children = [monthlyBtn, yearlyBtn]
        // so existing tests accessing intervalEl.Children[0] / Children[1] always hit Monthly / Yearly!
        var intervalButtons = new Div
        {
            Class = "relative z-10 inline-flex items-center",
            Children = [monthlyBtn, yearlyBtn],
        };
        intervalButtons.Attributes["data-slot"] = "arc-upgrade-prompt-interval";
        intervalButtons.Attributes["role"] = "group";
        intervalButtons.Attributes["aria-label"] = labels.BillingPeriod;

        var toggleWrap = new Div
        {
            Ref = _toggleWrapRef,
            Class = "relative inline-flex shrink-0 items-center rounded-full border border-border-subtle bg-surface-muted/70 p-0.5",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.ToggleHeight:0}px;"),
            Children = [togglePillSurface, intervalButtons],
        };

        var priceRow = new Div
        {
            Ref = _priceRowRef,
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children = [priceSurface, toggleWrap],
        };

        var noteErrorSurface = new DrawingSurface(_paintNoteErrorAction)
        {
            Ref = _noteErrorSurfaceRef,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.NoteSurfaceHeight:0}px;"),
        };
        noteErrorSurface.Attributes["data-slot"] = "arc-upgrade-prompt-error";

        var featuresList = new Div
        {
            Class = "flex flex-col gap-2.5",
        };
        featuresList.Attributes["data-slot"] = "arc-upgrade-prompt-features";
        featuresList.Attributes["role"] = "list";
        for (int i = 0; i < plan.Features.Count; i++)
        {
            var feature = plan.Features[i];
            var iconDoc = feature.Mark ?? ArcIcons.Check;
            var iconGlyph = ArcSpecialAiParts.Glyph(iconDoc, "size-4 shrink-0 pointer-events-none text-accent");
            if (feature.MarkColor.HasValue)
            {
                iconGlyph.Style = FormattableString.Invariant($"color: {ArcSpecialAiParts.CssColor(feature.MarkColor.Value)};");
            }
            var tile = new Div
            {
                Class = "flex size-7 shrink-0 items-center justify-center rounded-lg",
                Style = FormattableString.Invariant($"background-color: {markTileCss};"),
                Children = [iconGlyph],
            };
            tile.Attributes["aria-hidden"] = "true";

            var row = new Div
            {
                Class = "flex min-h-[28px] items-center gap-3 text-[13px] text-foreground",
                Children =
                [
                    tile,
                    new UIText(feature.Label) { Class = "truncate text-[13px] leading-[18px] text-foreground" },
                ],
            };
            row.Attributes["role"] = "listitem";
            if (_exports)
            {
                iconGlyph.Class = "size-3.5 shrink-0 text-accent";
                row.Class = "flex h-5 min-w-0 items-center gap-2";
                row.Children = [iconGlyph, new UIText(feature.Label) { Class = "truncate text-[13px] leading-5 text-foreground" }];
            }
            featuresList.Children.Add(row);
        }

        var offerBody = new Div
        {
            Ref = _offerBodyRef,
            Class = "flex flex-col gap-5",
            Style = "grid-column: 1; grid-row: 1;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children = [priceRow, noteErrorSurface],
                },
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new UIText(labels.Unlocks(plan.Name)) { Class = "text-[12px] font-medium leading-[16px] text-muted" },
                        featuresList,
                    ],
                },
            ],
        };

        // 5. Success Body Panel (overlapping in exact same grid cell!)
        var effectiveLimits = ResolveLimits(plan);
        var limitsList = new Div
        {
            Class = "flex flex-col gap-2.5",
        };
        limitsList.Attributes["data-slot"] = "arc-upgrade-prompt-limits";
        limitsList.Attributes["role"] = "list";
        for (int i = 0; i < effectiveLimits.Count; i++)
        {
            var lim = effectiveLimits[i];
            var checkTile = new Div
            {
                Class = "flex size-7 shrink-0 items-center justify-center rounded-lg",
                Style = FormattableString.Invariant($"background-color: {markTileCss};"),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-4 shrink-0 pointer-events-none text-success")],
            };
            checkTile.Attributes["aria-hidden"] = "true";

            var valueChildren = new NodeList();
            if (lim.Mark is not null)
            {
                var limGlyph = ArcSpecialAiParts.Glyph(lim.Mark, "size-4 shrink-0 pointer-events-none text-foreground");
                if (lim.MarkColor.HasValue)
                {
                    limGlyph.Style = FormattableString.Invariant($"color: {ArcSpecialAiParts.CssColor(lim.MarkColor.Value)};");
                }
                valueChildren.Add(limGlyph);
            }
            valueChildren.Add(new UIText(lim.Value) { Class = "text-[13px] font-medium tabular-nums text-foreground" });

            var row = new Div
            {
                Class = "flex min-h-[28px] items-center justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-3",
                        Children =
                        [
                            checkTile,
                            new UIText(lim.Label) { Class = "truncate text-[13px] text-secondary" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 items-center gap-1.5",
                        Children = valueChildren,
                    },
                ],
            };
            row.Attributes["role"] = "listitem";
            if (_exports)
            {
                row.Class = "flex h-9 items-center justify-between gap-3 border-b border-border-subtle";
                checkTile.Class = "hidden";
            }
            limitsList.Children.Add(row);
        }

        var successNoteSurface = new DrawingSurface(_paintSuccessNoteAction)
        {
            Ref = _successNoteSurfaceRef,
            Class = "block w-full",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.NoteSurfaceHeight:0}px;"),
        };

        var successBody = new Div
        {
            Ref = _successBodyRef,
            Class = "flex flex-col gap-2.5",
            Style = "grid-column: 1; grid-row: 1; opacity: 0; pointer-events: none;",
            Children =
            [
                new UIText(labels.NewLimits) { Class = "text-[12px] font-medium leading-[16px] text-muted" },
                limitsList,
                successNoteSurface,
            ],
        };
        successBody.Attributes["aria-hidden"] = "true";

        // 6. Reminder Body Panel (overlapping in exact same grid cell!)
        var clockTile = new Div
        {
            Class = "flex size-7 shrink-0 items-center justify-center rounded-lg",
            Style = FormattableString.Invariant($"background-color: {markTileCss};"),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Clock, "size-4 shrink-0 pointer-events-none text-secondary")],
        };
        clockTile.Attributes["aria-hidden"] = "true";

        var reminderBody = new Div
        {
            Ref = _reminderBodyRef,
            Class = "flex items-start gap-3",
            Style = "grid-column: 1; grid-row: 1; opacity: 0; pointer-events: none;",
            Children =
            [
                clockTile,
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText(labels.ReminderLine(_unit)) { Class = "text-[14px] leading-[20px] text-foreground" },
                        new UIText(labels.ReminderHint(plan.Name)) { Class = "text-[12px] leading-[16px] text-muted" },
                    ],
                },
            ],
        };
        reminderBody.Attributes["data-slot"] = "arc-upgrade-prompt-reminder";
        reminderBody.Attributes["aria-hidden"] = "true";

        var bodyHost = new Div
        {
            Ref = _bodyHostRef,
            Class = "grid w-full",
            Style = "grid-template-columns: minmax(0, 1fr);",
            Children = [offerBody, successBody, reminderBody],
        };

        // 7. Footer Panels (constant-height overlapping grid cell!)
        var laterBtn = new UIButton
        {
            Ref = _laterBtnRef,
            Class = "inline-flex items-center justify-center rounded-control border border-border-subtle bg-surface px-3.5 py-2 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            OnClick = _ => Dismiss(),
            Children = [new UIText(labels.MaybeLater)],
        };
        laterBtn.Attributes["type"] = "button";
        laterBtn.Attributes["data-slot"] = "arc-upgrade-prompt-dismiss";

        var upgradeCtaSurface = new DrawingSurface(_paintUpgradeCtaAction)
        {
            Ref = _upgradeCtaSurfaceRef,
            Class = "pointer-events-none block w-full",
            Style = FormattableString.Invariant($"height: {UpgradePromptTokens.CtaSurfaceHeight:0}px;"),
        };
        upgradeCtaSurface.Attributes["aria-hidden"] = "true";

        var upgradeBtn = new UIButton
        {
            Ref = _upgradeBtnRef,
            Class = "flex-1 inline-flex items-center justify-center rounded-control bg-accent px-3.5 py-2 text-[13px] font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
            OnClick = ev => { _ = UpgradeAsync(); },
            Children = [upgradeCtaSurface],
        };
        upgradeBtn.Attributes["type"] = "button";
        upgradeBtn.Attributes["data-slot"] = "arc-upgrade-prompt-upgrade";

        var offerFooter = new Div
        {
            Ref = _offerFooterRef,
            Class = "flex items-center gap-2.5",
            Style = "grid-column: 1; grid-row: 1;",
            Children = [laterBtn, upgradeBtn],
        };

        var continueBtn = new UIButton
        {
            Ref = _continueBtnRef,
            Class = "w-full inline-flex items-center justify-center gap-1.5 rounded-control bg-accent px-3.5 py-2 text-[13px] font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
            OnClick = _ => HandleContinueClick(),
            Children =
            [
                new UIText(labels.Continue),
                ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3.5 shrink-0 pointer-events-none"),
            ],
        };
        continueBtn.Attributes["type"] = "button";
        continueBtn.Attributes["data-slot"] = "arc-upgrade-prompt-continue";

        var successFooter = new Div
        {
            Ref = _successFooterRef,
            Class = "flex items-center",
            Style = "grid-column: 1; grid-row: 1; opacity: 0; pointer-events: none;",
            Children = [continueBtn],
        };
        successFooter.Attributes["aria-hidden"] = "true";

        var reopenBtn = new UIButton
        {
            Ref = _reopenBtnRef,
            Class = "w-full inline-flex items-center justify-center gap-1.5 rounded-control border border-border bg-surface px-3.5 py-2 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ => ShowOffer(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0 pointer-events-none text-accent"),
                new UIText(labels.SeeAgain(plan.Name)),
            ],
        };
        reopenBtn.Attributes["type"] = "button";
        reopenBtn.Attributes["data-slot"] = "arc-upgrade-prompt-reopen";

        var reminderFooter = new Div
        {
            Ref = _reminderFooterRef,
            Class = "flex items-center",
            Style = "grid-column: 1; grid-row: 1; opacity: 0; pointer-events: none;",
            Children = [reopenBtn],
        };
        reminderFooter.Attributes["aria-hidden"] = "true";

        var footerHost = new Div
        {
            Class = "grid w-full",
            Style = "grid-template-columns: minmax(0, 1fr);",
            Children = [offerFooter, successFooter, reminderFooter],
        };

        // 8. Polite Live Region Announcer
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
            Style = "position: absolute; width: 1px; height: 1px; overflow: hidden; opacity: 0; pointer-events: none;",
        };
        announcer.Attributes["data-slot"] = "arc-upgrade-prompt-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";

        var root = new Div
        {
            Ref = _rootRef,
            Children = [headerSurface, meterBlock, hairline, bodyHost, footerHost, announcer],
        };
        if (_exports)
        {
            headerSurface.Style = "height:41px";
            meterSurface.Style = "height:37px";
            toggleWrap.Class = "relative inline-flex h-[38px] w-[188px] shrink-0 items-center rounded-[14px] border border-border bg-surface-muted p-[3px]";
            toggleWrap.Style = null;
            priceRow.Class = "flex items-center justify-between gap-3";
            priceSurface.Style = "height:22px";
            priceSurface.Class = "block w-full";
            noteErrorSurface.Style = "height:18px";
            priceRow.Children = [
                new Div
                {
                    Ref = _billingInfo,
                    Class = "flex min-w-0 flex-1 flex-col gap-1",
                    Children = [priceSurface, noteErrorSurface],
                },
                toggleWrap,
            ];
            featuresList.Class = "flex flex-col gap-2";
            offerBody.Class = "flex flex-col gap-4";
            offerBody.Children = [priceRow, featuresList];
            limitsList.Class = "flex flex-col";
            successNoteSurface.Style = "height:20px";
            successBody.Class = "flex flex-col gap-2";
            successBody.Children = [limitsList, successNoteSurface];
            reminderBody.Class = "flex items-start gap-3 pt-6";
            reminderBody.Children = [
                ArcSpecialAiParts.Glyph(ArcIcons.Clock, "mt-0.5 size-4 shrink-0 text-secondary"),
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-1",
                    Children =
                    [
                        new UIText(labels.ReminderLine(_unit)) { Class = "text-[13px] font-medium leading-5" },
                        new UIText(labels.ReminderHint(plan.Name)) { Class = "text-[13px] leading-5 text-secondary" },
                    ],
                },
            ];

            const string action = "inline-flex h-[38px] items-center justify-center rounded-[14px] text-[13px] font-medium cursor-pointer transition-colors ";
            const string outline = "border border-border bg-surface text-foreground hover:bg-surface-muted";
            const string primary = "bg-accent text-accent-foreground hover:bg-accent-strong";
            laterBtn.Class = action + "w-[107px] shrink-0 " + outline;
            upgradeBtn.Class = action + "min-w-0 flex-1 " + primary;
            offerFooter.Class = "flex items-center gap-2";
            continueBtn.Class = action + "w-full " + primary;
            continueBtn.Children = [new UIText(labels.Continue)];
            reopenBtn.Class = action + "w-full " + outline;
            reopenBtn.Children = [new UIText(labels.SeeAgain(plan.Name))];
            footerHost.Class = "mt-1 grid w-full";
            root.Children.Add(new DrawingSurface
            {
                Class = "absolute top-0 left-0 h-px w-full pointer-events-none",
                OnContentBoxChanged = (box, _) =>
                {
                    ApplyResponsiveBreakpoint();
                    SyncTogglePill(false, EffectiveMotion);
                },
            });
        }
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = IsEmpty ? labels.EmptyTitle : labels.Region(plan.Name);

        return ArcSpecialAiParts.Style(
            root,
            "arc-upgrade-prompt",
            _exports
                ? "relative flex w-full max-w-[440px] flex-col gap-5 rounded-[20px] border border-border bg-surface p-6"
                : "relative flex w-full max-w-[440px] flex-col gap-5 rounded-panel border border-border bg-surface p-6 shadow-resting",
            Class,
            Rest);
    }

    // ---- Internal State & Imperative Synchronization (Zero DOM Rebuilds) ----

    private void OnBillingKeyDown(KeyEvent e)
    {
        if (IsEmpty || _state == UpgradePromptState.Processing) return;
        int target = AiTabStop.Move(e, _interval == UpgradePromptInterval.Yearly ? 1 : 0, 2);
        if (target < 0) return;
        HandleIntervalClick(target == 0 ? UpgradePromptInterval.Monthly : UpgradePromptInterval.Yearly);
        (target == 0 ? _monthlyBtnRef : _yearlyBtnRef).Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
    }

    private void HandleIntervalClick(UpgradePromptInterval target)
    {
        if (IsEmpty || _state == UpgradePromptState.Processing)
        {
            return;
        }
        bool changed = _interval != target;
        _interval = target;
        if (changed && IsMounted)
        {
            RefreshImperative(animate: true);
        }
        // Always invoke OnIntervalChanged so existing callers/tests listening for clicks receive it.
        OnIntervalChanged?.Invoke(target);
    }

    private void HandleContinueClick()
    {
        if (_state != UpgradePromptState.Success)
        {
            return;
        }
        OnContinue?.Invoke();
        if (!KeepSuccessOnContinue)
        {
            Reset();
        }
    }

    private void CompleteUpgradeSuccess(UpgradePromptSelection selection, bool simulated)
    {
        _lastSelection = selection;
        _lastSimulated = simulated;
        SetStateInternal(UpgradePromptState.Success, animate: true);
        Announce(EffectiveLabels.AnnounceUpgraded(selection.Plan.Name, UpgradePromptFormat.Count(selection.Plan.NewLimit), _unit));
        OnUpgraded?.Invoke(selection);
    }

    private void AbortUpgrade()
    {
        var cts = _upgradeCts;
        _upgradeCts = null;
        if (cts is not null)
        {
            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
            }
            cts.Dispose();
        }
        _simRemaining = 0.0;
        _simSelection = null;
        var tcs = _simTcs;
        _simTcs = null;
        tcs?.TrySetResult();
    }

    private void SetStateInternal(UpgradePromptState next, bool animate)
    {
        _state = next;
        if (IsMounted)
        {
            RefreshImperative(animate);
        }
    }

    private (double Used, double Limit) MeterValues() =>
        _state == UpgradePromptState.Success ? (_used, Math.Max(1.0, ShownPlan.NewLimit)) : (_used, _limit);

    private IReadOnlyList<UpgradePromptLimit> ResolveLimits(UpgradePromptPlan plan)
    {
        if (plan.Limits is not null)
        {
            return plan.Limits;
        }
        if (plan.NewLimit <= 0.0)
        {
            return [];
        }
        return
        [
            new UpgradePromptLimit(
                UpgradePromptLabels.Capitalize(_unit),
                FormattableString.Invariant($"{UpgradePromptFormat.Count(plan.NewLimit)} / month")),
        ];
    }

    private void RefreshImperative(bool animate)
    {
        var plan = ShownPlan;
        var labels = EffectiveLabels;
        var state = _state;
        var motion = EffectiveMotion;
        bool empty = IsEmpty;
        var (used, limit) = MeterValues();
        bool atLimit = UpgradePromptFormat.IsAtLimit(used, limit);
        string left = UpgradePromptFormat.Count(UpgradePromptFormat.Left(used, limit));

        // 0. Root accessibility & empty visibility
        _rootRef.Current?.SetAttributeOverride("aria-label", empty ? labels.EmptyTitle : labels.Region(plan.Name));
        _rootRef.Current?.SetAttributeOverride("data-state", state.ToString().ToLowerInvariant());
        _meterBlockRef.Current?.SetStyleOverride("display", empty ? "none" : "block");
        _hairlineRef.Current?.SetStyleOverride("display", empty ? "none" : "block");
        _bodyHostRef.Current?.SetStyleOverride("display", empty ? "none" : "grid");

        // 1. Header Engine
        string title;
        string description;
        SvgDocument badgeGlyph;
        UpgradePromptToneKind badgeTone;
        switch (state)
        {
            case UpgradePromptState.Success:
                title = labels.SuccessTitle(plan.Name);
                description = labels.SuccessDescription;
                badgeGlyph = ArcIcons.Check;
                badgeTone = UpgradePromptToneKind.Success;
                break;
            case UpgradePromptState.Reminder when !_exports:
                title = labels.ReminderTitle;
                description = labels.ReminderDescription(_unit, _resetsOn);
                badgeGlyph = ArcIcons.Clock;
                badgeTone = UpgradePromptToneKind.Neutral;
                break;
            case var _ when empty:
                title = _title ?? labels.EmptyTitle;
                description = _description ?? string.Empty;
                badgeGlyph = ArcIcons.Zap;
                badgeTone = UpgradePromptToneKind.Neutral;
                break;
            default:
                title = _title ?? (atLimit
                    ? labels.TitleAtLimit(UpgradePromptFormat.Count(limit), _unit)
                    : labels.TitleBelowLimit(left, _unit));
                description = _description ?? labels.Description(plan.Name, UpgradePromptFormat.Count(plan.NewLimit), _unit, _resetsOn);
                badgeGlyph = ArcIcons.Zap;
                badgeTone = atLimit ? UpgradePromptToneKind.Warning : UpgradePromptToneKind.Accent;
                break;
        }
        if (_headerEngine.Update(title, description, badgeGlyph, badgeTone, animate, motion))
        {
            InvalidateSurface(_headerSurfaceRef);
        }

        // 2. Meter Engine
        string usedText = UpgradePromptFormat.Count(used);
        string limitText = UpgradePromptFormat.Count(limit);
        SvgDocument statusGlyph;
        string statusText;
        UpgradePromptToneKind meterTone;
        if (atLimit)
        {
            statusGlyph = ArcIcons.CircleAlert;
            statusText = labels.LimitReached;
            meterTone = UpgradePromptToneKind.Warning;
        }
        else if (state == UpgradePromptState.Success)
        {
            statusGlyph = ArcIcons.CircleCheck;
            statusText = labels.Left(left, _unit);
            meterTone = UpgradePromptToneKind.Success;
        }
        else
        {
            statusGlyph = ArcIcons.Gauge;
            statusText = labels.Left(left, _unit);
            meterTone = UpgradePromptToneKind.Accent;
        }
        string meterNote = state == UpgradePromptState.Success
            ? labels.PlanLimit(plan.Name)
            : string.IsNullOrEmpty(_resetsOn) ? string.Empty : labels.ResetsOn(_resetsOn);
        double fillShare = UpgradePromptFormat.Fill(used, limit);
        if (_meterEngine.Update(
                labels.MeterLabel(_unit),
                labels.MeterCount(usedText, limitText),
                fillShare,
                statusGlyph,
                statusText,
                meterNote,
                meterTone,
                animate,
                motion))
        {
            InvalidateSurface(_meterSurfaceRef);
        }
        if (_meterBlockRef.Current is { } meterEl)
        {
            meterEl.SetAttributeOverride("aria-label", labels.MeterValue(usedText, limitText, _unit));
            meterEl.SetAttributeOverride("aria-valuenow", Math.Round(fillShare * 100.0).ToString(CultureInfo.InvariantCulture));
            meterEl.SetAttributeOverride("aria-valuemin", "0");
            meterEl.SetAttributeOverride("aria-valuemax", "100");
        }

        // 3. Price Odometer & Billing Toggle
        int decimals = UpgradePromptFormat.Decimals(plan);
        decimal perMonth = UpgradePromptFormat.PerMonth(plan, _interval);
        decimal charge = UpgradePromptFormat.Charge(plan, _interval);
        string prefix = UpgradePromptFormat.Symbol(plan.EffectiveCurrency);
        if (_priceEngine.Update(plan.Name, prefix, perMonth, decimals, labels.PerMonth, animate, motion))
        {
            InvalidateSurface(_priceSurfaceRef);
        }

        string note = _interval == UpgradePromptInterval.Yearly
            ? labels.BilledYearly(UpgradePromptFormat.Money(charge, plan.EffectiveCurrency, decimals))
            : labels.BilledMonthly;
        string? errText = state == UpgradePromptState.Error && !string.IsNullOrEmpty(_errorMessage) ? _errorMessage : null;
        if (_noteErrorEngine.Update(note, errText, animate, motion))
        {
            InvalidateSurface(_noteErrorSurfaceRef);
        }
        _priceSurfaceRef.Current?.SetAttributeOverride(
            "aria-label",
            labels.PriceText(UpgradePromptFormat.Money(perMonth, plan.EffectiveCurrency, decimals), note));

        SyncTogglePill(animate, motion);

        // 4. Success charged note
        string charged = _lastSelection is null
            ? string.Empty
            : _lastSimulated
                ? labels.SimulatedCharge
                : labels.Charged(UpgradePromptFormat.Money(_lastSelection.Amount, _lastSelection.Currency));
        if (_exports && _lastSimulated && _lastSelection is not null)
            charged = $"{UpgradePromptFormat.Money(_lastSelection.Amount, _lastSelection.Currency)} billed today. Simulated, nothing was charged.";
        if (_successNoteEngine.Update(charged))
        {
            InvalidateSurface(_successNoteSurfaceRef);
        }

        // 5. Footer buttons & CTA spinner/label
        bool busy = state == UpgradePromptState.Processing;
        if (_laterBtnRef.Current is { } laterEl)
        {
            bool laterDisabled = empty || busy;
            laterEl.SetAttributeOverride("aria-disabled", laterDisabled ? "true" : "false");
            laterEl.SetStyleOverride("opacity", laterDisabled ? "0.5" : "1");
            laterEl.SetStyleOverride("pointer-events", laterDisabled ? "none" : "auto");
        }

        string ctaLabel = empty
            ? labels.EmptyUpgrade
            : state switch
            {
                UpgradePromptState.Processing => labels.Upgrading,
                UpgradePromptState.Error => labels.TryAgain,
                _ => labels.Upgrade(plan.Name),
            };
        if (_ctaEngine.Update(ctaLabel, loading: busy, showSparkle: !_exports && !empty && state != UpgradePromptState.Error, animate, motion))
        {
            InvalidateSurface(_upgradeCtaSurfaceRef);
        }
        if (_upgradeBtnRef.Current is { } upEl)
        {
            upEl.SetAttributeOverride("aria-label", ctaLabel);
            upEl.SetAttributeOverride("aria-busy", busy ? "true" : "false");
            upEl.SetAttributeOverride("aria-disabled", empty ? "true" : "false");
            upEl.SetStyleOverride("opacity", empty ? "0.5" : "1");
            upEl.SetStyleOverride("pointer-events", empty ? "none" : "auto");
        }

        // 6. Overlapping Body & Footer Panel Channels (constant height!)
        int panel = UpgradePromptPanelChannel.PanelOf(state);
        _bodyPanels.Show(panel, animate, motion);
        _footerPanels.Show(panel, animate, motion);
        ApplyPanelStyles();

        EnsureLoopIfNeeded();
    }

    private void SyncTogglePill(bool animate, ArcMotionLevel motion)
    {
        bool busy = _state == UpgradePromptState.Processing;
        _monthlyBtnRef.SetTabStop(_interval == UpgradePromptInterval.Monthly);
        _yearlyBtnRef.SetTabStop(_interval == UpgradePromptInterval.Yearly);
        bool isYearly = _interval == UpgradePromptInterval.Yearly;
        var tokens = ArcThemeManager.PeekTokens();
        string activeColor = ArcSpecialAiParts.CssColor(_exports ? PreviewTokens.Accent : tokens.Foreground);
        string mutedColor = ArcSpecialAiParts.CssColor(tokens.TextMuted);

        if (_monthlyBtnRef.Current is { } mBtn)
        {
            mBtn.SetAttributeOverride("aria-pressed", !isYearly ? "true" : "false");
            mBtn.SetStyleOverride("color", !isYearly ? activeColor : mutedColor);
        }
        if (_yearlyBtnRef.Current is { } yBtn)
        {
            yBtn.SetAttributeOverride("aria-pressed", isYearly ? "true" : "false");
            yBtn.SetStyleOverride("color", isYearly ? activeColor : mutedColor);
        }
        if (_toggleWrapRef.Current is { } wrap)
        {
            wrap.SetStyleOverride("opacity", busy ? "0.55" : "1");
            wrap.SetStyleOverride("pointer-events", busy ? "none" : "auto");
            wrap.SetAttributeOverride("aria-disabled", busy ? "true" : "false");
        }

        // Try reading exact layout geometry for pixel-accurate pill glide
        float pillX = 0f;
        float pillW = 0f;
        bool hasExact = false;
        var activeBtn = isYearly ? _yearlyBtnRef.Current : _monthlyBtnRef.Current;
        var otherBtn = isYearly ? _monthlyBtnRef.Current : _yearlyBtnRef.Current;
        if (activeBtn is not null && _toggleWrapRef.Current is { } wrapEl)
        {
            var btnRect = activeBtn.BoundingRect;
            var wrapRect = wrapEl.BoundingRect;
            if (btnRect.Width > 2f && wrapRect.Width > 4f)
            {
                if (!_togglePillEngine.HasExactBounds && animate && otherBtn is not null)
                {
                    var otherRect = otherBtn.BoundingRect;
                    if (otherRect.Width > 2f && Math.Abs(_togglePillEngine.Normalized - (isYearly ? 1.0 : 0.0)) > 0.5)
                    {
                        _togglePillEngine.SeedExactBounds(otherRect.X - wrapRect.X, otherRect.Width);
                    }
                }
                pillX = btnRect.X - wrapRect.X;
                pillW = btnRect.Width;
                hasExact = true;
            }
        }
        _togglePillEngine.SetTarget(_interval, pillX, pillW, hasExact, animate, motion);
        InvalidateSurface(_togglePillSurfaceRef);
    }

    private void ApplyPanelStyles()
    {
        ApplyOnePanel(_offerBodyRef.Current, _bodyPanels, UpgradePromptPanelChannel.OfferPanel);
        ApplyOnePanel(_successBodyRef.Current, _bodyPanels, UpgradePromptPanelChannel.SuccessPanel);
        ApplyOnePanel(_reminderBodyRef.Current, _bodyPanels, UpgradePromptPanelChannel.ReminderPanel);

        ApplyOnePanel(_offerFooterRef.Current, _footerPanels, UpgradePromptPanelChannel.OfferPanel);
        ApplyOnePanel(_successFooterRef.Current, _footerPanels, UpgradePromptPanelChannel.SuccessPanel);
        ApplyOnePanel(_reminderFooterRef.Current, _footerPanels, UpgradePromptPanelChannel.ReminderPanel);
    }

    private static void ApplyOnePanel(Element? el, UpgradePromptPanelChannel channel, int index)
    {
        if (el is null) return;
        bool active = channel.Active == index;
        double opacity = channel.OpacityOf(index);
        double rise = channel.RiseOf(index);
        bool visible = active || opacity > 0.005;
        el.SetStyleOverride("opacity", FormattableString.Invariant($"{opacity:0.###}"));
        el.SetStyleOverride("visibility", visible ? "visible" : "hidden");
        el.SetStyleOverride("pointer-events", active ? "auto" : "none");
        el.SetAttributeOverride("aria-hidden", active ? "false" : "true");
        el.SetStyleOverride("transform", Math.Abs(rise) > 0.02
            ? FormattableString.Invariant($"translateY({rise:0.##}px)")
            : "none");
    }

    private void ApplyResponsiveBreakpoint()
    {
        double width = _containerWidthOverride ?? _rootRef.Current?.BoundingRect.Width ?? 0.0;
        bool narrow = width > 0.0 && width < (_exports ? 410 : UpgradePromptTokens.NarrowWidth);
        _isNarrow = narrow;
        if (_rootRef.Current is { } root)
        {
            bool tight = _exports ? width is > 0 and <= 334 : narrow;
            root.SetStyleOverride("padding", tight ? "20px" : "24px");
            root.SetAttributeOverride("data-narrow", narrow ? "true" : "false");
        }
        if (_exports)
        {
            bool stack = width is > 0 and <= 274;
            _offerFooterRef.Current?.SetStyleOverride("flex-direction", stack ? "column" : "row");
            _laterBtnRef.Current?.SetStyleOverride("width", stack ? "100%" : "107px");
            _upgradeBtnRef.Current?.SetStyleOverride("flex", stack ? "none" : "1 1 0%");
            _upgradeBtnRef.Current?.SetStyleOverride("width", stack ? "100%" : "auto");
        }
        if (_priceRowRef.Current is { } row)
        {
            _billingInfo.Current?.SetStyleOverride("flex", narrow ? "none" : "1 1 0%");
            _billingInfo.Current?.SetStyleOverride("width", narrow ? "100%" : "auto");
            row.SetStyleOverride("flex-direction", narrow ? "column" : "row");
            row.SetStyleOverride("align-items", narrow ? "flex-start" : "center");
        }
    }

    private void Announce(string message)
    {
        _lastAnnouncement = message;
        _announcements.Add(message);
        _announcerRef.Current?.SetAttributeOverride("aria-label", message);
    }

    // ---- Single UIClock Animation Loop (0 Idle Timers!) ----

    private bool HasAnyActiveWork()
    {
        if (_simRemaining > 0.0) return true;
        if (_headerEngine.IsAnimating) return true;
        if (_meterEngine.IsAnimating) return true;
        if (_priceEngine.IsRolling) return true;
        if (_togglePillEngine.IsAnimating) return true;
        if (_noteErrorEngine.IsAnimating) return true;
        if (_ctaEngine.IsAnimating) return true;
        if (_bodyPanels.IsAnimating || _footerPanels.IsAnimating) return true;
        return false;
    }

    private void EnsureLoopIfNeeded()
    {
        if (!IsMounted || !HasAnyActiveWork())
        {
            StopLoop();
            return;
        }
        if (_frameTimer is not null)
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopLoop()
    {
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            StopLoop();
            return;
        }

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        var motion = EffectiveMotion;

        // 1. Step deterministic simulated upgrade timer
        if (_simRemaining > 0.0)
        {
            _simRemaining -= dt;
            if (_simRemaining <= 0.0)
            {
                _simRemaining = 0.0;
                var sel = _simSelection;
                var tcs = _simTcs;
                _simSelection = null;
                _simTcs = null;
                var cts = _upgradeCts;
                _upgradeCts = null;
                cts?.Dispose();
                if (sel is not null && _state == UpgradePromptState.Processing)
                {
                    CompleteUpgradeSuccess(sel, simulated: true);
                }
                tcs?.TrySetResult();
            }
        }

        // 2. Step all retained visual engines (zero DOM rebuilds)
        if (_headerEngine.Step(dt, motion)) InvalidateSurface(_headerSurfaceRef);
        if (_meterEngine.Step(dt, motion)) InvalidateSurface(_meterSurfaceRef);
        if (_priceEngine.Step(dt, motion)) InvalidateSurface(_priceSurfaceRef);
        if (_togglePillEngine.Step(dt, motion)) InvalidateSurface(_togglePillSurfaceRef);
        if (_noteErrorEngine.Step(dt, motion)) InvalidateSurface(_noteErrorSurfaceRef);
        if (_ctaEngine.Step(dt, motion)) InvalidateSurface(_upgradeCtaSurfaceRef);

        bool panelsChanged = _bodyPanels.Step(dt, motion) | _footerPanels.Step(dt, motion);
        if (panelsChanged)
        {
            ApplyPanelStyles();
        }

        if (HasAnyActiveWork() && IsMounted && Root?.Clock is { } nextClock)
        {
            _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            StopLoop();
        }
    }

    private void SnapAllAnimations()
    {
        _headerEngine.Snap();
        _meterEngine.Snap();
        _priceEngine.Snap();
        _togglePillEngine.Snap();
        _noteErrorEngine.Snap();
        _ctaEngine.Snap();
        _bodyPanels.Snap();
        _footerPanels.Snap();
        ApplyPanelStyles();
        InvalidateAllSurfaces();
        if (_simRemaining <= 0.0)
        {
            StopLoop();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _iconCache.Clear();
        SyncTogglePill(animate: false, EffectiveMotion);
        InvalidateAllSurfaces();
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_headerSurfaceRef);
        InvalidateSurface(_meterSurfaceRef);
        InvalidateSurface(_priceSurfaceRef);
        InvalidateSurface(_togglePillSurfaceRef);
        InvalidateSurface(_noteErrorSurfaceRef);
        InvalidateSurface(_upgradeCtaSurfaceRef);
        InvalidateSurface(_successNoteSurfaceRef);
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
    {
        (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- Paint Callbacks (Cached Delegates, Zero Per-Frame Allocations) ----

    private void PaintHeader(DrawingSurfacePaintContext ctx)
        => _headerEngine.Paint(ctx, ArcThemeManager.PeekTokens(), _iconCache);

    private void PaintMeter(DrawingSurfacePaintContext ctx)
        => _meterEngine.Paint(ctx, _exports ? PreviewTokens : ArcThemeManager.PeekTokens(), _iconCache);

    private void PaintPrice(DrawingSurfacePaintContext ctx)
        => _priceEngine.Paint(ctx, ArcThemeManager.PeekTokens());

    private void PaintTogglePill(DrawingSurfacePaintContext ctx)
        => _togglePillEngine.Paint(ctx, ArcThemeManager.PeekTokens());

    private void PaintNoteError(DrawingSurfacePaintContext ctx)
        => _noteErrorEngine.Paint(ctx, ArcThemeManager.PeekTokens(), _iconCache);

    private void PaintUpgradeCta(DrawingSurfacePaintContext ctx)
        => _ctaEngine.Paint(ctx, _exports ? PreviewTokens : ArcThemeManager.PeekTokens(), _iconCache, EffectiveMotion);

    private void PaintSuccessNote(DrawingSurfacePaintContext ctx)
        => _successNoteEngine.Paint(ctx, ArcThemeManager.PeekTokens());
}
