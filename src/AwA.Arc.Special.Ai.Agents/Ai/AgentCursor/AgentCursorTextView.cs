using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using GfxPaint = AwAUI.Graphics.Paint;

namespace AwA.Arc.Special.Ai;

/// <summary>A single tinted range inside an <see cref="AgentCursorBlockView"/>.</summary>
internal sealed class AgentCursorTintRange
{
    public int Start { get; set; }
    public int Length { get; set; }

    public AgentCursorTintRange(int start, int length)
    {
        Start = start;
        Length = length;
    }
}

/// <summary>One fading streamed chunk inside an <see cref="AgentCursorBlockView"/>.</summary>
internal struct AgentCursorChunkFade
{
    public int Start;
    public int End;
    public double Elapsed;

    public readonly double Progress => Math.Clamp(Elapsed / AgentCursorTokens.ChunkFadeSeconds, 0.0, 1.0);
}

/// <summary>
/// Retained single-block text view for <see cref="AgentCursor"/> (1:1 port of <c>TKCode.Arc.AgentCursorTextView</c>
/// + <c>AiHeightBox</c>): caches <see cref="TextLayout"/> per (text, width), draws per-line rounded selection and
/// change tints, quadratic-bezier wavy typo underline, whole-text fade (110ms rewrite out / 160ms insert in),
/// per-chunk 140ms glyph fades via zero-relayout segment painting, and bounce-free 0.24s height spring.
/// </summary>
internal sealed class AgentCursorBlockView
{
    private readonly List<AgentCursorTintRange> _tints = new(4);
    private readonly List<AgentCursorChunkFade> _chunks = new(8);
    private readonly List<Rect> _scratchRects = new(8);

    private string _text = string.Empty;
    private TextLayout? _layout;
    private TextEngine? _layoutEngine;
    private float _layoutWidth = float.NaN;
    private bool _layoutDirty = true;

    private (int Start, int Length) _selection;
    private (int Start, int Length) _flag;

    private AgentCursorTween _textFade = new(1.0);
    private AgentCursorTween _tintFade = new(1.0);
    private AgentCursorTween _flagFade = new(0.0);
    private bool _clearingTints;

    private AgentCursorSpring _heightSpring;
    private bool _heightInitialized;
    private bool _isExpanded = true;
    private bool _isHeld;
    private bool _isClosing;
    private float _heldHeight;
    private float _measuredHeight;

    private VectorPath? _wavePath;
    private float _waveWidth = float.NaN;

    // Reusable buffers for segment-split chunk fade painting (zero steady-state allocs)
    private int[]? _segBreaks;
    private int[]? _segLabels;
    private float[]? _segAlphas;
    private int _segKeyCount;
    private int _segFirstBreak;
    private int _segLastBreak;

    public AgentCursorBlockView(AgentCursorBlockKind kind, bool isMeta = false)
    {
        Kind = kind;
        IsMeta = isMeta;
    }

    public AgentCursorBlockKind Kind { get; }
    public bool IsMeta { get; }
    internal bool LaunchBrief { get; init; }

