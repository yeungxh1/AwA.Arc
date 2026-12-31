using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild message renderer for <see cref="ToneTuner"/> (1:1 port of official
/// <c>TKCode.Arc.ToneTunerMessage</c> + <c>SpringSizeDecorator</c>):
/// <list type="bullet">
///   <item>Multi-paragraph text where only changed sentences crossfade (<c>100 ms</c> fade-out → atomic swap →
///     <c>160 ms</c> fade-in); unchanged sentences remain at full opacity without flickering.</item>
///   <item>Word-level diff highlights rendered behind each paragraph via <see cref="TextLayout.GetSelectionRects"/>
///     with <c>4 px</c> corner radius and <c>(2, 1) px</c> outset, fading with both sentence alpha and the
///     <c>160 ms</c> Changes switch opacity.</item>
///   <item>Height reservation across all voices at current Formality/Detail plus a bounce-free critically damped
///     <c>0.26 s</c> height spring when Formality or Detail changes.</item>
/// </list>
/// </summary>
internal sealed class ToneTunerMessageEngine
{
    public bool Mail { get; set; }
    private const int AlphaSteps = 32;

    private enum CrossfadePhase
    {
        Idle,
        FadeOut,
        FadeIn,
    }

    internal sealed class Piece
    {
        public required string Text { get; init; }
        public required int Start { get; init; }
        public required bool IsSentence { get; init; }
        public double Alpha { get; set; } = 1.0;
        public double From { get; set; } = 1.0;
        public double To { get; set; } = 1.0;
        public List<(int Start, int Length)> Highlights { get; } = [];
    }

    internal sealed class Paragraph
    {
        public string Text { get; set; } = string.Empty;
        public int Offset { get; set; }
        public List<Piece> Pieces { get; set; } = [];
        public TextLayout? Layout { get; set; }
        public float LayoutWidth { get; set; } = float.NaN;
        public bool Dirty { get; set; } = true;
    }

    private readonly List<Paragraph> _paragraphs = [];
    private readonly List<Rect> _rectScratch = new(8);
    private readonly Dictionary<string, double> _heightCache = new(StringComparer.Ordinal);
    private float _heightCacheWidth = float.NaN;

    private IReadOnlyList<string> _reserved = [];
    private IReadOnlyList<(int Start, int Length)> _ranges = [];
    private string _text = string.Empty;

    // Crossfade state
    private CrossfadePhase _phase = CrossfadePhase.Idle;
    private double _phaseElapsed;
    private bool _showChanges = true;
    private double _changesOpacity = 1.0;
    private double _changesFrom = 1.0;
    private double _changesTarget = 1.0;
    private double _changesElapsed = ToneTunerToken.ChangesFadeSeconds;

    // Height spring state
    private float LinePixels => Mail ? 24f : ToneTunerToken.MessageLineHeight;
    private float ParagraphPixels => Mail ? 12f : ToneTunerToken.ParagraphGap;
    private float OutsetY => Mail ? -.5f : ToneTunerToken.HighlightOutsetY;

    private double _displayedHeight = ToneTunerToken.MessageLineHeight * 3.0;
    private double _heightVelocity;
    private double _naturalHeight = ToneTunerToken.MessageLineHeight * 3.0;
    private bool _heightInitialized;
    private float _lastMeasureWidth = float.NaN;
    private float _lastPaintWidth = float.NaN;
    private bool _contentChanged;

    // Cached text engine, builder & quantized alpha styles
    private TextEngine? _engine;
    private ParagraphBuilder? _builder;
    private uint _colorStamp;
    private Color _cachedFg;
    private readonly TextStyle?[] _alphaStyles = new TextStyle?[AlphaSteps + 1];

    internal float LastPaintWidth => _lastPaintWidth;
    internal TextEngine? LastTextEngine => _engine;

    public string Text => _text;
    public bool IsSwapping => _phase != CrossfadePhase.Idle;
    public double DisplayedHeight => _displayedHeight;
    public double NaturalHeight => _naturalHeight;
    public double ChangesOpacity => _changesOpacity;
    public int PaintCount { get; private set; }

    public bool IsHeightAnimating =>
        _heightInitialized
        && (Math.Abs(_displayedHeight - _naturalHeight) > 0.15 || Math.Abs(_heightVelocity) > 0.15);

    public bool IsChangesAnimating =>
        Math.Abs(_changesOpacity - _changesTarget) > 0.002 && _changesElapsed < ToneTunerToken.ChangesFadeSeconds;

    public bool IsAnimating => IsSwapping || IsChangesAnimating || IsHeightAnimating;

    /// <summary>Snapshot of current paragraph texts (for tests).</summary>
    public List<string> ParagraphTexts
    {
        get
        {
            var list = new List<string>(_paragraphs.Count);
            for (int i = 0; i < _paragraphs.Count; i++) list.Add(_paragraphs[i].Text);
            return list;
        }
    }

    /// <summary>Snapshot of current sentence texts and their opacities (for tests).</summary>
    public List<(string Text, double Alpha)> Sentences
    {
        get
        {
            var list = new List<(string, double)>();
            for (int i = 0; i < _paragraphs.Count; i++)
            {
                var pieces = _paragraphs[i].Pieces;
                for (int j = 0; j < pieces.Count; j++)
                {
                    if (pieces[j].IsSentence) list.Add((pieces[j].Text, pieces[j].Alpha));
                }
            }
            return list;
        }
    }

    /// <summary>Snapshot of current highlighted substrings and their effective opacities (for tests).</summary>
    public List<(string Text, double Opacity)> Highlights
    {
        get
        {
            var list = new List<(string, double)>();
            for (int i = 0; i < _paragraphs.Count; i++)
            {
                var p = _paragraphs[i];
                for (int j = 0; j < p.Pieces.Count; j++)
                {
                    var piece = p.Pieces[j];
                    double op = Math.Clamp(piece.Alpha, 0.0, 1.0) * _changesOpacity;
                    for (int k = 0; k < piece.Highlights.Count; k++)
                    {
                        var (start, length) = piece.Highlights[k];
                        if (start >= 0 && start + length <= p.Text.Length)
                        {
                            list.Add((p.Text.Substring(start, length), op));
                        }
                    }
                }
            }
            return list;
        }
    }

    public void SetReserved(IReadOnlyList<string> texts)
    {
        bool same = _reserved.Count == texts.Count;
        if (same)
        {
            for (int i = 0; i < texts.Count; i++)
            {
                if (!string.Equals(_reserved[i], texts[i], StringComparison.Ordinal))
                {
                    same = false;
                    break;
                }
            }
        }
        if (same) return;
        var copy = new string[texts.Count];
        for (int i = 0; i < texts.Count; i++) copy[i] = texts[i];
        _reserved = copy;
        _contentChanged = true;
    }

    public void SetShowChanges(bool show, ArcMotionLevel level)
    {
        if (_showChanges == show) return;
        _showChanges = show;
        double target = show ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _changesOpacity = target;
            _changesFrom = target;
            _changesTarget = target;
            _changesElapsed = ToneTunerToken.ChangesFadeSeconds;
            return;
        }
        _changesFrom = _changesOpacity;
        _changesTarget = target;
        _changesElapsed = 0.0;
    }

    /// <summary>
    /// Shows <paramref name="text"/> with <paramref name="inserted"/> word ranges highlighted.
    /// Under <see cref="ArcMotionLevel.Full"/> with <paramref name="animate"/> true, changed sentences crossfade
    /// (<c>100 ms</c> out → atomic swap → <c>160 ms</c> in); otherwise swaps immediately.
    /// </summary>
    public void Show(string text, IReadOnlyList<(int Start, int Length)> inserted, bool animate, ArcMotionLevel level)
    {
        _text = text ?? string.Empty;
        _ranges = inserted ?? [];
        var plan = Plan(_text);

        if (!animate || level != ArcMotionLevel.Full || _paragraphs.Count == 0)
        {
            _phase = CrossfadePhase.Idle;
            _phaseElapsed = 0.0;
            Swap(plan, incoming: 1.0);
            SetAllAlpha(1.0);
            _contentChanged = true;
            return;
        }

        var leaving = Leaving(plan);
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var pieces = _paragraphs[i].Pieces;
            for (int j = 0; j < pieces.Count; j++)
            {
                var piece = pieces[j];
                piece.From = piece.Alpha;
                piece.To = leaving.Contains(piece) ? 0.0 : piece.Alpha;
            }
        }

        if (leaving.Count > 0)
        {
            _phase = CrossfadePhase.FadeOut;
            _phaseElapsed = 0.0;
        }
        else
        {
            BeginFadeIn(plan);
        }
        _contentChanged = true;
    }

    public void Settle()
    {
        if (_phase == CrossfadePhase.FadeOut)
        {
            Swap(Plan(_text), incoming: 1.0);
        }
        _phase = CrossfadePhase.Idle;
        _phaseElapsed = 0.0;
        SetAllAlpha(1.0);
        _changesOpacity = _changesTarget;
        _changesFrom = _changesTarget;
        _changesElapsed = ToneTunerToken.ChangesFadeSeconds;
        _displayedHeight = _naturalHeight;
        _heightVelocity = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (dt <= 0.0) return IsAnimating;
        if (level != ArcMotionLevel.Full)
        {
            bool was = IsAnimating;
            Settle();
            return was;
        }

        bool changed = false;

        if (_phase == CrossfadePhase.FadeOut)
        {
            _phaseElapsed += dt;
            double t = Math.Clamp(_phaseElapsed / ToneTunerToken.FadeOutSeconds, 0.0, 1.0);
            double eased = ToneTunerToken.StandardEase(t);
            InterpolatePieces(eased);
            changed = true;
            if (t >= 1.0)
            {
                BeginFadeIn(Plan(_text));
            }
        }
        else if (_phase == CrossfadePhase.FadeIn)
        {
            _phaseElapsed += dt;
            double t = Math.Clamp(_phaseElapsed / ToneTunerToken.FadeInSeconds, 0.0, 1.0);
            double eased = ToneTunerToken.StandardEase(t);
            InterpolatePieces(eased);
            changed = true;
            if (t >= 1.0)
            {
                SetAllAlpha(1.0);
                _phase = CrossfadePhase.Idle;
                _phaseElapsed = 0.0;
            }
        }

        if (IsChangesAnimating)
        {
            _changesElapsed += dt;
            double t = Math.Clamp(_changesElapsed / ToneTunerToken.ChangesFadeSeconds, 0.0, 1.0);
            _changesOpacity = _changesFrom + (_changesTarget - _changesFrom) * ToneTunerToken.StandardEase(t);
            if (t >= 1.0)
            {
                _changesOpacity = _changesTarget;
            }
            changed = true;
        }

        if (IsHeightAnimating)
        {
            ToneTunerToken.StepCriticallyDamped(
                ref _displayedHeight,
                ref _heightVelocity,
                _naturalHeight,
                dt,
                ToneTunerToken.HeightSpringOmega,
                posEps: 0.15,
                velEps: 0.15);
            changed = true;
        }

        return changed || IsAnimating;
    }

    /// <summary>Measures natural height (including reserved heights) at <paramref name="width"/> and updates spring target.</summary>
    public bool Measure(float width, TextEngine? textEngine, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        float safeW = MathF.Max(40f, float.IsFinite(width) ? width : 560f);
        double natural = MeasureCurrentHeight(safeW, textEngine, tokens.Foreground);

        for (int i = 0; i < _reserved.Count; i++)
        {
            string res = _reserved[i];
            if (res.Length > 0)
            {
                natural = Math.Max(natural, MeasureStringHeight(res, safeW, textEngine, tokens.Foreground));
            }
        }

        natural = Math.Max(LinePixels, natural);

        bool passiveResize = !float.IsNaN(_lastMeasureWidth) && MathF.Abs(safeW - _lastMeasureWidth) > 0.5f;
        _lastMeasureWidth = safeW;
        double prevDisplayed = _displayedHeight;

        if (!_heightInitialized)
        {
            _naturalHeight = natural;
            _displayedHeight = natural;
            _heightVelocity = 0.0;
            _heightInitialized = true;
        }
        else if (passiveResize || level != ArcMotionLevel.Full)
        {
            _naturalHeight = natural;
            _displayedHeight = natural;
            _heightVelocity = 0.0;
        }
        else if (Math.Abs(natural - _naturalHeight) > 0.25)
        {
            _naturalHeight = natural;
            if (!_contentChanged)
            {
                _displayedHeight = natural;
                _heightVelocity = 0.0;
            }
        }

        _contentChanged = false;
        return Math.Abs(_displayedHeight - prevDisplayed) > 0.1;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel level)
    {
        PaintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        float w = MathF.Max(40f, bounds.Width);
        _lastPaintWidth = w;
        Color fg = tokens.Foreground;
        Color hiBase = Mail ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, .14f) : tokens.AccentSubtle;
        Measure(w, textEngine, tokens, level);

        dc.Save();
        dc.ClipRect(new Rect(-ToneTunerToken.HighlightOutsetX - 2f, -OutsetY - 2f,
            bounds.Width + (ToneTunerToken.HighlightOutsetX + 2f) * 2f,
            bounds.Height + (OutsetY + 2f) * 2f));

        float y = 0f;
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            if (i > 0) y += ParagraphPixels;
            var paragraph = _paragraphs[i];
            EnsureParagraphLayout(paragraph, textEngine, fg, w);
            var layout = paragraph.Layout;
            if (layout is null) continue;

            // 1. Paint rounded word-diff highlight pills behind the paragraph text
            if (_changesOpacity > 0.005)
            {
                for (int j = 0; j < paragraph.Pieces.Count; j++)
                {
                    var piece = paragraph.Pieces[j];
                    if (piece.Highlights.Count == 0) continue;
                    float op = (float)(Math.Clamp(piece.Alpha, 0.0, 1.0) * _changesOpacity);
                    if (op <= 0.005f) continue;

                    Color fill = ArcSpecialAiParts.WithAlpha(hiBase, hiBase.A * op);
                    for (int k = 0; k < piece.Highlights.Count; k++)
                    {
                        var (start, length) = piece.Highlights[k];
                        _rectScratch.Clear();
                        layout.GetSelectionRects(new TextRange(start, start + length), _rectScratch);
                        for (int r = 0; r < _rectScratch.Count; r++)
                        {
                            var rc = _rectScratch[r];
                            if (rc.Width <= 0.5f || rc.Height <= 0.5f) continue;
                            var pill = new Rect(
                                rc.X - ToneTunerToken.HighlightOutsetX,
                                y + rc.Y - OutsetY,
                                rc.Width + ToneTunerToken.HighlightOutsetX * 2f,
                                rc.Height + OutsetY * 2f);
                            dc.FillRoundRect(new RoundRect(pill, Mail ? 9 : ToneTunerToken.HighlightCornerRadius), fill);
                        }
                    }
                }
            }

            // 2. Paint paragraph text (per-sentence alpha baked into TextStyle spans)
            layout.Paint(dc, new Point(0f, y));
            y += layout.Height;
        }

        dc.Restore();
    }

    private void BeginFadeIn(List<(int Old, int New)> plan)
    {
        Swap(plan, incoming: 0.0);
        bool anyIncoming = false;
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var pieces = _paragraphs[i].Pieces;
            for (int j = 0; j < pieces.Count; j++)
            {
                var piece = pieces[j];
                piece.From = piece.Alpha;
                piece.To = 1.0;
                if (piece.Alpha < 0.999) anyIncoming = true;
            }
        }
        if (anyIncoming)
        {
            _phase = CrossfadePhase.FadeIn;
            _phaseElapsed = 0.0;
        }
        else
        {
            SetAllAlpha(1.0);
            _phase = CrossfadePhase.Idle;
            _phaseElapsed = 0.0;
        }
    }

    private void InterpolatePieces(double eased)
    {
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var p = _paragraphs[i];
            bool dirty = false;
            for (int j = 0; j < p.Pieces.Count; j++)
            {
                var piece = p.Pieces[j];
                if (Math.Abs(piece.From - piece.To) < 1e-6 && Math.Abs(piece.Alpha - piece.To) < 1e-6)
                {
                    continue;
                }
                piece.Alpha = piece.From + (piece.To - piece.From) * eased;
                dirty = true;
            }
            if (dirty) p.Dirty = true;
        }
    }

    private void SetAllAlpha(double alpha)
    {
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var p = _paragraphs[i];
            for (int j = 0; j < p.Pieces.Count; j++)
            {
                var piece = p.Pieces[j];
                piece.Alpha = piece.From = piece.To = alpha;
            }
            p.Dirty = true;
        }
    }

    private List<(int Old, int New)> Plan(string text)
    {
        var nextParas = ToneTunerText.Paragraphs(text);
        var next = new List<string>(nextParas.Count);
        for (int i = 0; i < nextParas.Count; i++) next.Add(nextParas[i].Text);

        var old = new List<string>(_paragraphs.Count);
        for (int i = 0; i < _paragraphs.Count; i++) old.Add(_paragraphs[i].Text);

        var (prefix, suffix) = ToneTunerText.Align(old, next);
        var plan = new List<(int, int)>();
        for (int i = 0; i < prefix; i++) plan.Add((i, i));

        int oldMiddle = old.Count - prefix - suffix;
        int newMiddle = next.Count - prefix - suffix;
        int mid = Math.Max(oldMiddle, newMiddle);
        for (int i = 0; i < mid; i++)
        {
            plan.Add((i < oldMiddle ? prefix + i : -1, i < newMiddle ? prefix + i : -1));
        }

        for (int i = 0; i < suffix; i++)
        {
            plan.Add((old.Count - suffix + i, next.Count - suffix + i));
        }
        return plan;
    }

    private HashSet<Piece> Leaving(List<(int Old, int New)> plan)
    {
        var next = ToneTunerText.Paragraphs(_text);
        var leaving = new HashSet<Piece>();
        for (int p = 0; p < plan.Count; p++)
        {
            var (oldIndex, newIndex) = plan[p];
            if (oldIndex < 0) continue;

            var old = _paragraphs[oldIndex];
            var sentences = new List<Piece>();
            var sentenceTexts = new List<string>();
            for (int j = 0; j < old.Pieces.Count; j++)
            {
                if (old.Pieces[j].IsSentence)
                {
                    sentences.Add(old.Pieces[j]);
                    sentenceTexts.Add(old.Pieces[j].Text);
                }
            }

            if (newIndex < 0)
            {
                for (int j = 0; j < sentences.Count; j++) leaving.Add(sentences[j]);
                continue;
            }
            if (string.Equals(old.Text, next[newIndex].Text, StringComparison.Ordinal))
            {
                continue;
            }

            int[] match = ToneTunerText.Match(sentenceTexts, next[newIndex].Sentences);
            var kept = new HashSet<int>();
            for (int j = 0; j < match.Length; j++)
            {
                if (match[j] >= 0) kept.Add(match[j]);
            }
            for (int j = 0; j < sentences.Count; j++)
            {
                if (!kept.Contains(j)) leaving.Add(sentences[j]);
            }
        }
        return leaving;
    }

    private void Swap(List<(int Old, int New)> plan, double incoming)
    {
        var next = ToneTunerText.Paragraphs(_text);
        var paragraphs = new List<Paragraph>(next.Count);

        for (int p = 0; p < plan.Count; p++)
        {
            var (oldIndex, newIndex) = plan[p];
            var old = oldIndex >= 0 ? _paragraphs[oldIndex] : null;
            if (newIndex < 0) continue;

            var model = next[newIndex];
            if (old is not null && string.Equals(old.Text, model.Text, StringComparison.Ordinal))
            {
                old.Offset = model.Offset;
                paragraphs.Add(old);
                continue;
            }

            var paragraph = old ?? new Paragraph();
            var previousSentences = new List<Piece>();
            var previousTexts = new List<string>();
            if (old is not null)
            {
                for (int j = 0; j < old.Pieces.Count; j++)
                {
                    if (old.Pieces[j].IsSentence)
                    {
                        previousSentences.Add(old.Pieces[j]);
                        previousTexts.Add(old.Pieces[j].Text);
                    }
                }
            }

            int[] match = ToneTunerText.Match(previousTexts, model.Sentences);
            var pieces = new List<Piece>(model.Pieces.Count);
            int sentenceIndex = 0;
            for (int j = 0; j < model.Pieces.Count; j++)
            {
                var part = model.Pieces[j];
                string pieceText = model.Text.Substring(part.Start, part.Length);
                double alpha = 1.0;
                if (part.IsSentence)
                {
                    alpha = match[sentenceIndex] >= 0 ? previousSentences[match[sentenceIndex]].Alpha : incoming;
                    sentenceIndex++;
                }
                pieces.Add(new Piece
                {
                    Text = pieceText,
                    Start = part.Start,
                    IsSentence = part.IsSentence,
                    Alpha = alpha,
                    From = alpha,
                    To = alpha,
                });
            }

            paragraph.Text = model.Text;
            paragraph.Offset = model.Offset;
            paragraph.Pieces = pieces;
            paragraph.Dirty = true;
            paragraphs.Add(paragraph);
        }

        _paragraphs.Clear();
        _paragraphs.AddRange(paragraphs);
        Decorate();
    }

    private void Decorate()
    {
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var paragraph = _paragraphs[i];
            for (int j = 0; j < paragraph.Pieces.Count; j++)
            {
                var piece = paragraph.Pieces[j];
                piece.Highlights.Clear();
                if (!piece.IsSentence) continue;

                int start = paragraph.Offset + piece.Start;
                int end = start + piece.Text.Length;
                for (int k = 0; k < _ranges.Count; k++)
                {
                    var (rangeStart, rangeLength) = _ranges[k];
                    int from = Math.Max(start, rangeStart);
                    int to = Math.Min(end, rangeStart + rangeLength);
                    if (to > from)
                    {
                        piece.Highlights.Add((from - paragraph.Offset, to - from));
                    }
                }
            }
        }
    }

    private double MeasureCurrentHeight(float width, TextEngine? engine, Color fg)
    {
        if (_paragraphs.Count == 0) return LinePixels;
        engine ??= _engine;
        double h = 0.0;
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            if (i > 0) h += ParagraphPixels;
            if (engine is not null)
            {
                EnsureParagraphLayout(_paragraphs[i], engine, fg, width);
                h += _paragraphs[i].Layout?.Height ?? LinePixels;
            }
            else
            {
                h += EstimateParagraphHeight(_paragraphs[i].Text, width);
            }
        }
        return h;
    }

    private double MeasureStringHeight(string text, float width, TextEngine? engine, Color fg)
    {
        engine ??= _engine;
        if (engine is not null)
        {
            if (float.IsNaN(_heightCacheWidth) || MathF.Abs(_heightCacheWidth - width) > 0.5f)
            {
                _heightCache.Clear();
                _heightCacheWidth = width;
            }
            if (_heightCache.TryGetValue(text, out double cached))
            {
                return cached;
            }
        }

        double height = 0.0;
        int paraCount = 0;
        int start = -1;
        int end = 0;
        int lineStart = 0;
        while (lineStart <= text.Length)
        {
            int newline = text.IndexOf('\n', lineStart);
            int lineEnd = newline < 0 ? text.Length : newline;
            bool blank = text.AsSpan(lineStart, lineEnd - lineStart).IsWhiteSpace();
            if (blank)
            {
                if (start >= 0)
                {
                    if (paraCount > 0) height += ParagraphPixels;
                    height += MeasureParagraphSpanHeight(text, start, end - start, width, engine, fg);
                    paraCount++;
                    start = -1;
                }
            }
            else
            {
                if (start < 0) start = lineStart;
                end = lineEnd;
            }
            if (newline < 0) break;
            lineStart = newline + 1;
        }
        if (start >= 0)
        {
            if (paraCount > 0) height += ParagraphPixels;
            height += MeasureParagraphSpanHeight(text, start, end - start, width, engine, fg);
        }

        if (engine is not null)
        {
            _heightCache[text] = height;
        }
        return height;
    }

    private double MeasureParagraphSpanHeight(string text, int start, int length, float width, TextEngine? engine, Color fg)
    {
        if (engine is not null)
        {
            var style = StyleAt(fg, 1.0);
            var builder = GetBuilder(engine, style);
            builder.AddText(text.AsSpan(start, length));
            var layout = builder.Build();
            layout.Layout(width);
            return layout.Height;
        }
        return EstimateParagraphHeight(text.AsSpan(start, length), width);
    }

    private double EstimateParagraphHeight(ReadOnlySpan<char> text, float width)
    {
        int charsPerLine = Math.Max(18, (int)(width / 7.6f));
        int lines = 0;
        int start = 0;
        while (start <= text.Length)
        {
            int nl = text[start..].IndexOf('\n');
            int len = nl < 0 ? text.Length - start : nl;
            lines += Math.Max(1, (len + charsPerLine - 1) / charsPerLine);
            if (nl < 0) break;
            start += nl + 1;
        }
        return Math.Max(1, lines) * LinePixels;
    }

    private void EnsureStyleCache(Color fg)
    {
        uint stamp = ToneTunerToken.PackRgba(fg);
        if (_colorStamp == stamp && _alphaStyles[AlphaSteps] is not null) return;
        _colorStamp = stamp;
        _cachedFg = fg;
        Array.Clear(_alphaStyles);
        for (int i = 0; i < _paragraphs.Count; i++) _paragraphs[i].Dirty = true;
    }

    private TextStyle StyleAt(Color fg, double alpha)
    {
        EnsureStyleCache(fg);
        int step = (int)Math.Round(Math.Clamp(alpha, 0.0, 1.0) * AlphaSteps);
        return _alphaStyles[step] ??= new TextStyle
        {
            FontFamilies = ToneTunerToken.UiFonts,
            FontSize = Mail ? 15 : ToneTunerToken.MessageFontSize,
            FontWeight = FontWeight.Normal,
            LineHeight = new LineHeight(new PixelLineHeight(LinePixels)),
            Color = ArcSpecialAiParts.WithAlpha(_cachedFg, step / (float)AlphaSteps),
        };
    }

    private ParagraphBuilder GetBuilder(TextEngine engine, TextStyle baseStyle)
    {
        var paraStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = WhiteSpace.PreWrap,
        };
        if (!ReferenceEquals(_engine, engine) || _builder is null)
        {
            _engine = engine;
            _builder = engine.CreateParagraphBuilder(paraStyle);
        }
        else
        {
            _builder.Reset(paraStyle);
        }
        return _builder;
    }

    private void EnsureParagraphLayout(Paragraph paragraph, TextEngine engine, Color fg, float width)
    {
        EnsureStyleCache(fg);
        bool widthSame = !float.IsNaN(paragraph.LayoutWidth) && MathF.Abs(paragraph.LayoutWidth - width) < 0.25f;
        if (!paragraph.Dirty && paragraph.Layout is not null && ReferenceEquals(_engine, engine) && widthSame)
        {
            return;
        }

        var fullStyle = StyleAt(fg, 1.0);
        var builder = GetBuilder(engine, fullStyle);
        for (int i = 0; i < paragraph.Pieces.Count; i++)
        {
            var piece = paragraph.Pieces[i];
            if (piece.IsSentence && piece.Alpha < 0.999)
            {
                builder.PushStyle(StyleAt(fg, piece.Alpha));
                builder.AddText(piece.Text);
                builder.Pop();
            }
            else
            {
                builder.AddText(piece.Text);
            }
        }
        var layout = builder.Build();
        layout.Layout(width);
        paragraph.Layout = layout;
        paragraph.LayoutWidth = width;
        paragraph.Dirty = false;
    }
}

