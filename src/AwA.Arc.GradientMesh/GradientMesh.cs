using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.GradientMesh;

/// <summary>
/// Interactive linear-light mesh gradient editor and live background renderer matching <c>TKCode.Arc.GradientMesh</c> 1:1.
/// Renders smoothstep elliptical radial lobes in linear light over <see cref="BaseColor"/> with deterministic 1:1 film grain,
/// critically-damped springs, OKLab color chases, seamless 20-second Lissajous drift, draggable 44px handles, dashed reach
/// ellipse, canvas onboarding hint, floating frosted-glass inspector with HSV/Hex custom picker, and CSS/PNG export.
/// </summary>
public sealed partial class GradientMesh : Component
{
    private const float CompactBreakpoint = 640f;
    private const float CanvasMinHeight = 280f;
    private const float HandleHitRadius = 22f; // 44px accessible hit target
    private const float HandleDiameter = 22f;
    private const float HandleSelectedDiameter = 26f;
    private const double DoubleClickWindowSeconds = 0.38;
    private const float DoubleClickMaxDistSq = 144f; // 12px
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan FeedbackResetDelay = TimeSpan.FromMilliseconds(1900);
    private static readonly float[] ReachDashes = [4f, 4f];
    private static readonly Stroke s_reachDarkStroke = new(2.5f, dashes: ReachDashes);
    private static readonly Stroke s_reachLightStroke = new(1.25f, dashes: ReachDashes);
    private static readonly Stroke s_accentRingStroke = new(2.25f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);
    private static readonly Stroke s_whiteRingStroke = new(2.5f);
    private static readonly Stroke s_borderStroke = new(1.0f);

    private readonly State<int> _uiRevision = new(0);
    private State<int> _selectedIndex = new(0);
    private readonly State<bool> _hasEdited = new(false);
    private readonly State<bool> _isColorPickerOpen = new(false);
    private readonly State<string?> _copyFeedback = new((string?)null);
    private readonly State<string?> _saveFeedback = new((string?)null);
    private readonly State<bool> _isCompact = new(false);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _spreadTrackRef = new();
    private readonly Ref<Element> _grainTrackRef = new();

    private readonly GradientMeshSimulation _sim = new();
    private readonly List<GradientMeshPoint> _workingPoints = new(8);
    private PathBuilder? _reachOvalBuilder;
    private Action<DrawingSurfacePaintContext>? _drawCanvas;
    private Action? _onFrame;

    private Color _workingBaseColor = GradientMeshDefaults.DefaultBaseColor;
    private double _workingGrain = GradientMeshDefaults.DefaultGrain;
    private bool _workingAnimated = true;
    private bool _initialized;

    // External prop change tracking so live parent updates (e.g. Background mode mood swaps) morph smoothly in OKLab.
    private Color _lastPropBaseColor;
    private IReadOnlyList<GradientMeshPoint>? _lastPropPoints;
    private double _lastPropGrain;
    private bool _lastPropAnimated;
    private bool _lastPropPaused;
    private double _lastPropSpeed;
    private int? _lastPropSelectedIndex;

    private int _hoveredIndex = -1;
    private int _draggingIndex = -1;
    private long _dragPointerId = -1;
    private bool _movedDuringDrag;
    private bool _canvasFocused;
    private int _lastSchemeIndex = -1;
    private float _measuredCanvasWidth;

    private bool _draggingSpread;
    private long _spreadPointerId = -1;
    private bool _draggingGrain;
    private long _grainPointerId = -1;

    private TimeSpan _lastEmptyClickTime = TimeSpan.MinValue;
    private Point _lastEmptyClickPos;

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private IDisposable? _copyFeedbackTimer;
    private IDisposable? _saveFeedbackTimer;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;

    private int _buildCount;

    // --- Public API (100% backwards-compatible + full TKCode.Arc parity) ---