    public string Text
    {
        get => _text;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_text, next, StringComparison.Ordinal))
            {
                return;
            }
            _text = next;
            _layoutDirty = true;
            _wavePath = null;
            _segBreaks = null;
        }
    }

    /// <summary>Current vertical top of this block (content coordinates inside the document surface).</summary>
    public float Top { get; internal set; }

    /// <summary>Current animated height of this block (excluding top margin).</summary>
    public float CurrentHeight => _heightInitialized ? (float)Math.Max(0.0, _heightSpring.Value) : _measuredHeight;

    /// <summary>Measured natural height of this block's text.</summary>
    public float NaturalHeight => _measuredHeight;

    /// <summary>Whether the block is expanded (false starts at 0 height for insert grow-in or undo shrink-out).</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set => _isExpanded = value;
    }

    /// <summary>While held (rewrite clearing and streaming), the height never shrinks.</summary>
    public bool IsHeld
    {
        get => _isHeld;
        set
        {
            if (_isHeld == value) return;
            _isHeld = value;
            if (value)
            {
                _heldHeight = MathF.Max(CurrentHeight, _measuredHeight);
            }
            else
            {
                _heldHeight = 0f;
            }
        }
    }

    /// <summary>True when an inserted block was undone and is shrinking down to 0 before removal.</summary>
    public bool IsClosing
    {
        get => _isClosing;
        set
        {
            _isClosing = value;
            if (value)
            {
                _isExpanded = false;
            }
        }
    }

    public bool IsClosed => _isClosing && !_heightSpring.IsAnimating && CurrentHeight <= 0.5f;

    public (int Start, int Length) SelectionRange => _selection;

    public IReadOnlyList<(int Start, int Length)> TintRanges
    {
        get
        {
            if (_tints.Count == 0) return [];
            var result = new (int Start, int Length)[_tints.Count];
            for (int i = 0; i < _tints.Count; i++)
            {
                result[i] = (_tints[i].Start, _tints[i].Length);
            }
            return result;
        }
    }

    public (int Start, int Length) FlagRange => _flag;

    public double TextOpacity => _textFade.Value;

    public int FadingChunks => _chunks.Count;

    public float MarginTop => IsMeta
        ? AgentCursorTokens.MetaMarginTop
        : Kind switch
        {
            AgentCursorBlockKind.Title => AgentCursorTokens.TitleMarginTop,
            AgentCursorBlockKind.Heading => LaunchBrief ? 24f : AgentCursorTokens.HeadingMarginTop,
            _ => AgentCursorTokens.ParagraphMarginTop,
        };

    public float MarginBottom => IsMeta && !LaunchBrief ? AgentCursorTokens.MetaMarginBottom : 0f;

    public float FontSize => IsMeta
        ? AgentCursorTokens.MetaFontSize
        : Kind switch
        {
            AgentCursorBlockKind.Title => LaunchBrief ? 15f : AgentCursorTokens.TitleFontSize,
            AgentCursorBlockKind.Heading => LaunchBrief ? 13f : AgentCursorTokens.HeadingFontSize,
            _ => LaunchBrief ? 13f : AgentCursorTokens.ParagraphFontSize,
        };

    public float LineHeight => IsMeta
        ? LaunchBrief ? 20f : AgentCursorTokens.MetaLineHeight
        : Kind switch
        {
            AgentCursorBlockKind.Title => LaunchBrief ? 17f : AgentCursorTokens.TitleLineHeight,
            AgentCursorBlockKind.Heading => LaunchBrief ? 14f : AgentCursorTokens.HeadingLineHeight,
            _ => LaunchBrief ? 19f : AgentCursorTokens.ParagraphLineHeight,
        };

    public FontWeight FontWeight => IsMeta
        ? FontWeight.Normal
        : Kind switch
        {
            AgentCursorBlockKind.Title => FontWeight.Medium,
            AgentCursorBlockKind.Heading => FontWeight.Medium,
            _ => FontWeight.Normal,
        };

    public bool IsAnimating =>
        _textFade.IsAnimating
        || _tintFade.IsAnimating
        || _flagFade.IsAnimating
        || _chunks.Count > 0
        || _heightSpring.IsAnimating;

    public void SetSelection(int start, int length)
    {
        length = Math.Max(0, length);
        start = Math.Clamp(start, 0, _text.Length);
        if (start + length > _text.Length)
        {
            length = Math.Max(0, _text.Length - start);
        }
        _selection = (start, length);
    }

    public void TintAll()
    {
        if (_tints.Count == 1 && _tints[0].Start == 0 && _tints[0].Length >= _text.Length && !_clearingTints)
        {
            return;
        }
        _tints.Clear();
        _tints.Add(new AgentCursorTintRange(0, int.MaxValue / 2));
        _clearingTints = false;
        _tintFade.Jump(1.0);
    }

    public void Replace(int start, int length, string replacement, bool animateChunk)
    {
        if (start < 0 || start + length > _text.Length)
        {
            return;
        }
        int delta = replacement.Length - length;
        for (int i = 0; i < _tints.Count; i++)
        {
            var tint = _tints[i];
            if (tint.Start >= start + length)
            {
                tint.Start += delta;
            }
            else if (tint.Start + tint.Length > start)
            {
                tint.Length = Math.Max(0, tint.Length + delta);
            }
        }
        Text = string.Concat(_text.AsSpan(0, start), replacement, _text.AsSpan(start + length));
        bool covered = false;
        for (int i = 0; i < _tints.Count; i++)
        {
            var t = _tints[i];
            if (t.Start <= start && t.Start + t.Length >= start + replacement.Length)
            {
                covered = true;
                break;
            }
        }
        if (!covered && replacement.Length > 0)
        {
            _tints.Add(new AgentCursorTintRange(start, replacement.Length));
        }
        _clearingTints = false;
        _tintFade.Jump(1.0);
        if (animateChunk)
        {
            AddChunk(start, replacement.Length, animate: true);
        }
    }

    public void ClearTints(bool fade, ArcMotionLevel motion)
    {
        if (_tints.Count == 0)
        {
            return;
        }
        if (!fade || motion == ArcMotionLevel.Off)
        {
            _tints.Clear();
            _clearingTints = false;
            _tintFade.Jump(1.0);
            return;
        }
        _clearingTints = true;
        _tintFade.AnimateTo(0.0, AgentCursorTokens.TintFadeOutSeconds, AgentCursorEase.Standard, animate: true);
    }

    public void SetFlag(int start, int length, ArcMotionLevel motion)
    {
        _flag = (start, Math.Max(0, length));
        _wavePath = null;
        _flagFade.Jump(0.0);
        _flagFade.AnimateTo(1.0, AgentCursorTokens.FlagFadeInSeconds, AgentCursorEase.Standard, motion != ArcMotionLevel.Off);
    }

    public void ClearFlag()
    {
        _flag = default;
        _wavePath = null;
        _flagFade.Jump(0.0);
    }

    public void FadeText(double opacity, double durationSeconds, bool fullMotion)
    {
        _textFade.AnimateTo(opacity, durationSeconds, AgentCursorEase.Standard, fullMotion);
    }

    public void JumpTextOpacity(double opacity)
    {
        _textFade.Jump(opacity);
    }

    public void AddChunk(int start, int length, bool animate)
    {
        if (!animate || length <= 0)
        {
            return;
        }
        _chunks.Add(new AgentCursorChunkFade
        {
            Start = start,
            End = start + length,
            Elapsed = 0.0,
        });
    }

    public void FinishFades()
    {
        _chunks.Clear();
        _textFade.Jump(1.0);
    }

    public void JumpHeight(float height)
    {
        _heightInitialized = true;
        _heightSpring.Jump(MathF.Max(0f, height));
    }

    public TextLayout? EnsureLayout(TextEngine? engine, float width)
    {
        if (engine is null)
        {
            return _layout;
        }
        float w = float.IsFinite(width) && width > 8f ? MathF.Floor(width) : float.PositiveInfinity;
        if (_layout is not null
            && !_layoutDirty
            && ReferenceEquals(_layoutEngine, engine)
            && (float.IsPositiveInfinity(w) ? float.IsPositiveInfinity(_layoutWidth) : MathF.Abs(_layoutWidth - w) <= 0.75f))
        {
            return _layout;
        }

        var style = new TextStyle
        {
            FontFamilies = Kind == AgentCursorBlockKind.Title ? AgentCursorTokens.DisplayFonts : AgentCursorTokens.UiFonts,
            FontSize = FontSize,
            LetterSpacing = LaunchBrief && !IsMeta && Kind == AgentCursorBlockKind.Paragraph ? .13f : 0f,
            FontWeight = FontWeight,
            Color = Color.Black,
            LineHeight = new LineHeight(new PixelLineHeight(LineHeight)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 0,
        };
        _layout = engine.CreateLayout(_text, para, w);
        _layoutEngine = engine;
        _layoutWidth = w;
        _layoutDirty = false;
        _wavePath = null;
        _segBreaks = null;
        _measuredHeight = _text.Length == 0 ? LineHeight : MathF.Max(LineHeight, _layout.Height);
        return _layout;
    }

    public int LineCount(TextEngine? engine, float width)
    {
        var layout = EnsureLayout(engine, width);
        if (layout is null) return Math.Max(1, _text.Length > 0 ? 1 : 0);
        return Math.Max(1, layout.LineCount);
    }

    public int LineEnd(int line, TextEngine? engine, float width)
    {
        var layout = EnsureLayout(engine, width);
        if (layout is null || layout.LineCount == 0)
        {
            return _text.Length;
        }
        int clampedLine = Math.Clamp(line, 0, layout.LineCount - 1);
        var metrics = layout.GetLine(clampedLine);
        int end = Math.Clamp(metrics.EndOffset, 0, _text.Length);
        while (end > metrics.StartOffset && end > 0 && char.IsWhiteSpace(_text[end - 1]))
        {
            end--;
        }
        return end;
    }

    public Point CaretPoint(int index, TextEngine? engine, float width)
    {
        var rect = CaretRect(index, engine, width);
        return new Point(rect.X, rect.Y + rect.Height * 0.55f);
    }

    public Rect CaretRect(int index, TextEngine? engine, float width)
    {
        var layout = EnsureLayout(engine, width);
        if (layout is null)
        {
            float approxX = MathF.Min(width, Math.Clamp(index, 0, _text.Length) * (FontSize * 0.52f));
            return new Rect(approxX, 0f, 0f, LineHeight);
        }
        var rect = layout.GetCaretRect(new TextPosition(Math.Clamp(index, 0, _text.Length)));
        float h = rect.Height > 1f ? rect.Height : LineHeight;
        return new Rect(rect.X, rect.Y, 0f, h);
    }

    public int IndexAt(Point local, TextEngine? engine, float width)
    {
        var layout = EnsureLayout(engine, width);
        if (layout is null)
        {
            return Math.Clamp((int)MathF.Round(local.X / MathF.Max(4f, FontSize * 0.52f)), 0, _text.Length);
        }
        return Math.Clamp(layout.HitTest(local).Offset, 0, _text.Length);
    }

    /// <summary>Updates height spring, text/tint/flag tweens, and per-chunk fades. Returns true if anything changed.</summary>
    public bool Step(double dt, TextEngine? engine, float width, ArcMotionLevel motion)
    {
        bool dirty = false;
        EnsureLayout(engine, width);

        float targetHeight = !_isExpanded
            ? 0f
            : _isHeld
                ? MathF.Max(_heldHeight, _measuredHeight)
                : _measuredHeight;

        if (!_heightInitialized)
        {
            _heightInitialized = true;
            _heightSpring.Jump(_isExpanded ? targetHeight : 0f);
        }
        else if (Math.Abs(_heightSpring.Target - targetHeight) > 0.25)
        {
            _heightSpring.AnimateTo(targetHeight, AgentCursorTokens.HeightSpring, motion == ArcMotionLevel.Full, restDelta: 0.25);
        }

        if (_heightSpring.Step(dt, restDelta: 0.25, restVelocity: 0.5))
        {
            dirty = true;
        }
        if (_textFade.Step(dt))
        {
            dirty = true;
        }
        if (_tintFade.Step(dt))
        {
            dirty = true;
            if (_clearingTints && !_tintFade.IsAnimating && _tintFade.Value <= 0.001)
            {
                _tints.Clear();
                _clearingTints = false;
                _tintFade.Jump(1.0);
            }
        }
        if (_flagFade.Step(dt))
        {
            dirty = true;
        }
        if (_chunks.Count > 0)
        {
            dirty = true;
            for (int i = _chunks.Count - 1; i >= 0; i--)
            {
                var c = _chunks[i];
                c.Elapsed += Math.Max(0.0, dt);
                if (c.Elapsed >= AgentCursorTokens.ChunkFadeSeconds)
                {
                    _chunks.RemoveAt(i);
                }
                else
                {
                    _chunks[i] = c;
                }
            }
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, float x, float y, float width, Color agentColor, in AgentCursorPalette palette)
    {
        var layout = EnsureLayout(engine, width);
        if (layout is null) return;

        float curHeight = CurrentHeight;
        if (curHeight <= 0.25f) return;

        bool clipHeight = _heightSpring.IsAnimating || curHeight < _measuredHeight - 0.5f;
        if (clipHeight)
        {
            dc.Save();
            dc.ClipRect(new Rect(x - 6f, y - 4f, width + 12f, curHeight + 8f));
        }

        var origin = new Point(x, y);

        // 1. Change tints (rounded per-line rects, outset by (2, 1))
        float tintStrength = (float)Math.Clamp(_tintFade.Value, 0.0, 1.0);
        if (_tints.Count > 0 && tintStrength > 0.004f && _text.Length > 0)
        {
            Color tintFill = ArcSpecialAiParts.WithAlpha(agentColor, AgentCursorTokens.TintOpacity * tintStrength);
            for (int i = 0; i < _tints.Count; i++)
            {
                var t = _tints[i];
                int start = Math.Clamp(t.Start, 0, _text.Length);
                int end = Math.Clamp(t.Start + t.Length, start, _text.Length);
                if (end <= start) continue;
                _scratchRects.Clear();
                layout.GetSelectionRects(new TextRange(start, end), _scratchRects);
                for (int r = 0; r < _scratchRects.Count; r++)
                {
                    var rc = _scratchRects[r];
                    var padded = new Rect(
                        x + rc.X - AgentCursorTokens.TintOutsetX,
                        y + rc.Y - AgentCursorTokens.TintOutsetY,
                        rc.Width + AgentCursorTokens.TintOutsetX * 2f,
                        rc.Height + AgentCursorTokens.TintOutsetY * 2f);
                    dc.FillRoundRect(new RoundRect(padded, AgentCursorTokens.TintCornerRadius), tintFill);
                }
            }
        }

        // 2. Selection highlight (rounded per-line rects, outset horizontally by 2px)
        if (_selection.Length > 0 && _text.Length > 0)
        {
            int start = Math.Clamp(_selection.Start, 0, _text.Length);
            int end = Math.Clamp(_selection.Start + _selection.Length, start, _text.Length);
            if (end > start)
            {
                Color selFill = ArcSpecialAiParts.WithAlpha(agentColor, AgentCursorTokens.SelectionOpacity);
                _scratchRects.Clear();
                layout.GetSelectionRects(new TextRange(start, end), _scratchRects);
                for (int r = 0; r < _scratchRects.Count; r++)
                {
                    var rc = _scratchRects[r];
                    var padded = new Rect(
                        x + rc.X - AgentCursorTokens.TintOutsetX,
                        y + rc.Y,
                        rc.Width + AgentCursorTokens.TintOutsetX * 2f,
                        rc.Height);
                    dc.FillRoundRect(new RoundRect(padded, AgentCursorTokens.TintCornerRadius), selFill);
                }
            }
        }

        // 3. Text glyphs (whole-text opacity + per-chunk 140ms fades with ZERO re-layout)
        float textAlpha = (float)Math.Clamp(_textFade.Value, 0.0, 1.0);
        if (textAlpha > 0.004f && _text.Length > 0)
        {
            Color baseColor = IsMeta
                ? palette.TextMuted
                : LaunchBrief || Kind is AgentCursorBlockKind.Title or AgentCursorBlockKind.Heading
                    ? palette.Foreground
                    : palette.TextSecondary;

            if (_chunks.Count == 0)
            {
                layout.Paint(dc, origin, new GfxPaint(ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * textAlpha)));
            }
            else
            {
                PaintWithChunkFades(dc, layout, origin, baseColor, textAlpha);
            }
        }

        // 4. Wavy typo underline flag (Danger color)
        float flagAlpha = (float)Math.Clamp(_flagFade.Value, 0.0, 1.0);
        if (_flag.Length > 0 && flagAlpha > 0.004f && _text.Length > 0)
        {
            DrawWavyFlag(dc, layout, x, y, width, ArcSpecialAiParts.WithAlpha(palette.Danger, palette.Danger.A * flagAlpha));
        }

        if (clipHeight)
        {
            dc.Restore();
        }
    }

    private void PaintWithChunkFades(DrawingContext dc, TextLayout layout, Point origin, Color baseColor, float textAlpha)
    {
        int len = _text.Length;
        // Collect unique sorted breakpoints in (0, len)
        Span<int> stackBreaks = stackalloc int[64];
        int breakCount = 0;
        for (int i = 0; i < _chunks.Count; i++)
        {
            int s = Math.Clamp(_chunks[i].Start, 0, len);
            int e = Math.Clamp(_chunks[i].End, 0, len);
            if (s > 0 && s < len) InsertSortedUnique(stackBreaks, ref breakCount, s);
            if (e > 0 && e < len) InsertSortedUnique(stackBreaks, ref breakCount, e);
        }

        if (breakCount == 0)
        {
            // Whole text is covered by chunk(s)
            float alpha = ComputeChunkAlphaAt(0) * textAlpha;
            if (alpha > 0.004f)
            {
                layout.Paint(dc, origin, new GfxPaint(ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * alpha)));
            }
            return;
        }

        // Reuse break array if breakpoints are unchanged (so TextLayout caches its SegmentPaintData!)
        bool sameBreaks = _segBreaks is not null
            && _segBreaks.Length == breakCount
            && _segKeyCount == breakCount
            && _segFirstBreak == stackBreaks[0]
            && _segLastBreak == stackBreaks[breakCount - 1];
        if (sameBreaks)
        {
            for (int i = 0; i < breakCount; i++)
            {
                if (_segBreaks![i] != stackBreaks[i])
                {
                    sameBreaks = false;
                    break;
                }
            }
        }

        if (!sameBreaks)
        {
            _segBreaks = new int[breakCount];
            for (int i = 0; i < breakCount; i++) _segBreaks[i] = stackBreaks[i];
            _segLabels = new int[breakCount + 1];
            for (int i = 0; i <= breakCount; i++) _segLabels[i] = i;
            _segAlphas = new float[breakCount + 1];
            _segKeyCount = breakCount;
            _segFirstBreak = stackBreaks[0];
            _segLastBreak = stackBreaks[breakCount - 1];
        }

        int segCount = breakCount + 1;
        var breaks = _segBreaks!;
        var labels = _segLabels!;
        var alphas = _segAlphas!;

        for (int seg = 0; seg < segCount; seg++)
        {
            int segStart = seg == 0 ? 0 : breaks[seg - 1];
            alphas[seg] = ComputeChunkAlphaAt(segStart) * textAlpha;
        }

        for (int seg = 0; seg < segCount; seg++)
        {
            float a = alphas[seg];
            if (a <= 0.004f) continue;
            layout.Paint(dc, origin, breaks, labels, seg, new GfxPaint(ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * a)));
        }
    }

    private float ComputeChunkAlphaAt(int offset)
    {
        float minAlpha = 1f;
        for (int i = 0; i < _chunks.Count; i++)
        {
            var c = _chunks[i];
            if (offset >= c.Start && offset < c.End)
            {
                float a = (float)AgentCursorTokens.StandardEase(c.Progress);
                if (a < minAlpha) minAlpha = a;
            }
        }
        return minAlpha;
    }

    private static void InsertSortedUnique(Span<int> buf, ref int count, int value)
    {
        if (count >= buf.Length) return;
        int pos = 0;
        while (pos < count && buf[pos] < value) pos++;
        if (pos < count && buf[pos] == value) return;
        for (int i = count; i > pos; i--) buf[i] = buf[i - 1];
        buf[pos] = value;
        count++;
    }

    private void DrawWavyFlag(DrawingContext dc, TextLayout layout, float x, float y, float width, Color color)
    {
        if (_wavePath is null || MathF.Abs(_waveWidth - width) > 0.75f)
        {
            _waveWidth = width;
            int start = Math.Clamp(_flag.Start, 0, _text.Length);
            int end = Math.Clamp(_flag.Start + _flag.Length, start, _text.Length);
            _scratchRects.Clear();
            if (end > start)
            {
                layout.GetSelectionRects(new TextRange(start, end), _scratchRects);
            }
            var pb = new PathBuilder();
            float amp = AgentCursorTokens.FlagAmplitude;
            float half = MathF.Max(1f, AgentCursorTokens.FlagWavelength * 0.5f);
            for (int i = 0; i < _scratchRects.Count; i++)
            {
                var rc = _scratchRects[i];
                float wy = rc.Bottom + amp;
                float wx = rc.Left;
                pb.MoveTo(wx, wy);
                bool up = true;
                while (wx < rc.Right)
                {
                    float next = MathF.Min(rc.Right, wx + half);
                    pb.QuadTo(new Point((wx + next) * 0.5f, wy + (up ? -amp * 2f : amp * 2f)), new Point(next, wy));
                    up = !up;
                    wx = next;
                }
            }
            _wavePath = pb.ToPath();
        }

        dc.Save();
        dc.Translate(x, y);
        dc.StrokePath(_wavePath, color, new Stroke(AgentCursorTokens.FlagStrokeWidth, StrokeCap.Round, StrokeJoin.Round));
        dc.Restore();
    }
}