/// <summary>
/// Retained zero-DOM-rebuild 3-stop tone slider (<c>0, 1, 2</c>) for Formality &amp; Detail:
/// label + level header, discrete mark track, active fill, and critically damped <c>0.18 s</c> spring thumb.
/// </summary>
internal sealed class ToneTunerSliderEngine
{
    public IReadOnlyList<string>? Stops { get; set; }
    private readonly TextLayout?[] _marks = new TextLayout?[3];
    private readonly string?[] _stops = new string?[3];
    private static readonly ParagraphStyle s_markStyle = new()
    {
        TextStyle = new TextStyle { FontFamilies = ToneTunerToken.UiFonts, FontSize = 12, Color = Color.Black },
        MaxLines = 1,
    };
    private static readonly ParagraphStyle s_heading = new()
    {
        TextStyle = new TextStyle { FontFamilies = ToneTunerToken.UiFonts, FontSize = 13, FontWeight = FontWeight.Medium, Color = Color.Black },
        MaxLines = 1,
    };

    private void PaintStops(DrawingContext dc, float width, ArcDesignTokens tokens, TextEngine? engine, IReadOnlyList<string> stops)
    {
        const float trackY = 38f;
        const float inset = 11f;
        float length = MathF.Max(1, width - inset * 2);
        float mid = width * .5f;
        float thumb = inset + (float)Math.Clamp(_position, 0, 2) * length * .5f;
        bool night = tokens.IsDark && !tokens.IsHighContrast;
        dc.FillRoundRect(new RoundRect(new Rect(inset, trackY - 3, length, 6), 3), night
            ? Color.FromRgb(53, 53, 53) : ArcSpecialAiParts.WithAlpha(tokens.Foreground, .135f));
        if (thumb > inset)
            dc.FillRoundRect(new RoundRect(new Rect(inset, trackY - 3, thumb - inset, 6), 3), night ? Color.FromRgb(134, 134, 134) : ArcSpecialAiParts.WithAlpha(tokens.Foreground, .93f));
        ArcSpecialAiParts.DrawCircle(dc, mid, trackY, 2, mid < thumb
            ? ArcSpecialAiParts.WithAlpha(tokens.Surface, .6f)
            : ArcSpecialAiParts.WithAlpha(tokens.Foreground, .3f));
        float radius = 11f + (_dragging ? 1 : _hovered ? .5f : 0);
        ArcSpecialAiParts.DrawCircle(dc, thumb, trackY + 2, radius, ArcSpecialAiParts.WithAlpha(tokens.Foreground, .05f));
        ArcSpecialAiParts.DrawCircle(dc, thumb, trackY, radius, tokens.ControlThumb);
        ArcSpecialAiParts.StrokeCircle(dc, thumb, trackY, radius, night ? tokens.ControlThumb : tokens.Border, new Stroke(1));
        if (engine is null) return;

        bool resized = engine != _cachedEngine || MathF.Abs(_cachedLeftWidth - width) >= .5f;
        if (_leftLayout is null || resized || _label != _cachedLeftText)
        {
            _cachedEngine = engine;
            _leftLayout = engine.CreateLayout(_label, s_heading, width);
            _cachedLeftText = _label;
            _cachedLeftWidth = width;
        }
        _leftLayout.Paint(dc, new Point(0, 9 - _leftLayout.Height * .5f), new Paint(tokens.Foreground));
        for (int i = 0; i < 3; i++)
        {
            string name = i < stops.Count ? stops[i] : string.Empty;
            if (_marks[i] is null || resized || name != _stops[i])
            {
                _marks[i] = engine.CreateLayout(name, s_markStyle, width / 3);
                _stops[i] = name;
            }
            var layout = _marks[i]!;
            layout.Paint(dc, new Point((width - layout.Width) * i * .5f, 62 - layout.Height * .5f),
                new Paint(_target == i ? tokens.TextSecondary : tokens.TextMuted));
        }
    }

