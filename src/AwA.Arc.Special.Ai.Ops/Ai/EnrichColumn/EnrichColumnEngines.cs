using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Cubic easing curves matching <c>TKCode.Arc</c> standard and ease-out transitions.</summary>
internal static class EnrichColumnEasing
{
    public static double Standard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.2, 0.0, 0.0, 1.0);
    }

    /// <summary>Cubic ease-out matching <c>SplineEasing(0.215, 0.61, 0.355, 1)</c> in <c>TKCode.Arc</c>.</summary>
    public static double EaseOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return CubicBezierY(t, 0.215, 0.61, 0.355, 1.0);
    }

    /// <summary>Critically damped bounce-free settle curve (matches <c>AiGlyphMotion.Settle</c>).</summary>
    public static double CriticallyDamped(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;
        const double k = 6.5;
        double raw = 1.0 - (1.0 + k * t) * Math.Exp(-k * t);
        double end = 1.0 - (1.0 + k) * Math.Exp(-k);
        return Math.Clamp(raw / end, 0.0, 1.0);
    }

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - u;
            double bx = 3.0 * inv * inv * u * x1 + 3.0 * inv * u * u * x2 + u * u * u;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            u = Math.Clamp(u - (bx - x) / dx, 0.0, 1.0);
        }
        double invU = 1.0 - u;
        return 3.0 * invU * invU * u * y1 + 3.0 * invU * u * u * y2 + u * u * u;
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG icons tinted to any color.</summary>
internal sealed class EnrichColumnIconCache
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
        uint colorKey = EnrichColumnEasing.PackRgba(color);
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

/// <summary>
/// Retained 16×16 row logo renderer matching official <c>TKCode.Arc.EnrichColumnLogo</c>:
/// renders either the row's 24×24 stroked SVG glyph or the first alphanumeric letter in a tinted 4 px rounded square.
/// </summary>
internal sealed class EnrichColumnLogoEngine
{
    private TextLayout? _cachedLetter;
    private string? _cachedMonogram;
    private uint _cachedInkKey;

    public static string Monogram(string? name)
    {
        if (!string.IsNullOrEmpty(name))
        {
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c))
                {
                    return char.ToUpper(c, CultureInfo.InvariantCulture).ToString();
                }
            }
        }
        return "?";
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        EnrichColumnRow row,
        ArcDesignTokens tokens,
        EnrichColumnIconCache icons)
    {
        float size = MathF.Min(EnrichColumnTokens.LogoSize, MathF.Min(bounds.Width, bounds.Height));
        if (size <= 1f) return;
        float ox = (bounds.Width - size) * 0.5f;
        float oy = (bounds.Height - size) * 0.5f;
        var box = new Rect(ox, oy, size, size);

        if (row.Logo is { } logo)
        {
            icons.Draw(dc, logo, box, row.LogoColor ?? tokens.Foreground);
            return;
        }

        dc.FillRoundRect(new RoundRect(box, EnrichColumnTokens.LogoCornerRadius), tokens.AccentSubtle);
        if (engine is null) return;

        string mono = Monogram(row.Primary);
        uint inkKey = EnrichColumnEasing.PackRgba(tokens.AccentStrong);
        if (_cachedLetter is null || !string.Equals(_cachedMonogram, mono, StringComparison.Ordinal) || _cachedInkKey != inkKey)
        {
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = EnrichColumnTokens.UiFonts,
                    FontSize = size * 0.62f,
                    FontWeight = FontWeight.SemiBold,
                    Color = tokens.AccentStrong,
                },
                WhiteSpace = WhiteSpace.NoWrap,
            };
            _cachedLetter = engine.CreateLayout(mono, para, size * 2f);
            _cachedMonogram = mono;
            _cachedInkKey = inkKey;
        }

        float tx = ox + (size - _cachedLetter.Width) * 0.5f;
        float ty = oy + (size - _cachedLetter.Height) * 0.5f;
        _cachedLetter.Paint(dc, new Point(tx, ty), new Paint(tokens.AccentStrong));
    }
}

/// <summary>
/// Retained 16×16 multi-glyph status renderer matching official <c>TKCode.Arc.EnrichColumnStatusGlyph</c> 1:1:
/// <list type="bullet">
///   <item>Idle: faint dashed ring (r=5.5, 45% muted).</item>
///   <item>Queued: Lucide <c>Clock</c> in <c>TextMuted</c>.</item>
///   <item>Running: ring track at 20% <c>TextMuted</c> + quarter arc spinning once every 800 ms in <c>Accent</c> (half speed in Reduced, static in Off).</item>
///   <item>Done: checkmark <c>(3.25,8.25)→(6.5,11.75)→(12.75,4.75)</c> drawing itself in 240 ms (standard curve) in <c>Success</c>.</item>
///   <item>Failed: Lucide <c>CircleAlert</c> in <c>Danger</c>.</item>
///   <item>Status transitions overlap old &amp; new glyph with 120 ms opacity fade + 0.6↔1.0 settle spring scale (Full), opacity-only (Reduced), instant (Off).</item>
/// </list>
/// </summary>
internal sealed class EnrichColumnStatusGlyphEngine
{
    internal bool Accounts { get; set; }
    private sealed class GlyphLayer
    {
        public EnrichColumnCellStatus Status;
        public bool Leaving;
        public double OpacityElapsed;
        public double ScaleElapsed;
        public double DrawElapsed;
        public double Opacity;
        public double Scale;
        public double Draw;
    }