/// <summary>One live block on screen: its text now, its original text at run start, and its retained view.</summary>
internal sealed class AgentCursorLiveBlock
{
    public required string Id { get; init; }
    public required AgentCursorBlockKind Kind { get; init; }
    public required string Text { get; set; }

    /// <summary>The text when the run started (or when changes were last accepted); null for a block the agent added.</summary>
    public string? Original { get; set; }

    public required AgentCursorBlockView View { get; init; }

    public bool Inserted => Original is null;
    public bool Changed => Original is null || !string.Equals(Original, Text, StringComparison.Ordinal);

    public AgentCursorBlock ToBlock() => new(Id, Kind, Text);
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine rendering the entire editable <see cref="AgentCursor"/> document:
/// Title, Meta, Headings, Paragraphs, animated height springs (including smoothly shrinking undone blocks),
/// selection highlights, change tints, wavy typo flags, per-chunk fades, and blinking live caret.
/// Zero DOM rebuilds per frame and zero DOM rebuilds on text/block mutations.
/// </summary>
internal sealed class AgentCursorDocumentEngine
{
    private readonly List<AgentCursorLiveBlock> _blocks = new(8);
    private readonly List<AgentCursorBlockView> _closingViews = new(4);
    private readonly List<(int Index, AgentCursorBlockView View)> _closingAnchors = new(4);
    private AgentCursorBlockView? _metaView;

