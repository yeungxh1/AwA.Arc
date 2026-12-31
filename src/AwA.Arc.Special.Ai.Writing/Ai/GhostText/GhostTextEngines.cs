using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>One streamed piece of the ghost text with its own 140 ms opacity fade-in.</summary>
internal sealed class GhostTextChunkState
{
    public GhostTextChunkState(int start, int length, double opacity)
    {
        Start = start;
        Length = length;
        Opacity = opacity;
    }

    public int Start { get; set; }
    public int Length { get; set; }
    public double Opacity { get; set; }
    public double Elapsed { get; set; }
    public bool IsAnimating => Opacity < 0.999;
}

/// <summary>An accepted text range easing from ghost ink (<c>TextMuted</c>) to text ink (<c>Foreground</c>) over 200 ms in place.</summary>
internal sealed class GhostTextMergeState
{
    public GhostTextMergeState(int start, int length)
    {
        Start = start;
        Length = length;
    }

    public int Start { get; }
    public int Length { get; }
    public double Progress { get; set; }
    public double Elapsed { get; set; }
}

/// <summary>
/// Bounce-free standard-eased height tween (180 ms) matching official <c>GhostTextSizeBox</c>.
/// Never bounces; jumps immediately in Reduced / Off motion or before first layout.
/// </summary>
internal sealed class GhostTextHeightTween
{
    private double _current = double.NaN;
    private double _from;
    private double _target = double.NaN;
    private double _elapsed;
    private bool _animating;

    public double Current => double.IsNaN(_current) ? 0.0 : _current;
    public double Target => double.IsNaN(_target) ? 0.0 : _target;
    public bool IsMoving => _animating;

    public void SetTarget(double target, bool animate)
    {
        target = Math.Max(0.0, target);
        if (double.IsNaN(_current))
        {
            _current = target;
            _from = target;
            _target = target;
            _elapsed = 0.0;
            _animating = false;
            return;
        }
        if (Math.Abs(target - _target) <= 0.25)
        {
            return;
        }
        _target = target;
        if (!animate)
        {
            _current = target;
            _from = target;
            _elapsed = 0.0;
            _animating = false;
            return;
        }
        _from = _current;
        _elapsed = 0.0;
        _animating = Math.Abs(_target - _from) > 0.25;
        if (!_animating)
        {
            _current = _target;
        }
    }

    public void Snap()
    {
        if (!double.IsNaN(_target))
        {
            _current = _target;
            _from = _target;
        }
        _elapsed = 0.0;
        _animating = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_animating)
        {
            return false;
        }
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += Math.Max(0.0, dt);
        double t = _elapsed / GhostTextTokens.HeightTweenSec;
        if (t >= 1.0)
        {
            _current = _target;
            _animating = false;
            return true;
        }
        double e = GhostTextTokens.EaseStandard(t);
        _current = _from + (_target - _from) * e;
        return true;
    }
}

/// <summary>
/// Retained unified text + inline ghost completion + ink-merge + blinking caret rendering engine.
/// Lays out <c>text + ghost</c> as ONE <see cref="TextLayout"/> paragraph so they wrap identically at any width
/// and the ghost always starts right at the caret. Uses <see cref="ParagraphBuilder.Build(TextLayout?, out bool)"/>
/// fast recolor reuse so per-frame chunk fades and ink merges require zero text re-shaping and zero DOM rebuilds.
/// </summary>
internal sealed class GhostTextEditorEngine
{
    private readonly List<GhostTextChunkState> _chunks = new(8);
    private readonly List<GhostTextMergeState> _merges = new(4);
    private readonly List<GhostTextMergeState> _sortedMerges = new(4);

    private string _text = string.Empty;
    private string _placeholder = string.Empty;
    private string _ghost = string.Empty;
    private bool _isMultiline = true;
    private int _rows = 3;
    private int _maxRows = 10;
    private bool _showCaret;
    private double _caretElapsed;
    private bool _caretVisible = true;
    private bool _leaving;
    private double _leaveElapsed;
    private double _leaveOpacity = 1.0;

    // Cached layout for zero-reshape recolor & steady-state paint
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedCombined;
    private float _cachedWrapWidth = -1f;
    private bool _cachedMultiline = true;
    private uint _cachedFgStamp;
    private uint _cachedGhostStamp;
    private bool _cachedWasPlaceholder;
    private bool _layoutDirty = true;

    public string Text
    {
        get => _text;
        set
        {
            value ??= string.Empty;
            if (!string.Equals(_text, value, StringComparison.Ordinal))
            {
                _text = value;
                _layoutDirty = true;
                ResetCaretBlink();
            }
        }
    }

    public string Placeholder
    {
        get => _placeholder;
        set
        {
            value ??= string.Empty;
            if (!string.Equals(_placeholder, value, StringComparison.Ordinal))
            {
                _placeholder = value;
                _layoutDirty = true;
            }
        }
    }

    public bool IsMultiline
    {
        get => _isMultiline;
        set
        {
            if (_isMultiline != value)
            {
                _isMultiline = value;
                _layoutDirty = true;
            }
        }
    }

    public int Rows
    {
        get => _rows;
        set => _rows = Math.Max(1, value);
    }

    public int MaxRows
    {
        get => _maxRows;
        set => _maxRows = Math.Max(1, value);
    }

    public string Ghost => _ghost;
    public bool IsGhostLeaving => _leaving;
    public double LeaveOpacity => _leaveOpacity;
    public IReadOnlyList<GhostTextChunkState> Chunks => _chunks;
    public IReadOnlyList<GhostTextMergeState> Merges => _merges;
    public bool ShowCaret => _showCaret;
    public bool CaretVisible => _caretVisible;
    public float LastContentHeight { get; private set; } = GhostTextTokens.TextLineHeight * 3f;

    public void SetShowCaret(bool show)
    {
        if (_showCaret == show) return;
        _showCaret = show;
        ResetCaretBlink();
    }

