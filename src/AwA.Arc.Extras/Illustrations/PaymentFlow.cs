using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Localization;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>Outcome of a single payment cycle in <see cref="PaymentFlow"/>.</summary>
public enum PaymentOutcome
{
    Approved,
    Declined,
}

/// <summary>Arguments of <see cref="PaymentFlow.PaymentCompleted"/>.</summary>
public sealed class PaymentCompletedEventArgs(bool approved, decimal amount) : EventArgs
{
    public bool Approved { get; } = approved;
    public decimal Amount { get; } = amount;
}

/// <summary>Every visible word of a <see cref="PaymentFlow"/> (override for another language or domain).</summary>
public sealed class PaymentFlowLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static PaymentFlowLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static PaymentFlowLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static PaymentFlowLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new PaymentFlowLabels();
        return new PaymentFlowLabels
        {
            Terminal = ArcLocalization.Text(localization, "arc.PaymentFlow.Terminal", d.Terminal),
            TerminalMeta = ArcLocalization.Text(localization, "arc.PaymentFlow.TerminalMeta", d.TerminalMeta),
            TerminalHover = ArcLocalization.Text(localization, "arc.PaymentFlow.TerminalHover", d.TerminalHover),
            Processor = ArcLocalization.Text(localization, "arc.PaymentFlow.Processor", d.Processor),
            ProcessorMeta = ArcLocalization.Text(localization, "arc.PaymentFlow.ProcessorMeta", d.ProcessorMeta),
            ProcessorHover = ArcLocalization.Text(localization, "arc.PaymentFlow.ProcessorHover", d.ProcessorHover),
            Network = ArcLocalization.Text(localization, "arc.PaymentFlow.Network", d.Network),
            NetworkMeta = ArcLocalization.Text(localization, "arc.PaymentFlow.NetworkMeta", d.NetworkMeta),
            NetworkHover = ArcLocalization.Text(localization, "arc.PaymentFlow.NetworkHover", d.NetworkHover),
            Issuer = ArcLocalization.Text(localization, "arc.PaymentFlow.Issuer", d.Issuer),
            IssuerMeta = ArcLocalization.Text(localization, "arc.PaymentFlow.IssuerMeta", d.IssuerMeta),
            IssuerHover = ArcLocalization.Text(localization, "arc.PaymentFlow.IssuerHover", d.IssuerHover),
            Merchant = ArcLocalization.Text(localization, "arc.PaymentFlow.Merchant", d.Merchant),
            MerchantHover = ArcLocalization.Text(localization, "arc.PaymentFlow.MerchantHover", d.MerchantHover),
            Authorizing = ArcLocalization.Text(localization, "arc.PaymentFlow.Authorizing", d.Authorizing),
            CheckingRisk = ArcLocalization.Text(localization, "arc.PaymentFlow.CheckingRisk", d.CheckingRisk),
            RiskChecked = ArcLocalization.Text(localization, "arc.PaymentFlow.RiskChecked", d.RiskChecked),
            RoutedToBank = ArcLocalization.Text(localization, "arc.PaymentFlow.RoutedToBank", d.RoutedToBank),
            FundsHeld = ArcLocalization.Text(localization, "arc.PaymentFlow.FundsHeld", d.FundsHeld),
            Approved = ArcLocalization.Text(localization, "arc.PaymentFlow.Approved", d.Approved),
            Declined = ArcLocalization.Text(localization, "arc.PaymentFlow.Declined", d.Declined),
            Cleared = ArcLocalization.Text(localization, "arc.PaymentFlow.Cleared", d.Cleared),
            Settled = ArcLocalization.Text(localization, "arc.PaymentFlow.Settled", d.Settled),
            AuthorizationPhase = ArcLocalization.Text(localization, "arc.PaymentFlow.AuthorizationPhase", d.AuthorizationPhase),
            SettlementPhase = ArcLocalization.Text(localization, "arc.PaymentFlow.SettlementPhase", d.SettlementPhase),
            SettlementTime = ArcLocalization.Text(localization, "arc.PaymentFlow.SettlementTime", d.SettlementTime),
            FeeText = fee => ArcLocalization.Text(localization, "arc.PaymentFlow.FeeText", "Fee {0}", fee),
            Summary = ArcLocalization.Text(localization, "arc.PaymentFlow.Summary", d.Summary),
        };
    }

    public string Terminal { get; init; } = "Checkout";
    public string TerminalMeta { get; init; } = "Tap to pay";
    public string TerminalHover { get; init; } = "A card or phone is tapped on the reader";
    public string Processor { get; init; } = "Stripe";
    public string ProcessorMeta { get; init; } = "Processor";
    public string ProcessorHover { get; init; } = "Checks risk and forwards the request";
    public string Network { get; init; } = "Mastercard";
    public string NetworkMeta { get; init; } = "Card network";
    public string NetworkHover { get; init; } = "Routes it to the bank that issued the card";
    public string Issuer { get; init; } = "Bank";
    public string IssuerMeta { get; init; } = "Card issuer";
    public string IssuerHover { get; init; } = "Checks the balance and holds the funds";
    public string Merchant { get; init; } = "Your balance";
    public string MerchantHover { get; init; } = "Receives the payout, minus fees";
    public string Authorizing { get; init; } = "Authorizing";
    public string CheckingRisk { get; init; } = "Checking risk";
    public string RiskChecked { get; init; } = "Risk checked";
    public string RoutedToBank { get; init; } = "Routed to bank";
    public string FundsHeld { get; init; } = "Funds held";
    public string Approved { get; init; } = "Approved";
    public string Declined { get; init; } = "Declined";
    public string Cleared { get; init; } = "Cleared";
    public string Settled { get; init; } = "Settled";
    public string AuthorizationPhase { get; init; } = "Authorization";
    public string SettlementPhase { get; init; } = "Settlement";
    public string SettlementTime { get; init; } = "Next business day";
    public Func<string, string> FeeText { get; init; } = static fee => $"Fee {fee}";
    public string Summary { get; init; } = "Approved in about a second, paid out the next business day minus processing fees.";
}

