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

/// <summary>One customer account plotted as a luminous star in <see cref="CustomerGalaxy"/>.</summary>
public sealed record GalaxyCustomer(
    string Id,
    string Name,
    string Tier,
    string HealthBand,
    double ArrUsd,
    int Seats,
    double AngleRad,
    double RadiusNorm,
    string Region = "Aurora",
    string Industry = "Analytics",
    string Owner = "Self-serve",
    string Note = "Usage steady")
{
    public double MrrUsd => ArrUsd / 12.0;
}

/// <summary>
/// 2,400-account interactive Customer Galaxy matching official <c>uiarc.dev/components/blocks/customer-galaxy</c>:
/// tilted 2-armed spiral disc (0.677 squash, 0.028 rad/s slow rotation easing to 0 on hover) morphing on staggered
/// wander + clockwise swirl springs (ω 8.3, ζ 0.85, swirl 0.35) into sunflower-packed Plan, Region, Health, and
/// Industry clusters with <see cref="ShowpieceCamera2D"/> (1×–9× pointer-anchored zoom, pan with rubber-band,
/// spring cluster fly-in, dimming, hovered dot 1.84× growth + 3px ring + detail card, and synced totals &amp; top accounts).
/// </summary>
public sealed partial class CustomerGalaxy : Component
{
    private static readonly SegmentedOption[] s_groupOptions =
    [
        new("all", "All"),
        new("plan", "Plan"),
        new("region", "Region"),
        new("health", "Health"),
        new("industry", "Industry"),
    ];

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<string> _groupMode = new("all");
    private readonly State<int> _focusedCluster = new(-1);
    private readonly State<string?> _selectedId = new((string?)null);
    private readonly State<double> _zoomReadout = new(1.0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private ShowpieceCanvasText _text = null!;
    private const int RadiusBucketCount = 14; // 0.75 .. 4.00 px in 0.25 px steps (max 0.125px delta, hits Metal CircleRun!)
    private static readonly float[] s_bucketRadii = BuildBucketRadii();

    private static float[] BuildBucketRadii()
    {
        var arr = new float[RadiusBucketCount];
        for (int i = 0; i < RadiusBucketCount; i++) arr[i] = 0.75f + i * 0.25f;
        return arr;
    }

    private Point[][] _fullPointBuckets = null!;
    private int[] _fullPointCounts = null!;
    private Point[][] _dimPointBuckets = null!;
    private int[] _dimPointCounts = null!;
    private CircleInstance[] _largeFullBuf = null!;
    private CircleInstance[] _largeDimBuf = null!;

    private static Point[][] CreateStarPointBuckets()
    {
        var arr = new Point[4 * RadiusBucketCount][];
        for (int i = 0; i < arr.Length; i++) arr[i] = new Point[64];
        return arr;
    }
    private DisplayList? _starsCache;
    private int _starsCacheFieldVer = -1;
    private double _starsCacheCx, _starsCacheCy, _starsCacheScale;
    private float _starsCacheW, _starsCacheH;
    private int _starsCacheFocused = int.MinValue;
    private Color _starsCacheSurface, _starsCacheAccent;
    private int _hoverTipDot = -1;
    private string _hoverTipSub = "";
    private CustomerGalaxyField _field = null!;
    private ShowpieceCamera2D _camera = null!;
    private bool _runtimeInitialized;

    private void EnsureRuntime()
    {
        if (_runtimeInitialized) return;
        _runtimeInitialized = true;
        _text = new ShowpieceCanvasText();
        _fullPointBuckets = CreateStarPointBuckets();
        _fullPointCounts = new int[4 * RadiusBucketCount];
        _dimPointBuckets = CreateStarPointBuckets();
        _dimPointCounts = new int[4 * RadiusBucketCount];
        _largeFullBuf = new CircleInstance[64];
        _largeDimBuf = new CircleInstance[64];
        _field = new CustomerGalaxyField();
        _camera = new ShowpieceCamera2D
        {
            MinZoom = 1,
            MaxZoom = 9,
            Insets = new ShowpieceInsets(14, 14, 14, 14),
            BoundsMode = ShowpieceBoundsMode.AfterGesture,
            FollowSpring = ShowpieceSprings.ZoomFollow,
            FlySpring = ShowpieceSprings.FlyFollow,
            SettleSpring = ShowpieceSprings.Recenter,
        };
    }

    private GalaxyModel? _model;
    private IReadOnlyList<GalaxyCustomer>? _modelSource;
    private double _fitScale = 1.0;
    private ShowpieceRect _baseContent;

    private int _hoveredDot = -1;
    private int _selectedDot = -1;
    private double _hoverGrowth = 1.84;
    private bool _pointerInside;
    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private Point _lastPos;
    private DateTime _lastClickUtc;
    private Rect _lastBounds = new(0, 0, 663, 360);

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private DemoViewport? _viewport;
    private Action? _tickAction;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Title { get; set; } = "Customer galaxy";
    public string Subtitle { get; set; } = "2,400 accounts sized by monthly revenue and colored by health.";
    public IReadOnlyList<GalaxyCustomer> Customers { get; set; } = DefaultCustomers;
    public string InitialGroupMode { get; set; } = "all";
    public string? InitialFocusCluster { get; set; }
    public bool AutoRotate { get; set; }
    public bool SidePanel { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<CustomerGalaxy>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveGroupMode => _groupMode.Peek();
    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    private static string NormalizeMode(string? mode) => (mode ?? "all").ToLowerInvariant() switch
    {
        "galaxy" or "all" => "all",
        "tier" or "plan" => "plan",
        "region" => "region",
        "health" => "health",
        "industry" => "industry",
        _ => "all",
    };

    /// <summary>Morphs every star between the spiral galaxy (<c>"all"</c>/<c>"galaxy"</c>) and labeled clusters (<c>"plan"</c>/<c>"tier"</c>, <c>"region"</c>, <c>"health"</c>, <c>"industry"</c>).</summary>
    public void SetGroupMode(string mode)
    {
        EnsureRuntime();
        string norm = NormalizeMode(mode);
        EnsureModel();
        if (string.Equals(_groupMode.Peek(), norm, StringComparison.Ordinal) && _focusedCluster.Peek() < 0) return;

        _groupMode.Value = norm;
        _focusedCluster.Value = -1;
        _selectedDot = -1;
        _selectedId.Value = null;

        var layout = norm == "all" ? null : _model!.Groupings.GetValueOrDefault(norm);
        _camera.MotionLevel = EffectiveMotionLevel;
        _field.MorphTo(layout, Animates);
        _field.DimAllBut(-1, Animates);
        UpdateFraming();
        _camera.Fit(animate: Animates);
        _zoomReadout.Value = 1.0;
        _announcement.Value = norm == "all" ? "Showing all accounts as spiral galaxy." : $"Grouped accounts by {norm}.";
        StartOrInvalidate();
    }

    /// <summary>Flies the camera smoothly into a cluster and dims all other clusters.</summary>
    public void FlyToCluster(string name, int index = -1)
    {
        EnsureRuntime();
        EnsureModel();
        var layout = _field.Layout;
        if (layout is null)
        {
            // In overview mode, filter health dimming if name matches a health state
            var healthSet = _model!.Groupings["health"];
            int hi = Array.FindIndex(healthSet.Groups, g => string.Equals(g.Label, name, StringComparison.OrdinalIgnoreCase) || string.Equals(g.Key, name, StringComparison.OrdinalIgnoreCase));
            if (hi >= 0)
            {
                int next = _focusedCluster.Peek() == hi ? -1 : hi;
                _focusedCluster.Value = next;
                _field.DimAllBut(next, Animates);
                StartOrInvalidate();
            }
            return;
        }

        int targetIdx = index >= 0 && index < layout.Groups.Length
            ? index
            : Array.FindIndex(layout.Groups, g => string.Equals(g.Label, name, StringComparison.OrdinalIgnoreCase) || string.Equals(g.Key, name, StringComparison.OrdinalIgnoreCase));
        if (targetIdx < 0) return;

        if (_focusedCluster.Peek() == targetIdx)
        {
            ResetView();
            return;
        }

        _focusedCluster.Value = targetIdx;
        _field.DimAllBut(targetIdx, Animates);
        var g = layout.Groups[targetIdx];
        var stageSize = new ShowpieceSize(Math.Max(300, _lastBounds.Width), Math.Max(260, _lastBounds.Height));
        var (center, scale) = GalaxyLayoutMath.ClusterFlight(g.Center, g.Radius, stageSize);
        double zoom = Math.Clamp(scale / Math.Max(1e-6, _fitScale), _camera.MinZoom, _camera.MaxZoom);
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.FlyTo(center, zoom);
        _zoomReadout.Value = zoom;
        _announcement.Value = $"Focused {g.Label} cluster.";
        StartOrInvalidate();
    }

    /// <summary>Selects an account and flies the camera to zoom in on it (at least 3×).</summary>
    public void SelectCustomer(string id)
    {
        EnsureRuntime();
        EnsureModel();
        var list = _model!.Customers;
        int idx = -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                break;
            }
        }
        if (idx < 0) return;

        _selectedDot = idx;
        _selectedId.Value = list[idx].Id;
        double zoom = Math.Max(_camera.TargetZoom, 3.0);
        var pt = new ShowpiecePoint(_field.X[idx], _field.Y[idx]);
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.FlyTo(pt, zoom);
        _zoomReadout.Value = zoom;
        _announcement.Value = $"Selected {list[idx].Name}.";
        StartOrInvalidate();
    }