    private static readonly Stroke s_thumbStroke = new(1.8f);
    private static readonly ParagraphStyle s_labelParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ToneTunerToken.UiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private double _position = 1.0;
    private double _velocity;
    private int _target = 1;
    private bool _hovered;
    private bool _dragging;
    private bool _enabled = true;
    private string _label = string.Empty;
    private string _valueLabel = string.Empty;

    private TextEngine? _cachedEngine;
    private TextLayout? _leftLayout;
    private string? _cachedLeftText;
    private float _cachedLeftWidth = float.NaN;
    private TextLayout? _rightLayout;
    private string? _cachedRightText;
    private float _cachedRightWidth = float.NaN;

    public double ThumbPosition => _position;
    public int TargetLevel => _target;
    public bool IsDragging => _dragging;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        Math.Abs(_position - _target) > 0.002 || Math.Abs(_velocity) > 0.002;

    public void Configure(string label, string valueLabel, int level, bool enabled, ArcMotionLevel motion, bool snap)
    {
        _label = label;
        _valueLabel = valueLabel;
        _target = Math.Clamp(level, 0, 2);
        _enabled = enabled;
        if (snap || motion != ArcMotionLevel.Full)
        {
            _position = _target;
            _velocity = 0.0;
        }
    }

    public void SetHovered(bool hovered) => _hovered = hovered;
    public void SetDragging(bool dragging) => _dragging = dragging;

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (dt <= 0.0 || !IsAnimating) return false;
        if (motion != ArcMotionLevel.Full)
        {
            _position = _target;
            _velocity = 0.0;
            return false;
        }
        return ToneTunerToken.StepCriticallyDamped(
            ref _position,
            ref _velocity,
            _target,
            dt,
            ToneTunerToken.SliderSpringOmega,
            posEps: 0.002,
            velEps: 0.002);
    }

    public static int LevelFromX(float x, float width)
    {
        float trackLeft = ToneTunerToken.SliderPadX;
        float trackWidth = MathF.Max(1f, width - ToneTunerToken.SliderPadX * 2f);
        float t = Math.Clamp((x - trackLeft) / trackWidth, 0f, 1f);
        return Math.Clamp((int)MathF.Round(t * 2f), 0, 2);
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float opacity = _enabled ? 1f : 0.45f;
        if (Stops is { } stops)
        {
            PaintStops(dc, bounds.Width, tokens, textEngine, stops);
            return;
        }
        float padX = ToneTunerToken.SliderPadX;
        float trackLeft = padX;
        float trackRight = MathF.Max(trackLeft + 4f, bounds.Width - padX);
        float trackW = trackRight - trackLeft;
        float trackY = bounds.Height - 13f;

        // 1. Label (left) & current stop label (right)
        if (textEngine is not null)
        {
            float maxLabelW = bounds.Width * 0.6f;
            if (!ReferenceEquals(_cachedEngine, textEngine))
            {
                _cachedEngine = textEngine;
                _leftLayout = null;
                _rightLayout = null;
            }
            if (_leftLayout is null || !string.Equals(_cachedLeftText, _label, StringComparison.Ordinal) || MathF.Abs(_cachedLeftWidth - maxLabelW) > 0.5f)
            {
                _leftLayout = textEngine.CreateLayout(_label, s_labelParaStyle, maxLabelW);
                _cachedLeftText = _label;
                _cachedLeftWidth = maxLabelW;
            }
            _leftLayout.Paint(dc, new Point(0f, 1f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, opacity)));

            if (_rightLayout is null || !string.Equals(_cachedRightText, _valueLabel, StringComparison.Ordinal) || MathF.Abs(_cachedRightWidth - maxLabelW) > 0.5f)
            {
                _rightLayout = textEngine.CreateLayout(_valueLabel, s_labelParaStyle, maxLabelW);
                _cachedRightText = _valueLabel;
                _cachedRightWidth = maxLabelW;
            }
            _rightLayout.Paint(dc, new Point(MathF.Max(0f, bounds.Width - _rightLayout.Width), 1f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, opacity)));
        }

        // 2. Track background
        float th = ToneTunerToken.SliderTrackHeight;
        var trackRect = new Rect(trackLeft, trackY - th * 0.5f, trackW, th);
        dc.FillRoundRect(new RoundRect(trackRect, th * 0.5f), ArcSpecialAiParts.WithAlpha(tokens.Border, opacity));

        // 3. Active fill segment
        float norm = (float)Math.Clamp(_position * 0.5, 0.0, 1.0);
        float thumbX = trackLeft + trackW * norm;
        if (thumbX > trackLeft + 0.5f)
        {
            var fillRect = new Rect(trackLeft, trackY - th * 0.5f, thumbX - trackLeft, th);
            dc.FillRoundRect(new RoundRect(fillRect, th * 0.5f), ArcSpecialAiParts.WithAlpha(tokens.Accent, opacity));
        }

        // 4. Three discrete mark dots (0, 1, 2)
        for (int i = 0; i < 3; i++)
        {
            float mx = trackLeft + trackW * (i * 0.5f);
            bool active = i <= _position + 0.05;
            Color markCol = active ? tokens.Accent : tokens.TextMuted;
            ArcSpecialAiParts.DrawCircle(dc, mx, trackY, ToneTunerToken.SliderMarkRadius, ArcSpecialAiParts.WithAlpha(markCol, opacity * (active ? 0.9f : 0.45f)));
        }

        // 5. Hover / drag halo + crisp thumb
        float r = ToneTunerToken.SliderThumbRadius + (_dragging ? 1.0f : _hovered ? 0.5f : 0f);
        if ((_hovered || _dragging) && _enabled)
        {
            ArcSpecialAiParts.DrawCircle(dc, thumbX, trackY, r + 4f, ArcSpecialAiParts.WithAlpha(tokens.Accent, _dragging ? 0.22f : 0.12f));
        }
        ArcSpecialAiParts.DrawCircle(dc, thumbX, trackY, r, ArcSpecialAiParts.WithAlpha(tokens.Surface, opacity));
        ArcSpecialAiParts.StrokeCircle(dc, thumbX, trackY, r - 0.75f, ArcSpecialAiParts.WithAlpha(tokens.Accent, opacity), s_thumbStroke);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild footer status line: status glyph + crossfading status text with calm shimmer while
