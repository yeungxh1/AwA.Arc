using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Zero-per-frame-allocation <see cref="DrawingSurface"/> renderer for <see cref="DnsResolution"/>,
/// porting <c>TKCode.Arc.DnsResolutionStage</c> 1:1: two top readouts (round trips, lookup time),
/// wide/narrow responsive diagram (browser, resolver + dashed cache box, and Root / TLD / Authoritative servers
/// connected by cubic Bézier curves), travelling packet with 4-dot fading trail, and animated 4-row message log.
/// </summary>
internal sealed class DnsResolutionStagePainter
{
    /// <summary>The width from which the servers stand in a column on the right.</summary>
    public const double WideWidth = 520.0;

    private const double StatsHeight = 44.0;
    private const double LogRowHeight = 22.0;
    private const int LogRows = 4;
    private const double LogGap = 16.0;
    private const double NodeHeight = 52.0;
    private const double NodeCornerRadius = 14.0;

    private static readonly string[] s_bodyFonts =
    [
        "Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI",
        "Helvetica Neue", "Helvetica", "Arial", "system-ui", "sans-serif",
    ];

    private static readonly float[] s_curveDash = [3.75f, 3.75f];
    private static readonly float[] s_cacheDash = [3.0f, 3.0f];

    private static readonly Stroke s_nodeBorderStroke = new(1.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_activeRingStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_hoverRingStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_curveDashedStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round, dashes: s_curveDash);
    private static readonly Stroke s_curveActiveStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_cacheDashedStroke = new(1.0f, StrokeCap.Round, StrokeJoin.Round, dashes: s_cacheDash);
    private static readonly Stroke s_cacheFlashStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    private readonly Rect[] _nodes = new Rect[5];
    private readonly Point[][] _curves = new Point[4][];
    private readonly VectorPath?[] _curvePaths = new VectorPath?[4];
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<(DnsResolutionNode, DnsResolutionNode), string> _routes = new();
    private readonly Dictionary<(SvgDocument Doc, Color Color, int SizeTenths), DisplayList> _iconCache = new(16);

