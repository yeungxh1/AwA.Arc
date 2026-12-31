using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Per-paragraph reading state and hit-testing view mirroring official <c>TKCode.Arc.SpeechPlayerParagraph</c> 1:1.
/// Backed by the retained <see cref="SpeechPlayerTranscriptEngine"/> surface so playback causes 0 DOM rebuilds.
/// </summary>
internal sealed class SpeechPlayerParagraph
{
    /// <summary>The paragraph is all spoken.</summary>
    public const int AllSpoken = int.MaxValue;

    private readonly SpeechPlayerTranscriptEngine _engine;
    private readonly int _index;

    internal SpeechPlayerParagraph(SpeechPlayerTranscriptEngine engine, int index, SpeechPlayerParagraphText source)
    {
        _engine = engine;
        _index = index;
        Source = source;
    }

    /// <summary>The paragraph text and word spans.</summary>
    public SpeechPlayerParagraphText Source { get; }

    /// <summary>The spoken word in this paragraph: −1 none yet, <see cref="AllSpoken"/> past it, else its local index.</summary>
    public int LocalWord { get; internal set; } = -1;

    /// <summary>How much of the reading look applies (0 plain text, 1 dimmed upcoming words and the highlight).</summary>
    public double Reading => _engine.Reading;

    /// <summary>True while the highlight is gliding between two words in this paragraph.</summary>
    public bool IsGliding => _engine.GlidingParagraphIndex == _index && _engine.IsGliding;

    /// <summary>Whether presses on words jump playback there.</summary>
    public bool WordsClickable => _engine.WordsClickable;

    /// <summary>The highlight rectangle drawn now (surface-local coordinates, before outset), or null.</summary>
    public Rect? HighlightRect => _engine.GetParagraphHighlightRect(_index);

    /// <summary>The index in the whole reply of the word at <paramref name="point"/> (surface-local coordinates), or −1.</summary>
    public int WordAtPoint(Point point) => _engine.WordAtPointInParagraph(_index, point);
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> transcript engine for <see cref="SpeechPlayer"/>:
/// <list type="bullet">
/// <item>Caches shaped <see cref="TextLayout"/>s per word token and caches word bounding boxes per <c>(Document, Width)</c>.</item>
/// <item>Glides a rounded <c>AccentSubtle</c> highlight pill along the same line over <c>150 ms / rate</c> under
/// <see cref="ArcMotionLevel.Full"/>, cutting cleanly across line and paragraph breaks, resizes, and seeks.</item>
/// <item>Dims upcoming words to <see cref="SpeechPlayerTokens.UpcomingOpacity"/> (0.58) while reading and fades
/// newly reached words up to full <c>Foreground</c> opacity with zero per-frame allocations or DOM rebuilds.</item>
/// <item>Supports hover feedback and O(N) zero-allocation click-any-word-to-seek hit-testing.</item>
/// </list>
/// </summary>
internal sealed class SpeechPlayerTranscriptEngine
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private readonly record struct LaidOutWord(
        int ParagraphIndex,
        int LocalIndex,
        int GlobalIndex,
        TextLayout Layout,
        Rect Box,
        Rect LineRect,
        int LineIndex);

    private readonly List<SpeechPlayerParagraph> _paragraphs = new();
    private readonly List<LaidOutWord> _words = new();
    private readonly List<(float Top, float Bottom, int FirstWord, int WordCount)> _paragraphRanges = new();
    private Dictionary<string, TextLayout>? _wordLayouts;

    private SpeechPlayerText _document = SpeechPlayerText.Empty;
    private TextEngine? _textEngine;
    private float _spaceWidth = 4.5f;
    private float _laidOutWidth = -1f;
    private float _measuredHeight;
    private float _lineHeight = SpeechPlayerTokens.ReplyLineHeight;
    private bool _layoutDirty = true;

    private int _activeWord = -1;
    private bool _finished;
    private int _hoveredWord = -1;
    private bool _wordsClickable;

