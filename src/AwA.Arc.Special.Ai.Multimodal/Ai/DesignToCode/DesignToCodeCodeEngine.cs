using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild streaming code renderer for <see cref="DesignToCode"/>
/// (1:1 port of official <c>TKCode.Arc.DesignToCodeCodeView</c> + <c>AiTextFades</c> + code placeholder):
/// <list type="bullet">
///   <item>Incremental line parsing: settled lines preserve their syntax tokens and cached <see cref="TextLayout"/>s untouched.</item>
///   <item>Right-aligned tabular monospace line numbers in a gutter (<c>GutterGap = 14 px</c>), cached per line number.</item>
///   <item>Wrapped code lines with native hanging indent (<c>2 chars</c>) so nothing scrolls sideways.</item>
///   <item>Region row tinting: quiet <c>AccentSubtle</c> (<c>0.45</c>) for <see cref="WritingRegion"/>, stronger (<c>0.90</c>) for <see cref="HighlightedRegion"/>.</item>
///   <item>Per-chunk 140 ms glyph fade-in (<c>StandardEase</c>) using <see cref="TextLayout.GetSelectionRects"/> clipping so settled glyphs draw once at full opacity.</item>
///   <item>Smooth internal vertical scroll viewport (auto-following while writing, stopping when scrolled up, jumping to regions on click/focus).</item>
///   <item>Centered Code placeholder with 160 ms crossfade when code is empty — zero DOM rebuilds across Analyzing → Writing → Done.</item>
/// </list>
/// </summary>
internal sealed class DesignToCodeCodeEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private sealed class CodeLine
    {
        public int Start;
        public int Length;
        public int Indent;
        public string? Region;
        public DesignToCodeSyntaxSpan[]? Tokens;
        public TextLayout? Layout;
        public float LayoutRoom = float.NaN;
        public uint PaletteStamp;
        public float IndentWidth;
        public float Top;
        public float Height;
    }

    private readonly record struct ChunkFade(int Start, int End, double Born);

    private readonly List<CodeLine> _lines = new();
    private readonly List<ChunkFade> _fades = new();
    private readonly List<Rect> _fadeRectsScratch = new();
    private Dictionary<int, TextLayout>? _numberLayouts;
    private TextEngine? _engine;
    private uint _numberPaletteStamp;
    private float _charWidth = float.NaN;
    private float _gutterWidth;
    private float _lastViewportWidth = float.NaN;
    private float _lastViewportHeight = float.NaN;
    private float _contentHeight;
    private float _scrollY;
    private bool _following = true;

    private string _code = string.Empty;
    private string _language = "tsx";
    private Func<int, string?> _regionAt = static _ => null;
    private string? _highlighted;
    private string? _writing;
    private double _fadeClock;

    // Crossfading empty/ready/analyzing/error placeholder drawn when code is empty
    private string? _placeholderText;
    private string? _leavingPlaceholderText;
    private double _placeholderFade = 1.0;
    private bool _placeholderFading;
    private TextLayout? _placeholderLayout;
    private string? _cachedPlaceholderText;
    private float _cachedPlaceholderWidth = float.NaN;
    private uint _cachedPlaceholderColor;
    private TextLayout? _leavingPlaceholderLayout;
    private string? _cachedLeavingPlaceholderText;
    private float _cachedLeavingPlaceholderWidth = float.NaN;
    private uint _cachedLeavingPlaceholderColor;

    public string Code => _code;
    public int LineCount => _lines.Count;
    public int PaintCount { get; private set; }
    public float ScrollY => _scrollY;
    public float ContentHeight => _contentHeight;
    public float ViewportHeight => float.IsFinite(_lastViewportHeight) ? _lastViewportHeight : 0f;
    public bool Following => _following;

    public string? HighlightedRegion
    {
        get => _highlighted;
        set => _highlighted = value;
    }

    public string? WritingRegion
    {
        get => _writing;
        set => _writing = value;
    }

    public string Language
    {
        get => _language;
        set
        {
            string norm = DesignToCodeHighlighter.NormalizeLanguage(value);
            if (string.Equals(_language, norm, StringComparison.Ordinal)) return;
            _language = norm;
            for (int i = 0; i < _lines.Count; i++)
            {
                _lines[i].Tokens = null;
                _lines[i].Layout = null;
            }
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        return _fades.Count > 0 || _placeholderFading;
    }

    /// <summary>Snapshot of active chunk fades with their progress (for tests).</summary>
    public List<(int Start, int End, double Progress)> FadesSnapshot()
    {
        var list = new List<(int, int, double)>(_fades.Count);
        for (int i = 0; i < _fades.Count; i++)
        {
            list.Add((_fades[i].Start, _fades[i].End, FadeOpacityAt(i)));
        }
        return list;
    }

    /// <summary>The region id of each source line (for tests).</summary>
    public List<string?> LineRegions()
    {
        var list = new List<string?>(_lines.Count);
        for (int i = 0; i < _lines.Count; i++)
        {
            list.Add(_lines[i].Region);
        }
        return list;
    }

    /// <summary>Whether line <paramref name="index"/> has syntax tokens computed.</summary>
    public bool HasTokens(int index)
        => index >= 0 && index < _lines.Count && _lines[index].Tokens is { Length: > 0 };

    public void SetPlaceholder(string? text, ArcMotionLevel level, bool animate)
    {
        if (string.Equals(_placeholderText, text, StringComparison.Ordinal)) return;
        if (animate && level == ArcMotionLevel.Full && _placeholderText is not null)
        {
            _leavingPlaceholderText = _placeholderText;
            _placeholderText = text;
            _placeholderFade = 0.0;
            _placeholderFading = true;
        }
        else
        {
            _leavingPlaceholderText = null;
            _placeholderText = text;
            _placeholderFade = 1.0;
            _placeholderFading = false;
        }
    }

    public void SetCode(string code, Func<int, string?> regionAt, bool fade, bool isWriting)
    {
        _regionAt = regionAt;
        code ??= string.Empty;
        if (string.Equals(code, _code, StringComparison.Ordinal))
        {
            return;
        }

        int keep = 0;
        int n = Math.Min(code.Length, _code.Length);
        while (keep < n && code[keep] == _code[keep])
        {
            keep++;
        }
        _code = code;

        // Keep settled lines before the first changed character completely intact (0 TextLayout rebuilds!).
        int first = 0;
        while (first < _lines.Count && _lines[first].Start + _lines[first].Length < keep)
        {
            first++;
        }
        if (first < _lines.Count)
        {
            _lines.RemoveRange(first, _lines.Count - first);
        }

        int start = first == 0 ? 0 : _lines[first - 1].Start + _lines[first - 1].Length + 1;
        while (start <= code.Length)
        {
            int newline = code.IndexOf('\n', start);
            int end = newline < 0 ? code.Length : newline;
            if (newline < 0 && start == code.Length && _lines.Count > 0)
            {
                break;
            }
            _lines.Add(MakeLine(code, start, end));
            if (newline < 0)
            {
                break;
            }
            start = newline + 1;
        }

        // Truncate fades past keep
        for (int i = _fades.Count - 1; i >= 0; i--)
        {
            var f = _fades[i];
            if (f.Start >= keep)
            {
                _fades.RemoveAt(i);
            }
            else if (f.End > keep)
            {
                _fades[i] = f with { End = keep };
            }
        }

        if (fade && code.Length > keep)
        {
            _fades.Add(new ChunkFade(keep, code.Length, _fadeClock));
        }

        if (code.Length == 0)
        {
            _scrollY = 0f;
            _following = true;
        }
        else if (isWriting && _following)
        {
            // Keep bottom visible once laid out on next paint
            _scrollY = float.MaxValue;
        }
    }

    public void RefreshRegions()
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            line.Region = _regionAt(line.Start + line.Indent);
        }
    }

    public void SettleFades()
    {
        _fades.Clear();
    }

    public void ResetScroll(bool follow = true)
    {
        _scrollY = 0f;
        _following = follow;
    }

    public bool ScrollBy(float deltaY)
    {
        if (_lines.Count == 0 || !float.IsFinite(_lastViewportHeight) || _lastViewportHeight <= 0f)
        {
            return false;
        }
        float maxScroll = MathF.Max(0f, _contentHeight - _lastViewportHeight);
        float prev = _scrollY;
        _scrollY = Math.Clamp(_scrollY + deltaY, 0f, maxScroll);
        if (deltaY < 0f)
        {
            _following = false;
        }
        else if (_scrollY >= maxScroll - 4f)
        {
            _following = true;
        }
        return MathF.Abs(_scrollY - prev) > 0.25f;
    }

    public (int First, int Last)? LinesOf(string region)
    {
        int first = -1;
        int last = -1;
        for (int i = 0; i < _lines.Count; i++)
        {
            if (string.Equals(_lines[i].Region, region, StringComparison.Ordinal))
            {
                if (first < 0) first = i;
                last = i;
            }
        }
        return first < 0 ? null : (first, last);
    }

    public bool ScrollRegionIntoView(string region)
    {
        var range = LinesOf(region);
        if (range is null) return false;
        _following = false;
        var (first, last) = range.Value;
        float top = _lines[first].Top;
        float bottom = _lines[last].Top + _lines[last].Height;
        if (!float.IsFinite(_lastViewportHeight) || _lastViewportHeight <= 0f)
        {
            _scrollY = MathF.Max(0f, top - DesignToCodeToken.CodePaddingTop);
            return true;
        }
        float maxScroll = MathF.Max(0f, _contentHeight - _lastViewportHeight);
        float next = _scrollY;
        if (top < _scrollY)
        {
            next = MathF.Max(0f, top - DesignToCodeToken.CodePaddingTop);
        }
        else if (bottom > _scrollY + _lastViewportHeight)
        {
            next = Math.Clamp(bottom - _lastViewportHeight + DesignToCodeToken.CodePaddingBottom, 0f, maxScroll);
        }
        bool changed = MathF.Abs(next - _scrollY) > 0.25f;
        _scrollY = next;
        return changed;
    }

    public string? RegionAtY(float localY)
    {
        if (_lines.Count == 0) return null;
        float docY = localY + _scrollY;
        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (docY >= line.Top && docY < line.Top + line.Height)
            {
                return line.Region;
            }
        }
        return null;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        _fadeClock += dt;

        if (_fades.Count > 0)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fades.Clear();
                dirty = true;
            }
            else
            {
                for (int i = _fades.Count - 1; i >= 0; i--)
                {
                    if (_fadeClock - _fades[i].Born >= DesignToCodeToken.ChunkFadeSeconds)
                    {
                        _fades.RemoveAt(i);
                    }
                }
                dirty = true;
            }
        }

        if (_placeholderFading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _placeholderFade = 1.0;
                _leavingPlaceholderText = null;
                _placeholderFading = false;
                dirty = true;
            }
            else
            {
                _placeholderFade = Math.Min(1.0, _placeholderFade + dt / DesignToCodeToken.PlaceholderSwapSeconds);
                if (_placeholderFade >= 1.0)
                {
                    _placeholderFade = 1.0;
                    _leavingPlaceholderText = null;
                    _placeholderFading = false;
                }
                dirty = true;
            }
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens, DesignToCodeIconCache icons)
    {
        PaintCount++;
        float vw = contentBox.Width;
        float vh = contentBox.Height;
        if (vw <= 1f || vh <= 1f) return;

        _lastViewportWidth = vw;
        _lastViewportHeight = vh;

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, vw, vh));

        if (_lines.Count == 0)
        {
            PaintPlaceholder(dc, vw, vh, engine, tokens, icons);
            dc.Restore();
            return;
        }

        EnsureLayout(engine, vw, tokens);

        float maxScroll = MathF.Max(0f, _contentHeight - vh);
        if (_scrollY > maxScroll)
        {
            _scrollY = maxScroll;
        }

        float scrollY = _scrollY;
        float codeX = _gutterWidth;
        Color writingTint = ArcSpecialAiParts.WithAlpha(tokens.AccentSubtle, tokens.AccentSubtle.A * DesignToCodeToken.WritingTintOpacity);
        Color highlightTint = ArcSpecialAiParts.WithAlpha(tokens.AccentSubtle, tokens.AccentSubtle.A * DesignToCodeToken.HighlightTintOpacity);

        // Paint only visible lines in viewport
        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            float y = line.Top - scrollY;
            if (y + line.Height < -4f) continue;
            if (y > vh + 4f) break;

            // Region row tint
            if (line.Region is { } region)
            {
                if (string.Equals(region, _highlighted, StringComparison.Ordinal))
                {
                    dc.FillRect(new Rect(0f, y, vw, line.Height), highlightTint);
                }
                else if (string.Equals(region, _writing, StringComparison.Ordinal))
                {
                    dc.FillRect(new Rect(0f, y, vw, line.Height), writingTint);
                }
            }

            // Right-aligned gutter line number
            var numLayout = GetNumberLayout(engine, i + 1, tokens);
            float numX = _gutterWidth - DesignToCodeToken.GutterGap - numLayout.Width;
            float numY = y + (DesignToCodeToken.CodeLineHeight - numLayout.Height) * 0.5f;
            numLayout.Paint(dc, new Point(numX, numY));

            // Syntax-highlighted line (with per-chunk 140 ms fades when active)
            if (line.Layout is { } layout && line.Length > line.Indent)
            {
                var origin = new Point(codeX + line.IndentWidth, y);
                PaintCodeLine(dc, line, layout, origin);
            }
        }

        // Subtle overlay vertical scrollbar thumb when content exceeds viewport
        if (_contentHeight > vh + 1f)
        {
            float trackH = MathF.Max(16f, vh - 12f);
            float thumbH = MathF.Max(24f, trackH * (vh / _contentHeight));
            float ratio = maxScroll > 0f ? scrollY / maxScroll : 0f;
            float thumbY = 6f + (trackH - thumbH) * ratio;
            dc.FillRoundRect(
                new RoundRect(new Rect(vw - 6f, thumbY, 3.5f, thumbH), 1.75f),
                ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * 0.35f));
        }

        dc.Restore();
    }

    private void PaintCodeLine(DrawingContext dc, CodeLine line, TextLayout layout, Point origin)
    {
        int textStart = line.Start + line.Indent;
        int textEnd = line.Start + line.Length;
        if (_fades.Count == 0 || !OverlapsFade(textStart, textEnd))
        {
            layout.Paint(dc, origin);
            return;
        }

        // Partition [textStart, textEnd) into settled and fading segments
        int cursor = textStart;
        // Fades are appended monotonically, so iterate in order
        for (int f = 0; f < _fades.Count; f++)
        {
            var fade = _fades[f];
            if (fade.End <= cursor || fade.Start >= textEnd) continue;

            int segStart = Math.Max(fade.Start, cursor);
            int segEnd = Math.Min(fade.End, textEnd);
            if (segStart > cursor)
            {
                PaintRange(dc, layout, origin, cursor - textStart, segStart - textStart, 1f);
            }
            if (segEnd > segStart)
            {
                float op = (float)FadeOpacityAt(f);
                if (op > 0.004f)
                {
                    PaintRange(dc, layout, origin, segStart - textStart, segEnd - textStart, op);
                }
                cursor = segEnd;
            }
        }
        if (cursor < textEnd)
        {
            PaintRange(dc, layout, origin, cursor - textStart, textEnd - textStart, 1f);
        }
    }

    private void PaintRange(DrawingContext dc, TextLayout layout, Point origin, int localStart, int localEnd, float opacity)
    {
        _fadeRectsScratch.Clear();
        layout.GetSelectionRects(new TextRange(localStart, localEnd), _fadeRectsScratch);
        if (_fadeRectsScratch.Count == 0)
        {
            return;
        }
        for (int i = 0; i < _fadeRectsScratch.Count; i++)
        {
            var r = _fadeRectsScratch[i];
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

    private double FadeOpacityAt(int index)
    {
        double t = Math.Clamp((_fadeClock - _fades[index].Born) / DesignToCodeToken.ChunkFadeSeconds, 0.0, 1.0);
        return DesignToCodeToken.StandardEase(t);
    }

    private void PaintPlaceholder(DrawingContext dc, float vw, float vh, TextEngine engine, ArcDesignTokens tokens, DesignToCodeIconCache icons)
    {
        if (string.IsNullOrEmpty(_placeholderText) && string.IsNullOrEmpty(_leavingPlaceholderText))
        {
            return;
        }
        float maxW = MathF.Min(260f, MathF.Max(80f, vw - 48f));
        double p = DesignToCodeToken.StandardEase(_placeholderFade);

        if (_placeholderFading && !string.IsNullOrEmpty(_leavingPlaceholderText))
        {
            float leaveAlpha = DesignToCodeToken.OutgoingAlpha(_placeholderFade);
            if (leaveAlpha > 0.004f)
            {
                DrawPlaceholderBlock(dc, vw, vh, maxW, engine, tokens, icons, _leavingPlaceholderText!, leaveAlpha, isLeaving: true);
            }
        }
        if (!string.IsNullOrEmpty(_placeholderText))
        {
            float enterAlpha = _placeholderFading ? (float)p : 1f;
            if (enterAlpha > 0.004f)
            {
                DrawPlaceholderBlock(dc, vw, vh, maxW, engine, tokens, icons, _placeholderText!, enterAlpha, isLeaving: false);
            }
        }
    }

    private void DrawPlaceholderBlock(
        DrawingContext dc,
        float vw,
        float vh,
        float maxW,
        TextEngine engine,
        ArcDesignTokens tokens,
        DesignToCodeIconCache icons,
        string text,
        float alpha,
        bool isLeaving)
    {
        Color color = tokens.TextMuted;
        uint colorKey = DesignToCodeToken.PackRgba(color);
        TextLayout layout;
        if (isLeaving)
        {
            if (_leavingPlaceholderLayout is null || !ReferenceEquals(_engine, engine)
                || !string.Equals(_cachedLeavingPlaceholderText, text, StringComparison.Ordinal)
                || MathF.Abs(_cachedLeavingPlaceholderWidth - maxW) > 1f
                || _cachedLeavingPlaceholderColor != colorKey)
            {
                _leavingPlaceholderLayout = CreatePlaceholderLayout(engine, text, maxW, color);
                _cachedLeavingPlaceholderText = text;
                _cachedLeavingPlaceholderWidth = maxW;
                _cachedLeavingPlaceholderColor = colorKey;
            }
            layout = _leavingPlaceholderLayout;
        }
        else
        {
            if (_placeholderLayout is null || !ReferenceEquals(_engine, engine)
                || !string.Equals(_cachedPlaceholderText, text, StringComparison.Ordinal)
                || MathF.Abs(_cachedPlaceholderWidth - maxW) > 1f
                || _cachedPlaceholderColor != colorKey)
            {
                _placeholderLayout = CreatePlaceholderLayout(engine, text, maxW, color);
                _cachedPlaceholderText = text;
                _cachedPlaceholderWidth = maxW;
                _cachedPlaceholderColor = colorKey;
            }
            layout = _placeholderLayout;
        }

        const float iconSize = 20f;
        const float gap = 10f;
        float totalH = iconSize + gap + layout.Height;
        float topY = MathF.Max(12f, (vh - totalH) * 0.5f);

        icons.Draw(
            dc,
            ArcIcons.Code,
            new Rect((vw - iconSize) * 0.5f, topY, iconSize, iconSize),
            ArcSpecialAiParts.WithAlpha(color, color.A * alpha));

        float textX = (vw - maxW) * 0.5f;
        float textY = topY + iconSize + gap;
        if (alpha >= 0.995f)
        {
            layout.Paint(dc, new Point(textX, textY));
        }
        else
        {
            dc.PushLayer(new LayerOptions(alpha));
            layout.Paint(dc, new Point(textX, textY));
            dc.PopLayer();
        }
    }

    private static TextLayout CreatePlaceholderLayout(TextEngine engine, string text, float maxW, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = DesignToCodeToken.UiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Normal,
            Color = color,
            LineHeight = new LineHeight(new PixelLineHeight(19f)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Center,
            WhiteSpace = WhiteSpace.Normal,
        };
        return engine.CreateLayout(text, para, maxW);
    }

    private void EnsureLayout(TextEngine engine, float viewportWidth, ArcDesignTokens tokens)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _charWidth = float.NaN;
            _numberLayouts?.Clear();
            for (int i = 0; i < _lines.Count; i++) _lines[i].Layout = null;
        }

        if (float.IsNaN(_charWidth))
        {
            var probeStyle = new TextStyle
            {
                FontFamilies = DesignToCodeToken.MonoFonts,
                FontSize = DesignToCodeToken.CodeFontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.Foreground,
            };
            var probe = engine.CreateLayout("0000000000", new ParagraphStyle { TextStyle = probeStyle, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap }, float.PositiveInfinity);
            _charWidth = MathF.Max(1f, probe.Width * 0.1f);
        }

        int digits = Math.Max(2, _lines.Count.ToString(CultureInfo.InvariantCulture).Length);
        _gutterWidth = MathF.Ceiling(digits * _charWidth + DesignToCodeToken.GutterLeftPad + DesignToCodeToken.GutterGap);

        uint stamp = ComputePaletteStamp(tokens);
        float hangPx = DesignToCodeToken.HangingIndentChars * _charWidth;
        float top = DesignToCodeToken.CodePaddingTop;

        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            float indentW = line.Indent * _charWidth;
            float room = MathF.Max(_charWidth * 8f, viewportWidth - DesignToCodeToken.CodePaddingRight - _gutterWidth - indentW);
            line.IndentWidth = indentW;

            if (line.Length > line.Indent && (line.Layout is null || MathF.Abs(line.LayoutRoom - room) > 0.5f || line.PaletteStamp != stamp))
            {
                line.Layout = BuildLineLayout(engine, line, room, hangPx, tokens);
                line.LayoutRoom = room;
                line.PaletteStamp = stamp;
            }

            line.Top = top;
            int visualLines = line.Layout is not null ? Math.Max(1, line.Layout.LineCount) : 1;
            line.Height = visualLines * DesignToCodeToken.CodeLineHeight;
            top += line.Height;
        }

        _contentHeight = top + DesignToCodeToken.CodePaddingBottom;
    }

    private TextLayout BuildLineLayout(TextEngine engine, CodeLine line, float room, float hangPx, ArcDesignTokens tokens)
    {
        int textStart = line.Start + line.Indent;
        int len = line.Length - line.Indent;
        string text = len > 0 ? _code.Substring(textStart, len) : string.Empty;

        line.Tokens ??= DesignToCodeHighlighter.TokenizeLine(text.AsSpan(), _language);
        var spans = line.Tokens;

        var baseStyle = new TextStyle
        {
            FontFamilies = DesignToCodeToken.MonoFonts,
            FontSize = DesignToCodeToken.CodeFontSize,
            FontWeight = FontWeight.Normal,
            Color = tokens.Foreground,
            LineHeight = new LineHeight(new PixelLineHeight(DesignToCodeToken.CodeLineHeight)),
        };
        var paraStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = WhiteSpace.PreWrap,
            OverflowWrap = OverflowWrap.BreakWord,
            TextIndent = hangPx,
            HangingIndent = true,
        };

        if (spans.Length == 0)
        {
            return engine.CreateLayout(text, paraStyle, room);
        }

        var pb = engine.CreateParagraphBuilder(paraStyle);
        var kindStyles = new TextStyle[10];
        int cursor = 0;
        for (int i = 0; i < spans.Length; i++)
        {
            var sp = spans[i];
            if (sp.Start > cursor)
            {
                pb.AddText(text.Substring(cursor, sp.Start - cursor));
            }
            if (sp.Length > 0 && sp.Start + sp.Length <= text.Length)
            {
                int k = (int)sp.Kind;
                var spanStyle = kindStyles[k];
                if (spanStyle is null)
                {
                    spanStyle = new TextStyle
                    {
                        FontFamilies = DesignToCodeToken.MonoFonts,
                        FontSize = DesignToCodeToken.CodeFontSize,
                        FontWeight = FontWeight.Normal,
                        Color = DesignToCodeHighlighter.ColorFor(sp.Kind, tokens),
                        LineHeight = new LineHeight(new PixelLineHeight(DesignToCodeToken.CodeLineHeight)),
                    };
                    kindStyles[k] = spanStyle;
                }
                pb.PushStyle(spanStyle);
                pb.AddText(text.Substring(sp.Start, sp.Length));
                pb.Pop();
                cursor = sp.Start + sp.Length;
            }
        }
        if (cursor < text.Length)
        {
            pb.AddText(text.Substring(cursor));
        }

        var layout = pb.Build();
        layout.Layout(room);
        return layout;
    }

    private TextLayout GetNumberLayout(TextEngine engine, int number, ArcDesignTokens tokens)
    {
        uint colorStamp = DesignToCodeToken.PackRgba(tokens.TextMuted);
        var layouts = _numberLayouts ??= new Dictionary<int, TextLayout>(64);
        if (_numberPaletteStamp != colorStamp)
        {
            _numberPaletteStamp = colorStamp;
            layouts.Clear();
        }
        if (!layouts.TryGetValue(number, out var layout))
        {
            var style = new TextStyle
            {
                FontFamilies = DesignToCodeToken.MonoFonts,
                FontSize = DesignToCodeToken.CodeFontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextMuted,
                LineHeight = new LineHeight(new PixelLineHeight(DesignToCodeToken.CodeLineHeight)),
                Features = s_tabular,
            };
            layout = engine.CreateLayout(
                number.ToString(CultureInfo.InvariantCulture),
                new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap },
                float.PositiveInfinity);
            layouts[number] = layout;
        }
        return layout;
    }

    private CodeLine MakeLine(string code, int start, int end)
    {
        int indent = 0;
        while (start + indent < end && code[start + indent] is ' ' or '\t')
        {
            indent++;
        }
        return new CodeLine
        {
            Start = start,
            Length = end - start,
            Indent = indent,
            Region = _regionAt(start + indent),
        };
    }

    private static uint ComputePaletteStamp(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = t.IsDark ? 2166136261u : 16777619u;
            h = (h * 16777619u) ^ DesignToCodeToken.PackRgba(t.Foreground);
            h = (h * 16777619u) ^ DesignToCodeToken.PackRgba(t.TextMuted);
            h = (h * 16777619u) ^ DesignToCodeToken.PackRgba(t.TextSecondary);
            return h == 0u ? 1u : h;
        }
    }
}
