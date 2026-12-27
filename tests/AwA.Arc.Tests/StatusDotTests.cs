using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed partial class StatusDotTests
{
    [Fact]
    public void Presets_ResolveExpectedShapeToneLabelAndPulse()
    {
        var online = StatusDot.ResolvePreset("online", null, null, null, null);
        Assert.Equal("Online", online.Label);
        Assert.Equal(StatusDotTone.Success, online.Tone);
        Assert.Equal(StatusDotShape.Dot, online.Shape);
        Assert.True(online.Pulse);

        var busy = StatusDot.ResolvePreset("busy", null, null, null, null);
        Assert.Equal("Busy", busy.Label);
        Assert.Equal(StatusDotTone.Danger, busy.Tone);
        Assert.Equal(StatusDotShape.Bar, busy.Shape);
        Assert.False(busy.Pulse);

        var away = StatusDot.ResolvePreset("away", null, null, null, null);
        Assert.Equal("Away", away.Label);
        Assert.Equal(StatusDotTone.Warning, away.Tone);
        Assert.Equal(StatusDotShape.Moon, away.Shape);
        Assert.False(away.Pulse);

        var degraded = StatusDot.ResolvePreset("degraded", null, null, null, null);
        Assert.Equal("Degraded", degraded.Label);
        Assert.Equal(StatusDotTone.Warning, degraded.Tone);
        Assert.Equal(StatusDotShape.Diamond, degraded.Shape);
        Assert.False(degraded.Pulse);

        var offline = StatusDot.ResolvePreset("offline", null, null, null, null);
        Assert.Equal("Offline", offline.Label);
        Assert.Equal(StatusDotTone.Neutral, offline.Tone);
        Assert.Equal(StatusDotShape.Ring, offline.Shape);
        Assert.False(offline.Pulse);

        var custom = StatusDot.ResolvePreset("maintenance", null, StatusDotTone.Info, StatusDotShape.Ring, null);
        Assert.Equal("Maintenance", custom.Label);
        Assert.Equal(StatusDotTone.Info, custom.Tone);
        Assert.Equal(StatusDotShape.Ring, custom.Shape);
        Assert.False(custom.Pulse);
    }

    [Fact]
    public void RendersAllPresets_LightAndDark_WithNonEmptyPixels_AndZeroAW1005()
    {
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var host = new ArcTestHost(520, 120);
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
            var scene = new Div
            {
                Class = "flex items-center gap-4 p-4 bg-surface",
                Children =
                [
                    new StatusDot { Status = "online" },
                    new StatusDot { Status = "busy" },
                    new StatusDot { Status = "away" },
                    new StatusDot { Status = "degraded" },
                    new StatusDot { Status = "offline" },
                ],
            };

            host.Mount(scene);
            Color clear = appearance == ArcAppearance.Light ? Color.White : Color.Black;
            using var bmp = host.RenderBitmap(clear);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, clear) > 200);
            Assert.Equal(5, host.FindAllBySlot("arc-status-dot").Count);
            Assert.Equal(5, host.FindAllBySlot("arc-status-dot-mark").Count);
            Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        }
    }

    [Fact]
    public void Accessibility_ShowLabelFalse_KeepsSrOnlyLabel_AndAnnounceAddsLiveRegion()
    {
        using var host = new ArcTestHost(320, 80);
        host.Mount(new Div
        {
            Class = "flex items-center gap-4 p-4",
            Children =
            [
                new StatusDot { Status = "away", ShowLabel = false },
                new StatusDot { Status = "degraded", Label = "Elevated latency", Announce = true },
            ],
        });

        var dots = host.FindAllBySlot("arc-status-dot");
        Assert.Equal(2, dots.Count);

        var srLabel = host.FindBySlot("arc-status-dot-sr-label");
        Assert.NotNull(srLabel);
        Assert.Equal("Away", srLabel!.TextContent);
        Assert.Null(dots[0].GetAttribute("role"));

        Assert.Equal("status", dots[1].GetAttribute("role"));
        Assert.Equal("polite", dots[1].GetAttribute("aria-live"));

        var marks = host.FindAllBySlot("arc-status-dot-mark");
        Assert.All(marks, m => Assert.Equal("true", m.GetAttribute("aria-hidden")));
    }

    [Fact]
    public void StateTransition_MorphsShapeSpring_AndZeroAW1005()
    {
        using var host = new ArcTestHost(420, 120);
        var state = new State<string>("online");
        StatusDot? captured = null;

        host.Mount(new TestStatusHost(state, d => captured ??= d, ArcMotionLevel.Full));

        Assert.NotNull(captured);
        Assert.Equal(StatusDotShape.Dot, captured!.ResolvedShape);
        Assert.True(captured.IsPulseLoopRunning);
        Assert.Equal(0.0, captured.CurrentRotationDeg, 3);

        state.Value = "degraded";
        host.Frame();
        Assert.True(captured.IsMorphRunning);

        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(StatusDotShape.Diamond, captured.ResolvedShape);
        Assert.InRange(captured.CurrentRotationDeg, 44.5, 45.5);
        Assert.InRange(captured.CurrentCornerRatio, 0.20, 0.24);
        Assert.False(captured.IsPulseLoopRunning);

        state.Value = "offline";
        host.Frame();
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(captured.CurrentRingHoleRatio, 0.54, 0.58);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void ReducedAndOffMotion_DisablePulseAndSnapShapes()
    {
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(320, 80);
            var state = new State<string>("online");
            StatusDot? captured = null;

            host.Mount(new TestStatusHost(state, d => captured ??= d, level));
            Assert.NotNull(captured);
            Assert.False(captured!.IsPulseLoopRunning);

            state.Value = "busy";
            host.Frame();
            Assert.Equal(StatusDotShape.Bar, captured.ResolvedShape);
            Assert.Equal(1.0, captured.CurrentBarWidthRatio, 3);
            Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        }
    }

    [Fact]
    public void GalleryDemo_BuildsAndRendersCleanly()
    {
        var spec = StatusDotDemo.BuildSpec();
        Assert.NotEmpty(spec.Examples);
        using var host = new ArcTestHost(640, 480);
        host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Issue75_StatusDotLocalizesDefaultLabels_AndLateStyleRegistrarRunsImmediately()
    {
        // 1. StatusDot localizes preset labels under zh-Hans while preserving explicit Label override
        using (var manager = ArcLocalization.CreateManager(ArcLocalization.GetCulture("zh-Hans")).AddArcLocalization(typeof(StatusDot).Assembly))
        using (var host = new ArcTestHost(400, 160))
        {
            host.Mount(new AwAUI.Localization.LocalizationProvider
            {
                Manager = manager,
                Child = new Div
                {
                    Class = "flex gap-4 p-4",
                    Children =
                    [
                        new StatusDot { Status = "online", MotionLevelOverride = ArcMotionLevel.Off },
                        new StatusDot { Status = "busy", MotionLevelOverride = ArcMotionLevel.Off },
                        new StatusDot { Status = "offline", Label = "Custom", MotionLevelOverride = ArcMotionLevel.Off },
                    ],
                },
            });

            var labels = host.FindAllBySlot("arc-status-dot-label-text");
            Assert.Equal(3, labels.Count);
            Assert.Equal("在线", labels[0].TextContent);
            Assert.Equal("忙碌", labels[1].TextContent);
            Assert.Equal("Custom", labels[2].TextContent);
        }

        // 2. Late-registered sub-package style registrar runs immediately after RegisterStyles()
        ArcThemeManager.RegisterStyles();
        int lateCalls = 0;
        Action lateRegistrar = () => lateCalls++;
        ArcThemeManager.AddStyleRegistrar(lateRegistrar);
        Assert.Equal(1, lateCalls);
    }

    private sealed partial class TestStatusHost(
        State<string> statusState,
        Action<StatusDot> onCreated,
        ArcMotionLevel motionLevel) : Component
    {
        protected override Node Build()
        {
            var dot = new StatusDot
            {
                Status = statusState.Value,
                MotionLevelOverride = motionLevel,
            };
            onCreated(dot);
            return dot;
        }
    }
}
