using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One category of a <see cref="WaffleChart"/> drawn as countable proportion cells.</summary>
public sealed record WaffleCategory(string Key, string Label, double Value, Color? Color = null);

/// <summary>Largest-remainder (Hamilton) integer cell allocator for <see cref="WaffleChart"/>.</summary>
public static class WaffleAllocator
{
    /// <summary>
    /// Allocates <paramref name="totalCells"/> discrete cells across <paramref name="values"/> so the sum equals
    /// <paramref name="totalCells"/> (when total value &gt; 0) while minimizing rounding error.
    /// </summary>
    public static int[] Allocate(IReadOnlyList<double> values, int totalCells)
    {
        int n = values.Count;
        var counts = new int[n];
        if (n == 0 || totalCells <= 0) return counts;

        double total = 0;
        for (int i = 0; i < n; i++)
        {
            if (double.IsFinite(values[i]) && values[i] > 0) total += values[i];
        }
        if (total <= 0) return counts;

        var remainders = new (int Index, double Rem)[n];
        int assigned = 0;
        for (int i = 0; i < n; i++)
        {
            double v = double.IsFinite(values[i]) && values[i] > 0 ? values[i] : 0;
            double exact = v / total * totalCells;
            int floor = (int)Math.Floor(exact);
            counts[i] = floor;
            assigned += floor;
            remainders[i] = (i, exact - floor);
        }

        Array.Sort(remainders, (a, b) =>
        {
            int cmp = b.Rem.CompareTo(a.Rem);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });

        int leftover = totalCells - assigned;
        for (int i = 0; i < leftover && i < n; i++)
        {
            counts[remainders[i].Index]++;
        }

        return counts;
    }
}

