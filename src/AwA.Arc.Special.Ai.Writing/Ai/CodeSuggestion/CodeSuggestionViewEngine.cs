using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Kind of a code row inside <see cref="CodeSuggestionViewEngine"/>.</summary>
internal enum CodeSuggestionRowKind : byte
{
    Context,
    Removed,
    Added,
}

/// <summary>
/// Lightweight scalar tween (start -> target over duration with <see cref="CodeSuggestionToken.StandardEase"/>).
/// Zero allocations, deterministic stepping.
/// </summary>
internal struct ScalarTween
{
    private double _from;
    private double _to;
    private double _elapsed;
    private double _duration;
    private bool _active;

    public double Value { get; private set; }
    public readonly bool IsAnimating => _active;

    public void Jump(double value)
    {
        Value = value;
        _from = value;
        _to = value;
        _elapsed = 0.0;
        _duration = 0.0;
        _active = false;
    }

    public void AnimateTo(double target, double durationSeconds)
    {
        if (durationSeconds <= 0.0001 || Math.Abs(Value - target) < 0.0005)
        {
            Jump(target);
            return;
        }
        _from = Value;
        _to = target;
        _elapsed = 0.0;
        _duration = durationSeconds;
        _active = true;
    }

    public bool Step(double dt)
    {
        if (!_active) return false;
        _elapsed += dt;
        if (_elapsed >= _duration)
        {
            Value = _to;
            _active = false;
            return true;
        }
        double p = CodeSuggestionToken.StandardEase(_elapsed / _duration);
        Value = _from + (_to - _from) * p;
        return true;
    }
}

/// <summary>
/// One 20 px code row with retained spring/tween animation values (<c>Open</c>, <c>Fade</c>, <c>Tint</c>)
/// so an original line keeps its identity when a hunk claims it or when decisions animate.
/// </summary>
internal sealed class CodeSuggestionRow
{
    public string Key { get; }
    public CodeSuggestionRowKind Kind { get; set; }
    public string Text { get; set; } = string.Empty;
    public int OriginalLine { get; set; } = -1;
    public int ProposedLine { get; set; } = -1;
    public CodeSuggestionHunkVisual? Hunk { get; set; }
    public string? Number { get; set; }
    public float WrappedHeight { get; set; } = CodeSuggestionToken.RowHeight;

    public ToolCallSpringScalar OpenSpring;
    public ScalarTween OpenTween;
    public bool UsesOpenTween;
    public ScalarTween FadeTween;
    public ScalarTween TintTween;

    public double OpenTarget { get; set; } = double.NaN;
    public double TintTarget { get; set; } = double.NaN;

    public double OpenValue => UsesOpenTween ? OpenTween.Value : OpenSpring.Value;
    public double FadeValue => FadeTween.Value;
    public double TintValue => TintTween.Value;

    public bool IsAnimating =>
        (UsesOpenTween ? OpenTween.IsAnimating : OpenSpring.IsAnimating)
        || FadeTween.IsAnimating
        || TintTween.IsAnimating;

    public CodeSuggestionRow(string key)
    {
        Key = key;
        OpenSpring.Jump(1.0);
        OpenTween.Jump(1.0);
        FadeTween.Jump(1.0);
        TintTween.Jump(0.0);
    }

    public void JumpOpen(double value)
    {
        UsesOpenTween = false;
        OpenSpring.Jump(value);
        OpenTween.Jump(value);
    }

    public void AnimateOpenSpring(double target)
    {
        if (UsesOpenTween)
        {
            OpenSpring.Jump(OpenTween.Value);
            UsesOpenTween = false;
        }
        OpenSpring.AnimateTo(target, CodeSuggestionToken.FoldSpring, animate: true);
    }

    public void AnimateOpenTween(double target, double durationSeconds)
    {
        UsesOpenTween = true;
        OpenTween.AnimateTo(target, durationSeconds);
    }

