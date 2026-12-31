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
internal static class MeetingSummaryEasing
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

    public static Color LerpColor(Color from, Color to, double t)
    {
        float f = (float)Math.Clamp(t, 0.0, 1.0);
        return new Color(
            from.R + (to.R - from.R) * f,
            from.G + (to.G - from.G) * f,
            from.B + (to.B - from.B) * f,
            from.A + (to.A - from.A) * f);
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG icons tinted to any color.</summary>
internal sealed class MeetingSummaryIconCache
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
        uint colorKey = PackRgba(color);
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

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>
/// Retained wrapped line renderer matching <c>TKCode.Arc.MeetingSummaryLineText</c>:
/// <list type="bullet">
///   <item>Streams word chunks with individual 140 ms opacity fade-in inside a single wrapped paragraph.</item>
///   <item>For action items, sweeps a crisp 1 px strikethrough left-to-right across all wrapped lines over 240 ms (ease-out)
///   while easing foreground color toward muted over 200 ms (120 ms reverse on uncheck).</item>
///   <item>Zero DOM rebuilds per frame.</item>
/// </list>
/// </summary>
internal sealed class MeetingSummaryLineEngine
{
    private sealed class FadeChunk
    {
        public string Text = string.Empty;
        public double Elapsed;
    }

    private static readonly Stroke s_strikeStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Miter);

    private string _settledText = string.Empty;
    private readonly List<FadeChunk> _fading = [];
    private string _fullShown = string.Empty;
    private bool _boldAction;

    // Action-item strike (0..1) and muted color (0..1) tweens
    private double _strike;
    private double _strikeFrom;
    private double _strikeTarget;
    private double _strikeElapsed;
    private double _strikeDuration;
    private bool _strikeAnimating;

    private double _muted;
    private double _mutedFrom;
    private double _mutedTarget;
    private double _mutedElapsed;
    private double _mutedDuration;
    private bool _mutedAnimating;

    // Cached layout for steady-state (when no chunks are fading)
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedWidth = -1f;
    private uint _cachedColorKey;

    public MeetingSummaryLineEngine(bool isActionItem)
    {
        _boldAction = isActionItem;
    }

    public bool Compact { get; init; }

    public string ShownText => _fullShown;
    public double StrikeProgress => _strike;
    public double MutedProgress => _muted;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            return false;
        }
        return _fading.Count > 0 || _strikeAnimating || _mutedAnimating;
    }

    public void SetText(string text)
    {
        text ??= string.Empty;
        if (string.Equals(_fullShown, text, StringComparison.Ordinal) && _fading.Count == 0)
        {
            return;
        }
        _settledText = text;
        _fading.Clear();
        _fullShown = text;
        _cachedLayout = null;
    }

    public void Append(string chunk, bool fade, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(chunk)) return;
        _fullShown += chunk;
        _cachedLayout = null;
        if (!fade || level != ArcMotionLevel.Full)
        {
            _settledText = _fullShown;
            _fading.Clear();
            return;
        }
        _fading.Add(new FadeChunk { Text = chunk, Elapsed = 0.0 });
    }

    public void SetDone(bool done, bool animate, ArcMotionLevel level)
    {
        double target = done ? 1.0 : 0.0;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _strike = target;
            _strikeTarget = target;
            _strikeAnimating = false;
            _muted = target;
            _mutedTarget = target;
            _mutedAnimating = false;
            return;
        }

        _strikeFrom = _strike;
        _strikeTarget = target;
        _strikeElapsed = 0.0;
        _strikeDuration = done ? MeetingSummaryTokens.StrikeInSeconds : MeetingSummaryTokens.CheckReverseSeconds;
        _strikeAnimating = Math.Abs(_strikeTarget - _strikeFrom) > 0.001;

        _mutedFrom = _muted;
        _mutedTarget = target;
        _mutedElapsed = 0.0;
        _mutedDuration = done ? MeetingSummaryTokens.CheckDrawInSeconds : MeetingSummaryTokens.CheckReverseSeconds;
        _mutedAnimating = Math.Abs(_mutedTarget - _mutedFrom) > 0.001;
    }

    public void Snap()
    {
        if (_fading.Count > 0)
        {
            _settledText = _fullShown;
            _fading.Clear();
            _cachedLayout = null;
        }
        if (_strikeAnimating)
        {
            _strike = _strikeTarget;
            _strikeAnimating = false;
        }
        if (_mutedAnimating)
        {
            _muted = _mutedTarget;
            _mutedAnimating = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool had = _fading.Count > 0 || _strikeAnimating || _mutedAnimating;
            if (had) Snap();
            return had;
        }

        bool dirty = false;

        if (_fading.Count > 0)
        {
            dirty = true;
            int settledCount = 0;
            for (int i = 0; i < _fading.Count; i++)
            {
                _fading[i].Elapsed += dt;
                if (i == settledCount && _fading[i].Elapsed >= MeetingSummaryTokens.ChunkFadeSeconds)
                {
                    _settledText += _fading[i].Text;
                    settledCount++;
                }
            }
            if (settledCount > 0)
            {
                _fading.RemoveRange(0, settledCount);
                _cachedLayout = null;
            }
        }

        if (_strikeAnimating)
        {
            _strikeElapsed += dt;
            double p = _strikeDuration <= 0.0 ? 1.0 : Math.Clamp(_strikeElapsed / _strikeDuration, 0.0, 1.0);
            double eased = _strikeTarget > _strikeFrom
                ? MeetingSummaryEasing.EaseOut(p)
                : MeetingSummaryEasing.Standard(p);
            _strike = _strikeFrom + (_strikeTarget - _strikeFrom) * eased;
            if (p >= 1.0)
            {
                _strike = _strikeTarget;
                _strikeAnimating = false;
            }
            dirty = true;
        }

        if (_mutedAnimating)
        {
            _mutedElapsed += dt;
            double p = _mutedDuration <= 0.0 ? 1.0 : Math.Clamp(_mutedElapsed / _mutedDuration, 0.0, 1.0);
            double eased = MeetingSummaryEasing.Standard(p);
            _muted = _mutedFrom + (_mutedTarget - _mutedFrom) * eased;
            if (p >= 1.0)
            {
                _muted = _mutedTarget;
                _mutedAnimating = false;
            }
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(TextEngine? engine, float availableWidth)
    {
        float maxW = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 440f;
        if (engine is null || string.IsNullOrEmpty(_fullShown))
        {
            return new Size(maxW, MeetingSummaryTokens.LineLineHeight);
        }
        var layout = GetOrCreateSteadyLayout(engine, _fullShown, maxW, Color.Black);
        float h = MathF.Max(MeetingSummaryTokens.LineLineHeight, MathF.Ceiling(layout.Height));
        return new Size(maxW, h);
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens)
    {
        if (engine is null || bounds.Width <= 1f || string.IsNullOrEmpty(_fullShown))
        {
            return;
        }

        Color fg = MeetingSummaryEasing.LerpColor(tokens.Foreground, tokens.TextMuted, _muted);
        TextLayout layout;

        if (_fading.Count == 0)
        {
            layout = GetOrCreateSteadyLayout(engine, _fullShown, bounds.Width, fg);
            layout.Paint(dc, new Point(0f, 0f), new Paint(fg));
        }
        else
        {
            var baseStyle = MakeTextStyle(fg);
            var para = new ParagraphStyle
            {
                TextStyle = baseStyle,
                WhiteSpace = WhiteSpace.Normal,
            };
            var pb = engine.CreateParagraphBuilder(para);
            if (_settledText.Length > 0)
            {
                pb.AddText(_settledText);
            }
            for (int i = 0; i < _fading.Count; i++)
            {
                double p = Math.Clamp(_fading[i].Elapsed / MeetingSummaryTokens.ChunkFadeSeconds, 0.0, 1.0);
                float alpha = (float)MeetingSummaryEasing.Standard(p);
                Color chunkColor = ArcSpecialAiParts.WithAlpha(fg, fg.A * alpha);
                pb.PushStyle(MakeTextStyle(chunkColor));
                pb.AddText(_fading[i].Text);
                pb.Pop();
            }
            layout = pb.Build();
            layout.Layout(bounds.Width);
            layout.Paint(dc, new Point(0f, 0f));
        }

        // Crisp 1 px left-to-right strikethrough sweep across all wrapped lines
        if (_strike > 0.001)
        {
            int lineCount = layout.LineCount;
            if (lineCount > 0)
            {
                float totalWidth = 0f;
                for (int i = 0; i < lineCount; i++)
                {
                    totalWidth += layout.GetLine(i).Width;
                }
                float remaining = totalWidth * (float)Math.Clamp(_strike, 0.0, 1.0);
                Color strikeColor = tokens.TextMuted;
                for (int i = 0; i < lineCount && remaining > 0.05f; i++)
                {
                    var line = layout.GetLine(i);
                    float seg = MathF.Min(line.Width, remaining);
                    remaining -= line.Width;
                    float y = MathF.Round(line.Top + line.Height * 0.5f) + 0.5f;
                    dc.DrawLine(new Point(line.Left, y), new Point(line.Left + seg, y), strikeColor, s_strikeStroke);
                }
            }
        }
    }

    private TextLayout GetOrCreateSteadyLayout(TextEngine engine, string text, float maxWidth, Color color)
    {
        uint colorKey = PackRgba(color);
        if (_cachedLayout is not null &&
            string.Equals(_cachedText, text, StringComparison.Ordinal) &&
            MathF.Abs(_cachedWidth - maxWidth) < 0.5f &&
            _cachedColorKey == colorKey)
        {
            return _cachedLayout;
        }
        var para = new ParagraphStyle
        {
            TextStyle = MakeTextStyle(color),
            WhiteSpace = WhiteSpace.Normal,
        };
        var layout = engine.CreateLayout(text, para, maxWidth);
        _cachedLayout = layout;
        _cachedText = text;
        _cachedWidth = maxWidth;
        _cachedColorKey = colorKey;
        return layout;
    }

    private TextStyle MakeTextStyle(Color color) => new()
    {
        FontFamilies = MeetingSummaryTokens.UiFonts,
        FontSize = MeetingSummaryTokens.LineFontSize,
        LineHeight = new LineHeight(new PixelLineHeight(MeetingSummaryTokens.LineLineHeight)),
        FontWeight = _boldAction && !Compact ? FontWeight.Medium : FontWeight.Normal,
        LetterSpacing = Compact ? -.13f : 0f,
        Color = color,
    };

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>
/// Retained 16×16 checkbox renderer matching <c>TKCode.Arc.MeetingSummaryCheckMark</c>:
/// 1.5 px outline, center-growing accent fill (160 ms), and stroke-drawn checkmark path
/// <c>(4.25, 8.25) → (6.9, 10.9) → (11.75, 5.6)</c> over 200 ms ease-out (120 ms reverse).
/// </summary>
internal sealed class MeetingSummaryCheckEngine
{
    private static readonly Point s_p0 = new(4.25f, 8.25f);
    private static readonly Point s_p1 = new(6.9f, 10.9f);
    private static readonly Point s_p2 = new(11.75f, 5.6f);
    private static readonly float s_len1 = MathF.Sqrt((s_p1.X - s_p0.X) * (s_p1.X - s_p0.X) + (s_p1.Y - s_p0.Y) * (s_p1.Y - s_p0.Y));
    private static readonly float s_len2 = MathF.Sqrt((s_p2.X - s_p1.X) * (s_p2.X - s_p1.X) + (s_p2.Y - s_p1.Y) * (s_p2.Y - s_p1.Y));
    private static readonly float s_total = s_len1 + s_len2;
    private static readonly Stroke s_borderStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    private double _fill;
    private double _fillFrom;
    private double _fillTarget;
    private double _fillElapsed;
    private double _fillDuration;
    private bool _fillAnimating;

    private double _draw;
    private double _drawFrom;
    private double _drawTarget;
    private double _drawElapsed;
    private double _drawDuration;
    private bool _drawAnimating;

    public double FillProgress => _fill;
    public double DrawProgress => _draw;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && (_fillAnimating || _drawAnimating);

    public void SetChecked(bool on, bool animate, ArcMotionLevel level)
    {
        double target = on ? 1.0 : 0.0;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _fill = target;
            _fillTarget = target;
            _fillAnimating = false;
            _draw = target;
            _drawTarget = target;
            _drawAnimating = false;
            return;
        }

        _fillFrom = _fill;
        _fillTarget = target;
        _fillElapsed = 0.0;
        _fillDuration = on ? MeetingSummaryTokens.CheckFillInSeconds : MeetingSummaryTokens.CheckReverseSeconds;
        _fillAnimating = Math.Abs(_fillTarget - _fillFrom) > 0.001;

        _drawFrom = _draw;
        _drawTarget = target;
        _drawElapsed = 0.0;
        _drawDuration = on ? MeetingSummaryTokens.CheckDrawInSeconds : MeetingSummaryTokens.CheckReverseSeconds;
        _drawAnimating = Math.Abs(_drawTarget - _drawFrom) > 0.001;
    }

    public void Snap()
    {
        if (_fillAnimating)
        {
            _fill = _fillTarget;
            _fillAnimating = false;
        }
        if (_drawAnimating)
        {
            _draw = _drawTarget;
            _drawAnimating = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool had = _fillAnimating || _drawAnimating;
            if (had) Snap();
            return had;
        }

        bool dirty = false;
        if (_fillAnimating)
        {
            _fillElapsed += dt;
            double p = _fillDuration <= 0.0 ? 1.0 : Math.Clamp(_fillElapsed / _fillDuration, 0.0, 1.0);
            _fill = _fillFrom + (_fillTarget - _fillFrom) * MeetingSummaryEasing.Standard(p);
            if (p >= 1.0)
            {
                _fill = _fillTarget;
                _fillAnimating = false;
            }
            dirty = true;
        }
        if (_drawAnimating)
        {
            _drawElapsed += dt;
            double p = _drawDuration <= 0.0 ? 1.0 : Math.Clamp(_drawElapsed / _drawDuration, 0.0, 1.0);
            double eased = _drawTarget > _drawFrom
                ? MeetingSummaryEasing.EaseOut(p)
                : MeetingSummaryEasing.Standard(p);
            _draw = _drawFrom + (_drawTarget - _drawFrom) * eased;
            if (p >= 1.0)
            {
                _draw = _drawTarget;
                _drawAnimating = false;
            }
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 2f) return;

        float ox = (bounds.Width - size) * 0.5f;
        float oy = (bounds.Height - size) * 0.5f;
        float scale = size / 16f;

        dc.Save();
        dc.Translate(ox, oy);
        if (MathF.Abs(scale - 1f) > 0.005f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
        }

        const float radius = MeetingSummaryTokens.CheckRadius;
        if (_fill < 0.999)
        {
            var box = new RoundRect(new Rect(0.75f, 0.75f, 14.5f, 14.5f), radius);
            dc.StrokeRoundRect(box, tokens.BorderStrong, s_borderStroke);
        }

        if (_fill > 0.001)
        {
            float w = 16f * (float)_fill;
            float h = 16f * (float)_fill;
            float r = (radius + 0.75f) * (float)_fill;
            dc.FillRoundRect(new RoundRect(new Rect((16f - w) * 0.5f, (16f - h) * 0.5f, w, h), r), tokens.Accent);
        }

        if (_draw > 0.001)
        {
            float drawn = s_total * (float)Math.Clamp(_draw, 0.0, 1.0);
            float t1 = Math.Clamp(drawn / s_len1, 0f, 1f);
            Point end1 = t1 >= 1f
                ? s_p1
                : new Point(s_p0.X + (s_p1.X - s_p0.X) * t1, s_p0.Y + (s_p1.Y - s_p0.Y) * t1);
            dc.DrawLine(s_p0, end1, tokens.AccentForeground, s_checkStroke);

            if (drawn > s_len1)
            {
                float t2 = Math.Clamp((drawn - s_len1) / s_len2, 0f, 1f);
                Point end2 = t2 >= 1f
                    ? s_p2
                    : new Point(s_p1.X + (s_p2.X - s_p1.X) * t2, s_p1.Y + (s_p2.Y - s_p1.Y) * t2);
                dc.DrawLine(s_p1, end2, tokens.AccentForeground, s_checkStroke);
            }
        }

        dc.Restore();
    }
}

/// <summary>
/// Retained tabular rolling completion counter (<c>"{done}/{total} done"</c>) with smooth vertical digit roll
/// and 0 DOM rebuilds.
/// </summary>
internal sealed class MeetingSummaryCounterEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private int _done;
    private int _prevDone;
    private int _total;
    private double _elapsed = MeetingSummaryTokens.CounterRollSeconds;
    private bool _rolling;
    private int _direction = 1;

    public bool Compact { get; set; }
    public int DoneCount => _done;
    public int TotalCount => _total;
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _rolling;

    public void SetCounts(int done, int total, bool animate, ArcMotionLevel level)
    {
        if (done == _done && total == _total) return;
        _prevDone = _done;
        _direction = done >= _done ? 1 : -1;
        _done = done;
        _total = total;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _rolling = false;
            _elapsed = MeetingSummaryTokens.CounterRollSeconds;
            return;
        }
        _elapsed = 0.0;
        _rolling = true;
    }

    public void Snap()
    {
        _rolling = false;
        _elapsed = MeetingSummaryTokens.CounterRollSeconds;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_rolling) return false;
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += dt;
        if (_elapsed >= MeetingSummaryTokens.CounterRollSeconds)
        {
            _rolling = false;
            _elapsed = MeetingSummaryTokens.CounterRollSeconds;
        }
        return true;
    }

    public Size Measure(TextEngine? engine)
    {
        string text = FormattableString.Invariant($"{Math.Max(_done, _total)} of {_total} done");
        if (engine is null) return new Size(72f, 16f);
        var layout = engine.CreateLayout(text, MakePara(Color.Black), float.PositiveInfinity);
        return new Size(MathF.Ceiling(layout.Width) + 4f, 16f);
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens)
    {
        if (engine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        string suffix = FormattableString.Invariant($"of {_total} done");
        string curNum = _done.ToString(CultureInfo.InvariantCulture);

        Color textColor = _done == _total && _total > 0 ? tokens.Success : tokens.TextMuted;
        var para = MakePara(textColor);

        var suffixLayout = engine.CreateLayout(suffix, para, float.PositiveInfinity);
        var curLayout = engine.CreateLayout(curNum, para, float.PositiveInfinity);

        float totalW = curLayout.Width + 3f + suffixLayout.Width;
        float startX = MathF.Max(0f, bounds.Width - totalW);
        float cy = (bounds.Height - suffixLayout.Height) * 0.5f;

        if (!_rolling)
        {
            curLayout.Paint(dc, new Point(startX, cy), new Paint(textColor));
            suffixLayout.Paint(dc, new Point(startX + curLayout.Width + 3f, cy), new Paint(textColor));
            return;
        }

        double p = Math.Clamp(_elapsed / MeetingSummaryTokens.CounterRollSeconds, 0.0, 1.0);
        double eased = MeetingSummaryEasing.EaseOut(p);
        float travel = 10f * _direction;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));

        // Outgoing previous number
        string prevNum = _prevDone.ToString(CultureInfo.InvariantCulture);
        var prevLayout = engine.CreateLayout(prevNum, para, float.PositiveInfinity);
        Color prevColor = ArcSpecialAiParts.WithAlpha(textColor, textColor.A * (float)(1.0 - eased));
        prevLayout.Paint(dc, new Point(startX + (curLayout.Width - prevLayout.Width), cy - travel * (float)eased), new Paint(prevColor));

        // Incoming current number
        Color curColor = ArcSpecialAiParts.WithAlpha(textColor, textColor.A * (float)eased);
        curLayout.Paint(dc, new Point(startX, cy + travel * (float)(1.0 - eased)), new Paint(curColor));

        dc.Restore();

        suffixLayout.Paint(dc, new Point(startX + curLayout.Width + 3f, cy), new Paint(textColor));
    }

    private ParagraphStyle MakePara(Color color) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = MeetingSummaryTokens.UiFonts,
            FontSize = Compact ? 12f : 11f,
            FontWeight = Compact ? FontWeight.Normal : FontWeight.Medium,
            Color = color,
            Features = s_tabular,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
}

