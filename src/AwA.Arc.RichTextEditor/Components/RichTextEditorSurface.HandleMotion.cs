using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.RichTextEditor;

internal sealed partial class RichTextEditorSurface
{
    private const double HandleHideGraceMs = 300.0;
    private const double AimHoldMs = 160.0;
    private const double AimSampleDistance = 8.0;
    private const double AimSlack = 24.0;
    private const double AimReach = 140.0;
    private const double HandleLeftPx = 8.0;
    private const double HandleSizePx = 24.0;
    private const double SpringFrameStepMs = 1000.0 / 120.0; // Smooth 120Hz step; exact Stopwatch dt keeps motion drift-free

    // Matches TKCode.Arc's RichTextEditorBlockHandle glide (ArcSpring.Responsive: stiffness=520, damping=38)
    private static readonly SpringSpec s_handleGlideSpring = ArcMotionPresets.Responsive;
    private static readonly SpringSpec s_handleFadeSpring = SpringSpec.FromVisual(0.16, 0.0);

    private Element? _handleElement;
    private int _handleTargetBlock = -1;
    private bool _overHandle;
    private bool _handleVisibleTarget;

    // Velocity-preserving spring state (position + velocity) for handle Y, handle opacity, and canvas hover band
    private double _handleY;
    private double _handleYVel;
    private double _handleYTarget;

    private double _handleOpacity;
    private double _handleOpacityVel;
    private double _handleOpacityTarget;

    private double _bandTop;
    private double _bandTopVel;
    private double _bandTopTarget;

    private double _bandHeight;
    private double _bandHeightVel;
    private double _bandHeightTarget;

    // Diagonal-aim stabilization so moving toward the gutter handle doesn't accidentally switch blocks
    private Point? _aimFrom;
    private Point? _aimOlder;
    private Point _aimPending;
    private IDisposable? _aimHoldTimer;

    private bool _handleMotionRunning;
    private TimeSpan _lastHandleTickTime;
    private IDisposable? _handleAnimTimer;
    private IDisposable? _handleHideTimer;
    private bool? _lastHandleInteractive;

    public int ActiveHandleBlockIndex => _handleTargetBlock;

    public void AttachHandleElement(Element? el)
    {
        if (ReferenceEquals(_handleElement, el))
        {
            ApplyHandleStyleImmediate();
            return;
        }
        _handleElement = el;
        _lastHandleInteractive = null;
        ApplyHandleStyleImmediate();
    }

    public void HandleGutterPointerEnter()
    {
        _overHandle = true;
        CancelHideTimer();
        CancelAimHoldTimer();
        if (_handleTargetBlock >= 0 && _handleTargetBlock < _views.Count)
        {
            ShowHandleForBlock(_handleTargetBlock);
        }
    }

    public void HandleGutterPointerLeave()
    {
        _overHandle = false;
        if (!_owner.IsBlockHandleMenuOpen)
        {
            ScheduleHideHandle();
        }
    }

    public void TrackPointerHover(Point localPoint)
    {
        if (_owner.ReadOnly || !_owner.ShowBlockHandles)
        {
            HideHandleNow();
            return;
        }

        if (_owner.IsBlockHandleMenuOpen || _overHandle)
        {
            return;
        }

        if (_views.Count == 0)
        {
            ScheduleHideHandle();
            return;
        }

        CancelHideTimer();
        int block = FindBlockIndexAtY(localPoint.Y);

        if (block != _handleTargetBlock &&
            _handleTargetBlock >= 0 &&
            _handleVisibleTarget &&
            _aimOlder is { } from &&
            AimsAtHandle(from, localPoint))
        {
            _aimPending = localPoint;
            ScheduleAimHold();
            return;
        }

        CancelAimHoldTimer();
        if (_aimFrom is not { } last || PointDistance(last, localPoint) >= AimSampleDistance)
        {
            _aimOlder = _aimFrom ?? localPoint;
            _aimFrom = localPoint;
        }

        SetHoveredBlock(block);
    }

    public void SetHoveredBlock(int index)
    {
        if (_owner.ReadOnly || !_owner.ShowBlockHandles)
        {
            HideHandleNow();
            return;
        }

        if (_owner.IsBlockHandleMenuOpen)
        {
            return;
        }

        if (index < 0 || index >= _views.Count)
        {
            _aimFrom = _aimOlder = null;
            CancelAimHoldTimer();
            if (!_overHandle)
            {
                ScheduleHideHandle();
            }
            return;
        }

        CancelHideTimer();
        if (_hoveredBlockIndex == index && _handleVisibleTarget)
        {
            return;
        }

        _hoveredBlockIndex = index;
        ShowHandleForBlock(index);
    }

    public void PinHandleToBlock(int index)
    {
        CancelHideTimer();
        CancelAimHoldTimer();
        if (index >= 0 && index < _views.Count)
        {
            _hoveredBlockIndex = index;
            ShowHandleForBlock(index);
        }
    }

    public void ReleaseHandlePin()
    {
        if (!_overHandle && _hoveredBlockIndex < 0)
        {
            ScheduleHideHandle();
        }
    }

