using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>One day of 24 hourly activity buckets rendered by <see cref="ActivityTerrain"/>.</summary>
public sealed record ActivityDaySeries(string Day, IReadOnlyList<double> Hours);

/// <summary>Metric dataset selectable inside <see cref="ActivityTerrain"/>.</summary>
public sealed record ActivityTerrainMetric(
    string Id,
    string Label,
    string Unit,
    IReadOnlyList<ActivityDaySeries> Days,
    ActivityTerrainTone Tone = ActivityTerrainTone.Accent,
    bool HigherIsBetter = true,
    double[]? PreviousValues = null);

/// <summary>
/// Interactive 7×24 hourly 3D activity terrain matching official <c>uiarc.dev/components/blocks/activity-terrain</c>:
/// pinhole perspective projection, 168 per-bar OKLab color and height springs with diagonal metric/intro waves,
/// drag-to-orbit with inertia &amp; pitch rubber-banding, Ctrl/⌘+wheel zoom, click-to-fly focus, smooth perspective ↔
/// top-view flattening, crosshair bands + guide lines + X-ray dashed top outline + inverted axis pills,
/// spring-following hover detail card with 24-hour mini histogram, and synced weekly summary stats.
/// </summary>
public sealed partial class ActivityTerrain : Component
{
    private static readonly string[] s_dayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
    private static readonly string[] s_dayAbbrs = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
    private static readonly string[] s_hourLong = ["00:00", "03:00", "06:00", "09:00", "12:00", "15:00", "18:00", "21:00"];
    private static readonly string[] s_hourShort = ["00", "03", "06", "09", "12", "15", "18", "21"];
    private static readonly string[] s_pillLong = Enumerable.Range(0, 24).Select(h => $"{h:00}:00").ToArray();
    private static readonly string[] s_pillShort = Enumerable.Range(0, 24).Select(h => $"{h:00}").ToArray();

    private static readonly int[] s_faceMinusX = [0, 3, 7, 4];
    private static readonly int[] s_facePlusX = [1, 2, 6, 5];
    private static readonly int[] s_faceMinusZ = [0, 1, 5, 4];
    private static readonly int[] s_facePlusZ = [3, 2, 6, 7];
    private static readonly int[] s_faceTop = [4, 5, 6, 7];

    private const byte MaskMinusX = 1;
    private const byte MaskPlusX = 2;
    private const byte MaskMinusZ = 4;
    private const byte MaskPlusZ = 8;
    private const byte MaskTop = 16;

    private static readonly SegmentedOption[] s_viewOptions =
    [
        new("perspective", "Perspective"),
        new("top", "Top view"),
    ];

    private static readonly string[] s_hourRanges = BuildHourRanges();
    private static readonly string[] s_shareOfDay = BuildShareOfDay();

    private static string[] BuildHourRanges()
    {
        var arr = new string[24];
        for (int h = 0; h < 24; h++) arr[h] = $"{h:00}:00 to {(h + 1):00}:00";
        return arr;
    }

    private static string[] BuildShareOfDay()
    {
        var arr = new string[7];
        for (int d = 0; d < 7; d++) arr[d] = $"Share of {s_dayAbbrs[d]}";
        return arr;
    }

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _viewMode = new("perspective");
    private State<string>? _metricId;
    private readonly State<int> _focusedPeakIndex = new(-1);
    private readonly State<bool> _showReset = new(false);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private ShowpieceCanvasText _text = null!;
    private ShowpieceOrbitCamera _camera = null!;
    private ActivityTerrainSummaryData _summary = null!;

    private ShowpieceSpringChannel[] _height = null!;
    private ShowpieceSpringChannel[] _colorL = null!;
    private ShowpieceSpringChannel[] _colorA = null!;
    private ShowpieceSpringChannel[] _colorB = null!;
    private ShowpieceSpringChannel[] _lift = null!;
    private ShowpieceSpringChannel[] _dim = null!;
    private double[] _delay = null!;
    private double[] _pendingHeight = null!;
    private ActivityTerrainOklab[] _pendingColor = null!;
    private SpringSpec _pendingSpring = ActivityTerrainMath.BarSpring;

    private ShowpieceSpringChannel _fitScale = new(1, 1e-4, 1e-3);
    private ShowpieceSpringChannel _fitX = new(0, 0.01, 0.05);
    private ShowpieceSpringChannel _fitY = new(0, 0.01, 0.05);
    private bool _fitKnown;
    private ShowpieceSize _fitSize;

    // Hover card spring position (CardFollow k=138, c=20.6)
    private ShowpieceSpringChannel _cardX = new(0, 0.1, 0.5);
    private ShowpieceSpringChannel _cardY = new(0, 0.1, 0.5);
    private ShowpieceSpringChannel _cardAlpha = new(0, 0.005, 0.02);
    private bool _cardPlaced;
    private ActivityTerrainCell? _cardCell;
    private int _cardFmtIndex = -1;
    private int _cardFmtDataVersion = -1;
    private string _cardFmtVal = "";
    private string _cardFmtPrev = "";
    private string _cardFmtDelta = "";
    private string _cardFmtShare = "";
    private double _cardFmtDeltaVal;
    private double _cardFmtDayMax = 1;

    // Projected scene buffers
    private ShowpiecePoint[] _corners = null!;
    private byte[] _mask = null!;
    private bool[] _visible = null!;
    private int[] _order = null!;
    private double[] _orderKeys = null!;
    private ShowpiecePoint[] _floor = null!;
    private double _sortX = double.NaN;
    private double _sortZ = double.NaN;
    private Color _cachedThemeSurface;
    private Color _cachedThemeSurfaceMuted;
    private Color _cachedFloorColor;
    private ActivityTerrainOklab _cachedDimTarget;
    private bool _themeCacheValid;

    // Retained terrain scene DisplayList (replayed in O(1) while only the hover card glides)
    private DisplayList? _terrainCache;
    private int _sceneVersion;
    private int _terrainCacheSceneVer = -1;
    private float _terrainCacheW, _terrainCacheH;
    private Color _terrainCacheSurface, _terrainCacheAccent;
    private bool _anyBarMoving;
    private Color[] _barTopColor = null!;
    private Color[] _barLeftColor = null!;
    private Color[] _barRightColor = null!;
    private bool _barColorsDirty = true;
    private bool _barSideColorsValid;

    // Per-bar cached owned VectorPaths while camera is stationary (avoids ~500 VectorPath allocs/frame during hover!)
    private VectorPath?[] _barSideXPaths = null!;
    private VectorPath?[] _barSideZPaths = null!;
    private VectorPath?[] _barTopPaths = null!;
    private double[] _barCachedHeight = null!;
    private double[] _barCachedLift = null!;
    private byte[] _barCachedMask = null!;
    private int[] _barPathGen = null!;
    private int _barPathsValidGen;
    private (double Yaw, double Pitch, double Dist, double Tx, double Ty, double Tz, double FitScale, double FitX, double FitY, float W, float H) _barPathsViewKey;
    private PathBuilder _ownedQuadPb = null!;
    private bool _runtimeInitialized;

    private void EnsureRuntime()
    {
        if (_runtimeInitialized) return;
        _runtimeInitialized = true;
        _text = new ShowpieceCanvasText();
        _summary = new ActivityTerrainSummaryData();
        _height = new ShowpieceSpringChannel[ActivityTerrainMath.Cells];
        _colorL = new ShowpieceSpringChannel[ActivityTerrainMath.Cells];
        _colorA = new ShowpieceSpringChannel[ActivityTerrainMath.Cells];
        _colorB = new ShowpieceSpringChannel[ActivityTerrainMath.Cells];
        _lift = new ShowpieceSpringChannel[ActivityTerrainMath.Cells];
        _dim = new ShowpieceSpringChannel[ActivityTerrainMath.Cells];
        _delay = new double[ActivityTerrainMath.Cells];
        _pendingHeight = new double[ActivityTerrainMath.Cells];
        _pendingColor = new ActivityTerrainOklab[ActivityTerrainMath.Cells];
        _corners = new ShowpiecePoint[ActivityTerrainMath.Cells * 8];
        _mask = new byte[ActivityTerrainMath.Cells];
        _visible = new bool[ActivityTerrainMath.Cells];
        _order = new int[ActivityTerrainMath.Cells];
        _orderKeys = new double[ActivityTerrainMath.Cells];
        _floor = new ShowpiecePoint[4];
        _barTopColor = new Color[ActivityTerrainMath.Cells];
        _barLeftColor = new Color[ActivityTerrainMath.Cells];
        _barRightColor = new Color[ActivityTerrainMath.Cells];
        _barSideXPaths = new VectorPath?[ActivityTerrainMath.Cells];
        _barSideZPaths = new VectorPath?[ActivityTerrainMath.Cells];
        _barTopPaths = new VectorPath?[ActivityTerrainMath.Cells];
        _barCachedHeight = new double[ActivityTerrainMath.Cells];
        _barCachedLift = new double[ActivityTerrainMath.Cells];
        _barCachedMask = new byte[ActivityTerrainMath.Cells];
        _barPathGen = new int[ActivityTerrainMath.Cells];
        _ownedQuadPb = new PathBuilder();

        for (int i = 0; i < ActivityTerrainMath.Cells; i++)
        {
            _height[i] = new ShowpieceSpringChannel(0, 1e-4, 1e-3);
            _colorL[i] = new ShowpieceSpringChannel(0, 1e-4, 1e-3);
            _colorA[i] = new ShowpieceSpringChannel(0, 1e-4, 1e-3);
            _colorB[i] = new ShowpieceSpringChannel(0, 1e-4, 1e-3);
            _lift[i] = new ShowpieceSpringChannel(0, 1e-4, 1e-3);
            _dim[i] = new ShowpieceSpringChannel(0, 1e-3, 1e-2);
            _order[i] = i;
        }

        _camera = new ShowpieceOrbitCamera
        {
            PitchMin = ActivityTerrainMath.Radians(ActivityTerrainMath.PitchMinDegrees),
            PitchMax = ActivityTerrainMath.Radians(ActivityTerrainMath.PitchMaxDegrees),
            ZoomMin = ActivityTerrainMath.ZoomMin,
            ZoomMax = ActivityTerrainMath.ZoomMax,
            HasPitchInertia = true,
            RestPose = ActivityTerrainMath.RestPose(ActivityTerrainViewMode.Perspective, false),
        };
        _camera.JumpTo(_camera.RestPose);
    }