/// <summary>
/// Retained send button surface matching <c>TKCode.Arc.MeetingSummarySendButton</c>:
/// Idle target mark → Sending 13 px arc spinner → Sent chip (mark + reference + green check) or Failed alert + Retry.
/// </summary>
internal sealed class MeetingSummarySendEngine
{
    internal static void PaintSpinner(DrawingContext dc, ArcDesignTokens tokens, float cx, float cy, float alpha, Color color, float startAngle)
    {
        const float r = 5.5f;
        Color track = ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, 0.35f * alpha);
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, track, s_spinnerStroke);

        const float sweep = MathF.PI * 1.15f;
        var pb = new PathBuilder();
        const int segs = 12;
        for (int i = 0; i <= segs; i++)
        {
            float a = startAngle + sweep * (i / (float)segs);
            float px = cx + MathF.Cos(a) * r;
            float py = cy + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(px, py);
            else pb.LineTo(px, py);
        }
        dc.StrokePath(pb.ToPath(), ArcSpecialAiParts.WithAlpha(color, color.A * alpha), s_spinnerStroke);
    }

    public bool Compact { get; init; }
    private static readonly Stroke s_spinnerStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private MeetingSummarySendState _state = MeetingSummarySendState.Idle;
    private string? _label;
    private double _spinPhase;
    private double _fadeElapsed = MeetingSummaryTokens.SendCrossfadeSeconds;
    private bool _fading;

    public MeetingSummarySendTarget Target { get; }
    public MeetingSummarySendState State => _state;
    public MeetingSummarySendResult? Result { get; private set; }
    public string? ShownLabel => _label;

    public MeetingSummarySendEngine(MeetingSummarySendTarget target)
    {
        Target = target;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        return _state == MeetingSummarySendState.Sending || _fading;
    }

    public void SetState(MeetingSummarySendState state, MeetingSummarySendResult? result, MeetingSummaryLabels labels, ArcMotionLevel level)
    {
        _state = state;
        Result = result;
        _label = state switch
        {
            MeetingSummarySendState.Sent => result?.Reference ?? labels.Sent,
            MeetingSummarySendState.Failed => labels.Retry,
            _ => null,
        };
        if (level == ArcMotionLevel.Full)
        {
            _fadeElapsed = 0.0;
            _fading = true;
        }
        else
        {
            _fadeElapsed = MeetingSummaryTokens.SendCrossfadeSeconds;
            _fading = false;
        }
    }

    public void Snap()
    {
        _fading = false;
        _fadeElapsed = MeetingSummaryTokens.SendCrossfadeSeconds;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_fading)
            {
                Snap();
                return true;
            }
            return false;
        }
        bool dirty = false;
        if (_state == MeetingSummarySendState.Sending)
        {
            _spinPhase = (_spinPhase + dt * 6.0) % (Math.PI * 2.0);
            dirty = true;
        }
        if (_fading)
        {
            _fadeElapsed += dt;
            if (_fadeElapsed >= MeetingSummaryTokens.SendCrossfadeSeconds)
            {
                _fading = false;
                _fadeElapsed = MeetingSummaryTokens.SendCrossfadeSeconds;
            }
            dirty = true;
        }
        return dirty;
    }

    private float RevealWidth(float target)
    {
        if (!_fading) return target;
        double t = Math.Clamp(_fadeElapsed / MeetingSummaryTokens.SendCrossfadeSeconds, 0, 1);
        return MeetingSummaryTokens.SendHeight + (target - MeetingSummaryTokens.SendHeight) * (float)MeetingSummaryEasing.EaseOut(t);
    }

    public Size Measure(TextEngine? engine)
    {
        const float h = MeetingSummaryTokens.SendHeight;
        if (_state == MeetingSummarySendState.Idle || _state == MeetingSummarySendState.Sending)
        {
            return new Size(h, h);
        }
        float textW = 36f;
        if (engine is not null && !string.IsNullOrEmpty(_label))
        {
            var layout = engine.CreateLayout(_label, MakePara(Color.Black), float.PositiveInfinity);
            textW = MathF.Ceiling(layout.Width);
        }
        if (_state == MeetingSummarySendState.Sent)
        {
            // 7 pad + 13 mark + 4 gap + text + 4 gap + 12 check + 8 pad
            return new Size(RevealWidth(7f + 13f + 4f + textW + 4f + 12f + 8f), h);
        }
        // Failed: 7 pad + 13 alert + 4 gap + text + 8 pad
        return new Size(RevealWidth(7f + 13f + 4f + textW + 8f), h);
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level, MeetingSummaryIconCache iconCache)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float alpha = _fading && level == ArcMotionLevel.Full
            ? (float)MeetingSummaryEasing.Standard(_fadeElapsed / MeetingSummaryTokens.SendCrossfadeSeconds)
            : 1f;

        SvgDocument mark = Target.Mark ?? ArcIcons.Send;

        switch (_state)
        {
            case MeetingSummarySendState.Idle:
            {
                float gs = 14f;
                float gx = (bounds.Width - gs) * 0.5f;
                float gy = (bounds.Height - gs) * 0.5f;
                iconCache.Draw(dc, mark, new Rect(gx, gy, gs, gs), ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
                break;
            }
            case MeetingSummarySendState.Sending:
            {
                PaintSpinner(dc, tokens, bounds.Width * 0.5f, bounds.Height * 0.5f, alpha, tokens.Accent,
                    level == ArcMotionLevel.Full ? (float)_spinPhase : 0f);
                break;
            }
            case MeetingSummarySendState.Sent:
            {
                float x = 7f;
                float gy = (bounds.Height - 13f) * 0.5f;
                Color success = ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * alpha);
                Color fg = Compact ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha) : success;
                iconCache.Draw(dc, mark, new Rect(x, gy, 13f, 13f), fg);
                x += 17f;
                if (engine is not null && !string.IsNullOrEmpty(_label))
                {
                    var layout = engine.CreateLayout(_label, MakePara(fg), float.PositiveInfinity);
                    float ty = (bounds.Height - layout.Height) * 0.5f;
                    layout.Paint(dc, new Point(x, ty), new Paint(fg));
                    x += layout.Width + 4f;
                }
                float cy = (bounds.Height - 12f) * 0.5f;
                iconCache.Draw(dc, ArcIcons.Check, new Rect(x, cy, 12f, 12f), success);
                break;
            }
            case MeetingSummarySendState.Failed:
            {
                float x = 7f;
                float gy = (bounds.Height - 13f) * 0.5f;
                Color fg = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * alpha);
                iconCache.Draw(dc, ArcIcons.CircleAlert, new Rect(x, gy, 13f, 13f), fg);
                x += 17f;
                if (engine is not null && !string.IsNullOrEmpty(_label))
                {
                    var layout = engine.CreateLayout(_label, MakePara(fg), float.PositiveInfinity);
                    float ty = (bounds.Height - layout.Height) * 0.5f;
                    layout.Paint(dc, new Point(x, ty), new Paint(fg));
                }
                break;
            }
        }
    }

    private ParagraphStyle MakePara(Color color) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = MeetingSummaryTokens.UiFonts,
            FontSize = Compact ? 12f : MeetingSummaryTokens.SendFontSize,
            FontWeight = Compact ? FontWeight.Normal : FontWeight.Medium,
            Color = color,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
}

