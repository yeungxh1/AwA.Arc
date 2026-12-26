using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Pro;

/// <summary>
/// Zero-allocation 60 fps spring and tween engine for <see cref="PresenceStack"/>.
/// Drives the gliding floating name pill (X glide, width morph, opacity fade, lift Y),
/// per-avatar inner-visual hover lift (-2 px) and subtle scale, newcomer join pop + slide,
/// expanding 720 ms join ring pulses, and the 3-dot animated typing indicator phase —
/// all via retained <see cref="AwAUI.UI.Element.SetStyleOverrides"/> and <see cref="DrawingSurface"/>
/// with ZERO per-frame DOM rebuilds and ZERO idle timers when at rest.
/// </summary>
internal sealed class PresenceStackAnimator
{
    private const double PosRestDelta = 0.12;
    private const double PosRestSpeed = 1.5;
    private const double UnitRestDelta = 0.002;
    private const double UnitRestSpeed = 0.015;

    private struct SlotMotionState
    {
        public string UserId;
        public double LiftY;
        public double LiftVel;
        public double LiftTarget;

        public double HoverScale;
        public double HoverScaleVel;
        public double HoverScaleTarget;

        public double Presence;
        public double PresenceVel;
        public double PresenceTarget;
        public bool PresenceReducedFade;
        public double PresenceFadeElapsed;

        public double SlideX;
        public double SlideVel;
    }

    // 1. Single gliding floating name + activity pill
    private double _labelX;
    private double _labelVx;
    private double _labelTx;
    private double _labelW;
    private double _labelVw;
    private double _labelTw;
    private double _labelOpacity;
    private double _labelOpStart;
    private double _labelOpTarget;
    private double _labelOpElapsed;
    private double _labelOpDuration;
    private bool _labelOpAnimating;
    private double _labelLiftY;
    private double _labelLiftVy;
    private double _labelLiftTarget;
    private bool _labelVisible;
    private bool _labelInitialized;

    // 2. Per-visible-slot inner-visual hover lift, scale, entrance presence & reorder slide
    private readonly List<SlotMotionState> _slots = new(8);

    // 3. Newcomer join pulse rings (userId -> elapsedSeconds)
    private readonly Dictionary<string, double> _pulses = new(StringComparer.Ordinal);
    private readonly List<string> _finishedPulses = new(4);

    // 4. 3-dot animated typing indicator phase (only runs when HasTypingUsers && Full motion)
    private bool _hasTypingUsers;
    private double _typingPhaseSeconds;

    // Public read-only telemetry
    public bool LabelInitialized => _labelInitialized;
    public bool LabelVisible => _labelVisible;
    public double LabelX => _labelX;
    public double LabelTargetX => _labelTx;
    public double LabelWidth => _labelW;
    public double LabelTargetWidth => _labelTw;
    public double LabelOpacity => _labelOpacity;
    public double LabelLiftY => _labelLiftY;
    public bool HasTypingUsers => _hasTypingUsers;
    public double TypingPhaseSeconds => _typingPhaseSeconds;
    public bool HasActivePulses => _pulses.Count > 0;