/// <see cref="ToneTunerStatus.Rewriting"/> + muted <c>· Formal · Detailed · Friendly</c> settings suffix.
/// </summary>
internal sealed class ToneTunerStatusEngine
{
    public bool Mail { get; set; }
    private static readonly Stroke s_strokeMain = new(1.45f);
    private static readonly Stroke s_strokeThin = new(1.1f);
    private static readonly ParagraphStyle s_statusParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ToneTunerToken.UiFonts,
            FontSize = ToneTunerToken.StatusFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        },
        MaxLines = 1,
        Ellipsis = "\u2026",
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private ToneTunerStatus _status = ToneTunerStatus.Original;
    private string _label = "Original draft";
    private string? _leavingLabel;
    private string _settings = string.Empty;
    private AiGlyphCache? _glyphs;
    private double _fadeElapsed = ToneTunerToken.StatusFadeSeconds;
    private double _shimmerClock;

    private TextEngine? _cachedEngine;
    private TextLayout? _labelLayout;
    private string? _cachedLabelText;
    private float _cachedLabelAvail = float.NaN;
    private TextLayout? _leaveLayout;
    private string? _cachedLeaveText;
    private float _cachedLeaveAvail = float.NaN;
    private TextLayout? _settingsLayout;
    private string? _cachedSettingsText;
    private float _cachedSettingsAvail = float.NaN;

    public string CurrentLabel => _label;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _status == ToneTunerStatus.Rewriting
        || _fadeElapsed < ToneTunerToken.StatusFadeSeconds;

    public void Update(ToneTunerStatus status, string label, string settingsSuffix, ArcMotionLevel motion)
    {
        if (!string.Equals(_label, label, StringComparison.Ordinal))
        {
            if (motion == ArcMotionLevel.Full && _label.Length > 0)
            {
                _leavingLabel = _label;
                _fadeElapsed = 0.0;
            }
            else
            {
                _leavingLabel = null;
                _fadeElapsed = ToneTunerToken.StatusFadeSeconds;
            }
            _label = label;
        }
        _status = status;
        _settings = settingsSuffix ?? string.Empty;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (dt <= 0.0) return IsAnimating && motion == ArcMotionLevel.Full;

        if (_fadeElapsed < ToneTunerToken.StatusFadeSeconds)
        {
            _fadeElapsed += dt;
            if (_fadeElapsed >= ToneTunerToken.StatusFadeSeconds)
            {
                _fadeElapsed = ToneTunerToken.StatusFadeSeconds;
                _leavingLabel = null;
            }
        }

        if (_status == ToneTunerStatus.Rewriting && motion == ArcMotionLevel.Full)
        {
            _shimmerClock = (_shimmerClock + dt) % ToneTunerToken.ShimmerPeriodSeconds;
            return true;
        }
        return _fadeElapsed < ToneTunerToken.StatusFadeSeconds;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel motion)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float cy = bounds.Height * 0.5f;
        float glyphSize = ToneTunerToken.StatusGlyphSize;
        float cx = glyphSize * 0.5f + 1f;

        Color glyphColor = _status switch
        {
            ToneTunerStatus.Rewriting => tokens.Accent,
            ToneTunerStatus.Rewritten => tokens.Success,
            ToneTunerStatus.Failed => tokens.Danger,
            _ => tokens.TextMuted,
        };
        if (Mail && _status == ToneTunerStatus.Rewriting)
            (_glyphs ??= new AiGlyphCache()).Draw(dc, AiMarks.Claude, new Rect(0, cy - 7, 14, 14), tokens.Foreground);
        else
            DrawStatusGlyph(dc, _status, cx, cy, glyphSize, glyphColor);

        if (textEngine is null) return;

        float textX = glyphSize + ToneTunerToken.StatusGap + 1f;
        float avail = MathF.Max(10f, bounds.Width - textX);

        double t = motion == ArcMotionLevel.Full
            ? Math.Clamp(_fadeElapsed / ToneTunerToken.StatusFadeSeconds, 0.0, 1.0)
            : 1.0;
        float enterAlpha = (float)ToneTunerToken.StandardEase(t);

        if (!ReferenceEquals(_cachedEngine, textEngine))
        {
            _cachedEngine = textEngine;
            _labelLayout = null;
            _leaveLayout = null;
            _settingsLayout = null;
        }

        if (_leavingLabel is not null && t < 0.999)
        {
            float leaveAlpha = 1f - enterAlpha;
            if (leaveAlpha > 0.02f)
            {
                var leaveLayout = GetCachedLayout(textEngine, _leavingLabel, avail, ref _leaveLayout, ref _cachedLeaveText, ref _cachedLeaveAvail);
                leaveLayout.Paint(dc, new Point(textX, cy - leaveLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, leaveAlpha)));
            }
        }

        Color mainCol = _status == ToneTunerStatus.Rewriting && motion == ArcMotionLevel.Full
            ? ToneTunerToken.LerpColor(
                tokens.TextMuted,
                tokens.TextSecondary,
                0.5f + 0.5f * MathF.Sin((float)(_shimmerClock / ToneTunerToken.ShimmerPeriodSeconds * Math.PI * 2.0)))
            : tokens.TextSecondary;

        var labelLayout = GetCachedLayout(textEngine, _label, avail, ref _labelLayout, ref _cachedLabelText, ref _cachedLabelAvail);
        labelLayout.Paint(dc, new Point(textX, cy - labelLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(mainCol, enterAlpha)));

        if (_settings.Length > 0)
        {
            float sx = textX + labelLayout.Width + 5f;
            float sAvail = bounds.Width - sx;
            if (sAvail > 12f)
            {
                var sLayout = GetCachedLayout(textEngine, _settings, sAvail, ref _settingsLayout, ref _cachedSettingsText, ref _cachedSettingsAvail);
                sLayout.Paint(dc, new Point(sx, cy - sLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, enterAlpha)));
            }
        }
    }

    private static TextLayout GetCachedLayout(TextEngine engine, string text, float maxWidth, ref TextLayout? slot, ref string? cachedText, ref float cachedW)
    {
        if (slot is null || !string.Equals(cachedText, text, StringComparison.Ordinal) || MathF.Abs(cachedW - maxWidth) > 0.5f)
        {
            slot = engine.CreateLayout(text, s_statusParaStyle, maxWidth);
            cachedText = text;
            cachedW = maxWidth;
        }
        return slot;
    }

    private static void DrawStatusGlyph(DrawingContext dc, ToneTunerStatus status, float cx, float cy, float size, Color color)
    {
        float r = size * 0.42f;
        var stroke = s_strokeMain;
        switch (status)
        {
            case ToneTunerStatus.Rewriting:
            {
                dc.DrawLine(new Point(cx, cy - r), new Point(cx, cy + r), color, stroke);
                dc.DrawLine(new Point(cx - r, cy), new Point(cx + r, cy), color, stroke);
                float d = r * 0.48f;
                dc.DrawLine(new Point(cx - d, cy - d), new Point(cx + d, cy + d), color, s_strokeThin);
                dc.DrawLine(new Point(cx + d, cy - d), new Point(cx - d, cy + d), color, s_strokeThin);
                break;
            }
            case ToneTunerStatus.Rewritten:
            {
                dc.DrawLine(new Point(cx - r * 0.85f, cy + 0.3f), new Point(cx - r * 0.15f, cy + r * 0.72f), color, stroke);
                dc.DrawLine(new Point(cx - r * 0.15f, cy + r * 0.72f), new Point(cx + r * 0.9f, cy - r * 0.68f), color, stroke);
                break;
            }
            case ToneTunerStatus.Failed:
            {
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, color, stroke);
                dc.DrawLine(new Point(cx, cy - r * 0.45f), new Point(cx, cy + r * 0.12f), color, stroke);
                ArcSpecialAiParts.DrawCircle(dc, cx, cy + r * 0.48f, 0.9f, color);
                break;
            }
            default:
            {
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - r * 0.75f, cy - r * 0.9f, r * 1.5f, r * 1.8f), 2f), color, stroke);
                dc.DrawLine(new Point(cx - r * 0.38f, cy - r * 0.15f), new Point(cx + r * 0.38f, cy - r * 0.15f), color, s_strokeThin);
                dc.DrawLine(new Point(cx - r * 0.38f, cy + r * 0.3f), new Point(cx + r * 0.2f, cy + r * 0.3f), color, s_strokeThin);
                break;
            }
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild changed-word pill badge in the header (e.g. <c>12 words changed</c>).
/// </summary>
internal sealed class ToneTunerCountEngine
{
    public bool Mail { get; set; }
    public string? Changed { get; set; }
    internal static readonly ParagraphStyle s_wordStyle = new()
    {
        TextStyle = new TextStyle { FontFamilies = ToneTunerToken.UiFonts, FontSize = 13, Color = Color.Black },
        MaxLines = 1,
    };
    private static readonly ParagraphStyle s_changeStyle = new()
    {
        TextStyle = new TextStyle { FontFamilies = ["Geist Mono", "Menlo", "monospace"], FontSize = 13, Color = Color.Black },
        MaxLines = 1,
    };