    private TextEngine? _lastTextEngine;
    private float _lastSurfaceWidth = 600f;
    private float _lastContentWidth = 536f;
    private float _lastMeasuredHeight = 220f;
    private bool _compact;

    // Live caret state (agent streaming caret OR interactive Take-over user caret)
    private AgentCursorLiveBlock? _caretBlock;
    private int _caretIndex;
    private bool _caretVisible;
    private bool _caretIsUser;
    private double _caretBlinkPhase;

    public IReadOnlyList<AgentCursorLiveBlock> Blocks => _blocks;
    public AgentCursorBlockView? MetaView => _metaView;
    public float LastMeasuredHeight => _lastMeasuredHeight;
    public float ContentWidth => _lastContentWidth;
    public bool IsCompact => _compact;
    public TextEngine? TextEngine => _lastTextEngine;

    public AgentCursorLiveBlock? CaretBlock => _caretBlock;
    public int CaretIndex => _caretIndex;
    public bool IsCaretVisible => _caretVisible;

    public float PadLeft => _compact ? AgentCursorTokens.CompactDocPadLeft : AgentCursorTokens.DocPadLeft;
    public float PadTop => _compact ? AgentCursorTokens.CompactDocPadTop : AgentCursorTokens.DocPadTop;
    public float PadRight => _compact ? AgentCursorTokens.CompactDocPadRight : AgentCursorTokens.DocPadRight;
    internal bool LaunchBrief { get; set; }
    public float PadBottom => _compact ? AgentCursorTokens.CompactDocPadBottom : AgentCursorTokens.DocPadBottom;

