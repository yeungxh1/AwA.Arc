using System;
using System.Numerics;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Cached procedural hardware textures and pre-baked glow/shading sprites for <see cref="ServerRack"/>.
/// Built once per palette key and reused across every faceplate and frame so rendering allocates nothing and avoids
/// per-frame radial-gradient shaders.
/// </summary>
internal sealed class ServerRackTextureSet
{
    public const int FanStripFrames = 12;
    public const int FanStripFrameSize = 64;
    public const double FanPeriodDeg = 72.0;

    public const int ScrewStripFrames = 15;
    public const int ScrewStripFrameSize = 32;
    public const double ScrewPeriodDeg = 90.0;

    public required Bitmap BrushedMetal { get; init; }
    public required Bitmap PowderGrain { get; init; }
    public required Bitmap ScrewHeadStrip { get; init; }
    public required Bitmap ScrewDomeOverlay { get; init; }
    public required Bitmap HexGrilleMask { get; init; }
    public required Bitmap FanRotorBlurredStrip { get; init; }
    public required Bitmap FanRotorCrisp { get; init; }
    public required Bitmap LedSocket { get; init; }
    public required Bitmap LedGlowOk { get; init; }
    public required Bitmap LedGlowWarn { get; init; }
    public required Bitmap LedGlowAct { get; init; }
    public required Bitmap PowerButtonCap1U { get; init; }
    public required Bitmap PowerButtonCap1UHover { get; init; }
    public required Bitmap PowerButtonCap2U { get; init; }
    public required Bitmap PowerButtonCap2UHover { get; init; }
    public required Bitmap PowerRingGlow { get; init; }
    public required Bitmap SoftShadowTop { get; init; }
}

/// <summary>
/// Immutable paint, color, stroke, and Lucide glyph cache built once per theme/palette change so
/// <see cref="ServerRackStageEngine"/> performs near-zero managed allocations per frame.
/// All gradient brushes are defined in unit <c>[0..1] x [0..1]</c> space and scaled at draw time via
/// <see cref="DrawingContext.Transform"/> so a single immutable brush renders at any rectangle size without allocation.
/// </summary>
internal sealed class ServerRackRenderCache
{
    public const int OpacitySteps = 16;

    public static readonly VectorPath PowerGlyph = BuildPowerGlyph();
    public static readonly VectorPath OkGlyph = BuildOkGlyph();
    public static readonly VectorPath WarnGlyph = BuildWarnGlyph();
    public static readonly VectorPath CycleGlyph = BuildCycleGlyph();

    public static int QuantizeOpacity(double opacity)
        => Math.Clamp((int)Math.Round(opacity * OpacitySteps), 0, OpacitySteps);

    public required ServerRackPalette Palette { get; init; }
    public required ServerRackTextureSet Textures { get; init; }

    // Solid colors (zero-allocation DrawingContext.FillRect/FillRoundRect fast paths)
    public Color CavityColor { get; init; }
    public Color FrameLoColor { get; init; }
    public Color FootColor { get; init; }
    public Color TopVentDotColor { get; init; }
    public Color LidVentDotColor { get; init; }
    public Color MountHoleColor { get; init; }
    public Color MountHoleRimColor { get; init; }
    public Color ChassisTopLineColor { get; init; }
    public Color PlinthTopLineColor { get; init; }
    public Color BevelHiColor { get; init; }
    public Color BevelLoColor { get; init; }
    public Color BevelSideColor { get; init; }
    public Color CreaseHiColor { get; init; }
    public Color CreaseLoColor { get; init; }
    public Color VentHoleColor { get; init; }
    public Color VentEdgeColor { get; init; }
    public Color SwitchTabColor { get; init; }
    public Color DriveTopHiliteColor { get; init; }
    public Color DriveDarkSocketColor { get; init; }
    public Color DriveVentDarkColor { get; init; }
    public Color LedActColor { get; init; }
    public Color LedActHaloColor { get; init; }
    public Color RailBallRingColor { get; init; }
    public Color RailBallCoreColor { get; init; }
    public Color RailBumperColor { get; init; }
    public Color RailLatchColor { get; init; }
    public Color RailLatchGlowColor { get; init; }
    public Color GlassRimColor { get; init; }
    public Color GlassLineColor { get; init; }
    public Color SparkColor { get; init; }
    public Color SparkWarnColor { get; init; }
    public Color VeilColor { get; init; }
    public Color DropBlackColor { get; init; }
    public Color HandleShadowColor { get; init; }
    public Color CycleBgNormal { get; init; }
    public Color CycleBgHover { get; init; }
    public Color CycleBgWarn { get; init; }
    public Color CycleBgWarnHover { get; init; }
    public Color GlassInkColor { get; init; }
    public Color GlassMutedColor { get; init; }
    public Color CycleWarnFgColor { get; init; }
    public Color ChassisBorderColor { get; init; }
    public Color WellBorderColor { get; init; }
    public Color FocusRingColor { get; init; }
    public Color ReadoutBorderColor { get; init; }
    public Color FanBorderColor { get; init; }
    public Color DriveBorderColor { get; init; }
    public Color RailMidBorderColor { get; init; }
    public Color RailInBorderColor { get; init; }
    public Color PanelBorderColor { get; init; }
    public Color CycleBorderColor { get; init; }
    public Color DotRimColor { get; init; }
    public Color LedOkColor { get; init; }
    public Color LedWarnColor { get; init; }
    public Color InkColor { get; init; }
    public Color InkSoftColor { get; init; }

    // Quantized opacity tables (17 steps: 0..16, eliminates per-frame PushLayer SaveLayers)
    public required Color[] VeilSteps { get; init; }
    public required Color[] LedActSteps { get; init; }
    public required Color[] LedActHaloSteps { get; init; }
    public required Color[] RailLatchSteps { get; init; }
    public required Color[] RailLatchGlowSteps { get; init; }
    public required Color[] BloomInnerColors { get; init; }
    public required Color[] BloomOuterColors { get; init; }
    public required Paint[] SpecularSheenGradSteps { get; init; }
    public required Paint[] GlintSweepGradSteps { get; init; }
    public required Paint[] MouthShadowGradSteps { get; init; }
    public required Paint[] LidSheenGradSteps { get; init; }

    // Unit-space [0..1]x[0..1] immutable gradient paints
    public Paint ChassisBaseGrad { get; init; }
    public Paint ChassisSideGrad { get; init; }
    public Paint PlinthTopShadowGrad { get; init; }
    public Paint CavityTopShadowGrad { get; init; }
    public Paint EarStartGrad { get; init; }
    public Paint EarEndGrad { get; init; }
    public Paint HandleGrad { get; init; }
    public Paint ReadoutBgGrad { get; init; }
    public Paint ReadoutGlowOk { get; init; }
    public Paint ReadoutGlowWarn { get; init; }
    public Paint ReadoutGlowBoot { get; init; }
    public Paint FanRecessGrad { get; init; }
    public Paint SwitchPortBgGrad { get; init; }
    public Paint DriveBgGrad { get; init; }
    public Paint RailChannelStartGrad { get; init; }
    public Paint RailChannelEndGrad { get; init; }
    public Paint RailMiddleGrad { get; init; }
    public Paint RailInnerGrad { get; init; }
    public Paint LidDepthShadeGrad { get; init; }
    public Paint PanelBgGrad { get; init; }
    public Paint GlassReflectionGrad { get; init; }
    public Paint SparkAreaOkGrad { get; init; }
    public Paint SparkAreaWarnGrad { get; init; }
    public Paint DotGlowOkGrad { get; init; }
    public Paint DotGlowWarnGrad { get; init; }
    public Paint StageFadeTopGrad { get; init; }
    public Paint StageFadeBottomGrad { get; init; }

    // Cached immutable Stroke instances
    public required Stroke Stroke06 { get; init; }
    public required Stroke Stroke075 { get; init; }
    public required Stroke Stroke10 { get; init; }
    public required Stroke Stroke15 { get; init; }
    public required Stroke Stroke20 { get; init; }
    public required Stroke Stroke45 { get; init; }
    public required Stroke SparkLineStroke { get; init; }
    public required Stroke PowerIcon1UStroke { get; init; }
    public required Stroke PowerIcon2UStroke { get; init; }
    public required Stroke NoteIconStroke { get; init; }
    public required Stroke CycleIconStroke { get; init; }

