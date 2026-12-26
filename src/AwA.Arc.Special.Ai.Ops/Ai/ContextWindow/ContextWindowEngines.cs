using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Lucide glyphs for <see cref="ContextWindow"/> (cached once, zero allocations on paint).
/// </summary>
internal static class ContextWindowIcons
{
    // Exact Lucide file-plus-corner (ISC) matching TKCode.Arc ContextWindowIcons
    private const string FilePlusCornerPath =
        "M11.35 22H6a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.706.706l3.588 3.588A2.4 2.4 0 0 1 20 8v5.35 M14 2v5a1 1 0 0 0 1 1h5 M14 19h6 M17 16v6";

    private static SvgDocument? s_filePlusCorner;

    public static SvgDocument FilePlusCorner => s_filePlusCorner ??= SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + FilePlusCornerPath + "\"/></svg>");

    public static SvgDocument IconOf(ContextWindowTone tone) => tone switch
    {
        ContextWindowTone.Warning => ArcIcons.TriangleAlert,
        ContextWindowTone.Working => ArcIcons.Shrink,
        ContextWindowTone.Success => ArcIcons.CircleCheck,
        _ => ArcIcons.Info,
    };

    public static Color ColorOf(ContextWindowTone tone, ArcDesignTokens tokens) => tone switch
    {
        ContextWindowTone.Warning => tokens.Warning,
        ContextWindowTone.Success => tokens.Success,
        _ => tokens.TextMuted,
    };
}

/// <summary>
/// Allocation-free 400ms ease-out-cubic rolling scalar matching <c>TKCode.Arc.ContextWindow</c>'s number roll.
/// Always restarts smoothly from the value currently displayed on screen (never jumps backwards).
/// </summary>
internal struct ContextWindowRollValue
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;

    public ContextWindowRollValue(double initial)
    {
        _from = initial;
        _to = initial;
        _start = 0.0;
        _duration = 0.0;
    }

    public readonly double Target => _to;

    public void Jump(double value)
    {
        _from = value;
        _to = value;
        _start = 0.0;
        _duration = 0.0;
    }

    public void Tween(double target, double now, double duration)
    {
        double current = Value(now);
        if (duration <= 1e-6 || Math.Abs(current - target) < 1e-6)
        {
            Jump(target);
            return;
        }
        _from = current;
        _to = target;
        _start = now;
        _duration = duration;
    }

    public readonly double Value(double now)
    {
        if (_duration <= 0.0) return _to;
        double dt = now - _start;
        if (dt <= 0.0) return _from;
        if (dt >= _duration) return _to;
        return _from + (_to - _from) * ContextWindowTokens.CubicEaseOut(dt / _duration);
    }

    public readonly bool IsMoving(double now) => _duration > 0.0 && now - _start < _duration;
}

/// <summary>Allocation-free 160ms Standard-eased opacity tween (hover dimming for grid cells and legend rows).</summary>
internal struct ContextWindowDimTween
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;

    public ContextWindowDimTween(double value)
    {
        _from = value;
        _to = value;
        _start = 0.0;
        _duration = 0.0;
    }

    public readonly double Target => _to;

    public readonly double Value(double now)
    {
        double dt = now - _start;
        if (_duration <= 0.0 || dt >= _duration) return _to;
        if (dt <= 0.0) return _from;
        return _from + (_to - _from) * ContextWindowTokens.StandardEase(dt / _duration);
    }

    public readonly bool IsMoving(double now) => _duration > 0.0 && now - _start < _duration;

    public void To(double target, double now, double duration)
    {
        if (Math.Abs(target - _to) < 1e-9 && Math.Abs(Value(now) - target) < 1e-9)
        {
            return;
        }
        _from = Value(now);
        _to = target;
        _start = now;
        _duration = duration;
    }
}

/// <summary>Shared text layout cache helper with tabular figures (<c>tnum</c>) and bounded eviction.</summary>
internal static class ContextWindowTextHelper
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    public static TextLayout Create(
        TextEngine engine,
        string text,
        float size,
        FontWeight weight,
        float letterSpacing,
        bool tabular,
        bool display = false,
        float maxWidth = float.PositiveInfinity,
        int maxLines = 1,
        bool ellipsis = false)
    {
        var style = new TextStyle
        {
            FontFamilies = display ? ContextWindowTokens.DisplayFonts : ContextWindowTokens.UiFonts,
            FontSize = size,
            FontWeight = weight,
            LetterSpacing = letterSpacing,
            Color = Color.Black,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = maxLines,
            Ellipsis = ellipsis ? "…" : null,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }
}

/// <summary>
/// Retained 200-cell (20×10) waffle grid + optional 5px proportional token budget bar + dashed compaction threshold line
/// + grid caption + interactive cell hover spotlight &amp; floating OKLCH tooltip (1:1 port of official
/// <c>TKCode.Arc.ContextWindowGrid</c>, zero per-frame DOM rebuilds, zero per-frame allocations).
/// </summary>
internal sealed class ContextWindowGridEngine
{
    private const int Count = ContextWindowBudget.CellCount;
    private const int PartCount = 7;

    private static readonly Stroke s_outlineStroke = new(1f);
    private static readonly Stroke s_thresholdStroke = new(1f, dashes: [3f, 2f]);
    private static readonly Stroke s_hoverRingStroke = new(1.5f);
    private static readonly Stroke s_tooltipBorderStroke = new(1f);

    private struct Cell
    {
        public ContextWindowCellKind Kind;
        public ContextWindowCellInk From;
        public double Start;
        public bool Moving;
        public double FoldDelay;
    }

    private readonly Cell[] _cells = new Cell[Count];
    private readonly ContextWindowCellInk[] _inks = new ContextWindowCellInk[8];
    private readonly Color[] _restColors = new Color[8];
    private readonly ContextWindowDimTween[] _dims = new ContextWindowDimTween[PartCount];
    private readonly double[] _barShares = new double[PartCount];

    private Color _outlineColor;
    private Color _lineColor;
    private uint _paletteSignature;
    private bool _paletteReady;
    private bool _hasLayout;
    private int _thresholdRow = 8;
    private double _thresholdRatio = 0.8;
    private double _now;
    private bool _folding;
    private double _foldStart;
    private double _foldEnd;
    private ContextWindowPart? _hoveredPart;
    private int _hoveredCell = -1;
    private bool _isPinned;
    private bool _stacked;
    private bool _showBudgetBar = true;

    // Caption & tooltip state
    private string _cellCaptionText = string.Empty;
    private string _thresholdCaptionText = string.Empty;
    private string _tooltipTitle = string.Empty;
    private string _tooltipMeta = string.Empty;
    private string _tooltipHint = string.Empty;
    private ContextWindowPart _tooltipPart;
    private float _lastSurfaceWidth = 402f;

    // Cached caption & tooltip text layouts
    private TextEngine? _cachedEngine;
    private TextLayout? _cellCaptionLayout;
    private string _cellCaptionCached = string.Empty;
    private TextLayout? _thresholdCaptionLayout;
    private string _thresholdCaptionCached = string.Empty;
    private TextLayout? _tooltipTitleLayout;
    private string _tooltipTitleCached = string.Empty;
    private TextLayout? _tooltipMetaLayout;
    private string _tooltipMetaCached = string.Empty;
    private TextLayout? _tooltipHintLayout;
    private string _tooltipHintCached = string.Empty;

    public ContextWindowGridEngine()
    {
        for (int i = 0; i < Count; i++)
        {
            _cells[i] = new Cell { Kind = ContextWindowCellKind.Free, FoldDelay = -1.0 };
        }
        for (int p = 0; p < PartCount; p++)
        {
            _dims[p] = new ContextWindowDimTween(1.0);
        }
    }

    private static readonly VectorPath s_captionDashPath = BuildHorizontalLine(14f);

    private VectorPath? _thresholdLinePath;
    private float _thresholdLineWidth = -1f;
    private float _thresholdLineY = -1f;

