using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, OKLCH avatar palette helpers, and SVG DisplayList caching for <see cref="AgentHandoff"/>
/// (1:1 port of official <c>TKCode.Arc.AgentHandoffToken</c>).
/// </summary>
internal static class AgentHandoffTokens
{
    public const float CardCornerRadius = 16f;
    public const float CardHeight = 600f;
    public const float CardMaxWidth = 560f;
    public const double CompactWidth = 400.0;

    public const float HeaderPadX = 16f;
    public const float HeaderPadY = 12f;
    public const float HeaderPadXCompact = 12f;
    public const float HeaderPadYCompact = 10f;
    public const float HeaderGap = 10f;
    public const float HeaderMarkSize = 32f;
    public const float HeaderMarkGlyphSize = 16f;

    public const float StatusHeight = 24f;
    public const float StatusPadLeft = 8f;
    public const float StatusPadRight = 10f;
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 6f;

    public const float ThreadPadX = 16f;
    public const float ThreadPadTop = 16f;
    public const float ThreadPadBottom = 8f;
    public const float ThreadPadXCompact = 10f;
    public const float ThreadPadTopCompact = 12f;
    public const float ThreadPadBottomCompact = 6f;

    public const float GutterWidth = 24f;
    public const float ContentMarginLeft = 10f;
    public const float RowPadBottom = 12f;
    public const float MarkerSize = 24f;
    public const float MarkerGlyphSize = 14f;
    public const float RailLineWidth = 1f;
    public const float StepMarkerCenter = MarkerSize * 0.5f;
    public const float CardMarkerTop = 10f;
    public const float CardMarkerCenter = CardMarkerTop + MarkerSize * 0.5f;
    public const float TravelMarginTop = CardMarkerCenter + MarkerSize * 0.5f + 2f;
    public const float TravelDotSize = 6f;

    public const float StepFontSize = 13f;
    public const float StepLineHeight = MarkerSize;
    public const float TitleFontSize = 14f;
    public const float TitleLineHeight = 20f;
    public const float SubFontSize = 12f;
    public const float SubLineHeight = 16f;
    public const float MessageFontSize = 14f;
    public const float MessageLineHeight = 20f;
    public const float TimeFontSize = 11f;

    public const float BubblePadX = 12f;
    public const float BubblePadY = 8f;
    public const float BubbleCornerRadius = 16f;
    public const double BubbleFraction = 0.80;
    public const double BubbleFractionCompact = 0.92;

    public const float TypingDotSize = 6f;
    public const float TypingDotGap = 4f;
    public const float TypingPadX = 12f;
    public const float TypingPadY = 11f;

    public const float HandoffPadX = 14f;
    public const float HandoffPadY = 12f;
    public const float HandoffCornerRadius = 14f;
    public const float HandoffGap = 8f;
    public const float ActionHeight = 28f;
    public const float SummaryToggleHeight = 32f;
    public const float SummaryLabelWidth = 84f;
    public const float SummaryFieldGap = 4f;

    public const float ComposerPad = 12f;
    public const float ComposerPadCompact = 10f;
    public const float ComposerGap = 8f;
    public const float SendSize = 36f;
    public const float SuggestionHeight = 30f;

    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    public static Color MixLinear(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    /// <summary>
    /// Deterministic OKLCH-inspired avatar fill and foreground pair for a person's name, adapted to Light/Dark appearance.
    /// </summary>
    public static (Color Background, Color Foreground, Color Ring) AvatarPalette(string? name, ArcDesignTokens tokens, bool isDark)
    {
        uint hash = 2166136261u;
        if (!string.IsNullOrEmpty(name))
        {
            for (int i = 0; i < name.Length; i++)
            {
                hash ^= name[i];
                hash *= 16777619u;
            }
        }

        Color seed = (hash % 5) switch
        {
            0 => tokens.Accent,
            1 => tokens.Success,
            2 => tokens.Series1,
            3 => tokens.Series2,
            _ => tokens.Series3,
        };

        Color bg = isDark
            ? MixLinear(tokens.SurfaceMuted, seed, 0.28f)
            : MixLinear(tokens.SurfaceMuted, seed, 0.16f);
        Color fg = isDark
            ? MixLinear(tokens.Foreground, seed, 0.35f)
            : MixLinear(seed, tokens.Foreground, 0.30f);
        Color ring = ArcSpecialAiParts.WithAlpha(seed, isDark ? 0.42f : 0.32f);
        return (bg, fg, ring);
    }

    /// <summary>Arc enter easing (<c>cubic-bezier(0, 0, 0.2, 1)</c>).</summary>
    public static double EnterEase(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Reduced-motion gentle breathing opacity (0.45..1.0 over 1.8 s).</summary>
    public static double BusyPulseOpacity(double phaseSeconds)
    {
        const double period = 1.8;
        double wave = 0.5 + 0.5 * Math.Cos((phaseSeconds % period) / period * Math.Tau);
        return 0.45 + 0.55 * wave;
    }

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }
}

/// <summary>
/// Measured motion constants and exact keyframe samplers of <see cref="AgentHandoff"/>
/// (1:1 port of official <c>TKCode.Arc.AgentHandoffMotion</c>, <c>AgentHandoffTravelDot</c>, and <c>AiTypingDots</c>).
/// </summary>
internal static class AgentHandoffMotion
{
    /// <summary>The thread's height and summary drawer follow their content on a bounce-free 0.24 s spring.</summary>
    public static readonly SpringSpec ThreadSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>The summary chevron rotates smoothly on a bounce-free 0.22 s spring.</summary>
    public static readonly SpringSpec ChevronSpring = SpringSpec.FromVisual(0.22, 0.0);

