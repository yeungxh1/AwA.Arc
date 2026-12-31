using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timing, springs, easing, and DisplayList caching for <see cref="DesignToCode"/>
/// (1:1 port of official <c>TKCode.Arc.DesignToCodeToken</c> + <c>DesignToCode.Run.cs</c> constants).
/// </summary>
internal static class DesignToCodeToken
{
    // Card & responsive breakpoints (exact TKCode.Arc DesignToCodeToken.cs)
    public const float CardCornerRadius = 20f;
    public const float SplitWidth = 640f;
    public const float CompactWidth = 520f;
    public const float NarrowWidth = 440f;
    public const float DesignPaneWidth = 344f;
    public const float PaneHeight = 352f;

    // Header & footer geometry
    public const float HeaderHeight = 44f;
    public const float HeaderGap = 8f;
    public const float GlyphSize = 16f;
    public const float FooterHeight = 56f;
    public const float IconButtonSize = 28f;
    public const float ActionHeight = 36f;

    // Design shot, region boxes, scan line & tags
    public const float ShotPadding = 24f;
    public const float ShotCornerRadius = 12f;
    public const float BoxCornerRadius = 6f;
    public const float BoxStrokeThickness = 1f;
    public const float BoxHighlightStrokeThickness = 1.5f;
    public const float BoxRestOpacity = 0.5f;
    public const float BoxFillOpacity = 0.14f;
    public const float ScanLineThickness = 1f;
    public const float ScanBandHeight = 28f;
    public const float TagHeight = 18f;
    public const float TagPaddingX = 6f;
    public const float TagFontSize = 10.5f;
    public const float TagCornerRadius = 6f;
    public const float TagGap = 4f;

    // Code pane typography & gutter
    public const float CodeFontSize = 12.5f;
    public const float CodeLineHeight = 20f;
    public const float CodePaddingTop = 10f;
    public const float CodePaddingRight = 14f;
    public const float CodePaddingBottom = 14f;
    public const float GutterLeftPad = 14f;
    public const float GutterGap = 14f;
    public const float HangingIndentChars = 2f;
    public const float WritingTintOpacity = 0.45f;
    public const float HighlightTintOpacity = 0.90f;

    // Drop zone & preview
    public const float DropZoneMargin = 14f;
    public const float DropZoneCornerRadius = 14f;
    public const float DropTileSize = 40f;
    public const float DropTileCornerRadius = 12f;
    public const float PreviewCardWidth = 300f;
    public const float PreviewCardPadding = 22f;
    public const float PreviewCardCornerRadius = 18f;
    public const float BillingHeight = 34f;
    public const float BillingPadding = 3f;

    // Run & simulation cadence (exact TKCode.Arc DesignToCode.Run.cs)
    public const double SweepSeconds = 1.0;
    public const double PartSeconds = 0.3;
    public const double SimulationCharsPerSecond = 640.0;
    public const double HoldCodeSeconds = 2.4;
    public const double HoldPreviewSeconds = 4.2;
    public const double PreviewActionSeconds = 1.4;

    // Motion timings & springs
    public const double ChunkFadeSeconds = 0.140;
    public const double RegionFadeSeconds = 0.160;
    public const double StatusSwapSeconds = 0.160;
    public const double PlaceholderSwapSeconds = 0.160;
    public const double LayerOutSeconds = 0.100;
    public const double LayerInSeconds = 0.160;
    public const double LayerReducedSeconds = 0.080;
    public const double CopyHoldSeconds = 1.9;
    public static readonly SpringSpec QuickSpring = ArcMotionPresets.Quick;

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "Consolas", "ui-monospace", "monospace"];

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    // The old label finishes fading before the incoming 160 ms layer has settled.
    internal static float OutgoingAlpha(double progress)
        => (float)(1.0 - StandardEase(progress * LayerInSeconds / LayerOutSeconds));

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>CSS ease-out: <c>cubic-bezier(0, 0, 0.58, 1)</c>.</summary>
    public static double EaseOut(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.58, 1.0);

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

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG icons in <see cref="DesignToCode"/>.</summary>
internal sealed class DesignToCodeIconCache
{
    private const int MaxEntries = 128;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(24);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = DesignToCodeToken.PackRgba(color);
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
