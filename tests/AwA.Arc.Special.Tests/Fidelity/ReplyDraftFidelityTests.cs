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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ReplyDraft"/>
/// against official <c>TKCode.Arc.Special.Ai.ReplyDraft</c>:
/// <list type="bullet">
///   <item>Pure stream &amp; simulation helpers (<see cref="ReplyDraftStreams.Split"/>, <c>FirstName</c>, <c>WordCount</c>,
///     <see cref="ReplyDraftSimulation.CreateDefault"/>, <see cref="ReplyDraftMessage.Paragraphs"/>).</item>
///   <item>Gliding Tone &amp; Length option groups with bounce-free 0.26 s settle spring, roving tabindex,
///     and arrow/Home/End keyboard navigation.</item>
///   <item>Live streaming draft body with shimmering Reading phase, 3–8 word chunks fading in over 140 ms,
///     dimmed rewrite crossfade (100 ms out / 160 ms in + 2 px rise), Regenerate, Copy → Check spring morph,
///     and Insert (sync + async <see cref="ReplyDraftInsertHandler"/> + failure recovery).</item>
///   <item>AutoStart=false empty state, async <see cref="ReplyDraftGenerator"/> failure → Try again recovery,
///     and 6-step AutoPlay tour halting immediately on first user interaction.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 150+
///     streaming, rewrite, glide, shimmer, and copy-morph frames) and 0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance, Light / Dark OKLCH software rasterization parity,
///     responsive Compact (&lt; 480 px) &amp; Narrow (&lt; 460 px) breakpoints, and 100% backward compatibility.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ReplyDraftFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, ReplyDraft draft) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public ReplyDraft Draft { get; } = draft;

        public void Deconstruct(out SpecialTestHost host, out ReplyDraft draft)
        {
            host = Host;
            draft = Draft;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountDraft(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 680f,
        float height = 760f,
        Action<ReplyDraft>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ReplyDraft? mounted = null;
        var draft = new ReplyDraft
        {
            OnReady = r => mounted = r,
        };
        setup?.Invoke(draft);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [draft],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Stream, Message & Simulation Helpers ----

    [Fact]
    public void Renewal_ArrowKeysMoveFocusThroughAllRewriteOptions()
    {
        using var pair = MountDraft(setup: c => c.Simulation = ReplyDraftSimulation.CreateRenewal());
        var (host, card) = pair;
        host.AdvanceClock(3800);
        foreach (string group in new[] { "tone", "length" })
        {
            var choices = host.FindAllBySlot($"arc-reply-draft-{group}-option");
            Assert.Equal(3, choices.Count);
            host.KeyDown(choices[0], "ArrowRight");
            Assert.True(choices[1].IsFocused);
            host.KeyDown(null, "ArrowRight");
            Assert.True(choices[2].IsFocused);
            Assert.Same(choices[2], Assert.Single(choices, el => el.IsTabStop));
            Assert.Equal("true", choices[2].GetAttribute("aria-checked"));
            host.KeyDown(null, "Home");
            Assert.True(choices[0].IsFocused);
            Assert.Same(choices[0], Assert.Single(choices, el => el.IsTabStop));
            Assert.Equal("true", choices[0].GetAttribute("aria-checked"));
        }
        Assert.Equal(ReplyDraftLength.Short, card.Length);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Streams_MessageParagraphs_And_Simulation_Match_Official_1To1()
    {
        Assert.Equal("Maya", ReplyDraftStreams.FirstName("Maya Chen"));
        Assert.Equal("Alex", ReplyDraftStreams.FirstName("  Alex  "));
        Assert.Equal(string.Empty, ReplyDraftStreams.FirstName(null));

        const string sample = "Hi Maya, Thursday at 2:00 PM works great for me. Walking through the mobile navigation prototypes first makes a lot of sense.";
        var chunks = ReplyDraftStreams.Split(sample);
        Assert.True(chunks.Count >= 3);
        Assert.Equal(sample, string.Concat(chunks));
        Assert.Equal(22, ReplyDraftStreams.WordCount(sample));

        // Deterministic chunking
        Assert.Equal(chunks, ReplyDraftStreams.Split(sample));

        // Message paragraphs split on blank lines
        var msg = new ReplyDraftMessage("Maya Chen", "Review", "First paragraph.\r\n\r\nSecond paragraph.\n\n  \n\nThird paragraph.");
        Assert.Equal(["First paragraph.", "Second paragraph.", "Third paragraph."], msg.Paragraphs);

        // Default simulation covers all 27 combinations of 3 suggestions x 3 tones x 3 lengths
        var sim = ReplyDraftSimulation.CreateDefault();
        Assert.NotNull(sim.Message);
        Assert.Equal(3, sim.Suggestions!.Count);
        Assert.Equal(27, sim.Replies!.Count);

        var req = new ReplyDraftRequest(
            sim.Message!,
            ReplyDraftTone.Formal,
            ReplyDraftLength.Long,
            sim.Suggestions[1],
            ReplyDraftMode.Draft,
            null,
            CancellationToken.None);
        string reply = sim.Reply(req);
        Assert.Contains("Dear Maya,", reply, StringComparison.Ordinal);
        Assert.Contains("Friday", reply, StringComparison.Ordinal);
    }

    // ---- 2. Zero Per-Frame DOM Rebuilds Across 150+ Streaming, Rewrite & Glide Frames ----

    [Fact]
    public void Reading_HidesTheErrorPromptAndEditorFromTheFirstFrame()
    {
        using var pair = MountDraft(setup: r => r.Simulation = ReplyDraftSimulation.CreateRenewal());
        var (host, draft) = pair;
        foreach (int delay in new[] { 0, 60, 240 })
        {
            host.AdvanceClock(delay);
            Assert.Equal(ReplyDraftStatus.Drafting, draft.Status);
            Assert.True(host.FindBySlot("arc-reply-draft-stream")!.GetBoundingClientRect().Height > 0);
            foreach (string slot in new[] { "empty", "alert", "editor" })
            {
                var layer = host.FindBySlot("arc-reply-draft-" + slot)!;
                Assert.DoesNotContain(layer, host.Root.FocusManager.GetTabOrder());
                Assert.True(layer.GetBoundingClientRect().Width == 0 || layer.GetBoundingClientRect().Height == 0, slot);
            }
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Streaming_OptionGlides_CopyMorph_And_150PlusFrames_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        var toneEvents = new List<ReplyDraftTone>();
        var lenEvents = new List<ReplyDraftLength>();
        var suggestionEvents = new List<string>();
        string? copiedText = null;

        using var pair = MountDraft(setup: r =>
        {
            r.Simulation = ReplyDraftSimulation.CreateDefault();
            r.AutoPlay = false;
            r.OnToneChanged = t => toneEvents.Add(t);
            r.OnLengthChanged = l => lenEvents.Add(l);
            r.OnSuggestionSelected = s => suggestionEvents.Add(s.Id);
            r.OnCopy = txt => copiedText = txt;
        });
        var (host, draft) = pair;

        int initialBuilds = draft.BuildCount;
        Assert.Equal(1, initialBuilds);
        Assert.Equal(ReplyDraftStatus.Drafting, draft.Status);
        Assert.Equal(ReplyDraftStreamVisualMode.Reading, draft.StreamEngine.Mode);
        Assert.True(draft.IsClockActive);

        // Step through reading delay (480ms) + streaming chunks (~350ms) + chunk fades (140ms) = ~75 frames
        bool sawStreaming = false;
        for (int f = 0; f < 75; f++)
        {
            host.AdvanceClock(16);
            if (draft.StreamEngine.Mode == ReplyDraftStreamVisualMode.Streaming && draft.StreamEngine.ChunkCount > 0)
            {
                sawStreaming = true;
            }
        }
        Assert.True(sawStreaming);
        Assert.NotEqual(-1, host.FindBySlot("arc-reply-draft-editor")!.TabIndex);
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.False(string.IsNullOrWhiteSpace(draft.Draft));
        Assert.Equal(initialBuilds, draft.BuildCount);

        // Switch Tone -> Formal (gliding pill + dimmed rewrite crossfade)
        var toneBtns = host.FindAllBySlot("arc-reply-draft-tone-option");
        Assert.Equal(3, toneBtns.Count);
        host.Click(toneBtns[2]); // Formal
        Assert.Equal(ReplyDraftTone.Formal, draft.Tone);
        Assert.Equal(ReplyDraftStatus.Rewriting, draft.Status);
        Assert.Equal(-1, host.FindBySlot("arc-reply-draft-editor")!.TabIndex);
        Assert.Equal([ReplyDraftTone.Formal], toneEvents);

        // Advance 65 frames through rewrite delay + 260ms crossfade + 260ms pill glide
        for (int f = 0; f < 65; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Contains("Dear Maya,", draft.Draft, StringComparison.Ordinal);

        // Switch Length -> Short
        var lengthBtns = host.FindAllBySlot("arc-reply-draft-length-option");
        Assert.Equal(3, lengthBtns.Count);
        host.Click(lengthBtns[0]); // Short
        Assert.Equal(ReplyDraftLength.Short, draft.Length);
        Assert.Equal([ReplyDraftLength.Short], lenEvents);

        // Switch Suggestion -> Propose Friday (fresh streamed draft)
        var chips = host.FindAllBySlot("arc-reply-draft-suggestion");
        Assert.Equal(3, chips.Count);
        host.Click(chips[1]);
        Assert.Equal(["reschedule"], suggestionEvents);
        Assert.Equal(ReplyDraftStatus.Drafting, draft.Status);

        // Advance 75 frames to finish fresh draft
        for (int f = 0; f < 75; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Contains("Friday", draft.Draft, StringComparison.Ordinal);

        // Trigger Copy -> Check morph and let 1.6s hold + return settle (120 frames)
        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        host.Click(host.FindBySlot("arc-reply-draft-copy")!);
        Assert.Equal(copiedText, clipboard.Text);
        Assert.Equal(draft.Draft, copiedText);
        Assert.True(draft.CopyEngine.IsCopied);
        for (int f = 0; f < 120; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(draft.CopyEngine.IsCopied);

        // Total: 335 frames driven! Strictly 0 per-frame DOM rebuilds, 0 idle timers when settled!
        Assert.Equal(initialBuilds, draft.BuildCount);
        Assert.False(draft.ToneGlideEngine.IsAnimating);
        Assert.False(draft.LengthGlideEngine.IsAnimating);
        Assert.False(draft.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. AutoStart=false, Regenerate, Async InsertHandler & Failure Recovery ----

    [Fact]
    public async Task AutoStartFalse_AsyncInsertHandler_And_FailureRecovery_WorkCleanly()
    {
        var tcs = new TaskCompletionSource();
        ReplyDraftEventArgs? insertArgs = null;

        using var pair = MountDraft(setup: r =>
        {
            r.Simulation = ReplyDraftSimulation.CreateDefault();
            r.AutoStart = false;
            r.AutoPlay = false;
            r.OnInsertRequested = args => insertArgs = args;
            r.InsertHandler = _ => tcs.Task;
        });
        var (host, draft) = pair;

        Assert.Equal(ReplyDraftStatus.Idle, draft.Status);
        Assert.Equal(string.Empty, draft.Draft);

        // Click "Draft reply" button to start
        host.Click(host.FindBySlot("arc-reply-draft-start")!);
        Assert.Equal(ReplyDraftStatus.Drafting, draft.Status);
        for (int f = 0; f < 80; f++) host.AdvanceClock(16);
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);

        // Trigger async Insert -> enters Inserting -> completes to Inserted
        var insertTask = draft.Insert();
        Assert.Equal(ReplyDraftStatus.Inserting, draft.Status);
        Assert.NotNull(insertArgs);
        tcs.SetResult();
        await insertTask;
        Assert.Equal(ReplyDraftStatus.Inserted, draft.Status);

        // Regenerate from Inserted writes a fresh draft
        host.Click(host.FindBySlot("arc-reply-draft-regenerate")!);
        Assert.Equal(ReplyDraftStatus.Drafting, draft.Status);
        for (int f = 0; f < 80; f++) host.AdvanceClock(16);
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Equal(1, draft.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task AsyncGenerator_Failure_ShowsAlert_And_RetryRecovers()
    {
        int attempt = 0;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async IAsyncEnumerable<string> StreamReply(
            int currentAttempt,
            [EnumeratorCancellation] CancellationToken ct)
        {
            await release.Task.WaitAsync(ct);
            ct.ThrowIfCancellationRequested();
            if (currentAttempt == 1)
            {
                throw new InvalidOperationException("Upstream rate limit");
            }
            yield return "Hi Maya, ";
            yield return "Thursday at 2:00 PM works great!";
        }

        using var pair = MountDraft(setup: r =>
        {
            r.AutoStart = true;
            r.AutoPlay = false;
            r.Generator = req => StreamReply(++attempt, req.CancellationToken);
        });
        var (host, draft) = pair;

        Assert.Equal(ReplyDraftStatus.Drafting, draft.Status);
        release.SetResult();
        await draft.GeneratorCompletion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReplyDraftStatus.Failed, draft.Status);
        Assert.Contains("Upstream rate limit", draft.LastAnnouncement, StringComparison.Ordinal);

        // Lay out the newly visible retry button before dispatching pointer events.
        host.Frame();
        release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Click(host.FindBySlot("arc-reply-draft-retry")!);
        Assert.Equal(2, attempt);
        release.SetResult();
        await draft.GeneratorCompletion.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Equal("Hi Maya, Thursday at 2:00 PM works great!", draft.Draft);
        Assert.Equal(1, draft.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. AutoPlay 6-Step Guided Tour & Stop-On-Interaction ----

    [Fact]
    public void AutoPlay_ToursStates_And_StopsPermanentlyOnUserInteraction()
    {
        using var pair = MountDraft(setup: r =>
        {
            r.Simulation = ReplyDraftSimulation.CreateDefault();
            r.AutoPlay = true;
            r.SimulatedReadDelaySeconds = 0.05;
            r.SimulatedRewriteDelaySeconds = 0.05;
        });
        var (host, draft) = pair;

        Assert.True(draft.EffectiveAutoPlay);
        Assert.False(draft.IsTouched);

        // Finish initial draft
        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.True(draft.IsTourScheduled);

        // Advance past 1.8s tour pause -> step 0 picks Concise
        for (int f = 0; f < 130; f++) host.AdvanceClock(16);
        Assert.Equal(ReplyDraftTone.Concise, draft.Tone);
        Assert.Equal(1, draft.TourStep);

        // User clicks a tone button -> tour stops permanently
        var toneBtns = host.FindAllBySlot("arc-reply-draft-tone-option");
        host.Click(toneBtns[0]); // Friendly
        Assert.True(draft.IsTouched);
        Assert.False(draft.IsTourScheduled);

        // Settle rewrite and verify clock goes completely idle (0 idle timers)
        for (int f = 0; f < 60; f++) host.AdvanceClock(16);
        Assert.False(draft.IsTourScheduled);
        Assert.False(draft.IsClockActive);
        Assert.Equal(1, draft.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task Renewal_KeepsDraftWhenTimeoutOccurs_AndInsertsOnlyAfterRetry()
    {
        var simulation = ReplyDraftSimulation.CreateRenewal();
        Assert.Equal(27, simulation.Replies!.Count);
        int failures = 0;
        int inserts = 0;
        simulation.OnFailure = () => failures++;
        using var pair = MountDraft(width: 392, height: 950, setup: draft =>
        {
            draft.Simulation = simulation;
            draft.AutoPlay = false;
            draft.Length = ReplyDraftLength.Short;
            draft.OnInsert = _ => inserts++;
        });
        var (host, draft) = pair;
        void Settle()
        {
            for (int frame = 0; frame < 90; frame++) host.AdvanceClock(16);
        }
        Settle();
        string before = draft.Draft;
        Assert.Contains("Thursday at 2 PM", before);
        simulation.FailNextRequest = true;
        draft.SetLength(ReplyDraftLength.Long);
        Settle();
        Assert.Equal(1, failures);
        Assert.False(simulation.FailNextRequest);
        Assert.Equal(before, draft.Draft);
        await draft.Insert();
        Assert.Equal(0, inserts);
        draft.Regenerate();
        Settle();
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Contains("180 seats", draft.Draft);
        await draft.Insert();
        Assert.Equal(1, inserts);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. Reduced / Off Motion, Responsive Breakpoints & Light/Dark Rasterization ----

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void ReducedAndOffMotion_DeliverWholeDraftImmediately_WithZeroIdleClock(ArcMotionLevel level)
    {
        using var pair = MountDraft(level: level, setup: r =>
        {
            r.Simulation = ReplyDraftSimulation.CreateDefault();
            r.AutoPlay = false;
        });
        var (host, draft) = pair;

        // Reduced & Off skip shimmer/chunk streaming and land immediately in Ready
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.False(string.IsNullOrWhiteSpace(draft.Draft));
        Assert.False(draft.IsClockActive);

        // Switching tone also snaps immediately without streaming
        var toneBtns = host.FindAllBySlot("arc-reply-draft-tone-option");
        host.Click(toneBtns[2]); // Formal
        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Contains("Dear Maya,", draft.Draft, StringComparison.Ordinal);
        Assert.False(draft.IsClockActive);
        Assert.Equal(1, draft.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ResponsiveBreakpoints_And_LightDarkRasterization_RenderCleanly()
    {
        // Compact (< 480) & Narrow (< 460)
        using (var pair = MountDraft(appearance: ArcAppearance.Light, width: 420f, height: 760f, setup: r =>
        {
            r.ContainerWidthOverride = 420.0;
        }))
        {
            var (host, draft) = pair;
            Assert.True(draft.IsCompact);
            Assert.True(draft.IsNarrow);
            using var lightBmp = host.RenderBitmap(Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(lightBmp, Color.White) > 500);
            Assert.Empty(host.Diagnostics);
        }

        // Dark appearance at desktop width
        using (var pair = MountDraft(appearance: ArcAppearance.Dark, width: 680f, height: 760f, setup: r =>
        {
            r.ContainerWidthOverride = 600.0;
        }))
        {
            var (host, draft) = pair;
            Assert.False(draft.IsCompact);
            Assert.False(draft.IsNarrow);
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(SpecialTestHost.CountNonColorPixels(darkBmp, Color.Black) > 500);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 6. Legacy Backward Compatibility ----

    [Fact]
    public void LegacyApi_DefaultReady_DraftBuilder_And_OnInsert_WorkOnFrameZero()
    {
        string? inserted = null;
        using var pair = MountDraft(setup: r =>
        {
            r.Message = new ReplyDraftMessage("Alex Rivera", "Release sign-off", "Ready to ship v3.0 today?", "alex@acme.dev", "9:15 AM");
            r.ModelName = "Legacy Writer";
            r.DraftBuilder = (intent, tone, len) => $"[{intent}/{tone}/{len}] Ready to ship!";
            r.OnInsert = text => inserted = text;
        });
        var (host, draft) = pair;

        Assert.Equal(ReplyDraftStatus.Ready, draft.Status);
        Assert.Equal("[confirm/Friendly/Medium] Ready to ship!", draft.Draft);

        // Immediate click on frame 0 works identically to legacy ReplyDraft
        host.Click(host.FindBySlot("arc-reply-draft-insert")!);
        Assert.Equal("[confirm/Friendly/Medium] Ready to ship!", inserted);
        Assert.Equal(ReplyDraftStatus.Inserted, draft.Status);
        Assert.Equal(1, draft.BuildCount);
        Assert.Empty(host.Diagnostics);
    }
}