    private static readonly ParagraphStyle s_countParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ToneTunerToken.UiFonts,
            FontSize = ToneTunerToken.CountFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private string _text = string.Empty;
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedAvail = float.NaN;

    public string Text => _text;
    public int PaintCount { get; private set; }

    public void SetText(string text) => _text = text ?? string.Empty;

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (_text.Length == 0 || textEngine is null || bounds.Width <= 4f || bounds.Height <= 4f) return;

        if (Mail)
        {
            var count = textEngine.CreateLayout(_text, s_wordStyle, bounds.Width);
            float right = bounds.Width - count.Width;
            float middle = bounds.Height / 2;
            count.Paint(dc, new Point(right, middle - count.Height / 2), new Paint(tokens.TextMuted));
            if (Changed is not null)
            {
                var changes = textEngine.CreateLayout(Changed, s_changeStyle, MathF.Max(1, right - 25));
                float left = right - 12 - changes.Width;
                changes.Paint(dc, new Point(left, middle - changes.Height / 2), new Paint(tokens.TextMuted));
                ArcSpecialAiParts.DrawCircle(dc, left - 11, middle, 4.5f, ArcSpecialAiParts.WithAlpha(tokens.Foreground, .14f));
                ArcSpecialAiParts.StrokeCircle(dc, left - 11, middle, 4.5f, tokens.BorderStrong, new Stroke(1));
            }
            return;
        }

