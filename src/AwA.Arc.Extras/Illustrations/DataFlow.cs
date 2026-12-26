using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Localization;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>A source node in <see cref="DataFlow"/> (label/name, optional meta subtitle, hover detail, and brand mark).</summary>
public sealed record DataFlowSource(
    string Name,
    string? Detail = null,
    string? HoverDetail = null,
    IllustrationBrandMark Mark = IllustrationBrandMark.None)
{
    /// <summary>Alias for <see cref="Name"/>.</summary>
    public string Title => Name;

    /// <summary>Alias for <see cref="Detail"/> matching official Arc's <c>meta</c> line.</summary>
    public string? Meta => Detail;
}

/// <summary>A destination node in <see cref="DataFlow"/> with optional <see cref="Share"/> thinning (0–1).</summary>
public sealed record DataFlowDestination(
    string Name,
    string? Meta = null,
    string? HoverDetail = null,
    double Share = 1.0,
    IllustrationBrandMark Mark = IllustrationBrandMark.None);

/// <summary>Configuration for the central processing core of <see cref="DataFlow"/>.</summary>
public sealed record DataFlowCore(
    string Label = "Transform",
    string? HoverDetail = "Validates, dedupes and enriches each record",
    string CountLabel = "processed",
    long CountStart = 12_480);

/// <summary>Every visible word of a <see cref="DataFlow"/> (override for another language or domain).</summary>
public sealed class DataFlowLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static DataFlowLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static DataFlowLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static DataFlowLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new DataFlowLabels();
        return new DataFlowLabels
        {
            Stream = ArcLocalization.Text(localization, "arc.DataFlow.Stream", d.Stream),
            StreamDetail = ArcLocalization.Text(localization, "arc.DataFlow.StreamDetail", d.StreamDetail),
            Transform = ArcLocalization.Text(localization, "arc.DataFlow.Transform", d.Transform),
            TransformDetail = ArcLocalization.Text(localization, "arc.DataFlow.TransformDetail", d.TransformDetail),
            Warehouse = ArcLocalization.Text(localization, "arc.DataFlow.Warehouse", d.Warehouse),
            WarehouseDetail = ArcLocalization.Text(localization, "arc.DataFlow.WarehouseDetail", d.WarehouseDetail),
            Realtime = ArcLocalization.Text(localization, "arc.DataFlow.Realtime", d.Realtime),
            RealtimeDetail = ArcLocalization.Text(localization, "arc.DataFlow.RealtimeDetail", d.RealtimeDetail),
            ProcessedWord = ArcLocalization.Text(localization, "arc.DataFlow.ProcessedWord", d.ProcessedWord),
            EventsPerSecond = n => ArcLocalization.Text(localization, "arc.DataFlow.EventsPerSecond", "{0} events/s", n),
            Rows = n => ArcLocalization.Text(localization, "arc.DataFlow.Rows", "{0:N0} processed", n),
            Updates = n => ArcLocalization.Text(localization, "arc.DataFlow.Updates", "{0:N0} updates", n),
            Ingest = sources => ArcLocalization.Text(
                localization, "arc.DataFlow.Ingest",
                "Raw records leave {0} sources as hollow dots along curved paths", sources),
            TransformStep = ArcLocalization.Text(localization, "arc.DataFlow.TransformStep", d.TransformStep),
            StoreStep = ArcLocalization.Text(localization, "arc.DataFlow.StoreStep", d.StoreStep),
            Summary = ArcLocalization.Text(localization, "arc.DataFlow.Summary", d.Summary),
        };
    }

    public string Stream { get; init; } = "Event stream";
    public string StreamDetail { get; init; } = "buffered";
    public string Transform { get; init; } = "Transform";
    public string TransformDetail { get; init; } = "Validates, dedupes and enriches each record";
    public string Warehouse { get; init; } = "Warehouse";
    public string WarehouseDetail { get; init; } = "Every record";
    public string Realtime { get; init; } = "Dashboard";
    public string RealtimeDetail { get; init; } = "Live metrics";
    public string ProcessedWord { get; init; } = "processed";
    public Func<int, string> EventsPerSecond { get; init; } = static n => $"{n} events/s";
    public Func<long, string> Rows { get; init; } = static n => $"{n.ToString("N0", CultureInfo.InvariantCulture)} processed";
    public Func<long, string> Updates { get; init; } = static n => $"{n.ToString("N0", CultureInfo.InvariantCulture)} updates";
    public Func<int, string> Ingest { get; init; } = static sources => $"Raw records leave {sources} sources as hollow dots along curved paths";
    public string TransformStep { get; init; } = "In the processing core, each record morphs into a solid accent square";
    public string StoreStep { get; init; } = "Processed records fan out to warehouse, dashboard, and filtered alerts";
    public string Summary { get; init; } = "Raw records leave sources as hollow dots, transform into solid accent squares in the core, and fan out to destinations";
}