    /// <summary>True whenever any spring, fade, join pulse, or typing wave needs frame stepping.</summary>
    public bool HasActiveMotion(ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            return false;
        }
        if (_hasTypingUsers && motion == ArcMotionLevel.Full)
        {
            return true;
        }
        if (_pulses.Count > 0 && motion == ArcMotionLevel.Full)
        {
            return true;
        }
        if (_labelOpAnimating)
        {
            return true;
        }
        if (motion == ArcMotionLevel.Full && _labelInitialized)
        {
            if (NeedsSpring(_labelX, _labelVx, _labelTx, PosRestDelta, PosRestSpeed)
                || NeedsSpring(_labelW, _labelVw, _labelTw, PosRestDelta, PosRestSpeed)
                || NeedsSpring(_labelLiftY, _labelLiftVy, _labelLiftTarget, PosRestDelta, PosRestSpeed))
            {
                return true;
            }
        }
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (s.PresenceReducedFade)
            {
                return true;
            }
            if (motion == ArcMotionLevel.Full)
            {
                if (NeedsSpring(s.LiftY, s.LiftVel, s.LiftTarget, PosRestDelta, PosRestSpeed)
                    || NeedsSpring(s.HoverScale, s.HoverScaleVel, s.HoverScaleTarget, UnitRestDelta, UnitRestSpeed)
                    || NeedsSpring(s.Presence, s.PresenceVel, s.PresenceTarget, UnitRestDelta, UnitRestSpeed)
                    || NeedsSpring(s.SlideX, s.SlideVel, 0.0, PosRestDelta, PosRestSpeed))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public double GetSlotLiftY(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].LiftY : 0.0;

    public double GetSlotHoverScale(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].HoverScale : 1.0;

    public double GetSlotPresence(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].Presence : 1.0;

    public double GetSlotSlideX(int index)
        => index >= 0 && index < _slots.Count ? _slots[index].SlideX : 0.0;

    public double GetSlotEffectiveScale(int index, bool fullMotion)
    {
        if (index < 0 || index >= _slots.Count)
        {
            return 1.0;
        }
        var s = _slots[index];
        double enterScale = PresenceStackMath.EvaluateEntranceScale(s.Presence, fullMotion);
        double hoverScale = fullMotion ? s.HoverScale : 1.0;
        return enterScale * hoverScale;
    }

    public double GetPulseProgress(string userId)
    {
        if (_pulses.TryGetValue(userId, out double elapsed))
        {
            var (active, progress, _, _) = PresenceStackMath.EvaluatePulseRing(elapsed);
            return active ? progress : 0.0;
        }
        return 0.0;
    }

    public bool TryGetPulse(string userId, out double elapsedSeconds)
        => _pulses.TryGetValue(userId, out elapsedSeconds);

    public void SetTypingActive(bool hasTyping, ArcMotionLevel motion)
    {
        _hasTypingUsers = hasTyping;
        if (!hasTyping || motion != ArcMotionLevel.Full)
        {
            _typingPhaseSeconds = 0.0;
        }
    }

    /// <summary>
    /// Synchronizes per-slot motion states with the current visible user list, preserving in-flight
    /// springs by user ID and triggering join pop, pulse ring, and horizontal slide on post-mount updates.
    /// </summary>
    public void SyncSlots(
        IReadOnlyList<PresenceUser> orderedUsers,
        int visibleCount,
        int hoveredIndex,
        double stepPx,
        HashSet<string>? newcomers,
        Dictionary<string, int>? previousVisibleIndices,
        bool animate,
        ArcMotionLevel motion)
    {
        var prevById = new Dictionary<string, SlotMotionState>(_slots.Count, StringComparer.Ordinal);
        for (int i = 0; i < _slots.Count; i++)
        {
            if (!string.IsNullOrEmpty(_slots[i].UserId))
            {
                prevById[_slots[i].UserId] = _slots[i];
            }
        }

        _slots.Clear();
        bool full = animate && motion == ArcMotionLevel.Full;
        bool reduced = animate && motion == ArcMotionLevel.Reduced;

        for (int i = 0; i < visibleCount; i++)
        {
            var user = orderedUsers[i];
            bool isHovered = i == hoveredIndex;
            double liftTarget = isHovered && motion == ArcMotionLevel.Full ? PresenceStackTokens.HoverLiftPx : 0.0;
            double scaleTarget = isHovered && motion == ArcMotionLevel.Full ? PresenceStackTokens.HoverScale : 1.0;

            if (prevById.TryGetValue(user.Id, out var existing))
            {
                existing.LiftTarget = liftTarget;
                existing.HoverScaleTarget = scaleTarget;
                if (motion != ArcMotionLevel.Full)
                {
                    existing.LiftY = 0.0;
                    existing.LiftVel = 0.0;
                    existing.HoverScale = 1.0;
                    existing.HoverScaleVel = 0.0;
                    existing.SlideX = 0.0;
                    existing.SlideVel = 0.0;
                }
                else if (full && previousVisibleIndices is not null && previousVisibleIndices.TryGetValue(user.Id, out int oldIdx) && oldIdx != i)
                {
                    // Slide smoothly from previous index to new index without per-frame layout.
                    existing.SlideX += (oldIdx - i) * stepPx;
                }
                _slots.Add(existing);
            }
            else
            {
                bool isNewcomer = newcomers is not null && newcomers.Contains(user.Id);
                var state = new SlotMotionState
                {
                    UserId = user.Id,
                    LiftY = liftTarget,
                    LiftTarget = liftTarget,
                    HoverScale = scaleTarget,
                    HoverScaleTarget = scaleTarget,
                    Presence = (full || reduced) && isNewcomer ? 0.0 : 1.0,
                    PresenceTarget = 1.0,
                    PresenceReducedFade = reduced && isNewcomer,
                    PresenceFadeElapsed = 0.0,
                    SlideX = 0.0,
                    SlideVel = 0.0,
                };
                _slots.Add(state);

                if (full && isNewcomer)
                {
                    _pulses[user.Id] = 0.0;
                }
            }
        }

        // Prune pulses for users who are no longer visible
        if (_pulses.Count > 0)
        {
            _finishedPulses.Clear();
            foreach (var id in _pulses.Keys)
            {
                bool stillVisible = false;
                for (int i = 0; i < visibleCount; i++)
                {
                    if (string.Equals(orderedUsers[i].Id, id, StringComparison.Ordinal))
                    {
                        stillVisible = true;
                        break;
                    }
                }
                if (!stillVisible)
                {
                    _finishedPulses.Add(id);
                }
            }
            for (int i = 0; i < _finishedPulses.Count; i++)
            {
                _pulses.Remove(_finishedPulses[i]);
            }
        }
    }

    /// <summary>
    /// Updates hover/focus state across all avatar slots and moves/shows or fades the gliding floating pill.
    /// Zero DOM rebuilds of <see cref="PresenceStack"/>.
    /// </summary>
    public void SetHover(int hoveredIndex, double targetX, double estimatedWidth, ArcMotionLevel motion)
    {
        bool full = motion == ArcMotionLevel.Full;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            bool active = i == hoveredIndex;
            s.LiftTarget = active && full ? PresenceStackTokens.HoverLiftPx : 0.0;
            s.HoverScaleTarget = active && full ? PresenceStackTokens.HoverScale : 1.0;
            if (!full)
            {
                s.LiftY = 0.0;
                s.LiftVel = 0.0;
                s.HoverScale = 1.0;
                s.HoverScaleVel = 0.0;
            }
            _slots[i] = s;
        }

        if (hoveredIndex >= 0)
        {
            ShowOrGlideLabel(targetX, estimatedWidth, motion);
        }
        else
        {
            HideLabel(motion);
        }
    }

