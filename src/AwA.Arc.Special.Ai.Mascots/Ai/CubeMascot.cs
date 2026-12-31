using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An isometric cube character that shows what an assistant is doing (Arc cube mascot), drawn from real 3D math:
/// a rounded silhouette, three faces shaded by how they face the upper-left light in OKLab space, subtle top-ridge
/// specular bevels, and an expressive face painted on the front side through its projected affine plane.
/// <para>
/// Idle tilts, floats, glances and blinks; thinking turns the cube a quarter turn in eased steps while the face fades
/// onto the arriving side; writing tips the face down while lines print onto the ground in front of it; done dips once
/// and settles with a happy squint and a twinkling sparkle; error shakes once and stops the loop once settled. Status
/// changes blend smoothly from the pose on screen over 420ms (240ms into error). Leave <see cref="Status"/> unset and
/// the cube plays through every state on a loop.
/// </para>
/// <para>
/// Rendered via a retained <see cref="DrawingSurface"/> driven by <see cref="UIClock"/> and
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with strictly zero per-frame DOM rebuilds.
/// </para>
/// </summary>
public sealed partial class CubeMascot : Component
{
    /// <summary>The default square size in logical pixels (96px).</summary>
    public const float DefaultSize = 96f;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private CubeMascotEngine? _engine;
    private Ref<Element>? _rootRef;
    private Ref<Element>? _surfaceRef;

    private CubeMascotEngine EnsureEngine()
    {
        if (_engine is null)
        {
            var e = new CubeMascotEngine();
            if (_status is not null) e.SetRequestedStatus(_status);
            if (_size != DefaultSize) e.SetSize(_size);
            if (!_showsGround) e.SetShowsGround(_showsGround);
            if (_isPaused) e.SetPaused(_isPaused);
            if (!_enablePointerInteraction) e.SetPointerEnabled(_enablePointerInteraction);
            _engine = e;
        }
        return _engine;
    }

    protected override bool PropsEqual(Component other) => other is CubeMascot o
        && _status == o._status
        && _size == o._size
        && _bodyColor == o._bodyColor
        && _faceColor == o._faceColor
        && _topColor == o._topColor
        && _frontColor == o._frontColor
        && _sideColor == o._sideColor
        && _lineColor == o._lineColor
        && _shadowColor == o._shadowColor
        && _sparkleColor == o._sparkleColor
        && _showsGround == o._showsGround
        && _isPaused == o._isPaused
        && _enablePointerInteraction == o._enablePointerInteraction
        && string.Equals(_assistantName, o._assistantName, StringComparison.Ordinal)
        && string.Equals(_accessibleName, o._accessibleName, StringComparison.Ordinal)
        && _announce == o._announce
        && ReferenceEquals(_labels, o._labels)
        && _motionLevelOverride == o._motionLevelOverride
        && OnStatusChanged == o.OnStatusChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && string.Equals(Style, o.Style, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (CubeMascot)other;
        Status = o._status;
        Size = o._size;
        BodyColor = o._bodyColor;
        FaceColor = o._faceColor;
        TopColor = o._topColor;
        FrontColor = o._frontColor;
        SideColor = o._sideColor;
        LineColor = o._lineColor;
        ShadowColor = o._shadowColor;
        SparkleColor = o._sparkleColor;
        ShowsGround = o._showsGround;
        IsPaused = o._isPaused;
        EnablePointerInteraction = o._enablePointerInteraction;
        AssistantName = o._assistantName;
        AccessibleName = o._accessibleName;
        Announce = o._announce;
        if (!ReferenceEquals(_labels, o._labels))
        {
            _labels = o._labels;
            if (IsMounted) SyncRootAttributes();
        }
        MotionLevelOverride = o._motionLevelOverride;
        OnStatusChanged = o.OnStatusChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Style = o.Style;
        Rest = o.Rest;
    }

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<PointerEvent>? _pointerMoveDelegate;
    private Action<PointerEvent>? _pointerLeaveDelegate;
    private Action<PointerEvent>? _pointerDownDelegate;
    private Action? _tickDelegate;

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClockNow;
    private bool _hasClockNow;
    private bool _readyFired;
    private int _paintCount;