    public bool IsAnimating
    {
        get
        {
            if (_caretVisible) return true;
            for (int i = 0; i < _blocks.Count; i++)
            {
                if (_blocks[i].View.IsAnimating) return true;
            }
            for (int i = 0; i < _closingViews.Count; i++)
            {
                if (_closingViews[i].IsAnimating) return true;
            }
            return false;
        }
    }

    public void SetCompact(bool compact)
    {
        if (_compact == compact) return;
        _compact = compact;
        _lastContentWidth = MathF.Max(80f, _lastSurfaceWidth - PadLeft - PadRight);
    }

    public void SetCaret(AgentCursorLiveBlock? block, int index, bool visible, bool isUser = false)
    {
        _caretBlock = block;
        _caretIndex = block is null ? 0 : Math.Clamp(index, 0, block.Text.Length);
        _caretVisible = visible && block is not null;
        _caretIsUser = isUser;
        _caretBlinkPhase = 0.0;
    }

    public void ClearCaret()
    {
        _caretVisible = false;
        _caretBlock = null;
        _caretIsUser = false;
    }

    public void Load(IReadOnlyList<AgentCursorBlock> blocks, string? meta)
    {
        _blocks.Clear();
        _closingViews.Clear();
        _closingAnchors.Clear();
        _caretBlock = null;
        _caretVisible = false;

        _metaView = string.IsNullOrEmpty(meta)
            ? null
            : new AgentCursorBlockView(AgentCursorBlockKind.Paragraph, isMeta: true) { LaunchBrief = LaunchBrief, Text = meta };

        for (int i = 0; i < blocks.Count; i++)
        {
            var src = blocks[i];
            var view = new AgentCursorBlockView(src.Kind) { LaunchBrief = LaunchBrief, Text = src.Text, IsExpanded = true };
            _blocks.Add(new AgentCursorLiveBlock
            {
                Id = src.Id,
                Kind = src.Kind,
                Text = src.Text,
                Original = src.Text,
                View = view,
            });
        }
        RecomputeLayout(_lastTextEngine, _lastSurfaceWidth, snapHeights: true);
    }

