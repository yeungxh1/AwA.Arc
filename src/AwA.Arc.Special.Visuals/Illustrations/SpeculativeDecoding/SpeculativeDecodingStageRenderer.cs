using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Allocation-light <see cref="TextLayout"/> and advance-width cache for <see cref="SpeculativeDecoding"/>.
/// Resets automatically when the active <see cref="TextEngine"/> instance changes.
/// </summary>
internal sealed class SpeculativeDecodingTextCache
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private readonly Dictionary<LayoutKey, TextLayout> _layouts = new(256);
    private readonly Dictionary<WidthKey, double> _widths = new(128);
    private TextEngine? _engine;

    private readonly record struct LayoutKey(
        string Text,
        int SizeDeci,
        bool Medium,
        bool Tabular,
        bool PreserveSpaces,
        int MaxWidthPx,
        int MaxLines,
        int LineHeightDeci);

    private readonly record struct WidthKey(string Text, int SizeDeci, bool Medium);

    public SpeculativeDecodingTextCache(int capacity = 768)
    {
        Capacity = capacity;
    }

    public int Capacity { get; }

    /// <summary>Total layouts built so far (tests assert a steady scene stops growing this).</summary>
    public int Misses { get; private set; }

    /// <summary>Current cached layout count.</summary>
    public int Count => _layouts.Count;

    public void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            Clear();
        }
    }

    public TextLayout Get(
        TextEngine engine,
        string text,
        float size,
        bool medium = false,
        float maxWidth = float.PositiveInfinity,
        bool tabular = false,
        bool preserveSpaces = false,
        int maxLines = 1,
        float lineHeightPx = 0f)
    {
        EnsureEngine(engine);
        int widthKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Ceiling(maxWidth - 0.01f)) : -1;
        var key = new LayoutKey(
            text,
            (int)MathF.Round(size * 10f),
            medium,
            tabular,
            preserveSpaces,
            widthKey,
            maxLines,
            (int)MathF.Round(lineHeightPx * 10f));
        if (_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_layouts.Count >= Capacity)
        {
            _layouts.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = size,
            FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
            LineHeight = lineHeightPx > 0f ? LineHeight.Pixels(lineHeightPx) : LineHeight.Normal,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = maxLines,
            Ellipsis = widthKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = preserveSpaces
                ? WhiteSpace.Pre
                : maxLines == 1
                    ? WhiteSpace.NoWrap
                    : WhiteSpace.Normal,
        };
        var layout = engine.CreateLayout(text, para, widthKey > 0 ? widthKey : float.PositiveInfinity);
        _layouts[key] = layout;
        Misses++;
        return layout;
    }

    public double Width(TextEngine engine, string text, float size, bool medium = false)
    {
        EnsureEngine(engine);
        if (text.Length == 0)
        {
            return 0.0;
        }
        var key = new WidthKey(text, (int)MathF.Round(size * 10f), medium);
        if (_widths.TryGetValue(key, out double width))
        {
            return width;
        }
        var layout = Get(engine, text, size, medium, preserveSpaces: true);
        width = layout.Width;
        _widths[key] = width;
        return width;
    }

    public void Clear()
    {
        _layouts.Clear();
        _widths.Clear();
    }

    public static void Paint(DrawingContext dc, TextLayout layout, float x, float y, Color color, float opacity = 1f)
    {
        if (opacity <= 0.001f || color.A <= 0f)
        {
            return;
        }
        Color effective = opacity >= 0.999f ? color : ArcSpecialParts.WithAlpha(color, color.A * opacity);
        layout.Paint(dc, new Point(x, y), new Paint(effective));
    }

    public static float BaselineOf(TextLayout layout)
        => layout.FirstBaseline > 0.5f ? layout.FirstBaseline : layout.Height * 0.8f;
}

/// <summary>Crisp 24x24 Lucide icon vector helpers rendered directly onto <see cref="DrawingContext"/>.</summary>
internal static class SpeculativeDecodingIcons
{
    private static readonly Stroke s_stroke2 = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke1_8 = new(1.8f, StrokeCap.Round);
    private static readonly Stroke s_stroke1_75 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke1_5 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private static Stroke GetStroke(float w)
    {
        if (w == 2f) return s_stroke2;
        if (w == 1.75f) return s_stroke1_75;
        if (w == 1.5f) return s_stroke1_5;
        return new Stroke(w, StrokeCap.Round, StrokeJoin.Round);
    }

    public static void DrawCheck(DrawingContext dc, float x, float y, float size, Color color, float strokeWidth = 2f)
    {
        float s = size / 24f;
        Span<Point> pts =
        [
            new Point(x + 4f * s, y + 12f * s),
            new Point(x + 9f * s, y + 17f * s),
            new Point(x + 20f * s, y + 6f * s),
        ];
        dc.DrawPolyline(pts, new Paint(color), GetStroke(strokeWidth));
    }

    public static void DrawX(DrawingContext dc, float x, float y, float size, Color color, float strokeWidth = 2f)
    {
        float s = size / 24f;
        var stroke = GetStroke(strokeWidth);
        dc.DrawLine(new Point(x + 18f * s, y + 6f * s), new Point(x + 6f * s, y + 18f * s), color, stroke);
        dc.DrawLine(new Point(x + 6f * s, y + 6f * s), new Point(x + 18f * s, y + 18f * s), color, stroke);
    }

    public static void DrawPlus(DrawingContext dc, float x, float y, float size, Color color, float strokeWidth = 2f)
    {
        float s = size / 24f;
        var stroke = GetStroke(strokeWidth);
        dc.DrawLine(new Point(x + 5f * s, y + 12f * s), new Point(x + 19f * s, y + 12f * s), color, stroke);
        dc.DrawLine(new Point(x + 12f * s, y + 5f * s), new Point(x + 12f * s, y + 19f * s), color, stroke);
    }

    public static void DrawCircleAlert(DrawingContext dc, float x, float y, float size, Color color, float strokeWidth = 2f)
    {
        float s = size / 24f;
        var stroke = GetStroke(strokeWidth);
        float cx = x + 12f * s;
        float cy = y + 12f * s;
        float r = 10f * s;
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, color, stroke);
        dc.DrawLine(new Point(cx, y + 8f * s), new Point(cx, y + 12f * s), color, stroke);
        ArcSpecialParts.DrawCircle(dc, cx, y + 16f * s, MathF.Max(1.0f, strokeWidth * 0.55f), color);
    }

    public static void DrawSpinner(DrawingContext dc, float x, float y, float size, Color color, double wallTime, bool animate)
    {
        float cx = x + size * 0.5f;
        float cy = y + size * 0.5f;
        float r = size * 0.42f;
        double start = animate ? (wallTime / 0.85) * Math.PI * 2.0 : -Math.PI * 0.5;
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, ArcSpecialParts.WithAlpha(color, color.A * 0.22f), s_stroke1_8);
        const int segments = 24;
        Span<Point> pts = stackalloc Point[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            double a = start + Math.PI * 1.45 * (i / (double)segments);
            pts[i] = new Point(cx + r * (float)Math.Cos(a), cy + r * (float)Math.Sin(a));
        }
        dc.DrawPolyline(pts, new Paint(color), s_stroke1_8);
    }
}

internal enum SpeculativeDecodingStatusIcon : byte
{
    None,
    Check,
    Alert,
    Spinner,
}

internal enum SpeculativeDecodingStatusTone : byte
{
    Neutral,
    Success,
    Danger,
}

/// <summary>
/// Crossfading status line rendered on its own <see cref="DrawingSurface"/> (zero per-frame DOM rebuilds):
/// 100 ms fade-out of the previous line, 160 ms <c>Enter</c> fade-in + 2 px rise for the new line, optional 15 px
/// icon aligned to the first line, wrapping cleanly up to 2 lines on narrow cards, and bell-band shimmer + spinner
/// while Loading.
/// </summary>
internal sealed class SpeculativeDecodingStatusRenderer
{
    private const double OutDuration = 0.10;
    private const double InDuration = 0.16;
    private const int ShimmerStrips = 12;
    private const double ShimmerSweep = 0.9;
    private const double ShimmerPeriod = 1.8;

    private readonly SpeculativeDecodingTextCache _text = new(64);
    private string _currentText = string.Empty;
    private SpeculativeDecodingStatusIcon _currentIcon;
    private SpeculativeDecodingStatusTone _currentTone;
    private bool _currentBusy;

    private string _prevText = string.Empty;
    private SpeculativeDecodingStatusIcon _prevIcon;
    private SpeculativeDecodingStatusTone _prevTone;
    private bool _prevBusy;

    private double _swapWall = double.NegativeInfinity;
    private double _busyStartWall;
    private bool _initialized;

    public string CurrentText => _currentText;

    public bool IsAnimating(double wallTime, bool isTravel)
    {
        if (_currentBusy && isTravel)
        {
            return true;
        }
        return wallTime - _swapWall < InDuration;
    }

