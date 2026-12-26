using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>Per-chip smooth animation state driven in the zero-DOM-rebuild stage frame loop.</summary>
internal sealed class OrbitChipVisualState
{
    public double Scale = 1.0;
    public double ScaleVelocity;
    public double Opacity = 1.0;
    public double SelectBlend;
    public double HoverBlend;
}

/// <summary>
/// High-craft <see cref="DrawingSurface"/> vector painter for <see cref="OrbitLogos"/>:
/// 1. Crisp 1px hairline concentric orbital rings
/// 2. Animated 2px round-cap accent connector tether (drawn under center disc and chips)
/// 3. Raised center hub disc with calibrated light/dark elevation shadow and accent sparkle mark (or custom label)
/// 4. Counter-rotating circular logo medallions with per-chip spring scale, raised/accent borders, authentic 24×24 SVG vector marks, focus rings, and green connected dots
/// 5. Floating inverse-pill name tag tracking the hovered or keyboard-focused chip
/// </summary>
internal sealed class OrbitLogosPainter
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_ringStroke = new(1f);
    private static readonly Stroke s_connectorStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_chipBorderResting = new(1f);
    private static readonly Stroke s_chipBorderSelected = new(1.5f);
    private static readonly Stroke s_focusRingStroke = new(2f);
    private static readonly Stroke s_dotBorderStroke = new(2f);

    // Light & dark shadow presets matching ArcDesignTokens.ShadowResting / ShadowRaised
    private static readonly BoxShadow s_restingLight = new(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.06f));
    private static readonly BoxShadow s_restingDark = new(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.24f));
    private static readonly BoxShadow s_raisedLight1 = new(0f, 6f, 18f, 0f, new Color(0f, 0f, 0f, 0.08f));
    private static readonly BoxShadow s_raisedLight2 = new(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.05f));
    private static readonly BoxShadow s_raisedDark1 = new(0f, 8f, 22f, 0f, new Color(0f, 0f, 0f, 0.30f));
    private static readonly BoxShadow s_raisedDark2 = new(0f, 2f, 6f, 0f, new Color(0f, 0f, 0f, 0.16f));
    private static readonly BoxShadow s_tagShadowLight = new(0f, 4f, 12f, 0f, new Color(0f, 0f, 0f, 0.14f));
    private static readonly BoxShadow s_tagShadowDark = new(0f, 4f, 14f, 0f, new Color(0f, 0f, 0f, 0.38f));

    private TextEngine? _cachedEngine;
    private string? _cachedTagText;
    private TextLayout? _cachedTagLayout;
    private string? _cachedCenterText;
    private float _cachedCenterSize;
    private TextLayout? _cachedCenterLayout;
    private readonly Dictionary<Color, SvgRenderOptions> _svgOptions = new();
    private readonly Dictionary<SvgCacheKey, DisplayList> _svgDisplayLists = new();

    private readonly record struct SvgCacheKey(SvgDocument Doc, int SizeQ, Color Color);

    private SvgRenderOptions GetSvgOptions(Color color)
    {
        if (_svgOptions.TryGetValue(color, out var opts))
        {
            return opts;
        }
        if (_svgOptions.Count >= 64)
        {
            _svgOptions.Clear();
        }
        opts = new SvgRenderOptions { CurrentColor = color, ClipToViewport = false };
        _svgOptions[color] = opts;
        return opts;
    }

    private void DrawCachedSvg(DrawingContext dc, SvgDocument doc, float left, float top, float side, Color color)
    {
        int sizeQ = (int)MathF.Round(side * 4f);
        var key = new SvgCacheKey(doc, sizeQ, color);
        if (!_svgDisplayLists.TryGetValue(key, out var list))
        {
            if (_svgDisplayLists.Count >= 128)
            {
                _svgDisplayLists.Clear();
            }
            list = doc.ToDisplayList(new Rect(0f, 0f, side, side), GetSvgOptions(color));
            _svgDisplayLists[key] = list;
        }
        dc.Save();
        dc.Translate(left, top);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void PaintStage(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        in OrbitLogosMetrics metrics,
        OrbitLogosSimulation sim,
        IReadOnlyList<OrbitLogo> logos,
        IReadOnlyList<OrbitChipVisualState> chipStates,
        IReadOnlySet<string> connectedKeys,
        int selectedIndex,
        int connectorIndex,
        double connectProgress,
        int hoveredIndex,
        int focusedIndex,
        bool showFocusRing,
        int tagIndex,
        double tagOpacity,
        bool drawCenterMark,
        string? customCenterLabel,
        Color? ringColorOverride,
        Color? connectorColorOverride,
        ArcDesignTokens tokens)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }

        float cx = contentBox.X + contentBox.Width * 0.5f;
        float cy = contentBox.Y + contentBox.Height * 0.5f;
        float innerR = (float)metrics.InnerRadius;
        float outerR = (float)metrics.OuterRadius;
        float discR = (float)(metrics.DiscSize * 0.5);
        float chipR = (float)(metrics.ChipSize * 0.5);
        bool isDark = tokens.IsDark;

        // 1. Concentric hairline orbital rings
        Color ringColor = ringColorOverride ?? tokens.BorderSubtle;
        if (sim.RingCount(0) > 0 && innerR > 1f)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, innerR, ringColor, s_ringStroke);
        }
        if (sim.RingCount(1) > 0 && outerR > 1f)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, outerR, ringColor, s_ringStroke);
        }

        // 2. Animated accent connector tether from center to chosen chip
        if (connectorIndex >= 0 && connectorIndex < sim.Count && connectProgress > 0.001)
        {
            var (ox, oy) = sim.Offset(connectorIndex, metrics.InnerRadius, metrics.OuterRadius);
            float t = (float)Math.Clamp(connectProgress, 0.0, 1.0);
            var end = new Point(cx + (float)ox * t, cy + (float)oy * t);
            Color connColor = connectorColorOverride ?? tokens.Accent;
            dc.DrawLine(new Point(cx, cy), end, connColor, s_connectorStroke);
        }

        // 3. Central hub disc (PART_Disc)
        PaintCenterDisc(dc, textEngine, cx, cy, discR, drawCenterMark, customCenterLabel, isDark, tokens);

        // 4. Orbiting logo medallions: normal/dimmed first, hovered/focused next, selected last (never clips behind neighbors)
        int count = Math.Min(logos.Count, Math.Min(sim.Count, chipStates.Count));
        for (int i = 0; i < count; i++)
        {
            if (i == selectedIndex || i == hoveredIndex || (showFocusRing && i == focusedIndex))
            {
                continue;
            }
            PaintChip(dc, textEngine, cx, cy, chipR, i, metrics, sim, logos[i], chipStates[i], connectedKeys, false, isDark, tokens);
        }
        if (hoveredIndex >= 0 && hoveredIndex < count && hoveredIndex != selectedIndex)
        {
            bool isFocused = showFocusRing && hoveredIndex == focusedIndex;
            PaintChip(dc, textEngine, cx, cy, chipR, hoveredIndex, metrics, sim, logos[hoveredIndex], chipStates[hoveredIndex], connectedKeys, isFocused, isDark, tokens);
        }
        if (showFocusRing && focusedIndex >= 0 && focusedIndex < count && focusedIndex != selectedIndex && focusedIndex != hoveredIndex)
        {
            PaintChip(dc, textEngine, cx, cy, chipR, focusedIndex, metrics, sim, logos[focusedIndex], chipStates[focusedIndex], connectedKeys, true, isDark, tokens);
        }
        if (selectedIndex >= 0 && selectedIndex < count)
        {
            bool isFocused = showFocusRing && selectedIndex == focusedIndex;
            PaintChip(dc, textEngine, cx, cy, chipR, selectedIndex, metrics, sim, logos[selectedIndex], chipStates[selectedIndex], connectedKeys, isFocused, isDark, tokens);
        }

        // 5. Floating name tag pill above all medallions
        if (tagIndex >= 0 && tagIndex < count && tagOpacity > 0.01)
        {
            PaintNameTag(dc, textEngine, contentBox, cx, cy, chipR, tagIndex, metrics, sim, logos[tagIndex], (float)tagOpacity, isDark, tokens);
        }
    }

    private void PaintCenterDisc(
        DrawingContext dc,
        TextEngine? textEngine,
        float cx,
        float cy,
        float discR,
        bool drawCenterMark,
        string? customCenterLabel,
        bool isDark,
        ArcDesignTokens tokens)
    {
        var rect = new Rect(cx - discR, cy - discR, discR * 2f, discR * 2f);
        var shape = new RoundRect(rect, discR);

        if (isDark)
        {
            dc.DrawBoxShadow(shape, s_raisedDark1);
            dc.DrawBoxShadow(shape, s_raisedDark2);
        }
        else
        {
            dc.DrawBoxShadow(shape, s_raisedLight1);
            dc.DrawBoxShadow(shape, s_raisedLight2);
        }

        ArcSpecialParts.DrawCircle(dc, cx, cy, discR, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, discR, tokens.Border, s_ringStroke);

        if (!drawCenterMark)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(customCenterLabel))
        {
            float fontSize = Math.Clamp(discR * 0.30f, 13f, (float)tokens.TypeLG);
            var layout = GetCenterLayout(textEngine, customCenterLabel, fontSize, tokens.Foreground);
            if (layout is not null)
            {
                float tx = cx - layout.Width * 0.5f;
                float ty = cy - layout.Height * 0.5f;
                layout.Paint(dc, new Point(tx, ty), new Paint(tokens.Foreground));
            }
        }
        else
        {
            float markSide = Math.Clamp(discR * 0.50f, 22f, 32f);
            DrawCachedSvg(dc, OrbitLogosMarks.DefaultCenterMark, cx - markSide * 0.5f, cy - markSide * 0.5f, markSide, tokens.Accent);
        }
    }

    private void PaintChip(
        DrawingContext dc,
        TextEngine? textEngine,
        float cx,
        float cy,
        float baseChipR,
        int index,
        in OrbitLogosMetrics metrics,
        OrbitLogosSimulation sim,
        OrbitLogo logo,
        OrbitChipVisualState state,
        IReadOnlySet<string> connectedKeys,
        bool showFocusRing,
        bool isDark,
        ArcDesignTokens tokens)
    {
        var (ox, oy) = sim.Offset(index, metrics.InnerRadius, metrics.OuterRadius);
        float px = cx + (float)ox;
        float py = cy + (float)oy;

        float opacity = (float)Math.Clamp(state.Opacity, 0.0, 1.0);
        if (opacity <= 0.01f)
        {
            return;
        }

        float scale = (float)Math.Clamp(state.Scale, 0.5, 1.4);
        float r = baseChipR * scale;
        float selectBlend = (float)Math.Clamp(state.SelectBlend, 0.0, 1.0);
        float elevateBlend = MathF.Max(selectBlend, (float)Math.Clamp(state.HoverBlend, 0.0, 1.0));

        // Focus ring sits 4px outside the unscaled chip face (FocusRingMargin = -4)
        if (showFocusRing)
        {
            float ringR = baseChipR + (float)OrbitLogosMetrics.FocusRingMargin;
            ArcSpecialParts.StrokeCircle(dc, px, py, ringR, ArcSpecialParts.WithAlpha(tokens.FocusRing, tokens.FocusRing.A * opacity), s_focusRingStroke);
        }

        // Shadow smoothly elevates from ShadowResting -> ShadowRaised
        var faceRect = new Rect(px - r, py - r, r * 2f, r * 2f);
        var faceShape = new RoundRect(faceRect, r);
        PaintChipShadow(dc, faceShape, elevateBlend, opacity, isDark);

        // Face background: always paint solid SurfaceRaised base first (prevents connector line bleeding through translucent AccentSubtle),
        // then layer AccentSubtle tint smoothly when selected.
        Color baseSurface = ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, tokens.SurfaceRaised.A * opacity);
        ArcSpecialParts.DrawCircle(dc, px, py, r, baseSurface);
        if (selectBlend > 0.005f)
        {
            Color tintOverlay = ArcSpecialParts.WithAlpha(tokens.AccentSubtle, tokens.AccentSubtle.A * selectBlend * opacity);
            ArcSpecialParts.DrawCircle(dc, px, py, r, tintOverlay);
        }

        // Face border transitions Border -> Accent when selected
        Color baseBorder = ArcSpecialParts.LerpColor(tokens.Border, tokens.Accent, selectBlend);
        Color borderColor = ArcSpecialParts.WithAlpha(baseBorder, baseBorder.A * opacity);
        ArcSpecialParts.StrokeCircle(
            dc,
            px,
            py,
            r,
            borderColor,
            selectBlend > 0.35f ? s_chipBorderSelected : s_chipBorderResting);

        // Authentic 24×24 SVG vector mark inset by 26% padding (48% of chip diameter)
        float markSide = r * 2f * 0.48f;
        var markDoc = OrbitLogosMarks.ResolveMark(logo);
        Color markBaseColor = logo.Color ?? tokens.Foreground;
        Color markColor = ArcSpecialParts.WithAlpha(markBaseColor, markBaseColor.A * opacity);
        if (markDoc is not null)
        {
            DrawCachedSvg(dc, markDoc, px - markSide * 0.5f, py - markSide * 0.5f, markSide, markColor);
        }
        else if (textEngine is not null)
        {
            string fallback = !string.IsNullOrWhiteSpace(logo.Monogram)
                ? logo.Monogram.Trim()
                : (logo.Name.Length > 0 ? logo.Name[..1].ToUpperInvariant() : "?");
            if (fallback.Length > 2) fallback = fallback[..2];
            var fallbackLayout = CreateTextLayout(textEngine, fallback, Math.Clamp(markSide * 0.56f, 10f, 15f), FontWeight.SemiBold, markColor);
            fallbackLayout.Paint(dc, new Point(px - fallbackLayout.Width * 0.5f, py - fallbackLayout.Height * 0.5f), new Paint(markColor));
        }

        // Connected status dot (10px diameter, Success fill, 2px SurfaceRaised ring, locked onto the 45° northeast rim)
        if (connectedKeys.Contains(logo.Key))
        {
            float dotR = (float)(OrbitLogosMetrics.DotSize * 0.5);
            float rimOffset = r * 0.72f;
            float dotX = px + rimOffset;
            float dotY = py - rimOffset;
            Color dotFill = ArcSpecialParts.WithAlpha(tokens.Success, tokens.Success.A * opacity);
            Color dotRing = ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, tokens.SurfaceRaised.A * opacity);
            ArcSpecialParts.DrawCircle(dc, dotX, dotY, dotR, dotFill);
            ArcSpecialParts.StrokeCircle(dc, dotX, dotY, dotR, dotRing, s_dotBorderStroke);
        }
    }

    private void PaintNameTag(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        float cx,
        float cy,
        float chipR,
        int tagIndex,
        in OrbitLogosMetrics metrics,
        OrbitLogosSimulation sim,
        OrbitLogo logo,
        float opacity,
        bool isDark,
        ArcDesignTokens tokens)
    {
        if (string.IsNullOrEmpty(logo.Name))
        {
            return;
        }

        var (ox, oy) = sim.Offset(tagIndex, metrics.InnerRadius, metrics.OuterRadius);
        float chipCx = cx + (float)ox;
        float chipCy = cy + (float)oy;

        var layout = GetTagLayout(textEngine, logo.Name, (float)tokens.TypeXS, tokens.Background);
        float textW = layout?.Width ?? (logo.Name.Length * 6.8f);
        float textH = layout?.Height ?? 14f;

        const float padX = 10f;
        const float padY = 4f;
        float pillW = textW + padX * 2f;
        float pillH = textH + padY * 2f;
        float pillR = pillH * 0.5f;

        float x = Math.Clamp(chipCx - pillW * 0.5f, contentBox.X, Math.Max(contentBox.X, contentBox.Right - pillW));
        float y = chipCy + chipR + 6f;
        // Keep inside bottom edge gently if chip is at very bottom
        if (y + pillH > contentBox.Bottom + 12f)
        {
            y = chipCy - chipR - 6f - pillH;
        }

        var rect = new Rect(x, y, pillW, pillH);
        var pillShape = new RoundRect(rect, pillR);

        var shadow = isDark ? s_tagShadowDark : s_tagShadowLight;
        dc.DrawBoxShadow(pillShape, ScaleShadow(shadow, opacity));

        Color bg = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * opacity);
        dc.FillRoundRect(pillShape, bg);

        if (layout is not null)
        {
            Color fg = ArcSpecialParts.WithAlpha(tokens.Background, tokens.Background.A * opacity);
            layout.Paint(dc, new Point(x + (pillW - layout.Width) * 0.5f, y + (pillH - layout.Height) * 0.5f), new Paint(fg));
        }
    }

    private static void PaintChipShadow(DrawingContext dc, in RoundRect shape, float elevateBlend, float opacity, bool isDark)
    {
        float restWeight = (1f - elevateBlend) * opacity;
        float raisedWeight = elevateBlend * opacity;
        if (restWeight > 0.01f)
        {
            dc.DrawBoxShadow(shape, ScaleShadow(isDark ? s_restingDark : s_restingLight, restWeight));
        }
        if (raisedWeight > 0.01f)
        {
            dc.DrawBoxShadow(shape, ScaleShadow(isDark ? s_raisedDark1 : s_raisedLight1, raisedWeight));
            dc.DrawBoxShadow(shape, ScaleShadow(isDark ? s_raisedDark2 : s_raisedLight2, raisedWeight));
        }
    }

    private static BoxShadow ScaleShadow(in BoxShadow shadow, float alphaScale)
        => new(shadow.OffsetX, shadow.OffsetY, shadow.Blur, shadow.Spread,
            ArcSpecialParts.WithAlpha(shadow.Color, shadow.Color.A * Math.Clamp(alphaScale, 0f, 1f)), shadow.Inset);

    private TextLayout? GetTagLayout(TextEngine? engine, string text, float fontSize, Color color)
    {
        if (engine is null)
        {
            return null;
        }
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _cachedTagText = null;
            _cachedTagLayout = null;
            _cachedCenterText = null;
            _cachedCenterLayout = null;
        }
        if (!string.Equals(_cachedTagText, text, StringComparison.Ordinal) || _cachedTagLayout is null)
        {
            _cachedTagText = text;
            _cachedTagLayout = CreateTextLayout(engine, text, fontSize, FontWeight.Medium, color);
        }
        return _cachedTagLayout;
    }

    private TextLayout? GetCenterLayout(TextEngine? engine, string text, float fontSize, Color color)
    {
        if (engine is null)
        {
            return null;
        }
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _cachedTagText = null;
            _cachedTagLayout = null;
            _cachedCenterText = null;
            _cachedCenterLayout = null;
        }
        if (!string.Equals(_cachedCenterText, text, StringComparison.Ordinal) || MathF.Abs(_cachedCenterSize - fontSize) > 0.25f || _cachedCenterLayout is null)
        {
            _cachedCenterText = text;
            _cachedCenterSize = fontSize;
            _cachedCenterLayout = CreateTextLayout(engine, text, fontSize, FontWeight.SemiBold, color);
        }
        return _cachedCenterLayout;
    }

    private static TextLayout CreateTextLayout(TextEngine engine, string text, float fontSize, FontWeight weight, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
        };
        return engine.CreateLayout(
            text,
            new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            },
            float.PositiveInfinity);
    }
}