    private void DrawIconCached(DrawingContext dc, SvgDocument icon, Rect rect, Color color)
    {
        int sizeTenths = (int)MathF.Round(rect.Width * 10f);
        var key = (icon, color, sizeTenths);
        if (!_iconCache.TryGetValue(key, out var list))
        {
            if (_iconCache.Count > 64) _iconCache.Clear();
            list = icon.ToDisplayList(
                new Rect(0f, 0f, rect.Width, rect.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _iconCache[key] = list;
        }
        dc.Save();
        dc.Translate(rect.X, rect.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    private TextEngine? _cachedEngine;
    private double _layoutWidth = -1.0;
    private double _diagramTop;
    private double _diagramHeight;
    private Rect _cache;
    private bool _wide = true;

    private int _tripsShown = -1;
    private string? _tripsText;
    private int _msShown = -1;
    private string? _msText;
    private int _ttlShown = -1;
    private string? _ttlText;
    private string? _ttlAddressKey;
    private string? _cacheLineKey;
    private string? _cacheHeadingKey;
    private string? _cacheLine;

    private readonly record struct TextCacheKey(string Text, int SizeHalfPx, int MaxWidthPx, bool MediumWeight);

    public DnsResolutionStagePainter()
    {
        for (int i = 0; i < _curves.Length; i++)
        {
            _curves[i] = new Point[4];
        }
    }

    public bool IsWide => _wide;

    public Rect NodeRect(DnsResolutionNode node) => _nodes[(int)node];

    public Rect CacheRect => _cache;

    public void ClearTextCache()
    {
        _textCache.Clear();
    }

    public void OnLabelsChanged()
    {
        _routes.Clear();
        _cacheLineKey = null;
        _cacheHeadingKey = null;
        _cacheLine = null;
    }

    public void InvalidateDynamicStrings()
    {
        _ttlText = null;
    }

    public static Size Measure(double availableWidth)
    {
        double width = double.IsFinite(availableWidth) && availableWidth > 0.0 ? availableWidth : 640.0;
        double diagram = width >= WideWidth
            ? 3.0 * NodeHeight + 2.0 * 12.0
            : NodeHeight + 8.0 + 40.0 + 28.0 + 60.0;
        return new Size((float)width, (float)(StatsHeight + diagram + LogGap + LogRows * LogRowHeight));
    }

    public int HitTestNode(Point point)
    {
        if (_layoutWidth < 0.0) return -1;
        for (int i = 0; i < 5; i++)
        {
            Rect r = _nodes[i];
            if (point.X >= r.X && point.X <= r.Right && point.Y >= r.Y && point.Y <= r.Bottom)
            {
                return i;
            }
        }
        return -1;
    }

    public string BuildSummary(DnsResolution owner)
    {
        DnsResolutionScene scene = owner.Scene;
        DnsResolutionLabels labels = owner.EffectiveLabels;
        string text = string.Create(
            CultureInfo.InvariantCulture,
            $"{labels.RoundTrips} {scene.RoundTrips}, {labels.LookupTime} {(int)Math.Round(scene.ElapsedTarget)} ms");
        if (scene.Log.Count > 0)
        {
            DnsResolutionLogLine last = scene.Log[^1];
            text = $"{NodeName(owner, last.From)} to {NodeName(owner, last.To)}: {last.Text}. {text}";
        }
        return text;
    }

    public void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine engine,
        ArcDesignTokens tokens,
        DnsResolution owner,
        int hoveredNode)
    {
        double width = contentBox.Width;
        if (width <= 1.0) return;

        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _textCache.Clear();
        }

        if (Math.Abs(width - _layoutWidth) > 0.5)
        {
            Solve(width);
        }

        DnsResolutionScene scene = owner.Scene;
        double now = owner.StoryTime;
        bool animates = owner.Animates;

        dc.Save();
        if (contentBox.X != 0f || contentBox.Y != 0f)
        {
            dc.Translate(contentBox.X, contentBox.Y);
        }

        // 1. Top readouts: Round trips & Lookup time
        DrawStats(dc, engine, tokens, owner, scene, now);

        // 2. Curved links (dashed inactive; solid 0.55 alpha active when packet is in flight)
        DnsResolutionPacket? packet = scene.Packet is { } p && animates && now >= p.Start && now <= p.Start + p.Duration
            ? p
            : null;
        int activeCurve = packet is null ? -1 : CurveOf(packet.From, packet.To);
        Color lineInk = tokens.BorderStrong;
        for (int i = 0; i < 4; i++)
        {
            VectorPath? path = _curvePaths[i];
            if (path is null) continue;

            if (i == activeCurve && packet is not null)
            {
                Color ink = ArcSpecialParts.WithAlpha(KindInk(tokens, packet.Kind), 0.55f);
                dc.StrokePath(path, ink, s_curveActiveStroke);
            }
            else
            {
                dc.StrokePath(path, lineInk, s_curveDashedStroke);
            }
        }

        // 3. The 5 nodes
        for (int i = 0; i < 5; i++)
        {
            DrawNode(dc, engine, tokens, owner, (DnsResolutionNode)i, scene, now, animates, hoveredNode == i);
        }

        // 4. Cache box
        DrawCache(dc, engine, tokens, owner, scene, now, animates);

        // 5. Travelling packet dot + 4-dot fading trail
        if (packet is not null && activeCurve >= 0)
        {
            DrawPacket(dc, tokens, packet, activeCurve, now);
        }

        // 6. Animated 4-row message log
        DrawLog(dc, engine, tokens, owner, scene, now, animates, width);

        dc.Restore();
    }

    public void EnsureSolved(double width)
    {
        if (width > 1.0 && Math.Abs(width - _layoutWidth) > 0.5)
        {
            Solve(width);
        }
    }

    private void Solve(double width)
    {
        _layoutWidth = width;
        _wide = width >= WideWidth;
        _diagramTop = StatsHeight;
        double top = _diagramTop;

        if (_wide)
        {
            double column = Math.Min(190.0, (width - 2.0 * 40.0) / 3.0);
            double middle = (width - column) * 0.5;
            double right = width - column;
            _nodes[(int)DnsResolutionNode.Root] = new Rect((float)right, (float)top, (float)column, (float)NodeHeight);
            _nodes[(int)DnsResolutionNode.Tld] = new Rect((float)right, (float)(top + NodeHeight + 12.0), (float)column, (float)NodeHeight);
            _nodes[(int)DnsResolutionNode.Authoritative] = new Rect((float)right, (float)(top + 2.0 * (NodeHeight + 12.0)), (float)column, (float)NodeHeight);
            _nodes[(int)DnsResolutionNode.Resolver] = new Rect((float)middle, (float)(top + NodeHeight + 12.0), (float)column, (float)NodeHeight);
            _nodes[(int)DnsResolutionNode.Client] = new Rect(0f, (float)(top + NodeHeight + 12.0), (float)column, (float)NodeHeight);
            _cache = new Rect((float)middle, (float)(top + 2.0 * (NodeHeight + 12.0)), (float)column, (float)NodeHeight);
            _diagramHeight = 3.0 * NodeHeight + 24.0;
        }
        else
        {
            double half = (width - 16.0) * 0.5;
            _nodes[(int)DnsResolutionNode.Client] = new Rect(0f, (float)top, (float)half, (float)NodeHeight);
            _nodes[(int)DnsResolutionNode.Resolver] = new Rect((float)(half + 16.0), (float)top, (float)half, (float)NodeHeight);
            _cache = new Rect((float)(half + 16.0), (float)(top + NodeHeight + 8.0), (float)half, 40f);
            double third = (width - 16.0) / 3.0;
            double row = top + NodeHeight + 8.0 + 40.0 + 28.0;
            for (int i = 0; i < 3; i++)
            {
                _nodes[2 + i] = new Rect((float)(i * (third + 8.0)), (float)row, (float)third, 60f);
            }
            _diagramHeight = NodeHeight + 8.0 + 40.0 + 28.0 + 60.0;
        }

        Rect client = _nodes[0];
        Rect resolver = _nodes[1];
        if (_wide)
        {
            SetCurve(0, new Point(client.Right, CenterY(client)), new Point(resolver.X, CenterY(resolver)), vertical: false);
            for (int i = 0; i < 3; i++)
            {
                Rect server = _nodes[2 + i];
                SetCurve(1 + i, new Point(resolver.Right, CenterY(resolver)), new Point(server.X, CenterY(server)), vertical: false);
            }
        }
        else
        {
            SetCurve(0, new Point(client.Right, CenterY(client)), new Point(resolver.X, CenterY(resolver)), vertical: false);
            for (int i = 0; i < 3; i++)
            {
                Rect server = _nodes[2 + i];
                SetCurve(1 + i, new Point(CenterX(_cache), _cache.Bottom), new Point(CenterX(server), server.Y), vertical: true);
            }
        }
    }

    private void SetCurve(int index, Point from, Point to, bool vertical)
    {
        Point[] pts = _curves[index];
        pts[0] = from;
        pts[3] = to;
        if (vertical)
        {
            float dy = (to.Y - from.Y) * 0.5f;
            pts[1] = new Point(from.X, from.Y + dy);
            pts[2] = new Point(to.X, to.Y - dy);
        }
        else
        {
            float dx = (to.X - from.X) * 0.5f;
            pts[1] = new Point(from.X + dx, from.Y);
            pts[2] = new Point(to.X - dx, to.Y);
        }

        var pb = new PathBuilder();
        pb.MoveTo(pts[0]);
        pb.CubicTo(pts[1], pts[2], pts[3]);
        _curvePaths[index] = pb.ToPath();
    }

    private static Point Bezier(Point[] p, double t)
    {
        double u = 1.0 - t;
        double a = u * u * u;
        double b = 3.0 * u * u * t;
        double c = 3.0 * u * t * t;
        double d = t * t * t;
        return new Point(
            (float)(a * p[0].X + b * p[1].X + c * p[2].X + d * p[3].X),
            (float)(a * p[0].Y + b * p[1].Y + c * p[2].Y + d * p[3].Y));
    }

    private static int CurveOf(DnsResolutionNode a, DnsResolutionNode b)
    {
        if ((a, b) is (DnsResolutionNode.Client, DnsResolutionNode.Resolver) or (DnsResolutionNode.Resolver, DnsResolutionNode.Client))
        {
            return 0;
        }
        DnsResolutionNode server = a == DnsResolutionNode.Resolver ? b : a;
        return server >= DnsResolutionNode.Root ? (int)server - 1 : -1;
    }

    private static Color KindInk(ArcDesignTokens tokens, DnsResolutionPacketKind kind) => kind switch
    {
        DnsResolutionPacketKind.Referral => tokens.Series2,
        DnsResolutionPacketKind.Answer => tokens.Success,
        _ => tokens.Series1,
    };

    private void DrawStats(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        DnsResolution owner,
        DnsResolutionScene scene,
        double now)
    {
        DnsResolutionLabels labels = owner.EffectiveLabels;
        Color muted = tokens.TextMuted;
        Color text = tokens.Foreground;

        double x = 0.0;
        TextLayout tripsLabel = GetText(engine, labels.RoundTrips, 12.0, -1, medium: false);
        tripsLabel.Paint(dc, new Point((float)x, 0f), new Paint(muted));

        string tripsStr = FormatNumber(ref _tripsShown, ref _tripsText, scene.RoundTrips, string.Empty);
        TextLayout tripsVal = GetText(engine, tripsStr, 18.0, -1, medium: false);
        tripsVal.Paint(dc, new Point((float)x, 16f), new Paint(text));

        x = Math.Max(tripsLabel.Width, 60.0) + 28.0;
        TextLayout timeLabel = GetText(engine, labels.LookupTime, 12.0, -1, medium: false);
        timeLabel.Paint(dc, new Point((float)x, 0f), new Paint(muted));

        int ms = (int)Math.Round(scene.ElapsedMs.Value(now));
        string msStr = FormatNumber(ref _msShown, ref _msText, ms, " ms");
        TextLayout timeVal = GetText(engine, msStr, 18.0, -1, medium: false);
        timeVal.Paint(dc, new Point((float)x, 16f), new Paint(text));
    }

    private void DrawNode(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        DnsResolution owner,
        DnsResolutionNode node,
        DnsResolutionScene scene,
        double now,
        bool animates,
        bool hovered)
    {
        Rect rect = _nodes[(int)node];
        float radius = (float)Math.Min(NodeCornerRadius, rect.Height * 0.5);
        var shape = new RoundRect(rect, radius);

        dc.FillRoundRect(shape, tokens.SurfaceMuted);
        Rect insetRect = rect.Inflate(-0.5f);
        dc.StrokeRoundRect(new RoundRect(insetRect, MathF.Max(0f, radius - 0.5f)), tokens.Border, s_nodeBorderStroke);

        // Subtle hover feedback when pointer rests on a node (does not alter non-hovered 1:1 appearance).
        if (hovered && scene.Current != (int)node)
        {
            dc.StrokeRoundRect(new RoundRect(insetRect, MathF.Max(0f, radius - 0.5f)), tokens.BorderStrong, s_hoverRingStroke);
        }

        // The part the story is at: an accent ring that fades in over 200ms.
        bool isCurrent = scene.Current == (int)node;
        if (isCurrent && !double.IsNaN(scene.LitAt[(int)node]))
        {
            double lit = animates ? Math.Clamp((now - scene.LitAt[(int)node]) / 0.2, 0.0, 1.0) : 1.0;
            if (lit > 0.0)
            {
                Color ringColor = ArcSpecialParts.WithAlpha(tokens.Series1, tokens.Series1.A * (float)lit);
                dc.StrokeRoundRect(shape, ringColor, s_activeRingStroke);
            }
        }

        Color iconColor = isCurrent ? tokens.Series1 : tokens.TextSecondary;
        const float iconSize = 16f;
        bool narrowServer = !_wide && node >= DnsResolutionNode.Root;
        float iconX = narrowServer ? CenterX(rect) - iconSize * 0.5f : rect.X + 12f;
        float iconY = narrowServer ? rect.Y + 8f : CenterY(rect) - iconSize * 0.5f;

        SvgDocument icon = DnsResolutionIcons.NodeIcon(node);
        DrawIconCached(dc, icon, new Rect(iconX, iconY, iconSize, iconSize), iconColor);

        Color nameColor = tokens.Foreground;
        Color detailColor = node == DnsResolutionNode.Client && scene.HasClientAddress ? tokens.Success : tokens.TextMuted;

        if (narrowServer)
        {
            double inner = Math.Max(10.0, rect.Width - 8.0);
            TextLayout name = GetText(engine, NodeName(owner, node), 12.0, inner, medium: false);
            name.Paint(dc, new Point((float)(CenterX(rect) - name.Width * 0.5), rect.Y + 28f), new Paint(nameColor));

            TextLayout detail = GetText(engine, NodeDetail(owner, node), 11.0, inner, medium: false);
            detail.Paint(dc, new Point((float)(CenterX(rect) - detail.Width * 0.5), rect.Y + 42f), new Paint(detailColor));
            return;
        }

        float textX = iconX + iconSize + 10f;
        double textW = Math.Max(10.0, rect.Right - textX - 10.0);
        TextLayout nameLayout = GetText(engine, NodeName(owner, node), 13.0, textW, medium: false);
        nameLayout.Paint(dc, new Point(textX, rect.Y + 9f), new Paint(nameColor));

        TextLayout detailLayout = GetText(engine, NodeDetail(owner, node), 12.0, textW, medium: false);
        detailLayout.Paint(dc, new Point(textX, rect.Y + 27f), new Paint(detailColor));
    }

    private void DrawCache(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        DnsResolution owner,
        DnsResolutionScene scene,
        double now,
        bool animates)
    {
        Rect rect = _cache;
        float radius = (float)Math.Min(NodeCornerRadius, rect.Height * 0.5);
        Rect insetRect = rect.Inflate(-0.5f);
        dc.StrokeRoundRect(new RoundRect(insetRect, MathF.Max(0f, radius - 0.5f)), tokens.BorderStrong, s_cacheDashedStroke);

        if (scene.CacheFlash != DnsResolutionCacheFlash.None)
        {
            double age = animates ? now - scene.CacheFlashAt : 0.3;
            double flash = Math.Clamp(1.0 - Math.Max(0.0, age - 0.3) / 0.9, 0.0, 1.0);
            if (flash > 0.0)
            {
                Color baseColor = scene.CacheFlash == DnsResolutionCacheFlash.Hit ? tokens.Success : tokens.Warning;
                Color flashColor = ArcSpecialParts.WithAlpha(baseColor, baseColor.A * (float)flash);
                dc.StrokeRoundRect(new RoundRect(rect, radius), flashColor, s_cacheFlashStroke);
            }
        }

        DnsResolutionLabels labels = owner.EffectiveLabels;
        float x = rect.X + 12f;
        double width = Math.Max(10.0, rect.Width - 24.0);
        Color muted = tokens.TextMuted;

        if (_wide)
        {
            TextLayout heading = GetText(engine, labels.Cache, 12.0, width, medium: false);
            heading.Paint(dc, new Point(x, rect.Y + 8f), new Paint(muted));
        }

        string line;
        Color color;
        if (scene.HasCacheEntry)
        {
            double age = Math.Max(0.0, now - scene.CachedAt);
            // A minute of story time is a second on screen: TTL visibly runs down by the second lookup.
            int left = Math.Max(0, owner.EffectiveTimeToLive - (int)Math.Floor(age * 4.0));
            if (_ttlText is null || left != _ttlShown || !string.Equals(_ttlAddressKey, owner.Address, StringComparison.Ordinal))
            {
                _ttlShown = left;
                _ttlAddressKey = owner.Address;
                _ttlText = string.Create(CultureInfo.InvariantCulture, $"{owner.Address} · {left} s");
            }
            line = _ttlText;
            color = tokens.Foreground;
        }
        else
        {
            line = labels.CacheEmpty;
            color = muted;
        }

        if (!_wide)
        {
            line = FormatCacheLine(labels.Cache, line);
        }

        TextLayout valueLayout = GetText(engine, line, 12.0, width, medium: false);
        float y = _wide ? rect.Y + 27f : CenterY(rect) - valueLayout.Height * 0.5f;
        valueLayout.Paint(dc, new Point(x, y), new Paint(color));
    }

    private void DrawPacket(
        DrawingContext dc,
        ArcDesignTokens tokens,
        DnsResolutionPacket packet,
        int curve,
        double now)
    {
        double progress = Math.Clamp((now - packet.Start) / packet.Duration, 0.0, 1.0);
        double eased = DnsResolutionEasings.InOut(progress);
        bool forward = packet.From == DnsResolutionNode.Client
            || (packet.From == DnsResolutionNode.Resolver && packet.To != DnsResolutionNode.Client);
        Point[] points = _curves[curve];
        Color ink = KindInk(tokens, packet.Kind);

        for (int k = 4; k >= 1; k--)
        {
            double t = Math.Clamp(eased - k * 0.035, 0.0, 1.0);
            Point at = Bezier(points, forward ? t : 1.0 - t);
            float alpha = (float)(0.5 - k * 0.1);
            float r = (float)(4.0 - k * 0.5);
            ArcSpecialParts.DrawCircle(dc, at.X, at.Y, r, ArcSpecialParts.WithAlpha(ink, ink.A * alpha));
        }

        Point head = Bezier(points, forward ? eased : 1.0 - eased);
        ArcSpecialParts.DrawCircle(dc, head.X, head.Y, 5f, ink);
    }

    private void DrawLog(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        DnsResolution owner,
        DnsResolutionScene scene,
        double now,
        bool animates,
        double width)
    {
        double top = _diagramTop + _diagramHeight + LogGap;
        int count = scene.Log.Count;
        int first = Math.Max(0, count - LogRows);
        for (int i = first; i < count; i++)
        {
            DnsResolutionLogLine line = scene.Log[i];
            int row = i - first;
            double age = animates ? now - line.At : 1.0;
            double enter = Math.Clamp(age / 0.24, 0.0, 1.0);
            double y = top + row * LogRowHeight + (1.0 - enter) * 6.0;
            bool newest = i == count - 1;
            float rowAlpha = (float)(enter * (newest ? 1.0 : 0.72));
            if (rowAlpha <= 0.005f) continue;

            Color dotColor = KindInk(tokens, line.Kind);
            ArcSpecialParts.DrawCircle(dc, 4f, (float)(y + 9.0), 3f, ArcSpecialParts.WithAlpha(dotColor, dotColor.A * rowAlpha));

            string route = GetRoute(owner, line.From, line.To);
            double routeMax = Math.Max(10.0, width * 0.42);
            TextLayout routeLayout = GetText(engine, route, 12.0, routeMax, medium: false);
            Color routeColor = ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * rowAlpha);
            routeLayout.Paint(dc, new Point(14f, (float)(y + 1.0)), new Paint(routeColor));

            double msgX = 14.0 + Math.Max(routeLayout.Width, Math.Min(width * 0.42, 170.0)) + 12.0;
            double msgMax = Math.Max(10.0, width - msgX);
            TextLayout msgLayout = GetText(engine, line.Text, 13.0, msgMax, medium: false);
            Color msgBase = newest ? tokens.Foreground : tokens.TextSecondary;
            Color msgColor = ArcSpecialParts.WithAlpha(msgBase, msgBase.A * rowAlpha);
            msgLayout.Paint(dc, new Point((float)msgX, (float)y), new Paint(msgColor));
        }
    }

    private TextLayout GetText(TextEngine engine, string text, double fontSize, double maxWidth, bool medium)
    {
        int sizeHalf = Math.Max(1, (int)Math.Round(fontSize * 2.0, MidpointRounding.AwayFromZero));
        int widthBucket = maxWidth >= 0.0 ? Math.Max(1, (int)Math.Floor(maxWidth)) : -1;
        var key = new TextCacheKey(text, sizeHalf, widthBucket, medium);
        if (_textCache.TryGetValue(key, out TextLayout? cached))
        {
            return cached;
        }
        if (_textCache.Count >= 512)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = sizeHalf * 0.5f,
            FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
        };
        ParagraphStyle para = widthBucket >= 0
            ? new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
                Ellipsis = "…",
            }
            : new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };

        TextLayout layout = engine.CreateLayout(text, para, widthBucket >= 0 ? widthBucket : float.PositiveInfinity);
        _textCache[key] = layout;
        return layout;
    }

    private string GetRoute(DnsResolution owner, DnsResolutionNode from, DnsResolutionNode to)
    {
        if (!_routes.TryGetValue((from, to), out string? route))
        {
            route = from == to
                ? NodeName(owner, from)
                : NodeName(owner, from) + " → " + NodeName(owner, to);
            _routes[(from, to)] = route;
        }
        return route;
    }

    private static string NodeName(DnsResolution owner, DnsResolutionNode node)
    {
        DnsResolutionLabels labels = owner.EffectiveLabels;
        return node switch
        {
            DnsResolutionNode.Client => labels.Client,
            DnsResolutionNode.Resolver => labels.Resolver,
            DnsResolutionNode.Root => labels.Root,
            DnsResolutionNode.Tld => labels.Tld,
            _ => labels.Authoritative,
        };
    }

    private static string NodeDetail(DnsResolution owner, DnsResolutionNode node) => node switch
    {
        DnsResolutionNode.Client => owner.Scene.HasClientAddress ? owner.Address : owner.Domain,
        DnsResolutionNode.Resolver => owner.EffectiveLabels.ResolverNote,
        DnsResolutionNode.Root => ".",
        DnsResolutionNode.Tld => owner.TldText,
        _ => owner.NameServerText,
    };

    private static string FormatNumber(ref int last, ref string? text, int value, string suffix)
    {
        if (text is null || value != last)
        {
            last = value;
            text = value.ToString(CultureInfo.InvariantCulture) + suffix;
        }
        return text;
    }

    private string FormatCacheLine(string heading, string line)
    {
        if (!ReferenceEquals(line, _cacheLineKey) || !ReferenceEquals(heading, _cacheHeadingKey) || _cacheLine is null)
        {
            _cacheLineKey = line;
            _cacheHeadingKey = heading;
            _cacheLine = heading + ": " + line;
        }
        return _cacheLine;
    }

    private static float CenterX(Rect r) => r.X + r.Width * 0.5f;

    private static float CenterY(Rect r) => r.Y + r.Height * 0.5f;
}
