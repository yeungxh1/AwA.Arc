using System;
using System.Runtime.CompilerServices;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.EclipseToggle;

/// <summary>Computed track/sun/moon layout geometry inside a <see cref="Rect"/> viewport.</summary>
internal readonly record struct EclipseToggleLayout(
    Rect Viewport,
    Rect TrackRect,
    float TrackRadius,
    float MoonRadius,
    float SunRadius,
    float LeftCx,
    float RightCx,
    float CenterY)
{
    public float MoonCenterX(double progress)
        => LeftCx + (RightCx - LeftCx) * (float)Math.Clamp(progress, 0.0, 1.0);

    public float SunCenterX => RightCx;

    public static EclipseToggleLayout Compute(Rect viewport, EclipseToggleMode mode, float explicitTrackW, float explicitTrackH)
    {
        float vw = MathF.Max(1f, viewport.Width);
        float vh = MathF.Max(1f, viewport.Height);

        float trackH;
        float trackW;
        if (explicitTrackW > 0f && explicitTrackH > 0f)
        {
            trackW = explicitTrackW;
            trackH = explicitTrackH;
        }
        else if (explicitTrackH > 0f)
        {
            trackH = explicitTrackH;
            trackW = trackH * EclipseToggleDefaults.TrackAspectRatio;
        }
        else if (explicitTrackW > 0f)
        {
            trackW = explicitTrackW;
            trackH = trackW / EclipseToggleDefaults.TrackAspectRatio;
        }
        else if (mode == EclipseToggleMode.Stage)
        {
            trackH = MathF.Min(vh * EclipseToggleDefaults.StageTrackHeightRatio, (vw * 0.66f) / EclipseToggleDefaults.TrackAspectRatio);
            trackW = trackH * EclipseToggleDefaults.TrackAspectRatio;
        }
        else
        {
            float padFactor = 0.84f;
            trackH = MathF.Min(vh * padFactor, (vw * padFactor) / EclipseToggleDefaults.TrackAspectRatio);
            trackW = trackH * EclipseToggleDefaults.TrackAspectRatio;
        }

        trackH = MathF.Max(16f, trackH);
        trackW = MathF.Max(trackH * 1.4f, trackW);

        float tx = viewport.X + (vw - trackW) * 0.5f;
        float ty = viewport.Y + (vh - trackH) * 0.5f;
        var trackRect = new Rect(tx, ty, trackW, trackH);

        float trackRadius = trackH * 0.5f;
        float moonRadius = trackH * (EclipseToggleDefaults.MoonDiameterRatio * 0.5f);
        float sunRadius = trackH * (EclipseToggleDefaults.SunDiameterRatio * 0.5f);
        float endcapOffset = trackH * EclipseToggleDefaults.EndcapCenterRatio;

        return new EclipseToggleLayout(
            viewport,
            trackRect,
            trackRadius,
            moonRadius,
            sunRadius,
            tx + endcapOffset,
            tx + trackW - endcapOffset,
            ty + trackH * 0.5f);
    }
}

/// <summary>
/// Extreme-performance <see cref="DrawingContext"/> compositor for <see cref="EclipseToggle"/>:
/// pre-baked premultiplied RGBA sprites for volumetric coronal streamers, star halos, 4-point diffraction flares,
/// and diamond-ring starburst (0 per-frame brush/gradient allocations in those passes), plus a color-quantized
/// zero-allocation batched <see cref="PathBuilder"/> vortex renderer collapsing 1,080+ curved streaks (~3,500 lines)
/// <summary>
/// Extreme-performance zero-allocation compositor for <see cref="EclipseToggle"/>:
/// renders the atmospheric sky, 266-star field, recessed pill track, dynamic solar bloom, 3D normal-mapped rolling
/// Moon, volumetric corona, and colour-batched filled tapered comets for the solar mane, post-totality outward swirl,
/// and dawn inward swirl.
/// </summary>
internal sealed class EclipseToggleRenderer : IDisposable
{
    // Shared immutable premultiplied RGBA sprites (built once, zero per-frame allocations!)
    private static readonly Lazy<Bitmap> s_coronaSprite = new(BuildCoronaSprite, LazyThreadSafetyMode.ExecutionAndPublication);
    private static readonly Lazy<Bitmap> s_diamondRingSprite = new(BuildDiamondRingSprite, LazyThreadSafetyMode.ExecutionAndPublication);

    private readonly EclipseMoonRenderer _moonRenderer = new();
    private readonly EclipseStarfieldRenderer _starfieldRenderer = new();
    private const int SwirlBins = 14;
    private readonly PathBuilder[] _swirlStrong = CreateBuilders(SwirlBins);
    private readonly PathBuilder[] _swirlMid = CreateBuilders(SwirlBins);
    private readonly PathBuilder[] _swirlWeak = CreateBuilders(SwirlBins);
    private readonly PathBuilder[] _swirlGlow = CreateBuilders(SwirlBins);
    private readonly int[] _swirlStrongN = new int[SwirlBins];
    private readonly int[] _swirlMidN = new int[SwirlBins];
    private readonly int[] _swirlWeakN = new int[SwirlBins];
    private readonly int[] _swirlGlowN = new int[SwirlBins];
    private readonly Color[] _swirlBinColors = new Color[SwirlBins];
    private const int ManeBins = 4;
    private readonly PathBuilder[] _maneGlow = CreateBuilders(ManeBins);
    private readonly PathBuilder[] _maneBody = CreateBuilders(ManeBins);
    private readonly PathBuilder[] _maneCore = CreateBuilders(ManeBins);
    private readonly int[] _maneCounts = new int[ManeBins];

    private Filter? _trackShadowBlur;
    private float _trackShadowBlurSigma = -1f;
    private Filter? _moonAoBlur;
    private float _moonAoBlurSigma = -1f;
    private Filter? _coronaRingBlur;
    private float _coronaRingBlurSigma = -1f;

    // Quantized gradient brush caches: zero heap allocations in idle Dark (30fps) and idle Light modes!
    private readonly record struct Radial4Key(int X, int Y, int R, int A, int B, int C);
    private Radial4Key _washKey; private RadialGradientBrush? _washBrush;
    private Radial4Key _scatterKey; private RadialGradientBrush? _scatterBrush;
    private Radial4Key _riseKey; private RadialGradientBrush? _riseBrush;
    private Radial4Key _haloKey; private RadialGradientBrush? _haloBrush;
    private Radial4Key _floorKey; private LinearGradientBrush? _floorBrush;
    private Radial4Key _floorSunKey; private RadialGradientBrush? _floorSunBrush;
    private Radial4Key _rightGlareKey; private RadialGradientBrush? _rightGlareBrush;
    private Radial4Key _lipGlowKey; private RadialGradientBrush? _lipGlowBrush;
    private Radial4Key _sunBloomKey; private RadialGradientBrush? _sunBloomBrush;
    private Radial4Key _sunDiscKey; private RadialGradientBrush? _sunDiscBrush;
    private Radial4Key _maneBloomKey; private RadialGradientBrush? _maneBloomBrush;

    /// <summary>Total number of gradient brushes constructed (exposed for zero-rebuild cache tests).</summary>
    internal int BrushBuildCount { get; private set; }

    private static int QPos(float v) => (int)MathF.Round(v * 2f);
    private static int QFrac(float v, float scale = 250f) => (int)MathF.Round(v * scale);
    private static int QRgb(Color c) => ((int)(c.R * 255f) << 16) | ((int)(c.G * 255f) << 8) | (int)(c.B * 255f);