/// <summary>
/// Retained Copy → Check morph engine (180 ms scale+crossfade morph, 1.5 s hold, 180 ms return).
/// </summary>
internal sealed class MeetingSummaryCopyEngine
{
    private bool _copied;
    private double _holdElapsed;
    private double _morph; // 0 = Copy, 1 = Check
    private double _morphFrom;
    private double _morphTarget;
    private double _morphElapsed;
    private bool _morphing;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (!_copied && !_morphing) return false;
        return _copied || (level == ArcMotionLevel.Full && _morphing);
    }

    public void Trigger(ArcMotionLevel level)
    {
        _copied = true;
        _holdElapsed = 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _morphTarget = 1.0;
            _morphing = false;
            return;
        }
        _morphFrom = _morph;
        _morphTarget = 1.0;
        _morphElapsed = 0.0;
        _morphing = true;
    }

    public void Reset()
    {
        _copied = false;
        _holdElapsed = 0.0;
        _morph = 0.0;
        _morphTarget = 0.0;
        _morphing = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (_copied)
        {
            _holdElapsed += dt;
            if (_holdElapsed >= MeetingSummaryTokens.CopyHoldSeconds)
            {
                _copied = false;
                if (level == ArcMotionLevel.Full)
                {
                    _morphFrom = _morph;
                    _morphTarget = 0.0;
                    _morphElapsed = 0.0;
                    _morphing = true;
                }
                else
                {
                    _morph = 0.0;
                    _morphTarget = 0.0;
                    _morphing = false;
                }
                dirty = true;
            }
        }

        if (_morphing)
        {
            if (level != ArcMotionLevel.Full)
            {
                _morph = _morphTarget;
                _morphing = false;
                return true;
            }
            _morphElapsed += dt;
            double p = Math.Clamp(_morphElapsed / MeetingSummaryTokens.CopyMorphSeconds, 0.0, 1.0);
            _morph = _morphFrom + (_morphTarget - _morphFrom) * MeetingSummaryEasing.EaseOut(p);
            if (p >= 1.0)
            {
                _morph = _morphTarget;
                _morphing = false;
            }
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens, MeetingSummaryIconCache iconCache)
    {
        float size = 15f;
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        float m = (float)Math.Clamp(_morph, 0.0, 1.0);

        if (m < 0.995f)
        {
            float scale = 1f - 0.2f * m;
            float alpha = 1f - m;
            dc.Save();
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.Translate(-size * 0.5f, -size * 0.5f);
            iconCache.Draw(dc, ArcIcons.Copy, new Rect(0f, 0f, size, size), ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha));
            dc.Restore();
        }
        if (m > 0.005f)
        {
            float scale = 0.78f + 0.22f * m;
            dc.Save();
            dc.Translate(cx, cy);
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
            dc.Translate(-size * 0.5f, -size * 0.5f);
            iconCache.Draw(dc, ArcIcons.Check, new Rect(0f, 0f, size, size), ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * m));
            dc.Restore();
        }
    }
}

