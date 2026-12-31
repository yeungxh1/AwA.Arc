using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild crossfading single-line text label (1:1 port of <c>ArcContentSwap Mode="Label"</c>)
/// used for the SQL metadata line, stage title, and stage subtitle.
/// </summary>
internal sealed class AskYourDataLabelSwapEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private readonly float _fontSize;
    internal bool SmallTitle { get; set; }
    private readonly FontWeight _fontWeight;
    private readonly bool _isMuted;

    private string _current = string.Empty;
    private string? _leaving;
    private double _fade = 1.0;
    private bool _fading;

    public AskYourDataLabelSwapEngine(float fontSize, FontWeight fontWeight, bool isMuted)
    {
        _fontSize = fontSize;
        _fontWeight = fontWeight;
        _isMuted = isMuted;
    }

    public string Text => _current;
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _fading;

    public void SetText(string? text, ArcMotionLevel level, bool animate)
    {
        string next = text ?? string.Empty;
        if (string.Equals(_current, next, StringComparison.Ordinal)) return;

        if (animate && level == ArcMotionLevel.Full && _current.Length > 0)
        {
            _leaving = _current;
            _current = next;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leaving = null;
            _current = next;
            _fade = 1.0;
            _fading = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_fading) return false;
        if (level != ArcMotionLevel.Full)
        {
            _leaving = null;
            _fade = 1.0;
            _fading = false;
            return true;
        }
        _fade = Math.Min(1.0, _fade + dt / AskYourDataToken.ViewFadeInSeconds);
        if (_fade >= 1.0)
        {
            _leaving = null;
            _fade = 1.0;
            _fading = false;
        }
        return true;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        float lineH = MathF.Ceiling(_fontSize * 1.42f);
        if (float.IsFinite(availableWidth) && availableWidth > 1f)
        {
            return new Size(availableWidth, lineH);
        }
        if (_current.Length == 0) return new Size(0f, lineH);
        var layout = engine.CreateLayout(_current, BuildPara(tokens, 1f), float.PositiveInfinity);
        return new Size(MathF.Ceiling(layout.Width + 2f), lineH);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height));

        if (_fading && !string.IsNullOrEmpty(_leaving))
        {
            float outAlpha = (float)(1.0 - AskYourDataToken.EaseStandard(_fade));
            if (outAlpha > 0.01f)
            {
                var outLayout = engine.CreateLayout(_leaving, BuildPara(tokens, outAlpha), contentBox.Width);
                outLayout.Paint(dc, new Point(0f, (contentBox.Height - outLayout.Height) * 0.5f));
            }
        }

        if (_current.Length > 0)
        {
            float inAlpha = _fading ? (float)AskYourDataToken.EaseStandard(_fade) : 1f;
            if (inAlpha > 0.01f)
            {
                var inLayout = engine.CreateLayout(_current, BuildPara(tokens, inAlpha), contentBox.Width);
                inLayout.Paint(dc, new Point(0f, (contentBox.Height - inLayout.Height) * 0.5f));
            }
        }

        dc.Restore();
    }

    private ParagraphStyle BuildPara(ArcDesignTokens tokens, float alpha)
    {
        var baseColor = _isMuted ? tokens.TextMuted : tokens.Foreground;
        var color = alpha >= 0.995f ? baseColor : ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * alpha);
        return new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = SmallTitle ? 13f : _fontSize,
                FontWeight = _fontWeight,
                Color = color,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
        };
    }
}