    public AgentCursorLiveBlock InsertBlock(int index, AgentCursorBlock source, ArcMotionLevel motion)
    {
        int clamped = Math.Clamp(index, 0, _blocks.Count);
        var view = new AgentCursorBlockView(source.Kind)
        {
            LaunchBrief = LaunchBrief,
            Text = source.Text,
            IsExpanded = false,
        };
        view.JumpHeight(0f);
        view.TintAll();
        if (motion == ArcMotionLevel.Full)
        {
            view.JumpTextOpacity(0.0);
        }
        var block = new AgentCursorLiveBlock
        {
            Id = source.Id,
            Kind = source.Kind,
            Text = source.Text,
            Original = null,
            View = view,
        };
        _blocks.Insert(clamped, block);
        return block;
    }

    public void RemoveBlockAnimated(AgentCursorLiveBlock block, ArcMotionLevel motion)
    {
        int idx = _blocks.IndexOf(block);
        if (idx < 0) return;
        _blocks.RemoveAt(idx);
        if (_caretBlock == block)
        {
            ClearCaret();
        }
        if (motion == ArcMotionLevel.Full)
        {
            block.View.IsClosing = true;
            _closingViews.Add(block.View);
            _closingAnchors.Add((idx, block.View));
        }
    }

    public AgentCursorLiveBlock? Find(string id)
    {
        for (int i = 0; i < _blocks.Count; i++)
        {
            if (string.Equals(_blocks[i].Id, id, StringComparison.Ordinal))
            {
                return _blocks[i];
            }
        }
        return null;
    }