    public static ServerRackRenderCache Build(ServerRackPalette p)
    {
        var textures = ServerRackTextures.Get(p);
        var glassInk = Oklch.ToColor(0.96, 0, 0);
        var glassMuted = Oklch.ToColor(0.72, 0, 0);
        var glassLine = Oklch.ToColor(1.0, 0, 0, 0.08);
        var clearWhite = new Color(1f, 1f, 1f, 0f);
        var clearBlack = new Color(0f, 0f, 0f, 0f);

        static Paint Linear(Point start, Point end, params GradientStop[] stops)
            => new(new LinearGradientBrush(start, end, stops));

        static Paint Radial(Point center, float radius, params GradientStop[] stops)
            => new(new RadialGradientBrush(center, radius, stops));

        static Color[] ColorOpacitySteps(Color color)
        {
            var arr = new Color[OpacitySteps + 1];
            for (var i = 0; i <= OpacitySteps; i++)
            {
                arr[i] = new Color(color.R, color.G, color.B, color.A * (i / (float)OpacitySteps));
            }
            return arr;
        }

        static Paint[] LinearOpacitySteps(Point start, Point end, params GradientStop[] stops)
        {
            var arr = new Paint[OpacitySteps + 1];
            for (var i = 0; i <= OpacitySteps; i++)
            {
                var factor = i / (float)OpacitySteps;
                var scaled = new GradientStop[stops.Length];
                for (var s = 0; s < stops.Length; s++)
                {
                    var c = stops[s].Color;
                    scaled[s] = new GradientStop(stops[s].Offset, new Color(c.R, c.G, c.B, c.A * factor));
                }
                arr[i] = new Paint(new LinearGradientBrush(start, end, scaled));
            }
            return arr;
        }

        var ledOk = p.LedOk;
        var ledWarn = p.LedWarn;
        var ledAct = p.LedAct;
        var sparkOk = p.Spark;
        var sparkWarn = p.SparkWarn;
        var surfaceOpaque = new Color(p.Surface.R, p.Surface.G, p.Surface.B, 1f);
        var surfaceClear = new Color(p.Surface.R, p.Surface.G, p.Surface.B, 0f);

        const float scale1U = 9f / 24f;
        const float scale2U = 11f / 24f;
        const float noteScale = 16f / 24f;
        const float cycleScale = 14f / 24f;

        return new ServerRackRenderCache
        {
            Palette = p,
            Textures = textures,
            CavityColor = p.Cavity,
            FrameLoColor = p.FrameLo,
            FootColor = Oklch.ToColor(0.14, 0, 0),
            TopVentDotColor = Oklch.ToColor(0, 0, 0, 0.75),
            LidVentDotColor = Oklch.ToColor(0, 0, 0, 0.55),
            MountHoleColor = Oklch.ToColor(0, 0, 0, 0.85),
            MountHoleRimColor = Oklch.ToColor(1.0, 0, 0, 0.10),
            ChassisTopLineColor = Oklch.ToColor(1.0, 0, 0, 0.12),
            PlinthTopLineColor = Oklch.ToColor(1.0, 0, 0, 0.06),
            BevelHiColor = p.BevelHi,
            BevelLoColor = p.BevelLo,
            BevelSideColor = p.BevelSide,
            CreaseHiColor = p.CreaseHi,
            CreaseLoColor = p.CreaseLo,
            VentHoleColor = p.Hole,
            VentEdgeColor = p.SlotEdge,
            SwitchTabColor = Oklch.ToColor(0.06, 0, 0),
            DriveTopHiliteColor = Oklch.ToColor(1.0, 0, 0, 0.12),
            DriveDarkSocketColor = Oklch.ToColor(0.12, 0, 0),
            DriveVentDarkColor = Oklch.ToColor(0, 0, 0, 0.55),
            LedActColor = ledAct,
            LedActHaloColor = Oklch.WithAlpha(ledAct, 0.45),
            RailBallRingColor = Oklch.ToColor(0.42, 0, 0),
            RailBallCoreColor = Oklch.ToColor(0.82, 0, 0),
            RailBumperColor = Oklch.ToColor(0.22, 0, 0),
            RailLatchColor = Oklch.ToColor(0.95, 0, 0),
            RailLatchGlowColor = Oklch.ToColor(1.0, 0, 0, 0.45),
            GlassRimColor = Oklch.ToColor(1.0, 0, 0, 0.09),
            GlassLineColor = glassLine,
            SparkColor = sparkOk,
            SparkWarnColor = sparkWarn,
            VeilColor = p.Veil,
            DropBlackColor = Oklch.ToColor(0, 0, 0, 0.30),
            HandleShadowColor = Oklch.ToColor(0, 0, 0, 0.30),
            CycleBgNormal = Oklch.ToColor(1.0, 0, 0, 0.07),
            CycleBgHover = Oklch.ToColor(1.0, 0, 0, 0.13),
            CycleBgWarn = Oklch.ToColor(0.96, 0, 0),
            CycleBgWarnHover = Color.White,
            GlassInkColor = glassInk,
            GlassMutedColor = glassMuted,
            CycleWarnFgColor = Oklch.ToColor(0.18, 0, 0),
            ChassisBorderColor = Oklch.ToColor(0, 0, 0, 0.45),
            WellBorderColor = Oklch.ToColor(0, 0, 0, 0.55),
            FocusRingColor = p.FocusRing,
            ReadoutBorderColor = Oklch.ToColor(0, 0, 0, 0.80),
            FanBorderColor = Oklch.ToColor(0, 0, 0, 0.50),
            DriveBorderColor = Oklch.ToColor(0, 0, 0, 0.65),
            RailMidBorderColor = Oklch.ToColor(0, 0, 0, 0.60),
            RailInBorderColor = Oklch.ToColor(0, 0, 0, 0.50),
            PanelBorderColor = Oklch.ToColor(0, 0, 0, 0.55),
            CycleBorderColor = Oklch.ToColor(1.0, 0, 0, 0.14),
            DotRimColor = Oklch.ToColor(0.175, 0, 0),
            LedOkColor = ledOk,
            LedWarnColor = ledWarn,
            InkColor = p.Ink,
            InkSoftColor = p.InkSoft,

            VeilSteps = ColorOpacitySteps(p.Veil),
            LedActSteps = ColorOpacitySteps(ledAct),
            LedActHaloSteps = ColorOpacitySteps(Oklch.WithAlpha(ledAct, 0.45)),
            RailLatchSteps = ColorOpacitySteps(Oklch.ToColor(0.95, 0, 0)),
            RailLatchGlowSteps = ColorOpacitySteps(Oklch.ToColor(1.0, 0, 0, 0.45)),
            BloomInnerColors = ColorOpacitySteps(ledOk),
            BloomOuterColors = ColorOpacitySteps(Oklch.WithAlpha(ledOk, 0.35)),

            SpecularSheenGradSteps = LinearOpacitySteps(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, clearWhite),
                new GradientStop(0.30f, p.SpecSoft),
                new GradientStop(0.50f, p.Spec),
                new GradientStop(0.70f, p.SpecSoft),
                new GradientStop(1.0f, clearWhite)),
            GlintSweepGradSteps = LinearOpacitySteps(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, clearWhite),
                new GradientStop(0.50f, p.GlintTint),
                new GradientStop(1.0f, clearWhite)),
            MouthShadowGradSteps = LinearOpacitySteps(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0, 0, 0, 0.60)),
                new GradientStop(0.45f, Oklch.ToColor(0, 0, 0, 0.20)),
                new GradientStop(1.0f, clearBlack)),
            LidSheenGradSteps = LinearOpacitySteps(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, clearWhite),
                new GradientStop(0.50f, p.SpecSoft),
                new GradientStop(1.0f, clearWhite)),

            ChassisBaseGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, p.FrameHi),
                new GradientStop(0.10f, p.Frame),
                new GradientStop(1.0f, p.FrameLo)),
            ChassisSideGrad = Linear(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(1.0, 0, 0, 0.06)),
                new GradientStop(0.025f, clearWhite),
                new GradientStop(0.975f, clearWhite),
                new GradientStop(1.0f, Oklch.ToColor(1.0, 0, 0, 0.04))),
            PlinthTopShadowGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0, 0, 0, 0.35)),
                new GradientStop(0.35f, clearBlack)),
            CavityTopShadowGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0, 0, 0, 0.60)),
                new GradientStop(1.0f, clearBlack)),
            EarStartGrad = Linear(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(0, 0, 0, 0.05)),
                new GradientStop(1.0f, clearBlack)),
            EarEndGrad = Linear(new Point(1f, 0f), new Point(0f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(0, 0, 0, 0.05)),
                new GradientStop(1.0f, clearBlack)),
            HandleGrad = Linear(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, p.ScrewLo),
                new GradientStop(0.38f, p.ScrewHi),
                new GradientStop(0.62f, p.Screw),
                new GradientStop(1.0f, p.ScrewLo)),
            ReadoutBgGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0.22, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.13, 0, 0))),
            ReadoutGlowOk = Radial(new Point(0.5f, 0.5f), 0.5f,
                new GradientStop(0.0f, Oklch.WithAlpha(p.LcdOk, 0.22)),
                new GradientStop(1.0f, Oklch.WithAlpha(p.LcdOk, 0.0))),
            ReadoutGlowWarn = Radial(new Point(0.5f, 0.5f), 0.5f,
                new GradientStop(0.0f, Oklch.WithAlpha(ledWarn, 0.22)),
                new GradientStop(1.0f, Oklch.WithAlpha(ledWarn, 0.0))),
            ReadoutGlowBoot = Radial(new Point(0.5f, 0.5f), 0.5f,
                new GradientStop(0.0f, Oklch.WithAlpha(p.LcdBoot, 0.22)),
                new GradientStop(1.0f, Oklch.WithAlpha(p.LcdBoot, 0.0))),
            FanRecessGrad = Radial(new Point(0.5f, 0.45f), 0.70f,
                new GradientStop(0.0f, Oklch.ToColor(0.25, 0, 0)),
                new GradientStop(0.75f, Oklch.ToColor(0.09, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.09, 0, 0))),
            SwitchPortBgGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0.10, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.19, 0, 0))),
            DriveBgGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0.32, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.20, 0, 0))),
            RailChannelStartGrad = Linear(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(0.07, 0, 0)),
                new GradientStop(0.70f, Oklch.ToColor(0.15, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.10, 0, 0))),
            RailChannelEndGrad = Linear(new Point(1f, 0f), new Point(0f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(0.07, 0, 0)),
                new GradientStop(0.70f, Oklch.ToColor(0.15, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.10, 0, 0))),
            RailMiddleGrad = Linear(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(0.32, 0, 0)),
                new GradientStop(0.40f, Oklch.ToColor(0.58, 0, 0)),
                new GradientStop(0.60f, Oklch.ToColor(0.46, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.28, 0, 0))),
            RailInnerGrad = Linear(new Point(0f, 0f), new Point(1f, 0f),
                new GradientStop(0.0f, Oklch.ToColor(0.56, 0, 0)),
                new GradientStop(0.45f, Oklch.ToColor(0.88, 0, 0)),
                new GradientStop(0.65f, Oklch.ToColor(0.70, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.48, 0, 0))),
            LidDepthShadeGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0, 0, 0, 0.16)),
                new GradientStop(0.34f, clearBlack)),
            PanelBgGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(0.225, 0, 0)),
                new GradientStop(1.0f, Oklch.ToColor(0.16, 0, 0))),
            GlassReflectionGrad = Linear(new Point(0.2f, 0f), new Point(0.5f, 1f),
                new GradientStop(0.0f, Oklch.ToColor(1.0, 0, 0, 0.09)),
                new GradientStop(0.38f, Oklch.ToColor(1.0, 0, 0, 0.03)),
                new GradientStop(0.40f, clearWhite)),
            SparkAreaOkGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.WithAlpha(sparkOk, 0.32)),
                new GradientStop(1.0f, Oklch.WithAlpha(sparkOk, 0.0))),
            SparkAreaWarnGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, Oklch.WithAlpha(sparkWarn, 0.32)),
                new GradientStop(1.0f, Oklch.WithAlpha(sparkWarn, 0.0))),
            DotGlowOkGrad = Radial(new Point(0.5f, 0.5f), 0.5f,
                new GradientStop(0.0f, Oklch.WithAlpha(sparkOk, 0.60)),
                new GradientStop(1.0f, Oklch.WithAlpha(sparkOk, 0.0))),
            DotGlowWarnGrad = Radial(new Point(0.5f, 0.5f), 0.5f,
                new GradientStop(0.0f, Oklch.WithAlpha(sparkWarn, 0.60)),
                new GradientStop(1.0f, Oklch.WithAlpha(sparkWarn, 0.0))),
            StageFadeTopGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, surfaceOpaque),
                new GradientStop(1.0f, surfaceClear)),
            StageFadeBottomGrad = Linear(new Point(0f, 0f), new Point(0f, 1f),
                new GradientStop(0.0f, surfaceClear),
                new GradientStop(1.0f, surfaceOpaque)),

            Stroke06 = new Stroke(0.6f),
            Stroke075 = new Stroke(0.75f),
            Stroke10 = new Stroke(1.0f),
            Stroke15 = new Stroke(1.5f),
            Stroke20 = new Stroke(2.0f),
            Stroke45 = new Stroke(4.5f),
            SparkLineStroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round),
            PowerIcon1UStroke = new Stroke(2.25f / scale1U, StrokeCap.Round, StrokeJoin.Round),
            PowerIcon2UStroke = new Stroke(2.25f / scale2U, StrokeCap.Round, StrokeJoin.Round),
            NoteIconStroke = new Stroke(1.75f / noteScale, StrokeCap.Round, StrokeJoin.Round),
            CycleIconStroke = new Stroke(1.75f / cycleScale, StrokeCap.Round, StrokeJoin.Round),
        };
    }

    /// <summary>Fills a rectangle using a unit-space <c>[0..1]x[0..1]</c> gradient paint with zero allocation.</summary>
    public static void FillUnitGradient(DrawingContext dc, Rect rect, Paint unitPaint)
    {
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }
        dc.Save();
        dc.Transform(new Matrix3x2(rect.Width, 0f, 0f, rect.Height, rect.X, rect.Y));
        dc.FillRect(new Rect(0f, 0f, 1f, 1f), unitPaint);
        dc.Restore();
    }

    /// <summary>Fills a rounded rectangle using a unit-space <c>[0..1]x[0..1]</c> gradient paint with zero allocation and zero clip push.</summary>
    public static void FillRoundUnitGradient(DrawingContext dc, in RoundRect rr, Paint unitPaint)
    {
        float w = rr.Rect.Width;
        float h = rr.Rect.Height;
        if (w <= 0f || h <= 0f)
        {
            return;
        }
        dc.Save();
        dc.Transform(new Matrix3x2(w, 0f, 0f, h, rr.Rect.X, rr.Rect.Y));
        if (rr.IsRect)
        {
            dc.FillRect(new Rect(0f, 0f, 1f, 1f), unitPaint);
        }
        else
        {
            float invW = 1f / w;
            float invH = 1f / h;
            var unitRR = new RoundRect(
                new Rect(0f, 0f, 1f, 1f),
                new Size(rr.TopLeft.Width * invW, rr.TopLeft.Height * invH),
                new Size(rr.TopRight.Width * invW, rr.TopRight.Height * invH),
                new Size(rr.BottomRight.Width * invW, rr.BottomRight.Height * invH),
                new Size(rr.BottomLeft.Width * invW, rr.BottomLeft.Height * invH));
            dc.FillRoundRect(unitRR, unitPaint);
        }
        dc.Restore();
    }

    // --- Lucide 24x24 icon VectorPaths (exact 1:1 with ArcIcons) ---

    private static VectorPath BuildPowerGlyph()
    {
        // Lucide "power": M12 2v10 M18.4 6.6a9 9 0 1 1-12.77.04
        var pb = new PathBuilder();
        pb.MoveTo(12f, 2f).LineTo(12f, 12f);
        float startRad = MathF.Atan2(6.6f - 12f, 18.4f - 12f);
        float endRad = MathF.Atan2(6.64f - 12f, 5.63f - 12f);
        float sweep = endRad - startRad;
        if (sweep <= 0f)
        {
            sweep += MathF.PI * 2f;
        }
        pb.AddArc(new Point(12f, 12f), 9f, 9f, startRad, sweep);
        return pb.ToPath();
    }

    private static VectorPath BuildOkGlyph()
    {
        // Lucide "circle-check": circle (12,12,10) + M16 9l-5.5 5.5L8 12
        var pb = new PathBuilder();
        pb.AddCircle(new Point(12f, 12f), 10f);
        pb.MoveTo(16f, 9f).LineTo(10.5f, 14.5f).LineTo(8f, 12f);
        return pb.ToPath();
    }

    private static VectorPath BuildWarnGlyph()
    {
        // Lucide "triangle-alert": M21.73 18l-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3 M12 9v4 M12 17h.01
        var pb = new PathBuilder();
        pb.MoveTo(10.26f, 4f);
        pb.QuadTo(new Point(12f, 2f), new Point(13.74f, 4f));
        pb.LineTo(21.73f, 18f);
        pb.QuadTo(new Point(22.5f, 20.6f), new Point(20f, 21f));
        pb.LineTo(4f, 21f);
        pb.QuadTo(new Point(1.5f, 20.6f), new Point(2.27f, 18f));
        pb.Close();
        pb.MoveTo(12f, 9f).LineTo(12f, 13f);
        pb.MoveTo(12f, 17f).LineTo(12.01f, 17f);
        return pb.ToPath();
    }

    private static VectorPath BuildCycleGlyph()
    {
        // Lucide "rotate-cw": M21 12a9 9 0 1 1-9-9c2.52 0 4.93 1 6.74 2.74L21 8 M21 3v5h-5
        var pb = new PathBuilder();
        pb.AddArc(new Point(12f, 12f), 9f, 9f, 0f, MathF.PI * 1.5f);
        pb.CubicTo(new Point(14.52f, 3f), new Point(16.93f, 4f), new Point(18.74f, 5.74f));
        pb.LineTo(21f, 8f);
        pb.MoveTo(21f, 3f).LineTo(21f, 8f).LineTo(16f, 8f);
        return pb.ToPath();
    }
}