    private void ShowOrGlideLabel(double targetX, double estimatedWidth, ArcMotionLevel motion)
    {
        bool full = motion == ArcMotionLevel.Full;
        bool appearing = !_labelInitialized || (!_labelVisible && _labelOpacity <= 0.01);

        _labelTx = targetX;
        _labelTw = estimatedWidth;
        _labelVisible = true;
        _labelInitialized = true;

        if (appearing || !full)
        {
            // Snap X and width when appearing from hidden (or Reduced/Off) so the pill never flies in from x=0
            _labelX = targetX;
            _labelW = estimatedWidth;
            _labelVx = 0.0;
            _labelVw = 0.0;
        }

        if (motion == ArcMotionLevel.Off)
        {
            _labelOpacity = 1.0;
            _labelOpTarget = 1.0;
            _labelOpAnimating = false;
            _labelLiftY = 0.0;
            _labelLiftTarget = 0.0;
            _labelLiftVy = 0.0;
            return;
        }

        _labelOpStart = appearing ? 0.0 : _labelOpacity;
        if (appearing) _labelOpacity = 0.0;
        _labelOpTarget = 1.0;
        _labelOpElapsed = 0.0;
        _labelOpDuration = (full ? PresenceStackTokens.LabelFadeDuration : PresenceStackTokens.ReducedFadeDuration).TotalSeconds;
        _labelOpAnimating = _labelOpacity < 0.999;
        if (!_labelOpAnimating) _labelOpacity = 1.0;

        if (full)
        {
            if (appearing)
            {
                _labelLiftY = 4.0;
                _labelLiftVy = 0.0;
            }
            _labelLiftTarget = 0.0;
        }
        else
        {
            _labelLiftY = 0.0;
            _labelLiftTarget = 0.0;
            _labelLiftVy = 0.0;
        }
    }

