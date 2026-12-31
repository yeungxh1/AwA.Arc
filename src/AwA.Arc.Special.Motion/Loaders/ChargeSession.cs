using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Live EV/device charging session card (Arc Charge session, 1:1 fidelity with <c>TKCode.Arc.ChargeSession</c>):
/// brushed-metal charger whose S-cable carries energy packets into a horizontal battery pack toward a draggable charge
/// limit, paired with a tapering power curve with live dot, 2x2 tabular telemetry grid (Power, Energy added, Time to
/// limit, Cost), responsive container breakpoints (wide / stacked / compact), and a fixed-width crossfading action button.
/// All frame updates render imperatively via <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero DOM rebuilds.
/// </summary>
public sealed partial class ChargeSession : Component
{
    /// <summary>Wait duration after the last limit change before raising <see cref="LimitChanged"/>.</summary>
    internal static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(350);

    private static readonly TimeSpan s_activeStep = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_reducedStep = TimeSpan.FromMilliseconds(33);
    private static readonly SpringSpec s_uiSpring = SpringSpec.FromVisual(0.42, 0.22);
    private const double FastTweenSeconds = 0.16;
    private const double TouchSlop = 4.0;

    private enum DragSource { None, Hero, Curve }

    // Element refs (all live updates occur imperatively with zero DOM rebuilds)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _rowsRef = new();
    private readonly Ref<Element> _headerSurfaceRef = new();
    private readonly Ref<Element> _heroWrapRef = new();
    private readonly Ref<Element> _heroSurfaceRef = new();
    private readonly Ref<Element> _handleBtnRef = new();
    private readonly Ref<Element> _lowerRef = new();
    private readonly Ref<Element> _curveSurfaceRef = new();
    private readonly Ref<Element> _statsSurfaceRef = new();
    private readonly Ref<Element> _footerWrapRef = new();
    private readonly Ref<Element> _actionBtnRef = new();
    private readonly Ref<Element> _actionSurfaceRef = new();

    // Pure simulation & packet pool
    private readonly ChargeSessionModel _model = new();
    private readonly ChargeSessionFlow _flow = new();
    private readonly ChargeSessionRenderCache _renderCache = new();
    private readonly List<string> _announcements = new();

    // Runtime state
    private bool _initialized;
    private bool _themeSubscribed;
    private ArcMotionLevel _effectiveMotion = ArcMotionLevel.Full;
    private CultureInfo _culture = ChargeSessionFormat.Culture("en-US");
    private ChargeSessionLayoutBand _layoutBand = ChargeSessionLayoutBand.Wide;
    private float _heroWidth = 816f;
    private float _curveHeight;
    private double _pulse;

    // UI transition state (all stepped smoothly in the same loop, zero DOM rebuilds)
    private bool _isHeld;
    private double _heldMix;
    private double _heldScale = 1.0;
    private double _heldScaleVel;
    private bool _handleFocused;

    private bool _actionHovered;
    private bool _actionPressed;
    private bool _actionFocused;
    private double _solidMix;
    private double _hoverMix;
    private double _pressScale = 1.0;
    private double _pressScaleVel;
    private double _stopLayerOp = 1.0;
    private double _resumeLayerOp;
    private double _newLayerOp;
    private double _statusAccentMix = 1.0;

    // Live cached display values (formatted only when inputs change)
    private ChargeSessionState _state = ChargeSessionState.Charging;
    private double _charge = 28.0;
    private double _power;
    private double _energy;
    private decimal _cost;
    private double? _minutes;

    private string _chargeText = "28%";
    private string _statusText = "Charging";
    private string _limitText = "80%";
    private string _curveReadingText = "0 kW at 28%";
    private string _powerAxisText = "180 kW";
    private string _axis0Text = "0%";
    private string _axis50Text = "50%";
    private string _axis100Text = "100%";
    private string _powerValueText = "0 kW";
    private string _energyValueText = "0.0 kWh";
    private string _timeNameText = "Time to 80%";
    private string _timeValueText = "15 min";
    private string _costValueText = "$0.00";
    private string _limitValueText = "Charge limit 80%";

    private long _shownCharge = long.MinValue;
    private long _shownPower = long.MinValue;
    private long _shownEnergy = long.MinValue;
    private decimal _shownCost = decimal.MinValue;
    private long _shownTime = long.MinValue;
    private long _shownLimit = long.MinValue;
    private ChargeSessionState? _shownState;

    // Prop change tracking across parent re-renders
    private double? _lastLimitProp;
    private bool _lastPausedProp;
    private ArcMotionLevel? _lastMotionProp;
    private string? _lastLocaleProp;
    private string? _lastCurrencyProp;
    private string? _lastCurrencySymbolProp;
    private decimal _lastRateProp = decimal.MinValue;
    private double _lastMaxPowerProp = double.NaN;
    private double _lastCapacityProp = double.NaN;
    private double _lastStartChargeProp = double.NaN;
    private double _lastTaperAtProp = double.NaN;
    private double _lastMinLimitProp = double.NaN;
    private Color? _lastAccentProp;
    private ChargeSessionLabels? _lastLabelsProp;
    private ChargeSessionLabels? _lastEffectiveLabelsProp;
    private double? _lastWidthProp;

    // Drag gesture tracking
    private DragSource _dragSource;
    private long _dragPointerId = -1;
    private bool _dragTouchPending;
    private Point _dragPressPos;
    private Rect _dragRect;

    // Timers (driven by Root.Clock for deterministic ManualUIClock tests)
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _frameInterval;
    private IDisposable? _settleTimer;
    private int _settleToken;
    private Action? _onFrameTickDelegate;

    // Cached discrete DOM attribute state to avoid redundant per-frame style invalidations
    private bool _domSynced;
    private ChargeSessionState _domState;
    private double _domLimit;
    private double _domMinLimit;
    private ChargeSessionLayoutBand _domBand;
    private string? _domAriaLabel;
    private string? _domLimitValueText;
    private string? _domLimitLabel;
    private bool _domHeld;
    private string? _domActionLabel;

    // Test inspection fields
    private Point _lastDotCenter;

    /// <summary>The charger or device name, shown as the card's heading.</summary>
    public string Title { get; set; } = "Bay 6 rapid point";

    /// <summary>The line under the title; empty hides it.</summary>
    public string Location { get; set; } = "Lantern Quay depot, 180 kW";

    /// <summary>The card's accessible name; null uses <see cref="Title"/>.</summary>
    public string? AccessibleLabel { get; set; }

    /// <summary>Usable battery capacity in kWh (backwards-compatible property name).</summary>
    public double CapacityKwh { get; set; } = 82.0;

    /// <summary>Optional usable battery capacity in kWh (official <c>TKCode.Arc</c> alias overriding <see cref="CapacityKwh"/>).</summary>
    public double? Capacity { get; set; }

    /// <summary>Peak charging power in kW (backwards-compatible property name).</summary>
    public double MaxPowerKw { get; set; } = 180.0;

    /// <summary>Optional peak charging power in kW (official <c>TKCode.Arc</c> alias overriding <see cref="MaxPowerKw"/>).</summary>
    public double? MaxPower { get; set; }

    /// <summary>State of charge in percent when a session starts, and where <see cref="StartNewSession"/> returns to.</summary>
    public double StartCharge { get; set; } = 28.0;

    /// <summary>Charge limit in whole percent, between <see cref="MinLimit"/> and 100.</summary>
    public double Limit { get; set; } = 80.0;

    /// <summary>Lowest limit the marker can be set to, in percent (default 50).</summary>
    public double MinLimit { get; set; } = 50.0;

    /// <summary>State of charge in percent where power starts to taper toward full (default 55).</summary>
    public double TaperAt { get; set; } = 55.0;

    /// <summary>Price per kWh in the session currency (backwards-compatible property name).</summary>
    public decimal RatePerKwh { get; set; } = 0.39m;