internal static class ServerRackTextures
{
    private readonly record struct PaletteKey(
        Color MetalHi,
        Color Metal,
        Color MetalLo,
        Color Top,
        Color Bottom,
        Color EnvHi,
        Color EnvLo,
        Color ScrewHi,
        Color Screw,
        Color ScrewLo,
        Color Slot,
        Color Bezel,
        Color BevelHi,
        Color Ink,
        Color InkSoft,
        Color LedOk,
        Color LedWarn,
        Color LedAct);

    private static readonly object s_gate = new();
    private static PaletteKey? s_lastKey;
    private static ServerRackTextureSet? s_lastSet;
    private static Bitmap? s_powderGrain;
    private static Bitmap? s_fanBlurredStrip;
    private static Bitmap? s_fanCrisp;
    private static Bitmap? s_screwDome;
    private static Bitmap? s_softShadowTop;

    public static ServerRackTextureSet Get(ServerRackPalette p)
    {
        var ledOk = p.LedOk;
        var ledWarn = p.LedWarn;
        var ledAct = p.LedAct;

        var key = new PaletteKey(
            p.MetalHi, p.Metal, p.MetalLo,
            p.Top, p.Bottom, p.EnvHi, p.EnvLo,
            p.ScrewHi, p.Screw, p.ScrewLo, p.Slot,
            p.Bezel, p.BevelHi, p.Ink, p.InkSoft, ledOk, ledWarn, ledAct);

        lock (s_gate)
        {
            if (s_lastKey == key && s_lastSet is not null)
            {
                return s_lastSet;
            }

            s_powderGrain ??= BuildPowderGrain(96, 96);
            if (s_fanCrisp is null || s_fanBlurredStrip is null)
            {
                s_fanCrisp = BuildFanRotor(ServerRackTextureSet.FanStripFrameSize, blur: false, angleOffsetDeg: 0.0);
                s_fanBlurredStrip = BuildFanRotorStrip(ServerRackTextureSet.FanStripFrameSize, ServerRackTextureSet.FanStripFrames);
            }
            s_screwDome ??= BuildScrewDomeOverlay(40);
            s_softShadowTop ??= BuildSoftShadowTop(96, 32);

            var brushed = BuildBrushedMetal(256, 64, p);
            var screwStrip = BuildScrewHeadStrip(ServerRackTextureSet.ScrewStripFrameSize, ServerRackTextureSet.ScrewStripFrames, p);
            var hexMesh = BuildHexGrilleMesh(96, 52, p);
            var ledGlowOk = BuildLedGlowSprite(48, ledOk);
            var ledGlowWarn = BuildLedGlowSprite(48, ledWarn);
            var ledGlowAct = BuildLedGlowSprite(48, ledAct);
            var powerRingGlow = BuildPowerRingGlow(64, ledOk);

            var set = new ServerRackTextureSet
            {
                BrushedMetal = brushed,
                PowderGrain = s_powderGrain,
                ScrewHeadStrip = screwStrip,
                ScrewDomeOverlay = s_screwDome,
                HexGrilleMask = hexMesh,
                FanRotorBlurredStrip = s_fanBlurredStrip,
                FanRotorCrisp = s_fanCrisp,
                LedSocket = BuildLedSocket(16, p.BevelHi),
                LedGlowOk = ledGlowOk,
                LedGlowWarn = ledGlowWarn,
                LedGlowAct = ledGlowAct,
                PowerButtonCap1U = BuildPowerButtonCap(40, p, pw: 16.0, iconSize: 9.0, iconColor: p.InkSoft),
                PowerButtonCap1UHover = BuildPowerButtonCap(40, p, pw: 16.0, iconSize: 9.0, iconColor: p.Ink),
                PowerButtonCap2U = BuildPowerButtonCap(40, p, pw: 20.0, iconSize: 11.0, iconColor: p.InkSoft),
                PowerButtonCap2UHover = BuildPowerButtonCap(40, p, pw: 20.0, iconSize: 11.0, iconColor: p.Ink),
                PowerRingGlow = powerRingGlow,
                SoftShadowTop = s_softShadowTop,
            };

            s_lastKey = key;
            s_lastSet = set;
            return set;
        }
    }

