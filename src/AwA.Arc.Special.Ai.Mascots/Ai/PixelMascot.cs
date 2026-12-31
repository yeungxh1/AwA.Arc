using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A pixel-art robot on a 24 × 24 grid that shows what an assistant is doing (1:1 port of official
/// <c>TKCode.Arc.PixelMascot</c>). It idles, thinks, writes, celebrates and errors in frame-stepped sprite
/// animations on a fixed 40ms clock, and status changes morph from the current pose one pixel at a time.
/// Every sprite pixel is <see cref="Scale"/> device-independent pixels, snapped to whole device pixels, rendered
/// via a reusable 24 × 24 <see cref="Bitmap"/> with nearest-neighbor sampling on a retained
/// <see cref="DrawingSurface"/> for zero per-frame DOM rebuilds and zero per-frame paint allocations.
/// </summary>
public sealed partial class PixelMascot : Component
{
    /// <summary>The smallest allowed <see cref="Scale"/> (24 × 24 px).</summary>
    public const int MinScale = 1;

    /// <summary>The largest allowed <see cref="Scale"/> (192 × 192 px).</summary>
    public const int MaxScale = 8;

    /// <summary>The longest catch-up after a stalled frame: the clock drops time instead of racing through steps.</summary>
    private const int MaxStepsPerFrame = 6;

    private static readonly TimeSpan s_tickInterval = TimeSpan.FromMilliseconds(40);
    private static readonly Rect s_spriteSourceRect = new(0f, 0f, PixelMascotSprite.Size, PixelMascotSprite.Size);
    private static readonly Stroke s_pillStroke = new(1f);
    private static readonly string[] s_monoFonts = ["JetBrains Mono", "SF Mono", "Menlo", "Consolas", "ui-monospace", "monospace"];

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _spriteSurfaceRef = new();
    private readonly Ref<Element> _labelSurfaceRef = new();

    private byte[]? _grid;
    private byte[]? _next;
    private byte[]? _paletteRgba;
    private double[]? _edgesX;
    private double[]? _edgesY;
    private Bitmap? _bitmap;
    private bool _bitmapDirty = true;
    private bool _paletteDirty = true;

    private PixelMascotPose _pose = PixelMascotPose.Rest;
    private PixelMascotStatus _shown = PixelMascotStatus.Idle;
    private PixelMascotStatus? _status;
    private PixelMascotLoop? _loop;
    private PixelMascotLoop? _subscribedLoop;
    private PixelMascotLabels? _labels;
    private PixelMascotLabels EffectiveLabels =>
        _labels ?? PixelMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private string _assistantName = "Assistant";
    private string? _label;
    private bool? _announce;
    private int _scale = 4;
    private bool _isPaused;
    private ArcMotionLevel? _motionLevelOverride;

    private Color? _accentColor;
    private Color? _outlineColor;
    private Color? _shellColor;
    private Color? _shadeColor;
    private Color? _screenColor;
    private Color? _shadowColor;
    private Color? _dangerColor;

    private ArcDesignTokens? _lastTokens;
    private PixelMascotPalette _resolvedPalette;
    private Color _lastLabelTextColor;
    private Paint? _labelTextPaint;
    private TextEngine? _labelTextEngine;
    private TextLayout?[]? _labelLayouts;

    private int _tick;
    private double _pending;
    private long _loopElapsedTicks;
    private bool _runningReducedBoundaryTimer;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClockNow;
    private bool _hasClockNow;
    private bool _readyFired;
    private int _paintVersion;

    private bool _isHovered;
    private int _hoverEyeX;
    private int _hoverEyeY;
    private int _tapPulseTicks;

    private Action<DrawingSurfacePaintContext>? _spriteDrawDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _spriteMeasureDelegate;
    private Action<DrawingSurfacePaintContext>? _labelDrawDelegate;
    private Action? _tickDelegate;

    // ------------------------------------------------------------------ Public Properties (100% Backward Compatible + 1:1 Official API)

    /// <summary>What the assistant is doing. Leave null to play the built-in loop through every state (or follow <see cref="Loop"/>).</summary>
    public PixelMascotStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }
            _status = value;
            ApplyEffectiveStatus(raiseEvent: IsMounted);
            if (IsMounted)
            {
                UpdateLoop();
                UpdateAccessibility();
            }
        }
    }

    /// <summary>
    /// Pixel scale from 1 to 8: each sprite pixel is this many device-independent pixels, so 1 renders 24px, 2 renders
    /// 48px, 4 renders 96px and 8 renders 192px. Other values clamp to [<see cref="MinScale"/>, <see cref="MaxScale"/>].
    /// </summary>
    public int Scale
    {
        get => _scale;
        set
        {
            int clamped = Math.Clamp(value, MinScale, MaxScale);
            if (_scale == clamped)
            {
                return;
            }
            _scale = clamped;
            if (_spriteSurfaceRef.Current is DrawingSurfaceElement el)
            {
                el.InvalidateLayout();
                el.InvalidatePaint();
            }
        }
    }

    /// <summary>Optional accent override for the antenna light, chest light/bar, sparkles, and eye glow; defaults to the theme accent.</summary>
    public Color? AccentColor
    {
        get => _accentColor;
        set
        {
            if (_accentColor == value)
            {
                return;
            }
            _accentColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Optional outline ink override (defaults to theme-derived neutral).</summary>
    public Color? OutlineColor
    {
        get => _outlineColor;
        set
        {
            if (_outlineColor == value) return;
            _outlineColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Optional shell ink override (defaults to theme-derived neutral).</summary>
    public Color? ShellColor
    {
        get => _shellColor;
        set
        {
            if (_shellColor == value) return;
            _shellColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Optional shaded underside ink override (defaults to theme-derived neutral).</summary>
    public Color? ShadeColor
    {
        get => _shadeColor;
        set
        {
            if (_shadeColor == value) return;
            _shadeColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Optional face screen ink override (defaults to dark theme-derived screen color).</summary>
    public Color? ScreenColor
    {
        get => _screenColor;
        set
        {
            if (_screenColor == value) return;
            _screenColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Optional floor shadow ink override (defaults to theme border color).</summary>
    public Color? ShadowColor
    {
        get => _shadowColor;
        set
        {
            if (_shadowColor == value) return;
            _shadowColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Optional danger ink override for crossed error eyes, screen tint, and error antenna (defaults to theme danger).</summary>
    public Color? DangerColor
    {
        get => _dangerColor;
        set
        {
            if (_dangerColor == value) return;
            _dangerColor = value;
            InvalidatePalette();
        }
    }

    /// <summary>Shows a retained zero-alloc status pill caption beneath the sprite. Default true for backward compatibility.</summary>
    public bool ShowStatusLabel { get; set; } = true;

    /// <summary>Use a floating head with a sliding keyboard instead of the full body sprite.</summary>
    public bool HeadOnly
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            _paletteDirty = true;
            if (_grid is not null) Publish();
        }
    }

    /// <summary>Freezes the animation on the current frame without resetting the pose.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value)
            {
                return;
            }
            _isPaused = value;
            if (IsMounted)
            {
                UpdateLoop();
            }
        }
    }

    /// <summary>Who the mascot stands for, used in the accessible label ("Assistant is thinking").</summary>
    public string AssistantName
    {
        get => _assistantName;
        set
        {
            string normalized = value ?? "Assistant";
            if (string.Equals(_assistantName, normalized, StringComparison.Ordinal))
            {
                return;
            }
            _assistantName = normalized;
            UpdateAccessibility();
        }
    }

    /// <summary>Replaces the generated accessible label when non-null.</summary>
    public string? Label
    {
        get => _label;
        set
        {
            if (string.Equals(_label, value, StringComparison.Ordinal))
            {
                return;
            }
            _label = value;
            UpdateAccessibility();
        }
    }

    /// <summary>
    /// Announces status changes politely to assistive technology. Null (the default) announces when <see cref="Status"/>
    /// is set and stays quiet for the built-in loop. Turn it off when nearby text already announces progress.
    /// </summary>
    public bool? Announce
    {
        get => _announce;
        set
        {
            if (_announce == value)
            {
                return;
            }
            _announce = value;
            UpdateAccessibility();
        }
    }

    /// <summary>Every word the mascot says (localized templates for each status).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public PixelMascotLabels Labels
    {
        get => _labels ?? PixelMascotLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value))
            {
                return;
            }
            _labels = value;
            UpdateAccessibility();
        }
    }

    /// <summary>Optional shared <see cref="PixelMascotLoop"/> to synchronize multiple mascots on one boundary clock.</summary>
    public PixelMascotLoop? Loop
    {
        get => _loop;
        set
        {
            if (ReferenceEquals(_loop, value))
            {
                return;
            }
            _loop = value;
            if (IsMounted)
            {
                SyncSharedLoopSubscription();
                ApplyEffectiveStatus(raiseEvent: true);
                UpdateLoop();
            }
        }
    }

    /// <summary>Optional motion level override (useful for Reduced/Off showcases and deterministic tests).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value)
            {
                return;
            }
            _motionLevelOverride = value;
            if (IsMounted)
            {
                OnMotionLevelChanged();
            }
        }
    }

    /// <summary>Invoked when the displayed status changes (backward-compatible callback).</summary>
    public Action<PixelMascotStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked when <see cref="ShownStatus"/> changes with both old and new status.</summary>
    public Action<PixelMascotStatusChangedEventArgs>? OnShownStatusChanged { get; set; }

    /// <summary>Raised when <see cref="ShownStatus"/> changes, with the old and new status.</summary>
    public event EventHandler<PixelMascotStatusChangedEventArgs>? ShownStatusChanged;

    /// <summary>Callback raised once mounted so demos and tests can inspect or drive the mascot imperatively.</summary>
    public Action<PixelMascot>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS style declarations merged onto the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Deterministic Inspection APIs

    /// <summary>The status the mascot currently shows: <see cref="Status"/>, <see cref="Loop"/>'s status, or the built-in loop's current step.</summary>
    public PixelMascotStatus ShownStatus => _shown;

    /// <summary>The current whole-pixel pose.</summary>
    public PixelMascotPose CurrentPose => _pose;

    /// <summary>Ticks elapsed in the current shown status (at 40ms per tick).</summary>
    public int TickCount => _tick;

    /// <summary>Whether the mascot's internal <see cref="UIClock"/> timer is currently scheduled.</summary>
    public bool IsTimerActive => _timer is not null;

    /// <summary>Number of times <see cref="Build"/> has executed (verifies 0 per-frame DOM rebuilds).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Whether the pointer is currently hovering over the sprite surface.</summary>
    public bool IsHovered => _isHovered;

    /// <summary>Current effective accessible label.</summary>
    public string AccessibleLabel => _label ?? EffectiveLabels.Describe(_assistantName, _shown);

    /// <summary>Whether assistive technology live announcements are currently polite.</summary>
    public bool IsLivePolite => _announce ?? _status is not null;

    /// <summary>The active motion level resolved from <see cref="MotionLevelOverride"/> or <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Returns the palette index (0..11) at sprite coordinate (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public byte PixelAt(int x, int y)
    {
        EnsureGrid();
        return _grid![y * PixelMascotSprite.Size + x];
    }

    /// <summary>The device-pixel X edges computed during the last paint, in local coordinates (25 entries).</summary>
    public ReadOnlySpan<double> EdgesX => _edgesX ?? ReadOnlySpan<double>.Empty;

    /// <summary>The device-pixel Y edges computed during the last paint, in local coordinates (25 entries).</summary>
    public ReadOnlySpan<double> EdgesY => _edgesY ?? ReadOnlySpan<double>.Empty;

    /// <summary>Runs <paramref name="ticks"/> steps of the 40ms sprite clock and updates the sprite buffer deterministically.</summary>
    public void AdvanceTicks(int ticks)
    {
        if (ticks <= 0)
        {
            return;
        }
        for (int i = 0; i < ticks; i++)
        {
            AdvanceSingleTick();
        }
        Publish();
    }

    /// <summary>Advances the mascot simulation deterministically by <paramref name="dtSeconds"/> seconds (zero-alloc steady state).</summary>
    public void StepSimulation(double dtSeconds)
    {
        OnFrame(dtSeconds, isReducedBoundaryWake: false);
    }

    // ------------------------------------------------------------------ Lifecycle & Timer Management (Zero Leaks!)

    protected override void OnMount()
    {
        base.OnMount();
        SyncSharedLoopSubscription();
        ApplyEffectiveStatus(raiseEvent: false);
        EnsureGrid();
        if (!IsFullMotion)
        {
            Snap();
        }
        else
        {
            Publish();
        }
        UpdateAccessibility();
        UpdateLoop();
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        DetachSharedLoop();
        _bitmap?.Dispose();
        _bitmap = null;
        _bitmapDirty = true;
        _isHovered = false;
        _tapPulseTicks = 0;
        base.OnUnmount();
    }

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private bool Animates => _timer is not null && IsFullMotion && !_isPaused;

    private void SyncSharedLoopSubscription()
    {
        var target = _status is null ? _loop : null;
        if (ReferenceEquals(_subscribedLoop, target))
        {
            if (target is not null && Root?.Clock is { } clk)
            {
                target.AttachClock(clk);
            }
            return;
        }
        DetachSharedLoop();
        if (target is not null)
        {
            _subscribedLoop = target;
            target.StatusChanged += OnSharedLoopStatusChanged;
            target.RegisterMascot(Root?.Clock);
        }
    }

    private void DetachSharedLoop()
    {
        if (_subscribedLoop is not null)
        {
            _subscribedLoop.StatusChanged -= OnSharedLoopStatusChanged;
            _subscribedLoop.UnregisterMascot();
            _subscribedLoop = null;
        }
    }

    private void OnSharedLoopStatusChanged(object? sender, PixelMascotStatusChangedEventArgs e)
    {
        if (!IsMounted || _status is not null)
        {
            return;
        }
        Show(e.NewStatus, raiseEvent: true);
    }

    private void OnMotionLevelChanged()
    {
        _pending = 0;
        if (!IsFullMotion)
        {
            Snap();
        }
        UpdateLoop();
    }

    private void ApplyEffectiveStatus(bool raiseEvent)
    {
        PixelMascotStatus effective;
        if (_status is { } explicitStatus)
        {
            effective = explicitStatus;
        }
        else if (_loop is { } sharedLoop)
        {
            effective = sharedLoop.Status;
        }
        else
        {
            effective = PixelMascotLoop.StatusAt(TimeSpan.FromTicks(_loopElapsedTicks));
        }
        Show(effective, raiseEvent);
    }

    // Sets the shown status. While animating in Full motion, parts morph from where they are;
    // otherwise (Reduced, Off, paused, or unmounted) the sprite snaps to the new status's resting pose.
    private void Show(PixelMascotStatus status, bool raiseEvent)
    {
        var old = _shown;
        if (old == status)
        {
            return;
        }
        _shown = status;
        _tick = 0;
        _tapPulseTicks = 0;
        if (!Animates)
        {
            Snap();
        }
        UpdateAccessibility();
        (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (raiseEvent)
        {
            OnStatusChanged?.Invoke(status);
            if (OnShownStatusChanged is not null || ShownStatusChanged is not null)
            {
                var args = new PixelMascotStatusChangedEventArgs(old, status);
                OnShownStatusChanged?.Invoke(args);
                ShownStatusChanged?.Invoke(this, args);
            }
        }
    }

    private void Snap()
    {
        _pose = PixelMascotMotion.Rest(_shown);
        _pending = 0;
        Publish();
    }

    private void Publish()
    {
        EnsureGrid();
        if (HeadOnly) PixelMascotSprite.ComposeHead(in _pose, _next!);
        else PixelMascotSprite.Compose(in _pose, _next!);
        if (_next.AsSpan().SequenceEqual(_grid))
        {
            return;
        }
        (_grid, _next) = (_next, _grid);
        _bitmapDirty = true;
        (_spriteSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void UpdateLoop()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            StopLoop();
            return;
        }

        if (_isPaused)
        {
            StopLoop();
            return;
        }

        var level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off)
        {
            StopLoop();
            return;
        }

        bool usesBuiltInLoop = _status is null && _loop is null;

        if (level == ArcMotionLevel.Reduced)
        {
            if (!usesBuiltInLoop)
            {
                // Controlled mascot or shared-loop mascot has nothing to animate per frame under Reduced motion.
                StopLoop();
                return;
            }
            // Built-in loop keeps cycling statuses at exact step boundaries (resting poses).
            ScheduleTimer(PixelMascotLoop.TimeToNextStep(TimeSpan.FromTicks(_loopElapsedTicks)), reducedBoundary: true);
            return;
        }

        // Full motion: fixed 40ms step clock (25 Hz).
        if (_timer is null || _runningReducedBoundaryTimer)
        {
            ScheduleTimer(s_tickInterval, reducedBoundary: false);
        }
    }

    private void ScheduleTimer(TimeSpan delay, bool reducedBoundary)
    {
        StopLoop();
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _runningReducedBoundaryTimer = reducedBoundary;
        _lastClockNow = clock.Now;
        _hasClockNow = true;
        _tickDelegate ??= OnTick;
        var wait = delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
        _timer = reducedBoundary
            ? AiVisibleTimer.Schedule(Root, _rootRef, wait, _tickDelegate)
            : clock.Schedule(wait, _tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClockNow = false;
        _runningReducedBoundaryTimer = false;
        _pending = 0;
    }

    private void OnTick()
    {
        bool wasReducedBoundary = _runningReducedBoundaryTimer;
        _timer = null;
        _runningReducedBoundaryTimer = false;

        if (!IsMounted || _isPaused)
        {
            return;
        }
        if (!DemoViewport.Enabled && !wasReducedBoundary && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate ??= OnTick, out _timer))
        {
            _hasClockNow = false;
            return;
        }

        // A shared loop supplies status changes independently. Only its
        // per-sprite motion needs to sleep. Keep observed built-in loops live.
        if (DemoViewport.Enabled && !wasReducedBoundary &&
            (_loop is not null || _status is not null ||
             (OnShownStatusChanged is null && OnStatusChanged is null && ShownStatusChanged is null)) &&
            (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        double dt = PixelMascotMotion.TickSeconds;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClockNow)
            {
                var delta = (now - _lastClockNow).TotalSeconds;
                if (delta >= 0.0)
                {
                    dt = delta;
                }
            }
            _lastClockNow = now;
            _hasClockNow = true;
        }

        if (wasReducedBoundary)
        {
            dt = PixelMascotLoop.TimeToNextStep(TimeSpan.FromTicks(_loopElapsedTicks)).TotalSeconds;
        }
        OnFrame(dt, wasReducedBoundary);

        // Reschedule according to current motion level & mode
        if (!IsMounted || _isPaused)
        {
            return;
        }

        var level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Full)
        {
            _runningReducedBoundaryTimer = false;
            _tickDelegate ??= OnTick;
            _timer = Root?.Clock?.Schedule(s_tickInterval, _tickDelegate);
        }
        else if (level == ArcMotionLevel.Reduced && _status is null && _loop is null)
        {
            _runningReducedBoundaryTimer = true;
            _tickDelegate ??= OnTick;
            var nextDelay = PixelMascotLoop.TimeToNextStep(TimeSpan.FromTicks(_loopElapsedTicks));
            _timer = AiVisibleTimer.Schedule(Root, _rootRef, nextDelay, _tickDelegate);
        }
    }

    private void OnFrame(double dt, bool isReducedBoundaryWake)
    {
        var level = EffectiveMotionLevel;
        if (level == ArcMotionLevel.Off)
        {
            return;
        }

        bool full = level == ArcMotionLevel.Full;
        double effectiveDt = full ? Math.Clamp(dt, 0.0, 0.25) : Math.Max(0.0, dt);

        if (_status is null && _loop is null)
        {
            long cycleTicks = PixelMascotLoop.CycleDuration.Ticks;
            long deltaTicks = (long)Math.Round(effectiveDt * TimeSpan.TicksPerSecond);
            _loopElapsedTicks = (_loopElapsedTicks + deltaTicks) % cycleTicks;
            if (_loopElapsedTicks < 0)
            {
                _loopElapsedTicks += cycleTicks;
            }
            var targetStatus = PixelMascotLoop.StatusAt(TimeSpan.FromTicks(_loopElapsedTicks));
            Show(targetStatus, raiseEvent: true);
        }

        if (!full || isReducedBoundaryWake)
        {
            return;
        }

        _pending += effectiveDt;
        int steps = 0;
        while (_pending >= PixelMascotMotion.TickSeconds - 1e-9)
        {
            _pending -= PixelMascotMotion.TickSeconds;
            if (++steps > MaxStepsPerFrame)
            {
                _pending = 0;
                break;
            }
            AdvanceSingleTick();
        }

        if (steps > 0)
        {
            Publish();
        }
    }

    private void AdvanceSingleTick()
    {
        var target = PixelMascotMotion.Target(_shown, _tick);

        // Subtle interactive hover eye-gaze tracking while Idle (when not mid-blink)
        if (_isHovered && _shown == PixelMascotStatus.Idle && target.Lid == 0)
        {
            target.EyeX = _hoverEyeX;
            target.EyeY = _hoverEyeY;
        }

        // Playful tap micro-reaction impulse (for controlled status taps in Full motion)
        if (_tapPulseTicks > 0)
        {
            _tapPulseTicks--;
            if (_tapPulseTicks >= 3)
            {
                target.Y = Math.Min(target.Y, -1);
                target.Sparkle = Math.Max(target.Sparkle, 1);
            }
            else if (_tapPulseTicks >= 1)
            {
                target.Lid = Math.Max(target.Lid, 2);
            }
        }

        PixelMascotMotion.Step(ref _pose, in target, _shown == PixelMascotStatus.Writing);
        _tick++;
    }

    // ------------------------------------------------------------------ Pointer Interactions (Tap & Hover)

    private void OnSpritePointerMove(PointerEvent e)
    {
        if (_spriteSurfaceRef.Current is not { } el)
        {
            return;
        }
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }
        float nx = ((e.Position.X - rect.X) / rect.Width) * 2f - 1f;
        float ny = ((e.Position.Y - rect.Y) / rect.Height) * 2f - 1f;
        _isHovered = true;
        _hoverEyeX = nx < -0.25f ? -1 : nx > 0.25f ? 1 : 0;
        _hoverEyeY = ny < -0.25f ? -1 : ny > 0.25f ? 1 : 0;
    }

    private void OnSpritePointerLeave(PointerEvent e)
    {
        _isHovered = false;
        _hoverEyeX = 0;
        _hoverEyeY = 0;
    }

    private void OnSpriteClick(PointerEvent e)
    {
        if (_status is null)
        {
            if (_loop is not null)
            {
                _loop.Advance();
            }
            else
            {
                int currentStep = PixelMascotLoop.StepAt(TimeSpan.FromTicks(_loopElapsedTicks));
                int nextStep = (currentStep + 1) % PixelMascotLoop.Steps.Count;
                _loopElapsedTicks = PixelMascotLoop.StepStartOffset(nextStep).Ticks;
                Show(PixelMascotLoop.Steps[nextStep].Status, raiseEvent: true);
                if (IsMounted && EffectiveMotionLevel == ArcMotionLevel.Reduced && !_isPaused)
                {
                    UpdateLoop();
                }
            }
            return;
        }

        // Controlled status tap: playful micro-bounce/wink pulse when animating in Full motion
        if (IsFullMotion && !_isPaused)
        {
            _tapPulseTicks = 5;
        }
    }

    // ------------------------------------------------------------------ Accessibility (In-Place Zero-Rebuild Updates)

    private void UpdateAccessibility()
    {
        string label = AccessibleLabel;
        string live = IsLivePolite ? "polite" : "off";
        string statusName = PixelMascotLabels.ShortName(_shown);

        if (_spriteSurfaceRef.Current is { } canvasEl)
        {
            canvasEl.SetAttributeOverride("aria-label", label);
            canvasEl.SetAttributeOverride("aria-live", live);
        }
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-status", statusName);
        }
    }

    // ------------------------------------------------------------------ Retained Bitmap & Palette (Zero Per-Frame Paint Allocations)

    private void EnsureGrid()
    {
        if (_grid is not null)
        {
            return;
        }
        _grid = new byte[PixelMascotSprite.Size * PixelMascotSprite.Size];
        _next = new byte[PixelMascotSprite.Size * PixelMascotSprite.Size];
        if (HeadOnly) PixelMascotSprite.ComposeHead(in _pose, _grid);
        else PixelMascotSprite.Compose(in _pose, _grid);
        _bitmapDirty = true;
    }

    private void InvalidatePalette()
    {
        _paletteDirty = true;
        _paintVersion++;
        (_spriteSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EnsurePalette(ArcDesignTokens tokens)
    {
        if (!_paletteDirty && ReferenceEquals(_lastTokens, tokens))
        {
            return;
        }
        _lastTokens = tokens;
        _paletteDirty = false;
        _resolvedPalette = PixelMascotPalette.Resolve(
            tokens,
            _accentColor,
            _outlineColor,
            _shellColor,
            _shadeColor,
            _screenColor,
            _shadowColor,
            _dangerColor);
        if (HeadOnly)
        {
            var palette = _resolvedPalette;
            _resolvedPalette = palette with
            {
                Screen = _screenColor ?? (tokens.IsDark ? palette.Screen : tokens.Accent),
                Eye = Color.White,
                ScreenTintHalf = Oklch.MixOklab(palette.Screen, palette.Shell, 0.5),
                ScreenTintFull = Oklch.MixOklab(palette.Shell, palette.Danger, 0.14),
            };
        }
        _paletteRgba ??= new byte[PixelMascotSprite.PaletteSize * 4];
        _resolvedPalette.WritePremultipliedRgba(_paletteRgba);
        _bitmapDirty = true;

        if (_labelTextPaint is null || _lastLabelTextColor != tokens.TextSecondary)
        {
            _lastLabelTextColor = tokens.TextSecondary;
            _labelTextPaint = new Paint(tokens.TextSecondary);
        }
    }

    private Bitmap EnsureBitmap()
    {
        const int n = PixelMascotSprite.Size;
        EnsureGrid();
        if (_bitmap is null || _bitmap.IsDisposed)
        {
            _bitmap = new Bitmap(new PixelSize(n, n), PixelFormat.Rgba8888);
            _bitmapDirty = true;
        }
        if (!_bitmapDirty)
        {
            return _bitmap;
        }
        _bitmapDirty = false;

        var grid = _grid!;
        var pal = _paletteRgba!;
        for (int y = 0; y < n; y++)
        {
            Span<byte> row = _bitmap.GetRow(y);
            int rowStart = y * n;
            for (int x = 0; x < n; x++)
            {
                int p = grid[rowStart + x] << 2;
                int dst = x << 2;
                row[dst] = pal[p];
                row[dst + 1] = pal[p + 1];
                row[dst + 2] = pal[p + 2];
                row[dst + 3] = pal[p + 3];
            }
        }
        _bitmap.Invalidate();
        return _bitmap;
    }

    private void ComputeEdges(float renderScale, float originX, float originY)
    {
        _edgesX ??= new double[PixelMascotSprite.Size + 1];
        _edgesY ??= new double[PixelMascotSprite.Size + 1];

        double scaling = renderScale > 0f && float.IsFinite(renderScale) ? renderScale : 1.0;
        double ox = originX * scaling;
        double oy = originY * scaling;
        double step = _scale * scaling;

        for (int i = 0; i <= PixelMascotSprite.Size; i++)
        {
            _edgesX[i] = (Math.Round(ox + i * step) - ox) / scaling;
            _edgesY[i] = (Math.Round(oy + i * step) - oy) / scaling;
        }
    }

    private Size MeasureSpriteSurface(DrawingSurfaceMeasureContext ctx)
    {
        float side = PixelMascotSprite.Size * _scale;
        return new Size(side, side);
    }

    private void PaintSpriteSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        EnsurePalette(tokens);
        var bitmap = EnsureBitmap();

        float originX = 0f;
        float originY = 0f;
        if (_spriteSurfaceRef.Current is { } el)
        {
            var bounds = el.GetBoundingClientRect();
            if (bounds.IsFinite)
            {
                originX = bounds.X;
                originY = bounds.Y;
            }
        }

        ComputeEdges(ctx.Scale, originX, originY);

        const int n = PixelMascotSprite.Size;
        var ex = _edgesX!;
        var ey = _edgesY!;
        float x0 = ctx.ContentBox.X + (float)ex[0];
        float y0 = ctx.ContentBox.Y + (float)ey[0];
        float w = (float)(ex[n] - ex[0]);
        float h = (float)(ey[n] - ey[0]);
        var dest = new Rect(x0, y0, w, h);

        // Single nearest-neighbor DrawImage command: crisp whole-device-pixel art, 0 heap allocations.
        ctx.DrawingContext.DrawImage(bitmap, s_spriteSourceRect, dest, ImageSampling.Nearest);
    }

    private void PaintLabelSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        EnsurePalette(tokens);

        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }

        var layout = GetStatusLabelLayout(ctx.TextEngine, _shown);
        float dotDiameter = 5f;
        float dotGap = 6f;
        float padX = 10f;
        float textW = layout.Width;
        float textH = layout.Height;
        float pillW = MathF.Min(box.Width, MathF.Ceiling(padX * 2f + dotDiameter + dotGap + textW));
        float pillH = MathF.Min(box.Height, 22f);
        float pillX = box.X + MathF.Floor((box.Width - pillW) * 0.5f);
        float pillY = box.Y + MathF.Floor((box.Height - pillH) * 0.5f);
        float radius = pillH * 0.5f;

        var pillRect = new Rect(pillX, pillY, pillW, pillH);
        var pillRound = new RoundRect(pillRect, radius);
        dc.FillRoundRect(in pillRound, tokens.SurfaceMuted);

        var strokeRect = new Rect(pillX + 0.5f, pillY + 0.5f, pillW - 1f, pillH - 1f);
        var strokeRound = new RoundRect(strokeRect, MathF.Max(0f, radius - 0.5f));
        dc.StrokeRoundRect(in strokeRound, tokens.BorderSubtle, s_pillStroke);

        Color dotColor = _shown switch
        {
            PixelMascotStatus.Thinking or PixelMascotStatus.Writing => _resolvedPalette.Accent,
            PixelMascotStatus.Done => tokens.Success,
            PixelMascotStatus.Error => _resolvedPalette.Danger,
            _ => tokens.TextMuted,
        };
        float dotX = pillX + padX;
        float dotY = pillY + (pillH - dotDiameter) * 0.5f;
        var dotRound = new RoundRect(new Rect(dotX, dotY, dotDiameter, dotDiameter), dotDiameter * 0.5f);
        dc.FillRoundRect(in dotRound, dotColor);

        float textX = dotX + dotDiameter + dotGap;
        float textY = pillY + (pillH - textH) * 0.5f;
        layout.Paint(dc, new Point(textX, textY), _labelTextPaint);
    }

    private TextLayout GetStatusLabelLayout(TextEngine engine, PixelMascotStatus status)
    {
        if (!ReferenceEquals(_labelTextEngine, engine))
        {
            _labelTextEngine = engine;
            _labelLayouts = new TextLayout?[5];
        }
        _labelLayouts ??= new TextLayout?[5];

        int idx = status switch
        {
            PixelMascotStatus.Thinking => 1,
            PixelMascotStatus.Writing => 2,
            PixelMascotStatus.Done => 3,
            PixelMascotStatus.Error => 4,
            _ => 0,
        };

        var cached = _labelLayouts[idx];
        if (cached is not null)
        {
            return cached;
        }

        var style = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = 11f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var created = engine.CreateLayout(PixelMascotLabels.ShortName(status), para, float.PositiveInfinity);
        _labelLayouts[idx] = created;
        return created;
    }

    // ------------------------------------------------------------------ Build (Zero Per-Frame DOM Rebuilds!)

    protected override Node Build()
    {
        BuildCount++;
        _ = Labels is null ? PixelMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var tokens = ArcThemeManager.Tokens;
        var motionLevel = _motionLevelOverride ?? ArcThemeManager.MotionLevel;
        bool tokensChanged = !ReferenceEquals(_lastTokens, tokens);
        EnsurePalette(tokens);
        EnsureGrid();

        if (tokensChanged)
        {
            _paintVersion++;
        }

        bool isPaused = _isPaused;
        var statusProp = _status;
        var loopProp = _loop;
        UseEffect(() =>
        {
            SyncSharedLoopSubscription();
            if (motionLevel != ArcMotionLevel.Full)
            {
                Snap();
            }
            UpdateLoop();
            UpdateAccessibility();
            return null;
        }, isPaused, motionLevel, statusProp, loopProp, _paintVersion);

        _spriteDrawDelegate ??= PaintSpriteSurface;
        _spriteMeasureDelegate ??= MeasureSpriteSurface;

        var spriteSurface = new DrawingSurface(_spriteDrawDelegate)
        {
            Ref = _spriteSurfaceRef,
            Measure = _spriteMeasureDelegate,
            PaintVersion = _paintVersion,
            LayoutVersion = _scale,
            ClipToBounds = false,
            Class = "block shrink-0 cursor-pointer select-none",
            OnPointerMove = OnSpritePointerMove,
            OnPointerLeave = OnSpritePointerLeave,
            OnClick = OnSpriteClick,
        };
        spriteSurface.Attributes["data-slot"] = "arc-pixel-mascot-canvas";
        spriteSurface.Attributes["role"] = "img";
        spriteSurface.Attributes["aria-label"] = AccessibleLabel;
        spriteSurface.Attributes["aria-live"] = IsLivePolite ? "polite" : "off";

        var children = new NodeList(ShowStatusLabel ? 2 : 1) { spriteSurface };

        if (ShowStatusLabel)
        {
            _labelDrawDelegate ??= PaintLabelSurface;
            var labelSurface = new DrawingSurface(_labelDrawDelegate)
            {
                Ref = _labelSurfaceRef,
                Width = 96f,
                Height = 22f,
                PaintVersion = _paintVersion,
                ClipToBounds = false,
                Class = "block shrink-0 select-none pointer-events-none",
                Style = "width:96px;height:22px;",
            };
            labelSurface.Attributes["data-slot"] = "arc-pixel-mascot-label";
            labelSurface.Attributes["aria-hidden"] = "true";
            children.Add(labelSurface);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Style = Style,
            Children = children,
        };
        root.Attributes["data-status"] = PixelMascotLabels.ShortName(_shown);

        return ArcSpecialAiParts.Style(
            root,
            "arc-pixel-mascot",
            "inline-flex flex-col items-center gap-2 select-none",
            Class,
            Rest);
    }
}