    public void Show(
        string text,
        SpeculativeDecodingStatusIcon icon,
        SpeculativeDecodingStatusTone tone,
        bool busy,
        double wallTime,
        bool animate)
    {
        if (_initialized &&
            _currentText == text &&
            _currentIcon == icon &&
            _currentTone == tone &&
            _currentBusy == busy)
        {
            return;
        }
        if (!_initialized || !animate)
        {
            _initialized = true;
            _currentText = text;
            _currentIcon = icon;
            _currentTone = tone;
            _currentBusy = busy;
            _prevText = string.Empty;
            _swapWall = double.NegativeInfinity;
            if (busy) _busyStartWall = wallTime;
            return;
        }
        _prevText = _currentText;
        _prevIcon = _currentIcon;
        _prevTone = _currentTone;
        _prevBusy = _currentBusy;

        _currentText = text;
        _currentIcon = icon;
        _currentTone = tone;
        _currentBusy = busy;
        _swapWall = wallTime;
        if (busy) _busyStartWall = wallTime;
    }

    public void Render(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens,
        double wallTime,
        bool isTravel,
        bool isNarrow)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        double since = wallTime - _swapWall;
        if (since >= 0.0 && since < InDuration && _prevText.Length > 0)
        {
            double outAlpha = 1.0 - Math.Clamp(since / OutDuration, 0.0, 1.0);
            if (outAlpha > 0.005)
            {
                DrawEntry(dc, engine, bounds.Width, tokens, _prevText, _prevIcon, _prevTone, _prevBusy, wallTime, isTravel, isNarrow, (float)outAlpha, 0f);
            }
            double inAlpha = SpeculativeDecodingEasing.Enter(since / InDuration);
            float dy = isTravel ? (float)(2.0 * (1.0 - inAlpha)) : 0f;
            DrawEntry(dc, engine, bounds.Width, tokens, _currentText, _currentIcon, _currentTone, _currentBusy, wallTime, isTravel, isNarrow, (float)inAlpha, dy);
            return;
        }

        DrawEntry(dc, engine, bounds.Width, tokens, _currentText, _currentIcon, _currentTone, _currentBusy, wallTime, isTravel, isNarrow, 1f, 0f);
    }

    private void DrawEntry(
        DrawingContext dc,
        TextEngine engine,
        float width,
        ArcDesignTokens tokens,
        string text,
        SpeculativeDecodingStatusIcon icon,
        SpeculativeDecodingStatusTone tone,
        bool busy,
        double wallTime,
        bool isTravel,
        bool isNarrow,
        float alpha,
        float dy)
    {
        if (alpha <= 0.005f || string.IsNullOrEmpty(text))
        {
            return;
        }

        float textX = 0f;
        if (icon != SpeculativeDecodingStatusIcon.None)
        {
            Color iconColor = tone switch
            {
                SpeculativeDecodingStatusTone.Success => tokens.Success,
                SpeculativeDecodingStatusTone.Danger => tokens.Danger,
                _ => tokens.TextSecondary,
            };
            Color eff = ArcSpecialParts.WithAlpha(iconColor, iconColor.A * alpha);
            float iconY = 2.3f + dy;
            switch (icon)
            {
                case SpeculativeDecodingStatusIcon.Check:
                    SpeculativeDecodingIcons.DrawCheck(dc, 0f, iconY, 15f, eff, 2f);
                    break;
                case SpeculativeDecodingStatusIcon.Alert:
                    SpeculativeDecodingIcons.DrawCircleAlert(dc, 0f, iconY, 15f, eff, 2f);
                    break;
                case SpeculativeDecodingStatusIcon.Spinner:
                    SpeculativeDecodingIcons.DrawSpinner(dc, 0f, iconY, 15f, eff, wallTime, isTravel);
                    break;
            }
            textX = 21f; // 15 px icon + 6 px gap
        }

        float maxTextW = MathF.Max(20f, width - textX);
        int maxLines = busy ? 1 : (isNarrow ? 2 : 1);
        var layout = _text.Get(engine, text, 14f, medium: false, maxWidth: maxTextW, maxLines: maxLines, lineHeightPx: 19.6f);
        float textY = dy + (maxLines == 1 ? MathF.Max(0f, (19.6f - layout.Height) * 0.5f) : 0f);
        SpeculativeDecodingTextCache.Paint(dc, layout, textX, textY, tokens.TextSecondary, alpha);

        if (busy && isTravel)
        {
            double sinceBusy = Math.Max(0.0, wallTime - _busyStartWall);
            double phase = sinceBusy % ShimmerPeriod;
            if (phase < ShimmerSweep)
            {
                float band = 4.4f * 14f;
                float lw = MathF.Min(layout.Width, maxTextW);
                float start = textX - band + (lw + band) * (float)(phase / ShimmerSweep);
                float strip = band / ShimmerStrips;
                for (int i = 0; i < ShimmerStrips; i++)
                {
                    float a = start + i * strip;
                    float l = MathF.Max(a, textX);
                    float r = MathF.Min(a + strip, textX + lw);
                    if (r <= l) continue;
                    float weight = (float)(SpeculativeDecodingStageRenderer.Bell((i + 0.5) / ShimmerStrips) * alpha);
                    if (weight < 0.02f) continue;
                    dc.Save();
                    dc.ClipRect(new Rect(l, textY - 2f, r - l, layout.Height + 4f));
                    SpeculativeDecodingTextCache.Paint(dc, layout, textX, textY, tokens.Foreground, weight);
                    dc.Restore();
                }
            }
        }
    }
}

/// <summary>
/// One rolling statistic cell in the footer: muted <c>–</c> before the first round settles, then 22 px Medium
/// rolling digits + 22 px Secondary suffix over a 12 px Muted label. Zero DOM rebuilds.
/// </summary>
internal struct SpeculativeDecodingRollingStat
{
    private const double RollDuration = 0.28;
    private const double DashOutDuration = 0.12;
    private const double ValueInDuration = 0.16;

    private bool _hasValue;
    private double _hasValueWall;
    private double _from;
    private double _to;
    private double _rollWall;
    private double _rollDur;
    private bool _initialized;

    public bool IsAnimating(double wallTime)
    {
        if (_rollDur > 0.0 && wallTime < _rollWall + _rollDur)
        {
            return true;
        }
        return _initialized && wallTime < _hasValueWall + ValueInDuration;
    }

    public void Set(double? value, double wallTime, bool animate)
    {
        bool nextHas = value.HasValue;
        double nextVal = value ?? 0.0;
        if (!_initialized)
        {
            _initialized = true;
            _hasValue = nextHas;
            _hasValueWall = double.NegativeInfinity;
            _from = _to = nextVal;
            _rollWall = double.NegativeInfinity;
            _rollDur = 0.0;
            return;
        }

        if (nextHas != _hasValue)
        {
            _hasValue = nextHas;
            _hasValueWall = animate ? wallTime : double.NegativeInfinity;
            _from = _to = nextVal;
            _rollWall = double.NegativeInfinity;
            _rollDur = 0.0;
            return;
        }

        if (nextHas && Math.Abs(nextVal - _to) > 1e-9)
        {
            if (!animate)
            {
                _from = _to = nextVal;
                _rollDur = 0.0;
                return;
            }
            _from = Current(wallTime);
            _to = nextVal;
            _rollWall = wallTime;
            _rollDur = RollDuration;
        }
    }

    private double Current(double wallTime)
    {
        if (_rollDur <= 0.0) return _to;
        double t = wallTime - _rollWall;
        if (t <= 0.0) return _from;
        if (t >= _rollDur) return _to;
        return _from + (_to - _from) * SpeculativeDecodingEasing.Standard(t / _rollDur);
    }