    /// <summary>Optional price per kWh (official <c>TKCode.Arc</c> alias overriding <see cref="RatePerKwh"/>).</summary>
    public decimal? Rate { get; set; }

    /// <summary>ISO 4217 code of the cost's currency (default <c>"USD"</c>).</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>Legacy currency symbol override when set to a non-<c>"$"</c> value with default <c>"USD"</c>.</summary>
    public string CurrencySymbol { get; set; } = "$";

    /// <summary>Locale name used to format the cost and numbers (e.g. <c>"en-US"</c>, <c>"de-DE"</c>).</summary>
    public string Locale { get; set; } = "en-US";

    /// <summary>Multiplies simulated time: at 1, one second on screen is 40 seconds of charging. 0 holds the session while packets flow.</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Holds the session and the flow on their current frame. The limit and action button still work.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Optional accent color override for the energy, fill, LED, travelled curve, and live point; null uses theme Accent.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional custom charge curve mapping state of charge (0..1) to power share (0..1).</summary>
    public Func<double, double>? PowerCurve { get; set; }

    /// <summary>Localized labels and formatters; null uses English defaults.</summary>
    private ChargeSessionLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ChargeSessionLabels Labels
    {
        get => _labelsOverride ?? ChargeSessionLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional explicit card width in logical pixels (e.g. 520 stacked or 340 compact).</summary>
    public double? Width { get; set; }

    /// <summary>Optional per-instance motion level override; null follows theme <see cref="ArcThemeState.MotionLevel"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Legacy state-changed callback receiving the new <see cref="ChargeSessionState"/>.</summary>
    public Action<ChargeSessionState>? OnStateChanged { get; set; }

    /// <summary>Rich state-changed callback matching official <c>TKCode.Arc.ChargeSession.StateChanged</c>.</summary>
    public Action<ChargeSessionStateChangedEventArgs>? StateChanged { get; set; }

    /// <summary>Legacy settled limit-changed callback receiving the new limit in percent.</summary>
    public Action<double>? OnLimitChanged { get; set; }

    /// <summary>Rich settled limit-changed callback matching official <c>TKCode.Arc.ChargeSession.LimitChanged</c>.</summary>
    public Action<ChargeSessionLimitChangedEventArgs>? LimitChanged { get; set; }

    /// <summary>Optional callback invoked on mount with this live instance for imperative control.</summary>
    public Action<ChargeSession>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current session state: <see cref="ChargeSessionState.Charging"/>, <see cref="ChargeSessionState.Stopped"/>, or <see cref="ChargeSessionState.Complete"/>.</summary>
    public ChargeSessionState State => _state;

    /// <summary>Current state of charge in percent (rounded to a tenth).</summary>
    public double Charge => _charge;

    /// <summary>Current charging power in whole kW.</summary>
    public double Power => _power;

    /// <summary>Energy added this session in kWh (rounded to a tenth).</summary>
    public double EnergyAdded => _energy;

    /// <summary>Cost of the energy added, rounded to the currency's digits.</summary>
    public decimal Cost => _cost;

    /// <summary>Whole minutes of charging at full power to the limit; null while stopped or complete.</summary>
    public double? MinutesToLimit => _minutes;

    /// <summary>Current coerced charge limit in percent.</summary>
    public double CurrentLimit => _model.Limit;

    internal ChargeSessionModel Model => _model;
    internal ChargeSessionFlow Flow => _flow;
    internal Point DotCenter => _lastDotCenter;
    internal double HeldMix => _heldMix;
    internal IReadOnlyList<string> Announcements => _announcements;

    private ChargeSessionLabels EffectiveLabels =>
        _labelsOverride ?? ChargeSessionLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private ArcMotionLevel ComputeMotionLevel() => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsMotionFull => ComputeMotionLevel() == ArcMotionLevel.Full;

    private string? EffectiveSymbolOverride()
        => string.Equals(Currency, "USD", StringComparison.OrdinalIgnoreCase) && !string.Equals(CurrencySymbol, "$", StringComparison.Ordinal)
            ? CurrencySymbol
            : null;

    /// <summary>Stops charging: power drains, last packets land, and the session waits for <see cref="Resume"/>.</summary>
    public void Stop() => ApplyTransition(_model.Stop(!IsMotionFull));

    /// <summary>Resumes a stopped session (or completes it when the limit is already reached).</summary>
    public void Resume() => ApplyTransition(_model.Resume(!IsMotionFull));

    /// <summary>Starts a new session from <see cref="StartCharge"/>: energy and cost back to zero, limit kept.</summary>
    public void StartNewSession()
    {
        if (!_initialized)
        {
            InitializeModel();
            return;
        }
        SyncModelParameters();
        _flow.Clear();
        _flow.ResetEmitter();
        ApplyTransition(_model.StartNew(!IsMotionFull));
    }

    private double EffectiveCapacity => Capacity ?? CapacityKwh;
    private double EffectiveMaxPower => MaxPower ?? MaxPowerKw;
    private decimal EffectiveRate => Rate ?? RatePerKwh;

    /// <summary>Programmatically moves the charge limit (rounded and clamped between <see cref="MinLimit"/> and 100).</summary>
    public void SetLimit(double limit)
    {
        if (!_initialized)
        {
            InitializeModel();
        }
        ApplyLimitChange(limit, fromUser: true);
    }

    /// <summary>Advances the simulation by <paramref name="seconds"/> in fixed <paramref name="frame"/> steps (for tests).</summary>
    internal void Advance(double seconds, double frame = 1.0 / 60.0)
    {
        if (!_initialized)
        {
            InitializeModel();
        }
        while (seconds > 1e-9)
        {
            double dt = Math.Min(frame, seconds);
            seconds -= dt;
            StepFrame(dt);
        }
    }

    protected override void OnMount()
    {
        if (!_initialized)
        {
            InitializeModel();
        }
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += OnThemeChanged;
            _themeSubscribed = true;
        }
        SyncResponsiveLayout(force: true);
        SyncHandleGeometry();
        SyncDomAttributes();
        InvalidateAllSurfaces();
        EnsureRunning();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopFrameLoop();
        _settleTimer?.Dispose();
        _settleTimer = null;
        _domSynced = false;
        EndDrag();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= OnThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        if (!IsMounted)
        {
            return;
        }
        ArcMotionLevel next = ComputeMotionLevel();
        if (next != _effectiveMotion)
        {
            _effectiveMotion = next;
            EnsureRunning();
        }
        InvalidateAllSurfaces();
    }

    private void InitializeModel()
    {
        _initialized = true;
        _effectiveMotion = ComputeMotionLevel();
        _culture = ChargeSessionFormat.Culture(Locale);
        SyncModelParameters();
        _model.Reset(SanitizeStartCharge(), Limit, instant: _effectiveMotion != ArcMotionLevel.Full);
        _flow.Clear();
        _flow.ResetEmitter();
        _state = _model.State;

        bool solid = _state != ChargeSessionState.Charging;
        _solidMix = solid ? 1.0 : 0.0;
        _stopLayerOp = _state == ChargeSessionState.Charging ? 1.0 : 0.0;
        _resumeLayerOp = _state == ChargeSessionState.Stopped ? 1.0 : 0.0;
        _newLayerOp = _state == ChargeSessionState.Complete ? 1.0 : 0.0;
        _statusAccentMix = _state == ChargeSessionState.Charging ? 1.0 : 0.0;

        if (_effectiveMotion != ArcMotionLevel.Full)
        {
            _model.Settle();
            _flow.LayOut(ChargeSessionRenderer.PathEnd(_model.Charge), _model.State == ChargeSessionState.Charging);
        }

        SnapshotPropCache(EffectiveLabels);
        RefreshStaticTexts();
        InvalidateCachedTexts();
        RefreshReadouts(invalidateSurfaces: false);
    }

