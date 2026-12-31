using System;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// A skeuomorphic brushed-steel privacy switch drawn as a polished padlock (Arc Padlock toggle, 1:1 fidelity with
/// <c>TKCode.Arc.Special.Loaders.PadlockToggle</c>).
/// Click, tap, press Space or Enter, use ArrowDown/ArrowUp, or drag the shackle vertically: locking swings the open
/// shackle back into alignment with its hole until the latch catches and slams it into the body, bouncing and squashing
/// the steel block, igniting the keyhole in the accent (or clear sapphire blue when the theme accent is neutral),
/// sending an accent shockwave ring and metallic glint across the face, and rolling the label from
/// <see cref="UnlockedLabel"/> (<c>"Public"</c>) to <see cref="LockedLabel"/> (<c>"Private"</c>). Unlocking releases
/// the spring so the shackle pops against its collar and swivels open on its long leg.
/// </summary>
public sealed partial class PadlockToggle : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _surfaceRef = new();
    private readonly PadlockTogglePhysics _physics = new();
    private readonly PadlockToggleDragTracker _drag = new();
    private readonly PadlockToggleRenderer _renderer = new();

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _uncontrolledLocked;
    private bool? _lastControlledLocked;
    private double _lockW = PadlockTogglePalette.DefaultSize;

    // Interaction state.
    private double _grabStartTravel = 1.0;
    private double _grabStartSwivel = PadlockTogglePhysics.OpenSwivelAngle;
    private bool _grabStartLocked;
    private bool _grabCommitted;
    private bool _readOnlyPress;
    private bool _spaceHeld;
    private bool _focusVisible;
    private bool _pointerDownFocus;

    /// <summary>Controlled lock state (<c>true</c> = Private / locked, <c>false</c> = Public / unlocked). When null, operates uncontrolled.</summary>
    public bool? IsLocked { get; set; }

    /// <summary>Initial lock state when uncontrolled (default <c>false</c>, matching TKCode.Arc).</summary>
    public bool DefaultLocked { get; set; }

    /// <summary>Prevents user interaction from changing lock state while staying focusable; attempts rattle the padlock.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Disables interaction and renders at 0.52 opacity.</summary>
    public bool Disabled { get; set; }

    /// <summary>The state word shown under the padlock while locked (default <c>"Private"</c>).</summary>
    public string LockedLabel { get; set; } = "Private";

    /// <summary>The state word shown under the padlock while unlocked (default <c>"Public"</c>).</summary>
    public string UnlockedLabel { get; set; } = "Public";

    /// <summary>The description line shown under <see cref="LockedLabel"/> while locked. Empty hides it.</summary>
    public string LockedDescription { get; set; } = "Only you and invited members can open it";

    /// <summary>The description line shown under <see cref="UnlockedLabel"/> while unlocked. Empty hides it.</summary>
    public string UnlockedDescription { get; set; } = "Anyone with the link can view";

    /// <summary>Whether the rolling state word and description line are displayed below the padlock (default <c>true</c>).</summary>
    public bool ShowLabel { get; set; } = true;

    /// <summary>Accessible name of the switch. Defaults to <see cref="LockedLabel"/> when null or empty.</summary>
    public string? Label { get; set; }

    /// <summary>Width of the padlock body in pixels (default 132, clamped to 48..360). Shrinks responsively in narrow containers.</summary>
    public float Size { get; set; } = (float)PadlockTogglePalette.DefaultSize;

    /// <summary>Explicit color of the illuminated keyhole light and lock-impact ring. When null, uses theme accent (or sapphire blue when neutral).</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the active <see cref="ArcThemeManager"/> motion level).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked whenever the lock state changes.</summary>
    public Action<bool>? OnLockedChanged { get; set; }

    /// <summary>Alias for <see cref="OnLockedChanged"/> matching Arc's standard value-change event.</summary>
    public Action<bool>? OnValueChanged { get; set; }

    /// <summary>
    /// Invoked at the physical snap moment: when the shackle lands in the body floor (<c>true</c>) or strikes its collar
    /// on the way out (<c>false</c>). Under Reduced/Off motion, fires immediately upon state change.
    /// </summary>
    public Action<bool>? OnSnapped { get; set; }

    /// <summary>Additional CSS classes merged onto the root surface.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Current effective lock state.</summary>
    public bool CurrentLocked => IsLocked ?? (_initialized ? _uncontrolledLocked : DefaultLocked);

    /// <summary>Effective padlock body width after responsive shrinking.</summary>
    internal double LockWidth => _lockW;

    internal double ShackleTravel => _physics.ShackleTravel;
    internal double SwivelAngle => _physics.SwivelAngle;
    internal double BodyBounceOffset => _physics.BodyBounceOffset;
    internal double BodySquash => _physics.BodySquash;
    internal double GlowLevel => _physics.GlowLevel;
    internal double LabelRollProgress => _physics.LabelRollProgress;
    internal double RingProgress => _physics.RingProgress;
    internal double GlintProgress => _physics.GlintProgress;
    internal bool IsRattling => _physics.IsRattling;
    internal bool IsLoopRunning => _timer is not null;
    internal Color ResolvedKeyholeAccent => _renderer.ResolvedKeyholeAccent;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsFullMotion => IsMounted && EffectiveMotionLevel == ArcMotionLevel.Full;
    private bool IsEffectivelyEnabled => !Disabled;
    private bool AcceptsUserInput => IsEffectivelyEnabled && !IsReadOnly;
    private double TravelPixels => Math.Max(26.0, _lockW * 0.30);

    /// <summary>Toggles the lock state. Ignored while disabled; read-only plays a rattle.</summary>
    public void Toggle() => SetLockedFromAction(!CurrentLocked);

    /// <summary>Locks the padlock (<c>true</c>). Ignored when already locked or disabled; read-only plays a rattle.</summary>
    public void Lock() => SetLockedFromAction(true);

    /// <summary>Unlocks the padlock (<c>false</c>). Ignored when already unlocked or disabled; read-only plays a rattle.</summary>
    public void Unlock() => SetLockedFromAction(false);

    /// <summary>Steps physics deterministically by <paramref name="ms"/> milliseconds in fixed frames (used by tests).</summary>
    internal void AdvanceFrames(double ms, double frameMs = 1000.0 / 60.0)
    {
        while (ms > 1e-6)
        {
            double step = Math.Min(frameMs, ms);
            var outcome = _physics.StepFrame(step / 1000.0, CurrentLocked, IsFullMotion, _focusVisible, IsMounted);
            if (outcome.SnappedLocked is { } snapped)
            {
                OnSnapped?.Invoke(snapped);
            }
            ms -= step;
        }
        InvalidateSurface();
    }

    protected override void OnMount()
    {
        bool initial = IsLocked ?? DefaultLocked;
        _uncontrolledLocked = initial;
        _lastControlledLocked = IsLocked;
        _initialized = true;
        _physics.SnapToState(initial, _focusVisible);
        SyncElementAttributes();
        if (IsFullMotion)
        {
            Kick();
        }
    }

    protected override void OnUnmount()
    {
        StopTimer();
        CancelInteraction(resetMotion: false);
        _physics.SnapToState(CurrentLocked, false);
        _renderer.Dispose();
    }

    protected override Node Build()
    {
        var theme = ArcThemeManager.Current;
        var tokens = ArcThemeManager.Tokens;
        var effectiveMotion = MotionLevel ?? theme.MotionLevel;

        bool locked = CurrentLocked;

        if (_initialized)
        {
            if (IsLocked.HasValue && _lastControlledLocked.HasValue && IsLocked.Value != _lastControlledLocked.Value)
            {
                _lastControlledLocked = IsLocked;
                HandleLockedStateChanged(IsLocked.Value, fromUser: false);
            }
            else if (IsLocked != _lastControlledLocked)
            {
                bool prev = _lastControlledLocked ?? _uncontrolledLocked;
                _lastControlledLocked = IsLocked;
                bool next = CurrentLocked;
                if (next != prev)
                {
                    HandleLockedStateChanged(next, fromUser: false);
                }
            }

            if (effectiveMotion != ArcMotionLevel.Full)
            {
                StopTimer();
                _physics.SnapToState(locked, _focusVisible);
                InvalidateSurface();
            }
            else if (_timer is null && IsMounted)
            {
                Kick();
            }

            if (Disabled || IsReadOnly)
            {
                CancelInteraction(resetMotion: false);
            }
        }

        string accessibleName = !string.IsNullOrEmpty(Label) ? Label! : (LockedLabel ?? string.Empty);
        string cursorClass = Disabled || IsReadOnly ? "cursor-default" : "cursor-pointer";

        var surface = new DrawingSurface
        {
            Ref = _surfaceRef,
            ClipToBounds = false,
            AlwaysRepaint = false,
            Role = Role.Switch,
            TabIndex = Disabled ? null : 0,
            Class = ArcSpecialParts.Cn(
                "block select-none outline-none touch-none",
                cursorClass),
            Measure = ctx =>
            {
                var curTokens = ArcThemeManager.PeekTokens();
                double availW = float.IsInfinity(ctx.AvailableWidth) || ctx.AvailableWidth <= 0f
                    ? double.PositiveInfinity
                    : ctx.AvailableWidth;
                return _renderer.Measure(
                    Size,
                    availW,
                    ShowLabel,
                    LockedLabel ?? string.Empty,
                    UnlockedLabel ?? string.Empty,
                    LockedDescription ?? string.Empty,
                    UnlockedDescription ?? string.Empty,
                    ctx.TextEngine,
                    curTokens);
            },
            Draw = ctx =>
            {
                var curTheme = ArcThemeManager.Peek();
                var curTokens = ArcThemeManager.PeekTokens();
                bool isDark = curTheme.Appearance == ArcAppearance.Dark;
                bool curLocked = CurrentLocked;
                _lockW = PadlockTogglePalette.ComputeLockWidth(Size, ctx.ContentBox.Width);

                _renderer.Paint(
                    ctx.DrawingContext,
                    ctx.ContentBox,
                    ctx.TextEngine,
                    curTokens,
                    isDark,
                    _physics,
                    Size,
                    curLocked,
                    IsEffectivelyEnabled,
                    IsFullMotion,
                    _focusVisible,
                    ShowLabel,
                    LockedLabel ?? string.Empty,
                    UnlockedLabel ?? string.Empty,
                    LockedDescription ?? string.Empty,
                    UnlockedDescription ?? string.Empty,
                    AccentColor);
            },
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnPointerEnter = HandlePointerEnter,
            OnPointerLeave = HandlePointerLeave,
            OnKeyDown = HandleKeyDown,
            OnKeyUp = HandleKeyUp,
            OnFocus = HandleFocus,
            OnBlur = HandleBlur,
        };

        surface.Attributes["aria-checked"] = locked ? "true" : "false";
        surface.Attributes["aria-label"] = accessibleName;
        if (IsReadOnly)
        {
            surface.Attributes["aria-readonly"] = "true";
            surface.Attributes["data-readonly"] = "true";
        }
        if (Disabled)
        {
            surface.Attributes["aria-disabled"] = "true";
            surface.Attributes["data-disabled"] = "true";
        }
        surface.Attributes["data-state"] = locked ? "locked" : "unlocked";
        surface.Attributes["data-motion"] = effectiveMotion.ToString().ToLowerInvariant();

        // Keep surface synced if non-animated visual props changed on parent re-render.
        surface.PaintVersion = HashCode.Combine(
            theme.Appearance,
            tokens.Accent,
            tokens.Foreground,
            Size,
            ShowLabel,
            LockedLabel,
            UnlockedLabel,
            HashCode.Combine(LockedDescription, UnlockedDescription, AccentColor, Disabled, IsReadOnly, effectiveMotion));

        return ArcSpecialParts.Style(surface, "arc-padlock-toggle", null, Class, Rest);
    }

    private void SetLockedFromAction(bool next)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }
        if (IsReadOnly)
        {
            PlayRattle();
            return;
        }
        if (next == CurrentLocked)
        {
            return;
        }
        CommitToggleFromUser(next);
    }

    private void CommitToggleFromUser(bool next)
    {
        if (!AcceptsUserInput || next == CurrentLocked)
        {
            return;
        }

        if (!IsLocked.HasValue)
        {
            _uncontrolledLocked = next;
        }

        SyncElementAttributes();
        OnLockedChanged?.Invoke(next);
        OnValueChanged?.Invoke(next);

        // If controlled, the parent may synchronously update IsLocked in the callback or asynchronously in Build.
        // If uncontrolled, drive the physics immediately without waiting for a React-style rebuild!
        if (!IsLocked.HasValue)
        {
            HandleLockedStateChanged(next, fromUser: true);
        }
        else if (IsLocked.Value == next && _lastControlledLocked != next)
        {
            _lastControlledLocked = next;
            HandleLockedStateChanged(next, fromUser: true);
        }
    }

    private void HandleLockedStateChanged(bool locked, bool fromUser)
    {
        _physics.OnLockedStateChanged(locked, IsFullMotion, _focusVisible, out bool immediateSnap);
        SyncElementAttributes();
        if (immediateSnap)
        {
            InvalidateSurface();
            if (IsMounted || fromUser)
            {
                OnSnapped?.Invoke(locked);
            }
            return;
        }
        Kick();
    }

    private void PlayRattle()
    {
        if (_physics.PlayRattle(CurrentLocked, IsFullMotion))
        {
            Kick();
        }
    }

    private void EndDragMotion(bool commit, bool targetLocked, double travelVel)
    {
        _physics.SetDragReleaseVelocity(travelVel);
        if (commit)
        {
            CommitToggleFromUser(targetLocked);
            return;
        }
        _physics.CancelDragToRest(CurrentLocked, IsFullMotion, _focusVisible);
        if (IsFullMotion)
        {
            Kick();
        }
        else
        {
            InvalidateSurface();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }

        _pointerDownFocus = true;
        _surfaceRef.Current?.Focus();
        _pointerDownFocus = false;

        _readOnlyPress = IsReadOnly;
        if (_readOnlyPress)
        {
            PlayRattle();
            return;
        }

        _grabStartTravel = _physics.ShackleTravel;
        _grabStartSwivel = _physics.SwivelAngle;
        _grabStartLocked = CurrentLocked;
        _grabCommitted = false;

        _drag.Begin(e.PointerId, e.Position, e.Timestamp);
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
        SetDataFlag("data-pressed", true);
        _physics.SetPressTarget(1.0, IsFullMotion);
        KickOrRepaint();
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!IsEffectivelyEnabled)
        {
            return;
        }

        if (_drag.IsTracking && e.PointerId == _drag.ActivePointerId)
        {
            bool started = _drag.Move(e.Position, e.Timestamp, out bool isDragging);
            if (started)
            {
                if (_readOnlyPress || !AcceptsUserInput)
                {
                    _drag.Cancel();
                    return;
                }
                SetDataFlag("data-dragging", true);
                _surfaceRef.Current?.SetStyleOverride("cursor", "ns-resize");
                _physics.SetPressTarget(0.0, IsFullMotion);
                _physics.BeginDrag();
                Kick();
            }

            if (isDragging && !_grabCommitted && AcceptsUserInput)
            {
                double travelPx = TravelPixels;
                double dy = _drag.OffsetY;

                if (!_grabStartLocked)
                {
                    double pushFrac = Math.Clamp(dy / travelPx, -0.35, 1.45);
                    double swivelFrac = Math.Clamp(pushFrac * 1.45, 0.0, 1.0);
                    double targetSwivel = _grabStartSwivel * (1.0 - swivelFrac);
                    double rawTravel = _grabStartTravel - (dy / travelPx);

                    double targetTravel;
                    if (rawTravel > 1.0)
                    {
                        targetTravel = 1.0 + RubberBand.Apply(rawTravel - 1.0, 0.14, 0.45);
                    }
                    else if (IsFullMotion && Math.Abs(_physics.SwivelAngle) > PadlockTogglePhysics.AlignmentAngle && rawTravel < PadlockTogglePhysics.RestOnBodyTravel)
                    {
                        targetTravel = PadlockTogglePhysics.RestOnBodyTravel - RubberBand.Apply(PadlockTogglePhysics.RestOnBodyTravel - rawTravel, 0.05, 0.4);
                    }
                    else
                    {
                        targetTravel = Math.Clamp(rawTravel, 0.0, 1.0);
                    }

                    _physics.UpdateDrag(targetTravel, targetSwivel, IsFullMotion);
                    KickOrRepaint();

                    bool caughtFull = IsFullMotion
                                      && Math.Abs(_physics.SwivelAngle) <= PadlockTogglePhysics.AlignmentAngle
                                      && _physics.ShackleTravel <= PadlockToggleDragTracker.LatchCatchTravel
                                      && rawTravel <= 0.34;
                    bool caughtInstant = !IsFullMotion && dy >= travelPx * 0.56;
                    if (caughtFull || caughtInstant)
                    {
                        _grabCommitted = true;
                        double velY = _drag.CurrentVelocityY(e.Timestamp);
                        double travelVel = -velY / travelPx;
                        SetDataFlag("data-dragging", false);
                        SetDataFlag("data-pressed", false);
                        _surfaceRef.Current?.SetStyleOverride("cursor", null);
                        EndDragMotion(commit: true, targetLocked: true, travelVel: Math.Min(travelVel, -3.2));
                    }
                }
                else
                {
                    double pull = -dy / travelPx;
                    double targetTravel = pull > 0 ? RubberBand.Apply(pull, 0.24, 0.55) : 0.0;
                    _physics.UpdateDrag(targetTravel, 0.0, IsFullMotion);
                    KickOrRepaint();

                    if (pull >= PadlockToggleDragTracker.PullReleaseThreshold)
                    {
                        _grabCommitted = true;
                        double velY = _drag.CurrentVelocityY(e.Timestamp);
                        double travelVel = -velY / travelPx;
                        SetDataFlag("data-dragging", false);
                        SetDataFlag("data-pressed", false);
                        _surfaceRef.Current?.SetStyleOverride("cursor", null);
                        EndDragMotion(commit: true, targetLocked: false, travelVel: Math.Max(travelVel, 6.2));
                    }
                }
            }
            return;
        }

        // Hover tilt & light streak tracking for non-touch pointers.
        if (e.PointerType != PointerType.Touch)
        {
            var (nx, ny) = NormalizePointer(e.Position);
            _physics.SetHoverTarget(true, nx, ny, entered: false, IsFullMotion);
            KickOrRepaint();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        bool hadTracking = _drag.IsTracking && e.PointerId == _drag.ActivePointerId;
        if (hadTracking)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        }

        SetDataFlag("data-dragging", false);
        SetDataFlag("data-pressed", false);
        _surfaceRef.Current?.SetStyleOverride("cursor", null);
        _physics.SetPressTarget(0.0, IsFullMotion);

        if (_readOnlyPress)
        {
            _readOnlyPress = false;
            _drag.Cancel();
            return;
        }

        if (!hadTracking)
        {
            return;
        }

        double offsetY = e.Position.Y - _drag.Origin.Y;
        bool wasDragging = _drag.End(e.Position, e.Timestamp, out double velY);

        if (_grabCommitted || !AcceptsUserInput)
        {
            return;
        }

        if (!wasDragging)
        {
            CommitToggleFromUser(!CurrentLocked);
            return;
        }

        double travelPx = TravelPixels;
        double travelVel = -velY / travelPx;
        if (!_grabStartLocked)
        {
            bool pushedEnough = offsetY >= travelPx * 0.48;
            bool flickDown = IsFullMotion
                             && offsetY >= 14.0
                             && (velY >= 320.0 || (_physics.ShackleTravel + (Math.Clamp(travelVel, -12.0, 12.0) * 0.10)) <= 0.42);
            bool commit = pushedEnough || flickDown;
            EndDragMotion(commit: commit, targetLocked: true, travelVel: travelVel);
        }
        else
        {
            bool pulledEnough = -offsetY >= travelPx * 0.44;
            bool flickUp = IsFullMotion && offsetY <= -14.0 && velY <= -340.0;
            bool commit = pulledEnough || flickUp;
            EndDragMotion(commit: commit, targetLocked: false, travelVel: commit ? Math.Max(travelVel, 6.0) : travelVel);
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_drag.IsTracking && e.PointerId == _drag.ActivePointerId)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        }
        CancelInteraction(resetMotion: true);
    }

    private void HandlePointerEnter(PointerEvent e)
    {
        if (e.PointerType != PointerType.Touch && IsEffectivelyEnabled)
        {
            var (nx, ny) = NormalizePointer(e.Position);
            _physics.SetHoverTarget(true, nx, ny, entered: true, IsFullMotion);
            KickOrRepaint();
        }
    }

    private void HandlePointerLeave(PointerEvent _)
    {
        _physics.SetHoverTarget(false, 0.5, 0.5, entered: false, IsFullMotion);
        KickOrRepaint();
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || !IsEffectivelyEnabled)
        {
            return;
        }

        switch (e.PhysicalKey)
        {
            case PhysicalKey.Space:
                e.PreventDefault();
                if (IsReadOnly)
                {
                    PlayRattle();
                    return;
                }
                if (!_spaceHeld)
                {
                    _spaceHeld = true;
                    SetDataFlag("data-pressed", true);
                    _physics.SetPressTarget(1.0, IsFullMotion);
                    KickOrRepaint();
                }
                break;

            case PhysicalKey.Enter:
            case PhysicalKey.NumpadEnter:
                e.PreventDefault();
                Toggle();
                break;

            case PhysicalKey.ArrowDown:
                e.PreventDefault();
                Lock();
                break;

            case PhysicalKey.ArrowUp:
                e.PreventDefault();
                Unlock();
                break;
        }
    }

    private void HandleKeyUp(KeyEvent e)
    {
        if (_spaceHeld && e.PhysicalKey == PhysicalKey.Space)
        {
            _spaceHeld = false;
            SetDataFlag("data-pressed", false);
            _physics.SetPressTarget(0.0, IsFullMotion);
            e.PreventDefault();
            Toggle();
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _focusVisible = !_pointerDownFocus && e.Origin != FocusOrigin.Pointer;
        if (!IsFullMotion)
        {
            _physics.SyncFocusInstant(_focusVisible);
            InvalidateSurface();
            return;
        }
        Kick();
    }

    private void HandleBlur(FocusEvent _)
    {
        if (_spaceHeld)
        {
            _spaceHeld = false;
            SetDataFlag("data-pressed", false);
            _physics.SetPressTarget(0.0, IsFullMotion);
        }
        _focusVisible = false;
        if (!IsFullMotion)
        {
            _physics.SyncFocusInstant(false);
            InvalidateSurface();
            return;
        }
        Kick();
    }

    private void CancelInteraction(bool resetMotion)
    {
        bool wasDragging = _drag.IsDragging;
        _drag.Cancel();
        bool wasCommitted = _grabCommitted;
        bool wasReadOnly = _readOnlyPress;
        _grabCommitted = false;
        _readOnlyPress = false;
        _spaceHeld = false;
        SetDataFlag("data-dragging", false);
        SetDataFlag("data-pressed", false);
        _surfaceRef.Current?.SetStyleOverride("cursor", null);
        _physics.SetPressTarget(0.0, IsFullMotion);
        if (resetMotion && wasDragging && !wasCommitted && !wasReadOnly)
        {
            EndDragMotion(commit: false, targetLocked: CurrentLocked, travelVel: 0);
        }
    }

    private (double Nx, double Ny) NormalizePointer(Point clientPosition)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return (0.5, 0.5);
        }
        var rect = el.GetBoundingClientRect();
        double w = Math.Max(1.0, rect.Width);
        double h = Math.Max(1.0, rect.Height);
        return (Math.Clamp((clientPosition.X - rect.X) / w, 0.0, 1.0),
                Math.Clamp((clientPosition.Y - rect.Y) / h, 0.0, 1.0));
    }

    private void SyncElementAttributes()
    {
        if (_surfaceRef.Current is not { } el)
        {
            return;
        }
        bool locked = CurrentLocked;
        el.SetAttributeOverride("aria-checked", locked ? "true" : "false");
        el.SetAttributeOverride("data-state", locked ? "locked" : "unlocked");
    }

    private void SetDataFlag(string name, bool on)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return;
        }
        el.SetAttributeOverride(name, on ? "true" : null);
    }

    private void KickOrRepaint()
    {
        if (IsFullMotion)
        {
            Kick();
        }
        else
        {
            InvalidateSurface();
        }
    }

    private void Kick()
    {
        if (!IsFullMotion)
        {
            return;
        }
        InvalidateSurface();
        if (_timer is null)
        {
            ScheduleNextTick();
        }
    }

    private void ScheduleNextTick()
    {
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!_hasLastTickTime)
        {
            _lastTickTime = clock.Now;
            _hasLastTickTime = true;
        }
        _timer?.Dispose();
        _timer = clock.Schedule(s_frameInterval, OnTick);
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            _hasLastTickTime = false;
            return;
        }

        if (DemoViewport.Enabled && !_drag.IsTracking && _physics.IsSettledForIdle(CurrentLocked, _focusVisible) &&
            (_viewport ??= new(_surfaceRef, Kick)).WaitIfHidden(Root))
        {
            _hasLastTickTime = false;
            return;
        }

        double dtSeconds = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 0.0001)
                {
                    dtSeconds = elapsed;
                }
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        var outcome = _physics.StepFrame(dtSeconds, CurrentLocked, IsFullMotion, _focusVisible, IsMounted);
        if (outcome.SnappedLocked is { } snapped)
        {
            OnSnapped?.Invoke(snapped);
        }
        if (outcome.NeedsPaint)
        {
            InvalidateSurface();
        }
        if (outcome.KeepRunning && IsFullMotion)
        {
            ScheduleNextTick();
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void InvalidateSurface()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }
}
