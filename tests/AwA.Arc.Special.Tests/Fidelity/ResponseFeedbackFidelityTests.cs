using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ResponseFeedback"/>
/// and <see cref="FeedbackActions"/> against official <c>TKCode.Arc.Special.Ai.ResponseFeedback</c>:
/// <list type="bullet">
///   <item>Pure helpers: responsive breakpoints (480 px / 400 px), labels, record overloads, springs, easing.</item>
///   <item>100% backward compatibility with existing <c>ResponseFeedback</c> public API, callbacks, and <c>data-slot</c> attributes.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c> and <c>ActionsBuildCount == 1</c>) across 200+ frames of Copy → Check morph, ThumbsDown spring expand, chip toggles, Submit spinner, 280 ms stroke-draw thank-you tick, and auto-fold.</item>
///   <item>ThumbsUp positive follow-up, toggle-clear, empty PositiveReasons skip, and <c>RequireSelectionToSubmit</c>.</item>
///   <item>Async <c>FeedbackHandler</c> persistence for Rating &amp; Details stages, inline error &amp; Try again recovery, and Undo.</item>
///   <item>Standalone <see cref="FeedbackActions"/> component, Light/Dark OKLCH software rendering, Full/Reduced/Off motion compliance, and zero idle timers when settled/unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ResponseFeedbackFidelityTests
{
    private readonly struct MountedFeedback(SpecialTestHost host, ResponseFeedback card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public ResponseFeedback Card { get; } = card;
        public void Deconstruct(out SpecialTestHost host, out ResponseFeedback card)
        {
            host = Host;
            card = Card;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedFeedback MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 720f,
        float height = 640f,
        Action<ResponseFeedback>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ResponseFeedback? mounted = null;
        var card = new ResponseFeedback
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
        Assert.NotNull(mounted!.Actions);
        return new MountedFeedback(host, mounted);
    }

    // ---- 1. Pure Unit Parity ----

    [Theory]
    [InlineData(520, false, false)]
    [InlineData(480, false, false)]
    [InlineData(479, true, false)]
    [InlineData(400, true, false)]
    [InlineData(399, true, true)]
    [InlineData(320, true, true)]
    public void Responsive_Breakpoints_Match_Official(double width, bool expectedCompact, bool expectedNarrow)
    {
        Assert.Equal(expectedCompact, ResponseFeedbackToken.IsCompact(width));
        Assert.Equal(expectedNarrow, ResponseFeedbackToken.IsNarrow(width));
    }

    [Fact]
    public void PureHelpers_Labels_Defaults_And_Records_Match_Official()
    {
        var labels = ResponseFeedbackLabels.Default;
        Assert.Equal("Good response", labels.GoodResponse);
        Assert.Equal("Bad response", labels.BadResponse);
        Assert.Equal("What went wrong?", labels.NegativeTitle);
        Assert.Equal("What was good?", labels.PositiveTitle);
        Assert.Equal("Other", labels.Other);
        Assert.Equal("Tell us what went wrong", labels.OtherPlaceholder);
        Assert.Equal("Submit", labels.Submit);
        Assert.Equal("Send", labels.Send);
        Assert.Equal("Skip", labels.Skip);
        Assert.Equal("Cancel", labels.Cancel);
        Assert.Equal("Try again", labels.TryAgain);
        Assert.Equal("Thanks for your feedback", labels.Thanks);
        Assert.Equal("It helps improve future replies.", labels.ThanksMessage);
        Assert.Equal("Preview only: nothing was sent.", labels.SimulatedThanks);

        Assert.Equal(5, FeedbackActions.DefaultNegativeReasons.Count);
        Assert.Contains("Other", FeedbackActions.DefaultNegativeReasons);
        Assert.Equal(4, FeedbackActions.DefaultPositiveReasons.Count);

        // Backward-compatible 4-arg record constructor
        var legacy = new FeedbackSubmission("m-1", FeedbackRating.Up, ["Accurate"], "Great");
        Assert.Equal("m-1", legacy.MessageId);
        Assert.Equal(FeedbackRating.Up, legacy.Rating);
        Assert.Equal(FeedbackStage.Details, legacy.Stage);
        Assert.Equal("Great", legacy.Comment);

        // 5-arg stage constructor
        var ratingOnly = new FeedbackSubmission("m-2", FeedbackStage.Rating, FeedbackRating.Down, [], null);
        Assert.Equal(FeedbackStage.Rating, ratingOnly.Stage);
        Assert.Equal(FeedbackRating.Down, ratingOnly.Rating);

        // Easing & spring convergence
        Assert.Equal(0.0, ResponseFeedbackToken.StandardEase(0.0), 4);
        Assert.Equal(1.0, ResponseFeedbackToken.StandardEase(1.0), 4);
        double pos = 0.0, vel = 0.0;
        for (int i = 0; i < 60; i++)
        {
            ResponseFeedbackToken.StepCriticallyDamped(ref pos, ref vel, 200.0, 0.016);
        }
        Assert.InRange(pos, 199.0, 200.5);
    }

    [Fact]
    public void Panel_TracksTheMeasuredSpringAndOpacityIndependently()
    {
        var panel = new ResponseFeedbackPanelSpring();
        panel.SetTarget(true, 222, ArcMotionLevel.Full);
        panel.Step(.076, ArcMotionLevel.Full);
        Assert.InRange(panel.CurrentHeight, 108, 113);
        Assert.Equal(.475, panel.CurrentOpacity, 4);
        panel.Step(.150, ArcMotionLevel.Full);
        Assert.InRange(panel.CurrentHeight, 211, 215);
        Assert.Equal(1, panel.CurrentOpacity);
        panel.SetTarget(true, 66, ArcMotionLevel.Reduced);
        Assert.Equal(66, panel.CurrentHeight);
        panel.SetTarget(false, 0, ArcMotionLevel.Off);
        Assert.False(panel.IsAnimating);
    }

    // ---- 2. Backward-Compatible Slots & Zero Idle Timers on Settled Mount ----

    [Fact]
    public void Settled_Mount_Renders_All_Slots_With_Zero_Idle_Timers()
    {
        using var pair = MountCard(level: ArcMotionLevel.Full, setup: c => c.AllowsShare = true);
        var (host, card) = pair;

        Assert.NotNull(host.FindBySlot("arc-response-feedback"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-prompt"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-reply"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-copy"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-regenerate"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-share"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-up"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-down"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-panel"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-form"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-comment"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-submit"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-cancel"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-close"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-thanks"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-undo"));
        Assert.NotNull(host.FindBySlot("arc-response-feedback-announcer"));

        Assert.Equal(1, card.BuildCount);
        Assert.Equal(1, card.ActionsBuildCount);
        Assert.False(card.HasActiveAnimationLoop);
        Assert.False(card.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. EXTREME PERF: 0 Per-Frame DOM Rebuilds Across 200+ Frames ----

    [Fact]
    public void Full_Copy_Vote_Expand_Submit_Thanks_Collapse_Zero_Dom_Rebuilds_Across_200_Frames()
    {
        string? copiedPayload = null;
        FeedbackSubmission? detailsSubmitted = null;
        var savedDelay = FeedbackActions.SimulatedDelay;
        FeedbackActions.SimulatedDelay = TimeSpan.FromMilliseconds(240);

        try
        {
            using var pair = MountCard(level: ArcMotionLevel.Full, setup: c =>
            {
                c.ThanksDuration = TimeSpan.FromMilliseconds(600);
                c.OnCopy = txt => copiedPayload = txt;
                c.OnSubmitFeedback = s => detailsSubmitted = s;
            });
            var (host, card) = pair;
            var actions = card.Actions!;

            Assert.Equal(1, card.BuildCount);
            Assert.Equal(1, card.ActionsBuildCount);

            // Step A: Copy -> Check morph + 1.6s hold + return (120 frames)
            var clipboard = new AiTestClipboard();
            host.Root.Input.Clipboard = clipboard;
            host.Click(host.FindBySlot("arc-response-feedback-copy")!);
            Assert.Equal(copiedPayload, clipboard.Text);
            Assert.NotNull(copiedPayload);
            Assert.True(card.IsCopied);
            Assert.True(card.HasActiveAnimationLoop);

            for (int f = 0; f < 15; f++) host.AdvanceClock(16);
            Assert.True(card.CopyMorphProgress > 0.5, $"Expected copy morph > 0.5, got {card.CopyMorphProgress}");

            for (int f = 0; f < 110; f++) host.AdvanceClock(16);
            Assert.False(card.IsCopied);
            Assert.Equal(1, card.BuildCount);
            Assert.Equal(1, card.ActionsBuildCount);

            // Step B: ThumbsDown -> spring expand + fill fade (30 frames)
            host.Click(host.FindBySlot("arc-response-feedback-down")!);
            Assert.Equal(FeedbackRating.Down, actions.Rating);
            Assert.True(actions.IsPanelOpen);

            for (int f = 0; f < 30; f++) host.AdvanceClock(16);
            Assert.True(actions.PanelHeight > 100.0, $"Expected expanded spring height > 100, got {actions.PanelHeight}");
            Assert.True(actions.DownFillAmount > 0.9, $"Expected filled thumb > 0.9, got {actions.DownFillAmount}");

            // Step C: Toggle 2 reason chips -> still 0 DOM rebuilds
            var chips = host.FindAllBySlot("arc-response-feedback-chip");
            Assert.True(chips.Count >= 5);
            host.Click(chips[0]); // "Inaccurate"
            host.Click(chips[2]); // "Too long"
            Assert.Equal(1, card.BuildCount);
            Assert.Equal(1, card.ActionsBuildCount);

            // Step D: Submit -> Sending spinner -> Thanks stroke-draw tick -> Auto-fold (100+ frames)
            host.Click(host.FindBySlot("arc-response-feedback-submit")!);
            Assert.NotNull(detailsSubmitted);
            Assert.Equal(FeedbackRating.Down, detailsSubmitted!.Rating);
            Assert.Equal(2, detailsSubmitted.Reasons.Count);
            Assert.True(actions.IsSending);

            for (int f = 0; f < 25; f++) host.AdvanceClock(16); // passes 240ms simulated delay
            Assert.True(actions.IsShowingThanks);

            for (int f = 0; f < 20; f++) host.AdvanceClock(16); // passes 280ms tick draw
            Assert.True(actions.ThanksTickProgress > 0.9, $"Expected tick progress > 0.9, got {actions.ThanksTickProgress}");

            for (int f = 0; f < 80; f++) host.AdvanceClock(16); // passes 600ms thanks hold + 240ms fold spring
            Assert.False(actions.IsPanelOpen);
            Assert.True(actions.PanelHeight < 1.0, $"Expected collapsed height < 1, got {actions.PanelHeight}");

            // Strictly 0 per-frame DOM rebuilds across > 250 frames AND 0 idle timers once settled!
            Assert.Equal(1, card.BuildCount);
            Assert.Equal(1, card.ActionsBuildCount);
            Assert.False(card.HasActiveAnimationLoop);
            Assert.False(card.HasActiveTimers);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            FeedbackActions.SimulatedDelay = savedDelay;
        }
    }

    // ---- 4. ThumbsUp Positive Follow-up, Clear Toggle, & Empty PositiveReasons ----

    [Fact]
    public void ThumbsUp_ToggleClear_And_EmptyPositiveReasons_Behave_1to1()
    {
        var ratings = new List<FeedbackRating>();
        using (var pair = MountCard(level: ArcMotionLevel.Off, setup: c => c.OnRatingChanged = r => ratings.Add(r)))
        {
            var (host, card) = pair;
            var actions = card.Actions!;

            host.Click(host.FindBySlot("arc-response-feedback-up")!);
            Assert.Equal(FeedbackRating.Up, actions.Rating);
            Assert.True(actions.IsPanelOpen);

            // Pressing the active thumb again clears the rating and closes the panel
            host.Click(host.FindBySlot("arc-response-feedback-up")!);
            Assert.Equal(FeedbackRating.None, actions.Rating);
            Assert.False(actions.IsPanelOpen);
            Assert.Equal([FeedbackRating.Up, FeedbackRating.None], ratings);
        }

        // Empty PositiveReasons skips opening the follow-up panel
        using (var pair = MountCard(level: ArcMotionLevel.Off, setup: c => c.PositiveReasons = Array.Empty<string>()))
        {
            var (host, card) = pair;
            host.Click(host.FindBySlot("arc-response-feedback-up")!);
            Assert.Equal(FeedbackRating.Up, card.Actions!.Rating);
            Assert.False(card.Actions.IsPanelOpen);
        }
    }

    // ---- 5. RequireSelectionToSubmit & Undo ----

    [Fact]
    public void CompactFeedback_PreservesTheReasonOnFailure_AndCollapsesAfterRetry()
    {
        int attempts = 0;
        using var pair = MountCard(width: 408, setup: card =>
        {
            card.Compact = true;
            card.SimulateSendError = () => ++attempts == 1;
            card.AllowUndo = false;
            card.RequireSelectionToSubmit = true;
        });
        var (host, card) = pair;
        var actions = card.Actions!;
        void Advance(int frames)
        {
            for (int i = 0; i < frames; i++) host.AdvanceClock(16);
        }
        host.Click(host.FindBySlot("arc-response-feedback-up")!);
        Advance(36);
        var chips = host.FindAllBySlot("arc-response-feedback-chip");
        host.Click(chips[5]);
        host.Click(host.FindBySlot("arc-response-feedback-submit")!);
        Advance(55);
        Assert.True(actions.IsDetailsErrorShown);
        Assert.False(actions.IsSending);
        host.Click(host.FindBySlot("arc-response-feedback-submit")!);
        Advance(55);
        Assert.True(actions.IsShowingThanks);
        Assert.Equal(2, attempts);
        Advance(140);
        Assert.False(actions.IsPanelOpen);
        Assert.Equal(FeedbackRating.Up, actions.Rating);
        Assert.False(actions.HasActiveTimers);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RequireSelectionToSubmit_And_Undo_Work_Without_Dom_Rebuilds()
    {
        var savedDelay = FeedbackActions.SimulatedDelay;
        FeedbackActions.SimulatedDelay = TimeSpan.Zero;
        try
        {
            int submitCount = 0;
            bool undone = false;
            using var pair = MountCard(level: ArcMotionLevel.Off, setup: c =>
            {
                c.RequireSelectionToSubmit = true;
                c.OnSubmitFeedback = _ => submitCount++;
                c.OnUndo = () => undone = true;
            });
            var (host, card) = pair;
            var actions = card.Actions!;

            host.Click(host.FindBySlot("arc-response-feedback-down")!);
            host.Click(host.FindBySlot("arc-response-feedback-submit")!);
            Assert.Equal(0, submitCount); // blocked because no chip/comment selected

            var chips = host.FindAllBySlot("arc-response-feedback-chip");
            host.Click(chips[4]); // "Other"
            host.Click(host.FindBySlot("arc-response-feedback-submit")!);
            Assert.Equal(1, submitCount);
            Assert.True(actions.IsShowingThanks);

            // Undo clears rating & closes panel
            host.Click(host.FindBySlot("arc-response-feedback-undo")!);
            Assert.True(undone);
            Assert.Equal(FeedbackRating.None, actions.Rating);
            Assert.False(actions.IsPanelOpen);
            Assert.Equal(1, card.BuildCount);
            Assert.Equal(1, card.ActionsBuildCount);
        }
        finally
        {
            FeedbackActions.SimulatedDelay = savedDelay;
        }
    }

    // ---- 6. Async FeedbackHandler Persistence & Inline Retry Recovery ----

    [Fact]
    public async Task Async_FeedbackHandler_Error_And_Retry_Recovery()
    {
        int detailsAttempt = 0;
        var stages = new List<FeedbackStage>();

        using var pair = MountCard(level: ArcMotionLevel.Off, setup: c =>
        {
            c.ThanksDuration = TimeSpan.Zero;
            c.FeedbackHandler = (submission, _) =>
            {
                stages.Add(submission.Stage);
                if (submission.Stage == FeedbackStage.Details && Interlocked.Increment(ref detailsAttempt) == 1)
                {
                    return Task.FromException(new InvalidOperationException("Boom"));
                }
                return Task.CompletedTask;
            };
        });
        var (host, card) = pair;
        var actions = card.Actions!;

        host.Click(host.FindBySlot("arc-response-feedback-down")!);
        await Task.Yield();
        Assert.Contains(FeedbackStage.Rating, stages);

        // First details submit fails -> stays in form with error shown
        host.Click(host.FindBySlot("arc-response-feedback-submit")!);
        await Task.Yield();
        await Task.Yield();
        Assert.True(actions.IsDetailsErrorShown);
        Assert.False(actions.IsShowingThanks);

        // Retry succeeds -> transitions to Thanks
        host.Click(host.FindBySlot("arc-response-feedback-submit")!);
        await Task.Yield();
        await Task.Yield();
        Assert.False(actions.IsDetailsErrorShown);
        Assert.True(actions.IsShowingThanks);
        Assert.Equal(1, card.BuildCount);
        Assert.Equal(1, card.ActionsBuildCount);
    }

    // ---- 7. Standalone FeedbackActions & Light/Dark + Motion Compliance ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void Light_Dark_And_Motion_Modes_Render_Cleanly_And_Stop_Timers_On_Unmount(
        ArcAppearance appearance,
        ArcMotionLevel level)
    {
        ResponseFeedback? capturedCard = null;
        using (var pair = MountCard(level: level, appearance: appearance, setup: c =>
        {
            c.AllowsShare = true;
            c.Trailing = new UIText("120 tok") { Class = "text-xs text-muted" };
        }))
        {
            var (host, card) = pair;
            capturedCard = card;

            host.Click(host.FindBySlot("arc-response-feedback-down")!);
            host.AdvanceClock(180);

            if (level == ArcMotionLevel.Off)
            {
                Assert.Equal(1.0, card.Actions!.DownFillAmount, 3);
                Assert.True(card.Actions.PanelHeight > 100.0);
                Assert.False(card.HasActiveAnimationLoop);
            }

            Color bg = appearance == ArcAppearance.Dark ? new Color(0.06f, 0.06f, 0.08f, 1f) : Color.White;
            using var bmp = host.RenderBitmap(bg);
            int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
            Assert.True(painted > 400, $"Expected visible pixels in {appearance}/{level}, got {painted}.");
            Assert.Empty(host.Diagnostics);
        }

        // After host disposal (unmount), zero active timers/loops remain
        Assert.NotNull(capturedCard);
        Assert.False(capturedCard!.HasActiveAnimationLoop);
        Assert.False(capturedCard.HasActiveTimers);
    }

    [Fact]
    public void Standalone_FeedbackActions_Mounts_And_Interacts_Cleanly()
    {
        FeedbackActions? standalone = null;
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        host.Mount(new Div
        {
            Class = "p-4 bg-background",
            Children =
            [
                new FeedbackActions
                {
                    MessageId = "standalone-1",
                    OnReady = a => standalone = a,
                },
            ],
        });

        Assert.NotNull(standalone);
        Assert.NotNull(host.FindBySlot("arc-feedback-actions"));
        host.Click(host.FindBySlot("arc-response-feedback-down")!);
        host.AdvanceClock(240);
        Assert.True(standalone!.IsPanelOpen);
        Assert.Equal(1, standalone.BuildCount);
        Assert.Empty(host.Diagnostics);
    }
}