    private static readonly Point s_c0 = new(3.25f, 8.25f);
    private static readonly Point s_c1 = new(6.50f, 11.75f);
    private static readonly Point s_c2 = new(12.75f, 4.75f);
    private static readonly float s_len1 = MathF.Sqrt((s_c1.X - s_c0.X) * (s_c1.X - s_c0.X) + (s_c1.Y - s_c0.Y) * (s_c1.Y - s_c0.Y));
    private static readonly float s_len2 = MathF.Sqrt((s_c2.X - s_c1.X) * (s_c2.X - s_c1.X) + (s_c2.Y - s_c1.Y) * (s_c2.Y - s_c1.Y));
    private static readonly float s_totalCheckLen = s_len1 + s_len2;

    private static readonly Stroke s_trackStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_idleStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Point[] s_quarterArcPts = BuildQuarterArcPoints(8f, 8f, 6f, 10);

    private readonly List<GlyphLayer> _layers = new(2);
    private double _spinAngleDeg;

    public EnrichColumnStatusGlyphEngine()
    {
        _layers.Add(new GlyphLayer
        {
            Status = EnrichColumnCellStatus.Idle,
            Opacity = 1.0,
            Scale = 1.0,
            Draw = 1.0,
        });
    }

    public EnrichColumnCellStatus Status =>
        _layers.Count > 0 ? _layers[^1].Status : EnrichColumnCellStatus.Idle;

    public double SpinAngleDegrees => _spinAngleDeg;

    public int LayerCount => _layers.Count;

    public bool HasRunningLayer
    {
        get
        {
            for (int i = 0; i < _layers.Count; i++)
            {
                if (_layers[i].Status == EnrichColumnCellStatus.Running) return true;
            }
            return false;
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (HasRunningLayer) return true;
        for (int i = 0; i < _layers.Count; i++)
        {
            var g = _layers[i];
            if (g.Leaving) return true;
            if (g.Opacity < 0.999) return true;
            if (level == ArcMotionLevel.Full && (g.Scale < 0.999 || g.Draw < 0.999)) return true;
        }
        return false;
    }

    public void SetInstantly(EnrichColumnCellStatus status)
    {
        _layers.Clear();
        _layers.Add(new GlyphLayer
        {
            Status = status,
            Opacity = 1.0,
            Scale = 1.0,
            Draw = 1.0,
        });
    }

    public void TransitionTo(EnrichColumnCellStatus status, ArcMotionLevel level)
    {
        if (_layers.Count > 0 && !_layers[^1].Leaving && _layers[^1].Status == status)
        {
            return;
        }
        if (level == ArcMotionLevel.Off || _layers.Count == 0)
        {
            SetInstantly(status);
            return;
        }

        bool full = level == ArcMotionLevel.Full;
        for (int i = 0; i < _layers.Count; i++)
        {
            var old = _layers[i];
            if (!old.Leaving)
            {
                old.Leaving = true;
                old.OpacityElapsed = 0.0;
                old.ScaleElapsed = 0.0;
            }
        }

        _layers.Add(new GlyphLayer
        {
            Status = status,
            Leaving = false,
            Opacity = 0.0,
            Scale = full ? 0.6 : 1.0,
            Draw = full && status == EnrichColumnCellStatus.Done ? 0.0 : 1.0,
            OpacityElapsed = 0.0,
            ScaleElapsed = 0.0,
            DrawElapsed = 0.0,
        });
    }

    public void Snap() => SetInstantly(Status);

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            if (_layers.Count > 1 || (_layers.Count == 1 && (_layers[0].Opacity < 1.0 || _layers[0].Scale < 1.0 || _layers[0].Draw < 1.0)))
            {
                Snap();
                return true;
            }
            return false;
        }

        bool dirty = false;
        bool full = level == ArcMotionLevel.Full;

        if (HasRunningLayer)
        {
            double speed = full ? 1.0 : 0.5;
            _spinAngleDeg = (_spinAngleDeg + (dt * speed / EnrichColumnTokens.SpinnerTurnSeconds) * 360.0) % 360.0;
            dirty = true;
        }

        for (int i = _layers.Count - 1; i >= 0; i--)
        {
            var g = _layers[i];
            if (g.Leaving)
            {
                g.OpacityElapsed += dt;
                double opT = Math.Clamp(g.OpacityElapsed / EnrichColumnTokens.StatusSwapFadeSeconds, 0.0, 1.0);
                g.Opacity = 1.0 - EnrichColumnEasing.EaseOut(opT);

                bool scaleDone = true;
                if (full)
                {
                    g.ScaleElapsed += dt;
                    double scT = Math.Clamp(g.ScaleElapsed / EnrichColumnTokens.StatusScaleSpringSeconds, 0.0, 1.0);
                    g.Scale = 1.0 - 0.4 * EnrichColumnEasing.CriticallyDamped(scT);
                    scaleDone = scT >= 1.0;
                }

                dirty = true;
                if (opT >= 1.0 && scaleDone)
                {
                    _layers.RemoveAt(i);
                }
            }
            else
            {
                if (g.Opacity < 1.0)
                {
                    g.OpacityElapsed += dt;
                    double opT = Math.Clamp(g.OpacityElapsed / EnrichColumnTokens.StatusSwapFadeSeconds, 0.0, 1.0);
                    g.Opacity = EnrichColumnEasing.EaseOut(opT);
                    dirty = true;
                }
                if (full && g.Scale < 1.0)
                {
                    g.ScaleElapsed += dt;
                    double scT = Math.Clamp(g.ScaleElapsed / EnrichColumnTokens.StatusScaleSpringSeconds, 0.0, 1.0);
                    g.Scale = 0.6 + 0.4 * EnrichColumnEasing.CriticallyDamped(scT);
                    dirty = true;
                }
                else if (!full && g.Scale < 1.0)
                {
                    g.Scale = 1.0;
                    dirty = true;
                }
                if (full && g.Draw < 1.0)
                {
                    g.DrawElapsed += dt;
                    double drT = Math.Clamp(g.DrawElapsed / EnrichColumnTokens.CheckDrawSeconds, 0.0, 1.0);
                    g.Draw = EnrichColumnEasing.Standard(drT);
                    dirty = true;
                }
                else if (!full && g.Draw < 1.0)
                {
                    g.Draw = 1.0;
                    dirty = true;
                }
            }
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, EnrichColumnIconCache icons)
    {
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 1f) return;
        float ox = (bounds.Width - size) * 0.5f;
        float oy = (bounds.Height - size) * 0.5f;
        float unit = size / 16f;