    private static VectorPath BuildHorizontalLine(float length)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, 0f);
        pb.LineTo(length, 0f);
        return pb.ToPath();
    }

    private VectorPath GetThresholdLinePath(float width, float y)
    {
        if (_thresholdLinePath is null || MathF.Abs(_thresholdLineWidth - width) > 0.01f || MathF.Abs(_thresholdLineY - y) > 0.01f)
        {
            var pb = new PathBuilder();
            pb.MoveTo(0f, y);
            pb.LineTo(width, y);
            _thresholdLinePath = pb.ToPath();
            _thresholdLineWidth = width;
            _thresholdLineY = y;
        }
        return _thresholdLinePath;
    }

    public bool IsStacked
    {
        get => _stacked;
        set => _stacked = value;
    }

    public bool ShowBudgetBar
    {
        get => _showBudgetBar;
        set => _showBudgetBar = value;
    }

    public float CellGap => _stacked ? ContextWindowTokens.StackedCellGap : ContextWindowTokens.CellGap;
    public float CellRadius => _stacked ? ContextWindowTokens.StackedCellRadius : ContextWindowTokens.CellRadius;
    public int ThresholdRow => _thresholdRow;
    public double Now => _now;
    public bool IsFolding => _folding;
    public bool IsMoving => AnyMotion(_now);
    public int HoveredCell => _hoveredCell;
    public ContextWindowPart? HoveredPart => _hoveredPart;
    public string CellCaptionText => _cellCaptionText;
    public string ThresholdCaptionText => _thresholdCaptionText;

    public ContextWindowCellKind KindAt(int index) => _cells[index].Kind;
    public double StartOf(int index) => _cells[index].Start;
    public double FoldDelayOf(int index) => _cells[index].FoldDelay;
    public double OpacityAt(int index) => OpacityAt(index, _now);

    public Color ColorOf(ContextWindowCellKind kind, ArcDesignTokens tokens)
    {
        SyncPalette(tokens);
        return _restColors[(int)kind];
    }

    public Color OutlineColor(ArcDesignTokens tokens)
    {
        SyncPalette(tokens);
        return _outlineColor;
    }

    /// <summary>The cell's drawn fill color now with alpha (hover and fold included).</summary>
    public Color FillAt(int index, ArcDesignTokens tokens)
    {
        SyncPalette(tokens);
        var ink = InkAt(index, _now);
        double opacity = OpacityAt(index, _now);
        return ArcSpecialAiParts.WithAlpha(ink.ToRgb(), (float)Math.Clamp(ink.Alpha * opacity, 0.0, 1.0));
    }

    /// <summary>Synchronizes the OKLab cell palette from current <see cref="ArcDesignTokens"/> (O(1) no-op if unchanged).</summary>
    public bool SyncPalette(ArcDesignTokens tokens)
    {
        uint sig = ComputeSignature(tokens);
        if (_paletteReady && sig == _paletteSignature)
        {
            return false;
        }
        _paletteSignature = sig;
        _paletteReady = true;

        Color surface = tokens.Surface;
        Color messages = tokens.Series1;
        Color free = tokens.SurfaceMuted;
        _outlineColor = tokens.BorderStrong;
        _lineColor = tokens.TextMuted;

        Set(ContextWindowCellKind.System, tokens.Series2);
        Set(ContextWindowCellKind.Tools, tokens.Series3);
        Set(ContextWindowCellKind.Files, tokens.Series4);
        Set(ContextWindowCellKind.Summary, ContextWindowTokens.ResolveSummaryColor(tokens));
        Set(ContextWindowCellKind.Messages, messages);
        Set(ContextWindowCellKind.Free, free);
        Set(ContextWindowCellKind.FreeAfter, ContextWindowTokens.ResolveFreeAfterColor(tokens));
        _inks[(int)ContextWindowCellKind.Reserve] = ContextWindowCellInk.Outlined(free);
        _restColors[(int)ContextWindowCellKind.Reserve] = Color.Transparent;

        // A theme or accent change lands immediately (1:1 TKCode.Arc).
        for (int i = 0; i < Count; i++)
        {
            _cells[i].Moving = false;
        }
        return true;

        void Set(ContextWindowCellKind kind, Color color)
        {
            _inks[(int)kind] = ContextWindowCellInk.Fill(color);
            _restColors[(int)kind] = color;
        }
    }

    public void SetCaptions(string cellCaption, string thresholdCaption)
    {
        _cellCaptionText = cellCaption;
        _thresholdCaptionText = thresholdCaption;
    }

    public void SetBudgetBarShares(ReadOnlySpan<double> partTokens, double window, double threshold)
    {
        _thresholdRatio = Math.Clamp(threshold, 0.01, 1.0);
        if (window <= 0.0)
        {
            Array.Clear(_barShares);
            return;
        }
        double total = 0.0;
        for (int p = 0; p < PartCount; p++)
        {
            double v = p < partTokens.Length ? Math.Max(0.0, partTokens[p]) : 0.0;
            _barShares[p] = v;
            total += v;
        }
        double denom = Math.Max(window, total);
        if (denom > 0.0)
        {
            for (int p = 0; p < PartCount; p++)
            {
                _barShares[p] /= denom;
            }
        }
    }

    public void SetTooltip(int cellIndex, ContextWindowPart part, string title, string meta, string hint, bool pinned)
    {
        _hoveredCell = cellIndex;
        _tooltipPart = part;
        _tooltipTitle = title;
        _tooltipMeta = meta;
        _tooltipHint = hint;
        _isPinned = pinned;
    }

    public void ClearCellHover()
    {
        _hoveredCell = -1;
    }

    public void Apply(ContextWindowCellKind[] kinds, int thresholdRow, ContextWindowWave wave, int start, bool animate, ArcDesignTokens tokens)
    {
        SyncPalette(tokens);
        bool runWave = wave != ContextWindowWave.None && _hasLayout && animate;
        _thresholdRow = thresholdRow;
        for (int i = 0; i < Count; i++)
        {
            ref var cell = ref _cells[i];
            var kind = kinds[i];
            if (!runWave)
            {
                cell.Kind = kind;
                cell.Moving = false;
                continue;
            }
            if (cell.Kind == kind)
            {
                continue;
            }
            cell.From = InkAt(i, _now);
            cell.Kind = kind;
            cell.Start = _now + Delay(wave, i, start);
            cell.Moving = true;
        }
        _hasLayout = true;
    }

    /// <summary>Wave delay of cell <paramref name="index"/> counted from <paramref name="start"/> (1:1 TKCode.Arc).</summary>
    public static double Delay(ContextWindowWave wave, int index, int start) => wave switch
    {
        ContextWindowWave.Append => index <= start ? 0.0 : Math.Min(ContextWindowTokens.MaxWaveDelay, 0.009 * (index - start)),
        ContextWindowWave.Insert => index <= start ? 0.0 : Math.Min(ContextWindowTokens.MaxWaveDelay, 0.003 * (index - start)),
        ContextWindowWave.Relayout => 0.0014 * index,
        _ => 0.0,
    };

    public void BeginFold(int first, int count, bool animate)
    {
        for (int i = 0; i < Count; i++)
        {
            _cells[i].FoldDelay = -1.0;
        }
        if (count <= 0 || !animate)
        {
            _folding = false;
            return;
        }
        double step = count > 1 ? Math.Min(ContextWindowTokens.FoldStep, ContextWindowTokens.FoldSpread / (count - 1)) : 0.0;
        for (int i = 0; i < count && first + i < Count; i++)
        {
            _cells[first + i].FoldDelay = i * step;
        }
        _folding = true;
        _foldStart = _now;
        _foldEnd = _now + (count - 1) * step + ContextWindowTokens.FoldDuration;
    }

    public void EndFold()
    {
        if (!_folding) return;
        _folding = false;
        for (int i = 0; i < Count; i++)
        {
            _cells[i].FoldDelay = -1.0;
        }
    }

    public void SetHover(ContextWindowPart? part, bool animate)
    {
        if (_hoveredPart == part) return;
        _hoveredPart = part;
        for (int p = 0; p < PartCount; p++)
        {
            double target = part is null || (int)part.Value == p ? 1.0 : ContextWindowTokens.CellDimOpacity;
            if (animate)
            {
                _dims[p].To(target, _now, ContextWindowTokens.DimDuration);
            }
            else
            {
                _dims[p] = new ContextWindowDimTween(target);
            }
        }
    }

    public void Settle()
    {
        for (int i = 0; i < Count; i++)
        {
            _cells[i].Moving = false;
        }
        for (int p = 0; p < PartCount; p++)
        {
            _dims[p] = new ContextWindowDimTween(_dims[p].Target);
        }
    }

    public bool Advance(double dt)
    {
        _now += dt;
        return AnyMotion(_now);
    }

    private bool AnyMotion(double now)
    {
        if (_folding && now < _foldEnd) return true;
        for (int p = 0; p < PartCount; p++)
        {
            if (_dims[p].IsMoving(now)) return true;
        }
        for (int i = 0; i < Count; i++)
        {
            if (_cells[i].Moving && now < _cells[i].Start + ContextWindowTokens.ColorDuration) return true;
        }
        return false;
    }

    private ContextWindowCellInk InkAt(int index, double now)
    {
        ref var cell = ref _cells[index];
        var target = _inks[(int)cell.Kind];
        if (!cell.Moving) return target;
        double t = now - cell.Start;
        if (t >= ContextWindowTokens.ColorDuration)
        {
            cell.Moving = false;
            return target;
        }
        if (t <= 0.0) return cell.From;
        return ContextWindowCellInk.Lerp(cell.From, target, ContextWindowTokens.StandardEase(t / ContextWindowTokens.ColorDuration));
    }

    private double OpacityAt(int index, double now)
    {
        ref var cell = ref _cells[index];
        if (_folding && cell.FoldDelay >= 0.0)
        {
            return FoldOpacity(now - _foldStart - cell.FoldDelay);
        }
        return _dims[(int)PartOf(cell.Kind)].Value(now);
    }

    /// <summary>Fold keyframes at <paramref name="t"/> seconds into a cell's sweep (1 → 0.35 at 55% → 0.50).</summary>
    public static double FoldOpacity(double t)
    {
        if (t <= 0.0) return 1.0;
        if (t >= ContextWindowTokens.FoldDuration) return ContextWindowTokens.FoldEnd;
        double p = t / ContextWindowTokens.FoldDuration;
        if (p < ContextWindowTokens.FoldTurn)
        {
            return 1.0 + (ContextWindowTokens.FoldLow - 1.0) * ContextWindowTokens.StandardEase(p / ContextWindowTokens.FoldTurn);
        }
        return ContextWindowTokens.FoldLow + (ContextWindowTokens.FoldEnd - ContextWindowTokens.FoldLow)
            * ContextWindowTokens.StandardEase((p - ContextWindowTokens.FoldTurn) / (1.0 - ContextWindowTokens.FoldTurn));
    }

    public static ContextWindowPart PartOf(ContextWindowCellKind kind) => kind switch
    {
        ContextWindowCellKind.System => ContextWindowPart.System,
        ContextWindowCellKind.Tools => ContextWindowPart.Tools,
        ContextWindowCellKind.Files => ContextWindowPart.Files,
        ContextWindowCellKind.Summary => ContextWindowPart.Summary,
        ContextWindowCellKind.Messages => ContextWindowPart.Messages,
        ContextWindowCellKind.Reserve => ContextWindowPart.Reserve,
        _ => ContextWindowPart.Free,
    };

    public static float CellSizeFor(float width, float gap)
        => MathF.Max(0f, (width - (ContextWindowBudget.Columns - 1) * gap) / ContextWindowBudget.Columns);

    public static float GridHeightFor(float width, float gap, float thresholdRowHeight)
    {
        float cell = CellSizeFor(width, gap);
        return ContextWindowBudget.Rows * cell + ContextWindowBudget.Rows * gap + thresholdRowHeight;
    }

    private float GridTopOffset => _showBudgetBar ? ContextWindowTokens.BudgetBarHeight + ContextWindowTokens.BudgetBarGapTop : 0f;

    public Rect CellRect(int index, float width)
    {
        float gap = CellGap;
        float size = CellSizeFor(width, gap);
        int row = index / ContextWindowBudget.Columns;
        int col = index % ContextWindowBudget.Columns;
        float y = GridTopOffset + row * (size + gap);
        if (row >= _thresholdRow)
        {
            y += ContextWindowTokens.ThresholdRowHeight + gap;
        }
        return new Rect(col * (size + gap), y, size, size);
    }

    /// <summary>Hit-tests a surface-local point against the 200 cells, returning 0..199 or -1.</summary>
    public int HitTestCell(Point localPoint, float width)
    {
        if (width <= 0f) return -1;
        float gap = CellGap;
        float size = CellSizeFor(width, gap);
        if (size <= 0.5f) return -1;

        float stride = size + gap;
        float y = localPoint.Y - GridTopOffset;
        if (y < 0f || localPoint.X < 0f || localPoint.X > width) return -1;

        float thresholdTop = _thresholdRow * stride;
        float thresholdBottom = thresholdTop + ContextWindowTokens.ThresholdRowHeight + gap;
        int row;
        if (y < thresholdTop)
        {
            row = (int)(y / stride);
        }
        else if (y >= thresholdBottom)
        {
            float adjusted = y - (ContextWindowTokens.ThresholdRowHeight + gap);
            row = (int)(adjusted / stride);
        }
        else
        {
            return -1;
        }

        if (row < 0 || row >= ContextWindowBudget.Rows) return -1;
        int col = (int)(localPoint.X / stride);
        if (col < 0 || col >= ContextWindowBudget.Columns) return -1;

        int idx = row * ContextWindowBudget.Columns + col;
        var rect = CellRect(idx, width);
        // Allow slight gap tolerance (1px) for smooth hover feel
        return localPoint.X >= rect.X - 1f && localPoint.X <= rect.Right + 1f
            && localPoint.Y >= rect.Y - 1f && localPoint.Y <= rect.Bottom + 1f
            ? idx
            : -1;
    }

    public Size Measure(TextEngine textEngine, float availableWidth)
    {
        float width = float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : 402f;
        _lastSurfaceWidth = width;
        float gridH = GridHeightFor(width, CellGap, ContextWindowTokens.ThresholdRowHeight);
        EnsureCaptionLayouts(textEngine);
        float capW1 = _cellCaptionLayout?.Width ?? 0f;
        float capW2 = 14f + 6f + (_thresholdCaptionLayout?.Width ?? 0f);
        bool wrapCaption = capW1 + ContextWindowTokens.CaptionColumnGap + capW2 > width + 0.5f;
        float captionH = wrapCaption
            ? ContextWindowTokens.SmallLineHeight * 2f + ContextWindowTokens.CaptionRowGap
            : ContextWindowTokens.SmallLineHeight;
        float totalH = GridTopOffset + gridH + ContextWindowTokens.GridCaptionGap + captionH;
        return new Size(width, MathF.Ceiling(totalH));
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        SyncPalette(tokens);
        var dc = ctx.DrawingContext;
        float width = ctx.ContentBox.Width;
        if (width <= 1f) return;
        _lastSurfaceWidth = width;

        dc.Save();
        dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);
        double now = _now;

        // 1. Optional 5px proportional segmented token-budget meter bar
        if (_showBudgetBar)
        {
            PaintBudgetBar(dc, width, now, tokens);
        }

        // 2. 200-cell (20×10) OKLab waffle grid
        float gap = CellGap;
        float size = CellSizeFor(width, gap);
        float radius = MathF.Min(CellRadius, size * 0.5f);
        float thresholdH = ContextWindowTokens.ThresholdRowHeight;
        float gridTop = GridTopOffset;

        for (int i = 0; i < Count; i++)
        {
            int row = i / ContextWindowBudget.Columns;
            int col = i % ContextWindowBudget.Columns;
            float y = gridTop + row * (size + gap);
            if (row >= _thresholdRow)
            {
                y += thresholdH + gap;
            }
            var rect = new Rect(col * (size + gap), y, size, size);
            double opacity = OpacityAt(i, now);

            ref var cell = ref _cells[i];
            Color fill;
            float fillAlpha;
            float outline;
            if (cell.Moving && now < cell.Start + ContextWindowTokens.ColorDuration)
            {
                var ink = InkAt(i, now);
                fill = ink.ToRgb();
                fillAlpha = ink.Alpha;
                outline = ink.Outline;
            }
            else
            {
                cell.Moving = false;
                int kind = (int)cell.Kind;
                fill = _restColors[kind];
                fillAlpha = _inks[kind].Alpha;
                outline = _inks[kind].Outline;
            }

            float fa = (float)Math.Clamp(fillAlpha * opacity, 0.0, 1.0);
            if (fa > 0.004f)
            {
                dc.FillRoundRect(new RoundRect(rect, radius), ArcSpecialAiParts.WithAlpha(fill, fa));
            }
            float oa = (float)Math.Clamp(outline * opacity * _outlineColor.A, 0.0, 1.0);
            if (oa > 0.004f)
            {
                var inset = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(0f, rect.Width - 1f), MathF.Max(0f, rect.Height - 1f));
                float r = MathF.Max(0f, radius - 0.5f);
                dc.StrokeRoundRect(new RoundRect(inset, r), ArcSpecialAiParts.WithAlpha(_outlineColor, oa), s_outlineStroke);
            }

            // Crisp hover ring on directly hovered cell
            if (i == _hoveredCell)
            {
                var ringRect = new Rect(rect.X - 1f, rect.Y - 1f, rect.Width + 2f, rect.Height + 2f);
                dc.StrokeRoundRect(new RoundRect(ringRect, radius + 1f), tokens.Foreground, s_hoverRingStroke);
            }
        }

        // 3. Dashed compaction threshold line (3,2 dash, 1px TextMuted)
        float lineY = gridTop + _thresholdRow * (size + gap) + MathF.Floor(thresholdH * 0.5f) + 0.5f;
        dc.StrokePath(GetThresholdLinePath(width, lineY), _lineColor, s_thresholdStroke);

        // 4. Grid caption row ("Each cell is 5K tokens"  |  "--- Compacts at 80%")
        float gridH = GridHeightFor(width, gap, thresholdH);
        PaintCaptions(dc, ctx.TextEngine, width, gridTop + gridH + ContextWindowTokens.GridCaptionGap, tokens);

        // 5. Floating hover tooltip (drawn on top of grid when hovering a cell, 0 DOM rebuilds)
        if (_hoveredCell >= 0 && _hoveredCell < Count && _tooltipTitle.Length > 0)
        {
            PaintTooltip(dc, ctx.TextEngine, width, gridTop + gridH, tokens);
        }
        dc.Restore();
    }

    private void PaintBudgetBar(DrawingContext dc, float width, double now, ArcDesignTokens tokens)
    {
        const float h = ContextWindowTokens.BudgetBarHeight;
        float r = h * 0.5f;
        var trackRect = new Rect(0f, 0f, width, h);
        dc.FillRoundRect(new RoundRect(trackRect, r), tokens.SurfaceMuted);

        dc.Save();
        dc.ClipRoundRect(new RoundRect(trackRect, r));

        float x = 0f;
        for (int p = 0; p < 5; p++)
        {
            double share = _barShares[p];
            if (share <= 1e-6) continue;
            float segW = (float)(share * width);
            double op = _dims[p].Value(now);
            Color col = ArcSpecialAiParts.WithAlpha(_restColors[p], (float)Math.Clamp(op, 0.0, 1.0));
            dc.FillRect(new Rect(x, 0f, MathF.Max(1f, segW), h), col);
            x += segW;
        }

        // Reserve segment anchored at right end of bar
        double reserveShare = _barShares[(int)ContextWindowPart.Reserve];
        if (reserveShare > 1e-6)
        {
            float resW = (float)(reserveShare * width);
            double resOp = _dims[(int)ContextWindowPart.Reserve].Value(now);
            Color resCol = ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, (float)Math.Clamp(0.55 * resOp, 0.0, 1.0));
            dc.FillRect(new Rect(MathF.Max(0f, width - resW), 0f, resW, h), resCol);
        }

        dc.Restore();

        // Crisp threshold notch tick on the budget bar
        float tickX = Math.Clamp((float)(_thresholdRatio * width), 1f, width - 1f);
        dc.FillRect(new Rect(tickX - 0.75f, -1.5f, 1.5f, h + 3f), tokens.TextMuted);
    }

    private void PaintCaptions(DrawingContext dc, TextEngine textEngine, float width, float y, ArcDesignTokens tokens)
    {
        EnsureCaptionLayouts(textEngine);
        var mutedPaint = new Paint(tokens.TextMuted);

        float w1 = _cellCaptionLayout?.Width ?? 0f;
        float w2 = 14f + 6f + (_thresholdCaptionLayout?.Width ?? 0f);
        bool wrap = w1 + ContextWindowTokens.CaptionColumnGap + w2 > width + 0.5f;

        if (_cellCaptionLayout is not null && _cellCaptionText.Length > 0)
        {
            float ly = y + (ContextWindowTokens.SmallLineHeight - _cellCaptionLayout.Height) * 0.5f;
            _cellCaptionLayout.Paint(dc, new Point(0f, ly), mutedPaint);
        }

        float rightX = wrap ? 0f : MathF.Max(w1 + ContextWindowTokens.CaptionColumnGap, width - w2);
        float rightY = wrap ? y + ContextWindowTokens.SmallLineHeight + ContextWindowTokens.CaptionRowGap : y;

        // 14px dashed swatch line
        float dashY = rightY + MathF.Floor(ContextWindowTokens.SmallLineHeight * 0.5f) + 0.5f;
        dc.Save();
        dc.Translate(rightX, dashY);
        dc.StrokePath(s_captionDashPath, tokens.TextMuted, s_thresholdStroke);
        dc.Restore();

        if (_thresholdCaptionLayout is not null && _thresholdCaptionText.Length > 0)
        {
            float ly = rightY + (ContextWindowTokens.SmallLineHeight - _thresholdCaptionLayout.Height) * 0.5f;
            _thresholdCaptionLayout.Paint(dc, new Point(rightX + 20f, ly), mutedPaint);
        }
    }

    private void PaintTooltip(DrawingContext dc, TextEngine textEngine, float width, float gridBottom, ArcDesignTokens tokens)
    {
        EnsureTooltipLayouts(textEngine);
        if (_tooltipTitleLayout is null || _tooltipMetaLayout is null) return;

        const float padX = 10f;
        const float padY = 7f;
        const float swatch = 8f;
        const float swatchGap = 7f;
        float titleW = swatch + swatchGap + _tooltipTitleLayout.Width;
        float metaW = _tooltipMetaLayout.Width;
        float hintW = _tooltipHintLayout is not null && _tooltipHint.Length > 0 ? _tooltipHintLayout.Width : 0f;
        float contentW = MathF.Max(titleW, MathF.Max(metaW, hintW));
        float boxW = MathF.Min(width - 4f, contentW + padX * 2f);
        bool hasHint = _tooltipHintLayout is not null && _tooltipHint.Length > 0;
        float boxH = padY * 2f + _tooltipTitleLayout.Height + 2f + _tooltipMetaLayout.Height + (hasHint ? 3f + _tooltipHintLayout!.Height : 0f);

        var cellRect = CellRect(_hoveredCell, width);
        float tx = cellRect.X + cellRect.Width * 0.5f - boxW * 0.5f;
        tx = Math.Clamp(tx, 2f, MathF.Max(2f, width - boxW - 2f));
        float ty = cellRect.Y - boxH - 8f;
        if (ty < 2f)
        {
            ty = MathF.Min(gridBottom - boxH - 2f, cellRect.Bottom + 8f);
        }

        var boxRect = new Rect(tx, ty, boxW, boxH);
        var boxRr = new RoundRect(boxRect, 8f);

        // Subtle elevation shadow + OKLCH surface card
        var shadowRect = new Rect(tx, ty + 2f, boxW, boxH);
        dc.FillRoundRect(new RoundRect(shadowRect, 8f), ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.10f));
        dc.FillRoundRect(boxRr, tokens.Surface);
        dc.StrokeRoundRect(boxRr, tokens.BorderStrong, s_tooltipBorderStroke);

        float cy = ty + padY;
        float sx = tx + padX;
        var swRect = new Rect(sx, cy + (_tooltipTitleLayout.Height - swatch) * 0.5f, swatch, swatch);
        if (_tooltipPart == ContextWindowPart.Reserve)
        {
            dc.StrokeRoundRect(new RoundRect(swRect, 2f), _outlineColor, s_outlineStroke);
        }
        else
        {
            var kind = _tooltipPart == ContextWindowPart.Free ? ContextWindowCellKind.Free : (ContextWindowCellKind)_tooltipPart;
            dc.FillRoundRect(new RoundRect(swRect, 2f), _restColors[(int)kind]);
        }

        _tooltipTitleLayout.Paint(dc, new Point(sx + swatch + swatchGap, cy), new Paint(tokens.Foreground));
        cy += _tooltipTitleLayout.Height + 2f;
        _tooltipMetaLayout.Paint(dc, new Point(sx, cy), new Paint(tokens.TextSecondary));
        if (hasHint)
        {
            cy += _tooltipMetaLayout.Height + 3f;
            _tooltipHintLayout!.Paint(dc, new Point(sx, cy), new Paint(_isPinned ? tokens.Accent : tokens.TextMuted));
        }
    }

    private void EnsureCaptionLayouts(TextEngine engine)
    {
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _cellCaptionLayout = null;
            _thresholdCaptionLayout = null;
            _tooltipTitleLayout = null;
            _tooltipMetaLayout = null;
            _tooltipHintLayout = null;
        }
        if (_cellCaptionLayout is null || !string.Equals(_cellCaptionCached, _cellCaptionText, StringComparison.Ordinal))
        {
            _cellCaptionCached = _cellCaptionText;
            _cellCaptionLayout = ContextWindowTextHelper.Create(
                engine, _cellCaptionText, ContextWindowTokens.SmallFontSize, FontWeight.Normal,
                ContextWindowTokens.SmallLetterSpacing, tabular: true);
        }
        if (_thresholdCaptionLayout is null || !string.Equals(_thresholdCaptionCached, _thresholdCaptionText, StringComparison.Ordinal))
        {
            _thresholdCaptionCached = _thresholdCaptionText;
            _thresholdCaptionLayout = ContextWindowTextHelper.Create(
                engine, _thresholdCaptionText, ContextWindowTokens.SmallFontSize, FontWeight.Normal,
                ContextWindowTokens.SmallLetterSpacing, tabular: true);
        }
    }

    private void EnsureTooltipLayouts(TextEngine engine)
    {
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _tooltipTitleLayout = null;
            _tooltipMetaLayout = null;
            _tooltipHintLayout = null;
        }
        if (_tooltipTitleLayout is null || !string.Equals(_tooltipTitleCached, _tooltipTitle, StringComparison.Ordinal))
        {
            _tooltipTitleCached = _tooltipTitle;
            _tooltipTitleLayout = ContextWindowTextHelper.Create(
                engine, _tooltipTitle, 12f, FontWeight.SemiBold, -0.10f, tabular: false);
        }
        if (_tooltipMetaLayout is null || !string.Equals(_tooltipMetaCached, _tooltipMeta, StringComparison.Ordinal))
        {
            _tooltipMetaCached = _tooltipMeta;
            _tooltipMetaLayout = ContextWindowTextHelper.Create(
                engine, _tooltipMeta, 11.5f, FontWeight.Normal, -0.08f, tabular: true);
        }
        if (_tooltipHintLayout is null || !string.Equals(_tooltipHintCached, _tooltipHint, StringComparison.Ordinal))
        {
            _tooltipHintCached = _tooltipHint;
            _tooltipHintLayout = ContextWindowTextHelper.Create(
                engine, _tooltipHint, 10.5f, FontWeight.Medium, -0.05f, tabular: false);
        }
    }

    private static uint ComputeSignature(ArcDesignTokens t)
    {
        unchecked
        {
            uint h = 2166136261u;
            h = (h ^ Pack(t.Surface)) * 16777619u;
            h = (h ^ Pack(t.SurfaceMuted)) * 16777619u;
            h = (h ^ Pack(t.BorderStrong)) * 16777619u;
            h = (h ^ Pack(t.TextMuted)) * 16777619u;
            h = (h ^ Pack(t.Series1)) * 16777619u;
            h = (h ^ Pack(t.Series2)) * 16777619u;
            h = (h ^ Pack(t.Series3)) * 16777619u;
            h = (h ^ Pack(t.Series4)) * 16777619u;
            return h;
        }
    }

    private static uint Pack(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>
/// Retained header readout renderer (1:1 port of official <c>TKCode.Arc.ContextWindowReadout</c>):
/// 36px display rolling token count, baseline-aligned (or wrapped) "of 1M tokens", and second line
/// "44% used · 500K free" with warning/critical threshold tinting. Rebuilds text layouts ONLY when
/// the formatted display key changes.
/// </summary>
internal sealed class ContextWindowReadoutEngine
{
    private double _used;
    private double _window;
    private long _usedKey = long.MinValue;
    private long _percentKey = long.MinValue;
    private string _ofText = string.Empty;
    private string _usedWord = string.Empty;
    private string _freeText = string.Empty;
    private bool _isWarning;
    private bool _isOver;
    private bool _wrapOf;
    private bool _textsDirty = true;

    private TextEngine? _engine;
    private TextLayout? _numberLayout;
    private TextLayout? _ofLayout;
    private TextLayout? _percentLayout;
    private TextLayout? _usedLabelLayout;
    private TextLayout? _freeLayout;

    public string NumberText { get; private set; } = "0";
    public string PercentText { get; private set; } = "0%";
    public string OfText => _ofText;
    public string FreeText => _freeText;

    public bool SetTexts(string ofText, string usedWord, string freeText, bool isWarning, bool isOver)
    {
        bool changed = !string.Equals(ofText, _ofText, StringComparison.Ordinal)
            || !string.Equals(usedWord, _usedWord, StringComparison.Ordinal)
            || !string.Equals(freeText, _freeText, StringComparison.Ordinal)
            || _isWarning != isWarning
            || _isOver != isOver;
        if (!changed) return false;
        _ofText = ofText;
        _usedWord = usedWord;
        _freeText = freeText;
        _isWarning = isWarning;
        _isOver = isOver;
        _textsDirty = true;
        return true;
    }

    /// <summary>Updates rolling display numbers; returns true if the visible string actually changed.</summary>
    public bool Show(double used, double window)
    {
        _used = used;
        _window = window;
        long usedKey = ContextWindowFormat.TokensKey(used);
        long percentKey = ContextWindowFormat.HeaderPercent(used, window);
        if (usedKey == _usedKey && percentKey == _percentKey && _numberLayout is not null)
        {
            return false;
        }
        if (usedKey != _usedKey || _numberLayout is null)
        {
            _usedKey = usedKey;
            NumberText = ContextWindowFormat.Tokens(used);
            _numberLayout = null;
        }
        if (percentKey != _percentKey || _percentLayout is null)
        {
            _percentKey = percentKey;
            PercentText = ContextWindowFormat.HeaderPercentText(used, window);
            _percentLayout = null;
        }
        return true;
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureLayouts(engine);
        float firstW = _numberLayout!.Width + ContextWindowTokens.ReadoutNumberGap + _ofLayout!.Width;
        _wrapOf = float.IsFinite(availableWidth) && firstW > availableWidth + 0.5f;
        float w = _wrapOf ? MathF.Max(_numberLayout.Width, _ofLayout.Width) : firstW;
        float secondW = _percentLayout!.Width + ContextWindowTokens.ReadoutPartGap
            + _usedLabelLayout!.Width + ContextWindowTokens.ReadoutPartGap
            + ContextWindowTokens.ReadoutDotSize + ContextWindowTokens.ReadoutPartGap
            + _freeLayout!.Width;
        w = MathF.Max(w, secondW);
        float h = ContextWindowTokens.ReadoutNumberLineHeight
            + (_wrapOf ? ContextWindowTokens.ReadoutLineGap + ContextWindowTokens.BodyLineHeight : 0f)
            + ContextWindowTokens.ReadoutLineGap + ContextWindowTokens.BodyLineHeight;
        return new Size(MathF.Ceiling(w), MathF.Ceiling(h));
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        EnsureLayouts(ctx.TextEngine);
        var dc = ctx.DrawingContext;
        float availW = ctx.ContentBox.Width;
        dc.Save();
        dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);
        float firstW = _numberLayout!.Width + ContextWindowTokens.ReadoutNumberGap + _ofLayout!.Width;
        bool wrapOf = availW > 1f && firstW > availW + 0.5f;

        Color numColor = _isOver ? tokens.Danger : tokens.Foreground;
        Color pctColor = _isOver ? tokens.Danger : _isWarning ? tokens.Warning : tokens.TextSecondary;

        float numOffsetY = MathF.Max(0f, (ContextWindowTokens.ReadoutNumberLineHeight - _numberLayout.Height) * 0.5f);
        _numberLayout.Paint(dc, new Point(0f, numOffsetY), new Paint(numColor));

        float y;
        if (wrapOf)
        {
            float ofOffsetY = ContextWindowTokens.ReadoutNumberLineHeight + ContextWindowTokens.ReadoutLineGap
                + (ContextWindowTokens.BodyLineHeight - _ofLayout.Height) * 0.5f;
            _ofLayout.Paint(dc, new Point(0f, ofOffsetY), new Paint(tokens.TextSecondary));
            y = ContextWindowTokens.ReadoutNumberLineHeight + ContextWindowTokens.ReadoutLineGap
                + ContextWindowTokens.BodyLineHeight + ContextWindowTokens.ReadoutLineGap;
        }
        else
        {
            float numBaseline = numOffsetY + (_numberLayout.FirstBaseline > 0f ? _numberLayout.FirstBaseline : _numberLayout.Height * 0.8f);
            float ofBaseline = _ofLayout.FirstBaseline > 0f ? _ofLayout.FirstBaseline : _ofLayout.Height * 0.8f;
            float ofY = numBaseline - ofBaseline;
            _ofLayout.Paint(dc, new Point(_numberLayout.Width + ContextWindowTokens.ReadoutNumberGap, ofY), new Paint(tokens.TextSecondary));
            y = ContextWindowTokens.ReadoutNumberLineHeight + ContextWindowTokens.ReadoutLineGap;
        }

        float lineY = y + (ContextWindowTokens.BodyLineHeight - _percentLayout!.Height) * 0.5f;
        float x = 0f;
        _percentLayout.Paint(dc, new Point(x, lineY), new Paint(pctColor));
        x += _percentLayout.Width + ContextWindowTokens.ReadoutPartGap;

        _usedLabelLayout!.Paint(dc, new Point(x, y + (ContextWindowTokens.BodyLineHeight - _usedLabelLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        x += _usedLabelLayout.Width + ContextWindowTokens.ReadoutPartGap;

        float dotY = y + (ContextWindowTokens.BodyLineHeight - ContextWindowTokens.ReadoutDotSize) * 0.5f;
        dc.FillEllipse(new Rect(x, dotY, ContextWindowTokens.ReadoutDotSize, ContextWindowTokens.ReadoutDotSize), tokens.TextMuted);
        x += ContextWindowTokens.ReadoutDotSize + ContextWindowTokens.ReadoutPartGap;

        _freeLayout!.Paint(dc, new Point(x, y + (ContextWindowTokens.BodyLineHeight - _freeLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        dc.Restore();
    }

    private void EnsureLayouts(TextEngine engine)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _numberLayout = null;
            _percentLayout = null;
            _textsDirty = true;
        }
        if (_textsDirty)
        {
            _textsDirty = false;
            _ofLayout = ContextWindowTextHelper.Create(
                engine, _ofText, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                ContextWindowTokens.BodyLetterSpacing, tabular: false);
            _usedLabelLayout = ContextWindowTextHelper.Create(
                engine, _usedWord, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                ContextWindowTokens.BodyLetterSpacing, tabular: false);
            _freeLayout = ContextWindowTextHelper.Create(
                engine, _freeText, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                ContextWindowTokens.BodyLetterSpacing, tabular: true);
        }
        _numberLayout ??= ContextWindowTextHelper.Create(
            engine, NumberText, ContextWindowTokens.ReadoutNumberSize, FontWeight.Normal,
            ContextWindowTokens.ReadoutNumberLetterSpacing, tabular: true, display: true);
        _percentLayout ??= ContextWindowTextHelper.Create(
            engine, PercentText, ContextWindowTokens.BodyFontSize, _isWarning || _isOver ? FontWeight.Medium : FontWeight.Normal,
            ContextWindowTokens.BodyLetterSpacing, tabular: true);
    }
}

/// <summary>
/// Retained 7-row legend renderer (1:1 port of official <c>TKCode.Arc.ContextWindowLegendRow</c> × 7):
/// 34px rows with 10px swatches (outlined for Output reserve), ellipsis labels, right-aligned rolling
/// tabular tokens and percentages, "No summary yet" placeholder, subtle/strong bottom dividers,
/// 160ms hover dimming to 0.45, and direct pointer hit-testing for hover/click category isolation.
/// </summary>
internal sealed class ContextWindowLegendEngine
{
    private const int PartCount = 7;
    private static readonly Stroke s_swatchOutline = new(1f);

    private struct RowState
    {
        public string Label;
        public string? Placeholder;
        public long TokensKey;
        public long PercentKey;
        public string TokensText;
        public string PercentText;
        public double Value;
        public double Window;
        public ContextWindowDimTween Dim;
        public TextLayout? LabelLayout;
        public float LabelMaxW;
        public TextLayout? TokensLayout;
        public TextLayout? PercentLayout;
    }

    private readonly RowState[] _rows = new RowState[PartCount];
    private TextEngine? _engine;
    private double _now;
    private ContextWindowPart? _hovered;
    private ContextWindowPart? _pinned;

    public ContextWindowLegendEngine()
    {
        for (int p = 0; p < PartCount; p++)
        {
            _rows[p] = new RowState
            {
                Label = string.Empty,
                TokensKey = long.MinValue,
                PercentKey = long.MinValue,
                TokensText = string.Empty,
                PercentText = string.Empty,
                Dim = new ContextWindowDimTween(1.0),
            };
        }
    }

    public bool IsMoving => AnyDimMoving(_now);
    public ContextWindowPart? HoveredPart => _hovered;
    public ContextWindowPart? PinnedPart => _pinned;

    public string TokensTextOf(ContextWindowPart part) => _rows[(int)part].TokensText;
    public string PercentTextOf(ContextWindowPart part) => _rows[(int)part].PercentText;
    public string LabelOf(ContextWindowPart part) => _rows[(int)part].Label;
    public bool IsEmpty(ContextWindowPart part) => _rows[(int)part].Placeholder is not null;
    public bool IsDimmed(ContextWindowPart part) => _rows[(int)part].Dim.Target < 0.99;
    public double DimOpacityOf(ContextWindowPart part) => _rows[(int)part].Dim.Value(_now);

    public void SetLabels(ContextWindowLabels labels)
    {
        SetLabel(ContextWindowPart.System, labels.SystemPrompt);
        SetLabel(ContextWindowPart.Tools, labels.Tools);
        SetLabel(ContextWindowPart.Files, labels.Files);
        SetLabel(ContextWindowPart.Summary, labels.Summary);
        SetLabel(ContextWindowPart.Messages, labels.Messages);
        SetLabel(ContextWindowPart.Free, labels.Free);
        SetLabel(ContextWindowPart.Reserve, labels.Reserve);
    }

    private void SetLabel(ContextWindowPart part, string text)
    {
        ref var row = ref _rows[(int)part];
        if (!string.Equals(row.Label, text, StringComparison.Ordinal))
        {
            row.Label = text;
            row.LabelLayout = null;
        }
    }

    public void SetPlaceholder(ContextWindowPart part, string? placeholder)
    {
        ref var row = ref _rows[(int)part];
        if (string.Equals(row.Placeholder, placeholder, StringComparison.Ordinal)) return;
        row.Placeholder = placeholder;
        row.TokensKey = long.MinValue;
        row.PercentKey = long.MinValue;
        Show(part, row.Value, row.Window);
    }

    /// <summary>Updates a row's rolling value; returns true if the visible text changed.</summary>
    public bool Show(ContextWindowPart part, double tokens, double window)
    {
        ref var row = ref _rows[(int)part];
        row.Value = tokens;
        row.Window = window;

        long tokKey = row.Placeholder is not null ? long.MaxValue : ContextWindowFormat.TokensKey(tokens);
        long pctKey = row.Placeholder is not null ? long.MaxValue : ContextWindowFormat.LegendPercentKey(tokens, window);
        if (tokKey == row.TokensKey && pctKey == row.PercentKey && row.TokensLayout is not null)
        {
            return false;
        }

        if (tokKey != row.TokensKey || row.TokensLayout is null)
        {
            row.TokensKey = tokKey;
            row.TokensText = row.Placeholder ?? ContextWindowFormat.Tokens(tokens);
            row.TokensLayout = null;
        }
        if (pctKey != row.PercentKey || row.PercentLayout is null)
        {
            row.PercentKey = pctKey;
            row.PercentText = row.Placeholder is not null ? string.Empty : ContextWindowFormat.LegendPercent(tokens, window);
            row.PercentLayout = null;
        }
        return true;
    }

    public void SetHighlight(ContextWindowPart? hovered, ContextWindowPart? pinned, bool animate)
    {
        _hovered = hovered;
        _pinned = pinned;
        var active = hovered ?? pinned;
        for (int p = 0; p < PartCount; p++)
        {
            double target = active is null || (int)active.Value == p ? 1.0 : ContextWindowTokens.RowDimOpacity;
            if (animate)
            {
                _rows[p].Dim.To(target, _now, ContextWindowTokens.DimDuration);
            }
            else
            {
                _rows[p].Dim = new ContextWindowDimTween(target);
            }
        }
    }

    public void Settle()
    {
        for (int p = 0; p < PartCount; p++)
        {
            _rows[p].Dim = new ContextWindowDimTween(_rows[p].Dim.Target);
        }
    }

    public bool Advance(double dt)
    {
        _now += dt;
        return AnyDimMoving(_now);
    }

    private bool AnyDimMoving(double now)
    {
        for (int p = 0; p < PartCount; p++)
        {
            if (_rows[p].Dim.IsMoving(now)) return true;
        }
        return false;
    }

    public ContextWindowPart? HitTestRow(Point localPoint, float width)
    {
        if (localPoint.X < 0f || localPoint.X > width || localPoint.Y < 0f) return null;
        int idx = (int)(localPoint.Y / ContextWindowTokens.LegendRowHeight);
        return idx >= 0 && idx < PartCount ? (ContextWindowPart)idx : null;
    }

    public Size Measure(float availableWidth, bool stacked)
    {
        float w = stacked
            ? (float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : ContextWindowTokens.LegendWidth)
            : ContextWindowTokens.LegendWidth;
        return new Size(w, PartCount * ContextWindowTokens.LegendRowHeight);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ContextWindowGridEngine grid, ArcDesignTokens tokens)
    {
        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        float width = ctx.ContentBox.Width;
        if (width <= 1f) return;

        dc.Save();
        dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);

        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            for (int p = 0; p < PartCount; p++)
            {
                _rows[p].LabelLayout = null;
                _rows[p].TokensLayout = null;
                _rows[p].PercentLayout = null;
            }
        }

        const float rowH = ContextWindowTokens.LegendRowHeight;
        const float gap = ContextWindowTokens.LegendColumnGap;
        const float swSize = ContextWindowTokens.SwatchSize;
        const float pctW = ContextWindowTokens.PercentColumnWidth;

        for (int p = 0; p < PartCount; p++)
        {
            ref var row = ref _rows[p];
            var part = (ContextWindowPart)p;
            float y = p * rowH;
            float opacity = (float)Math.Clamp(row.Dim.Value(_now), 0.0, 1.0);

            // Subtle hover or pinned row highlight pill
            bool isHighlighted = _hovered == part || _pinned == part;
            if (isHighlighted)
            {
                var bgRect = new Rect(-6f, y + 2f, width + 12f, rowH - 5f);
                float tintAlpha = _pinned == part ? 0.85f : 0.55f;
                dc.FillRoundRect(new RoundRect(bgRect, 6f), ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tintAlpha));
            }

            // Ensure token & percent layouts
            row.TokensLayout ??= ContextWindowTextHelper.Create(
                engine, row.TokensText, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                ContextWindowTokens.BodyLetterSpacing, tabular: true);
            row.PercentLayout ??= ContextWindowTextHelper.Create(
                engine, row.PercentText, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                ContextWindowTokens.BodyLetterSpacing, tabular: true);

            float tokW = row.TokensLayout.Width;
            float labelX = swSize + gap;
            float rightZoneW = tokW + gap + pctW;
            float maxLabelW = MathF.Max(20f, width - labelX - gap - rightZoneW);
            if (row.LabelLayout is null || MathF.Abs(row.LabelMaxW - maxLabelW) > 1f)
            {
                row.LabelMaxW = maxLabelW;
                row.LabelLayout = ContextWindowTextHelper.Create(
                    engine, row.Label, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                    ContextWindowTokens.BodyLetterSpacing, tabular: false,
                    maxWidth: maxLabelW, maxLines: 1, ellipsis: true);
            }

            // 1. Swatch (10×10, radius 3; Reserve is outlined)
            float swY = y + (rowH - swSize) * 0.5f;
            var swRect = new Rect(0f, swY, swSize, swSize);
            if (part == ContextWindowPart.Reserve)
            {
                var inset = new Rect(swRect.X + 0.5f, swRect.Y + 0.5f, swSize - 1f, swSize - 1f);
                dc.StrokeRoundRect(new RoundRect(inset, ContextWindowTokens.SwatchRadius - 0.5f),
                    ArcSpecialAiParts.WithAlpha(grid.OutlineColor(tokens), opacity), s_swatchOutline);
            }
            else
            {
                var kind = part == ContextWindowPart.Free ? ContextWindowCellKind.Free : (ContextWindowCellKind)p;
                dc.FillRoundRect(new RoundRect(swRect, ContextWindowTokens.SwatchRadius),
                    ArcSpecialAiParts.WithAlpha(grid.ColorOf(kind, tokens), opacity));
            }

            // 2. Label
            float lblY = y + (rowH - row.LabelLayout.Height) * 0.5f;
            row.LabelLayout.Paint(dc, new Point(labelX, lblY), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, opacity)));

            // 3. Tokens (right-aligned before percent column; muted when empty/placeholder)
            float tokX = width - pctW - gap - tokW;
            float tokY = y + (rowH - row.TokensLayout.Height) * 0.5f;
            Color tokCol = row.Placeholder is not null ? tokens.TextMuted : tokens.Foreground;
            row.TokensLayout.Paint(dc, new Point(tokX, tokY), new Paint(ArcSpecialAiParts.WithAlpha(tokCol, opacity)));

            // 4. Percent (right-aligned in 47.6px column)
            if (row.PercentText.Length > 0)
            {
                float px = width - row.PercentLayout.Width;
                float py = y + (rowH - row.PercentLayout.Height) * 0.5f;
                row.PercentLayout.Paint(dc, new Point(px, py), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, opacity)));
            }

            // 5. Divider (1px bottom hairline: Border under Messages, none under Reserve, BorderSubtle elsewhere)
            if (part != ContextWindowPart.Reserve)
            {
                Color divCol = part == ContextWindowPart.Messages ? tokens.Border : tokens.BorderSubtle;
                dc.FillRect(new Rect(0f, y + rowH - 1f, width, 1f), ArcSpecialAiParts.WithAlpha(divCol, opacity));
            }
        }
        dc.Restore();
    }
}

