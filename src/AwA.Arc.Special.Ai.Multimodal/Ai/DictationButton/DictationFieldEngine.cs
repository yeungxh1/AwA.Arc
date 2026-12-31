using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>One live streamed word: its text, whether it is settled, and its opacity (fading in over 140 ms).</summary>
internal sealed class DictationLiveWord
{
    public DictationLiveWord(string text)
    {
        Text = text;
    }

    public string Text { get; set; }
    public bool IsFinal { get; set; }
    public double Opacity { get; set; } = 1.0;

    /// <summary>Resolved painted color (for tests verifying settled vs interim ink difference).</summary>
    public Color LastPaintedColor { get; internal set; }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> live-word field engine mirroring official <c>DictationButtonField</c> and
/// <c>DictationButtonPresenter</c> 1:1 with zero per-frame DOM rebuilds:
/// <list type="bullet">
/// <item>Lays out the existing committed text followed by live settled words (<c>Foreground</c>) and interim guesses
/// (<see cref="DictationTokens.InterimForeground"/>, OKLab 50% mix between <c>TextMuted</c> and <c>TextSecondary</c>) as one seamless wrapping paragraph.</item>
/// <item>Each newly arrived word fades in over 140 ms under <see cref="ArcMotionLevel.Full"/>; a corrected guess refades
/// <em>only</em> the word(s) that actually changed.</item>
/// <item>Caches shaped <see cref="TextLayout"/>s per token so word fades allocate nothing per frame.</item>
/// </list>
/// </summary>
internal sealed class DictationFieldEngine
{
    /// <summary>Word fade-in duration (140 ms) matching <c>DictationButtonField.WordFade</c>.</summary>
    internal const double WordFadeSeconds = 0.14;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private readonly List<DictationLiveWord> _words = new();
    private readonly List<string> _finalWords = new();
    private readonly List<string> _interimWords = new();
    private readonly List<string> _baseTokens = new();
    private Dictionary<string, TextLayout>? _wordLayouts;
    private TextEngine? _textEngine;
    private float _spaceWidth = 4.5f;

    /// <summary>The live words currently on show, in order.</summary>
    private float _fontSize = DictationTokens.FieldFontSize;

    public float FontSize
    {
        get => _fontSize;
        set
        {
            if (Math.Abs(_fontSize - value) < .01f) return;
            _fontSize = value;
            _textEngine = null;
            _wordLayouts?.Clear();
        }
    }

    // Match the editing surface when the touch layout uses its larger font.
    public float LetterSpacing => FontSize >= 16f ? .19f : 0f;

    public IReadOnlyList<DictationLiveWord> LiveWords => _words;

    /// <summary>True when at least one live word is present.</summary>
    public bool HasLive => _words.Count > 0;

    /// <summary>The combined laid-out text (existing text + live words), mirroring <c>DictationButtonPresenter.LaidOutText</c>.</summary>
    public string LaidOutText(string? baseText)
    {
        string text = baseText ?? string.Empty;
        if (_words.Count == 0)
        {
            return text;
        }
        var sb = new StringBuilder(text.Length + _words.Count * 8);
        sb.Append(text);
        if (text.Length > 0 && !char.IsWhiteSpace(text[^1]))
        {
            sb.Append(' ');
        }
        for (int i = 0; i < _words.Count; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(_words[i].Text);
        }
        return sb.ToString();
    }

    /// <summary>Updates the live transcript; unchanged words keep their fade progress, changed/new words fade from 0.</summary>
    public bool SetLive(DictationTranscript transcript, ArcMotionLevel motionLevel, bool mounted)
    {
        _finalWords.Clear();
        _interimWords.Clear();
        DictationText.SplitWords(transcript.Final, _finalWords);
        DictationText.SplitWords(transcript.Interim, _interimWords);

        int count = _finalWords.Count + _interimWords.Count;
        bool fades = mounted && motionLevel == ArcMotionLevel.Full;
        bool changed = false;

        for (int i = 0; i < count; i++)
        {
            bool isFinal = i < _finalWords.Count;
            string wordText = isFinal ? _finalWords[i] : _interimWords[i - _finalWords.Count];
            if (i < _words.Count)
            {
                var word = _words[i];
                if (!string.Equals(word.Text, wordText, StringComparison.Ordinal))
                {
                    // A corrected guess: only this word refades!
                    word.Text = wordText;
                    word.Opacity = fades ? 0.0 : 1.0;
                    changed = true;
                }
                if (word.IsFinal != isFinal)
                {
                    word.IsFinal = isFinal;
                    changed = true;
                }
            }
            else
            {
                var word = new DictationLiveWord(wordText)
                {
                    IsFinal = isFinal,
                    Opacity = fades ? 0.0 : 1.0,
                };
                _words.Add(word);
                changed = true;
            }
        }

        if (_words.Count > count)
        {
            _words.RemoveRange(count, _words.Count - count);
            changed = true;
        }

        return changed;
    }