        for (int i = 0; i < _layers.Count; i++)
        {
            var g = _layers[i];
            float alpha = (float)Math.Clamp(g.Opacity, 0.0, 1.0);
            if (alpha <= 0.002f) continue;

            float scale = (float)g.Scale * unit;
            dc.Save();
            dc.Translate(ox + size * 0.5f, oy + size * 0.5f);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.Translate(-8f, -8f);

            switch (g.Status)
            {
                case EnrichColumnCellStatus.Running:
                    DrawSpinner(dc, tokens, alpha);
                    break;
                case EnrichColumnCellStatus.Done:
                    DrawCheck(dc, tokens, alpha, (float)Math.Clamp(g.Draw, 0.0, 1.0));
                    break;
                case EnrichColumnCellStatus.Failed:
                    icons.Draw(dc, ArcIcons.CircleAlert, new Rect(0f, 0f, 16f, 16f), ArcSpecialAiParts.WithAlpha(tokens.Danger, alpha));
                    break;
                case EnrichColumnCellStatus.Queued:
                    if (Accounts)
                        DrawIdleDashedRing(dc, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha));
                    else
                        icons.Draw(dc, ArcIcons.Clock, new Rect(0f, 0f, 16f, 16f), ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha));
                    break;
                default:
                    if (!Accounts) DrawIdleDashedRing(dc, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.45f * alpha));
                    break;
            }

            dc.Restore();
        }
    }

    private static void DrawIdleDashedRing(DrawingContext dc, Color color)
    {
        // 10 crisp rounded dash arcs around r = 5.5 centered at (8, 8)
        const int dashes = 10;
        const float r = 5.5f;
        float step = MathF.Tau / dashes;
        float dashArc = step * 0.42f;
        for (int i = 0; i < dashes; i++)
        {
            float a0 = i * step;
            float a1 = a0 + dashArc;
            var p0 = new Point(8f + MathF.Cos(a0) * r, 8f + MathF.Sin(a0) * r);
            var p1 = new Point(8f + MathF.Cos(a1) * r, 8f + MathF.Sin(a1) * r);
            dc.DrawLine(p0, p1, color, s_idleStroke);
        }
    }

    private void DrawSpinner(DrawingContext dc, ArcDesignTokens tokens, float alpha)
    {
        ArcSpecialAiParts.StrokeCircle(dc, 8f, 8f, 6f, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.20f * alpha), s_trackStroke);
        var arcColor = ArcSpecialAiParts.WithAlpha(tokens.Accent, alpha);

        dc.Save();
        dc.Translate(8f, 8f);
        dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngleDeg * Math.PI / 180.0)));
        dc.Translate(-8f, -8f);
        for (int i = 0; i < s_quarterArcPts.Length - 1; i++)
        {
            dc.DrawLine(s_quarterArcPts[i], s_quarterArcPts[i + 1], arcColor, s_trackStroke);
        }
        dc.Restore();
    }

    private static void DrawCheck(DrawingContext dc, ArcDesignTokens tokens, float alpha, float progress)
    {
        if (progress <= 0.002f) return;
        var color = ArcSpecialAiParts.WithAlpha(tokens.Success, alpha);
        float drawn = progress * s_totalCheckLen;
        float t1 = Math.Clamp(drawn / s_len1, 0f, 1f);
        Point end1 = t1 >= 1f
            ? s_c1
            : new Point(s_c0.X + (s_c1.X - s_c0.X) * t1, s_c0.Y + (s_c1.Y - s_c0.Y) * t1);
        dc.DrawLine(s_c0, end1, color, s_checkStroke);

        if (drawn > s_len1)
        {
            float t2 = Math.Clamp((drawn - s_len1) / s_len2, 0f, 1f);
            Point end2 = t2 >= 1f
                ? s_c2
                : new Point(s_c1.X + (s_c2.X - s_c1.X) * t2, s_c1.Y + (s_c2.Y - s_c1.Y) * t2);
            dc.DrawLine(s_c1, end2, color, s_checkStroke);
        }
    }

    private static Point[] BuildQuarterArcPoints(float cx, float cy, float r, int segments)
    {
        var pts = new Point[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float a = -MathF.PI * 0.5f + (MathF.PI * 0.5f) * (i / (float)segments);
            pts[i] = new Point(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
        }
        return pts;
    }
}

/// <summary>
/// Retained cell content renderer matching official <c>TKCode.Arc.EnrichColumnRowView</c> + <c>ArcContentSwap</c>:
/// <list type="bullet">
///   <item>Crossfades old content out in 100 ms and new content in over 160 ms rising 2 px (Full), instant (Off).</item>
///   <item>Running state renders a shimmering activity label with a smooth 1.6 s travelling highlight sweep (Full) or gentle pulse (Reduced).</item>
///   <item>Done state renders the value (2-line wrapped in Narrow); Failed renders "Failed" in Danger + muted error reason.</item>
/// </list>
/// </summary>
internal sealed class EnrichColumnCellEngine
{
    internal bool Accounts { get; set; }
    private sealed class Snapshot
    {
        public EnrichColumnCellStatus Status;
        public string PrimaryText = "—";
        public string? SecondaryText;
        public EnrichColumnDensity Density;
    }