    public void Draw(
        DrawingContext dc,
        in EclipseToggleLayout layout,
        EclipseVortexEngine engine,
        EclipseToggleMode mode,
        bool isFocused,
        bool isHovered)
    {
        float p = (float)engine.Progress;
        float dark = (float)engine.SkyDarkness;
        float sunrise = (float)engine.SunriseWarmth;
        float silDip = (float)engine.SilhouetteDip;
        float starAlpha = (float)engine.StarFieldOpacity;
        float corona = (float)engine.CoronaIntensity;
        float diamond = (float)engine.DiamondRingIntensity;
        float time = (float)engine.AmbientTime;
        int dir = engine.TransitionDirection;
        float moonCx = layout.MoonCenterX(p);
        float sunCx = layout.SunCenterX;
        float cy = layout.CenterY;

        EnsureBlurFilters(layout.TrackRect.Height);

        // 1. Atmospheric Stage Backdrop + Wide Solar Scatter Wash
        if (mode == EclipseToggleMode.Stage)
        {
            DrawStageBackdrop(dc, layout, p, dark, sunrise, corona, diamond, dir);
        }

        // 2. Resting starfield: razor-sharp pinpoints, faint coloured dust, hero hairline diffraction spikes.
        if (mode == EclipseToggleMode.Stage && starAlpha > 0.002f)
        {
            _starfieldRenderer.Draw(dc, layout, engine.Stars, dark, time, moonCx, movingPass: false);
        }

        // 3. Soft-Neumorphic Recessed Pill Track
        DrawRecessedTrack(dc, layout, p, dark, sunrise, corona, isFocused);

        // 4. Sun Ambient Glow Spill + Incandescent Sun Disc
        DrawSunAndBloom(dc, layout, p, dark, sunrise, diamond, mode, (float)engine.DawnPhase, dir);

        // 5. Moon Contact Ambient Occlusion Shadow inside track
        DrawMoonContactShadow(dc, layout, moonCx, cy, p, dark);

        // 6. Volumetric Total-Eclipse Corona (pre-baked organic streamer sprite + exact r=1.00 chromosphere rim!)
        if (corona > 0.004f)
        {
            DrawEclipseCorona(dc, sunCx, cy, layout.MoonRadius, corona, time);
        }

        // 6b. Pre-totality solar mane: dense glowing radial streaks erupting from the Sun's rim, passing behind the Moon.
        if (engine.PreSparkCount > 0)
        {
            DrawSolarMane(dc, layout, engine);
        }

        // 7. Real-Time 3D Normal-Mapped Cratered Moon Sphere (precomputed LUT, <0.10 ms!)
        DrawMoon(dc, moonCx, cy, layout.MoonRadius, p, dark, sunrise, silDip, corona, diamond, isHovered);

        // 8. Soft crescent rim glow right before totality
        if (diamond > 0.01f)
        {
            DrawDiamondRing(dc, moonCx + layout.MoonRadius * 0.97f, cy, layout.MoonRadius, diamond);
        }

        // 9. Post-totality outward swirl and dawn inward swirl (both colour-batched filled tapered comets, zero allocs).
        if (engine.OutwardCount > 0)
        {
            DrawOutwardSwirl(dc, layout, engine, dark);
        }
        if (engine.InwardCount > 0)
        {
            DrawInwardSwirl(dc, layout, engine, dark);
        }

        // 10. Stars being born from / swallowed by the vortex: tapered needles collapsing into (or stretching from) pinpoints.
        if (mode == EclipseToggleMode.Stage && starAlpha > 0.002f)
        {
            _starfieldRenderer.Draw(dc, layout, engine.Stars, dark, time, moonCx, movingPass: true);
        }
    }

    public void Dispose()
    {
        _moonRenderer.Dispose();
    }

    private static PathBuilder[] CreateBuilders(int count)
    {
        var arr = new PathBuilder[count];
        for (int i = 0; i < count; i++) arr[i] = new PathBuilder();
        return arr;
    }

    private void EnsureBlurFilters(float trackHeight)
    {
        float s1 = MathF.Max(1.8f, trackHeight * 0.044f);
        if (MathF.Abs(s1 - _trackShadowBlurSigma) > 0.25f)
        {
            _trackShadowBlurSigma = s1;
            _trackShadowBlur = new Filter(FilterOperation.Blur(s1));
        }

        float s2 = MathF.Max(2.0f, trackHeight * 0.056f);
        if (MathF.Abs(s2 - _moonAoBlurSigma) > 0.25f)
        {
            _moonAoBlurSigma = s2;
            _moonAoBlur = new Filter(FilterOperation.Blur(s2));
        }

        float s3 = MathF.Max(0.9f, trackHeight * 0.010f);
        if (MathF.Abs(s3 - _coronaRingBlurSigma) > 0.15f)
        {
            _coronaRingBlurSigma = s3;
            _coronaRingBlur = new Filter(FilterOperation.Blur(s3));
        }
    }

    /// <summary>Sun rim colour across the dawn, sampled from the reference video every 0.1 s after night breaks.</summary>
    private static Color EvaluateDawnSun(float d)
    {
        float x = Math.Clamp(d, 0f, 1f);
        if (x < 0.18f) return EclipseVortexEngine.LerpColor(new Color(0.62f, 0.27f, 0.12f), new Color(0.65f, 0.30f, 0.14f), x / 0.18f);
        if (x < 0.32f) return EclipseVortexEngine.LerpColor(new Color(0.65f, 0.30f, 0.14f), new Color(0.88f, 0.59f, 0.30f), (x - 0.18f) / 0.14f);
        if (x < 0.53f) return EclipseVortexEngine.LerpColor(new Color(0.88f, 0.59f, 0.30f), new Color(0.90f, 0.62f, 0.32f), (x - 0.32f) / 0.21f);
        if (x < 0.63f) return EclipseVortexEngine.LerpColor(new Color(0.90f, 0.62f, 0.32f), new Color(0.98f, 0.81f, 0.46f), (x - 0.53f) / 0.10f);
        if (x < 0.79f) return EclipseVortexEngine.LerpColor(new Color(0.98f, 0.81f, 0.46f), new Color(0.97f, 0.88f, 0.62f), (x - 0.63f) / 0.16f);
        if (x < 0.90f) return EclipseVortexEngine.LerpColor(new Color(0.97f, 0.88f, 0.62f), new Color(1.00f, 0.95f, 0.72f), (x - 0.79f) / 0.11f);
        return EclipseVortexEngine.LerpColor(new Color(1.00f, 0.95f, 0.72f), new Color(1.00f, 0.955f, 0.65f), (x - 0.90f) / 0.10f);
    }

    private static Color EvaluateSkyBaseColor(float dark, int transitionDir)
    {
        float d = Math.Clamp(dark, 0f, 1f);
        // Soft periwinkle-lavender sky during Dark->Light dawn transition (matches t=7.35..7.70!)
        if (transitionDir < 0 && d > 0.01f && d < 0.72f)
        {
            float dawnTint = MathF.Sin((d / 0.72f) * MathF.PI) * 0.42f;
            var baseCol = EvaluateSkyRamp(d);
            return EclipseVortexEngine.LerpColor(baseCol, Color.FromRgba(174, 166, 200, 255), dawnTint);
        }
        return EvaluateSkyRamp(d);
    }

    private static Color EvaluateSkyRamp(float d)
    {
        if (d < 0.45f)
        {
            return EclipseVortexEngine.LerpColor(
                Color.FromRgba(232, 230, 226, 255),
                Color.FromRgba(173, 176, 193, 255),
                d / 0.45f);
        }
        if (d < 0.78f)
        {
            return EclipseVortexEngine.LerpColor(
                Color.FromRgba(173, 176, 193, 255),
                Color.FromRgba(82, 87, 114, 255),
                (d - 0.45f) / 0.33f);
        }
        return EclipseVortexEngine.LerpColor(
            Color.FromRgba(82, 87, 114, 255),
            Color.FromRgba(17, 19, 23, 255),
            (d - 0.78f) / 0.22f);
    }