    public void ResetCaretBlink()
    {
        _caretElapsed = 0.0;
        _caretVisible = true;
    }

    /// <summary>Appends a streamed chunk; in Full motion with <paramref name="fade"/> it fades in over 140 ms.</summary>
    public void AppendGhost(string chunk, bool fade, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(chunk))
        {
            return;
        }
        if (_leaving)
        {
            ClearGhost();
        }
        bool animate = fade && level == ArcMotionLevel.Full;
        var piece = new GhostTextChunkState(_ghost.Length, chunk.Length, animate ? 0.0 : 1.0);
        _ghost += chunk;
        _chunks.Add(piece);
        _layoutDirty = true;
    }

    /// <summary>Removes the first <paramref name="count"/> characters of the ghost while preserving remaining chunk fades.</summary>
    public void ConsumeGhost(int count)
    {
        count = Math.Clamp(count, 0, _ghost.Length);
        if (count == 0)
        {
            return;
        }
        _ghost = _ghost[count..];
        for (int i = _chunks.Count - 1; i >= 0; i--)
        {
            var chunk = _chunks[i];
            int end = chunk.Start + chunk.Length - count;
            int start = Math.Max(0, chunk.Start - count);
            if (end <= 0)
            {
                _chunks.RemoveAt(i);
                continue;
            }
            chunk.Start = start;
            chunk.Length = end - start;
        }
        _layoutDirty = true;
    }

    /// <summary>Clears the ghost immediately.</summary>
    public void ClearGhost()
    {
        _leaving = false;
        _leaveElapsed = 0.0;
        _leaveOpacity = 1.0;
        if (_ghost.Length == 0 && _chunks.Count == 0)
        {
            return;
        }
        _chunks.Clear();
        _ghost = string.Empty;
        _layoutDirty = true;
    }

    /// <summary>Fades the ghost out over 110 ms (Full motion) and then clears it.</summary>
    public void FadeOutGhost(ArcMotionLevel level)
    {
        if (_ghost.Length == 0 || _leaving)
        {
            return;
        }
        if (level != ArcMotionLevel.Full)
        {
            ClearGhost();
            return;
        }
        _leaving = true;
        _leaveElapsed = 0.0;
        _leaveOpacity = 1.0;
        _layoutDirty = true;
    }

    /// <summary>Eases accepted text from ghost ink to foreground ink over 200 ms in place (Full motion).</summary>
    public void MergeInk(int start, int length, ArcMotionLevel level)
    {
        if (length <= 0 || level != ArcMotionLevel.Full)
        {
            return;
        }
        _merges.Add(new GhostTextMergeState(start, length));
        _layoutDirty = true;
    }

    public void EndMerges()
    {
        if (_merges.Count == 0)
        {
            return;
        }
        _merges.Clear();
        _layoutDirty = true;
    }

    public bool HasActiveVisualMotion(ArcMotionLevel level)
    {
        if (_leaving) return true;
        if (_merges.Count > 0) return true;
        for (int i = 0; i < _chunks.Count; i++)
        {
            if (_chunks[i].IsAnimating) return true;
        }
        if (_showCaret && level == ArcMotionLevel.Full) return true;
        return false;
    }

    public bool HasGhostOrMergeAnimation()
    {
        if (_leaving || _merges.Count > 0) return true;
        for (int i = 0; i < _chunks.Count; i++)
        {
            if (_chunks[i].IsAnimating) return true;
        }
        return false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        dt = Math.Max(0.0, dt);

        if (level != ArcMotionLevel.Full)
        {
            if (_leaving)
            {
                ClearGhost();
                dirty = true;
            }
            if (_merges.Count > 0)
            {
                _merges.Clear();
                _layoutDirty = true;
                dirty = true;
            }
            for (int i = 0; i < _chunks.Count; i++)
            {
                if (_chunks[i].Opacity < 1.0)
                {
                    _chunks[i].Opacity = 1.0;
                    _layoutDirty = true;
                    dirty = true;
                }
            }
            if (!_caretVisible)
            {
                _caretVisible = true;
                dirty = true;
            }
            return dirty;
        }

        // 1. Chunk fade-ins (140 ms, opacity only)
        for (int i = 0; i < _chunks.Count; i++)
        {
            var chunk = _chunks[i];
            if (chunk.IsAnimating)
            {
                chunk.Elapsed += dt;
                double t = Math.Clamp(chunk.Elapsed / GhostTextTokens.ChunkFadeInSec, 0.0, 1.0);
                chunk.Opacity = GhostTextTokens.EaseStandard(t);
                _layoutDirty = true;
                dirty = true;
            }
        }

        // 2. Leave fade-out (110 ms, exit ease)
        if (_leaving)
        {
            _leaveElapsed += dt;
            double t = Math.Clamp(_leaveElapsed / GhostTextTokens.FadeOutSec, 0.0, 1.0);
            _leaveOpacity = 1.0 - GhostTextTokens.EaseExit(t);
            _layoutDirty = true;
            dirty = true;
            if (t >= 1.0)
            {
                ClearGhost();
            }
        }

        // 3. Ink merges (200 ms, standard ease)
        for (int i = _merges.Count - 1; i >= 0; i--)
        {
            var merge = _merges[i];
            merge.Elapsed += dt;
            double t = Math.Clamp(merge.Elapsed / GhostTextTokens.InkMergeSec, 0.0, 1.0);
            merge.Progress = GhostTextTokens.EaseStandard(t);
            _layoutDirty = true;
            dirty = true;
            if (t >= 1.0)
            {
                _merges.RemoveAt(i);
            }
        }

        // 4. Caret blink (530 ms on / 530 ms off)
        if (_showCaret)
        {
            _caretElapsed += dt;
            double phase = _caretElapsed % GhostTextTokens.CaretBlinkPeriodSec;
            bool nextVis = phase < GhostTextTokens.CaretBlinkPeriodSec * 0.5;
            if (nextVis != _caretVisible)
            {
                _caretVisible = nextVis;
                dirty = true;
            }
        }

        return dirty;
    }

    public Size Measure(TextEngine engine, float availableWidth, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (!_isMultiline)
        {
            LastContentHeight = GhostTextTokens.TextLineHeight;
            float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 320f;
            return new Size(w, GhostTextTokens.TextLineHeight);
        }

        float wrapW = float.IsFinite(availableWidth) && availableWidth > 8f ? availableWidth : 480f;
        var layout = EnsureLayout(engine, wrapW, tokens, level);
        int minRows = Math.Max(1, _rows);
        int maxRows = Math.Max(minRows, _maxRows);
        float minH = minRows * GhostTextTokens.TextLineHeight;
        float maxH = maxRows * GhostTextTokens.TextLineHeight;
        float measured = layout is not null ? MathF.Ceiling(layout.Height) : GhostTextTokens.TextLineHeight;
        LastContentHeight = Math.Clamp(MathF.Max(GhostTextTokens.TextLineHeight, measured), minH, maxH);
        return new Size(wrapW, LastContentHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float wrapW = _isMultiline ? bounds.Width : float.PositiveInfinity;
        var layout = EnsureLayout(engine, wrapW, tokens, level);

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));

        float originY = _isMultiline
            ? 0f
            : MathF.Max(0f, (bounds.Height - GhostTextTokens.TextLineHeight) * 0.5f);

        // Subtle accept-flash wash behind freshly accepted ink-merge ranges (Full motion)
        if (layout is not null && _merges.Count > 0 && level == ArcMotionLevel.Full && _text.Length > 0)
        {
            for (int i = 0; i < _merges.Count; i++)
            {
                var m = _merges[i];
                float flashAlpha = (float)(1.0 - m.Progress) * 0.28f;
                if (flashAlpha <= 0.005f) continue;
                int s = Math.Clamp(m.Start, 0, _text.Length);
                int e = Math.Clamp(m.Start + m.Length, s, _text.Length);
                if (e <= s) continue;
                var startCaret = layout.GetCaretRect(new TextPosition(s, TextAffinity.Downstream));
                var endCaret = layout.GetCaretRect(new TextPosition(e, TextAffinity.Upstream));
                if (MathF.Abs(startCaret.Y - endCaret.Y) < 4f && endCaret.X > startCaret.X)
                {
                    var flashRect = new Rect(
                        startCaret.X - 1f,
                        originY + startCaret.Y + 1f,
                        endCaret.X - startCaret.X + 2f,
                        MathF.Max(14f, startCaret.Height - 2f));
                    dc.FillRoundRect(
                        new RoundRect(flashRect, 3f),
                        ArcSpecialAiParts.WithAlpha(tokens.Accent, flashAlpha));
                }
            }
        }

        // Paint unified text + ghost paragraph (or placeholder)
        if (layout is not null)
        {
            float scrollX = 0f;
            if (!_isMultiline && _text.Length > 0)
            {
                var caretCheck = layout.GetCaretRect(new TextPosition(_text.Length, TextAffinity.Downstream));
                if (caretCheck.X > bounds.Width - 12f)
                {
                    scrollX = -(caretCheck.X - (bounds.Width - 12f));
                }
            }
            layout.Paint(dc, new Point(scrollX, originY));

            // Paint crisp caret right at the end of typed text (between text and ghost)
            if (_showCaret && _caretVisible)
            {
                Rect caretRect;
                if (_text.Length == 0)
                {
                    caretRect = new Rect(0f, 2f, GhostTextTokens.CaretWidth, GhostTextTokens.TextLineHeight - 4f);
                }
                else
                {
                    caretRect = layout.GetCaretRect(new TextPosition(_text.Length, TextAffinity.Downstream));
                }
                float cx = MathF.Max(0f, scrollX + caretRect.X);
                float cy = originY + caretRect.Y + 2f;
                float ch = MathF.Max(14f, MathF.Min(GhostTextTokens.TextLineHeight - 4f, caretRect.Height > 2f ? caretRect.Height - 4f : GhostTextTokens.TextLineHeight - 4f));
                dc.FillRoundRect(
                    new RoundRect(new Rect(cx, cy, GhostTextTokens.CaretWidth, ch), 0.75f),
                    tokens.Foreground);
            }
        }
        else if (_showCaret && _caretVisible)
        {
            dc.FillRoundRect(
                new RoundRect(new Rect(0f, originY + 2f, GhostTextTokens.CaretWidth, GhostTextTokens.TextLineHeight - 4f), 0.75f),
                tokens.Foreground);
        }

        dc.Restore();
    }

    private TextLayout? EnsureLayout(TextEngine engine, float wrapWidth, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        bool isPlaceholder = _text.Length == 0 && _ghost.Length == 0;
        string combined = isPlaceholder ? _placeholder : (_ghost.Length == 0 ? _text : _text + _ghost);
        if (combined.Length == 0)
        {
            _cachedLayout = null;
            _cachedCombined = string.Empty;
            _layoutDirty = false;
            return null;
        }

        uint fgStamp = ToolCallTokens.PackRgba(tokens.Foreground);
        uint ghostStamp = ToolCallTokens.PackRgba(tokens.TextMuted);

        if (!_layoutDirty
            && _cachedLayout is not null
            && ReferenceEquals(_cachedEngine, engine)
            && string.Equals(_cachedCombined, combined, StringComparison.Ordinal)
            && _cachedMultiline == _isMultiline
            && _cachedWasPlaceholder == isPlaceholder
            && MathF.Abs(_cachedWrapWidth - wrapWidth) <= 0.5f
            && _cachedFgStamp == fgStamp
            && _cachedGhostStamp == ghostStamp)
        {
            return _cachedLayout;
        }

        var baseStyle = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = GhostTextTokens.TextFontSize,
            FontWeight = FontWeight.Normal,
            Color = isPlaceholder ? tokens.TextMuted : tokens.Foreground,
            LineHeight = new LineHeight(new PixelLineHeight(GhostTextTokens.TextLineHeight)),
        };
        var paraStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            MaxLines = _isMultiline ? 0 : 1,
            WhiteSpace = _isMultiline ? WhiteSpace.PreWrap : WhiteSpace.NoWrap,
        };

        if (isPlaceholder || (_ghost.Length == 0 && _merges.Count == 0))
        {
            var simple = engine.CreateLayout(combined, paraStyle, wrapWidth);
            _cachedEngine = engine;
            _cachedLayout = simple;
            _cachedCombined = combined;
            _cachedWrapWidth = wrapWidth;
            _cachedMultiline = _isMultiline;
            _cachedFgStamp = fgStamp;
            _cachedGhostStamp = ghostStamp;
            _cachedWasPlaceholder = isPlaceholder;
            _layoutDirty = false;
            return simple;
        }

        var pb = engine.CreateParagraphBuilder(paraStyle);

        // Emit typed text with any active ink-merge ranges
        if (_text.Length > 0)
        {
            if (_merges.Count == 0)
            {
                pb.PushStyle(baseStyle);
                pb.AddText(_text);
                pb.Pop();
            }
            else
            {
                _sortedMerges.Clear();
                for (int i = 0; i < _merges.Count; i++)
                {
                    _sortedMerges.Add(_merges[i]);
                }
                _sortedMerges.Sort(static (a, b) => a.Start.CompareTo(b.Start));

                int cursor = 0;
                for (int i = 0; i < _sortedMerges.Count; i++)
                {
                    var m = _sortedMerges[i];
                    int start = Math.Clamp(m.Start, cursor, _text.Length);
                    int end = Math.Clamp(m.Start + m.Length, start, _text.Length);
                    if (start > cursor)
                    {
                        pb.PushStyle(baseStyle);
                        pb.AddText(_text.Substring(cursor, start - cursor));
                        pb.Pop();
                    }
                    if (end > start)
                    {
                        Color merged = Oklch.MixOklab(tokens.TextMuted, tokens.Foreground, m.Progress);
                        pb.PushStyle(new TextStyle
                        {
                            FontFamilies = baseStyle.FontFamilies,
                            FontSize = baseStyle.FontSize,
                            FontWeight = baseStyle.FontWeight,
                            Color = merged,
                            LineHeight = baseStyle.LineHeight,
                        });
                        pb.AddText(_text.Substring(start, end - start));
                        pb.Pop();
                    }
                    cursor = end;
                }
                if (cursor < _text.Length)
                {
                    pb.PushStyle(baseStyle);
                    pb.AddText(_text.Substring(cursor));
                    pb.Pop();
                }
            }
        }

        // Emit ghost chunks with independent opacity fades & leave opacity
        if (_ghost.Length > 0)
        {
            int gCursor = 0;
            for (int i = 0; i < _chunks.Count; i++)
            {
                var c = _chunks[i];
                int start = Math.Clamp(c.Start, gCursor, _ghost.Length);
                int end = Math.Clamp(c.Start + c.Length, start, _ghost.Length);
                if (end <= start) continue;

                float alpha = (float)Math.Clamp(c.Opacity * _leaveOpacity, 0.0, 1.0);
                pb.PushStyle(new TextStyle
                {
                    FontFamilies = baseStyle.FontFamilies,
                    FontSize = baseStyle.FontSize,
                    FontWeight = baseStyle.FontWeight,
                    Color = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha),
                    LineHeight = baseStyle.LineHeight,
                });
                pb.AddText(_ghost.Substring(start, end - start));
                pb.Pop();
                gCursor = end;
            }
            if (gCursor < _ghost.Length)
            {
                float alpha = (float)Math.Clamp(_leaveOpacity, 0.0, 1.0);
                pb.PushStyle(new TextStyle
                {
                    FontFamilies = baseStyle.FontFamilies,
                    FontSize = baseStyle.FontSize,
                    FontWeight = baseStyle.FontWeight,
                    Color = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha),
                    LineHeight = baseStyle.LineHeight,
                });
                pb.AddText(_ghost.Substring(gCursor));
                pb.Pop();
            }
        }

        bool canReuse = _cachedLayout is not null
            && ReferenceEquals(_cachedEngine, engine)
            && string.Equals(_cachedCombined, combined, StringComparison.Ordinal)
            && _cachedMultiline == _isMultiline
            && !_cachedWasPlaceholder
            && MathF.Abs(_cachedWrapWidth - wrapWidth) <= 0.5f;

        // Recolouring shares shaped text, but the new paragraph still needs line breaks.
        var built = pb.Build(canReuse ? _cachedLayout : null);
        built.Layout(wrapWidth);

        _cachedEngine = engine;
        _cachedLayout = built;
        _cachedCombined = combined;
        _cachedWrapWidth = wrapWidth;
        _cachedMultiline = _isMultiline;
        _cachedFgStamp = fgStamp;
        _cachedGhostStamp = ghostStamp;
        _cachedWasPlaceholder = false;
        _layoutDirty = false;
        return built;
    }
}