    private Snapshot _current = new();
    private Snapshot? _leaving;
    private double _inElapsed = EnrichColumnTokens.CellSwapInSeconds;
    private double _outElapsed = EnrichColumnTokens.CellSwapOutSeconds;
    private double _shimmerPhase;
    private string _contentKey = "idle";

    public EnrichColumnCellStatus Status => _current.Status;
    public string PrimaryText => _current.PrimaryText;
    public double ShimmerPhase => _shimmerPhase;
    public double FadeInProgress => Math.Clamp(_inElapsed / EnrichColumnTokens.CellSwapInSeconds, 0.0, 1.0);

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_current.Status == EnrichColumnCellStatus.Running) return true;
        if (_leaving is not null) return true;
        return _inElapsed < EnrichColumnTokens.CellSwapInSeconds;
    }

    public void Update(
        EnrichColumnRow row,
        EnrichColumnCell cell,
        EnrichColumnLabels labels,
        EnrichColumnDensity density,
        ArcMotionLevel level,
        bool instant)
    {
        string primary;
        string? secondary = null;
        switch (cell.Status)
        {
            case EnrichColumnCellStatus.Queued:
                primary = labels.Queued;
                break;
            case EnrichColumnCellStatus.Running:
                primary = string.IsNullOrEmpty(cell.Activity) ? labels.Working(row) : cell.Activity;
                break;
            case EnrichColumnCellStatus.Done:
                primary = cell.Value ?? string.Empty;
                break;
            case EnrichColumnCellStatus.Failed:
                primary = labels.Failed;
                secondary = density == EnrichColumnDensity.Narrow ? null : (cell.Error ?? labels.UnknownError);
                break;
            default:
                primary = Accounts ? labels.NotRun : "—";
                break;
        }

        string key = cell.Status switch
        {
            EnrichColumnCellStatus.Running => "run|" + primary,
            EnrichColumnCellStatus.Done => "done|" + primary + "|" + density,
            EnrichColumnCellStatus.Failed => "fail|" + secondary + "|" + density,
            _ => cell.Status.ToString(),
        };

        if (string.Equals(key, _contentKey, StringComparison.Ordinal))
        {
            return;
        }

        _contentKey = key;

        var next = new Snapshot
        {
            Status = cell.Status,
            PrimaryText = primary,
            SecondaryText = secondary,
            Density = density,
        };

        if (instant || level == ArcMotionLevel.Off)
        {
            _leaving = null;
            _current = next;
            _inElapsed = EnrichColumnTokens.CellSwapInSeconds;
            _outElapsed = EnrichColumnTokens.CellSwapOutSeconds;
            return;
        }

        _leaving = _current;
        _current = next;
        _outElapsed = 0.0;
        _inElapsed = 0.0;
    }

    public void Snap()
    {
        _leaving = null;
        _inElapsed = EnrichColumnTokens.CellSwapInSeconds;
        _outElapsed = EnrichColumnTokens.CellSwapOutSeconds;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = _leaving is not null || _inElapsed < EnrichColumnTokens.CellSwapInSeconds;
            if (had) Snap();
            return had;
        }

        bool dirty = false;
        if (_current.Status == EnrichColumnCellStatus.Running)
        {
            double speed = level == ArcMotionLevel.Full ? 1.0 : 0.45;
            _shimmerPhase = (_shimmerPhase + dt * speed / EnrichColumnTokens.ShimmerPeriodSeconds) % 1.0;
            dirty = true;
        }

        if (_leaving is not null)
        {
            _outElapsed += dt;
            dirty = true;
            if (_outElapsed >= EnrichColumnTokens.CellSwapOutSeconds)
            {
                _leaving = null;
            }
        }

        if (_inElapsed < EnrichColumnTokens.CellSwapInSeconds)
        {
            _inElapsed = Math.Min(_inElapsed + dt, EnrichColumnTokens.CellSwapInSeconds);
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (engine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (_leaving is not null)
        {
            double outT = Math.Clamp(_outElapsed / EnrichColumnTokens.CellSwapOutSeconds, 0.0, 1.0);
            float outAlpha = (float)(1.0 - EnrichColumnEasing.EaseOut(outT));
            if (outAlpha > 0.005f)
            {
                PaintSnapshot(dc, engine, bounds, _leaving, tokens, level, outAlpha, 0f);
            }
        }

        double inT = Math.Clamp(_inElapsed / EnrichColumnTokens.CellSwapInSeconds, 0.0, 1.0);
        double eased = EnrichColumnEasing.EaseOut(inT);
        float inAlpha = (float)eased;
        float yOffset = level == ArcMotionLevel.Full
            ? EnrichColumnTokens.CellSwapRisePx * (float)(1.0 - eased)
            : 0f;
        PaintSnapshot(dc, engine, bounds, _current, tokens, level, inAlpha, yOffset);
    }

    private void PaintSnapshot(
        DrawingContext dc,
        TextEngine engine,
        Size bounds,
        Snapshot snap,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        float alpha,
        float yOffset)
    {
        if (alpha <= 0.005f) return;

        switch (snap.Status)
        {
            case EnrichColumnCellStatus.Running:
                PaintRunningShimmer(dc, engine, bounds, snap.PrimaryText, tokens, level, alpha, yOffset);
                break;

            case EnrichColumnCellStatus.Done:
            {
                bool wrap = snap.Density == EnrichColumnDensity.Narrow;
                var fg = ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha);
                var para = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = EnrichColumnTokens.UiFonts,
                        FontSize = EnrichColumnTokens.CellFontSize,
                        LineHeight = new LineHeight(new PixelLineHeight(EnrichColumnTokens.CellLineHeight)),
                        FontWeight = FontWeight.Normal,
                        Color = fg,
                    },
                    WhiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap,
                    Ellipsis = "…",
                    MaxLines = wrap ? 2 : 1,
                };
                var layout = engine.CreateLayout(snap.PrimaryText, para, bounds.Width);
                float ty = (bounds.Height - layout.Height) * 0.5f + yOffset;
                layout.Paint(dc, new Point(0f, ty), new Paint(fg));
                break;
            }

            case EnrichColumnCellStatus.Failed:
            {
                var danger = ArcSpecialAiParts.WithAlpha(Accounts ? tokens.Foreground : tokens.Danger, alpha);
                var failPara = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = EnrichColumnTokens.UiFonts,
                        FontSize = EnrichColumnTokens.CellFontSize,
                        LineHeight = new LineHeight(new PixelLineHeight(EnrichColumnTokens.CellLineHeight)),
                        FontWeight = FontWeight.Medium,
                        Color = danger,
                    },
                    WhiteSpace = WhiteSpace.NoWrap,
                };
                var failLayout = engine.CreateLayout(snap.PrimaryText, failPara, bounds.Width);
                float ty = (bounds.Height - failLayout.Height) * 0.5f + yOffset;
                failLayout.Paint(dc, new Point(0f, ty), new Paint(danger));

                if (!string.IsNullOrEmpty(snap.SecondaryText))
                {
                    float rx = failLayout.Width + 6f;
                    float avail = bounds.Width - rx;
                    if (avail > 16f)
                    {
                        var muted = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha);
                        var reasonPara = new ParagraphStyle
                        {
                            TextStyle = new TextStyle
                            {
                                FontFamilies = EnrichColumnTokens.UiFonts,
                                FontSize = Accounts ? EnrichColumnTokens.MetaFontSize : EnrichColumnTokens.CellFontSize,
                                LineHeight = new LineHeight(new PixelLineHeight(EnrichColumnTokens.CellLineHeight)),
                                FontWeight = FontWeight.Normal,
                                Color = muted,
                            },
                            WhiteSpace = WhiteSpace.NoWrap,
                            Ellipsis = "…",
                            MaxLines = 1,
                        };
                        var reasonLayout = engine.CreateLayout(snap.SecondaryText, reasonPara, avail);
                        reasonLayout.Paint(dc, new Point(rx, (bounds.Height - reasonLayout.Height) * 0.5f + yOffset), new Paint(muted));
                    }
                }
                break;
            }

            default:
            {
                var muted = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha);
                var mutedPara = new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = EnrichColumnTokens.UiFonts,
                        FontSize = EnrichColumnTokens.CellFontSize,
                        LineHeight = new LineHeight(new PixelLineHeight(EnrichColumnTokens.CellLineHeight)),
                        FontWeight = FontWeight.Normal,
                        Color = muted,
                    },
                    WhiteSpace = WhiteSpace.NoWrap,
                    Ellipsis = "…",
                    MaxLines = 1,
                };
                var layout = engine.CreateLayout(snap.PrimaryText, mutedPara, bounds.Width);
                layout.Paint(dc, new Point(0f, (bounds.Height - layout.Height) * 0.5f + yOffset), new Paint(muted));
                break;
            }
        }
    }

    private void PaintRunningShimmer(
        DrawingContext dc,
        TextEngine engine,
        Size bounds,
        string text,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        float alpha,
        float yOffset)
    {
        var baseColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha);
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = EnrichColumnTokens.UiFonts,
                FontSize = EnrichColumnTokens.CellFontSize,
                LineHeight = new LineHeight(new PixelLineHeight(EnrichColumnTokens.CellLineHeight)),
                FontWeight = FontWeight.Normal,
                Color = baseColor,
            },
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
            MaxLines = 1,
        };
        var baseLayout = engine.CreateLayout(text, para, bounds.Width);
        float ty = (bounds.Height - baseLayout.Height) * 0.5f + yOffset;
        baseLayout.Paint(dc, new Point(0f, ty), new Paint(baseColor));

        if (level == ArcMotionLevel.Off)
        {
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0));
            var hiColor = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, 0.55f * pulse * alpha);
            baseLayout.Paint(dc, new Point(0f, ty), new Paint(hiColor));
            return;
        }

        // Full motion: crisp travelling highlight band across the activity text
        float w = MathF.Max(baseLayout.Width, 64f);
        float bandW = MathF.Max(44f, w * 0.34f);
        float center = -bandW + (w + bandW * 2f) * (float)_shimmerPhase;
        var hi = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.92f * alpha);

        dc.Save();
        dc.ClipRect(new Rect(center - bandW * 0.5f, 0f, bandW, bounds.Height));
        baseLayout.Paint(dc, new Point(0f, ty), new Paint(hi));
        dc.Restore();
    }
}