        float avail = MathF.Max(10f, bounds.Width - ToneTunerToken.CountPaddingX * 2f);
        if (!ReferenceEquals(_cachedEngine, textEngine) || _cachedLayout is null || !string.Equals(_cachedText, _text, StringComparison.Ordinal) || MathF.Abs(_cachedAvail - avail) > 0.5f)
        {
            _cachedEngine = textEngine;
            _cachedLayout = textEngine.CreateLayout(_text, s_countParaStyle, avail);
            _cachedText = _text;
            _cachedAvail = avail;
        }
        var layout = _cachedLayout;

        float pillW = MathF.Min(bounds.Width, layout.Width + ToneTunerToken.CountPaddingX * 2f);
        float pillH = MathF.Min(bounds.Height, ToneTunerToken.CountHeight);
        float x = bounds.Width - pillW;
        float y = (bounds.Height - pillH) * 0.5f;

        dc.FillRoundRect(new RoundRect(new Rect(x, y, pillW, pillH), pillH * 0.5f), tokens.AccentSubtle);
        layout.Paint(dc, new Point(x + (pillW - layout.Width) * 0.5f, y + (pillH - layout.Height) * 0.5f), new Paint(tokens.AccentStrong));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Changes toggle switch (<c>30 × 18</c> spring track + thumb + label).
/// </summary>
internal sealed class ToneTunerSwitchEngine
{
    public bool Mail { get; set; }
    private static readonly ParagraphStyle s_switchParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ToneTunerToken.UiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private double _pos = 1.0;
    private double _vel;
    private bool _checked = true;
    private bool _enabled = true;
    private string _label = "Changes";
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedAvail = float.NaN;