    /// <summary>Refines the gliding pill's X and natural width after real layout measurement.</summary>
    public bool RetargetLabelGeometry(double measuredX, double measuredWidth, bool snapIfFresh, ArcMotionLevel motion)
    {
        if (!_labelInitialized || !_labelVisible)
        {
            return false;
        }

        bool changed = Math.Abs(_labelTx - measuredX) > 0.5 || Math.Abs(_labelTw - measuredWidth) > 0.5;
        _labelTx = measuredX;
        _labelTw = measuredWidth;

        if (snapIfFresh || motion != ArcMotionLevel.Full)
        {
            _labelX = measuredX;
            _labelW = measuredWidth;
            _labelVx = 0.0;
            _labelVw = 0.0;
            return false;
        }

        return changed;
    }

    public void HideLabel(ArcMotionLevel motion)
    {
        _labelVisible = false;
        if (!_labelInitialized)
        {
            _labelOpacity = 0.0;
            _labelOpTarget = 0.0;
            _labelOpAnimating = false;
            return;
        }

        if (motion == ArcMotionLevel.Off)
        {
            _labelOpacity = 0.0;
            _labelOpTarget = 0.0;
            _labelOpAnimating = false;
            _labelLiftY = 0.0;
            _labelLiftTarget = 0.0;
            _labelLiftVy = 0.0;
            _labelInitialized = false;
            return;
        }

        _labelOpStart = _labelOpacity;
        _labelOpTarget = 0.0;
        _labelOpElapsed = 0.0;
        _labelOpDuration = (motion == ArcMotionLevel.Full
            ? PresenceStackTokens.LabelFadeDuration
            : PresenceStackTokens.ReducedFadeDuration).TotalSeconds;
        _labelOpAnimating = _labelOpacity > 0.002;
        if (!_labelOpAnimating)
        {
            _labelOpacity = 0.0;
            _labelInitialized = false;
        }

        _labelLiftTarget = motion == ArcMotionLevel.Full ? 3.0 : 0.0;
    }

    /// <summary>Advances all springs, fades, pulses, and typing waves by <paramref name="dt"/> seconds.</summary>
    public bool Step(double dt, ArcMotionLevel motion) => Step(dt, motion, out _);

