using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Where an <see cref="ArmingSwitch"/> is in its lift, arm, hold, and run ritual.</summary>
public enum ArmingSwitchStatus
{
    /// <summary>The safety cover is down and the switch is safe.</summary>
    Safe,

    /// <summary>The cover is lifted; the switch is still safe.</summary>
    Open,

    /// <summary>The switch is thrown up and the lamp is lit: holding the lamp runs the action.</summary>
    Armed,

    /// <summary>The hold completed and <see cref="ArmingSwitch.ConfirmAction"/> is running.</summary>
    Running,

    /// <summary>The action succeeded. The lamp stays green until the cover is lifted again.</summary>
    Done,

    /// <summary>The action failed. The switch stays armed, so holding the lamp again retries.</summary>
    Failed,
}

/// <summary>Event arguments for <see cref="ArmingSwitch.StatusChanged"/>.</summary>
public sealed class ArmingSwitchStatusChangedEventArgs : EventArgs
{
    public ArmingSwitchStatusChangedEventArgs(ArmingSwitchStatus oldStatus, ArmingSwitchStatus newStatus, Exception? error)
    {
        OldStatus = oldStatus;
        NewStatus = newStatus;
        Error = error;
    }

    public ArmingSwitchStatus OldStatus { get; }
    public ArmingSwitchStatus NewStatus { get; }
    public Exception? Error { get; }
}

/// <summary>
/// Aircraft-style guarded confirmation switch (Arc Arming switch, design reference):
/// a brushed aluminium plate projected in 3D perspective carries a chrome bat toggle under a translucent hinged
/// 3D safety cover and an illuminated jewel lamp with a radial hold ring. Lift or drag the cover, snap the bat
/// toggle up until the over-centre spring throws it and the lamp flickers on, then press and hold the lamp to run
/// <see cref="ConfirmAction"/> (or <see cref="OnConfirm"/>). Success lights the lamp green, sweeps a glint across
/// the plate, and drops the cover back to safe when <see cref="IsAutoSafeEnabled"/> is true.
/// Zero DOM rebuilds occur during animation, hover lean, drag, hold, running, or status swaps.
/// </summary>
public sealed partial class ArmingSwitch : Component
{
    internal const string CoverFirstText = "Lift the cover first.";
    internal const string ArmFirstText = "Arm the switch first.";
    internal const string LockedText = "The switch is locked.";
    internal const string LiftCoverName = "Lift the safety cover";
    internal const string CloseCoverName = "Close the safety cover";

    private const double DragSlop = 4.0;
    private static readonly TimeSpan s_activeStep = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_ambientStep = TimeSpan.FromMilliseconds(33);
    private static readonly TimeSpan s_autoSafeDelay = TimeSpan.FromMilliseconds(1150);
    private static readonly TimeSpan s_refusalDelay = TimeSpan.FromMilliseconds(1900);

    private enum LayoutBand { Wide, Narrow, Tight }

    // Element refs (all live updates happen imperatively with zero DOM rebuilds)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _gridRef = new();
    private readonly Ref<Element> _headerRef = new();
    private readonly Ref<Element> _titleRef = new();
    private readonly Ref<Element> _stageWrapRef = new();
    private readonly Ref<Element> _stageSurfaceRef = new();
    private readonly Ref<Element> _chipSurfaceRef = new();
    private readonly Ref<Element> _footerRef = new();
    private readonly Ref<Element> _hintSurfaceRef = new();
    private readonly Ref<Element> _coverHitRef = new();
    private readonly Ref<Element> _switchHitRef = new();
    private readonly Ref<Element> _lampHitRef = new();

    // 3D camera, physics engine, and renderers
    private readonly ArmingSwitchView _view = new();
    private readonly ArmingSwitchMotion _motion = new();
    private readonly ArmingSwitchRenderer _renderer = new();
    private readonly ArmingSwitchChipRenderer _chip = new();
    private readonly ArmingSwitchHintRenderer _hint = new();

    // Ritual state machine
    private ArmingSwitchStatus _status = ArmingSwitchStatus.Safe;
    private bool _coverOpen;
    private bool _armed;
    private bool _running;
    private ArmingSwitchStatus? _result;
    private Exception? _lastError;
    private int _runVersion;
    private string? _refusal;
    private readonly List<string> _announcements = new();

    // Timers (driven by Root.Clock so ManualUIClock tests are 100% deterministic)
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _frameScheduledInterval;
    private Action? _onFrameTickDelegate;
    private IDisposable? _autoSafeTimer;
    private IDisposable? _refusalTimer;
    private bool _themeSubscribed;

    // Stage geometry & hit placement
    private double _plateWidth = 442.0;
    private Point _plateOffset;
    private Size _stageSize = new(465f, 340f);
    private Rect _coverRect;
    private Rect _switchRect;
    private Rect _lampRect;
    private LayoutBand _layoutBand = LayoutBand.Wide;

    // Pointer drag & keyboard state
    private ArmingSwitchPart? _dragPart;
    private long _dragPointerId = -1;
    private Point _pressPoint;
    private bool _dragMoved;
    private double _grabOffset;
    private double _lastAngle;
    private double _lastTimeSec;
    private double _velocity;
    private bool _coverPointerOver;
    private bool _coverFocused;
    private PhysicalKey? _holdKey;
    private bool _hasInitialized;

    // --- Public Properties (1:1 TKCode.Arc + backwards-compatible AwA.Arc.Special API) ---

    private TimeSpan _holdDuration = TimeSpan.FromMilliseconds(1200);

    public string Title { get; set; } = "Release to production";
    public string Description { get; set; } = string.Empty;
    public string ArmLabel { get; set; } = "Arm";
    public string SafeLabel { get; set; } = "Safe";
    public string HoldLabel { get; set; } = "Hold to release";
    public string ReadyLabel { get; set; } = "Ready";

    public string SafeStatusText { get; set; } = "Safe";
    public string OpenStatusText { get; set; } = "Cover up";
    public string ArmedStatusText { get; set; } = "Armed";
    public string RunningStatusText { get; set; } = "Running";
    public string DoneStatusText { get; set; } = "Done";
    public string FailedStatusText { get; set; } = "Failed";

