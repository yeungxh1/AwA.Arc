using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild Bar &amp; Line chart engine for <see cref="AskYourData"/>
/// (1:1 port of official <c>TKCode.Arc.AskYourDataChart</c>):
/// <list type="bullet">
///   <item>Nice value axis from 0 with crisp gridlines and right-aligned Y-axis ticks in a dynamic left gutter.</item>
///   <item>X-axis category labels thinned by <see cref="AskYourDataFormat.LabelStride"/> (<c>46 px</c> minimum gap).</item>
///   <item>Stacked bars (with 1 px surface seam) or grouped side-by-side bars rising in <c>320 ms</c> + up to <c>180 ms</c> stagger.</item>
///   <item>Line chart with 2 px round-cap/join strokes drawing left-to-right in <c>460 ms</c>.</item>
///   <item>Interactive pointer &amp; keyboard column spotlight (<c>SurfaceMuted</c>), dashed crosshair + ringed dots on Line view, and auto-flipping floating tooltip card (<c>SurfaceRaised</c> + <c>Border</c>).</item>
///   <item>Cached <see cref="TextLayout"/>s and <see cref="VectorPath"/>s — 0 per-frame DOM rebuilds and minimal per-frame allocation.</item>
/// </list>
/// </summary>
internal sealed class AskYourDataChartEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private const float TopPad = 8f;
    private const float BottomPad = 22f;
    private const float GutterGap = 8f;
    private const float TipPad = 10f;
    internal bool Analytics { get; set; }
    private float TipRow => Analytics ? 23f : 18f;
    private float LabelFontSize => Analytics ? 12f : 11f;

    private readonly List<(TextLayout Layout, float Y)> _ticks = new(8);
    private readonly List<(TextLayout Layout, float X)> _xLabels = new(16);
    private readonly List<VectorPath> _lines = new(6);
    private readonly List<Point[]> _points = new(6);
    private readonly List<Color> _seriesColors = new(6);
    private readonly List<(TextLayout Label, TextLayout Value, Color Swatch, bool HasSwatch)> _tipRows = new(8);

    private TextLayout? _tipTitle;
    private Size _tipSize;

    private AskYourDataResult? _result;
    private AskYourDataChartKind _kind = AskYourDataChartKind.Bar;
    private AskYourDataLabels _labels = AskYourDataLabels.Default;

    private bool _layoutValid;
    private float _layoutW;
    private float _layoutH;
    private uint _paletteStamp;
    private TextEngine? _lastEngine;

    private Rect _plot;
    private float _band;
    private double _top = 1.0;
    private int? _active;
    private bool _focused;

    private double _buildTime;
    private bool _building;

    public int PaintCount { get; private set; }
    public int? ActiveIndex => _active;
    public Rect PlotRect => _plot;
    public double AxisTop => _top;
    public int LabelStride { get; private set; } = 1;
    public bool TooltipOnRight { get; private set; } = true;
    public bool IsFocused { get => _focused; set => _focused = value; }

    public double BuildSeconds
    {
        get
        {
            if (_kind == AskYourDataChartKind.Line) return AskYourDataToken.LineDrawSeconds;
            int n = Math.Max(1, _result?.Categories.Count ?? 1);
            return AskYourDataToken.BarRiseSeconds + Stagger * (n - 1);
        }
    }

    private double Stagger
    {
        get
        {
            int n = _result?.Categories.Count ?? 1;
            return n <= 1 ? 0.0 : Math.Min(0.03, AskYourDataToken.MaxStaggerSeconds / (n - 1));
        }
    }

    public double BuildProgress => BuildSeconds <= 0.0 ? 1.0 : Math.Clamp(_buildTime / BuildSeconds, 0.0, 1.0);
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _building;
    public Func<double, string> Format => _result?.FormatValue ?? AskYourDataFormat.Value;

    private bool HasData => _result is { HasData: true };
    private bool StackedBars => _kind == AskYourDataChartKind.Bar && _result is { Stacked: true };

    public void Configure(AskYourDataResult? result, AskYourDataChartKind kind, AskYourDataLabels labels)
    {
        bool changed = !ReferenceEquals(_result, result) || _kind != kind || !ReferenceEquals(_labels, labels);
        _result = result;
        _kind = kind;
        _labels = labels ?? AskYourDataLabels.Default;
        if (changed)
        {
            _active = null;
            _layoutValid = false;
            ClearTooltip();
        }
    }

    public void Replay(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            _buildTime = BuildSeconds;
            _building = false;
            return;
        }
        _buildTime = 0.0;
        _building = HasData;
    }

    public void SnapBuildComplete()
    {
        _buildTime = BuildSeconds;
        _building = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_building) return false;
        if (level != ArcMotionLevel.Full)
        {
            _buildTime = BuildSeconds;
            _building = false;
            return true;
        }
        _buildTime += dt;
        if (_buildTime >= BuildSeconds)
        {
            _buildTime = BuildSeconds;
            _building = false;
        }
        return true;
    }

    public bool SetActive(int? index)
    {
        if (index is { } i && (!HasData || i < 0 || i >= _result!.Categories.Count))
        {
            index = null;
        }
        if (_active == index) return false;
        _active = index;
        ClearTooltip();
        return true;
    }

    public int IndexAt(float localX)
    {
        int n = _result?.Categories.Count ?? 0;
        if (n == 0 || _band <= 0f) return -1;
        return Math.Clamp((int)MathF.Floor((localX - _plot.X) / _band), 0, n - 1);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        PaintCount++;
        float w = contentBox.Width;
        float h = contentBox.Height;
        if (w <= 1f || h <= 1f) return;

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);

        if (_result is not { HasData: true } result)
        {
            dc.Restore();
            return;
        }

        EnsureLayout(w, h, engine, tokens);
        if (_plot.Width <= 1f)
        {
            dc.Restore();
            return;
        }

        // Active column spotlight
        if (_active is { } active)
        {
            float hx = _plot.X + _band * active;
            dc.FillRoundRect(
                new RoundRect(new Rect(hx + 1f, _plot.Y - 4f, MathF.Max(0f, _band - 2f), _plot.Height + 4f), 6f),
                tokens.SurfaceMuted);
        }

        // Gridlines & Y-axis ticks
        var gridStroke = new Stroke(1f);
        for (int i = 0; i < _ticks.Count; i++)
        {
            var (layout, y) = _ticks[i];
            float snapped = MathF.Round(y) + 0.5f;
            dc.DrawLine(new Point(_plot.X, snapped), new Point(_plot.Right, snapped), tokens.BorderSubtle, gridStroke);
            layout.Paint(dc, new Point(_plot.X - GutterGap - layout.Width, y - layout.Height * 0.5f));
        }

        // X-axis category labels
        for (int i = 0; i < _xLabels.Count; i++)
        {
            var (layout, x) = _xLabels[i];
            float left = Math.Clamp(x - layout.Width * 0.5f, 0f, MathF.Max(0f, w - layout.Width));
            layout.Paint(dc, new Point(left, _plot.Bottom + (Analytics ? 2f : 6f)));
        }

        // Bars or Lines
        double t = _building ? _buildTime : BuildSeconds;
        if (_kind == AskYourDataChartKind.Line)
        {
            PaintLines(dc, t, tokens);
        }
        else
        {
            PaintBars(dc, result, t);
        }

        // Tooltip
        if (_active is { } tipIdx)
        {
            EnsureTooltip(engine, tokens);
            if (_tipTitle is not null)
            {
                PaintTooltip(dc, tipIdx, w, tokens);
            }
        }

        // Keyboard focus ring
        if (_focused)
        {
            dc.StrokeRoundRect(
                new RoundRect(new Rect(1f, 1f, MathF.Max(0f, w - 2f), MathF.Max(0f, h - 2f)), 10f),
                tokens.FocusRing,
                new Stroke(2f));
        }

        dc.Restore();
    }

    private void PaintBars(DrawingContext dc, AskYourDataResult result, double t)
    {
        int n = result.Categories.Count;
        int seriesCount = result.Series.Count;
        double stagger = Stagger;
        double rise = AskYourDataToken.BarRiseSeconds;
        bool stacked = result.Stacked;

        float groupWidth = stacked
            ? MathF.Min(_band * 0.6f, 40f)
            : MathF.Min(_band * 0.76f, 18f * seriesCount + 2f * (seriesCount - 1));
        float gap = stacked ? 0f : MathF.Min(2f, groupWidth / seriesCount * 0.2f);
        float barWidth = stacked ? groupWidth : (groupWidth - gap * (seriesCount - 1)) / seriesCount;

        for (int i = 0; i < n; i++)
        {
            double p = Math.Clamp((t - i * stagger) / rise, 0.0, 1.0);
            if (p <= 0.0) continue;

            float eased = (float)AskYourDataToken.EaseRise(p);
            float left = CenterOf(i) - groupWidth * 0.5f;
            float baseY = _plot.Bottom;

            for (int s = 0; s < seriesCount; s++)
            {
                double val = AskYourDataFormat.ValueAt(result.Series[s], i);
                float barH = (float)Math.Clamp(val / _top, 0.0, 1.0) * _plot.Height * eased;
                if (barH <= 0.1f) continue;

                var color = Analytics && _active is { } index && index != i
                    ? ArcSpecialAiParts.WithAlpha(_seriesColors[s], .48f) : _seriesColors[s];
                if (stacked)
                {
                    float seam = barH > 3f && baseY < _plot.Bottom ? 1f : 0f;
                    dc.FillRoundRect(
                        new RoundRect(new Rect(left, baseY - barH, barWidth, MathF.Max(0f, barH - seam)), Analytics ? (s + 1 == seriesCount ? 3f : 0f) : 2f),
                        color);
                    baseY -= barH;
                }
                else
                {
                    float x = left + s * (barWidth + gap);
                    dc.FillRoundRect(
                        new RoundRect(new Rect(x, _plot.Bottom - barH, barWidth, barH), 2f),
                        color);
                }
            }
        }
    }

    private void PaintLines(DrawingContext dc, double t, ArcDesignTokens tokens)
    {
        double p = AskYourDataToken.EaseRise(Math.Clamp(t / AskYourDataToken.LineDrawSeconds, 0.0, 1.0));
        float clipW = _plot.X + (_plot.Width + 8f) * (float)p;

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, clipW, _layoutH));
        var lineStroke = new Stroke(2f, StrokeCap.Round, StrokeJoin.Round);
        for (int s = 0; s < _lines.Count; s++)
        {
            dc.StrokePath(_lines[s], _seriesColors[s], lineStroke);
        }
        dc.Restore();

        if (_active is { } idx && p >= 0.999)
        {
            float x = CenterOf(idx);
            // Dashed vertical crosshair
            var hairStroke = new Stroke(1f);
            float dashY = _plot.Y;
            while (dashY < _plot.Bottom)
            {
                float nextY = MathF.Min(_plot.Bottom, dashY + 3f);
                dc.DrawLine(new Point(x, dashY), new Point(x, nextY), tokens.TextMuted, hairStroke);
                dashY += 6f;
            }

            // Ringed data dots
            var ringStroke = new Stroke(2f);
            for (int s = 0; s < _points.Count; s++)
            {
                if (idx >= _points[s].Length) continue;
                var pt = _points[s][idx];
                ArcSpecialAiParts.DrawCircle(dc, pt.X, pt.Y, 4f, _seriesColors[s]);
                ArcSpecialAiParts.StrokeCircle(dc, pt.X, pt.Y, 4f, tokens.Surface, ringStroke);
            }
        }
    }

    private void PaintTooltip(DrawingContext dc, int index, float width, ArcDesignTokens tokens)
    {
        float center = CenterOf(index);
        float right = center + _band * 0.5f + 6f;
        TooltipOnRight = right + _tipSize.Width <= width;
        float x = TooltipOnRight ? right : MathF.Max(0f, center - _band * 0.5f - 6f - _tipSize.Width);
        var box = new Rect(x, _plot.Y, _tipSize.Width, _tipSize.Height);
        var rr = new RoundRect(box, 10f);

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(rr, tokens.Border, new Stroke(1f));

        float y = box.Y + TipPad;
        _tipTitle!.Paint(dc, new Point(box.X + TipPad, y + (TipRow - _tipTitle.Height) * 0.5f));

        for (int i = 0; i < _tipRows.Count; i++)
        {
            var (label, value, swatch, hasSwatch) = _tipRows[i];
            y += TipRow;
            if (hasSwatch)
            {
                dc.FillRoundRect(new RoundRect(new Rect(box.X + TipPad, y + TipRow * 0.5f - 4f, 8f, 8f), 2f), swatch);
            }
            label.Paint(dc, new Point(box.X + TipPad + 14f, y + (TipRow - label.Height) * 0.5f));
            value.Paint(dc, new Point(box.Right - TipPad - value.Width, y + (TipRow - value.Height) * 0.5f));
        }
    }

    private void EnsureLayout(float w, float h, TextEngine engine, ArcDesignTokens tokens)
    {
        uint stamp = (uint)(tokens.Surface.GetHashCode() ^ (tokens.Series1.GetHashCode() * 397) ^ (tokens.TextMuted.GetHashCode() * 17));
        if (_layoutValid && MathF.Abs(_layoutW - w) < 0.5f && MathF.Abs(_layoutH - h) < 0.5f
            && _paletteStamp == stamp && ReferenceEquals(_lastEngine, engine))
        {
            return;
        }

        _layoutValid = true;
        _layoutW = w;
        _layoutH = h;
        _paletteStamp = stamp;
        _lastEngine = engine;

        _ticks.Clear();
        _xLabels.Clear();
        _lines.Clear();
        _points.Clear();
        _seriesColors.Clear();
        ClearTooltip();

        if (_result is not { HasData: true } result)
        {
            _plot = default;
            return;
        }

        var format = Format;
        var (top, step) = AskYourDataFormat.NiceScale(AskYourDataFormat.DataMaximum(result, StackedBars));
        _top = top;

        var axisStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = LabelFontSize,
            FontWeight = FontWeight.Normal,
            Color = tokens.TextMuted,
            Features = s_tabular,
        };
        var axisPara = new ParagraphStyle { TextStyle = axisStyle, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap };

        var tickTemp = new List<(TextLayout Layout, double Val)>(8);
        float gutter = 0f;
        for (double v = 0.0; v <= top + step * 0.5; v += step)
        {
            var tl = engine.CreateLayout(format(v), axisPara, float.PositiveInfinity);
            if (tl.Width > gutter) gutter = tl.Width;
            tickTemp.Add((tl, v));
        }

        if (Analytics) gutter = MathF.Max(36f, gutter);
        _plot = new Rect(
            gutter + GutterGap,
            TopPad,
            MathF.Max(1f, w - gutter - GutterGap - (Analytics ? 0f : 2f)),
            MathF.Max(1f, h - TopPad - (Analytics ? 20f : BottomPad)));

        for (int i = 0; i < tickTemp.Count; i++)
        {
            _ticks.Add((tickTemp[i].Layout, YOf(tickTemp[i].Val)));
        }

        int n = result.Categories.Count;
        _band = _plot.Width / n;
        LabelStride = AskYourDataFormat.LabelStride(_band, AskYourDataToken.LabelGap);

        for (int i = 0; i < n; i += LabelStride)
        {
            var tl = engine.CreateLayout(result.Categories[i], axisPara, float.PositiveInfinity);
            _xLabels.Add((tl, CenterOf(i)));
        }

        for (int s = 0; s < result.Series.Count; s++)
        {
            var sr = result.Series[s];
            _seriesColors.Add(ArcSpecialAiParts.SeriesColor(tokens, s, sr.Color));

            var pts = new Point[n];
            var pb = new PathBuilder();
            for (int i = 0; i < n; i++)
            {
                pts[i] = new Point(CenterOf(i), YOf(AskYourDataFormat.ValueAt(sr, i)));
                if (i == 0) pb.MoveTo(pts[i].X, pts[i].Y);
                else pb.LineTo(pts[i].X, pts[i].Y);
            }
            _points.Add(pts);
            _lines.Add(pb.ToPath());
        }
    }

    private void EnsureTooltip(TextEngine engine, ArcDesignTokens tokens)
    {
        if (_tipTitle is not null) return;
        if (_active is not { } i || _result is not { HasData: true } result || i >= result.Categories.Count) return;

        var format = Format;
        var titlePara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = LabelFontSize,
                FontWeight = FontWeight.SemiBold,
                Color = tokens.Foreground,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var labelPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = LabelFontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var valPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = LabelFontSize,
                FontWeight = FontWeight.Medium,
                Color = tokens.Foreground,
                Features = s_tabular,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var totalValPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = LabelFontSize,
                FontWeight = FontWeight.SemiBold,
                Color = tokens.Foreground,
                Features = s_tabular,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };

        _tipTitle = engine.CreateLayout(result.Categories[i], titlePara, float.PositiveInfinity);
        float maxW = _tipTitle.Width;

        for (int s = 0; s < result.Series.Count; s++)
        {
            var lbl = engine.CreateLayout(result.Series[s].Label, labelPara, float.PositiveInfinity);
            var val = engine.CreateLayout(format(AskYourDataFormat.ValueAt(result.Series[s], i)), valPara, float.PositiveInfinity);
            var col = s < _seriesColors.Count ? _seriesColors[s] : ArcSpecialAiParts.SeriesColor(tokens, s, result.Series[s].Color);
            _tipRows.Add((lbl, val, col, true));
            maxW = MathF.Max(maxW, 14f + lbl.Width + 16f + val.Width);
        }

        if (result.Stacked && result.Series.Count > 1)
        {
            var lbl = engine.CreateLayout(_labels.Total, labelPara, float.PositiveInfinity);
            var val = engine.CreateLayout(format(AskYourDataFormat.TotalAt(result, i)), totalValPara, float.PositiveInfinity);
            _tipRows.Add((lbl, val, Color.Transparent, false));
            maxW = MathF.Max(maxW, 14f + lbl.Width + 16f + val.Width);
        }

        _tipSize = new Size(Analytics ? MathF.Min(_layoutW, 188f) : maxW + TipPad * 2f, TipPad * 2f + TipRow * (_tipRows.Count + 1));
    }

    private void ClearTooltip()
    {
        _tipTitle = null;
        _tipRows.Clear();
    }

    private float YOf(double value) => _plot.Bottom - (float)Math.Clamp(value / _top, 0.0, 1.0) * _plot.Height;
    private float CenterOf(int index) => _plot.X + _band * (index + 0.5f);
}