    /// <summary>Resets zoom, pan, cluster focus, and dimming back to fit-all.</summary>
    public void ResetView()
    {
        EnsureRuntime();
        _focusedCluster.Value = -1;
        _selectedDot = -1;
        _selectedId.Value = null;
        _field.DimAllBut(-1, Animates);
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.Fit(animate: Animates);
        _zoomReadout.Value = 1.0;
        StartOrInvalidate();
    }

    private void ZoomStep(double factor)
    {
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.ZoomBy(factor);
        _zoomReadout.Value = _camera.TargetZoom;
        StartOrInvalidate();
    }

    protected override void OnMount()
    {
        base.OnMount();
        EnsureRuntime();
        EnsureModel();
        string initMode = NormalizeMode(InitialGroupMode);
        if (initMode != "all")
        {
            _groupMode.Value = initMode;
            var layout = _model!.Groupings.GetValueOrDefault(initMode);
            _field.Load(_model, layout);
            UpdateFraming();
            _camera.Fit(animate: false);
        }

        if (!string.IsNullOrEmpty(InitialFocusCluster))
        {
            var layout = _field.Layout;
            if (layout is not null)
            {
                int idx = Array.FindIndex(layout.Groups, g => string.Equals(g.Label, InitialFocusCluster, StringComparison.OrdinalIgnoreCase) || string.Equals(g.Key, InitialFocusCluster, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0)
                {
                    _focusedCluster.Value = idx;
                    _field.DimAllBut(idx, animate: false);
                    var g = layout.Groups[idx];
                    var (center, scale) = GalaxyLayoutMath.ClusterFlight(g.Center, g.Radius, new ShowpieceSize(663, 360));
                    _camera.JumpTo(center, Math.Clamp(scale / Math.Max(1e-6, _fitScale), 1, 9));
                    _zoomReadout.Value = _camera.Zoom;
                }
            }
        }

        if (AutoRotate && Animates) EnsureAnimationLoop();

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

    private void EnsureModel()
    {
        var source = Customers is { Count: > 0 } ? Customers : DefaultCustomers;
        if (_model is not null && ReferenceEquals(_modelSource, source)) return;
        _modelSource = source;
        _model = GalaxyLayoutMath.GetOrBuildModel(source, DefaultCustomers);
        _hoverTipDot = -1;
        _starsCache = null;
        string mode = NormalizeMode(_groupMode.Peek());
        var layout = mode == "all" ? null : _model.Groupings.GetValueOrDefault(mode);
        _field.Load(_model, layout);
        UpdateFraming();
        _camera.Fit(animate: false);
    }

    private void UpdateFraming()
    {
        if (_model is null) return;
        var stage = new ShowpieceSize(Math.Max(280, _lastBounds.Width), Math.Max(240, _lastBounds.Height));
        _camera.SetViewport(stage);
        if (_field.Layout is { HasGeometry: true } layout)
        {
            _camera.Insets = new ShowpieceInsets(24, 20, 24, 56);
            _baseContent = layout.ContentBounds;
            _camera.SetContent(_baseContent);
            _fitScale = _camera.FitScale;
        }
        else
        {
            _camera.Insets = new ShowpieceInsets(14, 14, 14, 14);
            _fitScale = GalaxyLayoutMath.AllFit(stage, _model.CoreRadius);
            _baseContent = GalaxyLayoutMath.AllContent(_model.CoreRadius, _fitScale);
            _camera.SetContent(_baseContent, _fitScale);
        }
    }

    private void StartOrInvalidate()
    {
        if (Animates && (_camera.IsMoving || _field.IsMorphing || _field.IsDimming || AutoRotate))
            EnsureAnimationLoop();
        else
            InvalidateSurface();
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
        _viewport?.Cancel();
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && AutoRotate && !_dragging &&
            (_viewport ??= new(_surfaceRef, EnsureAnimationLoop)).WaitIfHidden(Root))
            return;

        FrameTickCount++;
        const double dt = 1.0 / 60.0;
        _camera.MotionLevel = EffectiveMotionLevel;

        bool camMoving = _camera.Advance(dt);
        bool fieldMoving = _field.Step(dt, Animates, AutoRotate && Animates, _pointerInside ? 0.0 : 1.0);

        bool hoverMoving = false;
        if (_hoveredDot >= 0 && _hoverGrowth < 1.84)
        {
            _hoverGrowth = ShowpieceInertia.Approach(_hoverGrowth, 1.84, 1.0 / 10.4, dt, 0.01);
            hoverMoving = _hoverGrowth < 1.84;
        }

        InvalidateSurface();
        if (camMoving || fieldMoving || hoverMoving || (AutoRotate && Animates))
            EnsureAnimationLoop();
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ---- Rendering ----

    private Color HealthColor(int hIdx, ArcDesignTokens tokens) => hIdx switch
    {
        0 => tokens.Success,
        1 => tokens.Accent,
        2 => tokens.Warning,
        _ => tokens.Danger,
    };

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureModel();
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (Math.Abs(bounds.Width - _lastBounds.Width) > 1f || Math.Abs(bounds.Height - _lastBounds.Height) > 1f)
        {
            _lastBounds = bounds;
            UpdateFraming();
        }

        var tokens = ArcThemeManager.PeekTokens();
        _text.BeginFrame();
        dc.FillRect(bounds, tokens.Surface);

        // Emit all 2,400 stars via AwAUI batched FillCircles(ReadOnlySpan<CircleInstance>) (0 PathOps, 0 MaskAtlas!).
        // When stationary (e.g. hovering dots), replay the retained star-field DisplayList in O(1).
        var model = _model!;
        int n = model.Count;
        var xs = _field.X;
        var ys = _field.Y;
        var rs = _field.R;
        var hIdx = model.HealthIndex;
        double scale = _camera.Scale;
        double cx0 = _camera.Center.X;
        double cy0 = _camera.Center.Y;
        int focused = _focusedCluster.Peek();

        bool isDynamic = _camera.IsMoving || _field.IsMorphing || _field.IsDimming || (AutoRotate && Animates);
        if (!isDynamic
            && _starsCache is not null
            && _starsCacheFieldVer == _field.Version
            && _starsCacheCx == cx0 && _starsCacheCy == cy0 && _starsCacheScale == scale
            && _starsCacheW == bounds.Width && _starsCacheH == bounds.Height
            && _starsCacheFocused == focused
            && _starsCacheSurface == tokens.Surface && _starsCacheAccent == tokens.Accent)
        {
            dc.DrawDisplayList(_starsCache);
        }
        else if (!isDynamic)
        {
            var cacheDc = _text.BeginRetained(8192);
            RecordStarsAndLabels(cacheDc, ctx.TextEngine, bounds, tokens, model, xs, ys, rs, hIdx, scale, cx0, cy0, focused);
            _starsCache = _text.EndRetained();
            _starsCacheFieldVer = _field.Version;
            _starsCacheCx = cx0;
            _starsCacheCy = cy0;
            _starsCacheScale = scale;
            _starsCacheW = bounds.Width;
            _starsCacheH = bounds.Height;
            _starsCacheFocused = focused;
            _starsCacheSurface = tokens.Surface;
            _starsCacheAccent = tokens.Accent;
            dc.DrawDisplayList(_starsCache);
        }
        else
        {
            _starsCache = null;
            RecordStarsAndLabels(dc, ctx.TextEngine, bounds, tokens, model, xs, ys, rs, hIdx, scale, cx0, cy0, focused);
        }

        // Selected dot ring
        if (_selectedDot >= 0 && _selectedDot < n)
        {
            var sp = _camera.WorldToScreen(new ShowpiecePoint(xs[_selectedDot], ys[_selectedDot]));
            float rSel = MathF.Max(2f, (float)(rs[_selectedDot] * scale));
            _text.StrokeCirclePooled(dc, sp.ToPoint(), rSel + 3.5f, tokens.Foreground, ShowpieceCanvasText.Stroke15);
        }

        // Hovered dot grown 1.84x + 3px ring + detail card
        if (_hoveredDot >= 0 && _hoveredDot < n)
        {
            var sp = _camera.WorldToScreen(new ShowpiecePoint(xs[_hoveredDot], ys[_hoveredDot]));
            float rHover = MathF.Max(1.5f, (float)(rs[_hoveredDot] * scale * _hoverGrowth));
            Color col = HealthColor(hIdx[_hoveredDot], tokens);
            dc.FillCircle(sp.ToPoint(), rHover, ArcColor.WithOpacity(col, 0.95));
            _text.StrokeCirclePooled(dc, sp.ToPoint(), rHover + 3f, tokens.Foreground, ShowpieceCanvasText.Stroke15);

            var cust = model.Customers[_hoveredDot];
            if (_hoverTipDot != _hoveredDot)
            {
                _hoverTipDot = _hoveredDot;
                _hoverTipSub = $"{ShowpieceFormat.CompactCurrency(cust.MrrUsd)}/mo · {cust.Tier} · {cust.Owner}";
            }
            _text.DrawTooltipCard(dc, ctx.TextEngine, bounds, sp.ToPoint(),
                cust.Name, _hoverTipSub, col, tokens, cust.HealthBand);
        }

        // Subtle interaction hint bottom-left
        _text.DrawHintPill(dc, ctx.TextEngine, bounds, "Scroll to zoom · Drag to pan · Double-click cluster to focus", tokens);
    }

    private void RecordStarsAndLabels(
        DrawingContext dc, TextEngine? textEngine, Rect bounds, ArcDesignTokens tokens,
        GalaxyModel model, double[] xs, double[] ys, double[] rs, int[] hIdx,
        double scale, double cx0, double cy0, int focused)
    {
        int n = model.Count;
        float fScale = (float)scale;
        float halfW = bounds.Width * 0.5f;
        float halfH = bounds.Height * 0.5f;
        float fCx = (float)cx0;
        float fCy = (float)cy0;
        float wBound = bounds.Width + 4f;
        float hBound = bounds.Height + 4f;

        ReadOnlySpan<Color> fullColors =
        [
            ArcColor.WithOpacity(tokens.Success, 0.86),
            ArcColor.WithOpacity(tokens.Accent, 0.86),
            ArcColor.WithOpacity(tokens.Warning, 0.86),
            ArcColor.WithOpacity(tokens.Danger, 0.86),
        ];

        // Bucket <=4px stars by (health × 0.25px radius) into FillCircles(Point[], r, color) ->
        // hits Metal CircleRun (16B/circle, 11x less GPU bandwidth!) & Software FillCircleBatch template reuse!
        // Large stars (>4px, e.g. zoomed in) keep exact per-star radius via FillCircles(CircleInstance[]).
        Array.Clear(_fullPointCounts);
        int largeFullCount = 0;
        bool hasAnyDim = _field.HasActiveDim;

        if (!hasAnyDim)
        {
            for (int i = 0; i < n; i++)
            {
                float sx = ((float)xs[i] - fCx) * fScale + halfW;
                float sy = ((float)ys[i] - fCy) * fScale + halfH;
                float rad = (float)rs[i] * fScale;
                if (sx + rad < -4f || sx - rad > wBound || sy + rad < -4f || sy - rad > hBound) continue;

                int c = hIdx[i];
                if ((uint)c > 3u) c = 3;
                if (rad <= 4.125f)
                {
                    int rb = rad <= 0.75f ? 0 : (int)((rad - 0.75f) * 4f + 0.5f);
                    if ((uint)rb >= RadiusBucketCount) rb = RadiusBucketCount - 1;
                    int slot = c * RadiusBucketCount + rb;
                    var arr = _fullPointBuckets[slot];
                    int cnt = _fullPointCounts[slot];
                    if (cnt == arr.Length)
                    {
                        Array.Resize(ref arr, arr.Length * 2);
                        _fullPointBuckets[slot] = arr;
                    }
                    arr[cnt] = new Point(sx, sy);
                    _fullPointCounts[slot] = cnt + 1;
                }
                else
                {
                    if (largeFullCount == _largeFullBuf.Length)
                        Array.Resize(ref _largeFullBuf, _largeFullBuf.Length * 2);
                    _largeFullBuf[largeFullCount++] = new CircleInstance(new Point(sx, sy), rad, fullColors[c]);
                }
            }

            for (int c = 0; c < 4; c++)
            {
                Color col = fullColors[c];
                int baseSlot = c * RadiusBucketCount;
                for (int rb = 0; rb < RadiusBucketCount; rb++)
                {
                    int cnt = _fullPointCounts[baseSlot + rb];
                    if (cnt > 0) dc.FillCircles(_fullPointBuckets[baseSlot + rb].AsSpan(0, cnt), s_bucketRadii[rb], col);
                }
            }
            if (largeFullCount > 0) dc.FillCircles(_largeFullBuf.AsSpan(0, largeFullCount));
        }
        else
        {
            Array.Clear(_dimPointCounts);
            int largeDimCount = 0;
            double dimAlpha = 0.86 * _field.CurrentDimValue;
            ReadOnlySpan<Color> dimColors =
            [
                ArcColor.WithOpacity(tokens.Success, dimAlpha),
                ArcColor.WithOpacity(tokens.Accent, dimAlpha),
                ArcColor.WithOpacity(tokens.Warning, dimAlpha),
                ArcColor.WithOpacity(tokens.Danger, dimAlpha),
            ];

            for (int i = 0; i < n; i++)
            {
                float sx = ((float)xs[i] - fCx) * fScale + halfW;
                float sy = ((float)ys[i] - fCy) * fScale + halfH;
                float rad = (float)rs[i] * fScale;
                if (sx + rad < -4f || sx - rad > wBound || sy + rad < -4f || sy - rad > hBound) continue;

                int c = hIdx[i];
                if ((uint)c > 3u) c = 3;
                bool isFull = _field.DimOf(i) >= 0.75;
                if (rad <= 4.125f)
                {
                    int rb = rad <= 0.75f ? 0 : (int)((rad - 0.75f) * 4f + 0.5f);
                    if ((uint)rb >= RadiusBucketCount) rb = RadiusBucketCount - 1;
                    int slot = c * RadiusBucketCount + rb;
                    if (isFull)
                    {
                        var arr = _fullPointBuckets[slot];
                        int cnt = _fullPointCounts[slot];
                        if (cnt == arr.Length) { Array.Resize(ref arr, arr.Length * 2); _fullPointBuckets[slot] = arr; }
                        arr[cnt] = new Point(sx, sy);
                        _fullPointCounts[slot] = cnt + 1;
                    }
                    else
                    {
                        var arr = _dimPointBuckets[slot];
                        int cnt = _dimPointCounts[slot];
                        if (cnt == arr.Length) { Array.Resize(ref arr, arr.Length * 2); _dimPointBuckets[slot] = arr; }
                        arr[cnt] = new Point(sx, sy);
                        _dimPointCounts[slot] = cnt + 1;
                    }
                }
                else if (isFull)
                {
                    if (largeFullCount == _largeFullBuf.Length) Array.Resize(ref _largeFullBuf, _largeFullBuf.Length * 2);
                    _largeFullBuf[largeFullCount++] = new CircleInstance(new Point(sx, sy), rad, fullColors[c]);
                }
                else
                {
                    if (largeDimCount == _largeDimBuf.Length) Array.Resize(ref _largeDimBuf, _largeDimBuf.Length * 2);
                    _largeDimBuf[largeDimCount++] = new CircleInstance(new Point(sx, sy), rad, dimColors[c]);
                }
            }

            for (int c = 0; c < 4; c++)
            {
                Color col = dimColors[c];
                int baseSlot = c * RadiusBucketCount;
                for (int rb = 0; rb < RadiusBucketCount; rb++)
                {
                    int cnt = _dimPointCounts[baseSlot + rb];
                    if (cnt > 0) dc.FillCircles(_dimPointBuckets[baseSlot + rb].AsSpan(0, cnt), s_bucketRadii[rb], col);
                }
            }
            if (largeDimCount > 0) dc.FillCircles(_largeDimBuf.AsSpan(0, largeDimCount));

            for (int c = 0; c < 4; c++)
            {
                Color col = fullColors[c];
                int baseSlot = c * RadiusBucketCount;
                for (int rb = 0; rb < RadiusBucketCount; rb++)
                {
                    int cnt = _fullPointCounts[baseSlot + rb];
                    if (cnt > 0) dc.FillCircles(_fullPointBuckets[baseSlot + rb].AsSpan(0, cnt), s_bucketRadii[rb], col);
                }
            }
            if (largeFullCount > 0) dc.FillCircles(_largeFullBuf.AsSpan(0, largeFullCount));
        }

        // Cluster labels above each cluster disc
        if (_field.Layout is { HasGeometry: true } layout && textEngine is not null)
        {
            for (int g = 0; g < layout.Groups.Length; g++)
            {
                var grp = layout.Groups[g];
                var screen = _camera.WorldToScreen(new ShowpiecePoint(grp.Center.X, grp.Center.Y - grp.Radius));
                double alpha = focused < 0 || focused == g ? 1.0 : 0.25;
                if (screen.X < -80 || screen.X > bounds.Width + 80 || screen.Y < -40 || screen.Y > bounds.Height + 40) continue;

                float ly = (float)screen.Y - 34f;
                _text.Draw(dc, textEngine, grp.Label, new Point((float)screen.X, ly),
                    ArcColor.WithOpacity(tokens.Foreground, alpha), 12.5f, FontWeight.Medium, false, float.PositiveInfinity, 0.5f, 0f);
                _text.Draw(dc, textEngine, grp.Subtitle, new Point((float)screen.X, ly + 15f),
                    ArcColor.WithOpacity(tokens.TextMuted, alpha), 11f, FontWeight.Normal, true, float.PositiveInfinity, 0.5f, 0f);
            }
        }
    }

    // ---- Input & Hit-Testing ----

    private int HitTestDot(Point local)
    {
        if (_model is null) return -1;
        int n = _model.Count;
        var xs = _field.X;
        var ys = _field.Y;
        var rs = _field.R;
        double scale = _camera.Scale;
        double halfW = _lastBounds.Width * 0.5;
        double halfH = _lastBounds.Height * 0.5;
        double cx0 = _camera.Center.X;
        double cy0 = _camera.Center.Y;
        double lx = local.X;
        double ly = local.Y;

        int best = -1;
        double bestDistSq = double.MaxValue;
        for (int i = 0; i < n; i++)
        {
            double sx = (xs[i] - cx0) * scale + halfW;
            double dx = sx - lx;
            double tol = Math.Max(1.0, rs[i] * scale) + 10.0;
            if (dx > tol || dx < -tol) continue;
            double sy = (ys[i] - cy0) * scale + halfH;
            double dy = sy - ly;
            if (dy > tol || dy < -tol) continue;
            double dSq = dx * dx + dy * dy;
            if (dSq <= tol * tol && dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = i;
            }
        }
        return best;
    }

    private int HitTestCluster(Point local)
    {
        if (_field.Layout is not { HasGeometry: true } layout) return -1;
        var world = _camera.ScreenToWorld(ShowpiecePoint.FromPoint(local));
        for (int g = 0; g < layout.Groups.Length; g++)
        {
            if ((world - layout.Groups[g].Center).Length <= layout.Groups[g].Radius + 18) return g;
        }
        return -1;
    }

    private Point ToLocal(Point clientPos)
    {
        var el = _surfaceRef.Current;
        if (el is null) return clientPos;
        var r = el.GetBoundingClientRect();
        return new Point(clientPos.X - r.Left, clientPos.Y - r.Top);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        _dragging = true;
        _dragMoved = false;
        _downPos = e.Position;
        _lastPos = e.Position;
        _camera.BeginPan();
        _surfaceRef.Current?.Focus();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        _pointerInside = true;
        var local = ToLocal(e.Position);
        if (_dragging)
        {
            double dx = e.Position.X - _lastPos.X;
            double dy = e.Position.Y - _lastPos.Y;
            if (!_dragMoved && ShowpieceHelpers.Hypot(e.Position.X - _downPos.X, e.Position.Y - _downPos.Y) > 5.0)
                _dragMoved = true;
            _lastPos = e.Position;
            if (_dragMoved)
            {
                _camera.PanBy(new ShowpieceVector(dx, dy));
                InvalidateSurface();
            }
            return;
        }

        int hit = HitTestDot(local);
        if (hit != _hoveredDot)
        {
            _hoveredDot = hit;
            _hoverGrowth = hit >= 0 ? 1.3 : 1.84;
            if (hit >= 0 && Animates) EnsureAnimationLoop();
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        if (_dragMoved)
        {
            _camera.EndPan();
            StartOrInvalidate();
            return;
        }

        var local = ToLocal(e.Position);
        var now = DateTime.UtcNow;
        bool isDouble = (now - _lastClickUtc).TotalMilliseconds < 320;
        _lastClickUtc = now;

        if (isDouble && _field.Layout is not null)
        {
            int grp = HitTestCluster(local);
            if (grp >= 0)
            {
                FlyToCluster(_field.Layout.Groups[grp].Label, grp);
                return;
            }
        }

        int hit = HitTestDot(local);
        if (hit >= 0)
        {
            _selectedDot = hit;
            _selectedId.Value = _model!.Customers[hit].Id;
            InvalidateSurface();
        }
        else if (_selectedDot >= 0 || _focusedCluster.Peek() >= 0)
        {
            ResetView();
        }
    }

    private void OnStagePointerLeave(PointerEvent e)
    {
        _pointerInside = false;
        if (_hoveredDot >= 0)
        {
            _hoveredDot = -1;
            InvalidateSurface();
        }
    }

    private void OnStageWheel(WheelEvent e)
    {
        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (e.IsPrecise && !ctrl) return; // let trackpad two-finger scroll pass through
        e.PreventDefault();
        var local = ToLocal(e.Position);
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.ZoomBy(ShowpieceWheel.ZoomFactorFromWebDelta(e.DeltaY, ShowpieceWheel.WheelSensitivity), ShowpiecePoint.FromPoint(local));
        _zoomReadout.Value = _camera.TargetZoom;
        StartOrInvalidate();
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "+": case "=": ZoomStep(1.6); e.PreventDefault(); break;
            case "-": case "_": ZoomStep(1.0 / 1.6); e.PreventDefault(); break;
            case "0": case "Home": case "Escape": ResetView(); e.PreventDefault(); break;
        }
    }

    // ---- Build ----

    protected override Node Build()
    {
        BuildCount++;
        EnsureRuntime();
        EnsureModel();
        var model = _model!;
        string mode = _groupMode.Value;
        int focused = _focusedCluster.Value;
        string? selId = _selectedId.Value;

        var layout = mode == "all" ? null : model.Groupings.GetValueOrDefault(mode);
        var activeGroupSet = layout ?? model.Groupings["health"];

        double shownMrr = focused >= 0 && focused < activeGroupSet.Groups.Length
            ? activeGroupSet.Groups[focused].TotalMrr
            : model.TotalMrr;
        int shownCount = focused >= 0 && focused < activeGroupSet.Groups.Length
            ? activeGroupSet.Groups[focused].Count
            : model.Count;
        string shownLabel = focused >= 0 && focused < activeGroupSet.Groups.Length
            ? activeGroupSet.Groups[focused].Label
            : "Monthly recurring revenue";

        // Health legend pills
        var healthSet = model.Groupings["health"];
        var healthChips = new NodeList();
        string[] dotColors = ["bg-success", "bg-accent", "bg-warning", "bg-danger"];
        for (int i = 0; i < 4; i++)
        {
            string hLabel = GalaxyLayoutMath.HealthLabel(i);
            var grp = healthSet.Groups.FirstOrDefault(g => string.Equals(g.Label, hLabel, StringComparison.OrdinalIgnoreCase));
            int count = grp?.Count ?? 0;
            healthChips.Add(new Div
            {
                Class = "inline-flex items-center gap-1.5 text-xs text-secondary",
                Children =
                [
                    new Div { Class = $"size-2 rounded-full {dotColors[i]}" },
                    new UIText(hLabel) { Class = "text-foreground font-medium" },
                    new UIText(ShowpieceFormat.Grouped(count)) { Class = "text-muted tabular-nums" },
                ],
            });
        }

        // Breakdown rows (clickable to fly to cluster)
        var groupRows = new NodeList();
        for (int g = 0; g < activeGroupSet.Groups.Length; g++)
        {
            int cg = g;
            var grp = activeGroupSet.Groups[g];
            bool isFocused = focused == cg;
            double share = model.TotalMrr > 0 ? grp.TotalMrr / model.TotalMrr : 0;
            var btn = new UIButton
            {
                Class = isFocused
                    ? "w-full flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg bg-surface-muted text-[13px] cursor-pointer transition-colors"
                    : "w-full flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg hover:bg-surface-muted text-[13px] cursor-pointer transition-colors",
                OnClick = _ => FlyToCluster(grp.Label, cg),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new UIText(grp.Label) { Class = "font-medium text-foreground truncate" },
                            new UIText($"{ShowpieceFormat.Grouped(grp.Count)}") { Class = "text-xs text-muted tabular-nums" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0 tabular-nums",
                        Children =
                        [
                            new UIText(ShowpieceFormat.CompactCurrency(grp.TotalMrr)) { Class = "text-foreground font-medium" },
                            new UIText(ShowpieceFormat.Percent(share)) { Class = "text-xs text-muted w-8 text-right" },
                        ],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            groupRows.Add(btn);
        }

        // Top 5 accounts (filtered by focused cluster if any)
        var topAccounts = model.Customers
            .Where((c, idx) => focused < 0 || (idx < activeGroupSet.GroupOf.Length && activeGroupSet.GroupOf[idx] == focused))
            .Take(5)
            .ToArray();
        var topNodes = new NodeList();
        foreach (var acct in topAccounts)
        {
            string aid = acct.Id;
            bool isSel = string.Equals(selId, aid, StringComparison.OrdinalIgnoreCase);
            var btn = new UIButton
            {
                Class = isSel
                    ? "w-full flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg bg-surface-muted text-[13px] cursor-pointer transition-colors"
                    : "w-full flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg hover:bg-surface-muted text-[13px] cursor-pointer transition-colors",
                OnClick = _ => SelectCustomer(aid),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Div { Class = $"size-2 rounded-full shrink-0 {dotColors[GalaxyLayoutMath.HealthToIndex(acct.HealthBand)]}" },
                            new UIText(acct.Name) { Class = "text-foreground truncate" },
                        ],
                    },
                    new UIText($"{ShowpieceFormat.CompactCurrency(acct.MrrUsd)}/mo") { Class = "text-secondary tabular-nums shrink-0 text-xs" },
                ],
            };
            btn.Attributes["type"] = "button";
            topNodes.Add(btn);
        }

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            ClipToBounds = true,
            Class = "w-full h-full block cursor-grab active:cursor-grabbing select-none outline-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerLeave = OnStagePointerLeave,
            OnWheel = OnStageWheel,
            OnKeyDown = OnStageKeyDown,
        };
        surface.Attributes["tabindex"] = "0";