    // Smooth animation state (all driven by UIClock, 0 DOM rebuilds)
    private double _reading;
    private double _readingTarget;
    private double _fade = 1.0;
    private double _fadeDuration = SpeechPlayerTokens.HighlightGlideSeconds;
    private double _glide = 1.0;
    private double _glideDuration = SpeechPlayerTokens.HighlightGlideSeconds;
    private Rect? _glideFrom;
    private int _glidingParagraph = -1;

    /// <summary>Per-paragraph inspection views mirroring official <c>SpeechPlayer.ParagraphViews</c>.</summary>
    public IReadOnlyList<SpeechPlayerParagraph> Paragraphs => _paragraphs;

    /// <summary>Current reading look blend (0 = plain, 1 = reading highlight + dimmed upcoming).</summary>
    public double Reading => _reading;

    /// <summary>Current word fade-in progress (0..1).</summary>
    public double WordFade => _fade;

    /// <summary>True while the highlight pill is actively gliding between two words on the same line.</summary>
    public bool IsGliding => _glideFrom.HasValue && _glide < 0.999;

    /// <summary>Paragraph index currently gliding, or −1.</summary>
    public int GlidingParagraphIndex => _glidingParagraph;

    /// <summary>Whether clicking a word seeks to it.</summary>
    public bool WordsClickable
    {
        get => _wordsClickable;
        set
        {
            if (_wordsClickable != value)
            {
                _wordsClickable = value;
                if (!value)
                {
                    _hoveredWord = -1;
                }
            }
        }
    }

    /// <summary>Currently hovered global word index, or −1.</summary>
    public int HoveredWord => _hoveredWord;

    /// <summary>Current highlight rectangle in surface-local coordinates (before outset), or null.</summary>
    public Rect? HighlightRect
    {
        get
        {
            if (_finished || _activeWord < 0 || _activeWord >= _words.Count)
            {
                return null;
            }
            var target = _words[_activeWord].Box;
            if (_glideFrom is { } from && _glide < 0.999)
            {
                double t = StandardEase(_glide);
                return Lerp(from, target, (float)t);
            }
            return target;
        }
    }

    /// <summary>Gets the highlight rectangle if the active word belongs to <paramref name="paragraphIndex"/>.</summary>
    public Rect? GetParagraphHighlightRect(int paragraphIndex)
    {
        if (_finished || _activeWord < 0 || _activeWord >= _words.Count)
        {
            return null;
        }
        return _words[_activeWord].ParagraphIndex == paragraphIndex ? HighlightRect : null;
    }

    /// <summary>Gets the cached bounding rectangle of <paramref name="globalWordIndex"/> (surface-local), or null if not laid out.</summary>
    public Rect? GetWordRect(int globalWordIndex)
    {
        if (globalWordIndex < 0 || globalWordIndex >= _words.Count)
        {
            return null;
        }
        return _words[globalWordIndex].Box;
    }

    /// <summary>Replaces the parsed document and resets paragraph views and cached word boxes.</summary>
    public void SetDocument(SpeechPlayerText document, float lineHeight = SpeechPlayerTokens.ReplyLineHeight)
    {
        _lineHeight = lineHeight;
        _document = document;
        _paragraphs.Clear();
        for (int i = 0; i < document.Paragraphs.Count; i++)
        {
            _paragraphs.Add(new SpeechPlayerParagraph(this, i, document.Paragraphs[i]));
        }
        _words.Clear();
        _paragraphRanges.Clear();
        _activeWord = -1;
        _finished = false;
        _hoveredWord = -1;
        _glideFrom = null;
        _glide = 1.0;
        _glidingParagraph = -1;
        _reading = 0.0;
        _readingTarget = 0.0;
        _fade = 1.0;
        _layoutDirty = true;
    }