    /// <summary>Advances all springs, fades, pulses, and typing waves by <paramref name="dt"/> seconds, reporting whether any DOM visual transforms/opacities changed.</summary>
    public bool Step(double dt, ArcMotionLevel motion, out bool visualsMoved)
    {
        visualsMoved = false;
        if (motion == ArcMotionLevel.Off)
        {
            SnapAll();
            visualsMoved = true;
            return false;
        }

        bool full = motion == ArcMotionLevel.Full;
        bool moving = false;

        // 1. Gliding pill X, Width, LiftY & Opacity
        if (_labelInitialized)
        {
            if (full)
            {
                moving |= StepSpring(ref _labelX, ref _labelVx, _labelTx, dt, PresenceStackTokens.LabelGlideSpring, PosRestDelta, PosRestSpeed, ref visualsMoved);
                moving |= StepSpring(ref _labelW, ref _labelVw, _labelTw, dt, PresenceStackTokens.LabelGlideSpring, PosRestDelta, PosRestSpeed, ref visualsMoved);
                moving |= StepSpring(ref _labelLiftY, ref _labelLiftVy, _labelLiftTarget, dt, PresenceStackTokens.HoverSpring, PosRestDelta, PosRestSpeed, ref visualsMoved);
            }
            else
            {
                if (_labelX != _labelTx || _labelW != _labelTw || _labelLiftY != 0.0)
                {
                    visualsMoved = true;
                }
                _labelX = _labelTx;
                _labelW = _labelTw;
                _labelLiftY = 0.0;
                _labelVx = _labelVw = _labelLiftVy = 0.0;
            }

            if (_labelOpAnimating)
            {
                visualsMoved = true;
                _labelOpElapsed += dt;
                double raw = _labelOpDuration > 0.0 ? Math.Clamp(_labelOpElapsed / _labelOpDuration, 0.0, 1.0) : 1.0;
                double eased = PresenceStackMath.EaseStandard(raw);
                _labelOpacity = _labelOpStart + (_labelOpTarget - _labelOpStart) * eased;
                if (raw >= 1.0)
                {
                    _labelOpacity = _labelOpTarget;
                    _labelOpAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (!_labelVisible && !_labelOpAnimating && _labelOpacity <= 0.002)
            {
                _labelOpacity = 0.0;
                _labelInitialized = false;
                visualsMoved = true;
            }
        }

        // 2. Per-slot hover lift, hover scale, entrance presence, and horizontal slide
        double reducedDur = PresenceStackTokens.ExitDuration.TotalSeconds;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (full)
            {
                moving |= StepSpring(ref s.LiftY, ref s.LiftVel, s.LiftTarget, dt, PresenceStackTokens.HoverSpring, PosRestDelta, PosRestSpeed, ref visualsMoved);
                moving |= StepSpring(ref s.HoverScale, ref s.HoverScaleVel, s.HoverScaleTarget, dt, PresenceStackTokens.HoverSpring, UnitRestDelta, UnitRestSpeed, ref visualsMoved);
                moving |= StepSpring(ref s.Presence, ref s.PresenceVel, s.PresenceTarget, dt, PresenceStackTokens.EnterSpring, UnitRestDelta, UnitRestSpeed, ref visualsMoved);
                moving |= StepSpring(ref s.SlideX, ref s.SlideVel, 0.0, dt, PresenceStackTokens.SlideSpring, PosRestDelta, PosRestSpeed, ref visualsMoved);
                s.PresenceReducedFade = false;
            }
            else
            {
                if (s.LiftY != 0.0 || s.HoverScale != 1.0 || s.SlideX != 0.0)
                {
                    visualsMoved = true;
                }
                s.LiftY = 0.0;
                s.LiftVel = 0.0;
                s.HoverScale = 1.0;
                s.HoverScaleVel = 0.0;
                s.SlideX = 0.0;
                s.SlideVel = 0.0;
                if (s.PresenceReducedFade)
                {
                    visualsMoved = true;
                    s.PresenceFadeElapsed += dt;
                    double raw = reducedDur > 0.0 ? Math.Clamp(s.PresenceFadeElapsed / reducedDur, 0.0, 1.0) : 1.0;
                    s.Presence = PresenceStackMath.EaseEnter(raw);
                    if (raw >= 1.0)
                    {
                        s.Presence = 1.0;
                        s.PresenceReducedFade = false;
                    }
                    else
                    {
                        moving = true;
                    }
                }
                else
                {
                    if (s.Presence != 1.0) visualsMoved = true;
                    s.Presence = 1.0;
                }
            }
            _slots[i] = s;
        }

        // 3. Newcomer expanding join pulse rings
        if (_pulses.Count > 0)
        {
            if (!full)
            {
                _pulses.Clear();
            }
            else
            {
                double totalPulse = PresenceStackTokens.PulseDelay.TotalSeconds + PresenceStackTokens.PulseDuration.TotalSeconds;
                _finishedPulses.Clear();
                foreach (var kvp in _pulses)
                {
                    double next = kvp.Value + dt;
                    if (next >= totalPulse)
                    {
                        _finishedPulses.Add(kvp.Key);
                    }
                    else
                    {
                        _pulses[kvp.Key] = next;
                        moving = true;
                    }
                }
                for (int i = 0; i < _finishedPulses.Count; i++)
                {
                    _pulses.Remove(_finishedPulses[i]);
                }
            }
        }

        // 4. 3-dot animated typing indicator wave
        if (_hasTypingUsers && full)
        {
            _typingPhaseSeconds = (_typingPhaseSeconds + dt) % PresenceStackTokens.TypingCycleSeconds;
            moving = true;
        }

        return moving;
    }

    public void SnapAll()
    {
        _labelX = _labelTx;
        _labelW = _labelTw;
        _labelVx = _labelVw = _labelLiftVy = 0.0;
        _labelLiftY = 0.0;
        _labelLiftTarget = 0.0;
        _labelOpacity = _labelVisible ? 1.0 : 0.0;
        _labelOpTarget = _labelOpacity;
        _labelOpAnimating = false;
        if (!_labelVisible)
        {
            _labelInitialized = false;
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            s.LiftY = 0.0;
            s.LiftVel = 0.0;
            s.HoverScale = 1.0;
            s.HoverScaleVel = 0.0;
            s.Presence = 1.0;
            s.PresenceVel = 0.0;
            s.PresenceReducedFade = false;
            s.SlideX = 0.0;
            s.SlideVel = 0.0;
            _slots[i] = s;
        }

        _pulses.Clear();
        _typingPhaseSeconds = 0.0;
    }

    public void Reset()
    {
        _slots.Clear();
        _pulses.Clear();
        _labelInitialized = false;
        _labelVisible = false;
        _labelOpacity = 0.0;
        _labelOpAnimating = false;
        _hasTypingUsers = false;
        _typingPhaseSeconds = 0.0;
    }

    private static bool NeedsSpring(double pos, double vel, double target, double restDelta, double restSpeed)
        => Math.Abs(pos - target) >= restDelta || Math.Abs(vel) >= restSpeed;

    private static bool StepSpring(
        ref double pos,
        ref double vel,
        double target,
        double dt,
        in SpringSpec spec,
        double restDelta,
        double restSpeed,
        ref bool changed)
    {
        double dx = pos - target;
        if (Math.Abs(dx) < restDelta && Math.Abs(vel) < restSpeed)
        {
            if (pos != target || vel != 0.0)
            {
                pos = target;
                vel = 0.0;
                changed = true;
            }
            return false;
        }
        changed = true;
        var (disp, nextVel) = SpringSolver.Evaluate(spec, dx, vel, dt);
        pos = target + disp;
        vel = nextVel;
        if (Math.Abs(disp) < restDelta && Math.Abs(nextVel) < restSpeed)
        {
            pos = target;
            vel = 0.0;
            return false;
        }
        return true;
    }
}

/// <summary>
/// DPI-independent retained vector painters for <see cref="PresenceStack"/>:
/// 3-dot animated typing indicator pill and newcomer expanding join pulse rings.
/// </summary>
internal static class PresenceStackPainter
{
    private static readonly Stroke s_pulseStroke = new(1.5f);
    /// <summary>Paints 3 smoothly waving typing dots inside a retained <see cref="DrawingSurface"/>.</summary>
    public static void PaintTypingDots(
        DrawingContext dc,
        Rect rect,
        double phaseSeconds,
        bool fullMotion,
        Color dotColor)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f + 0.5f;
        float spacing = 5.0f;
        float radius = 1.6f;