/// <summary>
/// Official Arc animated Data Flow illustration: sources (App, Database, Events) on the left,
/// a central Transform processing core with a rotating dashed ring, ripple pulse, and live processed
/// counter, and destinations (Warehouse, Dashboard, Alerts with <c>share: 0.34</c>) on the right.
/// Raw records leave as hollow dots with curved trails, morph inside the core into solid accent squares,
/// and fan out smoothly; hovering any node slows the flow on a spring, highlights its path, and displays its detail tag.
/// </summary>
public sealed partial class DataFlow : Illustration
{
    /// <summary>Official Arc default sources: App, Database (Supabase), Events (Stripe webhooks).</summary>
    public static readonly IReadOnlyList<DataFlowSource> DefaultSources =
    [
        new("App", "Web and iOS", "Clicks and sessions as they happen", IllustrationBrandMark.AppWindow),
        new("Database", "Supabase", "Row changes through change data capture", IllustrationBrandMark.Supabase),
        new("Events", "Stripe webhooks", "Payments, refunds and disputes", IllustrationBrandMark.Stripe),
    ];

    /// <summary>Official Arc default destinations: Warehouse, Dashboard, Alerts (Slack, share 0.34).</summary>
    public static readonly IReadOnlyList<DataFlowDestination> DefaultDestinations =
    [
        new("Warehouse", "Every record", "Stored in full for analysis", 1.0, IllustrationBrandMark.Warehouse),
        new("Dashboard", "Live metrics", "Rolled up into metrics each minute", 1.0, IllustrationBrandMark.Dashboard),
        new("Alerts", "Slack", "Only unusual records reach #data-alerts", 0.34, IllustrationBrandMark.Slack),
    ];

    private const float LogicalW = 880f;
    private const float LogicalH = 340f;
    private const double CycleDuration = 6.6;
    private const int RecordsPerCycle = 6;
    private const double RecordInterval = CycleDuration / RecordsPerCycle; // 1.1s
    private const double InLegDuration = 1.45;
    private const double CoreDuration = 0.55;
    private const double OutLegDuration = 1.55;

    private double _eventsPerSecond = 18.0;
    private double _filterRatio = 0.14;
    private DataFlowLabels? _labels;
    private DataFlowCore _core = new();

    // Cached layout geometry
    private IReadOnlyList<DataFlowSource> _activeSources = DefaultSources;
    private IReadOnlyList<DataFlowDestination> _activeDestinations = DefaultDestinations;
    private Rect[] _sourceRects = [];
    private Rect[] _destRects = [];
    private Rect _coreRect;
    private CubicCurveLut[] _inCurves = [];
    private CubicCurveLut[] _outCurves = [];
    private VectorPath[] _inPaths = [];
    private VectorPath[] _outPaths = [];
    private bool _layoutReady;

    // Simulation state (pure function of flow clock, with spring-eased hover slowdown)
    private double _flowTime;
    private double _rateScale = 1.0;
    private double _rateVel;
    private double _dashAngle;
    private long _processedDelta;
    private long _filteredDelta;
    private long _updatesDelta;
    private long _lastProcessedSlot = -1;

    // Cached formatted core count string
    private long _cachedCountValue = long.MinValue;
    private string? _cachedCountWord;
    private string _cachedCountText = "";

    // Hover state: 0=none, 1=source, 2=core, 3=dest
    private int _hoverKind;
    private int _hoverIndex = -1;

    /// <summary>Event rate multiplier hint (clamped to 1–60; default 18 matches 1× pace).</summary>
    public double EventsPerSecond
    {
        get => _eventsPerSecond;
        set => _eventsPerSecond = double.IsFinite(value) ? Math.Clamp(value, 1.0, 60.0) : 18.0;
    }

    /// <summary>Fraction of records thinned out on partial destinations when custom destinations are not supplied (0–0.5; default 0.14).</summary>
    public double FilterRatio
    {
        get => _filterRatio;
        set => _filterRatio = double.IsFinite(value) ? Math.Clamp(value, 0.0, 0.5) : 0.14;
    }

    /// <summary>Sources displayed on the left (1–4 items; defaults to App, Database, Events).</summary>
    public IReadOnlyList<DataFlowSource>? Sources { get; set; }

    /// <summary>Destinations displayed on the right (1–4 items; defaults to Warehouse, Dashboard, Alerts).</summary>
    public IReadOnlyList<DataFlowDestination>? Destinations { get; set; }

    /// <summary>Central processing core configuration (label, hover detail, count label, starting count).</summary>
    public DataFlowCore Core
    {
        get => _core;
        set => _core = value ?? new DataFlowCore();
    }

    /// <summary>All visible strings (override for localization).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DataFlowLabels Labels
    {
        get => _labels ?? DataFlowLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set => _labels = value;
    }

    private DataFlowLabels EffectiveLabels => _labels ?? DataFlowLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Live processed record count shown underneath the core.</summary>
    public long ProcessedCount => _core.CountStart + _processedDelta;

    /// <summary>Backward-compatible alias for cumulative stored rows.</summary>
    public long RowsStored => _core.CountStart + _processedDelta;

    /// <summary>Number of records filtered/thinned out across partial destinations.</summary>
    public long EventsFiltered => _filteredDelta;

    /// <summary>Cumulative dashboard metric updates.</summary>
    public long DashboardUpdates => 312 + _updatesDelta;

    /// <summary>Number of story steps (3: ingest, transform, fan-out).</summary>
    public override int StepCount => 3;

