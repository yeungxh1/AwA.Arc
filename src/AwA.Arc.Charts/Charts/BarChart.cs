using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single labeled numeric datum for <see cref="BarChart"/> and <see cref="DonutChart"/>.</summary>
public sealed record ChartDatum(string Label, double Value, Color? Color = null);

/// <summary>Multi-series layout mode for <see cref="BarChart"/>.</summary>
public enum BarChartMode
{
    /// <summary>Places series bars side-by-side within each category slot.</summary>
    Grouped,

    /// <summary>Stacks series bars cumulatively along the value axis.</summary>
    Stacked,
}

/// <summary>Bar orientation for <see cref="BarChart"/>.</summary>
public enum BarChartOrientation
{
    /// <summary>Categories run horizontally; bars grow vertically from the bottom baseline.</summary>
    Vertical,

    /// <summary>Categories run vertically; bars grow horizontally from the left baseline.</summary>
    Horizontal,
}

/// <summary>One named numeric series in a multi-series <see cref="BarChart"/>.</summary>
public sealed record BarSeries(string Key, string Name, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>
/// High-craft interactive bar chart (1:1 fidelity port of official <c>TKCode.Arc.BarChart</c> + multi-series
/// grouped/stacked and horizontal/vertical extensions): nice-number <c>1–2–5</c> value axis ticks, subtle solid or
/// dashed gridlines, smart non-overlapping category axis labels, staggered spring entrance &amp; data morphing,
/// dashed average reference line with headline readout, interactive legend with series collapse/preview,
/// smooth spring hover spotlight &amp; floating readout card, full keyboard navigation, Light/Dark theme reactivity,
/// and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance — rendered on a retained <see cref="DrawingSurface"/>
/// with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class BarChart : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _plotFocusRef = new();
    private readonly BarChartRenderer _renderer = new();
    private readonly BarChartMath.ValueAxisEngine _axis = new();
    private readonly BarChartMath.StaggeredSpringArray _barSprings = new();
    private readonly BarChartMath.StaggeredSpringArray _presenceSprings = new();

    // Discrete UI revision (bumped ONLY on explicit user legend click; never per animation frame!)
    private readonly State<int> _legendRevision = new(0);
    private readonly HashSet<string> _internalHidden = new(StringComparer.Ordinal);

    // Zero-rebuild bridges for reactive tooltip & headline text (BarChart.BuildCount stays strictly constant!)
    private readonly TooltipBridgeState _tooltipState = new();
    private readonly HeadlineBridgeState _headlineState = new();

    // Normalized data & reusable pre-allocated scratch buffers (zero per-frame heap allocations!)
    private bool _isMultiSeries;
    private int _categoryCount;
    private int _seriesCount;
    private string[] _categoryKeys = Array.Empty<string>();
    private string[] _categoryLabels = Array.Empty<string>();
    private string[] _seriesKeys = Array.Empty<string>();
    private string[] _seriesNames = Array.Empty<string>();
    private Color[] _seriesColors = Array.Empty<Color>();
    private Color?[] _datumColors = Array.Empty<Color?>();
    private double[] _targetValues = Array.Empty<double>();
    private double[] _barRenderBuf = Array.Empty<double>();
    private double[] _presenceRenderBuf = Array.Empty<double>();
    private double[] _delayScratch = Array.Empty<double>();
    private double[] _presenceTargets = Array.Empty<double>();
    private string[] _formattedBarValues = Array.Empty<string>();
    private string[] _formattedStackTotals = Array.Empty<string>();
    private BarChartMath.ScalarTween[] _catHighlights = Array.Empty<BarChartMath.ScalarTween>();
    private double[] _catHighlightRenderBuf = Array.Empty<double>();
    private readonly KeyValuePair<string, string>[] _tipStyleBuf = new KeyValuePair<string, string>[5];

    // Spring & tween channels
    private BarChartMath.ScalarSpring _meanSpring = new(0.0);
    private BarChartMath.ScalarTween _meanOpacity = new(0.0);
    private BarChartMath.ScalarSpring _crosshairSpring = new(0.0);
    private BarChartMath.ScalarTween _scrubTween = new(0.0);
    private BarChartMath.ScalarTween _isolateTween = new(0.0);
    private BarChartMath.ScalarSpring _tipX = new(0.0);
    private BarChartMath.ScalarSpring _tipY = new(0.0);
    private BarChartMath.ScalarTween _tipPresence = new(0.0);

    // Interaction & cached state (plain fields -> zero DOM rebuilds!)
    private int _activeCategory = -1;
    private int _activeSeries = -1;
    private int _legendPreviewSeries = -1;
    private bool _wasScrubbing;
    private bool _plotFocused;
    private bool _plotShowFocusRing;
    private bool _pointerCaptured;
    private long _capturedPointerId = -1;
    private bool _tipOpen;
    private bool _tipPosInitialized;
    private bool _tipHiddenApplied = true;
    private bool _tipWasOpenAttr;
    private double _lastTipAppliedX = double.NaN;
    private double _lastTipAppliedY = double.NaN;
    private double _lastTipAppliedOpacity = double.NaN;
    private double _lastTipAppliedScale = double.NaN;
    private readonly List<TooltipRowData> _tooltipRowsScratch = new();
    private double _average;
    private double _lastMeanLabelVal = double.NaN;
    private string _meanLabelText = string.Empty;
    private string _announcement = string.Empty;

    // Layout & prop tracking
    private double _surfaceWidth;
    private double _surfaceHeight;
    private TextEngine? _lastTextEngine;
    private bool _initialized;
    private bool _needsInitialEntrance;
    private BarChartMode _lastMode = BarChartMode.Grouped;
    private BarChartOrientation _lastOrientation = BarChartOrientation.Vertical;
    private double? _lastYMax;
    private bool _lastColorByCategory;
    private ArcDesignTokens? _lastTokens;
    private int _labelsVersion;
    private int _paintVersion;
    private int _buildCount;

    // Single shared UIClock animation loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;
    private Action? _onFrameDelegate;

    // -------------------------------------------------------------------------
    // Public API (100% backward compatible + TKCode.Arc 1:1 & multi-series)
    // -------------------------------------------------------------------------

    /// <summary>Single-series labeled numeric data (convenience mode; 100% backward compatible).</summary>
    public IReadOnlyList<ChartDatum> Data { get; set; } = Array.Empty<ChartDatum>();

    /// <summary>Optional multi-series dataset. When non-empty, renders grouped or stacked series bars.</summary>
    public IReadOnlyList<BarSeries>? Series { get; set; }

    /// <summary>Category labels aligned with <see cref="Series"/> indices (or override labels in single-series mode).</summary>
    public IReadOnlyList<string>? Labels { get; set; }

    /// <summary>Optional stable category keys for range-morphing across period changes.</summary>
    public IReadOnlyList<string>? Keys { get; set; }

    /// <summary>Multi-series bar layout: <see cref="BarChartMode.Grouped"/> or <see cref="BarChartMode.Stacked"/>.</summary>
    public BarChartMode Mode { get; set; } = BarChartMode.Grouped;

    /// <summary>Chart orientation: <see cref="BarChartOrientation.Vertical"/> or <see cref="BarChartOrientation.Horizontal"/>.</summary>
    public BarChartOrientation Orientation { get; set; } = BarChartOrientation.Vertical;

    /// <summary>Optional fixed plot width in logical pixels. Leave 0 (default) to fill container width responsively.</summary>
    public float Width { get; set; }

    private float _height = 220f;

    /// <summary>Plot surface height in logical pixels (default 220).</summary>
    public float Height { get => _height; set => _height = value; }

    /// <summary>Alias for <see cref="Height"/> matching official <c>TKCode.Arc.BarChart.PlotHeight</c>.</summary>
    public float PlotHeight { get => _height; set => _height = value; }

    /// <summary>Draws subtle gridlines behind the bars (default true).</summary>
    public bool ShowGrid { get; set; } = true;

    /// <summary>Draws gridlines with a crisp 3px dash pattern instead of hairline solid strokes (default false).</summary>
    public bool DashedGrid { get; set; }

    private bool _showLabels = true;

    /// <summary>Shows category axis labels (default true). Backward-compatible alias for <see cref="ShowXAxis"/>.</summary>
    public bool ShowLabels { get => _showLabels; set => _showLabels = value; }

    /// <summary>Shows category axis labels (alias for <see cref="ShowLabels"/>).</summary>
    public bool ShowXAxis { get => _showLabels; set => _showLabels = value; }

    /// <summary>Shows nice-number value axis ticks (default true).</summary>
    public bool ShowYAxis { get; set; } = true;

    /// <summary>Fixes the top of the value axis; when null, picks the next nice <c>1–2–5</c> tick above the data.</summary>
    public double? YMaximum { get; set; }

    /// <summary>Optional heading displayed above the chart.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle displayed under <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible chart name (e.g. "Active minutes").</summary>
    public string? Label { get; set; }

    /// <summary>Time range label shown under the TKCode.Arc headline (e.g. "Sep 15–21, 2026").</summary>
    public string? Period { get; set; }

    /// <summary>Measurement unit appended in the headline, tooltip, and announcements (e.g. "min", "ms").</summary>
    public string? Unit { get; set; }

    /// <summary>Category axis noun used in summaries and data tables (default "Day", matching TKCode.Arc).</summary>
    public string CategoryLabel { get; set; } = "Day";

    /// <summary>Headline label at rest above the average (default "Daily average", matching TKCode.Arc).</summary>
    public string AverageLabel { get; set; } = "Daily average";

    /// <summary>Headline label while a bar is scrubbed (default "Total", matching TKCode.Arc).</summary>
    public string ValueLabel { get; set; } = "Total";

    /// <summary>
    /// Shows the TKCode.Arc headline readout (average at rest, scrubbed bar while exploring).
    /// Defaults to null: auto-shown when <see cref="Period"/> is non-empty.
    /// </summary>
    public bool? ShowHeadline { get; set; }

    /// <summary>
    /// Draws the dashed average reference line and gutter label.
    /// Defaults to null: enabled automatically when <see cref="ShowHeadline"/> is active, or explicitly via true/false.
    /// </summary>
    public bool? ShowAverage { get; set; }

    /// <summary>Draws formatted numeric value labels above vertical bars or beside horizontal bars (default false).</summary>
    public bool ShowValueLabels { get; set; }

    /// <summary>
    /// Shows interactive series toggle pills above the plot.
    /// Defaults to null: shown automatically in multi-series mode (<see cref="Series"/> count &gt; 1).
    /// </summary>
    public bool? ShowLegend { get; set; }

    /// <summary>Shows the spring-gliding floating hover tooltip (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Corner radius on the leading bar end in logical pixels (default 4, matching TKCode.Arc).</summary>
    public float CornerRadius { get; set; } = (float)BarChartMath.DefaultCornerRadius;

    /// <summary>Maximum bar thickness in logical pixels (default 28, matching <c>BarChartToken.MaxBarWidth</c>).</summary>
    public float MaxBarWidth { get; set; } = (float)BarChartMath.DefaultMaxBarWidth;

    /// <summary>Cycles <c>Series1–4</c> across categories in single-series mode instead of using unified Accent (default false).</summary>
    public bool ColorByCategory { get; set; }

    /// <summary>Plays a staggered left-to-right spring wave on mount under <see cref="ArcMotionLevel.Full"/> (default true).</summary>
    public bool AnimateOnMount { get; set; } = true;

    /// <summary>Controls whether the outer panel frame (border, surface, shadow) wraps the chart (default true).</summary>
    public bool? ShowFrame { get; set; }

    /// <summary>Message shown when the chart has no data or all series are hidden (default "No data").</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>Optional controlled list of hidden series keys in multi-series mode.</summary>
    public IReadOnlyList<string>? HiddenSeries { get; set; }

    /// <summary>Optional custom numeric formatter for values, headlines, and tooltips.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Optional custom formatter for value-axis ticks (defaults to <see cref="FormatValue"/>).</summary>
    public Func<double, string>? TickFormatter { get; set; }

    /// <summary>Invoked when the active category index or series key changes via pointer or keyboard.</summary>
    public Action<int?, string?>? OnActiveChanged { get; set; }

    /// <summary>Invoked when legend clicks change the set of hidden series keys.</summary>
    public Action<IReadOnlyList<string>>? OnHiddenSeriesChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    // -------------------------------------------------------------------------
    // Read-only state & inspection properties
    // -------------------------------------------------------------------------

    /// <summary>Arithmetic mean of the active series (or stacked totals in stacked mode).</summary>
    public double Average => _average;

    /// <summary>Currently active category index (pointer or keyboard), or null.</summary>
    public int? ActiveIndex => _activeCategory >= 0 && _activeCategory < _categoryCount ? _activeCategory : null;

    /// <summary>Currently active/previewed series key in multi-series mode, or null.</summary>
    public string? ActiveSeriesKey
    {
        get
        {
            int idx = ResolveEffectiveActiveSeries();
            return idx >= 0 && idx < _seriesKeys.Length ? _seriesKeys[idx] : null;
        }
    }

    /// <summary>Screen-reader summary of the chart data (matching TKCode.Arc <c>BuildSummary</c>).</summary>
    public string Summary => BuildSummary();

    /// <summary>Tab-separated data table representation (matching TKCode.Arc <c>BuildDataTable</c>).</summary>
    public string DataTableText => BuildDataTable();

    /// <summary>Latest live-region announcement.</summary>
    public string Announcement => _announcement;

    /// <summary>True while the animation clock is actively stepping springs or fades.</summary>
    public bool IsMotionRunning => _loopTimer is not null;

    // Internal test/telemetry inspection hooks
    internal int BuildCount => _buildCount;
    internal int TooltipBuildCount => _tooltipState.BuildCount;
    internal double CrosshairCoord => _crosshairSpring.Value;
    internal double ScrubOpacity => _scrubTween.Value;
    internal double IsolateOpacity => _isolateTween.Value;
    internal double TooltipOpacity => _tipPresence.Value;
    internal Point TooltipPosition => new((float)_tipX.Value, (float)_tipY.Value);
    internal double AxisMax => _axis.Max;
    internal BarChartTickSet CurrentTicks => _axis.Ticks;
    internal double BarValueAt(int categoryIndex, int seriesIndex = 0)
    {
        int flat = seriesIndex * _categoryCount + categoryIndex;
        return flat >= 0 && flat < _barSprings.Length ? _barSprings[flat] : 0.0;
    }
    internal double PresenceOf(string seriesKey)
    {
        for (int i = 0; i < _seriesCount; i++)
        {
            if (string.Equals(_seriesKeys[i], seriesKey, StringComparison.Ordinal))
            {
                return i < _presenceSprings.Length ? _presenceSprings[i] : 1.0;
            }
        }
        return 1.0;
    }

    /// <summary>Replays the staggered left-to-right spring bar growth wave.</summary>
    public void PlayReveal()
    {
        int total = _seriesCount * _categoryCount;
        if (total <= 0) return;

        if (!CanAnimate)
        {
            _barSprings.Jump(_targetValues.AsSpan(0, total));
            _meanSpring.Jump(_average);
            _meanOpacity.Jump(ShouldShowAverage ? 1.0 : 0.0);
            InvalidateSurfacePaint();
            return;
        }

        _barSprings.JumpZero(total);
        BuildStaggerDelays(total);
        _barSprings.AnimateTo(
            _targetValues.AsSpan(0, total),
            BarChartMath.GrowSpring,
            allowMotion: true,
            _delayScratch.AsSpan(0, total));

        if (ShouldShowAverage)
        {
            _meanOpacity.Jump(0.0);
            _meanOpacity.AnimateTo(1.0, BarChartMath.FadeStandardSec, allowMotion: true);
            _meanSpring.AnimateTo(_average, BarChartMath.SettleSpring, allowMotion: true);
        }

        KickMotion();
        InvalidateSurfacePaint();
    }

    /// <summary>Toggles visibility of a series by key in multi-series mode with smooth spring collapse/rescale.</summary>
    public void ToggleSeries(string key)
    {
        if (!_isMultiSeries || string.IsNullOrEmpty(key)) return;

        bool wasHidden = IsSeriesHidden(key);
        if (HiddenSeries is null)
        {
            if (wasHidden) _internalHidden.Remove(key);
            else _internalHidden.Add(key);
        }

        var nextHidden = new List<string>(_seriesCount);
        for (int i = 0; i < _seriesCount; i++)
        {
            string k = _seriesKeys[i];
            bool isH = string.Equals(k, key, StringComparison.Ordinal) ? !wasHidden : IsSeriesHidden(k);
            if (isH) nextHidden.Add(k);
        }

        SyncPresenceTargets(animate: true, toggledKey: key, toggledHidden: !wasHidden);
        if (_legendPreviewSeries >= 0 && _legendPreviewSeries < _seriesKeys.Length
            && string.Equals(_seriesKeys[_legendPreviewSeries], key, StringComparison.Ordinal) && !wasHidden)
        {
            _legendPreviewSeries = -1;
        }

        UpdateIsolation(animate: true);
        RecomputeAxisAndAverage(animate: true);
        RefreshActiveReadouts(jumpTooltip: false);
        OnHiddenSeriesChanged?.Invoke(nextHidden.AsReadOnly());

        // Single discrete legend state bump (never per animation frame)
        _legendRevision.Value = _legendRevision.Peek() + 1;
        KickMotion();
        InvalidateSurfacePaint();
    }

    protected override void OnMount()
    {
        if (_needsInitialEntrance)
        {
            _needsInitialEntrance = false;
            if (CanAnimate && HasActiveMotion())
            {
                KickMotion();
            }
        }
        else if (HasActiveMotion())
        {
            KickMotion();
        }
        ApplyTooltipDomState();
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = _legendRevision.Value;

        var tokens = ArcThemeManager.Tokens;
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        if (themeChanged)
        {
            _lastTokens = tokens;
            _paintVersion++;
        }

        bool hasExplicitWidth = float.IsFinite(Width) && Width > 0f;
        float explicitWidth = hasExplicitWidth ? MathF.Max(120f, Width) : 0f;
        float height = MathF.Max(80f, float.IsFinite(Height) ? Height : 220f);
        if (hasExplicitWidth && _surfaceWidth <= 0.0)
        {
            _surfaceWidth = explicitWidth;
        }
        if (_surfaceHeight <= 0.0)
        {
            _surfaceHeight = height;
        }

        SyncDataAndProps(tokens);
        SyncHiddenFromProps();

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;
        _onFrameDelegate ??= OnAnimationFrame;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = height,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = "block w-full select-none touch-none cursor-pointer",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        if (hasExplicitWidth)
        {
            surface.Width = explicitWidth;
            surface.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {height:0.##}px;");
        }
        else
        {
            surface.Style = FormattableString.Invariant($"height: {height:0.##}px;");
        }
        surface.Attributes["data-slot"] = "arc-bar-chart-surface";

        string chartName = !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : "Bar chart");
        var plotChildren = new NodeList(2);
        plotChildren.Add(surface);
        if (ShowTooltip)
        {
            plotChildren.Add(new BarChartTooltipBridge { State = _tooltipState });
        }

        var plotWrapper = new Div
        {
            Ref = _plotFocusRef,
            TabIndex = 0,
            Role = Role.Group,
            Class = "relative outline-none" + (hasExplicitWidth ? string.Empty : " w-full"),
            Style = hasExplicitWidth
                ? FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {height:0.##}px;")
                : FormattableString.Invariant($"height: {height:0.##}px;"),
            OnKeyDown = OnPlotKeyDown,
            OnFocus = _ => OnPlotFocusChanged(true),
            OnBlur = _ => OnPlotFocusChanged(false),
            Children = plotChildren,
        };
        plotWrapper.Attributes["aria-label"] = $"{chartName}. Use arrow keys to step across bars, Home and End to jump, Escape to clear.";
        plotWrapper.Attributes["data-slot"] = "arc-bar-chart-plot";

        var children = new NodeList(5);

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

        if (ShouldShowHeadline)
        {
            SyncHeadlineSnapshot(notify: false);
            children.Add(new BarChartHeadlineBridge { State = _headlineState });
        }

        if (ShouldShowLegend)
        {
            children.Add(BuildLegend(tokens));
        }

        children.Add(plotWrapper);

        bool useFrame = ShowFrame ?? true;
        string baseClasses = useFrame
            ? (hasExplicitWidth
                ? "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting"
                : "flex w-full flex-col rounded-panel border border-border bg-surface p-4 shadow-resting")
            : (hasExplicitWidth
                ? "inline-flex flex-col bg-surface"
                : "flex w-full flex-col bg-surface");

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-bar-chart",
            baseClasses,
            Class,
            Rest);
        root.Attributes["data-orientation"] = Orientation == BarChartOrientation.Horizontal ? "horizontal" : "vertical";
        root.Attributes["data-mode"] = _isMultiSeries
            ? (Mode == BarChartMode.Stacked ? "stacked" : "grouped")
            : "single";

        if (IsMounted && HasActiveMotion())
        {
            KickMotion();
        }
        return root;
    }

    private Node BuildLegend(ArcDesignTokens tokens)
    {
        var items = new NodeList(_seriesCount);
        for (int i = 0; i < _seriesCount; i++)
        {
            int idx = i;
            string key = _seriesKeys[i];
            string name = _seriesNames[i];
            bool isHidden = IsSeriesHidden(key);
            Color baseColor = _seriesColors[i];
            Color swatchColor = isHidden ? Oklch.WithAlpha(baseColor, 0.35) : baseColor;
            string swatchTransform = isHidden ? "transform: scale(0.6);" : "transform: scale(1);";

            var swatch = new Div
            {
                Class = "size-2.5 rounded-[3px] shrink-0 transition-transform",
                Style = $"background-color: {Oklch.ToCssHex(swatchColor)}; {swatchTransform}",
            };
            swatch.Attributes["aria-hidden"] = "true";

            var nameNode = new UIText(name)
            {
                Class = ArcParts.Cn(
                    "text-[13px] leading-none truncate",
                    isHidden ? "text-muted line-through opacity-72" : "text-secondary group-hover:text-foreground"),
            };

            var pill = new UIButton
            {
                Class = ArcParts.Cn(
                    "group inline-flex h-8 items-center gap-2 rounded-pill border-0 bg-transparent px-2.5 py-1 text-[13px] font-normal cursor-pointer outline-none transition-colors hover:bg-foreground/5 focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHidden ? "opacity-75" : null),
                OnClick = _ => ToggleSeries(key),
                OnPointerEnter = _ => OnLegendPreview(idx, true),
                OnPointerLeave = _ => OnLegendPreview(idx, false),
                OnFocus = _ => OnLegendPreview(idx, true),
                OnBlur = _ => OnLegendPreview(idx, false),
                Children = [swatch, nameNode],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["aria-pressed"] = isHidden ? "false" : "true";
            pill.Attributes["data-slot"] = "arc-bar-chart-legend-item";
            pill.Attributes["data-series-key"] = key;
            items.Add(pill);
        }

        var legend = new Div
        {
            Class = "flex flex-wrap items-center gap-x-1 gap-y-0.5 mb-3 -mx-2",
            Children = items,
        };
        legend.Attributes["data-slot"] = "arc-bar-chart-legend";
        return legend;
    }

    // -------------------------------------------------------------------------
    // Data Sync & Spring Retargeting
    // -------------------------------------------------------------------------

    private bool ShouldShowHeadline => ShowHeadline ?? !string.IsNullOrEmpty(Period);

    private bool ShouldShowAverage => ShowAverage ?? (ShouldShowHeadline && (!_isMultiSeries || Mode == BarChartMode.Stacked));

    private bool ShouldShowLegend => ShowLegend ?? (_isMultiSeries && _seriesCount > 1);

    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private bool CanAnimate => EffectiveMotionLevel == ArcMotionLevel.Full;

    private bool CanFade => EffectiveMotionLevel != ArcMotionLevel.Off;

    private void SyncDataAndProps(ArcDesignTokens tokens)
    {
        var seriesInput = Series;
        bool multi = seriesInput is { Count: > 0 };
        var dataInput = Data ?? Array.Empty<ChartDatum>();
        var labelsInput = Labels;
        var keysInput = Keys;

        int nextSeriesCount = multi ? seriesInput!.Count : (dataInput.Count > 0 ? 1 : 0);
        int nextCatCount;
        if (multi)
        {
            nextCatCount = labelsInput?.Count ?? 0;
            for (int s = 0; s < seriesInput!.Count; s++)
            {
                int vc = seriesInput[s].Values?.Count ?? 0;
                if (vc > nextCatCount) nextCatCount = vc;
            }
        }
        else
        {
            nextCatCount = dataInput.Count;
        }

        // Detect changes without allocating on steady frames
        bool structuralChange = !_initialized
            || multi != _isMultiSeries
            || nextSeriesCount != _seriesCount
            || nextCatCount != _categoryCount
            || _lastMode != Mode
            || _lastOrientation != Orientation
            || _lastYMax != YMaximum
            || _lastColorByCategory != ColorByCategory;

        bool dataChanged = structuralChange;
        bool labelsChanged = structuralChange;

        if (!dataChanged)
        {
            if (multi)
            {
                for (int s = 0; s < nextSeriesCount; s++)
                {
                    var src = seriesInput![s];
                    Color col = src.Color ?? BarChartMath.SeriesColor(s, tokens);
                    if (!string.Equals(_seriesKeys[s], src.Key, StringComparison.Ordinal)
                        || !string.Equals(_seriesNames[s], src.Name, StringComparison.Ordinal)
                        || _seriesColors[s] != col)
                    {
                        dataChanged = true;
                        break;
                    }
                    var vals = src.Values;
                    for (int c = 0; c < nextCatCount; c++)
                    {
                        double v = vals is not null && c < vals.Count && double.IsFinite(vals[c]) && vals[c] > 0.0 ? vals[c] : 0.0;
                        if (Math.Abs(_targetValues[s * nextCatCount + c] - v) > 1e-12)
                        {
                            dataChanged = true;
                            break;
                        }
                    }
                    if (dataChanged) break;
                }
            }
            else if (nextCatCount > 0)
            {
                if (_seriesColors.Length == 0 || _seriesColors[0] != tokens.Accent)
                {
                    dataChanged = true;
                }
                for (int c = 0; c < nextCatCount && !dataChanged; c++)
                {
                    var d = dataInput[c];
                    double v = double.IsFinite(d.Value) && d.Value > 0.0 ? d.Value : 0.0;
                    if (Math.Abs(_targetValues[c] - v) > 1e-12
                        || _datumColors[c] != d.Color)
                    {
                        dataChanged = true;
                    }
                    string lbl = labelsInput is not null && c < labelsInput.Count ? labelsInput[c] : d.Label;
                    if (!string.Equals(_categoryLabels[c], lbl, StringComparison.Ordinal))
                    {
                        labelsChanged = true;
                    }
                }
            }
        }

        if (!labelsChanged && multi && nextCatCount > 0)
        {
            for (int c = 0; c < nextCatCount; c++)
            {
                string lbl = labelsInput is not null && c < labelsInput.Count
                    ? labelsInput[c]
                    : (c + 1).ToString(CultureInfo.InvariantCulture);
                if (!string.Equals(_categoryLabels[c], lbl, StringComparison.Ordinal))
                {
                    labelsChanged = true;
                    break;
                }
            }
        }

        if (!dataChanged && !labelsChanged)
        {
            // Still ensure series colors stay synced with Light/Dark theme token changes
            RefreshSeriesColors(tokens, multi, seriesInput);
            return;
        }

        bool wasInitialized = _initialized;
        int prevCatCount = _categoryCount;
        bool sameKeys = wasInitialized && prevCatCount == nextCatCount && CheckSameKeys(multi, dataInput, labelsInput, keysInput, nextCatCount);

        _isMultiSeries = multi;
        _seriesCount = nextSeriesCount;
        _categoryCount = nextCatCount;
        _lastMode = Mode;
        _lastOrientation = Orientation;
        _lastYMax = YMaximum;
        _lastColorByCategory = ColorByCategory;

        EnsureDataBuffers(nextSeriesCount, nextCatCount);

        // Populate category keys & labels
        for (int c = 0; c < nextCatCount; c++)
        {
            string lbl = labelsInput is not null && c < labelsInput.Count
                ? labelsInput[c]
                : (!multi && c < dataInput.Count ? dataInput[c].Label : (c + 1).ToString(CultureInfo.InvariantCulture));
            string key = keysInput is not null && c < keysInput.Count ? keysInput[c] : lbl;
            _categoryLabels[c] = lbl ?? string.Empty;
            _categoryKeys[c] = key ?? string.Empty;
        }
        _labelsVersion++;

        // Populate series metadata & target values
        if (multi)
        {
            for (int s = 0; s < nextSeriesCount; s++)
            {
                var src = seriesInput![s];
                _seriesKeys[s] = src.Key;
                _seriesNames[s] = src.Name;
                _seriesColors[s] = src.Color ?? BarChartMath.SeriesColor(s, tokens);
                var vals = src.Values;
                for (int c = 0; c < nextCatCount; c++)
                {
                    double v = vals is not null && c < vals.Count && double.IsFinite(vals[c]) && vals[c] > 0.0 ? vals[c] : 0.0;
                    int flat = s * nextCatCount + c;
                    _targetValues[flat] = v;
                    _formattedBarValues[flat] = BarChartMath.FormatValue(v, FormatValue);
                }
            }
        }
        else if (nextCatCount > 0)
        {
            _seriesKeys[0] = "value";
            _seriesNames[0] = !string.IsNullOrEmpty(Label) ? Label! : ValueLabel;
            _seriesColors[0] = tokens.Accent;
            for (int c = 0; c < nextCatCount; c++)
            {
                var d = dataInput[c];
                double v = double.IsFinite(d.Value) && d.Value > 0.0 ? d.Value : 0.0;
                _datumColors[c] = d.Color;
                _targetValues[c] = v;
                _formattedBarValues[c] = BarChartMath.FormatValue(v, FormatValue);
            }
        }

        if (wasInitialized && !sameKeys && _activeCategory >= 0)
        {
            SetActive(-1, -1, fromKeyboard: false);
        }

        // Sync series presence springs
        SyncPresenceTargets(animate: wasInitialized && CanAnimate, toggledKey: null, toggledHidden: false);

        // Compute stack total formatted strings, average, and nice 1-2-5 axis ticks
        RecomputeAxisAndAverage(animate: wasInitialized && CanAnimate);

        int totalBars = nextSeriesCount * nextCatCount;
        if (!wasInitialized)
        {
            _initialized = true;
            if (AnimateOnMount && CanAnimate && totalBars > 0)
            {
                _barSprings.JumpZero(totalBars);
                BuildStaggerDelays(totalBars);
                _barSprings.AnimateTo(
                    _targetValues.AsSpan(0, totalBars),
                    BarChartMath.GrowSpring,
                    allowMotion: true,
                    _delayScratch.AsSpan(0, totalBars));

                _meanSpring.Jump(_average);
                _meanOpacity.Jump(0.0);
                if (ShouldShowAverage)
                {
                    _meanOpacity.AnimateTo(1.0, BarChartMath.FadeStandardSec, allowMotion: true);
                }
                _needsInitialEntrance = true;
            }
            else
            {
                _barSprings.Jump(_targetValues.AsSpan(0, totalBars));
                _meanSpring.Jump(_average);
                _meanOpacity.Jump(ShouldShowAverage ? 1.0 : 0.0);
            }
        }
        else
        {
            if (totalBars > 0)
            {
                if (CanAnimate)
                {
                    if (!sameKeys && nextCatCount != prevCatCount)
                    {
                        BuildStaggerDelays(totalBars);
                        _barSprings.AnimateTo(
                            _targetValues.AsSpan(0, totalBars),
                            BarChartMath.SettleSpring,
                            allowMotion: true,
                            _delayScratch.AsSpan(0, totalBars));
                    }
                    else
                    {
                        _barSprings.AnimateTo(
                            _targetValues.AsSpan(0, totalBars),
                            BarChartMath.SettleSpring,
                            allowMotion: true);
                    }
                }
                else
                {
                    _barSprings.Jump(_targetValues.AsSpan(0, totalBars));
                }
            }
            else
            {
                _barSprings.JumpZero(0);
            }

            if (ShouldShowAverage)
            {
                _meanOpacity.AnimateTo(1.0, BarChartMath.FadeStandardSec, CanFade);
            }
            else
            {
                _meanOpacity.AnimateTo(0.0, BarChartMath.FadeInstantSec, CanFade);
            }

            if (!string.IsNullOrEmpty(Period))
            {
                _announcement = $"{Period}. {AverageLabel} {BarChartMath.FormatWithUnit(Math.Round(_average), Unit, FormatValue)}.";
            }
        }

        CopySpringBuffersForRender();
        SyncHeadlineSnapshot(notify: false);
        _paintVersion++;
    }

    private void RefreshSeriesColors(ArcDesignTokens tokens, bool multi, IReadOnlyList<BarSeries>? seriesInput)
    {
        if (multi && seriesInput is not null)
        {
            for (int s = 0; s < _seriesCount && s < seriesInput.Count; s++)
            {
                _seriesColors[s] = seriesInput[s].Color ?? BarChartMath.SeriesColor(s, tokens);
            }
        }
        else if (_seriesCount > 0)
        {
            _seriesColors[0] = tokens.Accent;
        }
    }

    private bool CheckSameKeys(
        bool multi,
        IReadOnlyList<ChartDatum> dataInput,
        IReadOnlyList<string>? labelsInput,
        IReadOnlyList<string>? keysInput,
        int count)
    {
        if (_categoryKeys.Length < count) return false;
        for (int c = 0; c < count; c++)
        {
            string lbl = labelsInput is not null && c < labelsInput.Count
                ? labelsInput[c]
                : (!multi && c < dataInput.Count ? dataInput[c].Label : (c + 1).ToString(CultureInfo.InvariantCulture));
            string key = keysInput is not null && c < keysInput.Count ? keysInput[c] : lbl;
            if (!string.Equals(_categoryKeys[c], key, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    private void EnsureDataBuffers(int seriesCount, int catCount)
    {
        int total = seriesCount * catCount;
        if (_categoryKeys.Length < catCount)
        {
            int cap = Math.Max(catCount, 16);
            _categoryKeys = new string[cap];
            _categoryLabels = new string[cap];
            _datumColors = new Color?[cap];
            _formattedStackTotals = new string[cap];
            _catHighlights = new BarChartMath.ScalarTween[cap];
            _catHighlightRenderBuf = new double[cap];
        }
        if (_seriesKeys.Length < seriesCount)
        {
            int cap = Math.Max(seriesCount, 8);
            _seriesKeys = new string[cap];
            _seriesNames = new string[cap];
            _seriesColors = new Color[cap];
            _presenceTargets = new double[cap];
            _presenceRenderBuf = new double[cap];
        }
        if (_targetValues.Length < total)
        {
            int cap = Math.Max(total, 32);
            _targetValues = new double[cap];
            _barRenderBuf = new double[cap];
            _delayScratch = new double[cap];
            _formattedBarValues = new string[cap];
        }
    }

    private void BuildStaggerDelays(int totalBars)
    {
        int cats = Math.Max(1, _categoryCount);
        double step = Math.Min(BarChartMath.StaggerItemSeconds, BarChartMath.StaggerRevealCapSeconds / cats);
        for (int s = 0; s < _seriesCount; s++)
        {
            double seriesOffset = s * 0.025;
            for (int c = 0; c < _categoryCount; c++)
            {
                int idx = s * _categoryCount + c;
                if (idx < totalBars)
                {
                    _delayScratch[idx] = c * step + seriesOffset;
                }
            }
        }
    }

    private bool IsSeriesHidden(string key)
    {
        if (HiddenSeries is { } controlled)
        {
            for (int i = 0; i < controlled.Count; i++)
            {
                if (string.Equals(controlled[i], key, StringComparison.Ordinal)) return true;
            }
            return false;
        }
        return _internalHidden.Contains(key);
    }

    private void SyncHiddenFromProps()
    {
        if (!_isMultiSeries || HiddenSeries is null) return;
        bool diff = false;
        for (int s = 0; s < _seriesCount; s++)
        {
            double target = IsSeriesHidden(_seriesKeys[s]) ? 0.0 : 1.0;
            if (Math.Abs(_presenceSprings.TargetAt(s) - target) > 1e-6)
            {
                diff = true;
                break;
            }
        }
        if (diff)
        {
            SyncPresenceTargets(animate: CanAnimate, toggledKey: null, toggledHidden: false);
            RecomputeAxisAndAverage(animate: CanAnimate);
        }
    }

    private void SyncPresenceTargets(bool animate, string? toggledKey, bool toggledHidden)
    {
        if (_seriesCount <= 0)
        {
            _presenceSprings.JumpZero(0);
            return;
        }

        for (int s = 0; s < _seriesCount; s++)
        {
            bool hidden = toggledKey is not null && string.Equals(_seriesKeys[s], toggledKey, StringComparison.Ordinal)
                ? toggledHidden
                : IsSeriesHidden(_seriesKeys[s]);
            _presenceTargets[s] = hidden ? 0.0 : 1.0;
        }

        if (!animate || !CanAnimate)
        {
            _presenceSprings.Jump(_presenceTargets.AsSpan(0, _seriesCount));
        }
        else
        {
            var spec = toggledKey is not null && toggledHidden ? BarChartMath.CollapseSpring : BarChartMath.SettleSpring;
            _presenceSprings.AnimateTo(_presenceTargets.AsSpan(0, _seriesCount), spec, allowMotion: true);
        }
    }

    private void RecomputeAxisAndAverage(bool animate)
    {
        double peak = 0.0;
        double sum = 0.0;

        if (_categoryCount > 0 && _seriesCount > 0)
        {
            if (!_isMultiSeries)
            {
                for (int c = 0; c < _categoryCount; c++)
                {
                    double v = _targetValues[c];
                    sum += v;
                    if (v > peak) peak = v;
                }
                _average = sum / _categoryCount;
            }
            else if (Mode == BarChartMode.Stacked)
            {
                for (int c = 0; c < _categoryCount; c++)
                {
                    double catSum = 0.0;
                    for (int s = 0; s < _seriesCount; s++)
                    {
                        if (_presenceTargets[s] > 0.5)
                        {
                            catSum += _targetValues[s * _categoryCount + c];
                        }
                    }
                    _formattedStackTotals[c] = BarChartMath.FormatValue(catSum, FormatValue);
                    sum += catSum;
                    if (catSum > peak) peak = catSum;
                }
                _average = sum / _categoryCount;
            }
            else
            {
                int visibleSeries = 0;
                for (int s = 0; s < _seriesCount; s++)
                {
                    if (_presenceTargets[s] <= 0.5) continue;
                    visibleSeries++;
                    for (int c = 0; c < _categoryCount; c++)
                    {
                        double v = _targetValues[s * _categoryCount + c];
                        sum += v;
                        if (v > peak) peak = v;
                    }
                }
                _average = visibleSeries > 0 ? sum / (_categoryCount * visibleSeries) : 0.0;
            }
        }
        else
        {
            _average = 0.0;
        }

        double domainMax = YMaximum is { } ym && double.IsFinite(ym) && ym > 0.0 ? ym : peak;
        var ticks = BarChartMath.ComputeNiceTicks(domainMax, maxRows: 4);
        _axis.SetTicks(ticks, FormatAxisTick, animate && CanAnimate, CanFade);

        if (animate && CanAnimate)
        {
            _meanSpring.AnimateTo(_average, BarChartMath.SettleSpring, allowMotion: true);
        }
        else
        {
            _meanSpring.Jump(_average);
        }
    }

    private string FormatAxisTick(double value)
    {
        if (TickFormatter is not null) return TickFormatter(value);
        return BarChartMath.FormatValue(value, FormatValue);
    }

    private string ResolveMeanLabel(double roundedMean)
    {
        if (roundedMean != _lastMeanLabelVal)
        {
            _lastMeanLabelVal = roundedMean;
            _meanLabelText = $"Avg {BarChartMath.FormatValue(roundedMean, FormatValue)}";
        }
        return _meanLabelText;
    }

    // -------------------------------------------------------------------------
    // Pointer & Keyboard Interaction (ZERO BarChart DOM rebuilds!)
    // -------------------------------------------------------------------------

    private void OnSurfaceBoxChanged(Rect box, float dpr)
    {
        if (box.Width > 0f && box.Height > 0f)
        {
            _surfaceWidth = box.Width;
            _surfaceHeight = box.Height;
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (_categoryCount <= 0 || _seriesCount <= 0) return;
        if (e.PointerType != PointerType.Mouse && _surfaceRef.Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            _pointerCaptured = true;
            _capturedPointerId = e.PointerId;
        }
        UpdatePointerHit(e);
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (_categoryCount <= 0 || _seriesCount <= 0) return;
        if (e.PointerType == PointerType.Mouse || _pointerCaptured || (e.Buttons & PointerButtons.Left) != 0)
        {
            UpdatePointerHit(e);
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (_pointerCaptured && e.PointerId == _capturedPointerId)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _pointerCaptured = false;
            _capturedPointerId = -1;
            if (e.PointerType != PointerType.Mouse)
            {
                SetActive(-1, -1, fromKeyboard: false);
            }
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            _capturedPointerId = -1;
            SetActive(-1, -1, fromKeyboard: false);
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse)
        {
            SetActive(-1, -1, fromKeyboard: false);
        }
    }

    private void UpdatePointerHit(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el) return;

        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        _surfaceWidth = rect.Width;
        _surfaceHeight = rect.Height;

        var tokens = ArcThemeManager.Tokens;
        var layout = _renderer.ComputeLayout(
            new Rect(0f, 0f, rect.Width, rect.Height),
            Orientation,
            ShowXAxis,
            ShowYAxis,
            ShowValueLabels,
            _categoryLabels,
            _lastTextEngine,
            tokens);

        float localX = e.Position.X - rect.Left;
        float localY = e.Position.Y - rect.Top;

        int hitCat;
        int hitSeries = -1;

        if (Orientation == BarChartOrientation.Vertical)
        {
            if (localX < layout.Left - 8f || localX > layout.Right + 8f || localY < 0f || localY > rect.Height)
            {
                SetActive(-1, -1, fromKeyboard: false);
                return;
            }
            float slotW = layout.Width / _categoryCount;
            hitCat = Math.Clamp((int)MathF.Floor((localX - layout.Left) / MathF.Max(1f, slotW)), 0, _categoryCount - 1);

            if (_isMultiSeries && Mode == BarChartMode.Grouped)
            {
                hitSeries = HitGroupedSeries(localX - (layout.Left + hitCat * slotW), slotW);
            }
            else if (_isMultiSeries && Mode == BarChartMode.Stacked)
            {
                hitSeries = HitStackedSeriesVertical(hitCat, localY, layout);
            }
        }
        else
        {
            if (localY < layout.Top - 6f || localY > layout.Bottom + 6f || localX < 0f || localX > rect.Width)
            {
                SetActive(-1, -1, fromKeyboard: false);
                return;
            }
            float slotH = layout.Height / _categoryCount;
            hitCat = Math.Clamp((int)MathF.Floor((localY - layout.Top) / MathF.Max(1f, slotH)), 0, _categoryCount - 1);

            if (_isMultiSeries && Mode == BarChartMode.Grouped)
            {
                hitSeries = HitGroupedSeries(localY - (layout.Top + hitCat * slotH), slotH);
            }
            else if (_isMultiSeries && Mode == BarChartMode.Stacked)
            {
                hitSeries = HitStackedSeriesHorizontal(hitCat, localX, layout);
            }
        }

        SetActive(hitCat, hitSeries, fromKeyboard: false);
    }

    private int HitGroupedSeries(float offsetInSlot, float slotSpan)
    {
        int visibleCount = 0;
        for (int s = 0; s < _seriesCount; s++)
        {
            if (_presenceTargets[s] > 0.5) visibleCount++;
        }
        if (visibleCount <= 1) return -1;

        float groupSpan = slotSpan * (float)BarChartMath.GroupFillRatio;
        float start = (slotSpan - groupSpan) * 0.5f;
        float rel = Math.Clamp((offsetInSlot - start) / MathF.Max(1f, groupSpan), 0f, 0.9999f);
        int targetRank = (int)(rel * visibleCount);
        int rank = 0;
        for (int s = 0; s < _seriesCount; s++)
        {
            if (_presenceTargets[s] <= 0.5) continue;
            if (rank == targetRank) return s;
            rank++;
        }
        return -1;
    }

    private int HitStackedSeriesVertical(int cat, float localY, BarChartRenderer.PlotLayout layout)
    {
        double topVal = Math.Max(1e-9, _axis.Max);
        double acc = 0.0;
        for (int s = 0; s < _seriesCount; s++)
        {
            if (_presenceTargets[s] <= 0.5) continue;
            double v = _barSprings[s * _categoryCount + cat];
            if (v <= 0.0001) continue;
            float segBottom = layout.Bottom - (float)(acc / topVal * layout.Height);
            acc += v;
            float segTop = layout.Bottom - (float)(acc / topVal * layout.Height);
            if (localY >= segTop && localY <= segBottom) return s;
        }
        return -1;
    }

    private int HitStackedSeriesHorizontal(int cat, float localX, BarChartRenderer.PlotLayout layout)
    {
        double topVal = Math.Max(1e-9, _axis.Max);
        double acc = 0.0;
        for (int s = 0; s < _seriesCount; s++)
        {
            if (_presenceTargets[s] <= 0.5) continue;
            double v = _barSprings[s * _categoryCount + cat];
            if (v <= 0.0001) continue;
            float segLeft = layout.Left + (float)(acc / topVal * layout.Width);
            acc += v;
            float segRight = layout.Left + (float)(acc / topVal * layout.Width);
            if (localX >= segLeft && localX <= segRight) return s;
        }
        return -1;
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        if (_categoryCount <= 0) return;

        int last = _categoryCount - 1;
        int page = Math.Min(7, _categoryCount); // Exact TKCode.Arc BarChart paging (at most 7 bars)
        string key = e.Key ?? string.Empty;
        PhysicalKey phys = e.PhysicalKey;

        if (phys == PhysicalKey.Escape || string.Equals(key, "Escape", StringComparison.Ordinal))
        {
            if (_activeCategory >= 0)
            {
                e.StopPropagation();
                e.PreventDefault();
                SetActive(-1, -1, fromKeyboard: true);
            }
            return;
        }

        int current = _activeCategory;
        int next = -2;

        if (phys == PhysicalKey.Home || string.Equals(key, "Home", StringComparison.Ordinal))
        {
            next = 0;
        }
        else if (phys == PhysicalKey.End || string.Equals(key, "End", StringComparison.Ordinal))
        {
            next = last;
        }
        else if (phys == PhysicalKey.ArrowLeft || string.Equals(key, "ArrowLeft", StringComparison.Ordinal))
        {
            next = current < 0 ? last : Math.Max(0, current - 1);
        }
        else if (phys == PhysicalKey.ArrowRight || string.Equals(key, "ArrowRight", StringComparison.Ordinal))
        {
            next = current < 0 ? 0 : Math.Min(last, current + 1);
        }
        else if (phys == PhysicalKey.ArrowDown || string.Equals(key, "ArrowDown", StringComparison.Ordinal))
        {
            next = Orientation == BarChartOrientation.Horizontal
                ? (current < 0 ? 0 : Math.Min(last, current + 1))
                : (current < 0 ? last : Math.Max(0, current - 1));
        }
        else if (phys == PhysicalKey.ArrowUp || string.Equals(key, "ArrowUp", StringComparison.Ordinal))
        {
            next = Orientation == BarChartOrientation.Horizontal
                ? (current < 0 ? last : Math.Max(0, current - 1))
                : (current < 0 ? 0 : Math.Min(last, current + 1));
        }
        else if (phys == PhysicalKey.PageDown || string.Equals(key, "PageDown", StringComparison.Ordinal))
        {
            next = current < 0 ? last : Math.Max(0, current - page);
        }
        else if (phys == PhysicalKey.PageUp || string.Equals(key, "PageUp", StringComparison.Ordinal))
        {
            next = current < 0 ? 0 : Math.Min(last, current + page);
        }

        if (next >= 0)
        {
            e.StopPropagation();
            e.PreventDefault();
            _plotShowFocusRing = true;
            SetActive(next, _activeSeries, fromKeyboard: true);
        }
    }

    private void OnPlotFocusChanged(bool focused)
    {
        _plotFocused = focused;
        _plotShowFocusRing = focused;
        if (!focused)
        {
            SetActive(-1, -1, fromKeyboard: false);
        }
        else if (_activeCategory < 0 && _categoryCount > 0)
        {
            SetActive(_categoryCount - 1, -1, fromKeyboard: true);
        }
        InvalidateSurfacePaint();
    }

    private void OnLegendPreview(int seriesIndex, bool enter)
    {
        int next = enter && seriesIndex >= 0 && seriesIndex < _seriesCount && !IsSeriesHidden(_seriesKeys[seriesIndex])
            ? seriesIndex
            : -1;
        if (_legendPreviewSeries == next) return;
        _legendPreviewSeries = next;
        UpdateIsolation(animate: true);
        KickMotion();
        InvalidateSurfacePaint();
    }

    private void SetActive(int categoryIndex, int seriesIndex, bool fromKeyboard)
    {
        if (categoryIndex < 0 || categoryIndex >= _categoryCount)
        {
            categoryIndex = -1;
            seriesIndex = -1;
        }
        if (seriesIndex < 0 || seriesIndex >= _seriesCount || !_isMultiSeries)
        {
            seriesIndex = -1;
        }

        bool changed = categoryIndex != _activeCategory || seriesIndex != _activeSeries;
        if (!changed && !fromKeyboard)
        {
            return;
        }

        _activeCategory = categoryIndex;
        _activeSeries = seriesIndex;

        if (categoryIndex >= 0)
        {
            if (!_wasScrubbing || !CanAnimate)
            {
                _crosshairSpring.Jump(categoryIndex);
            }
            else
            {
                _crosshairSpring.AnimateTo(categoryIndex, BarChartMath.GlideSpring, allowMotion: true);
            }
            _wasScrubbing = true;
            _scrubTween.AnimateTo(1.0, BarChartMath.FadeInstantSec, CanFade);
        }
        else
        {
            _wasScrubbing = false;
            _scrubTween.AnimateTo(0.0, BarChartMath.FadeInstantSec, CanFade);
        }

        for (int c = 0; c < _categoryCount; c++)
        {
            double target = c == categoryIndex ? 1.0 : 0.0;
            _catHighlights[c].AnimateTo(target, BarChartMath.FadeFastSec, CanFade);
        }

        UpdateIsolation(animate: true);
        RefreshActiveReadouts(jumpTooltip: false);

        if (changed)
        {
            string? activeKey = ActiveSeriesKey;
            OnActiveChanged?.Invoke(ActiveIndex, activeKey);
        }

        if (HasActiveMotion())
        {
            KickMotion();
        }
        InvalidateSurfacePaint();
    }

    private void UpdateIsolation(bool animate)
    {
        bool isolated = ResolveEffectiveActiveSeries() >= 0;
        _isolateTween.AnimateTo(isolated ? 1.0 : 0.0, BarChartMath.FadeFastSec, animate && CanFade);
    }

    private int ResolveEffectiveActiveSeries()
    {
        if (!_isMultiSeries) return -1;
        if (_legendPreviewSeries >= 0 && _legendPreviewSeries < _seriesCount && !IsSeriesHidden(_seriesKeys[_legendPreviewSeries]))
        {
            return _legendPreviewSeries;
        }
        if (_activeSeries >= 0 && _activeSeries < _seriesCount && !IsSeriesHidden(_seriesKeys[_activeSeries]))
        {
            return _activeSeries;
        }
        return -1;
    }

    private void RefreshActiveReadouts(bool jumpTooltip)
    {
        SyncHeadlineSnapshot(notify: true);
        SyncTooltipTargetAndContent(jumpTooltip);
        ApplyTooltipDomState();
    }

    private void SyncHeadlineSnapshot(bool notify)
    {
        if (!ShouldShowHeadline) return;

        bool scrubbing = _activeCategory >= 0 && _activeCategory < _categoryCount;
        string kind = scrubbing ? ValueLabel : AverageLabel;
        double val;
        if (scrubbing)
        {
            if (!_isMultiSeries)
            {
                val = _targetValues[_activeCategory];
            }
            else
            {
                double sum = 0.0;
                for (int s = 0; s < _seriesCount; s++)
                {
                    if (_presenceTargets[s] > 0.5) sum += _targetValues[s * _categoryCount + _activeCategory];
                }
                val = sum;
            }
        }
        else
        {
            val = Math.Round(_average);
        }

        string formatted = BarChartMath.FormatValue(val, FormatValue);
        string when = scrubbing ? _categoryLabels[_activeCategory] : (Period ?? string.Empty);
        _headlineState.Update(kind, formatted, Unit ?? string.Empty, when, notify);
    }

    private void SyncTooltipTargetAndContent(bool forceJump)
    {
        if (!ShowTooltip)
        {
            _tipOpen = false;
            _tipPresence.Jump(0.0);
            return;
        }

        int cat = _activeCategory;
        if (cat < 0 || cat >= _categoryCount || _seriesCount <= 0)
        {
            if (_tipOpen)
            {
                _tipOpen = false;
                _tipPresence.AnimateTo(0.0, BarChartMath.FadeFastSec, CanFade);
            }
            return;
        }

        var tokens = ArcThemeManager.Tokens;
        float w = (float)(_surfaceWidth > 0.0 ? _surfaceWidth : (Width > 0f ? Width : 440f));
        float h = (float)(_surfaceHeight > 0.0 ? _surfaceHeight : (Height > 0f ? Height : 220f));
        var layout = _renderer.ComputeLayout(
            new Rect(0f, 0f, w, h),
            Orientation,
            ShowXAxis,
            ShowYAxis,
            ShowValueLabels,
            _categoryLabels,
            _lastTextEngine,
            tokens);

        double topVal = Math.Max(1e-9, _axis.TargetMax > 0.0 ? _axis.TargetMax : _axis.Max);
        double tx;
        double ty;

        if (Orientation == BarChartOrientation.Vertical)
        {
            double slotW = layout.Width / _categoryCount;
            double centerX = layout.Left + (cat + 0.5) * slotW;
            double barVal = ResolveCategoryAnchorValue(cat);
            double barH = Math.Clamp(barVal / topVal, 0.0, 1.0) * layout.Height;
            double barTop = layout.Bottom - barH;

            double halfEdge = Math.Min(74.0, w * 0.35);
            tx = Math.Clamp(centerX, halfEdge, Math.Max(halfEdge, w - halfEdge));
            ty = Math.Clamp(barTop - 44.0, 6.0, Math.Max(6.0, h - 54.0));
        }
        else
        {
            double slotH = layout.Height / _categoryCount;
            double centerY = layout.Top + (cat + 0.5) * slotH;
            double barVal = ResolveCategoryAnchorValue(cat);
            double barW = Math.Clamp(barVal / topVal, 0.0, 1.0) * layout.Width;
            double barEnd = layout.Left + barW;

            double halfEdge = Math.Min(74.0, w * 0.35);
            tx = Math.Clamp(barEnd + 14.0, halfEdge, Math.Max(halfEdge, w - halfEdge));
            ty = Math.Clamp(centerY - 22.0, 6.0, Math.Max(6.0, h - 54.0));
        }

        bool firstAppear = forceJump || !_tipPosInitialized || (!_tipOpen && _tipPresence.Value <= 0.002);
        _tipOpen = true;
        _tipPosInitialized = true;

        if (firstAppear || !CanAnimate)
        {
            _tipX.Jump(tx);
            _tipY.Jump(ty);
        }
        else
        {
            _tipX.AnimateTo(tx, BarChartMath.GlideSpring, allowMotion: true, minRestDelta: 0.12);
            _tipY.AnimateTo(ty, BarChartMath.GlideSpring, allowMotion: true, minRestDelta: 0.12);
        }

        _tipPresence.AnimateTo(1.0, BarChartMath.FadeFastSec, CanFade);

        // Update discrete tooltip content (ONLY on index/series change; BarChart.BuildCount stays constant!)
        string catLabel = _categoryLabels[cat];
        if (!_isMultiSeries)
        {
            double v = _targetValues[cat];
            Color dotCol = _datumColors[cat] ?? (ColorByCategory ? BarChartMath.SeriesColor(cat % 4, tokens) : _seriesColors[0]);
            string valText = BarChartMath.FormatWithUnit(v, Unit, FormatValue);
            _tooltipState.UpdateSingle(catLabel, valText, dotCol);
            _announcement = $"{catLabel}: {valText}";
        }
        else
        {
            int activeS = ResolveEffectiveActiveSeries();
            _tooltipRowsScratch.Clear();
            double total = 0.0;
            for (int s = 0; s < _seriesCount; s++)
            {
                if (_presenceTargets[s] <= 0.5) continue;
                double v = _targetValues[s * _categoryCount + cat];
                total += v;
                _tooltipRowsScratch.Add(new TooltipRowData(
                    _seriesNames[s],
                    BarChartMath.FormatWithUnit(v, Unit, FormatValue),
                    _seriesColors[s],
                    Emphasized: activeS == s,
                    Dimmed: activeS >= 0 && activeS != s));
            }
            string? totalText = Mode == BarChartMode.Stacked && _tooltipRowsScratch.Count > 1
                ? BarChartMath.FormatWithUnit(total, Unit, FormatValue)
                : null;
            _tooltipState.UpdateMulti(catLabel, _tooltipRowsScratch, totalText);
            _announcement = $"{catLabel}: {BarChartMath.FormatWithUnit(total, Unit, FormatValue)}";
        }
    }

    private double ResolveCategoryAnchorValue(int cat)
    {
        if (!_isMultiSeries) return _targetValues[cat];
        if (Mode == BarChartMode.Stacked)
        {
            double sum = 0.0;
            for (int s = 0; s < _seriesCount; s++)
            {
                if (_presenceTargets[s] > 0.5) sum += _targetValues[s * _categoryCount + cat];
            }
            return sum;
        }
        double peak = 0.0;
        for (int s = 0; s < _seriesCount; s++)
        {
            if (_presenceTargets[s] > 0.5)
            {
                double v = _targetValues[s * _categoryCount + cat];
                if (v > peak) peak = v;
            }
        }
        return peak;
    }

    /// <summary>
    /// Imperatively updates tooltip position, opacity, scale, and data-slot/data-state on the mounted
    /// tooltip element via <see cref="Element.SetStyleOverrides"/> with ZERO DOM rebuilds!
    /// </summary>
    private void ApplyTooltipDomState()
    {
        if (_tooltipState.ElementRef.Current is not { } tipEl)
        {
            return;
        }

        double p = Math.Clamp(_tipPresence.Value, 0.0, 1.0);
        if (p <= 0.002 && !_tipOpen)
        {
            if (!_tipHiddenApplied)
            {
                _tipHiddenApplied = true;
                _tipPosInitialized = false;
                _lastTipAppliedX = double.NaN;
                _lastTipAppliedY = double.NaN;
                _lastTipAppliedOpacity = double.NaN;
                _lastTipAppliedScale = double.NaN;
                tipEl.SetAttributeOverride("data-slot", null);
                tipEl.SetAttributeOverride("data-state", null);
                tipEl.SetStyleOverride("opacity", null);
                tipEl.SetStyleOverride("transform", null);
                tipEl.SetStyleOverride("display", "none");
            }
            return;
        }

        bool wasHidden = _tipHiddenApplied;
        _tipHiddenApplied = false;
        if (wasHidden)
        {
            tipEl.SetAttributeOverride("data-slot", "arc-chart-tooltip");
        }
        if (wasHidden || _tipWasOpenAttr != _tipOpen)
        {
            _tipWasOpenAttr = _tipOpen;
            tipEl.SetAttributeOverride("data-state", _tipOpen ? "open" : "closed");
        }

        double x = _tipX.Value;
        double y = _tipY.Value;
        double scale = 0.96 + 0.04 * p;
        bool fullPresence = p >= 0.9995;
        int n = 0;

        if (wasHidden)
        {
            _tipStyleBuf[n++] = new KeyValuePair<string, string>("display", "flex");
        }
        if (wasHidden || double.IsNaN(_lastTipAppliedX) || Math.Abs(x - _lastTipAppliedX) > 0.001)
        {
            _lastTipAppliedX = x;
            _tipStyleBuf[n++] = new KeyValuePair<string, string>("left", FormattableString.Invariant($"{x:0.##}px"));
        }
        if (wasHidden || double.IsNaN(_lastTipAppliedY) || Math.Abs(y - _lastTipAppliedY) > 0.001)
        {
            _lastTipAppliedY = y;
            _tipStyleBuf[n++] = new KeyValuePair<string, string>("top", FormattableString.Invariant($"{y:0.##}px"));
        }

        if (fullPresence)
        {
            if (!double.IsNaN(_lastTipAppliedOpacity) && _lastTipAppliedOpacity < 0.9995)
            {
                tipEl.SetStyleOverride("opacity", null);
                tipEl.SetStyleOverride("transform", null);
            }
            _lastTipAppliedOpacity = 1.0;
            _lastTipAppliedScale = 1.0;
        }
        else
        {
            if (wasHidden || double.IsNaN(_lastTipAppliedOpacity) || Math.Abs(p - _lastTipAppliedOpacity) > 0.0001)
            {
                _lastTipAppliedOpacity = p;
                _tipStyleBuf[n++] = new KeyValuePair<string, string>("opacity", FormattableString.Invariant($"{p:0.###}"));
            }
            if (wasHidden || double.IsNaN(_lastTipAppliedScale) || Math.Abs(scale - _lastTipAppliedScale) > 0.00001)
            {
                _lastTipAppliedScale = scale;
                _tipStyleBuf[n++] = new KeyValuePair<string, string>("transform", FormattableString.Invariant($"translate(-50%, 0%) scale({scale:0.####})"));
            }
        }

        if (n > 0)
        {
            tipEl.SetStyleOverrides(_tipStyleBuf.AsSpan(0, n));
        }
    }

    // -------------------------------------------------------------------------
    // Single Shared UIClock Animation Loop (zero allocations, auto-stops!)
    // -------------------------------------------------------------------------

    private bool HasActiveMotion()
    {
        if (_barSprings.IsAnimating || _presenceSprings.IsAnimating || _axis.IsAnimating) return true;
        if (_meanSpring.IsAnimating || _meanOpacity.IsAnimating) return true;
        if (_crosshairSpring.IsAnimating || _scrubTween.IsAnimating || _isolateTween.IsAnimating) return true;
        if (_tipX.IsAnimating || _tipY.IsAnimating || _tipPresence.IsAnimating) return true;
        for (int c = 0; c < _categoryCount; c++)
        {
            if (_catHighlights[c].IsAnimating) return true;
        }
        return false;
    }

    private void KickMotion()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _onFrameDelegate ??= OnAnimationFrame;
        _loopTimer = clock.Schedule(s_frameInterval, _onFrameDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationFrame()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        bool anyMoving = false;
        bool surfaceMoving = false;
        bool tipMoving = false;

        if (_barSprings.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_presenceSprings.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_axis.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_meanSpring.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_meanOpacity.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_crosshairSpring.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_scrubTween.Advance(dt)) { anyMoving = true; surfaceMoving = true; }
        if (_isolateTween.Advance(dt)) { anyMoving = true; surfaceMoving = true; }

        for (int c = 0; c < _categoryCount; c++)
        {
            if (_catHighlights[c].Advance(dt))
            {
                anyMoving = true;
                surfaceMoving = true;
            }
        }

        bool txMoved = _tipX.Advance(dt);
        bool tyMoved = _tipY.Advance(dt);
        bool tpMoved = _tipPresence.Advance(dt);
        if (txMoved || tyMoved || tpMoved)
        {
            anyMoving = true;
            tipMoving = true;
        }

        // Stop hidden crosshair / tooltip position springs as soon as their fade completes so UIClock stops immediately!
        if (!_wasScrubbing && _scrubTween.Value <= 0.002 && _crosshairSpring.IsAnimating)
        {
            _crosshairSpring.Jump(_crosshairSpring.Value);
        }
        if (!_tipOpen && _tipPresence.Value <= 0.002)
        {
            if (_tipX.IsAnimating) _tipX.Jump(_tipX.Value);
            if (_tipY.IsAnimating) _tipY.Jump(_tipY.Value);
        }

        // Apply DOM tooltip updates (including final hide transition when _tipPresence hits 0)
        if (tipMoving || (!_tipOpen && !_tipHiddenApplied && _tipPresence.Value <= 0.002))
        {
            ApplyTooltipDomState();
        }

        if (surfaceMoving)
        {
            CopySpringBuffersForRender();
            InvalidateSurfacePaint();
        }
        else if (!anyMoving)
        {
            // Final settled repaint to ensure exact snapped resting positions
            CopySpringBuffersForRender();
            InvalidateSurfacePaint();
            ApplyTooltipDomState();
        }

        if (anyMoving && HasActiveMotion())
        {
            _loopTimer = clock.Schedule(s_frameInterval, _onFrameDelegate!);
        }
    }

    private void CopySpringBuffersForRender()
    {
        int total = _seriesCount * _categoryCount;
        if (total > 0 && _barSprings.Length >= total)
        {
            _barSprings.Values.Slice(0, total).CopyTo(_barRenderBuf.AsSpan(0, total));
        }
        if (_seriesCount > 0 && _presenceSprings.Length >= _seriesCount)
        {
            _presenceSprings.Values.Slice(0, _seriesCount).CopyTo(_presenceRenderBuf.AsSpan(0, _seriesCount));
        }
        for (int c = 0; c < _categoryCount; c++)
        {
            _catHighlightRenderBuf[c] = _catHighlights[c].Value;
        }
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // -------------------------------------------------------------------------
    // Retained DrawingSurface Paint Callback (ZERO heap allocations!)
    // -------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f)
        {
            return;
        }
        _lastTextEngine = ctx.TextEngine;
        _surfaceWidth = box.Width;
        _surfaceHeight = box.Height;

        CopySpringBuffersForRender();

        var tokens = ArcThemeManager.Tokens;
        var paintState = new BarChartRenderer.PaintState
        {
            Tokens = tokens,
            Orientation = Orientation,
            Mode = Mode,
            IsMultiSeries = _isMultiSeries,
            CategoryCount = _categoryCount,
            SeriesCount = _seriesCount,
            CategoryLabels = _categoryLabels,
            SeriesColors = _seriesColors,
            DatumColors = _datumColors,
            ColorByCategory = ColorByCategory,
            SeriesPresence = _presenceRenderBuf,
            BarValues = _barRenderBuf,
            FormattedBarValues = _formattedBarValues,
            FormattedStackTotals = _formattedStackTotals,
            CategoryHighlights = _catHighlightRenderBuf,
            Axis = _axis,
            ShowGrid = ShowGrid,
            DashedGrid = DashedGrid,
            ShowXAxis = ShowXAxis,
            ShowYAxis = ShowYAxis,
            ShowAverage = ShouldShowAverage,
            AverageValue = _meanSpring.Value,
            AverageOpacity = _meanOpacity.Value,
            AverageLabelText = ShouldShowAverage ? ResolveMeanLabel(Math.Round(_meanSpring.Value)) : string.Empty,
            ShowValueLabels = ShowValueLabels,
            CornerRadius = CornerRadius,
            MaxBarWidth = MaxBarWidth,
            ActiveCategory = _activeCategory,
            ActiveSeries = ResolveEffectiveActiveSeries(),
            CrosshairCoord = _crosshairSpring.Value,
            ScrubOpacity = _scrubTween.Value,
            IsolateOpacity = _isolateTween.Value,
            ShowFocusRing = _plotFocused && _plotShowFocusRing,
            EmptyMessage = EmptyLabel,
            LabelsVersion = _labelsVersion,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, box, in paintState);
    }

    // -------------------------------------------------------------------------
    // Accessibility Summaries & Tabular Data (TKCode.Arc 1:1)
    // -------------------------------------------------------------------------

    private string BuildSummary()
    {
        string chartName = !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : "Bar chart");
        string suffix = string.IsNullOrEmpty(Unit) ? string.Empty : $" {Unit}";
        string periodPart = string.IsNullOrEmpty(Period) ? string.Empty : $", {Period}";
        string text = $"{chartName}{periodPart}. {AverageLabel} {BarChartMath.FormatValue(Math.Round(_average), FormatValue)}{suffix}.";
        if (_categoryCount <= 0 || _seriesCount <= 0)
        {
            return text;
        }

        int high = 0, low = 0;
        double highVal = ResolveCategoryAnchorValue(0);
        double lowVal = highVal;
        for (int c = 1; c < _categoryCount; c++)
        {
            double v = ResolveCategoryAnchorValue(c);
            if (v > highVal) { highVal = v; high = c; }
            if (v < lowVal) { lowVal = v; low = c; }
        }
        text += $" Highest {_categoryLabels[high]}, {BarChartMath.FormatValue(highVal, FormatValue)}{suffix}.";
        if (low != high)
        {
            text += $" Lowest {_categoryLabels[low]}, {BarChartMath.FormatValue(lowVal, FormatValue)}{suffix}.";
        }
        return text;
    }

    private string BuildDataTable()
    {
        var sb = new StringBuilder();
        sb.Append(CategoryLabel);
        if (!_isMultiSeries)
        {
            sb.Append('\t').Append(!string.IsNullOrEmpty(Label) ? Label : ValueLabel);
            for (int c = 0; c < _categoryCount; c++)
            {
                sb.Append('\n').Append(_categoryLabels[c]).Append('\t')
                    .Append(BarChartMath.FormatWithUnit(_targetValues[c], Unit, FormatValue));
            }
        }
        else
        {
            for (int s = 0; s < _seriesCount; s++)
            {
                sb.Append('\t').Append(_seriesNames[s]);
            }
            for (int c = 0; c < _categoryCount; c++)
            {
                sb.Append('\n').Append(_categoryLabels[c]);
                for (int s = 0; s < _seriesCount; s++)
                {
                    sb.Append('\t').Append(BarChartMath.FormatWithUnit(_targetValues[s * _categoryCount + c], Unit, FormatValue));
                }
            }
        }
        return sb.ToString();
    }

    // -------------------------------------------------------------------------
    // Isolated Zero-Per-Frame-Rebuild Bridges for Tooltip & Headline
    // -------------------------------------------------------------------------

    private readonly record struct TooltipRowData(string Name, string Value, Color Swatch, bool Emphasized, bool Dimmed);

    private sealed class TooltipBridgeState
    {
        public readonly Ref<Element> ElementRef = new();
        public readonly Ref<Element> SingleSwatchRef = new();
        public readonly List<Ref<Element>> RowRefs = new();
        public readonly List<Ref<Element>> RowSwatchRefs = new();
        public readonly List<Ref<Element>> RowNameRefs = new();
        public readonly State<int> StructureRevision = new(0);
        public readonly State<int> TextRevision = new(0);
        public bool IsMulti;
        public bool HasTitle;
        public bool HasTotal;
        public string Title = string.Empty;
        public string SingleValue = string.Empty;
        public Color SingleSwatch;
        public List<TooltipRowData> Rows = new();
        public string? TotalValue;
        public int BuildCount;

        private Color _lastAppliedSingleSwatch;
        private bool _hasLastAppliedSingleSwatch;
        private readonly List<Color> _lastAppliedRowSwatches = new();
        private readonly List<bool> _lastAppliedRowDimmed = new();
        private readonly List<bool> _lastAppliedRowEmphasized = new();

        public void EnsureRowRefs(int count)
        {
            while (RowRefs.Count < count) RowRefs.Add(new Ref<Element>());
            while (RowSwatchRefs.Count < count) RowSwatchRefs.Add(new Ref<Element>());
            while (RowNameRefs.Count < count) RowNameRefs.Add(new Ref<Element>());
        }

        public void UpdateSingle(string label, string value, Color swatch)
        {
            if (!IsMulti && string.Equals(Title, label, StringComparison.Ordinal)
                && string.Equals(SingleValue, value, StringComparison.Ordinal)
                && SingleSwatch == swatch)
            {
                return;
            }
            bool structureChanged = IsMulti;
            IsMulti = false;
            HasTitle = false;
            HasTotal = false;
            Title = label;
            SingleValue = value;
            SingleSwatch = swatch;
            Rows.Clear();
            TotalValue = null;

            if (structureChanged)
            {
                StructureRevision.Value = StructureRevision.Peek() + 1;
            }
            else
            {
                if ((!_hasLastAppliedSingleSwatch || _lastAppliedSingleSwatch != swatch) && SingleSwatchRef.Current is { IsAttached: true } dotEl)
                {
                    _hasLastAppliedSingleSwatch = true;
                    _lastAppliedSingleSwatch = swatch;
                    dotEl.SetStyleOverride("background-color", Oklch.ToCssHex(swatch));
                }
                TextRevision.Value = TextRevision.Peek() + 1;
            }
        }

        public void UpdateMulti(string title, List<TooltipRowData> rows, string? totalValue)
        {
            bool nextHasTitle = !string.IsNullOrEmpty(title);
            bool nextHasTotal = !string.IsNullOrEmpty(totalValue);
            bool structureChanged = !IsMulti
                || HasTitle != nextHasTitle
                || HasTotal != nextHasTotal
                || Rows.Count != rows.Count;

            if (!structureChanged
                && string.Equals(Title, title, StringComparison.Ordinal)
                && string.Equals(TotalValue, totalValue, StringComparison.Ordinal))
            {
                bool same = true;
                for (int i = 0; i < rows.Count; i++)
                {
                    if (Rows[i] != rows[i])
                    {
                        same = false;
                        break;
                    }
                }
                if (same)
                {
                    return;
                }
            }

            IsMulti = true;
            HasTitle = nextHasTitle;
            HasTotal = nextHasTotal;
            Title = title;
            Rows.Clear();
            for (int i = 0; i < rows.Count; i++)
            {
                Rows.Add(rows[i]);
            }
            TotalValue = totalValue;

            if (structureChanged)
            {
                StructureRevision.Value = StructureRevision.Peek() + 1;
            }
            else
            {
                ApplyMultiImperativeStyles();
                TextRevision.Value = TextRevision.Peek() + 1;
            }
        }

        private void ApplyMultiImperativeStyles()
        {
            int count = Rows.Count;
            while (_lastAppliedRowSwatches.Count < count) _lastAppliedRowSwatches.Add(default);
            while (_lastAppliedRowDimmed.Count < count) _lastAppliedRowDimmed.Add(false);
            while (_lastAppliedRowEmphasized.Count < count) _lastAppliedRowEmphasized.Add(false);

            var tokens = ArcThemeManager.PeekTokens();
            string? fgHex = null;
            string? secHex = null;

            for (int i = 0; i < count; i++)
            {
                var r = Rows[i];
                if (i < RowRefs.Count && RowRefs[i].Current is { IsAttached: true } rowEl)
                {
                    if (_lastAppliedRowDimmed[i] != r.Dimmed)
                    {
                        _lastAppliedRowDimmed[i] = r.Dimmed;
                        if (r.Dimmed)
                        {
                            rowEl.SetVisualOverride(new VisualProps { Opacity = 0.5f });
                        }
                        else
                        {
                            rowEl.ClearVisualOverride();
                        }
                    }
                }
                if (i < RowSwatchRefs.Count && RowSwatchRefs[i].Current is { IsAttached: true } swEl)
                {
                    if (_lastAppliedRowSwatches[i] != r.Swatch)
                    {
                        _lastAppliedRowSwatches[i] = r.Swatch;
                        swEl.SetStyleOverride("background-color", Oklch.ToCssHex(r.Swatch));
                    }
                }
                if (i < RowNameRefs.Count && RowNameRefs[i].Current is { IsAttached: true } nameEl)
                {
                    if (_lastAppliedRowEmphasized[i] != r.Emphasized)
                    {
                        _lastAppliedRowEmphasized[i] = r.Emphasized;
                        string colCss = r.Emphasized
                            ? (fgHex ??= Oklch.ToCssHex(tokens.Foreground))
                            : (secHex ??= Oklch.ToCssHex(tokens.TextSecondary));
                        nameEl.SetStyleOverrides([
                            new("color", colCss),
                            new("font-weight", r.Emphasized ? "500" : "400"),
                        ]);
                    }
                }
            }
        }

        public void SyncInitialImperativeTracking()
        {
            if (SingleSwatchRef.Current is { IsAttached: true } dotEl)
            {
                dotEl.SetStyleOverride("background-color", null);
            }
            for (int i = 0; i < RowRefs.Count; i++)
            {
                if (RowRefs[i].Current is { IsAttached: true } rowEl)
                {
                    rowEl.ClearVisualOverride();
                }
            }
            for (int i = 0; i < RowSwatchRefs.Count; i++)
            {
                if (RowSwatchRefs[i].Current is { IsAttached: true } swEl)
                {
                    swEl.SetStyleOverride("background-color", null);
                }
            }
            for (int i = 0; i < RowNameRefs.Count; i++)
            {
                if (RowNameRefs[i].Current is { IsAttached: true } nameEl)
                {
                    nameEl.SetStyleOverride("color", null);
                    nameEl.SetStyleOverride("font-weight", null);
                }
            }
            _hasLastAppliedSingleSwatch = !IsMulti;
            _lastAppliedSingleSwatch = SingleSwatch;
            _lastAppliedRowSwatches.Clear();
            _lastAppliedRowDimmed.Clear();
            _lastAppliedRowEmphasized.Clear();
            for (int i = 0; i < Rows.Count; i++)
            {
                _lastAppliedRowSwatches.Add(Rows[i].Swatch);
                _lastAppliedRowDimmed.Add(Rows[i].Dimmed);
                _lastAppliedRowEmphasized.Add(Rows[i].Emphasized);
            }
        }
    }

    private sealed partial class BarChartTooltipBridge : Component
    {
        private Func<string?>? _titleGetter;
        private Func<string?>? _singleValueGetter;
        private Func<string?>? _totalValueGetter;
        private readonly List<Func<string?>> _rowNameGetters = new();
        private readonly List<Func<string?>> _rowValueGetters = new();

        public TooltipBridgeState State { get; set; } = new();

        protected override Node Build()
        {
            State.BuildCount++;
            _ = State.StructureRevision.Value;
            State.SyncInitialImperativeTracking();

            _titleGetter ??= () => { _ = State.TextRevision.Value; return State.Title; };
            _singleValueGetter ??= () => { _ = State.TextRevision.Value; return State.SingleValue; };
            _totalValueGetter ??= () => { _ = State.TextRevision.Value; return State.TotalValue ?? string.Empty; };

            var children = new NodeList(State.IsMulti ? State.Rows.Count + 2 : 3);
            if (!State.IsMulti)
            {
                var row = new Div
                {
                    Class = "flex items-center gap-2 text-xs whitespace-nowrap",
                    Children =
                    [
                        new Div
                        {
                            Ref = State.SingleSwatchRef,
                            Class = "size-2 rounded-pill shrink-0",
                            Style = "background-color: " + Oklch.ToCssHex(State.SingleSwatch) + ";",
                        },
                        new UIText { BindContent = _titleGetter, Class = "text-secondary font-medium" },
                        new UIText { BindContent = _singleValueGetter, Class = "text-foreground font-semibold tabular-nums" },
                    ],
                };
                children.Add(row);
            }
            else
            {
                State.EnsureRowRefs(State.Rows.Count);
                while (_rowNameGetters.Count < State.Rows.Count)
                {
                    int idx = _rowNameGetters.Count;
                    _rowNameGetters.Add(() => { _ = State.TextRevision.Value; return idx < State.Rows.Count ? State.Rows[idx].Name : string.Empty; });
                    _rowValueGetters.Add(() => { _ = State.TextRevision.Value; return idx < State.Rows.Count ? State.Rows[idx].Value : string.Empty; });
                }

                if (State.HasTitle)
                {
                    children.Add(new UIText { BindContent = _titleGetter, Class = "text-[11px] font-medium text-secondary mb-1 whitespace-nowrap" });
                }
                for (int i = 0; i < State.Rows.Count; i++)
                {
                    var r = State.Rows[i];
                    var rowNode = new Div
                    {
                        Ref = State.RowRefs[i],
                        Class = "flex items-center justify-between gap-4 text-xs whitespace-nowrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-1.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Ref = State.RowSwatchRefs[i],
                                        Class = "w-2.5 h-[3px] rounded-pill shrink-0",
                                        Style = "background-color: " + Oklch.ToCssHex(r.Swatch) + ";",
                                    },
                                    new UIText
                                    {
                                        Ref = State.RowNameRefs[i],
                                        BindContent = _rowNameGetters[i],
                                        Class = r.Emphasized ? "text-foreground font-medium truncate" : "text-secondary truncate",
                                    },
                                ],
                            },
                            new UIText { BindContent = _rowValueGetters[i], Class = "text-foreground font-semibold tabular-nums" },
                        ],
                    };
                    children.Add(rowNode);
                }
                if (State.HasTotal)
                {
                    children.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-4 text-xs pt-1 mt-1 border-t border-border-subtle whitespace-nowrap",
                        Children =
                        [
                            new UIText("Total") { Class = "text-muted font-medium" },
                            new UIText { BindContent = _totalValueGetter, Class = "text-foreground font-semibold tabular-nums" },
                        ],
                    });
                }
            }

            if (State.IsMulti)
            {
                UseEffect(() =>
                {
                    for (int i = 0; i < State.Rows.Count && i < State.RowRefs.Count; i++)
                    {
                        if (State.RowRefs[i].Current is { IsAttached: true } rowEl)
                        {
                            if (State.Rows[i].Dimmed)
                            {
                                rowEl.SetVisualOverride(new VisualProps { Opacity = 0.5f });
                            }
                            else
                            {
                                rowEl.ClearVisualOverride();
                            }
                        }
                    }
                    return null;
                });
            }

            return new Div
            {
                Ref = State.ElementRef,
                Class = "pointer-events-none absolute z-30 flex-col rounded-panel border border-border bg-surface-raised/96 px-2.5 py-1.5 shadow-floating",
                Style = "display: none; left: 0px; top: 0px; transform: translate(-50%, 0%);",
                Children = children,
            };
        }
    }

    private sealed class HeadlineBridgeState
    {
        public readonly State<int> Revision = new(0);
        public string Kind = string.Empty;
        public string Value = "0";
        public string Unit = string.Empty;
        public string When = string.Empty;

        public void Update(string kind, string value, string unit, string when, bool notify)
        {
            if (string.Equals(Kind, kind, StringComparison.Ordinal)
                && string.Equals(Value, value, StringComparison.Ordinal)
                && string.Equals(Unit, unit, StringComparison.Ordinal)
                && string.Equals(When, when, StringComparison.Ordinal))
            {
                return;
            }
            Kind = kind;
            Value = value;
            Unit = unit;
            When = when;
            if (notify)
            {
                Revision.Value = Revision.Peek() + 1;
            }
        }
    }

    private sealed partial class BarChartHeadlineBridge : Component
    {
        private Func<string?>? _kindGetter;
        private Func<string?>? _valueGetter;
        private Func<string?>? _unitGetter;
        private Func<string?>? _whenGetter;

        public HeadlineBridgeState State { get; set; } = new();

        protected override Node Build()
        {
            _kindGetter ??= () => { _ = State.Revision.Value; return State.Kind; };
            _valueGetter ??= () => { _ = State.Revision.Value; return State.Value; };
            _unitGetter ??= () => { _ = State.Revision.Value; return State.Unit; };
            _whenGetter ??= () => { _ = State.Revision.Value; return State.When; };

            var valueRow = new Div
            {
                Class = "flex items-baseline gap-1.5",
                Children = [new UIText { BindContent = _valueGetter, Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums leading-tight" }],
            };
            if (!string.IsNullOrEmpty(State.Unit))
            {
                valueRow.Children.Add(new UIText { BindContent = _unitGetter, Class = "text-sm font-normal text-secondary" });
            }

            var col = new Div
            {
                Class = "flex flex-col gap-0.5 mb-4",
                Children =
                [
                    new UIText { BindContent = _kindGetter, Class = "text-xs text-secondary leading-snug" },
                    valueRow,
                ],
            };
            if (!string.IsNullOrEmpty(State.When))
            {
                col.Children.Add(new UIText { BindContent = _whenGetter, Class = "text-xs text-muted leading-snug" });
            }
            col.Attributes["data-slot"] = "arc-bar-chart-headline";
            return col;
        }
    }
}
