using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A small assistant character that shows what an AI is doing (1:1 port of official <c>TKCode.Arc.AiMascot</c>):
/// a soft pebble with pill eyes, a quiet analytical crescent form shade, contact shadow, and expressive companion dot.
/// Idle breathes, floats, blinks and glances around. Listening leans in with wider eyes while the dot pulses like a
/// voice level. Thinking tilts the head and looks up as the dot orbits behind and in front. Writing looks down and
/// reads along a seamless line the dot writes, then the pen lifts and returns. Done squints happily as the dot turns
/// into a 4-point sparkle. Error shakes once and shows worried brows.
/// <para>
/// Set <see cref="Status"/> from your assistant's phases; leave it <see langword="null"/> to play through every state
/// on a loop. The mascot is a fixed square of <see cref="Size"/> px (from 8 px up; below 56 px a compact framing takes
/// over). Powered by a retained <see cref="DrawingSurface"/> and a single <see cref="UIClock"/> loop with zero
/// per-frame DOM rebuilds and zero per-frame heap allocations.
/// </para>
/// </summary>
public sealed partial class AiMascot : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly AiMascotEngine _engine = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();
    private readonly List<string> _announcements = new();

    private readonly Action<DrawingSurfacePaintContext> _drawSurface;
    private readonly Action<PointerEvent> _onPointerMove;
    private readonly Action<PointerEvent> _onPointerLeave;
    private readonly Action<PointerEvent> _onClick;
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<PointerEvent> _onPagePointerDown;

    private AiMascotStatus _displayedStatus = AiMascotSamples.Tour[0].Status;
    private AiMascotStatus? _lastControlledStatus;
    private bool _hasLastControlledStatus;
    private string _accessibleLabel = string.Empty;
    private int _tourIndex;
    private double _tourElapsed;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private UIRoot? _pagePointerRoot;
    private bool _initialized;

    // Track visual prop changes across Build() calls so we invalidate paint without recreating elements.
    private (AiMascotTone Tone, Color? Body, Color? Eye, Color? Dot, bool Companion, bool Ground, float Size, ArcMotionLevel Motion, bool Paused) _lastVisualProps;

    /// <summary>Creates a mascot that plays its tour until <see cref="Status"/> is set.</summary>
    public AiMascot()
    {
        _drawSurface = PaintSurface;
        _onPointerMove = HandlePointerMove;
        _onPointerLeave = HandlePointerLeave;
        _onClick = HandleClick;
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _onPagePointerDown = HandlePagePointerDown;
        UpdateAccessibleLabel(syncDom: false);
    }

    // ------------------------------------------------------------------ Public API

    /// <summary>What the assistant is doing. Leave it <see langword="null"/> to play through every state on a loop.</summary>
    public AiMascotStatus? Status { get; set; }

    /// <summary>Width and height in px, from 24 (inline) to 160 (empty state). Below 56 the compact drawing takes over.</summary>
    public float Size { get; set; } = 96f;

    /// <summary>Where the body color comes from: the accent, the foreground ink or a muted surface with a border.</summary>
    public AiMascotTone Tone { get; set; } = AiMascotTone.Accent;

    /// <summary>Any color for the body. Overrides <see cref="Tone"/>; the eyes become a dark OKLab mix unless <see cref="EyeColor"/> is set.</summary>
    public Color? BodyColor { get; set; }

    /// <summary>Any color for the eyes, the squint and the brows.</summary>
    public Color? EyeColor { get; set; }

    /// <summary>Any color for the companion dot and the sparkle; follows body color (foreground for Soft) by default.</summary>
    public Color? DotColor { get; set; }

    /// <summary>When the eyes follow the pointer: over the mascot, anywhere in the window or never. Touch is ignored.</summary>
    public AiMascotPointerFollow FollowPointer { get; set; } = AiMascotPointerFollow.Hover;

    /// <summary>Shows the companion dot that floats, pulses, orbits, writes and becomes the done sparkle.</summary>
    public bool ShowCompanion { get; set; } = true;

    /// <summary>Shows the soft contact shadow and the writing line under the mascot (drawn only at 56 px and up).</summary>
    public bool ShowGround { get; set; } = true;

    /// <summary>Freezes the mascot on the current frame and resumes without a jump.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The assistant's name in the accessible label ("Assistant, thinking"); <see cref="AiMascotLabels.DefaultName"/> when null.</summary>
    public string? AssistantName { get; set; }

    /// <summary>Overrides the whole accessible label.</summary>
    public string? Label { get; set; }

    /// <summary>Every word the mascot says. Uses <see cref="AiMascotLabels.Default"/> when null.</summary>
    private AiMascotLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AiMascotLabels Labels
    {
        get => _labelsOverride ?? AiMascotLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }
    private AiMascotLabels EffectiveLabels =>
        _labelsOverride ?? AiMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Announces status changes in a polite live region when enabled.</summary>
    public bool Announce { get; set; }

    /// <summary>Optional duration override for the critically damped status-blend spring (default 420 ms).</summary>
    public TimeSpan? BlendDuration { get; set; }

    /// <summary>Optional per-instance motion level override (e.g. for Reduced or Off motion previews).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when the component mounts so callers can inspect or drive it programmatically.</summary>
    public Action<AiMascot>? OnReady { get; set; }

    /// <summary>Callback invoked when the self-playing tour moves to the next state.</summary>
    public Action<AiMascotStatus>? OnStatusChanged { get; set; }

    /// <summary>Raised when the self-playing tour (<see cref="Status"/> null) moves to the next state.</summary>
    public event EventHandler<AiMascotStatusChangedEventArgs>? StatusChanged;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The state shown now: <see cref="Status"/>, or the self-playing tour's state while it is null.</summary>
    public AiMascotStatus DisplayedStatus => _displayedStatus;

    /// <summary>The accessible label in use, for example "Assistant, thinking".</summary>
    public string AccessibleLabel => _accessibleLabel;

    /// <summary>Whether the drawing currently uses the compact frame (<see cref="Size"/> &lt; 56 px).</summary>
    public bool IsCompact => AiMascotEngine.FrameFor(EffectiveSize).Compact;

    /// <summary>Polite live-region announcements emitted while <see cref="Announce"/> is enabled.</summary>
    public IReadOnlyList<string> AnnouncementHistory => _announcements;

    // ------------------------------------------------------------------ Internal inspection (tests)

    internal int BuildCount { get; private set; }

    internal bool IsLooping => _timer is not null;

    internal int FramesRequested => _engine.FramesRequested;

    internal double Now => _engine.Now;

    internal double LiveMix => _engine.LiveMix;

    internal Point Gaze => _engine.Gaze;

    internal AiMascotPose CurrentPose => _engine.ComputeCurrentPose(EffectiveSize, IsFullMotion, FollowPointer);

    internal (Color Body, Color Eye, Color Dot) ResolvedColors
        => _engine.GetResolvedColors(ArcThemeManager.PeekTokens(), Tone, BodyColor, EyeColor, DotColor);

    internal double WeightOf(AiMascotStatus status) => _engine.WeightOf(status);

    // ------------------------------------------------------------------ Public programmatic helpers

    /// <summary>Restarts the self-playing tour from its first state.</summary>
    public void RestartTour()
    {
        _tourIndex = 0;
        _tourElapsed = 0;
        if (Status is null)
        {
            ShowStatusInternal(AiMascotSamples.Tour[0].Status, raiseEvent: false);
        }
    }

    /// <summary>Moves the self-playing tour on by <paramref name="seconds"/>.</summary>
    public void AdvanceTour(double seconds)
    {
        if (Status is not null || seconds <= 0.0)
        {
            return;
        }
        _tourElapsed += seconds;
        var tour = AiMascotSamples.Tour;
        while (_tourElapsed >= tour[_tourIndex].Seconds)
        {
            _tourElapsed -= tour[_tourIndex].Seconds;
            _tourIndex = (_tourIndex + 1) % tour.Length;
            ShowStatusInternal(tour[_tourIndex].Status, raiseEvent: true);
        }
    }

    /// <summary>Triggers a subtle playful squash/hop + blink tap reaction (Full motion only).</summary>
    public void TriggerTap()
    {
        _engine.TriggerTap(IsFullMotion);
        InvalidateSurface();
    }

    /// <summary>Points the eyes at <paramref name="localPoint"/> in mascot-local coordinates; null clears tracking.</summary>
    public void SetPointer(Point? localPoint)
    {
        if (FollowPointer == AiMascotPointerFollow.Never)
        {
            _engine.SetPointer(null);
            return;
        }
        _engine.SetPointer(localPoint);
    }

    /// <summary>
    /// Forwards a viewport/client-coordinate pointer position (e.g. for <see cref="AiMascotPointerFollow.Page"/> mode).
    /// Touch pointers are ignored.
    /// </summary>
    public void TrackClientPointer(Point clientPoint, PointerType pointerType = PointerType.Mouse)
    {
        if (FollowPointer == AiMascotPointerFollow.Never || pointerType == PointerType.Touch)
        {
            return;
        }
        var el = _surfaceRef.Current ?? _rootRef.Current;
        if (el is null)
        {
            return;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            return;
        }
        _engine.SetPointer(new Point(clientPoint.X - rect.Left, clientPoint.Y - rect.Top));
    }

    /// <summary>Deterministically advances the mascot by <paramref name="dt"/> seconds (frame loop &amp; tests).</summary>
    internal bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 0.1);
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            _engine.SnapForStillPose();
            return false;
        }

        if (Status is null)
        {
            AdvanceTour(dt);
        }

        bool full = motion == ArcMotionLevel.Full;
        bool needsRepaint = _engine.Step(dt, EffectiveSize, full, FollowPointer, EffectiveBlendDuration);
        if (needsRepaint)
        {
            InvalidateSurface();
        }
        return needsRepaint;
    }

    // ------------------------------------------------------------------ Lifecycle

    private float EffectiveSize => float.IsNaN(Size) || float.IsInfinity(Size) || Size < 8f ? 8f : Size;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private TimeSpan EffectiveBlendDuration
    {
        get
        {
            var d = BlendDuration ?? AiMascotTokens.DefaultBlendDuration;
            return d <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(10) : d;
        }
    }

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        SyncPagePointerHook();
        SyncLoop();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        DetachPagePointerHook();
        _engine.SetPointer(null);
    }

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? AiMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        float px = EffectiveSize;
        var motion = EffectiveMotionLevel;
        bool full = motion == ArcMotionLevel.Full;

        // Sync controlled vs tour status.
        if (!_initialized)
        {
            _initialized = true;
            _hasLastControlledStatus = true;
            _lastControlledStatus = Status;
            if (Status is { } initial)
            {
                _displayedStatus = initial;
                _engine.ShowStatus(initial, fullMotion: false, EffectiveBlendDuration);
            }
            else
            {
                _tourIndex = 0;
                _tourElapsed = 0;
                _displayedStatus = AiMascotSamples.Tour[0].Status;
                _engine.ShowStatus(_displayedStatus, fullMotion: false, EffectiveBlendDuration);
            }
            UpdateAccessibleLabel(syncDom: false);
        }
        else if (!_hasLastControlledStatus || _lastControlledStatus != Status)
        {
            _hasLastControlledStatus = true;
            _lastControlledStatus = Status;
            if (Status is { } controlled)
            {
                ShowStatusInternal(controlled, raiseEvent: false, syncDom: false);
            }
            else
            {
                _tourIndex = 0;
                _tourElapsed = 0;
                ShowStatusInternal(AiMascotSamples.Tour[0].Status, raiseEvent: false, syncDom: false);
            }
        }

        if (!full)
        {
            _engine.SnapForStillPose();
        }

        if (FollowPointer == AiMascotPointerFollow.Never)
        {
            _engine.SetPointer(null);
        }

        UpdateAccessibleLabel(syncDom: false);

        var visualProps = (Tone, BodyColor, EyeColor, DotColor, ShowCompanion, ShowGround, px, motion, IsPaused);
        if (visualProps != _lastVisualProps)
        {
            _lastVisualProps = visualProps;
            _engine.InvalidatePalette();
            if (IsMounted)
            {
                InvalidateSurface();
            }
        }

        if (IsMounted)
        {
            SyncPagePointerHook();
            SyncLoop();
        }

        bool compact = AiMascotEngine.FrameFor(px).Compact;
        string sizeStyle = FormattableString.Invariant(
            $"width:{px:0.##}px;height:{px:0.##}px;min-width:{px:0.##}px;min-height:{px:0.##}px;max-width:{px:0.##}px;max-height:{px:0.##}px;");
        string statusKey = StatusKey(_displayedStatus);

        var surface = new DrawingSurface(_drawSurface)
        {
            Ref = _surfaceRef,
            Width = px,
            Height = px,
            ClipToBounds = false,
            Class = "block shrink-0",
            Style = sizeStyle,
            OnPointerMove = _onPointerMove,
            OnPointerLeave = _onPointerLeave,
            OnClick = _onClick,
        };
        surface.Attributes["data-slot"] = "arc-ai-mascot-stage";
        surface.Attributes["data-status"] = statusKey;
        surface.AriaLabel = _accessibleLabel;

        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only pointer-events-none",
            Style = "position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap;",
        };
        announcer.Attributes["data-slot"] = "arc-ai-mascot-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        if (_announcements.Count > 0)
        {
            announcer.Attributes["aria-label"] = _announcements[_announcements.Count - 1];
        }

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Image,
            AriaLabel = _accessibleLabel,
            Style = sizeStyle,
            Children = [surface, announcer],
        };
        root.Attributes["data-status"] = statusKey;
        root.Attributes["data-compact"] = compact ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-ai-mascot",
            "relative inline-flex items-center justify-center shrink-0 select-none",
            Class,
            Rest);
    }

    // ------------------------------------------------------------------ Frame loop & Theme/Pointer hooks

    private bool ShouldRunLoop()
    {
        if (!IsMounted || IsPaused || Root?.Clock is null)
        {
            return false;
        }
        return EffectiveMotionLevel switch
        {
            ArcMotionLevel.Full => true,
            ArcMotionLevel.Reduced => Status is null, // Tour advances in place under Reduced; fixed status holds still.
            _ => false, // MotionLevel.Off stops the clock cleanly.
        };
    }

    private void SyncLoop()
    {
        if (!ShouldRunLoop())
        {
            StopLoop();
            return;
        }
        if (_timer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!ShouldRunLoop() || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, SyncLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.2)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        Step(dt);

        if (ShouldRunLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
    }

    private void HandleThemeChanged(ArcThemeState next)
    {
        if (!IsMounted)
        {
            return;
        }
        _engine.InvalidatePalette();
        if (!IsFullMotion)
        {
            _engine.SnapForStillPose();
        }
        SyncLoop();
        InvalidateSurface();
    }

    private void SyncPagePointerHook()
    {
        var want = IsMounted && FollowPointer == AiMascotPointerFollow.Page ? Root : null;
        if (ReferenceEquals(want, _pagePointerRoot))
        {
            return;
        }
        DetachPagePointerHook();
        _pagePointerRoot = want;
        if (_pagePointerRoot is not null)
        {
            _pagePointerRoot.Input.PreviewPointerDown += _onPagePointerDown;
        }
    }

    private void DetachPagePointerHook()
    {
        if (_pagePointerRoot is not null)
        {
            _pagePointerRoot.Input.PreviewPointerDown -= _onPagePointerDown;
            _pagePointerRoot = null;
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (FollowPointer == AiMascotPointerFollow.Never || e.PointerType == PointerType.Touch)
        {
            return;
        }
        TrackClientPointer(e.Position, e.PointerType);
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (FollowPointer == AiMascotPointerFollow.Hover)
        {
            _engine.SetPointer(null);
        }
    }

    private void HandlePagePointerDown(PointerEvent e)
    {
        if (FollowPointer == AiMascotPointerFollow.Page && e.PointerType != PointerType.Touch)
        {
            TrackClientPointer(e.Position, e.PointerType);
        }
    }

    private void HandleClick(PointerEvent e)
    {
        _engine.TriggerTap(IsFullMotion);
        if (Status is null)
        {
            var tour = AiMascotSamples.Tour;
            _tourIndex = (_tourIndex + 1) % tour.Length;
            _tourElapsed = 0;
            ShowStatusInternal(tour[_tourIndex].Status, raiseEvent: true);
        }
        InvalidateSurface();
    }

    // ------------------------------------------------------------------ Status, Accessibility & Paint

    private void ShowStatusInternal(AiMascotStatus status, bool raiseEvent, bool syncDom = true)
    {
        var previous = _displayedStatus;
        _engine.ShowStatus(status, IsFullMotion, EffectiveBlendDuration);
        if (previous == status)
        {
            return;
        }

        _displayedStatus = status;
        UpdateAccessibleLabel(syncDom);

        if (Announce)
        {
            _announcements.Add(_accessibleLabel);
            if (syncDom && _announcerRef.Current is { } announcerEl)
            {
                announcerEl.SetAttributeOverride("aria-label", _accessibleLabel);
            }
        }

        if (syncDom)
        {
            string key = StatusKey(status);
            _rootRef.Current?.SetAttributeOverride("data-status", key);
            _surfaceRef.Current?.SetAttributeOverride("data-status", key);
            InvalidateSurface();
        }

        if (raiseEvent)
        {
            OnStatusChanged?.Invoke(status);
            StatusChanged?.Invoke(this, new AiMascotStatusChangedEventArgs(status, previous));
        }
    }

    private void UpdateAccessibleLabel(bool syncDom)
    {
        var labels = EffectiveLabels;
        string name = string.IsNullOrWhiteSpace(AssistantName) ? labels.DefaultName : AssistantName!;
        string next = string.IsNullOrWhiteSpace(Label)
            ? labels.Label(name, labels.StatusWord(_displayedStatus))
            : Label!;

        if (string.Equals(_accessibleLabel, next, StringComparison.Ordinal))
        {
            return;
        }
        _accessibleLabel = next;
        if (syncDom)
        {
            _rootRef.Current?.SetAttributeOverride("aria-label", next);
            _surfaceRef.Current?.SetAttributeOverride("aria-label", next);
        }
    }

    private void InvalidateSurface()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _engine.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            ArcThemeManager.PeekTokens(),
            EffectiveSize,
            Tone,
            BodyColor,
            EyeColor,
            DotColor,
            FollowPointer,
            ShowCompanion,
            ShowGround,
            IsFullMotion);
    }

    private static string StatusKey(AiMascotStatus status) => status switch
    {
        AiMascotStatus.Listening => "listening",
        AiMascotStatus.Thinking => "thinking",
        AiMascotStatus.Writing => "writing",
        AiMascotStatus.Done => "done",
        AiMascotStatus.Error => "error",
        _ => "idle",
    };
}