    public void Draw(
        DrawingContext dc,
        SpeculativeDecodingTextCache texts,
        TextEngine engine,
        float x,
        float y,
        float width,
        int decimals,
        string? suffix,
        string label,
        ArcDesignTokens tokens,
        double wallTime,
        bool isTravel)
    {
        const float valueRowH = 26.4f;
        const float labelGap = 2f;
        const float labelRowH = 16.8f;

        double sinceHas = wallTime - _hasValueWall;
        float dashAlpha;
        float valueAlpha;
        if (!isTravel || double.IsInfinity(sinceHas))
        {
            dashAlpha = _hasValue ? 0f : 1f;
            valueAlpha = _hasValue ? 1f : 0f;
        }
        else if (_hasValue)
        {
            dashAlpha = (float)(1.0 - Math.Clamp(sinceHas / DashOutDuration, 0.0, 1.0));
            valueAlpha = (float)Math.Clamp(sinceHas / ValueInDuration, 0.0, 1.0);
        }
        else
        {
            dashAlpha = (float)Math.Clamp(sinceHas / DashOutDuration, 0.0, 1.0);
            valueAlpha = (float)(1.0 - Math.Clamp(sinceHas / ValueInDuration, 0.0, 1.0));
        }

        if (dashAlpha > 0.005f)
        {
            var dashLayout = texts.Get(engine, "–", 22f, medium: false);
            SpeculativeDecodingTextCache.Paint(dc, dashLayout, x, y + (valueRowH - dashLayout.Height) * 0.5f, tokens.TextMuted, dashAlpha);
        }

        if (valueAlpha > 0.005f)
        {
            string toStr = Format(_to, decimals);
            var toLayout = texts.Get(engine, toStr, 22f, medium: true, tabular: true);
            float digitY = y + (valueRowH - toLayout.Height) * 0.5f;
            float suffixX = x + toLayout.Width;

            if (!isTravel || _rollDur <= 0.0 || wallTime >= _rollWall + _rollDur || Math.Abs(_to - _from) < 1e-9)
            {
                SpeculativeDecodingTextCache.Paint(dc, toLayout, x, digitY, tokens.Foreground, valueAlpha);
            }
            else
            {
                double u = SpeculativeDecodingEasing.Standard(Math.Clamp((wallTime - _rollWall) / _rollDur, 0.0, 1.0));
                float dir = _to > _from ? 1f : -1f;
                string fromStr = Format(_from, decimals);
                var fromLayout = texts.Get(engine, fromStr, 22f, medium: true, tabular: true);
                float clipW = MathF.Max(toLayout.Width, fromLayout.Width) + 2f;
                float travel = toLayout.Height * 0.85f;
                dc.Save();
                dc.ClipRect(new Rect(x - 1f, y, clipW, valueRowH));
                SpeculativeDecodingTextCache.Paint(dc, fromLayout, x, digitY - dir * (float)u * travel, tokens.Foreground, valueAlpha * (float)(1.0 - u));
                SpeculativeDecodingTextCache.Paint(dc, toLayout, x, digitY + dir * (float)(1.0 - u) * travel, tokens.Foreground, valueAlpha * (float)u);
                dc.Restore();
                suffixX = x + fromLayout.Width + (toLayout.Width - fromLayout.Width) * (float)u;
            }

            if (!string.IsNullOrEmpty(suffix))
            {
                var sufLayout = texts.Get(engine, suffix, 22f, medium: false);
                float sufBaseOffset = SpeculativeDecodingTextCache.BaselineOf(toLayout) - SpeculativeDecodingTextCache.BaselineOf(sufLayout);
                SpeculativeDecodingTextCache.Paint(dc, sufLayout, suffixX, digitY + sufBaseOffset, tokens.TextSecondary, valueAlpha);
            }
        }

        var labelLayout = texts.Get(engine, label, 12f, medium: false, maxWidth: MathF.Max(10f, width));
        float labelY = y + valueRowH + labelGap + (labelRowH - labelLayout.Height) * 0.5f;
        SpeculativeDecodingTextCache.Paint(dc, labelLayout, x, labelY, tokens.TextMuted);
    }

    private static string Format(double val, int decimals)
        => decimals <= 0
            ? Math.Round(val, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture)
            : val.ToString("0.0", CultureInfo.InvariantCulture);
}