    /// <summary>Drops all live words.</summary>
    public bool ClearLive()
    {
        if (_words.Count == 0)
        {
            return false;
        }
        _words.Clear();
        return true;
    }

    /// <summary>True while any live word is still fading in.</summary>
    public bool NeedsFrames(ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full)
        {
            return false;
        }
        for (int i = 0; i < _words.Count; i++)
        {
            if (_words[i].Opacity < 0.999)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Advances word opacity fades by <paramref name="dt"/> seconds. Zero allocations.</summary>
    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool anyAnimating = false;
        if (motionLevel != ArcMotionLevel.Full)
        {
            for (int i = 0; i < _words.Count; i++)
            {
                if (_words[i].Opacity < 1.0)
                {
                    _words[i].Opacity = 1.0;
                    anyAnimating = true;
                }
            }
            return anyAnimating;
        }

        double step = Math.Clamp(dt, 0.0, 0.1) / WordFadeSeconds;
        for (int i = 0; i < _words.Count; i++)
        {
            var word = _words[i];
            if (word.Opacity < 1.0)
            {
                word.Opacity = Math.Min(1.0, word.Opacity + step);
                anyAnimating = true;
            }
        }
        return anyAnimating;
    }

    /// <summary>Computes the desired paragraph height (1 to 6 lines, 36–146 px) for <paramref name="maxWidth"/>.</summary>
    public float MeasureHeight(TextEngine engine, string? baseText, float maxWidth)
    {
        EnsureEngine(engine);
        float contentW = MathF.Max(40f, maxWidth - DictationTokens.FieldPadX * 2f);
        int lines = ComputeLineCount(engine, baseText, contentW);
        int clampedLines = Math.Clamp(lines, 1, DictationTokens.FieldMaxLines);
        return clampedLines * DictationTokens.FieldLineHeight + DictationTokens.FieldPadY * 2f;
    }

    /// <summary>
    /// Paints the unified paragraph (existing text + live settled/interim words, or placeholder when empty)
    /// directly onto <paramref name="dc"/>, scrolling automatically to keep the newest words in view.
    /// </summary>
    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        string? baseText,
        string? placeholder,
        ArcDesignTokens tokens,
        DictationTokens dTokens)
    {
        EnsureEngine(engine);
        float padX = DictationTokens.FieldPadX;
        float padY = DictationTokens.FieldPadY;
        float contentW = MathF.Max(40f, bounds.Width - padX * 2f);
        float lineH = DictationTokens.FieldLineHeight;

        string text = baseText ?? string.Empty;
        if (text.Length == 0 && _words.Count == 0)
        {
            if (!string.IsNullOrEmpty(placeholder))
            {
                var ph = GetWordLayout(engine, placeholder);
                float py = bounds.Y + padY + (lineH - ph.Height) * 0.5f;
                ph.Paint(dc, new Point(bounds.X + padX, py), new Paint(tokens.TextMuted));
            }
            return;
        }

        // Compute total line count to keep the newest lines in view (auto-scroll to bottom when > visible lines)
        int totalLines = ComputeLineCount(engine, text, contentW);
        int visibleLines = Math.Max(1, (int)MathF.Floor((bounds.Height - padY * 2f + 0.5f) / lineH));
        int scrollLines = Math.Max(0, totalLines - visibleLines);
        float startY = bounds.Y + padY - scrollLines * lineH;

        dc.Save();
        dc.ClipRect(new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height));

        float x = bounds.X + padX;
        float y = startY;
        bool hasAnyOnLine = false;

