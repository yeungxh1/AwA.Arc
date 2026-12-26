using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Per-instance retained geometry, brush, SVG options, and text layout cache for <see cref="ChargeSessionRenderer"/>
/// so 60 Hz animation frames do not re-tessellate static curves, re-allocate gradients, or re-shape unchanged text.
/// </summary>
internal sealed class ChargeSessionRenderCache
{
    internal readonly record struct TextCacheKey(
        string Text,
        bool DisplayFonts,
        float Size,
        FontWeight Weight,
        float LetterSpacing,
        bool Tabular,
        bool SingleLine,
        float MaxWidth);

    private TextEngine? _textEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textLayouts = new();
    private readonly Dictionary<Color, SvgRenderOptions> _svgOptions = new();

    // Cached Hero geometry & brushes
    private float _cableOx;
    private float _cableOy;
    private float _cableK;
    private VectorPath? _cablePath;
    private Stroke? _cableJacketStroke;
    private Stroke? _cableCoreStroke;

    private Rect _metalPostRect;
    private Color _metalStop0;
    private Color _metalStop4;
    private Paint _metalPaint;
    private bool _hasMetalPaint;

    // Cached Curve geometry & brushes
    private Rect _curvePlotRect;
    private double _curveTaperAt;
    private Func<double, double>? _curveFunc;
    private VectorPath? _curvePath;
    private VectorPath? _areaPath;

    private float _areaOx;
    private float _areaFullY;
    private float _areaBaseY;
    private Color _areaAccent;
    private Paint _areaPaint;
    private bool _hasAreaPaint;

    public TextLayout GetOrCreateLine(
        TextEngine engine,
        string text,
        string[] families,
        bool displayFonts,
        float size,
        FontWeight weight,
        float letterSpacing,
        bool tabular)
    {
        EnsureTextEngine(engine);
        string safe = text ?? string.Empty;
        var key = new TextCacheKey(safe, displayFonts, size, weight, letterSpacing, tabular, SingleLine: true, MaxWidth: float.PositiveInfinity);
        if (_textLayouts.TryGetValue(key, out var layout))
        {
            return layout;
        }
        if (_textLayouts.Count >= 256)
        {
            _textLayouts.Clear();
        }
        var style = new TextStyle
        {
            FontFamilies = families,
            FontSize = size,
            FontWeight = weight,
            Color = Color.White,
            LetterSpacing = letterSpacing,
            Features = tabular ? ChargeSessionRenderer.TabularFeatures : null,
        };
        layout = engine.CreateLayout(safe, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        _textLayouts[key] = layout;
        return layout;
    }

    public TextLayout GetOrCreateParagraph(
        TextEngine engine,
        string text,
        string[] families,
        bool displayFonts,
        float size,
        FontWeight weight,
        float maxWidth,
        bool tabular)
    {
        EnsureTextEngine(engine);
        string safe = text ?? string.Empty;
        // Quantize maxWidth slightly to avoid thrashing on tiny float diffs.
        float qMaxW = MathF.Round(maxWidth * 4f) * 0.25f;
        var key = new TextCacheKey(safe, displayFonts, size, weight, 0f, tabular, SingleLine: false, MaxWidth: qMaxW);
        if (_textLayouts.TryGetValue(key, out var layout))
        {
            return layout;
        }
        if (_textLayouts.Count >= 256)
        {
            _textLayouts.Clear();
        }
        var style = new TextStyle
        {
            FontFamilies = families,
            FontSize = size,
            FontWeight = weight,
            Color = Color.White,
            Features = tabular ? ChargeSessionRenderer.TabularFeatures : null,
        };
        layout = engine.CreateLayout(safe, new ParagraphStyle { TextStyle = style }, maxWidth);
        _textLayouts[key] = layout;
        return layout;
    }

    public SvgRenderOptions GetSvgOptions(Color color)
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

    public (VectorPath Path, Stroke JacketStroke, Stroke CoreStroke) GetCable(float ox, float oy, float k)
    {
        if (_cablePath is not null
            && _cableJacketStroke is not null
            && _cableCoreStroke is not null
            && _cableOx == ox
            && _cableOy == oy
            && _cableK == k)
        {
            return (_cablePath, _cableJacketStroke, _cableCoreStroke);
        }

        var cableBuilder = new PathBuilder();
        cableBuilder.MoveTo(ox + (84f * k), oy + (176f * k));
        cableBuilder.CubicTo(
            new Point(ox + (140f * k), oy + (238f * k)),
            new Point(ox + (168f * k), oy + (120f * k)),
            new Point(ox + (212f * k), oy + (120f * k)));
        _cablePath = cableBuilder.ToPath();
        _cableJacketStroke = new Stroke(14f * k, StrokeCap.Round);
        _cableCoreStroke = new Stroke(3f * k, StrokeCap.Round);
        _cableOx = ox;
        _cableOy = oy;
        _cableK = k;
        return (_cablePath, _cableJacketStroke, _cableCoreStroke);
    }

    public Paint GetMetalPaint(Rect postRect, in ChargeSessionPalette pal)
    {
        if (_hasMetalPaint
            && _metalPostRect == postRect
            && _metalStop0 == pal.MetalStop0
            && _metalStop4 == pal.MetalStop4)
        {
            return _metalPaint;
        }

        var metalBrush = new LinearGradientBrush(
            new Point(postRect.Left, postRect.Top),
            new Point(postRect.Right, postRect.Bottom),
            [
                new GradientStop(0.00f, pal.MetalStop0),
                new GradientStop(0.30f, pal.MetalStop1),
                new GradientStop(0.55f, pal.MetalStop2),
                new GradientStop(0.80f, pal.MetalStop3),
                new GradientStop(1.00f, pal.MetalStop4),
            ]);
        _metalPaint = new Paint(metalBrush);
        _metalPostRect = postRect;
        _metalStop0 = pal.MetalStop0;
        _metalStop4 = pal.MetalStop4;
        _hasMetalPaint = true;
        return _metalPaint;
    }

    public (VectorPath CurvePath, VectorPath AreaPath) GetCurvePaths(Rect plot, float baseY, float sy, ChargeSessionModel model)
    {
        if (_curvePath is not null
            && _areaPath is not null
            && _curvePlotRect == plot
            && _curveTaperAt == model.TaperAt
            && ReferenceEquals(_curveFunc, model.Curve))
        {
            return (_curvePath, _areaPath);
        }

        float ox = plot.X;
        float oy = plot.Y;
        float w = plot.Width;
        var curveBuilder = new PathBuilder();
        var areaBuilder = new PathBuilder();
        areaBuilder.MoveTo(ox, baseY);
        for (int i = 0; i <= ChargeSessionRenderer.PlotSegments; i++)
        {
            double pct = 100.0 * i / ChargeSessionRenderer.PlotSegments;
            float px = ox + (w * (float)(pct / 100.0));
            float py = oy + ((float)(ChargeSessionRenderer.PlotBaseY - (ChargeSessionRenderer.PlotSpan * model.Share(pct))) * sy);
            if (i == 0)
            {
                curveBuilder.MoveTo(px, py);
            }
            else
            {
                curveBuilder.LineTo(px, py);
            }
            areaBuilder.LineTo(px, py);
        }
        areaBuilder.LineTo(plot.Right, baseY);
        areaBuilder.Close();

        _curvePath = curveBuilder.ToPath();
        _areaPath = areaBuilder.ToPath();
        _curvePlotRect = plot;
        _curveTaperAt = model.TaperAt;
        _curveFunc = model.Curve;
        return (_curvePath, _areaPath);
    }

    public Paint GetAreaPaint(float ox, float fullY, float baseY, Color accent)
    {
        if (_hasAreaPaint
            && _areaOx == ox
            && _areaFullY == fullY
            && _areaBaseY == baseY
            && _areaAccent == accent)
        {
            return _areaPaint;
        }

        var areaBrush = new LinearGradientBrush(
            new Point(ox, fullY),
            new Point(ox, baseY),
            [
                new GradientStop(0f, Oklch.WithAlpha(accent, accent.A * 0.20)),
                new GradientStop(1f, Oklch.WithAlpha(accent, accent.A * 0.02)),
            ]);
        _areaPaint = new Paint(areaBrush);
        _areaOx = ox;
        _areaFullY = fullY;
        _areaBaseY = baseY;
        _areaAccent = accent;
        _hasAreaPaint = true;
        return _areaPaint;
    }

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_textEngine, engine))
        {
            _textEngine = engine;
            _textLayouts.Clear();
        }
    }
}