    private void SyncModelParameters()
    {
        double cap = EffectiveCapacity;
        double maxP = EffectiveMaxPower;
        _model.Capacity = double.IsFinite(cap) ? Math.Max(0.001, cap) : 82.0;
        _model.MaxPower = double.IsFinite(maxP) ? Math.Max(0.0, maxP) : 180.0;
        _model.StartCharge = SanitizeStartCharge();
        _model.MinLimit = double.IsFinite(MinLimit) ? Math.Clamp(MinLimit, 0.0, 100.0) : 50.0;
        _model.TaperAt = double.IsFinite(TaperAt) ? Math.Clamp(TaperAt, 10.0, 100.0) : 55.0;
        _model.Curve = PowerCurve;
    }

    private double SanitizeStartCharge()
        => double.IsFinite(StartCharge) ? Math.Clamp(StartCharge, 0.0, 100.0) : 28.0;

    private double SanitizeSpeed()
        => double.IsFinite(Speed) ? Math.Max(0.0, Speed) : 1.0;

    private void SnapshotPropCache(ChargeSessionLabels labels)
    {
        _lastLimitProp = Limit;
        _lastPausedProp = IsPaused;
        _lastMotionProp = MotionLevel;
        _lastLocaleProp = Locale;
        _lastCurrencyProp = Currency;
        _lastCurrencySymbolProp = CurrencySymbol;
        _lastRateProp = EffectiveRate;
        _lastMaxPowerProp = EffectiveMaxPower;
        _lastCapacityProp = EffectiveCapacity;
        _lastStartChargeProp = StartCharge;
        _lastTaperAtProp = TaperAt;
        _lastMinLimitProp = MinLimit;
        _lastAccentProp = AccentColor;
        _lastLabelsProp = Labels;
        _lastEffectiveLabelsProp = labels;
        _lastWidthProp = Width;
    }

    private void SyncIncomingProps(ChargeSessionLabels labels)
    {
        bool needsRefresh = false;
        bool needsStatic = false;
        bool needsLoopCheck = false;
        bool needsAllPaint = false;

        double curCap = EffectiveCapacity;
        double curMaxP = EffectiveMaxPower;
        decimal curRate = EffectiveRate;

        if (_lastCapacityProp != curCap || _lastMaxPowerProp != curMaxP || _lastStartChargeProp != StartCharge
            || _lastTaperAtProp != TaperAt || _lastMinLimitProp != MinLimit || !ReferenceEquals(_model.Curve, PowerCurve))
        {
            SyncModelParameters();
            if (_lastMinLimitProp != MinLimit)
            {
                _model.SetLimit(_model.Limit, !IsMotionFull);
            }
            if (_lastMaxPowerProp != curMaxP)
            {
                needsStatic = true;
            }
            needsRefresh = true;
            needsAllPaint = true;
        }

        if (_lastLimitProp.HasValue && Math.Abs(_lastLimitProp.Value - Limit) > 1e-6)
        {
            ApplyLimitChange(Limit, fromUser: false);
        }

        if (!string.Equals(_lastLocaleProp, Locale, StringComparison.Ordinal)
            || !string.Equals(_lastCurrencyProp, Currency, StringComparison.Ordinal)
            || !string.Equals(_lastCurrencySymbolProp, CurrencySymbol, StringComparison.Ordinal)
            || _lastRateProp != curRate
            || !ReferenceEquals(_lastLabelsProp, Labels)
            || !ReferenceEquals(_lastEffectiveLabelsProp, labels))
        {
            _culture = ChargeSessionFormat.Culture(Locale);
            needsStatic = true;
            needsRefresh = true;
            needsAllPaint = true;
        }

        if (_lastPausedProp != IsPaused || _lastMotionProp != MotionLevel)
        {
            needsLoopCheck = true;
        }

        if (_lastAccentProp != AccentColor)
        {
            needsAllPaint = true;
        }

        if (_lastWidthProp != Width && Width.HasValue)
        {
            _layoutBand = ChargeSessionPalette.BandForWidth(Width.Value);
            needsAllPaint = true;
        }

        SnapshotPropCache(labels);

        if (needsStatic)
        {
            RefreshStaticTexts();
        }
        if (needsRefresh)
        {
            InvalidateCachedTexts();
            RefreshReadouts(invalidateSurfaces: IsMounted);
        }
        if (needsLoopCheck && IsMounted)
        {
            EnsureRunning();
        }
        if (needsAllPaint && IsMounted)
        {
            InvalidateAllSurfaces();
        }
    }

    private void EnsureRunning()
    {
        if (!_initialized || !IsMounted)
        {
            return;
        }
        ArcMotionLevel level = ComputeMotionLevel();
        bool levelChanged = level != _effectiveMotion;
        _effectiveMotion = level;

        if (level != ArcMotionLevel.Full)
        {
            _model.Settle();
            SnapUiTransitions();
            _flow.LayOut(ChargeSessionRenderer.PathEnd(_model.Charge), _model.State == ChargeSessionState.Charging);
            if (level == ArcMotionLevel.Off)
            {
                _flow.StaticOpacity = 1.0;
            }
            RefreshReadouts(invalidateSurfaces: true);
            InvalidateAllSurfaces();

            if (level == ArcMotionLevel.Reduced && !IsPaused && _model.State == ChargeSessionState.Charging && _flow.Count > 0)
            {
                ScheduleFrame(s_reducedStep);
            }
            else
            {
                StopFrameLoop();
            }
            return;
        }

        if (levelChanged && _flow.IsStatic)
        {
            _flow.Clear();
            _flow.ResetEmitter();
        }

        bool simNeeds = !IsPaused && (_model.IsMoving || !_flow.IsIdle || _flow.IsStatic);
        if (simNeeds || HasActiveUiMotion())
        {
            ScheduleFrame(s_activeStep);
        }
        else
        {
            StopFrameLoop();
        }
    }

    private void ScheduleFrame(TimeSpan interval)
    {
        if (_frameTimer is not null && _frameInterval == interval)
        {
            return;
        }
        _frameTimer?.Dispose();
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _frameInterval = interval;
        _onFrameTickDelegate ??= OnFrameTick;
        _frameTimer = clock.Schedule(interval, _onFrameTickDelegate);
    }

