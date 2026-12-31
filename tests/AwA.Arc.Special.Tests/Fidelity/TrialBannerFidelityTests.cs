using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="TrialBanner"/>
/// against official <c>TKCode.Arc.Special.Ai.TrialBanner</c>:
/// <list type="bullet">
///   <item>Pure math parity: <see cref="TrialBannerMath"/>, <see cref="TrialBannerToken"/>, <see cref="TrialBannerLabels"/>.</item>
///   <item>100% backward compatibility with existing <c>TrialBanner</c> API, records, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 160+ frames of countdown, stage morphs, dismiss/unfold, snooze, 900 ms checkout spinner, and 2400 ms note expiry.</item>
///   <item>Dismiss/Snooze folding (<see cref="TrialBannerCollapse.Pill"/> &amp; <see cref="TrialBannerCollapse.None"/>), Snooze dropdown options, and Pill popover card.</item>
///   <item>Async <c>AddPaymentHandler</c> busy/error/retry/upgraded flow, empty-trial state, <c>CompactBelow = 600 px</c> breakpoint, and <see cref="TimeProvider"/> midnight recount.</item>
///   <item>Light/Dark OKLCH rendering, Full/Reduced/Off motion compliance, and zero idle timers when settled or unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class TrialBannerFidelityTests
{
    [Theory]
    [InlineData(599, 133)]
    [InlineData(372, 153)]
    public void Workspace_ChangesFaceFoldsReopensAndCompletesBilling(int width, int height)
    {
        using var host = new SpecialTestHost(width: width, height: 820);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var banner = TrialBanner.CreateWorkspace();
        host.Mount(banner);
        host.AdvanceClock(360);
        Assert.Equal((float)height, host.FindBySlot("arc-trial-banner-banner")!.GetBoundingClientRect().Height, 1f);
        Assert.Contains("Nov 5", host.FindBySlot("arc-trial-banner-banner-copy")!.GetAttribute("aria-label"));
        Assert.Equal(9 / 14d, banner.RingFill, 3);

        banner.Snooze(TrialSnoozeOption.Tomorrow);
        host.AdvanceClock(580);
        Assert.Contains("Wed, Oct 28", banner.Announcement);
        Assert.Equal(TrialBannerFace.Pill, banner.ActiveFace);
        banner.SetDaysLeft(2);
        host.AdvanceClock(90);
        Assert.InRange(banner.RingFill, .145, .62);
        host.AdvanceClock(600);
        Assert.Equal(2 / 14d, banner.RingFill, 3);
        var pill = host.FindBySlot("arc-trial-banner-pill")!;
        Assert.Contains("2 days left", pill.GetAttribute("aria-label"));
        host.Click(pill);
        host.AdvanceClock(500);
        Assert.Contains("Thursday", host.FindBySlot("arc-trial-banner-banner-copy")!.GetAttribute("aria-label"));
        host.Click(host.FindBySlot("arc-trial-banner-banner-primary")!);
        host.AdvanceClock(650);
        Assert.Equal(TrialBillingPhase.Busy, banner.Phase);
        host.AdvanceClock(950);
        Assert.Equal(TrialStatus.Upgraded, banner.Status);
        Assert.Contains("Oct 29", host.FindBySlot("arc-trial-banner-banner-copy")!.GetAttribute("aria-label"));
        banner.SetDaysLeft(0);
        Assert.Equal(TrialStatus.Upgraded, banner.Status);
        banner.SetVariant(TrialBannerVariant.Card);
        host.AdvanceClock(720);
        Assert.Equal(TrialStatus.Expired, banner.Status);
        Assert.Contains("Tue, Oct 27", host.FindBySlot("arc-trial-banner-card-copy")!.GetAttribute("aria-label"));
        Assert.Equal(340f, host.FindBySlot("arc-trial-banner-card")!.GetBoundingClientRect().Width, 1f);
        host.Click(host.FindBySlot("arc-trial-banner-card-compare")!);
        host.AdvanceClock(600);
        Assert.Contains("plans page", banner.Note);
        host.AdvanceClock(2650);
        Assert.Null(banner.Note);
        Assert.False(banner.HasActiveTimers);
        Assert.Equal(1, banner.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;

        public void SetUtcNow(DateTimeOffset utcNow) => _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private readonly struct MountedBanner(SpecialTestHost host, TrialBanner banner) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public TrialBanner Banner { get; } = banner;

        public void Deconstruct(out SpecialTestHost host, out TrialBanner banner)
        {
            host = Host;
            banner = Banner;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedBanner MountBanner(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 520f,
        Action<TrialBanner>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        TrialBanner? mounted = null;
        var banner = new TrialBanner
        {
            OnReady = b => mounted = b,
        };
        setup?.Invoke(banner);
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-center bg-background",
            Children = [banner],
        });
        Assert.NotNull(mounted);
        return new MountedBanner(host, mounted!);
    }

    // ---- 1. Pure Unit Parity ----

    [Fact]
    public void PureMath_Resolve_Status_Ring_And_SnoozeOptions_Match_Official()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 10, 27, 10, 0, 0, TimeSpan.Zero));

        // Explicit DaysLeft
        var (d1, end1, ended1) = TrialBannerMath.Resolve(9, null, clock);
        Assert.Equal(9, d1);
        Assert.Equal(new DateOnly(2026, 11, 5), end1);
        Assert.False(ended1);
        Assert.Equal(TrialStatus.Active, TrialBannerMath.StatusOf(d1, ended1, warnAt: 3, upgraded: false));
        Assert.Equal(9.0 / 14.0, TrialBannerMath.RingValue(TrialStatus.Active, 9, 14), 5);

        // Warning threshold
        Assert.Equal(TrialStatus.Warning, TrialBannerMath.StatusOf(3, false, warnAt: 3, upgraded: false));

        // Expired
        var (d0, _, ended0) = TrialBannerMath.Resolve(0, null, clock);
        Assert.True(ended0);
        Assert.Equal(TrialStatus.Expired, TrialBannerMath.StatusOf(d0, ended0, warnAt: 3, upgraded: false));
        Assert.Equal(0.0, TrialBannerMath.RingValue(TrialStatus.Expired, 0, 14), 5);

        // Upgraded overrides all
        Assert.Equal(TrialStatus.Upgraded, TrialBannerMath.StatusOf(0, true, warnAt: 3, upgraded: true));
        Assert.Equal(1.0, TrialBannerMath.RingValue(TrialStatus.Upgraded, 0, 14), 5);

        // EndsAt later today is still active/warning ("ends today"), past instant is ended
        var laterToday = new DateTimeOffset(2026, 10, 27, 18, 0, 0, TimeSpan.Zero);
        var (dToday, _, endedToday) = TrialBannerMath.Resolve(null, laterToday, clock);
        Assert.Equal(0, dToday);
        Assert.False(endedToday);

        var earlierToday = new DateTimeOffset(2026, 10, 27, 9, 0, 0, TimeSpan.Zero);
        var (_, _, endedEarlier) = TrialBannerMath.Resolve(null, earlierToday, clock);
        Assert.True(endedEarlier);

        // SnoozeOptions: Active 9 days, warnAt 3 -> Tomorrow, ThreeDays, UntilWarning (6 days off != 3)
        var opts9 = TrialBannerMath.SnoozeOptions(TrialStatus.Active, days: 9, warnAt: 3);
        Assert.Equal([TrialSnoozeOption.Tomorrow, TrialSnoozeOption.ThreeDays, TrialSnoozeOption.UntilWarning], opts9);

        // Active 6 days, warnAt 3 -> untilWarning == 3, so UntilWarning omitted to avoid duplicate of ThreeDays
        var opts6 = TrialBannerMath.SnoozeOptions(TrialStatus.Active, days: 6, warnAt: 3);
        Assert.Equal([TrialSnoozeOption.Tomorrow, TrialSnoozeOption.ThreeDays], opts6);

        // Warning 2 days -> Tomorrow only
        var opts2 = TrialBannerMath.SnoozeOptions(TrialStatus.Warning, days: 2, warnAt: 3);
        Assert.Equal([TrialSnoozeOption.Tomorrow], opts2);

        // Upgraded -> none
        Assert.Empty(TrialBannerMath.SnoozeOptions(TrialStatus.Upgraded, days: 9, warnAt: 3));

        // SnoozeUntil local midnight
        Assert.Equal(new DateTimeOffset(2026, 10, 28, 0, 0, 0, TimeSpan.Zero),
            TrialBannerMath.SnoozeUntil(TrialSnoozeOption.Tomorrow, 9, 3, clock));
        Assert.Equal(new DateTimeOffset(2026, 10, 30, 0, 0, 0, TimeSpan.Zero),
            TrialBannerMath.SnoozeUntil(TrialSnoozeOption.ThreeDays, 9, 3, clock));
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero),
            TrialBannerMath.SnoozeUntil(TrialSnoozeOption.UntilWarning, 9, 3, clock));

        // EndDay labels
        var labels = TrialBannerLabels.Default;
        Assert.Equal("today", TrialBannerMath.EndDay(0, new DateOnly(2026, 10, 27), labels));
        Assert.Equal("tomorrow", TrialBannerMath.EndDay(1, new DateOnly(2026, 10, 28), labels));
        Assert.Equal("Thursday", TrialBannerMath.EndDay(2, new DateOnly(2026, 10, 29), labels));

        // Compact breakpoint & critically damped spring convergence
        Assert.True(TrialBannerToken.IsCompact(599));
        Assert.False(TrialBannerToken.IsCompact(600));
        double pos = 0.0, vel = 0.0;
        for (int i = 0; i < 60; i++)
        {
            TrialBannerToken.StepCriticallyDamped(ref pos, ref vel, 1.0, 0.016, TrialBannerToken.RingSpringOmega);
        }
        Assert.InRange(pos, 0.995, 1.001);
    }

    // ---- 2. Backward-Compatible Slots & Settled Zero Idle Timers ----

    [Fact]
    public void Settled_Mount_Renders_All_Slots_With_Zero_Idle_Timers()
    {
        using var pair = MountBanner();
        var (host, banner) = pair;

        Assert.NotNull(host.FindBySlot("arc-trial-banner"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-stage"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-primary"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-compare"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-snooze"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-dismiss"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-features"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-pill"));
        Assert.NotNull(host.FindBySlot("arc-trial-banner-announcer"));

        Assert.Equal(1, banner.BuildCount);
        Assert.Equal(TrialStatus.Warning, banner.Status); // default DaysLeft=4, WarnAt=5
        Assert.False(banner.HasActiveAnimationLoop);
        Assert.False(banner.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. EXTREME PERF: 0 Per-Frame DOM Rebuilds Across 160+ Frames ----

    [Fact]
    public void ExtremePerf_ZeroDomRebuilds_Across_160_Countdown_Morph_Dismiss_Checkout_Frames()
    {
        using var pair = MountBanner(
            level: ArcMotionLevel.Full,
            setup: b =>
            {
                b.Variant = TrialBannerVariant.Banner;
                b.DaysLeft = 10;
                b.TrialDays = 14;
                b.WarnAt = 3;
                b.LossSummary = "SAML SSO and 14 seats";
            });
        var (host, banner) = pair;
        Assert.Equal(1, banner.BuildCount);
        Assert.Equal(TrialStatus.Active, banner.Status);

        int totalFrames = 0;
        void StepFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                host.AdvanceClock(16);
                totalFrames++;
                Assert.Equal(1, banner.BuildCount);
            }
        }

        // Countdown Active -> Warning -> Expired
        banner.SetDaysLeft(3);
        Assert.Equal(TrialStatus.Warning, banner.Status);
        StepFrames(20);

        banner.SetDaysLeft(0);
        Assert.Equal(TrialStatus.Expired, banner.Status);
        StepFrames(20);

        // Morph Banner -> Card -> Dismiss to Pill -> Unfold
        banner.SetVariant(TrialBannerVariant.Card);
        StepFrames(25);
        banner.Dismiss();
        Assert.Equal(TrialBannerFace.Pill, banner.ActiveFace);
        StepFrames(25);
        host.Click(host.FindBySlot("arc-trial-banner-pill")!);
        Assert.Equal(TrialBannerFace.Card, banner.ActiveFace);
        StepFrames(25);

        // Simulated Compare Plans note (2400 ms)
        host.Click(host.FindBySlot("arc-trial-banner-compare")!);
        Assert.NotNull(banner.Note);
        StepFrames(10);

        // Simulated 900 ms checkout -> Busy spinner -> Upgraded
        host.Click(host.FindBySlot("arc-trial-banner-primary")!);
        Assert.Equal(TrialBillingPhase.Busy, banner.Phase);
        StepFrames(70); // 70 * 16 ms = 1120 ms (> 900 ms) + spring settle

        Assert.Equal(TrialStatus.Upgraded, banner.Status);
        Assert.Equal(TrialBillingPhase.Idle, banner.Phase);
        Assert.InRange(banner.CardRingFill, 0.98, 1.01);

        // Let remaining animations settle completely
        StepFrames(30);
        Assert.True(totalFrames >= 160);
        Assert.Equal(1, banner.BuildCount);
        Assert.True(banner.RingPaintCount > 10);
        Assert.True(banner.CopyPaintCount > 10);
        Assert.False(banner.HasActiveAnimationLoop);
        Assert.False(banner.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Dismiss, Snooze Menu & CollapseTo.None ----

    [Fact]
    public void Dismiss_And_SnoozeMenu_Fire_Callbacks_And_Fold_Properly()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 10, 27, 10, 0, 0, TimeSpan.Zero));
        bool dismissed = false;
        int? snoozedDays = null;
        TrialSnoozedEventArgs? snoozedArgs = null;

        using var pair = MountBanner(
            level: ArcMotionLevel.Off,
            setup: b =>
            {
                b.Variant = TrialBannerVariant.Banner;
                b.DaysLeft = 9;
                b.WarnAt = 3;
                b.TimeProvider = clock;
                b.OnDismiss = () => dismissed = true;
                b.OnSnoozeDays = d => snoozedDays = d;
                b.OnSnoozed = e => snoozedArgs = e;
            });
        var (host, banner) = pair;

        // Open snooze menu and pick ThreeDays
        host.Click(host.FindBySlot("arc-trial-banner-snooze")!);
        Assert.True(banner.IsSnoozeMenuOpen);

        var options = host.FindAllBySlot("arc-trial-banner-snooze-option");
        Assert.Equal(3, options.Count);
        host.Click(options[1]); // ThreeDays

        Assert.False(banner.IsSnoozeMenuOpen);
        Assert.Equal(3, snoozedDays);
        Assert.NotNull(snoozedArgs);
        Assert.Equal(TrialSnoozeOption.ThreeDays, snoozedArgs!.Option);
        Assert.Equal(new DateTimeOffset(2026, 10, 30, 0, 0, 0, TimeSpan.Zero), snoozedArgs.Until);
        Assert.Equal(TrialBannerFace.Pill, banner.ActiveFace);
        Assert.Contains("Oct 30", banner.Announcement ?? string.Empty);

        // Unfold via pill, then switch CollapseTo.None and dismiss
        host.Click(host.FindBySlot("arc-trial-banner-pill")!);
        Assert.Equal(TrialBannerFace.Banner, banner.ActiveFace);

        banner.SetCollapseTo(TrialBannerCollapse.None);
        host.Click(host.FindBySlot("arc-trial-banner-dismiss")!);
        Assert.True(dismissed);
        Assert.Equal(TrialBannerFace.None, banner.ActiveFace);
        Assert.Equal(1, banner.BuildCount);
    }

    // ---- 5. Pill Variant Popover Card ----

    [Fact]
    public void Pill_Variant_Toggles_Popover_Card_And_Dismiss_Closes_It()
    {
        using var pair = MountBanner(
            level: ArcMotionLevel.Off,
            setup: b =>
            {
                b.Variant = TrialBannerVariant.Pill;
                b.DaysLeft = 2;
                b.WarnAt = 3;
            });
        var (host, banner) = pair;

        Assert.Equal(TrialBannerFace.Pill, banner.ActiveFace);
        Assert.False(banner.IsPopoverOpen);

        // Click pill -> opens popover card
        host.Click(host.FindBySlot("arc-trial-banner-pill")!);
        Assert.True(banner.IsPopoverOpen);

        // Dismiss inside popover -> closes popover, keeps pill visible when CollapseTo.Pill
        host.Click(host.FindBySlot("arc-trial-banner-dismiss")!);
        Assert.False(banner.IsPopoverOpen);
        Assert.Equal(TrialBannerFace.Pill, banner.ActiveFace);
        Assert.Equal(1, banner.BuildCount);
    }

    // ---- 6. Async AddPaymentHandler Checkout & Error Recovery ----

    [Fact]
    public async Task Async_AddPaymentHandler_Fails_Then_Retries_To_Upgraded()
    {
        int calls = 0;
        bool upgradedCb = false;
        var tcs1 = new TaskCompletionSource();
        var tcs2 = new TaskCompletionSource();

        using var pair = MountBanner(
            level: ArcMotionLevel.Off,
            setup: b =>
            {
                b.Variant = TrialBannerVariant.Card;
                b.DaysLeft = 2;
                b.WarnAt = 3;
                b.OnUpgraded = () => upgradedCb = true;
                b.AddPaymentHandler = async ct =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        await tcs1.Task;
                        throw new InvalidOperationException("Gateway timeout");
                    }
                    await tcs2.Task;
                };
            });
        var (_, banner) = pair;

        var firstAttempt = banner.AddPaymentAsync();
        Assert.Equal(TrialBillingPhase.Busy, banner.Phase);

        tcs1.SetResult();
        await firstAttempt;

        Assert.Equal(TrialBillingPhase.Failed, banner.Phase);
        Assert.Equal(TrialStatus.Warning, banner.Status);
        Assert.Contains("Try again", banner.Announcement ?? string.Empty);

        // Retry succeeds
        var retryAttempt = banner.AddPaymentAsync();
        Assert.Equal(TrialBillingPhase.Busy, banner.Phase);

        tcs2.SetResult();
        await retryAttempt;

        Assert.Equal(TrialBillingPhase.Idle, banner.Phase);
        Assert.Equal(TrialStatus.Upgraded, banner.Status);
        Assert.True(upgradedCb);
        Assert.Equal(1.0, banner.CardRingFill, 4);
        Assert.Equal(1, banner.BuildCount);
    }

    // ---- 7. Empty Trial, Compact Breakpoint, Midnight Recount & Motion/Theme ----

    [Fact]
    public void EmptyTrial_CompactBreakpoint_MidnightRecount_And_DarkTheme_Work_Cleanly()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 10, 27, 23, 0, 0, TimeSpan.Zero));
        var endsAt = new DateTimeOffset(2026, 10, 31, 23, 0, 0, TimeSpan.Zero); // 4 days away

        using var pair = MountBanner(
            level: ArcMotionLevel.Reduced,
            appearance: ArcAppearance.Dark,
            setup: b =>
            {
                b.Variant = TrialBannerVariant.Banner;
                b.DaysLeft = null;
                b.EndsAt = null;
                b.WarnAt = 3;
                b.TimeProvider = clock;
                b.CompactWidthOverride = 520;
            });
        var (host, banner) = pair;

        // Empty trial state
        Assert.False(banner.HasTrial);
        Assert.Equal(0.0, banner.RingFill, 4);
        Assert.True(banner.IsCompact);

        // Assign EndsAt -> 4 days left (Active)
        banner.SetEndsAt(endsAt);
        Assert.True(banner.HasTrial);
        Assert.Equal(TrialStatus.Active, banner.Status);

        // Cross local midnight -> 3 days left (Warning)
        clock.SetUtcNow(new DateTimeOffset(2026, 10, 28, 0, 1, 0, TimeSpan.Zero));
        banner.NotifyMidnight();
        Assert.Equal(TrialStatus.Warning, banner.Status);

        // Widen past 600 px -> non-compact
        banner.SetCompactWidth(720);
        Assert.False(banner.IsCompact);

        // Reduced motion snaps immediately -> zero idle animation loop
        Assert.False(banner.HasActiveAnimationLoop);
        Assert.False(banner.HasActiveTimers);
        Assert.Equal(1, banner.BuildCount);
        Assert.Empty(host.Diagnostics);
    }
}
