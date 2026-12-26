using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, OKLab/OKLCH helpers, and SVG DisplayList caching for <see cref="AgentPlan"/>
/// (1:1 port of official <c>TKCode.Arc.AgentPlanToken</c> + <c>AgentPlanMotion</c> + <c>AgentPlanIcons</c>).
/// </summary>
internal static class AgentPlanTokens
{
    // Card & responsive breakpoints (exact TKCode.Arc AgentPlanToken values)
    public const float CardMaxWidth = 560f;
    public const double NarrowWidth = 420.0;
    public const float CardCornerRadius = 26f;
    public const float RowCornerRadius = 14f;

    // Header padding: 16 20 15 wide (16 16 15 narrow)
    public const float HeaderPadX = 20f;
    public const float NarrowHeaderPadX = 16f;
    public const float HeaderPadTop = 16f;
    public const float HeaderPadBottom = 15f;
    public const float HeaderGap = 12f;
    public const float HeaderRowHeight = 20f;
    public const float GoalInsetLeft = 32f;
    public const float GoalMarginTop = 2f;
    public const float ProgressHeight = 2f;

    // Step list padding: 6 8 wide (6 4 narrow)
    public const float ListPadX = 8f;
    public const float NarrowListPadX = 4f;
    public const float ListPadY = 6f;

    // Footer padding: 11 20 12 wide (11 16 12 narrow)
    public const float FooterPadX = 20f;
    public const float NarrowFooterPadX = 16f;
    public const float FooterPadTop = 11f;
    public const float FooterPadBottom = 12f;

    // Row grid: padding 8 12 around [20 | 1fr | 48] with 12 gap
    public const float RowPadX = 12f;
    public const float RowPadY = 8f;
    public const float LeadWidth = 20f;
    public const float TrailWidth = 48f;
    public const float RowGap = 12f;

    // Typography
    public const float HeadingFontSize = 14f;
    public const float HeadingLineHeight = 15.4f;
    public const float BodyFontSize = 14f;
    public const float BodyLineHeight = 20f;
    public const float MetaFontSize = 12f;
    public const float MetaLineHeight = 20f;
    public const float SubFontSize = 12f;
    public const float SubLineHeight = 16f;
    public const float LetterSpacingTight = -0.14f;

    // Activity line metrics
    public const float ActivityLineGapTop = 4f;
    public const float ActivityLineRowHeight = 16f;
    public const float ActivityLineTotalHeight = ActivityLineGapTop + ActivityLineRowHeight;
    public const float ActivityIconSize = 12f;
    public const float ActivityIconGap = 6f;