/// <summary>
/// Official Arc animated Payment Flow illustration: four horizontal stops (<c>Checkout → Stripe → Mastercard → Bank</c>)
/// plus a bottom-left <c>Your balance</c> payout card connected via a two-rail authorization &amp; settlement topology.
/// Amount chips travel along the top authorization rail (literally slipping underneath each card during processing),
/// return with an <c>✓ Approved</c> chip repainting the path in emerald green, and then settle down the bottom rail
/// through vertical dashed waypoints—crossfading from gross to net amount at the processor fee waypoint—before rolling
/// up the merchant balance. A bottom step row tracks authorization seconds and next-business-day settlement progress.
/// </summary>
public sealed partial class PaymentFlow : Illustration
{
    private const float LogicalW = 880f;
    private const float LogicalH = 282f;
    private const double CycleDuration = 15.0;

    // 4 top cards + 1 bottom-left balance card
    private static readonly Rect[] CardRects =
    [
        new(24f, 26f, 154f, 64f),   // 0: Checkout
        new(250f, 26f, 154f, 64f),  // 1: Stripe
        new(476f, 26f, 154f, 64f),  // 2: Mastercard
        new(702f, 26f, 154f, 64f),  // 3: Bank
        new(24f, 148f, 154f, 64f),  // 4: Your balance
    ];

    private const float TopWireY = 58f;
    private const float BottomRailY = 180f;
    private const float BankDropX = 779f;     // CardRects[3].Center.X
    private const float NetworkWayX = 553f;   // CardRects[2].Center.X
    private const float ProcessorWayX = 327f; // CardRects[1].Center.X