    // Interaction state
    private bool _dataInitialized;
    private string _loadedDataKey = "";
    private ActivityTerrainTone _activeTone = ActivityTerrainTone.Accent;
    private bool _activeHigherIsBetter = true;
    private string _activeUnit = "visits";
    private string _activeMetricLabel = "Visits";
    private ActivityTerrainCell? _highlighted;
    private ActivityTerrainCell? _focused;
    private bool _dragging;
    private bool _dragMoved;
    private Point _pointerDownPos;
    private Point _lastPointer;
    private double _velX;
    private double _velY;
    private DateTime _lastMoveUtc;
    private Rect _lastBounds;
    private bool _narrow;
    private int _dataVersion;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private bool _readyFired;
    private bool _introPending;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal int HoveredDay => _highlighted?.Day ?? -1;
    internal int HoveredHour => _highlighted?.Hour ?? -1;

    public string Title { get; set; } = "Weekly rhythm";
    public string Subtitle { get; set; } = "Hourly visits, builds and incidents for Mar 2 to 8, 2026, server time.";
    public IReadOnlyList<ActivityDaySeries>? Days { get; set; }
    public IReadOnlyList<ActivityTerrainMetric> Metrics { get; set; } = DefaultMetrics;
    public string? InitialMetricId { get; set; }
    public string InitialViewMode { get; set; } = "perspective";
    public bool PlayIntro { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<ActivityTerrain>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveViewMode => _viewMode.Peek();
    public string ActiveMetricId => _metricId?.Peek() ?? "";
    public double ActiveOrbitDeg => _runtimeInitialized ? _camera.Yaw * 180.0 / Math.PI : (ActivityTerrainMath.RestPose(ActivityTerrainViewMode.Perspective, false).Yaw ?? 0.0) * 180.0 / Math.PI;
    public int ActiveDayIndex => _focused?.Day ?? _highlighted?.Day ?? 2;
    public int ActiveHourIndex => _focused?.Hour ?? _highlighted?.Hour ?? 14;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;
    private ActivityTerrainViewMode CurrentMode => IsTopMode(_viewMode.Peek()) ? ActivityTerrainViewMode.Top : ActivityTerrainViewMode.Perspective;

    public ActivityTerrain()
    {
    }

    private static bool IsTopMode(string? mode) =>
        string.Equals(mode, "top", StringComparison.OrdinalIgnoreCase)
        || string.Equals(mode, "heatmap", StringComparison.OrdinalIgnoreCase);

    /// <summary>Smoothly springs the 3D terrain camera azimuth to <paramref name="degrees"/>.</summary>
    public void SetOrbit(double degrees)
    {
        EnsureRuntime();
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.AnimateTo(new ShowpieceOrbitPose { Yaw = ActivityTerrainMath.Radians(degrees) }, ShowpieceSprings.OrbitStep, shortestYaw: false);
        SyncResetButton();
        StartOrInvalidate();
    }

    /// <summary>Switches between <c>"perspective"</c> (or <c>"3d"</c>) and <c>"top"</c> (or <c>"heatmap"</c>).</summary>
    public void SetViewMode(string mode)
    {
        EnsureRuntime();
        bool top = IsTopMode(mode);
        string norm = top ? "top" : "perspective";
        if (string.Equals(_viewMode.Peek(), norm, StringComparison.Ordinal)) return;

        _viewMode.Value = norm;
        var vm = top ? ActivityTerrainViewMode.Top : ActivityTerrainViewMode.Perspective;
        var rest = ActivityTerrainMath.RestPose(vm, _narrow);
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.RestPose = rest;
        var pose = new ShowpieceOrbitPose { Yaw = rest.Yaw, Pitch = rest.Pitch, Distance = rest.Distance };

        if (Animates)
        {
            _camera.AnimateTo(pose, ShowpieceSprings.OrbitTopView);
            _pendingSpring = ActivityTerrainMath.BarSpring;
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                double targetH = top ? ActivityTerrainMath.FlatHeight : ActivityTerrainMath.BarHeight(_summary.Values[i], _summary.Max);
                if (_delay[i] > 0) _pendingHeight[i] = targetH;
                else _height[i].SpringTo(targetH, ActivityTerrainMath.BarSpring);
            }
            _anyBarMoving = true;
            _sceneVersion++;
            EnsureAnimationLoop();
        }
        else
        {
            _camera.JumpTo(pose);
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                double targetH = top ? ActivityTerrainMath.FlatHeight : ActivityTerrainMath.BarHeight(_summary.Values[i], _summary.Max);
                _pendingHeight[i] = targetH;
                if (_delay[i] <= 0) _height[i].Jump(targetH);
            }
            _fitKnown = false;
            _sceneVersion++;
            InvalidateSurface();
        }

