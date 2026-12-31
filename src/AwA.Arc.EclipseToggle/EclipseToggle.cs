using System;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.EclipseToggle;

/// <summary>
/// Interactive solar-eclipse dark/light theme toggle featuring a real-time 3D normal-mapped rolling cratered Moon,
/// soft-neumorphic recessed pill track, dynamic solar bloom, burnt-orange sunrise crescent, volumetric eclipse corona,
/// colour-batched bidirectional swirling spiral particle comets, and a 266-star field.
/// Supports click/tap, real-time pointer drag scrubbing with snap-back or flick commit, and keyboard control
/// with zero per-frame DOM rebuilds (<see cref="DrawingSurfaceElement.InvalidatePaint"/> only).
/// </summary>
public sealed partial class EclipseToggle : Component
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private const float DragActivationPixels = 4f;

    private readonly Ref<Element> _surfaceRef = new();
    private readonly EclipseVortexEngine _engine = new();
    private readonly EclipseToggleRenderer _renderer = new();
    private Action<DrawingSurfacePaintContext>? _drawSurface;
    private Action? _onFrame;

    private bool _initialized;
    private bool _lastPropIsDark;
    private bool _hasLastPropIsDark;
    private bool _isFocused;
    private bool _focusVisible;
    private bool _suppressFocusRingOnPointerDown;
    private bool _isHovered;

    // Pointer drag/scrub state
    private long _dragPointerId = -1;
    private Point _pointerDownPos;
    private double _dragStartProgress;
    private double _lastDragProgress;
    private double _dragVelocity;
    private TimeSpan _lastDragTime;
    private bool _dragActivated;

    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private int _buildCount;

    // --- Public API ---

    /// <summary>Current dark-mode state. Set <c>true</c> for total solar eclipse (Dark) or <c>false</c> for Light.</summary>
    public bool IsDark { get; set; }

    /// <summary>Invoked whenever the user commits a toggle between Light (<c>false</c>) and Dark (<c>true</c>).</summary>
    public Action<bool>? IsDarkChanged { get; set; }

    /// <summary>Optional detailed callback invoked on toggle commit with the full <see cref="EclipseToggleState"/>.</summary>
    public Action<EclipseToggleState>? OnChanged { get; set; }

    /// <summary>When <c>true</c>, toggling also updates <see cref="ArcThemeManager"/> appearance between Light and Dark.</summary>
    public bool SyncArcTheme { get; set; }

    /// <summary>Disables pointer and keyboard interaction when <c>true</c>.</summary>
    public bool Disabled { get; set; }

    /// <summary>
    /// Presentation mode: <see cref="EclipseToggleMode.Stage"/> renders the full atmospheric sky backdrop,
    /// starfield, and full-stage vortex matching the reference video; <see cref="EclipseToggleMode.Compact"/>
    /// sizes directly around the recessed pill toggle.
    /// </summary>
    public EclipseToggleMode Mode { get; set; } = EclipseToggleMode.Stage;

    /// <summary>Optional explicit outer component width in logical pixels.</summary>
    public float Width { get; set; }

    /// <summary>Optional explicit outer component height in logical pixels.</summary>
    public float Height { get; set; }

    /// <summary>Optional explicit recessed pill track width in logical pixels (defaults proportionally to viewport).</summary>
    public float TrackWidth { get; set; }

    /// <summary>Optional explicit recessed pill track height in logical pixels (defaults proportionally to viewport).</summary>
    public float TrackHeight { get; set; }

    /// <summary>Accessible switch label announced by assistive technologies.</summary>
    public string Label { get; set; } = EclipseToggleDefaults.DefaultLabel;

    /// <summary>Optional extra CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched attributes forwarded to the root container.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Diagnostics & Inspection Properties ---

    /// <summary>Number of times <see cref="Build"/> executed (remains constant during 60fps animation).</summary>
    public int BuildCount => _buildCount;

    /// <summary>Current normalized Moon slide progress in <c>[0, 1]</c> (0 = Light left, 1 = Dark eclipse right).</summary>
    public double CurrentProgress => _engine.Progress;

    /// <summary>Current logical dark-mode state of the toggle.</summary>
    public bool CurrentIsDark => _engine.IsDark;

    /// <summary>Current sky darkness factor in <c>[0, 1]</c>.</summary>
    public double CurrentSkyDarkness => _engine.SkyDarkness;

    /// <summary>Current sunrise orange warmth factor in <c>[0, 1]</c>.</summary>
    public double CurrentSunriseWarmth => _engine.SunriseWarmth;

    /// <summary>Current solar eclipse corona intensity.</summary>
    public double CurrentCoronaIntensity => _engine.CoronaIntensity;

    /// <summary>Number of currently active swirling vortex particles.</summary>
    public int ActiveParticleCount => _engine.ActiveParticleCount;

    /// <summary>Returns an immutable snapshot of the live visual and logical state.</summary>
    public EclipseToggleState GetState() => _engine.CaptureState();

    /// <summary>Programmatically toggles between Light and Dark with the full solar eclipse animation.</summary>
    public void Toggle()
    {
        if (Disabled) return;
        SetDarkInternal(!_engine.IsDark, notify: true);
    }

    /// <summary>Programmatically sets the toggle to Dark (<c>true</c>) or Light (<c>false</c>).</summary>
    public void SetDark(bool isDark)
    {
        SetDarkInternal(isDark, notify: true);
    }

    /// <summary>Imperatively advances the simulation by <paramref name="dtSeconds"/> (useful for deterministic frame capture and tests).</summary>
    public void StepSimulation(double dtSeconds)
    {
        EnsureInitialized();
        if (_engine.Step(dtSeconds, IsFullMotion))
        {
            InvalidateSurface();
        }
    }

    /// <summary>Simulation engine (exposed to tests for deterministic frame capture).</summary>
    internal EclipseVortexEngine Engine => _engine;

    /// <summary>Compositor renderer (exposed to tests for brush-cache verification).</summary>
    internal EclipseToggleRenderer Renderer => _renderer;

    private static bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopLoop();
        if (_dragPointerId >= 0)
        {
            _surfaceRef.Current?.ReleasePointerCapture(_dragPointerId);
            _dragPointerId = -1;
        }
        _renderer.Dispose();
    }

    private void EnsureInitialized()
    {
        if (!_initialized)
        {
            _initialized = true;
            bool initialDark = SyncArcTheme ? (ArcThemeManager.Peek().Appearance == ArcAppearance.Dark || IsDark) : IsDark;
            _lastPropIsDark = IsDark;
            _hasLastPropIsDark = true;
            _engine.Initialize(initialDark);
        }
        else if (_hasLastPropIsDark && _lastPropIsDark != IsDark)
        {
            _lastPropIsDark = IsDark;
            _engine.SetDark(IsDark, IsFullMotion);
            EnsureLoopOrStop();
            InvalidateSurface();
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        EnsureInitialized();
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;

        UseEffect(() =>
        {
            EnsureLoopOrStop();
            return null;
        }, fullMotion, IsDark, Mode);

        bool explicitW = float.IsFinite(Width) && Width > 0f;
        bool explicitH = float.IsFinite(Height) && Height > 0f;
        float resolvedW = explicitW ? Math.Clamp(Width, 64f, 2560f) : 0f;
        float resolvedH = explicitH ? Math.Clamp(Height, 32f, 1600f) : 0f;

        var surface = new DrawingSurface(_drawSurface ??= DrawSurface)
        {
            Ref = _surfaceRef,
            Measure = (!explicitW || !explicitH)
                ? ctx => MeasureSurface(ctx, explicitW ? resolvedW : (float?)null, explicitH ? resolvedH : (float?)null)
                : null,
            Width = explicitW ? resolvedW : null,
            Height = explicitH ? resolvedH : null,
            ClipToBounds = Mode == EclipseToggleMode.Stage,
            TabIndex = Disabled ? null : 0,
            Class = Disabled
                ? "block w-full h-full outline-none cursor-not-allowed opacity-60"
                : "block w-full h-full outline-none cursor-pointer",
            Style = BuildSurfaceStyle(explicitW, explicitH, resolvedW, resolvedH),
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
            OnKeyDown = OnSurfaceKeyDown,
            OnFocus = _ =>
            {
                _isFocused = true;
                _focusVisible = !_suppressFocusRingOnPointerDown;
                _suppressFocusRingOnPointerDown = false;
                InvalidateSurface();
            },
            OnBlur = _ => { _isFocused = false; _focusVisible = false; InvalidateSurface(); },
        };
        surface.Attributes["data-slot"] = "arc-eclipse-toggle-canvas";
        surface.Attributes["role"] = "switch";
        surface.Attributes["aria-checked"] = _engine.IsDark ? "true" : "false";
        surface.Attributes["aria-label"] = string.IsNullOrWhiteSpace(Label) ? EclipseToggleDefaults.DefaultLabel : Label;
        if (Disabled) surface.Attributes["aria-disabled"] = "true";

        var rootStyle = BuildRootStyle(explicitW, explicitH, resolvedW, resolvedH);
        var root = new Div
        {
            Style = rootStyle,
            Children = [surface],
        };
        root.Attributes["data-slot"] = "arc-eclipse-toggle";
        root.Attributes["data-mode"] = Mode == EclipseToggleMode.Stage ? "stage" : "compact";
        root.Attributes["data-state"] = _engine.IsDark ? "dark" : "light";
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn(
            Mode == EclipseToggleMode.Stage
                ? "relative inline-flex overflow-hidden select-none"
                : "relative inline-flex select-none",
            root.Class.Text,
            Class);
        return root;
    }

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx, float? explicitW, float? explicitH)
    {
        if (Mode == EclipseToggleMode.Compact)
        {
            float th = float.IsFinite(TrackHeight) && TrackHeight > 0f
                ? TrackHeight
                : (float.IsFinite(TrackWidth) && TrackWidth > 0f
                    ? TrackWidth / EclipseToggleDefaults.TrackAspectRatio
                    : EclipseToggleDefaults.DefaultCompactTrackHeight);
            float tw = float.IsFinite(TrackWidth) && TrackWidth > 0f
                ? TrackWidth
                : th * EclipseToggleDefaults.TrackAspectRatio;
            // Small exterior margin so the corona and rim glow breathe cleanly
            float w = explicitW ?? MathF.Ceiling(tw / 0.84f);
            float h = explicitH ?? MathF.Ceiling(th / 0.84f);
            return new Size(w, h);
        }

        float availW = explicitW
            ?? (ctx.Constraints.Width.IsDefinite && ctx.Constraints.Width.Value > 0f
                ? Math.Clamp(ctx.Constraints.Width.Value, 220f, 1920f)
                : EclipseToggleDefaults.DefaultStageWidth);
        float availH = explicitH ?? MathF.Round(availW * (3f / 4f));
        return new Size(availW, MathF.Max(180f, availH));
    }

    private static string? BuildSurfaceStyle(bool explicitW, bool explicitH, float w, float h)
    {
        if (!explicitW && !explicitH) return "width: 100%; height: 100%;";
        var sb = new StringBuilder();
        if (explicitW) sb.Append(CultureInfo.InvariantCulture, $"width: {w:0.##}px;");
        if (explicitH) sb.Append(CultureInfo.InvariantCulture, $" height: {h:0.##}px;");
        return sb.ToString();
    }

    private static string? BuildRootStyle(bool explicitW, bool explicitH, float w, float h)
    {
        if (!explicitW && !explicitH) return null;
        var sb = new StringBuilder();
        if (explicitW) sb.Append(CultureInfo.InvariantCulture, $"width: {w:0.##}px;");
        if (explicitH) sb.Append(CultureInfo.InvariantCulture, $" height: {h:0.##}px;");
        return sb.ToString();
    }

    private EclipseToggleLayout ComputeLayout(Rect box)
        => EclipseToggleLayout.Compute(box, Mode, TrackWidth, TrackHeight);

    private void DrawSurface(DrawingSurfacePaintContext ctx)
    {
        var layout = ComputeLayout(ctx.ContentBox);
        _renderer.Draw(ctx.DrawingContext, layout, _engine, Mode, _focusVisible, _isHovered);
    }

    // --- Pointer Interaction: Click, Smooth Scrubbing Drag, Velocity Flick, & Snap-Back ---

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (Disabled || e.Button != PointerButtons.Left || _surfaceRef.Current is not { } el) return;
        EnsureInitialized();

        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f || rect.Height <= 1f) return;
        var box = new Rect(0f, 0f, rect.Width, rect.Height);
        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        var layout = ComputeLayout(box);

        // Allow interacting anywhere on the pill track (plus generous hit padding in Stage mode)
        var hitRect = layout.TrackRect.Inflate(layout.TrackRect.Height * 0.14f);
        if (!hitRect.Contains(local)) return;

        e.PreventDefault();
        _focusVisible = false;
        _suppressFocusRingOnPointerDown = true;
        el.Focus();
        _suppressFocusRingOnPointerDown = false;

        _dragPointerId = e.PointerId;
        _pointerDownPos = local;
        _dragStartProgress = _engine.Progress;
        _lastDragProgress = _dragStartProgress;
        _dragVelocity = 0.0;
        _lastDragTime = Root?.Clock?.Now ?? TimeSpan.Zero;
        _dragActivated = false;

        el.SetPointerCapture(e.PointerId);
        EnsureLoopOrStop();
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f || rect.Height <= 1f) return;
        var box = new Rect(0f, 0f, rect.Width, rect.Height);
        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        var layout = ComputeLayout(box);

        if (_dragPointerId != e.PointerId)
        {
            bool nowHovered = !Disabled && layout.TrackRect.Inflate(layout.TrackRect.Height * 0.10f).Contains(local);
            if (nowHovered != _isHovered)
            {
                _isHovered = nowHovered;
                InvalidateSurface();
            }
            return;
        }

        float dx = local.X - _pointerDownPos.X;
        float dy = local.Y - _pointerDownPos.Y;
        if (!_dragActivated && (dx * dx + dy * dy) >= DragActivationPixels * DragActivationPixels)
        {
            _dragActivated = true;
            _engine.BeginDrag();
        }

        if (!_dragActivated) return;

        float travel = MathF.Max(1f, layout.RightCx - layout.LeftCx);
        double nextProgress = Math.Clamp(_dragStartProgress + dx / travel, 0.0, 1.0);

        var now = Root?.Clock?.Now ?? TimeSpan.Zero;
        double dt = (now - _lastDragTime).TotalSeconds;
        if (dt > 0.002 && dt < 0.25)
        {
            double instVel = (nextProgress - _lastDragProgress) / dt;
            _dragVelocity = _dragVelocity * 0.55 + instVel * 0.45;
        }
        _lastDragProgress = nextProgress;
        _lastDragTime = now;

        _engine.UpdateDrag(nextProgress);
        EnsureLoopOrStop();
        InvalidateSurface();
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;

        if (!_dragActivated)
        {
            // Clean tap/click -> toggle state with full solar eclipse / sunrise animation
            SetDarkInternal(!_engine.IsDark, notify: true);
            return;
        }

        // Drag release: commit if past 50% threshold OR flicked with decisive horizontal velocity!
        double p = _engine.Progress;
        bool commitDark;
        if (_dragVelocity > 0.85) commitDark = true;
        else if (_dragVelocity < -0.85) commitDark = false;
        else commitDark = p >= 0.5;

        bool changed = _engine.EndDrag(commitDark, IsFullMotion);
        SyncAttributesAndLoop(commitDark, notify: changed);
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;

        if (_dragActivated)
        {
            _engine.EndDrag(_engine.IsDark, IsFullMotion);
            EnsureLoopOrStop();
            InvalidateSurface();
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (_isHovered)
        {
            _isHovered = false;
            InvalidateSurface();
        }
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (Disabled) return;
        if (!_focusVisible && _isFocused)
        {
            _focusVisible = true;
            InvalidateSurface();
        }
        switch (e.Key)
        {
            case " ":
            case "Enter":
                e.PreventDefault();
                Toggle();
                break;
            case "ArrowRight":
                e.PreventDefault();
                SetDarkInternal(true, notify: true);
                break;
            case "ArrowLeft":
                e.PreventDefault();
                SetDarkInternal(false, notify: true);
                break;
        }
    }

    private void SetDarkInternal(bool isDark, bool notify)
    {
        EnsureInitialized();
        bool changed = _engine.IsDark != isDark;
        _engine.SetDark(isDark, IsFullMotion);
        SyncAttributesAndLoop(isDark, notify: notify && changed);
    }

    private void SyncAttributesAndLoop(bool isDark, bool notify)
    {
        if (notify)
        {
            if (SyncArcTheme)
            {
                ArcTheme.Apply(t => t.Dark(isDark));
            }
            IsDarkChanged?.Invoke(isDark);
            OnChanged?.Invoke(_engine.CaptureState());
        }
        EnsureLoopOrStop();
        InvalidateSurface();
    }

    // --- 60fps Animation Loop (Zero DOM Rebuilds: InvalidatePaint only!) ---

    private void EnsureLoopOrStop()
    {
        bool fullMotion = IsFullMotion;
        if (!fullMotion)
        {
            _engine.SnapAll();
            StopLoop();
            InvalidateSurface();
            return;
        }
        if (!_engine.NeedsAnimation(fullMotion))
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
        if (!IsMounted || Root?.Clock is not { } clock) return;

        // Do not wake the page just to twinkle stars in an invisible demo.
        // Finish active transitions and keep pointer capture responsive.
        if (DemoViewport.Enabled && _dragPointerId < 0 && !_engine.HasActiveTransition() &&
            (_viewport ??= new(_surfaceRef, EnsureLoopOrStop)).WaitIfHidden(Root))
            return;

        bool fullMotion = IsFullMotion;
        var now = clock.Now;
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : 1.0 / 60.0;
        _lastFrameTime = now;
        _hasLastFrameTime = true;

        if (dt < 0.0) dt = 1.0 / 60.0;
        if (_engine.Step(dt, fullMotion))
        {
            InvalidateSurface();
        }

        if (_engine.NeedsAnimation(fullMotion))
        {
            _loopTimer = clock.Schedule(FrameInterval, _onFrame ??= OnFrame);
        }
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastFrameTime = false;
    }

    private void InvalidateSurface()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }
}
