using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance test suite for <see cref="AgentCursor"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/AgentCursor</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AgentCursorFidelityTests
{
    private const string DefaultAgentName = "Claude Opus 5.5";

    private static (SpecialTestHost Host, AgentCursor Card) MountCard(
        Action<AgentCursor>? setup = null,
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 760f,
        bool manualClock = true)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        AgentCursor? mounted = null;
        var card = new AgentCursor
        {
            ManualClock = manualClock,
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private static bool StepUntil(SpecialTestHost host, AgentCursor card, Func<bool> condition, double limit = 40.0)
    {
        for (double t = 0.0; t < limit; t += 0.05)
        {
            if (condition()) return true;
            card.Advance(0.05);
            host.Frame();
        }
        return condition();
    }

    private static AgentCursorLiveBlock Block(AgentCursor card, string id)
        => card.LiveBlocks.First(b => string.Equals(b.Id, id, StringComparison.Ordinal));

    private static List<AgentCursorBlock> Brief() =>
    [
        new("t", AgentCursorBlockKind.Title, "Weekly notes"),
        new("p1", AgentCursorBlockKind.Paragraph, "The team shipped the new onboarding flow and fixed two crashes on start."),
        new("p2", AgentCursorBlockKind.Paragraph, "Next week we plan to recieve feedback from five customers."),
    ];

    [Theory]
    [InlineData(336)]
    [InlineData(631)]
    public void BillingLaunchShowsTheWholeDocumentBeforeTheFirstCursorFlight(int width)
    {
        var (host, card) = MountCard(c => c.Simulation = AgentCursorSimulation.CreateBillingLaunch(),
            ArcMotionLevel.Full, width: width);
        using (host)
        {
            Assert.Equal(AgentCursorPhase.Thinking, card.Phase);
            Assert.NotEmpty(card.LiveBlocks);
            Assert.All(card.LiveBlocks, block =>
            {
                Assert.True(block.View.NaturalHeight > 0);
                Assert.Equal(block.View.NaturalHeight, block.View.CurrentHeight);
            });
        }
    }

    [Fact]
    public void BillingLaunch_Rewrites_Inserts_And_Fixes_Then_Allows_Undo_Or_Accept()
    {
        var (host, card) = MountCard(c =>
        {
            c.Simulation = AgentCursorSimulation.CreateBillingLaunch();
            c.ShowPlaybackControls = false;
            c.Loop = false;
        }, ArcMotionLevel.Full, width: 631);
        using (host)
        {
            Assert.Equal("Reading the doc", card.StatusText);
            Assert.True(StepUntil(host, card, () => card.StatusText == "Rewriting goals", 1.3));
            Assert.True(StepUntil(host, card, () => card.StatusText == "Adding heading", 1.8));
            Assert.Equal("Show live usage and send alerts before teams hit their budget.", Block(card, "goals").Text);
            Assert.True(StepUntil(host, card, () => card.StatusText == "Fixing a typo", 2));
            Assert.Equal("Rollout", Block(card, "rollout-heading").Text);
            Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Review, 1.7));
            Assert.Equal("3 edits ready for review", card.StatusText);
            Assert.Contains("workspaces", Block(card, "rollout").Text);
            card.Undo();
            Assert.Contains("workpsaces", Block(card, "rollout").Text);
            Assert.Equal("Undid 3 edits", card.StatusText);
            card.Ask();
            Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Review, 6.4));
            card.Accept();
            Assert.Equal("Accepted 3 edits", card.StatusText);
            Assert.Equal(0, card.PendingChanges);
            Assert.Equal(1, card.BuildCount);
        }
    }

    [Fact]
    public void BillingLaunch_ConnectionError_And_Retry_NeverModifyTheDocument()
    {
        var (host, card) = MountCard(c => c.Simulation = AgentCursorSimulation.CreateBillingLaunch(connectionError: true),
            ArcMotionLevel.Full);
        using (host)
        {
            string goals = Block(card, "goals").Text;
            for (int i = 0; i < 2; i++)
            {
                if (i > 0) card.Ask();
                Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Error, 1.6));
                Assert.Equal("Connection lost", card.StatusText);
                Assert.Equal("Retry", card.ActionText);
                Assert.Equal(goals, Block(card, "goals").Text);
                Assert.False(card.IsReviewBarShown);
            }
        }
    }

    // ---- 1. Pure Text & Geometry Algorithm 1:1 Parity ----

    [Fact]
    public void TextLogic_MatchesOfficialTKCodeArcSpec()
    {
        Assert.Equal(7, AgentCursorText.FindWord("an art artcle artcle", "artcle"));
        Assert.Equal(5, AgentCursorText.FindWord("cart art", "art"));
        Assert.Equal(2, AgentCursorText.FindWord("smart", "art"));
        Assert.Equal(-1, AgentCursorText.FindWord("abc", "zz"));

        const string text = "one two three four five six seven eight nine ten eleven twelve thirteen";
        var ends = AgentCursorText.ChunkEnds(text);
        Assert.Equal(text.Length, ends[^1]);
        int start = 0;
        for (int i = 0; i < ends.Count; i++)
        {
            int words = text[start..ends[i]].Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            if (i < ends.Count - 1)
            {
                Assert.InRange(words, 3, 6);
            }
            start = ends[i];
        }

        Assert.Equal("Maya", AgentCursorText.FirstName("Maya Ortiz"));
        Assert.Equal("MO", AgentCursorText.Initials("Maya Ortiz"));
        Assert.Equal("S", AgentCursorText.Initials("Scribe"));
        Assert.InRange(Math.Abs(AgentCursorText.FlightSeconds(0) - 0.28), 0, 1e-9);
        Assert.InRange(Math.Abs(AgentCursorText.FlightSeconds(5000) - 0.60), 0, 1e-9);
        Assert.True(AgentCursorText.SameContent(Brief(), Brief()));
        Assert.False(AgentCursorText.SameContent(Brief(), Brief().Take(2).ToList()));
    }

    // ---- 2. Simulation Lifecycle, Rewrite, Insert, Fix ----

    [Fact]
    public void Simulation_PlaysRewriteInsertFix_IntoReview()
    {
        var (host, card) = MountCard();
        using var _ = host;

        Assert.NotNull(card.PlayingSimulation);
        Assert.Equal(AgentCursorPhase.Thinking, card.Phase);
        Assert.Equal(DefaultAgentName + " is reading", card.StatusText);
        Assert.True(card.StatusShimmers);
        Assert.Equal(6, card.LiveBlocks.Count);

        Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Review));
        Assert.Equal(3, card.PendingChanges);
        Assert.Equal("3 edits ready", card.StatusText);
        Assert.False(card.StatusShimmers);
        Assert.True(card.IsReviewBarShown);
        Assert.Equal("3 changes by " + DefaultAgentName, card.ReviewText);
        Assert.False(card.IsActionVisible);

        var sim = AgentCursorSimulation.CreateDefault();
        var expected = AgentCursorText.Apply(sim.Blocks!, sim.Edits!);
        Assert.True(AgentCursorText.SameContent(card.CurrentDocument(), expected));
        Assert.Equal(
            ["title", "summary-heading", "summary", "goals-heading", "goals", "rollout-heading", "rollout"],
            card.LiveBlocks.Select(b => b.Id).ToArray());
        Assert.Equal(AgentCursorBlockKind.Heading, Block(card, "rollout-heading").Kind);
        Assert.EndsWith("help center article.", Block(card, "rollout").Text, StringComparison.Ordinal);
        Assert.Single(Block(card, "summary").View.TintRanges);
        int artIdx = Block(card, "rollout").Text.IndexOf("article", StringComparison.Ordinal);
        Assert.Equal([(artIdx, 7)], Block(card, "rollout").View.TintRanges);
        Assert.Empty(Block(card, "goals").View.TintRanges);

        // Below full motion, simulation does not loop
        card.Advance(8.0);
        host.Frame();
        Assert.Equal(AgentCursorPhase.Review, card.Phase);
        Assert.False(card.IsPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Rewrite_DragsSelection_ThenReplacesText()
    {
        var (host, card) = MountCard();
        using var _ = host;

        var summary = Block(card, "summary");
        string original = summary.Text;

        Assert.True(StepUntil(host, card, () => summary.View.SelectionRange.Length > 0));
        Assert.Equal(AgentCursorPhase.Editing, card.Phase);
        Assert.Equal("Tightening the summary", card.StatusText);
        Assert.Equal(0, summary.View.SelectionRange.Start);
        Assert.True(summary.View.SelectionRange.Length <= original.Length);
        Assert.True(card.AgentFlight.IsShown);

        Assert.True(StepUntil(host, card, () => !string.Equals(summary.Text, original, StringComparison.Ordinal)));
        Assert.Equal(0, summary.View.SelectionRange.Length);
        Assert.Single(summary.View.TintRanges);
        Assert.StartsWith("Shared inbox lets a team", summary.Text, StringComparison.Ordinal);
        Assert.Equal(1, card.PendingChanges);
    }

    [Fact]
    public void Fix_FlagsTypoWordWithWavyUnderline_BeforeReplacing()
    {
        var (host, card) = MountCard();
        using var _ = host;

        var rollout = Block(card, "rollout");
        int at = rollout.Text.IndexOf("artcle", StringComparison.Ordinal);
        Assert.True(at >= 0);

        Assert.True(StepUntil(host, card, () => rollout.View.FlagRange.Length > 0));
        Assert.Equal((at, 6), rollout.View.FlagRange);
        Assert.Equal("Fixing a typo", card.StatusText);

        Assert.True(StepUntil(host, card, () => rollout.Text.Contains("article", StringComparison.Ordinal)));
        Assert.Equal(0, rollout.View.FlagRange.Length);
    }

    // ---- 3. Accept, Undo, Stop, AutoPlay, Async Run ----

    [Fact]
    public void Accept_And_Undo_RaiseCallbacks_AndRestoreOrCommitDocument()
    {
        IReadOnlyList<AgentCursorBlock>? accepted = null;
        var (host, card) = MountCard(c => c.OnAccepted = b => accepted = b);
        using var _ = host;

        Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Review));
        host.Click(host.FindBySlot("arc-agent-cursor-accept")!);

        Assert.Equal(AgentCursorPhase.Accepted, card.Phase);
        Assert.Equal(0, card.PendingChanges);
        Assert.Equal("Changes accepted", card.StatusText);
        Assert.False(card.IsReviewBarShown);
        Assert.NotNull(accepted);
        Assert.True(AgentCursorText.SameContent(accepted, card.CurrentDocument()));
        Assert.All(card.LiveBlocks, b => Assert.Empty(b.View.TintRanges));
        Assert.Equal("Run again", card.ActionText);

        // Run again restarts from original text, then Undo restores it
        bool undoneCalled = false;
        IReadOnlyList<AgentCursorBlock>? undoneDoc = null;
        card.OnUndone = () => undoneCalled = true;
        card.OnUndoneDocument = b => undoneDoc = b;

        card.Ask();
        Assert.Equal(AgentCursorPhase.Thinking, card.Phase);
        Assert.True(AgentCursorText.SameContent(card.CurrentDocument(), AgentCursorSimulation.CreateDefault().Blocks!));
        Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Review));

        host.Click(host.FindBySlot("arc-agent-cursor-undo")!);
        Assert.Equal(AgentCursorPhase.Undone, card.Phase);
        Assert.Equal(AgentCursorPhase.Reverted, card.Phase);
        Assert.True(undoneCalled);
        Assert.NotNull(undoneDoc);
        Assert.True(AgentCursorText.SameContent(undoneDoc, AgentCursorSimulation.CreateDefault().Blocks!));
        Assert.True(AgentCursorText.SameContent(card.CurrentDocument(), AgentCursorSimulation.CreateDefault().Blocks!));
        Assert.DoesNotContain(card.LiveBlocks, b => string.Equals(b.Id, "rollout-heading", StringComparison.Ordinal));
    }

    [Fact]
    public void Stop_RevertsInFlightEdit_AndKeepsFinishedEditsForReview()
    {
        // Stop mid-first edit reverts it completely
        using (var pairHost = MountCard().Host)
        {
            // Fresh mount for clean assertion
            pairHost.Dispose();
        }

        var (host1, card1) = MountCard();
        using (host1)
        {
            var summary = Block(card1, "summary");
            string orig = summary.Text;
            Assert.True(StepUntil(host1, card1, () => summary.View.SelectionRange.Length > 0));
            Assert.Equal("Stop", card1.ActionText);

            card1.Stop();
            Assert.Equal(AgentCursorPhase.Stopped, card1.Phase);
            Assert.Equal("Stopped", card1.StatusText);
            Assert.Equal(orig, summary.Text);
            Assert.Equal(0, summary.View.SelectionRange.Length);
            Assert.Equal(0, card1.PendingChanges);
            Assert.False(card1.IsReviewBarShown);
            Assert.Equal("Run again", card1.ActionText);
        }

        // Stop after 1st edit completes keeps it for review
        var (host2, card2) = MountCard();
        using (host2)
        {
            Assert.True(StepUntil(host2, card2, () => card2.PendingChanges == 1));
            card2.Stop();
            Assert.Equal(AgentCursorPhase.Stopped, card2.Phase);
            Assert.True(card2.IsReviewBarShown);
            Assert.Equal("1 change by " + DefaultAgentName, card2.ReviewText);
            card2.Accept();
            Assert.Equal(AgentCursorPhase.Accepted, card2.Phase);
        }
    }

    [Fact]
    public void AsyncRun_HandlesSuccess_Failure_AndCancellation()
    {
        // Success
        var tcs = new TaskCompletionSource<IReadOnlyList<AgentCursorEdit>>();
        CancellationToken tok = default;
        var (host1, card1) = MountCard(c =>
        {
            c.Blocks = Brief();
            c.Edits = [AgentCursorEdit.Rewrite("p1", "ignored")];
            c.Run = ct =>
            {
                tok = ct;
                return tcs.Task;
            };
        });
        using (host1)
        {
            card1.Advance(3.0);
            Assert.Equal(AgentCursorPhase.Thinking, card1.Phase);
            tcs.SetResult([AgentCursorEdit.Rewrite("p1", "The team shipped onboarding.")]);
            Assert.True(StepUntil(host1, card1, () => card1.Phase == AgentCursorPhase.Review));
            Assert.Equal("The team shipped onboarding.", Block(card1, "p1").Text);
            Assert.False(tok.IsCancellationRequested);
        }

        // Failure -> Error + Retry
        var (host2, card2) = MountCard(c =>
        {
            c.Blocks = Brief();
            c.Run = _ => Task.FromException<IReadOnlyList<AgentCursorEdit>>(new InvalidOperationException("Agent unavailable"));
        });
        using (host2)
        {
            Assert.True(StepUntil(host2, card2, () => card2.Phase == AgentCursorPhase.Error));
            Assert.Equal("Couldn't get the edits", card2.StatusText);
            Assert.Equal("Retry", card2.ActionText);
            Assert.Contains("Agent unavailable", card2.Announcements);
        }

        // Cancel on Stop
        CancellationToken cancelTok = default;
        var (host3, card3) = MountCard(c =>
        {
            c.Blocks = Brief();
            c.Run = ct =>
            {
                cancelTok = ct;
                return new TaskCompletionSource<IReadOnlyList<AgentCursorEdit>>().Task;
            };
        });
        using (host3)
        {
            card3.Advance(3.0);
            Assert.True(cancelTok.CanBeCanceled);
            card3.Stop();
            Assert.True(cancelTok.IsCancellationRequested);
            Assert.Equal(AgentCursorPhase.Stopped, card3.Phase);
        }
    }

    // ---- 4. Interactive Pause, Take-Over Live Keyboard Editing, Compact & Full-Motion Loop ----

    [Fact]
    public void Interactive_Pause_Resume_And_TakeOverLiveEditing_WorkWithZeroRebuilds()
    {
        IReadOnlyList<AgentCursorBlock>? editedSnapshot = null;
        var (host, card) = MountCard(c => c.OnDocumentEdited = b => editedSnapshot = b, level: ArcMotionLevel.Full);
        using var _ = host;

        int initialBuilds = card.BuildCount;
        Assert.True(StepUntil(host, card, () => card.Phase == AgentCursorPhase.Editing));

        // Pause freezes story progression
        card.Pause();
        Assert.True(card.IsPaused);
        Assert.Equal("Paused", card.StatusText);
        int changesBefore = card.PendingChanges;
        card.Advance(5.0);
        Assert.Equal(changesBefore, card.PendingChanges);

        // Resume continues
        card.Resume();
        Assert.False(card.IsPaused);

        // TakeOver places live user caret and handles direct keyboard typing + Backspace + Escape
        card.TakeOver("goals", caretIndex: 3);
        Assert.True(card.IsTakenOver);
        Assert.Equal("Editing manually", card.StatusText);
        Assert.True(card.DocumentEngine.IsCaretVisible);

        var docEl = host.FindBySlot("arc-agent-cursor-document")!;

        // Dispatch '!' key input on focused document
        host.KeyDown(docEl, PhysicalKey.Digit1, "!", KeyModifiers.Shift);
        Assert.NotNull(editedSnapshot);
        Assert.StartsWith("Cut!", Block(card, "goals").Text, StringComparison.Ordinal);

        // Backspace removes '!'
        host.KeyDown(docEl, PhysicalKey.Backspace);
        Assert.StartsWith("Cut ", Block(card, "goals").Text, StringComparison.Ordinal);

        // Escape hands back control to agent
        host.KeyDown(docEl, PhysicalKey.Escape);
        Assert.False(card.IsTakenOver);
        Assert.False(card.DocumentEngine.IsCaretVisible);

        // Strictly zero DOM rebuilds across Pause, Resume, Take-over, live typing, and Hand-back!
        Assert.Equal(initialBuilds, card.BuildCount);
    }

    [Fact]
    public void CompactWidth_DropsAgentFromReviewBar_AndFullMotionLoopsWithTeammateAccept()
    {
        // Compact < 480px
        var (host1, card1) = MountCard(c => c.ContainerWidthOverride = 400.0);
        using (host1)
        {
            Assert.True(card1.IsCompact);
            Assert.True(StepUntil(host1, card1, () => card1.Phase == AgentCursorPhase.Review));
            Assert.Equal("3 changes", card1.ReviewText);

            card1.ContainerWidthOverride = 640.0;
            Assert.False(card1.IsCompact);
            Assert.Equal("3 changes by " + DefaultAgentName, card1.ReviewText);
        }

        // Full motion loops after teammate accepts
        int acceptedCount = 0;
        var (host2, card2) = MountCard(c => c.OnAccepted = _ => acceptedCount++, level: ArcMotionLevel.Full);
        using (host2)
        {
            Assert.True(card2.EffectiveLoop);
            Assert.True(StepUntil(host2, card2, () => card2.Phase == AgentCursorPhase.Review, limit: 60.0));
            Assert.True(StepUntil(host2, card2, () => card2.Phase == AgentCursorPhase.Accepted, limit: 15.0));
            Assert.Equal(1, acceptedCount);
            Assert.Equal("Maya accepted the changes", card2.StatusText);

            // Resets document and loops back into Thinking
            Assert.True(StepUntil(host2, card2, () => card2.Phase == AgentCursorPhase.Thinking, limit: 15.0));
            Assert.True(AgentCursorText.SameContent(card2.CurrentDocument(), AgentCursorSimulation.CreateDefault().Blocks!));
        }
    }

    [Fact]
    public void BackwardCompatibility_LegacyBlocksEditsAndEmptySimulation_Work100Percent()
    {
        // Legacy positional Fix edit (without Word) + AgentName / CollaboratorName overrides
        var phases = new List<AgentCursorPhase>();
        var (host1, card1) = MountCard(c =>
        {
            c.AgentName = "Arc Writer";
            c.CollaboratorName = "Maya";
            c.Blocks =
            [
                new("title", AgentCursorBlockKind.Title, "Q3 launch readiness brief"),
                new("p1", AgentCursorBlockKind.Paragraph, "Old paragraph text."),
                new("p2", AgentCursorBlockKind.Paragraph, "Old fix target text."),
            ];
            c.Edits =
            [
                new("p1", AgentCursorEditKind.Rewrite, "Rewritten paragraph text.", "Safer rollout"),
                new("p2", AgentCursorEditKind.Fix, "Fixed paragraph text.", "Tighter SLO"),
            ];
            c.OnPhaseChanged = phases.Add;
        });
        using (host1)
        {
            Assert.Null(card1.PlayingSimulation);
            Assert.Equal("Arc Writer", card1.AgentName);
            Assert.Equal("Maya", card1.CollaboratorName);
            Assert.True(StepUntil(host1, card1, () => card1.Phase == AgentCursorPhase.Review));
            Assert.Equal("Rewritten paragraph text.", Block(card1, "p1").Text);
            Assert.Equal("Fixed paragraph text.", Block(card1, "p2").Text);
            Assert.Contains(AgentCursorPhase.Thinking, phases);
            Assert.Contains(AgentCursorPhase.Editing, phases);
            Assert.Contains(AgentCursorPhase.Review, phases);
        }

        // Simulation = null -> Empty document, does not run
        var (host2, card2) = MountCard(c => c.Simulation = null);
        using (host2)
        {
            Assert.Null(card2.PlayingSimulation);
            Assert.Equal(AgentCursorPhase.Idle, card2.Phase);
            Assert.Empty(card2.LiveBlocks);
            Assert.Equal("Agent", card2.AgentName);
            Assert.False(card2.TeammateShown);
            card2.Advance(3.0);
            Assert.Equal(AgentCursorPhase.Idle, card2.Phase);
        }
    }

    // ---- 5. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void ExtremePerformance_ZeroPerFrameDomRebuilds_Across240ScriptedFrames()
    {
        var (host, card) = MountCard(level: ArcMotionLevel.Full, manualClock: false);
        using var _ = host;

        int baselineBuildCount = card.BuildCount;
        Assert.Equal(1, baselineBuildCount);

        // Drive 240 live UIClock frames (4 full seconds of cursor arc flights, drag selection, chunk streaming,
        // per-chunk glyph fades, blinking caret, status shimmer, and teammate drift)
        for (int frame = 0; frame < 240; frame++)
        {
            host.AdvanceClock(16);
        }

        // Strictly 0 per-frame DOM rebuilds!
        Assert.Equal(baselineBuildCount, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExtremePerformance_ZeroIdleTimers_WhenPaused_Settled_OrUnmounted()
    {
        // 1. Paused -> settles and stops timer
        var (host1, card1) = MountCard(level: ArcMotionLevel.Full, manualClock: false);
        using (host1)
        {
            host1.AdvanceClock(64);
            Assert.True(card1.HasActiveTimer);
            card1.Pause();
            host1.AdvanceClock(500);
            Assert.False(card1.HasActiveTimer);
        }

        // 2. Non-looping Review -> settles and stops timer
        var (host2, card2) = MountCard(c =>
        {
            c.Loop = false;
            c.Speed = 4.0;
        }, level: ArcMotionLevel.Full, manualClock: false);
        using (host2)
        {
            for (int i = 0; i < 400 && card2.Phase != AgentCursorPhase.Review; i++)
            {
                host2.AdvanceClock(32);
            }
            Assert.Equal(AgentCursorPhase.Review, card2.Phase);
            // Allow review bar 200ms fade + cursor spring to settle
            for (int i = 0; i < 40; i++) host2.AdvanceClock(32);
            Assert.False(card2.HasActiveTimer);
        }

        // 3. Unmounted -> immediately disposes timer
        var (host3, card3) = MountCard(level: ArcMotionLevel.Full, manualClock: false);
        using (host3)
        {
            host3.AdvanceClock(32);
            Assert.True(card3.HasActiveTimer);
            host3.Mount(new Div());
            Assert.False(card3.HasActiveTimer);
        }
    }

    // ---- 6. Visual Rasterization Parity: Light/Dark OKLCH & Full/Reduced/Off Motion ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void SoftwareRender_ProducesRichPixels_AcrossThemesAndMotionLevels(ArcAppearance appearance, ArcMotionLevel motion)
    {
        var (host, card) = MountCard(level: motion, appearance: appearance, manualClock: false);
        using var _ = host;

        // Advance into active editing so cursors, selection/tint highlights, and document text are all visible
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(24);
        }

        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(clear);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, clear);
        Assert.True(painted > 1500, $"Expected rich painted pixels for {appearance}/{motion}, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }
}