    private CubeMascotStatus? _status;
    private float _size = DefaultSize;
    private Color? _bodyColor;
    private Color? _faceColor;
    private Color? _topColor;
    private Color? _frontColor;
    private Color? _sideColor;
    private Color? _lineColor;
    private Color? _shadowColor;
    private Color? _sparkleColor;
    private bool _showsGround = true;
    private bool _isPaused;
    private bool _enablePointerInteraction = true;
    private string _assistantName = "Assistant";
    private string? _accessibleName;
    private bool _announce;
    private CubeMascotLabels? _labels;
    private ArcMotionLevel? _motionLevelOverride;

    private ArcDesignTokens? _lastThemeTokens;
    private bool _colorsDirty = true;

    /// <summary>
    /// What the assistant is doing. Leave it unset (<c>null</c>) and the cube plays through idle, thinking, writing,
    /// done, and error on a loop; <see cref="StatusChanged"/> and <see cref="OnStatusChanged"/> report each step.
    /// </summary>
    public CubeMascotStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value)
            {
                return;
            }
            _status = value;
            bool changed = _engine is not null && _engine.SetRequestedStatus(value);
            if (IsMounted)
            {
                if (_engine is null)
                {
                    changed = EnsureEngine().SetRequestedStatus(value);
                }
                if (changed)
                {
                    SyncRootAttributes();
                }
                InvalidateSurface();
                EnsureLoop();
            }
        }
    }

    /// <summary>
    /// Width and height in logical pixels, from 24 (inline next to a message) to 160+ (empty state). Below 56px a
    /// compact drawing takes over: a larger cube in the frame, bolder eyes, no mouth, shadow, or printed lines.
    /// Non-finite or non-positive values coerce to <see cref="DefaultSize"/> (96).
    /// </summary>
    public float Size
    {
        get => _size;
        set
        {
            float clean = float.IsFinite(value) && value > 0f ? value : DefaultSize;
            if (_size == clean)
            {
                return;
            }
            _size = clean;
            _engine?.SetSize(clean);
            if (IsMounted)
            {
                if (_surfaceRef?.Current is DrawingSurfaceElement surface)
                {
                    surface.SetStyleOverride("width", FormattableString.Invariant($"{clean:0.##}px"));
                    surface.SetStyleOverride("height", FormattableString.Invariant($"{clean:0.##}px"));
                    surface.InvalidateLayout();
                }
                SyncRootAttributes();
                InvalidateSurface();
            }
        }
    }

    /// <summary>The cube's body color; when null, uses the theme's <c>Accent</c>. Top and shaded side are mixed in OKLab.</summary>
    public Color? BodyColor
    {
        get => _bodyColor;
        set => SetColorProperty(ref _bodyColor, value);
    }

    /// <summary>The color of the eyes, brows, and mouth; when null, uses the theme's <c>AccentForeground</c>.</summary>
    public Color? FaceColor
    {
        get => _faceColor;
        set => SetColorProperty(ref _faceColor, value);
    }

    /// <summary>Overrides the top face's shading anchor; null mixes <see cref="BodyColor"/> toward white.</summary>
    public Color? TopColor
    {
        get => _topColor;
        set => SetColorProperty(ref _topColor, value);
    }

    /// <summary>Overrides the front face's shading anchor; null uses <see cref="BodyColor"/> (shaded slightly in dark mode).</summary>
    public Color? FrontColor
    {
        get => _frontColor;
        set => SetColorProperty(ref _frontColor, value);
    }

    /// <summary>Overrides the shaded side's anchor; null mixes <see cref="BodyColor"/> toward black.</summary>
    public Color? SideColor
    {
        get => _sideColor;
        set => SetColorProperty(ref _sideColor, value);
    }

    /// <summary>Overrides the color of printed writing lines; null uses the theme's <c>TextMuted</c>.</summary>
    public Color? LineColor
    {
        get => _lineColor;
        set => SetColorProperty(ref _lineColor, value);
    }

    /// <summary>Overrides the contact shadow color; null uses the theme's calibrated shadow tone.</summary>
    public Color? ShadowColor
    {
        get => _shadowColor;
        set => SetColorProperty(ref _shadowColor, value);
    }

    /// <summary>Overrides the done sparkle color; null uses the theme's <c>Accent</c>.</summary>
    public Color? SparkleColor
    {
        get => _sparkleColor;
        set => SetColorProperty(ref _sparkleColor, value);
    }

    /// <summary>Draws the contact shadow and the lines printed while writing (at 56px and up). Default <c>true</c>.</summary>
    public bool ShowsGround
    {
        get => _showsGround;
        set
        {
            if (_showsGround == value)
            {
                return;
            }
            _showsGround = value;
            _engine?.SetShowsGround(value);
            if (IsMounted)
            {
                InvalidateSurface();
            }
        }
    }

    /// <summary>Freezes the cube on its current frame and stops the animation clock until unpaused.</summary>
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
            _engine?.SetPaused(value);
            if (IsMounted)
            {
                EnsureLoop();
            }
        }
    }

    /// <summary>Enables subtle pointer hover gaze/tilt tracking and tap impulse feedback. Default <c>true</c>.</summary>
    public bool EnablePointerInteraction
    {
        get => _enablePointerInteraction;
        set
        {
            if (_enablePointerInteraction == value)
            {
                return;
            }
            _enablePointerInteraction = value;
            _engine?.SetPointerEnabled(value);
            if (IsMounted)
            {
                InvalidateSurface();
                EnsureLoop();
            }
        }
    }

    /// <summary>The assistant's name, used in the accessible label ("Assistant, thinking").</summary>
    public string AssistantName
    {
        get => _assistantName;
        set
        {
            if (string.Equals(_assistantName, value, StringComparison.Ordinal))
            {
                return;
            }
            _assistantName = value;
            if (IsMounted)
            {
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Overrides the entire accessible label; null builds it from <see cref="AssistantName"/> and <see cref="EffectiveStatus"/>.</summary>
    public string? AccessibleName
    {
        get => _accessibleName;
        set
        {
            if (string.Equals(_accessibleName, value, StringComparison.Ordinal))
            {
                return;
            }
            _accessibleName = value;
            if (IsMounted)
            {
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Announces status changes in a polite live region (<c>aria-live="polite"</c>). Default <c>false</c>.</summary>
    public bool Announce
    {
        get => _announce;
        set
        {
            if (_announce == value)
            {
                return;
            }
            _announce = value;
            if (IsMounted)
            {
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Localized status words and label pattern for accessibility.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public CubeMascotLabels Labels
    {
        get => _labels ?? CubeMascotLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value))
            {
                return;
            }
            _labels = value;
            if (IsMounted)
            {
                SyncRootAttributes();
            }
        }
    }

    /// <summary>Optional motion level override (Full / Reduced / Off); null follows <see cref="ArcThemeManager.MotionLevel"/>.</summary>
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
                EnsureEngine().SetMotionLevel(EffectiveMotionLevel);
                InvalidateSurface();
                EnsureLoop();
            }
        }
    }

    /// <summary>Callback invoked when the self-playing loop (when <see cref="Status"/> is null) advances to the next status.</summary>
    public Action<CubeMascotStatus>? OnStatusChanged { get; set; }

    /// <summary>Event raised when the self-playing loop moves to the next state.</summary>
    public event EventHandler<CubeMascotStatusChangedEventArgs>? StatusChanged;

    /// <summary>Callback invoked once mounted so demos and tests can inspect or drive the mascot imperatively.</summary>
    public Action<CubeMascot>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS style declarations merged onto the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Read-Only State & Commands

    /// <summary>The status the cube currently shows: <see cref="Status"/>, or the active self-play step while unset.</summary>
    public CubeMascotStatus EffectiveStatus => _engine is not null ? _engine.EffectiveStatus : (_status ?? CubeMascotSamples.StatusAt(0));

    private CubeMascotLabels EffectiveLabels =>
        _labels ?? CubeMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Resolved accessible name built from <see cref="AccessibleName"/> or <see cref="Labels"/>.</summary>
    public string SpokenName => string.IsNullOrEmpty(_accessibleName)
        ? EffectiveLabels.LabelFor(
            string.IsNullOrEmpty(_assistantName) ? "Assistant" : _assistantName,
            EffectiveStatus)
        : _accessibleName;

    /// <summary>Triggers the playful tap dip/rebound impulse (and advances self-play if <see cref="Status"/> is unset).</summary>
    public void TriggerTap()
    {
        var engine = EnsureEngine();
        bool changed = engine.TriggerTap();
        if (IsSelfPlaying)
        {
            var next = engine.AdvanceSelfPlayStep();
            SyncRootAttributes();
            NotifyStatusChanged(next);
            changed = true;
        }
        if (changed)
        {
            InvalidateSurface();
            EnsureLoop();
        }
    }

    /// <summary>Advances the simulation clock deterministically by <paramref name="seconds"/> and returns whether more frames are needed.</summary>
    public bool Advance(double seconds)
    {
        bool keepRunning = EnsureEngine().Step(seconds, out var selfPlayChangedTo);
        if (selfPlayChangedTo is { } next)
        {
            SyncRootAttributes();
            NotifyStatusChanged(next);
        }
        InvalidateSurface();
        if (!keepRunning)
        {
            StopLoop();
        }
        return keepRunning;
    }

    // ------------------------------------------------------------------ Internal Test & Diagnostics Hooks

    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    internal bool IsSelfPlaying => _engine is not null ? _engine.IsSelfPlaying : _status is null;
    internal bool IsTimerActive => _timer is not null;
    internal bool IsLooping => _timer is not null;
    internal bool IsBlending => _engine?.IsBlending ?? false;
    internal bool IsTurning => _engine?.IsTurning ?? false;
    internal bool IsCompact => _engine is not null ? _engine.IsCompact : _size < 56f;
    internal double Yaw => EnsureEngine().Yaw;
    internal double ShakeNow => EnsureEngine().ShakeNow;
    internal double DipNow => EnsureEngine().DipNow;
    internal double TapImpulseNow => EnsureEngine().TapImpulseNow;
    internal double PointerTiltYaw => EnsureEngine().PointerTiltYaw;
    internal double PointerTiltPitch => EnsureEngine().PointerTiltPitch;
    internal ReadOnlySpan<double> Pose => EnsureEngine().Pose;
    internal CubeMascotScene Scene => EnsureEngine().Scene;
    internal ReadOnlySpan<double> SideVisibility => EnsureEngine().SideVisibility;
    internal ReadOnlySpan<double> LineOpacities => EnsureEngine().LineOpacities;
    internal Color FaceColorAt(int face) => EnsureEngine().FaceColorAt(face);
    internal Color InkColor => EnsureEngine().InkColor;
    internal int BuildCount { get; private set; }
    internal int PaintCount => _paintCount;
    internal bool NeedsFrames() => EnsureEngine().NeedsFrames();

    // ------------------------------------------------------------------ Lifecycle & Zero-Rebuild Clock Loop

    protected override void OnMount()
    {
        base.OnMount();
        EnsureEngine().SetMounted(true, EffectiveMotionLevel);
        SyncColors(ArcThemeManager.PeekTokens());
        SyncRootAttributes();
        InvalidateSurface();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }

        EnsureLoop();
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _engine?.SetMounted(false, ArcMotionLevel.Off);
        base.OnUnmount();
    }

    private void SetColorProperty(ref Color? field, Color? value)
    {
        if (field == value)
        {
            return;
        }
        field = value;
        _colorsDirty = true;
        if (IsMounted)
        {
            SyncColors(ArcThemeManager.PeekTokens());
            InvalidateSurface();
        }
    }

    private void SyncColors(ArcDesignTokens tokens)
    {
        if (!_colorsDirty && ReferenceEquals(_lastThemeTokens, tokens))
        {
            return;
        }
        _lastThemeTokens = tokens;
        _colorsDirty = false;
        EnsureEngine().UpdateColors(
            tokens,
            _bodyColor,
            _faceColor,
            _topColor,
            _frontColor,
            _sideColor,
            _lineColor,
            _shadowColor,
            _sparkleColor);
    }

    private void SyncRootAttributes()
    {
        if (_rootRef?.Current is not { } el)
        {
            return;
        }
        var engine = EnsureEngine();
        el.SetAttributeOverride("data-status", StatusKey(engine.EffectiveStatus));
        el.SetAttributeOverride("data-compact", engine.IsCompact ? "true" : "false");
        el.SetAttributeOverride("aria-label", SpokenName);
        el.SetAttributeOverride("aria-live", _announce ? "polite" : "off");
    }

    private void NotifyStatusChanged(CubeMascotStatus next)
    {
        OnStatusChanged?.Invoke(next);
        StatusChanged?.Invoke(this, new CubeMascotStatusChangedEventArgs(next));
    }

    private void InvalidateSurface()
    {
        (_surfaceRef?.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasClockNow = false;
    }

    private void EnsureLoop()
    {
        if (!IsMounted || _isPaused || Root?.Clock is not { } clock || !EnsureEngine().NeedsFrames())
        {
            StopLoop();
            return;
        }
        if (_timer is not null)
        {
            return;
        }
        _lastClockNow = clock.Now;
        _hasClockNow = true;
        _tickDelegate ??= OnFrame;
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void OnFrame()
    {
        _timer = null;
        if (!IsMounted || _isPaused || Root?.Clock is not { } clock)
        {
            _hasClockNow = false;
            return;
        }
        if (!DemoViewport.Enabled && _rootRef is not null && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate ??= OnFrame, out _timer))
        {
            _hasClockNow = false;
            return;
        }

        if (DemoViewport.Enabled && _rootRef is { } view &&
            (_viewport ??= new(view, EnsureLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasClockNow ? (clock.Now - _lastClockNow).TotalSeconds : 1.0 / 60.0;
        _lastClockNow = clock.Now;
        _hasClockNow = true;
        if (dt <= 0.0)
        {
            dt = 1.0 / 60.0;
        }

        bool keepRunning = EnsureEngine().Step(dt, out var selfPlayChangedTo);
        if (selfPlayChangedTo is { } next)
        {
            SyncRootAttributes();
            NotifyStatusChanged(next);
        }

        InvalidateSurface();

        if (keepRunning && IsMounted && !_isPaused)
        {
            _timer = clock.Schedule(s_frameInterval, _tickDelegate!);
        }
        else
        {
            _hasClockNow = false;
        }
    }

    // ------------------------------------------------------------------ Pointer Input (Imperative, Zero DOM Rebuild)

    private void OnStagePointerMove(PointerEvent e)
    {
        if (!_enablePointerInteraction || _surfaceRef?.Current is not { } el)
        {
            return;
        }
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        if (EnsureEngine().OnPointerMove(local, rect.Width > 0 ? rect.Width : _size, rect.Height > 0 ? rect.Height : _size))
        {
            InvalidateSurface();
            EnsureLoop();
        }
    }

    private void OnStagePointerLeave(PointerEvent _)
    {
        if (EnsureEngine().OnPointerLeave())
        {
            InvalidateSurface();
            EnsureLoop();
        }
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        if (!_enablePointerInteraction)
        {
            return;
        }
        if (e.Button != PointerButtons.Left && e.Button != PointerButtons.None)
        {
            return;
        }
        TriggerTap();
    }

    // ------------------------------------------------------------------ Paint & Build

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        EnsureEngine().Paint(ctx);
    }

    protected override Node Build()
    {
        BuildCount++;
        _ = _labels is null ? CubeMascotLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        // Subscribe to theme and motion level changes so appearance/accent/motion updates propagate immediately.
        var tokens = ArcThemeManager.Tokens;
        var effectiveLevel = _motionLevelOverride ?? ArcThemeManager.MotionLevel;
        var engine = EnsureEngine();

        SyncColors(tokens);
        if (IsMounted)
        {
            engine.SetMotionLevel(effectiveLevel);
            SyncRootAttributes();
            InvalidateSurface();
            EnsureLoop();
        }

        _drawDelegate ??= PaintStage;
        _pointerMoveDelegate ??= OnStagePointerMove;
        _pointerLeaveDelegate ??= OnStagePointerLeave;
        _pointerDownDelegate ??= OnStagePointerDown;
        _rootRef ??= new Ref<Element>();
        _surfaceRef ??= new Ref<Element>();

        float px = _size;
        var stage = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Width = px,
            Height = px,
            ClipToBounds = false,
            AlwaysRepaint = false,
            Class = "block shrink-0",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
        };
        stage.Attributes["data-slot"] = "arc-cube-mascot-stage";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Image,
            AriaLabel = SpokenName,
            Style = Style,
            Children = [stage],
        };
        root.Attributes["data-status"] = StatusKey(engine.EffectiveStatus);
        root.Attributes["data-compact"] = engine.IsCompact ? "true" : "false";
        root.Attributes["aria-live"] = _announce ? "polite" : "off";

        return ArcSpecialAiParts.Style(
            root,
            "arc-cube-mascot",
            "inline-flex items-center justify-center shrink-0 select-none",
            Class,
            Rest);
    }

    private static string StatusKey(CubeMascotStatus s) => s switch
    {
        CubeMascotStatus.Idle => "idle",
        CubeMascotStatus.Thinking => "thinking",
        CubeMascotStatus.Writing => "writing",
        CubeMascotStatus.Done => "done",
        CubeMascotStatus.Error => "error",
        _ => "idle",
    };
}