/// <summary>
/// Retained 24 px pill chip engine (1:1 port of <c>TKCode.Arc.GhostTextChip</c>):
/// <list type="bullet">
///   <item>5 states: <c>Idle</c> (mark + model name), <c>Thinking</c> (mark + shimmering "Thinking"), <c>Ready</c> (mark + Tab keycap + "to accept" / "Tap to accept"), <c>Accepted</c> (mark + check + "Accepted"), <c>Error</c> (mark + alert + "No suggestion" + "Retry").</item>
///   <item>State crossfade: old out 100 ms, new in 160 ms; width follows on a 200 ms bounce-free right-edge-anchored tween.</item>
///   <item>Tab keycap 160 ms struck animation (scale 0.92 + darken); hover fill lift (<c>SurfaceMuted</c> → <c>BorderSubtle</c>).</item>
/// </list>
/// </summary>
internal sealed class GhostTextChipEngine
{
    private GhostTextChipState _state = GhostTextChipState.Idle;
    private GhostTextChipState? _prevState;
    private double _swapElapsed;
    private bool _swapping;

    private double _widthCurrent = double.NaN;
    private double _widthFrom;
    private double _widthTarget = double.NaN;
    private double _widthElapsed;
    private bool _widthAnimating;

    private double _hover;
    private double _hoverTarget;
    private double _tabStrikeRemaining;
    private double _shimmerPhase;