    public string SafeHint { get; set; } = "Lift the cover to start.";
    public string OpenHint { get; set; } = "Flip the switch up to arm it.";
    public string ArmedHint { get; set; } = "Press and hold the lamp to run it.";
    public string RunningHint { get; set; } = "Running the action.";
    public string DoneHint { get; set; } = "Finished. Lift the cover to run it again.";
    public string FailedHint { get; set; } = "It did not go through. Hold the lamp to try again.";

    /// <summary>How long the lamp must be held (0.3 to 6 seconds, 1.2 s by default).</summary>
    public TimeSpan HoldDuration
    {
        get => _holdDuration;
        set => _holdDuration = CoerceHoldDuration(value);
    }

    /// <summary>Backwards-compatible millisecond alias for <see cref="HoldDuration"/>.</summary>
    public int HoldDurationMs
    {
        get => (int)Math.Round(_holdDuration.TotalMilliseconds);
        set => _holdDuration = CoerceHoldDuration(TimeSpan.FromMilliseconds(value));
    }

    private static TimeSpan CoerceHoldDuration(TimeSpan value)
    {
        double ms = value.TotalMilliseconds;
        return double.IsNaN(ms)
            ? TimeSpan.FromMilliseconds(1200)
            : TimeSpan.FromMilliseconds(Math.Clamp(ms, 300.0, 6000.0));
    }

    /// <summary>Async action run when the hold completes. True = Done; false or exception = Failed; null succeeds at once.</summary>
    public Func<Task<bool>>? ConfirmAction { get; set; }

    /// <summary>Backwards-compatible synchronous confirmation callback used when <see cref="ConfirmAction"/> is null.</summary>
    public Func<bool>? OnConfirm { get; set; }

    /// <summary>After success, drops the cover after 1.15 s, throwing the switch back to safe.</summary>
    public bool IsAutoSafeEnabled { get; set; } = true;

    /// <summary>Locks cover, switch, and lamp while keeping them focusable: attempts rattle the cover and refuse.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Optional color for the hold ring; null uses the theme's accent.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional color for the translucent 3D cover and its shadow; null derives from the theme's accent.</summary>
    public Color? CoverColor { get; set; }

    /// <summary>Optional motion level override; null follows <see cref="ArcThemeManager"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    public Action<ArmingSwitchStatus>? OnStatusChanged { get; set; }
    public Action<ArmingSwitchStatusChangedEventArgs>? StatusChanged { get; set; }
    public Action<bool>? OnCoverOpenChanged { get; set; }
    public Action<bool>? OnArmedChanged { get; set; }
    public Action? OnConfirmed { get; set; }
    public Action<ArmingSwitch>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Read-only runtime state & test inspection ---

    public ArmingSwitchStatus Status => _status;
    public bool IsCoverOpen => _coverOpen;
    public bool IsArmed => _armed;
    public bool IsRunning => _running;
    public string CurrentHint => _refusal ?? HintFor(_status);
    public Exception? LastError => _lastError;
    public IReadOnlyList<string> Announcements => _announcements;

    internal double CoverAngle => _motion.CoverAngle;
    internal double BatAngle => _motion.BatAngle;
    internal double HoldProgress => _motion.HoldProgress;
    internal bool IsHolding => _motion.IsHolding;
    internal double LampLevel => _motion.LampLevel;
    internal (double X, double Y) Tilt => (_motion.TiltX, _motion.TiltY);
    internal double PlateWidth => _plateWidth;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool FullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;
    private bool AnyMotion => EffectiveMotionLevel != ArcMotionLevel.Off;

    // --- Public Imperative API ---

    /// <summary>Lifts the safety cover. Ignored while locked or running.</summary>
    public void OpenCover() => SetCover(true);

    /// <summary>Closes the safety cover, which also pushes an armed switch back to safe. Ignored while running.</summary>
    public void CloseCover() => SetCover(false);

    /// <summary>Throws the switch up to armed. Ignored while the cover is closed, locked, or running.</summary>
    public void Arm() => SetArmed(true);

    /// <summary>Makes everything safe (as Escape does): cancels any hold, closes cover, and returns switch to safe.</summary>
    public void MakeSafe()
    {
        if (_running) return;
        _motion.CancelHold();
        _holdKey = null;
        SetCover(false);
    }

    /// <summary>Deterministic frame stepper for tests and screenshot captures.</summary>
    internal void AdvanceFrames(double ms, double frameMs = 1000.0 / 60.0)
    {
        while (ms > 1e-6)
        {
            double step = Math.Min(frameMs, ms);
            StepAll(step / 1000.0);
            ms -= step;
        }
        InvalidateAllSurfaces();
    }

