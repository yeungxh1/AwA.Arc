using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="SocialProofToast"/>
/// against official <c>TKCode.Arc.Special.Ai.SocialProofToast</c>:
/// <list type="bullet">
///   <item>Pure formatting (<see cref="SocialProofToastFormat"/>): relative whole units, meta + TimeText precedence, verified badge defaults, accessible sentence, monogram &amp; initials.</item>
///   <item>Simulation passes (<see cref="SocialProofToastSimulation"/>): fresh non-drifting copies, <c>Events</c> precedence over <c>Simulation</c>, clearing <c>Simulation</c> stops feed.</item>
///   <item>Cycle lifecycle: <c>InitialDelay</c>, <c>Prefill</c>, <c>MaxVisible</c> overflow fade-out, <c>Loop</c>, <c>Limit</c>, <c>IsPaused</c> preserving remaining time, <c>Push</c> deduplication, and <c>Restart</c>.</item>
///   <item>Geometry, hover &amp; focus: depth step-back (-10 px, -5% scale), top-corner downward stacking (+10 px), hover/focus fan-out (-72 px, -144 px, scale 1.0), <c>ExpandOnHover = false</c>, dismiss button &amp; Escape dismissal with polite live announcement, and selectable click callback.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 180+ live event cycling &amp; hover-pause frames, 0 idle timers when paused/hovered/limit-reached/unmounted, <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance, and Light/Dark OKLCH software rasterization.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class SocialProofToastFidelityTests
{
    [Fact]
    public void RecentActivity_OnlyFansOverTheCardsAndRetainsTheElapsedTime()
    {
        using var host = new SpecialTestHost(599, 490);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var toast = SocialProofToast.CreateActivity();
        host.Mount(toast);
        Assert.False(toast.ShowDwellHairline);
        Assert.Equal(3200, toast.IntervalMs);
        Assert.Equal(3.2, toast.Remaining, 1);
        Assert.Equal(["linear", "sofia"], toast.VisibleEvents.Select(x => x.Id));
        var surface = host.FindBySlot("arc-social-proof-toast-stack")!.GetBoundingClientRect();
        host.MoveTo(new Point(surface.Center.X, surface.Top + 8));
        Assert.False(toast.IsHovered);
        host.AdvanceClock(toast.Remaining * 1000 + 550);
        Assert.Equal(["daniel", "linear", "sofia"], toast.VisibleEvents.Select(x => x.Id));
        var card = toast.GetCardVisualRect(0);
        Assert.Equal(360, card.Width, 1);
        Assert.Equal(64, card.Height, 1);
        Assert.Equal(20, card.Top - toast.GetCardVisualRect(2).Top, 1);
        host.MoveTo(new Point(surface.X + card.Center.X, surface.Y + card.Center.Y));
        Assert.True(toast.IsFanned);
        double remaining = toast.Remaining;
        host.AdvanceClock(4800);
        Assert.Equal(remaining, toast.Remaining, 3);
        Assert.False(toast.HasActiveLoop);
        Assert.Equal(144, card.Top - toast.GetCardVisualRect(2).Top, 1);
        var dismiss = toast.GetDismissVisualRect(1).Center;
        host.ClickAt(new Point(surface.X + dismiss.X, surface.Y + dismiss.Y));
        host.AdvanceClock(500);
        Assert.Equal(["daniel", "sofia"], toast.VisibleEvents.Select(x => x.Id));
        Assert.Contains("Linear", toast.LastAnnouncement);
        Assert.Equal(1, toast.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RecentActivity_DismissControlsFollowTheVisibleFeed()
    {
        using var host = new SpecialTestHost(342, 480);
        var toast = SocialProofToast.CreateActivity();
        host.Mount(toast);
        host.AdvanceClock(100);
        var action = host.FindBySlot("arc-social-proof-toast-dismiss")!;
        action.Focus();
        host.AdvanceClock(320);
        Assert.True(toast.IsFanned);
        host.KeyDown(action, PhysicalKey.Escape);
        host.AdvanceClock(420);
        Assert.Equal("sofia", Assert.Single(toast.VisibleEvents).Id);
        host.KeyDown(action, PhysicalKey.Enter);
        host.AdvanceClock(360);
        Assert.Empty(toast.VisibleEvents);
        Assert.Empty(host.Diagnostics);
    }

    private static readonly DateTimeOffset s_now = new(2026, 10, 29, 12, 0, 0, TimeSpan.Zero);

    private static SocialProofEvent Ev(string id, string name = "Sofia", string action = "started a Pro trial", bool verified = false) =>
        new(id, name, action, Meta: "Madrid", TimeText: null, Actor: SocialProofActor.Person, IsVerified: verified, VerifiedLabel: null, Time: s_now.AddMinutes(-2));

    private static (SpecialTestHost Host, SocialProofToast Toast) MountToast(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 560f,
        float height = 420f,
        Action<SocialProofToast>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        SocialProofToast? mounted = null;
        var toast = new SocialProofToast
        {
            Now = () => s_now,
            OnReady = t => mounted = t,
        };
        setup?.Invoke(toast);
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-center bg-background",
            Children = [toast],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private sealed class DisposablePair((SpecialTestHost Host, SocialProofToast Toast) pair) : IDisposable
    {
        public SpecialTestHost Host { get; } = pair.Host;
        public SocialProofToast Toast { get; } = pair.Toast;
        public void Dispose() => Host.Dispose();
    }

    // ---- 1. Pure Formatting & Simulation ----

    [Theory]
    [InlineData(10, "Just now")]
    [InlineData(59, "Just now")]
    [InlineData(60, "1 min ago")]
    [InlineData(4 * 60 + 30, "4 min ago")]
    [InlineData(2 * 3600 + 100, "2 h ago")]
    [InlineData(3 * 86400, "3 d ago")]
    public void Relative_Time_Uses_Whole_Units(int secondsAgo, string expected)
    {
        Assert.Equal(expected, SocialProofToastFormat.Relative(s_now.AddSeconds(-secondsAgo), s_now, SocialProofToastLabels.Default));
    }

    [Fact]
    public void Meta_Verified_Accessible_And_Monogram_Match_Official_Rules()
    {
        var labels = SocialProofToastLabels.Default;
        var e = Ev("1");
        Assert.Equal("Madrid · 2 min ago", SocialProofToastFormat.Meta(e, s_now, labels));

        var withTimeText = e with { TimeText = "yesterday" };
        Assert.Equal("Madrid · yesterday", SocialProofToastFormat.Meta(withTimeText, s_now, labels));

        var noMeta = withTimeText with { Meta = null };
        Assert.Equal("yesterday", SocialProofToastFormat.Meta(noMeta, s_now, labels));

        var bare = noMeta with { TimeText = null, Time = null };
        Assert.Equal(string.Empty, SocialProofToastFormat.Meta(bare, s_now, labels));

        Assert.Null(SocialProofToastFormat.Verified(e, labels));
        Assert.Equal("Verified", SocialProofToastFormat.Verified(e with { IsVerified = true }, labels));
        var labeled = e with { IsVerified = false, VerifiedLabel = "Verified purchase" };
        Assert.Equal("Verified purchase", SocialProofToastFormat.Verified(labeled, labels));
        Assert.Equal("Sofia started a Pro trial, Madrid · 2 min ago, Verified purchase", SocialProofToastFormat.Accessible(labeled, s_now, labels));

        Assert.Equal("C", SocialProofToastFormat.Monogram("Contoso Labs"));
        Assert.Equal("H", SocialProofToastFormat.Monogram("  harbor & pine"));
        Assert.Equal("3", SocialProofToastFormat.Monogram("3D Forge"));
        Assert.Equal(string.Empty, SocialProofToastFormat.Monogram(""));
        Assert.Equal("CB", SocialProofToastFormat.PersonInitials("Claire Bennett"));
        Assert.Equal("S", SocialProofToastFormat.PersonInitials("Sofia"));
    }

    [Fact]
    public void Simulation_Pass_Creates_Fresh_NonDrifting_Copies()
    {
        var sim = SocialProofToastSimulation.CreateSample();
        var pass1 = sim.Pass(s_now);
        Assert.True(pass1.Length >= 6);
        Assert.Equal(pass1.Length, pass1.Select(e => e.Id).Distinct().Count());
        Assert.Contains(pass1, e => e.Actor == SocialProofActor.Company);
        Assert.Contains(pass1, e => e.Actor == SocialProofActor.Person);
        Assert.All(pass1, e => Assert.True(e.Time <= s_now));
        Assert.Equal(s_now.AddMinutes(-14), pass1[0].Time);

        var pass2 = sim.Pass(s_now.AddHours(1));
        Assert.NotSame(pass1[0], pass2[0]);
        Assert.Equal(s_now.AddHours(1).AddMinutes(-14), pass2[0].Time);
        Assert.Null(sim.Events[0].Event!.Time);
    }

    // ---- 2. Cycle, Prefill, MaxVisible, Loop, Limit, Pause & Push ----

    [Fact]
    public void Simulation_Plays_After_InitialDelay_And_Clearing_Stops_It()
    {
        var shown = new List<SocialProofEvent>();
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Off, setup: t =>
        {
            t.Simulation = SocialProofToastSimulation.CreateSample();
            t.InitialDelay = TimeSpan.FromMilliseconds(800);
            t.Interval = TimeSpan.FromSeconds(4);
            t.OnShown = shown.Add;
        }));
        var t = pair.Toast;

        Assert.Empty(t.VisibleEvents);
        Assert.True(t.IsCycling);
        Assert.Equal(0.8, t.Remaining, 2);

        t.Advance(0.3);
        Assert.Empty(t.VisibleEvents);

        t.Advance(0.6);
        Assert.Single(t.VisibleEvents);
        Assert.Equal("Sofia Morales", t.VisibleEvents[0].Name);
        Assert.Single(shown);
        Assert.Equal(4.0, t.Remaining, 2);

        // Clearing simulation empties & stops cycling with 0 idle timers
        t.Simulation = null;
        Assert.Empty(t.VisibleEvents);
        Assert.False(t.IsCycling);
        Assert.False(t.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void Prefill_Overflow_Loop_Limit_Pause_And_Push_Behave_1to1()
    {
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Off, setup: t =>
        {
            t.Events = [Ev("1", "Sofia"), Ev("2", "Mateo"), Ev("3", "Amara"), Ev("4", "Lena"), Ev("5", "Kenji")];
            t.Prefill = 2;
            t.MaxVisible = 3;
            t.Interval = TimeSpan.FromSeconds(5);
            t.Loop = false;
            t.Limit = 4;
        }));
        var t = pair.Toast;

        // Prefill newest in front
        Assert.Equal(["2", "1"], t.VisibleEvents.Select(e => e.Id));
        Assert.Equal(2, t.ShownCount);

        // Pause keeps remaining time and stops loop (0 idle timers!)
        t.Advance(2.0);
        t.IsPaused = true;
        Assert.False(t.IsCycling);
        Assert.False(t.HasActiveLoop);
        Assert.Equal(3.0, t.Remaining, 2);

        t.IsPaused = false;
        Assert.True(t.IsCycling);

        // Advance twice to hit Limit = 4; oldest trims past MaxVisible = 3
        t.Advance(4.0);
        t.Advance(6.0);
        Assert.Equal(4, t.ShownCount);
        Assert.Equal(["4", "3", "2"], t.VisibleEvents.Select(e => e.Id));
        Assert.Equal(0, t.ExitingCount);
        Assert.False(t.IsCycling);
        Assert.False(t.HasActiveLoop);

        // Push shows immediately, resets countdown, deduplicates existing Id
        t.Push(Ev("live", "Priya", "upgraded to Pro"));
        Assert.Equal(["live", "4", "3"], t.VisibleEvents.Select(e => e.Id));
        Assert.Equal(5.0, t.Remaining, 2);

        t.Push(Ev("3", "Amara"));
        Assert.Equal(["3", "live", "4"], t.VisibleEvents.Select(e => e.Id));
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 3. Stack Geometry, Hover Fan-Out, Focus, Dismiss & Select ----

    [Fact]
    public void Covered_Toasts_Step_Back_And_Shrink_And_TopCorner_Stacks_Downward()
    {
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Off, setup: t =>
        {
            t.Events = [Ev("1"), Ev("2"), Ev("3")];
            t.Prefill = 3;
            t.AutoPlay = false;
        }));
        var t = pair.Toast;
        var cards = t.LiveCards;

        Assert.Equal(3, cards.Count);
        Assert.Equal(0.0, cards[0].OffsetY, 3);
        Assert.Equal(1.0, cards[0].CurrentScale, 3);
        Assert.False(cards[0].IsCovered);

        Assert.Equal(-10.0, cards[1].OffsetY, 3);
        Assert.Equal(0.95, cards[1].CurrentScale, 3);
        Assert.True(cards[1].IsCovered);

        Assert.Equal(-20.0, cards[2].OffsetY, 3);
        Assert.Equal(0.90, cards[2].CurrentScale, 3);
        Assert.True(cards[2].IsCovered);

        Assert.True(cards[0].ZIndex > cards[1].ZIndex);
        Assert.False(t.HasActiveLoop);

        // Switching to TopRight stacks downward (+10, +20)
        t.Position = SocialProofToastPosition.TopRight;
        Assert.Equal(10.0, cards[1].OffsetY, 3);
        Assert.Equal(20.0, cards[2].OffsetY, 3);
    }

    [Fact]
    public void Pointer_Hover_Pauses_Fans_Out_And_Click_Dismiss_Or_Select_Works()
    {
        SocialProofEvent? dismissed = null;
        SocialProofEvent? selected = null;
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Off, setup: t =>
        {
            t.Events = [Ev("1", "Sofia"), Ev("2", "Mateo"), Ev("3", "Amara")];
            t.Prefill = 3;
            t.Interval = TimeSpan.FromSeconds(10);
            t.IsSelectable = true;
            t.OnDismiss = e => dismissed = e;
            t.OnSelect = e => selected = e;
        }));
        var t = pair.Toast;
        var surface = pair.Host.FindBySlot("arc-social-proof-toast-stack")!;
        var surfaceRect = surface.GetBoundingClientRect();

        Assert.True(t.IsCycling);
        Assert.False(t.IsFanned);

        // Hover over stack -> pauses & fans out (-72, -144, scale 1.0)
        pair.Host.MoveTo(surfaceRect.Center);
        Assert.True(t.IsHovered);
        Assert.True(t.IsFanned);
        Assert.False(t.IsCycling);
        Assert.False(t.HasActiveLoop);
        Assert.Equal(-72.0, t.LiveCards[1].OffsetY, 2);
        Assert.Equal(-144.0, t.LiveCards[2].OffsetY, 2);
        Assert.Equal(1.0, t.LiveCards[1].CurrentScale, 3);
        Assert.False(t.LiveCards[1].IsCovered);

        // Click front card body -> invokes OnSelect
        var frontRect = t.GetCardVisualRect(0);
        pair.Host.ClickAt(new Point(surfaceRect.X + frontRect.X + 80f, surfaceRect.Y + frontRect.Center.Y));
        Assert.NotNull(selected);
        Assert.Equal("3", selected!.Id);

        // Click front card dismiss button -> removes toast & announces politely
        var dismissRect = t.GetDismissVisualRect(0);
        pair.Host.ClickAt(new Point(surfaceRect.X + dismissRect.Center.X, surfaceRect.Y + dismissRect.Center.Y));
        Assert.NotNull(dismissed);
        Assert.Equal("3", dismissed!.Id);
        Assert.Equal(["2", "1"], t.VisibleEvents.Select(e => e.Id));
        Assert.Equal("Dismissed: Amara started a Pro trial", t.LastAnnouncement);

        // Pointer leaves -> collapses back & resumes cycling
        pair.Host.MoveTo(new Point(2f, 2f));
        Assert.False(t.IsHovered);
        Assert.False(t.IsFanned);
        Assert.True(t.IsCycling);
        Assert.Equal(-10.0, t.LiveCards[1].OffsetY, 2);
        Assert.Empty(pair.Host.Diagnostics);
    }

    [Fact]
    public void ExpandOnHover_False_Pauses_Without_Fanning()
    {
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Off, setup: t =>
        {
            t.Events = [Ev("1"), Ev("2")];
            t.Prefill = 2;
            t.ExpandOnHover = false;
        }));
        var t = pair.Toast;
        var surface = pair.Host.FindBySlot("arc-social-proof-toast-stack")!;

        pair.Host.MoveTo(surface.GetBoundingClientRect().Center);
        Assert.True(t.IsHovered);
        Assert.False(t.IsFanned);
        Assert.False(t.IsCycling);
        Assert.Equal(-10.0, t.LiveCards[1].OffsetY, 2);
    }

    // ---- 4. EXTREME PERFORMANCE: Strictly 0 Per-Frame DOM Rebuilds Across 180+ Frames ----

    [Fact]
    public void Live_Cycling_And_Hover_Pause_180_Frames_Has_Zero_PerFrame_DOM_Rebuilds()
    {
        int shownCount = 0;
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Full, setup: t =>
        {
            t.Simulation = SocialProofToastSimulation.CreateSample();
            t.Prefill = 2;
            t.Interval = TimeSpan.FromMilliseconds(960);
            t.MaxVisible = 3;
            t.OnShown = _ => shownCount++;
        }));
        var t = pair.Toast;
        int buildsBefore = t.BuildCount;
        Assert.Equal(1, buildsBefore);
        Assert.True(t.HasActiveLoop);

        // Run 130 frames (~2.08 seconds) — cycles through multiple events with MoveSpring animations
        for (int f = 0; f < 130; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(buildsBefore, t.BuildCount);
        Assert.True(shownCount >= 4, $"Expected live cycling to show >=4 events, got {shownCount}.");
        Assert.Equal(3, t.VisibleEvents.Count);

        // Hover to pause & fan out, step 60 more frames -> springs settle, loop stops (0 idle timers!), 0 DOM rebuilds!
        var surface = pair.Host.FindBySlot("arc-social-proof-toast-stack")!;
        pair.Host.MoveTo(surface.GetBoundingClientRect().Center);
        Assert.True(t.IsFanned);
        Assert.False(t.IsCycling);

        for (int f = 0; f < 60; f++)
        {
            pair.Host.AdvanceClock(16);
        }
        Assert.Equal(buildsBefore, t.BuildCount);
        Assert.False(t.HasActiveLoop);
        Assert.Equal(-72.0, t.LiveCards[1].OffsetY, 1);

        // Unmount cleans up timer cleanly
        pair.Host.Dispose();
        Assert.False(t.HasActiveLoop);
    }

    // ---- 5. Motion Compliance & Light/Dark OKLCH Software Rasterization ----

    [Fact]
    public void Motion_Reduced_And_Off_Comply_1to1()
    {
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Reduced, setup: t =>
        {
            t.Events = [Ev("1", "Sofia"), Ev("2", "Mateo"), Ev("3", "Amara")];
            t.Prefill = 2;
            t.AutoPlay = false;
        }));
        var t = pair.Toast;

        // Reduced motion: Push starts at OffsetY = 0 (no 16px rise), fades opacity in
        t.Push(Ev("4", "Lena"));
        Assert.Equal(0.0, t.LiveCards[0].OffsetY, 3);
        Assert.True(t.LiveCards[0].CurrentOpacity < 0.5);

        for (int f = 0; f < 25; f++) pair.Host.AdvanceClock(16);
        Assert.Equal(1.0, t.LiveCards[0].CurrentOpacity, 2);
        Assert.False(t.HasActiveLoop);

        // Off motion: Dismiss removes immediately with ExitingCount == 0 and no loop
        t.MotionLevelOverride = ArcMotionLevel.Off;
        t.DismissAt(0);
        Assert.Equal(0, t.ExitingCount);
        Assert.False(t.HasActiveLoop);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Software_Rasterization_Succeeds_In_Light_And_Dark_Modes(ArcAppearance appearance)
    {
        using var pair = new DisposablePair(MountToast(ArcMotionLevel.Full, appearance: appearance, setup: t =>
        {
            t.Simulation = SocialProofToastSimulation.CreateSample();
            t.Prefill = 3;
            t.IsSelectable = true;
        }));
        pair.Host.AdvanceClock(64);
        Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = pair.Host.RenderBitmap(bg);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(painted > 500, $"Expected rich software-rendered pixels in {appearance}, got {painted}.");
        Assert.Empty(pair.Host.Diagnostics);
    }
}