/// <summary>
/// Full 1:1 port of <c>TKCode.Arc</c>'s <c>SpeculativeDecodingStage</c> (layout, track springs, draft chips with
/// 12-strip shimmer, target sweep &amp; verdicts, bonus cell, end summary, answer line with critically damped flights
/// and model-colored underlines, target-only compare race, and footer rolling statistics) rendered natively onto a
/// single <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class SpeculativeDecodingStageRenderer
{
    // Lanes: 120 px label column 16 px from the track (wide); rows of 32 with 8 between; columns 6 apart, wrapping 8 apart.
    internal const double LabelColumn = 120;
    internal const double LabelGap = 16;
    internal const double Row = 32;
    internal const double RowGap = 8;
    internal const double LaneBlock = Row + RowGap + Row; // 72
    internal const double ColumnGap = 6;
    internal const double WrapGap = 8;
    internal const double ColumnMin = 40;
    internal const double ChipInset = 10;
    internal const double ChipRadius = 10;
    internal const double SlotWidth = 44;

    // Narrow legend: items 16 apart (4 between rows), dot and words 6 apart, 12 above the track.
    internal const double LegendItemGap = 16;
    internal const double LegendRowGap = 4;
    internal const double LegendInner = 6;
    internal const double LegendGap = 12;
    internal const double LegendRow = 16.8;

    // Outputs & footer: rule 20 (16 narrow) under lanes, 20 (16) above lines; lines of 25.2, 16 between two lines.
    internal const double Section = 20;
    internal const double NarrowSection = 16;
    internal const double TextLine = 25.2;
    internal const double LineGap = 16;
    internal const double NameLine = 18.2;
    internal const double MetaLine = 15.6;
    internal const double NarrowLabelGap = 4;

    // Footer statistics inside the unified stage surface: 20 (16 narrow) above rule, 1 px rule, 20 (16 narrow), 45.2 px stats row.
    internal const double StatsRowHeight = 45.2;
    internal const double StatColumnGap = 16;
    internal const double NarrowStatColumnGap = 12;

    // Text: 14 px body, 12 px details; underline 1.5 thick, 5 under the baseline.
    internal const float Body = 14f;
    internal const float Small = 12f;
    internal const double UnderlineThickness = 1.5;
    internal const double UnderlineOffset = 5;

    // Motion constants (seconds) — exact 1:1 from TKCode.Arc
    internal const double ColumnIn = 0.14;
    internal const double ColumnOut = 0.12;
    internal const double VerdictIn = 0.16;
    internal const double StrikeIn = 0.18;
    internal const double TokenIn = 0.14;
    internal const double UnderlineDelay = 0.3;
    internal const double UnderlineIn = 0.24;
    internal const double SummaryDelay = 0.12;
    internal const double SummaryIn = 0.24;
    internal const double FlightOmega = 16.3;
    internal const double TextSettle = 0.3;

    private const int BandStrips = 12;
    private const double BandEm = 4.4;
    private const double ShimmerDelay = 0.145;
    private const double ShimmerSweep = 0.9;
    private const double ShimmerPeriod = 1.8;

    private static readonly float[] s_dashPattern = [3f, 2f];
    private static readonly Stroke s_solid1 = new(1f);
    private static readonly Stroke s_dashed1 = new(1f, dashes: s_dashPattern);

    private enum CellKind : byte
    {
        Slot,
        Accepted,
        Rejected,
        Discarded,
        Bonus,
    }

    private sealed class Column
    {
        public double X;
        public double Y;
        public double Width;
        public string Chip = string.Empty;
        public double ChipWidth;
        public string Cell = string.Empty;
        public double CellWidth;
        public CellKind Kind;
        public int Rows;
    }

    private readonly SpeculativeDecodingTextCache _text = new();
    private DecodeTimeline? _timeline;
    private SpeculativeDecodingLabels _labels = SpeculativeDecodingLabels.Default;

    private double _time;
    private double _wall;
    private bool _showsSlots = true;
    private int _slotCount = 4;
    private bool _isNarrow;
    private bool _isTravel = true;
    private double _compareOpen;
    private bool _compareLabel;
    private double _labelSwapWall = double.NegativeInfinity;
    private double _fadeFrom = -1.0;
    private double _fadeWall;
    private string _draftName = "Draft model";
    private string _draftDetail = "Small, fast";
    private string _targetName = "Target model";
    private string _targetDetail = "Large";
    private double _stageOpacity = 1.0;

    // Footer rolling stats
    private SpeculativeDecodingRollingStat _statSpeedup;
    private SpeculativeDecodingRollingStat _statAcceptance;
    private SpeculativeDecodingRollingStat _statTokensPerPass;

    // Layout state
    private bool _layoutDirty = true;
    private double _layoutWidth = -1.0;
    private Column[][] _rounds = [];
    private Column[] _slots = [];
    private string[] _tokText = [];
    private double[] _tokX = [];
    private double[] _tokW = [];
    private int[] _tokLine = [];
    private int _lines = 1;
    private double _trackX;
    private double _trackWidth;
    private double _lanesTop;
    private double _legendHeight;
    private double _legendTargetX;
    private double _legendTargetY;
    private double _textX;
    private double _textWidth;
    private double _textHeight = 17.0;
    private double _textBaseline = 13.5;
    private (double At, double Height)[] _heights = [];

    // Cached summary / meta strings
    private int _summaryKey = -1;
    private string _summaryDrafts = string.Empty;
    private string _summaryPasses = string.Empty;
    private int _metaCount = -1;
    private string _metaText = string.Empty;
    private int _compareCount = -1;
    private string _compareText = string.Empty;

    // Cached theme palette
    private Color _draft;
    private Color _target;
    private Color _fg;
    private Color _secondary;
    private Color _muted;
    private Color _ghost;
    private Color _ghostFill;
    private Color _acceptedFill;
    private Color _rejectedFill;
    private Color _targetFill;
    private Color _discardFill;
    private Color _bonusFill;
    private Color _cellFill;
    private Color _ruleFill;
    private Color _strikeFill;
    private Color _draftDot;
    private Color _targetDot;
    private Color _draftUnderline;
    private Color _targetUnderline;
    private Color _ghostStroke;
    private Color _acceptedStroke;
    private Color _rejectedStroke;
    private Color _slotStroke;
    private Color _success;
    private Color _danger;
    private Color _cachedSurface;
    private Color _cachedSeries1;
    private Color _cachedSeries2;
    private bool _paletteBuilt;

    public SpeculativeDecodingTextCache TextCache => _text;
    public int AnswerLines => _lines;
    public int TokenLine(int q) => q >= 0 && q < _tokLine.Length ? _tokLine[q] : 0;
    public double TrackHeight => TrackHeightAt(_time);
    public double CompareOpen { get => _compareOpen; set => _compareOpen = Math.Clamp(value, 0.0, 1.0); }
    public double Time { get => _time; set => _time = value; }
    public double Wall { get => _wall; set => _wall = value; }
    public bool ShowsSlots { get => _showsSlots; set => _showsSlots = value; }
    public bool IsTravel { get => _isTravel; set => _isTravel = value; }
    public double StageOpacity { get => _stageOpacity; set => _stageOpacity = Math.Clamp(value, 0.0, 1.0); }

    public DecodeTimeline? Timeline
    {
        get => _timeline;
        set
        {
            if (!ReferenceEquals(_timeline, value))
            {
                _timeline = value;
                _fadeFrom = -1.0;
                _summaryKey = -1;
                _metaCount = -1;
                _compareCount = -1;
                _layoutDirty = true;
            }
        }
    }

    public int SlotCount
    {
        get => _slotCount;
        set
        {
            int next = Math.Max(1, value);
            if (_slotCount != next)
            {
                _slotCount = next;
                _layoutDirty = true;
            }
        }
    }

    public bool IsNarrow
    {
        get => _isNarrow;
        set
        {
            if (_isNarrow != value)
            {
                _isNarrow = value;
                _layoutDirty = true;
            }
        }
    }

    public SpeculativeDecodingLabels Labels
    {
        get => _labels;
        set
        {
            if (!ReferenceEquals(_labels, value))
            {
                _labels = value;
                _summaryKey = -1;
                _metaCount = -1;
                _compareCount = -1;
                _layoutDirty = true;
            }
        }
    }

    public void SetLanes(string? draftName, string? draftDetail, string? targetName, string? targetDetail)
    {
        string dn = draftName ?? string.Empty;
        string dd = draftDetail ?? string.Empty;
        string tn = targetName ?? string.Empty;
        string td = targetDetail ?? string.Empty;
        if (dn == _draftName && dd == _draftDetail && tn == _targetName && td == _targetDetail)
        {
            return;
        }
        _draftName = dn;
        _draftDetail = dd;
        _targetName = tn;
        _targetDetail = td;
        _layoutDirty = true;
    }

    public void SetCompareLabel(bool value, bool animate)
    {
        if (_compareLabel == value)
        {
            return;
        }
        _compareLabel = value;
        _labelSwapWall = animate ? _wall : double.NegativeInfinity;
    }

    public void BeginRestartFade(double storyTime, double wall)
    {
        _fadeFrom = storyTime;
        _fadeWall = wall;
    }

    public void SetStats(DecodeStats? stats, double wallTime, bool animate)
    {
        if (stats is null)
        {
            _statSpeedup.Set(null, wallTime, animate);
            _statAcceptance.Set(null, wallTime, animate);
            _statTokensPerPass.Set(null, wallTime, animate);
            return;
        }
        double speedup = Math.Round(stats.Speedup, 1, MidpointRounding.AwayFromZero);
        double percent = Math.Round(stats.Acceptance * 100.0, MidpointRounding.AwayFromZero);
        double perPass = Math.Round(stats.TokensPerPass, 1, MidpointRounding.AwayFromZero);
        _statSpeedup.Set(speedup, wallTime, animate);
        _statAcceptance.Set(percent, wallTime, animate);
        _statTokensPerPass.Set(perPass, wallTime, animate);
    }

    public bool HasActiveWallAnimations(double wallTime)
    {
        if (wallTime - _labelSwapWall < 0.18) return true;
        if (_fadeFrom >= 0.0 && wallTime - _fadeWall < TokenIn + 0.05) return true;
        if (_statSpeedup.IsAnimating(wallTime) || _statAcceptance.IsAnimating(wallTime) || _statTokensPerPass.IsAnimating(wallTime)) return true;
        return false;
    }

    /// <summary>Height of the lanes track for <paramref name="rows"/> rows of columns.</summary>
    internal static double RowsHeight(int rows) => Math.Max(1, rows) * LaneBlock + (Math.Max(1, rows) - 1) * WrapGap;

    /// <summary>Surface height for the current layout, active track height, and target compare state.</summary>
    public float ComputeReservedHeight(TextEngine? engine, double width, bool comparingTarget)
    {
        if (engine is not null && width > 10.0)
        {
            EnsureLayout(engine, width);
        }
        double section = _isNarrow ? NarrowSection : Section;
        double trackH = _showsSlots
            ? (_slots.Length > 0 ? RowsHeight(_slots[^1].Rows) : LaneBlock)
            : Math.Max(LaneBlock, TrackHeightAt(_time));
        double lanes = _lanesTop + trackH;
        double line = LineBlockHeight;
        double stagePart = lanes + section + 1.0 + section + line + (comparingTarget ? LineGap + line : 0.0);
        double footerPart = section + 1.0 + section + StatsRowHeight;
        return (float)Math.Ceiling(stagePart + footerPart);
    }

    /// <summary>Estimated fallback height before a <see cref="TextEngine"/> has measured the text.</summary>
    public float EstimateHeight(double width, bool comparingTarget)
    {
        double section = _isNarrow ? NarrowSection : Section;
        int tokenCount = _timeline?.Plan.Tokens.Count ?? 22;
        double estChars = tokenCount * 5.2;
        double textW = Math.Max(120.0, _isNarrow ? width : width - LabelColumn - LabelGap);
        int estLines = Math.Max(1, (int)Math.Ceiling(estChars * 7.6 / textW));
        double legendH = _isNarrow ? LegendRow + LegendGap : 0.0;
        int slotsPerRow = Math.Max(1, (int)Math.Floor((textW + ColumnGap) / (SlotWidth + ColumnGap)));
        int estRows = Math.Max(1, (int)Math.Ceiling(_slotCount / (double)slotsPerRow));
        double lanes = legendH + RowsHeight(estRows);
        double line = _isNarrow
            ? NameLine + NarrowLabelGap + estLines * TextLine
            : Math.Max(estLines * TextLine, 3.0 + NameLine + 1.0 + MetaLine);
        double stagePart = lanes + section + 1.0 + section + line + (comparingTarget ? LineGap + line : 0.0);
        double footerPart = section + 1.0 + section + StatsRowHeight;
        return (float)Math.Ceiling(stagePart + footerPart);
    }

    private double RuleY => _lanesTop + TrackHeightAt(_time) + (_isNarrow ? NarrowSection : Section);
    private double OutputsTop => RuleY + 1.0 + (_isNarrow ? NarrowSection : Section);
    private double LineBlockHeight => _isNarrow
        ? NameLine + NarrowLabelGap + _lines * TextLine
        : Math.Max(_lines * TextLine, 3.0 + NameLine + 1.0 + MetaLine);
    private double LineTextTop(double lineTop) => _isNarrow ? lineTop + NameLine + NarrowLabelGap : lineTop;

    public void Render(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        EnsureLayout(engine, bounds.Width);
        EnsurePalette(tokens);

        double t = _time;
        float stageAlpha = (float)_stageOpacity;

        // 1. Stage section (dimmed to 0.5 during Loading / Error)
        DrawLaneNames(dc, engine, stageAlpha);
        DrawTrack(dc, engine, t, stageAlpha);
        dc.FillRect(new Rect(0f, (float)RuleY, bounds.Width, 1f), Alpha(_ruleFill, stageAlpha));
        DrawOutputs(dc, engine, bounds.Width, t, stageAlpha);

        // 2. Footer divider rule & 3 equal rolling statistics columns (always full opacity)
        double section = _isNarrow ? NarrowSection : Section;
        double outputsBottom = OutputsTop + LineBlockHeight + _compareOpen * (LineGap + LineBlockHeight);
        double footerRuleY = outputsBottom + section;
        dc.FillRect(new Rect(0f, (float)footerRuleY, bounds.Width, 1f), _ruleFill);

        double statsTop = footerRuleY + 1.0 + section;
        double colGap = _isNarrow ? NarrowStatColumnGap : StatColumnGap;
        float colW = (float)Math.Max(20.0, (bounds.Width - 2.0 * colGap) / 3.0);
        float c0 = 0f;
        float c1 = (float)(colW + colGap);
        float c2 = (float)(2.0 * (colW + colGap));

        _statSpeedup.Draw(dc, _text, engine, c0, (float)statsTop, colW, 1, "×", _labels.Speedup, tokens, _wall, _isTravel);
        _statAcceptance.Draw(dc, _text, engine, c1, (float)statsTop, colW, 0, "%", _labels.Acceptance, tokens, _wall, _isTravel);
        _statTokensPerPass.Draw(dc, _text, engine, c2, (float)statsTop, colW, 1, null, _labels.TokensPerPass, tokens, _wall, _isTravel);
    }

    // ------------------------------------------------------------------ Layout (1:1 SpeculativeDecodingStage.Layout.cs)

    internal void EnsureLayout(TextEngine engine, double width)
    {
        if (!_layoutDirty && Math.Abs(width - _layoutWidth) < 0.01)
        {
            return;
        }
        _layoutDirty = false;
        _layoutWidth = width;
        _text.EnsureEngine(engine);

        var probe = _text.Get(engine, "Ag", Body, medium: false);
        _textHeight = probe.Height > 1f ? probe.Height : 17.0;
        _textBaseline = SpeculativeDecodingTextCache.BaselineOf(probe);

        _trackX = _isNarrow ? 0.0 : LabelColumn + LabelGap;
        _trackWidth = Math.Max(ColumnMin, width - _trackX);
        _textX = _trackX;
        _textWidth = _trackWidth;

        // Narrow legend: dot, name, and detail per lane, wrapping to a second row when both do not fit.
        if (_isNarrow)
        {
            double first = LegendItemWidth(engine, _draftName, _draftDetail);
            double second = LegendItemWidth(engine, _targetName, _targetDetail);
            if (first + LegendItemGap + second <= width)
            {
                _legendTargetX = first + LegendItemGap;
                _legendTargetY = 0.0;
                _legendHeight = LegendRow;
            }
            else
            {
                _legendTargetX = 0.0;
                _legendTargetY = LegendRow + LegendRowGap;
                _legendHeight = LegendRow * 2.0 + LegendRowGap;
            }
            _lanesTop = _legendHeight + LegendGap;
        }
        else
        {
            _legendHeight = 0.0;
            _lanesTop = 0.0;
        }

        _slots = new Column[_slotCount];
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i] = new Column { Width = SlotWidth, Kind = CellKind.Slot };
        }
        Wrap(_slots);

        var plan = _timeline?.Plan ?? DecodePlan.Empty;
        _rounds = new Column[plan.Rounds.Count][];
        for (int r = 0; r < _rounds.Length; r++)
        {
            _rounds[r] = BuildColumns(engine, plan.Rounds[r]);
        }

        LayoutAnswer(engine, plan);
        BuildHeights();
    }

    private double LegendItemWidth(TextEngine engine, string name, string detail)
        => 10.0 + LegendInner + _text.Width(engine, name, Body, medium: true)
            + (detail.Length > 0 ? LegendInner + _text.Width(engine, detail, Small, medium: false) : 0.0);

    private Column[] BuildColumns(TextEngine engine, DecodePlanRound round)
    {
        int k = round.Count;
        var columns = new Column[k + (round.IsBonus ? 1 : 0)];
        string target = Display(round.Target);
        for (int j = 0; j < k; j++)
        {
            CellKind kind = j < round.Accepted
                ? CellKind.Accepted
                : j == round.Accepted
                    ? CellKind.Rejected
                    : CellKind.Discarded;
            string chip = Display(round.Drafts[j]);
            var column = new Column
            {
                Chip = chip,
                ChipWidth = _text.Width(engine, chip, Body, medium: false),
                Kind = kind,
            };
            double content = 0.0;
            if (kind == CellKind.Accepted)
            {
                content = 14.0;
            }
            else if (kind == CellKind.Rejected)
            {
                column.Cell = target;
                column.CellWidth = _text.Width(engine, target, Body, medium: false);
                content = 13.0 + 4.0 + column.CellWidth;
            }
            column.Width = Math.Min(_trackWidth, Math.Max(ColumnMin, Math.Max(column.ChipWidth, content) + 2.0 * ChipInset));
            columns[j] = column;
        }
        if (round.IsBonus)
        {
            double width = _text.Width(engine, target, Body, medium: false);
            columns[k] = new Column
            {
                Cell = target,
                CellWidth = width,
                Kind = CellKind.Bonus,
                Width = Math.Min(_trackWidth, Math.Max(ColumnMin, 13.0 + 4.0 + width + 2.0 * ChipInset)),
            };
        }
        Wrap(columns);
        return columns;
    }

    private void Wrap(Column[] columns)
    {
        double x = 0.0;
        double y = 0.0;
        int rows = 1;
        foreach (var column in columns)
        {
            if (x > 0.0 && x + column.Width > _trackWidth + 0.01)
            {
                x = 0.0;
                y += LaneBlock + WrapGap;
                rows++;
            }
            column.X = x;
            column.Y = y;
            column.Rows = rows;
            x += column.Width + ColumnGap;
        }
    }

    private void LayoutAnswer(TextEngine engine, DecodePlan plan)
    {
        int count = plan.Tokens.Count;
        _tokText = new string[count];
        _tokX = new double[count];
        _tokW = new double[count];
        _tokLine = new int[count];
        double space = _text.Width(engine, " ", Body, medium: false);
        if (space < 1.0) space = 4.0;

        for (int q = 0; q < count; q++)
        {
            _tokText[q] = Display(plan.Tokens[q]);
            _tokW[q] = _text.Width(engine, _tokText[q], Body, medium: false);
        }

        double x = 0.0;
        int line = 0;
        int i = 0;
        while (i < count)
        {
            int end = i + 1;
            double word = _tokW[i];
            while (end < count && !StartsWithSpace(plan.Tokens[end]))
            {
                word += _tokW[end];
                end++;
            }
            double lead = LeadingSpaces(plan.Tokens[i]) * space;
            if (x > 0.0 && x + lead + word > _textWidth + 0.01)
            {
                line++;
                x = 0.0;
            }
            if (x > 0.0)
            {
                x += lead;
            }
            for (int q = i; q < end; q++)
            {
                _tokX[q] = x;
                _tokLine[q] = line;
                x += _tokW[q];
            }
            i = end;
        }
        _lines = count == 0 ? 1 : line + 1;
    }

    private void BuildHeights()
    {
        var timeline = _timeline;
        if (timeline is null || timeline.Count == 0)
        {
            _heights = [];
            return;
        }
        var list = new List<(double At, double Height)>();
        void Add(double at, double height)
        {
            if (list.Count == 0 || Math.Abs(list[^1].Height - height) > 0.01)
            {
                list.Add((at, height));
            }
        }
        for (int r = 0; r < timeline.Count; r++)
        {
            var columns = _rounds[r];
            int k = timeline.Plan.Rounds[r].Count;
            Add(timeline.Start(r), RowsHeight(1));
            for (int j = 0; j < k; j++)
            {
                Add(timeline.ChipTime(r, j), RowsHeight(columns[j].Rows));
            }
            if (columns.Length > k)
            {
                Add(timeline.SweepEnd(r), RowsHeight(columns[k].Rows));
            }
        }
        Add(timeline.MainEnd, RowsHeight(1));
        _heights = list.ToArray();
    }

    private double TrackHeightAt(double t)
    {
        if (_showsSlots || _heights.Length == 0)
        {
            return _showsSlots && _slots.Length > 0 ? RowsHeight(_slots[^1].Rows) : LaneBlock;
        }
        double target = _heights[0].Height;
        if (!_isTravel)
        {
            foreach (var (at, height) in _heights)
            {
                if (at > t) break;
                target = height;
            }
            return target;
        }
        var spec = ArcMotionPresets.Smooth;
        double value = target;
        double velocity = 0.0;
        double since = _heights[0].At;
        for (int i = 1; i < _heights.Length; i++)
        {
            var (at, height) = _heights[i];
            if (at > t) break;
            var (x, v) = SpringSolver.Evaluate(spec, value - target, velocity, at - since);
            value = target + x;
            velocity = v;
            target = height;
            since = at;
        }
        var (dx, _) = SpringSolver.Evaluate(spec, value - target, velocity, Math.Max(0.0, t - since));
        double result = target + dx;
        return Math.Abs(result - target) < 0.05 ? target : result;
    }

    // ------------------------------------------------------------------ Rendering (1:1 SpeculativeDecodingStage.Render.cs)

    private void DrawLaneNames(DrawingContext dc, TextEngine engine, float alpha)
    {
        if (_isNarrow)
        {
            DrawLegendItem(dc, engine, 0.0, 0.0, _draftName, _draftDetail, _draftDot, 3f, alpha);
            DrawLegendItem(dc, engine, _legendTargetX, _legendTargetY, _targetName, _targetDetail, _targetDot, 5f, alpha);
            return;
        }
        DrawLaneName(dc, engine, _lanesTop, _draftName, _draftDetail, _draftDot, 3f, alpha);
        DrawLaneName(dc, engine, _lanesTop + Row + RowGap, _targetName, _targetDetail, _targetDot, 5f, alpha);
    }

    private void DrawLaneName(DrawingContext dc, TextEngine engine, double top, string name, string detail, Color dot, float radius, float alpha)
    {
        ArcSpecialParts.DrawCircle(dc, 5f, (float)(top + Row * 0.5), radius, Alpha(dot, alpha));
        float width = (float)(LabelColumn - 20.0);
        var nameLayout = _text.Get(engine, name, Body, medium: true, maxWidth: width);
        if (detail.Length == 0)
        {
            SpeculativeDecodingTextCache.Paint(dc, nameLayout, 20f, (float)(top + (Row - nameLayout.Height) * 0.5), _fg, alpha);
            return;
        }
        var detailLayout = _text.Get(engine, detail, Small, medium: false, maxWidth: width);
        const double block = 16.8 + 14.4;
        double y = top + (Row - block) * 0.5;
        SpeculativeDecodingTextCache.Paint(dc, nameLayout, 20f, (float)(y + (16.8 - nameLayout.Height) * 0.5), _fg, alpha);
        SpeculativeDecodingTextCache.Paint(dc, detailLayout, 20f, (float)(y + 16.8 + (14.4 - detailLayout.Height) * 0.5), _muted, alpha);
    }

    private void DrawLegendItem(DrawingContext dc, TextEngine engine, double x, double y, string name, string detail, Color dot, float radius, float alpha)
    {
        var nameLayout = _text.Get(engine, name, Body, medium: true, maxWidth: (float)Math.Max(1.0, _layoutWidth - x - 16.0));
        double nameTop = y + (LegendRow - nameLayout.Height) * 0.5;
        ArcSpecialParts.DrawCircle(dc, (float)(x + 5.0), (float)(y + LegendRow * 0.5), radius, Alpha(dot, alpha));
        SpeculativeDecodingTextCache.Paint(dc, nameLayout, (float)(x + 10.0 + LegendInner), (float)nameTop, _fg, alpha);
        if (detail.Length == 0)
        {
            return;
        }
        double detailX = x + 10.0 + LegendInner + nameLayout.Width + LegendInner;
        var detailLayout = _text.Get(engine, detail, Small, medium: false, maxWidth: (float)Math.Max(1.0, _layoutWidth - detailX));
        float baseDiff = SpeculativeDecodingTextCache.BaselineOf(nameLayout) - SpeculativeDecodingTextCache.BaselineOf(detailLayout);
        SpeculativeDecodingTextCache.Paint(dc, detailLayout, (float)detailX, (float)(nameTop + baseDiff), _muted, alpha);
    }

    private void DrawTrack(DrawingContext dc, TextEngine engine, double t, float alpha)
    {
        var timeline = _timeline;
        dc.Save();
        dc.ClipRect(new Rect((float)(_trackX - 4.0), (float)_lanesTop, (float)(_trackWidth + 4.0), (float)TrackHeightAt(t)));
        if (_showsSlots || timeline is null || timeline.Count == 0)
        {
            DrawSlots(dc, alpha);
        }
        else if (t >= timeline.MainEnd)
        {
            DrawSummary(dc, engine, timeline, t, alpha);
        }
        else
        {
            int r = timeline.RoundAt(t);
            if (r >= 0 && r < timeline.Count)
            {
                DrawRound(dc, engine, timeline, r, t, alpha);
            }
        }
        dc.Restore();
    }

    private void DrawSlots(DrawingContext dc, float alpha)
    {
        Color stroke = Alpha(_slotStroke, alpha);
        Color fill = Alpha(_cellFill, alpha);
        foreach (var slot in _slots)
        {
            float x = (float)(_trackX + slot.X);
            float y = (float)(_lanesTop + slot.Y);
            float w = (float)slot.Width;
            dc.StrokeRoundRect(new RoundRect(new Rect(x + 0.5f, y + 0.5f, w - 1f, (float)Row - 1f), (float)ChipRadius - 0.5f), stroke, s_dashed1);
            dc.FillRoundRect(new RoundRect(new Rect(x, y + (float)(Row + RowGap), w, (float)Row), (float)ChipRadius), fill);
        }
    }

    private void DrawSummary(DrawingContext dc, TextEngine engine, DecodeTimeline timeline, double t, float stageAlpha)
    {
        double alpha = SpeculativeDecodingEasing.Enter((t - timeline.MainEnd - SummaryDelay) / SummaryIn) * stageAlpha;
        if (alpha <= 0.005)
        {
            return;
        }
        int key = timeline.GetHashCode() ^ _labels.GetHashCode();
        if (key != _summaryKey)
        {
            _summaryKey = key;
            var plan = timeline.Plan;
            _summaryDrafts = _labels.DraftSummary(plan.Drafted, plan.Accepted);
            _summaryPasses = _labels.PassSummary(plan.Passes, plan.Tokens.Count);
        }
        var first = _text.Get(engine, _summaryDrafts, Body, medium: false, maxWidth: (float)_trackWidth);
        var second = _text.Get(engine, _summaryPasses, Body, medium: false, maxWidth: (float)_trackWidth);
        SpeculativeDecodingTextCache.Paint(dc, first, (float)_trackX, (float)(_lanesTop + (Row - first.Height) * 0.5), _secondary, (float)alpha);
        SpeculativeDecodingTextCache.Paint(dc, second, (float)_trackX, (float)(_lanesTop + Row + RowGap + (Row - second.Height) * 0.5), _secondary, (float)alpha);
    }

    private void DrawRound(DrawingContext dc, TextEngine engine, DecodeTimeline timeline, int r, double t, float stageAlpha)
    {
        var columns = _rounds[r];
        double settle = timeline.Settle(r);
        double exit = t >= settle ? 1.0 - SpeculativeDecodingEasing.Standard((t - settle) / ColumnOut) : 1.0;
        if (exit <= 0.005)
        {
            return;
        }
        double sweep = timeline.Sweep(r, t);
        if (!_isTravel)
        {
            // Reduced motion: the sweep steps a whole cell at a time, at the verdict.
            sweep = Math.Floor(sweep + 0.5);
        }
        for (int j = 0; j < columns.Length; j++)
        {
            var column = columns[j];
            double mount = column.Kind == CellKind.Bonus ? timeline.SweepEnd(r) : timeline.ChipTime(r, j);
            if (t < mount)
            {
                continue;
            }
            double enter = _isTravel ? SpeculativeDecodingEasing.Enter((t - mount) / ColumnIn) : 1.0;
            double x = _trackX + column.X - (_isTravel ? 4.0 * (1.0 - enter) : 0.0);
            double y = _lanesTop + column.Y;
            float colAlpha = (float)(enter * exit * stageAlpha);
            if (colAlpha <= 0.005f) continue;

            double verdict = column.Kind == CellKind.Bonus ? mount : timeline.VerdictTime(r, j);
            if (column.Kind != CellKind.Bonus)
            {
                DrawChip(dc, engine, column, x, y, t, mount, verdict, colAlpha);
            }
            DrawCell(dc, engine, column, j, x, y + Row + RowGap, t, sweep, verdict, colAlpha);
        }
    }

    private void DrawChip(
        DrawingContext dc,
        TextEngine engine,
        Column column,
        double x,
        double y,
        double t,
        double mount,
        double verdict,
        float colAlpha)
    {
        bool judged = t >= verdict;
        double v = judged ? SpeculativeDecodingEasing.Standard((t - verdict) / VerdictIn) : 0.0;
        var rect = new Rect((float)(x + 0.5), (float)(y + 0.5), (float)(column.Width - 1.0), (float)(Row - 1.0));
        var box = new RoundRect(rect, (float)(ChipRadius - 0.5));
        float chipAlpha = colAlpha * (float)(column.Kind == CellKind.Discarded ? 1.0 - 0.7 * v : 1.0);
        if (chipAlpha <= 0.005f) return;

        double ghost = column.Kind == CellKind.Discarded ? 1.0 : 1.0 - v;
        if (ghost > 0.005)
        {
            float ga = chipAlpha * (float)ghost;
            dc.FillRoundRect(box, Alpha(_ghostFill, ga));
            dc.StrokeRoundRect(box, Alpha(_ghostStroke, ga), s_dashed1);
        }
        if (v > 0.005 && column.Kind is CellKind.Accepted or CellKind.Rejected)
        {
            float va = chipAlpha * (float)v;
            bool accepted = column.Kind == CellKind.Accepted;
            dc.FillRoundRect(box, Alpha(accepted ? _acceptedFill : _rejectedFill, va));
            dc.StrokeRoundRect(box, Alpha(accepted ? _acceptedStroke : _rejectedStroke, va), accepted ? s_solid1 : s_dashed1);
        }

        double maxWidth = column.Width - 2.0 * ChipInset;
        double width = Math.Min(column.ChipWidth, maxWidth);
        double left = x + (column.Width - width) * 0.5;
        double top = y + (Row - _textHeight) * 0.5;
        double settled = judged ? SpeculativeDecodingEasing.Standard((t - verdict) / TextSettle) : 0.0;
        Color finalColor = column.Kind == CellKind.Rejected ? _muted : _fg;
        var chipLayout = _text.Get(engine, column.Chip, Body, medium: false, maxWidth: (float)(maxWidth + 0.5));

        if (settled < 0.999)
        {
            SpeculativeDecodingTextCache.Paint(dc, chipLayout, (float)left, (float)top, _ghost, chipAlpha * (float)(1.0 - settled));
        }
        if (settled > 0.001)
        {
            SpeculativeDecodingTextCache.Paint(dc, chipLayout, (float)left, (float)top, finalColor, chipAlpha * (float)settled);
        }
        if (_isTravel && settled < 0.999)
        {
            DrawShimmer(dc, chipLayout, left, top, width, t - mount - ShimmerDelay, chipAlpha * (1.0 - settled));
        }
        if (judged && column.Kind == CellKind.Rejected)
        {
            double p = _isTravel ? SpeculativeDecodingEasing.Enter((t - verdict) / StrikeIn) : 1.0;
            float sw = (float)((width + 4.0) * p);
            if (sw > 0.2f)
            {
                var strike = new Rect((float)(left - 2.0), (float)(top + _textHeight * 0.5 - UnderlineThickness * 0.5), sw, (float)UnderlineThickness);
                dc.FillRoundRect(new RoundRect(strike, 1f), Alpha(_strikeFill, chipAlpha));
            }
        }
    }

    private void DrawShimmer(DrawingContext dc, TextLayout layout, double left, double top, double width, double since, double alpha)
    {
        if (since < 0.0 || alpha <= 0.005)
        {
            return;
        }
        double phase = since % ShimmerPeriod;
        if (phase >= ShimmerSweep)
        {
            return;
        }
        double band = BandEm * Body;
        double start = left - band + (width + band) * (phase / ShimmerSweep);
        double strip = band / BandStrips;
        for (int i = 0; i < BandStrips; i++)
        {
            double a = start + i * strip;
            double l = Math.Max(a, left);
            double r = Math.Min(a + strip, left + width);
            if (r <= l) continue;
            double weight = Bell((i + 0.5) / BandStrips) * alpha;
            if (weight < 0.02) continue;
            dc.Save();
            dc.ClipRect(new Rect((float)l, (float)(top - 2.0), (float)(r - l), (float)(_textHeight + 4.0)));
            SpeculativeDecodingTextCache.Paint(dc, layout, (float)left, (float)top, _fg, (float)weight);
            dc.Restore();
        }
    }

    private void DrawCell(
        DrawingContext dc,
        TextEngine engine,
        Column column,
        int j,
        double x,
        double y,
        double t,
        double sweep,
        double verdict,
        float colAlpha)
    {
        var rect = new Rect((float)x, (float)y, (float)column.Width, (float)Row);
        var box = new RoundRect(rect, (float)ChipRadius);
        if (column.Kind == CellKind.Bonus)
        {
            dc.FillRoundRect(box, Alpha(_bonusFill, colAlpha));
            DrawCellWord(dc, engine, SpeculativeDecodingStatusIcon.None, isBonus: true, column, x, y, 0.0, colAlpha);
            return;
        }
        dc.FillRoundRect(box, Alpha(_cellFill, colAlpha));
        double fill = Math.Clamp(sweep - j, 0.0, 1.0);
        if (fill > 0.005)
        {
            dc.Save();
            dc.ClipRoundRect(box);
            Color sweepColor = column.Kind == CellKind.Discarded ? _discardFill : _targetFill;
            dc.FillRect(new Rect((float)x, (float)y, (float)(column.Width * fill), (float)Row), Alpha(sweepColor, colAlpha));
            dc.Restore();
        }
        if (t < verdict || column.Kind == CellKind.Discarded)
        {
            return;
        }
        double c = SpeculativeDecodingEasing.Enter((t - verdict) / VerdictIn);
        double dy = _isTravel ? 2.0 * (1.0 - c) : 0.0;
        float va = colAlpha * (float)c;
        if (va <= 0.005f) return;

        if (column.Kind == CellKind.Accepted)
        {
            SpeculativeDecodingIcons.DrawCheck(dc, (float)(x + (column.Width - 14.0) * 0.5), (float)(y + (Row - 14.0) * 0.5 + dy), 14f, Alpha(_success, va), 2f);
        }
        else
        {
            DrawCellWord(dc, engine, SpeculativeDecodingStatusIcon.None, isBonus: false, column, x, y, dy, va);
        }
    }

    private void DrawCellWord(
        DrawingContext dc,
        TextEngine engine,
        SpeculativeDecodingStatusIcon _,
        bool isBonus,
        Column column,
        double x,
        double y,
        double dy,
        float alpha)
    {
        double maxWidth = Math.Max(1.0, column.Width - 2.0 * ChipInset - 17.0);
        double word = Math.Min(column.CellWidth, maxWidth);
        double left = x + (column.Width - (17.0 + word)) * 0.5;
        float iconX = (float)left;
        float iconY = (float)(y + (Row - 13.0) * 0.5 + dy);
        if (isBonus)
        {
            SpeculativeDecodingIcons.DrawPlus(dc, iconX, iconY, 13f, Alpha(_target, alpha), 2f);
        }
        else
        {
            SpeculativeDecodingIcons.DrawX(dc, iconX, iconY, 13f, Alpha(_danger, alpha), 2f);
        }
        var wordLayout = _text.Get(engine, column.Cell, Body, medium: false, maxWidth: (float)(maxWidth + 0.5));
        SpeculativeDecodingTextCache.Paint(dc, wordLayout, (float)(left + 17.0), (float)(y + (Row - _textHeight) * 0.5 + dy), _fg, alpha);
    }

    // ------------------------------------------------------------------ Outputs (Answer + Target-Only Race)

    private void DrawOutputs(DrawingContext dc, TextEngine engine, float boundsWidth, double t, float stageAlpha)
    {
        double top = OutputsTop;
        DrawLine(dc, engine, top, main: true, t, stageAlpha);
        if (_compareOpen <= 0.001)
        {
            return;
        }
        double line = LineBlockHeight;
        double second = top + line + LineGap;
        double visible = _compareOpen * (LineGap + line) - LineGap;
        if (visible <= 0.0)
        {
            return;
        }
        dc.Save();
        dc.ClipRect(new Rect(0f, (float)second, boundsWidth, (float)(visible + UnderlineOffset + 2.0)));
        DrawLine(dc, engine, second, main: false, t, stageAlpha * (float)_compareOpen);
        dc.Restore();
    }

    private void DrawLine(DrawingContext dc, TextEngine engine, double top, bool main, double t, float alpha)
    {
        var timeline = _timeline;
        int count = timeline?.Plan.Tokens.Count ?? 0;
        bool running = !_showsSlots && timeline is not null;

        double nameTop = (_isNarrow ? top : top + 3.0) + (NameLine - _textHeight) * 0.5;
        double nameBaseline;
        if (main)
        {
            double since = _wall - _labelSwapWall;
            var current = _text.Get(engine, _compareLabel ? _labels.Speculative : _labels.Output, Body, medium: true, maxWidth: (float)LabelColumn);
            nameBaseline = nameTop + SpeculativeDecodingTextCache.BaselineOf(current);
            if (since >= 0.0 && since < 0.16)
            {
                var previous = _text.Get(engine, _compareLabel ? _labels.Output : _labels.Speculative, Body, medium: true, maxWidth: (float)LabelColumn);
                double outAlpha = 1.0 - Math.Clamp(since / 0.1, 0.0, 1.0);
                if (outAlpha > 0.005)
                {
                    SpeculativeDecodingTextCache.Paint(dc, previous, 0f, (float)nameTop, _fg, alpha * (float)outAlpha);
                }
                double inAlpha = SpeculativeDecodingEasing.Enter(since / 0.16);
                SpeculativeDecodingTextCache.Paint(dc, current, 0f, (float)(nameTop + (_isTravel ? 2.0 * (1.0 - inAlpha) : 0.0)), _fg, alpha * (float)inAlpha);
            }
            else
            {
                SpeculativeDecodingTextCache.Paint(dc, current, 0f, (float)nameTop, _fg, alpha);
            }
        }
        else
        {
            var name = _text.Get(engine, _labels.TargetOnly, Body, medium: true, maxWidth: (float)LabelColumn);
            SpeculativeDecodingTextCache.Paint(dc, name, 0f, (float)nameTop, _fg, alpha);
            nameBaseline = nameTop + SpeculativeDecodingTextCache.BaselineOf(name);
        }

        int passes = !running ? 0 : main ? timeline!.SettledAt(t) : timeline!.CompareWritten(t);
        bool done = running && (main ? t >= timeline!.MainEnd && timeline.Count > 0 : count > 0 && passes >= count);
        var meta = _text.Get(engine, MetaText(main, passes), Small, medium: false);
        double metaWidth = meta.Width + (done ? 17.0 : 0.0);
        double metaX;
        double metaTop;
        if (_isNarrow)
        {
            metaX = Math.Max(0.0, _layoutWidth - metaWidth);
            metaTop = nameBaseline - SpeculativeDecodingTextCache.BaselineOf(meta);
        }
        else
        {
            metaX = 0.0;
            metaTop = top + 3.0 + NameLine + 1.0 + (MetaLine - meta.Height) * 0.5;
        }
        if (done)
        {
            SpeculativeDecodingIcons.DrawCheck(dc, (float)metaX, (float)(metaTop + (meta.Height - 13.0) * 0.5), 13f, Alpha(_success, alpha), 2f);
            metaX += 17.0;
        }
        SpeculativeDecodingTextCache.Paint(dc, meta, (float)metaX, (float)metaTop, _muted, alpha);

        if (!running)
        {
            return;
        }
        double textTop = LineTextTop(top);
        for (int q = 0; q < count; q++)
        {
            DrawToken(dc, engine, timeline!, q, textTop, main, t, alpha);
        }
    }

    private void DrawToken(
        DrawingContext dc,
        TextEngine engine,
        DecodeTimeline timeline,
        int q,
        double textTop,
        bool main,
        double t,
        float lineAlpha)
    {
        double landed = main ? timeline.LandTime(q) : timeline.CompareTime(q);
        double since = t - landed;
        double alpha;
        double underline;
        double dx = 0.0;
        double dy = 0.0;
        double slotX = _textX + _tokX[q];
        double top = textTop + _tokLine[q] * TextLine + (TextLine - _textHeight) * 0.5;

        if (since >= 0.0)
        {
            alpha = SpeculativeDecodingEasing.Enter(since / TokenIn);
            underline = SpeculativeDecodingEasing.Standard((since - UnderlineDelay) / UnderlineIn);
            if (main && _isTravel)
            {
                // Critically damped spring from the chip (or the cell) to the token's place in the answer.
                double f = (1.0 + FlightOmega * since) * Math.Exp(-FlightOmega * since);
                var (sx, sy) = Source(timeline, q, slotX, top);
                dx = sx * f;
                dy = sy * f;
                if (Math.Abs(dx) < 0.15 && Math.Abs(dy) < 0.15)
                {
                    dx = 0.0;
                    dy = 0.0;
                }
            }
        }
        else if (main && _fadeFrom >= 0.0 && landed <= _fadeFrom)
        {
            alpha = 1.0 - Math.Clamp((_wall - _fadeWall) / TokenIn, 0.0, 1.0);
            underline = 1.0;
        }
        else
        {
            return;
        }

        float effAlpha = (float)(alpha * lineAlpha);
        if (effAlpha <= 0.005f)
        {
            return;
        }
        var tokLayout = _text.Get(engine, _tokText[q], Body, medium: false);
        SpeculativeDecodingTextCache.Paint(dc, tokLayout, (float)(slotX + dx), (float)(top + dy), _fg, effAlpha);
        if (underline > 0.005 && _tokW[q] > 0.0)
        {
            bool byDraft = main && timeline.Plan.ByDraft[q];
            Color ulColor = Alpha(byDraft ? _draftUnderline : _targetUnderline, effAlpha * (float)underline);
            dc.FillRect(
                new Rect(
                    (float)(slotX + dx),
                    (float)(top + dy + _textBaseline + UnderlineOffset - UnderlineThickness * 0.5),
                    (float)_tokW[q],
                    (float)UnderlineThickness),
                ulColor);
        }
    }

    private (double X, double Y) Source(DecodeTimeline timeline, int q, double slotX, double slotTop)
    {
        var plan = timeline.Plan;
        int r = plan.RoundOf(q);
        var round = plan.Rounds[r];
        var columns = _rounds[r];
        int i = q - round.Start;
        double left;
        double top;
        if (i < round.Accepted)
        {
            var column = columns[i];
            double width = Math.Min(column.ChipWidth, column.Width - 2.0 * ChipInset);
            left = _trackX + column.X + (column.Width - width) * 0.5;
            top = _lanesTop + column.Y + (Row - _textHeight) * 0.5;
        }
        else
        {
            var column = columns[round.IsBonus ? round.Count : round.Accepted];
            double word = Math.Min(column.CellWidth, Math.Max(1.0, column.Width - 2.0 * ChipInset - 17.0));
            left = _trackX + column.X + (column.Width - (17.0 + word)) * 0.5 + 17.0;
            top = _lanesTop + column.Y + Row + RowGap + (Row - _textHeight) * 0.5;
        }
        return (left - slotX, top - slotTop);
    }

    private string MetaText(bool main, int passes)
    {
        if (main)
        {
            if (passes != _metaCount)
            {
                _metaCount = passes;
                _metaText = _labels.PassCount(passes);
            }
            return _metaText;
        }
        if (passes != _compareCount)
        {
            _compareCount = passes;
            _compareText = _labels.PassCount(passes);
        }
        return _compareText;
    }

    // ------------------------------------------------------------------ Palette (1:1 OKLCH / OKLab mixing)

    private void EnsurePalette(ArcDesignTokens tokens)
    {
        if (_paletteBuilt &&
            _cachedSurface == tokens.Surface &&
            _cachedSeries1 == tokens.Series1 &&
            _cachedSeries2 == tokens.Series2)
        {
            return;
        }
        _paletteBuilt = true;
        _cachedSurface = tokens.Surface;
        _cachedSeries1 = tokens.Series1;
        _cachedSeries2 = tokens.Series2;

        Color surface = tokens.Surface;
        bool dark = Oklch.FromColor(surface).L < 0.5;
        _draft = tokens.Series2;
        if (dark)
        {
            // Series2 is deep in dark mode; lift it to the lightness the lanes need (L >= 0.658, C <= 0.16).
            var (l, c, h) = Oklch.FromColor(_draft);
            _draft = Oklch.ToColor(Math.Max(l, 0.658), Math.Min(c, 0.16), h);
        }
        _target = tokens.Series1;
        _fg = tokens.Foreground;
        _secondary = tokens.TextSecondary;
        _muted = tokens.TextMuted;
        _ghost = Oklch.MixOklab(_muted, _fg, 0.12);
        _success = tokens.Success;
        _danger = tokens.Danger;

        _ghostFill = Oklch.WithAlpha(_draft, 0.06);
        _acceptedFill = Oklch.MixOklab(surface, _draft, 0.11);
        _rejectedFill = Oklch.WithAlpha(_danger, 0.06);
        _targetFill = Oklch.WithAlpha(_target, 0.16);
        _discardFill = Oklch.WithAlpha(_muted, 0.10);
        _bonusFill = Oklch.MixOklab(surface, _target, 0.16);
        _cellFill = tokens.SurfaceMuted;
        _ruleFill = tokens.Border;
        _strikeFill = _danger;
        _draftDot = _draft;
        _targetDot = _target;
        _draftUnderline = Oklch.WithAlpha(_draft, 0.6);
        _targetUnderline = Oklch.WithAlpha(_target, 0.7);
        _ghostStroke = Oklch.WithAlpha(_draft, 0.6);
        _acceptedStroke = Oklch.WithAlpha(_draft, 0.42);
        _rejectedStroke = Oklch.WithAlpha(_danger, 0.55);
        _slotStroke = tokens.BorderStrong;
    }

    private static Color Alpha(Color color, float factor)
        => factor >= 0.999f ? color : ArcSpecialParts.WithAlpha(color, color.A * factor);

    private static bool StartsWithSpace(string text) => text.Length > 0 && char.IsWhiteSpace(text[0]);

    private static int LeadingSpaces(string text)
    {
        int n = 0;
        while (n < text.Length && char.IsWhiteSpace(text[n]))
        {
            n++;
        }
        return n;
    }

    internal static string Display(string text) => text.Trim();

    /// <summary>Bell profile across the shimmer band: 0, 0.5, 0.9, 1, 0.9, 0.5, 0 at sixths.</summary>
    internal static double Bell(double p)
    {
        ReadOnlySpan<double> stops = [0.0, 0.5, 0.9, 1.0, 0.9, 0.5, 0.0];
        double x = Math.Clamp(p, 0.0, 1.0) * 6.0;
        int i = Math.Min(5, (int)x);
        return stops[i] + (stops[i + 1] - stops[i]) * (x - i);
    }
}