    // --- Noise helpers (deterministic tileable fractal value noise matching SVG feTurbulence) ---

    private static double Hash2(int x, int y, int seed)
    {
        uint h = unchecked((uint)(x * 374761393 + y * 668265263 + seed * 1442695041));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        h ^= h >> 16;
        return (h & 0xFFFFFFu) / 16777216.0;
    }

    private static double SmoothValueNoise(double x, double y, int periodX, int periodY, int seed)
    {
        var xi = (int)Math.Floor(x);
        var yi = (int)Math.Floor(y);
        var tx = x - xi;
        var ty = y - yi;
        tx = tx * tx * (3.0 - 2.0 * tx);
        ty = ty * ty * (3.0 - 2.0 * ty);

        var x0 = ((xi % periodX) + periodX) % periodX;
        var x1 = (x0 + 1) % periodX;
        var y0 = ((yi % periodY) + periodY) % periodY;
        var y1 = (y0 + 1) % periodY;

        var a = Hash2(x0, y0, seed);
        var b = Hash2(x1, y0, seed);
        var c = Hash2(x0, y1, seed);
        var d = Hash2(x1, y1, seed);

        var top = a + (b - a) * tx;
        var bot = c + (d - c) * tx;
        return top + (bot - top) * ty;
    }

    private static double FractalNoise(double x, double y, double freqX, double freqY, int octaves, int width, int height, int seed)
    {
        double sum = 0;
        double amp = 0.5;
        double norm = 0;
        double fx = freqX;
        double fy = freqY;
        for (var o = 0; o < octaves; o++)
        {
            var px = Math.Max(1, (int)Math.Round(width * fx));
            var py = Math.Max(1, (int)Math.Round(height * fy));
            sum += amp * SmoothValueNoise(x * px / width, y * py / height, px, py, seed + o * 17);
            norm += amp;
            amp *= 0.5;
            fx *= 2.0;
            fy *= 2.0;
        }
        return sum / norm;
    }

    private static double SoftLight(double b, double s)
    {
        if (s <= 0.5)
        {
            return b - (1.0 - 2.0 * s) * b * (1.0 - b);
        }
        var d = b <= 0.25 ? ((16.0 * b - 12.0) * b + 4.0) * b : Math.Sqrt(b);
        return b + (2.0 * s - 1.0) * (d - b);
    }

    private static double Over(double dst, double src, double srcA)
        => dst * (1.0 - srcA) + src * srcA;

