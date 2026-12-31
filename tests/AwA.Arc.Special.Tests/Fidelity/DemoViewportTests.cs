using AwA.Arc.Special.Ai;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class DemoViewportTests : IDisposable
{
    private const string SwitchName = "AwA.Arc.PauseOffscreenDemos";
    private readonly bool _previous = AppContext.TryGetSwitch(SwitchName, out bool value) && value;

    public DemoViewportTests() => AppContext.SetSwitch(SwitchName, true);

    public void Dispose() => AppContext.SetSwitch(SwitchName, _previous);

    private static SpecialTestHost BelowFold(Node demo)
    {
        var host = new SpecialTestHost(width: 880, height: 320);
        host.Mount(new Div
        {
            Style = "position: absolute; top: 500px; left: 20px; width: 800px;",
            Children = [demo],
        });
        host.AdvanceClock(80);
        return host;
    }

    private static void CheckSuspension(Node card, Func<bool> running)
    {
        using var host = BelowFold(card);
        Assert.False(running());
        host.AdvanceClock(2400);
        Assert.False(running());
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.True(running());
        host.Layout(880, 300);
        host.AdvanceClock(40);
        Assert.False(running());
        host.Root.Mount(new Div());
        host.Layout(880, 1200);
        Assert.False(running());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiveVisitors_RefreshesWallClockTimestampsOnReturn()
    {
        var now = DateTimeOffset.UnixEpoch.AddDays(1);
        var feed = new LiveVisitors
        {
            Count = 84,
            Now = () => now,
            Visitors = [new("seed", 51.51, -0.13)],
            Events = [new("event", "Signed up", "Berlin", "DE", now.AddSeconds(-12))],
        };
        using var host = BelowFold(feed);
        Assert.False(feed.IsLoopActive);
        Assert.Equal("12s", feed.EventsEngine.TimeTextOf("event"));

        now = now.AddMinutes(3);
        host.AdvanceClock(180000);
        Assert.False(feed.IsLoopActive);
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.True(feed.IsLoopActive);
        Assert.Equal("3m", feed.EventsEngine.TimeTextOf("event"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Handoff_TheControlledTransferBeamResumesAndAcceptsStateChanges()
    {
        var preview = new AgentHandoff { Stage = AgentHandoffStage.Transferring, ReplyEstimate = "2 min" };
        CheckSuspension(preview, () => preview.IsClockRunning);

        var card = new AgentHandoff { Stage = AgentHandoffStage.Transferring };
        using var host = BelowFold(card);
        card.Stage = AgentHandoffStage.Connected;
        Assert.Equal(AgentHandoffStage.Connected, card.DisplayedStage);
        host.Layout(880, 1200);
        Assert.Equal(AgentHandoffStage.Connected, card.DisplayedStage);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AiCommandPalette_PausesScriptWithoutBlockingExplicitAnswers()
    {
        var preview = new AiCommandPalette { Simulation = AiCommandPaletteSimulation.CreateDefault(), AutoPlay = true };
        CheckSuspension(preview, () => preview.HasActiveTimer);

        var palette = new AiCommandPalette { AutoPlay = true, AnswerProvider = _ => "A reply." };
        using var host = BelowFold(palette);
        palette.Ask("Ready?");
        Assert.True(palette.HasActiveTimer);
        for (int i = 0; i < 90 && palette.AnswerState != AiCommandPaletteAnswerState.Done; i++)
            host.AdvanceClock(16);
        Assert.Equal(AiCommandPaletteAnswerState.Done, palette.AnswerState);
        palette.StopWalkthroughForGood();
        host.Layout(880, 1200);
        Assert.False(palette.IsWalkthroughActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AiTranslate_SuspendsTourWithoutBlockingExplicitTranslation()
    {
        var preview = new AiTranslate { Simulation = AiTranslateSimulation.CreateDefault(), AutoPlay = true };
        CheckSuspension(preview, () => preview.HasActiveTimer);

        int completed = 0;
        var card = new AiTranslate
        {
            Simulation = AiTranslateSimulation.CreateDefault(),
            AutoPlay = true,
            OnTranslated = (_, _) => completed++,
        };
        using var host = BelowFold(card);
        card.SelectLanguage(AiTranslateLanguage.French);
        Assert.True(card.HasActiveTimer);
        for (int i = 0; i < 400 && completed == 0; i++)
            host.AdvanceClock(16);
        Assert.Equal(1, completed);
        Assert.Equal(AiTranslateState.Translated, card.State);
        Assert.False(card.EffectiveAutoPlay);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeycapKeyboard_SuspendsBlinkButStillHandlesWindowInput()
    {
        var keyboard = new KeycapKeyboard { Tracking = KeycapTracking.Window };
        using var host = BelowFold(keyboard);
        host.AdvanceClock(540);
        Assert.True(keyboard.IsCaretVisible);

        host.KeyDown(null, AwAUI.Platform.PhysicalKey.KeyH, "h");
        Assert.Equal("h", keyboard.CurrentValue);
        host.AdvanceClock(610);
        host.AdvanceClock(540);
        Assert.True(keyboard.IsCaretVisible);

        host.Layout(880, 1200);
        host.AdvanceClock(540);
        Assert.False(keyboard.IsCaretVisible);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GenerationStats_SuspendsOnlySimulatedStreams()
    {
        var preview = new GenerationStats { Simulation = GenerationStatsSimulation.CreateDefault(), AutoPlay = true };
        CheckSuspension(preview, () => preview.IsClockActive);

        var card = new GenerationStats { Status = GenerationStatus.Streaming, StartedAt = DateTimeOffset.UtcNow };
        using var host = BelowFold(card);
        Assert.True(card.IsClockActive);
        host.AdvanceClock(2400);
        Assert.True(card.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RedactionDemoSleepsAndAnExplicitScanKeepsWorking()
    {
        var preview = new PiiRedaction { Simulation = PiiRedactionSimulation.CreateDefault(), AutoPlay = true };
        CheckSuspension(preview, () => preview.HasActiveLoop);

        var card = new PiiRedaction { Simulation = PiiRedactionSimulation.CreateDefault(), AutoPlay = true };
        using var host = BelowFold(card);
        card.Scan();
        for (int i = 0; i < 110; i++) host.AdvanceClock(16);
        Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);
        Assert.True(card.HasTakenOver);
        host.Layout(880, 1240);
        host.AdvanceClock(2000);
        Assert.Equal(PiiRedactionPhase.Redacted, card.Phase);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ConnectorPreviewDefersNewStepsButFinishesTheCurrentConnection()
    {
        var preview = new ConnectorSetup { Simulation = ConnectorSetupSimulation.CreateDefault() };
        using var host = BelowFold(preview);
        host.AdvanceClock(1500);
        Assert.True(preview.IsAutoPlaying);
        Assert.False(preview.IsAnimationLoopActive);
        Assert.Equal(ConnectorPhase.Idle, preview.GetPhase("chat"));
        host.Layout(880, 1200);
        host.AdvanceClock(200);
        Assert.Equal(ConnectorPhase.Redirecting, preview.GetPhase("chat"));
        host.Layout(880, 320);
        for (int tick = 0; tick < 170; tick++) host.AdvanceClock(40);
        Assert.Equal(ConnectorPhase.Connected, preview.GetPhase("chat"));
        Assert.Equal(ConnectorPhase.Idle, preview.GetPhase("crm"));
        Assert.False(preview.IsAnimationLoopActive);
        preview.StopAutoPlay();
        host.Layout(880, 1200);
        host.AdvanceClock(3000);
        Assert.Equal(ConnectorPhase.Idle, preview.GetPhase("crm"));
        Assert.False(preview.IsAutoPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReferralBeatsPauseOutsideTheViewport()
    {
        var card = new ReferralCard { Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true) };
        CheckSuspension(card, () => card.HasActiveLoop);
    }

    [Fact]
    public async Task PendingReferralSendsStillCompleteOutsideTheViewport()
    {
        var card = new ReferralCard { Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true) };
        using var host = BelowFold(card);
        Assert.Equal(1, card.AddAddresses(["person@example.org"]));
        var send = card.SendAsync();
        Assert.True(card.IsSending);
        host.AdvanceClock(1000);
        await send.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(card.IsSending);
        Assert.Empty(card.Chips);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SimulatedToastsAndRouterCanSleep()
    {
        var toast = new SocialProofToast { Simulation = SocialProofToastSimulation.CreateSample() };
        CheckSuspension(toast, () => toast.HasActiveLoop);
        var router = new TicketRouter { Simulation = TicketRouterSimulation.CreateDefault(), AutoPlay = true };
        CheckSuspension(router, () => router.HasActiveAnimationLoop);
    }

    [Fact]
    public void LoadingContentCanSleepWithoutInterruptingInput()
    {
        var prompts = new StarterPrompts { IsLoading = true };
        CheckSuspension(prompts, () => prompts.HasActiveLoop);
        var sources = new SourceCards { Status = SourceCardsStatus.Searching, Total = 6 };
        CheckSuspension(sources, () => sources.HasActiveTimer);
        var sketch = new SketchToImage { IsLooping = true };
        CheckSuspension(sketch, () => sketch.IsLoopActive);
    }

    [Fact]
    public void OrbSleepsWithoutAFeedAndPreservesInputClocks()
    {
        var demo = new VoiceOrb();
        CheckSuspension(demo, () => demo.IsLooping);

        var source = new TestLevels();
        var live = new VoiceOrb { State = VoiceOrbState.Listening, LevelSource = source };
        using var host = BelowFold(live);
        int calls = source.Reads;
        host.AdvanceClock(160);
        Assert.True(source.Reads > calls);
        Assert.True(live.IsLooping);
        Assert.Empty(host.Diagnostics);
    }

    private sealed class TestLevels : IVoiceOrbLevelSource
    {
        public int Reads { get; private set; }

        public double ReadInput(double seconds)
        {
            Reads++;
            return 0.5;
        }

        public double ReadOutput(double seconds) => 0;
    }

    [Fact]
    public void HiddenSpoilerCanStillBeRevealed()
    {
        var dust = new SpoilerDust { Text = "Preview" };
        using var host = BelowFold(dust);
        Assert.Equal(0, host.Clock.PendingCount);
        host.Layout(880, 1200);
        host.AdvanceClock(120);
        Assert.True(host.Clock.PendingCount > 0);
        host.Layout(880, 300);
        host.AdvanceClock(100);
        Assert.Equal(0, host.Clock.PendingCount);
        dust.Reveal();
        for (int i = 0; i < 30; i++) host.AdvanceClock(70);
        Assert.Equal(SpoilerDustPhase.Revealed, dust.Phase);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiveRangePausesItsPulse()
    {
        using var host = BelowFold(new WindowRange { IsLive = true });
        host.AdvanceClock(450);
        Assert.Equal(0, host.Clock.PendingCount);
        host.Layout(880, 1200);
        host.AdvanceClock(60);
        Assert.True(host.Clock.PendingCount > 0);
        host.Layout(880, 300);
        host.AdvanceClock(60);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StoryProgressDependsOnVisibleTime()
    {
        var cache = new PromptCache();
        Check(cache, () => cache.StoryTime);
        var reasoning = new ReasoningTree();
        Check(reasoning, () => reasoning.StoryTime);
        var decode = new SpeculativeDecoding();
        Check(decode, () => decode.StoryTime);
        var code = new CodeMagicMove();
        Check(code, () => code.RestTime / 1000.0);

        static void Check(Node demo, Func<double> elapsed)
        {
            using var host = BelowFold(demo);
            double before = elapsed();
            host.AdvanceClock(2800);
            Assert.Equal(before, elapsed());
            host.Layout(880, 1200);
            host.AdvanceClock(48);
            Assert.InRange(Math.Abs(elapsed() - before), 0.001, 0.08);
            host.Layout(880, 320);
            host.AdvanceClock(80);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void CodeSuggestionAndRestingLockReleaseTheirClocks()
    {
        var demo = new CodeSuggestion { Simulation = CodeSuggestionSimulation.FetchInvoice };
        CheckSuspension(demo, () => demo.IsClockActive);
        var padlock = new PadlockToggle();
        CheckSuspension(padlock, () => padlock.IsLoopRunning);
    }

    [Fact]
    public void SleepingWheelStillCompletesRequestedSpin()
    {
        int result = -1;
        var wheel = new PrizeWheel
        {
            Duration = TimeSpan.FromSeconds(1),
            RandomSource = () => 0.5,
            OnSpinCompleted = (index, _) => result = index,
        };
        using var host = BelowFold(wheel);
        double before = wheel.Rotation;
        host.AdvanceClock(800);
        Assert.Equal(before, wheel.Rotation);
        host.Layout(880, 1350);
        host.AdvanceClock(120);
        Assert.NotEqual(before, wheel.Rotation);
        host.Layout(880, 300);
        host.AdvanceClock(120);
        wheel.SpinTo(2);
        Assert.True(wheel.IsSpinning);
        for (int i = 0; i < 140 && result < 0; i++) host.AdvanceClock(60);
        Assert.Equal(2, result);
        Assert.False(wheel.IsSpinning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void IdleEffectsStopSchedulingFramesUntilRevealed()
    {
        Check(new ArmingSwitch());
        Check(new GestureOnboarding());
        Check(new InkFluid());
        Check(new ChargeSession());
        Check(new TypewriterTerminal { IsLooping = true });

        static void Check(Node card)
        {
            using var host = BelowFold(card);
            host.AdvanceClock(800);
            Assert.Equal(0, host.Clock.PendingCount);
            host.Layout(880, 1300);
            host.AdvanceClock(100);
            Assert.True(host.Clock.PendingCount > 0, card.GetType().Name);
            host.Layout(880, 320);
            host.AdvanceClock(800);
            Assert.Equal(0, host.Clock.PendingCount);
            host.Root.Mount(new Div());
            host.Layout(880, 1300);
            Assert.Equal(0, host.Clock.PendingCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void CountdownSkipsOnlyTheHiddenDigitTransition()
    {
        int completed = 0;
        using var host = BelowFold(new Countdown
        {
            Duration = TimeSpan.FromSeconds(5),
            OnCompleted = () => completed++,
        });
        // Minutes do not change here. Only the seconds component rebuilds.
        bool SecondsRoll()
        {
            var seconds = host.FindAllBySlot("arc-countdown-segment")[^1];
            return HasReel(seconds);
        }
        static bool HasReel(Element element) =>
            element.GetAttribute("class")?.Contains("arc-digit-reel", StringComparison.Ordinal) == true ||
            element.Children.Any(HasReel);
        host.AdvanceClock(1100);
        Assert.False(SecondsRoll());
        host.Layout(880, 1200);
        host.AdvanceClock(1100);
        Assert.True(SecondsRoll());
        host.Layout(880, 300);
        host.AdvanceClock(1100);
        Assert.False(SecondsRoll());
        Assert.Equal(0, completed);
        host.AdvanceClock(1650);
        Assert.Equal(1, completed);
        host.Layout(880, 1200);
        host.AdvanceClock(2500);
        Assert.Equal(1, completed);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PendingMeetingAndGhostPauseOnlyAnimation()
    {
        var card = new MeetingSummary { Status = MeetingSummaryStatus.Summarizing };
        CheckSuspension(card, () => card.HasActiveAnimationLoop);
        var ghost = new GhostMascot();
        CheckSuspension(ghost, () => ghost.IsLoopActive);
    }

    [Fact]
    public void ProviderShimmersAndSimulationWaitForVisibility()
    {
        var loading = new ProviderKeys { IsLoading = true };
        CheckSuspension(loading, () => loading.HasActiveTimer);
        var status = new ProviderStatus();
        CheckSuspension(status, () => status.HasActiveTimer);
        var skeleton = new ProviderStatus { IsLoading = true, Providers = [] };
        CheckSuspension(skeleton, () => skeleton.HasActiveTimer);
    }

    [Fact]
    public void ProviderRefreshHandlerRetainsItsIntervalOffscreen()
    {
        int refreshes = 0;
        var status = new ProviderStatus
        {
            Providers = [],
            RefreshInterval = TimeSpan.FromSeconds(1),
            OnRefresh = () => refreshes++,
        };
        using var host = BelowFold(status);
        Assert.True(status.HasActiveTimer);
        for (int i = 0; i < 13; i++) host.AdvanceClock(80);
        Assert.Equal(1, refreshes);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DnsReplayDoesNotAccumulateTimeOutsideTheViewport()
    {
        var demo = new DnsResolution { IsLooping = true };
        using var host = BelowFold(demo);
        double at = demo.StoryTime;
        host.AdvanceClock(2300);
        Assert.Equal(at, demo.StoryTime);
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.InRange(demo.StoryTime - at, 0.001, 0.04);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MascotsSleepAndResumeWithoutLeakingTimers()
    {
        var spark = new AiSpark { Status = AiSparkStatus.Writing };
        CheckSuspension(spark, () => spark.IsLoopActive);
        var cube = new CubeMascot();
        CheckSuspension(cube, () => cube.IsTimerActive);
        var mascot = new AiMascot();
        CheckSuspension(mascot, () => mascot.IsLooping);
        var blocks = new BuildingBlocks();
        CheckSuspension(blocks, () => blocks.IsLoopActive);
    }

    [Fact]
    public void SimulatedVisitorsSleepButPushedArrivalsKeepTheirLifetime()
    {
        var visitors = new LiveVisitors { Simulation = LiveVisitorsSimulation.CreateDefault(5) };
        CheckSuspension(visitors, () => visitors.IsLoopActive);

        var feed = new LiveVisitors { Simulation = LiveVisitorsSimulation.CreateDefault(6) };
        using var host = BelowFold(feed);
        Assert.False(feed.IsLoopActive);
        feed.PushVisitor(31.2, 121.5);
        host.AdvanceClock(80);
        Assert.True(feed.IsLoopActive);
        for (int i = 0; i < 75; i++) host.AdvanceClock(100);
        Assert.False(feed.IsLoopActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AgentLoopResumesAtNextStep()
    {
        var agent = new AgentLoop { IsLooping = true };
        using var host = BelowFold(agent);
        Assert.True(agent.IsPlaying);
        double start = agent.StoryTime;
        host.AdvanceClock(2500);
        Assert.Equal(start, agent.StoryTime);
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.InRange(agent.StoryTime - start, 0.001, 0.05);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BranchGraphDoesNotSkipItsSweep()
    {
        var graph = new BranchGraph();
        using var host = BelowFold(graph);
        Assert.True(graph.StageEngine.IsSweeping);
        double start = graph.StageEngine.RemainingSeconds;
        for (int i = 0; i < 12; i++) host.AdvanceClock(80);
        Assert.Equal(start, graph.StageEngine.RemainingSeconds);
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.InRange(start - graph.StageEngine.RemainingSeconds, 0.001, 0.05);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MixtureOfExpertsUsesVisibleTime()
    {
        var demo = new MixtureOfExperts();
        using var host = BelowFold(demo);
        Assert.True(demo.IsPlaying);
        var start = demo.CurrentMoment;
        host.AdvanceClock(3500);
        Assert.Equal(start, demo.CurrentMoment);
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.InRange(demo.CurrentMoment.Local - start.Local, 0.001, 0.05);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HandoffScriptWaitsForVisibilityAndStopsOnUnmount()
    {
        var sim = AgentHandoffSimulation.CreateDefault();
        var card = new AgentHandoff { Simulation = sim };
        using var host = BelowFold(card);
        Assert.False(card.IsClockRunning);
        host.AdvanceClock(3000);
        Assert.Empty(sim.Messages);
        host.Layout(880, 502);
        Assert.True(card.IsClockRunning);
        host.AdvanceClock(32);
        Assert.Empty(sim.Messages);
        for (int i = 0; i < 8; i++) host.AdvanceClock(80);
        Assert.Single(sim.Messages);
        host.Layout(880, 300);
        host.AdvanceClock(48);
        Assert.False(card.IsClockRunning);
        host.Root.Mount(new Div());
        host.Layout(880, 1100);
        Assert.False(sim.IsPlaying);
        Assert.False(card.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void HandoffLeavingTheDemoKeepsItsTransferDeadline()
    {
        var sim = AgentHandoffSimulation.CreateDefault();
        var card = new AgentHandoff { Simulation = sim };
        using var host = BelowFold(card);
        card.Simulation = null;
        Assert.False(sim.IsPlaying);
        card.RequestHuman();
        Assert.Equal(AgentHandoffStage.Transferring, card.DisplayedStage);
        host.AdvanceClock(1500);
        Assert.Equal(AgentHandoffStage.Connected, card.DisplayedStage);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReplaySleepsAndResumesAtTheSamePositionWhenPartlyVisible()
    {
        var timeline = new AgentTimeline { Run = AgentTimelineRun.CreateIncidentRun() };
        using var host = BelowFold(timeline);
        Assert.False(timeline.IsTimerActive);
        double pausedAt = timeline.WallTime;
        host.AdvanceClock(2500);
        Assert.Equal(pausedAt, timeline.WallTime);
        host.Layout(880, 502);
        Assert.True(timeline.IsTimerActive);
        host.AdvanceClock(32);
        Assert.InRange(timeline.WallTime - pausedAt, 0.01, 0.05);
        host.Layout(880, 300);
        host.AdvanceClock(32);
        Assert.False(timeline.IsTimerActive);
        host.Root.Mount(new Div());
        host.Layout(880, 1200);
        Assert.False(timeline.IsTimerActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiveTimelineKeepsItsClock()
    {
        var timeline = new AgentTimeline { Run = AgentTimelineRun.CreateIncidentRun(), IsLive = true };
        using var host = BelowFold(timeline);
        Assert.True(timeline.IsTimerActive);
        Assert.True(timeline.WallTime > 0);
    }

    [Fact]
    public void SimulatedStreamSleepsButStillCompletesInRealTime()
    {
        DateTimeOffset utc = DateTimeOffset.UnixEpoch;
        int completed = 0;
        var timeline = new AgentTimeline { AutoPlay = false, Clock = () => utc, OnCompleted = () => completed++ };
        using var host = BelowFold(timeline);
        var source = AgentTimelineRun.CreateRefundRun();
        using var driver = new AgentTimelineLiveDriver(source, () => utc);
        driver.Start(timeline);
        host.AdvanceClock(80);
        Assert.True(driver.IsRunning);
        Assert.False(timeline.IsTimerActive);
        utc = utc.AddSeconds(1);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(timeline.IsTimerActive);
        Assert.Equal(1.0, timeline.CurrentTime);
        host.Layout(880, 320);
        host.AdvanceClock(80);
        Assert.False(timeline.IsTimerActive);
        utc = utc.AddMinutes(1);
        host.AdvanceClock(200);
        Assert.False(driver.IsRunning);
        Assert.False(timeline.IsLive);
        Assert.Equal(1, completed);
        Assert.Equal(source.Spans.Count, driver.LiveRun.Spans.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SpeechDemoDoesNotPrepareOrPlayUntilVisible()
    {
        var player = new SpeechPlayer { Simulation = SpeechSimulation.CreateDefaultSample() };
        using var host = BelowFold(player);
        Assert.False(player.HasActiveTimer);
        host.AdvanceClock(5000);
        Assert.Equal(TimeSpan.Zero, player.Position);
        host.Layout(880, 1200);
        for (int i = 0; i < 16; i++) host.AdvanceClock(80);
        Assert.True(player.HasActiveTimer);
        Assert.True(player.Position > TimeSpan.Zero);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SpeechFromCustomSynthesizerRemainsInSyncWithAudio()
    {
        var audio = new TestAudio();
        var player = new SpeechPlayer
        {
            Simulation = SpeechSimulation.CreateDefaultSample(),
            Synthesize = _ => Task.FromResult(new SpeechAudio { Audio = audio }),
        };
        using var host = BelowFold(player);
        player.Play();
        host.AdvanceClock(100);
        Assert.True(player.HasActiveTimer);
        audio.Position = TimeSpan.FromSeconds(2);
        host.AdvanceClock(100);
        Assert.Equal(audio.Position, player.Position);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ScriptedWritingWaitsForTheViewport()
    {
        var editor = new GhostText { Simulation = GhostTextSimulation.CreateDefault() };
        using var host = BelowFold(editor);
        Assert.False(editor.IsClockRunning);
        host.Layout(880, 1200);
        Assert.True(editor.IsClockRunning);
        host.AdvanceClock(50);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DrawingIntroWaitsThenContinues()
    {
        var board = new CursorTrailDraw();
        using var host = BelowFold(board);
        var before = board.CursorPosition;
        for (int i = 0; i < 10; i++) host.AdvanceClock(80);
        Assert.Equal(before, board.CursorPosition);
        host.Layout(880, 1200);
        for (int i = 0; i < 10; i++) host.AdvanceClock(80);
        Assert.NotEqual(before, board.CursorPosition);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MascotStopsAndWakes()
    {
        var mascot = new PixelMascot();
        using var host = BelowFold(mascot);
        Assert.False(mascot.IsTimerActive);
        host.Layout(880, 1200);
        Assert.True(mascot.IsTimerActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OffscreenMascotFollowsSharedStatusWithoutAPerSpriteAnimationTimer()
    {
        using var loop = new PixelMascotLoop();
        int changes = 0;
        var mascot = new PixelMascot { Loop = loop, OnShownStatusChanged = _ => changes++ };
        using var host = BelowFold(mascot);
        Assert.True(loop.IsTimerActive);
        Assert.False(mascot.IsTimerActive);
        int before = changes;
        loop.Advance();
        Assert.Equal(loop.Status, mascot.ShownStatus);
        Assert.Equal(before + 1, changes);
        Assert.False(mascot.IsTimerActive);
        host.Layout(880, 1200);
        Assert.True(mascot.IsTimerActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DecorativeLoadersWakeWithoutASecondAnimationLoop()
    {
        var dots = new DotMatrixLoader();
        var morph = new MorphLoader();
        using var host = BelowFold(new Div { Children = [dots, morph] });
        Assert.False(dots.IsLooping);
        Assert.False(morph.IsLooping);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(dots.IsLooping);
        Assert.True(morph.IsLooping);
        host.Layout(880, 320);
        host.AdvanceClock(60);
        Assert.False(dots.IsLooping);
        Assert.False(morph.IsLooping);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ScriptedDictationDoesNotCountTimeSpentBelowFold()
    {
        var demo = new DictationButton { AutoPlay = true };
        using var host = BelowFold(demo);
        Assert.False(demo.IsLoopActive);
        host.AdvanceClock(5000);
        host.Layout(880, 1200);
        Assert.True(demo.IsLoopActive);
        Assert.True(demo.IsAutoPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OrbitAnimationPreservesItsPosition()
    {
        var orbit = new OrbitLogos();
        using var host = BelowFold(orbit);
        var before = orbit.Simulation.RingAngle(0);
        host.AdvanceClock(5000);
        Assert.Equal(before, orbit.Simulation.RingAngle(0));
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.NotEqual(before, orbit.Simulation.RingAngle(0));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ModelAnimationPreservesItsPosition()
    {
        var demo = new ModelTraining();
        using var host = BelowFold(demo);
        var before = demo.WallTime;
        host.AdvanceClock(5000);
        Assert.Equal(before, demo.WallTime);
        host.Layout(880, 1200);
        host.AdvanceClock(32);
        Assert.InRange(demo.WallTime - before, 0.01, 0.04);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TrainingSimulationRunsWhenVisible()
    {
        var run = new TrainingRun();
        using var host = BelowFold(run);
        Assert.True(run.IsSimulated);
        Assert.False(run.HasActiveTimer);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(run.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FixedTrainingSnapshotDefersAnimationButAcceptsDataWhileOffscreen()
    {
        var run = new TrainingRun { AutoPlay = false, Status = TrainingRunStatus.Running };
        using var host = BelowFold(run);
        Assert.False(run.IsSimulated);
        Assert.False(run.HasActiveTimer);
        run.Status = TrainingRunStatus.Queued;
        host.AdvanceClock(80);
        Assert.False(run.HasActiveTimer);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(run.HasActiveTimer);
        Assert.Equal(TrainingRunStatus.Queued, run.Status);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OffscreenStatusStopsRenderingButStillReceivesUpdates()
    {
        var status = new AgentStatus { Status = AgentStatusRunState.Running };
        using var host = BelowFold(status);
        Assert.False(status.IsClockRunning);
        status.Status = AgentStatusRunState.WaitingApproval;
        host.AdvanceClock(80);
        Assert.False(status.IsClockRunning);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(status.IsClockRunning);
        Assert.Equal(AgentStatusRunState.WaitingApproval, status.Status);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ControlledImageStopsDrawingOffscreenAndResumesWithLatestStatus()
    {
        var image = new ImageReveal { Status = ImageRevealStatus.Generating };
        using var host = BelowFold(image);
        Assert.False(image.IsLoopActive);
        image.Progress = 0.55f;
        host.AdvanceClock(80);
        Assert.False(image.IsLoopActive);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(image.IsLoopActive);
        Assert.Equal(ImageRevealStatus.Generating, image.ActualStatus);
        Assert.Equal(0.55f, image.Progress);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ToolGroupShimmerWaitsForVisibility()
    {
        var item = new ToolCallItem("a", "Search", "Searching", ToolCallStatus.Running, []);
        var group = new ToolCallGroup { Items = [item] };
        using var host = BelowFold(group);
        Assert.False(group.IsClockRunning);
        host.Layout(880, 1200);
        host.AdvanceClock(40);
        Assert.True(group.IsClockRunning);
        host.Layout(880, 320);
        host.AdvanceClock(80);
        Assert.False(group.IsClockRunning);
        Assert.Empty(host.Diagnostics);
    }

    private sealed class TestAudio : ISpeechAudio
    {
        public TimeSpan Position { get; set; }
        public TimeSpan Duration => TimeSpan.FromSeconds(20);
        public double Rate { get; set; } = 1;
        public void Play() { }
        public void Pause() { }
        public void Seek(TimeSpan position) => Position = position;
    }
}