    /// <summary>Each streamed chunk fades in linearly over 140 ms.</summary>
    public const double ChunkFadeSeconds = 0.14;

    /// <summary>The simulation streams a chunk about every 34 ms.</summary>
    public const double ChunkIntervalSeconds = 0.034;

    /// <summary>Minimum words emitted per simulation stream chunk.</summary>
    public const int ChunkMinWords = 3;

    /// <summary>Maximum words emitted per simulation stream chunk.</summary>
    public const int ChunkMaxWords = 8;

    /// <summary>One trip of the travel dot down the handoff card's timeline.</summary>
    public const double TravelSeconds = 1.6;

    /// <summary>The typing dots breathe once every 1.2 s, 160 ms apart.</summary>
    public const double DotsPeriod = 1.2;
    public const double DotsStagger = 0.16;
    public const double DotsLift = 2.0;
    public const double DotsRestOpacity = 0.6;

    /// <summary>Status label swap timings (100 ms out, 160 ms in, 2 px rise).</summary>
    public const double StatusExitSec = 0.10;
    public const double StatusEnterSec = 0.16;
    public const double ReducedSwapSec = 0.12;
    public const float StatusRisePx = 2.0f;

    /// <summary>Header marker crossfade duration (160 ms).</summary>
    public const double MarkerSwapSec = 0.16;

    /// <summary>New row fade-in duration (160 ms).</summary>
    public const double RowFadeSec = 0.16;

    /// <summary>Transfer spinner angular velocity (450°/s -> 0.8 s per turn).</summary>
    public const double SpinDegreesPerSecond = 450.0;

    /// <summary>Thinking shimmer sweep (1.8 s pass, 0.6 s rest, 0.3 s first delay, 4.4 em bell band).</summary>
    public const double ShimmerSweepSec = 1.8;
    public const double ShimmerRestSec = 0.6;
    public const double ShimmerFirstDelaySec = 0.3;
    public const float ShimmerBandEm = 2.2f;
    public const float ShimmerBaseMix = 0.12f;

    /// <summary>
    /// Where the travel dot is (0 top, 1 bottom) and its opacity, <paramref name="time"/> seconds into a trip
    /// (exact 1:1 port of <c>AgentHandoffTravelDot.Sample</c>).
    /// </summary>
    public static (double Position, double Opacity) SampleTravelDot(double time)
    {
        double wrapped = time % TravelSeconds;
        if (wrapped < 0.0) wrapped += TravelSeconds;
        double phase = wrapped / TravelSeconds;
        double position = phase < 0.5
            ? 4.0 * phase * phase * phase
            : 1.0 - Math.Pow(-2.0 * phase + 2.0, 3.0) / 2.0;
        double opacity = phase < 0.15
            ? phase / 0.15
            : phase > 0.85
                ? (1.0 - phase) / 0.15
                : 1.0;
        return (position, opacity);
    }

    /// <summary>
    /// Opacity and lift of typing dot <paramref name="index"/> <paramref name="time"/> seconds into the loop
    /// (exact 1:1 port of <c>AiTypingDots.Sample</c>: 0.35..1.0 opacity, 0..2 px lift peaking at 30% of 1.2 s period).
    /// </summary>
    public static (double Opacity, double Lift) SampleTypingDot(
        double time,
        int index,
        double period = DotsPeriod,
        double stagger = DotsStagger,
        double lift = DotsLift)
    {
        double local = time - index * stagger;
        if (local < 0.0)
        {
            return (0.35, 0.0);
        }
        double phase = (local % period) / period;
        double t;
        if (phase < 0.3)
        {
            t = phase / 0.3;
        }
        else if (phase < 0.6)
        {
            t = 1.0 - (phase - 0.3) / 0.3;
        }
        else
        {
            t = 0.0;
        }
        t = t * t * (3.0 - 2.0 * t);
        return (0.35 + 0.65 * t, lift * t);
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for Lucide/custom <see cref="SvgDocument"/> marks and icons.</summary>
internal sealed class AgentHandoffIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private Dictionary<Key, DisplayList>? _cache;

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = AgentHandoffTokens.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        var cache = _cache ??= new Dictionary<Key, DisplayList>(32);
        if (!cache.TryGetValue(key, out var list))
        {
            if (cache.Count >= MaxEntries)
            {
                cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache?.Clear();
}