/// <summary>
/// Retained 2 px progress hairline rendered below the column header:
/// smoothly eases <c>done/total</c> (Accent) and <c>failed/total</c> (Danger) with an active shimmer sweep while running.
/// </summary>
internal sealed class EnrichColumnProgressEngine
{
    private double _doneRatio;
    private double _doneFrom;
    private double _doneTarget;
    private double _doneElapsed = EnrichColumnTokens.ProgressEaseSeconds;

    private double _failedRatio;
    private double _failedFrom;
    private double _failedTarget;
    private double _failedElapsed = EnrichColumnTokens.ProgressEaseSeconds;

    private double _shimmerPhase;
    private bool _isRunning;

    public double DoneRatio => _doneRatio;
    public double FailedRatio => _failedRatio;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_isRunning) return true;
        return _doneElapsed < EnrichColumnTokens.ProgressEaseSeconds
            || _failedElapsed < EnrichColumnTokens.ProgressEaseSeconds;
    }

    public void SetTarget(int done, int failed, int total, bool running, ArcMotionLevel level)
    {
        _isRunning = running;
        double nextDone = total > 0 ? Math.Clamp((double)done / total, 0.0, 1.0) : 0.0;
        double nextFailed = total > 0 ? Math.Clamp((double)failed / total, 0.0, 1.0) : 0.0;

        if (level == ArcMotionLevel.Off)
        {
            _doneRatio = _doneFrom = _doneTarget = nextDone;
            _failedRatio = _failedFrom = _failedTarget = nextFailed;
            _doneElapsed = _failedElapsed = EnrichColumnTokens.ProgressEaseSeconds;
            return;
        }

        if (Math.Abs(nextDone - _doneTarget) > 0.0001)
        {
            _doneFrom = _doneRatio;
            _doneTarget = nextDone;
            _doneElapsed = 0.0;
        }
        if (Math.Abs(nextFailed - _failedTarget) > 0.0001)
        {
            _failedFrom = _failedRatio;
            _failedTarget = nextFailed;
            _failedElapsed = 0.0;
        }
    }

    public void Snap()
    {
        _doneRatio = _doneTarget;
        _failedRatio = _failedTarget;
        _doneElapsed = EnrichColumnTokens.ProgressEaseSeconds;
        _failedElapsed = EnrichColumnTokens.ProgressEaseSeconds;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            bool had = _doneElapsed < EnrichColumnTokens.ProgressEaseSeconds || _failedElapsed < EnrichColumnTokens.ProgressEaseSeconds;
            if (had) Snap();
            return had;
        }

        bool dirty = false;
        if (_doneElapsed < EnrichColumnTokens.ProgressEaseSeconds)
        {
            _doneElapsed = Math.Min(_doneElapsed + dt, EnrichColumnTokens.ProgressEaseSeconds);
            double t = EnrichColumnEasing.EaseOut(_doneElapsed / EnrichColumnTokens.ProgressEaseSeconds);
            _doneRatio = _doneFrom + (_doneTarget - _doneFrom) * t;
            dirty = true;
        }
        if (_failedElapsed < EnrichColumnTokens.ProgressEaseSeconds)
        {
            _failedElapsed = Math.Min(_failedElapsed + dt, EnrichColumnTokens.ProgressEaseSeconds);
            double t = EnrichColumnEasing.EaseOut(_failedElapsed / EnrichColumnTokens.ProgressEaseSeconds);
            _failedRatio = _failedFrom + (_failedTarget - _failedFrom) * t;
            dirty = true;
        }
        if (_isRunning)
        {
            double speed = level == ArcMotionLevel.Full ? 1.0 : 0.45;
            _shimmerPhase = (_shimmerPhase + dt * speed / 1.2) % 1.0;
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (bounds.Width <= 1f || bounds.Height <= 0.5f) return;

        bool hasFill = _doneRatio > 0.001 || _failedRatio > 0.001 || _isRunning;
        if (!hasFill) return;

        dc.FillRect(new Rect(0f, 0f, bounds.Width, bounds.Height), ArcSpecialAiParts.WithAlpha(tokens.BorderSubtle, 0.55f));

        float doneW = bounds.Width * (float)_doneRatio;
        if (doneW > 0.5f)
        {
            dc.FillRect(new Rect(0f, 0f, doneW, bounds.Height), tokens.Accent);
        }

        float failW = bounds.Width * (float)_failedRatio;
        if (failW > 0.5f)
        {
            dc.FillRect(new Rect(doneW, 0f, failW, bounds.Height), tokens.Danger);
        }

        if (_isRunning && level != ArcMotionLevel.Off)
        {
            float pulseW = MathF.Max(48f, bounds.Width * 0.22f);
            float px = -pulseW + (bounds.Width + pulseW * 2f) * (float)_shimmerPhase;
            dc.FillRect(new Rect(px, 0f, pulseW, bounds.Height), ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.45f));
        }
    }
}