/// <summary>
/// Retained status line renderer (1:1 port of official <c>TKCode.Arc.ContextWindowStatusLine</c>):
/// 15px tone icon + 8px gap + wrapped 14px secondary text, crossfading on change (100ms fade-out,
/// 160ms +3px rise fade-in on StandardEase) with zero DOM rebuilds.
/// </summary>
internal sealed class ContextWindowStatusEngine
{
    private string _text = string.Empty;
    private ContextWindowTone _tone = ContextWindowTone.Info;
    private string _prevText = string.Empty;
    private ContextWindowTone _prevTone = ContextWindowTone.Info;
    private double _elapsed = 10.0;
    private bool _animating;

    private TextEngine? _engine;
    private TextLayout? _curLayout;
    private float _curMaxW;
    private TextLayout? _prevLayout;
    private float _prevMaxW;

    public string Text => _text;
    public ContextWindowTone Tone => _tone;
    public bool IsAnimating => _animating;

    public void Show(string text, ContextWindowTone tone, bool animate)
    {
        if (string.Equals(_text, text, StringComparison.Ordinal) && _tone == tone)
        {
            return;
        }
        if (animate && _text.Length > 0)
        {
            _prevText = _text;
            _prevTone = _tone;
            _prevLayout = _curLayout;
            _prevMaxW = _curMaxW;
            _elapsed = 0.0;
            _animating = true;
        }
        else
        {
            _prevText = string.Empty;
            _prevLayout = null;
            _animating = false;
            _elapsed = 10.0;
        }
        _text = text;
        _tone = tone;
        _curLayout = null;
    }