    private void StopFrameLoop()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _frameInterval = default;
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted || !_initialized)
        {
            return;
        }
        if (DemoViewport.Enabled && _dragPointerId < 0 && !_actionPressed &&
            (_viewport ??= new(_rootRef, EnsureRunning)).WaitIfHidden(Root))
            return;

        double dt = _frameInterval.TotalSeconds > 0.0 ? _frameInterval.TotalSeconds : (1.0 / 60.0);
        bool keepGoing = StepFrame(dt);
        if (keepGoing)
        {
            TimeSpan nextInterval = _effectiveMotion == ArcMotionLevel.Reduced ? s_reducedStep : s_activeStep;
            ScheduleFrame(nextInterval);
        }
    }

    private bool StepFrame(double dt)
    {
        if (!_initialized)
        {
            return false;
        }

        ArcMotionLevel level = ComputeMotionLevel();
        _effectiveMotion = level;

        if (level == ArcMotionLevel.Off)
        {
            _flow.StaticOpacity = 1.0;
            SnapUiTransitions();
            InvalidateAllSurfaces();
            return false;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            SnapUiTransitions();
            if (IsPaused || _model.State != ChargeSessionState.Charging || _flow.Count == 0)
            {
                _flow.StaticOpacity = 1.0;
                InvalidateSurface(_heroSurfaceRef);
                return false;
            }
            _pulse = ChargeSessionBusyPulse.Advance(_pulse, dt);
            _flow.StaticOpacity = ChargeSessionBusyPulse.Opacity(_pulse);
            InvalidateSurface(_heroSurfaceRef);
            return true;
        }

        bool simMoving = false;
        if (!IsPaused)
        {
            ChargeSessionState prev = _model.State;
            ChargeSessionTransition transition = _model.Step(dt, SanitizeSpeed());
            _flow.Step(dt, _model.Availability, ChargeSessionRenderer.PathEnd(_model.Charge));
            if (transition != ChargeSessionTransition.None)
            {
                HandleTransition(transition, prev);
            }
            simMoving = _model.IsMoving || !_flow.IsIdle;
        }

        bool uiMoving = StepUiTransitions(dt);
        RefreshReadouts(invalidateSurfaces: true);

        if (simMoving)
        {
            InvalidateSurface(_heroSurfaceRef);
            InvalidateSurface(_curveSurfaceRef);
        }

        return simMoving || uiMoving;
    }

    private bool HasActiveUiMotion()
    {
        double heldTarget = _isHeld ? 1.0 : 0.0;
        double scaleTarget = _isHeld ? ChargeSessionPalette.PillHeldScale : 1.0;
        double solidTarget = _state != ChargeSessionState.Charging ? 1.0 : 0.0;
        double hoverTarget = _actionHovered ? 1.0 : 0.0;
        double pressTarget = _actionPressed ? ChargeSessionPalette.ButtonPressedScale : 1.0;
        double stopTarget = _state == ChargeSessionState.Charging ? 1.0 : 0.0;
        double resumeTarget = _state == ChargeSessionState.Stopped ? 1.0 : 0.0;
        double newTarget = _state == ChargeSessionState.Complete ? 1.0 : 0.0;
        double statusTarget = _state == ChargeSessionState.Charging ? 1.0 : 0.0;

        return Math.Abs(_heldMix - heldTarget) > 0.002
            || Math.Abs(_heldScale - scaleTarget) > 0.001
            || Math.Abs(_heldScaleVel) > 0.005
            || Math.Abs(_solidMix - solidTarget) > 0.002
            || Math.Abs(_hoverMix - hoverTarget) > 0.002
            || Math.Abs(_pressScale - pressTarget) > 0.001
            || Math.Abs(_pressScaleVel) > 0.005
            || Math.Abs(_stopLayerOp - stopTarget) > 0.002
            || Math.Abs(_resumeLayerOp - resumeTarget) > 0.002
            || Math.Abs(_newLayerOp - newTarget) > 0.002
            || Math.Abs(_statusAccentMix - statusTarget) > 0.002;
    }

    private void SnapUiTransitions()
    {
        _heldMix = _isHeld ? 1.0 : 0.0;
        _heldScale = _isHeld ? ChargeSessionPalette.PillHeldScale : 1.0;
        _heldScaleVel = 0.0;
        _solidMix = _state != ChargeSessionState.Charging ? 1.0 : 0.0;
        _hoverMix = _actionHovered ? 1.0 : 0.0;
        _pressScale = _actionPressed ? ChargeSessionPalette.ButtonPressedScale : 1.0;
        _pressScaleVel = 0.0;
        _stopLayerOp = _state == ChargeSessionState.Charging ? 1.0 : 0.0;
        _resumeLayerOp = _state == ChargeSessionState.Stopped ? 1.0 : 0.0;
        _newLayerOp = _state == ChargeSessionState.Complete ? 1.0 : 0.0;
        _statusAccentMix = _state == ChargeSessionState.Charging ? 1.0 : 0.0;
    }

    private bool StepUiTransitions(double dt)
    {
        bool heroChanged = false;
        bool actionChanged = false;
        bool headerChanged = false;

        heroChanged |= StepLinear(ref _heldMix, _isHeld ? 1.0 : 0.0, dt, FastTweenSeconds);
        heroChanged |= ArcSpecialParts.StepSpring(ref _heldScale, ref _heldScaleVel, _isHeld ? ChargeSessionPalette.PillHeldScale : 1.0, dt, s_uiSpring);

        actionChanged |= StepLinear(ref _solidMix, _state != ChargeSessionState.Charging ? 1.0 : 0.0, dt, FastTweenSeconds);
        actionChanged |= StepLinear(ref _hoverMix, _actionHovered ? 1.0 : 0.0, dt, FastTweenSeconds);
        actionChanged |= ArcSpecialParts.StepSpring(ref _pressScale, ref _pressScaleVel, _actionPressed ? ChargeSessionPalette.ButtonPressedScale : 1.0, dt, s_uiSpring);
        actionChanged |= StepLinear(ref _stopLayerOp, _state == ChargeSessionState.Charging ? 1.0 : 0.0, dt, FastTweenSeconds);
        actionChanged |= StepLinear(ref _resumeLayerOp, _state == ChargeSessionState.Stopped ? 1.0 : 0.0, dt, FastTweenSeconds);
        actionChanged |= StepLinear(ref _newLayerOp, _state == ChargeSessionState.Complete ? 1.0 : 0.0, dt, FastTweenSeconds);

        headerChanged |= StepLinear(ref _statusAccentMix, _state == ChargeSessionState.Charging ? 1.0 : 0.0, dt, FastTweenSeconds);

        if (heroChanged) InvalidateSurface(_heroSurfaceRef);
        if (actionChanged) InvalidateSurface(_actionSurfaceRef);
        if (headerChanged) InvalidateSurface(_headerSurfaceRef);

        return heroChanged || actionChanged || headerChanged;
    }

    private static bool StepLinear(ref double value, double target, double dt, double duration)
    {
        double diff = target - value;
        if (Math.Abs(diff) < 0.001)
        {
            if (value == target) return false;
            value = target;
            return true;
        }
        double step = dt / Math.Max(0.001, duration);
        if (Math.Abs(diff) <= step)
        {
            value = target;
        }
        else
        {
            value += Math.Sign(diff) * step;
        }
        return true;
    }

    private void ApplyTransition(ChargeSessionTransition transition)
    {
        if (!_initialized || transition == ChargeSessionTransition.None)
        {
            return;
        }
        HandleTransition(transition, _state);
        EnsureRunning();
        RefreshReadouts(invalidateSurfaces: true);
        InvalidateAllSurfaces();
    }

    private void HandleTransition(ChargeSessionTransition transition, ChargeSessionState previous)
    {
        _state = _model.State;
        if (_effectiveMotion != ArcMotionLevel.Full)
        {
            SnapUiTransitions();
        }
        ChargeSessionLabels labels = EffectiveLabels;
        ChargeSessionDetail detail = BuildDetail();
        string chargeStr = labels.Percent(ChargeSessionFormat.ChargeNumber(_model.Charge, _culture));
        string limitStr = labels.Percent(ChargeSessionFormat.Whole(_model.Limit, _culture));
        string energyStr = labels.Energy(ChargeSessionFormat.OneDecimal(_model.EnergyAdded, _culture));
        string costStr = ChargeSessionFormat.Money(detail.Cost, Currency, _culture, EffectiveSymbolOverride());

        string? announcement = transition switch
        {
            ChargeSessionTransition.Stopped => labels.StoppedAnnouncement(chargeStr, energyStr, costStr),
            ChargeSessionTransition.Resumed => labels.ResumedAnnouncement(limitStr),
            ChargeSessionTransition.Completed => labels.CompleteAnnouncement(chargeStr, energyStr, costStr),
            ChargeSessionTransition.NewSession => labels.NewSessionAnnouncement(
                labels.Percent(ChargeSessionFormat.Whole(_model.StartCharge, _culture)), limitStr),
            _ => null,
        };
        if (announcement is not null)
        {
            _announcements.Add(announcement);
        }

        SyncDomAttributes();
        StateChanged?.Invoke(new ChargeSessionStateChangedEventArgs(_model.State, previous, transition == ChargeSessionTransition.NewSession, detail));
        OnStateChanged?.Invoke(_model.State);
    }

    private ChargeSessionDetail BuildDetail()
        => new(_model.Charge, _model.EnergyAdded, ChargeSessionFormat.Cost(_model.EnergyAdded, EffectiveRate, Currency), _model.Limit);

    private void ApplyLimitChange(double nextLimit, bool fromUser)
    {
        double coerced = _model.Coerce(nextLimit);
        if (Math.Abs(coerced - _model.Limit) < 1e-6)
        {
            return;
        }
        ChargeSessionState prev = _state;
        ChargeSessionTransition transition = _model.SetLimit(coerced, !IsMotionFull);
        if (transition != ChargeSessionTransition.None)
        {
            HandleTransition(transition, prev);
            EnsureRunning();
        }
        else if (_effectiveMotion != ArcMotionLevel.Full)
        {
            _flow.LayOut(ChargeSessionRenderer.PathEnd(_model.Charge), _model.State == ChargeSessionState.Charging);
        }

        if (fromUser)
        {
            ScheduleSettle();
        }

        RefreshReadouts(invalidateSurfaces: true);
        SyncHandleGeometry();
        InvalidateSurface(_heroSurfaceRef);
        InvalidateSurface(_curveSurfaceRef);
        InvalidateSurface(_statsSurfaceRef);
    }

    private void ScheduleSettle()
    {
        _settleTimer?.Dispose();
        _settleTimer = null;
        int token = ++_settleToken;
        if (Root?.Clock is { } clock)
        {
            _settleTimer = clock.Schedule(SettleDelay, () => SettleLimit(token));
        }
        else
        {
            SettleLimit(token);
        }
    }

    private void SettleLimit(int token)
    {
        if (token != _settleToken)
        {
            return;
        }
        _settleTimer?.Dispose();
        _settleTimer = null;
        ChargeSessionLabels labels = EffectiveLabels;
        string lim = labels.Percent(ChargeSessionFormat.Whole(_model.Limit, _culture));
        string? rem = _model.Limit > _model.Charge ? labels.Remaining(_model.MinutesToLimit) : null;
        _announcements.Add(labels.LimitAnnouncement(lim, rem));
        LimitChanged?.Invoke(new ChargeSessionLimitChangedEventArgs(_model.Limit));
        OnLimitChanged?.Invoke(_model.Limit);
    }

    private void RefreshStaticTexts()
    {
        ChargeSessionLabels labels = EffectiveLabels;
        _powerAxisText = labels.Power(ChargeSessionFormat.Whole(_model.MaxPower, _culture));
        _axis0Text = labels.Percent(ChargeSessionFormat.Whole(0.0, _culture));
        _axis50Text = labels.Percent(ChargeSessionFormat.Whole(50.0, _culture));
        _axis100Text = labels.Percent(ChargeSessionFormat.Whole(100.0, _culture));
    }

    private void InvalidateCachedTexts()
    {
        _shownCharge = long.MinValue;
        _shownPower = long.MinValue;
        _shownEnergy = long.MinValue;
        _shownCost = decimal.MinValue;
        _shownTime = long.MinValue;
        _shownLimit = long.MinValue;
        _shownState = null;
    }

    private void RefreshReadouts(bool invalidateSurfaces)
    {
        if (!_initialized)
        {
            return;
        }
        ChargeSessionLabels labels = EffectiveLabels;
        string? symOverride = EffectiveSymbolOverride();

        _state = _model.State;
        _charge = Math.Round(_model.Charge, 1);
        double power = Math.Round(_model.Power, MidpointRounding.AwayFromZero);
        _power = power;
        _energy = Math.Round(_model.EnergyAdded, 1);
        decimal cost = ChargeSessionFormat.Cost(_model.EnergyAdded, EffectiveRate, Currency);
        _cost = cost;

        bool headerDirty = false;
        bool curveDirty = false;
        bool statsDirty = false;
        bool heroDirty = false;

        long chargeKey = (long)Math.Floor(_model.Charge + 1e-9);
        long powerKey = (long)power;
        if (chargeKey != _shownCharge || powerKey != _shownPower)
        {
            string pct = labels.Percent(ChargeSessionFormat.ChargeNumber(_model.Charge, _culture));
            if (chargeKey != _shownCharge)
            {
                _chargeText = pct;
                headerDirty = true;
            }
            string pwr = labels.Power(ChargeSessionFormat.Whole(power, _culture));
            if (powerKey != _shownPower)
            {
                _powerValueText = pwr;
                statsDirty = true;
            }
            _curveReadingText = labels.CurveReading(pwr, pct);
            curveDirty = true;
            _shownCharge = chargeKey;
            _shownPower = powerKey;
        }

        long energyKey = (long)Math.Round(_model.EnergyAdded * 10.0, MidpointRounding.AwayFromZero);
        if (energyKey != _shownEnergy)
        {
            _shownEnergy = energyKey;
            _energyValueText = labels.Energy(ChargeSessionFormat.OneDecimal(_model.EnergyAdded, _culture));
            statsDirty = true;
        }

        if (cost != _shownCost)
        {
            _shownCost = cost;
            _costValueText = ChargeSessionFormat.Money(cost, Currency, _culture, symOverride);
            statsDirty = true;
        }

        long limitKey = (long)Math.Round(_model.Limit);
        if (limitKey != _shownLimit)
        {
            _shownLimit = limitKey;
            _limitText = labels.Percent(ChargeSessionFormat.Whole(_model.Limit, _culture));
            _timeNameText = labels.TimeStat(_limitText);
            heroDirty = true;
            statsDirty = true;
        }

        double minutes = _model.MinutesToLimit;
        bool reached = _model.State == ChargeSessionState.Complete || _model.Limit <= _model.Charge;
        long timeKey = _model.State == ChargeSessionState.Stopped
            ? -1
            : reached
                ? -2
                : minutes < 1.0
                    ? 0
                    : (long)Math.Round(minutes, MidpointRounding.AwayFromZero);
        _minutes = timeKey < 0 ? null : timeKey;

        if (timeKey != _shownTime || _shownState != _model.State)
        {
            _shownTime = timeKey;
            _shownState = _model.State;
            _statusText = _model.State switch
            {
                ChargeSessionState.Stopped => labels.Stopped,
                ChargeSessionState.Complete => labels.Complete,
                _ => labels.Charging,
            };
            _timeValueText = timeKey switch
            {
                -1 => labels.TimePaused,
                -2 => labels.TimeDone,
                _ => labels.Time(minutes),
            };
            string? remText = _model.Limit > _model.Charge ? labels.Remaining(minutes) : null;
            _limitValueText = labels.LimitValue(_limitText, remText);
            headerDirty = true;
            statsDirty = true;
        }

        SyncDomAttributes();

        if (invalidateSurfaces)
        {
            if (headerDirty) InvalidateSurface(_headerSurfaceRef);
            if (heroDirty) InvalidateSurface(_heroSurfaceRef);
            if (curveDirty) InvalidateSurface(_curveSurfaceRef);
            if (statsDirty) InvalidateSurface(_statsSurfaceRef);
        }
    }

    private void SyncDomAttributes()
    {
        string rootAria = AccessibleLabel ?? Title;
        ChargeSessionLabels labels = EffectiveLabels;
        string actionLabel = _state switch
        {
            ChargeSessionState.Stopped => labels.Resume,
            ChargeSessionState.Complete => labels.NewSession,
            _ => labels.Stop,
        };
        double minLimit = Math.Clamp(Math.Round(_model.MinLimit), 0.0, 100.0);

        if (_domSynced
            && _domState == _state
            && _domLimit == _model.Limit
            && _domMinLimit == minLimit
            && _domBand == _layoutBand
            && _domHeld == _isHeld
            && string.Equals(_domAriaLabel, rootAria, StringComparison.Ordinal)
            && string.Equals(_domLimitValueText, _limitValueText, StringComparison.Ordinal)
            && string.Equals(_domLimitLabel, labels.Limit, StringComparison.Ordinal)
            && string.Equals(_domActionLabel, actionLabel, StringComparison.Ordinal))
        {
            return;
        }

        bool firstOrStateChanged = !_domSynced || _domState != _state || _domLimit != _model.Limit;
        _domSynced = true;
        _domState = _state;
        _domLimit = _model.Limit;
        _domMinLimit = minLimit;
        _domBand = _layoutBand;
        _domHeld = _isHeld;
        _domAriaLabel = rootAria;
        _domLimitValueText = _limitValueText;
        _domLimitLabel = labels.Limit;
        _domActionLabel = actionLabel;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-state", _state.ToString().ToLowerInvariant());
            root.SetAttributeOverride("data-limit", _model.Limit.ToString("0", CultureInfo.InvariantCulture));
            root.SetAttributeOverride("data-layout", _layoutBand.ToString().ToLowerInvariant());
            root.SetAttributeOverride("aria-label", rootAria);
            if (firstOrStateChanged)
            {
                root.SetAttributeOverride("data-charge", _charge.ToString("0.0", CultureInfo.InvariantCulture));
                root.SetAttributeOverride("data-power", _power.ToString("0", CultureInfo.InvariantCulture));
                root.SetAttributeOverride("data-energy", _energy.ToString("0.0", CultureInfo.InvariantCulture));
                root.SetAttributeOverride("data-cost", _cost.ToString("0.00", CultureInfo.InvariantCulture));
            }
        }
        if (_handleBtnRef.Current is { } handle)
        {
            handle.SetAttributeOverride("aria-valuemin", minLimit.ToString("0", CultureInfo.InvariantCulture));
            handle.SetAttributeOverride("aria-valuemax", "100");
            handle.SetAttributeOverride("aria-valuenow", _model.Limit.ToString("0", CultureInfo.InvariantCulture));
            handle.SetAttributeOverride("aria-valuetext", _limitValueText);
            handle.SetAttributeOverride("aria-label", labels.Limit);
            handle.SetAttributeOverride("data-limit", _model.Limit.ToString("0", CultureInfo.InvariantCulture));
            handle.SetAttributeOverride("data-held", _isHeld ? "true" : "false");
        }
        if (_actionBtnRef.Current is { } actionBtn)
        {
            actionBtn.SetAttributeOverride("aria-label", actionLabel);
            actionBtn.SetAttributeOverride("data-state", _state.ToString().ToLowerInvariant());
        }
    }

    private void SyncHandleGeometry()
    {
        if (_handleBtnRef.Current is not { } handle)
        {
            return;
        }
        float k = _heroWidth / (float)ChargeSessionRenderer.UnitWidth;
        float limitPx = (float)ChargeSessionRenderer.LimitX(_model.Limit) * k;
        float left = limitPx - (ChargeSessionPalette.HandleWidth * 0.5f);
        handle.SetStyleOverride("left", Px(left));
    }

    private void SyncResponsiveLayout(bool force = false)
    {
        float cardWidth = 0f;
        if (_rootRef.Current is { } root)
        {
            cardWidth = root.GetBoundingClientRect().Width;
        }
        if (cardWidth <= 1f && Width.HasValue)
        {
            cardWidth = (float)Width.Value;
        }
        if (cardWidth <= 1f)
        {
            return;
        }

        ChargeSessionLayoutBand next = ChargeSessionPalette.BandForWidth(cardWidth);
        if (!force && next == _layoutBand)
        {
            return;
        }
        _layoutBand = next;
        bool wide = next == ChargeSessionLayoutBand.Wide;
        bool compact = next == ChargeSessionLayoutBand.Compact;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetStyleOverride("padding", compact ? "16px" : wide ? "32px" : "24px");
            rootEl.SetAttributeOverride("data-layout", next.ToString().ToLowerInvariant());
        }
        if (_rowsRef.Current is { } rows)
        {
            rows.SetStyleOverride("gap", wide ? "24px" : "16px");
        }
        if (_lowerRef.Current is { } lower)
        {
            lower.SetStyleOverride("grid-template-columns", wide ? "minmax(0, 1.55fr) minmax(0, 1fr)" : "minmax(0, 1fr)");
            lower.SetStyleOverride("gap", wide ? "24px" : "16px");
        }
        if (_actionBtnRef.Current is { } actionBtn)
        {
            actionBtn.SetStyleOverride("width", compact ? "100%" : "auto");
        }

        (_headerSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_heroSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_curveSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        (_actionSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
    }

    private void OnHeroContentBoxChanged(Rect box, float _)
    {
        if (box.Width <= 1f)
        {
            return;
        }
        _heroWidth = box.Width;
        SyncResponsiveLayout();
        SyncHandleGeometry();
        InvalidateSurface(_heroSurfaceRef);
    }

    private void OnCurveContentBoxChanged(Rect box, float _)
    {
        if (box.Height <= 1f)
        {
            return;
        }
        if (MathF.Abs(_curveHeight - box.Height) > 0.5f)
        {
            _curveHeight = box.Height;
            (_statsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
            InvalidateSurface(_statsSurfaceRef);
        }
    }

    // --- Pointer & Keyboard Interaction ---

    private void OnHeroPointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (_dragSource != DragSource.None)
        {
            return;
        }
        if (_heroWrapRef.Current is not { } heroWrap)
        {
            return;
        }
        Rect rect = heroWrap.GetBoundingClientRect();
        if (rect.Width <= 1f)
        {
            return;
        }

        _dragSource = DragSource.Hero;
        _dragPointerId = e.PointerId;
        _dragRect = rect;
        _dragPressPos = e.Position;
        _dragTouchPending = e.PointerType == PointerType.Touch;
        heroWrap.SetPointerCapture(e.PointerId);

        if (!_dragTouchPending)
        {
            SetHeld(true);
            MoveLimitFromHeroX(e.Position.X);
        }
        e.StopPropagation();
    }

    private void OnCurvePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (_dragSource != DragSource.None)
        {
            return;
        }
        if (_curveSurfaceRef.Current is not { } curveEl)
        {
            return;
        }
        Rect rect = curveEl.GetBoundingClientRect();
        if (rect.Width <= 1f)
        {
            return;
        }

        _dragSource = DragSource.Curve;
        _dragPointerId = e.PointerId;
        _dragRect = rect;
        _dragPressPos = e.Position;
        _dragTouchPending = e.PointerType == PointerType.Touch;
        curveEl.SetPointerCapture(e.PointerId);

        if (!_dragTouchPending)
        {
            SetHeld(true);
            MoveLimitFromCurveX(e.Position.X);
        }
        e.StopPropagation();
    }

    private void OnDragPointerMove(PointerEvent e)
    {
        if (_dragSource == DragSource.None || e.PointerId != _dragPointerId)
        {
            return;
        }
        if (_dragTouchPending)
        {
            double dx = Math.Abs(e.Position.X - _dragPressPos.X);
            double dy = Math.Abs(e.Position.Y - _dragPressPos.Y);
            if (dx < TouchSlop && dy < TouchSlop)
            {
                return;
            }
            if (dy > dx)
            {
                EndDrag();
                return;
            }
            _dragTouchPending = false;
            SetHeld(true);
        }

        if (_dragSource == DragSource.Hero)
        {
            MoveLimitFromHeroX(e.Position.X);
        }
        else if (_dragSource == DragSource.Curve)
        {
            MoveLimitFromCurveX(e.Position.X);
        }
    }

    private void OnDragPointerUp(PointerEvent e)
    {
        if (_dragSource != DragSource.None && e.PointerId == _dragPointerId)
        {
            EndDrag();
        }
    }

    private void OnDragPointerCancel(PointerEvent e)
    {
        if (_dragSource != DragSource.None && e.PointerId == _dragPointerId)
        {
            EndDrag();
        }
    }

    private void MoveLimitFromHeroX(float clientX)
    {
        if (_dragRect.Width <= 0f)
        {
            return;
        }
        double unitX = ((clientX - _dragRect.Left) / _dragRect.Width) * ChargeSessionRenderer.UnitWidth;
        ApplyLimitChange(ChargeSessionRenderer.LimitAt(unitX), fromUser: true);
    }

    private void MoveLimitFromCurveX(float clientX)
    {
        if (_dragRect.Width <= 0f)
        {
            return;
        }
        double pct = ((clientX - _dragRect.Left) / _dragRect.Width) * 100.0;
        ApplyLimitChange(pct, fromUser: true);
    }

    private void SetHeld(bool held)
    {
        if (_isHeld == held)
        {
            return;
        }
        _isHeld = held;
        SyncDomAttributes();
        if (_effectiveMotion != ArcMotionLevel.Full)
        {
            SnapUiTransitions();
            InvalidateSurface(_heroSurfaceRef);
            return;
        }
        InvalidateSurface(_heroSurfaceRef);
        ScheduleFrame(s_activeStep);
    }

    private void EndDrag()
    {
        if (_dragSource == DragSource.None)
        {
            return;
        }
        if (_dragPointerId >= 0)
        {
            if (_dragSource == DragSource.Hero)
            {
                _heroWrapRef.Current?.ReleasePointerCapture(_dragPointerId);
            }
            else if (_dragSource == DragSource.Curve)
            {
                _curveSurfaceRef.Current?.ReleasePointerCapture(_dragPointerId);
            }
        }
        _dragSource = DragSource.None;
        _dragPointerId = -1;
        _dragTouchPending = false;
        SetHeld(false);
    }

    private void OnHandleKeyDown(KeyEvent e)
    {
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        double step = shift ? 10.0 : 1.0;
        double min = Math.Clamp(Math.Round(_model.MinLimit), 0.0, 100.0);
        double? next = e.PhysicalKey switch
        {
            PhysicalKey.ArrowLeft or PhysicalKey.ArrowDown => _model.Limit - step,
            PhysicalKey.ArrowRight or PhysicalKey.ArrowUp => _model.Limit + step,
            PhysicalKey.PageDown => _model.Limit - 10.0,
            PhysicalKey.PageUp => _model.Limit + 10.0,
            PhysicalKey.Home => min,
            PhysicalKey.End => 100.0,
            _ => null,
        };
        if (next is { } val)
        {
            e.PreventDefault();
            e.StopPropagation();
            ApplyLimitChange(Math.Clamp(Math.Round(val), min, 100.0), fromUser: true);
        }
    }

    private void OnActionClick()
    {
        switch (_state)
        {
            case ChargeSessionState.Charging:
                Stop();
                break;
            case ChargeSessionState.Stopped:
                Resume();
                break;
            default:
                StartNewSession();
                break;
        }
    }

    private void SetActionHover(bool hovered)
    {
        if (_actionHovered == hovered) return;
        _actionHovered = hovered;
        if (_effectiveMotion != ArcMotionLevel.Full)
        {
            SnapUiTransitions();
            InvalidateSurface(_actionSurfaceRef);
            return;
        }
        InvalidateSurface(_actionSurfaceRef);
        ScheduleFrame(s_activeStep);
    }

    private void SetActionPressed(bool pressed)
    {
        if (_actionPressed == pressed) return;
        _actionPressed = pressed;
        if (_effectiveMotion != ArcMotionLevel.Full)
        {
            SnapUiTransitions();
            InvalidateSurface(_actionSurfaceRef);
            return;
        }
        InvalidateSurface(_actionSurfaceRef);
        ScheduleFrame(s_activeStep);
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_headerSurfaceRef);
        InvalidateSurface(_heroSurfaceRef);
        InvalidateSurface(_curveSurfaceRef);
        InvalidateSurface(_statsSurfaceRef);
        InvalidateSurface(_actionSurfaceRef);
    }

    private static void InvalidateSurface(Ref<Element> r)
        => (r.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private static string Px(float v)
        => v.ToString("0.##", CultureInfo.InvariantCulture) + "px";

    protected override Node Build()
    {
        _ = _labelsOverride is null ? ChargeSessionLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        ChargeSessionLabels labels = EffectiveLabels;
        if (!_initialized)
        {
            if (Width.HasValue)
            {
                _layoutBand = ChargeSessionPalette.BandForWidth(Width.Value);
            }
            InitializeModel();
        }
        else
        {
            SyncIncomingProps(labels);
        }

        bool wide = _layoutBand == ChargeSessionLayoutBand.Wide;
        bool compact = _layoutBand == ChargeSessionLayoutBand.Compact;
        string cardPadding = compact ? "16px" : wide ? "32px" : "24px";
        string rowGap = wide ? "24px" : "16px";
        string lowerCols = wide ? "minmax(0, 1.55fr) minmax(0, 1fr)" : "minmax(0, 1fr)";
        string lowerGap = wide ? "24px" : "16px";

        string widthStyle = Width.HasValue
            ? FormattableString.Invariant($"width:{Width.Value:0.##}px;max-width:880px;padding:{cardPadding};")
            : FormattableString.Invariant($"width:100%;max-width:880px;padding:{cardPadding};");

        // Header: Title + Location (left), live Charge% + Status (right, DrawingSurface)
        var titleColChildren = new NodeList(2)
        {
            new UIText(Title)
            {
                Class = "text-foreground font-medium",
                Style = "font-size:16px;line-height:17.6px;letter-spacing:-0.48px;",
            },
        };
        if (!string.IsNullOrEmpty(Location))
        {
            titleColChildren.Add(new UIText(Location)
            {
                Class = "text-secondary",
                Style = "font-size:14px;line-height:19.6px;",
            });
        }

        var headerReadout = new DrawingSurface
        {
            Ref = _headerSurfaceRef,
            Class = "block shrink-0",
            Measure = m => ChargeSessionRenderer.MeasureHeaderReadout(m.TextEngine, _layoutBand, _chargeText, _statusText, labels, _renderCache),
            Draw = ctx =>
            {
                var pal = ChargeSessionPalette.Resolve(ArcThemeManager.PeekTokens(), AccentColor);
                ChargeSessionRenderer.DrawHeaderReadout(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    ctx.TextEngine,
                    pal,
                    _layoutBand,
                    _chargeText,
                    _statusText,
                    _state,
                    _statusAccentMix,
                    _renderCache);
            },
        };

        var headerRow = new Div
        {
            Class = "grid items-start",
            Style = "grid-template-columns:minmax(0,1fr) auto;column-gap:16px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col min-w-0",
                    Style = "gap:2px;",
                    Children = titleColChildren,
                },
                headerReadout,
            ],
        };

        // Hero: DrawingSurface (1000x240 scene + limit pill & stem) + focusable slider handle overlay
        var heroSurface = new DrawingSurface
        {
            Ref = _heroSurfaceRef,
            Class = "block w-full",
            ClipToBounds = false,
            Measure = m => ChargeSessionRenderer.MeasureHero(m.AvailableWidth, _layoutBand),
            OnContentBoxChanged = OnHeroContentBoxChanged,
            Draw = ctx =>
            {
                var pal = ChargeSessionPalette.Resolve(ArcThemeManager.PeekTokens(), AccentColor);
                ChargeSessionRenderer.DrawHero(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    ctx.TextEngine,
                    pal,
                    _layoutBand,
                    _model,
                    _flow,
                    _limitText,
                    _heldMix,
                    _heldScale,
                    _handleFocused,
                    _renderCache);
            },
        };

        float initLimitPx = (float)ChargeSessionRenderer.LimitX(_model.Limit) * (_heroWidth / (float)ChargeSessionRenderer.UnitWidth);
        string handleSlot = FormattableString.Invariant($"arc-charge-session-limit-{_model.Limit:0}");

        var handleBtn = new UIButton
        {
            Ref = _handleBtnRef,
            TabIndex = 0,
            AriaLabel = labels.Limit,
            Class = "absolute top-0 border-0 bg-transparent p-0 outline-none select-none",
            Style = FormattableString.Invariant($"left:{initLimitPx - 32f:0.##}px;width:64px;height:44px;cursor:ew-resize;z-index:2;"),
            OnKeyDown = OnHandleKeyDown,
            OnPointerDown = OnHeroPointerDown,
            OnPointerMove = OnDragPointerMove,
            OnPointerUp = OnDragPointerUp,
            OnPointerCancel = OnDragPointerCancel,
            OnFocus = _ =>
            {
                _handleFocused = true;
                InvalidateSurface(_heroSurfaceRef);
            },
            OnBlur = _ =>
            {
                _handleFocused = false;
                InvalidateSurface(_heroSurfaceRef);
            },
        };
        handleBtn.Attributes["type"] = "button";
        handleBtn.Attributes["role"] = "slider";
        handleBtn.Attributes["data-slot"] = handleSlot;
        handleBtn.Attributes["data-part"] = "limit-handle";
        handleBtn.Attributes["aria-valuemin"] = Math.Clamp(Math.Round(_model.MinLimit), 0.0, 100.0).ToString("0", CultureInfo.InvariantCulture);
        handleBtn.Attributes["aria-valuemax"] = "100";
        handleBtn.Attributes["aria-valuenow"] = _model.Limit.ToString("0", CultureInfo.InvariantCulture);
        handleBtn.Attributes["aria-valuetext"] = _limitValueText;

        var heroWrap = new Div
        {
            Ref = _heroWrapRef,
            Class = "relative w-full select-none",
            Style = "cursor:ew-resize;",
            OnPointerDown = OnHeroPointerDown,
            OnPointerMove = OnDragPointerMove,
            OnPointerUp = OnDragPointerUp,
            OnPointerCancel = OnDragPointerCancel,
            Children = [heroSurface, handleBtn],
        };
        heroWrap.Attributes["data-slot"] = "arc-charge-session-hero";

        // Lower: Curve plot (DrawingSurface) + 2x2 Stats Grid (DrawingSurface)
        var curveSurface = new DrawingSurface
        {
            Ref = _curveSurfaceRef,
            Class = "block w-full select-none",
            Style = "cursor:ew-resize;",
            ClipToBounds = false,
            Measure = m => ChargeSessionRenderer.MeasureCurveSection(m.AvailableWidth, _layoutBand),
            OnContentBoxChanged = OnCurveContentBoxChanged,
            OnPointerDown = OnCurvePointerDown,
            OnPointerMove = OnDragPointerMove,
            OnPointerUp = OnDragPointerUp,
            OnPointerCancel = OnDragPointerCancel,
            Draw = ctx =>
            {
                var pal = ChargeSessionPalette.Resolve(ArcThemeManager.PeekTokens(), AccentColor);
                _lastDotCenter = ChargeSessionRenderer.DrawCurveSection(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    ctx.TextEngine,
                    pal,
                    _layoutBand,
                    _model,
                    labels.CurveTitle,
                    _curveReadingText,
                    _powerAxisText,
                    _axis0Text,
                    _axis50Text,
                    _axis100Text,
                    _renderCache);
            },
        };
        curveSurface.Attributes["data-slot"] = "arc-charge-session-plot";

        var statsSurface = new DrawingSurface
        {
            Ref = _statsSurfaceRef,
            Class = "block w-full",
            Measure = m => ChargeSessionRenderer.MeasureStatsGrid(
                m.AvailableWidth,
                _layoutBand,
                _layoutBand == ChargeSessionLayoutBand.Wide && _curveHeight > 1f ? _curveHeight : null),
            Draw = ctx =>
            {
                var pal = ChargeSessionPalette.Resolve(ArcThemeManager.PeekTokens(), AccentColor);
                ChargeSessionRenderer.DrawStatsGrid(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    ctx.TextEngine,
                    pal,
                    _layoutBand,
                    labels.PowerStat,
                    _powerValueText,
                    labels.EnergyStat,
                    _energyValueText,
                    _timeNameText,
                    _timeValueText,
                    labels.CostStat,
                    _costValueText,
                    _renderCache);
            },
        };
        statsSurface.Attributes["data-slot"] = "arc-charge-session-stats";

        var lowerGrid = new Div
        {
            Ref = _lowerRef,
            Class = "grid w-full items-stretch",
            Style = FormattableString.Invariant($"grid-template-columns:{lowerCols};gap:{lowerGap};"),
            Children = [curveSurface, statsSurface],
        };

        // Footer: Hint + fixed-width crossfading Action Button
        var actionSurface = new DrawingSurface
        {
            Ref = _actionSurfaceRef,
            Class = "block w-full pointer-events-none",
            ClipToBounds = false,
            Measure = m => ChargeSessionRenderer.MeasureActionButton(
                m.TextEngine,
                m.AvailableWidth,
                _layoutBand == ChargeSessionLayoutBand.Compact,
                labels,
                _renderCache),
            Draw = ctx =>
            {
                var pal = ChargeSessionPalette.Resolve(ArcThemeManager.PeekTokens(), AccentColor);
                ChargeSessionRenderer.DrawActionButton(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    ctx.TextEngine,
                    pal,
                    labels,
                    _solidMix,
                    _hoverMix,
                    _pressScale,
                    _stopLayerOp,
                    _resumeLayerOp,
                    _newLayerOp,
                    _actionFocused,
                    _renderCache);
            },
        };

        var actionBtn = new UIButton
        {
            Ref = _actionBtnRef,
            TabIndex = 0,
            AriaLabel = labels.Stop,
            Class = "inline-flex shrink-0 items-center justify-center border-0 bg-transparent p-0 outline-none select-none cursor-pointer",
            Style = compact ? "width:100%;height:44px;" : "width:auto;height:44px;",
            OnClick = _ => OnActionClick(),
            OnPointerEnter = _ => SetActionHover(true),
            OnPointerLeave = _ =>
            {
                SetActionHover(false);
                SetActionPressed(false);
            },
            OnPointerDown = _ => SetActionPressed(true),
            OnPointerUp = _ => SetActionPressed(false),
            OnPointerCancel = _ => SetActionPressed(false),
            OnFocus = _ =>
            {
                _actionFocused = true;
                InvalidateSurface(_actionSurfaceRef);
            },
            OnBlur = _ =>
            {
                _actionFocused = false;
                InvalidateSurface(_actionSurfaceRef);
            },
            Children = [actionSurface],
        };
        actionBtn.Attributes["type"] = "button";
        actionBtn.Attributes["data-slot"] = "arc-charge-session-action";

        var hintText = new UIText(labels.Hint)
        {
            Class = "text-muted",
            Style = "font-size:14px;line-height:19.6px;flex:1 1 220px;min-width:220px;",
        };

        var footerWrap = new Div
        {
            Ref = _footerWrapRef,
            Class = "flex flex-wrap items-center justify-between border-t border-border-subtle",
            Style = "padding-top:16px;column-gap:16px;row-gap:12px;",
            Children = [hintText, actionBtn],
        };

        var rows = new Div
        {
            Ref = _rowsRef,
            Class = "flex flex-col w-full",
            Style = FormattableString.Invariant($"gap:{rowGap};"),
            Children = [headerRow, heroWrap, lowerGrid, footerWrap],
        };

        var root = new Div
        {
            Ref = _rootRef,
            Style = widthStyle,
            Children = [rows],
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = AccessibleLabel ?? Title;
        root.Attributes["data-state"] = _state.ToString().ToLowerInvariant();
        root.Attributes["data-charge"] = _charge.ToString("0.0", CultureInfo.InvariantCulture);
        root.Attributes["data-limit"] = _model.Limit.ToString("0", CultureInfo.InvariantCulture);
        root.Attributes["data-layout"] = _layoutBand.ToString().ToLowerInvariant();

        return ArcSpecialParts.Style(
            root,
            "arc-charge-session",
            "rounded-surface border border-border bg-surface text-foreground box-border",
            Class,
            Rest);
    }
}
