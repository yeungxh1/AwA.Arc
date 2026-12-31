using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, motion, easing, OKLab mixing, and DisplayList icon caching for <see cref="AgentStatus"/>
/// (1:1 port of official <c>TKCode.Arc.AgentStatusToken</c>, <c>AgentStatusIcons</c>, and measured face/panel geometry).
/// </summary>
internal static class AgentStatusTokens
{
    // Pill & panel geometry (exact TKCode.Arc measured values)
    public const float PillHeight = 40f;
    public const float RowHeight = 38f;
    public const float PillCornerRadius = 20f;
    public const float PanelCornerRadius = 22f;
    public const float HeadCornerRadius = 19f;
    public const float ClipOpenCornerRadius = 21f;
    public const float PanelMinWidth = 384f;
    public const float CompactBreakpoint = 400f;

    public const float BodyPadLeft = 12f;
    public const float BodyPadTop = 6f;
    public const float BodyPadRight = 12f;
    public const float BodyPadBottom = 12f;
    public const float BodyGap = 12f;

    public const float InlineButtonHeight = 30f;
    public const float InlineButtonRadius = 15f;
    public const float PanelButtonHeight = 32f;
    public const float PanelButtonRadius = 13f;

    // Face geometry (38px tall inside 1px border)
    public const float OrbSize = 24f;
    public const float OrbLeft = 7f;
    public const float OrbTop = 7f;
    public const float LabelLeft = OrbLeft + OrbSize + 8f; // 39
    public const float RightPadding = 14f;
    public const float TimerGap = 8f;
    public const float IconSize = 16f;
    public const float IconGap = 6f;
    public const float FaceHeight = 38f;
    public const float MaxFade = 24f;

    // Orb ring & spin
    public const float RingRadius = 10.75f;
    public const float RingThickness = 1.5f;
    public const float ArcSweepDegrees = 86.4f;
    public const double TurnSeconds = 0.9;
    public const double ShimmerPeriod = 2.4;
    public const double ShimmerSweep = 0.72;
    public const float LabelFontSize = 14f;
    public const float LabelLineHeight = 20f;
    public const float MetaFontSize = 12f;
    public const float MetaLineHeight = 16f;
    public const float LabelLetterSpacing = -0.14f;

    // Progress segments
    public const float SegmentHeight = 3f;
    public const float SegmentGap = 3f;
    public const double ActiveSegmentMix = 0.24;

    // Step list
    public const float StepRowMinHeight = 28f;
    public const float StepIconColumn = 16f;
    public const float StepColumnGap = 12f;
    public const float StepLineHeight = 20f;

    // Springs (exact TKCode.Arc AgentStatusFace + AgentStatus.Panel + AgentStatusStepList)
    public static readonly SpringSpec GlyphSpring = SpringSpec.FromPhysical(529.0, 46.0);
    public static readonly SpringSpec DotSpring = SpringSpec.FromPhysical(473.0, 41.3);
    public static readonly SpringSpec RollInSpring = SpringSpec.FromPhysical(1406.0, 66.0);
    public static readonly SpringSpec RollOutSpring = SpringSpec.FromPhysical(1806.0, 72.25);
    public static readonly SpringSpec QuickSpring = ArcMotionPresets.Quick;
    public static readonly SpringSpec SmoothSpring = ArcMotionPresets.Smooth;

    internal static readonly string[] UiFonts = ["Inter", "Geist", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    /// <summary>Working label resting color under the shimmer: 50% OKLab mix of Foreground and Surface.</summary>
    public static Color ShimmerBaseColor(ArcDesignTokens t) => Oklch.MixOklab(t.Foreground, t.Surface, 0.5);

    /// <summary>Base rail color for active/waiting segments: 24% Accent mixed over Border in OKLab.</summary>
    public static Color ActiveSegmentColor(ArcDesignTokens t) => Oklch.MixOklab(t.Border, t.Accent, ActiveSegmentMix);

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing (<c>cubic-bezier(0, 0, 0.2, 1)</c>).</summary>
    public static double EnterEase(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    /// <summary>Arc exit easing (<c>cubic-bezier(0.4, 0, 1, 1)</c>).</summary>
    public static double ExitEase(double x) => EvalCubicBezier(x, 0.4, 0.0, 1.0, 1.0);

    /// <summary>Arc in-out easing (<c>cubic-bezier(0.4, 0, 0.2, 1)</c>).</summary>
    public static double InOutEase(double x) => EvalCubicBezier(x, 0.4, 0.0, 0.2, 1.0);

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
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

/// <summary>Lucide bot icon used as the default agent mark (24×24, stroked, matching official <c>AgentStatusIcons.Bot</c>).</summary>
internal static class AgentStatusIcons
{
    private const string BotData =
        "M12 8V4H8 M6 8h12a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-8a2 2 0 0 1 2 -2z M2 14h2 M20 14h2 M15 13v2 M9 13v2";

    private static SvgDocument Stroke(string path) => SvgDocument.Parse(
        $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="{path}"/></svg>""");

    public static SvgDocument ReadFile { get; } = Stroke("M6 2h8l6 6v11a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V5a3 3 0 0 1 3-3 M13 2v7h7 M13 14a3 3 0 1 1-6 0 3 3 0 1 1 6 0 M12 16l3 3");
    public static SvgDocument EditFile { get; } = Stroke("M9 22H6a3 3 0 0 1-3-3V5a3 3 0 0 1 3-3h8l6 6v2 M13 2v7h7 M12 22l1-4 6-6 3 3-6 6-4 1");
    public static SvgDocument Files { get; } = Stroke("M10 2h5l5 5v9q0 2-2 2H9q-2 0-2-2V5q0-3 3-3 M14 2v6h6 M10 11h7 M10 14h5 M3 7v12q0 3 3 3h10");
    public static SvgDocument Tests { get; } = Stroke("M8 2h8 M9 2v8L3 19q-1 3 2 3h14q3 0 2-3l-6-9V2 M6 15q3 2 6 0t6 0 M11 8h2");
    public static SvgDocument Command { get; } = Stroke("M7 2h10a5 5 0 0 1 5 5v10a5 5 0 0 1-5 5H7a5 5 0 0 1-5-5V7a5 5 0 0 1 5-5 M7 8l3 3-3 3 M12 15h5");

    private static SvgDocument? s_bot;

    /// <summary>A robot head: the default agent mark.</summary>
    public static SvgDocument Bot => s_bot ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + BotData + "\"/></svg>");
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 stroked SVG marks and step icons.</summary>
internal sealed class AgentStatusIconCache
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
        uint colorKey = AgentStatusTokens.PackRgba(color);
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