    // --- Lifecycle ---

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += OnThemeChanged;
        }
        _chip.SetTexts(SafeStatusText, OpenStatusText, ArmedStatusText, RunningStatusText, DoneStatusText, FailedStatusText);
        _chip.SetStatus(_status, animate: false, EffectiveMotionLevel);
        _hint.SetHint(CurrentHint, isRefusal: _refusal is not null, animate: false, EffectiveMotionLevel);
        if (!_hasInitialized)
        {
            _hasInitialized = true;
            _motion.SnapToState(_coverOpen, _armed, _status);
            _motion.OnShown();
        }
        UpdateViewAndHits(force: true);
        SyncAttributes();
        SyncResponsiveLayout();
        OnReady?.Invoke(this);
        Kick(active: true);
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= OnThemeChanged;
        }
        StopAllTimers();
        _motion.CancelHold();
        _dragPart = null;
        _dragPointerId = -1;
        _holdKey = null;
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        InvalidateAllSurfaces();
        Kick(active: false);
    }

    // --- State Machine (1:1 TKCode.Arc ritual) ---

    internal bool SetCover(bool open, bool fromDrag = false)
    {
        if (_running || open == _coverOpen)
        {
            return false;
        }
        if (open && IsLocked)
        {
            Refuse(LockedText, rattle: true);
            return false;
        }
        if (open && _result == ArmingSwitchStatus.Done)
        {
            _result = null;
        }
        StopAutoSafe();
        _coverOpen = open;
        OnCoverOpenChanged?.Invoke(open);
        if (!open && _armed)
        {
            _motion.CancelHold();
            _holdKey = null;
            SetArmedCore(false);
        }
        _motion.OnCoverChanged(open, fromDrag, FullMotion, AnyMotion);
        RefreshStatus();
        UpdateViewAndHits(force: false);
        SyncAttributes();
        Kick(active: true);
        return true;
    }

    internal bool SetArmed(bool armed, bool fromUser = false)
    {
        if (_running || armed == _armed)
        {
            return false;
        }
        if (IsLocked)
        {
            Refuse(LockedText, rattle: true);
            return false;
        }
        if (armed && !_coverOpen)
        {
            if (fromUser)
            {
                _motion.Knock(FullMotion);
                Refuse(CoverFirstText, rattle: false);
                Kick(active: true);
            }
            return false;
        }
        SetArmedCore(armed);
        RefreshStatus();
        SyncAttributes();
        Kick(active: true);
        return true;
    }

    private void SetArmedCore(bool armed)
    {
        if (!armed)
        {
            _motion.CancelHold();
            _holdKey = null;
            if (_result == ArmingSwitchStatus.Failed)
            {
                _result = null;
            }
        }
        _armed = armed;
        _motion.OnArmedChanged(armed, FullMotion);
        OnArmedChanged?.Invoke(armed);
    }

    internal bool CanHold(bool refuse)
    {
        if (_running) return false;
        if (IsLocked)
        {
            if (refuse) Refuse(LockedText, rattle: true);
            return false;
        }
        if (!_armed)
        {
            if (refuse) Refuse(_coverOpen ? ArmFirstText : CoverFirstText, rattle: false);
            return false;
        }
        return true;
    }

    internal void CompleteHold()
    {
        if (_running || !_armed) return;
        OnConfirmed?.Invoke();
        _result = null;
        _lastError = null;
        int version = ++_runVersion;
        _motion.OnHoldCompleted(FullMotion);

        var asyncAction = ConfirmAction;
        if (asyncAction is null)
        {
            var syncAction = OnConfirm;
            if (syncAction is null)
            {
                FinishRun(version, success: true, error: null);
                return;
            }
            try
            {
                bool ok = syncAction();
                FinishRun(version, ok, error: null);
            }
            catch (Exception ex)
            {
                FinishRun(version, success: false, error: ex);
            }
            return;
        }

        Task<bool>? task = null;
        Exception? thrown = null;
        try
        {
            task = asyncAction();
        }
        catch (Exception ex)
        {
            thrown = ex;
        }
        if (thrown is not null || task is null)
        {
            FinishRun(version, success: false, error: thrown);
            return;
        }
        if (task.IsCompleted)
        {
            FinishFromTask(version, task);
            return;
        }
        _running = true;
        RefreshStatus();
        SyncAttributes();
        Kick(active: true);
        AwaitConfirmTask(version, task);
    }

    private async void AwaitConfirmTask(int version, Task<bool> task)
    {
        try
        {
            await task;
        }
        catch
        {
            // Handled via task.Exception below.
        }
        if (!IsMounted) return;
        FinishFromTask(version, task);
    }

    private void FinishFromTask(int version, Task<bool> task)
    {
        if (task.IsCompletedSuccessfully)
        {
            FinishRun(version, task.Result, error: null);
        }
        else
        {
            FinishRun(version, success: false, error: task.Exception?.InnerException ?? task.Exception);
        }
    }

    private void FinishRun(int version, bool success, Exception? error)
    {
        if (version != _runVersion) return;
        _running = false;
        _lastError = error;
        _result = success ? ArmingSwitchStatus.Done : ArmingSwitchStatus.Failed;
        _motion.OnResult(success, FullMotion);
        RefreshStatus();
        SyncAttributes();
        Kick(active: true);

        if (success && IsAutoSafeEnabled && Root?.Clock is { } clock)
        {
            StopAutoSafe();
            _autoSafeTimer = clock.Schedule(s_autoSafeDelay, () =>
            {
                _autoSafeTimer = null;
                if (IsMounted && version == _runVersion && _status == ArmingSwitchStatus.Done && _coverOpen)
                {
                    SetCover(false);
                }
            });
        }
    }

    private ArmingSwitchStatus ComputeStatus()
    {
        if (_running) return ArmingSwitchStatus.Running;
        if (_result == ArmingSwitchStatus.Done) return ArmingSwitchStatus.Done;
        if (_result == ArmingSwitchStatus.Failed && _armed) return ArmingSwitchStatus.Failed;
        if (_armed) return ArmingSwitchStatus.Armed;
        return _coverOpen ? ArmingSwitchStatus.Open : ArmingSwitchStatus.Safe;
    }

    private void RefreshStatus()
    {
        var old = _status;
        var next = ComputeStatus();
        if (old == next) return;

        ClearRefusal();
        _status = next;
        _motion.OnStatusChanged(old, next, AnyMotion);
        _chip.SetStatus(next, animate: true, EffectiveMotionLevel);
        _hint.SetHint(CurrentHint, isRefusal: false, animate: true, EffectiveMotionLevel);
        Announce(StatusText(next) + ". " + HintFor(next));
        OnStatusChanged?.Invoke(next);
        StatusChanged?.Invoke(new ArmingSwitchStatusChangedEventArgs(old, next, next == ArmingSwitchStatus.Failed ? _lastError : null));
        InvalidateAllSurfaces();
    }

    internal void Refuse(string text, bool rattle)
    {
        if (rattle)
        {
            _motion.Rattle(_coverOpen, FullMotion);
        }
        _refusal = text;
        _hint.SetHint(text, isRefusal: true, animate: true, EffectiveMotionLevel);
        Announce(text);
        SyncAttributes();
        InvalidateAllSurfaces();

        _refusalTimer?.Dispose();
        _refusalTimer = Root?.Clock?.Schedule(s_refusalDelay, () =>
        {
            _refusalTimer = null;
            if (!IsMounted) return;
            ClearRefusal();
            _hint.SetHint(CurrentHint, isRefusal: false, animate: true, EffectiveMotionLevel);
            SyncAttributes();
            InvalidateAllSurfaces();
            Kick(active: true);
        });
        Kick(active: true);
    }

    private void ClearRefusal()
    {
        _refusal = null;
        _refusalTimer?.Dispose();
        _refusalTimer = null;
    }

    private void Announce(string message)
    {
        _announcements.Add(message);
        if (_announcements.Count > 32)
        {
            _announcements.RemoveAt(0);
        }
    }

    private string StatusText(ArmingSwitchStatus s) => s switch
    {
        ArmingSwitchStatus.Open => OpenStatusText,
        ArmingSwitchStatus.Armed => ArmedStatusText,
        ArmingSwitchStatus.Running => RunningStatusText,
        ArmingSwitchStatus.Done => DoneStatusText,
        ArmingSwitchStatus.Failed => FailedStatusText,
        _ => SafeStatusText,
    };

    private string HintFor(ArmingSwitchStatus s) => s switch
    {
        ArmingSwitchStatus.Open => OpenHint,
        ArmingSwitchStatus.Armed => ArmedHint,
        ArmingSwitchStatus.Running => RunningHint,
        ArmingSwitchStatus.Done => DoneHint,
        ArmingSwitchStatus.Failed => FailedHint,
        _ => SafeHint,
    };

    private string NameOf(ArmingSwitchPart part) => part switch
    {
        ArmingSwitchPart.Cover => _coverOpen ? CloseCoverName : LiftCoverName,
        ArmingSwitchPart.Switch => ArmLabel + " switch",
        _ => HoldLabel,
    };

    // --- Frame Loop (Zero DOM Rebuilds) ---

    private void Kick(bool active)
    {
        if (!IsMounted) return;
        if (!AnyMotion && !_motion.IsHolding)
        {
            _motion.SettleNow(_coverOpen, _armed);
            UpdateViewAndHits(force: false);
            InvalidateAllSurfaces();
            if (!_chip.IsAnimating && !_hint.IsAnimating)
            {
                StopFrameTimer();
                return;
            }
        }
        ScheduleFrame(active ? s_activeStep : s_ambientStep);
    }

    private void ResumeAmbient() => Kick(active: false);

    private void ScheduleFrame(TimeSpan interval)
    {
        if (!IsMounted || Root?.Clock is not { } clock) return;
        if (_frameTimer is not null)
        {
            if (interval < _frameScheduledInterval)
            {
                _frameTimer.Dispose();
                _frameTimer = null;
            }
            else
            {
                return;
            }
        }
        _frameScheduledInterval = interval;
        _onFrameTickDelegate ??= OnFrameTick;
        _frameTimer = clock.Schedule(interval, _onFrameTickDelegate);
    }

    private void StopFrameTimer()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _frameScheduledInterval = default;
    }

    private void StopAutoSafe()
    {
        _autoSafeTimer?.Dispose();
        _autoSafeTimer = null;
    }

    private void StopAllTimers()
    {
        StopFrameTimer();
        StopAutoSafe();
        _refusalTimer?.Dispose();
        _refusalTimer = null;
    }

    private void OnFrameTick()
    {
        double dt = _frameScheduledInterval.TotalSeconds;
        _frameTimer = null;
        _frameScheduledInterval = default;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && dt == s_ambientStep.TotalSeconds && !_motion.IsHolding && _dragPart is null &&
            (_viewport ??= new(_rootRef, ResumeAmbient)).WaitIfHidden(Root))
            return;

        bool wasChipAnimating = _chip.IsAnimating;
        bool wasHintAnimating = _hint.IsAnimating;
        var (stageMoving, chipMoving, hintMoving) = StepAllParts(dt > 0.001 ? dt : 1.0 / 60.0);
        bool active = stageMoving || chipMoving || hintMoving;

        (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (chipMoving || wasChipAnimating)
        {
            (_chipSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (hintMoving || wasHintAnimating)
        {
            (_hintSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (active || _motion.IsHolding || _chip.IsAnimating || _hint.IsAnimating)
        {
            ScheduleFrame(s_activeStep);
        }
        else if (FullMotion)
        {
            // Idle ambient drift, ready LED heartbeat, and lamp breath at ~30 fps.
            ScheduleFrame(s_ambientStep);
        }
    }

    private bool StepAll(double dt)
    {
        var (stageMoving, chipMoving, hintMoving) = StepAllParts(dt);
        return stageMoving || chipMoving || hintMoving;
    }

    private (bool StageMoving, bool ChipMoving, bool HintMoving) StepAllParts(double dt)
    {
        var level = EffectiveMotionLevel;
        bool stageMoving = _motion.StepFrame(
            dt,
            _status,
            _coverOpen,
            IsLocked,
            _coverPointerOver || _coverFocused,
            _holdDuration.TotalSeconds,
            level,
            CompleteHold);
        bool chipMoving = _chip.Step(dt, level);
        bool hintMoving = _hint.Step(dt, level);

        UpdateViewAndHits(force: false);
        return (stageMoving, chipMoving, hintMoving);
    }

    private void InvalidateAllSurfaces()
    {
        (_stageSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chipSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_hintSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // --- 3D View & Hit Overlay Placement ---

    private void UpdateViewAndHits(bool force)
    {
        double w = _plateWidth;
        if (w <= 1.0) return;

        _plateOffset = new Point(
            (float)((_stageSize.Width - w) * 0.5),
            (float)(w * ArmingSwitchView.TopRoom));
        _view.Update(w, _plateOffset, _motion.EffectiveTiltX, _motion.EffectiveTiltY(FullMotion));

        var cover = _view.ProjectCoverHitRect(_motion.CoverAngle);
        var sw = _view.ProjectPlateRect(0.225, 0.17, 0.19, 0.34);
        var lamp = _view.ProjectPlateRect(0.58, 0.15, 0.30, 0.30);

        float radius = (float)(0.03 * w);
        ApplyHitRect(_coverHitRef.Current, cover, ref _coverRect, radius, force);
        ApplyHitRect(_switchHitRef.Current, sw, ref _switchRect, radius, force);
        ApplyHitRect(_lampHitRef.Current, lamp, ref _lampRect, lamp.Width * 0.5f, force);
    }

    private static void ApplyHitRect(Element? el, Rect next, ref Rect cached, float radius, bool force)
    {
        if (el is null) return;
        if (!force
            && MathF.Abs(next.X - cached.X) <= 0.5f
            && MathF.Abs(next.Y - cached.Y) <= 0.5f
            && MathF.Abs(next.Width - cached.Width) <= 0.5f
            && MathF.Abs(next.Height - cached.Height) <= 0.5f)
        {
            return;
        }
        cached = next;
        el.SetStyleOverride("left", Px(next.X));
        el.SetStyleOverride("top", Px(next.Y));
        el.SetStyleOverride("width", Px(MathF.Max(24f, next.Width)));
        el.SetStyleOverride("height", Px(MathF.Max(24f, next.Height)));
        el.SetStyleOverride("border-radius", Px(radius));
    }

    private void SyncAttributes()
    {
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-status", _status.ToString().ToLowerInvariant());
            root.SetAttributeOverride("data-cover-open", _coverOpen ? "true" : "false");
            root.SetAttributeOverride("data-armed", _armed ? "true" : "false");
            root.SetAttributeOverride("data-locked", IsLocked ? "true" : "false");
            root.SetAttributeOverride("data-hint", CurrentHint);
            root.SetAttributeOverride("aria-label", Title);
        }
        if (_coverHitRef.Current is { } cover)
        {
            cover.SetAttributeOverride("aria-label", NameOf(ArmingSwitchPart.Cover));
            cover.SetAttributeOverride("aria-expanded", _coverOpen ? "true" : "false");
            cover.SetAttributeOverride("aria-description", CurrentHint);
            cover.SetStyleOverride("z-index", _coverOpen ? "1" : "3");
        }
        if (_switchHitRef.Current is { } sw)
        {
            sw.SetAttributeOverride("aria-label", NameOf(ArmingSwitchPart.Switch));
            sw.SetAttributeOverride("aria-checked", _armed ? "true" : "false");
            sw.SetAttributeOverride("aria-description", CurrentHint);
            // Under a closed cover the cover overlay sits above (z-index 3 > 1) so pointer hits cover;
            // once open, the switch rises above (z-index 2 > 1) while Tab order stays cover -> switch -> lamp.
            sw.SetStyleOverride("z-index", _coverOpen ? "2" : "1");
        }
        if (_lampHitRef.Current is { } lamp)
        {
            lamp.SetAttributeOverride("aria-label", NameOf(ArmingSwitchPart.Lamp));
            lamp.SetAttributeOverride("aria-description", CurrentHint);
        }
    }

    private void OnStageContentBoxChanged(Rect box, float _)
    {
        if (box.Width <= 1f || box.Height <= 1f) return;
        _stageSize = new Size(box.Width, box.Height);
        _plateWidth = ArmingSwitchView.PlateWidthFor(box.Width);
        UpdateViewAndHits(force: true);
        SyncResponsiveLayout();
        InvalidateAllSurfaces();
    }

    private void SyncResponsiveLayout()
    {
        if (_rootRef.Current is not { } root) return;
        float rootWidth = root.GetBoundingClientRect().Width;
        if (rootWidth <= 1f) return;

        LayoutBand next = rootWidth >= ArmingSwitchPalette.WideFromWidth
            ? LayoutBand.Wide
            : rootWidth < ArmingSwitchPalette.TightBelowWidth
                ? LayoutBand.Tight
                : LayoutBand.Narrow;

        if (next == _layoutBand) return;
        _layoutBand = next;
        ApplyLayoutBand(next);
    }

    private void ApplyLayoutBand(LayoutBand band)
    {
        bool wide = band == LayoutBand.Wide;
        bool tight = band == LayoutBand.Tight;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-layout", wide ? "wide" : tight ? "tight" : "narrow");
            root.SetStyleOverride("background-color", wide ? "var(--arc-surface)" : "transparent");
            root.SetStyleOverride("border-width", wide ? "1px" : "0px");
            root.SetStyleOverride("border-radius", wide ? "24px" : "0px");
            root.SetStyleOverride("padding", wide ? "24px" : tight ? "16px" : "20px");
        }
        if (_gridRef.Current is { } grid)
        {
            grid.SetStyleOverride("grid-template-columns", wide ? "minmax(0, 1fr) minmax(0, 1.55fr)" : "minmax(0, 1fr)");
            grid.SetStyleOverride("column-gap", wide ? "24px" : "0px");
            grid.SetStyleOverride("row-gap", tight ? "12px" : "16px");
        }
        if (_headerRef.Current is { } header)
        {
            header.SetStyleOverride("grid-column", "1");
            header.SetStyleOverride("grid-row", "1");
            header.SetStyleOverride("align-self", wide ? "end" : "stretch");
            header.SetStyleOverride("flex-direction", wide ? "column" : "row");
            header.SetStyleOverride("justify-content", wide ? "flex-start" : "space-between");
            header.SetStyleOverride("align-items", wide ? "flex-start" : "center");
            header.SetStyleOverride("gap", wide ? "16px" : "8px 16px");
        }
        if (_titleRef.Current is { } title)
        {
            title.SetStyleOverride("font-size", wide ? "20px" : "15px");
            title.SetStyleOverride("line-height", wide ? "22px" : "21px");
            title.SetStyleOverride("font-weight", wide ? "500" : "400");
            title.SetStyleOverride("letter-spacing", wide ? "-0.6px" : "-0.15px");
        }
        if (_stageWrapRef.Current is { } stage)
        {
            stage.SetStyleOverride("grid-column", wide ? "2" : "1");
            stage.SetStyleOverride("grid-row", wide ? "1 / span 2" : "2");
        }
        if (_footerRef.Current is { } footer)
        {
            footer.SetStyleOverride("grid-column", "1");
            footer.SetStyleOverride("grid-row", wide ? "2" : "3");
            footer.SetStyleOverride("align-self", "start");
            footer.SetStyleOverride("border-top-width", wide ? "0px" : "1px");
            footer.SetStyleOverride("padding-top", wide ? "0px" : "16px");
        }
    }

    // --- Pointer & Keyboard Interaction ---

    private Point ToStagePoint(PointerEvent e)
    {
        if (_stageWrapRef.Current is { } stage)
        {
            var r = stage.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private Point ToPlatePoint(Point stagePt)
        => new((float)((stagePt.X - _plateOffset.X) / _plateWidth), (float)((stagePt.Y - _plateOffset.Y) / _plateWidth));

    private void OnStagePointerMove(PointerEvent e)
    {
        var p = ToStagePoint(e);
        if (e.PointerType != PointerType.Touch || _dragPart is not null)
        {
            _motion.LeanTowards(p, _stageSize);
            Kick(active: true);
        }
        if (_dragPart is { } part && e.PointerId == _dragPointerId)
        {
            if (!_dragMoved && (Math.Abs(p.Y - _pressPoint.Y) > DragSlop || Math.Abs(p.X - _pressPoint.X) > DragSlop))
            {
                _dragMoved = true;
            }
            if (_dragMoved)
            {
                DragTo(part, p, e.Timestamp.TotalSeconds);
            }
            e.StopPropagation();
        }
    }

    private void OnStagePointerLeave(PointerEvent _)
    {
        if (_dragPart is null)
        {
            _motion.ResetLeanGoal();
            Kick(active: true);
        }
    }

    private void OnHitPointerDown(ArmingSwitchPart part, PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        var p = ToStagePoint(e);
        _pressPoint = p;
        _dragMoved = false;
        _velocity = 0.0;
        _lastTimeSec = e.Timestamp.TotalSeconds;

        switch (part)
        {
            case ArmingSwitchPart.Lamp:
                if (CanHold(refuse: true))
                {
                    _motion.StartHold();
                    _dragPart = ArmingSwitchPart.Lamp;
                    _dragPointerId = e.PointerId;
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                    Kick(active: true);
                }
                return;

            case ArmingSwitchPart.Cover:
                if (_running) return;
                if (IsLocked)
                {
                    Refuse(LockedText, rattle: true);
                    return;
                }
                _grabOffset = 0.0;
                _lastAngle = _motion.CoverAngle;
                break;

            case ArmingSwitchPart.Switch:
                if (!_coverOpen)
                {
                    // Pointer pressed while cover closed: route to cover interaction.
                    OnHitPointerDown(ArmingSwitchPart.Cover, e);
                    return;
                }
                if (_running) return;
                if (IsLocked)
                {
                    Refuse(LockedText, rattle: true);
                    return;
                }
                _grabOffset = _motion.BatAngle - ArmingSwitchMotion.BatAngleAt(ToPlatePoint(p));
                _lastAngle = _motion.BatAngle;
                break;
        }

        _dragPart = part;
        _dragPointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
    }

    private void DragTo(ArmingSwitchPart part, Point p, double timeSec)
    {
        if (!FullMotion) return;
        var plate = ToPlatePoint(p);
        if (part == ArmingSwitchPart.Cover)
        {
            double angle = ArmingSwitchMotion.CoverAngleAt(plate);
            _motion.CurrentCoverMode = ArmingSwitchMotion.CoverMode.Drag;
            _motion.CoverDragTarget = angle;
            TrackVelocity(angle, timeSec);
            bool open = angle > ArmingSwitchMotion.Halfway;
            if (open != _coverOpen)
            {
                SetCover(open, fromDrag: true);
                _motion.CurrentCoverMode = ArmingSwitchMotion.CoverMode.Drag;
            }
        }
        else if (part == ArmingSwitchPart.Switch)
        {
            if (!_coverOpen) return;
            double angle = Math.Clamp(ArmingSwitchMotion.BatAngleAt(plate) + _grabOffset, -ArmingSwitchMotion.BatThrow, ArmingSwitchMotion.BatThrow);
            TrackVelocity(angle, timeSec);
            if ((!_armed && angle < 0.0) || (_armed && angle > 0.0))
            {
                ReleaseCapture();
                _dragPart = null;
                _dragPointerId = -1;
                _motion.BatVelocity = (angle - _motion.BatAngle) / 0.016;
                SetArmed(!_armed, fromUser: true);
                _motion.CurrentBatMode = ArmingSwitchMotion.BatMode.Drive;
                Kick(active: true);
                return;
            }
            _motion.CurrentBatMode = ArmingSwitchMotion.BatMode.Drag;
            _motion.BatDragTarget = angle;
        }
        Kick(active: true);
    }

    private void TrackVelocity(double angle, double timeSec)
    {
        double dt = timeSec - _lastTimeSec;
        if (dt > 0.001)
        {
            _velocity = (0.6 * ((angle - _lastAngle) / dt)) + (0.4 * _velocity);
        }
        _lastAngle = angle;
        _lastTimeSec = timeSec;
    }

    private void OnHitPointerUp(ArmingSwitchPart part, PointerEvent e)
    {
        if (e.PointerId != _dragPointerId || _dragPart != part) return;
        e.StopPropagation();
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(part, click: !_dragMoved);
    }

    private void OnHitPointerCancel(ArmingSwitchPart part, PointerEvent e)
    {
        if (e.PointerId != _dragPointerId || _dragPart != part) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(part, click: false);
    }

    private void ReleaseCapture()
    {
        if (_dragPointerId < 0) return;
        _coverHitRef.Current?.ReleasePointerCapture(_dragPointerId);
        _switchHitRef.Current?.ReleasePointerCapture(_dragPointerId);
        _lampHitRef.Current?.ReleasePointerCapture(_dragPointerId);
    }

    private void EndDrag(ArmingSwitchPart part, bool click)
    {
        _dragPart = null;
        _dragPointerId = -1;
        switch (part)
        {
            case ArmingSwitchPart.Lamp:
                _motion.EndHold();
                break;
            case ArmingSwitchPart.Cover:
                if (click)
                {
                    ActivatePart(ArmingSwitchPart.Cover);
                    break;
                }
                double projected = _motion.CoverAngle + (_velocity * 0.12);
                bool open = projected > ArmingSwitchMotion.Halfway;
                _motion.CoverVelocity = _velocity;
                if (open != _coverOpen)
                {
                    SetCover(open, fromDrag: true);
                }
                _motion.CurrentCoverMode = _coverOpen ? ArmingSwitchMotion.CoverMode.Open : ArmingSwitchMotion.CoverMode.Close;
                break;
            case ArmingSwitchPart.Switch:
                if (click)
                {
                    ActivatePart(ArmingSwitchPart.Switch);
                    break;
                }
                _motion.BatVelocity = _velocity;
                _motion.BatGoal = _armed ? -ArmingSwitchMotion.BatThrow : ArmingSwitchMotion.BatThrow;
                _motion.CurrentBatMode = ArmingSwitchMotion.BatMode.Drive;
                break;
        }
        Kick(active: true);
    }

    private void ActivatePart(ArmingSwitchPart part)
    {
        if (part == ArmingSwitchPart.Cover)
        {
            if (_running) return;
            SetCover(!_coverOpen);
        }
        else if (part == ArmingSwitchPart.Switch)
        {
            SetArmed(!_armed, fromUser: true);
        }
    }

    private void OnHitKeyDown(ArmingSwitchPart part, KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (!_running && (_coverOpen || _armed))
            {
                MakeSafe();
                e.PreventDefault();
                e.StopPropagation();
            }
            return;
        }

        bool activate = e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space
            || string.Equals(e.Key, "Enter", StringComparison.Ordinal)
            || string.Equals(e.Key, " ", StringComparison.Ordinal);
        bool isUp = e.PhysicalKey == PhysicalKey.ArrowUp || string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal);
        bool isDown = e.PhysicalKey == PhysicalKey.ArrowDown || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal);

        switch (part)
        {
            case ArmingSwitchPart.Cover:
                if (activate)
                {
                    ActivatePart(ArmingSwitchPart.Cover);
                    e.PreventDefault();
                    e.StopPropagation();
                }
                else if (isUp)
                {
                    OpenCover();
                    e.PreventDefault();
                    e.StopPropagation();
                }
                else if (isDown)
                {
                    CloseCover();
                    e.PreventDefault();
                    e.StopPropagation();
                }
                break;

            case ArmingSwitchPart.Switch:
                if (activate)
                {
                    ActivatePart(ArmingSwitchPart.Switch);
                    e.PreventDefault();
                    e.StopPropagation();
                }
                else if (isUp || isDown)
                {
                    if (isUp != _armed)
                    {
                        SetArmed(isUp, fromUser: true);
                    }
                    e.PreventDefault();
                    e.StopPropagation();
                }
                break;

            case ArmingSwitchPart.Lamp:
                if (activate)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    if (_holdKey is null && !_motion.IsHolding && CanHold(refuse: true))
                    {
                        _holdKey = e.PhysicalKey;
                        _motion.StartHold();
                        Kick(active: true);
                    }
                }
                break;
        }
    }

    private void OnHitKeyUp(ArmingSwitchPart part, KeyEvent e)
    {
        if (part == ArmingSwitchPart.Lamp && _holdKey is { } key && e.PhysicalKey == key)
        {
            _holdKey = null;
            _motion.EndHold();
            Kick(active: true);
            e.StopPropagation();
        }
    }

    // --- Drawing Callbacks ---

    private Size MeasureStage(DrawingSurfaceMeasureContext ctx)
    {
        double availW = float.IsInfinity(ctx.AvailableWidth) || ctx.AvailableWidth <= 1f
            ? ArmingSwitchPalette.PlateMaxWidth / 0.95
            : ctx.AvailableWidth;
        double pw = ArmingSwitchView.PlateWidthFor(availW);
        double h = ArmingSwitchView.StageHeightFor(pw);
        _plateWidth = pw;
        _stageSize = new Size((float)availW, (float)h);
        return _stageSize;
    }

    private void DrawStage(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f) return;

        double pw = ArmingSwitchView.PlateWidthFor(box.Width);
        _plateWidth = pw;
        _stageSize = new Size(box.Width, box.Height);
        _plateOffset = new Point(
            box.X + (float)((box.Width - pw) * 0.5),
            box.Y + (float)(pw * ArmingSwitchView.TopRoom));

        _view.Update(pw, _plateOffset, _motion.EffectiveTiltX, _motion.EffectiveTiltY(FullMotion));

        var themeState = ArcThemeManager.Peek();
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = themeState.Appearance == ArcAppearance.Dark;
        Color accent = AccentColor ?? tokens.Accent;
        Color coverSource = CoverColor ?? tokens.Accent;

        _renderer.Render(
            ctx.DrawingContext,
            ctx.TextEngine,
            _view,
            _motion,
            _status,
            isDark,
            accent,
            coverSource,
            ArmLabel,
            SafeLabel,
            ReadyLabel,
            HoldLabel,
            FullMotion);
    }

    private Size MeasureChip(DrawingSurfaceMeasureContext ctx)
    {
        _chip.SetTexts(SafeStatusText, OpenStatusText, ArmedStatusText, RunningStatusText, DoneStatusText, FailedStatusText);
        return _chip.Measure(ctx.TextEngine);
    }

    private void DrawChip(DrawingSurfacePaintContext ctx)
    {
        _chip.SetTexts(SafeStatusText, OpenStatusText, ArmedStatusText, RunningStatusText, DoneStatusText, FailedStatusText);
        _chip.Render(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
    }

    private Size MeasureHint(DrawingSurfaceMeasureContext ctx)
    {
        _hint.SetHint(CurrentHint, isRefusal: _refusal is not null, animate: false, EffectiveMotionLevel);
        return _hint.Measure(ctx.TextEngine, ctx.AvailableWidth);
    }

    private void DrawHint(DrawingSurfacePaintContext ctx)
    {
        _hint.Render(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
    }

    // --- DOM Construction (Built once; animations never rebuild DOM) ---

    protected override Node Build()
    {
        _chip.SetTexts(SafeStatusText, OpenStatusText, ArmedStatusText, RunningStatusText, DoneStatusText, FailedStatusText);
        _chip.SetStatus(_status, animate: false, EffectiveMotionLevel);
        _hint.SetHint(CurrentHint, isRefusal: _refusal is not null, animate: false, EffectiveMotionLevel);

        var titleText = new UIText(Title)
        {
            Ref = _titleRef,
            Class = "text-foreground",
            Style = "font-size: 20px; line-height: 22px; font-weight: 500; letter-spacing: -0.6px;",
        };

        var titleStack = new NodeList { titleText };
        if (!string.IsNullOrEmpty(Description))
        {
            titleStack.Add(new UIText(Description)
            {
                Class = "text-secondary",
                Style = "font-size: 13px; line-height: 18.2px;",
            });
        }

        var chipSurface = new DrawingSurface(DrawChip)
        {
            Ref = _chipSurfaceRef,
            Measure = MeasureChip,
            ClipToBounds = false,
            Class = "block shrink-0",
        };
        chipSurface.Attributes["data-slot"] = "arc-arming-switch-chip";

        var header = new Div
        {
            Ref = _headerRef,
            Class = "flex flex-wrap min-w-0",
            Style = "grid-column: 1; grid-row: 1; align-self: end; flex-direction: column; align-items: flex-start; gap: 16px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col min-w-0",
                    Style = "gap: 2px;",
                    Children = titleStack,
                },
                chipSurface,
            ],
        };

        var stageSurface = new DrawingSurface(DrawStage)
        {
            Ref = _stageSurfaceRef,
            Measure = MeasureStage,
            ClipToBounds = false,
            OnContentBoxChanged = OnStageContentBoxChanged,
            Class = "block w-full",
            Style = "width: 100%;",
        };
        stageSurface.Attributes["data-slot"] = "arc-arming-switch-stage";
        stageSurface.Attributes["aria-hidden"] = "true";

        var coverHit = BuildHitButton(ArmingSwitchPart.Cover, "arc-arming-switch-cover", _coverHitRef);
        var switchHit = BuildHitButton(ArmingSwitchPart.Switch, "arc-arming-switch-toggle", _switchHitRef);
        var lampHit = BuildHitButton(ArmingSwitchPart.Lamp, "arc-arming-switch-lamp", _lampHitRef);
        switchHit.Attributes["role"] = "switch";

        var stageWrap = new Div
        {
            Ref = _stageWrapRef,
            Class = "relative w-full min-w-0 select-none",
            Style = "grid-column: 2; grid-row: 1 / span 2; align-self: center; overflow: visible;",
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = OnStagePointerLeave,
            Children = [stageSurface, coverHit, switchHit, lampHit],
        };

        var hintSurface = new DrawingSurface(DrawHint)
        {
            Ref = _hintSurfaceRef,
            Measure = MeasureHint,
            ClipToBounds = false,
            Class = "block w-full",
            Style = "width: 100%;",
        };
        hintSurface.Attributes["data-slot"] = "arc-arming-switch-hint";
        hintSurface.Attributes["aria-live"] = "polite";

        var footer = new Div
        {
            Ref = _footerRef,
            Class = "min-w-0",
            Style = "grid-column: 1; grid-row: 2; align-self: start; border-top: 0px solid var(--arc-border-subtle); padding-top: 0px;",
            Children = [hintSurface],
        };

        var grid = new Div
        {
            Ref = _gridRef,
            Class = "w-full",
            Style = "display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1.55fr); column-gap: 24px; row-gap: 16px; align-items: center;",
            Children = [header, stageWrap, footer],
        };

        var root = new Div
        {
            Ref = _rootRef,
            Style = "width: 100%; max-width: 840px; background-color: var(--arc-surface); border: 1px solid var(--arc-border); border-radius: 24px; padding: 24px; overflow: visible;",
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && !_running && (_coverOpen || _armed))
                {
                    MakeSafe();
                    e.PreventDefault();
                }
            },
            Children = [grid],
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = Title;
        root.Attributes["data-status"] = _status.ToString().ToLowerInvariant();
        root.Attributes["data-cover-open"] = _coverOpen ? "true" : "false";
        root.Attributes["data-armed"] = _armed ? "true" : "false";
        root.Attributes["data-locked"] = IsLocked ? "true" : "false";
        root.Attributes["data-layout"] = "wide";

        return ArcSpecialParts.Style(root, "arc-arming-switch", "block w-full", Class, Rest);
    }

    private UIButton BuildHitButton(ArmingSwitchPart part, string slot, Ref<Element> buttonRef)
    {
        var btn = new UIButton
        {
            Ref = buttonRef,
            TabIndex = 0,
            Class = "absolute bg-transparent border-0 p-0 m-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = part switch
            {
                ArmingSwitchPart.Cover => "left: 0px; top: 0px; width: 48px; height: 48px; border-radius: 12px; z-index: 3;",
                ArmingSwitchPart.Switch => "left: 0px; top: 0px; width: 48px; height: 48px; border-radius: 12px; z-index: 1;",
                _ => "left: 0px; top: 0px; width: 48px; height: 48px; border-radius: 12px; z-index: 2;",
            },
            OnPointerDown = e => OnHitPointerDown(part, e),
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = e => OnHitPointerUp(part, e),
            OnPointerCancel = e => OnHitPointerCancel(part, e),
            OnKeyDown = e => OnHitKeyDown(part, e),
            OnKeyUp = e => OnHitKeyUp(part, e),
            OnFocus = _ =>
            {
                if (part == ArmingSwitchPart.Cover)
                {
                    _coverFocused = true;
                    Kick(active: true);
                }
            },
            OnBlur = _ =>
            {
                if (part == ArmingSwitchPart.Cover)
                {
                    _coverFocused = false;
                    Kick(active: true);
                }
                else if (part == ArmingSwitchPart.Lamp && _holdKey is not null)
                {
                    _holdKey = null;
                    _motion.EndHold();
                    Kick(active: true);
                }
            },
            OnPointerEnter = _ =>
            {
                if (part == ArmingSwitchPart.Cover)
                {
                    _coverPointerOver = true;
                    Kick(active: true);
                }
            },
            OnPointerLeave = _ =>
            {
                if (part == ArmingSwitchPart.Cover)
                {
                    _coverPointerOver = false;
                    Kick(active: true);
                }
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["aria-label"] = NameOf(part);
        return btn;
    }

    private static string Px(float v) => FormattableString.Invariant($"{v:0.##}px");
}
