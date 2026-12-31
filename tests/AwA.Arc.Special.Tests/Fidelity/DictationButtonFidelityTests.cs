using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
/// 1:1 Fidelity and extreme performance tests for <see cref="DictationButton"/>, <see cref="DictationControl"/>,
/// <see cref="DictationController"/>, <see cref="SimulatedDictationRecognizer"/>, <see cref="DictationWaveformEngine"/>,
/// <see cref="DictationPillEngine"/>, <see cref="DictationFieldEngine"/>, and <see cref="DictationButtonLabels"/>
/// against official <c>TKCode.Arc.Special.Ai</c>:
/// <list type="bullet">
/// <item>Pure text, label, waveform ring-buffer, and state-machine 1:1 parity.</item>
/// <item>Morphing 36 px Mic ↔ 216 px Recording pill ↔ Try again pill with 240 ms critically damped spring.</item>
/// <item>Live interim/final streaming with OKLab muted ink and selective refade of only corrected words.</item>
/// <item>Keyboard shortcuts (Space/Enter/Escape/Shift+Enter), focus handoff, responsive breakpoints, and AutoPlay.</item>
/// <item>Light &amp; Dark OKLCH palette rendering and Full / Reduced / Off motion compliance.</item>
/// <item>0 per-frame DOM rebuilds (<see cref="DictationButton.BuildCount"/> strictly constant across 120+ listening,
/// waveform, streaming, timer, and transcribing spinner frames) and zero idle timers when idle/paused/unmounted.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class DictationButtonFidelityTests
{
    private static readonly IReadOnlyList<IReadOnlyList<DictationPhrase>> s_scripts =
    [
        [
            new("Draft a short reply to the design team", "Draft a short reply to the desk team"),
            new("thanking them for the new onboarding screens,"),
            new("and ask if the empty states can ship on Friday.", "and ask if the empty states can ship on fry day"),
        ],
        [
            new("Summarize the last three support tickets about billing", "Summarize the last free support tickets about billing"),
            new("and list anything that still needs a refund."),
        ],
    ];

    private sealed class ManualRecognizer : IDictationRecognizer
    {
        public DictationHandlers? Handlers { get; private set; }
        public CancellationToken Token { get; private set; }
        public int Starts { get; private set; }
        public TaskCompletionSource<IDictationSession>? PendingStart { get; private set; }
        public bool HoldStart { get; set; }
        public Exception? StartFailure { get; set; }
        public ManualSession Session { get; } = new();

        public Task<IDictationSession> StartAsync(DictationHandlers handlers, CancellationToken cancellationToken)
        {
            Starts++;
            Handlers = handlers;
            Token = cancellationToken;
            if (StartFailure is { } failure)
            {
                return Task.FromException<IDictationSession>(failure);
            }
            if (HoldStart)
            {
                PendingStart = new TaskCompletionSource<IDictationSession>();
                cancellationToken.Register(() => PendingStart.TrySetCanceled());
                return PendingStart.Task;
            }
            return Task.FromResult<IDictationSession>(Session);
        }
    }

    private sealed class ManualSession : IDictationSession
    {
        public string Final { get; set; } = "hello there";
        public bool HoldStop { get; set; }
        public TaskCompletionSource<string>? PendingStop { get; private set; }
        public int Stops { get; private set; }

        public Task<string> StopAsync()
        {
            Stops++;
            if (HoldStop)
            {
                PendingStop = new TaskCompletionSource<string>();
                return PendingStop.Task;
            }
            return Task.FromResult(Final);
        }
    }

    private static (SpecialTestHost Host, DictationButton Composer, ManualRecognizer Recognizer) MountComposer(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 640f,
        float height = 420f,
        Action<DictationButton>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        var recognizer = new ManualRecognizer();
        DictationButton? mounted = null;
        var composer = new DictationButton
        {
            Recognizer = recognizer,
            Model = new DictationModel("Atlas 3 Pro"),
            OnReady = c => mounted = c,
        };
        setup?.Invoke(composer);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [composer],
        });
        Assert.NotNull(mounted);
        return (host, mounted!, recognizer);
    }

    private static (SpecialTestHost Host, DictationControl Control, ManualRecognizer Recognizer) MountControl(
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        Action<DictationControl>? setup = null)
    {
        var host = new SpecialTestHost(width: 480f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        var recognizer = new ManualRecognizer();
        DictationControl? mounted = null;
        var control = new DictationControl
        {
            Recognizer = recognizer,
            OnReady = c => mounted = c,
        };
        setup?.Invoke(control);
        host.Mount(new Div
        {
            Class = "p-6 flex items-center justify-end bg-background",
            Children = [control],
        });
        Assert.NotNull(mounted);
        return (host, mounted!, recognizer);
    }

    // ---- 1. Pure Helpers, Labels & Waveform Ring-Buffer 1:1 Parity ----

    [Fact]
    public void TextHelpers_Join_CountWords_SplitWords_And_Transcript_MatchOfficialParity()
    {
        Assert.Equal("a b", DictationText.Join("a ", " b"));
        Assert.Equal("b", DictationText.Join("", "b"));
        Assert.Equal("a", DictationText.Join("a", null));
        Assert.Equal(2, DictationText.CountWords("  two  words "));
        Assert.Equal(0, DictationText.CountWords(""));

        var words = new List<string>();
        DictationText.SplitWords(" ship  it\non ", words);
        Assert.Equal(["ship", "it", "on"], words);

        Assert.False(new DictationTranscript("a", "").IsEmpty);
        Assert.True(DictationTranscript.Empty.IsEmpty);
        Assert.Equal("Draft reply", new DictationTranscript("Draft", "reply").Text);
    }

    [Fact]
    public void Labels_Format_Times_Counts_And_All_ErrorCodes()
    {
        var labels = DictationButtonLabels.Default;
        Assert.Equal("0:07", labels.Time(TimeSpan.FromSeconds(7.9)));
        Assert.Equal("1:05", labels.Time(TimeSpan.FromSeconds(65)));
        Assert.Equal("Inserted 1 word", labels.InsertedAnnouncement(1));
        Assert.Equal("Inserted 12 words", labels.InsertedAnnouncement(12));
        Assert.Equal("Microphone blocked in system settings", labels.Error(DictationErrorCode.NotAllowed));
        Assert.Equal("Mic blocked", labels.ErrorShort(DictationErrorCode.NotAllowed));

        foreach (var code in Enum.GetValues<DictationErrorCode>())
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Error(code)));
            Assert.True(labels.ErrorShort(code).Length <= labels.Error(code).Length);
            Assert.False(string.IsNullOrWhiteSpace(labels.ErrorAnnouncement(code)));
        }
    }

    [Fact]
    public void Waveform_FitsWholeBars_TravelsInFull_PulsesInReduced_AndSettlesToDots()
    {
        double level = 0.0;
        var waveform = new DictationWaveformEngine { Width = 102.0, LevelSource = () => level };
        // (102 + 2) / 5 = 20 whole bars of 3px with 2px gaps
        Assert.Equal(20, waveform.BarCount);

        waveform.IsLive = true;
        level = 0.8;
        for (int i = 0; i < 30; i++)
        {
            waveform.Step(1.0 / 60.0, ArcMotionLevel.Full);
        }
        Assert.True(waveform.Shown(0) > 0.3, $"Newest bar should rise above 0.3, got {waveform.Shown(0):F3}.");
        Assert.True(waveform.Shown(19) < waveform.Shown(0), "Older bars at left should trail newest bar at right.");

        waveform.IsLive = false;
        bool running = true;
        for (int i = 0; i < 600 && running; i++)
        {
            running = waveform.Step(1.0 / 60.0, ArcMotionLevel.Full);
        }
        Assert.False(running);
        Assert.True(waveform.IsSettled);

        // Reduced motion pulses all bars in place along Profile
        var reduced = new DictationWaveformEngine { Width = 52.0, LevelSource = () => 0.9, IsLive = true };
        for (int i = 0; i < 20; i++)
        {
            reduced.Step(1.0 / 60.0, ArcMotionLevel.Reduced);
        }
        for (int r = 0; r < reduced.BarCount; r++)
        {
            Assert.True(reduced.Shown(r) > 0.1, $"Reduced bar {r} should pulse in place.");
        }
        Assert.True(DictationWaveformEngine.Profile(0, 10) < DictationWaveformEngine.Profile(5, 10));

        // Motion Off keeps all bars as static dots and stops immediately
        var off = new DictationWaveformEngine { Width = 52.0, LevelSource = () => 0.9, IsLive = true };
        Assert.False(off.Step(1.0 / 60.0, ArcMotionLevel.Off));
        Assert.True(off.IsSettled);
    }

    // ---- 2. Headless DictationController State Machine Parity ----

    [Fact]
    public async Task Controller_Runs_Idle_Starting_Listening_Processing_Idle_AndAliasCompatibility()
    {
        // Backward-compat alias check
        Assert.Equal(DictationStatus.Processing, DictationStatus.Finalizing);

        var recognizer = new ManualRecognizer { HoldStart = true };
        recognizer.Session.HoldStop = true;
        var controller = new DictationController(recognizer);
        var statuses = new List<DictationStatus>();
        string? committed = null;
        controller.StatusChanged += (_, e) => statuses.Add(e.Status);
        controller.Committed += (_, e) => committed = e.Text;

        var startTask = controller.StartAsync();
        Assert.Equal(DictationStatus.Starting, controller.Status);
        Assert.True(controller.IsActive);

        recognizer.PendingStart!.SetResult(recognizer.Session);
        await startTask;
        Assert.Equal(DictationStatus.Listening, controller.Status);

        recognizer.Handlers!.OnTranscript("Draft a reply", "to the team");
        Assert.Equal(new DictationTranscript("Draft a reply", "to the team"), controller.Transcript);
        Assert.Equal("Draft a reply to the team", controller.Transcript.Text);

        recognizer.Handlers.OnLevel(0.7);
        Assert.Equal(0.7, controller.Level, precision: 3);
        recognizer.Handlers.OnLevel(4.0);
        Assert.Equal(1.0, controller.Level, precision: 3);

        var confirmTask = controller.ConfirmAsync();
        Assert.Equal(DictationStatus.Processing, controller.Status);
        Assert.Equal(0.0, controller.Level);

        recognizer.Session.PendingStop!.SetResult("Draft a reply to the team.");
        await confirmTask;

        Assert.Equal(DictationStatus.Idle, controller.Status);
        Assert.Equal("Draft a reply to the team.", committed);
        Assert.True(controller.Transcript.IsEmpty);
        Assert.Equal(
            [DictationStatus.Starting, DictationStatus.Listening, DictationStatus.Processing, DictationStatus.Idle],
            statuses);
    }

    [Fact]
    public async Task Controller_CommitsTranscriptFallback_CancelIgnoresLateCallbacks_AndMapsErrors()
    {
        var recognizer = new ManualRecognizer();
        recognizer.Session.Final = "";
        var controller = new DictationController(recognizer);
        string? committed = null;
        int cancelled = 0;
        controller.Committed += (_, e) => committed = e.Text;
        controller.Cancelled += (_, _) => cancelled++;

        await controller.StartAsync();
        recognizer.Handlers!.OnTranscript("one two", "three");
        await controller.ConfirmAsync();
        Assert.Equal("one two three", committed);

        // Cancel aborts token & ignores late callbacks
        committed = null;
        await controller.StartAsync();
        var handlers = recognizer.Handlers!;
        handlers.OnTranscript("half a", "sentence");
        controller.Cancel();
        Assert.True(recognizer.Token.IsCancellationRequested);
        Assert.Equal(DictationStatus.Idle, controller.Status);
        Assert.True(controller.Transcript.IsEmpty);
        Assert.Equal(1, cancelled);

        handlers.OnTranscript("late", "words");
        handlers.OnError(DictationErrorCode.Network);
        Assert.True(controller.Transcript.IsEmpty);
        Assert.Equal(DictationStatus.Idle, controller.Status);
        Assert.Null(committed);

        // NotAllowed -> Denied, generic exception -> Error/Failed, mid-stream error -> Error
        recognizer.StartFailure = new DictationException(DictationErrorCode.NotAllowed);
        await controller.StartAsync();
        Assert.Equal(DictationStatus.Denied, controller.Status);
        Assert.Equal(DictationErrorCode.NotAllowed, controller.Error);
        controller.Dismiss();
        Assert.Equal(DictationStatus.Idle, controller.Status);
        Assert.Null(controller.Error);

        recognizer.StartFailure = new InvalidOperationException("boom");
        await controller.StartAsync();
        Assert.Equal(DictationStatus.Error, controller.Status);
        Assert.Equal(DictationErrorCode.Failed, controller.Error);

        recognizer.StartFailure = null;
        await controller.StartAsync();
        recognizer.Handlers!.OnError(DictationErrorCode.NoSpeech);
        Assert.Equal(DictationStatus.Error, controller.Status);
        Assert.Equal(DictationErrorCode.NoSpeech, controller.Error);
        Assert.True(recognizer.Token.IsCancellationRequested);
    }

    [Fact]
    public async Task Controller_CountsElapsedAndStopsOnConfirm_AndEnforcesMaxDurationDeterministically()
    {
        var recognizer = new ManualRecognizer();
        recognizer.Session.HoldStop = true;
        long now = 1_000;
        var controller = new DictationController(recognizer) { Now = () => now };
        await controller.StartAsync();
        now += Stopwatch.Frequency * 7;
        Assert.InRange(controller.Elapsed.TotalSeconds, 6.99, 7.01);

        _ = controller.ConfirmAsync();
        now += Stopwatch.Frequency * 3;
        Assert.InRange(controller.Elapsed.TotalSeconds, 6.99, 7.01);

        // Deterministic MaxDuration auto-commit via UseExternalClock + Tick
        var rec2 = new ManualRecognizer();
        var ctrl2 = new DictationController(rec2) { UseExternalClock = true, MaxDuration = TimeSpan.FromSeconds(2) };
        string? autoCommitted = null;
        ctrl2.Committed += (_, e) => autoCommitted = e.Text;
        await ctrl2.StartAsync();
        ctrl2.Tick(1.0);
        Assert.Equal(DictationStatus.Listening, ctrl2.Status);
        ctrl2.Tick(1.1);
        Assert.Equal("hello there", autoCommitted);
        Assert.Equal(DictationStatus.Idle, ctrl2.Status);
    }

    // ---- 3. Standalone DictationControl Morphing Pill & Keyboard Focus ----

    [Fact]
    public void DictationControl_Morphs36To216AndBack_WithSpinner_ErrorRetry_AndKeyboardFocus()
    {
        var (host, control, recognizer) = MountControl(ArcMotionLevel.Full);
        using (host)
        {
            Assert.Equal(DictationStatus.Idle, control.Status);
            Assert.Equal(DictationPillFace.Mic, control.PillEngine.ActiveFace);
            Assert.Equal(36.0, control.PillEngine.CurrentWidth, precision: 1);
            Assert.Equal(0.0, control.PillEngine.FillOpacity, precision: 2);
            Assert.False(control.IsLoopActive);

            // Activate mic via Space key -> moves focus to Insert, springs pill leftward toward 216px
            var micBtn = host.FindBySlot("arc-dictation-control-mic")!;
            Assert.Equal("Dictate", micBtn.GetAttribute("aria-label"));
            host.KeyDown(micBtn, PhysicalKey.Space);
            Assert.Equal(DictationStatus.Listening, control.Status);
            Assert.Equal(DictationPillFace.Recording, control.PillEngine.ActiveFace);
            Assert.Equal(216.0, control.PillEngine.TargetWidth, precision: 1);
            Assert.True(control.PillEngine.CurrentWidth < 216.0, "Full motion should spring pill width rather than jump.");

            var insertBtn = host.FindBySlot("arc-dictation-control-insert")!;
            Assert.Same(insertBtn, host.Focused);

            // Settle spring & verify timer formats 1:05 with 0 DOM rebuilds
            int buildsDuringListen = control.BuildCount;
            for (int i = 0; i < 40; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(buildsDuringListen, control.BuildCount);
            Assert.InRange(control.PillEngine.CurrentWidth, 215.0, 217.0);
            Assert.Equal(1.0, control.PillEngine.FillOpacity, precision: 2);

            // Hold Stop -> Processing shows transcribing spinner with 0 DOM rebuilds
            recognizer.Session.HoldStop = true;
            host.Click(insertBtn);
            Assert.Equal(DictationStatus.Processing, control.Status);
            int buildsProcessing = control.BuildCount;
            double angleBefore = control.PillEngine.SpinnerAngle;
            for (int i = 0; i < 30; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(buildsProcessing, control.BuildCount);
            Assert.NotEqual(angleBefore, control.PillEngine.SpinnerAngle);

            recognizer.Session.PendingStop!.SetResult("done");
            host.Frame();
            Assert.Equal(DictationStatus.Idle, control.Status);
            Assert.Equal(DictationPillFace.Mic, control.PillEngine.ActiveFace);

            // Escape dismisses Denied (NotAllowed) Retry pill
            recognizer.StartFailure = new DictationException(DictationErrorCode.NotAllowed);
            control.Start();
            host.Frame();
            Assert.Equal(DictationStatus.Denied, control.Status);
            Assert.Equal(DictationPillFace.Retry, control.PillEngine.ActiveFace);
            Assert.Contains("Microphone blocked", control.LastAnnouncement, StringComparison.Ordinal);

            var retryBtn = host.FindBySlot("arc-dictation-control-retry")!;
            host.KeyDown(retryBtn, PhysicalKey.Escape);
            Assert.Equal(DictationStatus.Idle, control.Status);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 4. DictationButton Integrated Composer, Live Word Fade, Shortcuts & Breakpoints ----

    [Fact]
    public void DictationButton_StreamsLiveWords_DistinctInterimInk_AndSelectiveCorrectedWordRefade()
    {
        var (host, composer, recognizer) = MountComposer(ArcMotionLevel.Full, setup: c => c.Text = "Note:");
        using (host)
        {
            composer.StartDictation();
            host.Frame();
            Assert.Equal(DictationStatus.Listening, composer.Status);

            var inputEl = (InputElement)host.FindBySlot("arc-dictation-button-input")!;
            Assert.True(inputEl.ReadOnly);

            int buildBeforeStream = composer.BuildCount;
            recognizer.Handlers!.OnTranscript("ship it", "on fry");
            host.Frame();

            // Zero DOM rebuilds when words stream in!
            Assert.Equal(buildBeforeStream, composer.BuildCount);
            var words = composer.FieldEngine.LiveWords;
            Assert.Equal(["ship", "it", "on", "fry"], words.Select(w => w.Text).ToArray());
            Assert.Equal([true, true, false, false], words.Select(w => w.IsFinal).ToArray());
            Assert.Equal("Note: ship it on fry", composer.FieldEngine.LaidOutText(composer.CurrentText));
            Assert.Equal("Note:", composer.CurrentText);

            // Fade all words to full opacity and paint -> settled and interim colors must differ (OKLab muted ink)
            for (int i = 0; i < 15; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(buildBeforeStream, composer.BuildCount);
            Assert.All(words, w => Assert.True(w.Opacity >= 0.99));
            using (var _ = host.RenderBitmap(Color.White)) { }
            Assert.NotEqual(words[0].LastPaintedColor, words[2].LastPaintedColor);

            // Corrected guess refades ONLY the changed word ("Friday"), leaving "ship", "it", "on" at opacity 1!
            recognizer.Handlers.OnTranscript("ship it", "on Friday");
            Assert.Equal(buildBeforeStream, composer.BuildCount);
            Assert.Equal(1.0, words[0].Opacity, precision: 3);
            Assert.Equal(1.0, words[1].Opacity, precision: 3);
            Assert.Equal(1.0, words[2].Opacity, precision: 3);
            Assert.True(words[3].Opacity < 0.5, $"Changed word should refade from 0, got {words[3].Opacity:F3}.");

            // Confirm commits combined text and restores focus + caret to end
            recognizer.Session.Final = "ship it on Friday";
            string? committed = null;
            composer.OnCommitted = t => committed = t;
            composer.ConfirmDictation();
            host.Frame();

            Assert.Equal(DictationStatus.Idle, composer.Status);
            Assert.Equal("Note: ship it on Friday", composer.CurrentText);
            Assert.Equal("ship it on Friday", committed);
            Assert.False(composer.FieldEngine.HasLive);
            Assert.False(inputEl.ReadOnly);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DictationButton_KeyboardWorkflow_EnterInserts_EscapeCancels_SendWhileListening_AndAsyncSend()
    {
        var (host, composer, recognizer) = MountComposer(ArcMotionLevel.Off);
        using (host)
        {
            var inputEl = (InputElement)host.FindBySlot("arc-dictation-button-input")!;
            inputEl.Focus();
            host.Frame();

            // Start dictation -> Enter from anywhere inserts
            composer.StartDictation();
            host.Frame();
            Assert.Equal(DictationStatus.Listening, composer.Status);
            host.KeyDown(inputEl, PhysicalKey.Enter);
            Assert.Equal(DictationStatus.Idle, composer.Status);
            Assert.Equal("hello there", composer.CurrentText);

            // Start again -> Escape cancels and discards live words
            composer.StartDictation();
            host.Frame();
            recognizer.Handlers!.OnTranscript("drop", "this");
            host.KeyDown(inputEl, PhysicalKey.Escape);
            Assert.Equal(DictationStatus.Idle, composer.Status);
            Assert.False(composer.FieldEngine.HasLive);
            Assert.Equal("hello there", composer.CurrentText);

            // Async OnSendRequested with Completion task shows spinner, clears on success
            var pending = new TaskCompletionSource();
            string? sent = null;
            composer.OnSendRequested = e =>
            {
                sent = e.Text;
                e.Completion = pending.Task;
            };
            host.KeyDown(inputEl, PhysicalKey.Enter);
            Assert.Equal("hello there", sent);
            Assert.True(composer.IsSending);
            Assert.Equal("hello there", composer.CurrentText);

            // Spin 60 frames during send -> 0 DOM rebuilds!
            int buildWhileSending = composer.BuildCount;
            for (int i = 0; i < 60; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(buildWhileSending, composer.BuildCount);

            pending.SetResult();
            host.Frame();
            Assert.False(composer.IsSending);
            Assert.Equal(string.Empty, composer.CurrentText);
            Assert.Equal("Message sent", composer.LastAnnouncement);

            // Send while listening confirms first then sends automatically
            sent = null;
            composer.OnSendRequested = e =>
            {
                sent = e.Text;
                e.Handled = true;
            };
            composer.StartDictation();
            host.Frame();
            composer.Send();
            host.Frame();
            Assert.Equal("hello there", sent);
            Assert.Equal(string.Empty, composer.CurrentText);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DictationButton_ResponsiveBreakpoints_Narrow_Compact_Tiny_AndUnavailableWithoutSimulation()
    {
        // Wide (600px) -> hints while listening; Narrow (440px) -> model stays; Compact (380px) -> short error; Tiny (340px) -> none
        var (host, composer, recognizer) = MountComposer(ArcMotionLevel.Off, setup: c => c.ContainerWidthOverride = 600);
        using (host)
        {
            Assert.Equal("model", composer.LabelKind);
            composer.StartDictation();
            host.Frame();
            Assert.Equal("hints", composer.LabelKind);
            composer.CancelDictation();
            host.Frame();

            composer.ContainerWidthOverride = 440;
            composer.StartDictation();
            host.Frame();
            Assert.True(composer.IsNarrow);
            Assert.False(composer.IsCompact);
            Assert.Equal("model", composer.LabelKind);
            composer.CancelDictation();
            host.Frame();

            composer.ContainerWidthOverride = 380;
            recognizer.StartFailure = new DictationException(DictationErrorCode.NotAllowed);
            composer.StartDictation();
            host.Frame();
            Assert.True(composer.IsCompact);
            Assert.Equal("error", composer.LabelKind);
            var errEl = host.FindBySlot("arc-dictation-button-error")!;
            Assert.Contains("Mic blocked", errEl.TextContent, StringComparison.Ordinal);
            composer.DismissError();
            recognizer.StartFailure = null;
            host.Frame();

            composer.ContainerWidthOverride = 340;
            composer.StartDictation();
            host.Frame();
            Assert.True(composer.IsTiny);
            Assert.Equal("none", composer.LabelKind);
            composer.CancelDictation();
            host.Frame();
        }

        // Explicitly disabling simulation (Simulation = null, Recognizer = null) -> DictationErrorCode.Unsupported
        using var host2 = new SpecialTestHost();
        DictationButton? plain = null;
        host2.Mount(new DictationButton
        {
            Simulation = null,
            Model = null,
            ModelName = null,
            OnReady = c => plain = c,
        });
        Assert.NotNull(plain);
        Assert.Equal("none", plain!.LabelKind);
        plain.StartDictation();
        host2.Frame();
        Assert.Equal(DictationStatus.Error, plain.Status);
        Assert.Equal(DictationErrorCode.Unsupported, plain.Error);
        Assert.Empty(host2.Diagnostics);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ComposerExample_ReservesTwoLinesAndSimulatesBothMicPermissions(bool blocked)
    {
        using var host = new SpecialTestHost(width: 340f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        DictationButton? composer = null;
        host.Mount(new DictationButton
        {
            Simulation = SimulatedDictationRecognizer.CreateComposer(deny: blocked),
            MinRows = 2,
            AccentPreset = ArcAccentPreset.Blue,
            OnReady = c => composer = c,
        });
        var field = host.FindBySlot("arc-dictation-button-field")!;
        float idle = field.GetBoundingClientRect().Height;
        Assert.Equal(58f, idle);
        composer!.StartDictation();
        host.AdvanceClock(4800);
        if (blocked)
        {
            Assert.Equal(DictationStatus.Denied, composer.Status);
            Assert.Equal(string.Empty, composer.CurrentText);
            return;
        }
        Assert.Equal(DictationStatus.Listening, composer.Status);
        Assert.True(field.GetBoundingClientRect().Height > idle);
        composer.ConfirmDictation();
        host.AdvanceClock(700);
        Assert.Contains("Q4 pricing review", composer.CurrentText);
        Assert.Contains("churn numbers from Stripe", composer.CurrentText);
    }

    [Theory]
    [InlineData(272, 182, 12, 16)]
    [InlineData(305, 215, 19, 16)]
    [InlineData(522, 216, 19, 16)]
    [InlineData(523, 216, 19, 13)]
    public void ComposerTracksAvailableSpaceAndEnablesSendOnlyAfterInsert(int width, int pill, int bars, int fontSize)
    {
        using var host = new SpecialTestHost(width, 600);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var composer = new DictationButton
        {
            Simulation = SimulatedDictationRecognizer.CreateComposer(),
            MinRows = 2,
        };
        host.Mount(composer);
        composer.StartDictation();
        for (int i = 0; i < 85; i++) host.AdvanceClock(16);
        var record = host.FindBySlot("arc-dictation-button-waveform")!.GetBoundingClientRect();
        var cancel = host.FindBySlot("arc-dictation-button-cancel")!.GetBoundingClientRect();
        Assert.Equal(pill, record.Width);
        Assert.Equal(record.X + 4, cancel.X);
        Assert.Equal(bars, composer.WaveformEngine.Count(record.Width - 122));
        Assert.Equal(fontSize, composer.FieldEngine.FontSize);
        Assert.False(host.FindBySlot("arc-dictation-button-input")!.IsTabStop);
        Assert.False(host.FindBySlot("arc-dictation-button-send")!.IsTabStop);
        composer.ConfirmDictation();
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.True(host.FindBySlot("arc-dictation-button-send")!.IsTabStop);
        Assert.True(host.FindBySlot("arc-dictation-button-input")!.IsTabStop);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. SimulatedDictationRecognizer Deterministic Streaming & AutoPlay ----

    [Fact]
    public void SimulatedRecognizer_StreamsGuessesCorrectsAndSettles_AndAutoPlayInterruptsOnTouch()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var sim = new SimulatedDictationRecognizer
        {
            Scripts = [[new DictationPhrase("ship on Friday", "ship on fry")]],
            StartDelay = TimeSpan.FromMilliseconds(100),
            WordInterval = TimeSpan.FromMilliseconds(80),
            FinalizeDelay = TimeSpan.FromMilliseconds(120),
        };
        var interims = new List<string>();
        bool ended = false;
        string? committed = null;
        double peakLevel = 0.0;
        DictationButton? composer = null;

        host.Mount(new DictationButton
        {
            Simulation = sim,
            AutoPlay = true,
            OnReady = c => composer = c,
            OnLiveTranscriptChanged = e => interims.Add(e.Interim),
            OnSpeechEnded = () => ended = true,
            OnCommitted = t => committed = t,
        });

        Assert.NotNull(composer);
        Assert.True(composer!.IsAutoPlaying);

        // Advance through AutoPlayIdle (1400ms) + StartDelay (100ms) + word streaming + correction + speechEnd
        for (int i = 0; i < 240 && !ended; i++)
        {
            host.AdvanceClock(16);
            peakLevel = Math.Max(peakLevel, composer.Level);
        }

        Assert.True(ended, "Simulated recognizer should reach SpeechEnded deterministically.");
        Assert.Contains("ship on fry", interims);
        Assert.Contains("ship on Friday", interims);
        Assert.True(peakLevel > 0.0, "Simulated recognizer should emit non-zero syllable audio levels.");

        // Advance through BeforeInsert (700ms) + FinalizeDelay (120ms) -> commits text!
        for (int i = 0; i < 80 && committed is null; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal("ship on Friday", committed);

        // Interrupt AutoPlay stops it permanently
        composer.InterruptAutoPlay();
        Assert.False(composer.IsAutoPlaying);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. EXTREME PERFORMANCE: 0 Per-Frame DOM Rebuilds & Zero Idle Timers ----

    [Fact]
    public void ZeroPerFrameDomRebuilds_Across150ListeningFrames_AndZeroIdleTimersWhenSettledPausedOrUnmounted()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var sim = new SimulatedDictationRecognizer
        {
            Scripts = s_scripts,
            StartDelay = TimeSpan.Zero,
            WordInterval = TimeSpan.FromMilliseconds(120),
            FinalizeDelay = TimeSpan.FromMilliseconds(300),
        };

        DictationButton? composer = null;
        host.Mount(new DictationButton
        {
            Simulation = sim,
            Model = new DictationModel("Atlas 3 Pro"),
            OnReady = c => composer = c,
        });
        Assert.NotNull(composer);

        // At rest (Idle): strictly ZERO active timers!
        Assert.False(composer!.IsLoopActive, "Idle DictationButton must have zero active timers.");

        // Start dictation -> Listening
        composer.StartDictation();
        host.Frame();
        Assert.Equal(DictationStatus.Listening, composer.Status);
        Assert.True(composer.IsLoopActive);

        // Snapshot BuildCount after entering Listening
        int buildsAtListenStart = composer.BuildCount;
        string initialTimer = composer.TimerText;
        double peakLevel = 0.0;

        // Run 150 consecutive 16ms frames (2.4 seconds):
        // waveform ring buffer travels, pulsing ring animates, pill width spring settles,
        // timer ticks 0:00 -> 0:01 -> 0:02, live words stream and fade in!
        for (int frame = 0; frame < 150; frame++)
        {
            host.AdvanceClock(16);
            peakLevel = Math.Max(peakLevel, composer.Level);
        }

        Assert.Equal(buildsAtListenStart, composer.BuildCount);
        Assert.NotEqual(initialTimer, composer.TimerText);
        Assert.True(peakLevel > 0.0);
        Assert.True(composer.FieldEngine.HasLive, "Live words should have streamed into the retained field surface.");

        // Confirm -> Processing: run 12 frames (192ms < 300ms FinalizeDelay) -> 0 DOM rebuilds while transcribing spinner rotates!
        composer.ConfirmDictation();
        host.Frame();
        Assert.Equal(DictationStatus.Processing, composer.Status);
        int buildsAtProcessing = composer.BuildCount;
        for (int frame = 0; frame < 12; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAtProcessing, composer.BuildCount);

        // Finish finalizing and let pill spring + waveform settle back to Idle -> zero active timers!
        for (int frame = 0; frame < 90; frame++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(DictationStatus.Idle, composer.Status);
        Assert.False(composer.IsLoopActive, "Settled Idle DictationButton must stop its UIClock timer cleanly.");

        // Unmount while actively listening cancels session and leaves zero active timers
        composer.StartDictation();
        host.Frame();
        Assert.True(composer.IsLoopActive);
        host.Root.Unmount();
        Assert.False(composer.IsLoopActive);
        Assert.Equal(DictationStatus.Idle, composer.Status);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 7. Light & Dark OKLCH Rasterization Across All Visual States ----

    [Theory]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Full)]
    [InlineData(ArcAppearance.Light, ArcMotionLevel.Reduced)]
    [InlineData(ArcAppearance.Dark, ArcMotionLevel.Off)]
    public void SoftwareRender_AllVisualStates_RenderDistinctCrispPixels_InLightAndDarkOklch(
        ArcAppearance appearance,
        ArcMotionLevel motion)
    {
        var clear = appearance == ArcAppearance.Dark ? new Color(0.05f, 0.05f, 0.06f, 1f) : Color.White;
        var (host, composer, recognizer) = MountComposer(motion, appearance);
        using (host)
        {
            // 1. Idle
            using (var idleBmp = host.RenderBitmap(clear))
            {
                Assert.True(SpecialTestHost.CountNonColorPixels(idleBmp, clear) > 400);
            }

            // 2. Listening (active waveform + timer + live words)
            composer.StartDictation();
            host.Frame();
            recognizer.Handlers!.OnLevel(0.85);
            recognizer.Handlers.OnTranscript("Ship v2.4", "today");
            for (int i = 0; i < 20; i++)
            {
                host.AdvanceClock(16);
            }
            using (var listenBmp = host.RenderBitmap(clear))
            {
                Assert.True(SpecialTestHost.CountNonColorPixels(listenBmp, clear) > 600);
            }

            // 3. Processing (transcribing spinner)
            recognizer.Session.HoldStop = true;
            composer.ConfirmDictation();
            host.Frame();
            host.AdvanceClock(48);
            using (var procBmp = host.RenderBitmap(clear))
            {
                Assert.True(SpecialTestHost.CountNonColorPixels(procBmp, clear) > 500);
            }
            recognizer.Session.PendingStop!.SetResult("Ship v2.4 today");
            host.Frame();

            // 4. Denied (NotAllowed -> Try again + MicOff + error message)
            recognizer.StartFailure = new DictationException(DictationErrorCode.NotAllowed);
            composer.StartDictation();
            host.Frame();
            using (var deniedBmp = host.RenderBitmap(clear))
            {
                Assert.True(SpecialTestHost.CountNonColorPixels(deniedBmp, clear) > 500);
            }

            Assert.Empty(host.Diagnostics);
        }
    }
}