    public List<AgentCursorBlock> CurrentDocument()
    {
        var list = new List<AgentCursorBlock>(_blocks.Count);
        for (int i = 0; i < _blocks.Count; i++)
        {
            list.Add(_blocks[i].ToBlock());
        }
        return list;
    }

    public bool Step(double dt, ArcMotionLevel motion, out bool heightChanged)
    {
        bool dirty = false;
        float prevHeight = _lastMeasuredHeight;

        if (_caretVisible && motion == ArcMotionLevel.Full)
        {
            _caretBlinkPhase = (_caretBlinkPhase + Math.Max(0.0, dt)) % AgentCursorTokens.CaretBlinkPeriod;
            dirty = true;
        }

        for (int i = 0; i < _blocks.Count; i++)
        {
            if (_blocks[i].View.Step(dt, _lastTextEngine, _lastContentWidth, motion))
            {
                dirty = true;
            }
        }

        for (int i = _closingViews.Count - 1; i >= 0; i--)
        {
            var cv = _closingViews[i];
            if (cv.Step(dt, _lastTextEngine, _lastContentWidth, motion))
            {
                dirty = true;
            }
            if (cv.IsClosed)
            {
                _closingViews.RemoveAt(i);
                for (int j = _closingAnchors.Count - 1; j >= 0; j--)
                {
                    if (ReferenceEquals(_closingAnchors[j].View, cv))
                    {
                        _closingAnchors.RemoveAt(j);
                    }
                }
                dirty = true;
            }
        }

        RecomputePositions();
        heightChanged = MathF.Abs(_lastMeasuredHeight - prevHeight) > 0.5f;
        return dirty || heightChanged;
    }

    /// <summary>Computes the document-surface-local point of character <paramref name="index"/> inside <paramref name="block"/>.</summary>
    public Point PointInDocument(AgentCursorLiveBlock block, int index)
    {
        RecomputePositions();
        var caret = block.View.CaretPoint(index, _lastTextEngine, _lastContentWidth);
        return new Point(PadLeft + caret.X, block.View.Top + caret.Y);
    }

    /// <summary>Hit-tests a document-surface-local point to the nearest editable block and character offset.</summary>
    public (AgentCursorLiveBlock? Block, int Index) HitTest(Point docLocal)
    {
        if (_blocks.Count == 0)
        {
            return (null, 0);
        }
        RecomputePositions();
        AgentCursorLiveBlock? chosen = null;
        float bestDist = float.PositiveInfinity;
        for (int i = 0; i < _blocks.Count; i++)
        {
            var b = _blocks[i];
            float top = b.View.Top;
            float bottom = top + MathF.Max(b.View.LineHeight, b.View.CurrentHeight);
            if (docLocal.Y >= top - 4f && docLocal.Y <= bottom + 4f)
            {
                chosen = b;
                break;
            }
            float d = docLocal.Y < top ? top - docLocal.Y : docLocal.Y - bottom;
            if (d < bestDist)
            {
                bestDist = d;
                chosen = b;
            }
        }
        if (chosen is null) return (null, 0);
        var local = new Point(MathF.Max(0f, docLocal.X - PadLeft), MathF.Max(0f, docLocal.Y - chosen.View.Top));
        int offset = chosen.View.IndexAt(local, _lastTextEngine, _lastContentWidth);
        return (chosen, offset);
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        // Load may run before a text engine exists. Start at the actual paragraph
        // heights and reserve the springs for edits made after the first layout.
        bool firstLayout = _lastTextEngine is null;
        _lastTextEngine = engine;
        float width = float.IsFinite(availableWidth) && availableWidth > 40f
            ? availableWidth
            : AgentCursorTokens.CardMaxWidth;
        RecomputeLayout(engine, width, snapHeights: firstLayout);
        return new Size(width, _lastMeasuredHeight);
    }