        for (int i = 0; i < 3; i++)
        {
            var (dy, opacity) = PresenceStackMath.EvaluateTypingDot(phaseSeconds, i, fullMotion);
            float x = cx + (i - 1) * spacing;
            float y = cy + (float)dy;
            dc.FillCircle(new Point(x, y), radius, PresenceStackTokens.WithAlpha(dotColor, (float)opacity));
        }
    }

    /// <summary>
    /// Paints an expanding join pulse ring around a newcomer avatar (1:1 with <c>TKCode.Arc.PresenceStackSlot.Render</c>:
    /// radius expands from 1.0x to 1.7x outer radius while fading <c>(1 - p) * 0.8</c>).
    /// </summary>
    public static void PaintJoinPulse(
        DrawingContext dc,
        Rect rect,
        double elapsedSeconds,
        float avatarOuterRadius,
        Color ringColor)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        var (active, _, radiusScale, opacity) = PresenceStackMath.EvaluatePulseRing(elapsedSeconds);
        if (!active || opacity <= 0.005)
        {
            return;
        }

        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;
        float r = avatarOuterRadius * (float)radiusScale;
        var bounds = new Rect(cx - r, cy - r, r * 2f, r * 2f);
        dc.StrokeRoundRect(
            new RoundRect(bounds, r),
            PresenceStackTokens.WithAlpha(ringColor, (float)opacity),
            s_pulseStroke);
    }
}