/// <summary>
/// Retained summarizing shimmer + breathing 3-bar skeleton surface matching <c>TKCode.Arc</c>'s loading panel
/// (<c>ToolCallText</c> shimmer + 3 pill skeleton bars).
/// </summary>
internal sealed class MeetingSummaryLoadingEngine
{
    private static readonly float[] s_rightMargins = [48f, 112f, 180f];
    private static readonly ParagraphStyle s_labelPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = MeetingSummaryTokens.UiFonts,
            FontSize = 13.5f,
            LineHeight = new LineHeight(new PixelLineHeight(20f)),
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private double _phase;
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedLabel;
    private float _cachedWidth = float.NaN;
    private int[]? _charBreaks;
    private int[]? _charLabels;

    public bool Compact { get; set; }
    public string Label { get; set; } = MeetingSummaryLabels.Default.Summarizing;
    public double Phase => _phase;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        _phase = (_phase + dt / MeetingSummaryTokens.ShimmerPeriodSeconds) % 1.0;
        return true;
    }

    public void Reset() => _phase = 0.0;

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level, MeetingSummaryIconCache iconCache)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (Compact)
        {
            MeetingSummarySendEngine.PaintSpinner(dc, tokens, 7f, 13f, .8f, tokens.TextSecondary, (float)(_phase * Math.PI * 4));
        }
        else
        {
            iconCache.Draw(dc, ArcIcons.Sparkles, new Rect(0f, 2f, 16f, 16f), tokens.Accent);
        }
        var origin = Compact ? new Point(24f, 3f) : new Point(24f, 0f);

        if (engine is not null && !string.IsNullOrEmpty(Label))
        {
            float maxW = MathF.Max(1f, bounds.Width - 24f);
            if (_cachedLayout is null
                || !ReferenceEquals(_cachedEngine, engine)
                || !string.Equals(_cachedLabel, Label, StringComparison.Ordinal)
                || MathF.Abs(_cachedWidth - maxW) >= 0.5f)
            {
                _cachedEngine = engine;
                _cachedLabel = Label;
                _cachedWidth = maxW;
                _cachedLayout = engine.CreateLayout(Label, s_labelPara, maxW);
                int len = Label.Length;
                if (len > 1)
                {
                    _charBreaks = new int[len - 1];
                    for (int i = 0; i < len - 1; i++) _charBreaks[i] = i + 1;
                    _charLabels = new int[len];
                    for (int i = 0; i < len; i++) _charLabels[i] = i;
                }
                else
                {
                    _charBreaks = Array.Empty<int>();
                    _charLabels = [0];
                }
            }

            if (level == ArcMotionLevel.Full)
            {
                // Per-character bell shimmer sweep matching ToolCallText with zero per-frame TextLayout allocations
                int len = Label.Length;
                double center = -0.2 + _phase * 1.4;
                var breaks = _charBreaks!;
                var labels = _charLabels!;
                for (int i = 0; i < len; i++)
                {
                    double pos = len <= 1 ? 0.5 : i / (double)(len - 1);
                    double dist = (pos - center) / 0.16;
                    double bell = Math.Exp(-dist * dist);
                    Color chColor = MeetingSummaryEasing.LerpColor(tokens.TextMuted, tokens.Foreground, bell);
                    _cachedLayout.Paint(dc, origin, breaks, labels, i, new Paint(chColor));
                }
            }
            else
            {
                _cachedLayout.Paint(dc, origin, new Paint(tokens.TextSecondary));
            }
        }

        if (Compact) return;

        // 3 pill skeleton bars (margins right: 48, 112, 180) with subtle phase-offset pulse
        float y = 34f;
        for (int i = 0; i < s_rightMargins.Length; i++)
        {
            float barW = MathF.Max(60f, bounds.Width - s_rightMargins[i]);
            float alpha = level == ArcMotionLevel.Full
                ? 0.55f + 0.35f * (0.5f + 0.5f * MathF.Sin((float)((_phase * Math.PI * 2.0) - i * 0.7)))
                : 0.75f;
            Color barColor = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * alpha);
            dc.FillRoundRect(new RoundRect(new Rect(0f, y, barW, MeetingSummaryTokens.SkeletonHeight), 5f), barColor);
            y += 22f;
        }
    }
}
