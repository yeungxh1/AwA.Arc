using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Official Arc Pro meteorological polar frequency rose: stacked directional petals across 4–72 sectors
/// (with 4/8/16/32 compass point labels and automatic collision thinning), concentric nice-step Percent or Count
/// frequency rings with surface-pill ring labels, central Calm disc with tabular readout, sequential OKLab speed
/// ramp (or custom bin colors), hover sector &amp; speed-bin spotlighting with 8-candidate non-occluding breakdown
/// tooltip, interactive legend hover highlight &amp; speed-bin filtering, spring bloom entrance &amp; sector-reshape
/// morphing, keyboard navigation, and Full/Reduced/Off motion compliance — rendered natively on AwAUI's
/// <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class WindRoseChart : Component
{
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly WindRoseModel s_emptyModel = WindRoseModel.Build(null, 16, 6, 0, true);

    // Discrete legend filter state (only mutates on explicit legend click — NEVER in timers or pointer hover!)
    private readonly State<HashSet<int>> _hiddenBins = new(() => new HashSet<int>());
    private readonly Ref<Element> _surfaceRef = new();
    private readonly WindRoseChartRenderer _renderer = new();
    private readonly WindRoseSpringArray _springs = new();
    private readonly List<WindRoseTooltipRow> _tooltipRows = new();
    private readonly List<string> _tooltipLines = new();

    // Normalized model & cached labels/rings/colors
    private WindRoseModel _model = s_emptyModel;
    private WindRoseBin[] _resolvedBins = [];
    private WindRoseSector[] _sectors = [];
    private string[] _labels = [];
    private Color[] _binColors = [];
    private double[] _ringValues = [];
    private string[] _ringTexts = [];
    private string _calmValueText = "0.0%";
    private Func<double, string>? _lastCalmFormatter;
    private bool _lastThemeDark;

    // Zero-DOM-rebuild motion & interaction state (plain fields, never State<T>!)
    private WindRoseScalarSpring _maximum = new(1.0);
    private WindRoseEaseTween _revealFade = new(1.0);
    private WindRoseEaseTween _dim = new(0.0);
    private WindRoseEaseTween _binDim = new(0.0);
    private WindRosePointSpring _tooltipPosition;
    private WindRoseEaseTween _tooltipPresence = new(0.0);
    private bool _tooltipOpen;
    private Size _tooltipSize;
    private Rect _tooltipRect;
    private int _tooltipSector = -1;
    private int _tooltipBin = -1;
    private bool _tooltipStale = true;

    // Active reading, selection, legend highlight, and pointer/focus tracking
    private int _activeSector = -1;
    private int _activeBin = -1;
    private int _selectedSector = -1;
    private int _lastPropActiveIndex = -1;
    private int _lastPropSelectedIndex = -1;
    private bool _propIndicesInitialized;
    private int _highlightBin = -1;
    private int _legendHoverBin = -1;
    private int _legendFocusBin = -1;
    private int _pressedSector = -1;
    private int _pressedBin = -1;
    private bool _isFocused;
    private bool _focusVisible;

    // Layout & surface tracking
    private WindRoseChartRenderer.RoseLayout _layout = new()
    {
        Center = new Point(180f, 180f),
        Radius = 120.0,
        HoleRadius = 21.6,
        RoseHeight = 320.0,
        IsCompact = false,
        Gap = 10.0,
        LabelWidth = 24.0,
        LabelHeight = 15.0,
        LabelStep = 1,
        LabelOrigins = [],
        LabelBoxes = [],
    };
    private Rect _surfaceBox;
    private Rect _lastPaintedBox;
    private TextEngine? _lastTextEngine;
    private bool _layoutDirty = true;

    // Data change detection & telemetry
    private bool _hasInitialData;
    private int _lastDataFingerprint;
    private int _buildCount;
    private int _rebuildCount;

    // UIClock-driven animation loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action? _onMotionTickDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- public API (100% backwards-compatible + full TKCode.Arc parity) ---------------------------------------

    /// <summary>Optional visible title rendered above the chart.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle/description rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name for the chart (falls back to <see cref="Title"/> or "Wind rose").</summary>
    public string? Label { get; set; }

    /// <summary>Wide-form directional data rows: one row per direction with amounts per speed bin.</summary>
    public IReadOnlyList<WindRoseRow> Rows { get; set; } = Array.Empty<WindRoseRow>();

    /// <summary>Optional long-form directional records (direction, bin index, amount); combined with <see cref="Rows"/>.</summary>
    public IReadOnlyList<WindRoseRecord>? Records { get; set; }

    /// <summary>Speed bins inner to outer; null or empty uses <see cref="WindRoseBinning.DefaultBinMinimums"/>.</summary>
    public IReadOnlyList<WindRoseBin>? Bins { get; set; }

    /// <summary>Number of compass sectors (default 16; clamped to 4..72; 4/8/16/32 get compass point labels).</summary>
    public int SectorCount { get; set; } = 16;

    /// <summary>Optional custom labels per sector from sector 0; missing entries fall back to compass points or degrees.</summary>
    public IReadOnlyList<string>? DirectionLabels { get; set; }

    /// <summary>Screen angle in degrees clockwise from 12 o'clock where sector 0 (north) is centred (default 0).</summary>
    public double StartAngle { get; set; }

    /// <summary>Which way sectors sweep around the rose (default <see cref="WindRoseSweepDirection.Clockwise"/>).</summary>
    public WindRoseSweepDirection SweepDirection { get; set; } = WindRoseSweepDirection.Clockwise;

    /// <summary>Calm amount in the same unit as row values; displayed inside the central Calm disc.</summary>
    public double Calm { get; set; }

    /// <summary>Speed unit appended to auto-generated bin labels (default <c>"m/s"</c>).</summary>
    public string Unit { get; set; } = "m/s";

    /// <summary>Whether petals measure percent of all observations (calm included) or raw counts (default Percent).</summary>
    public WindRoseRadialAxis RadialAxis { get; set; } = WindRoseRadialAxis.Percent;

    /// <summary>Fixed value at the outer ring; <see cref="double.NaN"/> (default) picks a nice multiple of the ring step.</summary>
    public double RadialMaximum { get; set; } = double.NaN;

    /// <summary>Fixed step between rings; <see cref="double.NaN"/> (default) picks 1, 2, 2.5, or 5 × 10ⁿ for at most 5 rings.</summary>
    public double RadialStep { get; set; } = double.NaN;

    /// <summary>Formats displayed values (percents 0..100 or raw amounts) in rings, center, tooltips, and readings.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Controlled index of the active reading sector, or -1.</summary>
    public int ActiveIndex { get; set; } = -1;

    /// <summary>Controlled index of the selected sector (drawn with a 2px Foreground envelope), or -1.</summary>
    public int SelectedIndex { get; set; } = -1;

    /// <summary>Whether clicking/tapping or pressing Enter/Space selects a sector (also automatically active when <see cref="OnSectorSelected"/> is assigned).</summary>
    public bool IsSelectionEnabled { get; set; }

    /// <summary>Largest diameter of the rose in logical pixels (default 320); shrinks automatically to fit available space.</summary>
    public float Size { get; set; } = 320f;

    /// <summary>Shows the interactive speed-bin legend below the rose (default true). Overridden by <see cref="IsLegendVisible"/> when set.</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Official Arc alias for <see cref="ShowLegend"/>.</summary>
    public bool? IsLegendVisible { get; set; }

    /// <summary>Message centered inside the chart when there is no positive amount and no calm (default <c>"No data"</c>).</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>When true, omits the default card border/background/shadow so the rose embeds cleanly inside custom containers.</summary>
    public bool Frameless { get; set; }

    /// <summary>Whether petals bloom smoothly outward from the calm disc on mount when motion is enabled (default true).</summary>
    public bool AnimateOnMount { get; set; } = true;

    // Design token overrides (defaults match TKCode.Arc WindRoseChartToken)
    public double LabelGap { get; set; } = 10.0;
    public double CompactLabelGap { get; set; } = 6.0;
    public double HoleRatio { get; set; } = 0.18;
    public double SectorFill { get; set; } = 0.84;
    public double SegmentGap { get; set; } = 2.0;
    public double SegmentCorner { get; set; } = 2.0;
    public double LegendGap { get; set; } = 14.0;
    public double TooltipGap { get; set; } = 12.0;

    /// <summary>Backwards-compatible callback raised when a sector is selected or cleared.</summary>
    public Action<WindRoseSector?>? OnSectorSelected { get; set; }

    /// <summary>Official Arc callback raised whenever <see cref="CurrentSelectedIndex"/> changes.</summary>
    public Action<WindRoseSelectionChangedEventArgs>? OnSelectionChanged { get; set; }

    /// <summary>Official Arc callback raised whenever the user chooses a sector (click, tap, Enter, or Space), even if already selected.</summary>
    public Action<WindRoseItemInvokedEventArgs>? OnItemInvoked { get; set; }

    /// <summary>Callback raised whenever pointer hover or keyboard navigation changes the active reading sector/bin.</summary>
    public Action<int, int, WindRoseSector?>? OnActiveIndexChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- public inspection & imperative API --------------------------------------------------------------------

    /// <summary>Computes the smallest divisor label thinning step that keeps direction labels from colliding.</summary>
    public static int LabelStepFor(int count, double ringRadius, double labelWidth)
        => WindRoseChartRenderer.LabelStepFor(count, ringRadius, labelWidth);

    /// <summary>Computes the official OKLab sequential speed-bin ramp color for <paramref name="bin"/> of <paramref name="count"/>.</summary>
    public static Color RampColor(ArcDesignTokens tokens, int bin, int count)
        => WindRoseChartRenderer.RampColor(tokens, bin, count);

    /// <summary>The sectors as resolved from sector 0: label, angles, bin values, total, and share.</summary>
    public IReadOnlyList<WindRoseSector> Sectors => _sectors;

    /// <summary>The underlying pure radial stacking model.</summary>
    public WindRoseModel Model => _model;

    /// <summary>True when no positive sector amount and no calm amount exist.</summary>
    public bool IsEmpty => _model.IsEmpty;

    public bool IsCompact => _layout.IsCompact;
    public int LabelStep => _layout.LabelStep;
    public Point RoseCenter => _layout.Center;
    public double RoseRadius => _layout.Radius;
    public double CalmRadius => _layout.HoleRadius;
    public int CurrentActiveIndex => EffectiveActive;
    public int CurrentActiveBin => EffectiveActive >= 0 ? _activeBin : -1;
    public int CurrentSelectedIndex => EffectiveSelected;
    public int HighlightedBin => _highlightBin;
    public IReadOnlyList<double> RingValues => _ringValues;
    public IReadOnlyList<string> Labels => _labels;
    public IReadOnlyList<string> TooltipLines => _tooltipLines;
    public bool IsTooltipOpen => _tooltipOpen;
    public Rect TooltipRect => _tooltipRect;
    public double TooltipPresence => _tooltipPresence.Value;
    public double DimValue => _dim.Value;
    public double BinDimValue => _binDim.Value;
    public double RevealFadeValue => _revealFade.Value;
    public double AnimatedMaximum => _maximum.Value;
    public bool IsMorphing => _springs.IsAnimating;
    public bool IsMotionRunning => _loopTimer is not null;
    public int BuildCount => _buildCount;
    public int RebuildCount => _rebuildCount;

    /// <summary>Labels of the resolved speed bins in inner-to-outer order.</summary>
    public IReadOnlyList<string> BinLabels
    {
        get
        {
            var list = new string[_resolvedBins.Length];
            for (int i = 0; i < _resolvedBins.Length; i++) list[i] = _resolvedBins[i].Label ?? string.Empty;
            return list;
        }
    }

    /// <summary>The displayed stacked top of a segment as drawn now (lags the target while a spring runs).</summary>
    public double CurrentTop(int sector, int bin)
    {
        int at = sector * _model.BinCount + bin;
        return at >= 0 && at < _springs.Length ? _springs[at] : 0.0;
    }

    /// <summary>Color of a speed bin (its explicit color or its step along the OKLab sequential ramp).</summary>
    public Color BinColor(int bin)
        => bin >= 0 && bin < _binColors.Length ? _binColors[bin] : ArcThemeManager.Tokens.TextMuted;

    /// <summary>Distance from rose center for a displayed value on an axis whose outer ring is <paramref name="maximum"/>.</summary>
    public double RadiusOf(double value, double maximum)
        => WindRoseChartRenderer.RadiusOf(value, maximum, _layout.HoleRadius, _layout.Radius);

    /// <summary>A point in a sector at a fraction [0..1] between the calm disc and outer ring.</summary>
    public Point PointIn(int sector, double fraction)
    {
        var (ux, uy) = WindRoseChartRenderer.Ray(sector, _model.SectorCount, StartAngle, DirectionSign);
        double r = _layout.HoleRadius + (_layout.Radius - _layout.HoleRadius) * fraction;
        return new Point((float)(_layout.Center.X + ux * r), (float)(_layout.Center.Y + uy * r));
    }

    /// <summary>Whether a sector's direction label is currently drawn (thinned labels pop in when active).</summary>
    public bool IsLabelShown(int sector)
        => sector >= 0 && sector < _labels.Length && (sector % Math.Max(1, _layout.LabelStep) == 0 || sector == EffectiveActive);

    /// <summary>Laid-out bounding box of the specified direction label.</summary>
    public Rect LabelBox(int sector)
        => sector >= 0 && sector < _layout.LabelBoxes.Length ? _layout.LabelBoxes[sector] : default;

    /// <summary>Accessible summary: the calm share and every sector's total (1:1 with TKCode.Arc).</summary>
    public string Summary
    {
        get
        {
            if (IsEmpty) return $"{EffectiveTitle}. {EmptyLabel}.";
            var sb = new StringBuilder();
            sb.Append(EffectiveTitle).Append(". ").Append(_sectors.Length).Append(" directions, Calm ")
              .Append(Format(_model.CalmDisplay)).Append(". ");
            for (int i = 0; i < _sectors.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(_sectors[i].Label).Append(' ').Append(Format(_model.SectorStacks[i]));
            }
            sb.Append('.');
            return sb.ToString();
        }
    }

    /// <summary>Accessible reading for the currently active sector, or null.</summary>
    public string? Reading
    {
        get
        {
            int idx = EffectiveActive;
            if (idx < 0 || idx >= _sectors.Length) return null;
            var sector = _sectors[idx];
            int bins = _model.BinCount;
            var parts = new List<string>();
            for (int k = 0; k < bins; k++)
            {
                if (_model.Raw[idx * bins + k] > 0)
                {
                    parts.Add($"{_resolvedBins[k].Label} {Format(_model.Display[idx * bins + k])}");
                }
            }
            string text = $"{sector.Label}: {Format(_model.SectorStacks[idx])}";
            if (parts.Count > 0)
            {
                text += ". " + string.Join(", ", parts);
            }
            return idx == EffectiveSelected ? text + ", selected" : text;
        }
    }

    /// <summary>Hit-tests a point in surface coordinates, returning (sector index, speed bin index) or (-1, -1).</summary>
    public (int Sector, int Bin) HitTest(Point point)
    {
        if (IsEmpty || _layout.Radius <= 0 || _sectors.Length == 0)
        {
            return (-1, -1);
        }
        double dx = point.X - _layout.Center.X;
        double dy = point.Y - _layout.Center.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        double hole = _layout.HoleRadius;
        if (distance < hole || distance > _layout.Radius + _layout.Gap + _layout.LabelHeight + 2.0)
        {
            return (-1, -1);
        }
        int count = _sectors.Length;
        double turn = (Math.Atan2(dy, dx) + Math.PI * 0.5) / (Math.PI * 2.0);
        double relative = (turn - StartAngle / 360.0) * count * DirectionSign;
        int sector = (int)Math.Floor(relative + 0.5);
        sector = ((sector % count) + count) % count;

        int bin = -1;
        if (distance <= _layout.Radius)
        {
            int bins = _model.BinCount;
            double max = Math.Max(1e-9, _maximum.Value);
            double below = 0.0;
            for (int k = 0; k < bins; k++)
            {
                double top = Math.Max(below, CurrentTop(sector, k));
                if (top > below && distance >= RadiusOf(below, max) && distance < RadiusOf(top, max))
                {
                    bin = k;
                    break;
                }
                below = top;
            }
        }
        return (sector, bin);
    }

    /// <summary>Programmatically sets the active reading sector and optional highlighted bin (zero DOM rebuilds).</summary>
    public void SetActiveSector(int sector, int bin = -1) => SetActiveInternal(sector, bin, notify: true);

    /// <summary>Programmatically selects (or clears with -1) a sector (zero DOM rebuilds).</summary>
    public void SetSelectedSector(int sector) => SetSelectedInternal(sector, notify: true);

    /// <summary>Programmatically highlights a speed bin across every petal, or clears with -1 (zero DOM rebuilds).</summary>
    public void SetHighlightedBin(int bin)
    {
        _legendHoverBin = bin;
        _legendFocusBin = -1;
        UpdateHighlightedBin();
    }

    /// <summary>Replays the first-view bloom outward from the calm circle respecting the active motion level.</summary>
    public void PlayReveal(bool animate = true)
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (!animate || !IsMounted || Root?.Clock is null || IsEmpty || motion == ArcMotionLevel.Off)
        {
            _springs.Jump(_model.Top);
            _maximum.Jump(_model.Maximum);
            _revealFade.Jump(1.0);
            InvalidateSurfacePaint();
            return;
        }
        if (motion == ArcMotionLevel.Reduced)
        {
            _springs.Jump(_model.Top);
            _maximum.Jump(_model.Maximum);
            _revealFade.Jump(0.0);
            _revealFade.AnimateTo(1.0, WindRoseMotionSpecs.FastTweenSeconds);
            EnsureLoop();
            InvalidateSurfacePaint();
            return;
        }
        // Full motion: bloom outward from the calm circle on ChartsBMath.Physical(0.8, 0.06)
        _revealFade.Jump(1.0);
        _maximum.Jump(_model.Maximum);
        _springs.JumpZero(_model.SectorCount * _model.BinCount);
        _springs.AnimateTo(_model.Top, WindRoseMotionSpecs.RevealSpring, animate: true);
        EnsureLoop();
        InvalidateSurfacePaint();
    }

    // ---- lifecycle & Build -------------------------------------------------------------------------------------

    private string EffectiveTitle => !string.IsNullOrEmpty(Label) ? Label : (!string.IsNullOrEmpty(Title) ? Title : "Wind rose");
    private bool EffectiveShowLegend => IsLegendVisible ?? ShowLegend;
    private bool EffectiveSelectionEnabled => IsSelectionEnabled || OnSectorSelected is not null || OnSelectionChanged is not null;
    private int DirectionSign => SweepDirection == WindRoseSweepDirection.CounterClockwise ? -1 : 1;
    private int EffectiveActive => !IsEmpty && _activeSector >= 0 && _activeSector < _sectors.Length ? _activeSector : -1;
    private int EffectiveSelected => !IsEmpty && _selectedSector >= 0 && _selectedSector < _sectors.Length ? _selectedSector : -1;
    private bool IsFullMotion => IsMounted && Root?.Clock is not null && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    protected override void OnMount()
    {
        if (AnimateOnMount && !IsEmpty)
        {
            PlayReveal(animate: true);
        }
        else
        {
            _springs.Jump(_model.Top);
            _maximum.Jump(_model.Maximum);
            _revealFade.Jump(1.0);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _pressedSector = -1;
        _pressedBin = -1;
        _isFocused = false;
        _focusVisible = false;
        _legendHoverBin = -1;
        _legendFocusBin = -1;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;

        // Subscribe ONLY to discrete legend filter clicks (NEVER to animation ticks or hover state!)
        var hidden = _hiddenBins.Value;

        SyncDataIfNeeded(tokens, hidden);

        // Sync controlled ActiveIndex / SelectedIndex props if changed by parent
        if (!_propIndicesInitialized)
        {
            _propIndicesInitialized = true;
            _lastPropActiveIndex = ActiveIndex;
            _lastPropSelectedIndex = SelectedIndex;
            if (ActiveIndex >= 0) SetActiveInternal(ActiveIndex, -1, notify: false);
            if (SelectedIndex >= 0) _selectedSector = SelectedIndex;
        }
        else
        {
            if (_lastPropActiveIndex != ActiveIndex)
            {
                _lastPropActiveIndex = ActiveIndex;
                SetActiveInternal(ActiveIndex, -1, notify: false);
            }
            if (_lastPropSelectedIndex != SelectedIndex)
            {
                _lastPropSelectedIndex = SelectedIndex;
                SetSelectedInternal(SelectedIndex, notify: false);
            }
        }

        double maxDiameter = Math.Clamp(Size, 120f, 640f);
        double probeWidth = _surfaceBox.Width > 1f
            ? _surfaceBox.Width
            : maxDiameter + 2.0 * (LabelGap + 28.0 + WindRoseChartRenderer.Inset);
        double preferredH = IsEmpty
            ? 160.0
            : _renderer.ComputePreferredHeight(
                _lastTextEngine,
                tokens,
                _labels,
                probeWidth,
                maxDiameter,
                LabelGap,
                CompactLabelGap);
        float surfaceHeight = IsEmpty
            ? 160f
            : (float)Math.Max(140.0, preferredH);

        if (_surfaceBox.Width <= 1f)
        {
            _surfaceBox = new Rect(0f, 0f, (float)probeWidth, surfaceHeight);
        }

        RefreshLayout(_lastTextEngine, tokens, _surfaceBox);
        SyncTooltip(tokens, jumpIfClosed: true);

        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Height = surfaceHeight,
            ClipToBounds = false,
            TabIndex = IsEmpty ? null : 0,
            OnContentBoxChanged = _boxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", surfaceHeight),
            Class = "block w-full select-none outline-none cursor-pointer",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-wind-rose-stage";
        surface.Attributes["role"] = "group";
        surface.Attributes["aria-label"] = IsEmpty
            ? $"{EffectiveTitle}. {EmptyLabel}."
            : (Reading ?? $"{EffectiveTitle}. Arrow keys move between the directions, Home and End go to the first and last, Enter chooses, Escape clears.");

        var rootChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-secondary" });
            }
            rootChildren.Add(header);
        }

        rootChildren.Add(surface);

        if (EffectiveShowLegend && !IsEmpty && _resolvedBins.Length > 0)
        {
            rootChildren.Add(BuildLegend(hidden));
        }

        var rootDiv = new Div { Children = rootChildren };
        rootDiv.Attributes["data-empty"] = IsEmpty ? "true" : "false";
        rootDiv.Attributes["data-sectors"] = _model.SectorCount.ToString(CultureInfo.InvariantCulture);
        rootDiv.Attributes["data-axis"] = RadialAxis == WindRoseRadialAxis.Count ? "count" : "percent";

        string defaultClasses = Frameless
            ? "flex w-full flex-col gap-3 text-foreground"
            : "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground";

        return AdvChartParts.Style(rootDiv, "arc-wind-rose-chart", defaultClasses, Class, Rest);
    }

    private Node BuildLegend(HashSet<int> hidden)
    {
        var items = new NodeList(_resolvedBins.Length);
        double unfilteredTotal = _model.Calm;
        for (int k = 0; k < _model.UnfilteredBinTotals.Length; k++)
        {
            unfilteredTotal += _model.UnfilteredBinTotals[k];
        }

        for (int k = 0; k < _resolvedBins.Length; k++)
        {
            int binIndex = k;
            bool isHidden = hidden.Contains(binIndex);
            string binLabel = _resolvedBins[k].Label ?? string.Empty;
            Color swatch = k < _binColors.Length ? _binColors[k] : ArcThemeManager.Tokens.Series1;
            double share = unfilteredTotal > 0 && k < _model.UnfilteredBinTotals.Length
                ? _model.UnfilteredBinTotals[k] / unfilteredTotal
                : 0.0;

            var btn = new UIButton
            {
                Key = "bin-" + binIndex.ToString(CultureInfo.InvariantCulture),
                Class = AdvChartParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-[8px] border-0 bg-transparent px-1.5 text-xs transition-colors cursor-pointer outline-none hover:bg-foreground/5 focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHidden ? "text-muted opacity-45 line-through" : "text-secondary hover:text-foreground"),
                OnPointerEnter = _ => SetLegendHover(binIndex, entered: true),
                OnPointerLeave = _ => SetLegendHover(binIndex, entered: false),
                OnFocus = _ => SetLegendFocus(binIndex, focused: true),
                OnBlur = _ => SetLegendFocus(binIndex, focused: false),
                OnClick = _ => ToggleBin(binIndex),
                Children =
                [
                    new Div
                    {
                        Class = "size-2.5 rounded-[3px] shrink-0 pointer-events-none",
                        Style = "background-color: " + AdvChartParts.CssColor(swatch) + ";",
                    },
                    new UIText(binLabel) { Class = "whitespace-nowrap tabular-nums" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-wind-rose-legend-item";
            btn.Attributes["data-bin"] = binIndex.ToString(CultureInfo.InvariantCulture);
            btn.Attributes["aria-pressed"] = isHidden ? "false" : "true";
            btn.Attributes["aria-label"] = $"{binLabel}, {WindRoseChartRenderer.Percent(share, 1)} of observations";
            items.Add(btn);
        }

        var row = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-x-1 gap-y-0.5",
            Style = string.Format(CultureInfo.InvariantCulture, "margin-top: {0:0.##}px;", Math.Max(0.0, LegendGap - 12.0)),
            Children = items,
        };
        row.Attributes["data-slot"] = "arc-wind-rose-legend";
        return row;
    }

    private void ToggleBin(int binIndex)
    {
        var next = new HashSet<int>(_hiddenBins.Peek());
        if (!next.Add(binIndex))
        {
            next.Remove(binIndex);
        }
        _hiddenBins.Value = next;
    }

    // ---- data normalization, colors & spring retargeting -------------------------------------------------------

    private void SyncDataIfNeeded(ArcDesignTokens tokens, HashSet<int> hidden)
    {
        int fp = ComputeDataFingerprint(hidden);
        bool themeChanged = _lastThemeDark != tokens.IsDark;
        if (_hasInitialData && fp == _lastDataFingerprint)
        {
            if (themeChanged)
            {
                _lastThemeDark = tokens.IsDark;
                _binColors = WindRoseChartRenderer.BuildBinColors(tokens, _resolvedBins);
                _tooltipStale = true;
            }
            return;
        }

        bool hadInitial = _hasInitialData;
        _hasInitialData = true;
        _lastDataFingerprint = fp;
        _lastThemeDark = tokens.IsDark;
        _rebuildCount++;

        int count = Math.Clamp(SectorCount, 4, 72);
        _resolvedBins = ResolveBins(Bins, Rows, Unit);
        int binCount = _resolvedBins.Length;
        _labels = WindRoseModel.ResolveLabels(count, DirectionLabels);
        _binColors = WindRoseChartRenderer.BuildBinColors(tokens, _resolvedBins);

        var previous = _model;
        _model = WindRoseModel.Build(
            Rows,
            Records,
            DirectionLabels,
            count,
            binCount,
            Calm,
            RadialAxis == WindRoseRadialAxis.Percent,
            hidden,
            RadialMaximum,
            RadialStep);

        _sectors = new WindRoseSector[count];
        for (int s = 0; s < count; s++)
        {
            _sectors[s] = _model.GetSector(s, _labels);
        }

        RebuildRingLabels();
        RetargetSprings(previous, hadInitial);

        if (_selectedSector >= count) _selectedSector = -1;
        if (_activeSector >= count) SetActiveInternal(-1, -1, notify: false);
        if (_highlightBin >= binCount)
        {
            _highlightBin = -1;
            _legendHoverBin = -1;
            _legendFocusBin = -1;
            _binDim.Jump(0.0);
        }

        _layoutDirty = true;
        _tooltipStale = true;
    }

    private void RebuildRingLabels()
    {
        _ringValues = _model.RingsOf(_model.Maximum);
        _ringTexts = new string[_ringValues.Length];
        int digits = WindRoseModel.Digits(_model.Step);
        string fmt = digits > 0 ? "#,0." + new string('#', digits) : "#,0";
        for (int i = 0; i < _ringValues.Length; i++)
        {
            double val = _ringValues[i];
            _ringTexts[i] = ValueFormatter is { } vf
                ? vf(val)
                : val.ToString(fmt, s_enUs) + (_model.IsPercent ? "%" : string.Empty);
        }
        _lastCalmFormatter = ValueFormatter;
        _calmValueText = Format(_model.CalmDisplay);
    }

    private void RetargetSprings(WindRoseModel previous, bool hadInitial)
    {
        int count = _model.SectorCount;
        int bins = _model.BinCount;
        int length = count * bins;

        if (_springs.Length != length || previous.SectorCount != count || previous.BinCount != bins)
        {
            int oldCount = previous.SectorCount;
            int oldBins = previous.BinCount;
            bool valid = hadInitial && _springs.Length == oldCount * oldBins && oldBins > 0;
            _springs.Reshape(length, (oldValues, oldVelocities, values, velocities) =>
            {
                if (!valid || oldValues.Length == 0) return;
                for (int s = 0; s < count; s++)
                {
                    int from = oldCount == count ? s : WindRoseBinning.SectorOf(s * 360.0 / count, oldCount);
                    for (int b = 0; b < bins; b++)
                    {
                        bool keep = b < oldBins;
                        int source = from * oldBins + (keep ? b : oldBins - 1);
                        values[s * bins + b] = oldValues[source];
                        velocities[s * bins + b] = keep ? oldVelocities[source] : 0.0;
                    }
                }
            });
            _renderer.EnsureSegmentCapacity(length);
        }

        if (hadInitial && IsFullMotion)
        {
            _springs.AnimateTo(_model.Top, WindRoseMotionSpecs.MorphSpring, animate: true);
            _maximum.AnimateTo(_model.Maximum);
            EnsureLoop();
        }
        else if (!hadInitial && AnimateOnMount)
        {
            // Initial pre-mount build: populate targets at resting values until OnMount decides whether to bloom
            _springs.Jump(_model.Top);
            _maximum.Jump(_model.Maximum);
        }
        else
        {
            _springs.Jump(_model.Top);
            _maximum.Jump(_model.Maximum);
        }
    }

    private int ComputeDataFingerprint(HashSet<int> hidden)
    {
        var hc = new HashCode();
        hc.Add(SectorCount);
        hc.Add(BitConverter.DoubleToInt64Bits(double.IsNaN(Calm) ? 0.0 : Calm));
        hc.Add((int)RadialAxis);
        hc.Add(double.IsNaN(RadialMaximum) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(RadialMaximum));
        hc.Add(double.IsNaN(RadialStep) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(RadialStep));
        hc.Add(Unit);
        hc.Add(StartAngle);
        hc.Add((int)SweepDirection);

        if (hidden.Count > 0)
        {
            int mask = 0;
            foreach (int h in hidden) mask ^= (h + 1) * 397;
            hc.Add(hidden.Count);
            hc.Add(mask);
        }

        if (DirectionLabels is { Count: > 0 } dLabels)
        {
            hc.Add(dLabels.Count);
            for (int i = 0; i < dLabels.Count; i++) hc.Add(dLabels[i]);
        }

        if (Bins is { Count: > 0 } bins)
        {
            hc.Add(bins.Count);
            for (int i = 0; i < bins.Count; i++)
            {
                var b = bins[i];
                hc.Add(BitConverter.DoubleToInt64Bits(b.Minimum));
                hc.Add(b.Label);
                hc.Add(b.Color);
            }
        }

        if (Rows is { Count: > 0 } rows)
        {
            hc.Add(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                if (r is null) continue;
                hc.Add(r.DirectionText);
                hc.Add(double.IsNaN(r.Direction) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(r.Direction));
                if (r.Values is { Count: > 0 } vals)
                {
                    hc.Add(vals.Count);
                    for (int k = 0; k < vals.Count; k++)
                    {
                        double v = vals[k];
                        hc.Add(double.IsNaN(v) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(v));
                    }
                }
            }
        }

        if (Records is { Count: > 0 } recs)
        {
            hc.Add(recs.Count);
            for (int i = 0; i < recs.Count; i++)
            {
                var rec = recs[i];
                if (rec is null) continue;
                hc.Add(rec.Direction);
                hc.Add(rec.Bin);
                hc.Add(double.IsNaN(rec.Value) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(rec.Value));
            }
        }

        return hc.ToHashCode();
    }

    private static WindRoseBin[] ResolveBins(IReadOnlyList<WindRoseBin>? explicitBins, IReadOnlyList<WindRoseRow>? rows, string unit)
    {
        string suffix = string.IsNullOrWhiteSpace(unit) ? string.Empty : " " + unit.Trim();
        if (explicitBins is { Count: > 0 })
        {
            var resolved = new WindRoseBin[explicitBins.Count];
            for (int i = 0; i < explicitBins.Count; i++)
            {
                var b = explicitBins[i];
                string label = !string.IsNullOrEmpty(b.Label)
                    ? b.Label
                    : (i + 1 < explicitBins.Count
                        ? $"{WindRoseChartRenderer.Grouped(b.Minimum)}–{WindRoseChartRenderer.Grouped(explicitBins[i + 1].Minimum)}{suffix}"
                        : $"≥{WindRoseChartRenderer.Grouped(b.Minimum)}{suffix}");
                resolved[i] = b with { Label = label };
            }
            return resolved;
        }

        int inferred = 0;
        if (rows is not null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i]?.Values is { Count: > 0 } vals && vals.Count > inferred)
                {
                    inferred = vals.Count;
                }
            }
        }
        var mins = WindRoseBinning.DefaultBinMinimums;
        int count = inferred > 0 ? inferred : mins.Count;
        var result = new WindRoseBin[count];
        for (int i = 0; i < count; i++)
        {
            double lo = i < mins.Count ? mins[i] : mins[^1] + (i - mins.Count + 1) * 2.0;
            double hi = i + 1 < mins.Count ? mins[i + 1] : lo + 2.0;
            string label = i + 1 < count
                ? $"{WindRoseChartRenderer.Grouped(lo)}–{WindRoseChartRenderer.Grouped(hi)}{suffix}"
                : $"≥{WindRoseChartRenderer.Grouped(lo)}{suffix}";
            result[i] = new WindRoseBin(lo, label);
        }
        return result;
    }

    // ---- formatting, layout & painting -------------------------------------------------------------------------

    internal string Format(double value)
    {
        if (ValueFormatter is { } vf) return vf(value);
        return _model.IsPercent ? value.ToString("0.0", s_enUs) + "%" : WindRoseChartRenderer.Grouped(value);
    }

    private void RefreshLayout(TextEngine? textEngine, ArcDesignTokens tokens, Rect box)
    {
        if (IsEmpty || box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        _layout = _renderer.ComputeLayout(
            textEngine,
            tokens,
            _labels,
            box.Width,
            box.Height,
            Math.Clamp(Size, 120f, 640f),
            HoleRatio,
            LabelGap,
            CompactLabelGap,
            StartAngle,
            DirectionSign);
        _layoutDirty = false;
        _lastPaintedBox = box;
    }

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 1f || box.Height <= 1f) return;
        if (_surfaceBox != box)
        {
            _surfaceBox = box;
            _layoutDirty = true;
            var tokens = ArcThemeManager.Tokens;
            RefreshLayout(_lastTextEngine, tokens, box);
            SyncTooltip(tokens, jumpIfClosed: true);
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;

        if (_lastThemeDark != tokens.IsDark)
        {
            _lastThemeDark = tokens.IsDark;
            _binColors = WindRoseChartRenderer.BuildBinColors(tokens, _resolvedBins);
            _tooltipStale = true;
        }

        if (!ReferenceEquals(_lastTextEngine, ctx.TextEngine))
        {
            _lastTextEngine = ctx.TextEngine;
            _layoutDirty = true;
            _tooltipStale = true;
        }

        if (box.Width > 1f && box.Height > 1f && (_layoutDirty || _lastPaintedBox != box))
        {
            _surfaceBox = box;
            RefreshLayout(ctx.TextEngine, tokens, box);
            SyncTooltip(tokens, jumpIfClosed: true);
        }

        if (!ReferenceEquals(_lastCalmFormatter, ValueFormatter))
        {
            _lastCalmFormatter = ValueFormatter;
            _calmValueText = Format(_model.CalmDisplay);
        }

        var state = new WindRoseChartRenderer.PaintState
        {
            Tokens = tokens,
            Model = _model,
            IsEmpty = IsEmpty,
            EmptyLabel = EmptyLabel,
            Layout = _layout,
            Labels = _labels,
            BinColors = _binColors,
            RingValues = _ringValues,
            RingTexts = _ringTexts,
            CalmValueText = _calmValueText,
            StartAngle = StartAngle,
            Direction = DirectionSign,
            SectorFill = SectorFill,
            SegmentGap = SegmentGap,
            SegmentCorner = SegmentCorner,
            SpringValues = _springs.ValuesMemory,
            AnimatedMaximum = _maximum.Value,
            IsMorphing = _springs.IsAnimating || _maximum.IsAnimating,
            RevealFade = _revealFade.Value,
            Dim = _dim.Value,
            BinDim = _binDim.Value,
            ActiveSector = EffectiveActive,
            ActiveBin = CurrentActiveBin,
            SelectedSector = EffectiveSelected,
            HighlightedBin = _highlightBin,
            ShowFocusRing = _isFocused && _focusVisible && !IsEmpty,
            TooltipRows = _tooltipRows,
            TooltipOrigin = _tooltipPosition.Value,
            TooltipSize = _tooltipSize,
            TooltipPresence = _tooltipPresence.Value,
        };

        _renderer.Paint(ctx, in state);
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    // ---- zero-DOM-rebuild UIClock animation loop ---------------------------------------------------------------

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _onMotionTickDelegate ??= OnMotionTick;
        _loopTimer = clock.Schedule(WindRoseMotionSpecs.FrameInterval, _onMotionTickDelegate);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnMotionTick()
    {
        _loopTimer = null;
        if (!IsMounted) return;

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            SnapMotionToTargets();
            InvalidateSurfacePaint();
            return;
        }

        double dt = WindRoseMotionSpecs.FrameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6) dt = elapsed;
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        double clampedDt = Math.Clamp(dt, 0.0, WindRoseMotionSpecs.MaxFrameDt);
        bool moving = false;

        if (motion == ArcMotionLevel.Reduced)
        {
            if (_springs.IsAnimating) _springs.SnapToTarget();
            if (_maximum.IsAnimating) _maximum.Jump(_maximum.Target);
            if (_dim.IsAnimating) _dim.Jump(_dim.Target);
            if (_binDim.IsAnimating) _binDim.Jump(_binDim.Target);
            if (_tooltipPosition.IsAnimating) _tooltipPosition.Jump(_tooltipPosition.Target);
            if (_tooltipPresence.IsAnimating) _tooltipPresence.Jump(_tooltipPresence.Target);
            moving |= _revealFade.Step(clampedDt);
        }
        else
        {
            moving |= _revealFade.Step(clampedDt);
            moving |= _springs.Step(clampedDt);
            moving |= _maximum.Step(WindRoseMotionSpecs.AxisSpring, clampedDt, posEps: 0.002, velEps: 0.01);
            moving |= _dim.Step(clampedDt);
            moving |= _binDim.Step(clampedDt);
            moving |= _tooltipPosition.Step(WindRoseMotionSpecs.SnappySpring, clampedDt);
            moving |= _tooltipPresence.Step(clampedDt);
        }

        InvalidateSurfacePaint();

        if (moving && Root?.Clock is { } nextClock)
        {
            _onMotionTickDelegate ??= OnMotionTick;
            _loopTimer = nextClock.Schedule(WindRoseMotionSpecs.FrameInterval, _onMotionTickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void SnapMotionToTargets()
    {
        _revealFade.Jump(_revealFade.Target);
        _springs.SnapToTarget();
        _maximum.Jump(_maximum.Target);
        _dim.Jump(_dim.Target);
        _binDim.Jump(_binDim.Target);
        _tooltipPosition.Jump(_tooltipPosition.Target);
        _tooltipPresence.Jump(_tooltipPresence.Target);
    }

    // ---- active sector reading, spotlighting, selection & 8-candidate tooltip ----------------------------------

    private void SetActiveInternal(int sector, int bin, bool notify)
    {
        int clamped = !IsEmpty && sector >= 0 && sector < _sectors.Length ? sector : -1;
        int clampedBin = clamped >= 0 && bin >= 0 && bin < _model.BinCount ? bin : -1;
        if (_activeSector == clamped && _activeBin == clampedBin)
        {
            return;
        }
        _activeSector = clamped;
        _activeBin = clampedBin;

        FadeTween(ref _dim, clamped >= 0 ? 1.0 : 0.0);
        SyncTooltip(ArcThemeManager.Tokens, jumpIfClosed: false);
        InvalidateSurfacePaint();

        if (notify)
        {
            OnActiveIndexChanged?.Invoke(clamped, clampedBin, clamped >= 0 ? _sectors[clamped] : null);
        }
    }

    private void SetSelectedInternal(int sector, bool notify)
    {
        int clamped = !IsEmpty && sector >= 0 && sector < _sectors.Length ? sector : -1;
        if (_selectedSector == clamped) return;
        int oldIndex = _selectedSector;
        var oldItem = oldIndex >= 0 && oldIndex < _sectors.Length ? _sectors[oldIndex] : null;
        _selectedSector = clamped;
        var newItem = clamped >= 0 && clamped < _sectors.Length ? _sectors[clamped] : null;

        InvalidateSurfacePaint();

        if (notify)
        {
            OnSelectionChanged?.Invoke(new WindRoseSelectionChangedEventArgs(oldIndex, clamped, oldItem, newItem));
            OnSectorSelected?.Invoke(newItem);
        }
    }

    private void InvokeSector(int sector, int bin)
    {
        if (sector < 0 || sector >= _sectors.Length) return;
        OnItemInvoked?.Invoke(new WindRoseItemInvokedEventArgs(sector, _sectors[sector], bin));
        if (EffectiveSelectionEnabled)
        {
            SetSelectedInternal(sector, notify: true);
        }
    }

    private void SetLegendHover(int binIndex, bool entered)
    {
        if (entered)
        {
            _legendHoverBin = binIndex;
        }
        else if (_legendHoverBin == binIndex)
        {
            _legendHoverBin = -1;
        }
        UpdateHighlightedBin();
    }

    private void SetLegendFocus(int binIndex, bool focused)
    {
        if (focused)
        {
            _legendFocusBin = binIndex;
        }
        else if (_legendFocusBin == binIndex)
        {
            _legendFocusBin = -1;
        }
        UpdateHighlightedBin();
    }

    private void UpdateHighlightedBin()
    {
        int next = _legendHoverBin >= 0 ? _legendHoverBin : _legendFocusBin;
        if (next >= _model.BinCount) next = -1;
        if (_highlightBin == next && Math.Abs(_binDim.Target - (next >= 0 ? 1.0 : 0.0)) < 1e-6)
        {
            return;
        }
        _highlightBin = next;
        FadeTween(ref _binDim, next >= 0 ? 1.0 : 0.0);
        InvalidateSurfacePaint();
    }

    private void FadeTween(ref WindRoseEaseTween tween, double target)
    {
        if (IsFullMotion)
        {
            tween.AnimateTo(target, WindRoseMotionSpecs.FastTweenSeconds);
            EnsureLoop();
        }
        else
        {
            tween.Jump(target);
        }
    }

    private void SyncTooltip(ArcDesignTokens tokens, bool jumpIfClosed)
    {
        int index = EffectiveActive;
        if (index < 0 || _surfaceBox.Width <= 1f || _layout.Radius <= 0)
        {
            if (_tooltipOpen)
            {
                _tooltipOpen = false;
                FadeTween(ref _tooltipPresence, 0.0);
            }
            if (index < 0)
            {
                _tooltipLines.Clear();
            }
            _tooltipRect = default;
            return;
        }

        if (_tooltipStale || _tooltipSector != index || _tooltipBin != _activeBin)
        {
            _tooltipStale = false;
            _tooltipSector = index;
            _tooltipBin = _activeBin;
            BuildTooltipRows(tokens, index);
        }

        var origin = PlaceTooltip(index, _surfaceBox);
        _tooltipRect = new Rect(origin.X, origin.Y, _tooltipSize.Width, _tooltipSize.Height);

        bool wasClosed = !_tooltipOpen && _tooltipPresence.Value <= 0.001;
        if (wasClosed || jumpIfClosed || !IsFullMotion)
        {
            _tooltipPosition.Jump(origin);
        }
        else if (_tooltipPosition.Target != origin)
        {
            _tooltipPosition.AnimateTo(origin);
            EnsureLoop();
        }

        if (!_tooltipOpen)
        {
            _tooltipOpen = true;
            FadeTween(ref _tooltipPresence, 1.0);
        }
    }

    private void BuildTooltipRows(ArcDesignTokens tokens, int index)
    {
        int bins = _model.BinCount;
        string label = _sectors[index].Label;
        string total = Format(_model.SectorStacks[index]);
        float sm = WindRoseChartRenderer.EffectiveTypeSM(tokens);
        float xs = WindRoseChartRenderer.EffectiveTypeXS(tokens);

        _tooltipRows.Clear();
        _tooltipLines.Clear();

        _tooltipRows.Add(new WindRoseTooltipRow
        {
            LeftText = label,
            LeftSize = sm,
            LeftWeight = FontWeight.Medium,
            LeftColor = tokens.Foreground,
            RightText = total,
            RightSize = sm,
            RightWeight = FontWeight.Medium,
            RightColor = tokens.Foreground,
            RightTabular = true,
            MinHeight = sm * 1.5,
        });
        _tooltipLines.Add($"{label} {total}");

        for (int k = 0; k < bins; k++)
        {
            int at = index * bins + k;
            if (_model.Raw[at] <= 0) continue;
            bool lit = k == _activeBin;
            string value = Format(_model.Display[at]);
            string binLabel = _resolvedBins[k].Label ?? string.Empty;
            _tooltipRows.Add(new WindRoseTooltipRow
            {
                Swatch = k < _binColors.Length ? _binColors[k] : tokens.Series1,
                MarginTop = 2.0,
                MinHeight = xs * 1.5,
                LeftText = binLabel,
                LeftSize = xs,
                LeftWeight = lit ? FontWeight.Medium : FontWeight.Normal,
                LeftColor = lit ? tokens.Foreground : tokens.TextSecondary,
                RightText = value,
                RightSize = xs,
                RightWeight = lit ? FontWeight.Medium : FontWeight.Normal,
                RightColor = tokens.Foreground,
                RightTabular = true,
            });
            _tooltipLines.Add($"{binLabel} {value}");
        }

        _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows, _surfaceBox.Width);
    }

    /// <summary>
    /// Exact 1:1 port of TKCode.Arc's 8-candidate non-occluding tooltip placement:
    /// prefers the outward side the petal points to, samples 27 points across the petal's centerline and flanks
    /// plus its direction label box, and picks the candidate clamped inside the surface with the lowest overlap.
    /// </summary>
    private Point PlaceTooltip(int index, Rect box)
    {
        var size = _tooltipSize;
        var (ux, uy) = WindRoseChartRenderer.Ray(index, _model.SectorCount, StartAngle, DirectionSign);
        double hole = _layout.HoleRadius;
        double reach = Math.Max(
            RadiusOf(_model.SectorStacks[index], _model.Maximum),
            hole + (_layout.Radius - hole) * 0.3);
        double anchorX = _layout.Center.X + ux * reach;
        double anchorY = _layout.Center.Y + uy * reach;
        double gap = TooltipGap;
        int h = ux >= -0.05 ? 1 : -1;
        int v = uy >= 0.0 ? 1 : -1;
        double X(int side) => side > 0 ? anchorX + gap : anchorX - gap - size.Width;
        double Y(int side) => side > 0 ? anchorY + gap : anchorY - gap - size.Height;
        double midX = anchorX - size.Width * 0.5;
        double midY = anchorY - size.Height * 0.5;

        Span<Point> candidates =
        [
            new((float)X(h), (float)midY),
            new((float)X(h), (float)Y(v)),
            new((float)midX, (float)Y(v)),
            new((float)X(h), (float)Y(-v)),
            new((float)X(-h), (float)Y(v)),
            new((float)X(-h), (float)midY),
            new((float)midX, (float)Y(-v)),
            new((float)X(-h), (float)Y(-v)),
        ];

        Point best = default;
        int bestCover = int.MaxValue;
        double turn = WindRoseChartRenderer.CenterTurn(index, _model.SectorCount, StartAngle, DirectionSign);
        double spread = Math.Clamp(SectorFill, 0.05, 1.0) * 0.4 / Math.Max(1, _model.SectorCount);
        float maxX = MathF.Max(box.Left, box.Right - size.Width);
        float maxY = MathF.Max(box.Top, box.Bottom - size.Height);

        for (int c = 0; c < candidates.Length; c++)
        {
            var place = new Point(
                Math.Clamp(candidates[c].X, box.Left, maxX),
                Math.Clamp(candidates[c].Y, box.Top, maxY));
            var rect = new Rect(place.X, place.Y, size.Width, size.Height);
            int cover = 0;
            for (int side = -1; side <= 1; side++)
            {
                double angle = (turn + side * spread) * Math.PI * 2.0 - Math.PI * 0.5;
                double cx = Math.Cos(angle);
                double cy = Math.Sin(angle);
                for (int i = 0; i <= 8; i++)
                {
                    double r = hole + (reach - hole) * i / 8.0;
                    var pt = new Point((float)(_layout.Center.X + cx * r), (float)(_layout.Center.Y + cy * r));
                    if (rect.Contains(pt)) cover++;
                }
            }
            if (index < _layout.LabelBoxes.Length && RectIntersects(rect, _layout.LabelBoxes[index]))
            {
                cover += 2;
            }
            if (cover < bestCover)
            {
                best = place;
                bestCover = cover;
                if (cover == 0) break;
            }
        }
        return best;
    }

    private static bool RectIntersects(Rect a, Rect b)
        => a.Left < b.Right && a.Right > b.Left && a.Top < b.Bottom && a.Bottom > b.Top;

    // ---- pointer & keyboard input handlers ---------------------------------------------------------------------

    private Point ToSurfaceLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        }
        return e.Position;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (IsEmpty) return;
        var (sector, bin) = HitTest(ToSurfaceLocal(e));
        SetActiveInternal(sector, bin, notify: true);
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (IsEmpty) return;
        _focusVisible = false;
        var (sector, bin) = HitTest(ToSurfaceLocal(e));
        _pressedSector = sector;
        _pressedBin = bin;
        SetActiveInternal(sector, bin, notify: true);
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        int pressed = _pressedSector;
        int pressedBin = _pressedBin;
        _pressedSector = -1;
        _pressedBin = -1;
        if (pressed < 0 || IsEmpty) return;

        var (sector, bin) = HitTest(ToSurfaceLocal(e));
        if (sector == pressed)
        {
            e.PreventDefault();
            InvokeSector(sector, bin == pressedBin ? bin : -1);
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        _pressedSector = -1;
        _pressedBin = -1;
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (_pressedSector < 0)
        {
            SetActiveInternal(-1, -1, notify: true);
        }
    }

    private void OnSurfaceFocus(FocusEvent e)
    {
        _isFocused = true;
        _focusVisible = true;
        if (!IsEmpty && EffectiveActive < 0)
        {
            SetActiveInternal(EffectiveSelected >= 0 ? EffectiveSelected : 0, -1, notify: true);
        }
        InvalidateSurfacePaint();
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _isFocused = false;
        _focusVisible = false;
        SetActiveInternal(-1, -1, notify: true);
        InvalidateSurfacePaint();
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (IsEmpty || _sectors.Length == 0) return;
        int count = _sectors.Length;
        int at = EffectiveActive;
        int cw = DirectionSign;

        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowRight:
            case PhysicalKey.ArrowDown:
                _focusVisible = true;
                SetActiveInternal(at < 0 ? 0 : (((at + cw) % count) + count) % count, -1, notify: true);
                e.PreventDefault();
                break;
            case PhysicalKey.ArrowLeft:
            case PhysicalKey.ArrowUp:
                _focusVisible = true;
                SetActiveInternal(at < 0 ? 0 : (((at - cw) % count) + count) % count, -1, notify: true);
                e.PreventDefault();
                break;
            case PhysicalKey.Home:
                _focusVisible = true;
                SetActiveInternal(0, -1, notify: true);
                e.PreventDefault();
                break;
            case PhysicalKey.End:
                _focusVisible = true;
                SetActiveInternal(count - 1, -1, notify: true);
                e.PreventDefault();
                break;
            case PhysicalKey.Enter:
            case PhysicalKey.Space:
                if (at >= 0)
                {
                    InvokeSector(at, -1);
                    e.PreventDefault();
                }
                break;
            case PhysicalKey.Escape when at >= 0:
                SetActiveInternal(-1, -1, notify: true);
                e.PreventDefault();
                break;
            case PhysicalKey.Escape when EffectiveSelectionEnabled && EffectiveSelected >= 0:
                SetSelectedInternal(-1, notify: true);
                e.PreventDefault();
                break;
        }
    }
}
