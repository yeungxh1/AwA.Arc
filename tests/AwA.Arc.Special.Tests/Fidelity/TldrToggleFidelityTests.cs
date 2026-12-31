using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="TldrToggle"/>
/// against official <c>TKCode.Arc.Special.Ai.TldrToggle</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class TldrToggleFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, TldrToggle toggle) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public TldrToggle Toggle { get; } = toggle;

        public void Deconstruct(out SpecialTestHost host, out TldrToggle toggle)
        {
            host = Host;
            toggle = Toggle;
        }

        public void Dispose() => Host.Dispose();
    }

    [Fact]
    public void SummaryStartsWithThinkingWithoutFlashingFullArticle()
    {
        using var pair = MountToggle(setup: card =>
        {
            card.Mode = TldrMode.Summary;
            card.Simulation = TldrToggleSimulation.CreateWorkspaceArticle();
        });
        var (_, card) = pair;
        Assert.Equal(TldrTogglePhase.Thinking, card.StatusEngine.Phase);
        Assert.False(card.StatusEngine.IsSwitchingStatus);
    }

    private static MountedPair MountToggle(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 900f,
        Action<TldrToggle>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        TldrToggle? mounted = null;
        var card = new TldrToggle
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    [Fact]
    public void WorkspaceArticle_KeyboardFollowsModesAndAdjustsTheLength()
    {
        using var pair = MountToggle(width: 336, setup: card =>
        {
            card.Simulation = TldrToggleSimulation.CreateWorkspaceArticle();
            card.Mode = TldrMode.Summary;
            card.Length = 2;
        });
        var (host, card) = pair;
        var modes = host.FindBySlot("arc-tldr-toggle-modes")!.Children;
        host.KeyDown(modes[1], "ArrowRight");
        Assert.Equal(TldrMode.KeyPoints, card.CurrentMode);
        Assert.True(modes[2].IsFocused);
        Assert.Same(modes[2], Assert.Single(modes, el => el.IsTabStop));
        host.KeyDown(null, "ArrowLeft");
        Assert.Equal(TldrMode.Summary, card.CurrentMode);
        Assert.True(modes[1].IsFocused);
        Assert.Same(modes[1], Assert.Single(modes, el => el.IsTabStop));
        var slider = host.FindBySlot("arc-tldr-toggle-length")!.Children[0];
        Assert.True(slider.IsTabStop);
        host.KeyDown(slider, "ArrowRight");
        Assert.Equal(3, card.CurrentLength);
        host.KeyDown(null, "End");
        Assert.Equal(5, card.CurrentLength);
        host.KeyDown(null, "Home");
        Assert.Equal(1, card.CurrentLength);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WorkspaceArticle_DefaultLengthAndRankedReferencesSurviveModeChanges()
    {
        var workspace = TldrToggleSimulation.CreateWorkspaceArticle();
        using var pair = MountToggle(width: 687, setup: card =>
        {
            card.Simulation = workspace;
            card.Mode = TldrMode.Summary;
            card.Length = 2;
            card.ShowReductionPill = false;
        });
        var (host, card) = pair;
        host.AdvanceClock(4050);
        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Equal(58, TldrStreams.WordCount(card.CurrentText));
        card.SetMode(TldrMode.KeyPoints);
        host.AdvanceClock(4200);
        Assert.Equal(4, card.PointRows.Count);
        for (int i = 0; i < 4; i++) Assert.Equal(i + 2, card.PointRows[i].ParagraphNumber);
        var jump = host.FindAllBySlot("arc-tldr-toggle-jump")[0];
        host.KeyDown(jump, "Enter");
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(TldrMode.Full, card.CurrentMode);
        var source = host.FindBySlot("arc-tldr-toggle-source")!;
        Assert.True(source.IsFocused);
        Assert.Equal(card.DisplayedArticle.Paragraphs[1].Text, source.GetAttribute("aria-label"));
        Assert.True(source.GetBoundingClientRect().Height > 0);
        card.SetMode(TldrMode.KeyPoints);
        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        workspace.FailNextRequest = true;
        card.Regenerate();
        host.AdvanceClock(2100);
        Assert.Equal(TldrTogglePhase.Failed, card.Phase);
        Assert.False(workspace.FailNextRequest);
        host.Click(host.FindAllBySlot("arc-tldr-toggle-retry")[0]);
        host.AdvanceClock(4600);
        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.False(card.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(TldrMode.Summary, 304)]
    [InlineData(TldrMode.KeyPoints, 372)]
    [InlineData(TldrMode.KeyPoints, 655)]
    public void WorkspaceFailureStaysEnabledUntilSwitchIsCleared(TldrMode mode, int width)
    {
        var simulation = TldrToggleSimulation.CreateWorkspaceArticle();
        simulation.SimulateFailure = true;
        using var pair = MountToggle(width: width + 32, height: 1350, setup: card =>
        {
            card.Simulation = simulation;
            card.Mode = mode;
            card.ShowReductionPill = false;
        });
        var (host, card) = pair;
        host.AdvanceClock(1800);
        var retry = host.FindBySlot("arc-tldr-toggle-retry")!;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            Assert.Equal(TldrTogglePhase.Failed, card.Phase);
            Assert.Contains("did not respond in time", card.LastAnnouncement);
            var message = host.FindBySlot("arc-tldr-toggle-alert")!.GetBoundingClientRect();
            Assert.True(message.Height >= 36);
            Assert.True(retry.GetBoundingClientRect().Top >= message.Bottom);
            simulation.SimulateFailure = attempt == 0;
            host.Click(retry);
            host.AdvanceClock(4100);
        }
        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Equal(mode, card.CurrentMode);
        Assert.False(card.HasActiveLoop);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 1. Pure Stream & Simulation Helpers (1:1 TKCode.Arc.TldrStreams & TldrToggleSimulation) ----

    [Fact]
    public void StreamsAndSimulationHelpers_Match_Official_1To1()
    {
        Assert.Equal(35, TldrToggleToken.TargetWordsFor(1));
        Assert.Equal(60, TldrToggleToken.TargetWordsFor(2));
        Assert.Equal(85, TldrToggleToken.TargetWordsFor(3));
        Assert.Equal(100, TldrToggleToken.TargetWordsFor(4));
        Assert.Equal(130, TldrToggleToken.TargetWordsFor(5));

        Assert.Equal(3, TldrToggleToken.PointCountFor(1));
        Assert.Equal(4, TldrToggleToken.PointCountFor(2));
        Assert.Equal(7, TldrToggleToken.PointCountFor(5));

        Assert.Equal(0, TldrStreams.WordCount(null));
        Assert.Equal(0, TldrStreams.WordCount("   "));
        Assert.Equal(5, TldrStreams.WordCount("one two three   four\nfive"));

        var sentences = TldrStreams.Sentences("First sentence. Second one! Third?");
        Assert.Equal(3, sentences.Count);
        Assert.Equal("First sentence.", sentences[0]);
        Assert.Equal("Second one!", sentences[1]);
        Assert.Equal("Third?", sentences[2]);

        const string sample = "Recording paint operations into compact display lists decouples UI layout from rasterization cleanly.";
        var chunks = TldrStreams.Chunk(sample, new Random(42));
        Assert.True(chunks.Count >= 2);
        Assert.Equal(sample, string.Concat(chunks));

        // Ranked key points must be re-ordered into article paragraph order
        var sim = TldrToggleSimulation.CreateDefault();
        var req = new TldrRequest(TldrMode.KeyPoints, 2, sim.Article!, CancellationToken.None);
        var pts = sim.Points(req);
        Assert.Equal(4, pts.Count);
        // Top 4 ranked in CreateDefault are: results (3), display-list (1), springs (2), intro (0)
        // Article order must be: intro (0), display-list (1), springs (2), results (3)
        Assert.Equal("intro", pts[0].SourceId);
        Assert.Equal("display-list", pts[1].SourceId);
        Assert.Equal("springs", pts[2].SourceId);
        Assert.Equal("results", pts[3].SourceId);
    }

    // ---- 2. Streaming Summary, Height Morph, Reduction Pill, Caching & 0 Per-Frame DOM Rebuilds ----

    [Fact]
    public void SummaryStreaming_HeightMorph_Cache_And_ZeroDomRebuilds()
    {
        var modes = new List<TldrMode>();
        var completed = new List<TldrCompletedEvent>();

        using var pair = MountToggle(setup: c =>
        {
            c.Simulation = TldrToggleSimulation.CreateDefault();
            c.AutoPlay = false;
            c.OnModeChanged = m => modes.Add(m);
            c.OnCompleted = e => completed.Add(e);
        });
        var (host, card) = pair;

        Assert.Equal(1, card.BuildCount);
        Assert.Equal(TldrMode.Full, card.CurrentMode);
        Assert.Equal(TldrTogglePhase.Idle, card.Phase);
        double fullHeight = card.BodyNaturalHeight;
        Assert.True(fullHeight > 120.0);

        // Click Summary tab via arc-tldr-toggle-modes.Children[1]
        var modeContainer = host.FindBySlot("arc-tldr-toggle-modes");
        Assert.NotNull(modeContainer);
        host.Click(modeContainer!.Children[1]);

        Assert.Equal(TldrMode.Summary, card.CurrentMode);
        Assert.Equal(TldrTogglePhase.Thinking, card.Phase);
        Assert.Equal(1, card.RequestCount);
        Assert.Single(modes);
        Assert.Equal(TldrMode.Summary, modes[0]);
        Assert.True(card.HasActiveLoop);

        // Advance through 0.70s think pause + streaming + height morph settle (180+ frames)
        for (int i = 0; i < 180; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Single(completed);
        Assert.Equal(TldrMode.Summary, completed[0].Mode);
        Assert.Equal(2, completed[0].Length);
        Assert.True(completed[0].Words > 20);
        Assert.False(string.IsNullOrWhiteSpace(card.SummaryText));
        Assert.Equal(1, card.CachedCount);
        Assert.True(card.BodyNaturalHeight < fullHeight);
        Assert.False(string.IsNullOrEmpty(card.ReductionText));
        Assert.Contains("%", card.ReductionText);

        // Switch back to Full and then back to Summary -> instant cache hit, RequestCount stays 1!
        card.SetMode(TldrMode.Full);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(TldrMode.Full, card.CurrentMode);

        card.SetMode(TldrMode.Summary);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Equal(1, card.RequestCount);

        // STRICT ZERO PER-FRAME DOM REBUILDS & ZERO IDLE TIMERS WHEN SETTLED
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveLoop);
    }

    // ---- 3. Key Points Checklist, Jump to Source Paragraph & Highlight Fade ----

    [Fact]
    public void KeyPoints_Checklist_JumpToParagraph_And_HighlightFade()
    {
        string? jumpedId = null;
        using var pair = MountToggle(setup: c =>
        {
            c.Simulation = TldrToggleSimulation.CreateDefault();
            c.AutoPlay = false;
            c.OnJumpToParagraph = id => jumpedId = id;
        });
        var (host, card) = pair;

        card.SetMode(TldrMode.KeyPoints);
        Assert.Equal(TldrTogglePhase.Thinking, card.Phase);

        for (int i = 0; i < 180; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Equal(4, card.PointRows.Count);
        foreach (var row in card.PointRows)
        {
            Assert.True(row.IsDone);
            Assert.True(row.IsLinked);
            Assert.NotNull(row.SourceId);
        }

        // Jump to the first point's source paragraph
        string targetId = card.PointRows[0].SourceId!;
        card.JumpTo(targetId);

        Assert.Equal(targetId, jumpedId);
        Assert.Equal(TldrMode.Full, card.CurrentMode);
        Assert.Equal(targetId, card.HighlightedParagraphId);

        // Advance into hold window (fade-in 160ms) -> highlight opacity reaches ~1.0
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.True(card.HighlightOpacity > 0.85);

        // Advance past hold (1400ms) + fade-out (600ms) -> highlight clears cleanly
        for (int i = 0; i < 150; i++) host.AdvanceClock(16);
        Assert.Null(card.HighlightedParagraphId);
        Assert.Equal(0.0, card.HighlightOpacity, 3);
        Assert.Equal(1, card.BuildCount);
        Assert.False(card.HasActiveLoop);
    }

    // ---- 4. Length 1..5 Slider, Stop, Regenerate, Failure Recovery & Copy Morph ----

    [Fact]
    public void LengthChange_Stop_Regenerate_FailureRecovery_And_CopyMorph()
    {
        var lengths = new List<int>();
        string? copiedText = null;

        using var pair = MountToggle(setup: c =>
        {
            c.Simulation = TldrToggleSimulation.CreateDefault();
            c.AutoPlay = false;
            c.OnLengthChanged = l => lengths.Add(l);
            c.OnCopy = txt => copiedText = txt;
        });
        var (host, card) = pair;

        // Start summary at length 2, stop during Thinking -> StoppedEarly note
        card.SetMode(TldrMode.Summary);
        host.AdvanceClock(160);
        Assert.Equal(TldrTogglePhase.Thinking, card.Phase);
        card.Stop();
        Assert.Equal(TldrTogglePhase.Stopped, card.Phase);
        Assert.Equal("Stopped", card.StatusText);

        // Change length to 4 -> triggers new run for (Summary, 4)
        card.SetLength(4);
        Assert.Single(lengths);
        Assert.Equal(4, lengths[0]);
        for (int i = 0; i < 180; i++) host.AdvanceClock(16);
        Assert.Equal(TldrTogglePhase.Done, card.Phase);

        // Copy -> Check morph + 1.6s hold + return to 0
        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        card.CopyCurrent();
        Assert.Equal(copiedText, clipboard.Text);
        Assert.NotNull(copiedText);
        Assert.True(card.IsCopied);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(card.CopyMorphProgress > 0.6);

        for (int i = 0; i < 140; i++) host.AdvanceClock(16);
        Assert.False(card.IsCopied);
        Assert.True(card.CopyMorphProgress < 0.05);

        // Force failure -> alert shown, then Regenerate recovers cleanly
        card.ForceNextFail = true;
        card.Regenerate();
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(TldrTogglePhase.Failed, card.Phase);
        Assert.Equal("Failed", card.StatusText);

        card.Regenerate();
        for (int i = 0; i < 180; i++) host.AdvanceClock(16);
        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Equal(1, card.BuildCount);
    }

    // ---- 5. Custom Async TldrSummarizer & Cancellation ----

    [Fact]
    public async Task CustomAsyncSummarizer_Streams_And_Caches()
    {
        static async IAsyncEnumerable<TldrStreamEvent> CustomStream(TldrRequest req)
        {
            await Task.Yield();
            req.CancellationToken.ThrowIfCancellationRequested();
            yield return TldrStreamEvent.OfText("Custom async ");
            await Task.Yield();
            req.CancellationToken.ThrowIfCancellationRequested();
            yield return TldrStreamEvent.OfText("summary result.");
        }

        using var pair = MountToggle(setup: c =>
        {
            c.Article = TldrToggleSimulation.CreateDefault().Article;
            c.Summarizer = CustomStream;
            c.AutoPlay = false;
        });
        var (host, card) = pair;

        card.SetMode(TldrMode.Summary);
        for (int i = 0; i < 40; i++)
        {
            await Task.Delay(5);
            host.AdvanceClock(16);
            if (card.Phase == TldrTogglePhase.Done) break;
        }

        Assert.Equal(TldrTogglePhase.Done, card.Phase);
        Assert.Equal("Custom async summary result.", card.SummaryText);
        Assert.Equal(1, card.CachedCount);
        Assert.Equal(1, card.BuildCount);
    }

    // ---- 6. AutoPlay, Responsive Breakpoints, Motion Compliance & Light/Dark Parity ----

    [Fact]
    public void AutoPlay_Breakpoints_MotionCompliance_And_LightDarkRender()
    {
        // AutoPlay opens Summary after 1.0s
        using (var pair = MountToggle(setup: c =>
        {
            c.Simulation = TldrToggleSimulation.CreateReleaseNote();
            c.AutoPlay = true;
        }))
        {
            var (host, card) = pair;
            Assert.Equal(TldrMode.Full, card.CurrentMode);
            for (int i = 0; i < 75; i++) host.AdvanceClock(16);
            Assert.Equal(TldrMode.Summary, card.CurrentMode);

            // Responsive breakpoints: Narrow (< 520px), Compact (< 440px)
            card.ContainerWidthOverride = 560;
            Assert.False(card.IsNarrow);
            Assert.False(card.IsCompact);

            card.ContainerWidthOverride = 480;
            Assert.True(card.IsNarrow);
            Assert.False(card.IsCompact);

            card.ContainerWidthOverride = 400;
            Assert.True(card.IsNarrow);
            Assert.True(card.IsCompact);
        }

        // Reduced & Off motion snap glide/height/copy immediately with zero errors
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var pair = MountToggle(level: level, appearance: ArcAppearance.Dark, setup: c =>
            {
                c.Simulation = TldrToggleSimulation.CreateDefault();
                c.AutoPlay = false;
            });
            var (host, card) = pair;
            card.SetMode(TldrMode.Summary);
            for (int i = 0; i < 160; i++) host.AdvanceClock(16);
            Assert.Equal(TldrTogglePhase.Done, card.Phase);
            Assert.Equal(card.BodyNaturalHeight, card.BodyDisplayedHeight, 2);
            card.CopyCurrent();
            Assert.Equal(1.0, card.CopyMorphProgress, 3);
            Assert.Equal(1, card.BuildCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 7. Unmount Disposes Active Timers & Cancels Active Runs ----

    [Fact]
    public void Unmount_DisposesLoop_WithZeroLeaks()
    {
        using var pair = MountToggle(setup: c =>
        {
            c.Simulation = TldrToggleSimulation.CreateDefault();
            c.AutoPlay = false;
        });
        var (host, card) = pair;

        card.SetMode(TldrMode.Summary);
        Assert.True(card.HasActiveLoop);

        host.Mount(new Div());
        Assert.False(card.HasActiveLoop);
    }

    // ---- 8. Initial Glide Pill Alignment & Narrow Track Sizing ----

    [Fact]
    public void ModeGlidePill_AlignsToMeasuredActiveButton_OnInitialMount_AndNarrowMode()
    {
        using var pair = MountToggle(width: 440f, height: 700f, setup: c =>
        {
            c.Simulation = TldrToggleSimulation.CreateDefault();
            c.AutoPlay = false;
        });
        var (host, card) = pair;

        var modeButtons = host.FindBySlot("arc-tldr-toggle-modes");
        Assert.NotNull(modeButtons);
        var modeTrack = modeButtons!.Parent!;
        var glideSurface = modeTrack.Children[0];
        var fullBtn = modeButtons.Children[0];
        var summaryBtn = modeButtons.Children[1];
        var pointsBtn = modeButtons.Children[2];

        // 1. On initial mount (Full, AutoPlay=false), pill must match real "Full" button width/X, not a stale 80px fallback
        Rect surfaceRect = glideSurface.GetBoundingClientRect();
        Rect fullRect = fullBtn.GetBoundingClientRect();
        Assert.True(card.ModeGlideEngine.HasTarget);
        Assert.InRange(card.ModeGlideEngine.CurrentX, fullRect.X - surfaceRect.X - 0.5, fullRect.X - surfaceRect.X + 0.5);
        Assert.InRange(card.ModeGlideEngine.CurrentWidth, fullRect.Width - 0.5, fullRect.Width + 0.5);
        Assert.True(card.ModeGlideEngine.CurrentX + card.ModeGlideEngine.CurrentWidth <= summaryBtn.GetBoundingClientRect().X - surfaceRect.X + 0.5);

        // 2. In narrow mode (< 520px), modeTrack must hug the 3 mode buttons instead of stretching full card width
        Assert.True(card.IsNarrow);
        Rect trackRect = modeTrack.GetBoundingClientRect();
        Rect buttonsRect = modeButtons.GetBoundingClientRect();
        Assert.InRange(trackRect.Width, buttonsRect.Width + 6f, buttonsRect.Width + 12f);

        // 3. Switching to Summary and KeyPoints tracks each button's exact measured bounds
        card.SetMode(TldrMode.Summary);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Rect summaryRect = summaryBtn.GetBoundingClientRect();
        Assert.InRange(card.ModeGlideEngine.CurrentX, summaryRect.X - surfaceRect.X - 0.5, summaryRect.X - surfaceRect.X + 0.5);
        Assert.InRange(card.ModeGlideEngine.CurrentWidth, summaryRect.Width - 0.5, summaryRect.Width + 0.5);

        card.SetMode(TldrMode.KeyPoints);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Rect pointsRect = pointsBtn.GetBoundingClientRect();
        Assert.InRange(card.ModeGlideEngine.CurrentX, pointsRect.X - surfaceRect.X - 0.5, pointsRect.X - surfaceRect.X + 0.5);
        Assert.InRange(card.ModeGlideEngine.CurrentWidth, pointsRect.Width - 0.5, pointsRect.Width + 0.5);

        Assert.Equal(1, card.BuildCount);
        Assert.Empty(host.Diagnostics);
    }
}