/// <summary>
/// Retained footer rolling tabular counter: renders <c>"1 failed"</c> (Danger) + <c>"4 of 5 enriched"</c> (TextMuted)
/// with 180 ms vertical roll when the done count changes.
/// </summary>
internal sealed class EnrichColumnCounterEngine
{
    internal bool Accounts { get; set; }
    private int _done;
    internal bool ShowIdle { get; set; }

    private string Progress(EnrichColumnLabels labels, int done) => Accounts
        ? ShowIdle ? labels.NotRunYet : labels.DoneCount(done, _total)
        : labels.Progress(done, _total);

    private int _prevDone;
    private int _failed;
    private int _total;
    private double _rollElapsed = EnrichColumnTokens.CounterRollSeconds;
    private int _rollDir = 1;

    public int Done => _done;
    public int Failed => _failed;
    public int Total => _total;

    public bool IsAnimating(ArcMotionLevel level) =>
        level == ArcMotionLevel.Full && _rollElapsed < EnrichColumnTokens.CounterRollSeconds;

    public void Update(int done, int failed, int total, ArcMotionLevel level)
    {
        if (done == _done && failed == _failed && total == _total) return;

        if (done != _done && level == ArcMotionLevel.Full)
        {
            _prevDone = _done;
            _rollDir = done > _done ? 1 : -1;
            _rollElapsed = 0.0;
        }
        else
        {
            _prevDone = done;
            _rollElapsed = EnrichColumnTokens.CounterRollSeconds;
        }

        _done = done;
        _failed = failed;
        _total = total;
    }