    protected override string SlotName => "arc-illustration-data-flow";
    protected override string DefaultAccessibleLabel => "Data flow illustration from sources through Transform core to destinations";
    protected override string EffectiveTitle => Title ?? "Data flow";
    internal override bool UseOfficialArcMode => true;
    internal override double SceneWidth => LogicalW;
    internal override double SceneHeight => LogicalH;

    internal override int OfficialPacketCount
    {
        get
        {
            EnsureLayout();
            if (IsPoster)
            {
                return _activeSources.Count + _activeDestinations.Count;
            }
            int active = 0;
            double t = _flowTime;
            long slotEnd = (long)Math.Floor(t / RecordInterval);
            for (long k = Math.Max(0, slotEnd - 5); k <= slotEnd; k++)
            {
                double age = t - k * RecordInterval;
                if (age >= 0.0 && age <= InLegDuration + CoreDuration + OutLegDuration)
                {
                    active++;
                }
            }
            return Math.Min(64, active);
        }
    }

    internal override string? OfficialHoveredId => _hoverKind switch
    {
        1 when _hoverIndex >= 0 => $"source-{_hoverIndex}",
        2 => "core",
        3 when _hoverIndex >= 0 => $"dest-{_hoverIndex}",
        _ => null,
    };

    private IReadOnlyList<DataFlowSource> EffectiveSources
        => Sources is { Count: > 0 } s ? s : DefaultSources;

    private IReadOnlyList<DataFlowDestination> EffectiveDestinations
        => Destinations is { Count: > 0 } d ? d : DefaultDestinations;

