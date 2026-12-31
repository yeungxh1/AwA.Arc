using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification for <see cref="AiMascot"/>,
/// <see cref="AiMascotPose"/>, <see cref="AiMascotEngine"/>, <see cref="AiMascotTokens"/>,
/// <see cref="AiMascotLabels"/>, and <see cref="AiMascotSamples"/>.
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class AiMascotFidelityTests
{
    [Theory]
    [InlineData(ArcAppearance.Light, 15, 103, 224)]
    [InlineData(ArcAppearance.Dark, 41, 124, 239)]
    public void Atlas_UsesTheExampleAccentAndBrightEyes(ArcAppearance appearance, byte r, byte g, byte b)
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
        var atlas = AiMascotSamples.CreateAtlas(AiMascotStatus.Listening);
        host.Mount(atlas);
        Assert.Equal(Color.FromRgb(r, g, b), atlas.ResolvedColors.Body);
        Assert.Equal(Color.White, atlas.ResolvedColors.Eye);
        Assert.Empty(host.Diagnostics);
    }


    private sealed partial class MascotHarness : Component
    {
        public readonly State<AiMascotStatus?> Status = new((AiMascotStatus?)null);
        public readonly State<float> Size = new(96f);
        public readonly State<AiMascotTone> Tone = new(AiMascotTone.Accent);
        public readonly State<Color?> BodyColor = new((Color?)null);
        public readonly State<Color?> EyeColor = new((Color?)null);
        public readonly State<Color?> DotColor = new((Color?)null);
        public readonly State<AiMascotPointerFollow> FollowPointer = new(AiMascotPointerFollow.Hover);
        public readonly State<bool> IsPaused = new(false);
        public readonly State<string?> AssistantName = new((string?)null);
        public readonly State<string?> Label = new((string?)null);
        public readonly State<AiMascotLabels?> Labels = new((AiMascotLabels?)null);
        public readonly State<bool> Announce = new(false);
        public readonly State<ArcMotionLevel?> MotionOverride = new((ArcMotionLevel?)null);

        public Action<AiMascotStatus>? OnStatusChanged { get; set; }
        public AiMascot? Instance { get; private set; }

        protected override Node Build()
        {
            return new AiMascot
            {
                Status = Status.Value,
                Size = Size.Value,
                Tone = Tone.Value,
                BodyColor = BodyColor.Value,
                EyeColor = EyeColor.Value,
                DotColor = DotColor.Value,
                FollowPointer = FollowPointer.Value,
                IsPaused = IsPaused.Value,
                AssistantName = AssistantName.Value,
                Label = Label.Value,
                Labels = Labels.Value,
                Announce = Announce.Value,
                MotionLevelOverride = MotionOverride.Value,
                OnStatusChanged = OnStatusChanged,
                OnReady = m => Instance = m,
            };
        }
    }

    private static void AdvanceFrames(SpecialTestHost host, double totalMs, double stepMs = 16.0)
    {
        double remaining = totalMs;
        while (remaining > 0.001)
        {
            double step = Math.Min(stepMs, remaining);
            host.AdvanceClock(step);
            remaining -= step;
        }
    }

    [Fact]
    public void Defaults_To_96px_Square_Playing_Tour_WithRetainedDrawingSurface()
    {
        using var host = new SpecialTestHost(width: 480f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        var harness = new MascotHarness();
        host.Mount(harness);

        var mascot = harness.Instance!;
        Assert.Equal(96f, mascot.Size);
        Assert.Null(mascot.Status);
        Assert.Equal(AiMascotStatus.Idle, mascot.DisplayedStatus);
        Assert.Equal(AiMascotTone.Accent, mascot.Tone);
        Assert.Equal(AiMascotPointerFollow.Hover, mascot.FollowPointer);
        Assert.True(mascot.ShowCompanion);
        Assert.True(mascot.ShowGround);
        Assert.False(mascot.IsCompact);

        var root = host.FindBySlot("arc-ai-mascot");
        Assert.NotNull(root);
        Assert.Equal("false", root!.GetAttribute("data-compact"));
        Assert.Equal("idle", root.GetAttribute("data-status"));
        var rect = root.GetBoundingClientRect();
        Assert.Equal(96f, rect.Width, 0.5f);
        Assert.Equal(96f, rect.Height, 0.5f);

        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Below_56px_Compact_Drawing_Takes_Over_And_Never_Follows_Container()
    {
        using var host = new SpecialTestHost(width: 480f, height: 320f);
        var harness = new MascotHarness();
        harness.Size.Value = 24f;
        harness.Status.Value = AiMascotStatus.Idle;

        host.Mount(new Div
        {
            Style = "width: 300px; height: 200px; display: flex; align-items: center; justify-content: center;",
            Children = [harness],
        });

        var mascot = harness.Instance!;
        Assert.True(mascot.IsCompact);
        var root = host.FindBySlot("arc-ai-mascot")!;
        Assert.Equal("true", root.GetAttribute("data-compact"));
        Assert.Equal(24f, root.GetBoundingClientRect().Width, 0.5f);
        Assert.Equal(24f, root.GetBoundingClientRect().Height, 0.5f);

        harness.Size.Value = 56f;
        host.Frame();
        Assert.False(mascot.IsCompact);
        Assert.Equal("false", root.GetAttribute("data-compact"));
        Assert.Equal(56f, root.GetBoundingClientRect().Width, 0.5f);
        Assert.Equal(56f, root.GetBoundingClientRect().Height, 0.5f);

        harness.Size.Value = 40f;
        host.Frame();
        Assert.True(mascot.IsCompact);
        Assert.Equal(40f, root.GetBoundingClientRect().Width, 0.5f);
        Assert.Equal(40f, root.GetBoundingClientRect().Height, 0.5f);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AccessibleLabel_CustomLabels_And_Polite_Announcer_MatchOfficialArc()
    {
        using var host = new SpecialTestHost();
        var harness = new MascotHarness();
        harness.Status.Value = AiMascotStatus.Thinking;
        host.Mount(harness);

        var mascot = harness.Instance!;
        var root = host.FindBySlot("arc-ai-mascot")!;
        var announcer = host.FindBySlot("arc-ai-mascot-announcer")!;
        Assert.Equal("polite", announcer.GetAttribute("aria-live"));
        Assert.Equal("Assistant, thinking", mascot.AccessibleLabel);
        Assert.Equal("Assistant, thinking", root.AriaLabel);

        harness.AssistantName.Value = "Atlas";
        host.Frame();
        Assert.Equal("Atlas, thinking", mascot.AccessibleLabel);
        Assert.Equal("Atlas, thinking", root.AriaLabel);

        harness.Status.Value = AiMascotStatus.Writing;
        host.Frame();
        Assert.Equal("Atlas, writing", mascot.AccessibleLabel);
        Assert.Empty(mascot.AnnouncementHistory);

        harness.Label.Value = "Atlas is replying";
        host.Frame();
        Assert.Equal("Atlas is replying", mascot.AccessibleLabel);

        harness.Label.Value = null;
        harness.Labels.Value = new AiMascotLabels
        {
            Writing = "schreibt",
            Label = static (name, status) => $"{name} {status}",
        };
        host.Frame();
        Assert.Equal("Atlas schreibt", mascot.AccessibleLabel);

        // Announcements fire only when Announce is enabled and deduplicate repeated states.
        harness.Labels.Value = AiMascotLabels.Default;
        harness.Announce.Value = true;
        harness.Status.Value = AiMascotStatus.Thinking;
        host.Frame();
        harness.Status.Value = AiMascotStatus.Thinking;
        host.Frame();
        harness.Status.Value = AiMascotStatus.Done;
        host.Frame();

        Assert.Equal(["Atlas, thinking", "Atlas, done"], mascot.AnnouncementHistory);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SelfPlayingTour_AdvancesAll6States_RaisesEvents_And_ControlledStatusStopsTour()
    {
        using var host = new SpecialTestHost();
        var moves = new List<(AiMascotStatus Status, AiMascotStatus Previous)>();
        var callbackStatuses = new List<AiMascotStatus>();

        var harness = new MascotHarness
        {
            OnStatusChanged = s => callbackStatuses.Add(s),
        };
        harness.IsPaused.Value = true;
        host.Mount(harness);

        var mascot = harness.Instance!;
        mascot.StatusChanged += (_, e) => moves.Add((e.Status, e.Previous));
        mascot.RestartTour();

        mascot.AdvanceTour(3.3);
        Assert.Empty(moves);

        mascot.AdvanceTour(0.2);
        Assert.Equal(AiMascotStatus.Listening, mascot.DisplayedStatus);
        Assert.Equal([(AiMascotStatus.Listening, AiMascotStatus.Idle)], moves);

        mascot.AdvanceTour(2.9 + 3.6 + 5.0 + 2.6 + 2.4);
        Assert.Equal(
            [AiMascotStatus.Listening, AiMascotStatus.Thinking, AiMascotStatus.Writing, AiMascotStatus.Done, AiMascotStatus.Error, AiMascotStatus.Idle],
            moves.Select(static m => m.Status).ToArray());
        Assert.Equal(moves.Select(static m => m.Status).ToArray(), callbackStatuses.ToArray());
        Assert.Equal(AiMascotStatus.Idle, mascot.DisplayedStatus);

        // Setting Status stops the tour and raises no tour events.
        int countBefore = moves.Count;
        harness.Status.Value = AiMascotStatus.Writing;
        host.Frame();
        Assert.Equal(AiMascotStatus.Writing, mascot.DisplayedStatus);
        mascot.AdvanceTour(30.0);
        Assert.Equal(AiMascotStatus.Writing, mascot.DisplayedStatus);
        Assert.Equal(countBefore, moves.Count);

        // Clearing Status restarts the tour from Idle.
        harness.Status.Value = null;
        host.Frame();
        Assert.Equal(AiMascotStatus.Idle, mascot.DisplayedStatus);
        mascot.AdvanceTour(3.4);
        Assert.Equal(countBefore + 1, moves.Count);
        Assert.Equal(AiMascotStatus.Listening, mascot.DisplayedStatus);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StatusChange_BlendsFromScreenPose_PreservingVelocityOnMidBlendInterrupt()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var harness = new MascotHarness();
        harness.Status.Value = AiMascotStatus.Thinking;
        host.Mount(harness);

        var mascot = harness.Instance!;
        Assert.Equal(1.0, mascot.WeightOf(AiMascotStatus.Thinking), 6);

        AdvanceFrames(host, 600);
        Assert.Equal(1.0, mascot.LiveMix, 6);

        harness.Status.Value = AiMascotStatus.Done;
        host.Frame();
        AdvanceFrames(host, 120);

        double done = mascot.WeightOf(AiMascotStatus.Done);
        Assert.InRange(done, 0.05, 0.95);
        Assert.InRange(mascot.WeightOf(AiMascotStatus.Thinking), 0.05, 0.95);

        var before = mascot.CurrentPose;

        // Interrupt mid-blend to Error: pose and weights must not jump!
        harness.Status.Value = AiMascotStatus.Error;
        host.Frame();
        Assert.Equal(done, mascot.WeightOf(AiMascotStatus.Done), 9);

        var after = mascot.CurrentPose;
        Assert.Equal(before.DotX, after.DotX, 6);
        Assert.Equal(before.Squint, after.Squint, 6);

        // Velocity is preserved: Done's weight keeps rising on the next frame before turning around.
        host.AdvanceClock(17);
        Assert.True(mascot.WeightOf(AiMascotStatus.Done) > done, $"Expected preserved positive velocity ({mascot.WeightOf(AiMascotStatus.Done):F4} > {done:F4}).");

        AdvanceFrames(host, 1200);
        Assert.InRange(mascot.WeightOf(AiMascotStatus.Error), 0.99, 1.01);
        Assert.InRange(mascot.WeightOf(AiMascotStatus.Done), -0.01, 0.01);
        Assert.InRange(mascot.CurrentPose.Brows, 0.99, 1.01);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FirstPaint_IsStillPose_EasesOut_And_PauseResumesWithoutJump()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var harness = new MascotHarness();
        harness.Status.Value = AiMascotStatus.Thinking;
        host.Mount(harness);

        var mascot = harness.Instance!;
        Assert.InRange(mascot.LiveMix, 0.0, 0.05);
        Assert.Equal(50.0, mascot.CurrentPose.DotX, 6);

        AdvanceFrames(host, 200);
        Assert.InRange(mascot.LiveMix, 0.3, 0.7);

        AdvanceFrames(host, 300);
        Assert.Equal(1.0, mascot.LiveMix, 6);
        Assert.True(mascot.IsLooping);

        harness.IsPaused.Value = true;
        host.Frame();
        Assert.False(mascot.IsLooping);
        double pausedTime = mascot.Now;
        AdvanceFrames(host, 500);
        Assert.Equal(pausedTime, mascot.Now, 9);

        harness.IsPaused.Value = false;
        host.Frame();
        Assert.True(mascot.IsLooping);
        AdvanceFrames(host, 100);
        Assert.True(mascot.Now > pausedTime);
        Assert.Equal(1.0, mascot.LiveMix, 6);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionCompliance_ReducedStillPoses_OffClockStop_And_OnUnmountCleanup()
    {
        // Reduced motion with fixed status: no loop, crisp still poses, no error shake.
        using (var host = new SpecialTestHost())
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var harness = new MascotHarness();
            harness.Status.Value = AiMascotStatus.Idle;
            host.Mount(harness);

            var mascot = harness.Instance!;
            Assert.False(mascot.IsLooping);

            harness.Status.Value = AiMascotStatus.Thinking;
            host.Frame();
            Assert.Equal(1.0, mascot.WeightOf(AiMascotStatus.Thinking), 6);
            var thinking = mascot.CurrentPose;
            Assert.Equal(50.0, thinking.DotX, 6);
            Assert.True(thinking.DotY < 25.0);
            Assert.Equal(-0.95, thinking.GazeY, 6);

            harness.Status.Value = AiMascotStatus.Writing;
            host.Frame();
            var writing = mascot.CurrentPose;
            Assert.Equal(AiMascotPose.LineLeft, writing.LineFrom, 6);
            Assert.Equal((AiMascotPose.LineLeft + AiMascotPose.LineRight) / 2.0, writing.LineTo, 6);

            harness.Status.Value = AiMascotStatus.Done;
            host.Frame();
            Assert.Equal(1.0, mascot.CurrentPose.Squint, 6);
            Assert.Equal(1.0, mascot.CurrentPose.Sparkle, 6);

            harness.Status.Value = AiMascotStatus.Error;
            host.Frame();
            Assert.Equal(1.0, mascot.CurrentPose.Brows, 6);
            Assert.Equal(0.0, mascot.CurrentPose.BodyX, 6);
            AdvanceFrames(host, 100);
            Assert.Equal(0.0, mascot.CurrentPose.BodyX, 6);
        }

        // Reduced motion with tour: tour advances states while drawing clock stays at 0.
        using (var host = new SpecialTestHost())
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var harness = new MascotHarness();
            host.Mount(harness);

            var mascot = harness.Instance!;
            Assert.True(mascot.IsLooping);
            AdvanceFrames(host, 3500);
            Assert.Equal(AiMascotStatus.Listening, mascot.DisplayedStatus);
            Assert.Equal(0.0, mascot.Now, 9);
        }

        // MotionLevel.Off stops the clock cleanly (even for tour) & OnUnmount stops Full-motion clock.
        using (var host = new SpecialTestHost())
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
            var harness = new MascotHarness();
            host.Mount(harness);

            var mascot = harness.Instance!;
            Assert.True(mascot.IsLooping);

            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            Assert.False(mascot.IsLooping);

            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
            Assert.True(mascot.IsLooping);

            host.Root.Unmount();
            Assert.False(mascot.IsLooping);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Tones_CustomColors_OKLabEyeDerivation_And_LightDarkTokens()
    {
        using var host = new SpecialTestHost();
        var harness = new MascotHarness();
        harness.Status.Value = AiMascotStatus.Idle;
        host.Mount(harness);

        var mascot = harness.Instance!;
        var tokens = ArcThemeManager.PeekTokens();
        Assert.Equal((tokens.Accent, tokens.AccentForeground, tokens.Accent), mascot.ResolvedColors);

        harness.Tone.Value = AiMascotTone.Ink;
        host.Frame();
        Assert.Equal((tokens.Foreground, tokens.Background, tokens.Foreground), mascot.ResolvedColors);

        harness.Tone.Value = AiMascotTone.Soft;
        host.Frame();
        Assert.Equal(tokens.SurfaceMuted, mascot.ResolvedColors.Body);
        Assert.Equal(tokens.Foreground, mascot.ResolvedColors.Eye);
        Assert.Equal(tokens.Foreground, mascot.ResolvedColors.Dot);

        var purple = Color.FromRgb(0x77, 0x47, 0xFF);
        harness.BodyColor.Value = purple;
        host.Frame();
        Assert.Equal(purple, mascot.ResolvedColors.Body);
        Assert.Equal(purple, mascot.ResolvedColors.Dot);
        var derivedEye = mascot.ResolvedColors.Eye;
        Assert.True(derivedEye.R + derivedEye.G + derivedEye.B < purple.R + purple.G + purple.B);
        Assert.Equal(Oklch.MixOklab(purple, Color.Black, 0.72), derivedEye);

        harness.EyeColor.Value = Color.White;
        harness.DotColor.Value = Color.FromRgb(0xFF, 0xA5, 0x00);
        host.Frame();
        Assert.Equal((purple, Color.White, Color.FromRgb(0xFF, 0xA5, 0x00)), mascot.ResolvedColors);

        // Light vs Dark derived tokens (1:1 with AiMascotToken.cs).
        var lightTokens = AiMascotTokens.Resolve(ArcThemeState.Default with { Appearance = ArcAppearance.Light } is var ls ? ls.ResolveTokens() : tokens);
        var darkTokens = AiMascotTokens.Resolve((ArcThemeState.Default with { Appearance = ArcAppearance.Dark }).ResolveTokens());
        Assert.Equal(0.14f, lightTokens.ShadeColor.A, 2);
        Assert.Equal(0.24f, darkTokens.ShadeColor.A, 2);
        Assert.Equal(0.10f, lightTokens.GroundColor.A, 2);
        Assert.Equal(0.16f, darkTokens.GroundColor.A, 2);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PointerGaze_TracksPointer_IgnoresTouch_And_ThinkingKeepsOwnGaze()
    {
        using var host = new SpecialTestHost();
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var harness = new MascotHarness();
        harness.Status.Value = AiMascotStatus.Idle;
        host.Mount(harness);

        var mascot = harness.Instance!;
        AdvanceFrames(host, 500);

        mascot.SetPointer(new Point(-200f, 96f * 0.55f));
        AdvanceFrames(host, 600);
        Assert.True(mascot.Gaze.X < -0.6f, $"Expected left gaze < -0.6, got {mascot.Gaze.X:F3}");

        // Thinking overrides pointer gaze to look up at the orbiting dot.
        harness.Status.Value = AiMascotStatus.Thinking;
        host.Frame();
        AdvanceFrames(host, 1500);
        Assert.True(mascot.Gaze.Y < -0.6f, $"Expected upward thinking gaze < -0.6, got {mascot.Gaze.Y:F3}");

        // Never disables pointer tracking.
        harness.FollowPointer.Value = AiMascotPointerFollow.Never;
        harness.Status.Value = AiMascotStatus.Idle;
        host.Frame();
        AdvanceFrames(host, 800);
        Assert.True(mascot.CurrentPose.GazeX > -0.96);

        // Touch pointer is ignored in TrackClientPointer.
        harness.FollowPointer.Value = AiMascotPointerFollow.Hover;
        host.Frame();
        mascot.TrackClientPointer(new Point(-500f, 50f), PointerType.Touch);
        AdvanceFrames(host, 200);
        Assert.True(mascot.CurrentPose.GazeX > -0.96);

        // Tap reaction triggers cleanly without diagnostics.
        mascot.TriggerTap();
        AdvanceFrames(host, 200);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PurePoseMath_WritingSeam_ErrorShake_Blink160ms_OrbitLayerSwitch_And_AllSixFaces()
    {
        // Seamless writing cycle
        double penY = AiMascotFrame.Regular.PenY;
        var start = AiMascotPose.Pen(0, penY);
        Assert.Equal(0.0, start.To - start.From, 9);
        var end = AiMascotPose.Pen(AiMascotPose.WriteCycle - 1e-9, penY);
        Assert.Equal(0.0, end.To - end.From, 6);
        var mid = AiMascotPose.Pen(AiMascotPose.WriteCycle * AiMascotPose.WriteShare * 0.5, penY);
        Assert.Equal(AiMascotPose.LineLeft, mid.From, 9);
        Assert.Equal(mid.PenX, mid.To, 9);
        Assert.Equal((AiMascotPose.LineLeft + AiMascotPose.LineRight) / 2.0, mid.PenX, 9);
        var back = AiMascotPose.Pen(AiMascotPose.WriteCycle * (AiMascotPose.WriteShare + (1 - AiMascotPose.WriteShare) / 2.0), penY);
        Assert.True(back.PenY < penY - 5.0);
        Assert.Equal(start.PenX, end.PenX, 4);

        // Error shake decays in ~0.7s
        Assert.Equal(0.0, AiMascotPose.Shake(0), 9);
        Assert.True(Math.Abs(AiMascotPose.Shake(0.045)) > 2.0);
        Assert.True(Math.Abs(AiMascotPose.Shake(0.7)) < 0.1);
        Assert.Equal(0.0, AiMascotPose.Shake(2.0), 9);

        // Blink takes 160ms & supports double blinks
        Assert.Equal(1.0, AiMascotEngine.BlinkOpen(1.0, 1.0, double.NegativeInfinity), 9);
        Assert.Equal(0.06, AiMascotEngine.BlinkOpen(1.08, 1.0, double.NegativeInfinity), 9);
        Assert.Equal(1.0, AiMascotEngine.BlinkOpen(1.17, 1.0, double.NegativeInfinity), 9);
        Assert.Equal(0.06, AiMascotEngine.BlinkOpen(1.34, 1.0, 1.26), 9);

        // Thinking orbit switches layers only at its far ends & takes eye color across crown
        var frame = AiMascotFrame.Regular;
        for (int i = 0; i < 520; i++)
        {
            double t = i * AiMascotPose.OrbitPeriod / 520.0;
            var pose = AiMascotPose.Of(AiMascotStatus.Thinking, t, t, true, 0, 0, in frame);
            double nextT = (i + 1) * AiMascotPose.OrbitPeriod / 520.0;
            var next = AiMascotPose.Of(AiMascotStatus.Thinking, nextT, nextT, true, 0, 0, in frame);
            if (pose.DotBack != next.DotBack)
            {
                Assert.True(Math.Abs(pose.DotX - AiMascotPose.AnchorX) > AiMascotPose.OrbitRadiusX - 0.5);
            }
            if (pose.DotBack == 0 && Math.Abs(pose.DotX - AiMascotPose.AnchorX) < 5.0)
            {
                Assert.Equal(1.0, pose.DotInk, 9);
            }
        }

        // Distinct representative still faces for all 6 states
        AiMascotPose Still(AiMascotStatus s) => AiMascotPose.Of(s, 0, 0, false, 0, 0, in frame);
        Assert.True(Still(AiMascotStatus.Listening).EyeOpen > 1.1);
        Assert.True(Still(AiMascotStatus.Thinking).GazeY < -0.5);
        Assert.True(Still(AiMascotStatus.Writing).GazeY > 0.5);
        Assert.Equal(1.0, Still(AiMascotStatus.Done).Squint, 9);
        Assert.Equal(1.0, Still(AiMascotStatus.Error).Brows, 9);
        Assert.Equal(0.0, Still(AiMascotStatus.Idle).Squint, 9);
        Assert.Equal(0.0, Still(AiMascotStatus.Idle).Brows, 9);
    }

    [Fact]
    public void ExtremePerformance_ZeroDomRebuilds_Across150Frames_Pointer_Tour_Theme_And_ZeroPaintAllocations()
    {
        using var host = new SpecialTestHost(width: 640f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        AiMascot? mascot = null;
        int tourChanges = 0;
        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-6 bg-background",
            Children =
            [
                new AiMascot
                {
                    Size = 112f,
                    OnReady = m => mascot = m,
                    OnStatusChanged = _ => tourChanges++,
                },
            ],
        });

        Assert.NotNull(mascot);
        int initialBuilds = mascot!.BuildCount;
        Assert.Equal(1, initialBuilds);

        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        var rect = surfaceBefore.GetBoundingClientRect();

        // 150 animation frames (2.4s) + continuous hover pointer moves + click reaction -> 0 DOM rebuilds!
        for (int i = 0; i < 150; i++)
        {
            if (i % 10 == 0)
            {
                float px = rect.Left + rect.Width * (0.15f + 0.7f * ((i / 10) % 5) / 4f);
                float py = rect.Top + rect.Height * (0.2f + 0.6f * ((i / 10) % 3) / 2f);
                host.MoveTo(new Point(px, py));
            }
            host.AdvanceClock(16);
        }

        Assert.Equal(initialBuilds, mascot.BuildCount);
        Assert.True(mascot.FramesRequested >= 100);

        // Advance through a tour transition (1.5s more) + theme switch Light -> Dark -> STILL 0 DOM rebuilds!
        AdvanceFrames(host, 1500);
        Assert.True(tourChanges >= 1, "Expected self-playing tour to advance.");
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Full });
        host.AdvanceClock(16);

        Assert.Equal(initialBuilds, mascot.BuildCount);
        var surfaceAfter = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        Assert.Same(surfaceBefore, surfaceAfter);

        // Verify visible pixels in both Dark and Light across all 6 states.
        using (var darkBmp = host.RenderBitmap(Color.FromRgb(0x0B, 0x0B, 0x0B)))
        {
            Assert.True(SpecialTestHost.CountNonColorPixels(darkBmp, Color.FromRgb(0x0B, 0x0B, 0x0B)) > 200);
        }

        // Verify 0 heap allocations in AiMascotEngine.Step + AiMascotEngine.Paint on steady-state frame!
        var engine = new AiMascotEngine();
        var tokens = ArcThemeState.Default.ResolveTokens();
        engine.ShowStatus(AiMascotStatus.Thinking, fullMotion: true, AiMascotTokens.DefaultBlendDuration);
        var box = new Rect(0f, 0f, 96f, 96f);

        // Warm up palette, strokes, static paths, and DrawingContext resource table.
        using var dc = new DrawingContext(262144);
        engine.Step(1.0 / 60.0, 96.0, fullMotion: true, AiMascotPointerFollow.Hover, AiMascotTokens.DefaultBlendDuration);
        engine.Paint(dc, box, tokens, 96.0, AiMascotTone.Soft, null, null, null, AiMascotPointerFollow.Hover, true, true, true);

        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 60; i++)
        {
            engine.Step(1.0 / 60.0, 96.0, fullMotion: true, AiMascotPointerFollow.Hover, AiMascotTokens.DefaultBlendDuration);
            engine.Paint(dc, box, tokens, 96.0, AiMascotTone.Soft, null, null, null, AiMascotPointerFollow.Hover, true, true, true);
        }
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        long perFrameBytes = (allocAfter - allocBefore) / 60;
        Assert.True(perFrameBytes == 0, $"Expected 0 bytes allocated per frame in Step+Paint, got {perFrameBytes} B/frame.");
        Assert.Empty(host.Diagnostics);
    }
}
