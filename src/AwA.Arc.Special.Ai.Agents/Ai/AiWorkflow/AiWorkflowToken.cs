using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, motion timing, and SVG DisplayList caching for <see cref="AiWorkflow"/>
/// (1:1 port of official <c>TKCode.Arc.AiWorkflowToken</c> + <c>AiWorkflowMetrics</c>).
/// </summary>
internal static class AiWorkflowMetrics
{
    // Card & responsive breakpoints
    public const float CardMaxWidth = 640f;
    public const double NarrowWidth = 480.0;
    public const float CardCornerRadius = 16f;

    // Header / Body / Footer paddings (wide & narrow)
    public const float HeaderPadLeft = 16f;
    public const float HeaderPadTop = 14f;
    public const float HeaderPadRight = 14f;
    public const float HeaderPadBottom = 12f;

    public const float NarrowHeaderPadLeft = 14f;
    public const float NarrowHeaderPadTop = 12f;
    public const float NarrowHeaderPadRight = 12f;
    public const float NarrowHeaderPadBottom = 12f;

    public const float BodyPadX = 16f;
    public const float BodyPadY = 10f;
    public const float NarrowBodyPadX = 12f;
    public const float NarrowBodyPadY = 8f;

    public const float FooterPadX = 10f;
    public const float FooterPadY = 8f;
    public const float NarrowFooterPadX = 6f;
    public const float NarrowFooterPadY = 8f;

    // Row grid
    public const float RowHeight = 32f;
    public const float NarrowRowHeight = 44f;
    public const float MarkSize = 20f;
    public const float MarkGlyphSize = 12f;
    public const float MarkGap = 10f;
    public const float BodyIndent = MarkSize + MarkGap;

    public const float StatusWidth = 72f;
    public const float NarrowStatusWidth = 64f;
    public const float RemoveSize = 24f;

    // Typography
    public const float HeaderTitleFontSize = 14f;
    public const float HeaderTitleLineHeight = 20f;
    public const float HeaderDescFontSize = 12f;
    public const float HeaderDescLineHeight = 18f;
    public const float SummaryFontSize = 12f;

    public const float TitleFontSize = 13f;
    public const float TitleLineHeight = 18f;
    public const float OutputFontSize = 12f;
    public const float OutputLineHeight = 18f;
    public const float MonoFontSize = 11.5f;

    // Rail & dot
    public const float DotSize = 5f;
    public const float RailWidth = 1f;

    // Command menu
    public const float MenuWidth = 300f;
    public const float MenuMaxListHeight = 288f;
    public const float MenuRowHeight = 32f;
    public const float TriggerRowHeight = 36f;

    // Motion constants (1:1 TKCode.Arc AiWorkflow)
    public static readonly SpringSpec Spring = SpringSpec.FromVisual(0.22, 0.0);

    public const double TravelDurationSec = 0.240;
    public const double PathOutSec = 0.100;
    public const double PathInSec = 0.160;
    public const double ReducedSwapSec = 0.120;
    public const double OutputFadeInSec = 0.160;
    public const double OutputFadeOutSec = 0.120;
    public const double DetailFadeSec = 0.140;
    public const double StatusFadeSec = 0.140;
    public const double SpinDegreesPerSecond = 450.0;

    // Streaming constants (1:1 TKCode.Arc AiWorkflowStreamText)
    public const int StreamWordsPerChunk = 5;
    public const double StreamChunkIntervalSec = 0.034;
    public const double StreamChunkFadeSec = 0.140;

    // Shimmer constants
    public const double ShimmerSweepSec = 1.8;
    public const double ShimmerRestShare = 0.32;
    public const float ShimmerBandEm = 2.2f;

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SFMono-Regular", "Menlo", "Consolas", "monospace"];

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

    /// <summary>Arc in-out easing (<c>cubic-bezier(0.4, 0, 0.2, 1)</c>) for rail travel.</summary>
    public static double InOutEase(double x) => EvalCubicBezier(x, 0.4, 0.0, 0.2, 1.0);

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

/// <summary>Zero-allocation steady-state DisplayList cache for Lucide/custom <see cref="SvgDocument"/> icons.</summary>
internal sealed class AiWorkflowIconCache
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
        uint colorKey = AiWorkflowMetrics.PackRgba(color);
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