    public GradientMeshMode Mode { get; set; } = GradientMeshMode.Editor;
    public Color BaseColor { get; set; } = GradientMeshDefaults.DefaultBaseColor;
    public IReadOnlyList<GradientMeshPoint>? Points { get; set; }
    public IReadOnlyList<GradientMeshSwatch>? Palette { get; set; }
    public double Grain { get; set; } = GradientMeshDefaults.DefaultGrain;
    public bool IsAnimated { get; set; } = true;
    public bool IsPaused { get; set; }
    public double Speed { get; set; } = GradientMeshDefaults.DefaultSpeed;
    public int MaxPoints { get; set; } = GradientMeshDefaults.DefaultMaxPoints;
    public Color? AccentColor { get; set; }
    public string Hint { get; set; } = GradientMeshDefaults.DefaultHint;
    public string Label { get; set; } = GradientMeshDefaults.DefaultLabel;
    public int? SelectedPointIndex { get; set; }
    public Action<int>? SelectedPointIndexChanged { get; set; }
    public bool ReduceTransparency { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public Action<GradientMeshValue>? OnChanged { get; set; }
    public Action<GradientMeshExportFormat, string?, byte[]?>? OnExported { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Diagnostics & Inspection Properties (useful for tests & programmatic inspection) ---

    /// <summary>Number of times <see cref="Build"/> executed (stays constant during drift/hover/drag animation).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Current normalized drift loop phase in [0, 1).</summary>
    public double CurrentPhase => _sim.Phase;

    /// <summary>Current selected point index (<c>0..N-1</c>), or <c>-1</c> when targeting <see cref="BaseColor"/>.</summary>
    public int CurrentSelectedIndex => _selectedIndex.Peek();

    /// <summary>Currently hovered point index, or <c>-1</c> when none.</summary>
    public int HoveredPointIndex => _hoveredIndex;

    /// <summary>Whether the user has performed at least one edit (dismissing the canvas hint pill).</summary>
    public bool HasEdited => _hasEdited.Peek();

    /// <summary>Whether the custom HSV/Hex color picker popover is currently open.</summary>
    public bool IsColorPickerOpen => _isColorPickerOpen.Peek();

    /// <summary>Most recent screen-reader announcement string.</summary>
    public string LastAnnouncement { get; private set; } = string.Empty;

    private IReadOnlyList<GradientMeshSwatch> EffectivePalette =>
        Palette is { Count: > 0 } custom ? custom : GradientMeshDefaults.DefaultPalette;

    private static bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopLoop();
        _copyFeedbackTimer?.Dispose();
        _copyFeedbackTimer = null;
        _saveFeedbackTimer?.Dispose();
        _saveFeedbackTimer = null;
        if (_draggingIndex >= 0 && _dragPointerId >= 0) _surfaceRef.Current?.ReleasePointerCapture(_dragPointerId);
        if (_draggingSpread && _spreadPointerId >= 0) _spreadTrackRef.Current?.ReleasePointerCapture(_spreadPointerId);
        if (_draggingGrain && _grainPointerId >= 0) _grainTrackRef.Current?.ReleasePointerCapture(_grainPointerId);
        _draggingIndex = -1;
        _draggingSpread = false;
        _draggingGrain = false;
        _sim.Dispose();
    }

    private void EnsureInitializedAndSyncProps(bool building = false)
    {
        void SyncSelection(int index)
        {
            if (index == _selectedIndex.Peek()) return;
            // Public commands also call this method outside Build and must notify subscribers.
            if (building) _selectedIndex = new(index);
            else _selectedIndex.Value = index;
        }

        bool fullMotion = IsFullMotion;
        int clampedMax = Math.Clamp(MaxPoints, GradientMeshDefaults.MinPoints, GradientMeshDefaults.DefaultMaxPoints);

        if (!_initialized)
        {
            _initialized = true;
            _lastPropBaseColor = BaseColor;
            _lastPropPoints = Points;
            _lastPropGrain = Grain;
            _lastPropAnimated = IsAnimated;
            _lastPropPaused = IsPaused;
            _lastPropSpeed = Speed;
            _lastPropSelectedIndex = SelectedPointIndex;

            _workingBaseColor = BaseColor;
            _workingGrain = double.IsFinite(Grain) ? Math.Clamp(Grain, 0.0, 1.0) : GradientMeshDefaults.DefaultGrain;
            _workingAnimated = IsAnimated;

            var src = Points is { Count: > 0 } ? Points : GradientMeshDefaults.CreateDefaultPoints();
            LoadWorkingPoints(src, clampedMax);

            if (SelectedPointIndex is { } sel)
            {
                SyncSelection(CoerceSelection(sel));
            }

            _sim.SetMotionState(_workingAnimated, IsPaused, Speed, fullMotion);
            _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: true, morphBySlot: false, fullMotion);
            return;
        }

        // Detect live external prop updates and morph smoothly!
        bool targetsDirty = false;
        bool morphBySlot = Mode == GradientMeshMode.Background;

        if (!GradientMeshDefaults.SameRgb(_lastPropBaseColor, BaseColor))
        {
            _lastPropBaseColor = BaseColor;
            _workingBaseColor = BaseColor;
            targetsDirty = true;
        }
        if (!ReferenceEquals(_lastPropPoints, Points))
        {
            _lastPropPoints = Points;
            var src = Points is { Count: > 0 } ? Points : GradientMeshDefaults.CreateDefaultPoints();
            LoadWorkingPoints(src, clampedMax);
            int coerced = CoerceSelection(_selectedIndex.Peek());
            SyncSelection(coerced);
            targetsDirty = true;
        }
        if (Math.Abs(_lastPropGrain - Grain) > 1e-6)
        {
            _lastPropGrain = Grain;
            _workingGrain = double.IsFinite(Grain) ? Math.Clamp(Grain, 0.0, 1.0) : GradientMeshDefaults.DefaultGrain;
            targetsDirty = true;
        }
        if (_lastPropAnimated != IsAnimated || _lastPropPaused != IsPaused || Math.Abs(_lastPropSpeed - Speed) > 1e-6)
        {
            _lastPropAnimated = IsAnimated;
            _lastPropPaused = IsPaused;
            _lastPropSpeed = Speed;
            _workingAnimated = IsAnimated;
            _sim.SetMotionState(_workingAnimated, IsPaused, Speed, fullMotion);
            InvalidateCanvas();
        }
        if (_lastPropSelectedIndex != SelectedPointIndex && SelectedPointIndex is { } nextSel)
        {
            _lastPropSelectedIndex = SelectedPointIndex;
            int coerced = CoerceSelection(nextSel);
            SyncSelection(coerced);
        }
        if (_workingPoints.Count > clampedMax)
        {
            _workingPoints.RemoveRange(clampedMax, _workingPoints.Count - clampedMax);
            int coerced = CoerceSelection(_selectedIndex.Peek());
            SyncSelection(coerced);
            targetsDirty = true;
        }

        if (targetsDirty)
        {
            _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot, fullMotion);
            InvalidateCanvas();
        }
    }

    private void LoadWorkingPoints(IReadOnlyList<GradientMeshPoint> source, int maxPoints)
    {
        _workingPoints.Clear();
        int limit = Math.Min(source.Count, maxPoints);
        var palette = EffectivePalette;
        for (int i = 0; i < limit; i++)
        {
            var pt = source[i].Clone();
            if (string.IsNullOrWhiteSpace(pt.Name))
            {
                pt.Name = GradientMeshDefaults.ResolveName(pt.Color, palette);
            }
            _workingPoints.Add(pt);
        }
    }

    private int CoerceSelection(int value)
    {
        if (value < 0 || _workingPoints.Count == 0) return -1;
        return Math.Min(value, _workingPoints.Count - 1);
    }

    // --- Public Imperative API ---

    /// <summary>Returns an immutable snapshot of the current mesh design.</summary>
    public GradientMeshValue GetSnapshot()
    {
        EnsureInitializedAndSyncProps();
        var palette = EffectivePalette;
        var copy = new GradientMeshPoint[_workingPoints.Count];
        for (int i = 0; i < _workingPoints.Count; i++)
        {
            var pt = _workingPoints[i].Clone();
            if (string.IsNullOrWhiteSpace(pt.Name)) pt.Name = GradientMeshDefaults.ResolveName(pt.Color, palette);
            copy[i] = pt;
        }
        return new GradientMeshValue(_workingBaseColor, _workingGrain, _workingAnimated, copy);
    }

    /// <summary>Generates CSS reproducing the current mesh gradient, optional seamless drift keyframes, and SVG film grain.</summary>
    public string ExportCss()
    {
        EnsureInitializedAndSyncProps();
        string css = GradientMeshExporter.GenerateCss(_workingBaseColor, _workingPoints, _workingGrain, _workingAnimated, Speed);
        CopyToClipboardSafe(css);
        OnExported?.Invoke(GradientMeshExportFormat.Css, css, null);
        ShowCopyFeedback("Copied");
        Announce("CSS copied to clipboard.");
        return css;
    }

    /// <summary>Renders and encodes the current mesh gradient (at live drift phase) into a valid 24-bit RGB PNG byte array.</summary>
    public byte[] ExportPngBytes(int width = 800, int height = 500)
    {
        EnsureInitializedAndSyncProps();
        Span<GradientMeshRenderPoint> snapshot = stackalloc GradientMeshRenderPoint[16];
        int count = _sim.CaptureRenderSnapshot(snapshot, out var baseColor, out float grain);
        byte[] bytes = GradientMeshExporter.EncodePng(width, height, baseColor, snapshot[..count], grain);
        OnExported?.Invoke(GradientMeshExportFormat.Png, null, bytes);
        ShowSaveFeedback("Saved");
        Announce("PNG image saved.");
        return bytes;
    }

    /// <summary>Replaces the current mesh with a curated, OKLCH-jittered random composition and morphs smoothly into place.</summary>
    public void Randomize(Random? random = null)
    {
        EnsureInitializedAndSyncProps();
        var (baseC, pts, grain, scheme) = GradientMeshDefaults.GenerateRandomDesign(MaxPoints, _lastSchemeIndex, EffectivePalette, random);
        _lastSchemeIndex = scheme;
        _workingBaseColor = baseC;
        _workingPoints.Clear();
        _workingPoints.AddRange(pts);
        _workingGrain = grain;

        int nextSel = _selectedIndex.Peek();
        if (nextSel >= _workingPoints.Count) nextSel = _workingPoints.Count - 1;
        SetSelectionInternal(nextSel);
        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: true, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce(string.Create(CultureInfo.InvariantCulture, $"Randomized mesh with {_workingPoints.Count} points."));
    }

    /// <summary>Applies a curated <see cref="GradientMeshPreset"/>, morphing points by slot in OKLab.</summary>
    public void ApplyPreset(GradientMeshPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        EnsureInitializedAndSyncProps();
        int clampedMax = Math.Clamp(MaxPoints, GradientMeshDefaults.MinPoints, GradientMeshDefaults.DefaultMaxPoints);
        _workingBaseColor = preset.BaseColor;
        _workingGrain = Math.Clamp(preset.Grain, 0.0, 1.0);
        LoadWorkingPoints(preset.Points, clampedMax);
        SetSelectionInternal(CoerceSelection(_selectedIndex.Peek()));
        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: true, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce($"Applied {preset.Name} preset.");
    }

    /// <summary>Adds a color point at normalized (<paramref name="x"/>, <paramref name="y"/>) if under <see cref="MaxPoints"/>.</summary>
    public bool AddPoint(double x, double y, Color? color = null)
        => AddPoint(x, y, color, spread: 0.58, name: null);

    /// <summary>Adds a color point with explicit spread and accessible name if under <see cref="MaxPoints"/>.</summary>
    public bool AddPoint(double x, double y, Color? color, double spread, string? name = null)
    {
        EnsureInitializedAndSyncProps();
        int max = Math.Clamp(MaxPoints, GradientMeshDefaults.MinPoints, GradientMeshDefaults.DefaultMaxPoints);
        if (_workingPoints.Count >= max)
        {
            Announce(string.Create(CultureInfo.InvariantCulture, $"Maximum of {max} points reached."));
            return false;
        }
        var palette = EffectivePalette;
        var resolvedColor = color ?? PickNextSwatchColor(palette);
        string resolvedName = string.IsNullOrWhiteSpace(name)
            ? GradientMeshDefaults.ResolveName(resolvedColor, palette)
            : name;
        var pt = new GradientMeshPoint(
            resolvedColor,
            GradientMeshPoint.ClampCoordinate(x),
            GradientMeshPoint.ClampCoordinate(y),
            GradientMeshPoint.ClampSpread(spread),
            resolvedName);
        _workingPoints.Add(pt);
        int newIdx = _workingPoints.Count - 1;
        SetSelectionInternal(newIdx);
        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce(string.Create(CultureInfo.InvariantCulture, $"Added point {newIdx + 1}, {resolvedName}, at {(int)Math.Round(pt.X * 100)}%, {(int)Math.Round(pt.Y * 100)}%."));
        return true;
    }

    /// <summary>Removes the point at <paramref name="index"/> when more than two points remain.</summary>
    public bool RemovePoint(int index)
    {
        EnsureInitializedAndSyncProps();
        if (_workingPoints.Count <= GradientMeshDefaults.MinPoints || (uint)index >= (uint)_workingPoints.Count) return false;
        _workingPoints.RemoveAt(index);

        if (_hoveredIndex == index) _hoveredIndex = -1;
        else if (_hoveredIndex > index) _hoveredIndex--;

        int nextSel = _selectedIndex.Peek();
        if (nextSel == index) nextSel = Math.Min(index, _workingPoints.Count - 1);
        else if (nextSel > index) nextSel--;
        SetSelectionInternal(nextSel);

        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce(string.Create(CultureInfo.InvariantCulture, $"Removed point {index + 1}. {_workingPoints.Count} points remaining."));
        return true;
    }

    /// <summary>Removes the point with the matching <see cref="GradientMeshPoint.Id"/> when more than two points remain.</summary>
    public bool RemovePoint(string id)
    {
        EnsureInitializedAndSyncProps();
        if (string.IsNullOrWhiteSpace(id)) return false;
        for (int i = 0; i < _workingPoints.Count; i++)
        {
            if (string.Equals(_workingPoints[i].Id, id, StringComparison.Ordinal)) return RemovePoint(i);
        }
        return false;
    }

    /// <summary>Selects a specific point handle by index.</summary>
    public void SelectPoint(int index)
    {
        EnsureInitializedAndSyncProps();
        if ((uint)index < (uint)_workingPoints.Count)
        {
            SetSelectionInternal(index);
            InvalidateCanvas();
        }
    }

    /// <summary>Targets <see cref="BaseColor"/> (<c>SelectedPointIndex = -1</c>).</summary>
    public void SelectBase()
    {
        EnsureInitializedAndSyncProps();
        SetSelectionInternal(-1);
        InvalidateCanvas();
    }

    /// <summary>Sets the spread of the point at <paramref name="index"/>.</summary>
    public void SetPointSpread(int index, double spread)
    {
        EnsureInitializedAndSyncProps();
        if ((uint)index >= (uint)_workingPoints.Count) return;
        double clamped = GradientMeshPoint.ClampSpread(spread);
        if (Math.Abs(clamped - _workingPoints[index].Spread) < 1e-5) return;
        _workingPoints[index].Spread = clamped;
        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce(string.Create(CultureInfo.InvariantCulture, $"Point {index + 1} spread {(int)Math.Round(clamped * 100)}%."));
    }

    /// <summary>Sets the film grain intensity (0..1).</summary>
    public void SetGrain(double grain)
    {
        EnsureInitializedAndSyncProps();
        double clamped = Math.Clamp(grain, 0.0, 1.0);
        if (Math.Abs(clamped - _workingGrain) < 1e-4) return;
        _workingGrain = clamped;
        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce(string.Create(CultureInfo.InvariantCulture, $"Grain {(int)Math.Round(clamped * 100)}%."));
    }

    /// <summary>Enables or disables the seamless 20-second Lissajous drift loop.</summary>
    public void SetAnimated(bool animated)
    {
        EnsureInitializedAndSyncProps();
        if (!IsFullMotion || animated == _workingAnimated) return;
        _workingAnimated = animated;
        _sim.SetMotionState(_workingAnimated, IsPaused, Speed, IsFullMotion);
        MarkEdited();
        EnsureLoopOrStop();
        InvalidateCanvas();
        BumpInspectorAndNotify();
        Announce(animated ? "Drift animation enabled." : "Drift animation paused.");
    }

    /// <summary>Opens or closes the custom HSV/Hex color picker popover.</summary>
    public void SetColorPickerOpen(bool open)
    {
        EnsureInitializedAndSyncProps();
        if (_isColorPickerOpen.Peek() != open)
        {
            _isColorPickerOpen.Value = open;
        }
    }

    /// <summary>Applies a color to the currently selected point (or <see cref="BaseColor"/> when Base is targeted).</summary>
    public void ApplyColorToTarget(Color color, string? swatchName = null)
    {
        EnsureInitializedAndSyncProps();
        var palette = EffectivePalette;
        string resolvedName = string.IsNullOrWhiteSpace(swatchName)
            ? GradientMeshDefaults.ResolveName(color, palette)
            : swatchName;
        int sel = _selectedIndex.Peek();
        if (sel >= 0 && sel < _workingPoints.Count)
        {
            var pt = _workingPoints[sel];
            if (GradientMeshDefaults.SameRgb(pt.Color, color)) return;
            pt.Color = color;
            pt.Name = resolvedName;
            MarkEdited();
            _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
            EnsureLoopOrStop();
            InvalidateCanvas();
            BumpInspectorAndNotify();
            Announce(string.Create(CultureInfo.InvariantCulture, $"Point {sel + 1} color set to {resolvedName}."));
        }
        else
        {
            if (GradientMeshDefaults.SameRgb(_workingBaseColor, color)) return;
            _workingBaseColor = color;
            MarkEdited();
            _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
            EnsureLoopOrStop();
            InvalidateCanvas();
            BumpInspectorAndNotify();
            Announce($"Base color set to {resolvedName}.");
        }
    }

    // --- Build ---

    protected override Node Build()
    {
        _buildCount++;
        EnsureInitializedAndSyncProps(building: true);
        _ = _uiRevision.Value;
        var tokens = ArcThemeManager.Tokens;
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        bool isEditor = Mode == GradientMeshMode.Editor;
        int selected = CoerceSelection(_selectedIndex.Value);
        bool hasEdited = _hasEdited.Value;
        bool colorPickerOpen = _isColorPickerOpen.Value;
        string? copyFeedback = _copyFeedback.Value;
        string? saveFeedback = _saveFeedback.Value;

        _sim.SetMotionState(_workingAnimated, IsPaused, Speed, fullMotion);

        UseEffect(() =>
        {
            EnsureLoopOrStop();
            return null;
        }, _workingAnimated, IsPaused, Speed, fullMotion);

        bool explicitWidth = float.IsFinite(Width) && Width > 0f;
        bool explicitHeight = float.IsFinite(Height) && Height > 0f;
        float resolvedExplicitW = explicitWidth ? Math.Clamp(Width, 120f, 1920f) : 0f;
        float resolvedExplicitH = explicitHeight ? Math.Clamp(Height, 90f, 1200f) : 0f;

        bool compact = explicitWidth
            ? resolvedExplicitW < CompactBreakpoint
            : (_measuredCanvasWidth > 0f ? _measuredCanvasWidth < CompactBreakpoint : _isCompact.Value);

        var surface = new DrawingSurface(_drawCanvas ??= DrawCanvas)
        {
            Ref = _surfaceRef,
            Measure = isEditor && !explicitHeight
                ? ctx => MeasureEditorStage(ctx, explicitWidth ? resolvedExplicitW : (float?)null)
                : null,
            Width = explicitWidth ? resolvedExplicitW : (isEditor ? null : (float?)null),
            Height = explicitHeight ? resolvedExplicitH : null,
            ClipToBounds = true,
            TabIndex = isEditor ? 0 : null,
            Class = isEditor ? "block w-full outline-none cursor-grab" : "block w-full h-full pointer-events-none",
            Style = BuildSurfaceStyle(isEditor, explicitWidth, explicitHeight, resolvedExplicitW, resolvedExplicitH),
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 0f)
                {
                    _measuredCanvasWidth = box.Width;
                    if (!explicitWidth && isEditor)
                    {
                        bool nextCompact = box.Width < CompactBreakpoint;
                        if (nextCompact != _isCompact.Peek())
                        {
                            _isCompact.Value = nextCompact;
                        }
                    }
                }
            },
            OnPointerDown = isEditor ? OnCanvasPointerDown : null,
            OnPointerMove = isEditor ? OnCanvasPointerMove : null,
            OnPointerUp = isEditor ? OnCanvasPointerUp : null,
            OnPointerCancel = isEditor ? OnCanvasPointerUp : null,
            OnPointerLeave = isEditor ? OnCanvasPointerLeave : null,
            OnWheel = isEditor ? OnCanvasWheel : null,
            OnKeyDown = isEditor ? OnCanvasKeyDown : null,
            OnFocus = isEditor ? _ => { _canvasFocused = true; InvalidateCanvas(); } : null,
            OnBlur = isEditor ? _ => { _canvasFocused = false; InvalidateCanvas(); } : null,
        };
        surface.Attributes["data-slot"] = "arc-gradient-mesh-canvas";
        if (isEditor)
        {
            surface.Attributes["role"] = "img";
            surface.Attributes["aria-label"] = BuildCanvasAccessibleDescription();
        }
        else
        {
            surface.Attributes["aria-hidden"] = "true";
        }

        if (!isEditor)
        {
            var bgStyle = new StringBuilder();
            if (explicitWidth) bgStyle.Append(CultureInfo.InvariantCulture, $"width: {resolvedExplicitW:0.##}px;");
            if (explicitHeight) bgStyle.Append(CultureInfo.InvariantCulture, $" height: {resolvedExplicitH:0.##}px;");

            var bgRoot = new Div
            {
                Style = bgStyle.Length > 0 ? bgStyle.ToString() : "width: 100%; height: 100%;",
                Children = [surface],
            };
            bgRoot.Attributes["data-slot"] = "arc-gradient-mesh";
            bgRoot.Attributes["data-mode"] = "background";
            bgRoot.Attributes["aria-hidden"] = "true";
            if (Rest is { Count: > 0 }) bgRoot.MergeAttributes(Rest);
            bgRoot.Class = TailwindMerge.Cn("relative overflow-hidden pointer-events-none", bgRoot.Class.Text, Class);
            return bgRoot;
        }

        // --- Editor Mode ---
        var stageChildren = new NodeList { surface };

        // Canvas onboarding hint pill (top-center, hidden once edited or if Hint is empty)
        bool showHint = !hasEdited && !string.IsNullOrWhiteSpace(Hint);
        if (showHint)
        {
            Color hintBg = ArcColor.WithOpacity(tokens.Surface, 0.78);
            Color hintBorder = tokens.IsDark ? new Color(1f, 1f, 1f, 56f / 255f) : new Color(1f, 1f, 1f, 205f / 255f);
            var hintPill = new Div
            {
                Class = "pointer-events-none absolute top-[14px] left-1/2 -translate-x-1/2 rounded-pill px-3 py-1.5 text-xs font-medium text-foreground shadow-resting whitespace-nowrap",
                Style = string.Create(
                    CultureInfo.InvariantCulture,
                    $"background-color: {ToCssRgba(hintBg)}; border: 1px solid {ToCssRgba(hintBorder)};"),
                Children = [new UIText(Hint)],
            };
            hintPill.Attributes["data-slot"] = "arc-gradient-mesh-hint";
            stageChildren.Add(hintPill);
        }

        var inspectorNode = BuildInspector(tokens, selected, compact, fullMotion, colorPickerOpen, copyFeedback, saveFeedback);

        if (!compact)
        {
            var floatingHost = new Div
            {
                Class = "absolute inset-x-[14px] bottom-[14px] z-20 flex justify-center pointer-events-none",
                Children =
                [
                    new Div
                    {
                        Class = "pointer-events-auto relative",
                        Children = [inspectorNode],
                    },
                ],
            };
            floatingHost.Attributes["data-slot"] = "arc-gradient-mesh-floating-inspector";
            stageChildren.Add(floatingHost);
        }

        var frameStyle = new StringBuilder();
        if (explicitWidth) frameStyle.Append(CultureInfo.InvariantCulture, $"width: {resolvedExplicitW:0.##}px;");
        if (explicitHeight) frameStyle.Append(CultureInfo.InvariantCulture, $" height: {resolvedExplicitH:0.##}px;");

        var frame = new Div
        {
            Class = "relative w-full overflow-hidden rounded-panel border border-border shadow-resting",
            Style = frameStyle.Length > 0 ? frameStyle.ToString() : null,
            Children = stageChildren,
        };
        frame.Attributes["data-slot"] = "arc-gradient-mesh-frame";

        var rootChildren = new NodeList { frame };
        if (compact)
        {
            var dockedHost = new Div
            {
                Class = "mt-2.5 w-full",
                Children = [inspectorNode],
            };
            dockedHost.Attributes["data-slot"] = "arc-gradient-mesh-docked-inspector";
            rootChildren.Add(dockedHost);
        }

        var rootStyle = explicitWidth
            ? string.Create(CultureInfo.InvariantCulture, $"width: {resolvedExplicitW:0.##}px;")
            : null;

        var root = new Div
        {
            Role = Role.Group,
            Style = rootStyle,
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-gradient-mesh";
        root.Attributes["data-mode"] = "editor";
        root.Attributes["data-compact"] = compact ? "true" : "false";
        root.Attributes["data-has-edited"] = hasEdited ? "true" : "false";
        root.Attributes["aria-label"] = string.IsNullOrWhiteSpace(Label) ? GradientMeshDefaults.DefaultLabel : Label;
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn(
            explicitWidth ? "inline-flex flex-col select-none" : "flex w-full flex-col select-none",
            root.Class.Text,
            Class);
        return root;
    }

    private static Size MeasureEditorStage(DrawingSurfaceMeasureContext ctx, float? explicitWidth)
    {
        float availW = explicitWidth
            ?? (ctx.Constraints.Width.IsDefinite && ctx.Constraints.Width.Value > 0f ? ctx.Constraints.Width.Value : 720f);
        float w = Math.Clamp(availW, 200f, 1920f);
        float ratioH = w < CompactBreakpoint ? w : w * (9f / 16f);
        float h = MathF.Max(CanvasMinHeight, ratioH);
        return new Size(w, h);
    }

    private static string? BuildSurfaceStyle(bool isEditor, bool explicitW, bool explicitH, float w, float h)
    {
        if (!isEditor)
        {
            if (explicitW || explicitH)
            {
                var sb = new StringBuilder();
                if (explicitW) sb.Append(CultureInfo.InvariantCulture, $"width: {w:0.##}px;");
                if (explicitH) sb.Append(CultureInfo.InvariantCulture, $" height: {h:0.##}px;");
                return sb.ToString();
            }
            return "width: 100%; height: 100%;";
        }
        if (explicitW || explicitH)
        {
            var sb = new StringBuilder();
            if (explicitW) sb.Append(CultureInfo.InvariantCulture, $"width: {w:0.##}px;");
            if (explicitH) sb.Append(CultureInfo.InvariantCulture, $" height: {h:0.##}px;");
            return sb.ToString();
        }
        return null;
    }

    // --- Floating Frosted-Glass Inspector (1:1 TKCode.Arc GradientMeshInspector) ---

    private Node BuildInspector(
        ArcDesignTokens tokens,
        int selected,
        bool compact,
        bool fullMotion,
        bool colorPickerOpen,
        string? copyFeedback,
        string? saveFeedback)
    {
        bool hasPoint = selected >= 0 && selected < _workingPoints.Count;
        var targetColor = hasPoint ? _workingPoints[selected].Color : _workingBaseColor;
        string targetName = hasPoint ? string.Create(CultureInfo.InvariantCulture, $"Point {selected + 1}") : "Base";
        string targetHex = GradientMeshDefaults.ToHex(targetColor);
        var accent = ResolveAccentColor(tokens);
        var palette = EffectivePalette;

        // Row 1: Target toggle button
        var targetChip = new Div
        {
            Class = "shrink-0 rounded-pill border border-border-strong",
            Style = $"width: 12px; height: 12px; background-color: {targetHex};",
        };
        var targetBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "min-h-[28px] h-[28px] px-2 text-xs text-foreground",
            Rest = new AttributeDictionary
            {
                ["data-mesh-action"] = "target",
                ["aria-label"] = hasPoint
                    ? $"Editing Point {selected + 1}. Activate to switch to Base."
                    : "Editing Base color. Activate to switch to Point 1.",
            },
            OnClick = _ =>
            {
                if (_selectedIndex.Peek() >= 0) SelectBase();
                else if (_workingPoints.Count > 0) SelectPoint(0);
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    Children =
                    [
                        targetChip,
                        new UIText(targetName) { Class = "text-xs font-medium text-foreground" },
                    ],
                },
            ],
        };

        // Row 1: 9-swatch radio group
        var swatchBar = new Div
        {
            Class = compact ? "flex flex-wrap items-center gap-1 mt-1.5" : "flex flex-wrap items-center gap-0.5 mx-1.5",
        };
        swatchBar.Attributes["role"] = "radiogroup";
        swatchBar.Attributes["data-slot"] = "arc-gradient-mesh-swatches";
        swatchBar.Attributes["aria-label"] = $"{targetName} color";

        string accentHex = GradientMeshDefaults.ToHex(accent);
        string rimRgba = ToCssRgba(ArcColor.WithOpacity(tokens.Foreground, 0.22));
        string surfaceRgba = ToCssRgba(tokens.Surface);
        for (int i = 0; i < palette.Count; i++)
        {
            var sw = palette[i];
            bool activeSwatch = GradientMeshDefaults.SameRgb(sw.Color, targetColor);
            string ringStyle = activeSwatch
                ? $" box-shadow: 0 0 0 2px {surfaceRgba}, 0 0 0 4px {accentHex};"
                : string.Empty;
            var dot = new Div
            {
                Class = "pointer-events-none rounded-pill",
                Style = $"width: 18px; height: 18px; background-color: {sw.Hex}; border: 1px solid {rimRgba};{ringStyle}",
            };
            var swBtn = new UIButton
            {
                Role = Role.Radio,
                Class = "inline-flex items-center justify-center rounded-pill border-0 bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = "width: 24px; height: 24px;",
                OnClick = _ => ApplyColorToTarget(sw.Color, sw.Name),
                Children = [dot],
            };
            swBtn.Attributes["type"] = "button";
            swBtn.Attributes["aria-label"] = sw.Name;
            swBtn.Attributes["aria-checked"] = activeSwatch ? "true" : "false";
            swBtn.Attributes["data-slot"] = "arc-gradient-mesh-swatch";
            swatchBar.Children.Add(swBtn);
        }

        // Row 1: Custom HSV color button (+ popover) & Remove point button
        var customBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            IsPressScaleEnabled = false,
            Class = "min-h-[28px] h-[28px] w-[28px] px-0 text-foreground",
            Rest = new AttributeDictionary
            {
                ["data-mesh-action"] = "custom-color",
                ["aria-label"] = $"Custom color for {targetName}",
            },
            OnClick = _ => _isColorPickerOpen.Value = !_isColorPickerOpen.Peek(),
            Children = [MakeIcon(ArcIcons.Palette, 15)],
        };

        var trailingBtns = new NodeList { customBtn };
        if (hasPoint)
        {
            bool canRemove = _workingPoints.Count > GradientMeshDefaults.MinPoints;
            var removeBtn = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                Disabled = !canRemove,
                Class = "min-h-[28px] h-[28px] w-[28px] px-0 text-foreground",
                Rest = new AttributeDictionary
                {
                    ["data-mesh-action"] = "remove",
                    ["aria-label"] = $"Remove point {selected + 1}",
                },
                OnClick = _ => RemovePoint(selected),
                Children = [MakeIcon(ArcIcons.Trash2, 15)],
            };
            trailingBtns.Add(removeBtn);
        }

        var trailingGroup = new Div
        {
            Class = "relative flex items-center gap-1 shrink-0",
            Children = trailingBtns,
        };

        Node row1;
        if (compact)
        {
            var topHeader = new Div
            {
                Class = "flex w-full items-center justify-between gap-2",
                Children = [targetBtn, trailingGroup],
            };
            row1 = new Div
            {
                Class = "flex w-full flex-col",
                Children = [topHeader, swatchBar],
            };
        }
        else
        {
            row1 = new Div
            {
                Class = "flex w-full items-center justify-between gap-1",
                Children = [targetBtn, swatchBar, trailingGroup],
            };
        }

        // Divider
        Color dividerColor = ArcColor.WithOpacity(tokens.Foreground, tokens.IsDark ? 0.16 : 0.12);
        var divider = new Div
        {
            Class = "w-full pointer-events-none",
            Style = $"height: 1px; background-color: {ToCssRgba(dividerColor)};",
        };

        // Row 2: Spread slider, Grain slider, Drift switch, Randomize, Export CSS, Save PNG
        var row2Children = new NodeList();

        if (hasPoint)
        {
            double spread = GradientMeshPoint.ClampSpread(_workingPoints[selected].Spread);
            row2Children.Add(BuildCompactSliderGroup(
                "Spread",
                spread,
                GradientMeshDefaults.MinSpread,
                GradientMeshDefaults.MaxSpread,
                0.05,
                string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(spread * 100)}%"),
                _spreadTrackRef,
                tokens,
                v => SetPointSpread(selected, v),
                isSpread: true,
                $"Point {selected + 1} spread",
                "arc-gradient-mesh-spread-slider"));
        }

        double grain = Math.Clamp(_workingGrain, 0.0, 1.0);
        row2Children.Add(BuildCompactSliderGroup(
            "Grain",
            grain,
            0.0,
            1.0,
            0.05,
            string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(grain * 100)}%"),
            _grainTrackRef,
            tokens,
            SetGrain,
            isSpread: false,
            "Film grain",
            "arc-gradient-mesh-grain-slider"));

        var driftSwitch = new ArcSwitch
        {
            Checked = fullMotion && _workingAnimated,
            Disabled = !fullMotion,
            CheckedChanged = SetAnimated,
            Rest = new AttributeDictionary
            {
                ["aria-label"] = "Drift animation",
                ["data-mesh-action"] = "drift",
            },
        };

        row2Children.Add(new Div
        {
            Class = "flex items-center gap-1.5 shrink-0",
            Children =
            [
                new UIText("Drift") { Class = "text-xs font-medium text-secondary select-none" },
                driftSwitch,
            ],
        });

        var randomizeBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "min-h-[28px] h-[28px] px-2 text-xs text-foreground gap-1",
            Rest = new AttributeDictionary { ["data-mesh-action"] = "randomize" },
            OnClick = _ => Randomize(),
            Children =
            [
                MakeIcon(ArcIcons.Sparkles, 13),
                new UIText("Randomize"),
            ],
        };

        string copyLabel = copyFeedback ?? "Export CSS";
        var copyIcon = copyFeedback is not null ? ArcIcons.Check : ArcIcons.Copy;
        var copyCssBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "min-h-[28px] h-[28px] px-2 text-xs text-foreground gap-1",
            Rest = new AttributeDictionary { ["data-mesh-action"] = "copy-css" },
            OnClick = _ev => ExportCss(),
            Children =
            [
                MakeIcon(copyIcon, 13),
                new UIText(copyLabel),
            ],
        };

        string saveLabel = saveFeedback ?? "Save PNG";
        var saveIcon = saveFeedback is not null ? ArcIcons.Check : ArcIcons.Download;
        var savePngBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Class = "min-h-[28px] h-[28px] px-2 text-xs gap-1",
            Rest = new AttributeDictionary { ["data-mesh-action"] = "save-png" },
            OnClick = _ev => ExportPngBytes(width: 2400, height: 1600),
            Children =
            [
                MakeIcon(saveIcon, 13),
                new UIText(saveLabel),
            ],
        };

        row2Children.Add(new Div
        {
            Class = "flex flex-wrap items-center gap-1 shrink-0",
            Children = [randomizeBtn, copyCssBtn, savePngBtn],
        });

        var row2 = new Div
        {
            Class = "flex flex-wrap items-center gap-x-2.5 gap-y-1.5",
            Children = row2Children,
        };

        var innerStack = new Div
        {
            Class = "relative z-10 flex flex-col gap-2",
            Style = compact ? "padding: 10px 12px;" : "padding: 8px 12px;",
            Children = [row1, divider, row2],
        };

        // Frosted-glass backdrop DrawingSurface (or opaque solid card when docked / ReduceTransparency)
        bool useFrost = !compact && !ReduceTransparency;
        var glassSurface = new DrawingSurface(ctx => DrawGlassBackdrop(ctx, useFrost, tokens))
        {
            ClipToBounds = false,
            PaintVersion = (useFrost ? 1 : 0) | (tokens.IsDark ? 2 : 0),
            Class = "pointer-events-none absolute inset-0 block w-full h-full",
        };
        glassSurface.Attributes["data-slot"] = "arc-gradient-mesh-glass";

        var inspectorChildren = new NodeList { glassSurface, innerStack };

        // Floating HSV/Hex color picker popover positioned cleanly above the inspector bar
        if (colorPickerOpen)
        {
            var pickerHost = new Div
            {
                Class = "absolute right-0 z-30",
                Style = "bottom: calc(100% + 10px);",
                Children =
                [
                    new GradientMeshColorPicker
                    {
                        Value = targetColor,
                        OnColorChanged = c => ApplyColorToTarget(c, null),
                        OnDone = () => _isColorPickerOpen.Value = false,
                    },
                ],
            };
            inspectorChildren.Add(pickerHost);
        }

        var inspectorRoot = new Div
        {
            Class = compact
                ? "relative w-full rounded-panel shadow-resting"
                : "relative rounded-panel shadow-floating",
            Children = inspectorChildren,
        };
        inspectorRoot.Attributes["data-slot"] = "arc-gradient-mesh-inspector";
        inspectorRoot.Attributes["data-frosted"] = useFrost ? "true" : "false";
        return inspectorRoot;
    }

    private Node BuildCompactSliderGroup(
        string label,
        double value,
        double min,
        double max,
        double step,
        string formattedValue,
        Ref<Element> trackRef,
        ArcDesignTokens tokens,
        Action<double> onChanged,
        bool isSpread,
        string ariaLabel,
        string slot)
    {
        double fraction = max > min ? Math.Clamp((value - min) / (max - min), 0.0, 1.0) : 0.0;
        string pct = (fraction * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";

        void ApplyPointer(Point pos)
        {
            if (trackRef.Current is not { } el) return;
            var rect = el.GetBoundingClientRect();
            if (rect.Width <= 0f) return;
            double f = Math.Clamp((pos.X - rect.Left) / rect.Width, 0.0, 1.0);
            double raw = min + f * (max - min);
            double snapped = Math.Clamp(Math.Round(raw / step) * step, min, max);
            onChanged(snapped);
        }

        var track = new Div
        {
            Ref = trackRef,
            Role = Role.Slider,
            TabIndex = 0,
            Class = "relative flex h-6 items-center cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill",
            Style = "width: 64px;",
            OnPointerDown = e =>
            {
                if (trackRef.Current is not { } el) return;
                e.StopPropagation();
                if (isSpread) { _draggingSpread = true; _spreadPointerId = e.PointerId; }
                else { _draggingGrain = true; _grainPointerId = e.PointerId; }
                el.SetPointerCapture(e.PointerId);
                ApplyPointer(e.Position);
            },
            OnPointerMove = e =>
            {
                bool active = isSpread ? _draggingSpread : _draggingGrain;
                if (!active) return;
                e.StopPropagation();
                ApplyPointer(e.Position);
            },
            OnPointerUp = e =>
            {
                bool active = isSpread ? _draggingSpread : _draggingGrain;
                if (!active) return;
                if (isSpread) { _draggingSpread = false; _spreadPointerId = -1; }
                else { _draggingGrain = false; _grainPointerId = -1; }
                trackRef.Current?.ReleasePointerCapture(e.PointerId);
            },
            OnPointerCancel = e =>
            {
                if (isSpread) { _draggingSpread = false; _spreadPointerId = -1; }
                else { _draggingGrain = false; _grainPointerId = -1; }
                trackRef.Current?.ReleasePointerCapture(e.PointerId);
            },
            OnKeyDown = e =>
            {
                double delta = e.Key switch
                {
                    "ArrowRight" or "ArrowUp" => step,
                    "ArrowLeft" or "ArrowDown" => -step,
                    "PageUp" => step * 3,
                    "PageDown" => -step * 3,
                    _ => 0.0,
                };
                if (Math.Abs(delta) < 1e-6) return;
                e.PreventDefault();
                onChanged(Math.Clamp(value + delta, min, max));
            },
            Children =
            [
                // Track bar (4px height)
                new Div
                {
                    Class = "pointer-events-none relative w-full overflow-hidden rounded-pill bg-control-track",
                    Style = "height: 4px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "absolute inset-y-0 left-0 rounded-pill bg-control-fill",
                            Style = $"width: {pct};",
                        },
                    ],
                },
                // 14px circular thumb
                new Div
                {
                    Class = "pointer-events-none absolute top-1/2 rounded-pill border border-border-subtle bg-control-thumb shadow-thumb",
                    Style = $"left: {pct}; width: 14px; height: 14px; transform: translate(-50%, -50%);",
                },
            ],
        };
        track.Attributes["data-slot"] = slot;
        track.Attributes["aria-label"] = ariaLabel;
        track.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        track.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        track.Attributes["aria-valuenow"] = value.ToString("R", CultureInfo.InvariantCulture);

        return new Div
        {
            Class = "flex items-center gap-1.5 shrink-0",
            Children =
            [
                new UIText(label) { Class = "text-xs font-medium text-secondary select-none" },
                track,
                new UIText(formattedValue)
                {
                    Class = "font-mono text-xs text-secondary select-none",
                    Style = "width: 32px;",
                },
            ],
        };
    }

    private static Node MakeIcon(AwAUI.Svg.SvgDocument doc, float size)
        => new UISvg(doc)
        {
            Class = "pointer-events-none shrink-0",
            Style = string.Create(CultureInfo.InvariantCulture, $"width: {size:0.##}px; height: {size:0.##}px;"),
        };

    // --- Canvas Drawing (Zero DOM Rebuilds) ---

    private void DrawCanvas(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        // 1. Bilinear-upscaled linear-light mesh gradient bitmap
        var bmp = _sim.GetOrRenderBitmap(bounds.Width, bounds.Height);
        if (bmp is not null)
        {
            dc.DrawImage(bmp, bounds, ImageSampling.Linear, 1f);
        }
        else
        {
            dc.FillRect(bounds, _sim.CurrentBaseColor);
        }

        // 2. Crisp 1:1 display-pixel deterministic triangular-PDF film grain overlay
        double currentGrain = _sim.CurrentGrain;
        if (currentGrain > 0.002)
        {
            float grainOpacity = (float)Math.Clamp(currentGrain * 0.22, 0.0, 0.30);
            var grainTile = GradientMeshMath.GrainTileBitmap;
            const float tileSize = GradientMeshMath.GrainTileSize;
            dc.Save();
            dc.ClipRect(bounds);
            for (float gy = bounds.Top; gy < bounds.Bottom; gy += tileSize)
            {
                for (float gx = bounds.Left; gx < bounds.Right; gx += tileSize)
                {
                    dc.DrawImage(grainTile, new Rect(gx, gy, tileSize, tileSize), ImageSampling.Nearest, grainOpacity);
                }
            }
            dc.Restore();
        }

        if (Mode != GradientMeshMode.Editor) return;

        var tokens = ArcThemeManager.PeekTokens();
        int selected = _selectedIndex.Peek();
        int focusIndex = _hoveredIndex >= 0 ? _hoveredIndex : selected;

        // 3. Dashed reach ellipse around hovered or selected point
        if (focusIndex >= 0 && _sim.TryGetRenderedPoint(focusIndex, out double rx, out double ry, out double spread, out _))
        {
            float cx = bounds.Left + (float)rx * bounds.Width;
            float cy = bounds.Top + (float)ry * bounds.Height;
            float radX = (float)spread * bounds.Width;
            float radY = (float)spread * bounds.Height;
            var ovalBuilder = _reachOvalBuilder ??= new PathBuilder();
            ovalBuilder.Clear();
            ovalBuilder.AddEllipse(new Rect(cx - radX, cy - radY, radX * 2f, radY * 2f));
            var oval = ovalBuilder.ToPath();
            dc.StrokePath(oval, new Color(0f, 0f, 0f, 52f / 255f), s_reachDarkStroke);
            dc.StrokePath(oval, new Color(1f, 1f, 1f, 170f / 255f), s_reachLightStroke);
        }

        // 4. Interactive 44px-target draggable handles at exact live drifting coordinates
        var accentColor = ResolveAccentColor(tokens);
        var focusRingColor = tokens.FocusRing;
        var whiteRing = new Color(1f, 1f, 1f, 245f / 255f);
        var shadowColor = new Color(0f, 0f, 0f, 84f / 255f);
        var softShadowColor = new Color(0f, 0f, 0f, 34f / 255f);

        for (int i = 0; i < _workingPoints.Count; i++)
        {
            if (!_sim.TryGetRenderedPoint(i, out double px, out double py, out _, out var liveColor))
            {
                px = _workingPoints[i].X;
                py = _workingPoints[i].Y;
                liveColor = _workingPoints[i].Color;
            }

            var center = ComputeHandleCenter(bounds, px, py);
            bool isSelected = i == selected;
            bool isHovered = i == _hoveredIndex;
            bool isDragging = i == _draggingIndex;
            float diameter = (isDragging || isSelected || isHovered) ? HandleSelectedDiameter : HandleDiameter;
            float radius = diameter * 0.5f;

            // Soft layered ambient drop shadow
            dc.FillCircle(new Point(center.X, center.Y + 2.5f), radius + 3.5f, softShadowColor);
            dc.FillCircle(new Point(center.X, center.Y + 2.0f), radius + 1.8f, shadowColor);

            // Selection ring in AccentColor
            if (isSelected)
            {
                StrokeCircle(dc, center, radius + 4.5f, accentColor, s_accentRingStroke);
            }

            // Keyboard focus ring (shown only when canvas has keyboard focus)
            if (_canvasFocused && isSelected)
            {
                StrokeCircle(dc, center, radius + 8.0f, focusRingColor, s_focusRingStroke);
            }

            // Live color disc + crisp white framing ring
            dc.FillCircle(center, radius, liveColor);
            StrokeCircle(dc, center, radius, whiteRing, s_whiteRingStroke);
        }
    }

    private static void StrokeCircle(DrawingContext dc, Point center, float radius, Color color, Stroke stroke)
    {
        var rect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        dc.StrokeRoundRect(new RoundRect(rect, radius), color, stroke);
    }

    private static void DrawGlassBackdrop(DrawingSurfacePaintContext ctx, bool useFrost, ArcDesignTokens tokens)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        float radius = (float)tokens.RadiusPanel;
        var rr = new RoundRect(rect, radius);
        var inner = new RoundRect(rect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));

        if (!useFrost)
        {
            dc.FillRoundRect(rr, tokens.SurfaceRaised);
            dc.StrokeRoundRect(inner, tokens.Border, s_borderStroke);
            return;
        }

        // Translucent frosted tint, top glaze, and directional 1px specular rim directly over the already-smooth
        // mesh canvas (avoids expensive per-frame volatile backdrop blur readbacks).
        Color tint = ArcColor.WithOpacity(tokens.Surface, tokens.IsDark ? 0.78 : 0.78);
        dc.FillRoundRect(rr, tint);

        dc.Save();
        dc.ClipRoundRect(rr);
        float glazeH = MathF.Min(rect.Height, MathF.Max(18f, rect.Height * 0.55f));
        Color glazeTop = tokens.IsDark ? new Color(1f, 1f, 1f, 20f / 255f) : new Color(1f, 1f, 1f, 96f / 255f);
        var glaze = new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Top + glazeH),
            [new GradientStop(0f, glazeTop), new GradientStop(1f, new Color(1f, 1f, 1f, 0f))]);
        dc.FillRect(new Rect(rect.Left, rect.Top, rect.Width, glazeH), new Paint(glaze));
        dc.Restore();

        Color edgeLight = tokens.IsDark ? new Color(1f, 1f, 1f, 64f / 255f) : new Color(1f, 1f, 1f, 224f / 255f);
        Color edgeShade = tokens.IsDark
            ? ArcColor.WithOpacity(tokens.Background, 0.45)
            : ArcColor.WithOpacity(tokens.Foreground, 0.14);
        var rim = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, edgeLight),
                new GradientStop(0.45f, ArcColor.WithOpacity(edgeLight, 0.35)),
                new GradientStop(1f, edgeShade),
            ]);
        dc.StrokeRoundRect(inner, new Paint(rim), s_borderStroke);
    }

    private static Point ComputeHandleCenter(Rect bounds, double normX, double normY)
    {
        float inset = MathF.Min(HandleHitRadius, MathF.Min(bounds.Width, bounds.Height) * 0.5f);
        float cx = bounds.Left + Math.Clamp((float)normX * bounds.Width, inset, MathF.Max(inset, bounds.Width - inset));
        float cy = bounds.Top + Math.Clamp((float)normY * bounds.Height, inset, MathF.Max(inset, bounds.Height - inset));
        return new Point(cx, cy);
    }

    // --- Pointer, Wheel & Keyboard Input ---

    private int HitTestHandle(Rect bounds, Point localPos)
    {
        int hit = -1;
        float bestDistSq = HandleHitRadius * HandleHitRadius;
        // Iterate top-to-bottom so topmost handles win overlaps
        for (int i = _workingPoints.Count - 1; i >= 0; i--)
        {
            if (!_sim.TryGetRenderedPoint(i, out double px, out double py, out _, out _))
            {
                px = _workingPoints[i].X;
                py = _workingPoints[i].Y;
            }
            var center = ComputeHandleCenter(new Rect(0f, 0f, bounds.Width, bounds.Height), px, py);
            float dx = localPos.X - center.X;
            float dy = localPos.Y - center.Y;
            float d2 = dx * dx + dy * dy;
            if (d2 <= bestDistSq)
            {
                bestDistSq = d2;
                hit = i;
            }
        }
        return hit;
    }

    private void OnCanvasPointerDown(PointerEvent e)
    {
        if (Mode != GradientMeshMode.Editor || _surfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        int hit = HitTestHandle(rect, local);
        if (hit >= 0)
        {
            e.StopPropagation();
            SetSelectionInternal(hit);
            _draggingIndex = hit;
            _dragPointerId = e.PointerId;
            _movedDuringDrag = false;
            _sim.SetPointHeld(hit, true);
            el.SetPointerCapture(e.PointerId);
            EnsureLoopOrStop();
            InvalidateCanvas();
            return;
        }

        // Empty canvas click: detect double-click to add point, else select Base
        var now = Root?.Clock?.Now ?? TimeSpan.Zero;
        float ddx = local.X - _lastEmptyClickPos.X;
        float ddy = local.Y - _lastEmptyClickPos.Y;
        bool isDoubleClick = _lastEmptyClickTime != TimeSpan.MinValue
            && (now - _lastEmptyClickTime).TotalSeconds <= DoubleClickWindowSeconds
            && (ddx * ddx + ddy * ddy) <= DoubleClickMaxDistSq;

        if (isDoubleClick)
        {
            _lastEmptyClickTime = TimeSpan.MinValue;
            double nx = Math.Clamp(local.X / rect.Width, 0.0, 1.0);
            double ny = Math.Clamp(local.Y / rect.Height, 0.0, 1.0);
            AddPoint(nx, ny);
            return;
        }

        _lastEmptyClickTime = now;
        _lastEmptyClickPos = local;
        SelectBase();
    }

    private void OnCanvasPointerMove(PointerEvent e)
    {
        if (Mode != GradientMeshMode.Editor || _surfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);

        if (_draggingIndex >= 0 && _draggingIndex < _workingPoints.Count)
        {
            double nx = Math.Clamp(local.X / rect.Width, 0.0, 1.0);
            double ny = Math.Clamp(local.Y / rect.Height, 0.0, 1.0);
            _workingPoints[_draggingIndex].X = nx;
            _workingPoints[_draggingIndex].Y = ny;
            _movedDuringDrag = true;
            _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
            EnsureLoopOrStop();
            InvalidateCanvas();
            return;
        }

        // Hover tracking with ZERO DOM rebuilds!
        int hit = HitTestHandle(rect, local);
        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            InvalidateCanvas();
        }
    }

    private void OnCanvasPointerUp(PointerEvent e)
    {
        if (_draggingIndex < 0) return;
        int idx = _draggingIndex;
        bool moved = _movedDuringDrag;
        _draggingIndex = -1;
        _movedDuringDrag = false;
        if (_dragPointerId >= 0)
        {
            _surfaceRef.Current?.ReleasePointerCapture(_dragPointerId);
            _dragPointerId = -1;
        }
        _sim.SetPointHeld(idx, false);
        EnsureLoopOrStop();
        InvalidateCanvas();

        if (moved && (uint)idx < (uint)_workingPoints.Count)
        {
            var pt = _workingPoints[idx];
            MarkEdited();
            OnChanged?.Invoke(GetSnapshot());
            Announce(string.Create(CultureInfo.InvariantCulture, $"Moved point {idx + 1} to {(int)Math.Round(pt.X * 100)}%, {(int)Math.Round(pt.Y * 100)}%."));
        }
    }

    private void OnCanvasPointerLeave(PointerEvent e)
    {
        if (_draggingIndex < 0 && _hoveredIndex >= 0)
        {
            _hoveredIndex = -1;
            InvalidateCanvas();
        }
    }

    private void OnCanvasWheel(WheelEvent e)
    {
        if (Mode != GradientMeshMode.Editor || MathF.Abs(e.DeltaY) < 1e-4f) return;
        int targetIdx = _hoveredIndex >= 0 ? _hoveredIndex : _selectedIndex.Peek();
        if ((uint)targetIdx >= (uint)_workingPoints.Count) return;

        e.PreventDefault();
        e.StopPropagation();
        // DOM convention: DeltaY < 0 is scroll up -> expand spread; DeltaY > 0 is scroll down -> tighten spread
        double delta = e.DeltaY < 0f ? 0.05 : -0.05;
        SelectPoint(targetIdx);
        SetPointSpread(targetIdx, _workingPoints[targetIdx].Spread + delta);
    }

    private void OnCanvasKeyDown(KeyEvent e)
    {
        if (Mode != GradientMeshMode.Editor) return;
        int idx = _selectedIndex.Peek();

        if (e.Key == "Escape")
        {
            e.PreventDefault();
            SelectBase();
            Announce("Selected base color.");
            return;
        }

        if (idx < 0 || idx >= _workingPoints.Count)
        {
            if (e.Key is "Enter" or " " && _workingPoints.Count > 0)
            {
                e.PreventDefault();
                SelectPoint(0);
            }
            return;
        }

        double step = e.Modifiers.HasFlag(KeyModifiers.Shift)
            ? 0.10
            : e.Modifiers.HasFlag(KeyModifiers.Alt)
                ? 0.0025
                : 0.01;

        switch (e.Key)
        {
            case "ArrowLeft":
                e.PreventDefault();
                NudgePoint(idx, -step, 0.0);
                break;
            case "ArrowRight":
                e.PreventDefault();
                NudgePoint(idx, step, 0.0);
                break;
            case "ArrowUp":
                e.PreventDefault();
                NudgePoint(idx, 0.0, -step);
                break;
            case "ArrowDown":
                e.PreventDefault();
                NudgePoint(idx, 0.0, step);
                break;
            case "+":
            case "=":
            case "]":
                e.PreventDefault();
                SetPointSpread(idx, _workingPoints[idx].Spread + 0.05);
                break;
            case "-":
            case "_":
            case "[":
                e.PreventDefault();
                SetPointSpread(idx, _workingPoints[idx].Spread - 0.05);
                break;
            case "Delete":
            case "Backspace":
                e.PreventDefault();
                if (!RemovePoint(idx)) Announce("At least two points are required.");
                break;
        }
    }

    private void NudgePoint(int index, double dx, double dy)
    {
        if ((uint)index >= (uint)_workingPoints.Count) return;
        var pt = _workingPoints[index];
        double nx = Math.Clamp(pt.X + dx, 0.0, 1.0);
        double ny = Math.Clamp(pt.Y + dy, 0.0, 1.0);
        if (Math.Abs(nx - pt.X) < 1e-6 && Math.Abs(ny - pt.Y) < 1e-6) return;
        pt.X = nx;
        pt.Y = ny;
        MarkEdited();
        _sim.SyncTargets(_workingBaseColor, _workingGrain, _workingPoints, instant: false, morphBySlot: false, IsFullMotion);
        EnsureLoopOrStop();
        InvalidateCanvas();
        OnChanged?.Invoke(GetSnapshot());
        Announce(string.Create(CultureInfo.InvariantCulture, $"Moved point {index + 1} to {(int)Math.Round(pt.X * 100)}%, {(int)Math.Round(pt.Y * 100)}%."));
    }

    // --- Animation Loop (ZERO DOM Rebuilds: InvalidatePaint only!) ---

    private void EnsureLoopOrStop()
    {
        bool fullMotion = IsFullMotion;
        if (!fullMotion)
        {
            _sim.SnapAll();
            StopLoop();
            InvalidateCanvas();
            return;
        }
        if (!_sim.NeedsStep(fullMotion))
        {
            StopLoop();
            return;
        }
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _loopTimer = clock.Schedule(FrameInterval, _onFrame ??= OnFrame);
    }

    private void OnFrame()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clk) return;
        if (DemoViewport.Enabled && _workingAnimated && _draggingIndex < 0 &&
            (_viewport ??= new(_surfaceRef, EnsureLoopOrStop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastFrameTime ? (clk.Now - _lastFrameTime).TotalSeconds : 0.016;
        _lastFrameTime = clk.Now;
        _hasLastFrameTime = true;
        if (dt <= 0.0001 || dt > 0.2) dt = 0.016;

        bool painted = _sim.Step(dt, IsFullMotion, out bool keepRunning);
        if (painted) InvalidateCanvas();
        if (keepRunning) _loopTimer = clk.Schedule(FrameInterval, _onFrame ??= OnFrame);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastFrameTime = false;
    }

    private void InvalidateCanvas()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    // --- Internal Helpers ---

    private void SetSelectionInternal(int index)
    {
        int coerced = CoerceSelection(index);
        if (_selectedIndex.Peek() != coerced)
        {
            _selectedIndex.Value = coerced;
            SelectedPointIndexChanged?.Invoke(coerced);
        }
    }

    private void MarkEdited()
    {
        if (!_hasEdited.Peek())
        {
            _hasEdited.Value = true;
        }
    }

    private void BumpInspectorAndNotify()
    {
        _uiRevision.Value = _uiRevision.Peek() + 1;
        OnChanged?.Invoke(GetSnapshot());
    }

    private void ShowCopyFeedback(string label)
    {
        _copyFeedback.Value = label;
        _copyFeedbackTimer?.Dispose();
        if (IsMounted && Root?.Clock is { } clock)
        {
            _copyFeedbackTimer = clock.Schedule(FeedbackResetDelay, () =>
            {
                _copyFeedbackTimer = null;
                if (IsMounted) _copyFeedback.Value = null;
            });
        }
    }

    private void ShowSaveFeedback(string label)
    {
        _saveFeedback.Value = label;
        _saveFeedbackTimer?.Dispose();
        if (IsMounted && Root?.Clock is { } clock)
        {
            _saveFeedbackTimer = clock.Schedule(FeedbackResetDelay, () =>
            {
                _saveFeedbackTimer = null;
                if (IsMounted) _saveFeedback.Value = null;
            });
        }
    }

    private void CopyToClipboardSafe(string text)
    {
        try
        {
            if (Root?.Input.Clipboard is { } clipboard)
            {
                _ = clipboard.SetTextAsync(text);
            }
        }
        catch (Exception)
        {
            // Headless or restricted clipboard environments are non-fatal.
        }
    }

    private void Announce(string message) => LastAnnouncement = message;

    private Color ResolveAccentColor(ArcDesignTokens tokens)
        => AccentColor is { } custom && custom.A > 0f ? custom : tokens.Accent;

    private Color PickNextSwatchColor(IReadOnlyList<GradientMeshSwatch> palette)
    {
        for (int i = 0; i < palette.Count; i++)
        {
            var candidate = palette[i].Color;
            if (GradientMeshDefaults.SameRgb(candidate, _workingBaseColor)) continue;
            bool used = false;
            for (int j = 0; j < _workingPoints.Count; j++)
            {
                if (GradientMeshDefaults.SameRgb(_workingPoints[j].Color, candidate))
                {
                    used = true;
                    break;
                }
            }
            if (!used) return candidate;
        }
        return palette[_workingPoints.Count % palette.Count].Color;
    }

    private string BuildCanvasAccessibleDescription()
    {
        var palette = EffectivePalette;
        var sb = new StringBuilder(128);
        sb.Append("Mesh gradient with ");
        sb.Append(_workingPoints.Count.ToString(CultureInfo.InvariantCulture));
        sb.Append(_workingPoints.Count == 1 ? " point: " : " points: ");
        for (int i = 0; i < _workingPoints.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var pt = _workingPoints[i];
            sb.Append(string.IsNullOrWhiteSpace(pt.Name) ? GradientMeshDefaults.ResolveName(pt.Color, palette) : pt.Name);
        }
        sb.Append("; base ");
        sb.Append(GradientMeshDefaults.ResolveName(_workingBaseColor, palette));
        sb.Append("; grain ");
        sb.Append(((int)Math.Round(Math.Clamp(_workingGrain, 0.0, 1.0) * 100.0)).ToString(CultureInfo.InvariantCulture));
        sb.Append('%');
        return sb.ToString();
    }

    private static string ToCssRgba(Color c)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"rgba({GradientMeshDefaults.ChannelByte(c.R)}, {GradientMeshDefaults.ChannelByte(c.G)}, {GradientMeshDefaults.ChannelByte(c.B)}, {Math.Clamp(c.A, 0f, 1f):0.###})");
}