    private static byte ToByte(double v)
        => (byte)Math.Clamp((int)Math.Round(v * 255.0), 0, 255);

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static (double R, double G, double B) EvalBrushedBase(double u, double v, ServerRackPalette p, double grain)
    {
        double br, bg, bb;
        if (v <= 0.42)
        {
            var t = v / 0.42;
            br = Lerp(p.MetalHi.R, p.Metal.R, t);
            bg = Lerp(p.MetalHi.G, p.Metal.G, t);
            bb = Lerp(p.MetalHi.B, p.Metal.B, t);
        }
        else
        {
            var t = (v - 0.42) / 0.58;
            br = Lerp(p.Metal.R, p.MetalLo.R, t);
            bg = Lerp(p.Metal.G, p.MetalLo.G, t);
            bb = Lerp(p.Metal.B, p.MetalLo.B, t);
        }

        br = SoftLight(br, grain);
        bg = SoftLight(bg, grain);
        bb = SoftLight(bb, grain);

        var (er, eg, eb, ea) = EvalHorizontalEnv(u, p);
        br = Over(br, er, ea);
        bg = Over(bg, eg, ea);
        bb = Over(bb, eb, ea);

        if (v < 0.38)
        {
            var a = (1.0 - v / 0.38) * p.Top.A;
            br = Over(br, p.Top.R, a);
            bg = Over(bg, p.Top.G, a);
            bb = Over(bb, p.Top.B, a);
        }
        else if (v > 0.70)
        {
            var a = ((v - 0.70) / 0.30) * p.Bottom.A;
            br = Over(br, p.Bottom.R, a);
            bg = Over(bg, p.Bottom.G, a);
            bb = Over(bb, p.Bottom.B, a);
        }

        return (br, bg, bb);
    }

    private static (double R, double G, double B, double A) EvalHorizontalEnv(double u, ServerRackPalette p)
    {
        Color c0, c1;
        double t;
        var clear = Color.Transparent;
        if (u < 0.16)
        {
            c0 = p.EnvLo; c1 = clear; t = u / 0.16;
        }
        else if (u < 0.33)
        {
            c0 = clear; c1 = p.EnvHi; t = (u - 0.16) / 0.17;
        }
        else if (u < 0.50)
        {
            c0 = p.EnvHi; c1 = clear; t = (u - 0.33) / 0.17;
        }
        else if (u < 0.68)
        {
            c0 = clear; c1 = p.EnvLo; t = (u - 0.50) / 0.18;
        }
        else if (u < 0.85)
        {
            c0 = p.EnvLo; c1 = p.EnvHi; t = (u - 0.68) / 0.17;
        }
        else
        {
            c0 = p.EnvHi; c1 = p.EnvLo; t = (u - 0.85) / 0.15;
        }

        double a0 = c0.A;
        double a1 = c1.A;
        double a = a0 + (a1 - a0) * t;
        if (a <= 1e-4)
        {
            return (0, 0, 0, 0);
        }
        double pr = c0.R * a0 * (1.0 - t) + c1.R * a1 * t;
        double pg = c0.G * a0 * (1.0 - t) + c1.G * a1 * t;
        double pb = c0.B * a0 * (1.0 - t) + c1.B * a1 * t;
        return (pr / a, pg / a, pb / a, a);
    }