    public void Settle()
    {
        _animating = false;
        _prevText = string.Empty;
        _prevLayout = null;
        _elapsed = 10.0;
    }

    public bool Advance(double dt)
    {
        if (!_animating) return false;
        _elapsed += dt;
        if (_elapsed >= ContextWindowTokens.StatusEnterDuration)
        {
            Settle();
            return false;
        }
        return true;
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : 400f;
        float textW = MathF.Max(20f, w - ContextWindowTokens.StatusIconSize - ContextWindowTokens.StatusGap);
        EnsureCurrentLayout(engine, textW);
        float h = MathF.Max(ContextWindowTokens.BodyLineHeight, _curLayout?.Height ?? ContextWindowTokens.BodyLineHeight);
        return new Size(w, MathF.Ceiling(h));
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float textW = MathF.Max(20f, w - ContextWindowTokens.StatusIconSize - ContextWindowTokens.StatusGap);

        dc.Save();
        dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);

        if (!ReferenceEquals(_engine, ctx.TextEngine))
        {
            _engine = ctx.TextEngine;
            _curLayout = null;
            _prevLayout = null;
        }

        // Exiting previous status (fades out over 100ms)
        if (_animating && _prevText.Length > 0 && _elapsed < ContextWindowTokens.StatusExitDuration)
        {
            float exitAlpha = (float)(1.0 - ContextWindowTokens.StandardEase(_elapsed / ContextWindowTokens.StatusExitDuration));
            if (exitAlpha > 0.01f)
            {
                if (_prevLayout is null || MathF.Abs(_prevMaxW - textW) > 1f)
                {
                    _prevMaxW = textW;
                    _prevLayout = ContextWindowTextHelper.Create(
                        ctx.TextEngine, _prevText, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                        ContextWindowTokens.BodyLetterSpacing, tabular: false, maxWidth: textW, maxLines: 3);
                }
                DrawRow(dc, _prevTone, _prevLayout, 0f, exitAlpha, tokens);
            }
        }