        // Floating zoom bar (bottom-right) — fine-grained Text.Bind avoids component Build() on wheel zoom!
        var zoomLabel = UIText.Bind(() => ShowpieceFormat.ZoomReadout(_zoomReadout.Value));
        zoomLabel.Class = "text-xs text-secondary tabular-nums px-1.5 min-w-[38px] text-center";
        var zoomBar = new Div
        {
            Class = "absolute bottom-2.5 right-2.5 inline-flex items-center gap-1 rounded-[10px] border border-border bg-surface/95 px-1.5 py-1 shadow-sm",
            Children =
            [
                MakeZoomBtn("−", () => ZoomStep(1.0 / 1.6)),
                zoomLabel,
                MakeZoomBtn("+", () => ZoomStep(1.6)),
                MakeZoomBtn("Fit", ResetView),
            ],
        };

        var stageChildren = new NodeList { surface, zoomBar };
        if (focused >= 0)
        {
            var showAllBtn = new UIButton
            {
                Class = "absolute top-2.5 left-2.5 inline-flex items-center gap-1.5 h-8 px-3 rounded-[10px] border border-border bg-surface text-xs font-medium text-foreground hover:bg-surface-muted shadow-sm cursor-pointer",
                OnClick = _ => ResetView(),
                Children = [new UIText("← Show all")],
            };
            showAllBtn.Attributes["type"] = "button";
            stageChildren.Add(showAllBtn);
        }

