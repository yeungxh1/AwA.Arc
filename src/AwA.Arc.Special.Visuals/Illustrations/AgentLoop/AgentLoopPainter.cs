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
/// Bounded per-<see cref="TextEngine"/> layout cache for <see cref="AgentLoopPainter"/> so steady-state
/// animation frames perform zero text shaping allocations.
/// </summary>
internal sealed class AgentLoopTextCache
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly record struct LayoutKey(string Text, int SizeTenths, FontWeight Weight, bool Tabular);
    private readonly record struct TrimKey(string Text, int SizeTenths, FontWeight Weight, int MaxWidthPx);

    private TextEngine? _engine;
    private readonly Dictionary<LayoutKey, TextLayout> _layouts = new(64);
    private readonly Dictionary<TrimKey, string> _trimmed = new(64);

    public void EnsureEngine(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine)) return;
        _engine = engine;
        _layouts.Clear();
        _trimmed.Clear();
    }

    public TextLayout Get(TextEngine engine, string text, float fontSize, FontWeight? weight = null, bool tabular = false)
    {
        EnsureEngine(engine);
        if (_layouts.Count > 256)
        {
            _layouts.Clear();
        }
        var resolvedWeight = weight ?? FontWeight.Normal;
        int sizeTenths = (int)MathF.Round(fontSize * 10f);
        var key = new LayoutKey(text, sizeTenths, resolvedWeight, tabular);
        if (_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = resolvedWeight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        _layouts[key] = layout;
        return layout;
    }

    public TextLayout GetTrimmed(TextEngine engine, string text, float fontSize, double maxWidth, FontWeight? weight = null, bool tabular = false)
    {
        EnsureEngine(engine);
        var resolvedWeight = weight ?? FontWeight.Normal;
        if (string.IsNullOrEmpty(text) || double.IsInfinity(maxWidth))
        {
            return Get(engine, text, fontSize, resolvedWeight, tabular);
        }
        int maxPx = Math.Max(0, (int)Math.Floor(maxWidth));
        int sizeTenths = (int)MathF.Round(fontSize * 10f);
        var trimKey = new TrimKey(text, sizeTenths, resolvedWeight, maxPx);
        if (!_trimmed.TryGetValue(trimKey, out string? shown))
        {
            if (_trimmed.Count > 256) _trimmed.Clear();
            var full = Get(engine, text, fontSize, resolvedWeight, tabular);
            if (full.Width <= maxWidth + 0.5)
            {
                shown = text;
            }
            else
            {
                int lo = 0;
                int hi = text.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    string candidate = text[..mid].TrimEnd() + "…";
                    if (Get(engine, candidate, fontSize, resolvedWeight, tabular).Width <= maxWidth)
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid - 1;
                    }
                }
                shown = lo == 0 ? "…" : text[..lo].TrimEnd() + "…";
            }
            _trimmed[trimKey] = shown;
        }
        return Get(engine, shown, fontSize, resolvedWeight, tabular);
    }
}