    public void Snap()
    {
        _prevDone = _done;
        _rollElapsed = EnrichColumnTokens.CounterRollSeconds;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool had = _rollElapsed < EnrichColumnTokens.CounterRollSeconds;
            if (had) Snap();
            return had;
        }
        if (_rollElapsed < EnrichColumnTokens.CounterRollSeconds)
        {
            _rollElapsed = Math.Min(_rollElapsed + dt, EnrichColumnTokens.CounterRollSeconds);
            return true;
        }
        return false;
    }

    public Size Measure(TextEngine? engine, EnrichColumnLabels labels)
    {
        string prog = Progress(labels, _done);
        string fail = _failed > 0 ? labels.FailedCount(_failed) : string.Empty;
        if (engine is null)
        {
            return new Size((prog.Length + fail.Length) * 7f + 24f, 20f);
        }
        var style = MakeStyle(Color.Black);
        var pLayout = engine.CreateLayout(prog, new ParagraphStyle { TextStyle = style, WhiteSpace = WhiteSpace.NoWrap }, 400f);
        float w = pLayout.Width + 12f;
        if (fail.Length > 0)
        {
            var fLayout = engine.CreateLayout(fail, new ParagraphStyle { TextStyle = style, WhiteSpace = WhiteSpace.NoWrap }, 200f);
            w += fLayout.Width + 26f;
        }
        return new Size(MathF.Ceiling(w), 20f);
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, EnrichColumnLabels labels, ArcDesignTokens tokens, ArcMotionLevel level, EnrichColumnIconCache icons)
    {
        if (engine is null || bounds.Width <= 1f) return;

        string progressText = Progress(labels, _done);
        var mutedStyle = MakeStyle(tokens.TextMuted);
        var pLayout = engine.CreateLayout(progressText, new ParagraphStyle { TextStyle = mutedStyle, WhiteSpace = WhiteSpace.NoWrap }, bounds.Width);

        float right = bounds.Width;
        if (_failed > 0)
        {
            var failStyle = MakeStyle(tokens.Danger, FontWeight.Medium);
            var failLayout = engine.CreateLayout(labels.FailedCount(_failed),
                new ParagraphStyle { TextStyle = failStyle, WhiteSpace = WhiteSpace.NoWrap }, bounds.Width);
            float x = right - failLayout.Width;
            failLayout.Paint(dc, new Point(x, (bounds.Height - failLayout.Height) * 0.5f), new Paint(tokens.Danger));
            right = x - 12f;
            if (Accounts)
            {
                icons.Draw(dc, ArcIcons.CircleAlert, new Rect(x - 16f, (bounds.Height - 12f) * 0.5f, 12f, 12f), tokens.Danger);
                right -= 16f;
            }
        }
        float px = MathF.Max(0f, right - pLayout.Width);
        float py = (bounds.Height - pLayout.Height) * 0.5f;

        if (level == ArcMotionLevel.Full && _rollElapsed < EnrichColumnTokens.CounterRollSeconds)
        {
            double t = EnrichColumnEasing.EaseOut(_rollElapsed / EnrichColumnTokens.CounterRollSeconds);
            float shift = 7f * _rollDir;
            dc.Save();
            dc.ClipRect(new Rect(px - 2f, 0f, pLayout.Width + 4f, bounds.Height));

            string prevText = Progress(labels, _prevDone);
            var outColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, (float)(1.0 - t));
            var outLayout = engine.CreateLayout(prevText, new ParagraphStyle { TextStyle = MakeStyle(outColor), WhiteSpace = WhiteSpace.NoWrap }, bounds.Width);
            outLayout.Paint(dc, new Point(MathF.Max(0f, right - outLayout.Width), py - shift * (float)t), new Paint(outColor));

            var inColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, (float)t);
            pLayout.Paint(dc, new Point(px, py + shift * (float)(1.0 - t)), new Paint(inColor));

            dc.Restore();
        }
        else
        {
            pLayout.Paint(dc, new Point(px, py), new Paint(tokens.TextMuted));
        }

    }

    private static TextStyle MakeStyle(Color color, FontWeight? weight = null) => new()
    {
        FontFamilies = EnrichColumnTokens.UiFonts,
        FontSize = EnrichColumnTokens.MetaFontSize,
        FontWeight = weight ?? FontWeight.Normal,
        Color = color,
    };
}