    public bool Step(double dt, bool fullMotion)
    {
        if (!fullMotion)
        {
            bool snapped = false;
            if (UsesOpenTween && OpenTween.IsAnimating)
            {
                OpenTween.Jump(OpenTarget);
                snapped = true;
            }
            else if (!UsesOpenTween && OpenSpring.IsAnimating)
            {
                OpenSpring.Jump(OpenTarget);
                snapped = true;
            }
            if (FadeTween.IsAnimating)
            {
                FadeTween.Jump(1.0);
                snapped = true;
            }
            if (TintTween.IsAnimating)
            {
                TintTween.Jump(TintTarget);
                snapped = true;
            }
            return snapped;
        }

        bool changed = false;
        if (UsesOpenTween)
        {
            if (OpenTween.Step(dt)) changed = true;
        }
        else if (OpenSpring.Step(dt))
        {
            changed = true;
        }
        if (FadeTween.Step(dt)) changed = true;
        if (TintTween.Step(dt)) changed = true;
        return changed;
    }
}

/// <summary>Visual and spring state of one hunk's review bar.</summary>
internal sealed class CodeSuggestionHunkVisual
{
    public string Id { get; }
    public CodeSuggestionSpan Span { get; set; } = null!;
    public int Number { get; set; }
    public CodeSuggestionDecision Decision { get; set; }
    public ToolCallSpringScalar BarOpen;
    public double BarTarget { get; set; } = double.NaN;
    public int BarAfter { get; set; }
    public bool IsShown { get; set; }

    /// <summary>Computed Y offset of the review bar inside the code surface (updated during layout/step).</summary>
    public float BarY { get; set; }

    /// <summary>Computed visible height of the review bar (<c>BarHeight * BarOpen</c>).</summary>
    public float BarVisibleHeight { get; set; }

    public CodeSuggestionHunkVisual(string id)
    {
        Id = id;
        BarOpen.Jump(0.0);
    }

    public bool IsAnimating => BarOpen.IsAnimating;

    public void SetBarTarget(double target, bool animate)
    {
        if (Math.Abs(target - BarTarget) < 0.0005 && (animate || !BarOpen.IsAnimating))
        {
            return;
        }
        BarTarget = target;
        if (animate)
        {
            BarOpen.AnimateTo(target, target > 0.5 ? CodeSuggestionToken.BarOpenSpring : CodeSuggestionToken.FoldSpring, animate: true);
        }
        else
        {
            BarOpen.Jump(target);
        }
    }