/// <summary>
/// Vector and text renderers for all live <see cref="DrawingSurface"/> parts of <see cref="ChargeSession"/>:
/// header charge/status readout, 1000x240 hero scene with limit pill, 1000x300 charge curve plot,
/// 2x2 stats grid, and fixed-width crossfading action button.
/// </summary>
internal static class ChargeSessionRenderer
{
    public const double UnitWidth = 1000.0;
    public const double UnitHeight = 240.0;
    public const double WellLeft = 244.0;
    public const double WellWidth = 728.0;
    public const double PerPercent = 7.28;
    public const double ShellTop = 20.0;
    public const double CableEndX = 212.0;

    public const double PlotUnitHeight = 300.0;
    public const double PlotFullY = 44.0;
    public const double PlotHalfY = 166.0;
    public const double PlotBaseY = 288.0;
    public const double PlotSpan = 244.0;
    public const int PlotSegments = 200;

    private static readonly string[] s_displayFonts = ["Geist", "Inter", "SF Pro Display", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly FontFeature[] TabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly float[] s_dash4 = [4f, 4f];

    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_stroke15 = new(1.5f);
    private static readonly Stroke s_stroke2 = new(2f);
    private static readonly Stroke s_stroke1Round = new(1f, StrokeCap.Round);
    private static readonly Stroke s_dashStroke15 = new(1.5f, StrokeCap.Butt, StrokeJoin.Miter, 4f, s_dash4, 0f);
    private static readonly Stroke s_dashStroke1 = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, s_dash4, 0f);
    private static readonly Stroke s_curveStroke15 = new(1.5f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_curveStroke2 = new(2f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly VectorPath s_dotEllipse = VectorPath.FromEllipse(new Rect(-5f, -5f, 10f, 10f));

    public static readonly ChargeSessionPath Cable = new(84.0, 176.0, 140.0, 238.0, 168.0, 120.0, 212.0, 120.0);

    public static double FrontX(double charge) => WellLeft + (PerPercent * Math.Clamp(charge, 0.0, 100.0));

    public static double LimitX(double limit) => WellLeft + (PerPercent * Math.Clamp(limit, 0.0, 100.0));

    public static double LimitAt(double unitX) => (unitX - WellLeft) / PerPercent;

    public static double PathEnd(double charge) => Cable.Length + FrontX(charge) - CableEndX;

    public static double PacketRadius(double x) => 5.5 - ChargeSessionCurve.Smoothstep(CableEndX, WellLeft, x);

    public static float Snap(float v) => MathF.Round(v - 0.5f) + 0.5f;

    public static Size MeasureHeaderReadout(
        TextEngine engine,
        ChargeSessionLayoutBand band,
        string chargeText,
        string statusText,
        ChargeSessionLabels labels,
        ChargeSessionRenderCache? cache = null)
    {
        float chargeSize = band switch
        {
            ChargeSessionLayoutBand.Compact => ChargeSessionPalette.ChargeSizeCompact,
            ChargeSessionLayoutBand.Stacked => ChargeSessionPalette.ChargeSizeStacked,
            _ => ChargeSessionPalette.ChargeSizeWide,
        };
        float chargeTrack = chargeSize * -0.03f;

        // Reserve room for "100%" so counting 28% -> 100% never shifts the header horizontally.
        string wideCharge = labels.Percent("100");
        var chargeLayout = CreateLine(engine, wideCharge, s_displayFonts, true, chargeSize, FontWeight.Normal, Color.White, chargeTrack, tabular: true, cache);
        var actualChargeLayout = CreateLine(engine, chargeText, s_displayFonts, true, chargeSize, FontWeight.Normal, Color.White, chargeTrack, tabular: true, cache);

        var statusCharging = CreateLine(engine, labels.Charging, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Normal, Color.White, 0f, tabular: false, cache);
        var statusStopped = CreateLine(engine, labels.Stopped, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Normal, Color.White, 0f, tabular: false, cache);
        var statusComplete = CreateLine(engine, labels.Complete, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Normal, Color.White, 0f, tabular: false, cache);
        var statusCurrent = CreateLine(engine, statusText, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Normal, Color.White, 0f, tabular: false, cache);

        float maxStatusTextW = MathF.Max(MathF.Max(statusCharging.Width, statusStopped.Width), MathF.Max(statusComplete.Width, statusCurrent.Width));
        float statusRowW = ChargeSessionPalette.StatusIconSize + ChargeSessionPalette.StatusGap + maxStatusTextW;
        float w = MathF.Ceiling(MathF.Max(MathF.Max(chargeLayout.Width, actualChargeLayout.Width), statusRowW) + 2f);
        float h = MathF.Ceiling(chargeSize + 2f + ChargeSessionPalette.BodyLineHeight);
        return new Size(w, h);
    }

    public static void DrawHeaderReadout(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ChargeSessionPalette pal,
        ChargeSessionLayoutBand band,
        string chargeText,
        string statusText,
        ChargeSessionState state,
        double statusIconAccentMix,
        ChargeSessionRenderCache? cache = null)
    {
        float chargeSize = band switch
        {
            ChargeSessionLayoutBand.Compact => ChargeSessionPalette.ChargeSizeCompact,
            ChargeSessionLayoutBand.Stacked => ChargeSessionPalette.ChargeSizeStacked,
            _ => ChargeSessionPalette.ChargeSizeWide,
        };
        float chargeTrack = chargeSize * -0.03f;

        var chargeLayout = CreateLine(engine, chargeText, s_displayFonts, true, chargeSize, FontWeight.Normal, pal.Foreground, chargeTrack, tabular: true, cache);
        float cx = bounds.Right - chargeLayout.Width;
        float cy = bounds.Y + ((chargeSize - chargeLayout.Height) * 0.5f);
        chargeLayout.Paint(dc, new Point(cx, cy), new Paint(pal.Foreground));

        var statusLayout = CreateLine(engine, statusText, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Normal, pal.TextSecondary, 0f, tabular: false, cache);
        float statusRowTop = bounds.Y + chargeSize + 2f;
        float statusRowCenterY = statusRowTop + (ChargeSessionPalette.BodyLineHeight * 0.5f);
        float textX = bounds.Right - statusLayout.Width;
        float textY = statusRowCenterY - (statusLayout.Height * 0.5f);
        statusLayout.Paint(dc, new Point(textX, textY), new Paint(pal.TextSecondary));

        float iconSize = ChargeSessionPalette.StatusIconSize;
        float iconX = textX - ChargeSessionPalette.StatusGap - iconSize;
        float iconY = statusRowCenterY - (iconSize * 0.5f);
        Color iconColor = ArcColor.LerpOklab(pal.TextMuted, pal.Accent, statusIconAccentMix);
        SvgDocument icon = state switch
        {
            ChargeSessionState.Stopped => ChargeSessionPalette.IconSquare,
            ChargeSessionState.Complete => ChargeSessionPalette.IconBatteryFull,
            _ => ChargeSessionPalette.IconZap,
        };
        var svgOpts = cache is not null ? cache.GetSvgOptions(iconColor) : new SvgRenderOptions { CurrentColor = iconColor, ClipToViewport = false };
        icon.Draw(dc, new Rect(iconX, iconY, iconSize, iconSize), svgOpts);
    }

    public static Size MeasureHero(float availableWidth, ChargeSessionLayoutBand band)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 816f;
        float topSpace = band == ChargeSessionLayoutBand.Compact
            ? ChargeSessionPalette.HeroTopSpaceCompact
            : ChargeSessionPalette.HeroTopSpaceWide;
        float sceneH = w * (float)(UnitHeight / UnitWidth);
        return new Size(w, topSpace + sceneH);
    }

    public static void DrawHero(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ChargeSessionPalette pal,
        ChargeSessionLayoutBand band,
        ChargeSessionModel model,
        ChargeSessionFlow flow,
        string limitText,
        double heldMix,
        double heldScale,
        bool handleFocused,
        ChargeSessionRenderCache? cache = null)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float topSpace = band == ChargeSessionLayoutBand.Compact
            ? ChargeSessionPalette.HeroTopSpaceCompact
            : ChargeSessionPalette.HeroTopSpaceWide;

        float ox = bounds.X;
        float oy = bounds.Y + topSpace;
        float k = bounds.Width / (float)UnitWidth;
        float a = (float)Math.Clamp(model.Availability, 0.0, 1.0);
        double charge = model.Charge;
        double limit = model.Limit;

        VectorPath cablePath;
        Stroke cableJacketStroke;
        Stroke cableCoreStroke;
        if (cache is not null)
        {
            (cablePath, cableJacketStroke, cableCoreStroke) = cache.GetCable(ox, oy, k);
        }
        else
        {
            var cableBuilder = new PathBuilder();
            cableBuilder.MoveTo(ox + (84f * k), oy + (176f * k));
            cableBuilder.CubicTo(
                new Point(ox + (140f * k), oy + (238f * k)),
                new Point(ox + (168f * k), oy + (120f * k)),
                new Point(ox + (212f * k), oy + (120f * k)));
            cablePath = cableBuilder.ToPath();
            cableJacketStroke = new Stroke(14f * k, StrokeCap.Round);
            cableCoreStroke = new Stroke(3f * k, StrokeCap.Round);
        }

        // Layer 1 (Back): Brushed metal charger post, screen, and cable jacket
        var postRect = new Rect(ox + (12f * k), oy + (28f * k), 72f * k, 184f * k);
        Paint metalPaint = cache is not null
            ? cache.GetMetalPaint(postRect, in pal)
            : new Paint(new LinearGradientBrush(
                new Point(postRect.Left, postRect.Top),
                new Point(postRect.Right, postRect.Bottom),
                [
                    new GradientStop(0.00f, pal.MetalStop0),
                    new GradientStop(0.30f, pal.MetalStop1),
                    new GradientStop(0.55f, pal.MetalStop2),
                    new GradientStop(0.80f, pal.MetalStop3),
                    new GradientStop(1.00f, pal.MetalStop4),
                ]));
        var postRound = new RoundRect(postRect, 18f * k);
        dc.FillRoundRect(postRound, metalPaint);
        dc.StrokeRoundRect(postRound, pal.MetalEdge, s_stroke1);

        dc.FillRoundRect(new RoundRect(new Rect(ox + (28f * k), oy + (46f * k), 40f * k, 24f * k), 6f * k), pal.ScreenFill);
        dc.StrokePath(cablePath, pal.CableFill, cableJacketStroke);

        // Layer 2 (Glow): Charger LED and cable core dimmed with availability
        Color ledColor = Oklch.WithAlpha(pal.Accent, pal.Accent.A * (0.18 + (0.82 * a)));
        dc.FillRoundRect(new RoundRect(new Rect(ox + (44f * k), oy + (96f * k), 8f * k, 56f * k), 4f * k), ledColor);
        if (a > 0.001f)
        {
            Color coreColor = Oklch.WithAlpha(pal.Accent, pal.Accent.A * (0.55 * a));
            dc.StrokePath(cablePath, coreColor, cableCoreStroke);
        }

        // Layer 3 (Body): Plug holster, plug nub, pack shell, and empty well
        dc.FillRoundRect(new RoundRect(new Rect(ox + (72f * k), oy + (166f * k), 18f * k, 20f * k), 5f * k), pal.HolsterFill);

        var nubRound = new RoundRect(new Rect(ox + (210f * k), oy + (96f * k), 42f * k, 48f * k), 10f * k);
        dc.FillRoundRect(nubRound, pal.ShellFill);
        dc.StrokeRoundRect(nubRound, pal.ShellEdge, s_stroke15);

        var shellRound = new RoundRect(new Rect(ox + (232f * k), oy + (20f * k), 752f * k, 200f * k), 44f * k);
        dc.FillRoundRect(shellRound, pal.ShellFill);
        dc.StrokeRoundRect(shellRound, pal.ShellEdge, s_stroke15);

        var wellRect = new Rect(ox + ((float)WellLeft * k), oy + (32f * k), (float)WellWidth * k, 176f * k);
        var wellClip = new RoundRect(wellRect, 32f * k);

        // Layers 3b, 4 (Fill), 5 (Overlay), and 6a (Fill front) clipped to the rounded well
        double frontUnit = FrontX(charge);
        double limitUnit = LimitX(limit);
        float frontPx = ox + ((float)frontUnit * k);
        float limitPx = ox + ((float)limitUnit * k);

        dc.Save();
        dc.ClipRoundRect(wellClip);

        // Empty well
        dc.FillRect(wellRect, pal.WellFill);

        // Accent charge fill
        if (frontUnit > WellLeft)
        {
            float fillW = (float)(frontUnit - WellLeft) * k;
            dc.FillRect(new Rect(wellRect.X, wellRect.Y, fillW, wellRect.Height), pal.Accent);
        }

        // Beyond-limit tint
        if (limitUnit < 972.0)
        {
            float beyondW = (float)(972.0 - limitUnit) * k;
            dc.FillRect(new Rect(limitPx, wellRect.Y, beyondW, wellRect.Height), pal.BeyondTint);
        }

        // 9 cell dividers at 10%..90%
        float divTop = oy + (46f * k);
        float divBottom = oy + (194f * k);
        for (int i = 1; i <= 9; i++)
        {
            float dx = Snap(ox + (float)(WellLeft + (72.8 * i)) * k);
            dc.DrawLine(new Point(dx, divTop), new Point(dx, divBottom), pal.BeyondTint, s_stroke1);
        }

        // Fill front (brightens with packet landing flash)
        if (frontUnit > WellLeft + 0.1)
        {
            double frontOp = Math.Min(1.0, 0.5 + flow.Flash);
            Color frontCol = Oklch.WithAlpha(pal.Background, pal.Background.A * frontOp);
            dc.DrawLine(new Point(frontPx, wellRect.Top), new Point(frontPx, wellRect.Bottom), frontCol, s_stroke2);
        }

        dc.Restore();

        // Dark-mode top shell sheen
        if (pal.SheenStroke.A > 0.001f)
        {
            dc.DrawLine(
                new Point(ox + (276f * k), oy + (25f * k)),
                new Point(ox + (940f * k), oy + (25f * k)),
                pal.SheenStroke,
                s_stroke1Round);
        }

        // Dashed limit line across pack height (20..220)
        double lineOpacity = ChargeSessionPalette.LimitLineOpacity
            + ((ChargeSessionPalette.LimitLineHeldOpacity - ChargeSessionPalette.LimitLineOpacity) * heldMix);
        Color limitLineCol = Oklch.WithAlpha(pal.Foreground, pal.Foreground.A * lineOpacity);
        float snappedLimitX = Snap(limitPx);
        dc.DrawLine(
            new Point(snappedLimitX, oy + (20f * k)),
            new Point(snappedLimitX, oy + (220f * k)),
            limitLineCol,
            s_dashStroke15);

        // Energy packets
        if (flow.Count > 0)
        {
            double end = PathEnd(charge);
            for (int i = 0; i < ChargeSessionFlow.PoolSize; i++)
            {
                if (!flow.IsAlive(i))
                {
                    continue;
                }
                double op = flow.OpacityOf(i, end);
                if (op <= 0.002)
                {
                    continue;
                }
                (double px, double py) = Cable.PointAt(flow.DistanceOf(i));
                float radius = (float)(PacketRadius(px) * k);
                Color baseCol = px < 238.0 ? pal.Accent : pal.Background;
                Color packetCol = Oklch.WithAlpha(baseCol, baseCol.A * op);
                dc.FillCircle(new Point(ox + ((float)px * k), oy + ((float)py * k)), radius, packetCol);
            }
        }

        // Limit marker stem + pill (drawn in crisp unscaled logical pixels!)
        float pillW = ChargeSessionPalette.PillWidth;
        float pillH = ChargeSessionPalette.PillHeight;
        float pillTop = bounds.Y;
        float stemTop = pillTop + pillH;
        float stemBottom = oy + ((float)ShellTop * k);
        if (stemBottom > stemTop)
        {
            dc.DrawLine(new Point(snappedLimitX, stemTop), new Point(snappedLimitX, stemBottom), limitLineCol, s_stroke15);
        }

        // Focus-visible square ring around 64x44 touch target
        if (handleFocused)
        {
            float targetLeft = limitPx - (ChargeSessionPalette.HandleWidth * 0.5f);
            var ringRect = new Rect(targetLeft + 1f, bounds.Y + 1f, ChargeSessionPalette.HandleWidth - 2f, ChargeSessionPalette.HandleHeight - 2f);
            dc.StrokeRect(ringRect, pal.FocusRing, s_stroke2);
        }

        // Pill with spring scale & color invert while held
        Color restFill = handleFocused ? pal.SurfaceMuted : pal.SurfaceRaised;
        Color restBorder = handleFocused ? pal.Foreground : pal.BorderStrong;
        Color pillFill = ArcColor.LerpOklab(restFill, pal.Foreground, heldMix);
        Color pillBorder = ArcColor.LerpOklab(restBorder, pal.Foreground, heldMix);
        Color pillTextCol = ArcColor.LerpOklab(pal.Foreground, pal.Background, heldMix);

        float pillCx = limitPx;
        float pillCy = pillTop + (pillH * 0.5f);
        float sc = (float)Math.Clamp(heldScale, 0.85, 1.25);

        dc.Save();
        if (MathF.Abs(sc - 1f) > 0.0005f)
        {
            dc.Transform(
                Matrix3x2.CreateTranslation(-pillCx, -pillCy)
                * Matrix3x2.CreateScale(sc, sc)
                * Matrix3x2.CreateTranslation(pillCx, pillCy));
        }
        var pillRect = new Rect(pillCx - (pillW * 0.5f), pillTop, pillW, pillH);
        var pillRound = new RoundRect(pillRect, pillH * 0.5f);
        dc.FillRoundRect(pillRound, pillFill);
        dc.StrokeRoundRect(new RoundRect(pillRect.Inflate(-0.5f), (pillH - 1f) * 0.5f), pillBorder, s_stroke1);

        var pillLayout = CreateLine(engine, limitText, s_bodyFonts, false, 12f, FontWeight.Medium, pillTextCol, 0f, tabular: true, cache);
        float ptx = pillCx - (pillLayout.Width * 0.5f);
        float pty = pillCy - (pillLayout.Height * 0.5f);
        pillLayout.Paint(dc, new Point(ptx, pty), new Paint(pillTextCol));
        dc.Restore();
    }