    private static Bitmap BuildBrushedMetal(int width, int height, ServerRackPalette p)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var v = y / (double)(height - 1);
            for (var x = 0; x < width; x++)
            {
                var u = x / (double)(width - 1);
                var n = FractalNoise(x, y, 0.004, 0.70, 3, width, height, 5);
                var grain = ServerRackMath.Clamp(1.7 * n - 0.35);
                var (r, g, b) = EvalBrushedBase(u, v, p, grain);
                var idx = (y * width + x) * 4;
                pixels[idx + 0] = ToByte(r);
                pixels[idx + 1] = ToByte(g);
                pixels[idx + 2] = ToByte(b);
                pixels[idx + 3] = 255;
            }
        }
        return CreateBitmap(width, height, pixels);
    }

    private static Bitmap BuildHexGrilleMesh(int width, int height, ServerRackPalette p)
    {
        // Exact 2x resolution tile of 6x5.2px honeycomb cells (cell 12 x 10.4, width=96=8 cells, height=52=5 cells)
        const double cellW = 12.0;
        const double cellH = 10.4;
        const double holeR = 4.0;
        const double holeOuter = 5.0;

        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var v = y / (double)(height - 1);
            for (var x = 0; x < width; x++)
            {
                var d1 = GridHoleDistance(x, y, 0.0, 0.0, cellW, cellH);
                var d2 = GridHoleDistance(x, y, cellW * 0.5, cellH * 0.5, cellW, cellH);
                var d = Math.Min(d1, d2);
                var alpha = ServerRackMath.Clamp((d - holeR) / (holeOuter - holeR));
                var idx = (y * width + x) * 4;
                if (alpha <= 0.004)
                {
                    continue;
                }

                var u = x / (double)(width - 1);
                var n = FractalNoise(x, y, 0.01, 0.50, 2, width, height, 5);
                var grain = ServerRackMath.Clamp(1.7 * n - 0.35);
                var (r, g, b) = EvalBrushedBase(u, v, p, grain);
                pixels[idx + 0] = ToByte(r * alpha);
                pixels[idx + 1] = ToByte(g * alpha);
                pixels[idx + 2] = ToByte(b * alpha);
                pixels[idx + 3] = ToByte(alpha);
            }
        }
        return CreateBitmap(width, height, pixels);
    }

    private static double GridHoleDistance(double x, double y, double ox, double oy, double cw, double ch)
    {
        var gx = ((x - ox) % cw + cw) % cw;
        var gy = ((y - oy) % ch + ch) % ch;
        var dx = gx - cw * 0.5;
        var dy = gy - ch * 0.5;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static Bitmap BuildPowderGrain(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var n = FractalNoise(x, y, 0.85, 0.85, 2, width, height, 9);
                var v = ServerRackMath.Clamp(1.3 * n - 0.15);
                var delta = v - 0.5;
                var alpha = Math.Abs(delta) * 0.22;
                var lum = delta >= 0 ? 1.0 : 0.0;
                var idx = (y * width + x) * 4;
                byte pm = ToByte(lum * alpha);
                pixels[idx + 0] = pm;
                pixels[idx + 1] = pm;
                pixels[idx + 2] = pm;
                pixels[idx + 3] = ToByte(alpha);
            }
        }
        return CreateBitmap(width, height, pixels);
    }

    private static Bitmap BuildScrewHeadStrip(int frameSize, int frames, ServerRackPalette p)
    {
        var stripW = frameSize * frames;
        var pixels = new byte[stripW * frameSize * 4];
        var half = (frameSize - 1) * 0.5;
        var radius = frameSize * 0.5;
        var stepDeg = ServerRackTextureSet.ScrewPeriodDeg / frames;

        for (var f = 0; f < frames; f++)
        {
            var angleRad = f * stepDeg * Math.PI / 180.0;
            var cos = Math.Cos(angleRad);
            var sin = Math.Sin(angleRad);
            var fx0 = f * frameSize;

            for (var y = 0; y < frameSize; y++)
            {
                for (var x = 0; x < frameSize; x++)
                {
                    var ox = (x - half) / radius;
                    var oy = (y - half) / radius;
                    var r = Math.Sqrt(ox * ox + oy * oy);
                    var edgeAlpha = ServerRackMath.Clamp((1.0 - r) * radius);
                    if (edgeAlpha <= 0.004)
                    {
                        continue;
                    }

                    // Rotate sample point by -angleRad (equivalent to clockwise sprite rotation by +angleRad)
                    var dx = ox * cos + oy * sin;
                    var dy = -ox * sin + oy * cos;

                    var angleDeg = (Math.Atan2(dy, dx) * 180.0 / Math.PI + 360.0) % 18.0;
                    var rimColor = angleDeg < 9.0 ? p.ScrewLo : p.ScrewHi;
                    double cr = rimColor.R;
                    double cg = rimColor.G;
                    double cb = rimColor.B;

                    if (r < 0.66)
                    {
                        double capR, capG, capB, capA;
                        if (r <= 0.58)
                        {
                            capR = p.Screw.R; capG = p.Screw.G; capB = p.Screw.B;
                            capA = 1.0;
                        }
                        else if (r <= 0.63)
                        {
                            var t = (r - 0.58) / 0.05;
                            capR = Lerp(p.Screw.R, p.ScrewLo.R, t);
                            capG = Lerp(p.Screw.G, p.ScrewLo.G, t);
                            capB = Lerp(p.Screw.B, p.ScrewLo.B, t);
                            capA = 1.0;
                        }
                        else
                        {
                            capR = p.ScrewLo.R; capG = p.ScrewLo.G; capB = p.ScrewLo.B;
                            capA = 1.0 - (r - 0.63) / 0.03;
                        }
                        cr = Over(cr, capR, capA);
                        cg = Over(cg, capG, capA);
                        cb = Over(cb, capB, capA);
                    }

                    // Anti-aliased Phillips cross recess in rotated local space
                    var ax = Math.Abs(dx);
                    var ay = Math.Abs(dy);
                    var dH = Math.Max(ax - 0.56, ay - 0.15);
                    var dV = Math.Max(ax - 0.15, ay - 0.56);
                    var slotCov = ServerRackMath.Clamp(-Math.Min(dH, dV) * radius + 0.5);
                    if (slotCov > 0.004)
                    {
                        double sa = p.Slot.A * slotCov;
                        cr = Over(cr, p.Slot.R, sa);
                        cg = Over(cg, p.Slot.G, sa);
                        cb = Over(cb, p.Slot.B, sa);
                    }

                    var idx = (y * stripW + fx0 + x) * 4;
                    pixels[idx + 0] = ToByte(cr * edgeAlpha);
                    pixels[idx + 1] = ToByte(cg * edgeAlpha);
                    pixels[idx + 2] = ToByte(cb * edgeAlpha);
                    pixels[idx + 3] = ToByte(edgeAlpha);
                }
            }
        }
        return CreateBitmap(stripW, frameSize, pixels);
    }

    private static Bitmap BuildScrewDomeOverlay(int size)
    {
        var pixels = new byte[size * size * 4];
        var half = (size - 1) * 0.5;
        var radius = size * 0.5;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var u = x / (double)(size - 1);
                var v = y / (double)(size - 1);
                var dx = (x - half) / radius;
                var dy = (y - half) / radius;
                var r = Math.Sqrt(dx * dx + dy * dy);
                var clip = ServerRackMath.Clamp((1.0 - r) * radius);
                if (clip <= 0.004)
                {
                    continue;
                }

                var dHi = Math.Sqrt((u - 0.34) * (u - 0.34) + (v - 0.28) * (v - 0.28)) / 0.46;
                var aHi = Math.Max(0.0, 1.0 - dHi) * 0.75;

                var dLo = Math.Sqrt((u - 0.68) * (u - 0.68) + (v - 0.78) * (v - 0.78)) / 0.52;
                var aLo = Math.Max(0.0, 1.0 - dLo) * 0.28;

                var outA = aHi + aLo * (1.0 - aHi);
                var lum = outA > 1e-4 ? aHi / outA : 0.0;
                var finalA = outA * clip;
                var idx = (y * size + x) * 4;
                byte pm = ToByte(lum * finalA);
                pixels[idx + 0] = pm;
                pixels[idx + 1] = pm;
                pixels[idx + 2] = pm;
                pixels[idx + 3] = ToByte(finalA);
            }
        }
        return CreateBitmap(size, size, pixels);
    }

    private static Bitmap BuildLedSocket(int size, Color bevelHi)
    {
        var pixels = new byte[size * size * 4];
        var half = (size - 1) * 0.5;
        var r = size * 0.42;
        var cHi = Oklch.ToColor(0.42, 0, 0);
        var cLo = Oklch.ToColor(0.16, 0, 0);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x - half;
                var dy = y - half;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                var idx = (y * size + x) * 4;

                if (dist <= r + 0.5)
                {
                    var alpha = ServerRackMath.Clamp(r + 0.5 - dist);
                    var gx = (dx / r + 1.0) * 0.5 - 0.40;
                    var gy = (dy / r + 1.0) * 0.5 - 0.35;
                    var gt = ServerRackMath.Clamp(Math.Sqrt(gx * gx + gy * gy) / 0.65);
                    var lum = Lerp(cHi.R, cLo.R, gt);
                    if (dist > r - 0.7)
                    {
                        lum *= 0.45;
                    }
                    byte pm = ToByte(lum * alpha);
                    pixels[idx + 0] = pm;
                    pixels[idx + 1] = pm;
                    pixels[idx + 2] = pm;
                    pixels[idx + 3] = ToByte(alpha);
                }
                else
                {
                    var dy2 = y - (half + 1.0);
                    var dist2 = Math.Sqrt(dx * dx + dy2 * dy2);
                    if (dist2 <= r + 0.7)
                    {
                        var ba = ServerRackMath.Clamp(r + 0.7 - dist2) * bevelHi.A;
                        pixels[idx + 0] = ToByte(bevelHi.R * ba);
                        pixels[idx + 1] = ToByte(bevelHi.G * ba);
                        pixels[idx + 2] = ToByte(bevelHi.B * ba);
                        pixels[idx + 3] = ToByte(ba);
                    }
                }
            }
        }
        return CreateBitmap(size, size, pixels);
    }

    private static Bitmap BuildLedGlowSprite(int size, Color tone)
    {
        var pixels = new byte[size * size * 4];
        var half = (size - 1) * 0.5;
        const double maxLogicalR = 13.0;
        var pxPerUnit = half / maxLogicalR;

        double tr = tone.R;
        double tg = tone.G;
        double tb = tone.B;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var lx = (x - half) / pxPerUnit;
                var ly = (y - half) / pxPerUnit;
                var d = Math.Sqrt(lx * lx + ly * ly);
                if (d >= maxLogicalR)
                {
                    continue;
                }

                var wideA = 0.32 * (1.0 - d / 13.0);
                var tightA = d < 7.0 ? 0.85 * (1.0 - d / 7.0) : 0.0;
                var glowA = 1.0 - (1.0 - wideA) * (1.0 - tightA);
                double r = tr, g = tg, b = tb, a = glowA;

                if (d < 3.4)
                {
                    var domeClip = ServerRackMath.Clamp((3.15 - d) * pxPerUnit);
                    if (domeClip > 0.001)
                    {
                        var cx = lx + 0.48;
                        var cy = ly + 0.72;
                        var ct = ServerRackMath.Clamp(Math.Sqrt(cx * cx + cy * cy) / (3.0 * 0.58));
                        var dr = Lerp(1.0, tr, ct);
                        var dg = Lerp(1.0, tg, ct);
                        var db = Lerp(1.0, tb, ct);
                        var outA = domeClip + a * (1.0 - domeClip);
                        if (outA > 1e-4)
                        {
                            r = (dr * domeClip + r * a * (1.0 - domeClip)) / outA;
                            g = (dg * domeClip + g * a * (1.0 - domeClip)) / outA;
                            b = (db * domeClip + b * a * (1.0 - domeClip)) / outA;
                            a = outA;
                        }
                    }
                }

                var idx = (y * size + x) * 4;
                pixels[idx + 0] = ToByte(r * a);
                pixels[idx + 1] = ToByte(g * a);
                pixels[idx + 2] = ToByte(b * a);
                pixels[idx + 3] = ToByte(a);
            }
        }
        return CreateBitmap(size, size, pixels);
    }

    private static Bitmap BuildPowerButtonCap(int size, ServerRackPalette p, double pw, double iconSize, Color iconColor)
    {
        var pixels = new byte[size * size * 4];
        var half = (size - 1) * 0.5;
        var capR = half * 0.80;
        var bezelOuter = capR + half * 0.14;

        // Precompute Lucide "power" SDF parameters in 24x24 viewBox space mapped onto the cap
        var iconPxDiameter = capR * 2.0 * (iconSize / pw);
        var pxPerVb = iconPxDiameter / 24.0;
        var halfStrokeVb = 0.5 * (2.25 / (iconSize / 24.0));
        var gapStartRad = Math.Atan2(6.6 - 12.0, 18.4 - 12.0);
        var gapEndRad = Math.Atan2(6.64 - 12.0, 5.63 - 12.0);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x - half;
                var dy = y - half;
                var d = Math.Sqrt(dx * dx + dy * dy);
                var idx = (y * size + x) * 4;

                if (d <= capR + 0.5)
                {
                    var alpha = ServerRackMath.Clamp(capR + 0.5 - d);
                    var gx = (dx / capR + 1.0) * 0.5 - 0.42;
                    var gy = (dy / capR + 1.0) * 0.5 - 0.34;
                    var gt = ServerRackMath.Clamp(Math.Sqrt(gx * gx + gy * gy) / 0.70);
                    double cr, cg, cb;
                    if (gt <= 0.55)
                    {
                        var t = gt / 0.55;
                        cr = Lerp(p.ScrewHi.R, p.Screw.R, t);
                        cg = Lerp(p.ScrewHi.G, p.Screw.G, t);
                        cb = Lerp(p.ScrewHi.B, p.Screw.B, t);
                    }
                    else
                    {
                        var t = (gt - 0.55) / 0.45;
                        cr = Lerp(p.Screw.R, p.ScrewLo.R, t);
                        cg = Lerp(p.Screw.G, p.ScrewLo.G, t);
                        cb = Lerp(p.Screw.B, p.ScrewLo.B, t);
                    }
                    if (d > capR - 0.5)
                    {
                        var bz = ServerRackMath.Clamp(d - (capR - 0.5));
                        cr = Lerp(cr, p.Bezel.R, bz);
                        cg = Lerp(cg, p.Bezel.G, bz);
                        cb = Lerp(cb, p.Bezel.B, bz);
                    }

                    // Bake Lucide "power" glyph onto the cap (eliminates 8 per-frame StrokePath calls)
                    var vx = 12.0 + dx / pxPerVb;
                    var vy = 12.0 + dy / pxPerVb;
                    var segY = Math.Clamp(vy, 2.0, 12.0);
                    var dSeg = Math.Sqrt((vx - 12.0) * (vx - 12.0) + (vy - segY) * (vy - segY));
                    var ang = Math.Atan2(vy - 12.0, vx - 12.0);
                    double dArc;
                    if (ang > gapEndRad && ang < gapStartRad)
                    {
                        var d1 = Math.Sqrt((vx - 18.4) * (vx - 18.4) + (vy - 6.6) * (vy - 6.6));
                        var d2 = Math.Sqrt((vx - 5.63) * (vx - 5.63) + (vy - 6.64) * (vy - 6.64));
                        dArc = Math.Min(d1, d2);
                    }
                    else
                    {
                        var vr = Math.Sqrt((vx - 12.0) * (vx - 12.0) + (vy - 12.0) * (vy - 12.0));
                        dArc = Math.Abs(vr - 9.0);
                    }
                    var iconCov = ServerRackMath.Clamp((halfStrokeVb - Math.Min(dSeg, dArc)) * pxPerVb + 0.5);
                    if (iconCov > 0.004)
                    {
                        var ia = iconCov * iconColor.A;
                        cr = Over(cr, iconColor.R, ia);
                        cg = Over(cg, iconColor.G, ia);
                        cb = Over(cb, iconColor.B, ia);
                    }

                    pixels[idx + 0] = ToByte(cr * alpha);
                    pixels[idx + 1] = ToByte(cg * alpha);
                    pixels[idx + 2] = ToByte(cb * alpha);
                    pixels[idx + 3] = ToByte(alpha);
                }
                else if (d <= bezelOuter + 0.5)
                {
                    var a = ServerRackMath.Clamp(bezelOuter + 0.5 - d);
                    pixels[idx + 0] = ToByte(p.Bezel.R * a);
                    pixels[idx + 1] = ToByte(p.Bezel.G * a);
                    pixels[idx + 2] = ToByte(p.Bezel.B * a);
                    pixels[idx + 3] = ToByte(a);
                }
                else
                {
                    var dy2 = y - (half + 1.5);
                    var d2 = Math.Sqrt(dx * dx + dy2 * dy2);
                    if (d2 <= bezelOuter + 0.5)
                    {
                        var a = ServerRackMath.Clamp(bezelOuter + 0.5 - d2) * p.BevelHi.A;
                        pixels[idx + 0] = ToByte(p.BevelHi.R * a);
                        pixels[idx + 1] = ToByte(p.BevelHi.G * a);
                        pixels[idx + 2] = ToByte(p.BevelHi.B * a);
                        pixels[idx + 3] = ToByte(a);
                    }
                }
            }
        }
        return CreateBitmap(size, size, pixels);
    }

    private static Bitmap BuildPowerRingGlow(int size, Color ledOk)
    {
        var pixels = new byte[size * size * 4];
        var half = (size - 1) * 0.5;
        var ringR = half * 0.68;
        double tr = ledOk.R;
        double tg = ledOk.G;
        double tb = ledOk.B;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x - half;
                var dy = y - half;
                var d = Math.Sqrt(dx * dx + dy * dy);
                var delta = Math.Abs(d - ringR);
                if (delta > half * 0.32)
                {
                    continue;
                }

                var crisp = ServerRackMath.Clamp((1.8 - delta) / 0.9);
                var halo = Math.Max(0.0, 1.0 - delta / (half * 0.30)) * 0.42;
                var a = Math.Max(crisp, halo);
                var idx = (y * size + x) * 4;
                pixels[idx + 0] = ToByte(tr * a);
                pixels[idx + 1] = ToByte(tg * a);
                pixels[idx + 2] = ToByte(tb * a);
                pixels[idx + 3] = ToByte(a);
            }
        }
        return CreateBitmap(size, size, pixels);
    }

    private static Bitmap BuildSoftShadowTop(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var v = y / (double)(height - 1);
            for (var x = 0; x < width; x++)
            {
                var u = (x / (double)(width - 1) - 0.5) * 2.0;
                var d = Math.Sqrt(u * u + (v / 0.60) * (v / 0.60));
                var a = Math.Max(0.0, 1.0 - d);
                a *= a;
                var idx = (y * width + x) * 4;
                pixels[idx + 0] = 0;
                pixels[idx + 1] = 0;
                pixels[idx + 2] = 0;
                pixels[idx + 3] = ToByte(a);
            }
        }
        return CreateBitmap(width, height, pixels);
    }

    private static Bitmap BuildFanRotorStrip(int frameSize, int frames)
    {
        var stripW = frameSize * frames;
        var stripPixels = new byte[stripW * frameSize * 4];
        var stepDeg = ServerRackTextureSet.FanPeriodDeg / frames;
        for (var f = 0; f < frames; f++)
        {
            var framePixels = BuildFanRotorPixels(frameSize, blur: true, angleOffsetDeg: f * stepDeg);
            var dstX = f * frameSize * 4;
            var rowBytes = frameSize * 4;
            for (var y = 0; y < frameSize; y++)
            {
                Buffer.BlockCopy(framePixels, y * rowBytes, stripPixels, y * stripW * 4 + dstX, rowBytes);
            }
        }
        return CreateBitmap(stripW, frameSize, stripPixels);
    }

    private static Bitmap BuildFanRotor(int size, bool blur, double angleOffsetDeg)
        => CreateBitmap(size, size, BuildFanRotorPixels(size, blur, angleOffsetDeg));

    private static byte[] BuildFanRotorPixels(int size, bool blur, double angleOffsetDeg)
    {
        var c40 = Oklch.ToColor(0.40, 0, 0);
        var c27 = Oklch.ToColor(0.27, 0, 0);
        var c12 = Oklch.ToColor(0.12, 0, 0);
        var hubHi = Oklch.ToColor(0.32, 0, 0);
        var hubLo = Oklch.ToColor(0.14, 0, 0);

        var pixels = new byte[size * size * 4];
        var half = (size - 1) * 0.5;
        var radius = size * 0.5 - 1.5;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = (x - half) / radius;
                var dy = (y - half) / radius;
                var r = Math.Sqrt(dx * dx + dy * dy);
                var edgeAlpha = ServerRackMath.Clamp((1.0 - r) * radius * (blur ? 0.5 : 1.0));
                var idx = (y * size + x) * 4;
                if (edgeAlpha <= 0.004)
                {
                    continue;
                }

                double cr, cg, cb;
                if (r < 0.32)
                {
                    var hr = r / 0.32;
                    var t = hr <= 0.40 ? 0.0 : ServerRackMath.Clamp((hr - 0.40) / 0.32);
                    cr = Lerp(hubHi.R, hubLo.R, t);
                    cg = Lerp(hubHi.G, hubLo.G, t);
                    cb = Lerp(hubHi.B, hubLo.B, t);
                }
                else
                {
                    var deg = ((Math.Atan2(dy, dx) * 180.0 / Math.PI - angleOffsetDeg) % 72.0 + 72.0) % 72.0;
                    if (deg < 20.0)
                    {
                        var t = deg / 20.0;
                        cr = Lerp(c40.R, c27.R, t); cg = Lerp(c40.G, c27.G, t); cb = Lerp(c40.B, c27.B, t);
                    }
                    else if (deg < 34.0)
                    {
                        var t = (deg - 20.0) / 14.0;
                        cr = Lerp(c27.R, c12.R, t); cg = Lerp(c27.G, c12.G, t); cb = Lerp(c27.B, c12.B, t);
                    }
                    else if (deg < 64.0)
                    {
                        cr = c12.R; cg = c12.G; cb = c12.B;
                    }
                    else
                    {
                        var t = (deg - 64.0) / 8.0;
                        cr = Lerp(c12.R, c40.R, t); cg = Lerp(c12.G, c40.G, t); cb = Lerp(c12.B, c40.B, t);
                    }
                }

                pixels[idx + 0] = ToByte(cr * edgeAlpha);
                pixels[idx + 1] = ToByte(cg * edgeAlpha);
                pixels[idx + 2] = ToByte(cb * edgeAlpha);
                pixels[idx + 3] = ToByte(edgeAlpha);
            }
        }

        if (blur)
        {
            pixels = BoxBlur3x3(pixels, size, size);
        }
        return pixels;
    }

    /// <summary>
    /// Renders an exact 2x-supersampled Catmull-Rom sparkline (anti-aliased 1.75px stroke + 32%..0% vertical area fill)
    /// into a reusable <see cref="Bitmap"/> so scrolling and reveal animations execute as a single GPU textured quad
    /// with zero per-frame CPU path rasterization or ClipPath masks.
    /// </summary>
    public static Bitmap RenderSparklineBitmap(
        Bitmap? existing,
        float[] samples,
        double maxVal,
        float trackW,
        float sparkH,
        Color color)
    {
        const int scale = 2;
        int texW = Math.Max(4, (int)MathF.Ceiling(trackW * scale));
        int texH = Math.Max(4, (int)MathF.Ceiling(sparkH * scale));

        Bitmap bmp;
        if (existing is not null && !existing.IsDisposed && existing.Width == texW && existing.Height == texH)
        {
            bmp = existing;
        }
        else
        {
            existing?.Dispose();
            bmp = new Bitmap(new PixelSize(texW, texH), PixelFormat.Rgba8888);
        }

        // Precompute exact Catmull-Rom y(x) and inverse normal 1/sqrt(1 + (dy/dx)^2) for each pixel column
        double sy = sparkH / 40.0;
        double dxSeg = trackW / 35.0;
        double invDxSeg = dxSeg > 1e-6 ? 1.0 / dxSeg : 0.0;
        double invMaxVal = maxVal > 1e-9 ? 1.0 / maxVal : 1.0;

        Span<float> sampleY = stackalloc float[36];
        for (int s = 0; s < 36; s++)
        {
            double norm = ServerRackMath.Clamp(samples[s] * invMaxVal);
            sampleY[s] = (float)((37.0 - 33.0 * norm) * sy);
        }

        Span<float> colY = texW <= 1024 ? stackalloc float[texW] : new float[texW];
        Span<float> colInvNorm = texW <= 1024 ? stackalloc float[texW] : new float[texW];

        for (int px = 0; px < texW; px++)
        {
            double lx = (px + 0.5) / scale;
            double segPos = lx * invDxSeg;
            int i = (int)segPos;
            if (i < 0) i = 0;
            else if (i > 34) i = 34;
            double t = Math.Clamp(segPos - i, 0.0, 1.0);

            double ym1 = sampleY[i > 0 ? i - 1 : 0];
            double y0 = sampleY[i];
            double y1 = sampleY[i + 1];
            double y2 = sampleY[i + 2 <= 35 ? i + 2 : 35];

            double c1 = y0 + (y1 - ym1) / 6.0;
            double c2 = y1 - (y2 - y0) / 6.0;
            double u = 1.0 - t;
            double u2 = u * u;
            double t2 = t * t;

            double y = u2 * u * y0 + 3.0 * u2 * t * c1 + 3.0 * u * t2 * c2 + t2 * t * y1;
            double dyDt = 3.0 * u2 * (c1 - y0) + 6.0 * u * t * (c2 - c1) + 3.0 * t2 * (y1 - c2);
            double slope = dyDt * invDxSeg;
            colY[px] = (float)y;
            colInvNorm[px] = (float)(1.0 / Math.Sqrt(1.0 + slope * slope));
        }

        float cr = color.R;
        float cg = color.G;
        float cb = color.B;
        float ca = color.A;
        const float halfStroke = 0.875f; // 1.75px logical stroke width
        float invH = 1f / MathF.Max(1f, sparkH);

        for (int py = 0; py < texH; py++)
        {
            var row = bmp.GetRow(py);
            float ly = (py + 0.5f) / scale;
            float gradAlpha = 0.32f * Math.Clamp(1f - ly * invH, 0f, 1f);

            for (int px = 0; px < texW; px++)
            {
                float dySigned = ly - colY[px];
                float invNorm = colInvNorm[px];
                float perpDist = MathF.Abs(dySigned) * invNorm;

                // Early-out transparent pixels well above the curve
                if (dySigned < -halfStroke - 1.0f && perpDist > halfStroke + 1.0f)
                {
                    int z = px * 4;
                    row[z] = 0;
                    row[z + 1] = 0;
                    row[z + 2] = 0;
                    row[z + 3] = 0;
                    continue;
                }

                float belowCov = Math.Clamp(0.5f + dySigned * invNorm * scale, 0f, 1f);
                float areaA = belowCov * gradAlpha;
                float lineA = Math.Clamp((halfStroke - perpDist) * scale + 0.5f, 0f, 1f);
                float outA = (lineA + areaA * (1f - lineA)) * ca;

                int idx = px * 4;
                if (outA <= 0.002f)
                {
                    row[idx] = 0;
                    row[idx + 1] = 0;
                    row[idx + 2] = 0;
                    row[idx + 3] = 0;
                }
                else
                {
                    row[idx] = (byte)Math.Clamp((int)(cr * outA * 255f + 0.5f), 0, 255);
                    row[idx + 1] = (byte)Math.Clamp((int)(cg * outA * 255f + 0.5f), 0, 255);
                    row[idx + 2] = (byte)Math.Clamp((int)(cb * outA * 255f + 0.5f), 0, 255);
                    row[idx + 3] = (byte)Math.Clamp((int)(outA * 255f + 0.5f), 0, 255);
                }
            }
        }

        bmp.Invalidate();
        return bmp;
    }

    private static byte[] BoxBlur3x3(byte[] src, int width, int height)
    {
        var dst = new byte[src.Length];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                int r = 0, g = 0, b = 0, a = 0, count = 0;
                for (var oy = -1; oy <= 1; oy++)
                {
                    var yy = y + oy;
                    if (yy < 0 || yy >= height)
                    {
                        continue;
                    }
                    for (var ox = -1; ox <= 1; ox++)
                    {
                        var xx = x + ox;
                        if (xx < 0 || xx >= width)
                        {
                            continue;
                        }
                        var si = (yy * width + xx) * 4;
                        r += src[si + 0];
                        g += src[si + 1];
                        b += src[si + 2];
                        a += src[si + 3];
                        count++;
                    }
                }
                var di = (y * width + x) * 4;
                dst[di + 0] = (byte)(r / count);
                dst[di + 1] = (byte)(g / count);
                dst[di + 2] = (byte)(b / count);
                dst[di + 3] = (byte)(a / count);
            }
        }
        return dst;
    }

    private static Bitmap CreateBitmap(int width, int height, byte[] rgbaPremulPixels)
    {
        var bitmap = new Bitmap(new PixelSize(width, height), PixelFormat.Rgba8888);
        var rowBytes = width * 4;
        for (var y = 0; y < height; y++)
        {
            var dst = bitmap.GetRow(y);
            rgbaPremulPixels.AsSpan(y * rowBytes, rowBytes).CopyTo(dst);
        }
        bitmap.Invalidate();
        return bitmap;
    }
}