    private void DrawStageBackdrop(
        DrawingContext dc,
        in EclipseToggleLayout layout,
        float p,
        float dark,
        float sunrise,
        float corona,
        float diamond,
        int dir)
    {
        var vp = layout.Viewport;
        var baseSky = EvaluateSkyBaseColor(dark, dir);
        dc.FillRect(vp, baseSky);

        float sunCx = layout.SunCenterX;
        float cy = layout.CenterY;
        float maxSpan = MathF.Max(vp.Width, vp.Height);

        // 1. Wide warm Light-mode studio solar wash across the right half
        float dayVisibility = Math.Clamp(1f - dark * 2.0f, 0f, 1f);
        if (dayVisibility > 0.005f)
        {
            float rWash = maxSpan * 0.85f;
            var key = new Radial4Key(QPos(sunCx), QPos(cy), QPos(rWash), QFrac(dayVisibility), 0, 0);
            if (_washBrush is null || _washKey != key)
            {
                _washKey = key;
                BrushBuildCount++;
                _washBrush = new RadialGradientBrush(
                    new Point(sunCx, cy),
                    rWash,
                    [
                        new GradientStop(0.00f, new Color(1.00f, 0.996f, 0.94f, 0.94f * dayVisibility)),
                        new GradientStop(0.24f, new Color(1.00f, 0.986f, 0.93f, 0.66f * dayVisibility)),
                        new GradientStop(0.58f, new Color(0.97f, 0.950f, 0.92f, 0.28f * dayVisibility)),
                        new GradientStop(1.00f, new Color(0.95f, 0.935f, 0.91f, 0.00f)),
                    ]);
            }
            dc.FillRect(vp, new Paint(_washBrush));
        }

        // 2. Wide warm sunset-amber atmospheric scatter across right half during Light->Dark partial eclipse
        float eclipseScatter = dir > 0 ? MathF.Sin(Math.Clamp(dark, 0f, 1f) * MathF.PI) * (0.58f + 0.55f * diamond) : 0f;
        if (eclipseScatter > 0.005f)
        {
            float rScatter = maxSpan * 0.74f;
            var key = new Radial4Key(QPos(sunCx), QPos(cy), QPos(rScatter), QFrac(eclipseScatter), 0, 0);
            if (_scatterBrush is null || _scatterKey != key)
            {
                _scatterKey = key;
                BrushBuildCount++;
                _scatterBrush = new RadialGradientBrush(
                    new Point(sunCx, cy),
                    rScatter,
                    [
                        new GradientStop(0.00f, new Color(1.00f, 0.80f, 0.52f, 0.66f * eclipseScatter)),
                        new GradientStop(0.36f, new Color(0.90f, 0.66f, 0.56f, 0.44f * eclipseScatter)),
                        new GradientStop(0.72f, new Color(0.54f, 0.42f, 0.46f, 0.12f * eclipseScatter)),
                        new GradientStop(1.00f, new Color(0.42f, 0.36f, 0.44f, 0.00f)),
                    ]);
            }
            dc.FillRect(vp, new Paint(_scatterBrush));
        }

        // 3. Sunrise terracotta->apricot glow during Dark -> Light (lingers softly into lavender twilight!)
        float sunriseWashMask = sunrise * SmoothStep(0.95f, 0.72f, p);
        if (sunriseWashMask > 0.005f)
        {
            float rRise = maxSpan * 0.74f;
            float clampedDark = Math.Clamp(dark, 0f, 1f);
            var key = new Radial4Key(QPos(sunCx), QPos(cy), QPos(rRise), QFrac(sunriseWashMask), QFrac(clampedDark), 0);
            if (_riseBrush is null || _riseKey != key)
            {
                _riseKey = key;
                BrushBuildCount++;
                Color inner = EclipseVortexEngine.LerpColor(
                    new Color(0.98f, 0.76f, 0.58f, 0.56f * sunriseWashMask),
                    new Color(0.76f, 0.40f, 0.20f, 0.54f * sunriseWashMask),
                    clampedDark);
                Color mid = EclipseVortexEngine.LerpColor(
                    new Color(0.93f, 0.72f, 0.74f, 0.34f * sunriseWashMask),
                    new Color(0.38f, 0.24f, 0.17f, 0.34f * sunriseWashMask),
                    clampedDark);
                _riseBrush = new RadialGradientBrush(
                    new Point(sunCx, cy),
                    rRise,
                    [
                        new GradientStop(0.00f, inner),
                        new GradientStop(0.48f, mid),
                        new GradientStop(1.00f, new Color(mid.R, mid.G, mid.B, 0f)),
                    ]);
            }
            dc.FillRect(vp, new Paint(_riseBrush));
        }

        // 4. Subtle deep-space ambient corona glow around the eclipsed moon at rest (quantized so 30fps idle hits 100% cache!)
        if (corona > 0.01f && dark > 0.6f)
        {
            float rDarkHalo = layout.MoonRadius * 2.65f;
            int qCorona = QFrac(Math.Clamp(corona, 0f, 1.2f), 10f);
            var key = new Radial4Key(QPos(sunCx), QPos(cy), QPos(rDarkHalo), qCorona, 0, 0);
            if (_haloBrush is null || _haloKey != key)
            {
                _haloKey = key;
                BrushBuildCount++;
                float alpha = (qCorona / 10f) * 0.11f;
                _haloBrush = new RadialGradientBrush(
                    new Point(sunCx, cy),
                    rDarkHalo,
                    [
                        new GradientStop(0.00f, new Color(0.92f, 0.89f, 0.82f, alpha)),
                        new GradientStop(0.55f, new Color(0.55f, 0.53f, 0.52f, alpha * 0.32f)),
                        new GradientStop(1.00f, new Color(0.10f, 0.11f, 0.14f, 0f)),
                    ]);
            }
            dc.FillRect(vp, new Paint(_haloBrush));
        }
    }