        // 1. Existing committed base text (preserving explicit newlines)
        if (text.Length > 0)
        {
            var basePaint = new Paint(tokens.Foreground);
            int pos = 0;
            while (pos < text.Length)
            {
                int nl = text.IndexOf('\n', pos);
                int segEnd = nl < 0 ? text.Length : nl;
                _baseTokens.Clear();
                DictationText.SplitWords(text.Substring(pos, segEnd - pos), _baseTokens);
                for (int i = 0; i < _baseTokens.Count; i++)
                {
                    var layout = GetWordLayout(engine, _baseTokens[i]);
                    float need = (hasAnyOnLine ? _spaceWidth : 0f) + layout.Width;
                    if (hasAnyOnLine && x - (bounds.X + padX) + need > contentW)
                    {
                        x = bounds.X + padX;
                        y += lineH;
                        hasAnyOnLine = false;
                    }
                    if (hasAnyOnLine)
                    {
                        x += _spaceWidth;
                    }
                    if (y + lineH >= bounds.Y && y <= bounds.Bottom)
                    {
                        float ty = y + (lineH - layout.Height) * 0.5f;
                        layout.Paint(dc, new Point(x, ty), basePaint);
                    }
                    x += layout.Width;
                    hasAnyOnLine = true;
                }
                if (nl >= 0)
                {
                    x = bounds.X + padX;
                    y += lineH;
                    hasAnyOnLine = false;
                    pos = nl + 1;
                }
                else
                {
                    break;
                }
            }
        }

        // 2. Live streamed words (each with its own settled/interim color and opacity)
        for (int i = 0; i < _words.Count; i++)
        {
            var word = _words[i];
            var layout = GetWordLayout(engine, word.Text);
            float need = (hasAnyOnLine ? _spaceWidth : 0f) + layout.Width;
            if (hasAnyOnLine && x - (bounds.X + padX) + need > contentW)
            {
                x = bounds.X + padX;
                y += lineH;
                hasAnyOnLine = false;
            }
            if (hasAnyOnLine)
            {
                x += _spaceWidth;
            }

            Color baseInk = word.IsFinal ? tokens.Foreground : dTokens.InterimForeground;
            Color ink = ArcSpecialAiParts.WithAlpha(baseInk, baseInk.A * (float)Math.Clamp(word.Opacity, 0.0, 1.0));
            word.LastPaintedColor = ink;

            if (ink.A > 0.004f && y + lineH >= bounds.Y && y <= bounds.Bottom)
            {
                float ty = y + (lineH - layout.Height) * 0.5f;
                layout.Paint(dc, new Point(x, ty), new Paint(ink));
            }
            x += layout.Width;
            hasAnyOnLine = true;
        }

        dc.Restore();
    }

    private int ComputeLineCount(TextEngine engine, string? baseText, float contentW)
    {
        int lines = 1;
        float lineX = 0f;
        bool hasAny = false;
        string text = baseText ?? string.Empty;

        if (text.Length > 0)
        {
            int pos = 0;
            while (pos < text.Length)
            {
                int nl = text.IndexOf('\n', pos);
                int segEnd = nl < 0 ? text.Length : nl;
                _baseTokens.Clear();
                DictationText.SplitWords(text.Substring(pos, segEnd - pos), _baseTokens);
                for (int i = 0; i < _baseTokens.Count; i++)
                {
                    float w = GetWordLayout(engine, _baseTokens[i]).Width;
                    float need = (hasAny ? _spaceWidth : 0f) + w;
                    if (hasAny && lineX + need > contentW)
                    {
                        lines++;
                        lineX = w;
                        hasAny = true;
                    }
                    else
                    {
                        lineX += need;
                        hasAny = true;
                    }
                }
                if (nl >= 0)
                {
                    lines++;
                    lineX = 0f;
                    hasAny = false;
                    pos = nl + 1;
                }
                else
                {
                    break;
                }
            }
        }

        for (int i = 0; i < _words.Count; i++)
        {
            float w = GetWordLayout(engine, _words[i].Text).Width;
            float need = (hasAny ? _spaceWidth : 0f) + w;
            if (hasAny && lineX + need > contentW)
            {
                lines++;
                lineX = w;
                hasAny = true;
            }
            else
            {
                lineX += need;
                hasAny = true;
            }
        }

        return lines;
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_textEngine, engine))
        {
            _textEngine = engine;
            _wordLayouts?.Clear();
            var sp = CreateLayout(engine, " ");
            _spaceWidth = MathF.Max(4f, sp.Width);
        }
    }

    private TextLayout GetWordLayout(TextEngine engine, string word)
    {
        var layouts = _wordLayouts ??= new Dictionary<string, TextLayout>(128);
        if (layouts.TryGetValue(word, out var cached))
        {
            return cached;
        }
        if (layouts.Count > 256)
        {
            layouts.Clear();
        }
        var layout = CreateLayout(engine, word);
        layouts[word] = layout;
        return layout;
    }

    private TextLayout CreateLayout(TextEngine engine, string text)
    {
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                LetterSpacing = LetterSpacing,
                FontSize = FontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            },
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, para, float.PositiveInfinity);
    }
}