/// <summary>
/// Retained zero-DOM-rebuild wrapping legend renderer for <see cref="AskYourData"/>:
/// 8×8 rounded swatch + series label + optional tabular Sum or Last value.
/// </summary>
internal sealed class AskYourDataLegendEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    internal bool Analytics { get; set; }
    private float ItemGap => Analytics ? 16 : AskYourDataToken.LegendGap;
    private float ItemHeight => Analytics ? 16 : 20;
    private float RowPitch => Analytics ? 20 : 26;

    private AskYourDataResult? _result;

    public void SetResult(AskYourDataResult? result)
    {
        _result = result is { HasData: true } r ? r : null;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        if (_result is not { HasData: true } result) return new Size(0f, 0f);
        float maxW = float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : 560f;
        var format = result.FormatValue ?? AskYourDataFormat.Value;

        var labelPara = LabelPara(tokens);
        var valPara = ValuePara(tokens);

        float x = 0f;
        int rows = 1;
        for (int s = 0; s < result.Series.Count; s++)
        {
            var sr = result.Series[s];
            float entryW = 8f + 6f + engine.CreateLayout(sr.Label, labelPara, float.PositiveInfinity).Width;
            if (AskYourDataFormat.LegendNumber(result, sr) is { } num)
            {
                entryW += 6f + engine.CreateLayout(format(num), valPara, float.PositiveInfinity).Width;
            }
            if (x > 0f && x + entryW > maxW)
            {
                rows++;
                x = entryW + ItemGap;
            }
            else
            {
                x += entryW + ItemGap;
            }
        }
        return new Size(maxW, (rows - 1) * RowPitch + ItemHeight);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        if (_result is not { HasData: true } result || contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        var format = result.FormatValue ?? AskYourDataFormat.Value;
        var labelPara = LabelPara(tokens);
        var valPara = ValuePara(tokens);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);

        float x = 0f;
        float y = 0f;
        float maxW = contentBox.Width;

        for (int s = 0; s < result.Series.Count; s++)
        {
            var sr = result.Series[s];
            var lblLayout = engine.CreateLayout(sr.Label, labelPara, float.PositiveInfinity);
            TextLayout? valLayout = AskYourDataFormat.LegendNumber(result, sr) is { } num
                ? engine.CreateLayout(format(num), valPara, float.PositiveInfinity)
                : null;

            float entryW = 8f + 6f + lblLayout.Width + (valLayout is not null ? 6f + valLayout.Width : 0f);
            if (x > 0f && x + entryW > maxW)
            {
                x = 0f;
                y += RowPitch;
            }

            var col = ArcSpecialAiParts.SeriesColor(tokens, s, sr.Color);
            dc.FillRoundRect(new RoundRect(new Rect(x, y + (ItemHeight - 8) / 2, 8f, 8f), 2f), col);
            float cx = x + 14f;
            lblLayout.Paint(dc, new Point(cx, y + (ItemHeight - lblLayout.Height) * 0.5f));
            cx += lblLayout.Width;

            if (valLayout is not null)
            {
                cx += 6f;
                valLayout.Paint(dc, new Point(cx, y + (ItemHeight - valLayout.Height) * 0.5f));
            }

            x += entryW + ItemGap;
        }

        dc.Restore();
    }

    private ParagraphStyle LabelPara(ArcDesignTokens tokens) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            LetterSpacing = Analytics ? .20f : 0,
            FontWeight = FontWeight.Normal,
            Color = tokens.TextSecondary,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private ParagraphStyle ValuePara(ArcDesignTokens tokens) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            LetterSpacing = Analytics ? .20f : 0,
            FontWeight = FontWeight.Medium,
            Color = tokens.Foreground,
            Features = s_tabular,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
}