    private string _modelName = "Autocomplete";
    private SvgDocument? _customMark;
    private Color? _customMarkColor;
    private GhostTextLabels _labels = GhostTextLabels.Default;
    private bool _isTouch;

    public GhostTextChipState State => _state;
    public bool IsTabStruck => _tabStrikeRemaining > 0.001;
    public bool IsWidthMoving => _widthAnimating;
    public double CurrentWidth => double.IsNaN(_widthCurrent) ? 96.0 : _widthCurrent;

    public bool Configure(
        GhostTextChipState state,
        string modelName,
        SvgDocument? customMark,
        Color? customMarkColor,
        GhostTextLabels labels,
        bool isTouch,
        ArcMotionLevel level,
        bool animate)
    {
        bool changed = _state != state
            || !string.Equals(_modelName, modelName, StringComparison.Ordinal)
            || !ReferenceEquals(_customMark, customMark)
            || _customMarkColor != customMarkColor
            || !ReferenceEquals(_labels, labels)
            || _isTouch != isTouch;

        if (!changed)
        {
            return false;
        }

        if (_state != state && animate && level == ArcMotionLevel.Full)
        {
            _prevState = _state;
            _swapElapsed = 0.0;
            _swapping = true;
        }
        else if (_state != state)
        {
            _prevState = null;
            _swapping = false;
        }

        _state = state;
        _modelName = modelName;
        _customMark = customMark;
        _customMarkColor = customMarkColor;
        _labels = labels;
        _isTouch = isTouch;
        if (state == GhostTextChipState.Thinking)
        {
            _shimmerPhase = 0.0;
        }
        return true;
    }

