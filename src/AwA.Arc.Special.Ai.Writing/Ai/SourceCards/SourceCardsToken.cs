using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, timing, springs, easing curves, and icon caching for <see cref="SourceCards"/> and
/// <see cref="SourceCitation"/> (1:1 port of official <c>TKCode.Arc.SourceCardsToken</c> &amp; <c>SourceCitationToken</c>).
/// </summary>
internal static class SourceCardsTokens
{
    // Breakpoint (exact TKCode.Arc container query width)
    public const double NarrowWidth = 540.0;

    // Status row (exact SourceCardsToken.cs)
    public const float StatusHeight = 24f;
    public const float StatusGap = 6f;
    public const float StatusIconGap = 7f;
    public const float StatusWordGap = 5f;
    public const float StatusMetaGap = 6f;
    public const float StatusFontSize = 13f;
    public const float StatusIconSize = 14f;
    public const float StatusMarginBottom = 16f;
    public const float AnswerMarginBottom = 12f;
    public const float AnswerLineHeight = 20f;

    // Grid & Card geometry (exact SourceCardsToken.cs)
    public const float GridGap = 8f;
    public const float LineHeight = 18f;
    public const float CardPadding = 13f;
    public const float CardCornerRadius = 14f;
    public const float DomainFontSize = 12f;
    public const float MarkSize = 14f;
    public const float MarkGap = 6f;
    public const float TitleFontSize = 12f;
    public const float TitleHeight = 2f * LineHeight; // 36px
    public const float TitleMarginTop = 4f;
    public const float CardHeight = CardPadding + LineHeight + TitleMarginTop + TitleHeight + CardPadding; // 84px

    // Number chip (exact SourceCardsToken & SourceCitationToken)
    public const float NumberHeight = 16f;
    public const float NumberMinWidth = 16f;
    public const float NumberFontSize = 11f;
    public const float NumberPaddingX = 4f;
    public const float NumberCornerRadius = 5f;

    // Citation chip hit area (exact SourceCitationToken.cs)
    public const float CitationChipMarginX = 2f;
    public const float CitationHitPaddingX = 4f;
    public const float CitationHitPaddingY = 6f;

    // Stack overlapping favicon marks (exact SourceCardsToken & SourceCardsStack)
    public const int StackMaxMarks = 4;
    public const float StackMarkSize = 18f;
    public const float StackMarkOverlap = 6f;
    public const float StackMarkRing = 1.5f;

    // Skeleton reserved slot bars (exact SourceCardsSkeleton)
    public const float SkeletonDomainBar = 8f;
    public const float SkeletonTitleBar = 10f;
    public const double SkeletonPulseSeconds = 1.6;

    // Highlight outline & focus ring (exact SourceCardsToken.cs)
    public const float OutlineOutset = 3f;
    public const float OutlineThickness = 2f;
    public const float OutlineCornerRadius = 15f;

    // Preview card (exact SourceCardsToken & SourceCardsPreview)
    public const float PreviewWidth = 300f;
    public const float PreviewPadding = 12f;
    public const float PreviewCornerRadius = 14f;
    public const float PreviewMarkSize = 16f;
    public const float PreviewGap = 6f;
    public const float PreviewSnippetFontSize = 12.5f;
    public const int PreviewSnippetLines = 4;
    public const float PreviewOffset = 8f;
    public const float PreviewEnterOffset = 4f;
    public const float PreviewEnterScale = 0.98f;

    // Status action pills (Retry, Search again, Show all / Show less)
    public const float ActionHeight = 24f;
    public const float ActionPaddingX = 8f;

    // Timings (exact TKCode.Arc constants)
    public static readonly TimeSpan HighlightFor = TimeSpan.FromMilliseconds(2600);
    public static readonly TimeSpan PreviewIntent = TimeSpan.FromMilliseconds(320);
    public static readonly TimeSpan PreviewGrace = TimeSpan.FromMilliseconds(90);

    public const double CellEnterSec = 0.180;
    public const double CellExitSec = 0.120;
    public const double CellRisePx = 4.0;
    public const double ReducedFadeSec = 0.120;
    public const double FastTransitionSec = 0.160;
    public const double SwapFadeSec = 0.120;
    public const double PreviewEnterSec = 0.160;
    public const double PreviewExitSec = 0.120;