    internal float GetHandleAnchorY(int blockIndex)
    {
        if (blockIndex >= 0 && blockIndex < _views.Count)
        {
            return ComputeHandleAnchorY(_views[blockIndex]);
        }
        return (float)_handleY;
    }

    internal void StopHandleMotion()
    {
        _handleAnimTimer?.Dispose();
        _handleAnimTimer = null;
        _handleHideTimer?.Dispose();
        _handleHideTimer = null;
        _aimHoldTimer?.Dispose();
        _aimHoldTimer = null;
        _handleMotionRunning = false;
    }

    private void ShowHandleForBlock(int index)
    {
        if (index < 0 || index >= _views.Count) return;

        var view = _views[index];
        float targetY = ComputeHandleAnchorY(view);
        float targetTop = view.Top - 2f;
        float targetH = view.Height + 4f;

        bool wasHidden = !_handleVisibleTarget && _handleOpacity < 0.04;
        _handleTargetBlock = index;
        _handleVisibleTarget = true;
        _handleYTarget = targetY;
        _handleOpacityTarget = 1.0;
        _bandTopTarget = targetTop;
        _bandHeightTarget = targetH;

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion != ArcMotionLevel.Full || _element?.Root?.Clock is null)
        {
            _handleY = targetY;
            _handleYVel = 0;
            _handleOpacity = 1.0;
            _handleOpacityVel = 0;
            _bandTop = targetTop;
            _bandTopVel = 0;
            _bandHeight = targetH;
            _bandHeightVel = 0;
            ApplyHandleStyleImmediate();
            InvalidatePaint();
            return;
        }

        // First appearance from hidden: snap position right beside the hovered block so it fades in cleanly
        // without flying down from y=0. Subsequent moves between blocks glide smoothly with preserved velocity.
        if (wasHidden)
        {
            _handleY = targetY;
            _handleYVel = 0;
            _bandTop = targetTop;
            _bandTopVel = 0;
            _bandHeight = targetH;
            _bandHeightVel = 0;
        }