    public bool SetHovered(bool hovered, ArcMotionLevel level)
    {
        double next = hovered ? 1.0 : 0.0;
        if (Math.Abs(_hoverTarget - next) < 0.001) return false;
        _hoverTarget = next;
        if (level != ArcMotionLevel.Full)
        {
            _hover = next;
        }
        return true;
    }

    public void StrikeTabKey(ArcMotionLevel level)
    {
        _tabStrikeRemaining = level == ArcMotionLevel.Full ? GhostTextTokens.KeyPressSec : 0.0;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_state == GhostTextChipState.Thinking && level != ArcMotionLevel.Off)
        {
            return true;
        }
        if (level != ArcMotionLevel.Full)
        {
            return false;
        }
        return _swapping
            || _widthAnimating
            || Math.Abs(_hover - _hoverTarget) > 0.002
            || _tabStrikeRemaining > 0.001;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        dt = Math.Max(0.0, dt);

        if (_state == GhostTextChipState.Thinking && level != ArcMotionLevel.Off)
        {
            _shimmerPhase = (_shimmerPhase + dt / GhostTextTokens.ShimmerPeriodSec) % 1.0;
            dirty = true;
        }

        if (level != ArcMotionLevel.Full)
        {
            if (_swapping) { _swapping = false; _prevState = null; dirty = true; }
            if (_widthAnimating) { _widthCurrent = _widthTarget; _widthAnimating = false; dirty = true; }
            if (Math.Abs(_hover - _hoverTarget) > 0.002) { _hover = _hoverTarget; dirty = true; }
            if (_tabStrikeRemaining > 0.0) { _tabStrikeRemaining = 0.0; dirty = true; }
            return dirty;
        }

        if (_swapping)
        {
            _swapElapsed += dt;
            if (_swapElapsed >= GhostTextTokens.ChipInSec)
            {
                _swapping = false;
                _prevState = null;
            }
            dirty = true;
        }

        if (_widthAnimating)
        {
            _widthElapsed += dt;
            double t = _widthElapsed / GhostTextTokens.ChipWidthTweenSec;
            if (t >= 1.0)
            {
                _widthCurrent = _widthTarget;
                _widthAnimating = false;
            }
            else
            {
                _widthCurrent = _widthFrom + (_widthTarget - _widthFrom) * GhostTextTokens.EaseStandard(t);
            }
            dirty = true;
        }

        if (Math.Abs(_hover - _hoverTarget) > 0.002)
        {
            double step = dt / GhostTextTokens.HoverSec;
            _hover = _hoverTarget > _hover
                ? Math.Min(_hoverTarget, _hover + step)
                : Math.Max(_hoverTarget, _hover - step);
            dirty = true;
        }