        SyncResetButton();
        _announcement.Value = top ? "Switched to top view heat map." : "Switched to 3D perspective terrain.";
    }

    /// <summary>Switches the active metric and triggers the diagonal wave bar morph.</summary>
    public void SetMetric(string metricId)
    {
        EnsureRuntime();
        if (string.IsNullOrEmpty(metricId) || string.Equals(ActiveMetricId, metricId, StringComparison.Ordinal)) return;
        if (_metricId is null) _metricId = new(metricId);
        else _metricId.Value = metricId;
        LoadActiveMetric(animate: true, intro: false);
        _announcement.Value = $"Showing {_activeMetricLabel}.";
    }

    /// <summary>Replaces the active dataset dynamically (live updates demo) with wave morphing.</summary>
    public void RefreshData()
    {
        EnsureRuntime();
        _dataVersion++;
        LoadActiveMetric(animate: true, intro: false);
    }

    /// <summary>Replays the official camera swoop-in &amp; diagonal bar rise intro.</summary>
    public void ReplayIntro()
    {
        EnsureRuntime();
        _introPending = false;
        LoadActiveMetric(animate: true, intro: true);
    }

    /// <summary>Flies the camera to the specified cell (day 0..6, hour 0..23).</summary>
    public void SelectCell(int day, int hour, bool flyTo = true)
    {
        EnsureRuntime();
        var cell = new ActivityTerrainCell(Math.Clamp(day, 0, 6), Math.Clamp(hour, 0, 23));
        if (_focused == cell && flyTo)
        {
            ShowWeek();
            return;
        }

        _focused = cell;
        _highlighted = cell;
        SyncFocusedPeak();
        RetargetHighlight();

        if (flyTo)
        {
            _camera.MotionLevel = EffectiveMotionLevel;
            double h = CurrentMode == ActivityTerrainViewMode.Top
                ? ActivityTerrainMath.FlatHeight
                : ActivityTerrainMath.BarHeight(_summary.Values[cell.Index], _summary.Max);
            _camera.AnimateTo(new ShowpieceOrbitPose
            {
                Target = new ShowpieceVec3(ActivityTerrainMath.CellX(cell.Hour), h * 0.5, ActivityTerrainMath.CellZ(cell.Day)),
                Zoom = Math.Max(_camera.TargetZoom, ActivityTerrainMath.FlyZoom),
            }, ShowpieceSprings.OrbitFlyIn);
            SyncResetButton();
            StartOrInvalidate();
        }
    }

    /// <summary>Returns from a focused bar back to the whole week (keeping yaw/pitch).</summary>
    public void ShowWeek()
    {
        EnsureRuntime();
        _focused = null;
        SyncFocusedPeak();
        RetargetHighlight();
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.AnimateTo(new ShowpieceOrbitPose
        {
            Target = ActivityTerrainMath.RestTarget,
            Zoom = 1,
        }, ShowpieceSprings.OrbitExit);
        SyncResetButton();
        StartOrInvalidate();
    }

    /// <summary>Resets yaw, pitch, zoom, and target to the rest pose of the current view mode.</summary>
    public void ResetView()
    {
        EnsureRuntime();
        _focused = null;
        _highlighted = null;
        SyncFocusedPeak();
        RetargetHighlight();
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.Reset(ShowpieceSprings.OrbitReset);
        SyncResetButton();
        StartOrInvalidate();
        _announcement.Value = "Camera reset to default view.";
    }

    protected override void OnMount()
    {
        base.OnMount();
        EnsureRuntime();
        if (IsTopMode(InitialViewMode))
        {
            _viewMode.Value = "top";
            var rest = ActivityTerrainMath.RestPose(ActivityTerrainViewMode.Top, CompactLayout);
            _camera.RestPose = rest;
            _camera.JumpTo(rest);
        }
        else if (CompactLayout)
        {
            _narrow = true;
            var rest = ActivityTerrainMath.RestPose(ActivityTerrainViewMode.Perspective, true);
            _camera.RestPose = rest;
            _camera.JumpTo(rest);
        }

        if (!_dataInitialized)
        {
            _introPending = PlayIntro;
            LoadActiveMetric(animate: _introPending, intro: _introPending);
            _introPending = false;
        }

        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void SyncResetButton()
    {
        bool needReset = !_camera.IsAtRest || _focused is not null;
        if (_showReset.Peek() != needReset) _showReset.Value = needReset;
    }

    private void SyncFocusedPeak()
    {
        int peakIdx = -1;
        if (_focused is { } f)
        {
            var peaks = _summary.Peaks;
            for (int p = 0; p < peaks.Length; p++)
            {
                if (peaks[p].Day == f.Day && peaks[p].Hour == f.Hour)
                {
                    peakIdx = p;
                    break;
                }
            }
        }
        if (_focusedPeakIndex.Peek() != peakIdx) _focusedPeakIndex.Value = peakIdx;
    }

    private void StartOrInvalidate()
    {
        if (Animates && HasPendingMotion()) EnsureAnimationLoop();
        else
        {
            // No frame loop runs here, so place and show (or hide) the hover card directly.
            if (!Animates) AdvanceCard(0);
            InvalidateSurface();
        }
    }

    private bool HasPendingMotion()
    {
        if (_camera.IsMoving || _fitScale.IsMoving || _fitX.IsMoving || _fitY.IsMoving
            || _cardX.IsMoving || _cardY.IsMoving || _cardAlpha.IsMoving || _anyBarMoving)
            return true;
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null)
        {
            InvalidateSurface();
            return;
        }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        const double dt = 1.0 / 60.0;
        _camera.MotionLevel = EffectiveMotionLevel;

        bool camMoving = _camera.Advance(dt);
        bool barsMoving = AdvanceBars(dt);
        bool fitMoving = AdvanceFit(dt);
        bool cardMoving = AdvanceCard(dt);
        if (camMoving || barsMoving || fitMoving) _sceneVersion++;

        SyncResetButton();
        InvalidateSurface();
        if (camMoving || barsMoving || fitMoving || cardMoving) EnsureAnimationLoop();
    }

    private bool AdvanceBars(double dt)
    {
        if (!_anyBarMoving) return false;
        bool moving = false;
        bool colorChanged = false;
        for (int i = 0; i < ActivityTerrainMath.Cells; i++)
        {
            double step = dt;
            if (_delay[i] > 0)
            {
                _delay[i] -= dt;
                if (_delay[i] > 0)
                {
                    moving = true;
                }
                else
                {
                    step = -_delay[i];
                    StartBar(i);
                }
            }
            if (_height[i].IsMoving) moving |= _height[i].Step(step);
            if (_colorL[i].IsMoving) { moving |= _colorL[i].Step(step); colorChanged = true; }
            if (_colorA[i].IsMoving) { moving |= _colorA[i].Step(step); colorChanged = true; }
            if (_colorB[i].IsMoving) { moving |= _colorB[i].Step(step); colorChanged = true; }
            if (_lift[i].IsMoving) moving |= _lift[i].Step(dt);
            if (_dim[i].IsMoving) { moving |= _dim[i].Step(dt); colorChanged = true; }
        }
        if (colorChanged) _barColorsDirty = true;
        _anyBarMoving = moving;
        return moving;
    }

    private void StartBar(int i)
    {
        _delay[i] = 0;
        _height[i].SpringTo(_pendingHeight[i], _pendingSpring);
        var c = _pendingColor[i];
        _colorL[i].SpringTo(c.L, _pendingSpring);
        _colorA[i].SpringTo(c.A, _pendingSpring);
        _colorB[i].SpringTo(c.B, _pendingSpring);
    }

    private bool AdvanceFit(double dt)
    {
        if (_lastBounds.Width <= 1 || _lastBounds.Height <= 1) return false;
        var size = new ShowpieceSize(_lastBounds.Width, _lastBounds.Height);
        var target = ActivityTerrainMath.Fit(size, _camera.Pitch, _narrow, CurrentMode);
        if (!_fitKnown || size != _fitSize || !Animates)
        {
            JumpFit(target, size);
            return false;
        }
        _fitScale.SpringTo(target.Scale, ActivityTerrainMath.FitSpring);
        _fitX.SpringTo(target.Offset.X, ActivityTerrainMath.FitSpring);
        _fitY.SpringTo(target.Offset.Y, ActivityTerrainMath.FitSpring);
        bool moving = _fitScale.Step(dt);
        moving |= _fitX.Step(dt);
        moving |= _fitY.Step(dt);
        return moving;
    }

    private void JumpFit(in ActivityTerrainFit fit, ShowpieceSize size)
    {
        _fitScale.Jump(fit.Scale);
        _fitX.Jump(fit.Offset.X);
        _fitY.Jump(fit.Offset.Y);
        _fitKnown = true;
        _fitSize = size;
    }

    private bool AdvanceCard(double dt)
    {
        var active = _highlighted;
        if (active is { IsValid: true } cell && _lastBounds.Width > 1 && _lastBounds.Height > 1)
        {
            _cardCell = cell;
            var view = CurrentView(new ShowpieceSize(_lastBounds.Width, _lastBounds.Height));
            var top = new ShowpieceVec3(ActivityTerrainMath.CellX(cell.Hour), _lift[cell.Index].Value + Math.Max(0, _height[cell.Index].Value), ActivityTerrainMath.CellZ(cell.Day));
            if (view.Project(top, out var anchor, out _))
            {
                const double cardW = 208;
                const double cardH = 158;
                double tx = anchor.X + 14;
                if (tx + cardW > _lastBounds.Width - 10) tx = anchor.X - cardW - 14;
                tx = Math.Clamp(tx, 10, Math.Max(10, _lastBounds.Width - cardW - 10));
                double ty = Math.Clamp(anchor.Y - cardH * 0.45, 10, Math.Max(10, _lastBounds.Height - cardH - 10));

                if (!_cardPlaced || !Animates)
                {
                    _cardX.Jump(tx);
                    _cardY.Jump(ty);
                    _cardPlaced = true;
                }
                else
                {
                    _cardX.SpringTo(tx, ShowpieceSprings.CardFollow);
                    _cardY.SpringTo(ty, ShowpieceSprings.CardFollow);
                }
            }
            if (Animates) _cardAlpha.SpringTo(1, ShowpieceSprings.CardFollow);
            else _cardAlpha.Jump(1);
        }
        else
        {
            if (Animates) _cardAlpha.SpringTo(0, ShowpieceSprings.CardFollow);
            else _cardAlpha.Jump(0);
            if (_cardAlpha.Value <= 0.01)
            {
                _cardPlaced = false;
                _cardCell = null;
            }
        }

        bool moving = _cardX.Step(dt);
        moving |= _cardY.Step(dt);
        moving |= _cardAlpha.Step(dt);
        return moving;
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private (IReadOnlyList<ActivityDaySeries> Days, ActivityTerrainMetric? Metric) ResolveActiveData()
    {
        if (Days is { Count: > 0 } customDays)
        {
            return (customDays, null);
        }
        var metrics = Metrics is { Count: > 0 } ? Metrics : DefaultMetrics;
        // Build can resolve the initial metric before OnMount. Seed the state without publishing a change.
        _metricId ??= new(string.IsNullOrEmpty(InitialMetricId) ? metrics[0].Id : InitialMetricId);
        string activeId = _metricId.Peek();
        var metric = metrics.FirstOrDefault(m => string.Equals(m.Id, activeId, StringComparison.OrdinalIgnoreCase)) ?? metrics[0];
        return (metric.Days, metric);
    }

    private void LoadActiveMetric(bool animate, bool intro)
    {
        var (days, metric) = ResolveActiveData();
        _activeTone = metric?.Tone ?? ActivityTerrainTone.Accent;
        _activeHigherIsBetter = metric?.HigherIsBetter ?? true;
        _activeUnit = metric?.Unit ?? "events";
        _activeMetricLabel = metric?.Label ?? "Activity";
        _summary.Compute(days, metric?.PreviousValues);
        _cardFmtIndex = -1;
        _dataInitialized = true;
        _loadedDataKey = $"{metric?.Id ?? "custom"}:{_dataVersion}:{Days?.Count ?? 0}";

        var tokens = ArcThemeManager.PeekTokens();
        var low = ActivityTerrainMath.LowColor(tokens);
        var high = ActivityTerrainOklab.FromColor(ActivityTerrainMath.ToneColor(tokens, _activeTone));
        bool top = CurrentMode == ActivityTerrainViewMode.Top;

        if (intro && Animates)
        {
            var rest = ActivityTerrainMath.RestPose(CurrentMode, _narrow);
            _camera.MotionLevel = EffectiveMotionLevel;
            _camera.RestPose = rest;
            _camera.JumpTo(new ShowpieceOrbitPose
            {
                Yaw = (rest.Yaw ?? 0) + ActivityTerrainMath.Radians(ActivityTerrainMath.IntroYawOffsetDegrees),
                Pitch = ActivityTerrainMath.Radians(ActivityTerrainMath.IntroPitchDegrees),
                Zoom = ActivityTerrainMath.IntroZoom,
                Distance = rest.Distance,
                Target = rest.Target,
            });
            _camera.AnimateTo(rest, ActivityTerrainMath.IntroCameraSpring);
            _fitKnown = false;

            _pendingSpring = ActivityTerrainMath.IntroBarSpring;
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                var c = ActivityTerrainCell.FromIndex(i);
                double t = _summary.Max > 0 ? Math.Clamp(_summary.Values[i] / _summary.Max, 0, 1) : 0;
                _height[i].Jump(0);
                _colorL[i].Jump(low.L);
                _colorA[i].Jump(low.A);
                _colorB[i].Jump(low.B);
                _pendingHeight[i] = top ? ActivityTerrainMath.FlatHeight : ActivityTerrainMath.BarHeight(_summary.Values[i], _summary.Max);
                _pendingColor[i] = low.Mix(high, t);
                _delay[i] = ActivityTerrainMath.IntroDelay(c.Day, c.Hour);
            }
            _anyBarMoving = true;
            _barColorsDirty = true;
            _sceneVersion++;
            EnsureAnimationLoop();
            return;
        }

        if (animate && Animates)
        {
            _pendingSpring = ActivityTerrainMath.BarSpring;
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                var c = ActivityTerrainCell.FromIndex(i);
                double t = _summary.Max > 0 ? Math.Clamp(_summary.Values[i] / _summary.Max, 0, 1) : 0;
                _pendingHeight[i] = top ? ActivityTerrainMath.FlatHeight : ActivityTerrainMath.BarHeight(_summary.Values[i], _summary.Max);
                _pendingColor[i] = low.Mix(high, t);
                double delay = ActivityTerrainMath.MetricDelay(c.Day, c.Hour);
                if (delay <= 0) StartBar(i);
                else _delay[i] = delay;
            }
            _anyBarMoving = true;
            _barColorsDirty = true;
            _sceneVersion++;
            EnsureAnimationLoop();
            return;
        }

        for (int i = 0; i < ActivityTerrainMath.Cells; i++)
        {
            double t = _summary.Max > 0 ? Math.Clamp(_summary.Values[i] / _summary.Max, 0, 1) : 0;
            double h = top ? ActivityTerrainMath.FlatHeight : ActivityTerrainMath.BarHeight(_summary.Values[i], _summary.Max);
            var col = low.Mix(high, t);
            _delay[i] = 0;
            _height[i].Jump(h);
            _colorL[i].Jump(col.L);
            _colorA[i].Jump(col.A);
            _colorB[i].Jump(col.B);
        }
        _anyBarMoving = false;
        _barColorsDirty = true;
        _sceneVersion++;
        InvalidateSurface();
    }

    private void RetargetHighlight()
    {
        for (int i = 0; i < ActivityTerrainMath.Cells; i++)
        {
            var c = ActivityTerrainCell.FromIndex(i);
            bool lifted = c == _highlighted || c == _focused;
            bool dimmed = _highlighted is { } h && c.Day != h.Day && c.Hour != h.Hour;
            double lift = lifted ? ActivityTerrainMath.Lift : 0;
            double dim = dimmed ? 1 : 0;
            if (Animates)
            {
                _lift[i].SpringTo(lift, ActivityTerrainMath.LiftSpring);
                _dim[i].SpringTo(dim, ActivityTerrainMath.DimSpring);
            }
            else
            {
                _lift[i].Jump(lift);
                _dim[i].Jump(dim);
            }
        }
        _anyBarMoving = Animates;
        _barColorsDirty = true;
        _sceneVersion++;
        StartOrInvalidate();
    }

    private ShowpieceOrbitView CurrentView(ShowpieceSize size)
    {
        if (!_fitKnown || size != _fitSize || _frameSchedule is null)
        {
            JumpFit(ActivityTerrainMath.Fit(size, _camera.Pitch, _narrow, CurrentMode), size);
        }
        var center = new ShowpiecePoint(size.Width * 0.5 + _fitX.Value, size.Height * 0.5 + _fitY.Value);
        return _camera.GetView(center, _fitScale.Value * _camera.Distance);
    }

    // ---- Scene projection & Painter's rendering ----

    private void BuildScene(in ShowpieceOrbitView view, ShowpieceSize size, bool axisAlignedTop)
    {
        var cam = ActivityTerrainMath.CameraPosition(view.Yaw, view.Pitch, view.Distance, view.Target);
        if (!axisAlignedTop && (cam.X != _sortX || cam.Z != _sortZ))
        {
            _sortX = cam.X;
            _sortZ = cam.Z;
            for (int k = 0; k < ActivityTerrainMath.Cells; k++)
            {
                int i = _order[k];
                var cell = ActivityTerrainCell.FromIndex(i);
                double dx = ActivityTerrainMath.CellX(cell.Hour) - cam.X;
                double dz = ActivityTerrainMath.CellZ(cell.Day) - cam.Z;
                _orderKeys[k] = -(dx * dx + dz * dz) + i * 1e-9;
            }
            Array.Sort(_orderKeys, _order);
        }

        const double half = ActivityTerrainMath.BarSize * 0.5;
        if (axisAlignedTop)
        {
            // Fast 2D heat map projection: only project the 4 top corners per bar (50% fewer projections!)
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                var cell = ActivityTerrainCell.FromIndex(i);
                double cx = ActivityTerrainMath.CellX(cell.Hour);
                double cz = ActivityTerrainMath.CellZ(cell.Day);
                double x0 = cx - half, x1 = cx + half, z0 = cz - half, z1 = cz + half;
                double y1 = _lift[i].Value + Math.Max(0, _height[i].Value);
                int b = i * 8;
                bool ok = view.Project(new ShowpieceVec3(x0, y1, z0), out _corners[b + 4], out _)
                        & view.Project(new ShowpieceVec3(x1, y1, z0), out _corners[b + 5], out _)
                        & view.Project(new ShowpieceVec3(x1, y1, z1), out _corners[b + 6], out _)
                        & view.Project(new ShowpieceVec3(x0, y1, z1), out _corners[b + 7], out _);
                if (!ok)
                {
                    _visible[i] = false;
                    continue;
                }
                double minX = Math.Min(Math.Min(_corners[b + 4].X, _corners[b + 5].X), Math.Min(_corners[b + 6].X, _corners[b + 7].X));
                double maxX = Math.Max(Math.Max(_corners[b + 4].X, _corners[b + 5].X), Math.Max(_corners[b + 6].X, _corners[b + 7].X));
                double minY = Math.Min(Math.Min(_corners[b + 4].Y, _corners[b + 5].Y), Math.Min(_corners[b + 6].Y, _corners[b + 7].Y));
                double maxY = Math.Max(Math.Max(_corners[b + 4].Y, _corners[b + 5].Y), Math.Max(_corners[b + 6].Y, _corners[b + 7].Y));
                _visible[i] = maxX >= -2 && minX <= size.Width + 2 && maxY >= -2 && minY <= size.Height + 2;
                _mask[i] = MaskTop;
            }
        }
        else
        {
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                var cell = ActivityTerrainCell.FromIndex(i);
                double cx = ActivityTerrainMath.CellX(cell.Hour);
                double cz = ActivityTerrainMath.CellZ(cell.Day);
                double x0 = cx - half, x1 = cx + half, z0 = cz - half, z1 = cz + half;
                double y0 = _lift[i].Value;
                double y1 = y0 + Math.Max(0, _height[i].Value);
                int b = i * 8;
                bool ok = view.Project(new ShowpieceVec3(x0, y0, z0), out _corners[b], out _)
                        & view.Project(new ShowpieceVec3(x1, y0, z0), out _corners[b + 1], out _)
                        & view.Project(new ShowpieceVec3(x1, y0, z1), out _corners[b + 2], out _)
                        & view.Project(new ShowpieceVec3(x0, y0, z1), out _corners[b + 3], out _)
                        & view.Project(new ShowpieceVec3(x0, y1, z0), out _corners[b + 4], out _)
                        & view.Project(new ShowpieceVec3(x1, y1, z0), out _corners[b + 5], out _)
                        & view.Project(new ShowpieceVec3(x1, y1, z1), out _corners[b + 6], out _)
                        & view.Project(new ShowpieceVec3(x0, y1, z1), out _corners[b + 7], out _);
                if (!ok)
                {
                    _visible[i] = false;
                    continue;
                }

                double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    var p = _corners[b + c];
                    if (p.X < minX) minX = p.X;
                    if (p.X > maxX) maxX = p.X;
                    if (p.Y < minY) minY = p.Y;
                    if (p.Y > maxY) maxY = p.Y;
                }
                _visible[i] = maxX >= -2 && minX <= size.Width + 2 && maxY >= -2 && minY <= size.Height + 2;

                byte mask = 0;
                if (cam.X < x0) mask |= MaskMinusX;
                else if (cam.X > x1) mask |= MaskPlusX;
                if (cam.Z < z0) mask |= MaskMinusZ;
                else if (cam.Z > z1) mask |= MaskPlusZ;
                if (cam.Y > y1) mask |= MaskTop;
                _mask[i] = mask;
            }
        }

        view.Project(new ShowpieceVec3(-ActivityTerrainMath.FloorHalfX, 0, -ActivityTerrainMath.FloorHalfZ), out _floor[0], out _);
        view.Project(new ShowpieceVec3(ActivityTerrainMath.FloorHalfX, 0, -ActivityTerrainMath.FloorHalfZ), out _floor[1], out _);
        view.Project(new ShowpieceVec3(ActivityTerrainMath.FloorHalfX, 0, ActivityTerrainMath.FloorHalfZ), out _floor[2], out _);
        view.Project(new ShowpieceVec3(-ActivityTerrainMath.FloorHalfX, 0, ActivityTerrainMath.FloorHalfZ), out _floor[3], out _);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        _lastBounds = bounds;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        bool narrow = CompactLayout || bounds.Width < ActivityTerrainMath.NarrowWidth - 40;
        if (narrow != _narrow)
        {
            bool wasRest = _camera.IsAtRest;
            _narrow = narrow;
            _camera.RestPose = ActivityTerrainMath.RestPose(CurrentMode, _narrow);
            if (wasRest && CurrentMode == ActivityTerrainViewMode.Perspective && !_camera.IsMoving)
            {
                _camera.JumpTo(new ShowpieceOrbitPose { Yaw = _camera.RestPose.Yaw });
            }
            _fitKnown = false;
        }

        var tokens = ArcThemeManager.PeekTokens();
        if (!_themeCacheValid || tokens.Surface != _cachedThemeSurface || tokens.SurfaceMuted != _cachedThemeSurfaceMuted)
        {
            _cachedThemeSurface = tokens.Surface;
            _cachedThemeSurfaceMuted = tokens.SurfaceMuted;
            _cachedDimTarget = ActivityTerrainOklab.FromColor(tokens.SurfaceMuted);
            _cachedFloorColor = _cachedDimTarget.Mix(ActivityTerrainOklab.FromColor(tokens.Surface), 0.2).ToColor();
            _themeCacheValid = true;
            _barColorsDirty = true;
            _sceneVersion++;
        }

        _text.BeginFrame();

        // Background
        dc.FillRect(bounds, tokens.Surface);

        // Replay retained terrain scene DisplayList in O(1) when only hover card is moving!
        bool sceneMoving = _dragging || _camera.IsMoving || _anyBarMoving || _fitScale.IsMoving || _fitX.IsMoving || _fitY.IsMoving;
        if (!sceneMoving
            && _terrainCache is not null
            && _terrainCacheSceneVer == _sceneVersion
            && _terrainCacheW == bounds.Width && _terrainCacheH == bounds.Height
            && _terrainCacheSurface == tokens.Surface && _terrainCacheAccent == tokens.Accent)
        {
            dc.DrawDisplayList(_terrainCache);
        }
        else if (!sceneMoving)
        {
            var sceneDc = _text.BeginRetained(16384);
            RecordTerrainScene(sceneDc, ctx.TextEngine, bounds, tokens);
            _terrainCache = _text.EndRetained();
            _terrainCacheSceneVer = _sceneVersion;
            _terrainCacheW = bounds.Width;
            _terrainCacheH = bounds.Height;
            _terrainCacheSurface = tokens.Surface;
            _terrainCacheAccent = tokens.Accent;
            dc.DrawDisplayList(_terrainCache);
        }
        else
        {
            _terrainCache = null;
            RecordTerrainScene(dc, ctx.TextEngine, bounds, tokens);
        }

        // 6. Floating spring-following hover detail card with 24-bar mini histogram
        if (_cardAlpha.Value > 0.02 && _cardCell is { IsValid: true } cardCell)
        {
            DrawHoverCard(dc, ctx.TextEngine, cardCell, tokens, (float)_cardAlpha.Value);
        }
    }

    private void RefreshBarColors(in ActivityTerrainOklab dimTarget, bool needSides)
    {
        if (!_barColorsDirty && (!needSides || _barSideColorsValid)) return;
        bool updateTop = _barColorsDirty;
        _barColorsDirty = false;
        if (!needSides)
        {
            _barSideColorsValid = false;
            for (int i = 0; i < ActivityTerrainMath.Cells; i++)
            {
                var topLab = new ActivityTerrainOklab(_colorL[i].Value, _colorA[i].Value, _colorB[i].Value);
                double dim = _dim[i].Value * ActivityTerrainMath.DimAmount;
                _barTopColor[i] = topLab.Mix(dimTarget, dim).ToColor();
            }
            return;
        }
        _barSideColorsValid = true;
        for (int i = 0; i < ActivityTerrainMath.Cells; i++)
        {
            var topLab = new ActivityTerrainOklab(_colorL[i].Value, _colorA[i].Value, _colorB[i].Value);
            double dim = _dim[i].Value * ActivityTerrainMath.DimAmount;
            if (updateTop) _barTopColor[i] = topLab.Mix(dimTarget, dim).ToColor();
            _barLeftColor[i] = topLab.Scale(ActivityTerrainMath.LeftShade).Mix(dimTarget, dim).ToColor();
            _barRightColor[i] = topLab.Scale(ActivityTerrainMath.RightShade).Mix(dimTarget, dim).ToColor();
        }
    }

    private void RecordTerrainScene(DrawingContext dc, TextEngine? textEngine, Rect bounds, ArcDesignTokens tokens)
    {
        var size = new ShowpieceSize(bounds.Width, bounds.Height);
        var view = CurrentView(size);
        bool isTopView = CurrentMode == ActivityTerrainViewMode.Top;
        bool axisAlignedTop = isTopView && Math.Abs(view.Yaw) < 1e-4 && Math.Abs(view.Pitch - Math.PI * 0.5) < 1e-4;
        BuildScene(view, size, axisAlignedTop);
        RefreshBarColors(in _cachedDimTarget, needSides: !axisAlignedTop);

        // 1. Floor quad (axis-aligned FillRect in Top View -> GPU FillSolidRectRun, 0 PathOps!)
        if (axisAlignedTop)
        {
            dc.FillRect(QuadBounds(_floor[0], _floor[1], _floor[2], _floor[3]), _cachedFloorColor);
        }
        else
        {
            _text.FillQuadPooled(dc, _floor[0].ToPoint(), _floor[1].ToPoint(), _floor[2].ToPoint(), _floor[3].ToPoint(), _cachedFloorColor);
        }

        // 2. Crosshair bands + guide lines on floor
        if (_highlighted is { IsValid: true } hl)
        {
            var bandColor = ArcColor.WithOpacity(tokens.Foreground, 0.05);
            double cx = ActivityTerrainMath.CellX(hl.Hour);
            double cz = ActivityTerrainMath.CellZ(hl.Day);
            FillFloorQuad(dc, view, bandColor, ActivityTerrainMath.BandOuterX, cx, cz - 0.5, cz + 0.5, axisAlignedTop);
            FillFloorQuad(dc, view, bandColor, cx - 0.5, cx + 0.5, cz, ActivityTerrainMath.BandOuterZ, axisAlignedTop);
            if (view.Project(new ShowpieceVec3(cx, 0, cz), out var center, out _))
            {
                var guideColor = ArcColor.WithOpacity(tokens.Foreground, 0.55);
                if (view.Project(new ShowpieceVec3(ActivityTerrainMath.BandOuterX, 0, cz), out var left, out _))
                    dc.DrawLine(center.ToPoint(), left.ToPoint(), guideColor, ShowpieceCanvasText.StrokeRound1);
                if (view.Project(new ShowpieceVec3(cx, 0, ActivityTerrainMath.BandOuterZ), out var front, out _))
                    dc.DrawLine(center.ToPoint(), front.ToPoint(), guideColor, ShowpieceCanvasText.StrokeRound1);
            }
        }

        // 3. Bars in strict back-to-front painter's order
        var shadowColor = ArcColor.WithOpacity(tokens.Foreground, 0.10);
        var outlineColor = ArcColor.WithOpacity(tokens.Foreground, 0.90);
        var xrayColor = ArcColor.WithOpacity(tokens.Foreground, 0.50);
        int highlightedIdx = _highlighted is { IsValid: true } hc ? hc.Index : -1;

        if (axisAlignedTop)
        {
            // Fast 2D heat map path: 168 FillRect calls -> GPU FillSolidRectRun & Software SIMD FillRect (0 PathOps!)
            Rect highlightedRect = default;
            bool hasHighlight = false;
            for (int k = 0; k < ActivityTerrainMath.Cells; k++)
            {
                int i = _order[k];
                if (!_visible[i]) continue;
                int b = i * 8;
                var r = QuadBounds(_corners[b + 4], _corners[b + 5], _corners[b + 6], _corners[b + 7]);
                dc.FillRect(r, _barTopColor[i]);
                if (i == highlightedIdx)
                {
                    highlightedRect = r;
                    hasHighlight = true;
                }
            }
            if (hasHighlight)
            {
                dc.StrokeRect(highlightedRect, outlineColor, ShowpieceCanvasText.Stroke125);
            }
        }
        else
        {
            bool cameraMoving = _dragging || _camera.IsMoving || _fitScale.IsMoving || _fitX.IsMoving || _fitY.IsMoving;
            if (!cameraMoving)
            {
                var viewKey = (view.Yaw, view.Pitch, view.Distance, view.Target.X, view.Target.Y, view.Target.Z, _fitScale.Value, _fitX.Value, _fitY.Value, bounds.Width, bounds.Height);
                if (viewKey != _barPathsViewKey)
                {
                    _barPathsViewKey = viewKey;
                    _barPathsValidGen++;
                }
            }

            var (sin, cos) = Math.SinCos(view.Yaw);
            bool minusXLeft = -cos < 0;
            bool plusXLeft = cos < 0;
            bool minusZLeft = -sin < 0;
            bool plusZLeft = sin < 0;

            VectorPath? highlightedTopPath = null;
            const double half = ActivityTerrainMath.BarSize * 0.5;
            for (int k = 0; k < ActivityTerrainMath.Cells; k++)
            {
                int i = _order[k];
                if (!_visible[i]) continue;

                int b = i * 8;
                byte mask = _mask[i];

                if (_lift[i].Value > 0.002)
                {
                    var cell = ActivityTerrainCell.FromIndex(i);
                    double cx = ActivityTerrainMath.CellX(cell.Hour);
                    double cz = ActivityTerrainMath.CellZ(cell.Day);
                    FillFloorQuad(dc, view, shadowColor, cx - half, cx + half, cz - half, cz + half, false);
                }

                double barH = _height[i].Value;
                double barL = _lift[i].Value;
                bool useCache = !cameraMoving;
                if (useCache)
                {
                    if (_barPathGen[i] != _barPathsValidGen || _barCachedHeight[i] != barH || _barCachedLift[i] != barL || _barCachedMask[i] != mask)
                    {
                        _barPathGen[i] = _barPathsValidGen;
                        _barCachedHeight[i] = barH;
                        _barCachedLift[i] = barL;
                        _barCachedMask[i] = mask;
                        if (barH > 0.004)
                        {
                            _barSideXPaths[i] = (mask & MaskMinusX) != 0 ? BuildOwnedExpandedFace(b, s_faceMinusX)
                                : (mask & MaskPlusX) != 0 ? BuildOwnedExpandedFace(b, s_facePlusX) : null;
                            _barSideZPaths[i] = (mask & MaskMinusZ) != 0 ? BuildOwnedExpandedFace(b, s_faceMinusZ)
                                : (mask & MaskPlusZ) != 0 ? BuildOwnedExpandedFace(b, s_facePlusZ) : null;
                        }
                        else
                        {
                            _barSideXPaths[i] = null;
                            _barSideZPaths[i] = null;
                        }
                        _barTopPaths[i] = ((mask & MaskTop) != 0 || i == highlightedIdx) ? BuildOwnedFacePath(b, s_faceTop) : null;
                    }
                    else if (i == highlightedIdx && _barTopPaths[i] is null)
                    {
                        _barTopPaths[i] = BuildOwnedFacePath(b, s_faceTop);
                    }

                    if (_barSideXPaths[i] is { } sxp)
                    {
                        Color col = (mask & MaskMinusX) != 0
                            ? (minusXLeft ? _barLeftColor[i] : _barRightColor[i])
                            : (plusXLeft ? _barLeftColor[i] : _barRightColor[i]);
                        dc.FillPath(sxp, col);
                    }
                    if (_barSideZPaths[i] is { } szp)
                    {
                        Color col = (mask & MaskMinusZ) != 0
                            ? (minusZLeft ? _barLeftColor[i] : _barRightColor[i])
                            : (plusZLeft ? _barLeftColor[i] : _barRightColor[i]);
                        dc.FillPath(szp, col);
                    }
                    if ((mask & MaskTop) != 0)
                    {
                        var topPath = _barTopPaths[i]!;
                        var topColor = _barTopColor[i];
                        if (i == highlightedIdx)
                        {
                            highlightedTopPath = topPath;
                            dc.FillPath(topPath, topColor);
                            dc.StrokePath(topPath, outlineColor, ShowpieceCanvasText.StrokeRound125);
                        }
                        else
                        {
                            dc.FillPath(topPath, topColor);
                        }
                    }
                    else if (i == highlightedIdx)
                    {
                        highlightedTopPath = _barTopPaths[i];
                    }
                    continue;
                }

                // Skip degenerate 0-height side quads (e.g. flat/incidents cells & Top View morphs).
                // For non-zero bars, inflate side quads by 0.28px so adjacent faces meet cleanly with ZERO StrokePath seam calls!
                if (barH > 0.004)
                {
                    if ((mask & MaskMinusX) != 0)
                    {
                        FillSideFaceExpanded(dc, b, s_faceMinusX, minusXLeft ? _barLeftColor[i] : _barRightColor[i]);
                    }
                    else if ((mask & MaskPlusX) != 0)
                    {
                        FillSideFaceExpanded(dc, b, s_facePlusX, plusXLeft ? _barLeftColor[i] : _barRightColor[i]);
                    }

                    if ((mask & MaskMinusZ) != 0)
                    {
                        FillSideFaceExpanded(dc, b, s_faceMinusZ, minusZLeft ? _barLeftColor[i] : _barRightColor[i]);
                    }
                    else if ((mask & MaskPlusZ) != 0)
                    {
                        FillSideFaceExpanded(dc, b, s_facePlusZ, plusZLeft ? _barLeftColor[i] : _barRightColor[i]);
                    }
                }

                if ((mask & MaskTop) != 0)
                {
                    var topColor = _barTopColor[i];
                    if (i == highlightedIdx)
                    {
                        highlightedTopPath = BuildFacePath(b, s_faceTop);
                        dc.FillPath(highlightedTopPath, topColor);
                        dc.StrokePath(highlightedTopPath, outlineColor, ShowpieceCanvasText.StrokeRound125);
                    }
                    else
                    {
                        dc.FillPath(BuildFacePath(b, s_faceTop), topColor);
                    }
                }
                else if (i == highlightedIdx)
                {
                    highlightedTopPath = BuildFacePath(b, s_faceTop);
                }
            }

            // 4. X-ray dashed top outline drawn AFTER all bars so it peeks through taller foreground bars
            if (highlightedTopPath is not null)
            {
                dc.StrokePath(highlightedTopPath, xrayColor, ShowpieceCanvasText.StrokeXrayDashed);
            }
        }

        // 5. Axis labels + inverted active pills
        DrawAxisLabels(dc, textEngine, view, tokens);
    }

    private static Rect QuadBounds(in ShowpiecePoint a, in ShowpiecePoint b, in ShowpiecePoint c, in ShowpiecePoint d)
    {
        float minX = (float)Math.Min(Math.Min(a.X, b.X), Math.Min(c.X, d.X));
        float maxX = (float)Math.Max(Math.Max(a.X, b.X), Math.Max(c.X, d.X));
        float minY = (float)Math.Min(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y));
        float maxY = (float)Math.Max(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y));
        return new Rect(minX, minY, maxX - minX, maxY - minY);
    }

    private void DrawAxisLabels(DrawingContext dc, TextEngine? textEngine, in ShowpieceOrbitView view, ArcDesignTokens tokens)
    {
        if (textEngine is null) return;
        const float fontSize = 11f;
        bool top = CurrentMode == ActivityTerrainViewMode.Top;

        Span<ShowpiecePoint> dayAnchors = stackalloc ShowpiecePoint[7];
        Span<bool> dayOk = stackalloc bool[7];
        for (int d = 0; d < 7; d++)
            dayOk[d] = view.Project(new ShowpieceVec3(ActivityTerrainMath.DayLabelX, 0, ActivityTerrainMath.CellZ(d)), out dayAnchors[d], out _);

        double perDay = dayOk[0] && dayOk[1] ? (dayAnchors[1] - dayAnchors[0]).Length : 0;
        int step = ActivityTerrainMath.DayLabelStep(perDay, top);

        Span<ShowpiecePoint> hourAnchors = stackalloc ShowpiecePoint[8];
        Span<bool> hourOk = stackalloc bool[8];
        for (int k = 0; k < 8; k++)
            hourOk[k] = view.Project(new ShowpieceVec3(ActivityTerrainMath.CellX(k * 3), 0, ActivityTerrainMath.HourLabelZ), out hourAnchors[k], out _);

        double perThree = hourOk[0] && hourOk[1] ? (hourAnchors[1] - hourAnchors[0]).Length : 0;
        bool longHours = ActivityTerrainMath.UsesLongHourLabels(perThree);

        ShowpiecePoint? dayPill = null;
        ShowpiecePoint? hourPill = null;
        string? dayPillLabel = null;
        string? hourPillLabel = null;
        if (_highlighted is { IsValid: true } cell)
        {
            if (dayOk[cell.Day])
            {
                dayPill = dayAnchors[cell.Day];
                dayPillLabel = s_dayAbbrs[cell.Day];
            }
            if (view.Project(new ShowpieceVec3(ActivityTerrainMath.CellX(cell.Hour), 0, ActivityTerrainMath.HourLabelZ), out var hAnchor, out _))
            {
                hourPill = hAnchor;
                hourPillLabel = longHours ? s_pillLong[cell.Hour] : s_pillShort[cell.Hour];
            }
        }

        double daySpacing = top ? ActivityTerrainMath.TopDayLabelSpacing : ActivityTerrainMath.DayLabelSpacing;
        for (int d = 0; d < 7; d += step)
        {
            if (!dayOk[d] || (dayPill is { } dp && (dayAnchors[d] - dp).Length < daySpacing)) continue;
            _text.Draw(dc, textEngine, s_dayAbbrs[d], dayAnchors[d].ToPoint(), tokens.TextMuted, fontSize, FontWeight.Normal, false, float.PositiveInfinity, 0.5f, 0.5f);
        }

        var hourPillLayout = hourPillLabel is not null ? _text.Get(textEngine, hourPillLabel, fontSize, FontWeight.Medium, true) : null;
        for (int k = 0; k < 8; k++)
        {
            if (!hourOk[k]) continue;
            string lbl = longHours ? s_hourLong[k] : s_hourShort[k];
            var lblLayout = _text.Get(textEngine, lbl, fontSize, FontWeight.Normal, true);
            if (hourPill is { } hp && hourPillLayout is not null && lblLayout is not null
                && (hourAnchors[k] - hp).Length < (hourPillLayout.Width + 12f + lblLayout.Width) * 0.5 + 4.0)
            {
                continue;
            }
            _text.Draw(dc, textEngine, lbl, hourAnchors[k].ToPoint(), tokens.TextMuted, fontSize, FontWeight.Normal, true, float.PositiveInfinity, 0.5f, 0.5f);
        }

        if (dayPill is { } dpa && dayPillLabel is not null)
            DrawAxisPill(dc, textEngine, dayPillLabel, dpa.ToPoint(), tokens, fontSize);
        if (hourPill is { } hpa && hourPillLabel is not null)
            DrawAxisPill(dc, textEngine, hourPillLabel, hpa.ToPoint(), tokens, fontSize);
    }

    private void DrawAxisPill(DrawingContext dc, TextEngine textEngine, string label, Point anchor, ArcDesignTokens tokens, float fontSize)
    {
        var layout = _text.Get(textEngine, label, fontSize, FontWeight.Medium, true);
        if (layout is null) return;
        float w = layout.Width + 12f;
        var rect = new Rect(anchor.X - w * 0.5f, anchor.Y - 10f, w, 20f);
        dc.FillRoundRect(new RoundRect(rect, 10f), tokens.Foreground);
        layout.PaintDirect(dc, new Point(anchor.X - layout.Width * 0.5f, anchor.Y - layout.Height * 0.5f), new Paint(tokens.Background));
    }

    private void DrawHoverCard(DrawingContext dc, TextEngine? textEngine, ActivityTerrainCell cell, ArcDesignTokens tokens, float alpha)
    {
        if (textEngine is null) return;
        const float w = 208f;
        const float h = 158f;
        float x = (float)_cardX.Value;
        float y = (float)_cardY.Value;

        var rect = new Rect(x, y, w, h);
        dc.FillRoundRect(new RoundRect(new Rect(x, y + 4f, w, h), 12f), Color.FromRgba(0, 0, 0, (byte)(28 * alpha)));
        dc.FillRoundRect(new RoundRect(rect, 12f), ArcColor.WithOpacity(tokens.SurfaceRaised, 0.98 * alpha));
        dc.StrokeRoundRect(new RoundRect(rect, 12f), ArcColor.WithOpacity(tokens.Border, alpha), ShowpieceCanvasText.Stroke1);

        float px = x + 12f;
        float py = y + 10f;
        float innerW = w - 24f;

        // Row 1: Day full name + HH:00 to HH+1:00
        _text.Draw(dc, textEngine, s_dayNames[cell.Day], new Point(px, py), ArcColor.WithOpacity(tokens.Foreground, alpha), 12f, FontWeight.Medium);
        _text.Draw(dc, textEngine, s_hourRanges[cell.Hour], new Point(px + innerW, py), ArcColor.WithOpacity(tokens.TextMuted, alpha), 11.5f, FontWeight.Normal, true, float.PositiveInfinity, 1f, 0f);

        // Row 2 & 3: cache formatted numbers per hovered cell & data version (0 string allocs during orbit/card-follow!)
        if (_cardFmtIndex != cell.Index || _cardFmtDataVersion != _dataVersion)
        {
            _cardFmtIndex = cell.Index;
            _cardFmtDataVersion = _dataVersion;
            double val = _summary.Values[cell.Index];
            _cardFmtVal = ShowpieceFormat.Grouped(val);
            if (_summary.PreviousValues is { } prevArr0)
            {
                double prev0 = prevArr0[cell.Index];
                _cardFmtPrev = ShowpieceFormat.Grouped(prev0);
                _cardFmtDeltaVal = prev0 > 0 ? (val - prev0) / prev0 : 0;
                _cardFmtDelta = ShowpieceFormat.Percent(_cardFmtDeltaVal, 1, signed: true);
            }
            double daySum0 = _summary.DayTotals[cell.Day];
            _cardFmtShare = ShowpieceFormat.Percent(daySum0 > 0 ? val / daySum0 : 0, 1);
            double dm = 1;
            int dayBase = cell.Day * 24;
            for (int hh = 0; hh < 24; hh++)
            {
                double v = _summary.Values[dayBase + hh];
                if (v > dm) dm = v;
            }
            _cardFmtDayMax = dm;
        }

        var valLayout = _text.Get(textEngine, _cardFmtVal, 18f, FontWeight.Medium, true);
        float row2Y = py + 20f;
        valLayout?.PaintDirect(dc, new Point(px, row2Y), new Paint(ArcColor.WithOpacity(tokens.Foreground, alpha)));
        float unitX = px + (valLayout?.Width ?? 0f) + 5f;
        _text.Draw(dc, textEngine, _activeUnit, new Point(unitX, row2Y + 5f), ArcColor.WithOpacity(tokens.TextMuted, alpha), 11.5f, FontWeight.Normal);

        // Row 3: dl (Last week, Change, Share of Day)
        float dlY = row2Y + 28f;
        if (_summary.PreviousValues is not null)
        {
            _text.Draw(dc, textEngine, "Last week", new Point(px, dlY), ArcColor.WithOpacity(tokens.TextSecondary, alpha), 11.5f);
            _text.Draw(dc, textEngine, _cardFmtPrev, new Point(px + innerW, dlY), ArcColor.WithOpacity(tokens.Foreground, alpha), 11.5f, FontWeight.Normal, true, float.PositiveInfinity, 1f, 0f);
            dlY += 17f;

            double delta = _cardFmtDeltaVal;
            bool good = delta == 0 || (delta > 0 ? _activeHigherIsBetter : !_activeHigherIsBetter);
            Color deltaColor = delta == 0 ? tokens.Foreground : good ? tokens.Success : tokens.Danger;
            _text.Draw(dc, textEngine, "Change", new Point(px, dlY), ArcColor.WithOpacity(tokens.TextSecondary, alpha), 11.5f);
            _text.Draw(dc, textEngine, _cardFmtDelta, new Point(px + innerW, dlY), ArcColor.WithOpacity(deltaColor, alpha), 11.5f, FontWeight.Medium, true, float.PositiveInfinity, 1f, 0f);
            dlY += 17f;
        }

        _text.Draw(dc, textEngine, s_shareOfDay[cell.Day], new Point(px, dlY), ArcColor.WithOpacity(tokens.TextSecondary, alpha), 11.5f);
        _text.Draw(dc, textEngine, _cardFmtShare, new Point(px + innerW, dlY), ArcColor.WithOpacity(tokens.Foreground, alpha), 11.5f, FontWeight.Normal, true, float.PositiveInfinity, 1f, 0f);

        // Row 4: 24-bar mini histogram of the day (batched FillRoundRects -> GPU QuadFast SDF, 0 PathOps!)
        float histTop = y + h - 32f;
        const float histH = 22f;
        const float gap = 1f;
        float barW = (innerW - gap * 23f) / 24f;
        double dayMax = _cardFmtDayMax;
        Color toneColor = ActivityTerrainMath.ToneColor(tokens, _activeTone);
        Span<Rect> histRects = stackalloc Rect[24];
        int histCount = 0;
        Rect activeBarRect = default;
        for (int hh = 0; hh < 24; hh++)
        {
            double frac = Math.Max(0.06, _summary.Values[cell.Day * 24 + hh] / dayMax);
            float bh = (float)(histH * frac);
            float bx = px + hh * (barW + gap);
            var barRect = new Rect(bx, histTop + histH - bh, barW, bh);
            if (hh == cell.Hour) activeBarRect = barRect;
            else histRects[histCount++] = barRect;
        }
        if (histCount > 0)
            dc.FillRoundRects(histRects[..histCount], 1f, ArcColor.WithOpacity(tokens.BorderStrong, alpha));
        dc.FillRoundRect(new RoundRect(activeBarRect, 1f), ArcColor.WithOpacity(toneColor, alpha));
    }

    private void FillFloorQuad(DrawingContext dc, in ShowpieceOrbitView view, Color color, double x0, double x1, double z0, double z1, bool axisAligned)
    {
        if (view.Project(new ShowpieceVec3(x0, 0, z0), out var a, out _)
            && view.Project(new ShowpieceVec3(x1, 0, z0), out var b, out _)
            && view.Project(new ShowpieceVec3(x1, 0, z1), out var c, out _)
            && view.Project(new ShowpieceVec3(x0, 0, z1), out var d, out _))
        {
            if (axisAligned)
                dc.FillRect(QuadBounds(a, b, c, d), color);
            else
                _text.FillQuadPooled(dc, a.ToPoint(), b.ToPoint(), c.ToPoint(), d.ToPoint(), color);
        }
    }

    /// <summary>
    /// Fills a 3D bar side face with a subtle 0.25px outward seam expansion around its 2D centroid,
    /// eliminating subpixel seams between adjacent faces without emitting ~504 extra StrokePath calls!
    /// </summary>
    private void FillSideFaceExpanded(DrawingContext dc, int b, int[] face, Color color)
    {
        var p0 = _corners[b + face[0]];
        var p1 = _corners[b + face[1]];
        var p2 = _corners[b + face[2]];
        var p3 = _corners[b + face[3]];
        float cx = (float)((p0.X + p1.X + p2.X + p3.X) * 0.25);
        float cy = (float)((p0.Y + p1.Y + p2.Y + p3.Y) * 0.25);
        const float expand = 0.28f;
        dc.FillPath(_text.BuildQuadPooled(
            ExpandCorner((float)p0.X, (float)p0.Y, cx, cy, expand),
            ExpandCorner((float)p1.X, (float)p1.Y, cx, cy, expand),
            ExpandCorner((float)p2.X, (float)p2.Y, cx, cy, expand),
            ExpandCorner((float)p3.X, (float)p3.Y, cx, cy, expand)), color);
    }

    private static Point ExpandCorner(float x, float y, float cx, float cy, float amount)
    {
        float dx = x - cx;
        float dy = y - cy;
        float manhattan = MathF.Abs(dx) + MathF.Abs(dy);
        if (manhattan <= 1e-3f) return new Point(x, y);
        float inv = amount / manhattan;
        return new Point(x + dx * inv, y + dy * inv);
    }

    private VectorPath BuildOwnedExpandedFace(int b, int[] face)
    {
        var p0 = _corners[b + face[0]];
        var p1 = _corners[b + face[1]];
        var p2 = _corners[b + face[2]];
        var p3 = _corners[b + face[3]];
        float cx = (float)((p0.X + p1.X + p2.X + p3.X) * 0.25);
        float cy = (float)((p0.Y + p1.Y + p2.Y + p3.Y) * 0.25);
        const float expand = 0.28f;
        _ownedQuadPb.Clear();
        _ownedQuadPb.MoveTo(ExpandCorner((float)p0.X, (float)p0.Y, cx, cy, expand));
        _ownedQuadPb.LineTo(ExpandCorner((float)p1.X, (float)p1.Y, cx, cy, expand));
        _ownedQuadPb.LineTo(ExpandCorner((float)p2.X, (float)p2.Y, cx, cy, expand));
        _ownedQuadPb.LineTo(ExpandCorner((float)p3.X, (float)p3.Y, cx, cy, expand));
        _ownedQuadPb.Close();
        return _ownedQuadPb.ToPath();
    }

    private VectorPath BuildOwnedFacePath(int b, int[] face)
    {
        _ownedQuadPb.Clear();
        _ownedQuadPb.MoveTo(_corners[b + face[0]].ToPoint());
        _ownedQuadPb.LineTo(_corners[b + face[1]].ToPoint());
        _ownedQuadPb.LineTo(_corners[b + face[2]].ToPoint());
        _ownedQuadPb.LineTo(_corners[b + face[3]].ToPoint());
        _ownedQuadPb.Close();
        return _ownedQuadPb.ToPath();
    }

    private VectorPath BuildFacePath(int b, int[] face)
    {
        return _text.BuildQuadPooled(
            _corners[b + face[0]].ToPoint(),
            _corners[b + face[1]].ToPoint(),
            _corners[b + face[2]].ToPoint(),
            _corners[b + face[3]].ToPoint());
    }

    // ---- Hit testing & Input ----

    private int HitTestBar(Point pos)
    {
        if (_lastBounds.Width <= 1 || _lastBounds.Height <= 1) return -1;
        var p = ShowpiecePoint.FromPoint(pos);
        for (int k = ActivityTerrainMath.Cells - 1; k >= 0; k--)
        {
            int i = _order[k];
            if (!_visible[i]) continue;
            int b = i * 8;
            byte mask = _mask[i];
            if ((mask & MaskTop) != 0 && PointInFace(b, s_faceTop, p)) return i;
            if (((mask & MaskMinusX) != 0 && PointInFace(b, s_faceMinusX, p))
                || ((mask & MaskPlusX) != 0 && PointInFace(b, s_facePlusX, p))
                || ((mask & MaskMinusZ) != 0 && PointInFace(b, s_faceMinusZ, p))
                || ((mask & MaskPlusZ) != 0 && PointInFace(b, s_facePlusZ, p)))
                return i;
        }
        return -1;
    }

    private bool PointInFace(int b, int[] face, ShowpiecePoint p)
    {
        bool inside = false;
        for (int a = 0, z = face.Length - 1; a < face.Length; z = a++)
        {
            var pa = _corners[b + face[a]];
            var pz = _corners[b + face[z]];
            if ((pa.Y > p.Y) != (pz.Y > p.Y) && p.X < (pz.X - pa.X) * (p.Y - pa.Y) / (pz.Y - pa.Y) + pa.X)
                inside = !inside;
        }
        return inside;
    }

    private Point ToLocal(Point clientPos)
    {
        var el = _surfaceRef.Current;
        if (el is null) return clientPos;
        var rect = el.GetBoundingClientRect();
        return new Point(clientPos.X - rect.Left, clientPos.Y - rect.Top);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        _dragging = true;
        _dragMoved = false;
        _pointerDownPos = e.Position;
        _lastPointer = e.Position;
        _velX = 0;
        _velY = 0;
        _lastMoveUtc = DateTime.UtcNow;
        if (CurrentMode == ActivityTerrainViewMode.Perspective)
        {
            _camera.BeginDrag();
        }
        _surfaceRef.Current?.Focus();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var local = ToLocal(e.Position);
        if (_dragging)
        {
            double dx = e.Position.X - _lastPointer.X;
            double dy = e.Position.Y - _lastPointer.Y;
            if (!_dragMoved && ShowpieceHelpers.Hypot(e.Position.X - _pointerDownPos.X, e.Position.Y - _pointerDownPos.Y) > 5.0)
                _dragMoved = true;

            var now = DateTime.UtcNow;
            double dt = Math.Max(0.004, (now - _lastMoveUtc).TotalSeconds);
            _lastMoveUtc = now;
            _lastPointer = e.Position;

            if (_dragMoved && CurrentMode == ActivityTerrainViewMode.Perspective)
            {
                _velX = _velX * 0.4 + (dx / dt) * 0.6;
                _velY = _velY * 0.4 + (dy / dt) * 0.6;
                _camera.MotionLevel = EffectiveMotionLevel;
                _camera.DragBy(new ShowpieceVector(dx, dy));
                _sceneVersion++;
                SyncResetButton();
                EnsureAnimationLoop();
                InvalidateSurface();
            }
            return;
        }

        int hit = HitTestBar(local);
        ActivityTerrainCell? next = hit >= 0 ? ActivityTerrainCell.FromIndex(hit) : _focused;
        if (next != _highlighted)
        {
            _highlighted = next;
            RetargetHighlight();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        if (_dragMoved)
        {
            if (CurrentMode == ActivityTerrainViewMode.Perspective)
            {
                _camera.MotionLevel = EffectiveMotionLevel;
                _camera.EndDrag(new ShowpieceVector(_velX, _velY));
                SyncResetButton();
                StartOrInvalidate();
            }
            return;
        }

        var local = ToLocal(e.Position);
        int hit = HitTestBar(local);
        if (hit >= 0)
        {
            var cell = ActivityTerrainCell.FromIndex(hit);
            SelectCell(cell.Day, cell.Hour, flyTo: true);
        }
        else if (_focused is not null)
        {
            ShowWeek();
        }
    }

    private void OnStagePointerLeave(PointerEvent e)
    {
        if (_dragging) return;
        if (_highlighted != _focused)
        {
            _highlighted = _focused;
            RetargetHighlight();
        }
    }

    private void OnStageWheel(WheelEvent e)
    {
        bool hasZoomMod = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (!hasZoomMod) return;
        e.PreventDefault();
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.ZoomBy(ShowpieceWheel.ZoomFactorFromWebDelta(e.DeltaY, ActivityTerrainMath.PinchSensitivity));
        SyncResetButton();
        StartOrInvalidate();
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        switch (e.Key)
        {
            case "Escape":
                if (_focused is not null) ShowWeek();
                else if (!_camera.IsAtRest) ResetView();
                e.PreventDefault();
                break;
            case "0":
            case "Home":
                ResetView();
                e.PreventDefault();
                break;
            case "+":
            case "=":
                _camera.MotionLevel = EffectiveMotionLevel;
                _camera.ZoomBy(ActivityTerrainMath.KeyZoomFactor);
                SyncResetButton();
                StartOrInvalidate();
                e.PreventDefault();
                break;
            case "-":
            case "_":
                _camera.MotionLevel = EffectiveMotionLevel;
                _camera.ZoomBy(1.0 / ActivityTerrainMath.KeyZoomFactor);
                SyncResetButton();
                StartOrInvalidate();
                e.PreventDefault();
                break;
            case "ArrowLeft":
                if (shift) { _camera.StepYaw(-ActivityTerrainMath.Radians(ActivityTerrainMath.KeyYawStepDegrees)); SyncResetButton(); StartOrInvalidate(); }
                else MoveSelection(0, -1);
                e.PreventDefault();
                break;
            case "ArrowRight":
                if (shift) { _camera.StepYaw(ActivityTerrainMath.Radians(ActivityTerrainMath.KeyYawStepDegrees)); SyncResetButton(); StartOrInvalidate(); }
                else MoveSelection(0, 1);
                e.PreventDefault();
                break;
            case "ArrowUp":
                if (shift) { _camera.StepPitch(ActivityTerrainMath.Radians(ActivityTerrainMath.KeyPitchStepDegrees)); SyncResetButton(); StartOrInvalidate(); }
                else MoveSelection(-1, 0);
                e.PreventDefault();
                break;
            case "ArrowDown":
                if (shift) { _camera.StepPitch(-ActivityTerrainMath.Radians(ActivityTerrainMath.KeyPitchStepDegrees)); SyncResetButton(); StartOrInvalidate(); }
                else MoveSelection(1, 0);
                e.PreventDefault();
                break;
            case "Enter":
            case " ":
                if (_highlighted is { IsValid: true } hl) SelectCell(hl.Day, hl.Hour, flyTo: true);
                e.PreventDefault();
                break;
        }
    }

    private void MoveSelection(int dDay, int dHour)
    {
        var cur = _highlighted ?? new ActivityTerrainCell(2, 12);
        var next = new ActivityTerrainCell(Math.Clamp(cur.Day + dDay, 0, 6), Math.Clamp(cur.Hour + dHour, 0, 23));
        _highlighted = next;
        RetargetHighlight();
    }

    // ---- Build ----

    protected override Node Build()
    {
        BuildCount++;
        EnsureRuntime();
        var (_, activeMetric) = ResolveActiveData();
        string expectedKey = $"{activeMetric?.Id ?? "custom"}:{_dataVersion}:{Days?.Count ?? 0}";
        if (!_dataInitialized || !string.Equals(_loadedDataKey, expectedKey, StringComparison.Ordinal))
        {
            LoadActiveMetric(animate: false, intro: false);
        }

        string activeView = _viewMode.Value;
        string activeMetricId = _metricId?.Value ?? "";
        var tokens = ArcThemeManager.PeekTokens();

        // Legend 6 swatches in OKLab
        var low = ActivityTerrainMath.LowColor(tokens);
        var high = ActivityTerrainOklab.FromColor(ActivityTerrainMath.ToneColor(tokens, _activeTone));
        var swatches = new NodeList();
        for (int s = 0; s < 6; s++)
        {
            var c = low.Mix(high, s / 5.0).ToColor();
            int cr = (int)MathF.Round(Math.Clamp(c.R, 0f, 1f) * 255f);
            int cg = (int)MathF.Round(Math.Clamp(c.G, 0f, 1f) * 255f);
            int cb = (int)MathF.Round(Math.Clamp(c.B, 0f, 1f) * 255f);
            swatches.Add(new Div
            {
                Class = "w-[18px] h-2 rounded-[2px]",
                Style = $"background-color: rgb({cr}, {cg}, {cb});",
            });
        }

        // Toolbar
        var toolbarChildren = new NodeList();
        if (Days is null or { Count: 0 })
        {
            var metrics = Metrics is { Count: > 0 } ? Metrics : DefaultMetrics;
            if (metrics.Count > 1)
            {
                var opts = metrics.Select(m => new SegmentedOption(m.Id, m.Label)).ToArray();
                toolbarChildren.Add(new SegmentedControl
                {
                    Options = opts,
                    Value = activeMetricId,
                    OnValueChange = SetMetric,
                });
            }
        }
        toolbarChildren.Add(new SegmentedControl
        {
            Options = s_viewOptions,
            Value = activeView,
            OnValueChange = SetViewMode,
        });

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            ClipToBounds = true,
            Class = "w-full h-full block cursor-grab select-none outline-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerLeave = OnStagePointerLeave,
            OnWheel = OnStageWheel,
            OnKeyDown = OnStageKeyDown,
        };
        surface.Attributes["tabindex"] = "0";

        var resetBtn = new UIButton
        {
            BindClass = () => _showReset.Value
                ? "absolute top-2.5 right-2.5 inline-flex items-center gap-1.5 h-8 px-3 rounded-[10px] border border-border bg-surface text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground shadow-sm cursor-pointer transition-colors"
                : "hidden",
            OnClick = _ => ResetView(),
            Children = [new UIText("↺ Reset view")],
        };
        resetBtn.Attributes["type"] = "button";
        var plotChildren = new NodeList { surface, resetBtn };

        // Peak hour buttons (Top 3 — BindClass eliminates DOM Build() when selecting any of the 168 bars!)
        var peakNodes = new NodeList();
        for (int pIdx = 0; pIdx < _summary.Peaks.Length; pIdx++)
        {
            int peakSlot = pIdx;
            var (d, h, val) = _summary.Peaks[pIdx];
            int cd = d, ch = h;
            var btn = new UIButton
            {
                BindClass = () => _focusedPeakIndex.Value == peakSlot
                    ? "w-full flex items-center justify-between px-2 py-1.5 rounded-lg bg-surface-muted text-[13px] text-foreground cursor-pointer transition-colors"
                    : "w-full flex items-center justify-between px-2 py-1.5 rounded-lg hover:bg-surface-muted text-[13px] text-foreground cursor-pointer transition-colors",
                OnClick = _ => SelectCell(cd, ch, flyTo: true),
                Children =
                [
                    new UIText($"{s_dayAbbrs[cd]} {ch:00}:00") { Class = "text-[13px] text-foreground" },
                    new UIText(ShowpieceFormat.Grouped(val)) { Class = "text-[13px] text-secondary tabular-nums" },
                ],
            };
            btn.Attributes["type"] = "button";
            peakNodes.Add(btn);
        }

        // Delta badge
        Node deltaNode;
        if (_summary.DeltaFraction is { } delta)
        {
            bool good = delta == 0 || (delta > 0 ? _activeHigherIsBetter : !_activeHigherIsBetter);
            string arrow = delta >= 0 ? "↗" : "↘";
            string toneCls = delta == 0 ? "text-muted" : good ? "text-success" : "text-danger";
            deltaNode = new Div
            {
                Class = "flex items-center gap-1.5 mt-1 text-xs",
                Children =
                [
                    new UIText($"{arrow} {ShowpieceFormat.Percent(delta, 1, signed: true)}") { Class = $"font-medium tabular-nums {toneCls}" },
                    new UIText("vs last week") { Class = "text-muted" },
                ],
            };
        }
        else
        {
            deltaNode = new UIText("7 × 24 hourly grid") { Class = "mt-1 text-xs text-muted" };
        }

        var statsGrid = new Div
        {
            Class = CompactLayout
                ? "grid grid-cols-1 gap-4 pt-4 border-t border-border"
                : "grid grid-cols-3 gap-5 pt-4 border-t border-border",
            Children =
            [
                // Block 1: Total
                new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new UIText($"{_activeMetricLabel} this week") { Class = "text-[13px] text-secondary" },
                        new UIText(ShowpieceFormat.Grouped(_summary.Total)) { Class = "text-[28px] leading-[32px] font-medium tracking-tight text-foreground tabular-nums mt-0.5" },
                        deltaNode,
                    ],
                },
                // Block 2: Peak hours
                new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new UIText("Peak hours") { Class = "text-[13px] text-secondary mb-1" },
                        new Div { Class = "flex flex-col gap-0.5 -mx-2", Children = peakNodes },
                    ],
                },
                // Block 3: Busiest day
                new Div
                {
                    Class = "flex flex-col",
                    Children =
                    [
                        new UIText("Busiest day") { Class = "text-[13px] text-secondary" },
                        new UIText(s_dayNames[_summary.BusiestDay]) { Class = "text-[16px] leading-[22px] font-medium text-foreground mt-1" },
                        new UIText($"{ShowpieceFormat.Grouped(_summary.DayTotals[_summary.BusiestDay])} {_activeUnit}, {ShowpieceFormat.Percent(_summary.WorkingHoursShare)} in working hours")
                        {
                            Class = "text-xs text-muted tabular-nums mt-1",
                        },
                    ],
                },
            ],
        };

        var root = new Div
        {
            Class = BlockParts.Cn("rounded-2xl border border-border bg-surface p-5 flex flex-col gap-4", Class),
            Children =
            [
                // Header
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(Title) { Class = "text-[16px] leading-[18px] font-medium tracking-tight text-foreground" },
                        new UIText(Subtitle) { Class = "text-[13px] leading-[18px] text-secondary" },
                    ],
                },
                // Toolbar
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-3",
                    Children = toolbarChildren,
                },
                // Stage + Legend
                new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = CompactLayout
                                ? "relative w-full h-[280px] rounded-xl overflow-hidden bg-surface"
                                : "relative w-full h-[320px] rounded-xl overflow-hidden bg-surface",
                            Children = plotChildren,
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center justify-between gap-2 text-xs text-muted",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new UIText("Fewer") { Class = "text-xs text-muted" },
                                        new Div { Class = "flex items-center gap-0.5", Children = swatches },
                                        new UIText("More") { Class = "text-xs text-muted" },
                                    ],
                                },
                                new UIText("Drag to orbit · Click a bar to fly in · ⌘/Ctrl + scroll to zoom") { Class = "text-xs text-muted" },
                            ],
                        },
                    ],
                },
                // Summary stats
                statsGrid,
            ],
        };
        root.Attributes["data-slot"] = "arc-block-activity-terrain";
        root.Children.Add(new BlockAnnouncer { Message = _announcement.Value });
        ShowpieceHelpers.ApplyRest(root, Rest);
        return root;
    }

    public static IReadOnlyList<ActivityTerrainMetric> DefaultMetrics { get; } = ActivityTerrainMath.CreateSeededMetrics();
    public static IReadOnlyList<ActivityDaySeries> DefaultDays { get; } = DefaultMetrics[0].Days;

    /// <summary>Creates a deterministic seeded 3-metric week (Visits, Builds, Incidents).</summary>
    public static IReadOnlyList<ActivityTerrainMetric> CreateSeededMetrics(uint seed = 20260302) =>
        ActivityTerrainMath.CreateSeededMetrics(seed);
}