    public bool IsChecked => _checked;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        Math.Abs(_pos - (_checked ? 1.0 : 0.0)) > 0.002 || Math.Abs(_vel) > 0.002;

    public void Configure(bool isChecked, string label, bool enabled, ArcMotionLevel motion, bool snap)
    {
        _checked = isChecked;
        _label = label;
        _enabled = enabled;
        if (snap || motion != ArcMotionLevel.Full)
        {
            _pos = isChecked ? 1.0 : 0.0;
            _vel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (dt <= 0.0 || !IsAnimating) return false;
        double target = _checked ? 1.0 : 0.0;
        if (motion != ArcMotionLevel.Full)
        {
            _pos = target;
            _vel = 0.0;
            return false;
        }
        return ToneTunerToken.StepCriticallyDamped(
            ref _pos,
            ref _vel,
            target,
            dt,
            ToneTunerToken.SwitchSpringOmega,
            posEps: 0.002,
            velEps: 0.002);
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float opacity = _enabled ? 1f : 0.45f;
        float tw = Mail ? 42 : ToneTunerToken.SwitchTrackWidth;
        float th = Mail ? 24 : ToneTunerToken.SwitchTrackHeight;
        float ty = (bounds.Height - th) * 0.5f;
        float t = (float)Math.Clamp(_pos, 0.0, 1.0);

        Color trackCol = ToneTunerToken.LerpColor(tokens.Border, Mail ? tokens.Foreground : tokens.Accent, t);
        dc.FillRoundRect(new RoundRect(new Rect(0f, ty, tw, th), th * 0.5f), ArcSpecialAiParts.WithAlpha(trackCol, opacity));

        float pad = Mail ? 3 : 2.5f;
        float r = Mail ? 9 : ToneTunerToken.SwitchThumbRadius;
        float thumbX = pad + r + (tw - (pad + r) * 2f) * t;
        ArcSpecialAiParts.DrawCircle(dc, thumbX, ty + th * 0.5f, r, ArcSpecialAiParts.WithAlpha(tokens.Surface, opacity));

        if (textEngine is not null && _label.Length > 0)
        {
            float lx = tw + (Mail ? 12f : 7f);
            float avail = bounds.Width - lx;
            if (avail > 8f)
            {
                if (!ReferenceEquals(_cachedEngine, textEngine) || _cachedLayout is null || !string.Equals(_cachedText, _label, StringComparison.Ordinal) || MathF.Abs(_cachedAvail - avail) > 0.5f)
                {
                    _cachedEngine = textEngine;
                    _cachedLayout = textEngine.CreateLayout(_label, Mail ? ToneTunerCountEngine.s_wordStyle : s_switchParaStyle, avail);
                    _cachedText = _label;
                    _cachedAvail = avail;
                }
                _cachedLayout.Paint(dc, new Point(lx, (bounds.Height - _cachedLayout.Height) * 0.5f),
                    new Paint(ArcSpecialAiParts.WithAlpha(_checked && !Mail ? tokens.Foreground : tokens.TextSecondary, opacity)));
            }
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check spring-morphing button surface for <see cref="ToneTuner"/>.
/// Morphs over a <c>0.16 s</c> critically damped spring and holds the Check state for <c>1.6 s</c>.
/// </summary>
internal sealed class ToneTunerCopyEngine
{
    public bool Mail { get; set; }
    private static readonly Stroke s_copyStroke = new(1.35f);
    private static readonly Stroke s_checkStroke = new(1.65f);
    private static readonly ParagraphStyle s_copyParaStyle = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = ToneTunerToken.UiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private double _morph;
    private double _velocity;
    private double _holdRemaining;
    private bool _copied;
    private bool _iconOnly;
    private string _copyLabel = "Copy";
    private string _copiedLabel = "Copied";
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedAvail = float.NaN;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _holdRemaining > 0.0
        || Math.Abs(_morph - (_copied ? 1.0 : 0.0)) > 0.002
        || Math.Abs(_velocity) > 0.002;

    public void Configure(string copyLabel, string copiedLabel, bool iconOnly)
    {
        _copyLabel = copyLabel;
        _copiedLabel = copiedLabel;
        _iconOnly = iconOnly;
    }

    public void Trigger(ArcMotionLevel level)
    {
        _copied = true;
        _holdRemaining = ToneTunerToken.CopyHoldSeconds;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _velocity = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (dt <= 0.0 || !IsAnimating) return false;

        if (_holdRemaining > 0.0)
        {
            _holdRemaining -= dt;
            if (_holdRemaining <= 0.0)
            {
                _holdRemaining = 0.0;
                _copied = false;
            }
        }

        double target = _copied ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = target;
            _velocity = 0.0;
            return _holdRemaining > 0.0;
        }

        ToneTunerToken.StepCriticallyDamped(
            ref _morph,
            ref _velocity,
            target,
            dt,
            ToneTunerToken.CopyMorphOmega,
            posEps: 0.002,
            velEps: 0.002);
        return IsAnimating;
    }

    public void Reset()
    {
        _copied = false;
        _holdRemaining = 0.0;
        _morph = 0.0;
        _velocity = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float cy = bounds.Height * 0.5f;
        float m = (float)Math.Clamp(_morph, 0.0, 1.0);
        float iconCx = _iconOnly ? bounds.Width * 0.5f : Mail ? 10 : 12f;

        // Copy icon fades & scales out
        float copyAlpha = Math.Clamp(1f - m * 1.45f, 0f, 1f);
        if (copyAlpha > 0.02f)
        {
            float s = 1f - 0.25f * m;
            Color col = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, copyAlpha);
            float w = 7.2f * s;
            float h = 8.0f * s;
            dc.StrokeRoundRect(new RoundRect(new Rect(iconCx - 1.5f * s, cy - 2.3f * s, w, h), 1.8f), col, s_copyStroke);
            dc.DrawLine(new Point(iconCx - 4.5f * s, cy + 2.6f * s), new Point(iconCx - 4.5f * s, cy - 4.9f * s), col, s_copyStroke);
            dc.DrawLine(new Point(iconCx - 4.5f * s, cy - 4.9f * s), new Point(iconCx + 2.0f * s, cy - 4.9f * s), col, s_copyStroke);
        }

        // Checkmark scales & draws in with Success color
        float checkAlpha = Math.Clamp((m - 0.22f) / 0.78f, 0f, 1f);
        if (checkAlpha > 0.02f)
        {
            float drawT = Math.Clamp((m - 0.22f) / 0.78f, 0f, 1f);
            Color col = ArcSpecialAiParts.WithAlpha(tokens.Success, checkAlpha);
            var p1 = new Point(iconCx - 4.2f, cy + 0.3f);
            var p2 = new Point(iconCx - 1.1f, cy + 3.4f);
            var p3 = new Point(iconCx + 4.5f, cy - 3.1f);
            if (drawT <= 0.45f)
            {
                float u = drawT / 0.45f;
                dc.DrawLine(p1, new Point(p1.X + (p2.X - p1.X) * u, p1.Y + (p2.Y - p1.Y) * u), col, s_checkStroke);
            }
            else
            {
                float u = (drawT - 0.45f) / 0.55f;
                dc.DrawLine(p1, p2, col, s_checkStroke);
                dc.DrawLine(p2, new Point(p2.X + (p3.X - p2.X) * u, p2.Y + (p3.Y - p2.Y) * u), col, s_checkStroke);
            }
        }

        if (!_iconOnly && textEngine is not null)
        {
            string label = m >= 0.5f ? _copiedLabel : _copyLabel;
            Color col = ToneTunerToken.LerpColor(tokens.Foreground, tokens.Success, m);
            float lx = iconCx + (Mail ? 16 : 10f);
            float avail = MathF.Max(8f, bounds.Width - lx - 4f);
            if (!ReferenceEquals(_cachedEngine, textEngine) || _cachedLayout is null || !string.Equals(_cachedText, label, StringComparison.Ordinal) || MathF.Abs(_cachedAvail - avail) > 0.5f)
            {
                _cachedEngine = textEngine;
                _cachedLayout = textEngine.CreateLayout(label, Mail ? ToneTunerCountEngine.s_wordStyle : s_copyParaStyle, avail);
                _cachedText = label;
                _cachedAvail = avail;
            }
            _cachedLayout.Paint(dc, new Point(lx, cy - _cachedLayout.Height * 0.5f), new Paint(col));
        }
    }
}