/// <summary>
/// High-craft vector &amp; typography renderer for <see cref="AgentLoop"/> painting the header status indicator
/// and the entire responsive stage (ring, chevrons, gradient comet trail, active pulsing node halos, pins,
/// station labels with shimmer, center model + rolling loop counter, spring-dropping tool call &amp; check chips,
/// divider, and context stack with counting tokens) onto <see cref="DrawingSurface"/> with zero DOM rebuilds.
/// </summary>
internal sealed class AgentLoopPainter
{
    private static readonly float[] s_placeholderDash = [4f, 3f];
    private static readonly Stroke s_trackStroke = new(1.5f);
    private static readonly Stroke s_chevronStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_pinStroke = new(1f);
    private static readonly Stroke s_headCutoutStroke = new(2.5f);
    private static readonly Stroke s_borderStroke = new(1f);
    private static readonly Stroke s_dashedStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, s_placeholderDash);
    private static readonly Stroke s_spinnerStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_spinnerTrackStroke = new(1.5f);
    private static readonly Stroke s_cometStroke3 = new(3f, StrokeCap.Round);
    private static readonly Stroke s_cometStroke6 = new(6f, StrokeCap.Round);

    private readonly AgentLoopTextCache _text = new();
    private readonly record struct IconKey(SvgDocument Doc, Color Color, int SizeTenths);
    private readonly Dictionary<IconKey, DisplayList> _iconCache = new(32);

    private AgentLoopLabels? _cachedLoopCounterLabels;
    private int _cachedLoopCounterNum = -1;
    private string _cachedLoopCurNum = "";
    private string _cachedLoopPrefix = "";
    private string _cachedLoopSuffix = "";
    private int _cachedPrevLoopNum = -1;
    private string _cachedPrevLoopStr = "";

    private AgentLoopGeometry? _cachedGeometry;
    private double _geomRingWidth = -1;
    private double _geomActNatW = -1;
    private double _geomVerifyNatW = -1;

    private long _cachedContextTokInt = long.MinValue;
    private AgentLoopLabels? _cachedContextTokLabels;
    private string _cachedContextTokStr = "";
    private readonly Dictionary<long, string> _blockTokStrings = new(16);
    private AgentLoopLabels? _blockTokLabels;

    private VectorPath? _cachedChevrons;
    private double _chevronRadius = -1;
    private double _chevronLowerAngle = -1;
    private Point _chevronCenter;

    private void DrawIconCached(DrawingContext dc, SvgDocument doc, Rect rect, Color color)
    {
        if (color.A <= 0f || rect.Width <= 0.5f || rect.Height <= 0.5f) return;
        int sizeTenths = (int)MathF.Round(rect.Width * 10f);
        var key = new IconKey(doc, color, sizeTenths);
        if (!_iconCache.TryGetValue(key, out var list))
        {
            if (_iconCache.Count > 128) _iconCache.Clear();
            list = doc.ToDisplayList(
                new Rect(0f, 0f, rect.Width, rect.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _iconCache[key] = list;
        }
        dc.Save();
        dc.Translate(rect.X, rect.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public AgentLoopGeometry? LastGeometry { get; private set; }
    public AgentLoopArrangement LastArrangement { get; private set; }
    public double LastRequiredHeight { get; private set; }
    public Rect[] LastStationHitBoxes { get; } = new Rect[3];

    public void PaintStatus(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        AgentLoopStageVisualState visual,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        double wall,
        bool animate)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        double swap = Math.Clamp(visual.StatusSwap.Value(wall), 0, 1);
        if (swap < 0.999 && visual.PrevStatusPhase != visual.CurrentStatusPhase)
        {
            PaintSingleStatus(dc, bounds, textEngine, visual.PrevStatusPhase, labels, tokens, wall, animate, (float)(1.0 - swap));
            PaintSingleStatus(dc, bounds, textEngine, visual.CurrentStatusPhase, labels, tokens, wall, animate, (float)swap);
        }
        else
        {
            PaintSingleStatus(dc, bounds, textEngine, visual.CurrentStatusPhase, labels, tokens, wall, animate, 1f);
        }
    }

    private void PaintSingleStatus(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        AgentLoopPhase phase,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        double wall,
        bool animate,
        float opacity)
    {
        if (opacity <= 0.01f) return;

        (string text, SvgDocument? icon, Color toneColor, bool busy) = phase switch
        {
            AgentLoopPhase.Running => (labels.Running, (SvgDocument?)null, tokens.Series1, true),
            AgentLoopPhase.Paused => (labels.Paused, ArcIcons.Pause, tokens.TextMuted, false),
            AgentLoopPhase.Done => (labels.Done, ArcIcons.CircleCheck, tokens.Success, false),
            AgentLoopPhase.Stopped => (labels.Stopped, AgentLoopIcons.CircleStop, tokens.Warning, false),
            _ => (labels.Ready, AgentLoopIcons.CircleDashed, tokens.TextMuted, false),
        };

        var labelLayout = _text.Get(textEngine, text, 14f, FontWeight.Normal);
        const float iconSize = 16f;
        const float gap = 6f;
        float totalW = iconSize + gap + labelLayout.Width;
        float startX = bounds.Right - totalW;
        float cy = bounds.Center.Y;

        bool pushed = opacity < 0.995f;
        if (pushed)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, bounds.Inflate(4f)));
        }

        var iconRect = new Rect(startX, cy - iconSize * 0.5f, iconSize, iconSize);
        if (busy)
        {
            DrawSpinner(dc, iconRect.Center, 6.2f, toneColor, wall, animate);
        }
        else if (icon is not null)
        {
            DrawIconCached(dc, icon, iconRect, toneColor);
        }

        var textPos = new Point(startX + iconSize + gap, cy - labelLayout.Height * 0.5f);
        if (busy && animate)
        {
            PaintShimmerText(dc, labelLayout, textPos, tokens.TextSecondary, tokens.Foreground, wall);
        }
        else
        {
            labelLayout.Paint(dc, textPos, new Paint(tokens.TextSecondary));
        }

        if (pushed)
        {
            dc.PopLayer();
        }
    }

    public double PaintStage(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        AgentLoopScene scene,
        AgentLoopStageVisualState visual,
        AgentLoopTimeline timeline,
        IReadOnlyList<AgentLoopIteration> run,
        AgentLoopModel? model,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        double storyTime,
        double wall,
        bool animate)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f) return bounds.Height;

        double width = bounds.Width;
        var arrangement = AgentLoopGeometry.ArrangementFor(width);
        double ringWidth = AgentLoopGeometry.RingColumnWidth(width);
        bool compact = AgentLoopGeometry.IsCompactColumn(ringWidth);

        double actNatW = MeasureStationNaturalWidth(textEngine, labels.Act, compact);
        double verifyNatW = MeasureStationNaturalWidth(textEngine, labels.Verify, compact);
        AgentLoopGeometry geometry;
        if (_cachedGeometry is not null
            && Math.Abs(_geomRingWidth - ringWidth) < 0.01
            && Math.Abs(_geomActNatW - actNatW) < 0.01
            && Math.Abs(_geomVerifyNatW - verifyNatW) < 0.01)
        {
            geometry = _cachedGeometry;
        }
        else
        {
            _geomRingWidth = ringWidth;
            _geomActNatW = actNatW;
            _geomVerifyNatW = verifyNatW;
            geometry = _cachedGeometry = AgentLoopGeometry.Solve(ringWidth, actNatW, verifyNatW);
        }

        int slots = Math.Max(1, run.Count);
        int rows = AgentLoopGeometry.ContextRows(slots, arrangement);
        double contextHeight = AgentLoopGeometry.ContextHeight(rows);
        double requiredHeight = arrangement == AgentLoopArrangement.Wide
            ? Math.Max(geometry.ColumnHeight, contextHeight)
            : geometry.ColumnHeight + AgentLoopGeometry.StackGap + 1.0 + AgentLoopGeometry.StackInset + contextHeight;

        LastGeometry = geometry;
        LastArrangement = arrangement;
        LastRequiredHeight = requiredHeight;

        // OKLab-mixed semantic border inks matching TKCode.Arc AgentLoopInk
        Color border = tokens.Border;
        Color accent = tokens.Series1;
        Color danger = tokens.Danger;
        Color chipActiveBorder = Oklch.MixOklab(border, accent, 0.40);
        Color chipErrorBorder = Oklch.MixOklab(border, danger, 0.35);
        Color blockFreshBorder = Oklch.MixOklab(border, accent, 0.45);

        dc.Save();
        dc.Translate(bounds.X, bounds.Y);

        // 1. Ring layer: pins, track, direction chevrons, done ring, luminous comet trail, 3 nodes, orbiting head
        PaintRingLayer(dc, geometry, timeline, visual, tokens, storyTime, wall, animate);

        // 2. Station labels beside their nodes (with calm shimmer when active)
        PaintStationLabels(dc, textEngine, geometry, scene, visual, labels, tokens, wall, animate);

        // 3. Center of ring: model mark, model name, Ready / rolling Loop counter / Done / Stopped
        PaintCenter(dc, textEngine, geometry, scene, visual, model, labels, tokens, run.Count, wall);

        // 4. Lanes (Checks & Calls, or merged compact lane) with placeholders & spring-dropping chips
        PaintLanes(dc, textEngine, geometry, visual, labels, tokens, border, chipActiveBorder, chipErrorBorder, wall, animate);

        // 5. Divider & Context stack (heading, live counting tokens, placeholder & spring-dropping blocks)
        PaintContextSection(
            dc,
            textEngine,
            width,
            requiredHeight,
            geometry,
            arrangement,
            visual,
            slots,
            rows,
            labels,
            tokens,
            border,
            blockFreshBorder,
            wall);

        // 6. Interactive hover station inspection pill (only visible when hovering a station node/label)
        PaintHoverInspector(dc, textEngine, geometry, scene, visual, run, labels, tokens, wall);

        dc.Restore();
        return requiredHeight;
    }

    public double MeasureStageHeight(TextEngine? textEngine, double contentWidth, int slotCount, AgentLoopLabels labels)
    {
        var arrangement = AgentLoopGeometry.ArrangementFor(contentWidth);
        double ringWidth = AgentLoopGeometry.RingColumnWidth(contentWidth);
        bool compact = AgentLoopGeometry.IsCompactColumn(ringWidth);
        double actNatW = textEngine is not null ? MeasureStationNaturalWidth(textEngine, labels.Act, compact) : ApproximateStationWidth(labels.Act, compact);
        double verifyNatW = textEngine is not null ? MeasureStationNaturalWidth(textEngine, labels.Verify, compact) : ApproximateStationWidth(labels.Verify, compact);
        return AgentLoopGeometry.StageHeight(contentWidth, slotCount, actNatW, verifyNatW);
    }

    private double MeasureStationNaturalWidth(TextEngine engine, string text, bool compact)
    {
        float size = compact ? 12f : 14f;
        var layout = _text.Get(engine, text, size, FontWeight.Normal);
        return Math.Ceiling(layout.Width * 10.0) / 10.0 + (compact ? 0.0 : 20.0);
    }

    private static double ApproximateStationWidth(string text, bool compact)
    {
        double charW = compact ? 6.6 : 7.6;
        return Math.Ceiling(text.Length * charW) + (compact ? 0.0 : 20.0);
    }

    private void PaintRingLayer(
        DrawingContext dc,
        AgentLoopGeometry geometry,
        AgentLoopTimeline timeline,
        AgentLoopStageVisualState visual,
        ArcDesignTokens tokens,
        double storyTime,
        double wall,
        bool animate)
    {
        Color accent = tokens.Series1;
        Color surface = tokens.Surface;
        Color track = tokens.BorderStrong;
        Color chevron = tokens.TextMuted;
        Color pinBase = tokens.Border;

        // Pins under Take action & Verify
        for (int i = 0; i < 2; i++)
        {
            var station = i == 0 ? AgentLoopStation.Act : AgentLoopStation.Verify;
            if (geometry.IsCompact && visual.CompactPinStation is { } only && only != station)
            {
                continue;
            }
            var (from, to) = geometry.PinOf(station);
            dc.DrawLine(from, to, pinBase, s_pinStroke);

            ref var pin = ref visual.Pins[i];
            if (!pin.Has || (geometry.IsCompact && visual.CompactPinStation is null))
            {
                continue;
            }
            double drawn = Math.Clamp(pin.Draw.Value(wall), 0, 1);
            double alpha = Math.Clamp(pin.Presence.Value(wall), 0, 1) * Math.Clamp(pin.Lit.Value(wall), 0, 1);
            if (drawn <= 0.001 || alpha <= 0.001)
            {
                continue;
            }
            var liveTo = new Point(from.X, (float)(from.Y + (to.Y - from.Y) * drawn));
            dc.DrawLine(from, liveTo, ArcSpecialParts.WithAlpha(accent, (float)alpha), s_pinStroke);
        }

        // Base ring track
        float cx = geometry.Center.X;
        float cy = geometry.Center.Y;
        float r = (float)geometry.Radius;
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, track, s_trackStroke);

        // Direction chevrons halfway along each arc
        EnsureChevrons(geometry);
        if (_cachedChevrons is not null)
        {
            dc.StrokePath(_cachedChevrons, chevron, s_chevronStroke);
        }

        // Done line: whole ring drawn clockwise from 12 o'clock
        double doneAlpha = Math.Clamp(visual.DoneAlpha.Value(wall), 0, 1);
        double done = Math.Clamp(visual.DoneProgress.Value(wall), 0, 1);
        if (doneAlpha > 0.001 && done > 0.001)
        {
            Color doneCol = ArcSpecialParts.WithAlpha(accent, (float)doneAlpha);
            if (done >= 0.999)
            {
                ArcSpecialParts.StrokeCircle(dc, cx, cy, r, doneCol, s_trackStroke);
            }
            else
            {
                DrawClockArc(dc, cx, cy, r, 0.0, 360.0 * done, 72, doneCol, s_trackStroke);
            }
        }

        // Head & gradient comet trail
        double headAlpha = Math.Clamp(visual.HeadOpacity.Value(wall), 0, 1);
        var (headAngle, tailAngle) = ResolveHeadAngles(geometry, timeline, storyTime, animate);
        Point headPoint = AgentLoopGeometry.OnCircle(geometry.Center, geometry.Radius, headAngle);

        if (headAlpha > 0.001 && headAngle - tailAngle > 0.2)
        {
            double sweep = headAngle - tailAngle;
            const int segments = 18;
            for (int s = 0; s < segments; s++)
            {
                double f0 = s / (double)segments;
                double f1 = (s + 1) / (double)segments;
                double a0 = tailAngle + sweep * f0;
                double segSweep = sweep / segments;
                // Slight overlap (0.4 deg) prevents hairline seams between round segments
                double overlapSweep = segSweep + (s < segments - 1 ? 0.35 : 0.0);
                double fMid = (f0 + f1) * 0.5;
                float segAlpha = (float)(0.70 * fMid * headAlpha);
                if (tokens.IsDark && segAlpha > 0.02f)
                {
                    DrawClockArc(dc, cx, cy, r, a0, overlapSweep, 6, ArcSpecialParts.WithAlpha(accent, segAlpha * 0.22f), s_cometStroke6);
                }
                DrawClockArc(dc, cx, cy, r, a0, overlapSweep, 6, ArcSpecialParts.WithAlpha(accent, segAlpha), s_cometStroke3);
            }
        }

        // Three station nodes: idle (surface fill, border-strong stroke), visited (accent outline), active (accent fill + settling halo)
        for (int i = 0; i < 3; i++)
        {
            var station = (AgentLoopStation)i;
            Point at = geometry.NodeOf(station);
            double active = Math.Clamp(visual.NodeActive[i].Value(wall), 0, 1);
            double visited = Math.Clamp(visual.NodeVisited[i].Value(wall), 0, 1);
            double hover = Math.Clamp(visual.HoverAmount[i].Value(wall), 0, 1);

            if (hover > 0.01)
            {
                ArcSpecialParts.DrawCircle(dc, at.X, at.Y, 12.5f, ArcSpecialParts.WithAlpha(accent, (float)(0.10 * hover)));
                ArcSpecialParts.StrokeCircle(dc, at.X, at.Y, 12.5f, ArcSpecialParts.WithAlpha(accent, (float)(0.28 * hover)), s_pinStroke);
            }

            // Base idle node
            ArcSpecialParts.DrawCircle(dc, at.X, at.Y, 5f, surface);
            ArcSpecialParts.StrokeCircle(dc, at.X, at.Y, 5f, track, s_trackStroke);

            // Visited accent outline
            if (visited > 0.001)
            {
                ArcSpecialParts.DrawCircle(dc, at.X, at.Y, 5f, ArcSpecialParts.WithAlpha(surface, (float)visited));
                ArcSpecialParts.StrokeCircle(dc, at.X, at.Y, 5f, ArcSpecialParts.WithAlpha(accent, (float)visited), s_trackStroke);
            }

            // Active accent fill + settling halo ring (radius 10.5 * (0.6 + 0.4 * active) at 0.30 * active opacity)
            if (active > 0.001)
            {
                Color aCol = ArcSpecialParts.WithAlpha(accent, (float)active);
                ArcSpecialParts.DrawCircle(dc, at.X, at.Y, 5f, aCol);
                ArcSpecialParts.StrokeCircle(dc, at.X, at.Y, 5f, aCol, s_trackStroke);

                float pulse = animate ? 1f + 0.04f * MathF.Sin((float)(wall * 3.8)) : 1f;
                float haloR = (float)(10.5 * (0.6 + 0.4 * active)) * pulse;
                ArcSpecialParts.StrokeCircle(dc, at.X, at.Y, haloR, ArcSpecialParts.WithAlpha(accent, (float)(0.30 * active)), s_trackStroke);
            }
        }

        // Orbiting luminous head: 5px accent fill + 2.5px surface cutout ring
        if (headAlpha > 0.001)
        {
            if (tokens.IsDark)
            {
                var headGlow = new RadialGradientBrush(
                    headPoint,
                    12f,
                    [
                        new GradientStop(0f, ArcSpecialParts.WithAlpha(accent, (float)(0.42 * headAlpha))),
                        new GradientStop(1f, ArcSpecialParts.WithAlpha(accent, 0f)),
                    ]);
                ArcSpecialParts.DrawCircle(dc, headPoint.X, headPoint.Y, 12f, new Paint(headGlow));
            }
            ArcSpecialParts.StrokeCircle(dc, headPoint.X, headPoint.Y, 5.2f, ArcSpecialParts.WithAlpha(surface, (float)headAlpha), s_headCutoutStroke);
            ArcSpecialParts.DrawCircle(dc, headPoint.X, headPoint.Y, 4.8f, ArcSpecialParts.WithAlpha(accent, (float)headAlpha));
        }
    }

    private static (double Head, double Tail) ResolveHeadAngles(
        AgentLoopGeometry geometry,
        AgentLoopTimeline timeline,
        double storyTime,
        bool travel)
    {
        var pose = timeline.HeadAt(storyTime);
        double from = geometry.AngleOf(pose.From);
        if (!pose.IsTravelling || !travel)
        {
            return (from, from);
        }
        double to = geometry.AngleOf(pose.To);
        if (to <= from) to += 360.0;
        double sweep = to - from;
        double head = from + sweep * AgentLoopTimeline.EaseInOutCubic(pose.Progress);
        double tail = head - AgentLoopTimeline.TrailGap(sweep, pose.Progress);
        return (head, tail);
    }

    private void EnsureChevrons(AgentLoopGeometry geometry)
    {
        if (_cachedChevrons is not null
            && Math.Abs(_chevronRadius - geometry.Radius) < 0.01
            && Math.Abs(_chevronLowerAngle - geometry.LowerAngle) < 0.01
            && Math.Abs(_chevronCenter.X - geometry.Center.X) < 0.01
            && Math.Abs(_chevronCenter.Y - geometry.Center.Y) < 0.01)
        {
            return;
        }
        _chevronRadius = geometry.Radius;
        _chevronLowerAngle = geometry.LowerAngle;
        _chevronCenter = geometry.Center;

        var pb = new PathBuilder();
        var (a, b, c) = geometry.ChevronAngles;
        ReadOnlySpan<double> angles = [a, b, c];
        for (int i = 0; i < angles.Length; i++)
        {
            double angle = angles[i];
            Point at = AgentLoopGeometry.OnCircle(geometry.Center, geometry.Radius, angle);
            double rad = angle * Math.PI / 180.0;
            double cos = Math.Cos(rad);
            double sin = Math.Sin(rad);
            float Rx(double x, double y) => (float)(at.X + x * cos - y * sin);
            float Ry(double x, double y) => (float)(at.Y + x * sin + y * cos);

            pb.MoveTo(Rx(-2.25, -4.0), Ry(-2.25, -4.0));
            pb.LineTo(Rx(2.25, 0.0), Ry(2.25, 0.0));
            pb.LineTo(Rx(-2.25, 4.0), Ry(-2.25, 4.0));
        }
        _cachedChevrons = pb.ToPath();
    }

    private static void DrawClockArc(DrawingContext dc, float cx, float cy, float radius, double startDeg, double sweepDeg, int maxSegments, Color color, Stroke stroke)
    {
        int steps = Math.Max(4, (int)Math.Ceiling(Math.Abs(sweepDeg) / 360.0 * maxSegments));
        Span<Point> pts = stackalloc Point[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double deg = startDeg + sweepDeg * (i / (double)steps);
            double rad = deg * Math.PI / 180.0;
            pts[i] = new Point(cx + (float)(radius * Math.Sin(rad)), cy - (float)(radius * Math.Cos(rad)));
        }
        dc.DrawPolyline(pts, new Paint(color), stroke);
    }

    private void PaintStationLabels(
        DrawingContext dc,
        TextEngine textEngine,
        AgentLoopGeometry geometry,
        AgentLoopScene scene,
        AgentLoopStageVisualState visual,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        double wall,
        bool animate)
    {
        bool compact = geometry.IsCompact;
        float fontSize = compact ? 12f : 14f;
        float lineHeight = compact ? 16.8f : 20f;
        float iconPart = compact ? 0f : 20f; // 14px icon + 6px gap

        PaintStationLabel(dc, textEngine, geometry, AgentLoopStation.Gather, labels.Gather, ArcIcons.Layers, iconAfter: false,
            geometry.Width, fontSize, lineHeight, iconPart, scene, visual, tokens, wall, animate);

        PaintStationLabel(dc, textEngine, geometry, AgentLoopStation.Act, labels.Act, ArcIcons.Wrench, iconAfter: false,
            geometry.LabelRoom(AgentLoopStation.Act), fontSize, lineHeight, iconPart, scene, visual, tokens, wall, animate);

        PaintStationLabel(dc, textEngine, geometry, AgentLoopStation.Verify, labels.Verify, ArcIcons.ListChecks, iconAfter: true,
            geometry.LabelRoom(AgentLoopStation.Verify), fontSize, lineHeight, iconPart, scene, visual, tokens, wall, animate);
    }

    private void PaintStationLabel(
        DrawingContext dc,
        TextEngine textEngine,
        AgentLoopGeometry geometry,
        AgentLoopStation station,
        string name,
        SvgDocument icon,
        bool iconAfter,
        double maxTotalWidth,
        float fontSize,
        float lineHeight,
        float iconPart,
        AgentLoopScene scene,
        AgentLoopStageVisualState visual,
        ArcDesignTokens tokens,
        double wall,
        bool animate)
    {
        int idx = (int)station;
        double active = Math.Clamp(visual.NodeActive[idx].Value(wall), 0, 1);
        double visited = Math.Clamp(visual.NodeVisited[idx].Value(wall), 0, 1);
        double hover = Math.Clamp(visual.HoverAmount[idx].Value(wall), 0, 1);

        Color textColor = BlendStationColor(tokens.TextMuted, tokens.TextSecondary, tokens.Foreground, visited, Math.Max(active, hover * 0.7));
        Color iconColor = BlendStationColor(tokens.TextMuted, tokens.TextSecondary, tokens.Series1, visited, Math.Max(active, hover * 0.85));

        double textRoom = Math.Max(0, maxTotalWidth - iconPart);
        var layout = _text.GetTrimmed(textEngine, name, fontSize, textRoom, FontWeight.Normal);
        float totalW = MathF.Min((float)maxTotalWidth, iconPart + layout.Width);

        Point node = geometry.NodeOf(station);
        float x;
        float y;
        if (station == AgentLoopStation.Gather)
        {
            x = node.X - totalW * 0.5f;
            y = node.Y - (float)geometry.LabelGap - lineHeight;
        }
        else if (station == AgentLoopStation.Act)
        {
            x = node.X + (float)geometry.LabelGap;
            y = node.Y - lineHeight * 0.5f;
        }
        else
        {
            x = node.X - (float)geometry.LabelGap - totalW;
            y = node.Y - lineHeight * 0.5f;
        }

        // Record generous hit box covering both the station node and its label for hover inspection
        var nodeBox = new Rect(node.X - 15f, node.Y - 15f, 30f, 30f);
        var labelBox = new Rect(x - 4f, y - 3f, totalW + 8f, lineHeight + 6f);
        LastStationHitBoxes[idx] = Union(nodeBox, labelBox);

        float textTop = y + (lineHeight - layout.Height) * 0.5f;
        float iconTop = y + (lineHeight - 14f) * 0.5f;
        float textX = (!geometry.IsCompact && !iconAfter) ? x + iconPart : x;

        if (!geometry.IsCompact)
        {
            float iconX = iconAfter ? x + totalW - 14f : x;
            DrawIconCached(dc, icon, new Rect(iconX, iconTop, 14f, 14f), iconColor);
        }

        bool isActiveNow = scene[station] == AgentLoopNodeState.Active;
        if (isActiveNow && animate)
        {
            PaintShimmerText(dc, layout, new Point(textX, textTop), tokens.TextSecondary, tokens.Foreground, wall);
        }
        else
        {
            layout.Paint(dc, new Point(textX, textTop), new Paint(textColor));
        }
    }

    private void PaintCenter(
        DrawingContext dc,
        TextEngine textEngine,
        AgentLoopGeometry geometry,
        AgentLoopScene scene,
        AgentLoopStageVisualState visual,
        AgentLoopModel? model,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        int loopCount,
        double wall)
    {
        bool compact = geometry.IsCompact;
        float markSize = compact ? 20f : 22f;
        float markRow = compact ? 26f : 28f;
        float nameSize = compact ? 12f : 14f;
        float nameLineH = compact ? 16.8f : 19.6f;
        const float subLineH = 16.8f;
        double maxNameW = Math.Max(40, 2 * geometry.Radius - 28);

        bool hasModel = model is not null && !string.IsNullOrEmpty(model.Name);
        float totalH = hasModel ? markRow + 2f + nameLineH + 2f + subLineH : subLineH;
        float topY = geometry.Center.Y - totalH * 0.5f;
        float cx = geometry.Center.X;
        float y = topY;

        if (hasModel)
        {
            var markDoc = model!.Mark ?? ArcIcons.Sparkles;
            Color markColor = model.MarkColor ?? tokens.Series1;
            var markRect = new Rect(cx - markSize * 0.5f, y + (markRow - markSize) * 0.5f, markSize, markSize);
            DrawIconCached(dc, markDoc, markRect, markColor);
            y += markRow + 2f;

            var nameLayout = _text.GetTrimmed(textEngine, model.Name, nameSize, maxNameW, FontWeight.Medium);
            nameLayout.Paint(dc, new Point(cx - nameLayout.Width * 0.5f, y + (nameLineH - nameLayout.Height) * 0.5f), new Paint(tokens.Foreground));
            y += nameLineH + 2f;
        }

        double swap = Math.Clamp(visual.CenterSwap.Value(wall), 0, 1);
        var lineRect = new Rect(cx - (float)geometry.Radius + 10f, y, (float)(geometry.Radius * 2.0 - 20.0), subLineH);

        if (swap < 0.995 && visual.PrevCenterKind != visual.CurrentCenterKind)
        {
            PaintCenterLineKind(dc, textEngine, lineRect, visual.PrevCenterKind, visual, labels, tokens, loopCount, compact, wall, (float)(1.0 - swap));
            PaintCenterLineKind(dc, textEngine, lineRect, visual.CurrentCenterKind, visual, labels, tokens, loopCount, compact, wall, (float)swap);
        }
        else
        {
            PaintCenterLineKind(dc, textEngine, lineRect, visual.CurrentCenterKind, visual, labels, tokens, loopCount, compact, wall, 1f);
        }
    }

    private void PaintCenterLineKind(
        DrawingContext dc,
        TextEngine textEngine,
        Rect lineRect,
        string kind,
        AgentLoopStageVisualState visual,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        int loopCount,
        bool compact,
        double wall,
        float opacity)
    {
        if (opacity <= 0.01f) return;

        bool pushed = opacity < 0.995f;
        if (pushed)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, lineRect.Inflate(4f)));
        }

        float cx = lineRect.Center.X;
        float cy = lineRect.Center.Y;

        if (kind == "done" || kind == "stopped")
        {
            bool stopped = kind == "stopped";
            string text = stopped
                ? (compact ? labels.StoppedAfterShort(loopCount) : labels.StoppedAfter(loopCount))
                : (compact ? labels.DoneInShort(loopCount) : labels.DoneIn(loopCount));
            var layout = _text.Get(textEngine, text, 12f, FontWeight.Normal);
            const float iconSize = 14f;
            const float gap = 4f;
            float totalW = iconSize + gap + layout.Width;
            float sx = cx - totalW * 0.5f;
            var iconDoc = stopped ? AgentLoopIcons.CircleStop : ArcIcons.CircleCheck;
            Color iconCol = stopped ? tokens.Warning : tokens.Success;
            DrawIconCached(dc, iconDoc, new Rect(sx, cy - iconSize * 0.5f, iconSize, iconSize), iconCol);
            layout.Paint(dc, new Point(sx + iconSize + gap, cy - layout.Height * 0.5f), new Paint(tokens.TextMuted));
        }
        else if (kind == "counter" && visual.CurrentLoopNumber > 0)
        {
            if (_cachedLoopCounterNum != visual.CurrentLoopNumber || !ReferenceEquals(_cachedLoopCounterLabels, labels))
            {
                _cachedLoopCounterLabels = labels;
                _cachedLoopCounterNum = visual.CurrentLoopNumber;
                string formatted = labels.LoopCounter(visual.CurrentLoopNumber);
                string curNumStr = visual.CurrentLoopNumber.ToString(CultureInfo.InvariantCulture);
                int at = formatted.IndexOf(curNumStr, StringComparison.Ordinal);
                _cachedLoopCurNum = curNumStr;
                _cachedLoopPrefix = at >= 0 ? formatted[..at] : formatted + " ";
                _cachedLoopSuffix = at >= 0 ? formatted[(at + curNumStr.Length)..] : string.Empty;
            }
            string curNum = _cachedLoopCurNum;
            string prefix = _cachedLoopPrefix;
            string suffix = _cachedLoopSuffix;

            var prefixLayout = prefix.Length > 0 ? _text.Get(textEngine, prefix, 12f) : null;
            float prefixAdvance = 0f;
            if (prefixLayout is not null)
            {
                prefixAdvance = prefixLayout.Width;
                if (prefix.EndsWith(' '))
                {
                    float spaceW = MathF.Max(3.2f, _text.Get(textEngine, "a a", 12f).Width - _text.Get(textEngine, "aa", 12f).Width);
                    float trimmedW = _text.Get(textEngine, prefix.TrimEnd(), 12f).Width;
                    prefixAdvance = MathF.Max(prefixAdvance, trimmedW + spaceW);
                }
            }
            var numLayout = _text.Get(textEngine, curNum, 12f, FontWeight.Normal, tabular: true);
            var suffixLayout = suffix.Length > 0 ? _text.Get(textEngine, suffix, 12f) : null;
            float suffixOffset = 0f;
            if (suffixLayout is not null && suffix.StartsWith(' '))
            {
                float spaceW = MathF.Max(3.2f, _text.Get(textEngine, "a a", 12f).Width - _text.Get(textEngine, "aa", 12f).Width);
                suffixOffset = spaceW;
                suffixLayout = _text.Get(textEngine, suffix.TrimStart(), 12f);
            }

            float totalW = prefixAdvance + numLayout.Width + suffixOffset + (suffixLayout?.Width ?? 0f);
            float sx = cx - totalW * 0.5f;

            if (prefixLayout is not null)
            {
                prefixLayout.Paint(dc, new Point(sx, cy - prefixLayout.Height * 0.5f), new Paint(tokens.TextMuted));
                sx += prefixAdvance;
            }

            // Rolling loop digit (Roll mode upward)
            double roll = Math.Clamp(visual.LoopRoll.Value(wall), 0, 1);
            if (roll < 0.995 && visual.PrevLoopNumber > 0 && visual.PrevLoopNumber != visual.CurrentLoopNumber)
            {
                if (_cachedPrevLoopNum != visual.PrevLoopNumber)
                {
                    _cachedPrevLoopNum = visual.PrevLoopNumber;
                    _cachedPrevLoopStr = visual.PrevLoopNumber.ToString(CultureInfo.InvariantCulture);
                }
                var prevNumLayout = _text.Get(textEngine, _cachedPrevLoopStr, 12f, FontWeight.Normal, tabular: true);
                dc.Save();
                dc.ClipRect(new Rect(sx - 2f, lineRect.Top, MathF.Max(numLayout.Width, prevNumLayout.Width) + 4f, lineRect.Height));
                float prevY = cy - prevNumLayout.Height * 0.5f - (float)(12.0 * roll);
                float nextY = cy - numLayout.Height * 0.5f + (float)(12.0 * (1.0 - roll));
                prevNumLayout.Paint(dc, new Point(sx, prevY), new Paint(ArcSpecialParts.WithAlpha(tokens.TextMuted, (float)(1.0 - roll))));
                numLayout.Paint(dc, new Point(sx, nextY), new Paint(ArcSpecialParts.WithAlpha(tokens.TextMuted, (float)roll)));
                dc.Restore();
            }
            else
            {
                numLayout.Paint(dc, new Point(sx, cy - numLayout.Height * 0.5f), new Paint(tokens.TextMuted));
            }
            sx += numLayout.Width + suffixOffset;

            if (suffixLayout is not null)
            {
                suffixLayout.Paint(dc, new Point(sx, cy - suffixLayout.Height * 0.5f), new Paint(tokens.TextMuted));
            }
        }
        else
        {
            var layout = _text.Get(textEngine, labels.Ready, 12f);
            layout.Paint(dc, new Point(cx - layout.Width * 0.5f, cy - layout.Height * 0.5f), new Paint(tokens.TextMuted));
        }

        if (pushed)
        {
            dc.PopLayer();
        }
    }

    private void PaintLanes(
        DrawingContext dc,
        TextEngine textEngine,
        AgentLoopGeometry geometry,
        AgentLoopStageVisualState visual,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        Color border,
        Color chipActiveBorder,
        Color chipErrorBorder,
        double wall,
        bool animate)
    {
        var (checksRect, callsRect) = geometry.Lanes;
        if (geometry.IsCompact)
        {
            var pinStation = visual.CompactPinStation ?? AgentLoopStation.Verify;
            float originX = geometry.NodeOf(pinStation).X - checksRect.X;
            PaintLane(dc, textEngine, checksRect, originX, visual.CompactLane, labels.LanePlaceholder, labels, tokens, border, chipActiveBorder, chipErrorBorder, wall, animate);
        }
        else
        {
            float checkOriginX = geometry.NodeOf(AgentLoopStation.Verify).X - checksRect.X;
            float callOriginX = geometry.NodeOf(AgentLoopStation.Act).X - callsRect.X;
            PaintLane(dc, textEngine, checksRect, checkOriginX, visual.CheckLane, labels.ChecksPlaceholder, labels, tokens, border, chipActiveBorder, chipErrorBorder, wall, animate);
            PaintLane(dc, textEngine, callsRect, callOriginX, visual.CallLane, labels.CallsPlaceholder, labels, tokens, border, chipActiveBorder, chipErrorBorder, wall, animate);
        }
    }

    private void PaintLane(
        DrawingContext dc,
        TextEngine textEngine,
        Rect rect,
        float originX,
        AgentLoopLaneVisual lane,
        string placeholderText,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        Color border,
        Color chipActiveBorder,
        Color chipErrorBorder,
        double wall,
        bool animate)
    {
        double phAlpha = Math.Clamp(lane.Placeholder.Value(wall), 0, 1);
        if (phAlpha > 0.005)
        {
            PaintPlaceholder(dc, textEngine, rect, placeholderText, tokens, (float)phAlpha);
        }

        for (int i = 0; i < lane.Chips.Count; i++)
        {
            PaintChip(dc, textEngine, rect, originX, lane.Chips[i], labels, tokens, border, chipActiveBorder, chipErrorBorder, wall, animate);
        }
    }

    private void PaintPlaceholder(
        DrawingContext dc,
        TextEngine textEngine,
        Rect rect,
        string text,
        ArcDesignTokens tokens,
        float opacity)
    {
        if (opacity <= 0.005f || rect.Width <= 4f || rect.Height <= 4f) return;

        var strokeRect = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f));
        Color dashColor = ArcSpecialParts.WithAlpha(tokens.BorderStrong, tokens.BorderStrong.A * opacity);
        dc.StrokeRoundRect(new RoundRect(strokeRect, 13.5f), dashColor, s_dashedStroke);

        float maxTextW = MathF.Max(20f, rect.Width - 28f);
        var layout = _text.GetTrimmed(textEngine, text, 12f, maxTextW);
        Color txtColor = ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity);
        layout.Paint(dc, new Point(rect.Center.X - layout.Width * 0.5f, rect.Center.Y - layout.Height * 0.5f), new Paint(txtColor));
    }

    private void PaintChip(
        DrawingContext dc,
        TextEngine textEngine,
        Rect rect,
        float originX,
        AgentLoopChipVisual chip,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        Color border,
        Color chipActiveBorder,
        Color chipErrorBorder,
        double wall,
        bool animate)
    {
        double enter = chip.Enter.Value(wall);
        double exit = Math.Clamp(chip.Exit.Value(wall), 0, 1);
        double lookOp = Math.Clamp(chip.LookOpacity.Value(wall), 0, 1);
        float opacity = (float)(Math.Clamp(enter, 0, 1) * exit * lookOp);
        if (opacity <= 0.005f) return;

        float dy = (float)(-6.0 * (1.0 - enter));
        float scale = (float)(0.98 + 0.02 * enter);
        var anchor = new Point(rect.X + Math.Clamp(originX, 0f, rect.Width), rect.Y);

        double activeMix = Math.Clamp(chip.ActiveBorder.Value(wall), 0, 1);
        double errorMix = Math.Clamp(chip.ErrorBorder.Value(wall), 0, 1);
        Color strokeCol = border;
        if (activeMix > 0.005) strokeCol = ArcSpecialParts.LerpColor(strokeCol, chipActiveBorder, (float)activeMix);
        if (errorMix > 0.005) strokeCol = ArcSpecialParts.LerpColor(strokeCol, chipErrorBorder, (float)errorMix);

        bool needLayer = opacity < 0.995f;
        if (needLayer)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, rect.Inflate(10f)));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(dy) > 0.01f || MathF.Abs(scale - 1f) > 0.0005f)
        {
            var m = Matrix3x2.CreateTranslation(-anchor.X, -anchor.Y)
                  * Matrix3x2.CreateScale(scale, scale)
                  * Matrix3x2.CreateTranslation(anchor.X, anchor.Y + dy);
            dc.Transform(m);
        }

        // Card fill & 1px border (radius 14)
        var cardShape = new RoundRect(rect, 14f);
        dc.FillRoundRect(cardShape, tokens.Surface);
        var strokeRect = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f));
        dc.StrokeRoundRect(new RoundRect(strokeRect, 13.5f), strokeCol, s_borderStroke);

        // Inner content (padding 12 horizontal, 8 vertical)
        float innerX = rect.X + 12f;
        float innerW = MathF.Max(24f, rect.Width - 24f);
        float row1H = 19.6f;
        float row2H = 16.8f;
        float contentTop = rect.Y + (rect.Height - (row1H + 1f + row2H)) * 0.5f;

        if (chip.State.Call is { } call)
        {
            // Row 1: 16px mark + 8px gap + action title + 8px gap + 16px status
            var markDoc = call.Mark ?? AgentLoopDefaults.CallMark;
            DrawIconCached(dc, markDoc, new Rect(innerX, contentTop + (row1H - 16f) * 0.5f, 16f, 16f), tokens.Foreground);

            float titleX = innerX + 24f;
            float titleMaxW = MathF.Max(16f, innerW - 24f - 24f);
            var titleLayout = _text.GetTrimmed(textEngine, call.Action, 14f, titleMaxW, FontWeight.Medium);
            titleLayout.Paint(dc, new Point(titleX, contentTop + (row1H - titleLayout.Height) * 0.5f), new Paint(tokens.Foreground));

            // Right-aligned status (spinner -> check or cross)
            var statusRect = new Rect(innerX + innerW - 16f, contentTop + (row1H - 16f) * 0.5f, 16f, 16f);
            double resBlend = Math.Clamp(chip.ResolveBlend.Value(wall), 0, 1);
            if (resBlend < 0.995)
            {
                float spinOp = (float)(1.0 - resBlend);
                DrawSpinner(dc, statusRect.Center, 5.8f, ArcSpecialParts.WithAlpha(tokens.TextMuted, spinOp), wall, animate);
            }
            if (resBlend > 0.005)
            {
                bool isErr = call.Status == AgentLoopCallStatus.Error;
                var resDoc = isErr ? ArcIcons.X : ArcIcons.Check;
                Color resCol = ArcSpecialParts.WithAlpha(isErr ? tokens.Danger : tokens.Success, (float)resBlend);
                DrawIconCached(dc, resDoc, statusRect, resCol);
            }

            // Row 2 (indented 24px): "Calling ..." shimmer -> result
            float row2Y = contentTop + row1H + 1f;
            float bodyMaxW = MathF.Max(16f, innerW - 24f);
            if (resBlend < 0.995)
            {
                var callingLayout = _text.GetTrimmed(textEngine, labels.Calling(call.Tool), 12f, bodyMaxW);
                var callingPos = new Point(titleX, row2Y + (row2H - callingLayout.Height) * 0.5f);
                float callingOp = (float)(1.0 - resBlend);
                if (animate && callingOp > 0.3f)
                {
                    PaintShimmerText(
                        dc,
                        callingLayout,
                        callingPos,
                        ArcSpecialParts.WithAlpha(tokens.TextSecondary, callingOp),
                        ArcSpecialParts.WithAlpha(tokens.Foreground, callingOp),
                        wall);
                }
                else
                {
                    callingLayout.Paint(dc, callingPos, new Paint(ArcSpecialParts.WithAlpha(tokens.TextSecondary, callingOp)));
                }
            }
            if (resBlend > 0.005)
            {
                var resLayout = _text.GetTrimmed(textEngine, call.Result, 12f, bodyMaxW);
                resLayout.Paint(
                    dc,
                    new Point(titleX, row2Y + (row2H - resLayout.Height) * 0.5f),
                    new Paint(ArcSpecialParts.WithAlpha(tokens.TextSecondary, (float)resBlend)));
            }
        }
        else if (chip.State.Check is { } check)
        {
            bool passed = check.Passed;
            var markDoc = passed ? ArcIcons.CircleCheck : ArcIcons.RotateCcw;
            Color markCol = passed ? tokens.Success : tokens.Warning;
            DrawIconCached(dc, markDoc, new Rect(innerX, contentTop + (row1H - 16f) * 0.5f, 16f, 16f), markCol);

            float titleX = innerX + 24f;
            float textMaxW = MathF.Max(16f, innerW - 24f);
            string titleStr = passed ? labels.CheckPassed : labels.Retry;
            var titleLayout = _text.GetTrimmed(textEngine, titleStr, 14f, textMaxW, FontWeight.Medium);
            titleLayout.Paint(dc, new Point(titleX, contentTop + (row1H - titleLayout.Height) * 0.5f), new Paint(tokens.Foreground));

            float row2Y = contentTop + row1H + 1f;
            var noteLayout = _text.GetTrimmed(textEngine, check.Note, 12f, textMaxW);
            noteLayout.Paint(dc, new Point(titleX, row2Y + (row2H - noteLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        }

        if (needLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    private void PaintContextSection(
        DrawingContext dc,
        TextEngine textEngine,
        double totalWidth,
        double totalHeight,
        AgentLoopGeometry geometry,
        AgentLoopArrangement arrangement,
        AgentLoopStageVisualState visual,
        int slots,
        int rows,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        Color border,
        Color blockFreshBorder,
        double wall)
    {
        double contextX;
        double contextY;
        double contextWidth;

        if (arrangement == AgentLoopArrangement.Wide)
        {
            double divX = geometry.Width + AgentLoopGeometry.ColumnGap;
            dc.DrawLine(new Point((float)(divX + 0.5), 0f), new Point((float)(divX + 0.5), (float)totalHeight), border, s_borderStroke);
            contextX = divX + 1.0 + AgentLoopGeometry.ContextInset;
            contextY = 0.0;
            contextWidth = AgentLoopGeometry.ContextColumnWidth - AgentLoopGeometry.ContextInset - 1.0;
        }
        else
        {
            double divY = geometry.ColumnHeight + AgentLoopGeometry.StackGap;
            dc.DrawLine(new Point(0f, (float)(divY + 0.5)), new Point((float)totalWidth, (float)(divY + 0.5)), border, s_borderStroke);
            contextX = 0.0;
            contextY = divY + 1.0 + AgentLoopGeometry.StackInset;
            contextWidth = totalWidth;
        }

        // Heading row: "Context" left, "{tokens} tokens" right baseline-aligned (+1.5px)
        var headingLayout = _text.GetTrimmed(textEngine, labels.Context, 14f, contextWidth * 0.55, FontWeight.Medium);
        headingLayout.Paint(dc, new Point((float)contextX, (float)(contextY + (AgentLoopGeometry.ContextHeadingHeight - headingLayout.Height) * 0.5)), new Paint(tokens.Foreground));

        double tokVal = Math.Max(0, visual.Tokens.Value(wall));
        long tokInt = (long)Math.Round(tokVal);
        if (tokInt != _cachedContextTokInt || !ReferenceEquals(labels, _cachedContextTokLabels))
        {
            _cachedContextTokInt = tokInt;
            _cachedContextTokLabels = labels;
            _cachedContextTokStr = labels.Tokens(labels.FormatTokens(tokVal));
        }
        var tokLayout = _text.Get(textEngine, _cachedContextTokStr, 12f, FontWeight.Normal, tabular: true);
        tokLayout.Paint(
            dc,
            new Point((float)(contextX + contextWidth - tokLayout.Width), (float)(contextY + 1.5 + (16.8 - tokLayout.Height) * 0.5)),
            new Paint(tokens.TextMuted));

        // Reserved block area
        double listTop = contextY + AgentLoopGeometry.ContextHeadingHeight + AgentLoopGeometry.ContextHeadingGap;
        double blocksH = AgentLoopGeometry.BlocksHeight(rows);
        var listRect = new Rect((float)contextX, (float)listTop, (float)contextWidth, (float)blocksH);

        double phAlpha = Math.Clamp(visual.ContextPlaceholder.Value(wall), 0, 1);
        if (phAlpha > 0.005)
        {
            PaintPlaceholder(dc, textEngine, listRect, labels.ContextPlaceholder, tokens, (float)phAlpha);
        }

        int columns = arrangement == AgentLoopArrangement.StackedTwoColumns ? 2 : 1;
        double cellW = Math.Max(0, (contextWidth - (columns - 1) * AgentLoopGeometry.BlockGap) / columns);

        for (int i = 0; i < visual.Blocks.Count; i++)
        {
            var block = visual.Blocks[i];
            int row = block.Slot / columns;
            int col = block.Slot % columns;
            double bx = contextX + col * (cellW + AgentLoopGeometry.BlockGap);
            double by = listTop + row * (AgentLoopGeometry.RowHeight + AgentLoopGeometry.BlockGap);
            var cellRect = new Rect((float)bx, (float)by, (float)cellW, (float)AgentLoopGeometry.RowHeight);
            PaintContextBlock(dc, textEngine, cellRect, block, labels, tokens, border, blockFreshBorder, wall);
        }
    }

    private void PaintContextBlock(
        DrawingContext dc,
        TextEngine textEngine,
        Rect rect,
        AgentLoopBlockVisual block,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        Color border,
        Color blockFreshBorder,
        double wall)
    {
        double enter = block.Enter.Value(wall);
        double exit = Math.Clamp(block.Exit.Value(wall), 0, 1);
        float opacity = (float)(Math.Clamp(enter, 0, 1) * exit);
        if (opacity <= 0.005f) return;

        float dy = (float)(-6.0 * (1.0 - enter));
        double fresh = Math.Clamp(block.Fresh.Value(wall), 0, 1);
        Color strokeCol = fresh > 0.005
            ? ArcSpecialParts.LerpColor(border, blockFreshBorder, (float)fresh)
            : border;

        bool needLayer = opacity < 0.995f;
        if (needLayer)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, rect.Inflate(8f)));
        }
        else
        {
            dc.Save();
        }

        if (MathF.Abs(dy) > 0.01f)
        {
            dc.Translate(0f, dy);
        }

        dc.FillRoundRect(new RoundRect(rect, 14f), tokens.Surface);
        var strokeRect = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f));
        dc.StrokeRoundRect(new RoundRect(strokeRect, 13.5f), strokeCol, s_borderStroke);

        float innerX = rect.X + 12f;
        float innerW = MathF.Max(24f, rect.Width - 24f);
        bool hasDetail = !string.IsNullOrEmpty(block.Context.Detail);
        float row1H = 19.6f;
        float row2H = hasDetail ? 16.8f : 0f;
        float contentH = hasDetail ? row1H + 1f + row2H : row1H;
        float topY = rect.Y + (rect.Height - contentH) * 0.5f;

        // 16px mark (TextSecondary)
        var markDoc = block.Context.Mark ?? AgentLoopDefaults.ContextMark;
        DrawIconCached(dc, markDoc, new Rect(innerX, topY + (row1H - 16f) * 0.5f, 16f, 16f), tokens.TextSecondary);

        // Right-aligned token count (12px tabular TextMuted)
        if (!ReferenceEquals(_blockTokLabels, labels))
        {
            _blockTokLabels = labels;
            _blockTokStrings.Clear();
        }
        long bTok = Math.Max(0, block.Context.Tokens);
        if (!_blockTokStrings.TryGetValue(bTok, out string? tokStr))
        {
            if (_blockTokStrings.Count > 64) _blockTokStrings.Clear();
            tokStr = labels.FormatTokens(bTok);
            _blockTokStrings[bTok] = tokStr;
        }
        var tokLayout = _text.Get(textEngine, tokStr, 12f, FontWeight.Normal, tabular: true);
        float tokX = innerX + innerW - tokLayout.Width;
        tokLayout.Paint(dc, new Point(tokX, topY + (row1H - tokLayout.Height) * 0.5f), new Paint(tokens.TextMuted));

        // Label (14px Medium Foreground, 10px after mark, 10px before tokens)
        float labelX = innerX + 26f;
        float labelMaxW = MathF.Max(16f, tokX - labelX - 10f);
        var labelLayout = _text.GetTrimmed(textEngine, block.Context.Label, 14f, labelMaxW, FontWeight.Medium);
        labelLayout.Paint(dc, new Point(labelX, topY + (row1H - labelLayout.Height) * 0.5f), new Paint(tokens.Foreground));

        // Detail (12px TextSecondary under label)
        if (hasDetail)
        {
            float detailY = topY + row1H + 1f;
            float detailMaxW = MathF.Max(16f, innerW - 26f);
            var detailLayout = _text.GetTrimmed(textEngine, block.Context.Detail!, 12f, detailMaxW);
            detailLayout.Paint(dc, new Point(labelX, detailY + (row2H - detailLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        }

        if (needLayer)
        {
            dc.PopLayer();
        }
        else
        {
            dc.Restore();
        }
    }

    private void PaintHoverInspector(
        DrawingContext dc,
        TextEngine textEngine,
        AgentLoopGeometry geometry,
        AgentLoopScene scene,
        AgentLoopStageVisualState visual,
        IReadOnlyList<AgentLoopIteration> run,
        AgentLoopLabels labels,
        ArcDesignTokens tokens,
        double wall)
    {
        double op = Math.Clamp(visual.HoverTooltipOpacity.Value(wall), 0, 1);
        if (op <= 0.01 || visual.HoveredStation is not { } station) return;

        string summary = station switch
        {
            AgentLoopStation.Gather => scene.Blocks > 0
                ? FormattableString.Invariant($"{scene.Blocks}/{run.Count} blocks · {labels.FormatTokens(scene.Tokens)} tok")
                : FormattableString.Invariant($"{labels.Gather} · {labels.Ready}"),
            AgentLoopStation.Act => scene.CallChip?.Call is { } c
                ? FormattableString.Invariant($"{c.Tool} · {c.Action}")
                : FormattableString.Invariant($"{labels.Act} · {labels.Ready}"),
            _ => scene.CheckChip?.Check is { } chk
                ? FormattableString.Invariant($"{(chk.Passed ? labels.CheckPassed : labels.Retry)} · {chk.Note}")
                : FormattableString.Invariant($"{labels.Verify} · {labels.Ready}"),
        };

        var layout = _text.GetTrimmed(textEngine, summary, 11.5f, Math.Max(110, geometry.Radius * 1.45), FontWeight.Medium);
        float pillW = layout.Width + 16f;
        float pillH = 22f;
        Point node = geometry.NodeOf(station);
        float px = Math.Clamp(node.X - pillW * 0.5f, 2f, MathF.Max(2f, (float)geometry.Width - pillW - 2f));
        float py = station == AgentLoopStation.Gather
            ? node.Y + 14f
            : node.Y - pillH - 14f;
        var pillRect = new Rect(px, py, pillW, pillH);
        var pillShape = new RoundRect(pillRect, 8f);

        dc.PushLayer(new LayerOptions((float)op, BlendMode.SrcOver, pillRect.Inflate(10f)));
        dc.DrawBoxShadow(pillShape, new BoxShadow(0f, 4f, 12f, 0f, new Color(0f, 0f, 0f, tokens.IsDark ? 0.32f : 0.10f)));
        dc.FillRoundRect(pillShape, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(pillRect.Inflate(-0.5f), 7.5f), tokens.BorderStrong, s_borderStroke);
        layout.Paint(dc, new Point(pillRect.X + 8f, pillRect.Center.Y - layout.Height * 0.5f), new Paint(tokens.Foreground));
        dc.PopLayer();
    }

    private static void DrawSpinner(DrawingContext dc, Point center, float radius, Color color, double wall, bool animate)
    {
        ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, radius, ArcSpecialParts.WithAlpha(color, color.A * 0.22f), s_spinnerTrackStroke);
        double startDeg = animate ? (wall * 380.0) % 360.0 : 0.0;
        DrawClockArc(dc, center.X, center.Y, radius, startDeg, 108.0, 28, color, s_spinnerStroke);
    }

    private static void PaintShimmerText(
        DrawingContext dc,
        TextLayout layout,
        Point origin,
        Color baseColor,
        Color highlightColor,
        double wall)
    {
        float w = MathF.Max(12f, layout.Width);
        // Calm 2.15s shimmer cycle (1.8s sweep + 0.35s calm pause)
        double cycle = (wall % 2.15) / 1.80;
        if (cycle >= 1.0)
        {
            layout.Paint(dc, origin, new Paint(baseColor));
            return;
        }
        float bandCenter = (float)(-0.25 * w + cycle * 1.50 * w);
        float bandHalf = MathF.Max(18f, w * 0.28f);
        var brush = new LinearGradientBrush(
            new Point(origin.X + bandCenter - bandHalf, origin.Y),
            new Point(origin.X + bandCenter + bandHalf, origin.Y),
            [
                new GradientStop(0f, baseColor),
                new GradientStop(0.5f, highlightColor),
                new GradientStop(1f, baseColor),
            ]);
        layout.Paint(dc, origin, new Paint(brush));
    }

    private static Color BlendStationColor(Color idle, Color visited, Color active, double visitedAmt, double activeAmt)
    {
        Color c = idle;
        if (visitedAmt > 0.005) c = ArcSpecialParts.LerpColor(c, visited, (float)visitedAmt);
        if (activeAmt > 0.005) c = ArcSpecialParts.LerpColor(c, active, (float)activeAmt);
        return c;
    }

    private static Rect Union(Rect a, Rect b)
    {
        float left = MathF.Min(a.Left, b.Left);
        float top = MathF.Min(a.Top, b.Top);
        float right = MathF.Max(a.Right, b.Right);
        float bottom = MathF.Max(a.Bottom, b.Bottom);
        return new Rect(left, top, right - left, bottom - top);
    }
}