    /// <summary>Updates the active spoken word and reading state.</summary>
    public void SyncWordState(
        int globalWordIndex,
        bool isOpen,
        bool isPlaying,
        bool isFinished,
        bool isIdle,
        bool clickable,
        bool animate,
        double rate,
        ArcMotionLevel motionLevel)
    {
        _wordsClickable = clickable;
        if (!clickable)
        {
            _hoveredWord = -1;
        }

        bool wordChanged = globalWordIndex != _activeWord || isFinished != _finished;
        int prevWord = _activeWord;
        bool prevFinished = _finished;
        Rect? prevHighlight = (!prevFinished && prevWord >= 0 && prevWord < _words.Count) ? HighlightRect : null;
        int prevParagraph = (!prevFinished && prevWord >= 0 && prevWord < _words.Count) ? _words[prevWord].ParagraphIndex : -1;

        _activeWord = globalWordIndex;
        _finished = isFinished;

        // Update each paragraph's LocalWord
        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var p = _paragraphs[i];
            var src = p.Source;
            if (isFinished || globalWordIndex >= src.WordOffset + src.Words.Count)
            {
                p.LocalWord = SpeechPlayerParagraph.AllSpoken;
            }
            else if (globalWordIndex < src.WordOffset)
            {
                p.LocalWord = -1;
            }
            else
            {
                p.LocalWord = globalWordIndex - src.WordOffset;
            }
        }

        double safeRate = Math.Max(0.25, rate);
        double glideDur = SpeechPlayerTokens.HighlightGlideSeconds / safeRate;
        _glideDuration = glideDur;
        _fadeDuration = glideDur;

        // Highlight glide (only on same paragraph & same line under Full motion while playing)
        if (wordChanged)
        {
            _glideFrom = null;
            _glide = 1.0;
            _glidingParagraph = -1;

            bool allowGlide = animate && motionLevel == ArcMotionLevel.Full && isPlaying && !isFinished;
            if (allowGlide
                && prevHighlight is { } fromRect
                && globalWordIndex >= 0
                && globalWordIndex < _words.Count)
            {
                var next = _words[globalWordIndex];
                if (next.ParagraphIndex == prevParagraph && MathF.Abs(fromRect.Y - next.Box.Y) < 1.0f)
                {
                    _glideFrom = fromRect;
                    _glide = 0.0;
                    _glidingParagraph = next.ParagraphIndex;
                }
            }

            if (animate && motionLevel != ArcMotionLevel.Off && isPlaying && !isFinished && globalWordIndex >= 0)
            {
                _fade = 0.0;
            }
            else
            {
                _fade = 1.0;
            }
        }