    public bool Step(double dt, bool fullMotion)
    {
        if (!BarOpen.IsAnimating) return false;
        if (!fullMotion)
        {
            BarOpen.Jump(BarTarget);
            return true;
        }
        return BarOpen.Step(dt);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild diff canvas renderer for <see cref="CodeSuggestion"/>
/// (1:1 port of official <c>TKCode.Arc.CodeSuggestionView</c> + Split diff mode):
/// <list type="bullet">
///   <item>Fixed 20 px rows with pinned line-number gutter and <c>−</c>/<c>+</c> sign column.</item>
///   <item>Smooth per-row <c>Open</c>, <c>Fade</c>, and <c>Tint</c> animations (120 ms stream-in, 240 ms tint, 0.26 s fold spring).</item>
///   <item>Exact Arc OKLCH syntax highlighting with cached per-line <see cref="TextLayout"/>s (zero per-frame allocations).</item>
///   <item>Both <see cref="CodeSuggestionDiffViewMode.Unified"/> and <see cref="CodeSuggestionDiffViewMode.Split"/> layouts.</item>
///   <item>Computes exact <c>BarY</c> and <c>BarVisibleHeight</c> for each hunk's review bar overlay without rebuilding DOM.</item>
/// </list>
/// </summary>
internal sealed class CodeSuggestionViewEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private readonly record struct LayoutCacheKey(string Text, string Language, int FontTenths, uint PaletteStamp, bool Removed);

    private readonly List<CodeSuggestionRow> _rows = new(64);
    private readonly List<CodeSuggestionHunkVisual> _hunks = new(8);
    private readonly Dictionary<LayoutCacheKey, TextLayout> _lineLayouts = new(64);
    private readonly HashSet<LayoutCacheKey> _usedLayouts = new(64);
    private readonly List<LayoutCacheKey> _staleLayouts = new(16);
    private readonly Dictionary<string, TextLayout> _numberLayouts = new(64, StringComparer.Ordinal);

    private TextEngine? _engine;
    private uint _glyphPaletteStamp;
    private int _glyphFontTenths;
    private TextLayout? _minusLayout;
    private TextLayout? _plusLayout;

    private string _language = string.Empty;
    private bool _narrow;
    private CodeSuggestionDiffViewMode _viewMode = CodeSuggestionDiffViewMode.Unified;
    private float _scrollX;
    private float _contentWidth;
    private float _textWidth = float.PositiveInfinity;
    private const float InlineGutter = 58f;
    private float PaddingY => InlineReview ? 6f : CodeSuggestionToken.CodePaddingY;
    private float _totalHeight = CodeSuggestionToken.RowHeight + CodeSuggestionToken.CodePaddingY * 2f;

    public List<CodeSuggestionRow> Rows => _rows;
    public List<CodeSuggestionHunkVisual> Hunks => _hunks;
    public int PaintCount { get; private set; }
    public int CachedLayoutCount => _lineLayouts.Count;
    public bool InlineReview { get; set; }
    public float ContentWidth => _contentWidth;
    public float TotalHeight => _totalHeight;

    public string Language
    {
        get => _language;
        set
        {
            string norm = value ?? string.Empty;
            if (!string.Equals(_language, norm, StringComparison.Ordinal))
            {
                _language = norm;
            }
        }
    }

    public bool IsNarrow
    {
        get => _narrow;
        set => _narrow = value;
    }

    public CodeSuggestionDiffViewMode ViewMode
    {
        get => _viewMode;
        set => _viewMode = value;
    }

    public float ScrollX
    {
        get => _scrollX;
        set => _scrollX = MathF.Max(0f, value);
    }

    public bool IsAnimating
    {
        get
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].IsAnimating) return true;
            }
            for (int i = 0; i < _hunks.Count; i++)
            {
                if (_hunks[i].IsAnimating) return true;
            }
            return false;
        }
    }

    /// <summary>Steps all row and hunk-bar animations by <paramref name="dt"/> seconds; returns true if anything moved.</summary>
    public bool Step(double dt, ArcMotionLevel level)
    {
        bool full = level == ArcMotionLevel.Full;
        bool changed = false;
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].Step(dt, full)) changed = true;
        }
        for (int i = 0; i < _hunks.Count; i++)
        {
            if (_hunks[i].Step(dt, full)) changed = true;
        }
        RecomputeGeometry();
        return changed;
    }

    // Syntax spans are measured once per source/width change. The same heights drive
    // the animated row clips and the interactive bars between hunks.
    public void MeasureInlineRows(TextEngine engine, ArcDesignTokens tokens, float width)
    {
        bool wrap = InlineReview && _viewMode == CodeSuggestionDiffViewMode.Unified && width <= 600f;
        float textWidth = wrap ? MathF.Max(16f, width - InlineGutter - 8f) : float.PositiveInfinity;
        if (_textWidth != textWidth)
        {
            _lineLayouts.Clear();
            _textWidth = textWidth;
            _scrollX = 0;
        }
        if (!wrap) return;

        EnsureGlyphCache(engine, tokens);
        uint palette = ComputePaletteStamp(tokens);
        foreach (var row in _rows)
        {
            var layout = GetLineLayout(engine, row.Text, CodeSuggestionToken.CodeFontSizeNarrow, tokens, palette, row.Kind == CodeSuggestionRowKind.Removed);
            row.WrappedHeight = MathF.Max(CodeSuggestionToken.RowHeight, layout.Height);
        }
    }

    private float RowHeight(CodeSuggestionRow row) =>
        float.IsFinite(_textWidth) ? row.WrappedHeight : CodeSuggestionToken.RowHeight;

    /// <summary>Recomputes total height and exact <c>BarY</c>/<c>BarVisibleHeight</c> for every hunk review bar.</summary>
    public void RecomputeGeometry()
    {
        float y = PaddingY;
        int h = 0;

        if (_viewMode == CodeSuggestionDiffViewMode.Split)
        {
            int i = 0;
            while (i < _rows.Count)
            {
                for (; h < _hunks.Count && _hunks[h].BarAfter <= i; h++)
                {
                    y = PlaceBar(_hunks[h], y);
                }

                var row = _rows[i];
                if (row.Kind == CodeSuggestionRowKind.Context)
                {
                    y += CodeSuggestionToken.RowHeight * Math.Clamp((float)row.OpenValue, 0f, 1f);
                    i++;
                    continue;
                }

                // Pair consecutive Removed + Added rows for the same hunk side-by-side
                var hunk = row.Hunk;
                float removedH = 0f;
                float addedH = 0f;
                while (i < _rows.Count && _rows[i].Hunk == hunk && _rows[i].Kind == CodeSuggestionRowKind.Removed)
                {
                    removedH += CodeSuggestionToken.RowHeight * Math.Clamp((float)_rows[i].OpenValue, 0f, 1f);
                    i++;
                }
                while (i < _rows.Count && _rows[i].Hunk == hunk && _rows[i].Kind == CodeSuggestionRowKind.Added)
                {
                    addedH += CodeSuggestionToken.RowHeight * Math.Clamp((float)_rows[i].OpenValue, 0f, 1f);
                    i++;
                }
                y += MathF.Max(removedH, addedH);
            }
            for (; h < _hunks.Count; h++)
            {
                y = PlaceBar(_hunks[h], y);
            }
        }
        else
        {
            for (int i = 0; i <= _rows.Count; i++)
            {
                for (; h < _hunks.Count && _hunks[h].BarAfter <= i; h++)
                {
                    y = PlaceBar(_hunks[h], y);
                }
                if (i < _rows.Count)
                {
                    y += RowHeight(_rows[i]) * Math.Clamp((float)_rows[i].OpenValue, 0f, 1f);
                }
            }
        }

        _totalHeight = MathF.Max(CodeSuggestionToken.RowHeight + PaddingY * 2f, y + PaddingY);
    }

    private float PlaceBar(CodeSuggestionHunkVisual hunk, float y)
    {
        float open = Math.Clamp((float)hunk.BarOpen.Value, 0f, 1f);
        float shown = (InlineReview ? 40f : CodeSuggestionToken.BarHeight) * open;
        hunk.BarY = y;
        hunk.BarVisibleHeight = shown;
        return y + shown;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        RecomputeGeometry();
        EnsureGlyphCache(engine, tokens);

        float fontSize = _narrow || InlineReview ? CodeSuggestionToken.CodeFontSizeNarrow : CodeSuggestionToken.CodeFontSize;
        float gutterW = _narrow ? CodeSuggestionToken.GutterWidthNarrow : CodeSuggestionToken.GutterWidth;
        float signW = InlineReview && !_narrow ? 18f : CodeSuggestionToken.SignWidth;
        float inset = InlineReview ? InlineGutter - gutterW - signW : CodeSuggestionToken.CodeInset;
        uint paletteStamp = ComputePaletteStamp(tokens);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height));
        dc.FillRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height), tokens.Background);

        _usedLayouts.Clear();

        if (_viewMode == CodeSuggestionDiffViewMode.Split && contentBox.Width >= 320f)
        {
            PaintSplit(dc, contentBox.Width, engine, tokens, fontSize, gutterW, signW, inset, paletteStamp);
        }
        else
        {
            PaintUnified(dc, contentBox.Width, engine, tokens, fontSize, gutterW, signW, inset, paletteStamp);
        }

        PruneLayouts();
        dc.Restore();
    }

    private void PaintUnified(
        DrawingContext dc,
        float width,
        TextEngine engine,
        ArcDesignTokens tokens,
        float fontSize,
        float gutterW,
        float signW,
        float inset,
        uint paletteStamp)
    {
        float gutterTotal = gutterW + signW;
        float codeX = gutterTotal + inset - _scrollX;
        float maxTextW = 0f;
        float y = PaddingY;
        int h = 0;

        for (int i = 0; i < _rows.Count; i++)
        {
            for (; h < _hunks.Count && _hunks[h].BarAfter <= i; h++)
            {
                y += _hunks[h].BarVisibleHeight;
            }

            var row = _rows[i];
            float rowH = RowHeight(row);
            float open = Math.Clamp((float)row.OpenValue, 0f, 1f);
            float height = rowH * open;
            if (height < 0.05f) continue;

            var layout = GetLineLayout(engine, row.Text, fontSize, tokens, paletteStamp, InlineReview && row.Kind == CodeSuggestionRowKind.Removed);
            if (row.Text.Length > 0)
            {
                maxTextW = MathF.Max(maxTextW, layout.Width);
            }

            dc.Save();
            dc.ClipRect(new Rect(0f, y, width, height));
            DrawUnifiedRow(dc, row, layout, y, width, rowH, gutterW, signW, gutterTotal, codeX, tokens);
            dc.Restore();
            y += height;
        }

        _contentWidth = float.IsFinite(_textWidth) ? width : gutterTotal + inset + maxTextW + CodeSuggestionToken.CodeEndPadding;
    }

    private void DrawUnifiedRow(
        DrawingContext dc,
        CodeSuggestionRow row,
        TextLayout layout,
        float y,
        float width,
        float rowH,
        float gutterW,
        float signW,
        float gutterTotal,
        float codeX,
        ArcDesignTokens tokens)
    {
        float tint = Math.Clamp((float)row.TintValue, 0f, 1f);
        float fade = Math.Clamp((float)row.FadeValue, 0f, 1f);
        bool removed = row.Kind == CodeSuggestionRowKind.Removed;
        bool added = row.Kind == CodeSuggestionRowKind.Added;
        Color? tintColor = removed ? tokens.DangerSubtle : added ? tokens.SuccessSubtle : null;

        if (tintColor is { } tc && tint * fade > 0.004f)
        {
            dc.FillRect(new Rect(0f, y, width, rowH), ArcSpecialAiParts.WithAlpha(tc, tc.A * tint * fade));
        }

        if (row.Text.Length > 0 && fade > 0.004f)
        {
            dc.Save();
            dc.ClipRect(new Rect(gutterTotal, y, MathF.Max(0f, width - gutterTotal), rowH));
            if (fade < 0.995f)
            {
                dc.PushLayer(new LayerOptions(fade));
                layout.Paint(dc, new Point(codeX, y + (rowH - layout.Height) * 0.5f));
                dc.PopLayer();
            }
            else
            {
                layout.Paint(dc, new Point(codeX, y + (rowH - layout.Height) * 0.5f));
            }
            dc.Restore();
        }

        // Pinned gutter: opaque background covers scrolled code, then re-applies row tint, line number, and sign
        var gutterRect = new Rect(0f, y, InlineReview ? InlineGutter : gutterTotal, rowH);
        dc.FillRect(gutterRect, tokens.Background);
        if (tintColor is { } gtc && tint * fade > 0.004f)
        {
            if (InlineReview && !tokens.IsHighContrast)
            {
                gtc = removed
                    ? tokens.IsDark ? Color.FromRgb(44, 28, 28) : Color.FromRgb(254, 222, 220)
                    : tokens.IsDark ? Color.FromRgb(28, 41, 32) : Color.FromRgb(216, 234, 220);
            }
            dc.FillRect(gutterRect, ArcSpecialAiParts.WithAlpha(gtc, gtc.A * tint * fade));
        }

        if (row.Number is { } number && fade > 0.004f)
        {
            var numLayout = GetNumberLayout(number, tokens);
            if (numLayout is not null)
            {
                float nx = gutterW - numLayout.Width - (InlineReview ? _narrow ? 8f : 10f : 4f);
                numLayout.Paint(dc, new Point(nx, y + (CodeSuggestionToken.RowHeight - numLayout.Height) * 0.5f));
            }
        }

        var sign = removed ? _minusLayout : added ? _plusLayout : null;
        if (sign is not null && tint * fade > 0.004f)
        {
            float sx = gutterW + (signW - sign.Width) * 0.5f;
            float sy = y + (CodeSuggestionToken.RowHeight - sign.Height) * 0.5f;
            if (tint * fade < 0.995f)
            {
                dc.PushLayer(new LayerOptions(tint * fade));
                sign.Paint(dc, new Point(sx, sy));
                dc.PopLayer();
            }
            else
            {
                sign.Paint(dc, new Point(sx, sy));
            }
        }
    }

    private void PaintSplit(
        DrawingContext dc,
        float width,
        TextEngine engine,
        ArcDesignTokens tokens,
        float fontSize,
        float gutterW,
        float signW,
        float inset,
        uint paletteStamp)
    {
        float rowH = CodeSuggestionToken.RowHeight;
        float halfW = MathF.Floor(width * 0.5f);
        float rightX = halfW + 1f;
        float rightW = MathF.Max(1f, width - rightX);
        float splitGutter = MathF.Min(gutterW, 30f);
        float gutterTotal = splitGutter + signW;

        // Vertical divider line between left (original) and right (proposed) panes
        dc.FillRect(new Rect(halfW, 0f, 1f, _totalHeight), tokens.BorderSubtle);

        float y = PaddingY;
        int h = 0;
        int i = 0;

        while (i < _rows.Count)
        {
            for (; h < _hunks.Count && _hunks[h].BarAfter <= i; h++)
            {
                y += _hunks[h].BarVisibleHeight;
            }

            var row = _rows[i];
            if (row.Kind == CodeSuggestionRowKind.Context)
            {
                float open = Math.Clamp((float)row.OpenValue, 0f, 1f);
                float height = rowH * open;
                if (height >= 0.05f)
                {
                    var layout = GetLineLayout(engine, row.Text, fontSize, tokens, paletteStamp);
                    DrawSplitCell(dc, row, layout, 0f, y, halfW, height, rowH, splitGutter, signW, gutterTotal, inset, tokens);
                    DrawSplitCell(dc, row, layout, rightX, y, rightW, height, rowH, splitGutter, signW, gutterTotal, inset, tokens);
                    y += height;
                }
                i++;
                continue;
            }

            var hunk = row.Hunk;
            int remStart = i;
            while (i < _rows.Count && _rows[i].Hunk == hunk && _rows[i].Kind == CodeSuggestionRowKind.Removed) i++;
            int remEnd = i;
            int addStart = i;
            while (i < _rows.Count && _rows[i].Hunk == hunk && _rows[i].Kind == CodeSuggestionRowKind.Added) i++;
            int addEnd = i;

            float leftY = y;
            for (int r = remStart; r < remEnd; r++)
            {
                var rRow = _rows[r];
                float open = Math.Clamp((float)rRow.OpenValue, 0f, 1f);
                float height = rowH * open;
                if (height < 0.05f) continue;
                var layout = GetLineLayout(engine, rRow.Text, fontSize, tokens, paletteStamp);
                DrawSplitCell(dc, rRow, layout, 0f, leftY, halfW, height, rowH, splitGutter, signW, gutterTotal, inset, tokens);
                leftY += height;
            }

            float rightY = y;
            for (int a = addStart; a < addEnd; a++)
            {
                var aRow = _rows[a];
                float open = Math.Clamp((float)aRow.OpenValue, 0f, 1f);
                float height = rowH * open;
                if (height < 0.05f) continue;
                var layout = GetLineLayout(engine, aRow.Text, fontSize, tokens, paletteStamp);
                DrawSplitCell(dc, aRow, layout, rightX, rightY, rightW, height, rowH, splitGutter, signW, gutterTotal, inset, tokens);
                rightY += height;
            }

            float blockBottom = MathF.Max(leftY, rightY);
            if (leftY < blockBottom)
            {
                dc.FillRect(new Rect(0f, leftY, halfW, blockBottom - leftY), ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, 0.35f));
            }
            if (rightY < blockBottom)
            {
                dc.FillRect(new Rect(rightX, rightY, rightW, blockBottom - rightY), ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, 0.35f));
            }
            y = blockBottom;
        }

        _contentWidth = width;
    }

    private void DrawSplitCell(
        DrawingContext dc,
        CodeSuggestionRow row,
        TextLayout layout,
        float x,
        float y,
        float cellW,
        float height,
        float rowH,
        float gutterW,
        float signW,
        float gutterTotal,
        float inset,
        ArcDesignTokens tokens)
    {
        dc.Save();
        dc.ClipRect(new Rect(x, y, cellW, height));

        float tint = Math.Clamp((float)row.TintValue, 0f, 1f);
        float fade = Math.Clamp((float)row.FadeValue, 0f, 1f);
        bool removed = row.Kind == CodeSuggestionRowKind.Removed;
        bool added = row.Kind == CodeSuggestionRowKind.Added;
        Color? tintColor = removed ? tokens.DangerSubtle : added ? tokens.SuccessSubtle : null;

        if (tintColor is { } tc && tint * fade > 0.004f)
        {
            dc.FillRect(new Rect(x, y, cellW, rowH), ArcSpecialAiParts.WithAlpha(tc, tc.A * tint * fade));
        }

        if (row.Number is { } number)
        {
            var numLayout = GetNumberLayout(number, tokens);
            if (numLayout is not null)
            {
                numLayout.Paint(dc, new Point(x + gutterW - numLayout.Width - 4f, y + (rowH - numLayout.Height) * 0.5f));
            }
        }

        var sign = removed ? _minusLayout : added ? _plusLayout : null;
        if (sign is not null && tint * fade > 0.004f)
        {
            sign.Paint(dc, new Point(x + gutterW + (signW - sign.Width) * 0.5f, y + (rowH - sign.Height) * 0.5f));
        }

        if (row.Text.Length > 0 && fade > 0.004f)
        {
            dc.Save();
            dc.ClipRect(new Rect(x + gutterTotal, y, MathF.Max(0f, cellW - gutterTotal), rowH));
            layout.Paint(dc, new Point(x + gutterTotal + inset, y + (rowH - layout.Height) * 0.5f));
            dc.Restore();
        }

        dc.Restore();
    }

    private void EnsureGlyphCache(TextEngine engine, ArcDesignTokens tokens)
    {
        float fontSize = _narrow || InlineReview ? CodeSuggestionToken.CodeFontSizeNarrow : CodeSuggestionToken.CodeFontSize;
        int fontTenths = (int)MathF.Round(fontSize * 10f);
        uint stamp = ComputeGlyphStamp(tokens);

        if (ReferenceEquals(_engine, engine) && _glyphPaletteStamp == stamp && _glyphFontTenths == fontTenths && _minusLayout is not null)
        {
            return;
        }

        _engine = engine;
        _glyphPaletteStamp = stamp;
        _glyphFontTenths = fontTenths;
        _numberLayouts.Clear();

        float smallSize = MathF.Max(10f, fontSize - 1f);
        _minusLayout = CreateSmallLayout(engine, "\u2212", smallSize, tokens.Danger);
        _plusLayout = CreateSmallLayout(engine, "+", smallSize, tokens.Success);
    }

    private TextLayout? GetNumberLayout(string number, ArcDesignTokens tokens)
    {
        if (_engine is null) return null;
        if (!_numberLayouts.TryGetValue(number, out var layout))
        {
            float fontSize = _narrow || InlineReview ? CodeSuggestionToken.CodeFontSizeNarrow : CodeSuggestionToken.CodeFontSize;
            float smallSize = MathF.Max(10f, fontSize - 1f);
            layout = CreateSmallLayout(_engine, number, smallSize, tokens.TextMuted);
            _numberLayouts[number] = layout;
        }
        return layout;
    }

    private static TextLayout CreateSmallLayout(TextEngine engine, string text, float size, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = CodeSuggestionToken.MonoFonts,
            FontSize = size,
            FontWeight = FontWeight.Normal,
            Color = color,
            LineHeight = new LineHeight(new PixelLineHeight(CodeSuggestionToken.RowHeight)),
            Features = s_tabular,
        };
        return engine.CreateLayout(
            text,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap },
            float.PositiveInfinity);
    }

    private TextLayout GetLineLayout(TextEngine engine, string text, float fontSize, ArcDesignTokens tokens, uint paletteStamp, bool removed = false)
    {
        int fontTenths = (int)MathF.Round(fontSize * 10f);
        var key = new LayoutCacheKey(text, _language, fontTenths, paletteStamp, removed);
        _usedLayouts.Add(key);

        if (_lineLayouts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var layout = BuildLineLayout(engine, text, fontSize, tokens, removed);
        _lineLayouts[key] = layout;
        return layout;
    }

    private TextLayout BuildLineLayout(TextEngine engine, string text, float fontSize, ArcDesignTokens tokens, bool removed)
    {
        var baseStyle = new TextStyle
        {
            FontFamilies = CodeSuggestionToken.MonoFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Normal,
            Color = removed ? tokens.TextSecondary : tokens.Foreground,
            LineHeight = new LineHeight(new PixelLineHeight(CodeSuggestionToken.RowHeight)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = float.IsFinite(_textWidth) ? WhiteSpace.PreWrap : WhiteSpace.NoWrap,
            OverflowWrap = OverflowWrap.BreakWord,
        };

        if (text.Length == 0)
        {
            return engine.CreateLayout(" ", para, _textWidth);
        }

        if (removed) return engine.CreateLayout(text, para, _textWidth);
        var spans = CodeSuggestionHighlighter.TokenizeLine(text.AsSpan(), _language, InlineReview);
        if (spans.Length == 0)
        {
            return engine.CreateLayout(text, para, _textWidth);
        }

        var pb = engine.CreateParagraphBuilder(para);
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
                        FontFamilies = CodeSuggestionToken.MonoFonts,
                        FontSize = fontSize,
                        FontWeight = FontWeight.Normal,
                        Color = CodeSuggestionHighlighter.ColorFor(sp.Kind, tokens, InlineReview),
                        LineHeight = new LineHeight(new PixelLineHeight(CodeSuggestionToken.RowHeight)),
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
        layout.Layout(_textWidth);
        return layout;
    }

    private void PruneLayouts()
    {
        if (_lineLayouts.Count <= _rows.Count * 2 + 32)
        {
            return;
        }
        _staleLayouts.Clear();
        foreach (var key in _lineLayouts.Keys)
        {
            if (!_usedLayouts.Contains(key))
            {
                _staleLayouts.Add(key);
            }
        }
        for (int i = 0; i < _staleLayouts.Count; i++)
        {
            _lineLayouts.Remove(_staleLayouts[i]);
        }
    }

    private static uint ComputePaletteStamp(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = t.IsDark ? 2166136261u : 16777619u;
            h = (h * 16777619u) ^ CodeSuggestionToken.PackRgba(t.Foreground);
            h = (h * 16777619u) ^ CodeSuggestionToken.PackRgba(t.TextMuted);
            h = (h * 16777619u) ^ CodeSuggestionToken.PackRgba(t.TextSecondary);
            return h == 0u ? 1u : h;
        }
    }

    private static uint ComputeGlyphStamp(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = 2166136261u;
            h = (h * 16777619u) ^ CodeSuggestionToken.PackRgba(t.TextMuted);
            h = (h * 16777619u) ^ CodeSuggestionToken.PackRgba(t.Danger);
            h = (h * 16777619u) ^ CodeSuggestionToken.PackRgba(t.Success);
            return h == 0u ? 1u : h;
        }
    }
}