    private void RecomputeLayout(TextEngine? engine, float surfaceWidth, bool snapHeights)
    {
        _lastSurfaceWidth = surfaceWidth;
        _lastContentWidth = MathF.Max(80f, surfaceWidth - PadLeft - PadRight);

        _metaView?.EnsureLayout(engine, _lastContentWidth);
        for (int i = 0; i < _blocks.Count; i++)
        {
            var v = _blocks[i].View;
            v.EnsureLayout(engine, _lastContentWidth);
            if (snapHeights && v.IsExpanded)
            {
                v.JumpHeight(v.NaturalHeight);
            }
        }
        RecomputePositions();
    }

    private void RecomputePositions()
    {
        float y = PadTop;
        int metaAt = -1;
        if (_metaView is not null)
        {
            int titleIndex = -1;
            for (int i = 0; i < _blocks.Count; i++)
            {
                if (_blocks[i].Kind == AgentCursorBlockKind.Title)
                {
                    titleIndex = i;
                    break;
                }
            }
            metaAt = titleIndex + 1;
        }

        for (int i = 0; i <= _blocks.Count; i++)
        {
            if (i == metaAt && _metaView is not null)
            {
                y += _metaView.MarginTop;
                _metaView.Top = y;
                float mh = _metaView.NaturalHeight > 0f ? _metaView.NaturalHeight : _metaView.LineHeight;
                _metaView.JumpHeight(mh);
                y += mh + _metaView.MarginBottom;
            }

            // Place any closing views anchored at this slot
            for (int c = 0; c < _closingAnchors.Count; c++)
            {
                if (_closingAnchors[c].Index == i)
                {
                    var cv = _closingAnchors[c].View;
                    float ratio = cv.NaturalHeight > 0.5f ? Math.Clamp(cv.CurrentHeight / cv.NaturalHeight, 0f, 1f) : 0f;
                    y += cv.MarginTop * ratio;
                    cv.Top = y;
                    y += cv.CurrentHeight;
                }
            }

            if (i == _blocks.Count) break;

            var view = _blocks[i].View;
            float h = view.CurrentHeight;
            float marginScale = view.NaturalHeight > 0.5f ? Math.Clamp(h / view.NaturalHeight, 0f, 1f) : (view.IsExpanded ? 1f : 0f);
            float margin = view.MarginTop;
            if (LaunchBrief && view.Kind == AgentCursorBlockKind.Paragraph)
                margin = i > 0 && _blocks[i - 1].Kind == AgentCursorBlockKind.Heading ? 4f : i == metaAt ? 16f : 12f;
            y += margin * marginScale;
            view.Top = y;
            y += h;
        }

        // Empty document still gets comfortable card height
        float minHeight = _blocks.Count == 0 ? 120f : 0f;
        _lastMeasuredHeight = MathF.Max(minHeight, y + PadBottom);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect contentBox, Color agentColor, in AgentCursorPalette palette, ArcMotionLevel motion)
    {
        _lastTextEngine = engine;
        if (contentBox.Width > 40f && MathF.Abs(contentBox.Width - _lastSurfaceWidth) > 0.75f)
        {
            RecomputeLayout(engine, contentBox.Width, snapHeights: false);
        }
        else
        {
            RecomputePositions();
        }

        float x = contentBox.X + PadLeft;
        float topOffset = contentBox.Y;

        if (_metaView is not null)
        {
            _metaView.Paint(dc, engine, x, topOffset + _metaView.Top, _lastContentWidth, agentColor, palette);
        }

        for (int i = 0; i < _closingViews.Count; i++)
        {
            var cv = _closingViews[i];
            cv.Paint(dc, engine, x, topOffset + cv.Top, _lastContentWidth, agentColor, palette);
        }

        for (int i = 0; i < _blocks.Count; i++)
        {
            var b = _blocks[i];
            b.View.Paint(dc, engine, x, topOffset + b.View.Top, _lastContentWidth, agentColor, palette);
        }

        // Animated blinking live caret (agent streaming caret OR interactive Take-over caret)
        if (_caretVisible && _caretBlock is not null)
        {
            float blinkAlpha = motion == ArcMotionLevel.Full
                ? (_caretBlinkPhase < AgentCursorTokens.CaretBlinkPeriod * 0.54 ? 1f : 0.15f)
                : 1f;
            var caretRect = _caretBlock.View.CaretRect(_caretIndex, engine, _lastContentWidth);
            Color caretColor = _caretIsUser ? palette.Accent : agentColor;
            var bar = new Rect(
                x + caretRect.X - AgentCursorTokens.CaretWidth * 0.5f,
                topOffset + _caretBlock.View.Top + caretRect.Y + 2f,
                AgentCursorTokens.CaretWidth,
                MathF.Max(10f, caretRect.Height - 4f));
            dc.FillRoundRect(
                new RoundRect(bar, AgentCursorTokens.CaretWidth * 0.5f),
                ArcSpecialAiParts.WithAlpha(caretColor, blinkAlpha));
        }
    }
}