        // Entering / steady current status (160ms fade-in + 3px rise)
        EnsureCurrentLayout(ctx.TextEngine, textW);
        if (_curLayout is not null && _text.Length > 0)
        {
            float alpha = 1f;
            float offsetY = 0f;
            if (_animating)
            {
                double e = ContextWindowTokens.StandardEase(Math.Clamp(_elapsed / ContextWindowTokens.StatusEnterDuration, 0.0, 1.0));
                alpha = (float)e;
                offsetY = (float)((1.0 - e) * ContextWindowTokens.StatusEnterOffset);
            }
            DrawRow(dc, _tone, _curLayout, offsetY, alpha, tokens);
        }
        dc.Restore();
    }

    private static void DrawRow(DrawingContext dc, ContextWindowTone tone, TextLayout layout, float offsetY, float alpha, ArcDesignTokens tokens)
    {
        float rowH = MathF.Max(ContextWindowTokens.BodyLineHeight, layout.Height);
        float iconY = offsetY + (rowH - ContextWindowTokens.StatusIconSize) * 0.5f;
        Color iconColor = ArcSpecialAiParts.WithAlpha(ContextWindowIcons.ColorOf(tone, tokens), alpha);
        var svg = ContextWindowIcons.IconOf(tone);
        svg.Draw(dc, new Rect(0f, iconY, ContextWindowTokens.StatusIconSize, ContextWindowTokens.StatusIconSize),
            new SvgRenderOptions { CurrentColor = iconColor });

        float textY = offsetY + (rowH - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(ContextWindowTokens.StatusIconSize + ContextWindowTokens.StatusGap, textY),
            new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha)));
    }

    private void EnsureCurrentLayout(TextEngine engine, float textW)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _curLayout = null;
        }
        if (_curLayout is null || MathF.Abs(_curMaxW - textW) > 1f)
        {
            _curMaxW = textW;
            _curLayout = ContextWindowTextHelper.Create(
                engine, _text, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
                ContextWindowTokens.BodyLetterSpacing, tabular: false, maxWidth: textW, maxLines: 3);
        }
    }
}