    private static bool ListsEqual<T>(IReadOnlyList<T> a, IReadOnlyList<T> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.Count != b.Count) return false;
        var eq = EqualityComparer<T>.Default;
        for (int i = 0; i < a.Count; i++)
        {
            if (!eq.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    private void EnsureLayout()
    {
        var srcs = EffectiveSources;
        var dsts = EffectiveDestinations;
        if (_layoutReady && ListsEqual(srcs, _activeSources) && ListsEqual(dsts, _activeDestinations))
        {
            _activeSources = srcs;
            _activeDestinations = dsts;
            return;
        }

        _activeSources = srcs;
        _activeDestinations = dsts;
        int sc = Math.Min(4, srcs.Count);
        int dc = Math.Min(4, dsts.Count);

        const float cardW = 166f;
        const float cardH = 62f;
        const float leftX = 24f;
        const float rightX = LogicalW - 24f - cardW;
        const float coreSize = 86f;
        float centerY = 162f;
        _coreRect = new Rect(LogicalW * 0.5f - coreSize * 0.5f, centerY - coreSize * 0.5f, coreSize, coreSize);

        _sourceRects = new Rect[sc];
        _inCurves = new CubicCurveLut[sc];
        _inPaths = new VectorPath[sc];
        ComputeColumnCards(sc, leftX, cardW, cardH, centerY, _sourceRects);
        for (int i = 0; i < sc; i++)
        {
            float spread = sc == 1 ? 0f : ((i / (float)(sc - 1)) - 0.5f) * 34f;
            var p0 = new Point(_sourceRects[i].Right + 3.5f, _sourceRects[i].Center.Y);
            var p3 = new Point(_coreRect.X - 2f, _coreRect.Center.Y + spread);
            float dx = (p3.X - p0.X) * 0.48f;
            var lut = new CubicCurveLut(p0, new Point(p0.X + dx, p0.Y), new Point(p3.X - dx, p3.Y), p3);
            _inCurves[i] = lut;
            _inPaths[i] = lut.BuildFullPath();
        }

        _destRects = new Rect[dc];
        _outCurves = new CubicCurveLut[dc];
        _outPaths = new VectorPath[dc];
        ComputeColumnCards(dc, rightX, cardW, cardH, centerY, _destRects);
        for (int i = 0; i < dc; i++)
        {
            float spread = dc == 1 ? 0f : ((i / (float)(dc - 1)) - 0.5f) * 34f;
            var p0 = new Point(_coreRect.Right + 2f, _coreRect.Center.Y + spread);
            var p3 = new Point(_destRects[i].X - 3.5f, _destRects[i].Center.Y);
            float dx = (p3.X - p0.X) * 0.48f;
            var lut = new CubicCurveLut(p0, new Point(p0.X + dx, p0.Y), new Point(p3.X - dx, p3.Y), p3);
            _outCurves[i] = lut;
            _outPaths[i] = lut.BuildFullPath();
        }

        _layoutReady = true;
    }

    private static void ComputeColumnCards(int count, float x, float w, float h, float centerY, Rect[] output)
    {
        float gap = count >= 4 ? 14f : 28f;
        float totalH = count * h + (count - 1) * gap;
        float startY = centerY - totalH * 0.5f;
        for (int i = 0; i < count; i++)
        {
            output[i] = new Rect(x, startY + i * (h + gap), w, h);
        }
    }

    protected override void SyncSubclassProps()
    {
        _ = _labels is null ? DataFlowLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var srcs = EffectiveSources;
        var dsts = EffectiveDestinations;
        if (!_layoutReady || !ListsEqual(srcs, _activeSources) || !ListsEqual(dsts, _activeDestinations))
        {
            _layoutReady = false;
            EnsureLayout();
            MarkStageDirty();
        }
        else
        {
            _activeSources = srcs;
            _activeDestinations = dsts;
        }
    }

    internal override void OnOfficialRestart()
    {
        EnsureLayout();
        _flowTime = 0.0;
        _rateScale = 1.0;
        _rateVel = 0.0;
        _dashAngle = 0.0;
        _processedDelta = 0;
        _filteredDelta = 0;
        _updatesDelta = 0;
        _lastProcessedSlot = -1;
        var labels = EffectiveLabels;
        if (IsPoster)
        {
            SetOfficialStep(0, labels.Summary);
        }
        else
        {
            SetOfficialStep(0, labels.Ingest(_sourceRects.Length));
        }
        SetOfficialPhase(0f);
    }

    internal override void OnOfficialTick(double dt)
    {
        EnsureLayout();

        // Hover gently slows flow on a critically damped spring (official Arc motion spec)
        double targetRate = _hoverKind != 0 ? 0.36 : 1.0;
        IllustrationArcDrawing.StepCriticallyDampedSpring(ref _rateScale, ref _rateVel, targetRate, omega: 9.0, dt: dt);

        // EventsPerSecond gently scales pace around default 18/s
        double epsScale = Math.Clamp(0.55 + (_eventsPerSecond / 18.0) * 0.45, 0.55, 2.0);
        double scaledDt = dt * _rateScale * epsScale;
        _flowTime += scaledDt;

        // Determine if any record is currently transforming inside core (accelerates dashed ring!)
        bool coreBusy = false;
        long currentSlot = (long)Math.Floor(_flowTime / RecordInterval);
        for (long k = Math.Max(0, currentSlot - 4); k <= currentSlot; k++)
        {
            double age = _flowTime - k * RecordInterval;
            if (age >= InLegDuration && age < InLegDuration + CoreDuration)
            {
                coreBusy = true;
            }
            if (age >= InLegDuration + CoreDuration * 0.5 && k > _lastProcessedSlot)
            {
                _lastProcessedSlot = k;
                _processedDelta++;
                _updatesDelta++;
                // Count thinned/filtered drops on partial destinations
                for (int d = 0; d < _destRects.Length; d++)
                {
                    if (!DestinationTakesRecord(d, k))
                    {
                        _filteredDelta++;
                    }
                }
            }
        }

        _dashAngle += scaledDt * (coreBusy ? 2.4 : 0.72);

        double cycleT = _flowTime % CycleDuration;
        SetOfficialPhase((float)(cycleT / CycleDuration));
        int step = cycleT < 2.2 ? 0 : cycleT < 4.4 ? 1 : 2;
        if (step != Step)
        {
            var labels = EffectiveLabels;
            string caption = step switch
            {
                0 => labels.Ingest(_sourceRects.Length),
                1 => labels.TransformStep,
                _ => labels.StoreStep,
            };
            SetOfficialStep(step, caption);
        }
    }

    private bool DestinationTakesRecord(int destIdx, long recordIdx)
    {
        if (destIdx < 0 || destIdx >= _activeDestinations.Count) return false;
        double share = Math.Clamp(_activeDestinations[destIdx].Share, 0.0, 1.0);
        if (Destinations is null && destIdx == _destRects.Length - 1)
        {
            // Honor FilterRatio adjustment on default Alerts destination while keeping ~0.34 at default 0.14
            double adjusted = Math.Clamp(share - (_filterRatio - 0.14) * 0.5, 0.15, 1.0);
            share = adjusted;
        }
        if (share >= 0.999) return true;
        if (share <= 0.001) return false;
        // Evenly spaced thinning: e.g. 0.34 receives ~every 3rd record
        int prev = (int)Math.Floor(recordIdx * share);
        int next = (int)Math.Floor((recordIdx + 1) * share);
        return next > prev;
    }

    internal override void OnOfficialHover(Point? scenePoint)
    {
        EnsureLayout();
        if (scenePoint is not { } pt)
        {
            _hoverKind = 0;
            _hoverIndex = -1;
            return;
        }

        for (int i = 0; i < _sourceRects.Length; i++)
        {
            if (_sourceRects[i].Inflate(4f).Contains(pt))
            {
                _hoverKind = 1;
                _hoverIndex = i;
                return;
            }
        }
        if (_coreRect.Inflate(6f).Contains(pt))
        {
            _hoverKind = 2;
            _hoverIndex = 0;
            return;
        }
        for (int i = 0; i < _destRects.Length; i++)
        {
            if (_destRects[i].Inflate(4f).Contains(pt))
            {
                _hoverKind = 3;
                _hoverIndex = i;
                return;
            }
        }

        _hoverKind = 0;
        _hoverIndex = -1;
    }

    internal override bool IsOfficialPointInteractive(Point scenePoint)
    {
        EnsureLayout();
        for (int i = 0; i < _sourceRects.Length; i++)
            if (_sourceRects[i].Inflate(4f).Contains(scenePoint)) return true;
        if (_coreRect.Inflate(6f).Contains(scenePoint)) return true;
        for (int i = 0; i < _destRects.Length; i++)
            if (_destRects[i].Inflate(4f).Contains(scenePoint)) return true;
        return false;
    }

    internal override bool RenderOfficialArcStage(DrawingContext dc, TextEngine? textEngine, Rect box, double scale)
    {
        EnsureLayout();
        var pal = RendererPalette;
        var tokens = ArcThemeManager.PeekTokens();
        Color accent = ResolveAccent(tokens);
        Color fg = pal.ColorOf(IllustrationInk.Foreground);
        Color secondary = pal.ColorOf(IllustrationInk.Secondary);
        Color muted = pal.ColorOf(IllustrationInk.Muted);
        Color line = pal.ColorOf(IllustrationInk.Line);
        Color strongLine = pal.ColorOf(IllustrationInk.StrongLine);
        Color surface = pal.ColorOf(IllustrationInk.Surface);

        // Compute per-node arrival/departure pulses & core ripple from live records
        Span<float> srcPulse = stackalloc float[4];
        Span<float> dstPulse = stackalloc float[4];
        float coreRipple = 0f;
        float coreMorph = 0f;

        bool poster = IsPoster;
        double t = _flowTime;
        long slotEnd = (long)Math.Floor(t / RecordInterval);
        long slotStart = Math.Max(0, slotEnd - 5);

        if (!poster)
        {
            for (long k = slotStart; k <= slotEnd; k++)
            {
                double age = t - k * RecordInterval;
                if (age < 0.0) continue;
                int sIdx = (int)(k % _sourceRects.Length);

                // Departure pulse on source
                if (age < 0.35)
                {
                    float p = 1f - (float)(age / 0.35);
                    if (p > srcPulse[sIdx]) srcPulse[sIdx] = p;
                }

                // Core processing ripple & morph
                if (age >= InLegDuration && age <= InLegDuration + CoreDuration + 0.35)
                {
                    float cAge = (float)((age - InLegDuration) / (CoreDuration + 0.35));
                    if (cAge > coreRipple) coreRipple = cAge;
                    float m = MathF.Sin(Math.Clamp((float)((age - InLegDuration) / CoreDuration), 0f, 1f) * MathF.PI);
                    if (m > coreMorph) coreMorph = m;
                }

                // Arrival pulse on destinations
                double arriveT = InLegDuration + CoreDuration + OutLegDuration;
                if (age >= arriveT - 0.12 && age <= arriveT + 0.32)
                {
                    float p = 1f - MathF.Abs((float)((age - arriveT) / 0.32));
                    for (int d = 0; d < _destRects.Length; d++)
                    {
                        if (DestinationTakesRecord(d, k) && p > dstPulse[d])
                        {
                            dstPulse[d] = Math.Clamp(p, 0f, 1f);
                        }
                    }
                }
            }
        }

        // ---- 1. Curved cubic paths (base + hover highlight) ----
        var baseStroke = IllustrationArcDrawing.GetRoundStroke(1.25f);
        var activeStroke = IllustrationArcDrawing.GetRoundStroke(1.6f);
        var dotStroke = IllustrationArcDrawing.GetPlainStroke(1.8f);

        for (int i = 0; i < _inPaths.Length; i++)
        {
            bool highlighted = _hoverKind == 2 || (_hoverKind == 1 && _hoverIndex == i);
            bool dimmed = _hoverKind != 0 && !highlighted && _hoverKind != 3;
            if (_hoverKind == 3) dimmed = true;
            Color c = highlighted
                ? IllustrationArcDrawing.ScaleAlpha(fg, 0.45f)
                : IllustrationArcDrawing.ScaleAlpha(strongLine, dimmed ? 0.32f : 0.72f);
            dc.StrokePath(_inPaths[i], c, highlighted ? activeStroke : baseStroke);
        }

        for (int i = 0; i < _outPaths.Length; i++)
        {
            bool highlighted = _hoverKind == 2 || (_hoverKind == 3 && _hoverIndex == i) || _hoverKind == 1;
            bool dimmed = _hoverKind == 3 && _hoverIndex != i;
            Color c = (_hoverKind == 3 && _hoverIndex == i) || _hoverKind == 2
                ? IllustrationArcDrawing.ScaleAlpha(accent, 0.55f)
                : IllustrationArcDrawing.ScaleAlpha(strongLine, dimmed ? 0.32f : 0.72f);
            dc.StrokePath(_outPaths[i], c, highlighted && !dimmed && _hoverKind != 0 ? activeStroke : baseStroke);
        }

        // ---- 2. Moving records (hollow raw dots -> solid accent squares) ----
        if (poster)
        {
            // Reduced motion: one raw hollow dot on each incoming path, one solid accent square on each outgoing path
            for (int i = 0; i < _inCurves.Length; i++)
            {
                float u = 0.52f;
                _inCurves[i].DrawSubTrail(dc, u - 0.16f, u, IllustrationArcDrawing.ScaleAlpha(fg, 0.55f), 1.8f);
                var pt = _inCurves[i].SampleByFraction(u);
                dc.FillCircle(pt, 4.4f, surface);
                dc.StrokeCircle(pt, 4.4f, fg, dotStroke);
            }
            for (int i = 0; i < _outCurves.Length; i++)
            {
                float u = 0.48f;
                _outCurves[i].DrawSubTrail(dc, u - 0.16f, u, IllustrationArcDrawing.ScaleAlpha(accent, 0.65f), 1.8f);
                var pt = _outCurves[i].SampleByFraction(u);
                dc.FillRoundRect(new RoundRect(new Rect(pt.X - 4.4f, pt.Y - 4.4f, 8.8f, 8.8f), 2.2f), accent);
            }
        }
        else
        {
            for (long k = slotStart; k <= slotEnd; k++)
            {
                double age = t - k * RecordInterval;
                if (age < 0.0) continue;
                int sIdx = (int)(k % _sourceRects.Length);

                // Leg 1: hollow dot traveling from source into core
                if (age <= InLegDuration)
                {
                    bool dimRec = (_hoverKind == 1 && _hoverIndex != sIdx) || _hoverKind == 3;
                    float alpha = dimRec ? 0.22f : 1f;
                    float rawF = (float)(age / InLegDuration);
                    float u = IllustrationArcDrawing.EaseInOutQuad(rawF);
                    float trailLen = 0.16f * MathF.Sin(Math.Clamp(rawF, 0f, 1f) * MathF.PI);
                    float tailStart = MathF.Max(0f, u - MathF.Max(0.06f, trailLen));
                    _inCurves[sIdx].DrawSubTrail(dc, tailStart, u, IllustrationArcDrawing.ScaleAlpha(fg, 0.58f * alpha), 1.8f);

                    var pt = _inCurves[sIdx].SampleByFraction(u);
                    // Fade slightly at very end as it enters core
                    float dotAlpha = alpha * (rawF > 0.92f ? (1f - rawF) / 0.08f : 1f);
                    if (dotAlpha > 0.02f)
                    {
                        dc.FillCircle(pt, 4.4f, IllustrationArcDrawing.ScaleAlpha(surface, dotAlpha));
                        dc.StrokeCircle(pt, 4.4f, IllustrationArcDrawing.ScaleAlpha(fg, dotAlpha), dotStroke);
                    }
                }
                // Leg 2: solid accent squares fanning out from core to destinations
                else if (age >= InLegDuration + CoreDuration && age <= InLegDuration + CoreDuration + OutLegDuration)
                {
                    float rawF = (float)((age - InLegDuration - CoreDuration) / OutLegDuration);
                    float u = IllustrationArcDrawing.EaseInOutQuad(rawF);
                    bool firstCopy = true;

                    for (int d = 0; d < _outCurves.Length; d++)
                    {
                        if (!DestinationTakesRecord(d, k)) continue;

                        bool dimRec = (_hoverKind == 1 && _hoverIndex != sIdx) || (_hoverKind == 3 && _hoverIndex != d);
                        float splitFade = firstCopy ? 1f : IllustrationArcDrawing.Clamp01(rawF / 0.18f);
                        float endFade = rawF > 0.92f ? (1f - rawF) / 0.08f : 1f;
                        float alpha = (dimRec ? 0.22f : 1f) * splitFade * endFade;
                        firstCopy = false;

                        if (alpha <= 0.02f) continue;

                        float trailLen = 0.17f * MathF.Sin(Math.Clamp(rawF, 0f, 1f) * MathF.PI);
                        float tailStart = MathF.Max(0f, u - MathF.Max(0.07f, trailLen));
                        _outCurves[d].DrawSubTrail(dc, tailStart, u, IllustrationArcDrawing.ScaleAlpha(accent, 0.68f * alpha), 1.85f);

                        var pt = _outCurves[d].SampleByFraction(u);
                        dc.FillRoundRect(
                            new RoundRect(new Rect(pt.X - 4.4f, pt.Y - 4.4f, 8.8f, 8.8f), 2.2f),
                            IllustrationArcDrawing.ScaleAlpha(accent, alpha));
                    }
                }
            }
        }

        // ---- 3. Source cards (left) ----
        for (int i = 0; i < _sourceRects.Length; i++)
        {
            var src = _activeSources[i];
            bool isHov = _hoverKind == 1 && _hoverIndex == i;
            bool dimmed = _hoverKind != 0 && !isHov && _hoverKind != 2;
            float opacity = dimmed ? 0.42f : 1f;
            float pulse = srcPulse[i];

            var mark = src.Mark != IllustrationBrandMark.None
                ? src.Mark
                : (i == 0 ? IllustrationBrandMark.AppWindow : i == 1 ? IllustrationBrandMark.Database : IllustrationBrandMark.Webhook);

            DrawEndpointCard(
                dc, pal, textEngine, _sourceRects[i], src.Name, src.Detail, mark,
                portOnRight: true, isHovered: isHov, pulse: pulse, accent: fg, opacity: opacity);
        }

        // ---- 4. Destination cards (right) ----
        for (int i = 0; i < _destRects.Length; i++)
        {
            var dst = _activeDestinations[i];
            bool isHov = _hoverKind == 3 && _hoverIndex == i;
            bool dimmed = _hoverKind == 3 && !isHov;
            float opacity = dimmed ? 0.42f : 1f;
            float pulse = dstPulse[i];

            var mark = dst.Mark != IllustrationBrandMark.None
                ? dst.Mark
                : (i == 0 ? IllustrationBrandMark.Warehouse : i == 1 ? IllustrationBrandMark.Dashboard : IllustrationBrandMark.Slack);

            DrawEndpointCard(
                dc, pal, textEngine, _destRects[i], dst.Name, dst.Meta, mark,
                portOnRight: false, isHovered: isHov, pulse: pulse, accent: accent, opacity: opacity);
        }

        // ---- 5. Central Processing Core ----
        DrawProcessingCore(dc, pal, textEngine, accent, coreRipple, coreMorph, _hoverKind == 2);

        // ---- 6. Hover Detail Tag (mouse only) ----
        if (_hoverKind == 1 && _hoverIndex >= 0 && _hoverIndex < _sourceRects.Length)
        {
            string? tag = _activeSources[_hoverIndex].HoverDetail;
            if (!string.IsNullOrEmpty(tag))
            {
                IllustrationArcDrawing.DrawHoverTag(
                    dc, pal, textEngine,
                    new Point(_sourceRects[_hoverIndex].Center.X, _sourceRects[_hoverIndex].Y),
                    tag!, LogicalW, above: true);
            }
        }
        else if (_hoverKind == 2)
        {
            string? tag = _core.HoverDetail ?? EffectiveLabels.TransformDetail;
            if (!string.IsNullOrEmpty(tag))
            {
                IllustrationArcDrawing.DrawHoverTag(
                    dc, pal, textEngine,
                    new Point(_coreRect.Center.X, _coreRect.Y),
                    tag!, LogicalW, above: true);
            }
        }
        else if (_hoverKind == 3 && _hoverIndex >= 0 && _hoverIndex < _destRects.Length)
        {
            string? tag = _activeDestinations[_hoverIndex].HoverDetail;
            if (!string.IsNullOrEmpty(tag))
            {
                IllustrationArcDrawing.DrawHoverTag(
                    dc, pal, textEngine,
                    new Point(_destRects[_hoverIndex].Center.X, _destRects[_hoverIndex].Y),
                    tag!, LogicalW, above: true);
            }
        }

        return true;
    }

    private static void DrawEndpointCard(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Rect rect,
        string title,
        string? meta,
        IllustrationBrandMark mark,
        bool portOnRight,
        bool isHovered,
        float pulse,
        Color accent,
        float opacity)
    {
        Color surface = pal.ColorOf(IllustrationInk.Surface);
        Color line = pal.ColorOf(IllustrationInk.Line);
        Color strong = pal.ColorOf(IllustrationInk.StrongLine);
        Color fg = pal.ColorOf(IllustrationInk.Foreground);
        Color muted = pal.ColorOf(IllustrationInk.Muted);
        Color secondary = pal.ColorOf(IllustrationInk.Secondary);

        float borderHighlight = MathF.Max(isHovered ? 1f : 0f, pulse * 0.7f);
        Color baseBorder = IllustrationArcDrawing.BlendColor(line, strong, 0.55f);
        Color borderColor = IllustrationArcDrawing.BlendColor(baseBorder, isHovered ? accent : fg, borderHighlight * 0.65f);
        borderColor = IllustrationArcDrawing.ScaleAlpha(borderColor, opacity);

        var rr = new RoundRect(rect, 15f);
        if (opacity > 0.6f)
        {
            dc.DrawBoxShadow(rr, pal.RestingShadow);
        }
        dc.FillRoundRect(rr, IllustrationArcDrawing.ScaleAlpha(surface, opacity));
        dc.StrokeRoundRect(rr, borderColor, IllustrationArcDrawing.GetPlainStroke(isHovered ? 1.4f : 1f));

        // Left icon (18x18 centered vertically)
        var iconRect = new Rect(rect.X + 16f, rect.Center.Y - 9f, 18f, 18f);
        IllustrationArcDrawing.DrawBrandMark(dc, pal, mark, iconRect, secondary, opacity);

        // Two-line typography
        float textX = rect.X + 44f;
        float maxW = rect.Width - 56f;
        var titleLayout = pal.GetTextSized(textEngine, title, 13.5f, FontWeight.Medium, maxWidth: maxW);
        var metaLayout = !string.IsNullOrEmpty(meta)
            ? pal.GetTextSized(textEngine, meta!, 12f, FontWeight.Normal, maxWidth: maxW)
            : null;

        if (metaLayout is not null && titleLayout is not null)
        {
            float blockH = titleLayout.Height + 2f + metaLayout.Height;
            float ty = rect.Center.Y - blockH * 0.5f;
            IllustrationRendererPalette.DrawTextColor(dc, titleLayout, new Point(textX, ty), IllustrationArcDrawing.ScaleAlpha(fg, opacity));
            IllustrationRendererPalette.DrawTextColor(dc, metaLayout, new Point(textX, ty + titleLayout.Height + 2f), IllustrationArcDrawing.ScaleAlpha(muted, opacity));
        }
        else if (titleLayout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(
                dc, titleLayout, new Point(textX, rect.Center.Y - titleLayout.Height * 0.5f),
                IllustrationArcDrawing.ScaleAlpha(fg, opacity));
        }

        // Port circle on inner edge
        var portCenter = new Point(portOnRight ? rect.Right : rect.X, rect.Center.Y);
        dc.FillCircle(portCenter, 3.6f, IllustrationArcDrawing.ScaleAlpha(surface, opacity));
        Color portStroke = IllustrationArcDrawing.BlendColor(strong, accent, borderHighlight);
        dc.StrokeCircle(portCenter, 3.6f, IllustrationArcDrawing.ScaleAlpha(portStroke, opacity), IllustrationArcDrawing.GetPlainStroke(1.25f));
        if (pulse > 0.1f)
        {
            dc.FillCircle(portCenter, 2.2f, IllustrationArcDrawing.ScaleAlpha(accent, pulse * opacity));
        }
    }

    private void DrawProcessingCore(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Color accent,
        float ripple,
        float morph,
        bool isHovered)
    {
        Color surface = pal.ColorOf(IllustrationInk.Surface);
        Color line = pal.ColorOf(IllustrationInk.Line);
        Color strong = pal.ColorOf(IllustrationInk.StrongLine);
        Color fg = pal.ColorOf(IllustrationInk.Foreground);
        Color muted = pal.ColorOf(IllustrationInk.Muted);
        Color secondary = pal.ColorOf(IllustrationInk.Secondary);

        // Expanding ripple outline when a record finishes transforming
        if (ripple is > 0.01f and < 0.99f)
        {
            float expand = IllustrationArcDrawing.EaseOutCubic(ripple) * 12f;
            float alpha = (1f - ripple) * 0.45f;
            var rippleRect = _coreRect.Inflate(expand);
            dc.StrokeRoundRect(new RoundRect(rippleRect, 18f + expand * 0.6f), IllustrationArcDrawing.ScaleAlpha(accent, alpha), IllustrationArcDrawing.GetPlainStroke(1.3f));
        }

        // Core double-bordered rounded square
        var outerRr = new RoundRect(_coreRect, 18f);
        dc.DrawBoxShadow(outerRr, pal.RestingShadow);
        dc.FillRoundRect(outerRr, surface);
        dc.StrokeRoundRect(
            outerRr,
            isHovered ? accent : IllustrationArcDrawing.BlendColor(strong, accent, morph * 0.4f),
            IllustrationArcDrawing.GetPlainStroke(isHovered ? 1.5f : 1.25f));
        dc.StrokeRoundRect(new RoundRect(_coreRect.Inflate(-3f), 15f), line, IllustrationArcDrawing.GetPlainStroke(1f));

        // Rotating dashed inner ring
        float ringRadius = 21f;
        float dashPhase = (float)(-_dashAngle * ringRadius);
        IllustrationArcDrawing.DrawEllipseOutline(
            dc,
            _coreRect.Center,
            ringRadius,
            ringRadius,
            IllustrationArcDrawing.BlendColor(strong, accent, morph * 0.35f),
            1.25f,
            dashed: true,
            dashLen: 3.4f,
            gapLen: 4.2f,
            phaseOffset: dashPhase);

        // Center morphing mark: hollow ring swelling into solid accent square
        float swell = 1f + morph * 0.24f;
        float r = 5.2f * swell;
        var markStroke = IllustrationArcDrawing.GetPlainStroke(2.2f);
        if (morph > 0.35f)
        {
            float sqMix = IllustrationArcDrawing.Clamp01((morph - 0.35f) / 0.65f);
            float half = r * 0.92f;
            float corner = IllustrationArcDrawing.Lerp(half, 2.2f, sqMix);
            var rr = new RoundRect(new Rect(_coreRect.Center.X - half, _coreRect.Center.Y - half, half * 2f, half * 2f), corner);
            dc.FillRoundRect(rr, IllustrationArcDrawing.ScaleAlpha(accent, sqMix));
            dc.StrokeRoundRect(rr, IllustrationArcDrawing.BlendColor(secondary, accent, sqMix), markStroke);
        }
        else
        {
            dc.FillCircle(_coreRect.Center, r, surface);
            dc.StrokeCircle(_coreRect.Center, r, secondary, markStroke);
        }

        // Labels below core: "Transform" + live "12,483 processed"
        var labels = EffectiveLabels;
        string coreTitle = !string.IsNullOrEmpty(_core.Label) ? _core.Label : labels.Transform;
        var titleLayout = pal.GetTextSized(textEngine, coreTitle, 14f, FontWeight.SemiBold);
        if (titleLayout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(
                dc,
                titleLayout,
                new Point(_coreRect.Center.X - titleLayout.Width * 0.5f, _coreRect.Bottom + 14f),
                fg);
        }

        string countWord = !string.IsNullOrEmpty(_core.CountLabel) ? _core.CountLabel : labels.ProcessedWord;
        long countVal = ProcessedCount;
        if (countVal != _cachedCountValue || !string.Equals(countWord, _cachedCountWord, StringComparison.Ordinal))
        {
            _cachedCountValue = countVal;
            _cachedCountWord = countWord;
            _cachedCountText = string.Create(CultureInfo.InvariantCulture, $"{countVal:N0} {countWord}");
        }
        var countLayout = pal.GetTextSized(textEngine, _cachedCountText, 12.5f, FontWeight.Normal, tabular: true);
        if (countLayout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(
                dc,
                countLayout,
                new Point(_coreRect.Center.X - countLayout.Width * 0.5f, _coreRect.Bottom + 35f),
                muted);
        }
    }
}