    private static readonly Stroke s_wireBase = new(1.3f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_wireLit = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dashedDrop = new(1.25f, StrokeCap.Round, StrokeJoin.Round, 4f, [3f, 3.5f]);
    private static readonly (Point[] Pts, VectorPath Path, float TotalLen) s_settlementRail = CreateSettlementRail();

    private static (Point[], VectorPath, float) CreateSettlementRail()
    {
        var pts = BuildSettlementRailPath(out var path);
        float total = 0f;
        for (int i = 1; i < pts.Length; i++)
            total += IllustrationArcDrawing.Hypot(pts[i].X - pts[i - 1].X, pts[i].Y - pts[i - 1].Y);
        return (pts, path, total);
    }

    // Cached formatted strings (zero per-frame allocations)
    private string? _cachedFmtCurrency;
    private decimal _cachedFmtAmountVal = decimal.MinValue;
    private string _cachedFmtAmountStr = "";
    private decimal _cachedFmtNetVal = decimal.MinValue;
    private string _cachedFmtNetStr = "";
    private decimal _cachedFmtFeeVal = decimal.MinValue;
    private string _cachedFmtFeeStr = "";
    private decimal _cachedFmtBalVal = decimal.MinValue;
    private string _cachedFmtBalStr = "";
    private int _cachedAuthCs = int.MinValue;
    private string _cachedAuthStr = "";

    private string FormatAmountCached(decimal val, ref decimal cachedVal, ref string cachedStr)
    {
        if (val == cachedVal && ReferenceEquals(_currency, _cachedFmtCurrency))
        {
            return cachedStr;
        }
        if (!ReferenceEquals(_currency, _cachedFmtCurrency))
        {
            _cachedFmtCurrency = _currency;
            _cachedFmtAmountVal = decimal.MinValue;
            _cachedFmtNetVal = decimal.MinValue;
            _cachedFmtFeeVal = decimal.MinValue;
            _cachedFmtBalVal = decimal.MinValue;
        }
        cachedVal = val;
        cachedStr = FormatAmount(val);
        return cachedStr;
    }

    private decimal _amount = 42.50m;
    private decimal _fee = 1.53m;
    private decimal _initialBalance = 1284.10m;
    private string _currency = "USD";
    private string _merchantName = "Your balance";
    private string _cardLast4 = "4242";
    private int _authorizationMs = 1340;
    private int _declineEvery;
    private bool _hideSteps;
    private PaymentFlowLabels? _labels;

    // Simulation state
    private double _flowTime;
    private double _rateScale = 1.0;
    private double _rateVel;
    private int _completedLoops;
    private decimal _settledBalance = 1284.10m;
    private int _lastDecisionLoop = -1;
    private int _lastSettledLoop = -1;
    private int _hoveredCard = -1;

    /// <summary>Gross payment charge (default 42.50).</summary>
    public decimal Amount
    {
        get => _amount;
        set => _amount = value > 0m ? value : 42.50m;
    }

    /// <summary>Processor fee deducted at settlement (default 1.53).</summary>
    public decimal Fee
    {
        get => _fee;
        set => _fee = value >= 0m ? value : 0m;
    }

    /// <summary>Starting merchant balance before payouts accumulate (default 1,284.10).</summary>
    public decimal InitialBalance
    {
        get => _initialBalance;
        set
        {
            _initialBalance = value;
            if (_completedLoops == 0)
            {
                _settledBalance = value;
            }
        }
    }

    /// <summary>ISO currency code (USD, EUR, GBP, JPY, etc.) or currency symbol.</summary>
    public string Currency
    {
        get => _currency;
        set => _currency = string.IsNullOrWhiteSpace(value) ? "USD" : value;
    }

    /// <summary>Optional merchant card title override (default <c>"Your balance"</c>).</summary>
    public string MerchantName
    {
        get => _merchantName;
        set => _merchantName = string.IsNullOrWhiteSpace(value) ? "Your balance" : value;
    }

    /// <summary>Last four digits of the card (kept for API compatibility).</summary>
    public string CardLast4
    {
        get => _cardLast4;
        set => _cardLast4 = string.IsNullOrWhiteSpace(value) ? "4242" : value;
    }

    /// <summary>Authorization latency displayed in the step row in milliseconds (default 1340 ms).</summary>
    public int AuthorizationMs
    {
        get => _authorizationMs;
        set => _authorizationMs = Math.Clamp(value, 100, 9990);
    }

    /// <summary>Decline every N-th payment when &gt; 0 (default 0, matching official Arc where every loop approves and settles).</summary>
    public int DeclineEvery
    {
        get => _declineEvery;
        set => _declineEvery = Math.Max(0, value);
    }

    /// <summary>Hides the bottom Authorization / Settlement step row when true (default false).</summary>
    public bool HideSteps
    {
        get => _hideSteps;
        set => _hideSteps = value;
    }

    /// <summary>All visible strings (override for localization).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public PaymentFlowLabels Labels
    {
        get => _labels ?? PaymentFlowLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set => _labels = value;
    }

    private PaymentFlowLabels EffectiveLabels => _labels ?? PaymentFlowLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Net payout deposited into the merchant balance per approved loop (<c>Amount - Fee</c>).</summary>
    public decimal NetAmount => Math.Max(0m, _amount - _fee);

    /// <summary>Current accumulated merchant balance.</summary>
    public decimal Balance => _settledBalance;

    /// <summary>Number of payments completed so far.</summary>
    public int PaymentCount => _completedLoops;

    /// <summary>Raised when a payment is approved or declined.</summary>
    public event EventHandler<PaymentCompletedEventArgs>? PaymentCompleted;

    /// <summary>Callback invoked with outcome and updated balance on each decision.</summary>
    public Action<PaymentOutcome, decimal>? OnPaymentCompleted { get; set; }

    /// <summary>Number of stages in the payment lifecycle (6).</summary>
    public override int StepCount => 6;

    protected override string SlotName => "arc-illustration-payment-flow";
    protected override string DefaultAccessibleLabel => "Animated card payment flow showing authorization, approval, fee deduction, and merchant settlement";
    protected override string EffectiveTitle => Title ?? "Payment flow";
    internal override bool UseOfficialArcMode => true;
    internal override double SceneWidth => LogicalW;
    internal override double SceneHeight => _hideSteps ? 232.0 : LogicalH;
    internal override int OfficialPacketCount => 1;
    internal override string? OfficialHoveredId => _hoveredCard switch
    {
        0 => "checkout",
        1 => "processor",
        2 => "network",
        3 => "issuer",
        4 => "merchant",
        _ => null,
    };

    /// <summary>Formats <paramref name="amount"/> with the configured <see cref="Currency"/> symbol or ISO prefix.</summary>
    public string FormatAmount(decimal amount)
    {
        string code = (_currency ?? "USD").Trim();
        string upper = code.ToUpperInvariant();
        string decimals = upper is "JPY" or "KRW" ? "N0" : "N2";
        string num = amount.ToString(decimals, CultureInfo.InvariantCulture);
        return upper switch
        {
            "USD" or "$" => "$" + num,
            "EUR" or "€" => "€" + num,
            "GBP" or "£" => "£" + num,
            "JPY" or "¥" => "¥" + num,
            "CNY" => "¥" + num,
            _ when code.Length == 1 => code + num,
            _ => upper + " " + num,
        };
    }

    protected override void SyncSubclassProps()
    {
        _ = _labels is null ? PaymentFlowLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
    }

    internal override void OnOfficialRestart()
    {
        _flowTime = 0.0;
        _rateScale = 1.0;
        _rateVel = 0.0;
        _completedLoops = 0;
        _settledBalance = _initialBalance;
        _lastDecisionLoop = -1;
        _lastSettledLoop = -1;
        var labels = EffectiveLabels;
        SetOfficialStep(0, IsPoster ? labels.Summary : labels.TerminalMeta);
        SetOfficialPhase(0f);
    }

    internal override void OnOfficialTick(double dt)
    {
        double targetRate = _hoveredCard >= 0 ? 0.35 : 1.0;
        IllustrationArcDrawing.StepCriticallyDampedSpring(ref _rateScale, ref _rateVel, targetRate, omega: 9.0, dt: dt);
        _flowTime += dt * _rateScale;

        int loopIdx = (int)Math.Floor(_flowTime / CycleDuration);
        double lt = _flowTime - loopIdx * CycleDuration;
        bool willDecline = _declineEvery > 0 && ((loopIdx + 1) % _declineEvery == 0);

        // Fire decision event when issuer approves/declines (t >= 4.2s)
        if (lt >= 4.2 && loopIdx > _lastDecisionLoop)
        {
            _lastDecisionLoop = loopIdx;
            _completedLoops++;
            var outcome = willDecline ? PaymentOutcome.Declined : PaymentOutcome.Approved;
            if (!willDecline)
            {
                // Update settled balance upon arrival at merchant (or immediately for short checks if needed)
            }
            PaymentCompleted?.Invoke(this, new PaymentCompletedEventArgs(!willDecline, _amount));
            OnPaymentCompleted?.Invoke(outcome, _settledBalance + (willDecline ? 0m : NetAmount));
        }

        // Credit merchant balance when settlement chip arrives at Your balance (t >= 12.1s)
        if (!willDecline && lt >= 12.1 && loopIdx > _lastSettledLoop)
        {
            _lastSettledLoop = loopIdx;
            _settledBalance += NetAmount;
        }

        int step = lt switch
        {
            < 1.8 => 0,
            < 3.1 => 1,
            < 4.3 => 2,
            < 6.8 => 3,
            < 10.6 => 4,
            _ => 5,
        };
        string cap = step switch
        {
            0 => "Card tapped at checkout and sent to processor",
            1 => "Processor checks risk and routes to card network",
            2 => "Issuing bank verifies funds and holds authorization",
            3 => willDecline ? "Issuing bank declined the authorization" : "Approval returns to checkout in under two seconds",
            4 => "Next business day settlement clears and deducts processor fee",
            _ => "Net payout lands in your balance",
        };
        SetOfficialStep(step, cap);
        SetOfficialPhase((float)(lt / CycleDuration));
    }

    internal override void OnOfficialHover(Point? scenePoint)
    {
        _hoveredCard = -1;
        if (scenePoint is not { } pt) return;
        for (int i = 0; i < CardRects.Length; i++)
        {
            if (CardRects[i].Inflate(4f).Contains(pt))
            {
                _hoveredCard = i;
                return;
            }
        }
    }

    internal override bool IsOfficialPointInteractive(Point scenePoint)
    {
        for (int i = 0; i < CardRects.Length; i++)
            if (CardRects[i].Inflate(4f).Contains(scenePoint)) return true;
        return false;
    }

    internal override bool RenderOfficialArcStage(DrawingContext dc, TextEngine? textEngine, Rect box, double scale)
    {
        var pal = RendererPalette;
        var tokens = ArcThemeManager.PeekTokens();
        var labels = EffectiveLabels;
        Color accent = ResolveAccent(tokens);
        Color fg = pal.ColorOf(IllustrationInk.Foreground);
        Color secondary = pal.ColorOf(IllustrationInk.Secondary);
        Color muted = pal.ColorOf(IllustrationInk.Muted);
        Color line = pal.ColorOf(IllustrationInk.Line);
        Color strongLine = pal.ColorOf(IllustrationInk.StrongLine);
        Color surface = pal.ColorOf(IllustrationInk.Surface);
        Color surfaceMuted = pal.ColorOf(IllustrationInk.SurfaceMuted);
        Color success = pal.ColorOf(IllustrationInk.Success);
        Color danger = pal.ColorOf(IllustrationInk.Danger);

        int loopIdx = (int)Math.Floor(_flowTime / CycleDuration);
        // Reduced motion shows settled frame just after fee deduction (~10.9s into cycle)
        double lt = IsPoster ? 10.85 : (_flowTime - loopIdx * CycleDuration);
        bool willDecline = !IsPoster && _declineEvery > 0 && ((loopIdx + 1) % _declineEvery == 0);

        // ---- Derive phase progress & live card statuses ----
        float authProgress = IllustrationArcDrawing.Clamp01((float)((lt - 0.35) / 6.15));
        float settleProgress = willDecline ? 0f : IllustrationArcDrawing.Clamp01((float)((lt - 7.35) / 5.15));
        double displayedAuthSec = (_authorizationMs / 1000.0) * authProgress;

        // Animated balance roll-up between t=11.9 and t=12.9
        decimal shownBalance = _settledBalance;
        if (!willDecline && !IsPoster && lt >= 11.85 && lt < 12.85)
        {
            decimal baseBal = _lastSettledLoop == loopIdx ? _settledBalance - NetAmount : _settledBalance;
            float roll = IllustrationArcDrawing.EaseOutCubic((float)((lt - 11.85) / 1.0));
            shownBalance = baseBal + NetAmount * (decimal)roll;
        }

        // ---- 1. Top Authorization Wires & Bottom Settlement Rail ----
        // Top 3 horizontal wires between cards 0-1, 1-2, 2-3
        for (int i = 0; i < 3; i++)
        {
            Point a = new(CardRects[i].Right, TopWireY);
            Point b = new(CardRects[i + 1].X, TopWireY);
            dc.DrawLine(a, b, strongLine, s_wireBase);

            // Outbound accent paint (t: 0.55->1.75, 1.75->2.95, 2.95->4.15)
            float outStart = 0.55f + i * 1.20f;
            float outEnd = outStart + 1.05f;
            float outFill = IllustrationArcDrawing.Clamp01((float)((lt - outStart) / (outEnd - outStart)));

            // Return approval/decline paint (right-to-left: seg 2: 4.3->5.0, seg 1: 5.0->5.75, seg 0: 5.75->6.5)
            float retStart = 4.30f + (2 - i) * 0.72f;
            float retEnd = retStart + 0.72f;
            float retFill = IllustrationArcDrawing.Clamp01((float)((lt - retStart) / (retEnd - retStart)));

            // Fade top wire tint cleanly once settlement starts
            float topFade = lt > 7.2 ? MathF.Max(0f, 1f - (float)((lt - 7.2) / 0.8)) : 1f;

            if (outFill > 0.01f && topFade > 0.01f)
            {
                Point mid = new(IllustrationArcDrawing.Lerp(a.X, b.X, outFill), TopWireY);
                dc.DrawLine(a, mid, IllustrationArcDrawing.ScaleAlpha(fg, 0.72f * topFade), s_wireLit);
            }
            if (retFill > 0.01f && topFade > 0.01f)
            {
                Color retColor = willDecline ? danger : success;
                Point mid = new(IllustrationArcDrawing.Lerp(b.X, a.X, retFill), TopWireY);
                dc.DrawLine(b, mid, IllustrationArcDrawing.ScaleAlpha(retColor, 0.88f * topFade), s_wireLit);
            }
        }

        // Bottom settlement rail (Bank.Bottom -> down -> curve left -> Balance.Right)
        var (railLut, railFullPath, railTotalLen) = s_settlementRail;
        dc.StrokePath(railFullPath, strongLine, s_wireBase);

        // Vertical dashed drop lines from Mastercard and Stripe down to rail waypoints
        bool networkCleared = !willDecline && lt >= 9.25;
        bool processorFeeTaken = !willDecline && lt >= 10.65;
        dc.DrawLine(
            new Point(NetworkWayX, CardRects[2].Bottom + 3f),
            new Point(NetworkWayX, BottomRailY - 4f),
            networkCleared ? fg : strongLine,
            s_dashedDrop);
        dc.DrawLine(
            new Point(ProcessorWayX, CardRects[1].Bottom + 3f),
            new Point(ProcessorWayX, BottomRailY - 4f),
            processorFeeTaken ? fg : strongLine,
            s_dashedDrop);

        // Highlight active portion of settlement rail behind moving settlement chip
        if (!willDecline && settleProgress > 0.005f)
        {
            float railFade = lt > 13.4 ? MathF.Max(0f, 1f - (float)((lt - 13.4) / 0.9)) : 1f;
            if (railFade > 0.01f)
            {
                DrawPartialPolyline(dc, railLut, railTotalLen, settleProgress, IllustrationArcDrawing.ScaleAlpha(fg, 0.78f * railFade), 1.65f);
            }
        }

        // Waypoint circles on bottom rail
        DrawWaypoint(dc, new Point(NetworkWayX, BottomRailY), surface, strongLine, fg, filled: networkCleared && lt < 13.6);
        DrawWaypoint(dc, new Point(ProcessorWayX, BottomRailY), surface, strongLine, fg, filled: processorFeeTaken && lt < 13.6);

        // ---- 2. Moving Pill Chips (DRAWN BEFORE CARDS so they literally slip UNDER each card!!) ----
        // 2a. Outbound gross amount chip ($42.50) along top rail (0.55s -> 4.15s)
        if (lt >= 0.45 && lt <= 4.30)
        {
            float chipX = ComputeTopOutboundChipX(lt);
            float alpha = lt < 0.65 ? (float)((lt - 0.45) / 0.20)
                : lt > 4.05 ? (float)((4.30 - lt) / 0.25) : 1f;
            string grossText = FormatAmountCached(_amount, ref _cachedFmtAmountVal, ref _cachedFmtAmountStr);
            DrawAmountChip(dc, pal, textEngine, new Point(chipX, TopWireY), grossText,
                fill: surfaceMuted, border: strongLine, textColor: fg, alpha: alpha, showCheck: false, checkColor: success);
        }

        // 2b. Return Approved / Declined chip along top rail (4.25s -> 6.65s)
        if (lt >= 4.25 && lt <= 6.65)
        {
            float chipX = ComputeTopReturnChipX(lt);
            float alpha = lt < 4.45 ? (float)((lt - 4.25) / 0.20)
                : lt > 6.40 ? (float)((6.65 - lt) / 0.25) : 1f;
            Color tone = willDecline ? danger : success;
            Color chipFill = IllustrationArcDrawing.BlendColor(surface, tone, 0.12f);
            Color chipBorder = IllustrationArcDrawing.ScaleAlpha(tone, 0.62f);
            string chipText = willDecline ? labels.Declined : labels.Approved;
            DrawAmountChip(dc, pal, textEngine, new Point(chipX, TopWireY), chipText,
                fill: chipFill, border: chipBorder, textColor: fg, alpha: alpha, showCheck: !willDecline, checkColor: tone);
        }

        // 2c. Settlement chip along bottom rail (7.35s -> 12.50s), crossfading $42.50 -> $40.97 at Stripe waypoint!
        if (!willDecline && lt >= 7.35 && lt <= 12.50)
        {
            float u = IllustrationArcDrawing.Clamp01((float)((lt - 7.35) / 5.0));
            Point chipPos = SamplePolyline(railLut, railTotalLen, u);
            float alpha = lt < 7.60 ? (float)((lt - 7.35) / 0.25)
                : lt > 12.15 ? (float)((12.50 - lt) / 0.35) : 1f;
            bool afterFee = chipPos.X <= ProcessorWayX + 6f;
            string label = afterFee
                ? FormatAmountCached(NetAmount, ref _cachedFmtNetVal, ref _cachedFmtNetStr)
                : FormatAmountCached(_amount, ref _cachedFmtAmountVal, ref _cachedFmtAmountStr);
            DrawAmountChip(dc, pal, textEngine, chipPos, label,
                fill: surfaceMuted, border: strongLine, textColor: fg, alpha: alpha, showCheck: false, checkColor: success);
        }

        // ---- 3. Five Rounded Cards (drawn ON TOP of moving chips so chips tuck under cards!) ----
        DrawPaymentCard(dc, pal, textEngine, 0, lt, willDecline, shownBalance, accent, fg, secondary, muted, line, strongLine, surface, success, danger);
        DrawPaymentCard(dc, pal, textEngine, 1, lt, willDecline, shownBalance, accent, fg, secondary, muted, line, strongLine, surface, success, danger);
        DrawPaymentCard(dc, pal, textEngine, 2, lt, willDecline, shownBalance, accent, fg, secondary, muted, line, strongLine, surface, success, danger);
        DrawPaymentCard(dc, pal, textEngine, 3, lt, willDecline, shownBalance, accent, fg, secondary, muted, line, strongLine, surface, success, danger);
        DrawPaymentCard(dc, pal, textEngine, 4, lt, willDecline, shownBalance, accent, fg, secondary, muted, line, strongLine, surface, success, danger);

        // ---- 4. Bottom Two-Phase Progress Step Row (Authorization | Settlement) ----
        if (!_hideSteps)
        {
            float rowY = 238f;
            float leftX = 24f;
            float colW = 402f;
            float rightX = LogicalW - 24f - colW;

            // Left: Authorization + live timer "0.54 s" -> "1.34 s"
            int authCs = (int)Math.Round(displayedAuthSec * 100.0);
            if (authCs != _cachedAuthCs)
            {
                _cachedAuthCs = authCs;
                _cachedAuthStr = string.Create(CultureInfo.InvariantCulture, $"{displayedAuthSec:0.00} s");
            }
            DrawPhaseBar(
                dc, pal, textEngine,
                leftX, rowY, colW,
                labels.AuthorizationPhase,
                _cachedAuthStr,
                authProgress,
                active: lt < 7.2,
                fillColor: fg,
                fg, muted, line);

            // Right: Settlement + "Next business day"
            DrawPhaseBar(
                dc, pal, textEngine,
                rightX, rowY, colW,
                labels.SettlementPhase,
                labels.SettlementTime,
                settleProgress,
                active: !willDecline && lt >= 7.2,
                fillColor: fg,
                fg, muted, line);
        }

        // ---- 5. Hover Detail Tag ----
        if (_hoveredCard >= 0)
        {
            string tag = _hoveredCard switch
            {
                0 => labels.TerminalHover,
                1 => labels.ProcessorHover,
                2 => labels.NetworkHover,
                3 => labels.IssuerHover,
                _ => labels.MerchantHover,
            };
            var r = CardRects[_hoveredCard];
            IllustrationArcDrawing.DrawHoverTag(
                dc, pal, textEngine,
                new Point(r.Center.X, _hoveredCard == 4 ? r.Bottom : r.Y),
                tag, LogicalW, above: _hoveredCard != 4);
        }

        return true;
    }

    private void DrawPaymentCard(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        int index,
        double lt,
        bool willDecline,
        decimal shownBalance,
        Color accent,
        Color fg,
        Color secondary,
        Color muted,
        Color line,
        Color strongLine,
        Color surface,
        Color success,
        Color danger)
    {
        var rect = CardRects[index];
        bool isHovered = _hoveredCard == index;
        var labels = EffectiveLabels;

        string title;
        string status;
        Color dotColor = muted;
        Color borderColor = line;
        Color statusInk = secondary;
        IllustrationBrandMark mark;
        float borderThickness = 1f;

        switch (index)
        {
            case 0: // Checkout
                title = labels.Terminal;
                mark = IllustrationBrandMark.NfcTap;
                if (lt < 0.40)
                {
                    status = labels.TerminalMeta;
                    dotColor = IllustrationArcDrawing.ScaleAlpha(muted, 0.55f);
                }
                else if (lt < 6.45)
                {
                    status = labels.Authorizing;
                    dotColor = fg;
                    borderColor = fg;
                    borderThickness = 1.2f;
                }
                else if (willDecline)
                {
                    status = labels.Declined;
                    dotColor = danger;
                    borderColor = IllustrationArcDrawing.ScaleAlpha(danger, 0.72f);
                    statusInk = danger;
                    borderThickness = 1.25f;
                }
                else
                {
                    status = labels.Approved;
                    dotColor = success;
                    borderColor = IllustrationArcDrawing.ScaleAlpha(success, 0.65f);
                    statusInk = success;
                    borderThickness = 1.2f;
                }
                break;

            case 1: // Stripe
                title = labels.Processor;
                mark = IllustrationBrandMark.Stripe;
                if (lt < 1.30)
                {
                    status = labels.ProcessorMeta;
                    dotColor = IllustrationArcDrawing.ScaleAlpha(muted, 0.55f);
                }
                else if (lt < 2.05)
                {
                    status = labels.CheckingRisk;
                    dotColor = fg;
                    borderColor = fg;
                    borderThickness = 1.2f;
                }
                else if (!willDecline && lt >= 10.45 && lt < 13.8)
                {
                    status = labels.FeeText(FormatAmountCached(_fee, ref _cachedFmtFeeVal, ref _cachedFmtFeeStr));
                    dotColor = fg;
                    borderColor = fg;
                    borderThickness = 1.25f;
                }
                else
                {
                    status = labels.RiskChecked;
                    dotColor = fg;
                }
                break;

            case 2: // Mastercard
                title = labels.Network;
                mark = IllustrationBrandMark.Mastercard;
                if (lt < 2.55)
                {
                    status = labels.NetworkMeta;
                    dotColor = IllustrationArcDrawing.ScaleAlpha(muted, 0.55f);
                }
                else if (!willDecline && lt >= 9.20 && lt < 13.8)
                {
                    status = labels.Cleared;
                    dotColor = fg;
                }
                else
                {
                    status = labels.RoutedToBank;
                    dotColor = fg;
                }
                break;

            case 3: // Bank
                title = labels.Issuer;
                mark = IllustrationBrandMark.Bank;
                if (lt < 3.70)
                {
                    status = labels.IssuerMeta;
                    dotColor = IllustrationArcDrawing.ScaleAlpha(muted, 0.55f);
                }
                else if (lt < 4.35)
                {
                    status = labels.Authorizing;
                    dotColor = fg;
                    borderColor = fg;
                    borderThickness = 1.2f;
                }
                else if (willDecline)
                {
                    status = labels.Declined;
                    dotColor = danger;
                    borderColor = IllustrationArcDrawing.ScaleAlpha(danger, 0.65f);
                    statusInk = danger;
                }
                else if (lt < 7.30)
                {
                    status = labels.FundsHeld;
                    dotColor = fg;
                }
                else
                {
                    status = labels.Settled;
                    dotColor = success;
                    borderColor = IllustrationArcDrawing.ScaleAlpha(success, 0.65f);
                    statusInk = success;
                    borderThickness = 1.2f;
                }
                break;

            default: // 4: Your balance
                title = string.Equals(_merchantName, "Your balance", StringComparison.Ordinal) ? labels.Merchant : _merchantName;
                mark = IllustrationBrandMark.Store;
                status = FormatAmountCached(shownBalance, ref _cachedFmtBalVal, ref _cachedFmtBalStr);
                bool credited = !willDecline && lt >= 11.85 && lt < 14.2;
                dotColor = credited ? success : IllustrationArcDrawing.ScaleAlpha(muted, 0.45f);
                if (credited)
                {
                    borderColor = IllustrationArcDrawing.ScaleAlpha(success, 0.65f);
                    statusInk = success;
                    borderThickness = 1.25f;
                }
                break;
        }

        if (isHovered)
        {
            borderColor = accent;
            borderThickness = 1.4f;
        }

        var rr = new RoundRect(rect, 15f);
        dc.DrawBoxShadow(rr, pal.RestingShadow);
        dc.FillRoundRect(rr, surface);
        dc.StrokeRoundRect(rr, borderColor, IllustrationArcDrawing.GetPlainStroke(borderThickness));

        // Icon
        IllustrationArcDrawing.DrawBrandMark(dc, pal, mark, new Rect(rect.X + 14f, rect.Center.Y - 9f, 18f, 18f), secondary);

        // Title + status dot + status line
        float textX = rect.X + 41f;
        float maxW = rect.Width - 50f;
        var titleL = pal.GetTextSized(textEngine, title, 13.5f, FontWeight.Medium, maxWidth: maxW);
        var statusL = pal.GetTextSized(textEngine, status, 12f, FontWeight.Normal, tabular: index == 4, maxWidth: maxW - 10f);

        float ty = rect.Y + 14f;
        if (titleL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, titleL, new Point(textX, ty), fg);
        }
        float sy = ty + 20f;
        dc.FillCircle(new Point(textX + 3f, sy + 7.5f), 2.8f, dotColor);
        if (statusL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, statusL, new Point(textX + 10.5f, sy), statusInk);
        }