/// <summary>
/// Retained model pill interior renderer (1:1 port of official <c>TKCode.Arc.ContextWindowModelPill</c>):
/// optional 16px SVG mark, medium model name, muted tabular window ("1M"), and 15px chevron flipping
/// 0° ↔ 180° on the 580ms CSS spring curve.
/// </summary>
internal sealed class ContextWindowModelPillEngine
{
    private SvgDocument? _mark;
    private Color? _markColor;
    private string _name = string.Empty;
    private string _windowText = string.Empty;
    private bool _isOpen;
    private double _chevronFrom;
    private double _chevronTo;
    private double _chevronElapsed = 10.0;
    private bool _chevronAnimating;

    private TextEngine? _engine;
    private TextLayout? _nameLayout;
    private TextLayout? _windowLayout;

    public string Name => _name;
    public string WindowText => _windowText;
    public bool IsAnimating => _chevronAnimating;

    public bool Update(ContextWindowModel? model, bool isOpen, bool animate)
    {
        string nextName = model?.Name ?? string.Empty;
        string nextWin = model is null ? string.Empty : ContextWindowFormat.Tokens(model.WindowTokens);
        bool layoutChanged = !ReferenceEquals(_mark, model?.Mark)
            || !string.Equals(_name, nextName, StringComparison.Ordinal)
            || !string.Equals(_windowText, nextWin, StringComparison.Ordinal);

        _mark = model?.Mark;
        _markColor = model?.MarkColor;
        if (!string.Equals(_name, nextName, StringComparison.Ordinal))
        {
            _name = nextName;
            _nameLayout = null;
        }
        if (!string.Equals(_windowText, nextWin, StringComparison.Ordinal))
        {
            _windowText = nextWin;
            _windowLayout = null;
        }

        if (_isOpen != isOpen)
        {
            double curAngle = CurrentChevronDegrees();
            _isOpen = isOpen;
            double target = isOpen ? 180.0 : 0.0;
            if (animate)
            {
                _chevronFrom = curAngle;
                _chevronTo = target;
                _chevronElapsed = 0.0;
                _chevronAnimating = true;
            }
            else
            {
                _chevronFrom = target;
                _chevronTo = target;
                _chevronElapsed = 10.0;
                _chevronAnimating = false;
            }
        }

        return layoutChanged;
    }