/// <summary>
/// Retained zero-DOM-rebuild tabular view renderer for <see cref="AskYourData"/>
/// (1:1 port of official <c>TKCode.Arc.AskYourDataTable</c>):
/// header row, category column, one right-aligned tabular column per series, optional Total column when stacked,
/// and 1 px Border / BorderSubtle hairlines over 30 px rows.
/// </summary>
internal sealed class AskYourDataTableEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
    internal bool Analytics { get; set; }
    private float RowHeight => Analytics ? 32f : 30f;

    private AskYourDataResult? _result;
    private AskYourDataLabels _labels = AskYourDataLabels.Default;
    private float _scrollY;
    private TextEngine? _columnEngine;
    private float[] _columns = [];
    private float _naturalWidth;

    // Like an HTML table, let each label and the widest cell determine the column.
    // Expand the columns proportionally only when there is extra room.
    public float MeasureColumns(TextEngine engine, ArcDesignTokens tokens)
    {
        if (!Analytics || _result is not { HasData: true } result) return 0;
        if (ReferenceEquals(engine, _columnEngine)) return _naturalWidth;
        _columnEngine = engine;
        var style = MakePara(tokens.TextSecondary, FontWeight.Normal, tabular: true);
        float Width(string value) => engine.CreateLayout(value, style, float.PositiveInfinity).Width;
        var format = result.FormatValue ?? AskYourDataFormat.Value;
        bool total = result.Stacked && result.Series.Count > 1;
        _columns = new float[1 + result.Series.Count + (total ? 1 : 0)];
        _columns[0] = Width(result.CategoryLabel ?? _labels.Category);
        for (int i = 0; i < result.Series.Count; i++)
            _columns[i + 1] = Width(result.Series[i].Label) + 14;
        if (total) _columns[^1] = Width(_labels.Total);
        for (int i = 0; i < result.Categories.Count; ++i)
        {
            _columns[0] = MathF.Max(_columns[0], Width(result.Categories[i]));
            for (int j = 0; j < result.Series.Count; j++)
                _columns[j + 1] = MathF.Max(_columns[j + 1], Width(format(AskYourDataFormat.ValueAt(result.Series[j], i))));
            if (total) _columns[^1] = MathF.Max(_columns[^1], Width(format(AskYourDataFormat.TotalAt(result, i))));
        }

        _naturalWidth = 0;
        for (int i = 0; i < _columns.Length; i++)
        {
            _columns[i] += 24;
            _naturalWidth += _columns[i];
        }
        return _naturalWidth;
    }

    public int PaintCount { get; private set; }

    public void Configure(AskYourDataResult? result, AskYourDataLabels labels)
    {
        _result = result is { HasData: true } r ? r : null;
        _labels = labels ?? AskYourDataLabels.Default;
        _scrollY = 0f;
        _columnEngine = null;
    }

    public bool ScrollBy(float deltaY, float viewportHeight)
    {
        if (_result is not { HasData: true } result) return false;
        float contentH = (result.Categories.Count + 1) * RowHeight;
        float maxScroll = MathF.Max(0f, contentH - viewportHeight);
        float next = Math.Clamp(_scrollY + deltaY, 0f, maxScroll);
        bool changed = MathF.Abs(next - _scrollY) > 0.25f;
        _scrollY = next;
        return changed;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        PaintCount++;
        float w = contentBox.Width;
        float h = contentBox.Height;
        if (_result is not { HasData: true } result || w <= 1f || h <= 1f) return;

        var format = result.FormatValue ?? AskYourDataFormat.Value;
        bool hasTotal = result.Stacked && result.Series.Count > 1;
        int numCols = result.Series.Count + (hasTotal ? 1 : 0);
        float preferred = MeasureColumns(engine, tokens);
        float scale = preferred > 0 ? w / preferred : 1;
        float defaultColumn = MathF.Max(64f, MathF.Min(110f, (w - 80f) / Math.Max(1, numCols)));
        float catColW = Analytics ? _columns[0] * scale : MathF.Max(72f, w - defaultColumn * numCols);
        float ColumnWidth(int index) => Analytics ? _columns[index + 1] * scale : defaultColumn;
        float pad = Analytics ? 12 : 2;
        var headerWeight = Analytics ? FontWeight.Normal : FontWeight.Medium;
        var headerPara = MakePara(tokens.TextMuted, headerWeight, tabular: false);
        var headerNumPara = MakePara(tokens.TextMuted, headerWeight, tabular: true);
        var catPara = MakePara(tokens.TextSecondary, FontWeight.Normal, tabular: false);
        var valPara = MakePara(tokens.Foreground, FontWeight.Normal, tabular: true);
        var totalPara = MakePara(tokens.Foreground, FontWeight.Medium, tabular: true);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, w, h));

        var borderStroke = new Stroke(1f);

        // Header row (sticky at top)
        string catHeader = result.CategoryLabel ?? _labels.Category;
        DrawCellLeft(dc, engine, catHeader, headerPara, pad, 0f, catColW - 4f, RowHeight);
        float colX = catColW;
        for (int s = 0; s < result.Series.Count; s++)
        {
            float numColW = ColumnWidth(s);
            string label = result.Series[s].Label;
            if (Analytics)
            {
                var layout = engine.CreateLayout(label, headerNumPara, numColW - pad);
                if (layout.Width + 14f < numColW - pad)
                {
                    var color = ArcSpecialAiParts.SeriesColor(tokens, s, result.Series[s].Color);
                    dc.FillRoundRect(new RoundRect(new Rect(colX + numColW - pad - layout.Width - 14f, 12f, 8f, 8f), 2f), color);
                }
            }
            DrawCellRight(dc, engine, label, headerNumPara, colX, 0f, numColW - pad, RowHeight);
            colX += numColW;
        }
        if (hasTotal)
        {
            float numColW = ColumnWidth(result.Series.Count);
            DrawCellRight(dc, engine, _labels.Total, headerNumPara, colX, 0f, numColW - pad, RowHeight);
        }
        dc.DrawLine(new Point(0f, RowHeight - 0.5f), new Point(w, RowHeight - 0.5f), tokens.Border, borderStroke);

        // Data rows (clipped below header)
        dc.Save();
        dc.ClipRect(new Rect(0f, RowHeight, w, MathF.Max(0f, h - RowHeight)));
        for (int i = 0; i < result.Categories.Count; i++)
        {
            float y = RowHeight + i * RowHeight - _scrollY;
            if (y + RowHeight < RowHeight || y > h) continue;

            DrawCellLeft(dc, engine, result.Categories[i], catPara, pad, y, catColW - 4f, RowHeight);
            colX = catColW;
            for (int s = 0; s < result.Series.Count; s++)
            {
                float numColW = ColumnWidth(s);
                string v = format(AskYourDataFormat.ValueAt(result.Series[s], i));
                DrawCellRight(dc, engine, v, valPara, colX, y, numColW - pad, RowHeight);
                colX += numColW;
            }
            if (hasTotal)
            {
                float numColW = ColumnWidth(result.Series.Count);
                string tot = format(AskYourDataFormat.TotalAt(result, i));
                DrawCellRight(dc, engine, tot, totalPara, colX, y, numColW - pad, RowHeight);
            }
            dc.DrawLine(new Point(0f, y + RowHeight - 0.5f), new Point(w, y + RowHeight - 0.5f), tokens.BorderSubtle, borderStroke);
        }
        dc.Restore();

        dc.Restore();
    }

    private static void DrawCellLeft(DrawingContext dc, TextEngine engine, string text, ParagraphStyle para, float x, float y, float maxW, float rowH)
    {
        var layout = engine.CreateLayout(text, para, MathF.Max(16f, maxW));
        layout.Paint(dc, new Point(x, y + (rowH - layout.Height) * 0.5f));
    }

    private static void DrawCellRight(DrawingContext dc, TextEngine engine, string text, ParagraphStyle para, float x, float y, float colW, float rowH)
    {
        var layout = engine.CreateLayout(text, para, MathF.Max(16f, colW));
        float rx = x + MathF.Max(0f, colW - layout.Width);
        layout.Paint(dc, new Point(rx, y + (rowH - layout.Height) * 0.5f));
    }

    private ParagraphStyle MakePara(Color color, FontWeight weight, bool tabular) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            LetterSpacing = Analytics ? .175f : 0,
            FontWeight = weight,
            Color = color,
            Features = tabular ? s_tabular : null,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
        Ellipsis = "…",
    };
}