        // Edge ports
        if (index is 0 or 1 or 2) DrawPort(dc, new Point(rect.Right, TopWireY), surface, strongLine);
        if (index is 1 or 2 or 3) DrawPort(dc, new Point(rect.X, TopWireY), surface, strongLine);
        if (index is 1 or 2 or 3) DrawPort(dc, new Point(rect.Center.X, rect.Bottom), surface, strongLine);
        if (index == 4) DrawPort(dc, new Point(rect.Right, BottomRailY), surface, strongLine);
    }

    private static float ComputeTopOutboundChipX(double lt)
    {
        // Smoothly glides between card centers, pausing briefly tucked under each card
        // 0.55->1.75: card 0 -> card 1
        // 1.75->2.95: card 1 -> card 2
        // 2.95->4.15: card 2 -> card 3
        if (lt < 1.75)
        {
            float u = IllustrationArcDrawing.EaseInOutCubic((float)((lt - 0.55) / 1.20));
            return IllustrationArcDrawing.Lerp(CardRects[0].Center.X + 42f, CardRects[1].Center.X, u);
        }
        if (lt < 2.95)
        {
            float u = IllustrationArcDrawing.EaseInOutCubic((float)((lt - 1.75) / 1.20));
            return IllustrationArcDrawing.Lerp(CardRects[1].Center.X, CardRects[2].Center.X, u);
        }
        float u3 = IllustrationArcDrawing.EaseInOutCubic((float)((lt - 2.95) / 1.20));
        return IllustrationArcDrawing.Lerp(CardRects[2].Center.X, CardRects[3].Center.X - 24f, u3);
    }

    private static float ComputeTopReturnChipX(double lt)
    {
        // Returns right-to-left from Bank (3) -> Checkout (0) across 4.30s -> 6.55s
        float u = IllustrationArcDrawing.EaseInOutQuad((float)((lt - 4.30) / 2.25));
        return IllustrationArcDrawing.Lerp(CardRects[3].Center.X - 24f, CardRects[0].Center.X + 24f, u);
    }

    private static void DrawAmountChip(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Point center,
        string text,
        Color fill,
        Color border,
        Color textColor,
        float alpha,
        bool showCheck,
        Color checkColor)
    {
        if (alpha <= 0.02f) return;
        var layout = pal.GetTextSized(textEngine, text, 12f, FontWeight.Medium, tabular: true);
        float tw = layout?.Width ?? (text.Length * 7f);
        float th = layout?.Height ?? 14f;
        float checkSpace = showCheck ? 15f : 0f;
        float w = tw + checkSpace + 20f;
        float h = 26f;
        var rect = new Rect(center.X - w * 0.5f, center.Y - h * 0.5f, w, h);
        var rr = new RoundRect(rect, h * 0.5f);

        dc.FillRoundRect(rr, IllustrationArcDrawing.ScaleAlpha(fill, alpha));
        dc.StrokeRoundRect(rr, IllustrationArcDrawing.ScaleAlpha(border, alpha), IllustrationArcDrawing.GetPlainStroke(1.1f));

        float x = rect.X + 10f;
        if (showCheck)
        {
            pal.DrawIconColor(dc, IllustrationGlyphs.CheckMark, new Rect(x - 1f, rect.Center.Y - 6f, 12f, 12f), IllustrationArcDrawing.ScaleAlpha(checkColor, alpha));
            x += checkSpace;
        }
        if (layout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(
                dc, layout,
                new Point(x, rect.Center.Y - th * 0.5f),
                IllustrationArcDrawing.ScaleAlpha(textColor, alpha));
        }
    }

    private static void DrawPort(DrawingContext dc, Point c, Color surface, Color stroke)
    {
        dc.FillCircle(c, 3f, surface);
        dc.StrokeCircle(c, 3f, stroke, IllustrationArcDrawing.GetPlainStroke(1.1f));
    }

    private static void DrawWaypoint(DrawingContext dc, Point c, Color surface, Color stroke, Color fill, bool filled)
    {
        dc.FillCircle(c, 4.2f, filled ? fill : surface);
        dc.StrokeCircle(c, 4.2f, filled ? fill : stroke, IllustrationArcDrawing.GetPlainStroke(1.25f));
    }

    private static void DrawPhaseBar(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        float x,
        float y,
        float width,
        string leftLabel,
        string rightLabel,
        float progress,
        bool active,
        Color fillColor,
        Color fg,
        Color muted,
        Color line)
    {
        var leftL = pal.GetTextSized(textEngine, leftLabel, 13f, active ? FontWeight.Medium : FontWeight.Normal);
        var rightL = pal.GetTextSized(textEngine, rightLabel, 12.5f, FontWeight.Normal, tabular: true);
        if (leftL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, leftL, new Point(x, y), active ? fg : muted);
        }
        if (rightL is not null)
        {
            IllustrationRendererPalette.DrawTextColor(dc, rightL, new Point(x + width - rightL.Width, y + 0.5f), muted);
        }

        float trackY = y + 24f;
        dc.FillRoundRect(new RoundRect(new Rect(x, trackY, width, 2.5f), 1.25f), line);
        if (progress > 0.005f)
        {
            dc.FillRoundRect(new RoundRect(new Rect(x, trackY, width * IllustrationArcDrawing.Clamp01(progress), 2.5f), 1.25f), fillColor);
        }
    }

    private static Point[] BuildSettlementRailPath(out VectorPath fullPath)
    {
        const float r = 16f;
        float topY = CardRects[3].Bottom;
        float rightX = BankDropX;
        float leftX = CardRects[4].Right;
        var pts = new Point[14];
        pts[0] = new Point(rightX, topY);
        pts[1] = new Point(rightX, BottomRailY - r);
        // 90-degree smooth rounded bend
        for (int i = 0; i <= 8; i++)
        {
            float a = (i / 8f) * (MathF.PI * 0.5f);
            pts[2 + i] = new Point((rightX - r) + MathF.Cos(a) * r, (BottomRailY - r) + MathF.Sin(a) * r);
        }
        pts[11] = new Point(NetworkWayX, BottomRailY);
        pts[12] = new Point(ProcessorWayX, BottomRailY);
        pts[13] = new Point(leftX, BottomRailY);

        var pb = new PathBuilder();
        pb.MoveTo(pts[0]);
        for (int i = 1; i < pts.Length; i++) pb.LineTo(pts[i]);
        fullPath = pb.ToPath();
        return pts;
    }

    private static Point SamplePolyline(Point[] pts, float total, float fraction)
    {
        float f = IllustrationArcDrawing.Clamp01(fraction);
        float target = f * total;
        float acc = 0f;
        for (int i = 1; i < pts.Length; i++)
        {
            float seg = IllustrationArcDrawing.Hypot(pts[i].X - pts[i - 1].X, pts[i].Y - pts[i - 1].Y);
            if (acc + seg >= target || i == pts.Length - 1)
            {
                float u = seg > 1e-4f ? (target - acc) / seg : 0f;
                return new Point(
                    pts[i - 1].X + (pts[i].X - pts[i - 1].X) * u,
                    pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * u);
            }
            acc += seg;
        }
        return pts[^1];
    }

    private static void DrawPartialPolyline(DrawingContext dc, Point[] pts, float total, float fraction, Color color, float thickness)
    {
        float f = IllustrationArcDrawing.Clamp01(fraction);
        if (f <= 0.002f) return;
        float target = f * total;
        float acc = 0f;
        Span<Point> outPts = stackalloc Point[pts.Length];
        int count = 0;
        outPts[count++] = pts[0];
        for (int i = 1; i < pts.Length; i++)
        {
            float seg = IllustrationArcDrawing.Hypot(pts[i].X - pts[i - 1].X, pts[i].Y - pts[i - 1].Y);
            if (acc + seg < target)
            {
                outPts[count++] = pts[i];
                acc += seg;
            }
            else
            {
                float u = seg > 1e-4f ? (target - acc) / seg : 0f;
                outPts[count++] = new Point(
                    pts[i - 1].X + (pts[i].X - pts[i - 1].X) * u,
                    pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * u);
                break;
            }
        }
        dc.DrawPolyline(outPts[..count], new Paint(color), IllustrationArcDrawing.GetRoundStroke(thickness));
    }
}