    // Count roll (exact SourceCardsCount)
    public const double CountRollPx = 5.0;
    public const double CountRollSec = 0.160;
    public const double CountExitShare = 100.0 / 160.0;

    // Spinner & shimmer (exact ToolCallText + ArcSpinner)
    public const double SpinTurnSeconds = 0.8;
    public const double ShimmerBandEm = 2.2;
    public const double ShimmerSweepSec = 1.8;
    public const double ShimmerRestSec = 0.6;
    public const double ShimmerFirstDelaySec = 0.3;

    // Springs (exact TKCode.Arc Spring="Settle")
    public static readonly SpringSpec HeightSpring = ArcMotionPresets.Settle;
    public static readonly SpringSpec PreviewGlideSpring = ArcMotionPresets.Quick;

    // Font stack
    internal static readonly string[] UiFonts =
        ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>Lucide <c>search-x</c> (magnifier with cross) for "No sources found" (exact TKCode.Arc path).</summary>
    private const string SearchXData =
        "M13.5 8.5 8.5 13.5 M8.5 8.5 13.5 13.5 M3 11a8 8 0 1 0 16 0a8 8 0 1 0 -16 0 M21 21 16.7 16.7";

    private static SvgDocument? s_searchX;
    public static SvgDocument SearchX => s_searchX ??= ParseLucide(SearchXData, 2f);

    public static SvgDocument ParseLucide(string pathData, float strokeWidth = 2f)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"" +
            strokeWidth.ToString("0.##", CultureInfo.InvariantCulture) +
            "\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"" + pathData + "\"/></svg>");

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Arc standard easing: <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.22, 1.0, 0.36, 1.0);

    /// <summary>Arc enter easing: <c>cubic-bezier(0.16, 1, 0.3, 1)</c>.</summary>
    public static double EnterEase(double x) => EvalCubicBezier(x, 0.16, 1.0, 0.3, 1.0);

    /// <summary>CSS ease-out: <c>cubic-bezier(0, 0, 0.58, 1)</c>.</summary>
    public static double EaseOut(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.58, 1.0);

    /// <summary>Skeleton cosine breath: 1.0 down to 0.5 over 1.6s in Full motion; 1.0 otherwise.</summary>
    public static double SkeletonStrength(double phaseSeconds, ArcMotionLevel level)
        => level == ArcMotionLevel.Full
            ? 0.75 + 0.25 * Math.Cos(Math.Tau * ((phaseSeconds % SkeletonPulseSeconds) / SkeletonPulseSeconds))
            : 1.0;

    /// <summary>Reduced-motion busy pulse opacity (0.45..1.0 over 1.8s).</summary>
    public static double BusyPulseOpacity(double phaseSeconds)
    {
        const double period = 1.8;
        double wave = 0.5 + 0.5 * Math.Cos(((phaseSeconds % period) / period) * Math.Tau);
        return 0.45 + 0.55 * wave;
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t <= 0.001f) return a;
        if (t >= 0.999f) return b;
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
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

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG site marks and status icons.</summary>
internal sealed class SourceCardsIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = SourceCardsTokens.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();
}

/// <summary>Closed-form velocity-preserving physical spring scalar backed by <see cref="SpringSolver"/>.</summary>
internal struct SourceCardsSpringScalar
{
    private SpringSpec _spec;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private double _value;
    private double _velocity;
    private double _target;
    private bool _animating;
    private bool _initialized;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;
    public readonly bool IsInitialized => _initialized;

    public void Jump(double value)
    {
        _initialized = true;
        _value = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.02)
    {
        if (!_initialized)
        {
            Jump(target);
            return;
        }
        if (Math.Abs(_target - target) < restDelta && (_animating || Math.Abs(_value - target) < restDelta))
        {
            return;
        }
        if (!animate)
        {
            Jump(target);
            return;
        }
        _spec = spec;
        _target = target;
        _x0 = _value - target;
        _v0 = _velocity;
        _elapsed = 0.0;
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.05)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.02, double restVelocity = 0.05)
    {
        if (!_animating) return false;
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if ((Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity) || _elapsed > 4.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}
