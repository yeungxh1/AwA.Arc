using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>An integration item orbiting inside <see cref="OrbitLogos"/>.</summary>
public sealed record OrbitLogo(
    string Id,
    string Name,
    string Monogram,
    string Category,
    string Description,
    bool Connected = false,
    int Ring = 0,
    Color? Color = null,
    string? IconPath = null,
    string? Href = null,
    SvgDocument? IconSvg = null)
{
    /// <summary>Stable identifier used for selection and connection state: <see cref="Id"/> when non-empty, otherwise <see cref="Name"/>.</summary>
    public string Key => string.IsNullOrEmpty(Id) ? Name : Id;

    /// <summary>Alias for <see cref="Connected"/> matching official <c>TKCode.Arc</c>.</summary>
    public bool IsConnected => Connected;
}

/// <summary>
/// Dual-ring integrations orbit matching official <c>TKCode.Arc</c>:
/// your center hub emblem surrounded by two counter-rotating hairline rings (64 s inner CW, 88 s outer CCW)
/// with smooth spin-damping springs on hover/focus, authentic 24×24 SVG vector logo medallions, gliding category
/// filter pill with centroid rotation, outer-ring inner-gap step-aside, animated accent tether connector,
/// floating inverse-pill name tags, async Connect workflow, full keyboard navigation, and reduced-motion compliance —
/// rendered via <see cref="DrawingSurface"/> + <c>InvalidatePaint()</c> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class OrbitLogos : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan SimulatedConnectDelay = TimeSpan.FromMilliseconds(900);

    private readonly OrbitLogosSimulation _sim = new();
    private readonly OrbitLogosPainter _painter = new();
    private readonly List<OrbitChipVisualState> _chipStates = new();
    private readonly List<string> _categories = new();
    private readonly List<Ref<Element>> _categoryRefs = new();
    private readonly HashSet<string> _connectedKeys = new(StringComparer.Ordinal);
    private readonly HashSet<string> _connectingKeys = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failedKeys = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IDisposable> _simConnectTimers = new(StringComparer.Ordinal);

    // Discrete UI state (ONLY updated on discrete user actions, NEVER in the frame loop)
    private readonly State<int> _uiRevision = new(0);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageContainerRef = new();
    private readonly Ref<Element> _stageCanvasRef = new();
    private readonly Ref<Element> _categoryRowRef = new();
    private readonly Ref<Element> _categoryPillRef = new();
    private readonly Ref<Element> _cardRef = new();

    private Action<DrawingSurfacePaintContext>? _stagePaintDelegate;
    private Action<DrawingSurfacePaintContext>? _pillPaintDelegate;

    // Lifecycle & prop tracking
    private IReadOnlyList<OrbitLogo> _activeLogos = OrbitLogosMarks.PreviewLogos;
    private IReadOnlyList<OrbitLogo>? _lastLogosProp;
    private string? _lastSelectedIdProp;
    private bool _initialized;
    private bool _isSideBySide = true;
    private OrbitLogosMetrics _metrics = OrbitLogosMetrics.Compute(860.0);

    // Selection, category, focus & hover state
    private int _selectedIndex = -1;
    private int _categoryIndex;
    private int _hoveredIndex = -1;
    private int _focusedIndex;
    private bool _pointerOverStage;
    private bool _stageFocused;
    private bool _focusVisible;
    private int _tagIndex = -1;
    private double _tagOpacity;
    private double _tagTargetOpacity;

    // Connector tween state (0 -> 1 with 160ms delay + 240ms ease-out enter; 1 -> 0 with 180ms ease-in exit)
    private int _connectorIndex = -1;
    private double _connectProgress;
    private double _connectStart;
    private double _connectTarget;
    private double _connectElapsed;
    private double _connectDelay;
    private double _connectDuration;
    private bool _connectAnimating;

    // Gliding category pill spring state (ArcSpring.Morph)
    private bool _pillInitialized;
    private double _pillX;
    private double _pillXVel;
    private double _pillTargetX;
    private double _pillY;
    private double _pillYVel;
    private double _pillTargetY;
    private double _pillW;
    private double _pillWVel;
    private double _pillTargetW;
    private double _pillH = OrbitLogosMetrics.CategoryHeight;
    private bool _pillNeedsMeasure;

    // Card open/swap spring animation (mutates style override directly, zero DOM rebuilds)
    private double _cardMorph = 1.0;
    private double _cardMorphVel;
    private double _cardSlideX;
    private double _cardSlideVel;
    private bool _cardAnimating;

    // Announcements
    private string _liveAnnouncement = "";
    private bool _announceFlip;

    // Frame clock
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private Action? _onFrameDelegate;

    // Center label tracking (preserves official 4-point sparkle star by default while remaining backwards-compatible)
    private string _centerLabel = "Arc";
    private bool _hasCustomCenterLabel;

    /// <summary>Accessible name of the logo list and title of the idle detail panel.</summary>
    public string Label { get; set; } = "Integrations";

    /// <summary>
    /// Optional center hub text label. When left untouched (default), renders the official 4-point accent sparkle mark;
    /// setting this explicitly renders the label inside the center disc unless <see cref="Center"/> is supplied.
    /// </summary>
    public string CenterLabel
    {
        get => _centerLabel;
        set
        {
            _centerLabel = value ?? "";
            _hasCustomCenterLabel = !string.Equals(_centerLabel, "Arc", StringComparison.Ordinal);
        }
    }

    /// <summary>Custom content placed inside the center hub disc (overrides the default sparkle mark).</summary>
    public Node? Center { get; set; }

    /// <summary>Label of the first category chip that shows every logo.</summary>
    public string AllLabel { get; set; } = "All";

    /// <summary>The integrations to display across the two rings. Defaults to the 14 official preview integrations.</summary>
    public IReadOnlyList<OrbitLogo>? Logos { get; set; }

    /// <summary>Controlled id (or name) of the open logo. Changing this prop selects or closes the card.</summary>
    public string? SelectedId { get; set; }

    /// <summary>Id (or name) of the logo open on first display when <see cref="SelectedId"/> is not set.</summary>
    public string? DefaultSelected { get; set; }

    /// <summary>Multiplies the free rotation speed (1 = 64 s inner CW, 88 s outer CCW; 0 holds still).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Holds the orbit still without selecting a target, for page-level motion controls.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Whether the orbit rotates automatically when mounted and not paused/held.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Optional color override for the concentric ring lines (defaults to <c>BorderSubtle</c>).</summary>
    public Color? RingColor { get; set; }

    /// <summary>Optional color override for the connector line (defaults to <c>Accent</c>).</summary>
    public Color? ConnectorColor { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Maximum square size of the orbit stage in logical pixels (official default 460 px).</summary>
    public double MaxStageSize { get; set; } = OrbitLogosMetrics.MaxStageSize;

    /// <summary>Optional layout override: true forces side-by-side, false forces stacked column, null auto-detects at 760 px.</summary>
    public bool? SideBySideOverride { get; set; }

    /// <summary>
    /// Optional async connection handler. While the returned task runs, the card shows "Connecting…"; if it faults,
    /// the card shows "Could not connect" and "Try again". When null, simulates a 900 ms connection.
    /// </summary>
    public Func<OrbitLogo, Task>? ConnectHandler { get; set; }

    /// <summary>Raised when a logo is selected.</summary>
    public Action<OrbitLogo>? OnSelect { get; set; }

    /// <summary>Raised when selection changes: passes the open logo and its index, or <c>(null, -1)</c> on close.</summary>
    public Action<OrbitLogo?, int>? OnSelectionChanged { get; set; }

    /// <summary>Raised when an integration's connected state changes.</summary>
    public Action<OrbitLogo, bool>? OnConnect { get; set; }

    /// <summary>Raised when the user clicks the Docs button on an integration with <see cref="OrbitLogo.Href"/>.</summary>
    public Action<OrbitLogo, string>? OnOpenDocs { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Index of the currently open logo, or -1.</summary>
    public int SelectedIndex => _selectedIndex;

    /// <summary>Currently open logo, or null.</summary>
    public OrbitLogo? SelectedLogo => _selectedIndex >= 0 && _selectedIndex < _activeLogos.Count ? _activeLogos[_selectedIndex] : null;

    internal OrbitLogosSimulation Simulation => _sim;
    internal OrbitLogosMetrics Metrics => _metrics;
    internal double ConnectProgress => _connectProgress;
    internal int ActiveCategoryIndex => _categoryIndex;
    internal int HoveredIndex => _hoveredIndex;
    internal int FocusedIndex => _focusedIndex;
    internal int TagIndex => _tagIndex;
    internal double TagOpacity => _tagOpacity;
    internal string LiveAnnouncement => _liveAnnouncement;

    /// <summary>Imperatively selects the logo at <paramref name="index"/>, or closes the card for -1.</summary>
    public void Select(int index)
    {
        int clamped = index < 0 || index >= _activeLogos.Count ? -1 : index;
        SelectLogo(clamped, user: false, animate: true, travel: 0);
    }

    /// <summary>Imperatively selects a category by index (0 = All).</summary>
    public void SelectCategory(int index) => SetCategory(index, user: false);

    protected override void OnMount()
    {
        SyncMotionAndSpeed();
        SyncLayoutFromBounds(snap: true);
        EnsureTimer();
    }

    protected override void OnUnmount()
    {
        StopTimer();
        foreach (var timer in _simConnectTimers.Values)
        {
            timer.Dispose();
        }
        _simConnectTimers.Clear();
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private void InvalidateStage() => (_stageCanvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidatePill() => (_categoryPillRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void BumpUi()
    {
        if (IsMounted)
        {
            _uiRevision.Update(v => v + 1);
        }
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!NeedsAnimation())
        {
            return;
        }
        _lastClock = clock.Now;
        _hasLastClock = true;
        _onFrameDelegate ??= OnFrame;
        _timer = clock.Schedule(FrameInterval, _onFrameDelegate);
    }

    private bool NeedsAnimation()
    {
        if (!IsFullMotion)
        {
            return false;
        }
        if (_connectAnimating || _cardAnimating)
        {
            return true;
        }
        if (Math.Abs(_tagOpacity - _tagTargetOpacity) > 0.005)
        {
            return true;
        }
        if (_pillInitialized && (Math.Abs(_pillX - _pillTargetX) > 0.2 || Math.Abs(_pillY - _pillTargetY) > 0.2 || Math.Abs(_pillW - _pillTargetW) > 0.2 || Math.Abs(_pillXVel) > 0.5 || Math.Abs(_pillYVel) > 0.5 || Math.Abs(_pillWVel) > 0.5))
        {
            return true;
        }
        if (AnyChipAnimating())
        {
            return true;
        }
        if (_sim.HasTarget(0) || _sim.HasTarget(1))
        {
            return true;
        }
        bool shouldSpin = AutoPlay && !IsPaused && Speed > 0.0 && !_sim.Held;
        if (shouldSpin || _sim.Spin > 0.002)
        {
            return true;
        }
        return false;
    }

    private bool AnyChipAnimating()
    {
        for (int i = 0; i < _chipStates.Count; i++)
        {
            var s = _chipStates[i];
            GetChipTargets(i, out double targetScale, out double targetOpacity, out double targetSelect, out double targetHover);
            if (Math.Abs(s.Scale - targetScale) > 0.002
                || Math.Abs(s.ScaleVelocity) > 0.01
                || Math.Abs(s.Opacity - targetOpacity) > 0.005
                || Math.Abs(s.SelectBlend - targetSelect) > 0.005
                || Math.Abs(s.HoverBlend - targetHover) > 0.005)
            {
                return true;
            }
        }
        return false;
    }

    private void GetChipTargets(int index, out double scale, out double opacity, out double selectBlend, out double hoverBlend)
    {
        bool isSelected = index == _selectedIndex;
        bool isDim = _categoryIndex != 0 && !InCategory(index);
        bool isHoveredOrFocused = index == _hoveredIndex || (_focusVisible && index == _focusedIndex);

        opacity = isDim ? 0.30 : 1.0;
        selectBlend = isSelected ? 1.0 : 0.0;
        hoverBlend = isHoveredOrFocused ? 1.0 : 0.0;
        if (isDim)
        {
            scale = 0.88;
        }
        else if (isSelected)
        {
            scale = 1.10;
        }
        else if (isHoveredOrFocused)
        {
            scale = 1.08;
        }
        else
        {
            scale = 1.0;
        }
    }

    private void SnapAllVisuals()
    {
        for (int i = 0; i < _chipStates.Count; i++)
        {
            GetChipTargets(i, out double scale, out double opacity, out double selectBlend, out double hoverBlend);
            var s = _chipStates[i];
            s.Scale = scale;
            s.ScaleVelocity = 0.0;
            s.Opacity = opacity;
            s.SelectBlend = selectBlend;
            s.HoverBlend = hoverBlend;
        }
        _tagOpacity = _tagTargetOpacity;
        _connectProgress = _connectTarget;
        _connectAnimating = false;
        if (_connectProgress <= 0.001 && _selectedIndex < 0)
        {
            _connectorIndex = -1;
        }
        _cardMorph = 1.0;
        _cardMorphVel = 0.0;
        _cardSlideX = 0.0;
        _cardSlideVel = 0.0;
        _cardAnimating = false;
        ApplyCardStyleOverride();
    }

    private void OnFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        if (DemoViewport.Enabled && AutoPlay && !_sim.Held &&
            (_viewport ??= new(_rootRef, EnsureTimer)).WaitIfHidden(Root))
            return;

        double dt = _hasLastClock ? (clock.Now - _lastClock).TotalSeconds : FrameDtSec;
        _lastClock = clock.Now;
        _hasLastClock = true;
        if (dt <= 0.0001 || dt > 0.1)
        {
            dt = FrameDtSec;
        }

        SyncMotionAndSpeed();
        if (!IsFullMotion)
        {
            SnapAllVisuals();
            InvalidateStage();
            InvalidatePill();
            return;
        }

        bool stageDirty = false;
        bool pillDirty = false;
        bool keepGoing = false;

        // 1. Advance dual-ring orbital simulation
        if (_sim.Step(dt))
        {
            stageDirty = true;
            keepGoing = true;
        }

        // 2. Advance per-chip Snappy springs & blends
        var snappy = ArcMotionPresets.Snappy;
        double blendStep = 1.0 - Math.Exp(-dt / 0.085); // ~240ms Standard settle
        for (int i = 0; i < _chipStates.Count; i++)
        {
            var s = _chipStates[i];
            GetChipTargets(i, out double tScale, out double tOpacity, out double tSelect, out double tHover);
            if (ArcSpecialParts.StepSpring(ref s.Scale, ref s.ScaleVelocity, tScale, dt, in snappy))
            {
                stageDirty = true;
                keepGoing = true;
            }
            if (StepExponential(ref s.Opacity, tOpacity, blendStep))
            {
                stageDirty = true;
                keepGoing = true;
            }
            if (StepExponential(ref s.SelectBlend, tSelect, blendStep))
            {
                stageDirty = true;
                keepGoing = true;
            }
            if (StepExponential(ref s.HoverBlend, tHover, blendStep))
            {
                stageDirty = true;
                keepGoing = true;
            }
        }

        // 3. Advance connector tether tween
        if (_connectAnimating)
        {
            _connectElapsed += dt;
            double activeTime = _connectElapsed - _connectDelay;
            if (activeTime >= _connectDuration)
            {
                _connectProgress = _connectTarget;
                _connectAnimating = false;
                if (_connectProgress <= 0.001 && _selectedIndex < 0)
                {
                    _connectorIndex = -1;
                }
            }
            else if (activeTime > 0.0)
            {
                double u = Math.Clamp(activeTime / Math.Max(0.001, _connectDuration), 0.0, 1.0);
                // Cubic enter (out) when growing, cubic exit (in) when retracting
                double eased = _connectTarget > _connectStart
                    ? 1.0 - Math.Pow(1.0 - u, 3.0)
                    : u * u * u;
                _connectProgress = _connectStart + (_connectTarget - _connectStart) * eased;
                keepGoing = true;
            }
            else
            {
                keepGoing = true;
            }
            stageDirty = true;
        }

        // 4. Advance floating name tag opacity (Fast = 160ms)
        if (Math.Abs(_tagOpacity - _tagTargetOpacity) > 0.003)
        {
            double step = dt / 0.16;
            _tagOpacity = _tagTargetOpacity > _tagOpacity
                ? Math.Min(_tagTargetOpacity, _tagOpacity + step)
                : Math.Max(_tagTargetOpacity, _tagOpacity - step);
            stageDirty = true;
            if (Math.Abs(_tagOpacity - _tagTargetOpacity) > 0.003)
            {
                keepGoing = true;
            }
            else
            {
                _tagOpacity = _tagTargetOpacity;
                if (_tagOpacity <= 0.001)
                {
                    _tagIndex = -1;
                }
            }
        }

        // 5. Advance gliding category pill (ArcSpring.Morph)
        if (_pillInitialized)
        {
            var morph = ArcMotionPresets.Morph;
            bool movedX = StepPixelSpring(ref _pillX, ref _pillXVel, _pillTargetX, dt, in morph);
            bool movedY = StepPixelSpring(ref _pillY, ref _pillYVel, _pillTargetY, dt, in morph);
            bool movedW = StepPixelSpring(ref _pillW, ref _pillWVel, _pillTargetW, dt, in morph);
            if (movedX || movedY || movedW)
            {
                pillDirty = true;
                keepGoing = true;
            }
        }

        // 6. Advance card morph / slide style override (zero DOM rebuilds)
        if (_cardAnimating)
        {
            var morph = ArcMotionPresets.Morph;
            bool mMoved = ArcSpecialParts.StepSpring(ref _cardMorph, ref _cardMorphVel, 1.0, dt, in morph);
            bool sMoved = StepPixelSpring(ref _cardSlideX, ref _cardSlideVel, 0.0, dt, in ArcMotionPresets.Snappy);
            ApplyCardStyleOverride();
            if (mMoved || sMoved)
            {
                keepGoing = true;
            }
            else
            {
                _cardMorph = 1.0;
                _cardMorphVel = 0.0;
                _cardSlideX = 0.0;
                _cardSlideVel = 0.0;
                _cardAnimating = false;
                ApplyCardStyleOverride();
            }
        }

        if (stageDirty)
        {
            InvalidateStage();
        }
        if (pillDirty)
        {
            InvalidatePill();
        }
        if (keepGoing || NeedsAnimation())
        {
            _onFrameDelegate ??= OnFrame;
        _timer = clock.Schedule(FrameInterval, _onFrameDelegate);
        }
    }

    private static bool StepExponential(ref double current, double target, double alpha)
    {
        double diff = target - current;
        if (Math.Abs(diff) < 0.003)
        {
            if (current != target)
            {
                current = target;
                return true;
            }
            return false;
        }
        current += diff * alpha;
        return true;
    }

    private static bool StepPixelSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double dx = value - target;
        if (Math.Abs(dx) < 0.15 && Math.Abs(velocity) < 0.5)
        {
            if (value != target)
            {
                value = target;
                velocity = 0.0;
                return true;
            }
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return true;
    }

    private void ApplyCardStyleOverride()
    {
        if (_cardRef.Current is not { } cardEl)
        {
            return;
        }
        if (!_cardAnimating && Math.Abs(_cardMorph - 1.0) < 0.002 && Math.Abs(_cardSlideX) < 0.2)
        {
            cardEl.SetStyleOverride("transform", null);
            cardEl.SetStyleOverride("opacity", null);
            return;
        }
        double scale = 0.94 + 0.06 * Math.Clamp(_cardMorph, 0.0, 1.06);
        double opacity = Math.Clamp(_cardMorph * 1.35, 0.0, 1.0);
        cardEl.SetStyleOverride(
            "transform",
            FormattableString.Invariant($"translateX({_cardSlideX:0.##}px) scale({scale:0.####})"));
        cardEl.SetStyleOverride(
            "opacity",
            opacity.ToString("0.###", CultureInfo.InvariantCulture));
    }

    private void SyncPropsBeforeBuild()
    {
        var desiredLogos = Logos is { Count: > 0 } ? Logos : OrbitLogosMarks.PreviewLogos;
        bool logosChanged = !_initialized || !ReferenceEquals(_lastLogosProp, Logos);
        if (logosChanged)
        {
            _lastLogosProp = Logos;
            RebuildLogosData(desiredLogos, restore: _initialized);
        }

        // Sync controlled SelectedId whenever parent changes it
        if (!_initialized)
        {
            _initialized = true;
            _lastSelectedIdProp = SelectedId;
            string? initialKey = SelectedId ?? DefaultSelected;
            int initialIndex = IndexOfKey(initialKey);
            if (initialIndex >= 0)
            {
                _selectedIndex = initialIndex;
                _focusedIndex = initialIndex;
                _connectorIndex = initialIndex;
                _connectProgress = 1.0;
                _connectTarget = 1.0;
                _connectAnimating = false;
                _sim.Held = true;
                _sim.Retarget(_selectedIndex, BuildMatches(), snap: true);
                SnapAllVisuals();
            }
            else
            {
                _sim.Held = _categoryIndex != 0;
                _sim.Retarget(-1, BuildMatches(), snap: true);
                SnapAllVisuals();
            }
        }
        else if (!string.Equals(_lastSelectedIdProp, SelectedId, StringComparison.Ordinal))
        {
            _lastSelectedIdProp = SelectedId;
            int idx = IndexOfKey(SelectedId);
            if (idx != _selectedIndex)
            {
                SelectLogoInternal(idx, user: false, animate: IsFullMotion, travel: 0, bumpUi: false);
            }
        }

        SyncMotionAndSpeed();
        if (SideBySideOverride.HasValue && SideBySideOverride.Value != _isSideBySide)
        {
            _isSideBySide = SideBySideOverride.Value;
            _sim.DetailAngle = _isSideBySide ? 0.0 : Math.PI * 0.5;
            _sim.Retarget(_selectedIndex, BuildMatches(), snap: !IsFullMotion);
        }
    }

    private void RebuildLogosData(IReadOnlyList<OrbitLogo> logos, bool restore)
    {
        string? prevKey = restore && _selectedIndex >= 0 && _selectedIndex < _activeLogos.Count
            ? _activeLogos[_selectedIndex].Key
            : null;
        string? prevCat = restore && _categoryIndex > 0 && _categoryIndex <= _categories.Count
            ? _categories[_categoryIndex - 1]
            : null;

        _activeLogos = logos;
        _categories.Clear();
        _connectedKeys.Clear();
        for (int i = 0; i < logos.Count; i++)
        {
            var logo = logos[i];
            if (!string.IsNullOrWhiteSpace(logo.Category) && !_categories.Contains(logo.Category))
            {
                _categories.Add(logo.Category);
            }
            if (logo.Connected)
            {
                _connectedKeys.Add(logo.Key);
            }
        }

        int totalChips = _categories.Count > 0 ? _categories.Count + 1 : 0;
        _categoryRefs.Clear();
        for (int i = 0; i < totalChips; i++)
        {
            _categoryRefs.Add(new Ref<Element>());
        }
        _pillInitialized = false;
        _pillNeedsMeasure = true;

        _chipStates.Clear();
        for (int i = 0; i < logos.Count; i++)
        {
            _chipStates.Add(new OrbitChipVisualState());
        }

        _sim.Build(logos.Count);
        _sim.DetailAngle = _isSideBySide ? 0.0 : Math.PI * 0.5;
        _sim.CanMove = IsFullMotion;

        _categoryIndex = prevCat is not null ? Math.Max(0, _categories.IndexOf(prevCat) + 1) : 0;
        _selectedIndex = prevKey is not null ? IndexOfKey(prevKey) : -1;
        _hoveredIndex = -1;
        _focusedIndex = Math.Max(0, _selectedIndex);
        _tagIndex = -1;
        _tagOpacity = 0.0;
        _tagTargetOpacity = 0.0;
        _connectorIndex = _selectedIndex;
        _connectProgress = _selectedIndex >= 0 ? 1.0 : 0.0;
        _connectTarget = _connectProgress;
        _connectAnimating = false;
    }

    private void SyncMotionAndSpeed()
    {
        bool full = IsFullMotion;
        bool wasFull = _sim.CanMove;
        _sim.CanMove = full;
        _sim.Speed = AutoPlay ? Math.Max(0.0, Speed) : 0.0;
        _sim.Paused = IsPaused || !AutoPlay;
        _sim.Held = _pointerOverStage || _stageFocused || _selectedIndex >= 0 || _categoryIndex != 0;
        if (wasFull && !full)
        {
            _sim.Retarget(_selectedIndex, BuildMatches(), snap: true);
            SnapAllVisuals();
            InvalidateStage();
            InvalidatePill();
        }
    }

    private void SyncLayoutFromBounds(bool snap)
    {
        if (SideBySideOverride.HasValue)
        {
            return;
        }
        if (_rootRef.Current is not { } rootEl)
        {
            return;
        }
        var rect = rootEl.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = rootEl.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return;
        }
        bool wide = rect.Width >= OrbitLogosMetrics.SideBySideWidth;
        if (wide != _isSideBySide)
        {
            _isSideBySide = wide;
            _sim.DetailAngle = wide ? 0.0 : Math.PI * 0.5;
            _sim.Retarget(_selectedIndex, BuildMatches(), snap: snap || !IsFullMotion);
            BumpUi();
        }
    }

    private int IndexOfKey(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return -1;
        }
        for (int i = 0; i < _activeLogos.Count; i++)
        {
            if (string.Equals(_activeLogos[i].Id, key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        for (int i = 0; i < _activeLogos.Count; i++)
        {
            if (string.Equals(_activeLogos[i].Name, key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private bool InCategory(int index)
    {
        if (index < 0 || index >= _activeLogos.Count)
        {
            return false;
        }
        return _categoryIndex == 0
            || (_categoryIndex <= _categories.Count
                && string.Equals(_activeLogos[index].Category, _categories[_categoryIndex - 1], StringComparison.Ordinal));
    }

    private List<int> CategoryIndices()
    {
        var list = new List<int>(_activeLogos.Count);
        for (int i = 0; i < _activeLogos.Count; i++)
        {
            if (InCategory(i))
            {
                list.Add(i);
            }
        }
        return list;
    }

    private bool[]? BuildMatches()
    {
        if (_categoryIndex == 0)
        {
            return null;
        }
        var matches = new bool[_activeLogos.Count];
        for (int i = 0; i < matches.Length; i++)
        {
            matches[i] = InCategory(i);
        }
        return matches;
    }

    private void SetCategory(int index, bool user)
    {
        if (index < 0 || index > _categories.Count || index == _categoryIndex)
        {
            return;
        }
        _categoryIndex = index;
        MeasureCategoryPillTarget(animate: IsFullMotion);

        if (_selectedIndex >= 0 && !InCategory(_selectedIndex))
        {
            SelectLogoInternal(-1, user, animate: IsFullMotion, travel: 0, bumpUi: false);
        }
        else
        {
            _sim.Held = _pointerOverStage || _stageFocused || _selectedIndex >= 0 || _categoryIndex != 0;
            _sim.Retarget(_selectedIndex, BuildMatches(), snap: !IsFullMotion);
        }

        int count = CategoryIndices().Count;
        Announce(_categoryIndex == 0
            ? $"Showing all {count} {Plural(count)}"
            : $"Showing {count} {_categories[_categoryIndex - 1]} {Plural(count)}");

        if (!IsFullMotion)
        {
            SnapAllVisuals();
        }
        BumpUi();
        InvalidateStage();
        InvalidatePill();
        EnsureTimer();
    }

    private void SelectLogo(int index, bool user, bool animate, int travel)
        => SelectLogoInternal(index, user, animate, travel, bumpUi: true);

    private void SelectLogoInternal(int index, bool user, bool animate, int travel, bool bumpUi)
    {
        if (index == _selectedIndex)
        {
            return;
        }
        if (index >= 0 && !InCategory(index))
        {
            _categoryIndex = 0;
            MeasureCategoryPillTarget(animate && IsFullMotion);
        }

        int previous = _selectedIndex;
        _selectedIndex = index;
        if (index >= 0)
        {
            _focusedIndex = index;
        }

        bool fullAnimate = animate && IsFullMotion;
        _sim.CanMove = IsFullMotion;
        _sim.Held = _pointerOverStage || _stageFocused || _selectedIndex >= 0 || _categoryIndex != 0;
        _sim.Retarget(_selectedIndex, BuildMatches(), snap: !fullAnimate);

        // Animate connector tether (160ms delay + 240ms cubic-out on open; 180ms cubic-in on close)
        if (_selectedIndex >= 0)
        {
            _connectorIndex = _selectedIndex;
            if (!fullAnimate)
            {
                _connectProgress = 1.0;
                _connectTarget = 1.0;
                _connectAnimating = false;
            }
            else if (previous < 0 || _connectProgress < 0.99)
            {
                _connectStart = _connectProgress;
                _connectTarget = 1.0;
                _connectElapsed = 0.0;
                _connectDelay = previous < 0 ? 0.16 : 0.0;
                _connectDuration = 0.24;
                _connectAnimating = true;
            }
        }
        else
        {
            if (!fullAnimate)
            {
                _connectProgress = 0.0;
                _connectTarget = 0.0;
                _connectAnimating = false;
                _connectorIndex = -1;
            }
            else
            {
                _connectStart = _connectProgress;
                _connectTarget = 0.0;
                _connectElapsed = 0.0;
                _connectDelay = 0.0;
                _connectDuration = 0.18;
                _connectAnimating = true;
            }
        }

        // Card entrance / slide motion
        if (_selectedIndex >= 0 && fullAnimate)
        {
            if (previous < 0)
            {
                _cardMorph = 0.0;
                _cardMorphVel = 0.0;
                _cardSlideX = 0.0;
                _cardSlideVel = 0.0;
                _cardAnimating = true;
            }
            else
            {
                int dir = travel != 0 ? travel : (_selectedIndex > previous ? 1 : -1);
                _cardMorph = 1.0;
                _cardMorphVel = 0.0;
                _cardSlideX = dir * 18.0;
                _cardSlideVel = 0.0;
                _cardAnimating = true;
            }
        }
        else
        {
            _cardMorph = 1.0;
            _cardMorphVel = 0.0;
            _cardSlideX = 0.0;
            _cardSlideVel = 0.0;
            _cardAnimating = false;
        }

        if (_selectedIndex >= 0)
        {
            var logo = _activeLogos[_selectedIndex];
            string desc = string.IsNullOrWhiteSpace(logo.Description) ? "" : " " + logo.Description;
            Announce($"{logo.Name} opened, {StatusText(logo)}.{desc}".TrimEnd(' ', '.') + ".");
        }
        else if (previous >= 0 && previous < _activeLogos.Count)
        {
            Announce($"{_activeLogos[previous].Name} closed");
        }

        if (!fullAnimate)
        {
            SnapAllVisuals();
        }
        if (bumpUi)
        {
            BumpUi();
        }
        InvalidateStage();
        InvalidatePill();
        EnsureTimer();

        if (user)
        {
            var openLogo = _selectedIndex >= 0 ? _activeLogos[_selectedIndex] : null;
            if (openLogo is not null)
            {
                OnSelect?.Invoke(openLogo);
            }
            OnSelectionChanged?.Invoke(openLogo, _selectedIndex);
        }
    }

    private void StepSelection(int delta)
    {
        var list = CategoryIndices();
        if (list.Count == 0)
        {
            return;
        }
        int pos = list.IndexOf(_selectedIndex);
        int target = list[((pos < 0 ? 0 : pos) + delta + list.Count) % list.Count];
        SelectLogo(target, user: true, animate: true, travel: delta);
    }

    private void HandleStageKeyDown(KeyEvent e)
    {
        string key = e.Key;
        if (string.Equals(key, "Escape", StringComparison.Ordinal) && _selectedIndex >= 0)
        {
            int prev = _selectedIndex;
            _focusedIndex = prev;
            _focusVisible = true;
            ShowTagFor(prev);
            SelectLogo(-1, user: true, animate: true, travel: 0);
            e.PreventDefault();
            return;
        }

        var list = CategoryIndices();
        if (list.Count == 0)
        {
            return;
        }

        if (string.Equals(key, "Enter", StringComparison.Ordinal) || string.Equals(key, " ", StringComparison.Ordinal) || string.Equals(key, "Space", StringComparison.Ordinal))
        {
            int idx = list.Contains(_focusedIndex) ? _focusedIndex : list[0];
            SelectLogo(idx == _selectedIndex ? -1 : idx, user: true, animate: true, travel: 0);
            e.PreventDefault();
            return;
        }

        int pos = list.IndexOf(_focusedIndex);
        int target;
        int delta;
        switch (key)
        {
            case "ArrowRight":
            case "ArrowDown":
                delta = 1;
                target = list[(Math.Max(pos, 0) + 1) % list.Count];
                break;
            case "ArrowLeft":
            case "ArrowUp":
                delta = -1;
                target = list[(Math.Max(pos, 0) - 1 + list.Count) % list.Count];
                break;
            case "Home":
                delta = -1;
                target = list[0];
                break;
            case "End":
                delta = 1;
                target = list[^1];
                break;
            default:
                return;
        }

        e.PreventDefault();
        _focusedIndex = target;
        _focusVisible = true;
        ShowTagFor(target);
        if (_selectedIndex >= 0)
        {
            SelectLogo(target, user: true, animate: true, travel: delta);
        }
        else
        {
            InvalidateStage();
            EnsureTimer();
        }
    }

    private void ShowTagFor(int index)
    {
        if (index < 0 || index >= _activeLogos.Count)
        {
            HideTag();
            return;
        }
        _tagIndex = index;
        _tagTargetOpacity = 1.0;
        if (!IsFullMotion)
        {
            _tagOpacity = 1.0;
        }
        InvalidateStage();
        EnsureTimer();
    }

    private void HideTag()
    {
        _tagTargetOpacity = 0.0;
        if (!IsFullMotion)
        {
            _tagOpacity = 0.0;
            _tagIndex = -1;
        }
        InvalidateStage();
        EnsureTimer();
    }

    private void StartConnect(OrbitLogo logo)
    {
        string key = logo.Key;
        if (_connectingKeys.Contains(key) || _connectedKeys.Contains(key))
        {
            return;
        }
        _failedKeys.Remove(key);
        _connectingKeys.Add(key);
        Announce($"Connecting {logo.Name}");
        BumpUi();

        if (ConnectHandler is { } handler)
        {
            _ = RunConnectHandlerAsync(logo, key, handler);
            return;
        }

        // Default 900ms simulated connection driven by UIRoot.Clock for deterministic headless testing
        if (Root?.Clock is { } clock)
        {
            if (_simConnectTimers.TryGetValue(key, out var prevTimer))
            {
                prevTimer.Dispose();
            }
            _simConnectTimers[key] = clock.Schedule(SimulatedConnectDelay, () =>
            {
                _simConnectTimers.Remove(key);
                if (!IsMounted)
                {
                    return;
                }
                FinishConnect(logo, key, succeeded: true);
            });
        }
        else
        {
            FinishConnect(logo, key, succeeded: true);
        }
    }

    private async Task RunConnectHandlerAsync(OrbitLogo logo, string key, Func<OrbitLogo, Task> handler)
    {
        bool ok = false;
        try
        {
            await handler(logo);
            ok = true;
        }
        catch (Exception)
        {
            // Rejected connection is surfaced in card state ("Could not connect" / "Try again").
        }
        if (IsMounted)
        {
            FinishConnect(logo, key, succeeded: ok);
        }
    }

    private void FinishConnect(OrbitLogo logo, string key, bool succeeded)
    {
        _connectingKeys.Remove(key);
        if (succeeded)
        {
            _failedKeys.Remove(key);
            _connectedKeys.Add(key);
            Announce($"{logo.Name} connected");
            OnConnect?.Invoke(logo, true);
        }
        else
        {
            _failedKeys.Add(key);
            Announce($"Could not connect {logo.Name}. Try again.");
        }
        BumpUi();
        InvalidateStage();
    }

    private void Announce(string message)
    {
        _announceFlip = !_announceFlip;
        _liveAnnouncement = _announceFlip ? message : message + "\u200B";
    }

    private static string Plural(int count) => count == 1 ? "integration" : "integrations";

    private string StatusText(OrbitLogo logo)
    {
        string key = logo.Key;
        return _connectedKeys.Contains(key)
            ? "connected"
            : _connectingKeys.Contains(key)
                ? "connecting"
                : "not connected";
    }

    private int HitTestLogo(PointerEvent e)
    {
        if (_stageCanvasRef.Current is not { } el)
        {
            return -1;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 1f || rect.Height <= 1f)
        {
            return -1;
        }
        float mx = e.Position.X - rect.Left;
        float my = e.Position.Y - rect.Top;
        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.5f;

        float hitR = (float)(_metrics.ChipSize * 0.5) + 4f;
        float bestD2 = hitR * hitR;
        int best = -1;
        for (int i = 0; i < _activeLogos.Count && i < _sim.Count; i++)
        {
            var (ox, oy) = _sim.Offset(i, _metrics.InnerRadius, _metrics.OuterRadius);
            float dx = mx - (cx + (float)ox);
            float dy = my - (cy + (float)oy);
            float d2 = dx * dx + dy * dy;
            if (d2 <= bestD2)
            {
                bestD2 = d2;
                best = i;
            }
        }
        return best;
    }

    private void MeasureCategoryPillTarget(bool animate)
    {
        if (_categoryIndex < 0 || _categoryIndex >= _categoryRefs.Count)
        {
            return;
        }
        if (_categoryRowRef.Current is not { } rowEl || _categoryRefs[_categoryIndex].Current is not { } chipEl)
        {
            _pillNeedsMeasure = true;
            return;
        }
        var rowRect = rowEl.GetBoundingClientRect();
        var chipRect = chipEl.GetBoundingClientRect();
        if (!rowRect.IsFinite || !chipRect.IsFinite || chipRect.Width <= 1f)
        {
            _pillNeedsMeasure = true;
            return;
        }
        _pillNeedsMeasure = false;
        double targetX = chipRect.Left - rowRect.Left;
        double targetY = chipRect.Top - rowRect.Top;
        double targetW = chipRect.Width;
        double targetH = chipRect.Height > 1f ? chipRect.Height : OrbitLogosMetrics.CategoryHeight;
        _pillTargetX = targetX;
        _pillTargetY = targetY;
        _pillTargetW = targetW;
        _pillH = targetH;
        if (!_pillInitialized || !animate || !IsFullMotion)
        {
            _pillInitialized = true;
            _pillX = targetX;
            _pillY = targetY;
            _pillW = targetW;
            _pillXVel = 0.0;
            _pillYVel = 0.0;
            _pillWVel = 0.0;
        }
    }

    private void PaintCategoryPill(DrawingSurfacePaintContext ctx)
    {
        if (_categories.Count == 0)
        {
            return;
        }
        if (!_pillInitialized || _pillNeedsMeasure)
        {
            MeasureCategoryPillTarget(animate: false);
        }
        if (!_pillInitialized || _pillW <= 1.0)
        {
            return;
        }
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        float h = (float)_pillH;
        var rect = new Rect(box.X + (float)_pillX, box.Y + (float)_pillY, (float)_pillW, h);
        ctx.DrawingContext.FillRoundRect(new RoundRect(rect, h * 0.5f), tokens.Accent);
    }

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        float side = MathF.Min(box.Width, box.Height);
        if (side <= 1f)
        {
            return;
        }

        double layoutWidth = _isSideBySide ? Math.Max(OrbitLogosMetrics.SideBySideWidth, side / 0.58) : side;
        _metrics = OrbitLogosMetrics.FromStageSide(side, layoutWidth, _isSideBySide);

        var tokens = ArcThemeManager.Tokens;
        bool drawCenterMark = Center is null;
        string? customLabel = _hasCustomCenterLabel ? _centerLabel : null;

        _painter.PaintStage(
            ctx.DrawingContext,
            ctx.TextEngine,
            box,
            in _metrics,
            _sim,
            _activeLogos,
            _chipStates,
            _connectedKeys,
            _selectedIndex,
            _connectorIndex,
            _connectProgress,
            _hoveredIndex,
            _focusedIndex,
            _focusVisible && _stageFocused,
            _tagIndex,
            _tagOpacity,
            drawCenterMark,
            customLabel,
            RingColor,
            ConnectorColor,
            tokens);
    }

    protected override Node Build()
    {
        _ = _uiRevision.Value;
        SyncPropsBeforeBuild();

        _stagePaintDelegate ??= PaintStage;
        _pillPaintDelegate ??= PaintCategoryPill;

        double maxSide = MaxStageSize > 0 ? MaxStageSize : OrbitLogosMetrics.MaxStageSize;
        double stageSide = _isSideBySide ? Math.Min(maxSide, 412.0) : Math.Min(maxSide, 360.0);
        double layoutWidth = _isSideBySide ? Math.Max(OrbitLogosMetrics.SideBySideWidth, stageSide / 0.58) : stageSide;
        _metrics = OrbitLogosMetrics.FromStageSide(stageSide, layoutWidth, _isSideBySide);

        var stage = BuildStage(stageSide);
        var categoryRow = BuildCategoryRow();
        var detailPanel = BuildDetailPanel();

        var liveRegion = new UIText(_liveAnnouncement)
        {
            Class = "sr-only",
            Style = "position: absolute; width: 1px; height: 1px; overflow: hidden; opacity: 0; pointer-events: none;",
        };
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["data-slot"] = "arc-orbit-logos-live";

        Node layoutNode;
        if (_isSideBySide)
        {
            var rightColumnChildren = new NodeList();
            if (categoryRow is not null)
            {
                rightColumnChildren.Add(categoryRow);
            }
            rightColumnChildren.Add(detailPanel);

            layoutNode = new Div
            {
                Class = "flex w-full items-center",
                Style = FormattableString.Invariant($"gap: {OrbitLogosMetrics.ColumnGap:0}px;"),
                Children =
                [
                    stage,
                    new Div
                    {
                        Class = "flex flex-1 flex-col justify-center min-w-0",
                        Style = FormattableString.Invariant($"gap: {OrbitLogosMetrics.RowGap:0}px;"),
                        Children = rightColumnChildren,
                    },
                ],
            };
        }
        else
        {
            var colChildren = new NodeList();
            if (categoryRow is not null)
            {
                colChildren.Add(categoryRow);
            }
            colChildren.Add(new Div { Class = "flex w-full justify-center", Children = [stage] });
            colChildren.Add(detailPanel);

            layoutNode = new Div
            {
                Class = "flex w-full flex-col",
                Style = FormattableString.Invariant($"gap: {OrbitLogosMetrics.RowGap:0}px;"),
                Children = colChildren,
            };
        }

        var root = new Div
        {
            Ref = _rootRef,
            Children = [layoutNode, liveRegion],
        };
        root.Attributes["data-selected"] = _selectedIndex >= 0 ? _activeLogos[_selectedIndex].Key : "";
        root.Attributes["data-category"] = _categoryIndex == 0 ? AllLabel : _categories[_categoryIndex - 1];
        root.Attributes["data-layout"] = _isSideBySide ? "side-by-side" : "stacked";

        return ArcSpecialParts.Style(
            root,
            "arc-orbit-logos",
            "relative flex w-full flex-col text-foreground",
            Class,
            Rest);
    }

    private Node BuildStage(double stageSide)
    {
        float sideF = (float)stageSide;
        var canvas = new DrawingSurface(_stagePaintDelegate!)
        {
            Ref = _stageCanvasRef,
            Width = sideF,
            Height = sideF,
            ClipToBounds = false,
            Style = FormattableString.Invariant($"width: {sideF:0}px; height: {sideF:0}px;"),
        };

        var stageChildren = new NodeList { canvas };
        if (Center is not null)
        {
            float discSize = (float)_metrics.DiscSize;
            float offset = (sideF - discSize) * 0.5f;
            var centerWrap = new Div
            {
                Class = "pointer-events-none absolute flex items-center justify-center",
                Style = FormattableString.Invariant($"left: {offset:0.##}px; top: {offset:0.##}px; width: {discSize:0.##}px; height: {discSize:0.##}px;"),
                Children = [Center],
            };
            centerWrap.Attributes["data-slot"] = "arc-orbit-logos-center";
            stageChildren.Add(centerWrap);
        }

        var stage = new Div
        {
            Ref = _stageContainerRef,
            Role = Role.List,
            AriaLabel = Label,
            TabIndex = 0,
            Class = "relative shrink-0 select-none outline-none cursor-pointer",
            Style = FormattableString.Invariant($"width: {sideF:0}px; height: {sideF:0}px;"),
            OnPointerEnter = _ =>
            {
                _pointerOverStage = true;
                SyncMotionAndSpeed();
                EnsureTimer();
            },
            OnPointerMove = e =>
            {
                if (!_pointerOverStage)
                {
                    _pointerOverStage = true;
                    SyncMotionAndSpeed();
                }
                int hit = HitTestLogo(e);
                if (hit != _hoveredIndex)
                {
                    _hoveredIndex = hit;
                    if (hit >= 0 && e.PointerType != PointerType.Touch)
                    {
                        ShowTagFor(hit);
                    }
                    else if (!_focusVisible)
                    {
                        HideTag();
                    }
                    InvalidateStage();
                    EnsureTimer();
                }
            },
            OnPointerLeave = _ =>
            {
                _pointerOverStage = false;
                if (_hoveredIndex != -1)
                {
                    _hoveredIndex = -1;
                }
                if (!_focusVisible)
                {
                    HideTag();
                }
                SyncMotionAndSpeed();
                InvalidateStage();
                EnsureTimer();
            },
            OnFocus = _ =>
            {
                _stageFocused = true;
                _focusVisible = true;
                var list = CategoryIndices();
                if (list.Count > 0 && !list.Contains(_focusedIndex))
                {
                    _focusedIndex = _selectedIndex >= 0 ? _selectedIndex : list[0];
                }
                ShowTagFor(_focusedIndex);
                SyncMotionAndSpeed();
                InvalidateStage();
                EnsureTimer();
            },
            OnBlur = _ =>
            {
                _stageFocused = false;
                _focusVisible = false;
                if (_hoveredIndex < 0)
                {
                    HideTag();
                }
                SyncMotionAndSpeed();
                InvalidateStage();
                EnsureTimer();
            },
            OnClick = e =>
            {
                int hit = HitTestLogo(e);
                if (hit >= 0 && hit < _activeLogos.Count)
                {
                    _focusVisible = false;
                    SelectLogo(hit == _selectedIndex ? -1 : hit, user: true, animate: true, travel: 0);
                }
            },
            OnKeyDown = HandleStageKeyDown,
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-orbit-logos-stage";
        return stage;
    }

    private Node? BuildCategoryRow()
    {
        if (_categories.Count == 0)
        {
            return null;
        }

        int total = _categories.Count + 1;
        var buttons = new NodeList(total);
        for (int i = 0; i < total; i++)
        {
            int idx = i;
            string label = i == 0 ? AllLabel : _categories[i - 1];
            bool active = i == _categoryIndex;
            var btn = new UIButton
            {
                Key = "cat-" + idx.ToString(CultureInfo.InvariantCulture),
                Ref = _categoryRefs[idx],
                AriaLabel = label,
                Class = ArcSpecialParts.Cn(
                    "relative z-[1] inline-flex shrink-0 items-center justify-center rounded-pill text-sm font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background",
                    active
                        ? "bg-transparent text-accent-foreground"
                        : "bg-surface-muted text-secondary hover:bg-border"),
                Style = FormattableString.Invariant($"height: {OrbitLogosMetrics.CategoryHeight:0}px; padding: 0 13px;"),
                OnClick = _ => SetCategory(idx, user: true),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-orbit-logos-chip";
            btn.Attributes["data-active"] = active ? "true" : "false";
            buttons.Add(btn);
        }

        var pillSurface = new DrawingSurface(_pillPaintDelegate!)
        {
            Ref = _categoryPillRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0",
            Style = "width: 100%; height: 100%;",
        };

        var row = new Div
        {
            Ref = _categoryRowRef,
            Class = "relative inline-flex flex-wrap items-center gap-1 pb-1",
            Children =
            [
                pillSurface,
                .. buttons,
            ],
        };
        row.Attributes["data-slot"] = "arc-orbit-logos-categories";
        return row;
    }

    private Node BuildDetailPanel()
    {
        Node content = _selectedIndex >= 0 && _selectedIndex < _activeLogos.Count
            ? BuildDetailCard(_activeLogos[_selectedIndex])
            : BuildIdlePanel();

        var panel = new Div
        {
            Class = "flex w-full flex-col justify-center",
            Style = FormattableString.Invariant($"min-height: {OrbitLogosMetrics.DetailMinHeight:0}px;"),
            Children = [content],
        };
        panel.Attributes["data-slot"] = "arc-orbit-logos-detail";
        return panel;
    }

    private Node BuildIdlePanel()
    {
        var scope = CategoryIndices();
        int connectedInScope = 0;
        for (int i = 0; i < scope.Count; i++)
        {
            if (_connectedKeys.Contains(_activeLogos[scope[i]].Key))
            {
                connectedInScope++;
            }
        }
        int totalConnected = 0;
        for (int i = 0; i < _activeLogos.Count; i++)
        {
            if (_connectedKeys.Contains(_activeLogos[i].Key))
            {
                totalConnected++;
            }
        }

        string kind = _categoryIndex == 0 ? "" : _categories[_categoryIndex - 1] + " ";
        string summary = $"{scope.Count} {kind}{Plural(scope.Count)}, {connectedInScope} connected";
        string totalText = $"{totalConnected} of {_activeLogos.Count} connected in total";

        var idle = new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new UIText(Label) { Class = "text-[22px] font-semibold text-foreground leading-tight" },
                new UIText(summary) { Class = "text-sm text-secondary" },
                new UIText("Pick a logo to see what it does and connect it. Arrow keys step through them.") { Class = "text-sm text-muted leading-relaxed" },
                new UIText(totalText) { Class = "mt-1.5 text-xs text-muted" },
            ],
        };
        idle.Attributes["data-slot"] = "arc-orbit-logos-idle";
        return idle;
    }

    private Node BuildDetailCard(OrbitLogo logo)
    {
        string key = logo.Key;
        bool isConnected = _connectedKeys.Contains(key);
        bool isConnecting = _connectingKeys.Contains(key);
        bool isFailed = _failedKeys.Contains(key);

        // Header badge (40×40 SurfaceMuted pill with crisp 22×22 SVG vector mark or initial fallback)
        Node badgeChild;
        var markDoc = OrbitLogosMarks.ResolveMark(logo);
        if (markDoc is not null)
        {
            var svg = new AwAUI.UI.Svg(markDoc)
            {
                Class = logo.Color.HasValue ? "pointer-events-none shrink-0" : "pointer-events-none shrink-0 text-foreground",
                Style = logo.Color.HasValue
                    ? FormattableString.Invariant($"width: 22px; height: 22px; color: {ArcSpecialParts.CssColor(logo.Color.Value)};")
                    : "width: 22px; height: 22px;",
            };
            svg.Attributes["aria-hidden"] = "true";
            badgeChild = svg;
        }
        else
        {
            string initial = logo.Name.Length > 0 ? logo.Name[..1].ToUpperInvariant() : "?";
            badgeChild = new UIText(initial) { Class = "text-sm font-semibold text-foreground" };
        }

        var titleChildren = new NodeList
        {
            new UIText(logo.Name) { Class = "text-lg font-semibold text-foreground truncate leading-snug" },
        };
        if (!string.IsNullOrWhiteSpace(logo.Category))
        {
            titleChildren.Add(new UIText(logo.Category) { Class = "text-xs text-muted" });
        }

        var header = new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex size-10 shrink-0 items-center justify-center rounded-pill bg-surface-muted",
                    Children = [badgeChild],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                    Children = titleChildren,
                },
            ],
        };

        // Status row
        SvgDocument statusGlyph;
        string statusText;
        string statusToneClass;
        if (isConnected)
        {
            statusGlyph = ArcIcons.CircleCheck;
            statusText = "Connected";
            statusToneClass = "text-success";
        }
        else if (isConnecting)
        {
            statusGlyph = ArcIcons.LoaderCircle;
            statusText = "Connecting…";
            statusToneClass = "text-secondary";
        }
        else if (isFailed)
        {
            statusGlyph = ArcIcons.Link;
            statusText = "Could not connect";
            statusToneClass = "text-danger";
        }
        else
        {
            statusGlyph = ArcIcons.Link;
            statusText = "Not connected";
            statusToneClass = "text-muted";
        }

        var statusRow = new Div
        {
            Class = ArcSpecialParts.Cn("flex items-center gap-1.5 text-sm", statusToneClass),
            Children =
            [
                ArcSpecialParts.Glyph(statusGlyph, "size-4 shrink-0 pointer-events-none"),
                new UIText(statusText),
            ],
        };
        statusRow.Attributes["data-slot"] = "arc-orbit-logos-status";

        // Actions row
        var actionChildren = new NodeList();
        if (!isConnected)
        {
            string connectText = isConnecting ? "Connecting…" : isFailed ? "Try again" : "Connect";
            var connectBtn = new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                IsLoading = isConnecting,
                OnClick = _ => StartConnect(logo),
                Children = [new UIText(connectText)],
            };
            connectBtn.Rest = new AttributeDictionary
            {
                ["aria-label"] = $"{connectText} {logo.Name}",
            };
            var connectWrap = new Span { Class = "inline-flex", Children = [connectBtn] };
            connectWrap.Attributes["data-slot"] = "arc-orbit-logos-connect";
            actionChildren.Add(connectWrap);
        }

        if (!string.IsNullOrWhiteSpace(logo.Href))
        {
            string href = logo.Href!;
            var docsBtn = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => OnOpenDocs?.Invoke(logo, href),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.ExternalLink, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText("Docs"),
                ],
            };
            docsBtn.Rest = new AttributeDictionary
            {
                ["aria-label"] = $"{logo.Name} docs",
            };
            var docsWrap = new Span { Class = "inline-flex", Children = [docsBtn] };
            docsWrap.Attributes["data-slot"] = "arc-orbit-logos-docs";
            actionChildren.Add(docsWrap);
        }

        actionChildren.Add(new Div { Class = "flex-1" });

        var prevBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => StepSelection(-1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-4 shrink-0 pointer-events-none")],
        };
        prevBtn.Rest = new AttributeDictionary
        {
            ["aria-label"] = "Previous integration",
        };
        var prevWrap = new Span { Class = "inline-flex", Children = [prevBtn] };
        prevWrap.Attributes["data-slot"] = "arc-orbit-logos-prev";
        actionChildren.Add(prevWrap);

        var nextBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => StepSelection(1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-4 shrink-0 pointer-events-none")],
        };
        nextBtn.Rest = new AttributeDictionary
        {
            ["aria-label"] = "Next integration",
        };
        var nextWrap = new Span { Class = "inline-flex", Children = [nextBtn] };
        nextWrap.Attributes["data-slot"] = "arc-orbit-logos-next";
        actionChildren.Add(nextWrap);

        var cardChildren = new NodeList { header };
        if (!string.IsNullOrWhiteSpace(logo.Description))
        {
            cardChildren.Add(new UIText(logo.Description) { Class = "text-sm leading-relaxed text-secondary" });
        }
        cardChildren.Add(statusRow);
        cardChildren.Add(new Div { Class = "flex items-center gap-1 pt-0.5", Children = actionChildren });

        var card = new Div
        {
            Ref = _cardRef,
            Role = Role.Group,
            AriaLabel = logo.Name,
            Class = "flex w-full flex-col gap-3 rounded-panel border border-border bg-surface-raised p-5 shadow-raised",
            Children = cardChildren,
        };
        card.Attributes["data-slot"] = "arc-orbit-logos-card";
        card.Attributes["data-logo-key"] = key;
        return card;
    }
}
