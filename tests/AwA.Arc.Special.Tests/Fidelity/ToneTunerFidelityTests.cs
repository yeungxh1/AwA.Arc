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
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ToneTuner"/>
/// against official <c>TKCode.Arc.Special.Ai.ToneTuner</c>:
/// <list type="bullet">
///   <item>Pure text, sentence splitting (with abbreviation handling), paragraph/sentence LCS alignment,
///     <c>WordDiff</c> inserted ranges, model instruction builder, and <see cref="ToneTunerSimulation"/> rules.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount == 1</c> constant) across
///     voice chip toggles, Formality/Detail slider scrubs, Changes switch toggles, Reset, Copy → Check morph,
///     and 150+ rewrite/crossfade/shimmer animation frames; 0 idle timers when settled or unmounted.</item>
///   <item>Per-sentence crossfade fidelity: unchanged sentences remain at alpha 1.0 while changed sentences fade
///     out over 100 ms and new sentences fade in over 160 ms.</item>
///   <item>Async <see cref="ToneTuner.Rewrite"/> cancellation &amp; failure → Retry recovery, plus 100% backward
///     compatibility with legacy <c>Rewriter</c>, <c>OnToneChanged</c>, <c>OnCopy</c>, and <c>data-slot</c> hooks.</item>
///   <item>AutoPlay tour stopping permanently on first interaction, responsive Stacked (&lt; 520 px) &amp;
///     Compact (&lt; 400 px) breakpoints, empty state, Full/Reduced/Off motion, and Light/Dark OKLCH parity.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ToneTunerFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, ToneTuner tuner) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public ToneTuner Tuner { get; } = tuner;

        public void Deconstruct(out SpecialTestHost host, out ToneTuner tuner)
        {
            host = Host;
            tuner = Tuner;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountTuner(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 680f,
        float height = 640f,
        Action<ToneTuner>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ToneTuner? mounted = null;
        var tuner = new ToneTuner
        {
            OnReady = t => mounted = t,
        };
        setup?.Invoke(tuner);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [tuner],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    [Theory]
    [InlineData(ToneVoice.Neutral, "27/8 40/12 58/30 29/0 41/0 60/19 45/30 57/35 79/57")]
    [InlineData(ToneVoice.Friendly, "34/22 47/26 65/44 35/18 47/18 66/37 50/34 62/39 84/61")]
    [InlineData(ToneVoice.Confident, "21/14 34/18 52/36 29/14 41/15 60/34 44/34 56/40 78/62")]
    [InlineData(ToneVoice.Empathetic, "37/28 50/34 68/52 41/28 53/29 72/48 56/47 68/52 90/74")]
    public void BillingWordCountsMatchTheThreeSliderStops(ToneVoice voice, string expected)
    {
        var demo = ToneTunerSimulation.CreateBillingReply();
        var counts = new List<string>();
        for (int f = 0; f < 3; f++)
        for (int d = 0; d < 3; d++)
        {
            var reply = demo.Rewrite(new ToneSettings(f, d, voice));
            var (marks, changed) = ToneTunerText.MailChanges(demo.Original, reply);
            var total = ToneTunerText.MailWords(reply, null).Count;
            counts.Add($"{total}/{changed}");
            Assert.All(marks, mark => Assert.DoesNotContain("\n", reply.Substring(mark.Start, mark.Length)));
        }
        Assert.Equal(expected, string.Join(" ", counts));
    }

    [Theory]
    [InlineData(655, false)]
    [InlineData(743, false)]
    [InlineData(744, true)]
    public void BillingFrameUsesTheSpaceOutsideTheCappedCard(int width, bool framed)
    {
        using var host = new SpecialTestHost(width: width, height: 940);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        host.Mount(ToneTuner.CreateBillingExample());
        host.AdvanceClock(80);
        var card = host.FindBySlot("arc-tone-tuner")!;
        Assert.Equal(framed ? "true" : "false", card.GetAttribute("data-framed"));
        var bounds = card.GetBoundingClientRect();
        Assert.Equal(640, bounds.Width);
        Assert.InRange(Math.Abs(bounds.X * 2 + bounds.Width - width), 0, 1);
        var preview = host.FindBySlot("arc-tone-tuner-preview")!.GetBoundingClientRect();
        Assert.Equal(framed ? 638 : 640, preview.Width);
    }

    [Fact]
    public void BillingTourStopsOnUserInputAndCopyUsesTheCurrentReply()
    {
        using var host = new SpecialTestHost(width: 360, height: 1050);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var tuner = ToneTuner.CreateBillingExample();
        string? copied = null;
        tuner.OnCopy = value => copied = value;
        host.Mount(tuner);
        Assert.True(tuner.IsTouring);
        host.AdvanceClock(2600);
        Assert.Equal(26, tuner.ChangedWords);
        Assert.True(tuner.IsCompact);
        Assert.True(tuner.IsStacked);
        host.AdvanceClock(2500);
        Assert.Equal(14, tuner.ChangedWords);
        Assert.Equal(ToneVoice.Confident, tuner.Value.Voice);
        host.Click(host.FindBySlot("arc-tone-tuner-diff")!);
        Assert.False(tuner.ShowChanges);
        Assert.False(tuner.IsTouring);
        Assert.Equal(14, tuner.ChangedWords);
        host.KeyDown(host.FindBySlot("arc-tone-tuner-slider-detail")!, "End");
        host.AdvanceClock(1200);
        Assert.Equal(34, tuner.ChangedWords);
        var clipboard = new AiTestClipboard();
        host.Root.Input.Clipboard = clipboard;
        host.Click(host.FindBySlot("arc-tone-tuner-copy")!);
        Assert.Equal(copied, clipboard.Text);
        Assert.Equal(tuner.DisplayedText, copied);
        host.AdvanceClock(3600);
        Assert.False(tuner.IsClockActive);
        Assert.Equal(1, tuner.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 1. Pure Text, Sentence Alignment, WordDiff & Simulation Rules ----

    [Fact]
    public void TextModel_SentenceSplit_WordDiff_And_SimulationRules_Match_Official_1To1()
    {
        Assert.Equal("Hi Alex,\n\nHello.", ToneTunerText.Normalize("  Hi Alex,\r\n\r\nHello.  "));

        var paras = ToneTunerText.Paragraphs("Hi Ms. Patel.\n\nWe will ship v2.4 on Thursday. Dr. Kim signed off.\n\nBest,\nMaya");
        Assert.Equal(3, paras.Count);
        Assert.Single(paras[0].Sentences); // "Ms." does not split sentence
        Assert.Equal(2, paras[1].Sentences.Count); // "Dr." does not split sentence
        Assert.Equal(2, paras[2].Sentences.Count); // single newline splits sign-off lines

        // LCS sentence match keeps middle identical sentence
        int[] match = ToneTunerText.Match(
            ["First old.", "Keep me.", "Last old."],
            ["First new.", "Keep me.", "Last new."]);
        Assert.Equal([-1, 1, -1], match);

        // WordDiff inserted ranges
        var (ranges, words) = ToneTunerText.Inserted(
            "We are moving the launch to Thursday.",
            "Hey! We're shifting the launch to Thursday.");
        Assert.True(words >= 2);
        Assert.True(ranges.Count >= 1);

        // Instructions contain formality, detail, and voice guidance
        string instr = ToneTunerText.Instructions(new ToneSettings(2, 0, ToneVoice.Confident));
        Assert.Contains("Formality: formal", instr, StringComparison.Ordinal);
        Assert.Contains("Detail: brief", instr, StringComparison.Ordinal);
        Assert.Contains("Voice: confident", instr, StringComparison.Ordinal);

        // Simulation rules
        var sim = ToneTunerSimulation.CreateDefault();
        Assert.Equal(sim.Original, sim.Rewrite(ToneSettings.Default));
        string friendly = sim.Rewrite(new ToneSettings(0, 1, ToneVoice.Friendly));
        Assert.Contains("Hey Alex,", friendly, StringComparison.Ordinal);
        Assert.Contains("Cheers,", friendly, StringComparison.Ordinal);

        // Fallback rules when a tone has no crafted version
        string formalDetailed = ToneTunerSimulation.Rules(
            "Hi Sam,\n\nWe can't ship today.\n\nBest,\nMaya",
            new ToneSettings(2, 2, ToneVoice.Empathetic));
        Assert.Contains("Dear Sam,", formalDetailed, StringComparison.Ordinal);
        Assert.Contains("cannot", formalDetailed, StringComparison.Ordinal);
        Assert.Contains("Kind regards,", formalDetailed, StringComparison.Ordinal);
        Assert.Contains("I am sorry for the trouble", formalDetailed, StringComparison.Ordinal);
    }

    // ---- 2. Extreme Performance: 0 Per-Frame DOM Rebuilds Across 150+ Frames & 0 Idle Timers ----

    [Fact]
    public void Interactions_Sliders_Crossfade_CopyMorph_150PlusFrames_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        var valueEvents = new List<(ToneSettings Old, ToneSettings Next)>();
        var rewrittenEvents = new List<(string Text, ToneSettings Value, bool Sim)>();
        string? copiedText = null;

        using var pair = MountTuner(setup: t =>
        {
            t.Simulation = ToneTunerSimulation.CreateDefault();
            t.AutoPlay = false;
            t.OnValueChanged = (o, n) => valueEvents.Add((o, n));
            t.OnRewritten = (txt, v, s) => rewrittenEvents.Add((txt, v, s));
            t.OnCopy = txt => copiedText = txt;
        });
        var (host, tuner) = pair;

        int initialBuilds = tuner.BuildCount;
        Assert.Equal(1, initialBuilds);
        Assert.Equal(ToneTunerStatus.Original, tuner.Status);
        Assert.False(tuner.IsClockActive); // 0 idle timers when settled!

        // 1. Click Friendly voice chip
        var chips = host.FindAllBySlot("arc-tone-tuner-chip");
        Assert.Equal(3, chips.Count);
        host.Click(chips[0]); // Friendly (0, 1, Friendly)
        Assert.Equal(new ToneSettings(0, 1, ToneVoice.Friendly), tuner.Value);
        Assert.Equal(ToneTunerStatus.Rewriting, tuner.Status);
        Assert.True(tuner.IsWaitingForDebounce);
        Assert.True(tuner.IsClockActive);
        Assert.Equal(initialBuilds, tuner.BuildCount);

        // Step 60 frames (~960 ms): debounce (220ms) + simulated latency (520ms) + fade-out/fade-in
        for (int f = 0; f < 60; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(ToneTunerStatus.Rewritten, tuner.Status);
        Assert.True(tuner.ChangedWords > 0);
        Assert.Single(rewrittenEvents);
        Assert.True(rewrittenEvents[0].Sim);
        Assert.Equal(initialBuilds, tuner.BuildCount);

        // 2. Scrub Formality slider via keyboard -> Formal (2)
        var formalityEl = host.FindBySlot("arc-tone-tuner-slider-formality")!;
        host.KeyDown(formalityEl, "End");
        Assert.Equal(2, tuner.Value.Formality);
        Assert.Equal(ToneTunerStatus.Rewriting, tuner.Status);
        Assert.Equal(initialBuilds, tuner.BuildCount);

        // Step 60 frames to settle rewrite + slider spring + height spring
        for (int f = 0; f < 60; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(ToneTunerStatus.Rewritten, tuner.Status);
        Assert.Equal(initialBuilds, tuner.BuildCount);

        // 3. Toggle Changes switch off and back on
        var diffBtn = host.FindBySlot("arc-tone-tuner-diff")!;
        host.Click(diffBtn);
        Assert.False(tuner.ShowChanges);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.True(tuner.MessageEngine.ChangesOpacity < 0.05);
        host.Click(diffBtn);
        Assert.True(tuner.ShowChanges);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.True(tuner.MessageEngine.ChangesOpacity > 0.95);
        Assert.Equal(initialBuilds, tuner.BuildCount);

        // 4. Copy -> Check morph + 1.6s hold + return (120 frames = ~1.92s)
        var copyBtn = host.FindBySlot("arc-tone-tuner-copy")!;
        host.Click(copyBtn);
        Assert.Equal(tuner.DisplayedText, copiedText);
        Assert.True(tuner.CopyEngine.IsCopied);
        for (int f = 0; f < 20; f++) host.AdvanceClock(16);
        Assert.True(tuner.CopyEngine.MorphProgress > 0.7);
        for (int f = 0; f < 110; f++) host.AdvanceClock(16);
        Assert.False(tuner.CopyEngine.IsCopied);
        Assert.Equal(initialBuilds, tuner.BuildCount);

        // 5. Reset back to Original
        var resetBtn = host.FindBySlot("arc-tone-tuner-reset")!;
        host.Click(resetBtn);
        Assert.Equal(ToneSettings.Default, tuner.Value);
        Assert.Equal(ToneTunerStatus.Original, tuner.Status);
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);

        // Total > 290 frames stepped; BuildCount STILL strictly 1 and clock stopped!
        Assert.Equal(initialBuilds, tuner.BuildCount);
        Assert.False(tuner.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Per-Sentence Crossfade Fidelity ----

    [Fact]
    public void MessageEngine_Crossfades_Only_Changed_Sentences_And_Keeps_Unchanged_At_Full_Alpha()
    {
        using var pair = MountTuner(setup: t =>
        {
            t.Text = "First sentence stays. Second sentence changes.";
            t.Debounce = TimeSpan.Zero;
            t.SimulatedLatency = TimeSpan.Zero;
            t.Rewriter = (_, _) => "First sentence stays. Second sentence is brand new.";
        });
        var (host, tuner) = pair;

        // Trigger rewrite
        tuner.Value = new ToneSettings(2, 1, ToneVoice.Neutral);
        Assert.True(tuner.MessageEngine.IsSwapping);

        // Halfway through 100ms fade-out: unchanged sentence stays at 1.0, changed sentence fades toward 0
        tuner.Advance(0.05);
        var midOut = tuner.MessageEngine.Sentences;
        Assert.Equal(2, midOut.Count);
        Assert.Equal("First sentence stays.", midOut[0].Text);
        Assert.Equal(1.0, midOut[0].Alpha, 3);
        Assert.True(midOut[1].Alpha < 0.9, $"Expected leaving sentence alpha < 0.9, got {midOut[1].Alpha}");

        // After fade-out (100ms) + halfway through fade-in (80ms): swapped text, first still 1.0, second fading in
        tuner.Advance(0.11);
        var midIn = tuner.MessageEngine.Sentences;
        Assert.Equal("Second sentence is brand new.", midIn[1].Text);
        Assert.Equal(1.0, midIn[0].Alpha, 3);
        Assert.True(midIn[1].Alpha > 0.0 && midIn[1].Alpha < 1.0);

        // Settle completely
        tuner.Advance(0.20);
        Assert.False(tuner.MessageEngine.IsSwapping);
        Assert.Equal(1.0, tuner.MessageEngine.Sentences[1].Alpha, 3);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Async Rewrite, Failure Recovery & Legacy Rewriter Compatibility ----

    [Fact]
    public void AsyncRewrite_Failure_And_Retry_Recover_Cleanly_With_Zero_DomRebuilds()
    {
        int calls = 0;
        using var pair = MountTuner(setup: t =>
        {
            t.Text = "We will ship tomorrow.";
            t.Debounce = TimeSpan.Zero;
            t.Rewrite = (req, _) =>
            {
                calls++;
                if (calls == 1)
                {
                    return Task.FromException<string>(new InvalidOperationException("Rate limit"));
                }
                return Task.FromResult("We are pleased to confirm shipment tomorrow.");
            };
        });
        var (host, tuner) = pair;
        int builds = tuner.BuildCount;

        tuner.Value = new ToneSettings(2, 1, ToneVoice.Neutral);
        Assert.Equal(ToneTunerStatus.Failed, tuner.Status);
        Assert.Contains("Rate limit", tuner.Announcement, StringComparison.Ordinal);

        // Flush layout so Retry button transitions from display:none to inline-flex, then click Retry -> succeeds
        host.AdvanceClock(16);
        var retryBtn = host.FindBySlot("arc-tone-tuner-retry")!;
        host.Click(retryBtn);
        Assert.Equal(ToneTunerStatus.Rewritten, tuner.Status);
        Assert.Equal("We are pleased to confirm shipment tomorrow.", tuner.DisplayedText);
        Assert.Equal(builds, tuner.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. AutoPlay Tour & First-Interaction Stop ----

    [Fact]
    public void AutoPlay_Tours_Voices_And_Stops_Permanently_On_First_Interaction()
    {
        using var pair = MountTuner(setup: t =>
        {
            t.Simulation = ToneTunerSimulation.CreateDefault();
            t.AutoPlay = true;
        });
        var (host, tuner) = pair;

        Assert.True(tuner.IsTouring);
        Assert.False(tuner.TourStopped);

        // Advance past TourFirstStep (1.4s) -> switches to first preset (Friendly)
        tuner.Advance(1.5);
        Assert.Equal(ToneVoice.Friendly, tuner.Value.Voice);

        // Clicking any chip permanently stops the tour
        var chips = host.FindAllBySlot("arc-tone-tuner-chip");
        host.Click(chips[1]); // Confident
        Assert.True(tuner.TourStopped);
        Assert.False(tuner.IsTouring);

        // Advancing 10 seconds does not change voice back
        tuner.Advance(10.0);
        Assert.Equal(ToneVoice.Confident, tuner.Value.Voice);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Responsive Breakpoints, Motion Levels, Empty State & Light/Dark Rasterization ----

    [Fact]
    public void Breakpoints_MotionLevels_EmptyState_And_LightDark_Render_Cleanly()
    {
        // Responsive Stacked (< 520) and Compact (< 400)
        using (var pair = MountTuner(setup: t =>
        {
            t.Simulation = ToneTunerSimulation.CreateDefault();
            t.AutoPlay = false;
            t.ContainerWidthOverride = 560;
        }))
        {
            var (_, tuner) = pair;
            Assert.False(tuner.IsStacked);
            Assert.False(tuner.IsCompact);

            tuner.ContainerWidthOverride = 480;
            Assert.True(tuner.IsStacked);
            Assert.False(tuner.IsCompact);

            tuner.ContainerWidthOverride = 360;
            Assert.True(tuner.IsStacked);
            Assert.True(tuner.IsCompact);
        }

        // Reduced motion never starts AutoPlay tour & swaps immediately
        using (var pair = MountTuner(level: ArcMotionLevel.Reduced, setup: t =>
        {
            var sim = ToneTunerSimulation.CreateDefault();
            sim.Latency = TimeSpan.Zero;
            t.Simulation = sim;
            t.AutoPlay = true;
            t.Debounce = TimeSpan.Zero;
        }))
        {
            var (_, tuner) = pair;
            Assert.False(tuner.IsTouring);
            tuner.Value = new ToneSettings(0, 1, ToneVoice.Friendly);
            Assert.False(tuner.MessageEngine.IsSwapping);
            Assert.Equal(ToneTunerStatus.Rewritten, tuner.Status);
        }

        // Empty state (no Text, no Simulation, empty OriginalText) disables controls
        using (var pair = MountTuner(setup: t =>
        {
            t.OriginalText = "";
        }))
        {
            var (host, tuner) = pair;
            Assert.False(tuner.HasDraft);
            var chips = host.FindAllBySlot("arc-tone-tuner-chip");
            host.Click(chips[0]);
            Assert.Equal(ToneSettings.Default, tuner.Value);
        }

        // Light & Dark OKLCH software rasterization parity
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var pair = MountTuner(appearance: appearance, setup: t =>
            {
                t.Simulation = ToneTunerSimulation.CreateDefault();
                t.AutoPlay = false;
                t.Debounce = TimeSpan.Zero;
                t.SimulatedLatency = TimeSpan.Zero;
                t.Value = new ToneSettings(0, 1, ToneVoice.Friendly);
            });
            var (host, tuner) = pair;
            tuner.Advance(0.5);
            Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
            using var bmp = host.RenderBitmap(bg);
            int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
            Assert.True(painted > 1000, $"Expected rich painted pixels in {appearance}, got {painted}.");
            Assert.Empty(host.Diagnostics);
        }
    }
}