        ApplyHandleStyleImmediate();
        EnsureHandleAnimationLoop();
    }

    private void ScheduleAimHold()
    {
        var clock = _element?.Root?.Clock;
        if (clock is null) return;
        CancelAimHoldTimer();
        _aimHoldTimer = clock.Schedule(TimeSpan.FromMilliseconds(AimHoldMs), () =>
        {
            _aimHoldTimer = null;
            _aimFrom = _aimOlder = null;
            if (!_overHandle && !_owner.IsBlockHandleMenuOpen)
            {
                int pendingBlock = FindBlockIndexAtY(_aimPending.Y);
                SetHoveredBlock(pendingBlock);
            }
        });
    }

    private void CancelAimHoldTimer()
    {
        _aimHoldTimer?.Dispose();
        _aimHoldTimer = null;
    }

    private bool AimsAtHandle(Point from, Point point)
    {
        double right = HandleLeftPx + HandleSizePx;
        if (point.X <= right || point.X >= from.X || point.X - right > AimReach)
        {
            return false;
        }

        var top = new Point((float)right, (float)(_handleYTarget - AimSlack));
        var bottom = new Point((float)right, (float)(_handleYTarget + HandleSizePx + AimSlack));
        static double Side(Point p, Point a, Point b) => (p.X - b.X) * (a.Y - b.Y) - (a.X - b.X) * (p.Y - b.Y);
        double d1 = Side(point, from, top);
        double d2 = Side(point, top, bottom);
        double d3 = Side(point, bottom, from);
        return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
    }

    private static double PointDistance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private void ScheduleHideHandle()
    {
        var clock = _element?.Root?.Clock;
        if (clock is null)
        {
            HideHandleNow();
            return;
        }
        CancelHideTimer();
        _handleHideTimer = clock.Schedule(TimeSpan.FromMilliseconds(HandleHideGraceMs), () =>
        {
            _handleHideTimer = null;
            if (_overHandle || _owner.IsBlockHandleMenuOpen) return;
            _hoveredBlockIndex = -1;
            _handleVisibleTarget = false;
            _handleOpacityTarget = 0.0;
            if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
            {
                HideHandleNow();
                return;
            }
            EnsureHandleAnimationLoop();
        });
    }

    private void CancelHideTimer()
    {
        _handleHideTimer?.Dispose();
        _handleHideTimer = null;
    }

    private void HideHandleNow()
    {
        CancelHideTimer();
        CancelAimHoldTimer();
        if (_aimFrom is null
            && _aimOlder is null
            && _hoveredBlockIndex == -1
            && !_handleVisibleTarget
            && _handleOpacity == 0.0
            && _handleOpacityTarget == 0.0
            && _handleOpacityVel == 0.0
            && _handleYVel == 0.0
            && _bandTopVel == 0.0
            && _bandHeightVel == 0.0)
        {
            return;
        }
        _aimFrom = _aimOlder = null;
        _hoveredBlockIndex = -1;
        _handleVisibleTarget = false;
        _handleOpacity = 0.0;
        _handleOpacityTarget = 0.0;
        _handleOpacityVel = 0.0;
        _handleYVel = 0.0;
        _bandTopVel = 0.0;
        _bandHeightVel = 0.0;
        ApplyHandleStyleImmediate();
        InvalidatePaint();
    }

    private void EnsureHandleAnimationLoop()
    {
        if (_handleMotionRunning) return;
        var clock = _element?.Root?.Clock;
        if (clock is null) return;
        _handleMotionRunning = true;
        _lastHandleTickTime = clock.Now;
        ScheduleHandleTick(clock);
    }

    private void ScheduleHandleTick(UIClock clock)
    {
        _handleAnimTimer?.Dispose();
        _handleAnimTimer = clock.Schedule(TimeSpan.FromMilliseconds(SpringFrameStepMs), StepHandleMotion);
    }

    private void StepHandleMotion()
    {
        _handleAnimTimer = null;
        var clock = _element?.Root?.Clock;
        if (clock is null)
        {
            _handleMotionRunning = false;
            return;
        }

        double dt = (clock.Now - _lastHandleTickTime).TotalSeconds;
        _lastHandleTickTime = clock.Now;
        if (dt <= 0.0005) dt = SpringFrameStepMs / 1000.0;
        else if (dt > 0.05) dt = 0.05; // Clamp after background pauses

        double prevOp = _handleOpacity;
        double prevTop = _bandTop;
        double prevH = _bandHeight;

        bool settledY = StepSpring(s_handleGlideSpring, ref _handleY, ref _handleYVel, _handleYTarget, dt, 0.12, 0.4);
        bool settledOp = StepSpring(s_handleFadeSpring, ref _handleOpacity, ref _handleOpacityVel, _handleOpacityTarget, dt, 0.004, 0.02);
        bool settledTop = StepSpring(s_handleGlideSpring, ref _bandTop, ref _bandTopVel, _bandTopTarget, dt, 0.12, 0.4);
        bool settledH = StepSpring(s_handleGlideSpring, ref _bandHeight, ref _bandHeightVel, _bandHeightTarget, dt, 0.12, 0.4);

        _handleOpacity = Math.Clamp(_handleOpacity, 0.0, 1.0);
        ApplyHandleStyleImmediate();
        if (!_owner.ReadOnly && _activeTableCell is null
            && (_handleOpacity != prevOp || _bandTop != prevTop || _bandHeight != prevH))
        {
            InvalidatePaint();
        }

        if (settledY && settledOp && settledTop && settledH)
        {
            _handleMotionRunning = false;
            return;
        }

        ScheduleHandleTick(clock);
    }

    private static bool StepSpring(
        in SpringSpec spec,
        ref double value,
        ref double velocity,
        double target,
        double dt,
        double posEps,
        double velEps)
    {
        double x0 = value - target;
        if (Math.Abs(x0) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0;
            return true;
        }

        var (disp, vel) = SpringSolver.Evaluate(spec, x0, velocity, dt);
        value = target + disp;
        velocity = vel;
        if (Math.Abs(disp) <= posEps && Math.Abs(vel) <= velEps)
        {
            value = target;
            velocity = 0;
            return true;
        }
        return false;
    }

    private void ApplyHandleStyleImmediate()
    {
        if (_handleElement is null) return;
        bool interactive = _handleOpacity > 0.05 && !_owner.ReadOnly && _owner.ShowBlockHandles;
        float y = MathF.Round((float)_handleY * 100f) / 100f;
        float op = MathF.Round((float)_handleOpacity * 1000f) / 1000f;
        float scale = MathF.Round((float)(0.90 + 0.10 * _handleOpacity) * 1000f) / 1000f;
        var visual = new VisualProps
        {
            TranslateY = y,
            ScaleX = scale,
            ScaleY = scale,
            Opacity = op,
        };
        _handleElement.SetVisualOverride(in visual);
        if (_lastHandleInteractive != interactive)
        {
            _lastHandleInteractive = interactive;
            _handleElement.SetStyleOverride("pointer-events", interactive ? "auto" : "none");
        }
    }

    private static float ComputeHandleAnchorY(BlockView view)
    {
        if (view.Block.Kind == RichTextBlockKind.CodeBlock)
        {
            return view.Top + 4f;
        }
        if (view.Block.Kind == RichTextBlockKind.Table)
        {
            return view.Top + 5f;
        }
        if (view.Layout is { LineCount: > 0 } layout)
        {
            float firstLineH = layout.GetLine(0).Height;
            return view.Top + view.ContentY + (firstLineH - (float)HandleSizePx) * 0.5f;
        }
        return view.Top + MathF.Max(0f, (view.Height - (float)HandleSizePx) * 0.5f);
    }

    internal bool TryGetAnimatedHoverBand(out float top, out float height, out float opacity)
    {
        if (_handleOpacity > 0.01 && _bandHeight > 1.0 && !_owner.ReadOnly && _activeTableCell is null)
        {
            top = (float)_bandTop;
            height = (float)_bandHeight;
            opacity = (float)_handleOpacity;
            return true;
        }
        top = 0f;
        height = 0f;
        opacity = 0f;
        return false;
    }
}