        // Reading look fade (0 plain <-> 1 dimmed upcoming + highlight)
        double targetReading = isOpen && !isFinished && !isIdle && globalWordIndex >= 0 ? 1.0 : 0.0;
        _readingTarget = targetReading;
        if (motionLevel == ArcMotionLevel.Off)
        {
            _reading = targetReading;
        }
    }

    /// <summary>Updates hovered word from surface-local pointer position. Returns true if hover changed.</summary>
    public bool UpdateHover(Point? localPoint)
    {
        int next = (_wordsClickable && localPoint is { } p) ? WordAtPoint(p) : -1;
        if (next == _hoveredWord)
        {
            return false;
        }
        _hoveredWord = next;
        return true;
    }

    /// <summary>True while highlight glide, word fade, or reading-look fade needs animation frames.</summary>
    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        if (Math.Abs(_reading - _readingTarget) > 0.002)
        {
            return true;
        }
        if (_fade < 0.998)
        {
            return true;
        }
        if (motionLevel == ArcMotionLevel.Full && _glideFrom.HasValue && _glide < 0.998)
        {
            return true;
        }
        return false;
    }

    /// <summary>Advances glide, word fade, and reading-look transitions by <paramref name="dt"/> seconds. Returns true if repaint is needed.</summary>
    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            bool changed = Math.Abs(_reading - _readingTarget) > 0.0001 || _fade < 1.0 || _glide < 1.0;
            _reading = _readingTarget;
            _fade = 1.0;
            _glide = 1.0;
            _glideFrom = null;
            _glidingParagraph = -1;
            return changed;
        }

        double clamped = Math.Clamp(dt, 0.0, 0.1);
        bool dirty = false;

        if (Math.Abs(_reading - _readingTarget) > 0.0005)
        {
            double step = clamped / SpeechPlayerTokens.ReadingFadeSeconds;
            if (_reading < _readingTarget)
            {
                _reading = Math.Min(_readingTarget, _reading + step);
            }
            else
            {
                _reading = Math.Max(_readingTarget, _reading - step);
            }
            dirty = true;
        }
        else if (_reading != _readingTarget)
        {
            _reading = _readingTarget;
            dirty = true;
        }

        if (_fade < 1.0)
        {
            double step = clamped / Math.Max(0.02, _fadeDuration);
            _fade = Math.Min(1.0, _fade + step);
            dirty = true;
        }

        if (_glideFrom.HasValue && _glide < 1.0)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _glide = 1.0;
                _glideFrom = null;
                _glidingParagraph = -1;
            }
            else
            {
                double step = clamped / Math.Max(0.02, _glideDuration);
                _glide = Math.Min(1.0, _glide + step);
                if (_glide >= 1.0)
                {
                    _glideFrom = null;
                    _glidingParagraph = -1;
                }
            }
            dirty = true;
        }

        return dirty;
    }

    /// <summary>Measures the multi-paragraph height for <paramref name="availableWidth"/>.</summary>
    public Size Measure(TextEngine engine, float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 20f ? availableWidth : 560f;
        EnsureLayout(engine, w);
        return new Size(w, _measuredHeight);
    }

    /// <summary>Paints all paragraphs, highlight pill, hover cue, and per-word opacity onto <paramref name="dc"/> with zero allocations.</summary>
    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens,
        SpeechPlayerTokens sTokens)
    {
        if (_document.Words.Count == 0 || bounds.Width <= 1f)
        {
            return;
        }

        EnsureLayout(engine, bounds.Width);
        if (_words.Count == 0)
        {
            return;
        }

        float ox = bounds.X;
        float oy = bounds.Y;

        // 1. Subtle hover highlight on clickable word (other than active spoken word)
        if (_wordsClickable && _hoveredWord >= 0 && _hoveredWord < _words.Count && (_hoveredWord != _activeWord || _reading <= 0.001))
        {
            var hb = _words[_hoveredWord].Box;
            var hr = new Rect(
                ox + hb.X - SpeechPlayerTokens.HighlightOutsetX,
                oy + hb.Y - SpeechPlayerTokens.HighlightOutsetY,
                hb.Width + SpeechPlayerTokens.HighlightOutsetX * 2f,
                hb.Height + SpeechPlayerTokens.HighlightOutsetY * 2f);
            float hRad = MathF.Min(SpeechPlayerTokens.HighlightCornerRadius, hr.Height * 0.5f);
            dc.FillRoundRect(new RoundRect(hr, hRad), sTokens.WordHoverFill);
        }

        // 2. Spoken word rounded highlight pill (resting or gliding smoothly along a line)
        if (_reading > 0.001 && HighlightRect is { } box)
        {
            var rect = new Rect(
                ox + box.X - SpeechPlayerTokens.HighlightOutsetX,
                oy + box.Y - SpeechPlayerTokens.HighlightOutsetY,
                box.Width + SpeechPlayerTokens.HighlightOutsetX * 2f,
                box.Height + SpeechPlayerTokens.HighlightOutsetY * 2f);
            float radius = MathF.Min(SpeechPlayerTokens.HighlightCornerRadius, rect.Height * 0.5f);
            Color fill = ArcSpecialAiParts.WithAlpha(sTokens.HighlightFill, sTokens.HighlightFill.A * (float)_reading);
            if (fill.A > 0.002f)
            {
                dc.FillRoundRect(new RoundRect(rect, radius), fill);
            }
        }

        // 3. Draw cached word TextLayouts with spoken/current/upcoming opacities (zero heap allocations)
        double upcomingAlpha = 1.0 - _reading * (1.0 - SpeechPlayerTokens.UpcomingOpacity);
        double currentAlpha = upcomingAlpha + (1.0 - upcomingAlpha) * StandardEase(_fade);

        var spokenPaint = new Paint(tokens.Foreground);
        var upcomingPaint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * (float)upcomingAlpha));
        var currentPaint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * (float)currentAlpha));

        bool readingActive = _reading > 0.001;
        for (int i = 0; i < _words.Count; i++)
        {
            var w = _words[i];
            Paint paint;
            if (!readingActive || _finished || _activeWord >= _words.Count)
            {
                paint = spokenPaint;
            }
            else if (_activeWord < 0 || w.GlobalIndex > _activeWord)
            {
                paint = upcomingPaint;
            }
            else if (w.GlobalIndex == _activeWord)
            {
                paint = currentPaint;
            }
            else
            {
                paint = spokenPaint;
            }

            w.Layout.Paint(dc, new Point(ox + w.Box.X, oy + w.Box.Y), paint);
        }
    }

    /// <summary>Hit-tests the global word index at <paramref name="point"/> (surface-local), or −1.</summary>
    public int WordAtPoint(Point point)
    {
        if (_words.Count == 0)
        {
            return -1;
        }

        // 1. Direct hit test on outset word boxes
        for (int i = 0; i < _words.Count; i++)
        {
            var r = _words[i].LineRect;
            if (point.Y >= r.Top - 2f && point.Y <= r.Bottom + 2f
                && point.X >= r.Left - SpeechPlayerTokens.HighlightOutsetX
                && point.X <= r.Right + SpeechPlayerTokens.HighlightOutsetX)
            {
                return _words[i].GlobalIndex;
            }
        }

        // 2. Fallback: closest word on the nearest line within paragraph bounds
        int bestWord = -1;
        float bestDistSq = float.MaxValue;
        for (int i = 0; i < _words.Count; i++)
        {
            var r = _words[i].LineRect;
            float dy = point.Y < r.Top ? r.Top - point.Y : (point.Y > r.Bottom ? point.Y - r.Bottom : 0f);
            float dx = point.X < r.Left ? r.Left - point.X : (point.X > r.Right ? point.X - r.Right : 0f);
            // Strongly prefer same line
            float distSq = dy * dy * 16f + dx * dx;
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestWord = _words[i].GlobalIndex;
            }
        }
        return bestWord;
    }

    /// <summary>Hit-tests a word constrained to <paramref name="paragraphIndex"/>, or −1.</summary>
    internal int WordAtPointInParagraph(int paragraphIndex, Point point)
    {
        if (paragraphIndex < 0 || paragraphIndex >= _paragraphRanges.Count)
        {
            return -1;
        }
        var (_, _, first, count) = _paragraphRanges[paragraphIndex];
        if (count == 0)
        {
            return -1;
        }

        int best = first;
        float bestDistSq = float.MaxValue;
        int end = first + count;
        for (int i = first; i < end; i++)
        {
            var r = _words[i].LineRect;
            if (point.Y >= r.Top - 2f && point.Y <= r.Bottom + 2f
                && point.X >= r.Left - SpeechPlayerTokens.HighlightOutsetX
                && point.X <= r.Right + SpeechPlayerTokens.HighlightOutsetX)
            {
                return _words[i].GlobalIndex;
            }
            float dy = point.Y < r.Top ? r.Top - point.Y : (point.Y > r.Bottom ? point.Y - r.Bottom : 0f);
            float dx = point.X < r.Left ? r.Left - point.X : (point.X > r.Right ? point.X - r.Right : 0f);
            float distSq = dy * dy * 16f + dx * dx;
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = _words[i].GlobalIndex;
            }
        }
        return _words[best].GlobalIndex;
    }

    private void EnsureLayout(TextEngine engine, float width)
    {
        if (!ReferenceEquals(_textEngine, engine))
        {
            _textEngine = engine;
            _wordLayouts?.Clear();
            var sp = CreateWordLayout(engine, " ");
            _spaceWidth = MathF.Max(4f, sp.Width);
            _layoutDirty = true;
        }

        if (!_layoutDirty && MathF.Abs(_laidOutWidth - width) < 0.5f)
        {
            return;
        }

        bool resized = _laidOutWidth > 0f && MathF.Abs(_laidOutWidth - width) >= 0.5f;
        if (resized)
        {
            // Layout width changed: never animate glide across stale boxes
            _glideFrom = null;
            _glide = 1.0;
            _glidingParagraph = -1;
        }

        _laidOutWidth = width;
        _layoutDirty = false;
        _words.Clear();
        _paragraphRanges.Clear();

        if (_document.Paragraphs.Count == 0)
        {
            _measuredHeight = 0f;
            return;
        }

        float lineH = _lineHeight;
        float paraGap = SpeechPlayerTokens.ParagraphGap;
        float y = 0f;
        int lineIdx = 0;

        for (int pIdx = 0; pIdx < _document.Paragraphs.Count; pIdx++)
        {
            if (pIdx > 0)
            {
                y += paraGap;
            }
            var para = _document.Paragraphs[pIdx];
            float pTop = y;
            int firstWord = _words.Count;
            float x = 0f;
            bool hasOnLine = false;

            for (int wIdx = 0; wIdx < para.Words.Count; wIdx++)
            {
                int globalIdx = para.WordOffset + wIdx;
                string wordText = _document.Words[globalIdx];
                var layout = GetWordLayout(engine, wordText);
                float wordW = MathF.Max(1f, layout.Width);
                float wordH = Math.Clamp(layout.Height, 12f, lineH);
                float need = (hasOnLine ? _spaceWidth : 0f) + wordW;

                if (hasOnLine && x + need > width)
                {
                    x = 0f;
                    y += lineH;
                    lineIdx++;
                    hasOnLine = false;
                }
                if (hasOnLine)
                {
                    x += _spaceWidth;
                }

                float ty = y + (lineH - wordH) * 0.5f;
                var box = new Rect(x, ty, wordW, wordH);
                var lineRect = new Rect(x, y, wordW, lineH);
                _words.Add(new LaidOutWord(pIdx, wIdx, globalIdx, layout, box, lineRect, lineIdx));

                x += wordW;
                hasOnLine = true;
            }

            if (hasOnLine)
            {
                y += lineH;
                lineIdx++;
            }
            _paragraphRanges.Add((pTop, y, firstWord, _words.Count - firstWord));
        }

        _measuredHeight = y;
    }

    private TextLayout GetWordLayout(TextEngine engine, string word)
    {
        var layouts = _wordLayouts ??= new Dictionary<string, TextLayout>(256);
        if (layouts.TryGetValue(word, out var cached))
        {
            return cached;
        }
        if (layouts.Count > 512)
        {
            layouts.Clear();
        }
        var layout = CreateWordLayout(engine, word);
        layouts[word] = layout;
        return layout;
    }

    private static TextLayout CreateWordLayout(TextEngine engine, string text)
    {
        var style = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = SpeechPlayerTokens.ReplyFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            },
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, style, float.PositiveInfinity);
    }

    private static Rect Lerp(Rect a, Rect b, float t) => new(
        a.X + (b.X - a.X) * t,
        a.Y + (b.Y - a.Y) * t,
        a.Width + (b.Width - a.Width) * t,
        a.Height + (b.Height - a.Height) * t);

    private static double StandardEase(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        // Cubic ease-out approximating Material/Arc Standard curve
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }
}