/// <summary>
/// Proportional unit-grid waffle chart ported 1:1 from official <c>TKCode.Arc/Charts/WaffleChart</c>.
/// Features exact largest-remainder (Hamilton) cell allocation (default 10×10 = 100 cells, configurable
/// rows/columns and fill orientation), color-free second shape channel (Square / Round / Framed),
/// staggered spring reveal entrance, persistent cell reassignment with staggered travel-and-dip morphs,
/// hover/click spotlighting across both grid cells and interactive legend items (with rolling Smooth-spring
/// percentages, subtle active scale pop, and 0.26 sibling dimming), spring-gliding floating hover tooltip,
/// full keyboard navigation, Light/Dark OKLCH tokens, Full/Reduced/Off motion compliance, and retained
/// <see cref="DrawingSurface"/> rendering with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class WaffleChart : Component
{
    /// <summary>
    /// Sentinel value for <see cref="AccentKey"/> that disables the accent category and renders all categories
    /// with the neutral/secondary ramp and shape channel (matches official <c>TKCode.Arc.WaffleChart.NoAccent</c>).
    /// </summary>
    public const string NoAccent = "";

    private readonly WaffleChartEngine _engine = new();
    private readonly WaffleChartRenderer _renderer = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _gridSurfaceRef = new();
    private readonly Ref<Element> _legendSurfaceRef = new();
    private readonly List<Ref<Element>> _legendButtonRefs = new(8);

    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Action<DrawingSurfacePaintContext>? _paintGridDelegate;
    private Action<DrawingSurfacePaintContext>? _paintLegendDelegate;
    private Action<Rect, float>? _gridBoxChangedDelegate;
    private Action? _onAnimationTickDelegate;
    private TextEngine? _lastTextEngine;

    private Rect _gridBox;
    private int _gridPaintVersion;
    private int _legendPaintVersion;
    private bool _gridFocused;
    private bool _gridFocusVisible;
    private int _legendFocusedIndex = -1;
    private bool _legendFocusVisible;

    // Plain-field prop change snapshots (zero State<T> mutations inside Build!)
    private bool _initialized;
    private IReadOnlyList<WaffleCategory>? _lastCategoriesRef;
    private int _lastDataSignature;
    private int _lastVisualSignature;
    private string? _lastPropActiveKey;
    private bool _hasLastPropActiveKey;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private double _lastCellSize;
    private double _lastCellGap;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>Optional card header title.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle shown beneath <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name of the chart (falls back to <see cref="Title"/> or "Waffle chart").</summary>
    public string? Label { get; set; }

    /// <summary>Optional unit word appended after raw values in tooltips and readings (e.g. "TWh").</summary>
    public string? Unit { get; set; }

    /// <summary>Categories allocated into discrete unit cells in fill order.</summary>
    public IReadOnlyList<WaffleCategory> Categories { get; set; } = Array.Empty<WaffleCategory>();

    /// <summary>Grid columns (default 10).</summary>
    public int Columns { get; set; } = WaffleChartMath.DefaultColumns;

    /// <summary>Grid rows (default 10; rows × columns cells make the whole).</summary>
    public int Rows { get; set; } = WaffleChartMath.DefaultRows;

    /// <summary>Individual unit square size in logical pixels (default 20).</summary>
    public float CellSize { get; set; } = WaffleChartMath.DefaultCellSize;

    /// <summary>Gap between adjacent cells in logical pixels (default 3, matching TKCode.Arc).</summary>
    public float CellGap { get; set; } = WaffleChartMath.DefaultCellGap;

    /// <summary>Cell fill direction (default <see cref="WaffleFillOrientation.ColumnBottomUp"/>, matching TKCode.Arc).</summary>
    public WaffleFillOrientation FillOrientation { get; set; } = WaffleFillOrientation.ColumnBottomUp;

    /// <summary>
    /// Key of the category painted in <c>Series1</c> (Square). Null (default) spotlights the first category;
    /// <see cref="NoAccent"/> keeps every category neutral/secondary.
    /// </summary>
    public string? AccentKey { get; set; }

    /// <summary>Optional controlled/initial pinned category key; others dim while one is pinned, hovered, or focused.</summary>
    public string? ActiveKey { get; set; }

    private bool _showLegend = true;

    /// <summary>Shows the interactive legend with rolling shares beside or below the grid (default true).</summary>
    public bool ShowLegend
    {
        get => _showLegend;
        set => _showLegend = value;
    }

    /// <summary>Alias for <see cref="ShowLegend"/> matching official <c>TKCode.Arc.WaffleChart.IsLegendVisible</c>.</summary>
    public bool IsLegendVisible
    {
        get => _showLegend;
        set => _showLegend = value;
    }

    /// <summary>Enables the color-free second shape channel (Square / Round / Framed) matching TKCode.Arc (default true).</summary>
    public bool ShowShapeChannel { get; set; } = true;

    /// <summary>Decimal places for share percentages (default 0).</summary>
    public int Decimals { get; set; }

    /// <summary>Message shown when there is no positive data to draw (default "No data").</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>When true (default), plays the staggered spring reveal wave on mount under Full motion.</summary>
    public bool AnimateOnMount { get; set; } = true;

    /// <summary>When true, omits the default outer panel card border/background/shadow.</summary>
    public bool Frameless { get; set; }

    /// <summary>Custom numeric value formatter (backward-compatible overload).</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Custom value formatter receiving the raw value and category (matches official TKCode.Arc).</summary>
    public Func<double, WaffleCategory, string>? ValueFormatter { get; set; }

    /// <summary>Raised when pinning or releasing a category via grid click, legend click, Enter, Space, or Escape.</summary>
    public Action<string?, WaffleCategory?>? OnActiveChanged { get; set; }

    /// <summary>Additional Tailwind CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Inspection Surface -----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays strictly constant across reveal, morph, hover, and pin).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the grid <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the legend <see cref="DrawingSurface"/> painted.</summary>
    public int LegendPaintCount { get; private set; }

    /// <summary>Whole cells allocated per category via largest-remainder rounding.</summary>
    public IReadOnlyList<int> CellCounts => _engine.CellCounts;

    /// <summary>Total cell count (<c>Rows × Columns</c>).</summary>
    public int CellCount => _engine.TotalCells;

    /// <summary>Sum of all non-negative finite category values.</summary>
    public double Total => _engine.Total;

    /// <summary>True when there are no categories or total value is zero.</summary>
    public bool IsEmpty => _engine.IsEmpty;

    /// <summary>Currently pinned category key, or null.</summary>
    public string? CurrentActiveKey => _engine.ActiveKey;

    /// <summary>Currently focused category key (pointer/keyboard cell reading → legend preview → pinned ActiveKey).</summary>
    public string? CurrentFocusKey => _engine.FocusKey;

    /// <summary>Category key currently under the grid pointer or keyboard cursor.</summary>
    public string? PointerKey => _engine.PointerKey;

    /// <summary>Cell slot index currently under the grid pointer or keyboard cursor.</summary>
    public int? PointerSlot => _engine.PointerSlot;

    /// <summary>Current accessible cell reading (e.g. "Coal, 35%, 35 TWh"), or null.</summary>
    public string? Reading => _engine.Reading;

    /// <summary>Accessible full summary of the chart (e.g. "Energy. Coal 35%, Gas 22%.").</summary>
    public string Summary => _engine.BuildSummary(EffectiveLabel, string.IsNullOrEmpty(EmptyLabel) ? "No data" : EmptyLabel);

    /// <summary>True while the animation clock is running or any cell/legend/tooltip channel is moving.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>True when the floating hover tooltip is currently open.</summary>
    public bool IsTooltipOpen => _engine.TooltipOpen;

    /// <summary>Current animated presence (0..1) of the floating tooltip.</summary>
    public double TooltipPresence => _engine.TooltipPresence;

    /// <summary>Current animated top-left position of the floating tooltip in local grid coordinates.</summary>
    public Point TooltipPosition => new((float)_engine.TooltipX, (float)_engine.TooltipY);

    /// <summary>Resolves the current theme fill color of category <paramref name="key"/>.</summary>
    public Color ColorOf(string? key) => _engine.ColorOf(key);

    /// <summary>Resolves the color-free second channel shape of category <paramref name="key"/>.</summary>
    public WaffleSwatchShape ShapeOf(string? key) => _engine.ShapeOf(key);

    /// <summary>Returns the current animated snapshot of persistent cell <paramref name="cellId"/>.</summary>
    public WaffleCellSnapshot GetCellSnapshot(int cellId) => _engine.GetCellSnapshot(cellId);

    /// <summary>Returns the current animated dimming value (0 = full, 1 = dimmed to 0.26) of <paramref name="key"/>.</summary>
    public double GetCategoryDim(string key) => _engine.GetCategoryDim(key);

    /// <summary>Returns the current rolling legend percentage of <paramref name="key"/>.</summary>
    public double GetLegendRollingShare(string key) => _engine.GetLegendRollingShare(key);

    /// <summary>Returns the local grid-surface center point of logical slot <paramref name="slot"/>.</summary>
    public Point GetSlotCenterLocal(int slot) => _engine.GetSlotCenter(slot, EffectiveCellSize, EffectiveCellGap);

    /// <summary>Performs local grid-surface hit testing returning the logical slot index, or null.</summary>
    public int? HitTestSlotLocal(Point localPoint) => _engine.HitTestSlot(localPoint, EffectiveCellSize, EffectiveCellGap);

    /// <summary>Returns the laid-out bounds of legend row <paramref name="index"/> in local legend coordinates.</summary>
    public Rect GetLegendRowBounds(int index)
        => index >= 0 && index < _engine.Categories.Count ? _engine.Categories[index].LegendBounds : default;

    /// <summary>Replays the staggered spring entrance reveal wave with zero DOM rebuilds.</summary>
    public void PlayReveal()
    {
        _engine.ReplayReveal(EffectiveMotionLevel);
        InvalidateSurfaces();
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
    }

    /// <summary>Programmatically pins or clears the active category key without rebuilding the DOM.</summary>
    public void Select(string? key)
    {
        if (_engine.SetActiveKey(key, EffectiveMotionLevel, out var cat))
        {
            SyncDomAttributesImperative();
            AfterInteractiveChange();
            OnActiveChanged?.Invoke(_engine.ActiveKey, cat);
        }
    }

    /// <summary>Programmatically sets or clears the legend hover/focus preview key without rebuilding the DOM.</summary>
    public void SetPreview(string? key)
    {
        if (_engine.SetPreview(key, EffectiveMotionLevel))
        {
            SyncDomAttributesImperative();
            AfterInteractiveChange();
        }
    }

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
        _gridFocused = false;
        _gridFocusVisible = false;
        _legendFocusedIndex = -1;
        _legendFocusVisible = false;
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        bool motionChanged = _initialized && motion != _lastMotionLevel;
        _lastMotionLevel = motion;

        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        var categories = Categories ?? Array.Empty<WaffleCategory>();
        int cols = Math.Clamp(Columns, 1, 30);
        int rows = Math.Clamp(Rows, 1, 30);
        double cell = EffectiveCellSize;
        double gap = EffectiveCellGap;
        bool sizeChanged = _initialized && (Math.Abs(cell - _lastCellSize) > 0.05 || Math.Abs(gap - _lastCellGap) > 0.05);
        _lastCellSize = cell;
        _lastCellGap = gap;

        _engine.UpdateConfig(AccentKey, ShowShapeChannel, Decimals, Unit, ValueFormatter, FormatValue);

        int dataSig = ComputeDataSignature(categories, cols, rows, FillOrientation);
        int visualSig = HashCode.Combine(AccentKey is null, AccentKey ?? string.Empty, ShowShapeChannel, Decimals, Unit ?? string.Empty);

        bool dataChanged = !_initialized
            || !ReferenceEquals(_lastCategoriesRef, categories) && dataSig != _lastDataSignature
            || dataSig != _lastDataSignature;

        _lastCategoriesRef = categories;
        _lastDataSignature = dataSig;

        if (dataChanged)
        {
            bool isFirst = !_initialized;
            _engine.SyncData(
                categories,
                cols,
                rows,
                FillOrientation,
                tokens,
                motion,
                animateReveal: isFirst && AnimateOnMount,
                isFirstSync: isFirst);
            _initialized = true;
            _lastVisualSignature = visualSig;
            _gridPaintVersion++;
            _legendPaintVersion++;
        }
        else
        {
            bool visualChanged = visualSig != _lastVisualSignature;
            _lastVisualSignature = visualSig;

            if (visualChanged)
            {
                _engine.RefreshColorsAndShapes(tokens, motion, animate: true);
                _engine.RefreshReading();
                _gridPaintVersion++;
                _legendPaintVersion++;
            }
            else if (themeChanged)
            {
                _engine.RefreshColorsAndShapes(tokens, motion, animate: false);
                _gridPaintVersion++;
                _legendPaintVersion++;
            }

            if (motionChanged && motion != ArcMotionLevel.Full)
            {
                _engine.SettleAll(includeFades: motion == ArcMotionLevel.Off);
                if (!_engine.IsMoving)
                {
                    StopLoop();
                }
                _gridPaintVersion++;
                _legendPaintVersion++;
            }
            else if (sizeChanged)
            {
                _gridPaintVersion++;
            }
        }

        // Sync optional controlled ActiveKey
        if (ActiveKey is not null || (_hasLastPropActiveKey && !string.Equals(ActiveKey, _lastPropActiveKey, StringComparison.Ordinal)))
        {
            if (!_hasLastPropActiveKey || !string.Equals(ActiveKey, _lastPropActiveKey, StringComparison.Ordinal))
            {
                _lastPropActiveKey = ActiveKey;
                _hasLastPropActiveKey = ActiveKey is not null;
                _engine.SetActiveKey(ActiveKey, motion, out _);
                _gridPaintVersion++;
                _legendPaintVersion++;
            }
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            return null;
        });

        _paintGridDelegate ??= PaintGridSurface;
        _paintLegendDelegate ??= PaintLegendSurface;
        _gridBoxChangedDelegate ??= OnGridBoxChanged;

        double step = cell + gap;
        float gridW = (float)(cols * step - gap);
        float gridH = _engine.IsEmpty ? 160f : (float)(rows * step - gap);
        if (_gridBox.Width <= 1f || MathF.Abs(_gridBox.Width - gridW) > 0.5f || MathF.Abs(_gridBox.Height - gridH) > 0.5f)
        {
            _gridBox = new Rect(0f, 0f, gridW, gridH);
        }

        // 1. Retained Grid DrawingSurface (draws cells, shape channels, cursor ring, empty label, AND spring-gliding tooltip)
        var gridSurface = new DrawingSurface(_paintGridDelegate)
        {
            Ref = _gridSurfaceRef,
            Width = gridW,
            Height = gridH,
            PaintVersion = _gridPaintVersion,
            ClipToBounds = false,
            TabIndex = _engine.IsEmpty ? null : 0,
            OnContentBoxChanged = _gridBoxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", gridW, gridH),
            Class = _engine.IsEmpty
                ? "block shrink-0 select-none outline-none cursor-default relative z-10"
                : "block shrink-0 select-none outline-none cursor-pointer relative z-10",
            OnPointerMove = OnGridPointerMove,
            OnPointerLeave = OnGridPointerLeave,
            OnPointerDown = OnGridPointerDown,
            OnFocus = OnGridFocus,
            OnBlur = OnGridBlur,
            OnKeyDown = OnGridKeyDown,
        };
        gridSurface.Attributes["data-slot"] = "arc-waffle-grid";
        gridSurface.Attributes["role"] = "grid";
        gridSurface.Attributes["aria-roledescription"] = "waffle chart";
        gridSurface.Attributes["aria-label"] = $"{EffectiveLabel}. {CellCount} cells. Use arrow keys to move between cells, Page Up and Page Down to jump between categories.";

        var children = new NodeList(2);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-3" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            children.Add(header);
        }

        var mainRow = new Div { Class = "flex flex-wrap items-center gap-6" };
        mainRow.Children.Add(gridSurface);

        // 2. Interactive Legend: single retained DrawingSurface + transparent semantic <button> overlays
        //    (100% Track3 button/click/a11y compatible while maintaining ZERO per-frame DOM rebuilds!)
        if (ShowLegend && !_engine.IsEmpty && _engine.Categories.Count > 0)
        {
            var resolvedCats = _engine.Categories;
            int catCount = resolvedCats.Count;
            while (_legendButtonRefs.Count < catCount)
            {
                _legendButtonRefs.Add(new Ref<Element>());
            }

            double rowH = _renderer.LegendRowHeight(tokens);
            double legendH = _renderer.MeasureLegendHeight(catCount, tokens);
            float legendW = 216f;

            var legendSurface = new DrawingSurface(_paintLegendDelegate)
            {
                Ref = _legendSurfaceRef,
                Width = legendW,
                Height = (float)legendH,
                PaintVersion = _legendPaintVersion,
                ClipToBounds = false,
                Class = "block w-full pointer-events-none select-none",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", legendW, legendH),
            };

            var legendChildren = new NodeList(catCount + 1);
            legendChildren.Add(legendSurface);

            string? activeKey = _engine.ActiveKey;
            double rowStep = rowH + WaffleChartMath.LegendRowGap;

            for (int i = 0; i < catCount; i++)
            {
                int capturedIndex = i;
                var cat = resolvedCats[i];
                string capturedKey = cat.Key;
                double topY = i * rowStep;

                var rowBtn = new UIButton
                {
                    Ref = _legendButtonRefs[i],
                    Key = $"waffle-leg-{i}-{capturedKey}",
                    Class = "absolute left-0 w-full cursor-pointer border-0 bg-transparent p-0 outline-none select-none",
                    Style = string.Format(CultureInfo.InvariantCulture, "top: {0:0.##}px; height: {1:0.##}px;", topY, rowH),
                    OnPointerEnter = _ => OnLegendRowEnter(capturedKey),
                    OnPointerLeave = _ => OnLegendRowLeave(capturedKey),
                    OnPointerDown = _ => OnLegendRowDown(capturedKey),
                    OnPointerUp = _ => OnLegendRowUp(capturedKey),
                    OnClick = _ => OnLegendRowClick(capturedKey),
                    OnFocus = _ => OnLegendRowFocus(capturedIndex, capturedKey),
                    OnBlur = _ => OnLegendRowBlur(capturedIndex),
                    OnKeyDown = e => OnLegendRowKeyDown(e, capturedIndex, capturedKey),
                    Children =
                    [
                        new Span { Class = "sr-only pointer-events-none", Children = [new UIText(cat.Label)] },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["aria-label"] = cat.Label;
                rowBtn.Attributes["aria-pressed"] = string.Equals(activeKey, capturedKey, StringComparison.Ordinal) ? "true" : "false";
                legendChildren.Add(rowBtn);
            }

            var legendHost = new Div
            {
                Class = "relative shrink-0 select-none",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", legendW, legendH),
                Children = legendChildren,
            };
            legendHost.Attributes["data-slot"] = "arc-waffle-legend";
            legendHost.Attributes["role"] = "list";
            legendHost.Attributes["aria-label"] = $"{EffectiveLabel} legend";
            mainRow.Children.Add(legendHost);
        }

        children.Add(mainRow);

        var rootDiv = new Div
        {
            Ref = _rootRef,
            Children = children,
        };
        rootDiv.Attributes["data-empty"] = _engine.IsEmpty ? "true" : "false";
        rootDiv.Attributes["data-active-key"] = _engine.ActiveKey ?? string.Empty;

        string defaultClasses = Frameless
            ? "inline-flex flex-col text-foreground"
            : "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting text-foreground";

        return ArcParts.Style(rootDiv, "arc-waffle-chart", defaultClasses, Class, Rest);
    }

    // ---- Surface Paint & Geometry -------------------------------------------------------------

    private double EffectiveCellSize => Math.Clamp(float.IsFinite(CellSize) ? CellSize : WaffleChartMath.DefaultCellSize, 6f, 40f);
    private double EffectiveCellGap => Math.Clamp(float.IsFinite(CellGap) ? CellGap : WaffleChartMath.DefaultCellGap, 1f, 12f);
    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label : (!string.IsNullOrEmpty(Title) ? Title : "Waffle chart");
    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private void OnGridBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && box.Height > 1f)
        {
            _gridBox = box;
        }
    }

    private void PaintGridSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        _lastTextEngine = ctx.TextEngine;
        if (ctx.ContentBox.Width > 1f && ctx.ContentBox.Height > 1f)
        {
            _gridBox = ctx.ContentBox;
        }

        var tokens = ArcThemeManager.PeekTokens();
        double cell = EffectiveCellSize;
        double gap = EffectiveCellGap;

        if (_engine.TooltipOpen || _engine.TooltipPresence > 0.001)
        {
            var (tw, th) = _renderer.MeasureTooltip(ctx.TextEngine, _engine, tokens);
            _engine.UpdateTooltipMetrics(tw, th, EffectiveMotionLevel, cell, gap, _gridBox.Width, _gridBox.Height);
        }

        _renderer.PaintGrid(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            _engine,
            tokens,
            cell,
            gap,
            string.IsNullOrEmpty(EmptyLabel) ? "No data" : EmptyLabel,
            showGridFocusRing: _gridFocused && _gridFocusVisible);
    }

    private void PaintLegendSurface(DrawingSurfacePaintContext ctx)
    {
        LegendPaintCount++;
        _lastTextEngine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        _renderer.PaintLegend(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            _engine,
            tokens,
            _legendFocusedIndex,
            _legendFocusVisible);
    }

    // ---- Grid Pointer & Keyboard Handlers (ZERO DOM Rebuilds!) --------------------------------

    private Point ToGridLocal(PointerEvent e)
    {
        if (_gridSurfaceRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 0f)
            {
                return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
            }
        }
        return e.Position;
    }

    private void OnGridPointerMove(PointerEvent e)
    {
        if (_engine.IsEmpty) return;
        double cell = EffectiveCellSize;
        double gap = EffectiveCellGap;
        int? slot = _engine.HitTestSlot(ToGridLocal(e), cell, gap);
        SyncTooltipMeasureBeforeMove();
        if (_engine.SetPointerSlot(slot, EffectiveMotionLevel, cell, gap, _gridBox.Width, _gridBox.Height))
        {
            AfterInteractiveChange();
        }
    }

    private void OnGridPointerLeave(PointerEvent e)
    {
        if (_engine.SetPointerSlot(null, EffectiveMotionLevel, EffectiveCellSize, EffectiveCellGap, _gridBox.Width, _gridBox.Height))
        {
            AfterInteractiveChange();
        }
    }

    private void OnGridPointerDown(PointerEvent e)
    {
        if (_engine.IsEmpty) return;
        _gridFocusVisible = false;
        double cell = EffectiveCellSize;
        double gap = EffectiveCellGap;
        int? slot = _engine.HitTestSlot(ToGridLocal(e), cell, gap);

        SyncTooltipMeasureBeforeMove();
        _engine.SetPointerSlot(slot, EffectiveMotionLevel, cell, gap, _gridBox.Width, _gridBox.Height);

        if (_engine.PointerKey is { } key)
        {
            TogglePinInternal(key);
        }
        else if (_engine.ActiveKey is not null)
        {
            Select(null);
        }
        else
        {
            AfterInteractiveChange();
        }
    }

    private void OnGridFocus(FocusEvent e)
    {
        if (_engine.IsEmpty) return;
        _gridFocused = true;
        _gridFocusVisible = true;
        if (_engine.PointerSlot is null)
        {
            SyncTooltipMeasureBeforeMove();
            _engine.SetPointerSlot(0, EffectiveMotionLevel, EffectiveCellSize, EffectiveCellGap, _gridBox.Width, _gridBox.Height);
        }
        AfterInteractiveChange();
    }

    private void OnGridBlur(FocusEvent e)
    {
        _gridFocused = false;
        _gridFocusVisible = false;
        _engine.SetPointerSlot(null, EffectiveMotionLevel, EffectiveCellSize, EffectiveCellGap, _gridBox.Width, _gridBox.Height);
        AfterInteractiveChange();
    }

    private void OnGridKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || _engine.IsEmpty) return;
        _gridFocusVisible = true;
        SyncTooltipMeasureBeforeMove();

        bool handled = _engine.HandleGridKeyDown(
            e.Key,
            EffectiveMotionLevel,
            EffectiveCellSize,
            EffectiveCellGap,
            _gridBox.Width,
            _gridBox.Height,
            out bool toggledPin,
            out string? newActiveKey,
            out var newActiveCategory);

        if (!handled) return;

        e.PreventDefault();
        SyncDomAttributesImperative();
        AfterInteractiveChange();
        if (toggledPin)
        {
            OnActiveChanged?.Invoke(newActiveKey, newActiveCategory);
        }
    }

    // ---- Legend Row Handlers (ZERO DOM Rebuilds!) ---------------------------------------------

    private void OnLegendRowEnter(string key)
    {
        _engine.CancelPreviewClear();
        _engine.SetLegendHover(key, EffectiveMotionLevel);
        _engine.SetPreview(key, EffectiveMotionLevel);
        AfterInteractiveChange();
    }

    private void OnLegendRowLeave(string key)
    {
        _engine.SetLegendHover(null, EffectiveMotionLevel);
        _engine.SetLegendPress(null, EffectiveMotionLevel);
        _engine.SchedulePreviewClear(EffectiveMotionLevel);
        AfterInteractiveChange();
    }

    private void OnLegendRowDown(string key)
    {
        _legendFocusVisible = false;
        _engine.SetLegendPress(key, EffectiveMotionLevel);
        AfterInteractiveChange();
    }

    private void OnLegendRowUp(string key)
    {
        _engine.SetLegendPress(null, EffectiveMotionLevel);
        AfterInteractiveChange();
    }

    private void OnLegendRowClick(string key)
    {
        _engine.SetLegendPress(null, EffectiveMotionLevel);
        TogglePinInternal(key);
    }

    private void OnLegendRowFocus(int index, string key)
    {
        _legendFocusedIndex = index;
        _legendFocusVisible = true;
        _engine.CancelPreviewClear();
        _engine.SetPreview(key, EffectiveMotionLevel);
        AfterInteractiveChange();
    }

    private void OnLegendRowBlur(int index)
    {
        if (_legendFocusedIndex == index)
        {
            _legendFocusedIndex = -1;
            _legendFocusVisible = false;
        }
        _engine.SetLegendPress(null, EffectiveMotionLevel);
        _engine.SetPreview(null, EffectiveMotionLevel);
        AfterInteractiveChange();
    }

    private void OnLegendRowKeyDown(KeyEvent e, int index, string key)
    {
        if (e.DefaultPrevented || _engine.IsEmpty) return;

        int count = _engine.Categories.Count;
        if (count == 0) return;

        if (e.Key == "Escape")
        {
            bool changed = false;
            if (_engine.PreviewKey is not null)
            {
                _engine.SetPreview(null, EffectiveMotionLevel);
                changed = true;
            }
            if (_engine.ActiveKey is not null)
            {
                Select(null);
                e.PreventDefault();
                return;
            }
            if (changed)
            {
                AfterInteractiveChange();
                e.PreventDefault();
            }
            return;
        }

        if (e.Key == "Enter" || e.Key == " ")
        {
            e.PreventDefault();
            TogglePinInternal(key);
            return;
        }

        int? targetIndex = e.Key switch
        {
            "ArrowDown" or "ArrowRight" => (index + 1) % count,
            "ArrowUp" or "ArrowLeft" => (index - 1 + count) % count,
            "Home" => 0,
            "End" => count - 1,
            _ => null,
        };

        if (targetIndex is { } next)
        {
            e.PreventDefault();
            _legendFocusedIndex = next;
            _legendFocusVisible = true;
            string nextKey = _engine.Categories[next].Key;
            _engine.CancelPreviewClear();
            _engine.SetPreview(nextKey, EffectiveMotionLevel);
            if (next < _legendButtonRefs.Count && _legendButtonRefs[next].Current is { } el)
            {
                el.Focus();
            }
            AfterInteractiveChange();
        }
    }

    // ---- Animation Loop & Imperative Invalidation ---------------------------------------------

    private void TogglePinInternal(string key)
    {
        if (_engine.ToggleActiveKey(key, EffectiveMotionLevel, out string? nextKey, out var nextCat))
        {
            SyncDomAttributesImperative();
            AfterInteractiveChange();
            OnActiveChanged?.Invoke(nextKey, nextCat);
        }
    }

    private void SyncTooltipMeasureBeforeMove()
    {
        if (_lastTextEngine is not null)
        {
            var (tw, th) = _renderer.MeasureTooltip(_lastTextEngine, _engine, ArcThemeManager.PeekTokens());
            _engine.UpdateTooltipMetrics(tw, th, EffectiveMotionLevel, EffectiveCellSize, EffectiveCellGap, _gridBox.Width, _gridBox.Height);
        }
    }

    private void SyncDomAttributesImperative()
    {
        string? activeKey = _engine.ActiveKey;
        _rootRef.Current?.SetAttributeOverride("data-active-key", activeKey ?? string.Empty);

        var cats = _engine.Categories;
        int limit = Math.Min(cats.Count, _legendButtonRefs.Count);
        for (int i = 0; i < limit; i++)
        {
            if (_legendButtonRefs[i].Current is { } btn)
            {
                bool pressed = activeKey is not null && string.Equals(activeKey, cats[i].Key, StringComparison.Ordinal);
                btn.SetAttributeOverride("aria-pressed", pressed ? "true" : "false");
            }
        }
    }

    private void AfterInteractiveChange()
    {
        InvalidateSurfaces();
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void InvalidateSurfaces()
    {
        _gridPaintVersion++;
        _legendPaintVersion++;
        if (_gridSurfaceRef.Current is DrawingSurfaceElement gridEl)
        {
            gridEl.InvalidatePaint();
        }
        if (_legendSurfaceRef.Current is DrawingSurfaceElement legendEl)
        {
            legendEl.InvalidatePaint();
        }
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _onAnimationTickDelegate ??= OnAnimationTick;
        _loopTimer = clock.Schedule(WaffleChartMath.FrameInterval, _onAnimationTickDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        TimeSpan now = clock.Now;
        double dt = _hasLastTickTime ? (now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > WaffleChartMath.MaxFrameDt) dt = WaffleChartMath.MaxFrameDt;

        bool stillMoving = _engine.Step(dt, EffectiveMotionLevel, out bool gridChanged, out bool legendChanged);
        if (gridChanged)
        {
            _gridPaintVersion++;
            if (_gridSurfaceRef.Current is DrawingSurfaceElement gridEl)
            {
                gridEl.InvalidatePaint();
            }
        }
        if (legendChanged)
        {
            _legendPaintVersion++;
            if (_legendSurfaceRef.Current is DrawingSurfaceElement legendEl)
            {
                legendEl.InvalidatePaint();
            }
        }

        if (stillMoving && IsMounted && Root?.Clock is { } nextClock)
        {
            _onAnimationTickDelegate ??= OnAnimationTick;
            _loopTimer = nextClock.Schedule(WaffleChartMath.FrameInterval, _onAnimationTickDelegate);
        }
    }

    private static int ComputeDataSignature(
        IReadOnlyList<WaffleCategory> categories,
        int cols,
        int rows,
        WaffleFillOrientation orientation)
    {
        var hc = new HashCode();
        hc.Add(cols);
        hc.Add(rows);
        hc.Add(orientation);
        hc.Add(categories.Count);
        for (int i = 0; i < categories.Count; i++)
        {
            var c = categories[i];
            hc.Add(c.Key, StringComparer.Ordinal);
            hc.Add(c.Label, StringComparer.Ordinal);
            hc.Add(c.Value);
            hc.Add(c.Color);
        }
        return hc.ToHashCode();
    }
}
