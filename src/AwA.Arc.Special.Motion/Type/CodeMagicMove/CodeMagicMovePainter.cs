using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry tokens and high-performance <see cref="DrawingSurface"/> renderer for <see cref="CodeMagicMove"/>
/// (code viewport surface + step indicator pips). Exact 1:1 fidelity with <c>TKCode.Arc.CodeMagicMoveToken</c>,
/// <c>CodeMagicMoveSurface</c>, and <c>CodeMagicMoveDot</c>.
/// </summary>
internal sealed class CodeMagicMovePainter
{
    // Exact geometry tokens from TKCode.Arc.CodeMagicMoveToken
    public const double CompactWidth = 520.0;
    public const double PaddingWideX = 20.0;
    public const double PaddingWideY = 18.0;
    public const double PaddingCompactX = 16.0;
    public const double PaddingCompactY = 18.0;
    public const double CodeFontSize = 13.0;
    public const double MinCodeFontSize = 10.5;
    public const double LineSpacing = 1.7;
    public const double GutterGap = 2.4;
    public const double BandRuleWidth = 2.0;
    public const double CaretWidth = 2.0;
    public const double CaretHeight = 1.3;
    public const double RubberBandLimit = 40.0;
    public const double PipSize = 6.0;
    public const double ActivePipWidth = 24.0;
    public const double DotHeight = 36.0;
    public const double DotHeightCompact = 44.0;
    public const double DotMinWidth = 20.0;
    public const double DotPadX = 4.0;
    public const double DotWidthAnimMs = 440.0;

    private static readonly string[] s_monoFonts =
    [
        "SF Mono", "SFMono-Regular", "JetBrains Mono", "Geist Mono", "Menlo",
        "Cascadia Mono", "Consolas", "Courier New", "ui-monospace", "monospace",
    ];

    private static readonly Stroke s_focusRingStroke = new(2f);

    private TextEngine? _cachedEngine;
    private FontFace? _monoFace;
    private ushort[]? _asciiGlyphs;
    private bool _isTrueMonospace;
    private double _charRatio = 0.6;
    private double _fittedFontSize = CodeFontSize;
    private double _lineHeight = CodeFontSize * LineSpacing;
    private double _charWidth = CodeFontSize * 0.6;
    private double _padX = PaddingWideX;
    private double _padY = PaddingWideY;
    private double _baselineOffset = CodeFontSize * LineSpacing * 0.72;

    // Fallback TextLayout cache (used for TestTextEngine, proportional fallback fonts, or non-ASCII text).
    private readonly Dictionary<LayoutCacheKey, TextLayout> _layoutCache = new();
    private readonly Dictionary<GlyphRunCacheKey, GlyphRun> _glyphRunCache = new();
    private double _cacheFontSize;

    // Scratch buffers for zero-allocation GlyphRun rendering.
    private ushort[] _glyphScratch = new ushort[64];
    private Point[] _posScratch = new Point[64];

    private static readonly string[] s_lineNumbers = BuildLineNumbers(256);

    private static string[] BuildLineNumbers(int count)
    {
        var arr = new string[count];
        for (int i = 0; i < count; i++)
        {
            arr[i] = (i + 1).ToString(CultureInfo.InvariantCulture);
        }
        return arr;
    }

    private readonly record struct LayoutCacheKey(string Text, uint ColorArgb);
    private readonly record struct GlyphRunCacheKey(string Text, int CharCount);

    public double FittedFontSize => _fittedFontSize;
    public double LineHeight => _lineHeight;
    public double CharWidth => _charWidth;
    public double PadX => _padX;
    public double PadY => _padY;

    public double GetTextLeft(int maxLineCount) => _padX + (DigitsOf(maxLineCount) + GutterGap) * _charWidth;

    public static int DigitsOf(int maxLineCount)
        => Math.Max(1, Math.Max(1, maxLineCount).ToString(CultureInfo.InvariantCulture).Length);

    public void ClearCache()
    {
        _layoutCache.Clear();
        _glyphRunCache.Clear();
    }