        if (_tabStrikeRemaining > 0.0)
        {
            _tabStrikeRemaining = Math.Max(0.0, _tabStrikeRemaining - dt);
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(TextEngine engine, ArcMotionLevel level)
    {
        float targetW = MeasureStateWidth(engine, _state);
        if (double.IsNaN(_widthCurrent))
        {
            _widthCurrent = targetW;
            _widthFrom = targetW;
            _widthTarget = targetW;
            _widthAnimating = false;
        }
        else if (Math.Abs(targetW - _widthTarget) > 0.5)
        {
            _widthTarget = targetW;
            if (level == ArcMotionLevel.Full)
            {
                _widthFrom = _widthCurrent;
                _widthElapsed = 0.0;
                _widthAnimating = true;
            }
            else
            {
                _widthCurrent = targetW;
                _widthAnimating = false;
            }
        }
        return new Size(MathF.Ceiling((float)_widthCurrent), GhostTextTokens.ChipHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel level, ToolCallIconCache icons)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        // Pill background with hover lift (SurfaceMuted → BorderSubtle)
        Color bg = _hover <= 0.002
            ? tokens.SurfaceMuted
            : Oklch.MixOklab(tokens.SurfaceMuted, tokens.BorderSubtle, _hover);
        float radius = bounds.Height * 0.5f;
        var pillRect = new Rect(0f, 0f, bounds.Width, bounds.Height);
        dc.FillRoundRect(new RoundRect(pillRect, radius), bg);

        dc.Save();
        dc.ClipRoundRect(new RoundRect(pillRect, radius));

        if (_swapping && _prevState.HasValue)
        {
            float outAlpha = (float)(1.0 - Math.Clamp(_swapElapsed / GhostTextTokens.ChipOutSec, 0.0, 1.0));
            if (outAlpha > 0.01f)
            {
                PaintStateContent(dc, engine, bounds, _prevState.Value, outAlpha, tokens, level, icons);
            }
            float inAlpha = (float)GhostTextTokens.EaseStandard(Math.Clamp(_swapElapsed / GhostTextTokens.ChipInSec, 0.0, 1.0));
            if (inAlpha > 0.01f)
            {
                PaintStateContent(dc, engine, bounds, _state, inAlpha, tokens, level, icons);
            }
        }
        else
        {
            PaintStateContent(dc, engine, bounds, _state, 1f, tokens, level, icons);
        }

        dc.Restore();
    }

    private float MeasureStateWidth(TextEngine engine, GhostTextChipState state)
    {
        float w = GhostTextTokens.ChipPadX * 2f + GhostTextTokens.MarkSize + GhostTextTokens.ChipGap;
        switch (state)
        {
            case GhostTextChipState.Thinking:
                w += MeasureLabel(engine, _labels.Thinking, GhostTextTokens.ChipFontSize, FontWeight.Normal);
                break;
            case GhostTextChipState.Ready:
                if (_isTouch)
                {
                    w += MeasureLabel(engine, _labels.TapToAccept, GhostTextTokens.ChipFontSize, FontWeight.Normal);
                }
                else
                {
                    float keyW = MeasureKeyWidth(engine, _labels.TabKey);
                    w += keyW + GhostTextTokens.ChipGap + MeasureLabel(engine, _labels.ToAccept, GhostTextTokens.ChipFontSize, FontWeight.Normal);
                }
                break;
            case GhostTextChipState.Accepted:
                w += GhostTextTokens.MarkSize + GhostTextTokens.ChipGap + MeasureLabel(engine, _labels.Accepted, GhostTextTokens.ChipFontSize, FontWeight.Normal);
                break;
            case GhostTextChipState.Error:
                w += GhostTextTokens.MarkSize + GhostTextTokens.ChipGap
                    + MeasureLabel(engine, _labels.NoSuggestion, GhostTextTokens.ChipFontSize, FontWeight.Normal)
                    + GhostTextTokens.ChipGap
                    + MeasureLabel(engine, _labels.Retry, GhostTextTokens.ChipFontSize, FontWeight.Medium);
                break;
            default:
                w += MeasureLabel(engine, _modelName, GhostTextTokens.ChipFontSize, FontWeight.Normal);
                break;
        }
        return MathF.Max(GhostTextTokens.ChipHeight, MathF.Ceiling(w));
    }

    private void PaintStateContent(
        DrawingContext dc,
        TextEngine engine,
        Size bounds,
        GhostTextChipState state,
        float alpha,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        ToolCallIconCache icons)
    {
        float contentW = MeasureStateWidth(engine, state) - GhostTextTokens.ChipPadX * 2f;
        // Anchored to right edge inside the chip (matches official HorizontalAlignment="Right")
        float x = bounds.Width - GhostTextTokens.ChipPadX - contentW;
        float cy = bounds.Height * 0.5f;

        // 12px model mark
        var markDoc = _customMark ?? ArcIcons.Sparkles;
        Color markColor = _customMarkColor ?? tokens.TextSecondary;
        // Fixed-colour brand artwork ignores SVG currentColor. Fade the composed mark as well.
        var markBox = new Rect(x, cy - GhostTextTokens.MarkSize * 0.5f, GhostTextTokens.MarkSize, GhostTextTokens.MarkSize);
        if (alpha < 1f) dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, markBox));
        icons.Draw(dc, markDoc, markBox, markColor);
        if (alpha < 1f) dc.PopLayer();
        x += GhostTextTokens.MarkSize + GhostTextTokens.ChipGap;

