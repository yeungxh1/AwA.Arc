using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild chunk-revealing text renderer for <see cref="AskYourData"/>
/// (1:1 port of official <c>TKCode.Arc.AskYourDataRevealText</c> + <c>AiTextFades</c>):
/// <list type="bullet">
///   <item>SQL mode: monospace, no-wrap, per-line syntax highlighting using Arc Light/Dark OKLCH palette.</item>
///   <item>Insight mode: body font, wrapped, minimum 2-line height reserved (<c>40 px</c>).</item>
///   <item>Full text is laid out upfront so the container reserves its final size while tokens/words stream in.</item>
///   <item>Each newly revealed chunk fades in over <c>140 ms</c> (<c>EaseStandard</c>) via <see cref="TextLayout.GetSelectionRects"/> clipping.</item>
///   <item>Reduced/Off motion: chunks appear whole immediately with 0 active fades.</item>
/// </list>
/// </summary>
internal sealed class AskYourDataRevealEngine
{
    private static readonly string[] s_monoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "Consolas", "monospace"];
    private static readonly string[] s_bodyFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private sealed class RevealLine
    {
        public int Start;
        public int Length;
        public AskYourDataSqlSpan[]? Spans;
        public TextLayout? Layout;
        public TextLayout? Number;
        public float LayoutWidth = float.NaN;
        public uint PaletteStamp;
        public float Top;
        public float Height;
    }

    private readonly record struct ChunkFade(int Start, int End, double Born);

    private readonly bool _isSql;
    internal bool Analytics { get; set; }
    private readonly List<RevealLine> _lines = new(16);
    private readonly List<ChunkFade> _fades = new(16);
    private readonly List<Rect> _rectsScratch = new(8);

    private string _text = string.Empty;
    private int _revealed;
    private double _clock;
    private float _contentWidth;
    private float _contentHeight;
    private float _lastLayoutWidth = float.NaN;
    private uint _lastPaletteStamp;
    private TextEngine? _lastEngine;

    public AskYourDataRevealEngine(bool isSql)
    {
        _isSql = isSql;
    }

    public string FullText => _text;
    public int RevealedLength => _revealed;
    public int FadingCount => _fades.Count;
    public int PaintCount { get; private set; }
    public float ContentHeight => _contentHeight;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && _fades.Count > 0;

    /// <summary>Sets the full text and how many characters are already revealed.</summary>
    public void SetText(string text, int revealed)
    {
        text ??= string.Empty;
        bool changed = !string.Equals(text, _text, StringComparison.Ordinal);
        _text = text;
        _revealed = Math.Clamp(revealed, 0, text.Length);
        _fades.Clear();
        if (changed)
        {
            RebuildLineIndex();
        }
    }

    /// <summary>Appends streamed text (used by <see cref="AskYourData.StreamSql"/>).</summary>
    public void Append(string more)
    {
        if (string.IsNullOrEmpty(more)) return;
        _text += more;
        RebuildLineIndex();
    }

    /// <summary>Advances the revealed character count; with <paramref name="fade"/> the newly revealed chunk fades in over 140ms.</summary>
    public void RevealTo(int end, bool fade)
    {
        end = Math.Clamp(end, 0, _text.Length);
        if (end <= _revealed) return;
        if (fade)
        {
            _fades.Add(new ChunkFade(_revealed, end, _clock));
        }
        _revealed = end;
    }

    /// <summary>Reveals all text immediately with no active fades.</summary>
    public void RevealAll()
    {
        _revealed = _text.Length;
        _fades.Clear();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        _clock += dt;
        if (_fades.Count == 0) return false;
        if (level != ArcMotionLevel.Full)
        {
            _fades.Clear();
            return true;
        }
        for (int i = _fades.Count - 1; i >= 0; i--)
        {
            if (_clock - _fades[i].Born >= AskYourDataToken.ChunkFadeSeconds)
            {
                _fades.RemoveAt(i);
            }
        }
        return true;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        float avail = float.IsFinite(availableWidth) && availableWidth > 1f
            ? availableWidth
            : (_isSql ? 640f : 560f);

        EnsureLayout(engine, tokens, avail);

        if (_isSql)
        {
            float padX = AskYourDataToken.SqlPaddingX * 2f;
            float padY = AskYourDataToken.SqlPaddingY * 2f;
            float w = MathF.Max(avail, _contentWidth + padX);
            float h = _text.Length == 0 ? 0f : MathF.Max(AskYourDataToken.SqlLineHeight + padY, _contentHeight + padY);
            return new Size(w, h);
        }
        else
        {
            float h = MathF.Max(AskYourDataToken.InsightHeight, _contentHeight);
            return new Size(avail, h);
        }
    }

    // The entire line index is visible from the first token. Its column is outside
    // the horizontal viewport so scrolling code leaves the numbers in place.
    public Size MeasureGutter(TextEngine engine, ArcDesignTokens tokens)
    {
        EnsureLayout(engine, tokens, 0f);
        float numberWidth = _lines.Count > 0 ? _lines[^1].Number?.Width ?? 0f : 0f;
        return new Size(AskYourDataToken.SqlPaddingX + numberWidth, _contentHeight + AskYourDataToken.SqlPaddingY * 2);
    }

    public void PaintGutter(DrawingContext dc, Rect box, TextEngine engine, ArcDesignTokens tokens)
    {
        EnsureLayout(engine, tokens, 0f);
        foreach (var line in _lines)
        {
            if (line.Number is not { } number) continue;
            number.Paint(dc, new Point(box.Right - number.Width, box.Y + AskYourDataToken.SqlPaddingY + line.Top));
        }
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        PaintCount++;
        float vw = contentBox.Width;
        float vh = contentBox.Height;
        if (vw <= 1f || vh <= 1f || _text.Length == 0 || _revealed <= 0) return;

        EnsureLayout(engine, tokens, vw);

        float padX = _isSql ? AskYourDataToken.SqlPaddingX : 0f;
        float padY = _isSql ? AskYourDataToken.SqlPaddingY : 0f;

        dc.Save();
        dc.Translate(contentBox.X + padX, contentBox.Y + padY);
        dc.ClipRect(new Rect(-padX, -padY, vw, vh));

        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (line.Layout is null || line.Length == 0) continue;

            int lineStart = line.Start;
            int lineEnd = lineStart + line.Length;
            if (lineStart >= _revealed) break;

            int visibleEnd = Math.Min(lineEnd, _revealed);
            var origin = new Point(0f, line.Top);

            if (visibleEnd == lineEnd && !OverlapsFade(lineStart, lineEnd))
            {
                line.Layout.Paint(dc, origin);
                continue;
            }

            PaintLineWithRevealAndFades(dc, line.Layout, origin, lineStart, visibleEnd);
        }

        dc.Restore();
    }

    private void PaintLineWithRevealAndFades(DrawingContext dc, TextLayout layout, Point origin, int lineStart, int visibleEnd)
    {
        int cursor = lineStart;
        for (int f = 0; f < _fades.Count; f++)
        {
            var fade = _fades[f];
            if (fade.End <= cursor || fade.Start >= visibleEnd) continue;

            int segStart = Math.Max(cursor, fade.Start);
            int segEnd = Math.Min(visibleEnd, fade.End);

            if (segStart > cursor)
            {
                PaintRange(dc, layout, origin, cursor - lineStart, segStart - lineStart, 1f);
            }
            if (segEnd > segStart)
            {
                double t = Math.Clamp((_clock - fade.Born) / AskYourDataToken.ChunkFadeSeconds, 0.0, 1.0);
                float opacity = (float)AskYourDataToken.EaseStandard(t);
                if (opacity > 0.004f)
                {
                    PaintRange(dc, layout, origin, segStart - lineStart, segEnd - lineStart, opacity);
                }
                cursor = segEnd;
            }
        }
        if (cursor < visibleEnd)
        {
            PaintRange(dc, layout, origin, cursor - lineStart, visibleEnd - lineStart, 1f);
        }
    }

    private void PaintRange(DrawingContext dc, TextLayout layout, Point origin, int localStart, int localEnd, float opacity)
    {
        if (localEnd <= localStart) return;
        _rectsScratch.Clear();
        layout.GetSelectionRects(new TextRange(localStart, localEnd), _rectsScratch);
        if (_rectsScratch.Count == 0) return;

        for (int i = 0; i < _rectsScratch.Count; i++)
        {
            var r = _rectsScratch[i];
            if (r.Width <= 0.1f || r.Height <= 0.1f) continue;
            var clip = new Rect(origin.X + r.X - 1f, origin.Y + r.Y - 2f, r.Width + 2f, r.Height + 4f);
            dc.Save();
            dc.ClipRect(clip);
            if (opacity >= 0.995f)
            {
                layout.Paint(dc, origin);
            }
            else
            {
                dc.PushLayer(new LayerOptions(Math.Clamp(opacity, 0f, 1f)));
                layout.Paint(dc, origin);
                dc.PopLayer();
            }
            dc.Restore();
        }
    }

    private bool OverlapsFade(int start, int end)
    {
        for (int i = 0; i < _fades.Count; i++)
        {
            if (_fades[i].Start < end && _fades[i].End > start) return true;
        }
        return false;
    }

    private void RebuildLineIndex()
    {
        _lines.Clear();
        if (_text.Length == 0)
        {
            _contentWidth = 0f;
            _contentHeight = 0f;
            return;
        }

        if (!_isSql)
        {
            // Insight is a single wrapped paragraph
            _lines.Add(new RevealLine { Start = 0, Length = _text.Length });
            return;
        }

        int pos = 0;
        while (pos <= _text.Length)
        {
            int nl = _text.IndexOf('\n', pos);
            int end = nl < 0 ? _text.Length : nl;
            int len = end - pos;
            if (len > 0 && _text[end - 1] == '\r') len--;
            _lines.Add(new RevealLine { Start = pos, Length = Math.Max(0, len) });
            if (nl < 0) break;
            pos = nl + 1;
        }
    }

    private void EnsureLayout(TextEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        bool isDark = AskYourDataToken.IsDarkTheme(tokens);
        var palette = AskYourDataToken.GetSqlPalette(tokens, isDark);
        uint stamp = palette.Stamp ^ (uint)(tokens.TextSecondary.GetHashCode() & 0x00FF_FFFF);

        float room = _isSql ? float.PositiveInfinity : MathF.Max(80f, availableWidth);
        bool widthChanged = !_isSql && (float.IsNaN(_lastLayoutWidth) || MathF.Abs(_lastLayoutWidth - room) > 0.5f);
        bool paletteChanged = _lastPaletteStamp != stamp || !ReferenceEquals(_lastEngine, engine);

        if (!widthChanged && !paletteChanged && _lines.Count > 0 && _lines[0].Layout is not null)
        {
            return;
        }

        _lastEngine = engine;
        _lastLayoutWidth = room;
        _lastPaletteStamp = stamp;

        float top = 0f;
        float maxW = 0f;

        if (_isSql)
        {
            var baseStyle = new TextStyle
            {
                FontFamilies = s_monoFonts,
                FontSize = Analytics ? 12f : AskYourDataToken.SqlFontSize,
                FontWeight = FontWeight.Normal,
                Color = palette.Plain,
                LineHeight = new LineHeight(new PixelLineHeight(AskYourDataToken.SqlLineHeight)),
            };
            var paraStyle = new ParagraphStyle
            {
                TextStyle = baseStyle,
                WhiteSpace = WhiteSpace.Pre,
            };

            var numberStyle = Analytics ? new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = s_monoFonts, FontSize = 12f, Color = tokens.TextMuted,
                    LineHeight = baseStyle.LineHeight,
                },
            } : null;

            for (int i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i];
                if (numberStyle is not null && (line.Number is null || paletteChanged))
                {
                    string number = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    line.Number = engine.CreateLayout(number, numberStyle, float.PositiveInfinity);
                }
                if (line.Length > 0 && (line.Layout is null || line.PaletteStamp != stamp || paletteChanged))
                {
                    string slice = _text.Substring(line.Start, line.Length);
                    line.Spans ??= AskYourDataSqlHighlighter.TokenizeLine(slice.AsSpan());
                    line.Layout = BuildSqlLineLayout(engine, slice, line.Spans, paraStyle, palette);
                    line.PaletteStamp = stamp;
                }
                line.Top = top;
                line.Height = AskYourDataToken.SqlLineHeight;
                if (line.Layout is not null && line.Layout.Width > maxW)
                {
                    maxW = line.Layout.Width;
                }
                top += line.Height;
            }
        }
        else if (_lines.Count > 0)
        {
            var line = _lines[0];
            var baseStyle = new TextStyle
            {
                FontFamilies = s_bodyFonts,
                FontSize = Analytics ? 12f : AskYourDataToken.InsightFontSize,
                LetterSpacing = Analytics ? .18f : 0,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
                LineHeight = new LineHeight(new PixelLineHeight(AskYourDataToken.InsightLineHeight)),
            };
            var paraStyle = new ParagraphStyle
            {
                TextStyle = baseStyle,
                WhiteSpace = WhiteSpace.Normal,
                OverflowWrap = OverflowWrap.BreakWord,
            };
            line.Layout = engine.CreateLayout(_text, paraStyle, room);
            line.LayoutWidth = room;
            line.PaletteStamp = stamp;
            line.Top = 0f;
            int lineCount = Math.Max(1, line.Layout.LineCount);
            line.Height = MathF.Max(line.Layout.Height, lineCount * AskYourDataToken.InsightLineHeight);
            maxW = line.Layout.Width;
            top = line.Height;
        }

        _contentWidth = maxW;
        _contentHeight = top;
    }

    private TextLayout BuildSqlLineLayout(
        TextEngine engine,
        string slice,
        AskYourDataSqlSpan[] spans,
        ParagraphStyle paraStyle,
        in AskYourDataToken.SqlPalette palette)
    {
        if (spans.Length == 0)
        {
            return engine.CreateLayout(slice, paraStyle, float.PositiveInfinity);
        }

        var pb = engine.CreateParagraphBuilder(paraStyle);
        var kindStyles = new TextStyle[8];
        int cursor = 0;

        for (int i = 0; i < spans.Length; i++)
        {
            var sp = spans[i];
            if (sp.Start > cursor)
            {
                pb.AddText(slice.Substring(cursor, sp.Start - cursor));
            }
            if (sp.Length > 0 && sp.Start + sp.Length <= slice.Length)
            {
                int k = (int)sp.Kind;
                var st = kindStyles[k];
                if (st is null)
                {
                    st = new TextStyle
                    {
                        FontFamilies = s_monoFonts,
                        FontSize = Analytics ? 12f : AskYourDataToken.SqlFontSize,
                        FontWeight = sp.Kind == AskYourDataSqlTokenKind.Keyword ? FontWeight.Medium : FontWeight.Normal,
                        Color = AskYourDataSqlHighlighter.ColorFor(sp.Kind, palette),
                        LineHeight = new LineHeight(new PixelLineHeight(AskYourDataToken.SqlLineHeight)),
                    };
                    kindStyles[k] = st;
                }
                pb.PushStyle(st);
                pb.AddText(slice.Substring(sp.Start, sp.Length));
                pb.Pop();
                cursor = sp.Start + sp.Length;
            }
        }
        if (cursor < slice.Length)
        {
            pb.AddText(slice.Substring(cursor));
        }

        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        return layout;
    }
}