/// <summary>Retained Run / Stop / Re-run button label &amp; icon renderer (0 DOM rebuilds on state change).</summary>
internal sealed class EnrichColumnRunButtonEngine
{
    internal bool Accounts { get; set; }
    public Size Measure(TextEngine? engine, bool isRunning, bool hasValues, EnrichColumnLabels labels)
    {
        string text = isRunning ? labels.Stop : hasValues ? (Accounts ? labels.RerunColumn : labels.Rerun) : labels.RunColumn;
        float textW = engine is not null
            ? engine.CreateLayout(text, new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = EnrichColumnTokens.UiFonts,
                    FontSize = Accounts ? 13f : EnrichColumnTokens.MetaFontSize,
                    FontWeight = FontWeight.Medium,
                    Color = Color.Black,
                },
                WhiteSpace = WhiteSpace.NoWrap,
            }, 240f).Width
            : text.Length * 7f;
        return new Size(MathF.Ceiling(EnrichColumnTokens.IconSize + 6f + textW + 4f), EnrichColumnTokens.ActionHeight - 4f);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        bool isRunning,
        bool hasValues,
        EnrichColumnLabels labels,
        ArcDesignTokens tokens,
        EnrichColumnIconCache icons)
    {
        var fg = isRunning ? tokens.Foreground : tokens.AccentForeground;
        var iconDoc = isRunning ? ArcIcons.Square : hasValues ? ArcIcons.RotateCcw : ArcIcons.Play;
        string text = isRunning ? labels.Stop : hasValues ? (Accounts ? labels.RerunColumn : labels.Rerun) : labels.RunColumn;

        float iconSize = EnrichColumnTokens.IconSize;
        float iy = (bounds.Height - iconSize) * 0.5f;
        icons.Draw(dc, iconDoc, new Rect(0f, iy, iconSize, iconSize), fg);

        if (engine is null) return;
        var layout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = EnrichColumnTokens.UiFonts,
                FontSize = Accounts ? 13f : EnrichColumnTokens.MetaFontSize,
                FontWeight = FontWeight.Medium,
                Color = fg,
            },
            WhiteSpace = WhiteSpace.NoWrap,
        }, MathF.Max(20f, bounds.Width - iconSize - 6f));
        layout.Paint(dc, new Point(iconSize + 6f, (bounds.Height - layout.Height) * 0.5f), new Paint(fg));
    }
}

/// <summary>Retained column header (name over prompt) renderer so saving edits requires 0 DOM rebuilds.</summary>
internal sealed class EnrichColumnHeaderTextEngine
{
    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, EnrichColumnDefinition column, ArcDesignTokens tokens, bool wrapPrompt)
    {
        if (engine is null || bounds.Width <= 1f) return;

        var namePara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = EnrichColumnTokens.UiFonts,
                FontSize = EnrichColumnTokens.CellFontSize,
                LineHeight = new LineHeight(new PixelLineHeight(17f)),
                FontWeight = FontWeight.Medium,
                Color = tokens.Foreground,
            },
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
            MaxLines = 1,
        };
        var promptPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = EnrichColumnTokens.UiFonts,
                FontSize = EnrichColumnTokens.MetaFontSize,
                LineHeight = new LineHeight(new PixelLineHeight(16f)),
                FontWeight = FontWeight.Normal,
                Color = tokens.TextMuted,
            },
            WhiteSpace = wrapPrompt ? WhiteSpace.Normal : WhiteSpace.NoWrap,
            Ellipsis = "…",
            MaxLines = wrapPrompt ? 2 : 1,
        };

        var nameLayout = engine.CreateLayout(column.Name, namePara, bounds.Width);
        var promptLayout = engine.CreateLayout(column.Prompt, promptPara, bounds.Width);
        float totalH = nameLayout.Height + 1f + promptLayout.Height;
        float top = MathF.Max(0f, (bounds.Height - totalH) * 0.5f);
        nameLayout.Paint(dc, new Point(0f, top), new Paint(tokens.Foreground));
        promptLayout.Paint(dc, new Point(0f, top + nameLayout.Height + 1f), new Paint(tokens.TextMuted));
    }
}

/// <summary>Retained source citation link renderer (label + 12 px ArrowUpRight icon, 0 DOM rebuilds).</summary>
internal sealed class EnrichColumnSourceButtonEngine
{
    public Size Measure(TextEngine? engine, EnrichColumnSource? source, EnrichColumnDensity density)
    {
        if (source is null) return new Size(0f, 18f);
        if (density != EnrichColumnDensity.Regular)
        {
            return new Size(16f, 18f);
        }
        float textW = engine is not null
            ? MathF.Min(140f, engine.CreateLayout(source.Label, new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = EnrichColumnTokens.UiFonts,
                    FontSize = EnrichColumnTokens.MetaFontSize,
                    FontWeight = FontWeight.Normal,
                    Color = Color.Black,
                },
                WhiteSpace = WhiteSpace.NoWrap,
                Ellipsis = "…",
                MaxLines = 1,
            }, 140f).Width)
            : MathF.Min(140f, source.Label.Length * 6.5f);
        return new Size(MathF.Ceiling(textW + 3f + 12f + 4f), 18f);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        EnrichColumnSource? source,
        EnrichColumnDensity density,
        ArcDesignTokens tokens,
        EnrichColumnIconCache icons)
    {
        if (source is null || bounds.Width <= 1f) return;
        float iconSize = 12f;
        float iy = (bounds.Height - iconSize) * 0.5f;

        if (density != EnrichColumnDensity.Regular || engine is null)
        {
            icons.Draw(dc, ArcIcons.ArrowUpRight, new Rect((bounds.Width - iconSize) * 0.5f, iy, iconSize, iconSize), tokens.TextMuted);
            return;
        }

        float maxTextW = MathF.Max(0f, bounds.Width - iconSize - 5f);
        var layout = engine.CreateLayout(source.Label, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = EnrichColumnTokens.UiFonts,
                FontSize = EnrichColumnTokens.MetaFontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextMuted,
            },
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
            MaxLines = 1,
        }, maxTextW);
        layout.Paint(dc, new Point(0f, (bounds.Height - layout.Height) * 0.5f), new Paint(tokens.TextMuted));
        icons.Draw(dc, ArcIcons.ArrowUpRight, new Rect(layout.Width + 3f, iy, iconSize, iconSize), tokens.TextMuted);
    }
}