        var totalsPanel = new Div
        {
            Class = SidePanel && !CompactLayout
                ? "w-[260px] shrink-0 pl-5 border-l border-border flex flex-col gap-4"
                : CompactLayout
                    ? "grid grid-cols-1 gap-4 pt-4 border-t border-border"
                    : "grid grid-cols-3 gap-5 pt-4 border-t border-border",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText(shownLabel) { Class = "text-[13px] text-secondary" },
                        new UIText(ShowpieceFormat.CompactCurrency(shownMrr)) { Class = "text-[28px] leading-[32px] font-medium tracking-tight text-foreground tabular-nums" },
                        new UIText($"{ShowpieceFormat.Grouped(shownCount)} accounts") { Class = "text-xs text-muted tabular-nums" },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText($"By {activeGroupSet.Header.ToLowerInvariant()}") { Class = "text-[13px] text-secondary mb-0.5" },
                        new Div { Class = "flex flex-col gap-0.5 -mx-2", Children = groupRows },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new UIText("Largest accounts") { Class = "text-[13px] text-secondary mb-0.5" },
                        new Div { Class = "flex flex-col gap-0.5 -mx-2", Children = topNodes },
                    ],
                },
            ],
        };

        var stageColumn = new Div
        {
            Class = "flex-1 min-w-0 flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = SidePanel && !CompactLayout
                        ? "relative w-full h-[440px] rounded-xl overflow-hidden bg-surface"
                        : "relative w-full h-[360px] rounded-xl overflow-hidden bg-surface",
                    Children = stageChildren,
                },
                new Div { Class = "flex flex-wrap items-center gap-4", Children = healthChips },
            ],
        };

        var root = new Div
        {
            Class = BlockParts.Cn("rounded-2xl border border-border bg-surface p-5 flex flex-col gap-4", Class),
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(Title) { Class = "text-[16px] leading-[18px] font-medium tracking-tight text-foreground" },
                                new UIText(Subtitle) { Class = "text-[13px] leading-[18px] text-secondary" },
                            ],
                        },
                        new SegmentedControl
                        {
                            Options = s_groupOptions,
                            Value = mode,
                            OnValueChange = SetGroupMode,
                        },
                    ],
                },
                new Div
                {
                    Class = SidePanel && !CompactLayout ? "flex flex-row gap-5 items-stretch" : "flex flex-col gap-4",
                    Children = [stageColumn, totalsPanel],
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-block-customer-galaxy";
        root.Children.Add(new BlockAnnouncer { Message = _announcement.Value });
        ShowpieceHelpers.ApplyRest(root, Rest);
        return root;
    }

    private static UIButton MakeZoomBtn(string text, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center justify-center h-6 min-w-6 px-1.5 rounded-md text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ => onClick(),
            Children = [new UIText(text)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    public static IReadOnlyList<GalaxyCustomer> DefaultCustomers { get; } = GalaxyLayoutMath.CreateSeededCustomers();
}
