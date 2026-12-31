using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="UpgradePrompt"/>
/// against official <c>TKCode.Arc.Special.Ai.UpgradePrompt</c>:
/// <list type="bullet">
///   <item>Default Pro offer anatomy, At-Limit warning tone, and explicit <c>Plan = null</c> empty state.</item>
///   <item>Pure formatting &amp; math (<see cref="UpgradePromptFormat"/>): counts, ISO/symbol currencies, decimals, yearly charge, savings %, meter share.</item>
///   <item>Monthly ↔ Yearly gliding pill toggle &amp; spring rolling price odometer with strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>).</item>
///   <item>Simulated upgrade flow (Offer → Processing with rotating spinner → Success with expanded meter &amp; new limits → Continue → Offer) driven deterministically by <see cref="UIClock"/>.</item>
///   <item>Custom async <see cref="UpgradePrompt.UpgradeHandler"/> error recovery (<c>Try again</c> in reserved note slot) and cancellation on unmount/reset.</item>
///   <item>Maybe later → Reminder → See Pro again flow, responsive Narrow (&lt; 420 px) breakpoint, <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance, 0 idle timers, and Light/Dark OKLCH software rasterization.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class UpgradePromptFidelityTests
{
    [Theory]
    [InlineData(599, false)]
    [InlineData(410, false)]
    [InlineData(409, true)]
    [InlineData(372, true)]
    [InlineData(335, true)]
    [InlineData(334, true)]
    [InlineData(304, true)]
    [InlineData(275, true)]
    [InlineData(274, true)]
    public void ExportsDemoKeepsTheCardStableDuringReminderAndSimulatedCheckout(int width, bool narrow)
    {
        using var host = new SpecialTestHost(width: width, height: 860);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var prompt = UpgradePrompt.CreateExports();
        host.Mount(prompt);
        host.AdvanceClock(850);
        var card = host.FindBySlot("arc-upgrade-prompt")!;
        float height = card.GetBoundingClientRect().Height;
        Assert.Equal(narrow, prompt.IsNarrow);
        var dismiss = host.FindBySlot("arc-upgrade-prompt-dismiss")!.GetBoundingClientRect();
        var upgrade = host.FindBySlot("arc-upgrade-prompt-upgrade")!.GetBoundingClientRect();
        Assert.Equal(width <= 334 ? 21 : 25, dismiss.Left - card.GetBoundingClientRect().Left);
        if (width <= 274) Assert.Equal(8, upgrade.Top - dismiss.Bottom);
        else Assert.Equal(8, upgrade.Left - dismiss.Right);
        Assert.Equal(192m, prompt.CurrentSelection.Amount);
        Assert.Equal("50 of 50", prompt.MeterEngine.MeterCount);
        host.Click(host.FindBySlot("arc-upgrade-prompt-dismiss")!);
        host.AdvanceClock(550);
        Assert.Equal(UpgradePromptState.Reminder, prompt.State);
        Assert.Equal("You've used all 50 exports", prompt.HeaderEngine.Title);
        Assert.Equal(height, card.GetBoundingClientRect().Height, 1f);
        host.Click(host.FindBySlot("arc-upgrade-prompt-reopen")!);
        host.AdvanceClock(550);
        Assert.Equal(UpgradePromptState.Offer, prompt.State);
        prompt.SetInterval(UpgradePromptInterval.Monthly);
        host.AdvanceClock(520);
        Assert.Equal(20m, prompt.CurrentSelection.Amount);
        host.Click(host.FindBySlot("arc-upgrade-prompt-upgrade")!);
        host.AdvanceClock(420);
        Assert.Equal(UpgradePromptState.Processing, prompt.State);
        host.AdvanceClock(850);
        Assert.Equal(UpgradePromptState.Success, prompt.State);
        Assert.Equal(.025, prompt.MeterEngine.TargetFill, 3);
        Assert.InRange(prompt.MeterEngine.ShownFill, .026, .999);
        host.AdvanceClock(1400);
        Assert.Equal(.025, prompt.MeterEngine.ShownFill, 3);
        Assert.Equal("1,950 exports left", prompt.MeterEngine.StatusText);
        Assert.Equal(height, card.GetBoundingClientRect().Height, 1f);
        host.Click(host.FindBySlot("arc-upgrade-prompt-continue")!);
        host.AdvanceClock(1400);
        Assert.Equal(UpgradePromptState.Offer, prompt.State);
        Assert.Equal(1, prompt.BuildCount);
        Assert.False(prompt.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    private static (SpecialTestHost Host, UpgradePrompt Prompt) MountPrompt(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 560f,
        float height = 720f,
        Action<UpgradePrompt>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        UpgradePrompt? mounted = null;
        var prompt = new UpgradePrompt
        {
            OnReady = p => mounted = p,
        };
        setup?.Invoke(prompt);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [prompt],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private sealed class DisposablePair((SpecialTestHost Host, UpgradePrompt Prompt) pair) : IDisposable
    {
        public SpecialTestHost Host { get; } = pair.Host;
        public UpgradePrompt Prompt { get; } = pair.Prompt;
        public void Dispose() => Host.Dispose();
    }

    // ---- 1. Default Offer, At-Limit & Empty State ----

    [Fact]
    public void Default_Offer_Renders_1to1_Anatomy_With_Zero_Idle_Timers()
    {
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Full));
        var p = pair.Prompt;

        Assert.False(p.IsEmpty);
        Assert.Equal(UpgradePromptState.Offer, p.State);
        Assert.Equal(UpgradePromptInterval.Yearly, p.Interval);
        Assert.Equal("Only 20 AI credits left", p.HeaderEngine.Title);
        Assert.Equal(UpgradePromptToneKind.Accent, p.HeaderEngine.Tone);
        Assert.Equal("AI credits this month", p.MeterEngine.MeterLabel);
        Assert.Equal("480 / 500", p.MeterEngine.MeterCount);
        Assert.Equal("20 AI credits left", p.MeterEngine.StatusText);
        Assert.Equal("Resets Nov 1", p.MeterEngine.MeterNote);
        Assert.Equal(0.96, p.MeterEngine.TargetFill, 3);
        Assert.Equal("$19", p.PriceEngine.DisplayText);
        Assert.Equal("$228 billed yearly", p.NoteErrorEngine.NoteText);
        Assert.Equal("Upgrade to Pro", p.CtaEngine.Label);
        Assert.Equal(1, p.BuildCount);
        Assert.False(p.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void At_Limit_Switches_To_Warning_Tone_And_LimitReached_Copy()
    {
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Off, setup: p =>
        {
            p.Used = 500;
            p.Limit = 500;
        }));
        var p = pair.Prompt;

        Assert.Equal("You've used all 500 AI credits", p.HeaderEngine.Title);
        Assert.Equal(UpgradePromptToneKind.Warning, p.HeaderEngine.Tone);
        Assert.Equal("Limit reached", p.MeterEngine.StatusText);
        Assert.Equal(UpgradePromptToneKind.Warning, p.MeterEngine.Tone);
        Assert.Equal(1.0, p.MeterEngine.ShownFill, 3);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Explicit_Null_Plan_Renders_1to1_Empty_Card()
    {
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Off, setup: p => p.Plan = null));
        var p = pair.Prompt;

        Assert.True(p.IsEmpty);
        Assert.Equal("No plan to offer", p.HeaderEngine.Title);
        Assert.Equal(string.Empty, p.HeaderEngine.Description);
        Assert.Equal(UpgradePromptToneKind.Neutral, p.HeaderEngine.Tone);
        Assert.Equal("Upgrade", p.CtaEngine.Label);

        // Dismiss and UpgradeAsync are no-ops on empty card
        p.Dismiss();
        Assert.Equal(UpgradePromptState.Offer, p.State);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 2. Pure Formatting & Math ----

    [Fact]
    public void Format_Helpers_Match_Official_Rules()
    {
        Assert.Equal("2,000", UpgradePromptFormat.Count(2000));
        Assert.Equal("12.5", UpgradePromptFormat.Count(12.5));
        Assert.Equal("$", UpgradePromptFormat.Symbol("USD"));
        Assert.Equal("$", UpgradePromptFormat.Symbol("$"));
        Assert.Equal("€", UpgradePromptFormat.Symbol("EUR"));
        Assert.Equal("£", UpgradePromptFormat.Symbol("GBP"));
        Assert.Equal("¥", UpgradePromptFormat.Symbol("JPY"));
        Assert.Equal("CHF ", UpgradePromptFormat.Symbol("CHF"));

        var wholePlan = new UpgradePromptPlan("Pro", 20m, 16m, 2000, []);
        Assert.Equal(0, UpgradePromptFormat.Decimals(wholePlan));
        Assert.Equal(20, UpgradePromptFormat.SavingPercent(wholePlan));
        Assert.Equal(48m, UpgradePromptFormat.SavingPerYear(wholePlan));
        Assert.Equal(192m, UpgradePromptFormat.Charge(wholePlan, UpgradePromptInterval.Yearly));
        Assert.Equal(20m, UpgradePromptFormat.Charge(wholePlan, UpgradePromptInterval.Monthly));

        var decPlan = new UpgradePromptPlan("Studio", 24.50m, 19.50m, 2500, [], CurrencySymbol: "€", Currency: "EUR");
        Assert.Equal(2, UpgradePromptFormat.Decimals(decPlan));
        Assert.Equal("€234.00", UpgradePromptFormat.Money(UpgradePromptFormat.Charge(decPlan, UpgradePromptInterval.Yearly), decPlan.EffectiveCurrency, 2));
        Assert.Equal(1.0, UpgradePromptFormat.Fill(10, 0));
        Assert.True(UpgradePromptFormat.IsAtLimit(500, 500));
        Assert.Equal(0.0, UpgradePromptFormat.Left(520, 500));
    }

    // ---- 3. Gliding Toggle & Rolling Odometer: Strictly 0 Per-Frame DOM Rebuilds ----

    [Fact]
    public void ExportBillingWrapsUsingArrowKeysWithOneFocusableOption()
    {
        using var host = new SpecialTestHost(599, 760);
        var prompt = UpgradePrompt.CreateExports();
        host.Mount(prompt);
        var buttons = host.FindBySlot("arc-upgrade-prompt-interval")!.Children;
        Assert.Same(buttons[1], Assert.Single(buttons, b => b.IsTabStop));
        host.KeyDown(buttons[1], "ArrowDown");
        Assert.Equal(UpgradePromptInterval.Monthly, prompt.Interval);
        Assert.True(buttons[0].IsFocused);
        Assert.Same(buttons[0], Assert.Single(buttons, b => b.IsTabStop));
        host.KeyDown(buttons[0], "End");
        Assert.Equal(UpgradePromptInterval.Yearly, prompt.Interval);
        Assert.True(buttons[1].IsFocused);
        Assert.Equal(1, prompt.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Price_Reels_StartTogether_RetainVelocity_AndSnapWithReducedMotion()
    {
        var engine = new UpgradePromptPriceEngine { Compact = true };
        void Set(decimal price) =>
            engine.Update("Pro", "$", price, 0, "/ month", true, ArcMotionLevel.Full);
        engine.Update("Pro", "$", 16, 0, "/ month", false, ArcMotionLevel.Full);
        Set(20);
        engine.Step(.125, ArcMotionLevel.Full);
        double tens = engine.ReelPosition(1);
        Assert.InRange(tens, 1.61, 1.67);
        Assert.Equal((tens - 1) * 4, engine.ReelPosition(0) - 16, 5);
        Set(16);
        Assert.Equal(tens, engine.ReelPosition(1));
        engine.Step(.005, ArcMotionLevel.Full);
        Assert.True(engine.ReelPosition(1) > tens);
        engine.Step(.35, ArcMotionLevel.Full);
        Assert.InRange(engine.ReelPosition(1), 1, 1.04);
        engine.Step(.016, ArcMotionLevel.Reduced);
        Assert.False(engine.IsRolling);
        Assert.Equal(1, engine.ReelPosition(1));
        Assert.Equal(16, engine.ReelPosition(0));

        Set(20);
        engine.Step(.60, ArcMotionLevel.Full);
        Assert.InRange(engine.ReelPosition(0), 19.99, 20);
        engine.Update("Pro", "$", 9.95m, 2, "/ month", true, ArcMotionLevel.Off);
        Assert.Equal("$9.95", engine.DisplayText);
        Assert.False(engine.IsRolling);
    }

    [Fact]
    public void Interval_Toggle_Glides_Pill_And_Rolls_Odometer_With_Zero_DOM_Rebuilds()
    {
        UpgradePromptInterval? reported = null;
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Full, setup: p =>
        {
            p.OnIntervalChanged = i => reported = i;
        }));
        var p = pair.Prompt;
        int buildsBefore = p.BuildCount;
        Assert.Equal(1, buildsBefore);

        var intervalEl = pair.Host.FindBySlot("arc-upgrade-prompt-interval")!;
        Assert.Equal(2, intervalEl.Children.Count);

        // Click Monthly (Children[0])
        pair.Host.Click(intervalEl.Children[0]);
        Assert.Equal(UpgradePromptInterval.Monthly, reported);
        Assert.Equal(UpgradePromptInterval.Monthly, p.Interval);
        Assert.True(p.PriceEngine.IsRolling);
        Assert.True(p.TogglePillEngine.IsAnimating);
        Assert.True(p.HasActiveLoop);
        Assert.Equal("Billed monthly, cancel any time", p.NoteErrorEngine.NoteText);

        // Step 120 frames (1920 ms) — odometer & pill must settle with 0 DOM rebuilds!
        for (int f = 0; f < 120; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(buildsBefore, p.BuildCount);
        Assert.Equal("$24", p.PriceEngine.DisplayText);
        Assert.False(p.PriceEngine.IsRolling);
        Assert.False(p.TogglePillEngine.IsAnimating);
        Assert.False(p.HasActiveLoop);

        // Click Yearly (Children[1]) — rolls back to $19
        pair.Host.Click(intervalEl.Children[1]);
        Assert.Equal(UpgradePromptInterval.Yearly, reported);
        Assert.True(p.PriceEngine.IsRolling);
        for (int f = 0; f < 120; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(buildsBefore, p.BuildCount);
        Assert.Equal("$19", p.PriceEngine.DisplayText);
        Assert.Equal("$228 billed yearly", p.NoteErrorEngine.NoteText);
        Assert.False(p.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 4. Full Simulated Upgrade Flow (Offer → Processing → Success → Continue → Offer) ----

    [Fact]
    public void Simulated_Upgrade_Flow_Runs_Spinner_Expands_Meter_And_Resets_With_Zero_DOM_Rebuilds()
    {
        UpgradePromptSelection? upgradedSelection = null;
        bool continued = false;
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Full, setup: p =>
        {
            p.SimulatedDuration = TimeSpan.FromMilliseconds(480);
            p.OnUpgraded = sel => upgradedSelection = sel;
            p.OnContinue = () => continued = true;
        }));
        var p = pair.Prompt;
        int buildsBefore = p.BuildCount;

        var upgradeBtn = pair.Host.FindBySlot("arc-upgrade-prompt-upgrade")!;
        pair.Host.Click(upgradeBtn);

        Assert.Equal(UpgradePromptState.Processing, p.State);
        Assert.True(p.CtaEngine.IsLoading);
        Assert.Equal("Upgrading…", p.CtaEngine.Label);
        Assert.True(p.HasActiveLoop);
        Assert.Contains("Simulating the upgrade to Pro", p.LastAnnouncement);

        // Advance mid-flight: spinner rotates, still Processing, 0 DOM rebuilds
        for (int f = 0; f < 10; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(UpgradePromptState.Processing, p.State);
        Assert.True(p.CtaEngine.SpinAngle > 0.1);
        Assert.Equal(buildsBefore, p.BuildCount);

        // Advance past SimulatedDuration + meter settle (120 frames total)
        for (int f = 0; f < 120; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(UpgradePromptState.Success, p.State);
        Assert.NotNull(upgradedSelection);
        Assert.Equal(228m, upgradedSelection!.Amount);
        Assert.Equal("USD", upgradedSelection.Currency);
        Assert.Equal("You're on Pro", p.HeaderEngine.Title);
        Assert.Equal(UpgradePromptToneKind.Success, p.HeaderEngine.Tone);
        Assert.Equal(0.24, p.MeterEngine.ShownFill, 2); // 480 / 2000
        Assert.Equal(UpgradePromptToneKind.Success, p.MeterEngine.Tone);
        Assert.Equal("Simulated upgrade: nothing was charged.", p.SuccessNoteEngine.Text);
        Assert.Equal(UpgradePromptPanelChannel.SuccessPanel, p.BodyPanels.Active);
        Assert.Equal(UpgradePromptPanelChannel.SuccessPanel, p.FooterPanels.Active);
        Assert.False(p.HasActiveLoop);
        Assert.Equal(buildsBefore, p.BuildCount);

        // Click Continue → resets back to Offer
        var contBtn = pair.Host.FindBySlot("arc-upgrade-prompt-continue")!;
        pair.Host.Click(contBtn);
        Assert.True(continued);
        Assert.Equal(UpgradePromptState.Offer, p.State);
        for (int f = 0; f < 120; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(0.96, p.MeterEngine.ShownFill, 2);
        Assert.False(p.HasActiveLoop);
        Assert.Equal(buildsBefore, p.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 5. Custom Async UpgradeHandler Error Recovery & Retry ----

    [Fact]
    public async Task Custom_Async_Handler_Handles_Error_Recovery_And_Charged_Receipt()
    {
        bool shouldFail = true;
        Exception? failedEx = null;
        UpgradePromptSelection? succeededSel = null;

        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Off, setup: p =>
        {
            p.UpgradeHandler = (_, _) =>
            {
                if (shouldFail)
                {
                    return Task.FromException(new InvalidOperationException("Card was declined."));
                }
                return Task.CompletedTask;
            };
            p.OnUpgradeFailed = (_, ex) => failedEx = ex;
            p.OnUpgraded = sel => succeededSel = sel;
        }));
        var p = pair.Prompt;
        int buildsBefore = p.BuildCount;

        // First attempt fails
        await p.UpgradeAsync();
        Assert.Equal(UpgradePromptState.Error, p.State);
        Assert.Equal("Card was declined.", p.ErrorMessage);
        Assert.True(p.NoteErrorEngine.HasError);
        Assert.Equal("Card was declined.", p.NoteErrorEngine.ErrorText);
        Assert.Equal("Try again", p.CtaEngine.Label);
        Assert.NotNull(failedEx);
        Assert.Contains("Upgrade failed. Card was declined.", p.LastAnnouncement);
        Assert.Equal(buildsBefore, p.BuildCount);

        // Retry succeeds
        shouldFail = false;
        await p.UpgradeAsync();
        Assert.Equal(UpgradePromptState.Success, p.State);
        Assert.Null(p.ErrorMessage);
        Assert.False(p.NoteErrorEngine.HasError);
        Assert.NotNull(succeededSel);
        Assert.Equal("Charged $228 today. A receipt is on its way.", p.SuccessNoteEngine.Text);
        Assert.Equal(buildsBefore, p.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 6. Dismiss (Maybe later) → Reminder → See Pro again & Unmount Cancel ----

    [Fact]
    public void Dismiss_Shows_Reminder_And_SeeAgain_Restores_Offer_With_Zero_DOM_Rebuilds()
    {
        bool dismissed = false;
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Full, setup: p => p.OnDismiss = () => dismissed = true));
        var p = pair.Prompt;
        int buildsBefore = p.BuildCount;

        pair.Host.Click(pair.Host.FindBySlot("arc-upgrade-prompt-dismiss")!);
        Assert.True(dismissed);
        Assert.Equal(UpgradePromptState.Reminder, p.State);
        Assert.Equal("No problem", p.HeaderEngine.Title);
        Assert.Equal(UpgradePromptPanelChannel.ReminderPanel, p.BodyPanels.Active);
        Assert.Contains("Upgrade dismissed.", p.LastAnnouncement);

        for (int f = 0; f < 40; f++) pair.Host.AdvanceClock(16);
        Assert.False(p.HasActiveLoop);
        Assert.Equal(buildsBefore, p.BuildCount);

        pair.Host.Click(pair.Host.FindBySlot("arc-upgrade-prompt-reopen")!);
        Assert.Equal(UpgradePromptState.Offer, p.State);
        Assert.Equal(UpgradePromptPanelChannel.OfferPanel, p.BodyPanels.Active);
        for (int f = 0; f < 40; f++) pair.Host.AdvanceClock(16);
        Assert.False(p.HasActiveLoop);
        Assert.Equal(buildsBefore, p.BuildCount);
    }

    [Fact]
    public async Task Unmount_During_Async_Upgrade_Cancels_Token_And_Stops_Loop()
    {
        bool cancelled = false;
        var started = new TaskCompletionSource();
        var (host, prompt) = MountPrompt(ArcMotionLevel.Full, setup: p =>
        {
            p.UpgradeHandler = async (_, ct) =>
            {
                started.TrySetResult();
                try
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                    throw;
                }
            };
        });

        var upgradeTask = prompt.UpgradeAsync();
        await started.Task;
        Assert.Equal(UpgradePromptState.Processing, prompt.State);
        Assert.True(prompt.HasActiveLoop);

        host.Dispose();
        await upgradeTask;
        Assert.False(prompt.HasActiveLoop);
        Assert.True(cancelled);
    }

    // ---- 7. Responsive Breakpoint, Motion Levels & Light/Dark Software Rasterization ----

    [Fact]
    public void Narrow_Breakpoint_And_Motion_Off_Reduced_Comply_1to1()
    {
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Off, setup: p =>
        {
            p.ContainerWidthOverride = 360;
        }));
        var p = pair.Prompt;

        Assert.True(p.IsNarrow);
        p.ContainerWidthOverride = 440;
        Assert.False(p.IsNarrow);

        // Motion Off: interval switch snaps immediately with no loop
        p.SetInterval(UpgradePromptInterval.Monthly, animate: true);
        Assert.False(p.PriceEngine.IsRolling);
        Assert.False(p.HasActiveLoop);
        Assert.Equal("$24", p.PriceEngine.DisplayText);

        // Motion Reduced: meter & price jump immediately without rolling
        p.MotionLevelOverride = ArcMotionLevel.Reduced;
        p.SetInterval(UpgradePromptInterval.Yearly, animate: true);
        Assert.False(p.PriceEngine.IsRolling);
        Assert.Equal("$19", p.PriceEngine.DisplayText);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Software_Rasterization_Succeeds_In_Light_And_Dark_Modes(ArcAppearance appearance)
    {
        using var pair = new DisposablePair(MountPrompt(ArcMotionLevel.Full, appearance: appearance));
        pair.Host.AdvanceClock(64);
        Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = pair.Host.RenderBitmap(bg);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(painted > 500, $"Expected rich software-rendered pixels in {appearance}, got {painted}.");
        Assert.Empty(pair.Host.Diagnostics);
    }
}