    public static Size MeasureCurveSection(float availableWidth, ChargeSessionLayoutBand band)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 480f;
        float aspect = band == ChargeSessionLayoutBand.Wide
            ? ChargeSessionPalette.PlotAspectWide
            : ChargeSessionPalette.PlotAspectStacked;
        float plotH = w * aspect;
        float totalH = ChargeSessionPalette.BodyLineHeight
            + ChargeSessionPalette.CurveHeadGap
            + plotH
            + ChargeSessionPalette.AxisLabelGap
            + 16.8f;
        return new Size(w, MathF.Ceiling(totalH));
    }

    public static Rect GetPlotRect(Rect sectionBounds, ChargeSessionLayoutBand band)
    {
        float aspect = band == ChargeSessionLayoutBand.Wide
            ? ChargeSessionPalette.PlotAspectWide
            : ChargeSessionPalette.PlotAspectStacked;
        float plotTop = sectionBounds.Y + ChargeSessionPalette.BodyLineHeight + ChargeSessionPalette.CurveHeadGap;
        float plotH = sectionBounds.Width * aspect;
        return new Rect(sectionBounds.X, plotTop, sectionBounds.Width, plotH);
    }

    public static Point DrawCurveSection(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ChargeSessionPalette pal,
        ChargeSessionLayoutBand band,
        ChargeSessionModel model,
        string curveTitle,
        string curveReading,
        string powerAxisText,
        string axis0,
        string axis50,
        string axis100,
        ChargeSessionRenderCache? cache = null)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return default;
        }

        // Header row: Curve title (left) + live reading (right)
        var titleLayout = CreateLine(engine, curveTitle, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Medium, pal.Foreground, 0f, tabular: false, cache);
        var readLayout = CreateLine(engine, curveReading, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Normal, pal.TextMuted, 0f, tabular: true, cache);
        float headCenterY = bounds.Y + (ChargeSessionPalette.BodyLineHeight * 0.5f);
        titleLayout.Paint(dc, new Point(bounds.X, headCenterY - (titleLayout.Height * 0.5f)), new Paint(pal.Foreground));
        readLayout.Paint(dc, new Point(bounds.Right - readLayout.Width, headCenterY - (readLayout.Height * 0.5f)), new Paint(pal.TextMuted));

        // Plot geometry
        Rect plot = GetPlotRect(bounds, band);
        float w = plot.Width;
        float sy = plot.Height / (float)PlotUnitHeight;
        float ox = plot.X;
        float oy = plot.Y;

        float fullY = oy + ((float)PlotFullY * sy);
        float halfY = oy + ((float)PlotHalfY * sy);
        float baseY = oy + ((float)PlotBaseY * sy);

        // Beyond-limit shading
        float limitX = ox + (w * (float)Math.Clamp(model.Limit, 0.0, 100.0) / 100f);
        if (limitX < plot.Right)
        {
            dc.FillRect(new Rect(limitX, oy, plot.Right - limitX, (float)PlotBaseY * sy), pal.CurveBeyondTint);
        }

        // Grid lines & baseline axis
        dc.DrawLine(new Point(ox, Snap(fullY)), new Point(plot.Right, Snap(fullY)), pal.BorderSubtle, s_stroke1);
        dc.DrawLine(new Point(ox, Snap(halfY)), new Point(plot.Right, Snap(halfY)), pal.BorderSubtle, s_stroke1);
        dc.DrawLine(new Point(ox, Snap(baseY)), new Point(plot.Right, Snap(baseY)), pal.Border, s_stroke1);

        // Power axis label (4px above full-power line)
        var pwrAxisLayout = CreateLine(engine, powerAxisText, s_bodyFonts, false, 12f, FontWeight.Normal, pal.TextMuted, 0f, tabular: true, cache);
        pwrAxisLayout.Paint(dc, new Point(ox, fullY - pwrAxisLayout.Height - 4f), new Paint(pal.TextMuted));

        // Build or reuse 200-segment curve & area paths
        VectorPath curvePath;
        VectorPath areaPath;
        if (cache is not null)
        {
            (curvePath, areaPath) = cache.GetCurvePaths(plot, baseY, sy, model);
        }
        else
        {
            var curveBuilder = new PathBuilder();
            var areaBuilder = new PathBuilder();
            areaBuilder.MoveTo(ox, baseY);
            for (int i = 0; i <= PlotSegments; i++)
            {
                double pct = 100.0 * i / PlotSegments;
                float px = ox + (w * (float)(pct / 100.0));
                float py = oy + ((float)(PlotBaseY - (PlotSpan * model.Share(pct))) * sy);
                if (i == 0)
                {
                    curveBuilder.MoveTo(px, py);
                }
                else
                {
                    curveBuilder.LineTo(px, py);
                }
                areaBuilder.LineTo(px, py);
            }
            areaBuilder.LineTo(plot.Right, baseY);
            areaBuilder.Close();
            curvePath = curveBuilder.ToPath();
            areaPath = areaBuilder.ToPath();
        }

        // Travelled region [StartCharge, Charge]
        float fromX = ox + (w * (float)(Math.Clamp(Math.Min(model.StartCharge, model.Charge), 0.0, 100.0) / 100.0));
        float toX = ox + (w * (float)(Math.Clamp(model.Charge, 0.0, 100.0) / 100.0));
        if (toX > fromX + 0.25f)
        {
            Paint areaPaint = cache is not null
                ? cache.GetAreaPaint(ox, fullY, baseY, pal.Accent)
                : new Paint(new LinearGradientBrush(
                    new Point(ox, fullY),
                    new Point(ox, baseY),
                    [
                        new GradientStop(0f, Oklch.WithAlpha(pal.Accent, pal.Accent.A * 0.20)),
                        new GradientStop(1f, Oklch.WithAlpha(pal.Accent, pal.Accent.A * 0.02)),
                    ]));
            dc.Save();
            dc.ClipRect(new Rect(fromX, oy, toX - fromX, plot.Height));
            dc.FillPath(areaPath, areaPaint);
            dc.Restore();
        }

        // Whole curve (BorderStrong, 1.5px)
        dc.StrokePath(curvePath, pal.BorderStrong, s_curveStroke15);

        // Travelled curve (Accent, 2px)
        if (toX > fromX + 0.25f)
        {
            dc.Save();
            dc.ClipRect(new Rect(fromX, oy - 2f, toX - fromX, plot.Height + 4f));
            dc.StrokePath(curvePath, pal.Accent, s_curveStroke2);
            dc.Restore();
        }

        // Dashed limit vertical line
        float snappedLimX = Snap(limitX);
        dc.DrawLine(
            new Point(snappedLimX, oy + (14f * sy)),
            new Point(snappedLimX, baseY),
            Oklch.WithAlpha(pal.Foreground, pal.Foreground.A * 0.50),
            s_dashStroke1);

        // Live 12px dot (radius 5 fill + 2px surface stroke) riding curve * availability
        double share = model.Share(model.Charge) * model.Availability;
        var dotCenter = new Point(toX, oy + ((float)(PlotBaseY - (PlotSpan * share)) * sy));
        dc.FillCircle(dotCenter, 5f, pal.Accent);
        dc.Save();
        dc.Translate(dotCenter.X, dotCenter.Y);
        dc.StrokePath(s_dotEllipse, pal.Surface, s_stroke2);
        dc.Restore();

        // X-axis labels (0%, 50%, 100%)
        float axisY = plot.Bottom + ChargeSessionPalette.AxisLabelGap;
        var l0 = CreateLine(engine, axis0, s_bodyFonts, false, 12f, FontWeight.Normal, pal.TextMuted, 0f, tabular: true, cache);
        var l50 = CreateLine(engine, axis50, s_bodyFonts, false, 12f, FontWeight.Normal, pal.TextMuted, 0f, tabular: true, cache);
        var l100 = CreateLine(engine, axis100, s_bodyFonts, false, 12f, FontWeight.Normal, pal.TextMuted, 0f, tabular: true, cache);
        l0.Paint(dc, new Point(ox, axisY), new Paint(pal.TextMuted));
        l50.Paint(dc, new Point(ox + ((w - l50.Width) * 0.5f), axisY), new Paint(pal.TextMuted));
        l100.Paint(dc, new Point(plot.Right - l100.Width, axisY), new Paint(pal.TextMuted));

        return new Point(dotCenter.X - ox, dotCenter.Y - oy);
    }

    public static Size MeasureStatsGrid(float availableWidth, ChargeSessionLayoutBand band, float? stretchHeight)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 300f;
        (float padY, float valueLineH) = band switch
        {
            ChargeSessionLayoutBand.Compact => (12f, 22.4f),
            ChargeSessionLayoutBand.Stacked => (12f, 25.2f),
            _ => (16f, 30.8f),
        };
        float cellH = (padY * 2f) + 16.8f + ChargeSessionPalette.StatGap + valueLineH;
        float minH = MathF.Ceiling((cellH * 2f) + 2f);
        float h = stretchHeight.HasValue ? MathF.Max(minH, stretchHeight.Value) : minH;
        return new Size(w, h);
    }

    public static void DrawStatsGrid(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ChargeSessionPalette pal,
        ChargeSessionLayoutBand band,
        string powerName,
        string powerVal,
        string energyName,
        string energyVal,
        string timeName,
        string timeVal,
        string costName,
        string costVal,
        ChargeSessionRenderCache? cache = null)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        float r = MathF.Min(pal.RadiusStats, MathF.Min(bounds.Width, bounds.Height) * 0.5f);
        var outerRound = new RoundRect(bounds.Inflate(-0.5f), MathF.Max(0f, r - 0.5f));

        // Internal cross dividers clipped inside the rounded border
        float midX = Snap(bounds.X + (bounds.Width * 0.5f));
        float midY = Snap(bounds.Y + (bounds.Height * 0.5f));
        dc.Save();
        dc.ClipRoundRect(new RoundRect(bounds, r));
        dc.DrawLine(new Point(midX, bounds.Top + 1f), new Point(midX, bounds.Bottom - 1f), pal.BorderSubtle, s_stroke1);
        dc.DrawLine(new Point(bounds.Left + 1f, midY), new Point(bounds.Right - 1f, midY), pal.BorderSubtle, s_stroke1);

        float halfW = bounds.Width * 0.5f;
        float halfH = bounds.Height * 0.5f;
        (float padX, float padY, float valSize, float valLineH) = band switch
        {
            ChargeSessionLayoutBand.Compact => (12f, 12f, ChargeSessionPalette.StatValueSizeCompact, 22.4f),
            ChargeSessionLayoutBand.Stacked => (16f, 12f, ChargeSessionPalette.StatValueSizeStacked, 25.2f),
            _ => (16f, 16f, ChargeSessionPalette.StatValueSizeWide, 30.8f),
        };

        DrawStatCell(dc, new Rect(bounds.X, bounds.Y, halfW, halfH), engine, pal, padX, padY, valSize, valLineH, powerName, powerVal, cache);
        DrawStatCell(dc, new Rect(bounds.X + halfW, bounds.Y, halfW, halfH), engine, pal, padX, padY, valSize, valLineH, energyName, energyVal, cache);
        DrawStatCell(dc, new Rect(bounds.X, bounds.Y + halfH, halfW, halfH), engine, pal, padX, padY, valSize, valLineH, timeName, timeVal, cache);
        DrawStatCell(dc, new Rect(bounds.X + halfW, bounds.Y + halfH, halfW, halfH), engine, pal, padX, padY, valSize, valLineH, costName, costVal, cache);
        dc.Restore();

        // Outer border
        dc.StrokeRoundRect(outerRound, pal.Border, s_stroke1);
    }

    private static void DrawStatCell(
        DrawingContext dc,
        Rect cell,
        TextEngine engine,
        ChargeSessionPalette pal,
        float padX,
        float padY,
        float valSize,
        float valLineH,
        string name,
        string val,
        ChargeSessionRenderCache? cache)
    {
        float maxW = MathF.Max(16f, cell.Width - (padX * 2f));
        var nameLayout = CreateParagraph(engine, name, s_bodyFonts, false, 12f, FontWeight.Normal, pal.TextMuted, maxW, tabular: false, cache);
        var valLayout = CreateParagraph(engine, val, s_bodyFonts, false, valSize, FontWeight.Medium, pal.Foreground, maxW, tabular: true, cache);

        float nameH = MathF.Max(16.8f, nameLayout.Height);
        float valH = MathF.Max(valLineH, valLayout.Height);
        float totalH = nameH + ChargeSessionPalette.StatGap + valH;
        float top = cell.Y + MathF.Max(padY, (cell.Height - totalH) * 0.5f);

        nameLayout.Paint(dc, new Point(cell.X + padX, top + ((nameH - nameLayout.Height) * 0.5f)), new Paint(pal.TextMuted));
        valLayout.Paint(dc, new Point(cell.X + padX, top + nameH + ChargeSessionPalette.StatGap + ((valH - valLayout.Height) * 0.5f)), new Paint(pal.Foreground));
    }

    public static Size MeasureActionButton(
        TextEngine engine,
        float availableWidth,
        bool fullWidth,
        ChargeSessionLabels labels,
        ChargeSessionRenderCache? cache = null)
    {
        var lStop = CreateLine(engine, labels.Stop, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Medium, Color.White, 0f, tabular: false, cache);
        var lRes = CreateLine(engine, labels.Resume, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Medium, Color.White, 0f, tabular: false, cache);
        var lNew = CreateLine(engine, labels.NewSession, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Medium, Color.White, 0f, tabular: false, cache);

        float maxText = MathF.Max(lStop.Width, MathF.Max(lRes.Width, lNew.Width));
        float intrinsic = MathF.Ceiling((ChargeSessionPalette.ButtonPadX * 2f)
            + ChargeSessionPalette.ButtonIconSlot
            + ChargeSessionPalette.ButtonGap
            + maxText
            + 2f);
        float w = fullWidth && float.IsFinite(availableWidth) && availableWidth > 1f
            ? availableWidth
            : intrinsic;
        return new Size(w, ChargeSessionPalette.ButtonHeight);
    }

    public static void DrawActionButton(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        ChargeSessionPalette pal,
        ChargeSessionLabels labels,
        double solidMix,
        double hoverMix,
        double pressScale,
        double stopOpacity,
        double resumeOpacity,
        double newSessionOpacity,
        bool focused,
        ChargeSessionRenderCache? cache = null)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float sc = (float)Math.Clamp(pressScale, 0.90, 1.05);

        dc.Save();
        if (MathF.Abs(sc - 1f) > 0.0005f)
        {
            dc.Transform(
                Matrix3x2.CreateTranslation(-cx, -cy)
                * Matrix3x2.CreateScale(sc, sc)
                * Matrix3x2.CreateTranslation(cx, cy));
        }

        // Focus ring 2px outside button
        if (focused)
        {
            var focusRect = bounds.Inflate(3f);
            float focusRadius = pal.RadiusControl + 4f;
            dc.StrokeRoundRect(new RoundRect(focusRect, focusRadius), pal.FocusRing, s_stroke2);
        }

        // Outline -> Solid with hover color mixing in OKLab
        Color outlineBg = ArcColor.LerpOklab(pal.Surface, pal.SurfaceMuted, hoverMix);
        Color solidBg = ArcColor.LerpOklab(pal.Foreground, pal.SolidHoverFill, hoverMix);
        Color bg = ArcColor.LerpOklab(outlineBg, solidBg, solidMix);
        Color border = ArcColor.LerpOklab(pal.BorderStrong, solidBg, solidMix);
        Color fg = ArcColor.LerpOklab(pal.Foreground, pal.Surface, solidMix);

        float r = MathF.Min(pal.RadiusControl, bounds.Height * 0.5f);
        dc.FillRoundRect(new RoundRect(bounds, r), bg);
        dc.StrokeRoundRect(new RoundRect(bounds.Inflate(-0.5f), MathF.Max(0f, r - 0.5f)), border, s_stroke1);

        DrawActionLayer(dc, bounds, engine, ChargeSessionPalette.IconSquare, labels.Stop, fg, stopOpacity, cache);
        DrawActionLayer(dc, bounds, engine, ChargeSessionPalette.IconZap, labels.Resume, fg, resumeOpacity, cache);
        DrawActionLayer(dc, bounds, engine, ChargeSessionPalette.IconRotateCcw, labels.NewSession, fg, newSessionOpacity, cache);

        dc.Restore();
    }

    private static void DrawActionLayer(
        DrawingContext dc,
        Rect bounds,
        TextEngine engine,
        SvgDocument icon,
        string label,
        Color fg,
        double opacity,
        ChargeSessionRenderCache? cache)
    {
        if (opacity <= 0.002)
        {
            return;
        }
        Color c = Oklch.WithAlpha(fg, fg.A * Math.Clamp(opacity, 0.0, 1.0));
        var layout = CreateLine(engine, label, s_bodyFonts, false, ChargeSessionPalette.BodySize, FontWeight.Medium, c, 0f, tabular: false, cache);
        float contentW = ChargeSessionPalette.ButtonIconSlot + ChargeSessionPalette.ButtonGap + layout.Width;
        float startX = bounds.X + ((bounds.Width - contentW) * 0.5f);
        float cy = bounds.Center.Y;

        float iconSize = ChargeSessionPalette.ButtonIconSize;
        float iconOffset = (ChargeSessionPalette.ButtonIconSlot - iconSize) * 0.5f;
        var svgOpts = cache is not null ? cache.GetSvgOptions(c) : new SvgRenderOptions { CurrentColor = c, ClipToViewport = false };
        icon.Draw(
            dc,
            new Rect(startX + iconOffset, cy - (iconSize * 0.5f), iconSize, iconSize),
            svgOpts);

        layout.Paint(
            dc,
            new Point(startX + ChargeSessionPalette.ButtonIconSlot + ChargeSessionPalette.ButtonGap, cy - (layout.Height * 0.5f)),
            new Paint(c));
    }

    private static TextLayout CreateLine(
        TextEngine engine,
        string text,
        string[] families,
        bool displayFonts,
        float size,
        FontWeight weight,
        Color color,
        float letterSpacing,
        bool tabular,
        ChargeSessionRenderCache? cache)
    {
        if (cache is not null)
        {
            return cache.GetOrCreateLine(engine, text, families, displayFonts, size, weight, letterSpacing, tabular);
        }
        var style = new TextStyle
        {
            FontFamilies = families,
            FontSize = size,
            FontWeight = weight,
            Color = color,
            LetterSpacing = letterSpacing,
            Features = tabular ? TabularFeatures : null,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        return engine.CreateLayout(text ?? string.Empty, para, float.PositiveInfinity);
    }

    private static TextLayout CreateParagraph(
        TextEngine engine,
        string text,
        string[] families,
        bool displayFonts,
        float size,
        FontWeight weight,
        Color color,
        float maxWidth,
        bool tabular,
        ChargeSessionRenderCache? cache)
    {
        if (cache is not null)
        {
            return cache.GetOrCreateParagraph(engine, text, families, displayFonts, size, weight, maxWidth, tabular);
        }
        var style = new TextStyle
        {
            FontFamilies = families,
            FontSize = size,
            FontWeight = weight,
            Color = color,
            Features = tabular ? TabularFeatures : null,
        };
        var para = new ParagraphStyle { TextStyle = style };
        return engine.CreateLayout(text ?? string.Empty, para, maxWidth);
    }
}