    // Glyph metrics (16px centered inside 20px box)
    public const float GlyphSlotSize = 20f;
    public const float GlyphBoxSize = 16f;
    public const float GlyphRingRadius = 6.25f;
    public const float GlyphDiscRadius = 7.0f;
    public const float GlyphStroke = 1.5f;
    public const float GlyphCutoutStroke = 1.6f;

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing (<c>cubic-bezier(0, 0, 0.2, 1)</c>).</summary>
    public static double EnterEase(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    /// <summary>Reduced-motion busy pulse opacity (0.45..1.0 sine breath over 1.8 s).</summary>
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

/// <summary>Exact measured motion constants of <see cref="AgentPlan"/> (1:1 port of <c>TKCode.Arc.AgentPlanMotion</c>).</summary>
internal static class AgentPlanMotion
{
    /// <summary>Critically damped settle spring: visual duration 0.26 s, no bounce (ω ≈ 20.1 rad/s).</summary>
    public static readonly SpringSpec Layout = SpringSpec.FromVisual(0.26, 0.0);

    /// <summary>Dropped row settling under the pointer (fitted ω ≈ 24.2, ζ ≈ 1.05).</summary>
    public static readonly SpringSpec Drop = SpringSpec.FromPhysical(586.0, 51.0);

    public const double SwapExitSec = 0.060;
    public const double SwapEnterSec = 0.145;
    public const double SwapFadeInSec = 0.100;
    public const double ReducedSwapSec = 0.120;
    public const float SwapRisePx = 3f;

    public const double ColorSec = 0.160;
    public const double TitleColorSec = 0.240;
    public const double CountRollSec = 0.210;
    public const double CountExitSec = 0.100;
    public const double CountEnterFadeSec = 0.160;
    public const double CountWidthSec = 0.240;

    public const double SpinTurnSeconds = 0.8;
    public const double SpinDegreesPerSecond = 450.0;

    public const double CheckDelaySec = 0.045;
    public const double CheckDrawSec = 0.200;

    public const double WashHoldSec = 0.640;
    public const double WashFadeSec = 1.175;
    public const float WashAlpha = 0.08f;

    public const double RowEnterSec = 0.160;
    public const double RowExitSec = 0.080;
    public const double LineEnterSec = 0.100;
    public const double BlockExitSec = 0.060;
    public const double FailEnterSec = 0.125;
    public const double FailExitSec = 0.050;
    public const double ProgressFadeSec = 0.100;

    public const double ShimmerSweepSec = 1.8;
    public const double ShimmerRestShare = 0.32;
    public const double ShimmerInitialRestSec = 0.05;
    public const float ShimmerBandEm = 2.2f;
    public const double ShimmerBaseMix = 0.12;

    public const double ChunkIntervalSec = 0.034;
    public const double ChunkFadeSec = 0.120;
    public const double StreamSettleSec = 0.040;
}

/// <summary>Additional Lucide icons used by <see cref="AgentPlan"/> beyond core <see cref="ArcIcons"/>.</summary>
internal static class AgentPlanIcons
{
    private const string FilePenData =
        "M12.659 22H18a2 2 0 0 0 2-2V8a2.4 2.4 0 0 0-.706-1.706l-3.588-3.588A2.4 2.4 0 0 0 14 2H6a2 2 0 0 0-2 2v9.34 " +
        "M14 2v5a1 1 0 0 0 1 1h5 " +
        "M10.378 12.622a1 1 0 0 1 3 3.003L8.36 20.637a2 2 0 0 1-.854.506l-2.867.837a.5.5 0 0 1-.62-.62l.836-2.869a2 2 0 0 1 .506-.853z";

    private const string SquareTerminalData =
        "M7 11l2-2-2-2 M11 13h4 M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2z";

    private const string SkipForwardData =
        "M21 4v16 M6.029 4.285A2 2 0 0 0 3 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z";

    private static SvgDocument? s_filePen;
    private static SvgDocument? s_squareTerminal;
    private static SvgDocument? s_skipForward;

    public static SvgDocument FilePen => s_filePen ??= ParseLucide(FilePenData);
    public static SvgDocument SquareTerminal => s_squareTerminal ??= ParseLucide(SquareTerminalData);
    public static SvgDocument SkipForward => s_skipForward ??= ParseLucide(SkipForwardData);

    private static SvgDocument ParseLucide(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");
}

/// <summary>
/// Picks the 12px icon of an activity line from its first word: Read (FileText), Searched/Found (Search),
/// Created (FilePlus), Edited (FilePen), Ran (SquareTerminal), Measured (Gauge), fallback (Activity).
/// </summary>
public static class AgentPlanActivityIcons
{
    private static readonly ConcurrentDictionary<string, SvgDocument> s_icons = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Read"] = ArcIcons.FileText,
        ["Searched"] = ArcIcons.Search,
        ["Found"] = ArcIcons.Search,
        ["Created"] = ArcIcons.FilePlus,
        ["Edited"] = AgentPlanIcons.FilePen,
        ["Ran"] = AgentPlanIcons.SquareTerminal,
        ["Measured"] = ArcIcons.Gauge,
    };

    /// <summary>The icon for lines whose first word is not registered.</summary>
    public static SvgDocument Fallback => ArcIcons.Activity;

    /// <summary>Returns the icon for <paramref name="activity"/> chosen by its leading verb (case-insensitive).</summary>
    public static SvgDocument Get(string? activity)
    {
        string verb = FirstWord(activity);
        return verb.Length > 0 && s_icons.TryGetValue(verb, out var icon) ? icon : Fallback;
    }

    /// <summary>Registers or replaces the icon for activity lines starting with <paramref name="verb"/>.</summary>
    public static void Set(string verb, SvgDocument icon)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(verb);
        ArgumentNullException.ThrowIfNull(icon);
        s_icons[verb.Trim()] = icon;
    }

    private static string FirstWord(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }
        ReadOnlySpan<char> span = text.AsSpan().TrimStart();
        int end = 0;
        while (end < span.Length && char.IsLetter(span[end]))
        {
            end++;
        }
        return end == 0 ? string.Empty : span[..end].ToString();
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for Lucide/custom <see cref="SvgDocument"/> marks and icons.</summary>
internal sealed class AgentPlanIconCache
{
    private const int MaxEntries = 256;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private Dictionary<Key, DisplayList>? _cache;

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = AgentPlanTokens.PackRgba(color);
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