    private void EnsureFontMetrics(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine))
        {
            return;
        }
        _cachedEngine = engine;
        _layoutCache.Clear();
        _glyphRunCache.Clear();
        _monoFace = null;
        _asciiGlyphs = null;
        _isTrueMonospace = false;
        _charRatio = 0.6;

        // Probe real font metrics via FontManager if available.
        try
        {
            var query = new FontQuery(s_monoFonts, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal);
            FontFace? face = engine.Fonts.Match(query);
            if (face is not null)
            {
                var ascii = new ushort[128];
                bool allPresent = true;
                for (int c = 32; c <= 126; c++)
                {
                    if (face.TryGetGlyph(c, out ushort g) && g != 0)
                    {
                        ascii[c] = g;
                    }
                    else
                    {
                        allPresent = false;
                    }
                }
                if (allPresent)
                {
                    float scale100 = face.Metrics.GetScale(100f);
                    double adv0 = face.GetAdvance(ascii['0']) * scale100;
                    double advI = face.GetAdvance(ascii['i']) * scale100;
                    double advM = face.GetAdvance(ascii['M']) * scale100;
                    if (adv0 > 0.0 && Math.Abs(adv0 - advI) <= adv0 * 0.08 && Math.Abs(adv0 - advM) <= adv0 * 0.08)
                    {
                        _monoFace = face;
                        _asciiGlyphs = ascii;
                        _isTrueMonospace = true;
                        _charRatio = Math.Clamp(adv0 / 100.0, 0.45, 0.78);
                        return;
                    }
                }
            }
        }
        catch
        {
            // Fall through to TextLayout probe.
        }

        // Fallback: probe via 10-char TextLayout at 100px (exact TKCode.Arc fallback).
        var probeStyle = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = 100f,
            Color = Color.Black,
        };
        TextLayout probe = engine.CreateLayout("0000000000", new ParagraphStyle { TextStyle = probeStyle, MaxLines = 1 }, float.PositiveInfinity);
        if (probe.Width > 1f)
        {
            _charRatio = Math.Clamp(probe.Width / 1000.0, 0.45, 0.78);
        }
    }

    public Size MeasureSurface(
        TextEngine engine,
        double availableWidth,
        int maxColumns,
        int maxLineCount,
        double displayedLines)
    {
        EnsureFontMetrics(engine);
        double width = double.IsFinite(availableWidth) && availableWidth > 0.0 ? availableWidth : 640.0;
        bool compact = width > 0.0 && width < CompactWidth;
        _padX = compact ? PaddingCompactX : PaddingWideX;
        _padY = compact ? PaddingCompactY : PaddingWideY;

        int digits = DigitsOf(maxLineCount);
        double columns = Math.Max(1, maxColumns) + digits + GutterGap + 1.0;
        double fit = (width - _padX * 2.0) / (columns * _charRatio);
        double size = Math.Clamp(fit, Math.Min(MinCodeFontSize, CodeFontSize), CodeFontSize);

        if (Math.Abs(size - _fittedFontSize) > 0.001)
        {
            _fittedFontSize = size;
            _layoutCache.Clear();
            _glyphRunCache.Clear();
        }

        _lineHeight = _fittedFontSize * LineSpacing;
        _charWidth = _fittedFontSize * _charRatio;

        if (_monoFace is not null)
        {
            FontMetrics m = _monoFace.Metrics;
            float scale = m.GetScale((float)_fittedFontSize);
            double ascent = m.Ascender * scale;
            double descent = Math.Abs(m.Descender) * scale;
            double textH = ascent + descent;
            _baselineOffset = (_lineHeight - textH) * 0.5 + ascent;
        }
        else
        {
            _baselineOffset = _lineHeight * 0.74;
        }

        double lines = Math.Max(1.0, displayedLines);
        double height = lines * _lineHeight + _padY * 2.0;
        return new Size((float)width, (float)height);
    }

    public void PaintSurface(
        DrawingContext dc,
        Rect contentBox,
        TextEngine engine,
        ArcDesignTokens tokens,
        Color accent,
        CodeMagicMoveSource restSource,
        CodeMagicMoveBand[] restBands,
        CodeMagicMovePlan? plan,
        int maxColumns,
        int maxLineCount,
        double displayedLines,
        double rubberOffset,
        bool showFocusRing)
    {
        // Keep font sizing synchronized with actual painted width (handles resizes cleanly).
        MeasureSurface(engine, contentBox.Width, maxColumns, maxLineCount, displayedLines);

        if (Math.Abs(_cacheFontSize - _fittedFontSize) > 0.001)
        {
            _cacheFontSize = _fittedFontSize;
            _layoutCache.Clear();
            _glyphRunCache.Clear();
        }

        float w = contentBox.Width;
        float h = contentBox.Height;
        if (w <= 0.5f || h <= 0.5f)
        {
            return;
        }

        dc.Save();
        dc.ClipRect(contentBox);

        // 1. Changed-line accent bands & left hairline rule.
        double bandFillOpacity = tokens.IsDark ? 0.11 : 0.07;
        DrawBands(dc, plan, restBands, accent, bandFillOpacity, w);

        // 2. Right-aligned line numbers, fading smoothly as the surface grows/shrinks.
        DrawLineNumbers(dc, engine, maxLineCount, h, tokens.TextMuted);

        // 3. Words & typing caret (shifted horizontally during rubber-band overscroll).
        if (Math.Abs(rubberOffset) > 0.01)
        {
            dc.Save();
            dc.Translate((float)rubberOffset, 0f);
            DrawWords(dc, engine, tokens, restSource, plan, maxLineCount);
            DrawCaret(dc, plan, accent, maxLineCount);
            dc.Restore();
        }
        else
        {
            DrawWords(dc, engine, tokens, restSource, plan, maxLineCount);
            DrawCaret(dc, plan, accent, maxLineCount);
        }

        dc.Restore();

        // 4. Keyboard focus ring along the code area.
        if (showFocusRing)
        {
            var ringRect = contentBox.Inflate(-1f);
            dc.StrokeRect(ringRect, tokens.FocusRing, s_focusRingStroke);
        }
    }

    private void DrawBands(
        DrawingContext dc,
        CodeMagicMovePlan? plan,
        CodeMagicMoveBand[] restBands,
        Color accent,
        double fillOpacity,
        float width)
    {
        if (plan is not null)
        {
            DrawBandSet(dc, plan.OldBands, plan.OldBandAlpha, accent, fillOpacity, width);
            DrawBandSet(dc, plan.ToBands, plan.BandAlpha, accent, fillOpacity, width);
        }
        else
        {
            for (int b = 0; b < restBands.Length; b++)
            {
                DrawBand(dc, restBands[b], 1.0, accent, fillOpacity, width);
            }
        }
    }

    private void DrawBandSet(
        DrawingContext dc,
        CodeMagicMoveBand[] bands,
        double[] alpha,
        Color accent,
        double fillOpacity,
        float width)
    {
        for (int b = 0; b < bands.Length; b++)
        {
            if (alpha[b] > 0.001)
            {
                DrawBand(dc, bands[b], alpha[b], accent, fillOpacity, width);
            }
        }
    }

    private void DrawBand(
        DrawingContext dc,
        CodeMagicMoveBand band,
        double alpha,
        Color accent,
        double fillOpacity,
        float width)
    {
        float y = (float)(_padY + band.Line * _lineHeight);
        float h = (float)(band.Count * _lineHeight);
        if (h <= 0.5f) return;

        Color fill = ArcSpecialParts.WithAlpha(accent, (float)(accent.A * fillOpacity * alpha));
        Color rule = ArcSpecialParts.WithAlpha(accent, (float)(accent.A * alpha));
        dc.FillRect(new Rect(0f, y, width, h), fill);
        dc.FillRect(new Rect(0f, y, (float)BandRuleWidth, h), rule);
    }

    private void DrawLineNumbers(
        DrawingContext dc,
        TextEngine engine,
        int maxLineCount,
        float height,
        Color lineNumberColor)
    {
        int count = Math.Max(1, maxLineCount);
        double visible = height - _padY * 2.0;
        int digits = DigitsOf(count);
        double right = _padX + digits * _charWidth;

        for (int i = 0; i < count; i++)
        {
            double top = i * _lineHeight;
            double shown = Math.Clamp((visible - top) / _lineHeight, 0.0, 1.0);
            if (shown <= 0.001)
            {
                break;
            }
            string numText = i < s_lineNumbers.Length
                ? s_lineNumbers[i]
                : (i + 1).ToString(CultureInfo.InvariantCulture);
            Color c = shown >= 0.999
                ? lineNumberColor
                : ArcSpecialParts.WithAlpha(lineNumberColor, (float)(lineNumberColor.A * shown));

            if (_isTrueMonospace && _monoFace is not null && _asciiGlyphs is not null)
            {
                double x = right - numText.Length * _charWidth;
                DrawAsciiFast(dc, numText, numText.Length, x, _padY + top, c);
            }
            else
            {
                TextLayout layout = GetOrCreateLayout(engine, numText, lineNumberColor);
                double x = right - layout.Width;
                double y = _padY + top + (_lineHeight - layout.Height) * 0.5;
                if (shown >= 0.999)
                {
                    layout.Paint(dc, new Point((float)x, (float)y));
                }
                else
                {
                    dc.PushLayer(new LayerOptions((float)shown));
                    layout.Paint(dc, new Point((float)x, (float)y));
                    dc.PopLayer();
                }
            }
        }
    }

    private void DrawWords(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        CodeMagicMoveSource restSource,
        CodeMagicMovePlan? plan,
        int maxLineCount)
    {
        double left = GetTextLeft(maxLineCount);
        double top = _padY;
        bool isDark = tokens.IsDark;
        Color fg = tokens.Foreground;

        if (plan is null)
        {
            CodeMagicMoveWord[] words = restSource.Words;
            CodeMagicMoveSyntaxKind[]? kinds = restSource.Kinds;
            for (int i = 0; i < words.Length; i++)
            {
                CodeMagicMoveWord word = words[i];
                CodeMagicMoveSyntaxKind kind = kinds is not null && i < kinds.Length ? kinds[i] : CodeMagicMoveSyntaxKind.None;
                Color color = CodeMagicMoveHighlighter.GetColor(kind, isDark, fg);
                DrawWord(dc, engine, word.Text, color, left + word.Column * _charWidth, top + word.Line * _lineHeight, 1.0, word.Text.Length);
            }
            return;
        }

        CodeMagicMoveSyntaxKind[]? toKinds = plan.To.Kinds;
        CodeMagicMoveSyntaxKind[]? fromKinds = plan.From.Source.Kinds;

        for (int k = 0; k < plan.Roles.Length; k++)
        {
            double alpha = plan.Alpha[k];
            int chars = plan.Chars[k];
            if (alpha <= 0.001 || chars <= 0)
            {
                continue;
            }

            CodeMagicMoveRole role = plan.Roles[k];
            int wordIdx = plan.Words[k];
            Color color;
            if (role == CodeMagicMoveRole.Removed)
            {
                CodeMagicMoveSyntaxKind kFrom = fromKinds is not null && wordIdx < fromKinds.Length
                    ? fromKinds[wordIdx]
                    : CodeMagicMoveSyntaxKind.None;
                color = CodeMagicMoveHighlighter.GetColor(kFrom, isDark, fg);
            }
            else if (role == CodeMagicMoveRole.Kept)
            {
                CodeMagicMoveSyntaxKind kTo = toKinds is not null && wordIdx < toKinds.Length
                    ? toKinds[wordIdx]
                    : CodeMagicMoveSyntaxKind.None;
                Color toColor = CodeMagicMoveHighlighter.GetColor(kTo, isDark, fg);
                int oldIdx = plan.OldWords[k];
                CodeMagicMoveSyntaxKind kFrom = fromKinds is not null && oldIdx >= 0 && oldIdx < fromKinds.Length
                    ? fromKinds[oldIdx]
                    : kTo;
                if (kFrom != kTo)
                {
                    Color fromColor = CodeMagicMoveHighlighter.GetColor(kFrom, isDark, fg);
                    color = ArcSpecialParts.LerpColor(fromColor, toColor, (float)plan.Progress[k]);
                }
                else
                {
                    color = toColor;
                }
            }
            else
            {
                CodeMagicMoveSyntaxKind kTo = toKinds is not null && wordIdx < toKinds.Length
                    ? toKinds[wordIdx]
                    : CodeMagicMoveSyntaxKind.None;
                color = CodeMagicMoveHighlighter.GetColor(kTo, isDark, fg);
            }

            DrawWord(
                dc,
                engine,
                plan.Texts[k],
                color,
                left + plan.X[k] * _charWidth,
                top + plan.Y[k] * _lineHeight,
                alpha,
                chars);
        }
    }

    private void DrawWord(
        DrawingContext dc,
        TextEngine engine,
        string text,
        Color color,
        double x,
        double y,
        double alpha,
        int chars)
    {
        int length = text.Length;
        if (length == 0 || chars <= 0) return;

        if (_isTrueMonospace && _monoFace is not null && _asciiGlyphs is not null && IsPrintableAscii(text))
        {
            Color effectiveColor = alpha >= 0.999
                ? color
                : ArcSpecialParts.WithAlpha(color, (float)(color.A * alpha));
            int visibleChars = Math.Min(chars, length);
            DrawAsciiFast(dc, text, visibleChars, x, y, effectiveColor);
            return;
        }

        TextLayout layout = GetOrCreateLayout(engine, text, color);
        var origin = new Point((float)x, (float)(y + (_lineHeight - layout.Height) * 0.5));
        bool needOpacity = alpha < 0.999;
        bool needClip = chars < length;

        if (needOpacity)
        {
            dc.PushLayer(new LayerOptions((float)alpha));
        }
        if (needClip)
        {
            double overflow = _fittedFontSize * 0.4;
            var clip = new Rect(
                (float)(x - _fittedFontSize * 0.3),
                (float)(y - overflow),
                (float)(_fittedFontSize * 0.3 + chars * _charWidth),
                (float)(_lineHeight + overflow * 2.0));
            dc.Save();
            dc.ClipRect(clip);
            layout.Paint(dc, origin);
            dc.Restore();
        }
        else
        {
            layout.Paint(dc, origin);
        }
        if (needOpacity)
        {
            dc.PopLayer();
        }
    }

    private void DrawAsciiFast(DrawingContext dc, string text, int charCount, double x, double y, Color color)
    {
        var key = new GlyphRunCacheKey(text, charCount);
        if (!_glyphRunCache.TryGetValue(key, out GlyphRun? run))
        {
            FontFace face = _monoFace!;
            ushort[] table = _asciiGlyphs!;
            float charW = (float)_charWidth;

            if (_glyphScratch.Length < charCount)
            {
                int cap = Math.Max(64, charCount);
                _glyphScratch = new ushort[cap];
                _posScratch = new Point[cap];
            }

            int count = 0;
            for (int i = 0; i < charCount; i++)
            {
                char ch = text[i];
                if (ch == ' ') continue;
                ushort g = table[ch];
                if (g == 0) continue;
                _glyphScratch[count] = g;
                _posScratch[count] = new Point(i * charW, 0f);
                count++;
            }

            if (count == 0)
            {
                return;
            }

            if (_glyphRunCache.Count >= 2048)
            {
                _glyphRunCache.Clear();
            }

            run = new GlyphRun(face, (float)_fittedFontSize, _glyphScratch.AsSpan(0, count), _posScratch.AsSpan(0, count));
            _glyphRunCache[key] = run;
        }

        dc.DrawGlyphRun(run, new Point((float)x, (float)(y + _baselineOffset)), color);
    }

    private void DrawCaret(DrawingContext dc, CodeMagicMovePlan? plan, Color accent, int maxLineCount)
    {
        if (plan is null) return;
        var (column, line, alpha) = plan.Caret;
        if (alpha <= 0.001) return;

        double caretH = _fittedFontSize * CaretHeight;
        double caretX = GetTextLeft(maxLineCount) + column * _charWidth - CaretWidth * 0.5;
        double caretY = _padY + line * _lineHeight + (_lineHeight - caretH) * 0.5;
        var rect = new Rect((float)caretX, (float)caretY, (float)CaretWidth, (float)caretH);
        Color color = alpha >= 0.999 ? accent : ArcSpecialParts.WithAlpha(accent, (float)(accent.A * alpha));
        dc.FillRoundRect(new RoundRect(rect, (float)(CaretWidth * 0.5)), color);
    }

    private TextLayout GetOrCreateLayout(TextEngine engine, string text, Color color)
    {
        uint argb = ColorToArgb(color);
        var key = new LayoutCacheKey(text, argb);
        if (_layoutCache.TryGetValue(key, out TextLayout? cached))
        {
            return cached;
        }
        if (_layoutCache.Count > 2048)
        {
            _layoutCache.Clear();
        }
        var style = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = (float)_fittedFontSize,
            Color = color,
        };
        TextLayout layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        _layoutCache[key] = layout;
        return layout;
    }

    private static bool IsPrintableAscii(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c < 32 || c > 126) return false;
        }
        return true;
    }

    private static uint ColorToArgb(Color c)
    {
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    /// <summary>
    /// Paints one <c>CodeMagicMoveDot</c> step pip: a 6px round pip that stretches to a 24px pill for the current step,
    /// with a clipped left-to-right accent fill showing autoplay dwell progress (full when paused/manual).
    /// </summary>
    public static void PaintDot(
        DrawingContext dc,
        Rect contentBox,
        double pipWidth,
        bool isCurrent,
        double fill,
        Color pipColor,
        Color fillColor)
    {
        float w = (float)Math.Max(PipSize, pipWidth);
        float h = (float)PipSize;
        float x = contentBox.X + (contentBox.Width - w) * 0.5f;
        float y = contentBox.Y + (contentBox.Height - h) * 0.5f;
        float r = h * 0.5f;
        var pipRect = new Rect(x, y, w, h);
        var pipRound = new RoundRect(pipRect, r);

        dc.FillRoundRect(pipRound, pipColor);

        if (isCurrent && fill > 0.001)
        {
            float clampedFill = (float)Math.Clamp(fill, 0.0, 1.0);
            dc.Save();
            dc.ClipRoundRect(pipRound);
            var fillRect = new Rect(x, y, w * clampedFill, h);
            dc.FillRoundRect(new RoundRect(fillRect, r), fillColor);
            dc.Restore();
        }
    }
}
