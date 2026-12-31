using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ReferralCard"/>
/// against official <c>TKCode.Arc.Special.Ai.ReferralCard</c>:
/// <list type="bullet">
///   <item>Default 4-friend simulation, explicit <c>Simulation = null</c> empty state, reward-derived header &amp; currency formatting.</item>
///   <item>Pure logic (<see cref="ReferralCardFormat"/>): email validation, address splitting, currency symbols/affixes, link domain/code splitting, share URLs, funnel counts, milestone segments.</item>
///   <item>Copy → Check spring morph &amp; 1.8 s auto-reset, 3 share channels with handled vs simulated announcements &amp; 1.6 s check confirmation.</item>
///   <item>Email chip composer: comma/space/Enter commit, invalid danger chip, duplicate &amp; already-invited rejection, <see cref="ReferralCard.MaxInvites"/> cap, Backspace removal, deterministic <see cref="UIClock"/> simulated send + stage progression.</item>
///   <item>Custom async <see cref="ReferralCard.InviteHandler"/>: spinner while awaiting, failure keeps chips &amp; shows error, unmount cancels token.</item>
///   <item>Milestone bar fill, unlock color blend, and one-shot <see cref="ReferralCard.OnMilestoneReached"/> firing; simulation beats playback.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c>) across 150+ copy/share/invite/odometer/milestone/list frames, 0 idle loops when settled or unmounted, Light/Dark OKLCH software rasterization across Full/Reduced/Off motion.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ReferralCardFidelityTests
{
    [Theory]
    [InlineData(599, 516)]
    [InlineData(471, 516)]
    [InlineData(470, 576)]
    [InlineData(421, 576)]
    [InlineData(420, 572)]
    [InlineData(372, 572)]
    [InlineData(336, 572)]
    [InlineData(335, 620)]
    [InlineData(304, 620)]
    public void Northwind_CountsToTheGoalAndPromotesOnlyTheFirstNewAddress(int width, int height)
    {
        using var host = new SpecialTestHost(width, 820);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var card = ReferralCard.CreateNorthwind();
        int reached = 0;
        card.OnMilestoneReached = _ => reached++;
        host.Mount(card);
        host.AdvanceClock(400);
        Assert.Equal((6, 4, 60L), card.Funnel);
        var frame = host.FindBySlot("arc-referral-card")!;
        float initialHeight = frame.GetBoundingClientRect().Height;
        // TestTextEngine wraps the description onto two lines. The Gallery uses Geist and
        // a 41px single-line header. Check the remainder independently of font metrics.
        Assert.Equal(height - 41f, initialHeight - frame.Children[0].GetBoundingClientRect().Height, 1f);
        Assert.Equal(width <= 335 ? 91 : 100, host.FindBySlot("arc-referral-card-copy")!.GetBoundingClientRect().Width);
        Assert.Equal(width <= 335 ? 204 : 156, host.FindBySlot("arc-referral-card-list")!.GetBoundingClientRect().Height);
        host.AdvanceClock(1250);
        Assert.Equal((6, 4, 80L), card.Funnel);
        host.AdvanceClock(1550);
        Assert.Equal((6, 5, 80L), card.Funnel);
        host.AdvanceClock(2300);
        Assert.Equal((6, 5, 100L), card.Funnel);
        Assert.Equal(1, reached);
        Assert.Equal("3 months free unlocked", card.MilestoneEngine.LineText);
        Assert.Equal(width <= 335 ? 204 : 156, host.FindBySlot("arc-referral-card-list")!.GetBoundingClientRect().Height);

        var input = host.FindBySlot("arc-referral-card-email")!;
        host.Click(input);
        host.TypeText("maya@example.net,chen@example.net ");
        host.AdvanceClock(50);
        Assert.Equal(2, host.FindAllBySlot("arc-referral-card-chip").Count);
        host.Click(host.FindBySlot("arc-referral-card-send")!);
        host.AdvanceClock(420);
        Assert.Equal(6, card.Items.Count);
        host.AdvanceClock(480);
        Assert.Equal((8, 5, 100L), card.Funnel);
        Assert.Equal("Simulated 2 invites.", card.Hint.Text);
        Assert.Equal(initialHeight, frame.GetBoundingClientRect().Height, 1f);
        host.AdvanceClock(2650);
        Assert.Equal((8, 6, 100L), card.Funnel);
        host.AdvanceClock(2580);
        Assert.Equal((8, 6, 120L), card.Funnel);
        Assert.Equal(ReferralStage.Earned, card.Items[0].Stage);
        Assert.Equal(ReferralStage.Invited, card.Items[1].Stage);
        Assert.Equal(1, reached);
        Assert.Equal("Enter adds an address", card.Hint.Text);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Northwind_ValidatesDraftBeforeSendingAndKeepsTheTextEditable()
    {
        using var host = new SpecialTestHost(360, 820);
        var card = ReferralCard.CreateNorthwind();
        host.Mount(card);
        var send = host.FindBySlot("arc-referral-card-send")!;
        host.Click(send);
        Assert.Equal("Add at least one email address", card.Hint.Text);
        host.Click(host.FindBySlot("arc-referral-card-email")!);
        host.TypeText("ryan@ledgerly");
        host.Click(send);
        Assert.Equal("ryan@ledgerly is not a full email address", card.Hint.Text);
        host.KeyDown(host.FindBySlot("arc-referral-card-email")!, PhysicalKey.End);
        host.TypeText(".com");
        host.Click(send);
        Assert.Equal("ryan@ledgerly.com was already invited", card.Hint.Text);
        Assert.Empty(card.ChipEmails);
        Assert.Equal(6, card.Items.Count);
        Assert.Empty(host.Diagnostics);
    }

    private static (SpecialTestHost Host, ReferralCard Card) MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 640f,
        float height = 820f,
        Action<ReferralCard>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ReferralCard? mounted = null;
        var card = new ReferralCard
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private sealed class DisposablePair((SpecialTestHost Host, ReferralCard Card) pair) : IDisposable
    {
        public SpecialTestHost Host { get; } = pair.Host;
        public ReferralCard Card { get; } = pair.Card;
        public void Dispose() => Host.Dispose();
    }

    // ---- 1. Default Simulation & Empty State ----

    [Fact]
    public void Default_Simulation_And_Empty_State_Match_Official_Rules()
    {
        using (var pair = new DisposablePair(MountCard(ArcMotionLevel.Off)))
        {
            var c = pair.Card;
            Assert.Equal("Give $20, get $20", c.DisplayedTitle);
            Assert.Equal(4, c.Items.Count);
            Assert.Equal((4, 3, 40L), c.Funnel);
            Assert.Equal(2, c.Paid);
            Assert.False(c.IsUnlocked);
            Assert.Equal(5, c.MilestoneEngine.Segments);
            Assert.Equal(2.0, c.MilestoneEngine.FillTarget, 3);
            Assert.False(c.HasActiveLoop);
            Assert.Empty(pair.Host.Diagnostics);
        }

        // Explicit Simulation = null -> empty state, 0 counts
        using (var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Simulation = null;
            c.Reward = 0;
        })))
        {
            var c = pair.Card;
            Assert.Equal("Invite friends", c.DisplayedTitle);
            Assert.Empty(c.Items);
            Assert.Equal((0, 0, 0L), c.Funnel);
            Assert.Equal(0, c.ListEngine.RowCount);
            Assert.False(c.HasActiveLoop);
            Assert.Empty(pair.Host.Diagnostics);
        }
    }

    // ---- 2. Pure Format & Validation Logic ----

    [Fact]
    public void Format_Helpers_Match_Official_TKCode_Rules()
    {
        // Email validation
        Assert.True(ReferralCardFormat.IsEmail("maya@arc.app"));
        Assert.True(ReferralCardFormat.IsEmail("first.last+tag@sub.example.co.uk"));
        Assert.False(ReferralCardFormat.IsEmail(""));
        Assert.False(ReferralCardFormat.IsEmail("not-an-email"));
        Assert.False(ReferralCardFormat.IsEmail("a@b"));
        Assert.False(ReferralCardFormat.IsEmail(".lead@example.com"));
        Assert.False(ReferralCardFormat.IsEmail("two..dots@example.com"));
        Assert.False(ReferralCardFormat.IsEmail("bad@domain.1"));
        Assert.False(ReferralCardFormat.IsEmail("space @example.com"));

        // Address splitting
        var split = ReferralCardFormat.Split("  <a@x.io>, \"b@y.dev\"; c@z.ai\n d@w.co ");
        Assert.Equal(["a@x.io", "b@y.dev", "c@z.ai", "d@w.co"], split);

        // Currency formatting & affixes
        Assert.Equal("$20", ReferralCardFormat.Money(20, "USD"));
        Assert.Equal("€1,240", ReferralCardFormat.Money(1240, "EUR"));
        Assert.Equal("20 SEK", ReferralCardFormat.Money(20, "SEK"));
        Assert.Equal(("$", (string?)null), ReferralCardFormat.MoneyAffixes("USD"));
        Assert.Equal(((string?)null, " SEK"), ReferralCardFormat.MoneyAffixes("SEK"));

        // Link splitting
        Assert.Equal(("arc.app/r/", "maya-84k2"), ReferralCardFormat.SplitLink("https://arc.app/r/maya-84k2"));
        Assert.Equal((string.Empty, "code123"), ReferralCardFormat.SplitLink("code123"));

        // Share URLs
        string mailto = ReferralCard.BuildShareUrl(
            ReferralShareChannel.Email,
            "https://arc.app/r/maya",
            "Join me on Arc",
            subject: "Invite");
        Assert.StartsWith("mailto:?subject=Invite&body=", mailto, StringComparison.Ordinal);
        Assert.Contains("Join%20me%20on%20Arc", mailto, StringComparison.Ordinal);

        string postUrl = ReferralCard.BuildShareUrl(
            ReferralShareChannel.Post,
            "https://arc.app/r/maya",
            "Try Arc",
            urlFormat: "https://social.example/share?u={url}&t={text}");
        Assert.Equal("https://social.example/share?u=https%3A%2F%2Farc.app%2Fr%2Fmaya&t=Try%20Arc", postUrl);

        // Milestone math
        Assert.Equal(5, ReferralCardFormat.Segments(5));
        Assert.Equal(12, ReferralCardFormat.Segments(24));
        Assert.Equal(6.0, ReferralCardFormat.Filled(12, 24), 5);
    }

    // ---- 3. Copy → Check Morph & Share Channels ----

    [Fact]
    public void Copy_Morph_And_Share_Channels_Animate_And_Reset_With_Zero_DOM_Rebuilds()
    {
        string? copiedLink = null;
        var sharedChannels = new List<ReferralShareChannel>();
        ReferralShareEventArgs? lastShareArgs = null;

        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.OnCopyLink = link => copiedLink = link;
            c.OnShare = (ch, _) => sharedChannels.Add(ch);
            c.OnShareRequested = args =>
            {
                lastShareArgs = args;
                if (args.Channel == ReferralShareChannel.Email) args.Handled = true;
            };
        }));
        var c = pair.Card;
        int builds = c.BuildCount;

        // Click Copy button
        var clipboard = new AiTestClipboard();
        pair.Host.Root.Input.Clipboard = clipboard;
        pair.Host.Click(pair.Host.FindBySlot("arc-referral-card-copy")!);
        Assert.Equal(copiedLink, clipboard.Text);
        Assert.Equal(c.InviteLink, copiedLink);
        Assert.True(c.IsCopied);
        Assert.True(c.HasActiveLoop);
        Assert.Equal(ReferralCardLabels.Default.LinkCopied, c.LastAnnouncement);

        // Advance mid-morph
        pair.Host.AdvanceClock(250);
        Assert.True(c.CopyEngine.MorphProgress > 0.8);
        Assert.Equal(builds, c.BuildCount);

        // Click Post share (unhandled -> simulated announcement) & Email share (handled -> opened announcement)
        var shareBtns = pair.Host.FindAllBySlot("arc-referral-card-share");
        Assert.Equal(3, shareBtns.Count);
        pair.Host.Click(shareBtns[0]);
        Assert.True(c.IsShareConfirmed(ReferralShareChannel.Post));
        Assert.Equal(ReferralCardLabels.Default.ShareSimulated, c.LastAnnouncement);

        pair.Host.Click(shareBtns[2]);
        Assert.True(c.IsShareConfirmed(ReferralShareChannel.Email));
        Assert.NotNull(lastShareArgs);
        Assert.StartsWith("mailto:?", lastShareArgs!.Url, StringComparison.Ordinal);
        Assert.Contains("opened", c.LastAnnouncement!, StringComparison.Ordinal);
        Assert.Equal([ReferralShareChannel.Post, ReferralShareChannel.Email], sharedChannels);

        // Advance past 1.8s hold + morph-out -> everything resets & loop stops!
        pair.Host.AdvanceClock(2400);
        Assert.False(c.IsCopied);
        Assert.False(c.IsShareConfirmed(ReferralShareChannel.Post));
        Assert.False(c.IsShareConfirmed(ReferralShareChannel.Email));
        Assert.False(c.HasActiveLoop);
        Assert.Equal(builds, c.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 4. Email Chip Composer, Validation & Simulated Send + Stage Progression ----

    [Fact]
    public async Task Email_Composer_Validates_Chips_And_Simulates_Send_And_Stage_Progression()
    {
        var invitedEmails = new List<string>();
        ReferralInvitesEventArgs? sentEvent = null;

        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.MaxInvites = 3;
            c.OnInvite = email => invitedEmails.Add(email);
            c.OnInvitesSent = e => sentEvent = e;
        }));
        var c = pair.Card;
        int builds = c.BuildCount;

        // Sending empty shows ErrorEmpty
        await c.SendAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReferralCardHintKind.Error, c.Hint.Kind);
        Assert.Equal(ReferralCardLabels.Default.ErrorEmpty, c.Hint.Text);

        // Already-invited address is refused
        Assert.Equal(0, c.AddAddresses(["elena@northstar.io"]));
        Assert.Equal(ReferralCardHintKind.Error, c.Hint.Kind);
        Assert.Contains("already invited", c.Hint.Text, StringComparison.Ordinal);

        // Invalid email becomes a marked chip + error hint; Send refuses until fixed/removed
        Assert.Equal(1, c.AddAddresses(["not-valid"]));
        Assert.Single(c.Chips);
        Assert.False(c.Chips[0].IsValid);
        await c.SendAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReferralCardLabels.Default.ErrorFixChips, c.Hint.Text);

        // Remove invalid chip via Backspace on empty input
        var emailInput = pair.Host.FindBySlot("arc-referral-card-email")!;
        pair.Host.KeyDown(emailInput, PhysicalKey.Backspace, "\b");
        Assert.Empty(c.Chips);
        Assert.Equal(ReferralCardHintKind.Idle, c.Hint.Kind);

        // Duplicate & MaxInvites enforcement
        Assert.Equal(2, c.AddAddresses(["alex@acme.dev", "alex@acme.dev", "sam@acme.dev"]));
        Assert.Equal(ReferralCardHintKind.Error, c.Hint.Kind); // duplicate note
        Assert.Equal(1, c.AddAddresses(["kai@acme.dev", "extra@acme.dev"])); // hits MaxInvites = 3
        Assert.Equal(3, c.Chips.Count);
        Assert.Contains("up to 3", c.Hint.Text, StringComparison.Ordinal);

        // Trigger simulated send -> spinner runs for 0.9s on UIClock
        var sendTask = c.SendAsync();
        Assert.True(c.IsSending);
        Assert.True(c.HasActiveLoop);
        Assert.Equal(ReferralCardHintKind.Sending, c.Hint.Kind);

        pair.Host.AdvanceClock(500);
        Assert.True(c.IsSending);
        Assert.Equal(builds, c.BuildCount);

        pair.Host.AdvanceClock(500);
        await sendTask.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(c.IsSending);
        Assert.Empty(c.Chips);
        Assert.Equal(7, c.Items.Count); // 4 initial + 3 new
        Assert.Equal(3, invitedEmails.Count);
        Assert.NotNull(sentEvent);
        Assert.True(sentEvent!.IsSimulated);
        Assert.Equal(ReferralCardHintKind.Sent, c.Hint.Kind);

        // Advance clock past simulated stage progression (2.6s -> SignedUp, +2.6s -> Earned)
        pair.Host.AdvanceClock(2700);
        Assert.Equal(ReferralStage.SignedUp, c.Items[0].Stage);

        pair.Host.AdvanceClock(2700);
        Assert.Equal(ReferralStage.Earned, c.Items[0].Stage);
        Assert.Equal(3, c.Paid);
        Assert.Equal(60L, c.Funnel.EarnedTotal);

        // Settle all roll & crossfade animations -> 0 active loops, 0 DOM rebuilds!
        pair.Host.AdvanceClock(1200);
        Assert.False(c.HasActiveLoop);
        Assert.Equal(builds, c.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 5. Custom Async InviteHandler: Failure Keeps Chips & Unmount Cancels ----

    [Fact]
    public async Task Custom_InviteHandler_Failure_Keeps_Chips_And_Unmount_Cancels()
    {
        bool shouldFail = true;
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.InviteHandler = (_, _) => shouldFail
                ? Task.FromException(new InvalidOperationException("SMTP timeout"))
                : Task.CompletedTask;
        }));
        var c = pair.Card;

        c.AddAddresses(["nina@orbit.dev"]);
        await c.SendAsync();
        Assert.False(c.IsSending);
        Assert.Single(c.Chips); // kept on failure!
        Assert.Equal(ReferralCardHintKind.Error, c.Hint.Kind);
        Assert.Equal("SMTP timeout", c.Hint.Text);

        // Retry succeeds
        shouldFail = false;
        await c.SendAsync();
        Assert.Empty(c.Chips);
        Assert.Equal(5, c.Items.Count);
        Assert.Equal(ReferralCardHintKind.Sent, c.Hint.Kind);

        // Verify unmount cancels an in-flight InviteHandler token
        CancellationToken capturedToken = default;
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using (var pair2 = new DisposablePair(MountCard(ArcMotionLevel.Off, setup: card =>
        {
            card.InviteHandler = (_, ct) =>
            {
                capturedToken = ct;
                return tcs.Task;
            };
        })))
        {
            pair2.Card.AddAddresses(["cancel@test.dev"]);
            _ = pair2.Card.SendAsync();
            Assert.False(capturedToken.IsCancellationRequested);
        }
        Assert.True(capturedToken.IsCancellationRequested);
    }

    // ---- 6. Simulation Beats & Milestone Unlock ----

    [Fact]
    public void Simulation_Beats_Advance_Stages_And_Fire_MilestoneReached_Once()
    {
        int unlockedCalls = 0;
        ReferralMilestone? unlockedMilestone = null;

        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Reduced, setup: c =>
        {
            c.Milestone = new ReferralMilestone(4, "3 months free Pro", "Applied automatically");
            c.Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true);
            c.OnMilestoneReached = m =>
            {
                unlockedCalls++;
                unlockedMilestone = m;
            };
        }));
        var c = pair.Card;
        int builds = c.BuildCount;

        // Beats total 1.8 + 2.4 + 2.6 = 6.8s at Full -> halved to 3.4s under Reduced motion!
        Assert.True(c.HasActiveLoop);
        pair.Host.AdvanceClock(4200);

        Assert.Equal(4, c.Paid);
        Assert.Equal(80L, c.Funnel.EarnedTotal);
        Assert.True(c.IsUnlocked);
        Assert.Equal(1, unlockedCalls);
        Assert.NotNull(unlockedMilestone);
        Assert.Equal("Devon Brooks", c.Items[3].Name);
        Assert.Equal(ReferralStage.Earned, c.Items[3].Stage);
        Assert.False(c.HasActiveLoop);
        Assert.Equal(builds, c.BuildCount);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 7. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds Across 150+ Frames ----

    [Fact]
    public void ExtremePerf_Zero_PerFrame_Dom_Rebuilds_Across_150_Animated_Frames()
    {
        using var pair = new DisposablePair(MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Milestone = new ReferralMilestone(3, "1 month free", "Credited automatically");
        }));
        var c = pair.Card;
        int initialBuilds = c.BuildCount;
        Assert.Equal(1, initialBuilds);

        // Trigger Copy morph + Share check + Add chip + Simulated Send (spinner -> row reveal -> odometer roll -> milestone unlock)
        c.TriggerCopy();
        c.Share(ReferralShareChannel.Post);
        c.AddAddresses(["perf@awaui.dev"]);
        _ = c.SendAsync();

        // Advance 150 frames (~2.4s) covering copy morph, share check, send spinner, row reveal, odometer roll
        for (int f = 0; f < 150; f++)
        {
            pair.Host.AdvanceClock(16);
        }

        // Upgrade an existing referral in place to trigger milestone unlock + odometer roll + stage crossfade
        c.ReplaceItem(c.Items[3].WithStage(ReferralStage.Earned));
        for (int f = 0; f < 60; f++)
        {
            pair.Host.AdvanceClock(16);
        }

        // Advance to let simulated stage progression + all springs settle completely
        pair.Host.AdvanceClock(6500);

        Assert.Equal(initialBuilds, c.BuildCount);
        Assert.True(c.IsUnlocked);
        Assert.False(c.HasActiveLoop);
        Assert.Empty(pair.Host.Diagnostics);
    }

    // ---- 8. Light & Dark OKLCH Software Rasterization + Motion Levels ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Software_Rasterization_Is_Rich_And_Clean_In_Light_And_Dark(ArcAppearance appearance, ArcMotionLevel motion)
    {
        using var pair = new DisposablePair(MountCard(motion, appearance));
        pair.Card.AddAddresses(["friend@acme.dev", "bad-email"]);
        pair.Host.AdvanceClock(240);

        var clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = pair.Host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1000, $"Expected rich rendered pixels in {appearance}/{motion}, got {painted}.");
        Assert.Empty(pair.Host.Diagnostics);
    }
}