    public void Settle()
    {
        _chevronFrom = _chevronTo;
        _chevronElapsed = 10.0;
        _chevronAnimating = false;
    }

    public bool Advance(double dt)
    {
        if (!_chevronAnimating) return false;
        _chevronElapsed += dt;
        if (_chevronElapsed >= ContextWindowTokens.ChevronSpringDuration)
        {
            Settle();
            return false;
        }
        return true;
    }

    public double CurrentChevronDegrees()
    {
        if (!_chevronAnimating) return _chevronTo;
        double t = Math.Clamp(_chevronElapsed / ContextWindowTokens.ChevronSpringDuration, 0.0, 1.0);
        return _chevronFrom + (_chevronTo - _chevronFrom) * ContextWindowTokens.CssSpringEase(t);
    }

    public Size Measure(TextEngine engine)
    {
        EnsureLayouts(engine);
        float w = 0f;
        if (_mark is not null)
        {
            w += ContextWindowTokens.PillMarkSize + ContextWindowTokens.PillGap;
        }
        w += (_nameLayout?.Width ?? 0f) + ContextWindowTokens.PillGap
            + (_windowLayout?.Width ?? 0f) + ContextWindowTokens.PillGap
            + ContextWindowTokens.ChevronSize;
        return new Size(MathF.Ceiling(w), ContextWindowTokens.BodyLineHeight);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        EnsureLayouts(ctx.TextEngine);
        var dc = ctx.DrawingContext;
        float h = ctx.ContentBox.Height;
        float x = 0f;

        dc.Save();
        dc.Translate(ctx.ContentBox.X, ctx.ContentBox.Y);

        if (_mark is not null)
        {
            float my = (h - ContextWindowTokens.PillMarkSize) * 0.5f;
            Color tint = _markColor ?? tokens.Foreground;
            _mark.Draw(dc, new Rect(x, my, ContextWindowTokens.PillMarkSize, ContextWindowTokens.PillMarkSize),
                new SvgRenderOptions { CurrentColor = tint });
            x += ContextWindowTokens.PillMarkSize + ContextWindowTokens.PillGap;
        }

        if (_nameLayout is not null)
        {
            float ny = (h - _nameLayout.Height) * 0.5f;
            _nameLayout.Paint(dc, new Point(x, ny), new Paint(tokens.Foreground));
            x += _nameLayout.Width + ContextWindowTokens.PillGap;
        }

        if (_windowLayout is not null)
        {
            float wy = (h - _windowLayout.Height) * 0.5f;
            _windowLayout.Paint(dc, new Point(x, wy), new Paint(tokens.TextMuted));
            x += _windowLayout.Width + ContextWindowTokens.PillGap;
        }

        // Spring-rotating chevron
        float chSize = ContextWindowTokens.ChevronSize;
        float cx = x + chSize * 0.5f;
        float cy = h * 0.5f;
        float deg = (float)CurrentChevronDegrees();
        dc.Save();
        if (MathF.Abs(deg) > 0.05f)
        {
            dc.Transform(Matrix3x2.CreateRotation(deg * (MathF.PI / 180f), new Vector2(cx, cy)));
        }
        ArcIcons.ChevronDown.Draw(dc, new Rect(x, (h - chSize) * 0.5f, chSize, chSize),
            new SvgRenderOptions { CurrentColor = tokens.TextMuted });
        dc.Restore();
        dc.Restore();
    }

    private void EnsureLayouts(TextEngine engine)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _nameLayout = null;
            _windowLayout = null;
        }
        _nameLayout ??= ContextWindowTextHelper.Create(
            engine, _name, ContextWindowTokens.BodyFontSize, FontWeight.Medium,
            ContextWindowTokens.BodyLetterSpacing, tabular: false);
        _windowLayout ??= ContextWindowTextHelper.Create(
            engine, _windowText, ContextWindowTokens.BodyFontSize, FontWeight.Normal,
            ContextWindowTokens.BodyLetterSpacing, tabular: true);
    }
}