        switch (state)
        {
            case GhostTextChipState.Thinking:
            {
                Color shimmerColor;
                if (level == ArcMotionLevel.Off)
                {
                    shimmerColor = tokens.TextSecondary;
                }
                else
                {
                    double wave = 0.5 + 0.5 * Math.Sin(_shimmerPhase * Math.PI * 2.0);
                    shimmerColor = Oklch.MixOklab(tokens.TextMuted, tokens.Foreground, level == ArcMotionLevel.Full ? wave : 0.35 + 0.35 * wave);
                }
                DrawLabel(dc, engine, _labels.Thinking, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal,
                    ArcSpecialAiParts.WithAlpha(shimmerColor, shimmerColor.A * alpha));
                break;
            }

            case GhostTextChipState.Ready:
                if (_isTouch)
                {
                    DrawLabel(dc, engine, _labels.TapToAccept, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal,
                        ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
                }
                else
                {
                    float keyW = MeasureKeyWidth(engine, _labels.TabKey);
                    GhostTextHintsEngine.PaintKeyCap(dc, engine, _labels.TabKey, x, cy, keyW, _tabStrikeRemaining > 0.001, alpha, tokens);
                    x += keyW + GhostTextTokens.ChipGap;
                    DrawLabel(dc, engine, _labels.ToAccept, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal,
                        ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
                }
                break;

            case GhostTextChipState.Accepted:
            {
                Color ok = ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * alpha);
                icons.Draw(dc, ArcIcons.Check, new Rect(x, cy - GhostTextTokens.MarkSize * 0.5f, GhostTextTokens.MarkSize, GhostTextTokens.MarkSize), ok);
                x += GhostTextTokens.MarkSize + GhostTextTokens.ChipGap;
                DrawLabel(dc, engine, _labels.Accepted, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal,
                    ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
                break;
            }

            case GhostTextChipState.Error:
            {
                Color err = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * alpha);
                icons.Draw(dc, ArcIcons.CircleAlert, new Rect(x, cy - GhostTextTokens.MarkSize * 0.5f, GhostTextTokens.MarkSize, GhostTextTokens.MarkSize), err);
                x += GhostTextTokens.MarkSize + GhostTextTokens.ChipGap;
                float noW = DrawLabel(dc, engine, _labels.NoSuggestion, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal,
                    ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
                x += noW + GhostTextTokens.ChipGap;
                DrawLabel(dc, engine, _labels.Retry, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Medium,
                    ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha));
                break;
            }

            default:
                DrawLabel(dc, engine, _modelName, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal,
                    ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha));
                break;
        }
    }

    private readonly record struct LabelCacheKey(string Text, int SizeTenths, FontWeight Weight);
    private static readonly object s_labelCacheLock = new();
    private static TextEngine? s_labelCacheEngine;
    private static readonly Dictionary<LabelCacheKey, TextLayout> s_labelCache = new(32);

    private static TextLayout GetCachedLabelLayout(TextEngine engine, string text, float fontSize, FontWeight weight)
    {
        int sizeTenths = (int)MathF.Round(fontSize * 10f);
        var key = new LabelCacheKey(text, sizeTenths, weight);
        lock (s_labelCacheLock)
        {
            if (!ReferenceEquals(s_labelCacheEngine, engine))
            {
                s_labelCacheEngine = engine;
                s_labelCache.Clear();
            }
            if (s_labelCache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var layout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        }, float.PositiveInfinity);

        lock (s_labelCacheLock)
        {
            if (ReferenceEquals(s_labelCacheEngine, engine))
            {
                if (s_labelCache.Count >= 128) s_labelCache.Clear();
                s_labelCache[key] = layout;
            }
        }
        return layout;
    }

    internal static float MeasureKeyWidth(TextEngine engine, string text)
    {
        float tw = MeasureLabel(engine, text, GhostTextTokens.KeyFontSize, FontWeight.Medium);
        return MathF.Max(GhostTextTokens.KeyHeight, MathF.Ceiling(tw + GhostTextTokens.KeyPadX * 2f));
    }

    internal static float MeasureLabel(TextEngine engine, string text, float fontSize, FontWeight weight)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        return MathF.Ceiling(GetCachedLabelLayout(engine, text, fontSize, weight).Width);
    }

    internal static float DrawLabel(DrawingContext dc, TextEngine engine, string text, float x, float centerY, float fontSize, FontWeight weight, Color color)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        var layout = GetCachedLabelLayout(engine, text, fontSize, weight);
        float y = centerY - layout.Height * 0.5f;
        layout.Paint(dc, new Point(x, y), new Paint(color));
        return MathF.Ceiling(layout.Width);
    }
}

/// <summary>
/// Retained keycap hints strip (<c>⌘ → word</c> / <c>Ctrl → word</c>, <c>Esc dismiss</c>, and optional <c>Alt+] 1/3</c>)
/// with 160 ms keycap strike animations (scale 0.92 + darken) and hit-testable regions.
/// </summary>
internal sealed class GhostTextHintsEngine
{
    private double _wordStrikeRemaining;
    private double _escStrikeRemaining;
    private double _nextStrikeRemaining;

    private GhostTextLabels _labels = GhostTextLabels.Default;
    private int _candidateIndex;
    private int _candidateCount;

    public Rect WordHitRect { get; private set; }
    public Rect EscHitRect { get; private set; }
    public Rect NextHitRect { get; private set; }

    public bool IsWordStruck => _wordStrikeRemaining > 0.001;
    public bool IsEscapeStruck => _escStrikeRemaining > 0.001;
    public bool IsNextStruck => _nextStrikeRemaining > 0.001;

    public void Configure(GhostTextLabels labels, int candidateIndex, int candidateCount)
    {
        _labels = labels;
        _candidateIndex = candidateIndex;
        _candidateCount = candidateCount;
    }

    public void StrikeWord(ArcMotionLevel level)
        => _wordStrikeRemaining = level == ArcMotionLevel.Full ? GhostTextTokens.KeyPressSec : 0.0;

    public void StrikeEscape(ArcMotionLevel level)
        => _escStrikeRemaining = level == ArcMotionLevel.Full ? GhostTextTokens.KeyPressSec : 0.0;

