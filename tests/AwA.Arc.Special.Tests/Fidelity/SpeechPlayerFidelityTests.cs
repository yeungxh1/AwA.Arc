using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance tests for <see cref="SpeechPlayer"/> against official
/// <c>TKCode.Arc.Special.Ai.SpeechPlayer</c>:
/// <list type="bullet">
/// <item>Pure text parsing, binary-search word lookup, clock formatting, and simulation timing estimation/fitting.</item>
/// <item>Synchronized word-by-word transcript highlight gliding, dimming, and click-any-word-to-seek.</item>
/// <item>Interactive waveform &amp; minimal track scrubber with hover timestamp preview, drag-once seek, and keyboard controls.</item>
/// <item>Play/pause/replay/retry/preparing, skip ±5 s, 0.75×–2× speed cycling, voice popover with cancellation &amp; caching.</item>
/// <item>Custom <see cref="ISpeechAudio"/> clock integration, feedback/copy actions, localization, narrow breakpoint, Card/Plain variants.</item>
/// <item>Light/Dark OKLCH rendering, Full/Reduced/Off motion compliance, 0 per-frame DOM rebuilds across 180+ frames, and 0 idle timers.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class SpeechPlayerFidelityTests
{
    private const string Reply = "One two three four.\n\nFive six seven eight nine ten.";

    private static readonly IReadOnlyList<SpeechVoice> s_voices =
    [
        new("ava", "Ava", "Warm and conversational"),
        new("leo", "Leo", "Calm, lower register"),
        new("maya", "Maya", "Bright and upbeat"),
        new("noah", "Noah", "Clear and steady"),
    ];

    private static SpeechSimulation Sample() => new()
    {
        Text = SpeechSimulation.DefaultSampleReply,
        AuthorName = "Atlas 3 Pro",
        Voices = s_voices,
    };

    /// <summary>Exact timings: word i from i to i + 0.5 seconds.</summary>
    private static IReadOnlyList<SpeechWordTiming> Evenly(int words) =>
        Enumerable.Range(0, words)
            .Select(i => new SpeechWordTiming(TimeSpan.FromSeconds(i), TimeSpan.FromSeconds(i + 0.5)))
            .ToList();

    private static (SpecialTestHost Host, SpeechPlayer Player) MountPlayer(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 680f,
        float height = 460f,
        Action<SpeechPlayer>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        SpeechPlayer? mounted = null;
        var player = new SpeechPlayer
        {
            SimulationDelay = TimeSpan.Zero,
            AutoPlay = false,
            ManualClock = true,
            Voices = s_voices,
            OnReady = p => mounted = p,
        };
        setup?.Invoke(player);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [player],
        });
        Assert.NotNull(mounted);
        return (host, mounted!);
    }

    private sealed class FakeAudio : ISpeechAudio
    {
        public TimeSpan Position { get; set; }
        public TimeSpan Duration { get; set; }
        public double Rate { get; set; } = 1.0;
        public bool Playing { get; private set; }
        public void Play() => Playing = true;
        public void Pause() => Playing = false;
        public void Seek(TimeSpan position) => Position = position;
    }

    // ---- 1. Pure Text, Clock & Simulation Timing Parity ----

    [Fact]
    public void Text_Splits_Into_Paragraphs_Words_Clocks_And_BinarySearches_WordAt()
    {
        var text = SpeechPlayerText.Parse("  Hello   world.\r\n\r\n\r\nSecond\nline here.  ");
        Assert.Equal(2, text.Paragraphs.Count);
        Assert.Equal("Hello   world.", text.Paragraphs[0].Text);
        Assert.Equal([new SpeechPlayerWord(0, 5), new SpeechPlayerWord(8, 6)], text.Paragraphs[0].Words);
        Assert.Equal(2, text.Paragraphs[1].WordOffset);
        Assert.Equal(["Hello", "world.", "Second", "line", "here."], text.Words);
        Assert.Empty(SpeechPlayerText.Parse("   ").Paragraphs);

        Assert.Equal("0:00", SpeechPlayerText.Clock(0));
        Assert.Equal("1:05", SpeechPlayerText.Clock(65.9));
        Assert.Equal("1:02:09", SpeechPlayerText.Clock(3729));
        Assert.Equal("-0:18", SpeechPlayerText.RemainingClock(4.0, 22.0));

        var timings = Evenly(3);
        Assert.Equal(-1, SpeechPlayerText.WordAt(timings, -0.1));
        Assert.Equal(0, SpeechPlayerText.WordAt(timings, 0.0));
        Assert.Equal(1, SpeechPlayerText.WordAt(timings, 1.7));
        Assert.Equal(2, SpeechPlayerText.WordAt(timings, 50.0));
    }

    [Fact]
    public async Task Simulation_Estimates_Fits_Fails_And_Cancels()
    {
        var timings = SpeechSimulation.EstimateTimings("Short words, then a considerably longer one.\n\nNext.");
        Assert.Equal(8, timings.Count);
        for (int i = 1; i < timings.Count; i++)
        {
            Assert.True(timings[i].Start >= timings[i - 1].End);
        }
        // Comma, sentence end, and paragraph break add progressively longer pauses; longer words take longer
        Assert.True(timings[2].Start - timings[1].End > TimeSpan.Zero);
        Assert.True(timings[7].Start - timings[6].End > timings[2].Start - timings[1].End);
        Assert.True(timings[5].End - timings[5].Start > timings[3].End - timings[3].Start);

        var slower = SpeechSimulation.EstimateTimings("Short words, then a considerably longer one.\n\nNext.", 85);
        Assert.Equal(timings[^1].End.TotalSeconds * 2.0, slower[^1].End.TotalSeconds, 5);

        var fitted = SpeechSimulation.FitTimings(timings, TimeSpan.FromSeconds(4));
        Assert.Equal(4.0, fitted[^1].End.TotalSeconds, 5);
        Assert.Equal(TimeSpan.Zero, fitted[0].Start);
        Assert.Empty(SpeechSimulation.FitTimings([], TimeSpan.FromSeconds(4)));

        var voice = new SpeechVoice("ava", "Ava");
        var audio = await SpeechSimulation.SynthesizeAsync(
            new SpeechRequest("One two", voice, CancellationToken.None),
            new SpeechSimulationOptions { Delay = TimeSpan.Zero });
        Assert.Null(audio.Audio);
        Assert.Equal(2, audio.Timings!.Count);

        await Assert.ThrowsAsync<InvalidOperationException>(() => SpeechSimulation.SynthesizeAsync(
            new SpeechRequest("One", voice, CancellationToken.None),
            new SpeechSimulationOptions { Delay = TimeSpan.Zero, Fail = true }));

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SpeechSimulation.SynthesizeAsync(
            new SpeechRequest("One", voice, cancelled.Token)));
    }

    // ---- 2. Simulation, Text Precedence & Empty Player Parity ----

    [Fact]
    public void Shows_Simulations_Reply_Author_And_ActionRow_And_Text_Replaces_Simulation()
    {
        using var host = new SpecialTestHost(width: 680f, height: 460f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        SpeechPlayer? player = null;
        host.Mount(new Div
        {
            Class = "p-4",
            Children =
            [
                new SpeechPlayer
                {
                    SimulationDelay = TimeSpan.Zero,
                    AutoPlay = false,
                    ManualClock = true,
                    Simulation = Sample(),
                    OnReady = p => player = p,
                },
            ],
        });
        Assert.NotNull(player);
        Assert.True(player!.PlaysSimulation);
        Assert.Equal("Atlas 3 Pro", player.EffectiveAuthor);
        Assert.Equal(2, player.Document.Paragraphs.Count);
        Assert.Equal(2, player.ParagraphViews.Count);
        Assert.Equal(["Ava", "Leo", "Maya", "Noah"], player.EffectiveVoices.Select(v => v.Name).ToArray());
        Assert.Equal("Ava", player.EffectiveVoice.Name);
        Assert.True(player.EffectiveSimulated);
        Assert.Equal(SpeechPlayerState.Idle, player.State);
        Assert.False(player.IsOpen);
        Assert.NotNull(host.FindBySlot("arc-speech-player-action-row"));
        Assert.NotNull(host.FindBySlot("arc-speech-player-defaults"));
        Assert.Empty(host.Diagnostics);

        // Explicit Text replaces Simulation and drops simulation's author
        player.Text = Reply;
        host.Frame();
        Assert.False(player.PlaysSimulation);
        Assert.Null(player.EffectiveAuthor);
        Assert.Equal(10, player.Document.Words.Count);
        Assert.Equal(4, player.Document.Paragraphs[1].WordOffset);
        player.AuthorName = "Atlas 3";
        Assert.Equal("Atlas 3", player.EffectiveAuthor);
    }

    [Fact]
    public void Empty_Player_Without_Text_Or_Simulation_Disables_ReadAloud()
    {
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Voices = null;
            p.Text = null;
            p.Simulation = null;
        });
        using (host)
        {
            Assert.False(player.PlaysSimulation);
            Assert.Empty(player.Document.Words);
            Assert.Empty(player.ParagraphViews);
            Assert.Null(player.EffectiveAuthor);
            Assert.Empty(player.EffectiveVoices);
            Assert.Equal(string.Empty, player.EffectiveVoice.Id);
            Assert.Equal("Default voice", player.EffectiveVoice.Name);
            var readBtn = host.FindBySlot("arc-speech-player-play")!;
            Assert.Equal("true", readBtn.GetAttribute("disabled") is not null ? "true" : (readBtn.IsDisabled ? "true" : "false"));
            Assert.False(player.IsOpen);
            Assert.Equal(SpeechPlayerState.Idle, player.State);
        }
    }

    // ---- 3. Read Aloud, Playback Clock, Pause/Resume/Finish & Replay ----

    [Fact]
    public void ReadAloud_Opens_Player_Moves_Words_Handles_Pause_Finish_And_Replay()
    {
        var events = new List<string>();
        var words = new List<string>();
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.Synthesize = _ => Task.FromResult(new SpeechAudio { Timings = Evenly(10), Duration = TimeSpan.FromSeconds(10) });
            p.Played += (_, _) => events.Add("play");
            p.Paused += (_, e) => events.Add("pause@" + e.WordIndex);
            p.Ended += (_, _) => events.Add("end");
            p.WordChanged += (_, e) => words.Add(e.Word);
        });
        using (host)
        {
            host.Click(host.FindBySlot("arc-speech-player-play")!);
            Assert.True(player.IsOpen);
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            Assert.Equal(0, player.CurrentWordIndex);
            Assert.Equal(["One"], words);
            Assert.Equal("Reading with Ava at 1×", player.Announcement);
            Assert.Equal(10.0, player.Duration.TotalSeconds, 5);

            for (int i = 0; i < 25; i++)
            {
                player.Step(0.1);
            }
            Assert.Equal(2.5, player.Position.TotalSeconds, 5);
            Assert.Equal(2, player.CurrentWordIndex);
            Assert.Equal(["One", "two", "three"], words);
            Assert.Equal("0:02", player.ScrubberEngine.ElapsedText);
            Assert.Equal("0:10", player.ScrubberEngine.TotalText);
            Assert.Equal(0.25, player.ScrubberEngine.Fraction, 5);

            // Stalled frame caps at MaxStep (0.1s at 1×)
            player.Step(5.0);
            Assert.Equal(2.6, player.Position.TotalSeconds, 5);

            // 2× doubles the clock
            player.Speed = SpeechSpeed.Twice;
            player.Step(0.1);
            Assert.Equal(2.8, player.Position.TotalSeconds, 5);

            // Pause at 3.2s
            player.Speed = SpeechSpeed.Normal;
            for (int i = 0; i < 4; i++) player.Step(0.1);
            player.TogglePlayback();
            Assert.Equal(SpeechPlayerState.Paused, player.State);
            Assert.Equal("Paused at 0:03", player.Announcement);
            host.Frame();
            Assert.Equal("Play", host.FindBySlot("arc-speech-player-play")!.GetAttribute("aria-label"));

            // Resume and play to end
            player.TogglePlayback();
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            for (int i = 0; i < 80; i++) player.Step(0.1);

            Assert.Equal(SpeechPlayerState.Finished, player.State);
            Assert.Equal(TimeSpan.FromSeconds(10), player.Position);
            Assert.Equal("Finished reading", player.Announcement);
            Assert.Equal(SpeechPlayerParagraph.AllSpoken, player.ParagraphViews[1].LocalWord);
            Assert.Equal(0.0, player.ReadingAmount, 5);
            Assert.Equal(["play", "pause@3", "play", "end"], events);
            host.Frame();
            Assert.Equal("Play again", host.FindBySlot("arc-speech-player-play")!.GetAttribute("aria-label"));

            // Play again restarts from 0
            player.Play();
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            Assert.Equal(TimeSpan.Zero, player.Position);
            Assert.Equal(0, player.CurrentWordIndex);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 4. Click-Any-Word-To-Seek ----

    [Fact]
    public void Clicking_Any_Word_In_Transcript_Seeks_Directly_To_That_Word()
    {
        var seeks = new List<int>();
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.Synthesize = _ => Task.FromResult(new SpeechAudio { Timings = Evenly(10) });
            p.Seeked += (_, e) => seeks.Add(e.WordIndex);
        });
        using (host)
        {
            Assert.False(player.ParagraphViews[0].WordsClickable);
            player.Open();
            host.Frame();

            Assert.True(player.ParagraphViews[1].WordsClickable);
            var transcriptEl = host.FindBySlot("arc-speech-player-transcript")!;
            var transcriptRect = transcriptEl.GetBoundingClientRect();

            // Paint once to guarantee cached word boxes exist
            using var _ = host.RenderBitmap();
            var word6Local = player.TranscriptEngine.GetWordRect(6);
            Assert.NotNull(word6Local);

            // Click directly on word 6 ("seven") inside the DrawingSurface
            var clickPoint = new Point(
                transcriptRect.Left + word6Local!.Value.Center.X,
                transcriptRect.Top + word6Local.Value.Center.Y);
            host.ClickAt(clickPoint);

            Assert.Equal(6, player.CurrentWordIndex);
            Assert.Equal(6.0, player.Position.TotalSeconds, 5);
            Assert.Equal(SpeechPlayerParagraph.AllSpoken, player.ParagraphViews[0].LocalWord);
            Assert.Equal(2, player.ParagraphViews[1].LocalWord);
            Assert.NotNull(player.ParagraphViews[1].HighlightRect);
            Assert.Single(seeks);
            Assert.Equal(6, seeks[0]);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 5. Interactive Scrubber: Hover Preview, Drag-Once Seek, Keyboard & Skip Controls ----

    [Fact]
    public void Scrubber_Hover_Preview_Drag_Once_Seek_Remaining_Toggle_Keyboard_And_Skip()
    {
        var seeks = new List<double>();
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.Synthesize = _ => Task.FromResult(new SpeechAudio { Timings = Evenly(10), Duration = TimeSpan.FromSeconds(30) });
            p.Seeked += (_, e) => seeks.Add(e.Time.TotalSeconds);
        });
        using (host)
        {
            player.Open();
            host.Frame();
            player.Pause();
            host.Frame();

            var scrubber = host.FindBySlot("arc-speech-player-waveform")!;
            var rect = scrubber.GetBoundingClientRect();
            Assert.True(rect.Width > 80f);

            // Hover mid-scrubber -> shows live hover timestamp preview!
            var mid = new Point(rect.Left + rect.Width * 0.5f, rect.Center.Y);
            host.MoveTo(mid);
            Assert.True(player.ScrubberEngine.IsHovered);
            Assert.True(player.ScrubberEngine.HasHoverPreview);
            Assert.InRange(player.ScrubberEngine.HoverPreviewSeconds, 10.0, 20.0);

            // Drag along scrubber -> moves position live, raises Seeked ONCE on PointerUp
            var p1 = new Point(rect.Left + rect.Width * 0.35f, rect.Center.Y);
            var p2 = new Point(rect.Left + rect.Width * 0.65f, rect.Center.Y);
            host.PointerDown(p1);
            host.PointerMove(p2);
            Assert.Empty(seeks);
            Assert.True(player.Position.TotalSeconds > 5.0);
            host.PointerUp(p2);
            Assert.Single(seeks);

            // Keyboard shortcuts on scrubber
            seeks.Clear();
            player.Seek(TimeSpan.Zero);
            seeks.Clear();
            host.KeyDown(scrubber, PhysicalKey.ArrowRight);
            Assert.Equal(2.0, player.Position.TotalSeconds, 5);
            host.KeyDown(scrubber, PhysicalKey.PageUp);
            Assert.Equal(12.0, player.Position.TotalSeconds, 5);
            Assert.Equal("12", scrubber.GetAttribute("aria-valuenow"));
            Assert.Contains("0:12", scrubber.GetAttribute("aria-valuetext"));
            Assert.Equal("30", scrubber.GetAttribute("aria-valuemax"));
            host.KeyDown(scrubber, PhysicalKey.ArrowLeft);
            Assert.Equal(10.0, player.Position.TotalSeconds, 5);
            host.KeyDown(scrubber, PhysicalKey.PageDown);
            Assert.Equal(0.0, player.Position.TotalSeconds, 5);
            host.KeyDown(scrubber, PhysicalKey.End);
            Assert.Equal(SpeechPlayerState.Finished, player.State);
            host.KeyDown(scrubber, PhysicalKey.Home);
            Assert.Equal(SpeechPlayerState.Paused, player.State);
            Assert.Equal([2.0, 12.0, 10.0, 0.0, 30.0, 0.0], seeks);

            host.KeyDown(scrubber, PhysicalKey.KeyK);
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            host.KeyDown(scrubber, PhysicalKey.Space);
            Assert.Equal(SpeechPlayerState.Paused, player.State);

            // Skip Forward (+5s) and Skip Back (-5s) buttons
            host.Click(host.FindBySlot("arc-speech-player-skip-forward")!);
            Assert.Equal(5.0, player.Position.TotalSeconds, 5);
            host.Click(host.FindBySlot("arc-speech-player-skip-back")!);
            Assert.Equal(0.0, player.Position.TotalSeconds, 5);

            // Toggle remaining time display
            player.ShowRemainingTime = true;
            Assert.StartsWith("-", player.ScrubberEngine.TotalText);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 6. Speed Cycling (0.75x / 1x / 1.25x / 1.5x / 2x) & Official 3-Step Preset ----

    [Fact]
    public void Speed_Cycles_All_Five_Presets_With_Stable_Width_And_Applies_Rate()
    {
        var speeds = new List<SpeechSpeed>();
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.SpeedChanged += (_, e) => speeds.Add(e.Speed);
        });
        using (host)
        {
            player.Open();
            host.Frame();
            var btn = host.FindBySlot("arc-speech-player-speed")!;
            float initialWidth = btn.GetBoundingClientRect().Width;

            // Default starts at Normal (1×): cycles 1.25× -> 1.5× -> 2× -> 0.75× -> 1×
            for (int i = 0; i < 5; i++)
            {
                host.Click(host.FindBySlot("arc-speech-player-speed")!);
            }
            Assert.Equal(
                [SpeechSpeed.OneAndQuarter, SpeechSpeed.OneAndHalf, SpeechSpeed.Twice, SpeechSpeed.ThreeQuarter, SpeechSpeed.Normal],
                speeds);

            Assert.Equal(0.75, SpeechPlayer.RateOf(SpeechSpeed.ThreeQuarter), 5);
            Assert.Equal(1.0, SpeechPlayer.RateOf(SpeechSpeed.Normal), 5);
            Assert.Equal(1.25, SpeechPlayer.RateOf(SpeechSpeed.OneAndQuarter), 5);
            Assert.Equal(1.5, SpeechPlayer.RateOf(SpeechSpeed.OneAndHalf), 5);
            Assert.Equal(2.0, SpeechPlayer.RateOf(SpeechSpeed.Twice), 5);

            player.Speed = SpeechSpeed.OneAndHalf;
            host.Frame();
            Assert.Equal("Playback speed, 1.5×", host.FindBySlot("arc-speech-player-speed")!.GetAttribute("aria-label"));
            Assert.Equal("Speed 1.5×", player.Announcement);
            // Fixed width guarantees 0.00px dock jitter across 0.75× / 1× / 1.25× / 1.5× / 2×
            Assert.Equal(initialWidth, host.FindBySlot("arc-speech-player-speed")!.GetBoundingClientRect().Width, 0.01f);
        }
    }

    // ---- 7. Voice Switch Cancellation, Resume Same Word, Cache & Voice Popover ----

    [Fact]
    public void FlightPicker_FollowsSelection_Wraps_AndRestoresFocus()
    {
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Voices = null;
            p.Simulation = SpeechSimulation.CreateFlight();
        });
        using (host)
        {
            host.Click(host.FindBySlot("arc-speech-player-play")!);
            var trigger = host.FindBySlot("arc-speech-player-voice-trigger")!;
            host.Click(trigger);
            var options = host.FindAllBySlot("arc-speech-player-voice-option");
            Assert.Equal(4, options.Count);
            Assert.Same(options[0], host.Focused);
            Assert.Equal("true", options[0].GetAttribute("aria-checked"));
            Assert.All(options, option =>
            {
                Assert.Equal("menuitemradio", option.GetAttribute("role"));
                Assert.InRange(option.BoundingRect.Height, 49f, 51f);
            });
            Assert.InRange(host.FindBySlot("arc-speech-player-voice-menu")!.BoundingRect.Width, 239f, 241f);
            host.KeyDown(host.Focused, PhysicalKey.ArrowUp);
            Assert.Same(options[3], host.Focused);
            Assert.Equal("Ava", player.EffectiveVoice.Name);
            host.KeyDown(host.Focused, PhysicalKey.ArrowDown);
            Assert.Same(options[0], host.Focused);
            host.KeyDown(host.Focused, PhysicalKey.ArrowDown);
            host.KeyDown(host.Focused, PhysicalKey.Enter);
            Assert.False(player.VoiceMenuOpen);
            Assert.Same(trigger, host.Focused);
            Assert.Equal("Leo", player.EffectiveVoice.Name);

            host.KeyDown(trigger, PhysicalKey.Enter);
            var current = host.FindAllBySlot("arc-speech-player-voice-option")[1];
            Assert.Same(current, host.Focused);
            Assert.Equal("true", current.GetAttribute("aria-checked"));
            host.KeyDown(current, PhysicalKey.ArrowDown);
            host.KeyDown(host.Focused, PhysicalKey.Escape);
            Assert.False(player.VoiceMenuOpen);
            Assert.Same(trigger, host.Focused);
            Assert.Equal("Leo", player.EffectiveVoice.Name);
            host.Click(trigger);
            host.FindBySlot("arc-speech-player-speed")!.Focus();
            host.Frame();
            Assert.False(player.VoiceMenuOpen);
        }
    }

    [Fact]
    public void Switching_Voice_Aborts_InFlight_Request_Resumes_Same_Word_And_Caches()
    {
        var requests = new List<(SpeechRequest Request, TaskCompletionSource<SpeechAudio> Answer)>();
        var voices = new List<string>();
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.Synthesize = req =>
            {
                var tcs = new TaskCompletionSource<SpeechAudio>(TaskCreationOptions.RunContinuationsAsynchronously);
                requests.Add((req, tcs));
                return tcs.Task;
            };
            p.VoiceChanged += (_, e) => voices.Add(e.Voice.Name);
        });
        using (host)
        {
            player.Open();
            host.Frame();
            Assert.Equal(SpeechPlayerState.Preparing, player.State);
            Assert.Equal("Preparing Ava's voice", player.ScrubberEngine.PreparingText);
            Assert.True(player.ScrubberEngine.IsShimmering);
            Assert.Equal("Preparing audio", host.FindBySlot("arc-speech-player-play")!.GetAttribute("aria-label"));

            requests[0].Answer.SetResult(new SpeechAudio { Timings = Evenly(10) });
            Thread.Sleep(25);
            host.Frame();
            Assert.Equal(SpeechPlayerState.Playing, player.State);

            for (int i = 0; i < 52; i++) player.Step(0.1);
            Assert.Equal(5, player.CurrentWordIndex);

            // Open voice popover menu and verify options + simulated note
            host.Click(host.FindBySlot("arc-speech-player-voice-trigger")!);
            Assert.True(player.VoiceMenuOpen);
            Assert.Equal(4, host.FindAllBySlot("arc-speech-player-voice-option").Count);

            // Click Leo in popover
            var leoOption = host.FindAllBySlot("arc-speech-player-voice-option")[1];
            var menu = host.FindBySlot("arc-speech-player-voice-menu")!;
            Assert.Equal("bottom", menu.GetAttribute("data-side"));
            Assert.InRange(leoOption.GetBoundingClientRect().Center.Y, 0f, 460f);
            host.Click(leoOption);
            Assert.False(player.VoiceMenuOpen);
            Assert.Equal(["Leo"], voices);
            Assert.Equal(SpeechPlayerState.Preparing, player.State);
            Assert.Equal("Switching to Leo", player.Announcement);
            Assert.Equal("Preparing Leo's voice", player.ScrubberEngine.PreparingText);
            Assert.Equal(5, player.CurrentWordIndex);

            // Second switch to Maya cancels Leo's pending request
            player.SelectedVoiceId = "maya";
            Assert.True(requests[1].Request.CancellationToken.IsCancellationRequested);
            requests[1].Answer.SetResult(new SpeechAudio { Timings = Evenly(10) });
            Thread.Sleep(20);
            host.Frame();
            Assert.Equal(SpeechPlayerState.Preparing, player.State);

            // Maya completes with 2s-per-word timings -> resumes at word 5 (t = 10s)!
            requests[2].Answer.SetResult(new SpeechAudio
            {
                Timings = Enumerable.Range(0, 10)
                    .Select(i => new SpeechWordTiming(TimeSpan.FromSeconds(2 * i), TimeSpan.FromSeconds(2 * i + 1)))
                    .ToList(),
            });
            Thread.Sleep(25);
            host.Frame();
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            Assert.Equal(5, player.CurrentWordIndex);
            Assert.Equal(10.0, player.Position.TotalSeconds, 5);
            Assert.Contains("ava", player.CachedVoices);
            Assert.Contains("maya", player.CachedVoices);

            // Switching back to cached Ava makes ZERO new requests and resumes immediately at word 5 (t = 5s)
            player.SelectedVoiceId = "ava";
            Assert.Equal(3, requests.Count);
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            Assert.Equal(5.0, player.Position.TotalSeconds, 5);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void FlightExample_TimesWordsToTenSeconds_AndRetryRecoversOnce()
    {
        var flight = SpeechSimulation.CreateFlight();
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Simulation = flight;
            p.DurationSeconds = 10;
            p.ShowsSkipControls = false;
            p.ScrubberStyle = SpeechScrubberStyle.Track;
            p.Variant = SpeechPlayerVariant.Plain;
        });
        using (host)
        {
            player.Play();
            Assert.Equal(TimeSpan.FromSeconds(10), player.Duration);
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            flight.FailNextRequest = true;
            player.SelectedVoiceId = "maya";
            Assert.Equal(SpeechPlayerState.Failed, player.State);
            Assert.False(flight.FailNextRequest);
            player.Retry();
            Assert.Equal(SpeechPlayerState.Playing, player.State);
            Assert.Equal("maya", player.EffectiveVoice.Id);
        }
    }

    // ---- 8. Failure, Retry, Stop Reading & Custom ISpeechAudio ----

    [Fact]
    public void Failure_Shows_Error_And_Retry_Recovers_And_Close_Keeps_Cache()
    {
        int calls = 0;
        int closedCount = 0;
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.Synthesize = _ =>
            {
                calls++;
                return calls == 1
                    ? Task.FromException<SpeechAudio>(new InvalidOperationException("The voice service is busy."))
                    : Task.FromResult(new SpeechAudio { Timings = Evenly(10) });
            };
            p.Closed += (_, _) => closedCount++;
        });
        using (host)
        {
            player.Open();
            host.Frame();
            Assert.Equal(SpeechPlayerState.Failed, player.State);
            Assert.Equal("Couldn't generate audio. The voice service is busy.", player.ScrubberEngine.ErrorText);
            Assert.Equal("Couldn't generate audio. The voice service is busy.", player.Announcement);
            Assert.Equal("Retry", host.FindBySlot("arc-speech-player-play")!.GetAttribute("aria-label"));
            Assert.Equal(SpeechPlayerState.Failed, player.PlayButtonEngine.Shows);

            host.Click(host.FindBySlot("arc-speech-player-play")!);
            Assert.Equal(2, calls);
            Assert.Equal(SpeechPlayerState.Playing, player.State);

            // Stop reading closes back to action row and retains cache
            host.Click(host.FindBySlot("arc-speech-player-stop")!);
            Assert.False(player.IsOpen);
            Assert.Equal(SpeechPlayerState.Idle, player.State);
            Assert.Equal(TimeSpan.Zero, player.Position);
            Assert.Equal(-1, player.CurrentWordIndex);
            Assert.Equal(0.0, player.ReadingAmount, 5);
            Assert.Equal(1, closedCount);
            Assert.Equal("Stopped reading", player.Announcement);

            // Re-opening hits cache (still 2 calls)
            player.Open();
            Assert.Equal(2, calls);
            Assert.Equal(SpeechPlayerState.Playing, player.State);
        }
    }

    [Fact]
    public void Custom_ISpeechAudio_Acts_As_Playback_Clock_And_Fits_Missing_Timings()
    {
        var audio = new FakeAudio { Duration = TimeSpan.FromSeconds(20) };
        var (host, player) = MountPlayer(setup: p =>
        {
            p.Text = Reply;
            p.Synthesize = _ => Task.FromResult(new SpeechAudio { Audio = audio });
        });
        using (host)
        {
            player.Open();
            host.Frame();
            Assert.True(audio.Playing);
            Assert.Equal(1.0, audio.Rate, 5);
            Assert.Equal(TimeSpan.FromSeconds(20), player.Duration);
            Assert.Equal(10, player.Timings!.Count);
            Assert.Equal(20.0, player.Timings[^1].End.TotalSeconds, 5);

            audio.Position = TimeSpan.FromSeconds(11);
            player.Step(0.016);
            Assert.Equal(11.0, player.Position.TotalSeconds, 5);
            Assert.True(player.CurrentWordIndex > 3);

            player.Speed = SpeechSpeed.Twice;
            Assert.Equal(2.0, audio.Rate, 5);
            player.Seek(TimeSpan.FromSeconds(3));
            Assert.Equal(TimeSpan.FromSeconds(3), audio.Position);
            player.Pause();
            Assert.False(audio.Playing);

            player.Play();
            audio.Position = TimeSpan.FromSeconds(20);
            player.Step(0.016);
            Assert.Equal(SpeechPlayerState.Finished, player.State);
            Assert.False(audio.Playing);
        }
    }

    // ---- 9. Feedback, Copy, Labels, Responsive Narrow & Variants ----

    [Fact]
    public void Feedback_Copy_Localization_Narrow_Breakpoint_And_Plain_Variant()
    {
        string? copied = null;
        var (host, player) = MountPlayer(width: 400f, setup: p =>
        {
            p.Text = Reply;
            p.Variant = SpeechPlayerVariant.Plain;
            p.ScrubberStyle = SpeechScrubberStyle.Track;
            p.ContainerWidthOverride = 390.0;
            p.OnCopy = text => copied = text;
            p.Labels = new SpeechPlayerLabels
            {
                ReadAloud = "Vorlesen",
                Pause = "Pausieren",
                Reading = (voice, speed, _) => $"Liest mit {voice} ({speed})",
            };
        });
        using (host)
        {
            Assert.Equal("plain", host.FindBySlot("arc-speech-player")!.GetAttribute("data-variant"));
            Assert.Equal("track", host.FindBySlot("arc-speech-player")!.GetAttribute("data-scrubber"));
            Assert.True(player.IsNarrow);

            // Copy & feedback buttons in action row
            var clipboard = new AiTestClipboard();
            host.Root.Input.Clipboard = clipboard;
            host.Click(host.FindBySlot("arc-speech-player-copy")!);
            Assert.Equal(copied, clipboard.Text);
            Assert.Equal(player.Document.Spoken, copied);

            host.Click(host.FindBySlot("arc-speech-player-good")!);
            Assert.Equal(1, player.Feedback);
            Assert.Equal("Marked as a good response (simulated)", player.Announcement);

            host.Click(host.FindBySlot("arc-speech-player-bad")!);
            Assert.Equal(-1, player.Feedback);

            host.Click(host.FindBySlot("arc-speech-player-bad")!);
            Assert.Null(player.Feedback);
            Assert.Equal("Feedback removed", player.Announcement);

            // Read aloud opens with localized label and narrow layout (hides skip buttons)
            Assert.Equal("Vorlesen", host.FindBySlot("arc-speech-player-play")!.GetAttribute("aria-label"));
            player.Open();
            host.Frame();
            Assert.Equal("Pausieren", host.FindBySlot("arc-speech-player-play")!.GetAttribute("aria-label"));
            Assert.Equal("Liest mit Ava (1×)", player.Announcement);
            Assert.Null(host.FindBySlot("arc-speech-player-skip-back"));
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 10. Motion Compliance (Full vs Reduced vs Off) & Light/Dark OKLCH Rendering ----

    [Fact]
    public void Motion_Compliance_Full_Glides_And_Loops_Reduced_Cuts_And_LightDark_Render_Cleanly()
    {
        // Full motion: same-line highlight glides and simulation loop schedules after Finish
        using (var host = new SpecialTestHost(width: 680f, height: 460f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });
            SpeechPlayer? player = null;
            host.Mount(new Div
            {
                Class = "p-4 bg-background",
                Children =
                [
                    new SpeechPlayer
                    {
                        SimulationDelay = TimeSpan.Zero,
                        ManualClock = true,
                        Simulation = new SpeechSimulation { Text = "Alpha beta gamma delta.", AuthorName = "Atlas", Voices = s_voices },
                        Synthesize = null,
                        OnReady = p => player = p,
                    },
                ],
            });
            Assert.NotNull(player);
            Assert.True(player!.IsOpen);
            Assert.Equal(SpeechPlayerState.Playing, player.State);

            // Paint once so word boxes are laid out on the same line
            using var lightBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(SpecialTestHost.CountNonColorPixels(lightBmp, ArcThemeManager.Tokens.Background) > 200);

            // Step into word 1 -> same-line glide activates under Full motion!
            var timings = player.Timings!;
            double targetTime = timings[1].Start.TotalSeconds + 0.02;
            for (int i = 0; i < 40 && player.Position.TotalSeconds < targetTime; i++)
            {
                player.Step(0.05);
            }
            Assert.Equal(1, player.CurrentWordIndex);
            Assert.True(player.ParagraphViews[0].IsGliding);

            // Finish -> Full motion schedules alternating-voice simulation loop!
            for (int i = 0; i < 200 && player.State == SpeechPlayerState.Playing; i++)
            {
                player.Step(0.08);
            }
            Assert.Equal(SpeechPlayerState.Finished, player.State);
            Assert.True(player.IsSimulationLoopPending);
            Assert.Empty(host.Diagnostics);
        }

        // Reduced motion + Dark mode: no highlight glide, no simulation loop, clean Dark OKLCH bitmap
        using (var host = new SpecialTestHost(width: 680f, height: 460f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Reduced });
            SpeechPlayer? player = null;
            host.Mount(new Div
            {
                Class = "p-4 bg-background",
                Children =
                [
                    new SpeechPlayer
                    {
                        SimulationDelay = TimeSpan.Zero,
                        ManualClock = true,
                        Simulation = new SpeechSimulation { Text = "Alpha beta gamma delta.", AuthorName = "Atlas", Voices = s_voices },
                        OnReady = p => player = p,
                    },
                ],
            });
            Assert.NotNull(player);
            using var darkBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(SpecialTestHost.CountNonColorPixels(darkBmp, ArcThemeManager.Tokens.Background) > 200);

            var timings = player!.Timings!;
            double targetTime = timings[1].Start.TotalSeconds + 0.02;
            for (int i = 0; i < 40 && player.Position.TotalSeconds < targetTime; i++)
            {
                player.Step(0.05);
            }
            Assert.Equal(1, player.CurrentWordIndex);
            Assert.False(player.ParagraphViews[0].IsGliding);

            for (int i = 0; i < 200 && player.State == SpeechPlayerState.Playing; i++)
            {
                player.Step(0.08);
            }
            Assert.Equal(SpeechPlayerState.Finished, player.State);
            Assert.False(player.IsSimulationLoopPending);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 11. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & Zero Idle Timers ----

    [Fact]
    public void ExtremePerf_ZeroPerFrameDomRebuilds_Across_180_PlaybackFrames_And_ZeroIdleTimers()
    {
        using var host = new SpecialTestHost(width: 680f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });
        SpeechPlayer? player = null;
        host.Mount(new Div
        {
            Class = "p-4 bg-background",
            Children =
            [
                new SpeechPlayer
                {
                    SimulationDelay = TimeSpan.Zero,
                    AutoPlay = false,
                    Text = SpeechSimulation.DefaultSampleReply,
                    AuthorName = "Atlas 3 Pro",
                    Voices = s_voices,
                    OnReady = p => player = p,
                },
            ],
        });
        Assert.NotNull(player);

        // Idle state: ZERO active timers!
        Assert.Equal(SpeechPlayerState.Idle, player!.State);
        Assert.False(player.HasActiveTimer);

        // Open and start live UIClock-driven playback
        player.Open();
        host.Frame();
        Assert.Equal(SpeechPlayerState.Playing, player.State);
        Assert.True(player.HasActiveTimer);
        Assert.IsType<DrawingSurfaceElement>(host.FindBySlot("arc-speech-player-transcript"));
        Assert.IsType<DrawingSurfaceElement>(host.FindBySlot("arc-speech-player-waveform"));
        Assert.True(host.FindAll(e => e is DrawingSurfaceElement).Count >= 3);

        // Capture BuildCount right after entering Playing state
        int buildCountAtStart = player.BuildCount;
        int startWord = player.CurrentWordIndex;
        var scrubberEl = host.FindBySlot("arc-speech-player-waveform")!;
        var scrubberRect = scrubberEl.GetBoundingClientRect();

        // Advance 180 live 16ms frames (~2.88 seconds of real 60fps playback + hover preview moves)
        for (int frame = 0; frame < 180; frame++)
        {
            if (frame % 30 == 10)
            {
                float hx = scrubberRect.Left + scrubberRect.Width * (0.2f + (frame / 180f) * 0.6f);
                host.MoveTo(new Point(hx, scrubberRect.Center.Y));
            }
            host.AdvanceClock(16.0);
        }

        // Playback genuinely advanced through multiple words & seconds with ZERO DOM rebuilds!
        Assert.Equal(SpeechPlayerState.Playing, player.State);
        Assert.True(player.Position.TotalSeconds > 2.5, $"Expected >2.5s played, got {player.Position.TotalSeconds:F2}s");
        Assert.True(player.CurrentWordIndex > startWord + 3, $"Expected word progression, got {player.CurrentWordIndex}");
        Assert.NotEqual("0:00", player.ScrubberEngine.ElapsedText);
        Assert.Equal(buildCountAtStart, player.BuildCount);

        // Pause -> settle short fade/emphasis animations -> ZERO idle timers!
        host.MoveTo(new Point(1f, 1f)); // leave scrubber hover
        player.Pause();
        host.Frame();
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16.0);
        }
        Assert.Equal(SpeechPlayerState.Paused, player.State);
        Assert.False(player.HasActiveTimer);

        // IsPaused = true freezes timer immediately while playing
        player.Play();
        host.Frame();
        Assert.True(player.HasActiveTimer);
        player.IsPaused = true;
        player.Pause();
        host.Frame();
        Assert.False(player.HasActiveTimer);

        // Unmount cleans up all timers cleanly
        player.IsPaused = false;
        player.Play();
        host.Frame();
        Assert.True(player.HasActiveTimer);
        host.Dispose();
        Assert.False(player.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }
}