    private void DrawRecessedTrack(
        DrawingContext dc,
        in EclipseToggleLayout layout,
        float p,
        float dark,
        float sunrise,
        float corona,
        bool isFocused)
    {
        var tr = layout.TrackRect;
        float r = layout.TrackRadius;
        var pill = new RoundRect(tr, r);
        float h = tr.Height;
        var skyBase = EvaluateSkyRamp(dark);

        // 1. Soft bottom-right catch-light lip outside pill (ultra-subtle in Dark mode so dark track dissolves gently!)
        float outerLipOffset = MathF.Max(0.8f, h * 0.008f);
        var outerBottomColor = EclipseVortexEngine.LerpColor(
            new Color(1.00f, 0.998f, 0.992f, 0.78f),
            new Color(0.14f, 0.155f, 0.19f, 0.10f),
            MathF.Sqrt(dark));
        dc.StrokeRoundRect(
            new RoundRect(new Rect(tr.X + outerLipOffset * 0.35f, tr.Y + outerLipOffset, tr.Width, tr.Height), r),
            new Paint(outerBottomColor),
            new Stroke(MathF.Max(1.0f, h * 0.012f)));

        // 2. Clip inside pill cavity
        dc.Save();
        dc.ClipRoundRect(pill);

        // Sky-harmonized concave floor gradient (cached, dissolves deeply into obsidian in Dark mode)
        var floorKey = new Radial4Key(QPos(tr.X), QPos(tr.Y), QPos(tr.Height), QFrac(dark), 0, 0);
        if (_floorBrush is null || _floorKey != floorKey)
        {
            _floorKey = floorKey;
            BrushBuildCount++;
            float darkDim = 1f - 0.18f * SmoothStep(0.65f, 1.0f, dark);
            var floorTop = new Color(
                MathF.Max(0f, skyBase.R * 0.91f * darkDim - 0.012f),
                MathF.Max(0f, skyBase.G * 0.91f * darkDim - 0.012f),
                MathF.Max(0f, skyBase.B * 0.92f * darkDim - 0.008f),
                1f);
            var floorMid = new Color(
                MathF.Max(0f, skyBase.R * 0.97f * darkDim),
                MathF.Max(0f, skyBase.G * 0.97f * darkDim),
                MathF.Max(0f, skyBase.B * 0.98f * darkDim),
                1f);
            var floorBot = new Color(
                MathF.Min(1f, skyBase.R * 1.035f * darkDim + 0.01f * (1f - dark)),
                MathF.Min(1f, skyBase.G * 1.035f * darkDim + 0.01f * (1f - dark)),
                MathF.Min(1f, skyBase.B * 1.035f * darkDim + 0.01f * (1f - dark)),
                1f);
            _floorBrush = new LinearGradientBrush(
                new Point(tr.X, tr.Y),
                new Point(tr.X, tr.Y + tr.Height),
                [
                    new GradientStop(0.00f, floorTop),
                    new GradientStop(0.45f, floorMid),
                    new GradientStop(1.00f, floorBot),
                ]);
        }
        dc.FillRect(tr, new Paint(_floorBrush));

        // Warm creamy-white solar bounce flooding the right half of the recessed floor
        float sunFloorVis = Math.Clamp(1f - dark * 0.88f, 0f, 1f);
        if (sunFloorVis > 0.01f || (sunrise > 0.01f && p < 0.85f))
        {
            float sunriseBounce = sunrise * SmoothStep(0.86f, 0.55f, p);
            float rFloorSun = layout.TrackRect.Width * 0.68f;
            var fsKey = new Radial4Key(QPos(layout.SunCenterX), QPos(layout.CenterY), QPos(rFloorSun), QFrac(sunFloorVis), QFrac(sunriseBounce), QFrac(dark));
            if (_floorSunBrush is null || _floorSunKey != fsKey)
            {
                _floorSunKey = fsKey;
                BrushBuildCount++;
                Color bounceInner = sunriseBounce > 0.05f
                    ? EclipseVortexEngine.LerpColor(
                        new Color(1.00f, 0.992f, 0.90f, 0.92f * sunFloorVis),
                        new Color(0.88f, 0.46f, 0.20f, 0.34f * sunriseBounce * (1f - dark * 0.55f)),
                        Math.Clamp(sunriseBounce, 0f, 1f))
                    : new Color(1.00f, 0.996f, 0.93f, 0.96f * sunFloorVis);

                _floorSunBrush = new RadialGradientBrush(
                    new Point(layout.SunCenterX, layout.CenterY),
                    rFloorSun,
                    [
                        new GradientStop(0.00f, bounceInner),
                        new GradientStop(0.50f, new Color(bounceInner.R, bounceInner.G, bounceInner.B, bounceInner.A * 0.52f)),
                        new GradientStop(1.00f, new Color(bounceInner.R, bounceInner.G, bounceInner.B, 0f)),
                    ]);
            }
            dc.FillRect(tr, new Paint(_floorSunBrush));
        }

        // Soft porcelain recessed top-left inner wall shadow (smooth blurred bevel, no harsh dark line!)
        float insetStroke = MathF.Max(4f, h * 0.095f);
        float shiftX = h * 0.024f;
        float shiftY = h * 0.035f;
        var wallShadowRect = new Rect(
            tr.X - insetStroke * 0.45f + shiftX,
            tr.Y - insetStroke * 0.45f + shiftY,
            tr.Width + insetStroke * 0.9f,
            tr.Height + insetStroke * 0.9f);
        var innerShadowColor = new Color(
            skyBase.R * 0.46f,
            skyBase.G * 0.47f,
            skyBase.B * 0.52f,
            0.38f + 0.40f * dark);

        dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, tr.Inflate(insetStroke), _trackShadowBlur));
        dc.StrokeRoundRect(
            new RoundRect(wallShadowRect, r + insetStroke * 0.45f),
            new Paint(innerShadowColor),
            new Stroke(insetStroke));
        dc.PopLayer();

        // Soft bright inner bottom-right catch-light lip (barely perceptible in Dark mode!)
        var innerHighlight = EclipseVortexEngine.LerpColor(
            new Color(1.00f, 0.998f, 0.992f, 0.84f),
            new Color(0.18f, 0.20f, 0.24f, 0.09f),
            MathF.Sqrt(dark));
        dc.StrokeRoundRect(
            new RoundRect(new Rect(tr.X - h * 0.005f, tr.Y - h * 0.010f, tr.Width, tr.Height), r),
            new Paint(innerHighlight),
            new Stroke(MathF.Max(1.0f, h * 0.014f)));

        // Right-end glare wash in Light mode so right pill edge melts seamlessly into bright solar white!
        if (sunFloorVis > 0.05f && sunrise < 0.35f)
        {
            float gx = layout.SunCenterX + layout.SunRadius * 0.12f;
            float gr = layout.SunRadius * 1.56f;
            var gKey = new Radial4Key(QPos(gx), QPos(layout.CenterY), QPos(gr), QFrac(sunFloorVis), 0, 0);
            if (_rightGlareBrush is null || _rightGlareKey != gKey)
            {
                _rightGlareKey = gKey;
                BrushBuildCount++;
                _rightGlareBrush = new RadialGradientBrush(
                    new Point(gx, layout.CenterY),
                    gr,
                    [
                        new GradientStop(0.56f, new Color(1.00f, 0.997f, 0.94f, 0.92f * sunFloorVis)),
                        new GradientStop(0.84f, new Color(1.00f, 0.992f, 0.93f, 0.52f * sunFloorVis)),
                        new GradientStop(1.00f, new Color(1.00f, 0.992f, 0.93f, 0.00f)),
                    ]);
            }
            dc.FillRect(tr, new Paint(_rightGlareBrush));
        }

        // In Dark mode, ultra-soft ambient scatter from the corona inside the right end of the pill (quantized cache!)
        if (corona > 0.05f && dark > 0.5f)
        {
            float lr = layout.MoonRadius * 1.42f;
            int qCor = QFrac(Math.Clamp(corona, 0f, 1.1f), 10f);
            var lKey = new Radial4Key(QPos(layout.SunCenterX), QPos(layout.CenterY), QPos(lr), qCor, 0, 0);
            if (_lipGlowBrush is null || _lipGlowKey != lKey)
            {
                _lipGlowKey = lKey;
                BrushBuildCount++;
                float ck = qCor / 10f;
                _lipGlowBrush = new RadialGradientBrush(
                    new Point(layout.SunCenterX, layout.CenterY),
                    lr,
                    [
                        new GradientStop(0.66f, new Color(0.95f, 0.91f, 0.82f, 0.11f * ck)),
                        new GradientStop(0.84f, new Color(0.95f, 0.91f, 0.82f, 0.045f * ck)),
                        new GradientStop(1.00f, new Color(0.95f, 0.91f, 0.82f, 0.00f)),
                    ]);
            }
            dc.FillRect(tr, new Paint(_lipGlowBrush, BlendMode.Screen));
        }

        dc.Restore();

        if (isFocused)
        {
            var focusCol = dark > 0.5f
                ? new Color(0.75f, 0.82f, 1.00f, 0.62f)
                : new Color(0.32f, 0.42f, 0.72f, 0.55f);
            float pad = MathF.Max(3f, h * 0.032f);
            dc.StrokeRoundRect(
                new RoundRect(tr.Inflate(pad), r + pad),
                new Paint(focusCol),
                new Stroke(2.25f));
        }
    }

    private void DrawSunAndBloom(
        DrawingContext dc,
        in EclipseToggleLayout layout,
        float p,
        float dark,
        float sunrise,
        float diamond,
        EclipseToggleMode mode,
        float dawn,
        int dir)
    {
        float sunVis = 1f - SmoothStep(0.95f, 0.996f, p);
        if (sunVis <= 0.003f) return;

        float sx = layout.SunCenterX;
        float sy = layout.CenterY;
        float sr = layout.SunRadius;

        float emberFactor = Math.Clamp(sunrise * (0.52f + 0.92f * dark), 0f, 1f);
        float amberFactor = Math.Clamp(sunrise * 1.15f, 0f, 1f);

        // Creamy luminous pale-lemon Sun sphere in Light mode (rich warm ivory center -> soft buttery lemon limb!)
        Color coreDay = new(1.00f, 0.996f, 0.940f);
        Color midDay = new(1.00f, 0.984f, 0.815f);
        Color rimDay = new(1.00f, 0.928f, 0.560f);

        Color coreAmber = new(0.985f, 0.79f, 0.42f);
        Color midAmber = new(0.94f, 0.64f, 0.30f);
        Color rimAmber = new(0.86f, 0.50f, 0.22f);

        Color coreEmber = new(0.74f, 0.33f, 0.14f);
        Color midEmber = new(0.69f, 0.30f, 0.13f);
        Color rimEmber = new(0.61f, 0.26f, 0.11f);

        Color coreCol = EclipseVortexEngine.LerpColor(
            EclipseVortexEngine.LerpColor(coreDay, coreAmber, amberFactor),
            coreEmber,
            emberFactor);
        Color midCol = EclipseVortexEngine.LerpColor(
            EclipseVortexEngine.LerpColor(midDay, midAmber, amberFactor),
            midEmber,
            emberFactor);
        Color rimCol = EclipseVortexEngine.LerpColor(
            EclipseVortexEngine.LerpColor(rimDay, rimAmber, amberFactor),
            rimEmber,
            emberFactor);

        // Night breaking: follow the sun colour measured in the reference over the dawn (ember -> amber -> gold -> cream).
        bool dawning = dir < 0 && dawn < 0.999f;
        if (dawning)
        {
            var rimDawn = EvaluateDawnSun(dawn);
            rimCol = rimDawn;
            midCol = EclipseVortexEngine.LerpColor(rimDawn, new Color(1f, 0.97f, 0.86f), 0.05f + 0.15f * dawn);
            coreCol = EclipseVortexEngine.LerpColor(rimDawn, new Color(1f, 0.98f, 0.90f), 0.08f + 0.30f * dawn * dawn);
            emberFactor = 1f - SmoothStep(0.30f, 0.70f, dawn);
        }

        // 1. Soft radiant outer bloom (creamy-white in Light, warm amber in twilight, zero during ember sunrise!)
        float bloomIntensity = dawning
            ? sunVis * SmoothStep(0.40f, 0.95f, dawn)
            : sunVis * Math.Clamp(1f - emberFactor * 1.65f, 0f, 1f) * (1f + 0.32f * diamond);
        if (bloomIntensity > 0.01f)
        {
            float bloomR = mode == EclipseToggleMode.Stage ? sr * (2.05f + 0.40f * dark) : sr * 1.38f;
            var bKey = new Radial4Key(QPos(sx), QPos(sy), QPos(bloomR), QFrac(bloomIntensity), QFrac(dark), 0);
            if (_sunBloomBrush is null || _sunBloomKey != bKey)
            {
                _sunBloomKey = bKey;
                BrushBuildCount++;
                Color bInner = EclipseVortexEngine.LerpColor(
                    new Color(1.00f, 0.995f, 0.92f, 0.78f * bloomIntensity),
                    new Color(1.00f, 0.84f, 0.46f, 0.46f * bloomIntensity),
                    dark);
                Color bMid = EclipseVortexEngine.LerpColor(
                    new Color(1.00f, 0.980f, 0.86f, 0.34f * bloomIntensity),
                    new Color(0.96f, 0.62f, 0.28f, 0.16f * bloomIntensity),
                    dark);
                _sunBloomBrush = new RadialGradientBrush(
                    new Point(sx, sy),
                    bloomR,
                    [
                        new GradientStop(0.42f, bInner),
                        new GradientStop(0.68f, bMid),
                        new GradientStop(1.00f, new Color(bMid.R, bMid.G, bMid.B, 0.00f)),
                    ]);
            }
            dc.FillCircle(new Point(sx, sy), bloomR, new Paint(_sunBloomBrush, dark > 0.45f ? BlendMode.Screen : BlendMode.SrcOver));
        }

        // 2. Glowing Sun sphere disc
        var sKey = new Radial4Key(QPos(sx), QPos(sy), QPos(sr), QFrac(sunVis), QRgb(coreCol), QRgb(rimCol));
        if (_sunDiscBrush is null || _sunDiscKey != sKey)
        {
            _sunDiscKey = sKey;
            BrushBuildCount++;
            _sunDiscBrush = new RadialGradientBrush(
                new Point(sx - sr * 0.04f, sy - sr * 0.04f),
                sr,
                [
                    new GradientStop(0.00f, new Color(coreCol.R, coreCol.G, coreCol.B, sunVis)),
                    new GradientStop(0.76f, new Color(coreCol.R, coreCol.G, coreCol.B, sunVis)),
                    new GradientStop(0.91f, new Color(midCol.R, midCol.G, midCol.B, sunVis)),
                    new GradientStop(0.98f, new Color(rimCol.R, rimCol.G, rimCol.B, sunVis)),
                    new GradientStop(1.00f, new Color(rimCol.R, rimCol.G * 0.98f, rimCol.B * 0.94f, sunVis)),
                ]);
        }
        dc.FillCircle(new Point(sx, sy), sr, new Paint(_sunDiscBrush));
    }

    private void DrawMoonContactShadow(
        DrawingContext dc,
        in EclipseToggleLayout layout,
        float moonCx,
        float cy,
        float p,
        float dark)
    {
        float shadowAlpha = (1f - dark) * 0.24f;
        if (shadowAlpha <= 0.008f) return;

        float offX = -layout.MoonRadius * 0.062f * (1f - p * 0.7f);
        float offY = layout.MoonRadius * 0.052f;
        float r = layout.MoonRadius * 0.99f;

        dc.Save();
        dc.ClipRoundRect(new RoundRect(layout.TrackRect, layout.TrackRadius));
        var bounds = new Rect(moonCx + offX - r * 1.3f, cy + offY - r * 1.3f, r * 2.6f, r * 2.6f);
        dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, bounds, _moonAoBlur));
        dc.FillCircle(new Point(moonCx + offX, cy + offY), r, new Color(0.24f, 0.23f, 0.22f, shadowAlpha));
        dc.PopLayer();
        dc.Restore();
    }

    private void DrawEclipseCorona(
        DrawingContext dc,
        float cx,
        float cy,
        float moonRadius,
        float intensity,
        float time)
    {
        float k = Math.Clamp(intensity, 0f, 1.30f);

        // 1. Pre-baked organic volumetric coronal streamer sprite (delicate gossamer mist hugging r = 1.00!)
        float spriteR = moonRadius * (1.36f + 0.035f * MathF.Sin(time * 0.9f) + 0.06f * MathF.Min(k, 1.15f));
        var coronaBounds = new Rect(cx - spriteR, cy - spriteR, spriteR * 2f, spriteR * 2f);
        dc.PushLayer(new LayerOptions(Math.Clamp(0.92f * k, 0f, 1f), BlendMode.Screen, coronaBounds));
        dc.DrawImage(s_coronaSprite.Value, coronaBounds, ImageSampling.Linear, 1f);
        dc.PopLayer();

        // 2. Gossamer luminous inner chromosphere rim right at exact r = 1.00
        float ringR = moonRadius * 1.000f;
        var ringBounds = new Rect(cx - ringR * 1.14f, cy - ringR * 1.14f, ringR * 2.28f, ringR * 2.28f);
        dc.PushLayer(new LayerOptions(Math.Clamp(1.00f * k, 0f, 1f), BlendMode.Screen, ringBounds, _coronaRingBlur));
        StrokeCircle(
            dc,
            new Point(cx, cy),
            ringR,
            new Paint(new Color(1.00f, 0.986f, 0.955f, 0.96f)),
            new Stroke(MathF.Max(0.95f, moonRadius * 0.011f)));
        dc.PopLayer();

        dc.PushLayer(new LayerOptions(Math.Clamp(1.15f * k, 0f, 1f), BlendMode.Screen, ringBounds));
        StrokeCircle(
            dc,
            new Point(cx, cy),
            moonRadius * 0.999f,
            new Paint(new Color(1.00f, 0.992f, 0.972f, 1f)),
            new Stroke(MathF.Max(0.85f, moonRadius * 0.0085f)));
        dc.PopLayer();
    }

    private void DrawMoon(
        DrawingContext dc,
        float cx,
        float cy,
        float radius,
        float p,
        float dark,
        float sunrise,
        float silDip,
        float corona,
        float diamond,
        bool isHovered)
    {
        float r = isHovered ? radius * 1.008f : radius;
        var lightState = new EclipseMoonLightState(p, dark, sunrise, silDip, corona, diamond);
        var bmp = _moonRenderer.Render(lightState, r * 2f);
        dc.DrawImage(bmp, new Rect(cx - r, cy - r, r * 2f, r * 2f));
    }

    private static void DrawDiamondRing(DrawingContext dc, float fx, float fy, float moonRadius, float intensity)
    {
        float k = Math.Clamp(intensity, 0f, 1.5f);
        float spriteR = moonRadius * (0.62f + 0.22f * k);
        var bounds = new Rect(fx - spriteR, fy - spriteR, spriteR * 2f, spriteR * 2f);
        dc.PushLayer(new LayerOptions(Math.Clamp(0.95f * k, 0f, 1f), BlendMode.Screen, bounds));
        dc.DrawImage(s_diamondRingSprite.Value, bounds, ImageSampling.Linear, 1f);
        dc.PopLayer();
    }

    /// <summary>
    /// Renders the pre-totality solar mane exactly like the reference: hundreds of straight, thick, glowing streaks
    /// radiating from the Sun's rim (cream-white near the Sun, golden at the tips) with a soft bloom where they
    /// overlap. Streaks are batched into 4 age bins × (glow, body, core) = at most 12 fills, zero allocations.
    /// Drawn before the Moon so the left-side streaks emerge from behind it.
    /// </summary>
    private void DrawSolarMane(DrawingContext dc, in EclipseToggleLayout layout, EclipseVortexEngine engine)
    {
        float cx = layout.SunCenterX;
        float cy = layout.CenterY;
        float unitR = layout.MoonRadius;
        var vp = layout.Viewport;
        float s = MathF.Max(0.5f, unitR / 84f);
        float maneReach = engine.ManeReach;

        for (int b = 0; b < ManeBins; b++)
        {
            _maneGlow[b].Clear();
            _maneBody[b].Clear();
            _maneCore[b].Clear();
            _maneCounts[b] = 0;
        }

        int total = 0;
        var particles = engine.Particles;
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var pt = ref particles[i];
            if (pt.Kind != EclipseParticleKind.PreSpark) continue;

            float lifeT = Math.Clamp(pt.Age / MathF.Max(0.01f, pt.MaxLife), 0f, 1f);
            // Same opacity the totality hand-off uses, so mane streaks turn into swirl sparks without a blink.
            float alpha = EclipseVortexEngine.ManeAlpha(pt, maneReach);
            if (alpha < 0.06f) continue;

            // Streak length grows quickly out of the rim, then stretches with speed.
            float grow = SmoothStep(0f, 0.30f, lifeT);
            float len = (0.14f + 0.46f * pt.TailScale) * grow + MathF.Abs(pt.VelR) * 0.06f;
            float headR = pt.Radius;
            float tailR = MathF.Max(pt.StartRadius, headR - len);
            if (headR - tailR < 0.02f) continue;

            // Feathered clockwise lean: the tail trails at a slightly smaller polar angle than the head.
            float lean = pt.VelAngle * (headR - tailR) / MathF.Max(0.5f, headR);
            (float sn, float cs) = MathF.SinCos(pt.Angle);
            (float sn2, float cs2) = MathF.SinCos(pt.Angle - lean);
            float hx = cx + cs * headR * unitR, hy = cy + sn * headR * unitR;
            float tx = cx + cs2 * tailR * unitR, ty = cy + sn2 * tailR * unitR;
            if (hx < vp.X - 20f || hx > vp.Right + 20f || hy < vp.Y - 20f || hy > vp.Bottom + 20f) continue;

            // Bin by age+brightness: young/bright = cream-white, older/dimmer = golden amber.
            float heat = Math.Clamp(lifeT * 0.85f + (1f - alpha) * 0.35f + (pt.HueJitter - 0.5f) * 0.2f, 0f, 0.999f);
            int bin = (int)(heat * ManeBins);

            float w = s * pt.Thickness;
            AppendStrip(_maneGlow[bin], tx, ty, hx, hy, w * 3.6f, w * 1.8f);
            AppendStrip(_maneBody[bin], tx, ty, hx, hy, w * 1.75f, w * 0.55f);
            // Hot core: the inner half nearest the head.
            float mx = tx + (hx - tx) * 0.35f, my = ty + (hy - ty) * 0.35f;
            AppendStrip(_maneCore[bin], mx, my, hx, hy, w * 0.80f, w * 0.30f);
            _maneCounts[bin]++;
            total++;
        }

        if (total == 0) return;

        // Creamy bloom where the streaks pack densely just outside the rim (scaled by how many streaks are alive).
        float density = Math.Clamp(total / 900f, 0f, 1f);
        if (density > 0.02f)
        {
            // Centred toward the exposed right limb: in the reference the creamy glow hugs the crescent, not a full ring.
            float bx = cx + unitR * 0.32f, by = cy - unitR * 0.08f;
            float br = unitR * 1.85f;
            var mKey = new Radial4Key(QPos(bx), QPos(by), QPos(br), QFrac(density, 100f), 0, 0);
            if (_maneBloomBrush is null || _maneBloomKey != mKey)
            {
                _maneBloomKey = mKey;
                BrushBuildCount++;
                _maneBloomBrush = new RadialGradientBrush(
                    new Point(bx, by),
                    br,
                    [
                        new GradientStop(0.50f, new Color(1.00f, 0.95f, 0.78f, 0.00f)),
                        new GradientStop(0.58f, new Color(1.00f, 0.94f, 0.76f, 0.26f * density)),
                        new GradientStop(0.76f, new Color(1.00f, 0.86f, 0.62f, 0.08f * density)),
                        new GradientStop(1.00f, new Color(1.00f, 0.80f, 0.55f, 0.00f)),
                    ]);
            }
            dc.FillCircle(new Point(bx, by), br, new Paint(_maneBloomBrush));
        }

        // Warm, opaque-ish gold that reads on both the light lavender sky and the darkening dusk; dense overlaps
        // accumulate into the bright cream mane seen in the reference.
        for (int b = 0; b < ManeBins; b++)
        {
            if (_maneCounts[b] == 0) continue;
            float t = b / (float)(ManeBins - 1);
            var body = new Color(1.00f, 0.90f - 0.14f * t, 0.62f - 0.26f * t, 1f);
            var glowCol = new Color(1.00f, 0.78f - 0.12f * t, 0.42f - 0.16f * t, 1f);
            dc.FillPath(_maneGlow[b].ToPathShared(), new Color(glowCol.R, glowCol.G, glowCol.B, 0.12f));
            dc.FillPath(_maneBody[b].ToPathShared(), new Color(body.R, body.G, body.B, 0.66f - 0.12f * t));
            dc.FillPath(_maneCore[b].ToPathShared(), new Color(1.00f, 0.97f, 0.86f - 0.12f * t, 0.78f - 0.22f * t));
        }
    }

    /// <summary>
    /// Post-totality swirl, reproducing the reference motion measured with optical flow: the whole spark cloud spins
    /// rigidly counter-clockwise (same angular speed at every radius) while drifting outward, and its colour shifts
    /// globally over time (gold → coral → pink → magenta → violet). Each spark is a curved, tapered comet whose tail is
    /// its own motion over the last ~0.1 s. Opacity decays exponentially (τ ≈ 0.62 s, measured) and is quantised into
    /// three tiers so a few blazing sparks sit over many dim ones. Batched into 14 colours × (strong, mid, weak, glow)
    /// fills; zero allocations.
    /// </summary>
    private void DrawOutwardSwirl(DrawingContext dc, in EclipseToggleLayout layout, EclipseVortexEngine engine, float skyDark)
    {
        float cx = layout.SunCenterX;
        float cy = layout.CenterY;
        float unitR = layout.MoonRadius;
        var vp = layout.Viewport;
        float s = MathF.Max(0.5f, unitR / 84f);
        float omega = engine.SwirlOmega;
        float lambda = engine.SwirlLambda;
        float paletteT = engine.SwirlTime / 1.40f;
        float moonCx = layout.MoonCenterX(engine.Progress);
        float moonR2 = unitR * unitR * 0.98f;
        bool dusk = (1f - Math.Clamp(skyDark, 0f, 1f)) < 0.50f;

        for (int b = 0; b < SwirlBins; b++)
        {
            _swirlStrong[b].Clear(); _swirlMid[b].Clear(); _swirlWeak[b].Clear(); _swirlGlow[b].Clear();
            _swirlStrongN[b] = 0; _swirlMidN[b] = 0; _swirlWeakN[b] = 0; _swirlGlowN[b] = 0;
        }

        float earlyHot = 1f - SmoothStep(0.05f, 0.30f, paletteT);
        int total = 0;
        var particles = engine.Particles;
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var pt = ref particles[i];
            if (pt.Kind != EclipseParticleKind.OutwardSpiral || pt.Delay > 0f) continue;

            float alpha = EclipseVortexEngine.SwirlAlpha(pt);
            if (alpha < 0.05f) continue;

            float r = pt.Radius;
            float w = omega * pt.VelAngle;
            float vr = lambda * MathF.Max(0f, r - 0.95f) + pt.VelR;
            // Long streaks right after totality (fast sparks), settling to ~0.07 s of motion blur.
            float tau = (0.066f + 0.060f * MathF.Exp(-pt.Age * 5f)) * pt.TailScale;

            (float sh, float ch) = MathF.SinCos(pt.Angle);
            float hx = cx + ch * r * unitR, hy = cy + sh * r * unitR;
            if (hx < vp.X - 24f || hx > vp.Right + 24f || hy < vp.Y - 24f || hy > vp.Bottom + 24f) continue;
            float mdx = hx - moonCx, mdy = hy - cy;
            if (mdx * mdx + mdy * mdy < moonR2) continue;

            float rm = MathF.Max(0.97f, r - vr * tau * 0.5f);
            (float sm, float cmv) = MathF.SinCos(pt.Angle - w * tau * 0.5f);
            float mx = cx + cmv * rm * unitR, my = cy + sm * rm * unitR;
            float rt = MathF.Max(0.97f, r - vr * tau);
            (float st, float ct) = MathF.SinCos(pt.Angle - w * tau);
            float tx = cx + ct * rt * unitR, ty = cy + st * rt * unitR;

            // Early burst contrast: outer/lower-left streaks cool to deep fiery orange while dense upper-right inner
            // streaks stay blazing hot gold-cream (and stack to white-gold under Screen blending!).
            float radialCool = Math.Clamp((r - 1.15f) * 0.09f, 0f, 0.16f) * earlyHot;
            int bin = (int)(Math.Clamp(paletteT + pt.HueJitter + radialCool, 0f, 0.999f) * SwirlBins);
            float hw = s * pt.Thickness * 0.78f;
            if (alpha > 0.48f)
            {
                AppendComet(_swirlStrong[bin], hx, hy, mx, my, tx, ty, hw);
                _swirlStrongN[bin]++;
                if (dusk)
                {
                    AppendComet(_swirlGlow[bin], hx, hy, mx, my, tx, ty, hw * 2.5f);
                    _swirlGlowN[bin]++;
                }
            }
            else if (alpha > 0.23f)
            {
                AppendComet(_swirlMid[bin], hx, hy, mx, my, tx, ty, hw * 0.88f);
                _swirlMidN[bin]++;
            }
            else
            {
                AppendComet(_swirlWeak[bin], hx, hy, mx, my, tx, ty, hw * 0.78f);
                _swirlWeakN[bin]++;
            }
            total++;
        }

        if (total == 0) return;
        if (dusk) dc.PushLayer(new LayerOptions(1f, BlendMode.Screen, vp));
        for (int b = 0; b < SwirlBins; b++)
        {
            var c = EclipseVortexEngine.EvaluateSwirlColor((b + 0.5f) / SwirlBins);
            if (_swirlGlowN[b] > 0) dc.FillPath(_swirlGlow[b].ToPathShared(), new Color(c.R, c.G, c.B, 0.14f + 0.12f * earlyHot));
            if (_swirlWeakN[b] > 0) dc.FillPath(_swirlWeak[b].ToPathShared(), new Color(c.R, c.G, c.B, 0.24f));
            if (_swirlMidN[b] > 0) dc.FillPath(_swirlMid[b].ToPathShared(), new Color(c.R, c.G, c.B, 0.52f));
            if (_swirlStrongN[b] > 0)
            {
                // Let Screen overlap blow dense inner clumps out to incandescent white-gold while isolated sparks stay rich amber/magenta!
                float hotLift = 0.04f + 0.10f * earlyHot * (b <= 1 ? 1.6f : 0.6f);
                var hot = new Color(
                    MathF.Min(1f, c.R * 1.05f + hotLift),
                    MathF.Min(1f, c.G * 1.06f + hotLift * 0.90f),
                    MathF.Min(1f, c.B * 1.05f + hotLift * 0.62f),
                    0.92f);
                dc.FillPath(_swirlStrong[b].ToPathShared(), hot);
            }
        }
        if (dusk) dc.PopLayer();
    }

    /// <summary>Appends a curved comet: round-ish head of half-width <paramref name="hw"/>, tapering through the mid point to a sharp tail.</summary>
    private static void AppendComet(PathBuilder pb, float hx, float hy, float mx, float my, float tx, float ty, float hw)
    {
        float dx = hx - tx, dy = hy - ty;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.3f)
        {
            // A tiny diamond wound the same way as the comets (a circle could wind the other way and punch a hole
            // into an overlapping comet under the non-zero fill rule).
            pb.MoveTo(hx - hw, hy);
            pb.LineTo(hx, hy + hw);
            pb.LineTo(hx + hw, hy);
            pb.LineTo(hx, hy - hw);
            pb.Close();
            return;
        }
        float ux = dx / len, uy = dy / len;
        float nx = -uy, ny = ux;
        float mw = hw * 0.55f;
        pb.MoveTo(tx, ty);
        pb.LineTo(mx + nx * mw, my + ny * mw);
        pb.LineTo(hx + nx * hw, hy + ny * hw);
        pb.LineTo(hx + ux * hw * 0.8f, hy + uy * hw * 0.8f);
        pb.LineTo(hx - nx * hw, hy - ny * hw);
        pb.LineTo(mx - nx * mw, my - ny * mw);
        pb.Close();
    }

    /// <summary>Appends a quad from tail (width <paramref name="tailW"/>) to head (width <paramref name="headW"/>) with a rounded head tip.</summary>
    private static void AppendStrip(PathBuilder pb, float tx, float ty, float hx, float hy, float headW, float tailW)
    {
        float dx = hx - tx, dy = hy - ty;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.01f) return;
        float ux = dx / len, uy = dy / len;
        float nx = -uy * 0.5f, ny = ux * 0.5f;
        pb.MoveTo(tx + nx * tailW, ty + ny * tailW);
        pb.LineTo(hx + nx * headW, hy + ny * headW);
        pb.LineTo(hx + ux * headW * 0.45f, hy + uy * headW * 0.45f);
        pb.LineTo(hx - nx * headW, hy - ny * headW);
        pb.LineTo(tx - nx * tailW, ty - ny * tailW);
        pb.Close();
    }

    /// <summary>
    /// Dawn (Dark → Light) inward swirl, rebuilt from optical flow on the reference: rigid CW rotation combined with
    /// accelerating homologous inward contraction, rendered as colour-batched filled tapered comets (reusing the
    /// SwirlBins PathBuilder pools; zero allocations).
    /// </summary>
    private void DrawInwardSwirl(
        DrawingContext dc,
        in EclipseToggleLayout layout,
        EclipseVortexEngine engine,
        float skyDark)
    {
        float cx = layout.SunCenterX;
        float cy = layout.CenterY;
        float unitR = layout.MoonRadius;
        float skyLightness = 1f - Math.Clamp(skyDark, 0f, 1f);
        bool useLightInk = skyLightness > 0.52f;
        var vp = layout.Viewport;
        float s = MathF.Max(0.5f, unitR / 84f);

        float omega = engine.InwardOmega;
        float lambda = engine.InwardLambda;
        float pull = engine.InwardPull;
        float lightShorten = 1f - 0.36f * SmoothStep(0.45f, 0.90f, skyLightness);
        float moonCx = layout.MoonCenterX(engine.Progress);
        float moonExcludeR2 = (unitR * 0.98f) * (unitR * 0.98f);
        bool maskMoonSilhouette = engine.Progress > 0.42;

        for (int b = 0; b < SwirlBins; b++)
        {
            _swirlStrong[b].Clear(); _swirlMid[b].Clear(); _swirlWeak[b].Clear(); _swirlGlow[b].Clear();
            _swirlStrongN[b] = 0; _swirlMidN[b] = 0; _swirlWeakN[b] = 0; _swirlGlowN[b] = 0;
            _swirlBinColors[b] = EclipseVortexEngine.EvaluateInwardColor((b + 0.5f) / SwirlBins, skyLightness);
        }

        int total = 0;
        var particles = engine.Particles;
        for (int i = 0; i < particles.Length; i++)
        {
            ref readonly var pt = ref particles[i];
            if (pt.Kind != EclipseParticleKind.InwardSpiral || pt.Delay > 0f) continue;

            float lifeT = Math.Clamp(pt.Age / MathF.Max(0.01f, pt.MaxLife), 0f, 1f);
            float fadeIn = SmoothStep(0f, 0.14f, lifeT);
            float rimMerge = SmoothStep(0.90f, 1.08f, pt.Radius);
            float lifeFade = 1f - SmoothStep(0.82f, 1.0f, lifeT);
            float alpha = fadeIn * rimMerge * lifeFade * pt.Brightness;
            if (alpha < 0.05f) continue;

            float r = pt.Radius;
            (float sh, float ch) = MathF.SinCos(pt.Angle);
            float hx = cx + ch * r * unitR;
            float hy = cy + sh * r * unitR;
            if (hx < vp.X - 24f || hx > vp.Right + 24f || hy < vp.Y - 24f || hy > vp.Bottom + 24f) continue;
            if (maskMoonSilhouette)
            {
                float mdx = hx - moonCx;
                float mdy = hy - cy;
                if (mdx * mdx + mdy * mdy < moonExcludeR2) continue;
            }

            // Trace backward along the exact instantaneous inward velocity vector (-vr, +w) to place mid and tail!
            float vr = -(lambda * MathF.Max(0f, r - 0.88f) + pull) * pt.VelR;
            float w = omega * pt.VelAngle;
            float tau = (0.044f + 0.022f * MathF.Min(1f, pt.Age * 0.9f)) * pt.TailScale * lightShorten;

            float rm = r - vr * tau * 0.5f;
            (float sm, float cmv) = MathF.SinCos(pt.Angle - w * tau * 0.5f);
            float mx = cx + cmv * rm * unitR, my = cy + sm * rm * unitR;

            float rt = r - vr * tau;
            (float st, float ct) = MathF.SinCos(pt.Angle - w * tau);
            float tx = cx + ct * rt * unitR, ty = cy + st * rt * unitR;

            float colorT = Math.Clamp((r - 1.0f) / 3.1f + pt.HueJitter, 0f, 0.999f);
            int bin = (int)(colorT * SwirlBins);
            float hw = s * pt.Thickness * (useLightInk ? 0.80f : 0.78f);

            if (alpha > 0.54f)
            {
                AppendComet(_swirlStrong[bin], hx, hy, mx, my, tx, ty, hw);
                _swirlStrongN[bin]++;
                if (!useLightInk)
                {
                    AppendComet(_swirlGlow[bin], hx, hy, mx, my, tx, ty, hw * 2.5f);
                    _swirlGlowN[bin]++;
                }
            }
            else if (alpha > 0.28f)
            {
                AppendComet(_swirlMid[bin], hx, hy, mx, my, tx, ty, hw * 0.88f);
                _swirlMidN[bin]++;
            }
            else
            {
                AppendComet(_swirlWeak[bin], hx, hy, mx, my, tx, ty, hw * 0.76f);
                _swirlWeakN[bin]++;
            }
            total++;
        }

        if (total == 0) return;

        if (!useLightInk) dc.PushLayer(new LayerOptions(1f, BlendMode.Screen, vp));
        for (int b = 0; b < SwirlBins; b++)
        {
            var c = _swirlBinColors[b];
            if (!useLightInk && _swirlGlowN[b] > 0)
            {
                dc.FillPath(_swirlGlow[b].ToPathShared(), new Color(c.R, c.G, c.B, 0.14f));
            }
            if (_swirlWeakN[b] > 0)
            {
                dc.FillPath(_swirlWeak[b].ToPathShared(), new Color(c.R, c.G, c.B, useLightInk ? 0.28f : 0.28f));
            }
            if (_swirlMidN[b] > 0)
            {
                dc.FillPath(_swirlMid[b].ToPathShared(), new Color(c.R, c.G, c.B, useLightInk ? 0.56f : 0.54f));
            }
            if (_swirlStrongN[b] > 0)
            {
                var headCol = useLightInk
                    ? new Color(c.R, c.G, c.B, 0.88f)
                    : new Color(
                        MathF.Min(1f, c.R * 1.08f + 0.06f),
                        MathF.Min(1f, c.G * 1.06f + 0.05f),
                        MathF.Min(1f, c.B * 1.06f + 0.04f),
                        0.92f);
                dc.FillPath(_swirlStrong[b].ToPathShared(), headCol);
            }
        }
        if (!useLightInk) dc.PopLayer();
    }

    // --- Pre-Baked Premultiplied RGBA Sprites (built once, shared statically across all instances!) ---

    private static Bitmap BuildCoronaSprite()
    {
        const int size = 256;
        var bmp = new Bitmap(new PixelSize(size, size), PixelFormat.Rgba8888);
        bool isBgra = bmp.Format == PixelFormat.Bgra8888;
        // Moon edge corresponds to normalized radius r = 1.0 / 1.38 = 0.7246
        const float moonNormR = 1.0f / 1.38f;
        float invHalf = 2f / size;

        for (int y = 0; y < size; y++)
        {
            float vy = (y + 0.5f) * invHalf - 1f;
            var row = bmp.GetRow(y);
            for (int x = 0; x < size; x++)
            {
                float vx = (x + 0.5f) * invHalf - 1f;
                float r = MathF.Sqrt(vx * vx + vy * vy);
                int idx = x << 2;

                if (r >= 1.0f || r < moonNormR * 0.94f)
                {
                    row[idx] = 0; row[idx + 1] = 0; row[idx + 2] = 0; row[idx + 3] = 0;
                    continue;
                }

                float theta = MathF.Atan2(vy, vx);
                // Organic multi-harmonic coronal streamer modulation (matches volumetric solar corona!)
                float rayMod =
                    0.72f
                    + 0.16f * MathF.Sin(theta * 3f + 0.6f)
                    + 0.12f * MathF.Cos(theta * 5f + 1.4f)
                    + 0.08f * MathF.Sin(theta * 9f - 0.5f)
                    + 0.05f * MathF.Cos(theta * 15f + 2.1f);

                float alpha;
                if (r < moonNormR)
                {
                    // Soft fade just inside moon limb (will be covered by Moon disc anyway, prevents edge seam)
                    alpha = SmoothStep(moonNormR * 0.94f, moonNormR, r) * 0.58f;
                }
                else
                {
                    float distOut = (r - moonNormR) / (1.0f - moonNormR); // [0..1]
                    float tightGlow = MathF.Exp(-distOut * 6.8f) * 0.62f;
                    float streamerGlow = MathF.Exp(-distOut * (2.8f / MathF.Max(0.45f, rayMod))) * 0.24f * rayMod;
                    float outerFade = 1f - SmoothStep(0.75f, 1.0f, distOut);
                    alpha = (tightGlow + streamerGlow) * outerFade;
                }

                alpha = Math.Clamp(alpha, 0f, 1f);
                WritePremulPixel(row, idx, isBgra, 1.00f, 0.968f, 0.885f, alpha);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static Bitmap BuildDiamondRingSprite()
    {
        const int size = 128;
        var bmp = new Bitmap(new PixelSize(size, size), PixelFormat.Rgba8888);
        bool isBgra = bmp.Format == PixelFormat.Bgra8888;
        float invHalf = 2f / size;

        for (int y = 0; y < size; y++)
        {
            float vy = (y + 0.5f) * invHalf - 1f;
            var row = bmp.GetRow(y);
            for (int x = 0; x < size; x++)
            {
                float vx = (x + 0.5f) * invHalf - 1f;
                float r = MathF.Sqrt(vx * vx + vy * vy);
                if (r >= 1f)
                {
                    WritePremulPixel(row, x << 2, isBgra, 1f, 1f, 1f, 0f);
                    continue;
                }

                // Soft hot crescent rim glow (no artificial 4-point cross spikes, matching the reference video)
                float core = MathF.Exp(-r * r * 14f) * 0.85f;
                float halo = MathF.Exp(-r * 3.6f) * 0.55f;
                float fade = 1f - SmoothStep(0.72f, 1.0f, r);
                float intensity = Math.Clamp((core + halo) * fade, 0f, 1f);
                // White-hot center -> golden-amber outer glow
                float warmT = Math.Clamp(r * 1.25f, 0f, 1f);
                float cr = 1.00f;
                float cg = 1.00f - warmT * 0.24f;
                float cb = 0.98f - warmT * 0.68f;
                WritePremulPixel(row, x << 2, isBgra, cr, cg, cb, intensity);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WritePremulPixel(Span<byte> row, int idx, bool isBgra, float r, float g, float b, float a)
    {
        float ca = Math.Clamp(a, 0f, 1f);
        byte ab = (byte)(int)(ca * 255f + 0.5f);
        byte rb = (byte)Math.Clamp((int)(r * ca * 255f + 0.5f), 0, ab);
        byte gb = (byte)Math.Clamp((int)(g * ca * 255f + 0.5f), 0, ab);
        byte bb = (byte)Math.Clamp((int)(b * ca * 255f + 0.5f), 0, ab);
        if (isBgra)
        {
            row[idx] = bb;
            row[idx + 1] = gb;
            row[idx + 2] = rb;
            row[idx + 3] = ab;
        }
        else
        {
            row[idx] = rb;
            row[idx + 1] = gb;
            row[idx + 2] = bb;
            row[idx + 3] = ab;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void StrokeCircle(DrawingContext dc, Point center, float radius, Paint paint, Stroke stroke)
    {
        var rect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        dc.StrokeRoundRect(new RoundRect(rect, radius), paint, stroke);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}