    public void StrikeNext(ArcMotionLevel level)
        => _nextStrikeRemaining = level == ArcMotionLevel.Full ? GhostTextTokens.KeyPressSec : 0.0;

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && (_wordStrikeRemaining > 0.001 || _escStrikeRemaining > 0.001 || _nextStrikeRemaining > 0.001);

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            bool changed = _wordStrikeRemaining > 0.0 || _escStrikeRemaining > 0.0 || _nextStrikeRemaining > 0.0;
            _wordStrikeRemaining = 0.0;
            _escStrikeRemaining = 0.0;
            _nextStrikeRemaining = 0.0;
            return changed;
        }
        bool dirty = false;
        dt = Math.Max(0.0, dt);
        if (_wordStrikeRemaining > 0.0) { _wordStrikeRemaining = Math.Max(0.0, _wordStrikeRemaining - dt); dirty = true; }
        if (_escStrikeRemaining > 0.0) { _escStrikeRemaining = Math.Max(0.0, _escStrikeRemaining - dt); dirty = true; }
        if (_nextStrikeRemaining > 0.0) { _nextStrikeRemaining = Math.Max(0.0, _nextStrikeRemaining - dt); dirty = true; }
        return dirty;
    }

    public Size Measure(TextEngine engine)
    {
        string wordKeyText = (OperatingSystem.IsMacOS() ? _labels.MacWordModifier : _labels.WordModifier) + " →";
        float w = GhostTextChipEngine.MeasureKeyWidth(engine, wordKeyText)
            + GhostTextTokens.ChipGap
            + GhostTextChipEngine.MeasureLabel(engine, _labels.WordHint, GhostTextTokens.ChipFontSize, FontWeight.Normal);

        if (_candidateCount > 1)
        {
            string nextHint = FormattableString.Invariant($"{_candidateIndex + 1}/{_candidateCount}");
            w += GhostTextTokens.HintGap
                + GhostTextChipEngine.MeasureKeyWidth(engine, _labels.NextKey)
                + GhostTextTokens.ChipGap
                + GhostTextChipEngine.MeasureLabel(engine, nextHint, GhostTextTokens.ChipFontSize, FontWeight.Normal);
        }

        w += GhostTextTokens.HintGap
            + GhostTextChipEngine.MeasureKeyWidth(engine, _labels.EscapeKey)
            + GhostTextTokens.ChipGap
            + GhostTextChipEngine.MeasureLabel(engine, _labels.DismissHint, GhostTextTokens.ChipFontSize, FontWeight.Normal);

        return new Size(MathF.Ceiling(w), GhostTextTokens.ChipHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float x = 0f;
        float cy = bounds.Height * 0.5f;

        // 1. Word hint (⌘ → word / Ctrl → word)
        string wordKeyText = (OperatingSystem.IsMacOS() ? _labels.MacWordModifier : _labels.WordModifier) + " →";
        float wordKeyW = GhostTextChipEngine.MeasureKeyWidth(engine, wordKeyText);
        float wordStart = x;
        PaintKeyCap(dc, engine, wordKeyText, x, cy, wordKeyW, IsWordStruck, 1f, tokens);
        x += wordKeyW + GhostTextTokens.ChipGap;
        x += GhostTextChipEngine.DrawLabel(dc, engine, _labels.WordHint, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal, tokens.TextMuted);
        WordHitRect = new Rect(wordStart, 0f, x - wordStart, bounds.Height);

        // 2. Optional Alt+] candidate cycling hint
        if (_candidateCount > 1)
        {
            x += GhostTextTokens.HintGap;
            float nextStart = x;
            float nextKeyW = GhostTextChipEngine.MeasureKeyWidth(engine, _labels.NextKey);
            PaintKeyCap(dc, engine, _labels.NextKey, x, cy, nextKeyW, IsNextStruck, 1f, tokens);
            x += nextKeyW + GhostTextTokens.ChipGap;
            string nextHint = FormattableString.Invariant($"{_candidateIndex + 1}/{_candidateCount}");
            x += GhostTextChipEngine.DrawLabel(dc, engine, nextHint, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal, tokens.TextMuted);
            NextHitRect = new Rect(nextStart, 0f, x - nextStart, bounds.Height);
        }
        else
        {
            NextHitRect = Rect.Empty;
        }

        // 3. Escape hint (Esc dismiss)
        x += GhostTextTokens.HintGap;
        float escStart = x;
        float escKeyW = GhostTextChipEngine.MeasureKeyWidth(engine, _labels.EscapeKey);
        PaintKeyCap(dc, engine, _labels.EscapeKey, x, cy, escKeyW, IsEscapeStruck, 1f, tokens);
        x += escKeyW + GhostTextTokens.ChipGap;
        x += GhostTextChipEngine.DrawLabel(dc, engine, _labels.DismissHint, x, cy, GhostTextTokens.ChipFontSize, FontWeight.Normal, tokens.TextMuted);
        EscHitRect = new Rect(escStart, 0f, x - escStart, bounds.Height);
    }

    private static readonly Stroke s_keyCapStroke = new(1f);

    internal static void PaintKeyCap(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float x,
        float centerY,
        float width,
        bool struck,
        float alpha,
        ArcDesignTokens tokens)
    {
        float h = GhostTextTokens.KeyHeight;
        float y = centerY - h * 0.5f;

        dc.Save();
        if (struck)
        {
            float cx = x + width * 0.5f;
            float cy = centerY;
            dc.Transform(Matrix3x2.CreateScale(0.92f, 0.92f, new Vector2(cx, cy)));
        }

        Color bg = struck ? tokens.BorderSubtle : tokens.Surface;
        Color border = tokens.Border;
        Color fg = tokens.TextSecondary;

        var rect = new Rect(x, y, width, h);
        var rr = new RoundRect(rect, GhostTextTokens.KeyRadius);
        dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(bg, bg.A * alpha));
        dc.StrokePath(
            VectorPath.FromRoundRect(new RoundRect(new Rect(x + 0.5f, y + 0.5f, width - 1f, h - 1f), GhostTextTokens.KeyRadius)),
            ArcSpecialAiParts.WithAlpha(border, border.A * alpha),
            s_keyCapStroke);

        if (text == "⌘ →")
        {
            var options = new SvgRenderOptions { CurrentColor = ArcSpecialAiParts.WithAlpha(fg, fg.A * alpha) };
            float mid = x + width * .5f;
            ArcIcons.Command.Draw(dc, new Rect(mid - 11.5f, centerY - 5f, 10, 10), options);
            ArcIcons.ArrowRight.Draw(dc, new Rect(mid + .5f, centerY - 5.5f, 11, 11), options);
            dc.Restore();
            return;
        }

        float tw = GhostTextChipEngine.MeasureLabel(engine, text, GhostTextTokens.KeyFontSize, FontWeight.Medium);
        float tx = x + (width - tw) * 0.5f;
        GhostTextChipEngine.DrawLabel(dc, engine, text, tx, centerY, GhostTextTokens.KeyFontSize, FontWeight.Medium,
            ArcSpecialAiParts.WithAlpha(fg, fg.A * alpha));

        dc.Restore();
    }
}
