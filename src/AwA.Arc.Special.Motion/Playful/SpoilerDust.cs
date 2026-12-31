using System;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>How a <see cref="SpoilerDust"/> conceals its content.</summary>
public enum SpoilerDustMode
{
    /// <summary>
    /// Conceals inline or block text behind a subtle tinted surface and drifting shimmering dust grains without
    /// reflowing layout; tapping blows the dust away while the words fade and unblur in a wave from the touch point.
    /// </summary>
    Text = 0,

    /// <summary>
    /// Conceals an image, card or rich block beneath a static blur, a frosted translucent veil and luminous drifting
    /// dust; tapping opens the veil as a soft-edged circle from the touch point and tapping again closes it back.
    /// </summary>
    Media = 1,

    /// <summary>Backwards-compatible inline text spoiler mode (equivalent to <see cref="Text"/>).</summary>
    Inline = 2,

    /// <summary>Backwards-compatible padded block card spoiler mode.</summary>
    Card = 3,
}

/// <summary>Payload raised when <see cref="SpoilerDust"/> changes between concealed and revealed states.</summary>
public sealed class SpoilerDustRevealedChangedArgs : EventArgs
{
    public SpoilerDustRevealedChangedArgs(bool isRevealed, Point? origin)
    {
        IsRevealed = isRevealed;
        Origin = origin;
    }

    /// <summary>Whether the spoiler is now revealed (<c>true</c>) or concealed (<c>false</c>).</summary>
    public bool IsRevealed { get; }

    /// <summary>
    /// The point in control-local logical pixels from which the reveal or hide wave expanded, or <c>null</c> when
    /// triggered from the center (keyboard activation or programmatic call without an origin).
    /// </summary>
    public Point? Origin { get; }
}

/// <summary>
/// Shimmering, drifting particle dust that conceals text or media until tapped or activated (1:1 port of
/// <c>TKCode.Arc.SpoilerDust</c>). While concealed, hundreds of fine motes drift and twinkle inside the rounded bounds
/// and part around a mouse or pen pointer like sand. Tapping launches a radial shockwave from the touch point that
/// blows the dust outward past the unclipped bounds as the content uncovers; tapping again settles fresh dust back.
/// Zero DOM rebuilds occur during idle drift, pointer stirring, or reveal/hide transitions.
/// </summary>
public sealed partial class SpoilerDust : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private const double TapMoveTolerance = 8.0;
    private const double PointerVelocityWindowSec = 0.120;
    private const double TextMaxBlurRadius = 16.0;
    private const float DefaultTextCornerRadius = 6f;

    private readonly SpoilerDustField _field = new();
    private readonly SpoilerDustRenderer _renderer = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _contentRef = new();
    private readonly Ref<Element> _dustRef = new();
    private readonly Ref<Element> _statusRef = new();

    private bool _initialized;
    private bool _uncontrolledRevealed;
    private bool _lastSyncedRevealed;
    private bool _isFocused;
    private bool _statusFlip;

    // Pending wave origin supplied by pointer activation or Reveal(origin)/Hide(origin) in controlled mode.
    private Point? _pendingOrigin;
    private bool _hasPendingOrigin;

    // Animation loop state (imperative; never mutates State<T>).
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private Action? _onFrameCallback;
    private Action<DrawingSurfacePaintContext>? _paintDustCallback;
    private Action<Rect, float>? _surfaceBoxChangedCallback;

    // Pointer tracking for tap detection and mouse/pen velocity stirring.
    private bool _pointerPressed;
    private long _pointerPressId;
    private Point _pointerPressPoint;
    private Point _lastPointerPos;
    private TimeSpan _lastPointerTime;
    private bool _hasLastPointer;

    // Cached style/attribute override state to avoid redundant DOM writes on idle frames.
    private string? _appliedOpacity;
    private string? _appliedFilter;
    private string? _appliedPointerEvents;
    private string? _appliedCursor;
    private bool? _appliedContentHidden;
    private bool? _appliedRevealed;
    private bool? _appliedAnimating;
    private string? _appliedLabel;

    /// <summary>Arbitrary child nodes concealed beneath the shimmering dust.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Single child node concealed when <see cref="Children"/> is empty.</summary>
    public Node? Child { get; set; }

    /// <summary>Alias for <see cref="Child"/> matching Avalonia <c>ContentControl.Content</c>.</summary>
    public Node? Content { get; set; }

    /// <summary>Fallback spoiler text rendered when no <see cref="Children"/>, <see cref="Child"/>, or <see cref="Content"/> is supplied.</summary>
    public string Text { get; set; } = "The secret vault combination is 42-19-88, hidden behind the north portrait.";

    /// <summary>
    /// Optional quiet hint caption (for example <c>"Tap to reveal"</c>) drawn as a frosted pill over concealed dust.
    /// <c>null</c> by default for pure dust.
    /// </summary>
    public string? Hint { get; set; }

    /// <summary>
    /// Short description of what is hidden (for example <c>"gate PIN"</c> or <c>"finale ending"</c>), used as
    /// <c>"Reveal &lt;Label&gt;"</c> for the concealed accessible name and in polite live-region announcements.
    /// </summary>
    public string Label { get; set; } = "spoiler";

    /// <summary>
    /// Controlled revealed state. Leave <c>null</c> for uncontrolled self-managed toggle state, or bind to
    /// <c>true</c>/<c>false</c> to drive reveal/hide waves externally.
    /// </summary>
    public bool? IsRevealed { get; set; }

    /// <summary>
    /// Whether clicking, tapping or pressing Enter/Space on a revealed spoiler hides it again (<c>true</c> by default).
    /// When <c>false</c>, user activation only reveals the spoiler and leaves revealed content interactive; calling
    /// <see cref="Hide"/> still conceals it programmatically.
    /// </summary>
    public bool IsToggleable { get; set; } = true;

    /// <summary>
    /// How the spoiler conceals its content: <see cref="SpoilerDustMode.Text"/> (default) for inline or block words,
    /// or <see cref="SpoilerDustMode.Media"/> for photos and cards under a frosted veil.
    /// </summary>
    public SpoilerDustMode Mode { get; set; } = SpoilerDustMode.Text;

    /// <summary>
    /// Multiplies how many dust grains cover the spoiler (effective range 0.25 to 2.0, default 1.0).
    /// </summary>
    public double Density { get; set; } = 1.0;

    /// <summary>
    /// Multiplies how fast the dust drifts and twinkles while concealed (0 freezes idle motion; default 1.0).
    /// </summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>
    /// Freezes idle drift and twinkle while concealed (<c>false</c> by default). Reveals, hides, and mouse/pen
    /// stirring still animate the dust.
    /// </summary>
    public bool IsPaused { get; set; }

    /// <summary>
    /// Blur radius in pixels applied to concealed <see cref="SpoilerDustMode.Media"/> content and peak unblur radius
    /// during <see cref="SpoilerDustMode.Text"/> reveals (default 10.0).
    /// </summary>
    public double BlurRadius { get; set; } = 10.0;

    /// <summary>
    /// Optional corner radius override in pixels. Defaults to 6px in Text/Inline mode, <see cref="ArcDesignTokens.RadiusControl"/>
    /// in Media mode, and <see cref="ArcDesignTokens.RadiusPanel"/> in Card mode.
    /// </summary>
    public double? CornerRadius { get; set; }

    /// <summary>
    /// Optional backwards-compatible explicit grain count override. Leave at <c>0</c> (default) for automatic
    /// area-scaled grain counts (24..1,400 grains via <see cref="Density"/>).
    /// </summary>
    public int ParticleCount { get; set; }

    /// <summary>Optional base color for dust grains. Defaults to foreground (Text) or luminous white (Media).</summary>
    public Color? ParticleColor { get; set; }

    /// <summary>Optional highlight sparkle tone override for dust grains.</summary>
    public Color? ParticleSparkleColor { get; set; }

    /// <summary>Optional depth tone override for dust grains.</summary>
    public Color? ParticleDepthColor { get; set; }

    /// <summary>Optional background tint (Text) or frosted veil fill (Media) override.</summary>
    public Color? MaskTint { get; set; }

    /// <summary>Backwards-compatible idle drift toggle (<c>true</c> by default; <c>false</c> behaves like <see cref="IsPaused"/>).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Invoked whenever the revealed state changes.</summary>
    public Action<bool>? OnRevealedChanged { get; set; }

    /// <summary>Invoked whenever the revealed state changes, including the local wave origin.</summary>
    public Action<SpoilerDustRevealedChangedArgs>? OnRevealedStateChanged { get; set; }

    /// <summary>Optional callback receiving this live <see cref="SpoilerDust"/> controller instance on mount/update.</summary>
    public Action<SpoilerDust>? ControllerRef { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Optional inline CSS style appended to the root element.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current effective revealed state (controlled <see cref="IsRevealed"/> or internal uncontrolled state).</summary>
    public bool EffectiveIsRevealed => IsRevealed ?? _uncontrolledRevealed;

    /// <summary>Current particle simulation lifecycle phase.</summary>
    public SpoilerDustPhase Phase => _field.Phase;

    /// <summary>Current active grain count in the particle field.</summary>
    public int GrainCount => _field.Count;

    internal SpoilerDustField Field => _field;

    internal string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? "spoiler" : Label.Trim();

    private bool IsMediaMode => Mode == SpoilerDustMode.Media;

    private bool HasCustomContent => (Children is { Count: > 0 }) || Child is not null || Content is not null;

    /// <summary>
    /// Reveals the concealed content, launching the radial dust shockwave from <paramref name="origin"/> in control
    /// coordinates, or from the center when <paramref name="origin"/> is <c>null</c>.
    /// </summary>
    public void Reveal(Point? origin = null)
    {
        if (EffectiveIsRevealed)
        {
            return;
        }
        RequestRevealedChange(true, origin);
    }

    /// <summary>
    /// Conceals the content again, settling fresh dust outward from <paramref name="origin"/> in control coordinates,
    /// or from the center when <paramref name="origin"/> is <c>null</c>.
    /// </summary>
    public void Hide(Point? origin = null)
    {
        if (!EffectiveIsRevealed)
        {
            return;
        }
        RequestRevealedChange(false, origin);
    }

    /// <summary>
    /// Toggles between concealed and revealed states, originating the radial wave from <paramref name="origin"/> or
    /// from the center when <paramref name="origin"/> is <c>null</c>.
    /// </summary>
    public void Toggle(Point? origin = null)
    {
        if (EffectiveIsRevealed)
        {
            Hide(origin);
        }
        else
        {
            Reveal(origin);
        }
    }

    /// <summary>Advances the simulation by <paramref name="dt"/> seconds (deterministic helper for tests).</summary>
    internal bool StepSimulation(double dt)
    {
        bool active = _field.Step(dt);
        SyncVisualOverrides();
        InvalidateDust();
        return active;
    }

    protected override void OnMount()
    {
        ControllerRef?.Invoke(this);
        SyncFieldFromLayout();
        SyncVisualOverrides();
        EnsureTimer();
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _pointerPressed = false;
        _hasLastPointer = false;
        _field.ClearPointer();
        _appliedOpacity = null;
        _appliedFilter = null;
        _appliedPointerEvents = null;
        _appliedCursor = null;
        _appliedContentHidden = null;
        _appliedRevealed = null;
        _appliedAnimating = null;
        _appliedLabel = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool isMedia = IsMediaMode;
        bool hasCustom = HasCustomContent;
        bool isPausedEffective = IsPaused || !AutoPlay;
        bool isFullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        float cornerRadius = ResolveCornerRadius(tokens, hasCustom);
        bool effectiveRevealed = EffectiveIsRevealed;

        _field.IsMedia = isMedia;
        _field.Density = Density;
        _field.Speed = Speed;
        _field.IsPaused = isPausedEffective;
        _field.ExplicitParticleCount = ParticleCount;

        if (!_initialized)
        {
            _initialized = true;
            _uncontrolledRevealed = effectiveRevealed;
            _lastSyncedRevealed = effectiveRevealed;
            _field.Snap(effectiveRevealed);
        }

        UseEffect(() =>
        {
            ControllerRef?.Invoke(this);

            if (!isFullMotion && (_field.IsTransitioning || _field.HasStir))
            {
                _field.SnapToTarget();
            }

            if (IsRevealed.HasValue && IsRevealed.Value != _lastSyncedRevealed)
            {
                Point? origin = _hasPendingOrigin ? _pendingOrigin : null;
                _pendingOrigin = null;
                _hasPendingOrigin = false;
                ApplyRevealedTransition(IsRevealed.Value, origin, raiseEvents: false);
            }
            else
            {
                SyncFieldFromLayout();
                SyncVisualOverrides();
                InvalidateDust();
                EnsureTimer();
            }

            return null;
        }, IsRevealed, IsToggleable, Mode, Density, Speed, IsPaused, AutoPlay, BlurRadius, CornerRadius, ParticleCount, ParticleColor, ParticleSparkleColor, ParticleDepthColor, MaskTint, Hint, Label, tokens.IsDark, isFullMotion);

        var contentStyle = new StringBuilder();
        if (isMedia)
        {
            contentStyle.Append("padding: 0px; width: 100%;");
        }
        else if (Mode == SpoilerDustMode.Card || (!hasCustom && Mode != SpoilerDustMode.Inline))
        {
            contentStyle.Append("padding: 12px 16px; width: 100%;");
        }
        else
        {
            contentStyle.Append("padding: 1px 4px; width: 100%;");
        }

        NodeList contentChildren = BuildContentChildren(hasCustom);
        var contentHost = new Div
        {
            Ref = _contentRef,
            Class = isMedia ? "relative flex w-full flex-col" : "relative flex w-full items-center",
            Style = contentStyle.ToString(),
            Children = contentChildren,
        };
        contentHost.Attributes["data-slot"] = "arc-spoiler-dust-content";

        var clipBox = new Div
        {
            Class = "relative overflow-hidden w-full h-full",
            Style = FormattableString.Invariant($"border-radius: {cornerRadius:0.##}px;"),
            Children = [contentHost],
        };
        clipBox.Attributes["data-slot"] = "arc-spoiler-dust-veil";

        var dustSurface = new DrawingSurface(_paintDustCallback ??= PaintDust)
        {
            Ref = _dustRef,
            ClipToBounds = false,
            AlwaysRepaint = false,
            OnContentBoxChanged = _surfaceBoxChangedCallback ??= HandleSurfaceContentBoxChanged,
            Class = "pointer-events-none absolute block",
            Style = FormattableString.Invariant(
                $"left: -{SpoilerDustRenderer.SurfaceBleed:0}px; top: -{SpoilerDustRenderer.SurfaceBleed:0}px; right: -{SpoilerDustRenderer.SurfaceBleed:0}px; bottom: -{SpoilerDustRenderer.SurfaceBleed:0}px;"),
        };
        dustSurface.Attributes["data-slot"] = "arc-spoiler-dust-overlay";
        dustSurface.Attributes["aria-hidden"] = "true";

        var statusRegion = new Span
        {
            Ref = _statusRef,
            Class = "pointer-events-none absolute overflow-hidden",
            Style = "width: 1px; height: 1px; opacity: 0; left: 0; top: 0;",
        };
        statusRegion.Attributes["role"] = "status";
        statusRegion.Attributes["aria-live"] = "polite";
        statusRegion.Attributes["data-slot"] = "arc-spoiler-dust-status";

        bool isBlock = IsBlockLayout(hasCustom);
        string defaultRootClass = isBlock
            ? "relative flex w-full select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background"
            : "relative inline-flex align-middle select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background";

        var rootStyle = new StringBuilder();
        rootStyle.Append("overflow: visible;");
        rootStyle.Append(FormattableString.Invariant($" border-radius: {cornerRadius:0.##}px;"));
        rootStyle.Append(!effectiveRevealed || IsToggleable ? " cursor: pointer;" : " cursor: default;");
        if (!hasCustom && Mode != SpoilerDustMode.Inline)
        {
            rootStyle.Append(" max-width: 448px;");
        }
        if (!string.IsNullOrWhiteSpace(Style))
        {
            rootStyle.Append(' ');
            rootStyle.Append(Style);
        }

        var root = new Div
        {
            Ref = _rootRef,
            TabIndex = 0,
            Role = Role.Button,
            Style = rootStyle.ToString(),
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerLeave = HandlePointerLeave,
            OnPointerCancel = HandlePointerCancel,
            OnKeyDown = HandleKeyDown,
            OnFocus = HandleFocus,
            OnBlur = HandleBlur,
            Children = [clipBox, dustSurface, statusRegion],
        };

        var styled = ArcSpecialParts.Style(root, "arc-spoiler-dust", defaultRootClass, Class, Rest);
        styled.Attributes["aria-label"] = BuildAccessibleName(effectiveRevealed);
        styled.Attributes["aria-pressed"] = effectiveRevealed ? "true" : "false";
        styled.Attributes["data-revealed"] = effectiveRevealed ? "true" : "false";
        styled.Attributes["data-concealed"] = effectiveRevealed ? "false" : "true";
        styled.Attributes["data-mode"] = isMedia ? "media" : "text";
        styled.Attributes["data-animating"] = _field.IsTransitioning ? "true" : "false";
        styled.Attributes["data-paused"] = isPausedEffective ? "true" : "false";
        styled.Attributes["data-toggleable"] = IsToggleable ? "true" : "false";
        if (!string.IsNullOrWhiteSpace(Hint))
        {
            styled.Attributes["aria-description"] = Hint!.Trim();
        }
        return styled;
    }

    private NodeList BuildContentChildren(bool hasCustom)
    {
        if (Children is { Count: > 0 })
        {
            return Children;
        }
        if (Content is not null)
        {
            return [Content];
        }
        if (Child is not null)
        {
            return [Child];
        }
        return
        [
            new UIText(Text)
            {
                Class = "text-sm leading-relaxed text-foreground",
            },
        ];
    }

    private bool IsBlockLayout(bool hasCustom)
    {
        if (Mode is SpoilerDustMode.Media or SpoilerDustMode.Card)
        {
            return true;
        }
        if (!hasCustom && Mode != SpoilerDustMode.Inline)
        {
            return true;
        }
        return false;
    }

    private float ResolveCornerRadius(ArcDesignTokens tokens, bool hasCustom)
    {
        if (CornerRadius is { } custom && double.IsFinite(custom))
        {
            return (float)Math.Max(0.0, custom);
        }
        if (IsMediaMode)
        {
            return (float)tokens.RadiusControl;
        }
        if (Mode == SpoilerDustMode.Card || (!hasCustom && Mode != SpoilerDustMode.Inline))
        {
            return (float)tokens.RadiusControl;
        }
        return DefaultTextCornerRadius;
    }

    private string? ResolveEffectiveHint()
    {
        if (Hint is not null)
        {
            return Hint;
        }
        if (!HasCustomContent && Mode != SpoilerDustMode.Inline)
        {
            return "Tap to reveal";
        }
        return null;
    }

    private void PaintDust(DrawingSurfacePaintContext ctx)
    {
        float bleed = SpoilerDustRenderer.SurfaceBleed;
        Rect box = ctx.ContentBox.Inflate(-bleed);
        if (box.Width < 1f || box.Height < 1f)
        {
            box = ctx.ContentBox;
        }
        if (box.Width < 1f || box.Height < 1f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        float cornerRadius = ResolveCornerRadius(tokens, HasCustomContent);
        _field.Configure(box.Width, box.Height, cornerRadius);

        _renderer.Render(
            ctx.DrawingContext,
            ctx.TextEngine,
            box,
            new SpoilerDustRenderer.PaintArgs
            {
                Field = _field,
                Tokens = tokens,
                IsMedia = IsMediaMode,
                IsFocused = _isFocused,
                CornerRadius = cornerRadius,
                ParticleColor = ParticleColor,
                ParticleSparkleColor = ParticleSparkleColor,
                ParticleDepthColor = ParticleDepthColor,
                MaskTint = MaskTint,
                Hint = ResolveEffectiveHint(),
            });
    }

    private void HandleSurfaceContentBoxChanged(Rect contentBox, float scale)
    {
        float bleed = SpoilerDustRenderer.SurfaceBleed;
        Rect box = contentBox.Inflate(-bleed);
        if (box.Width < 1f || box.Height < 1f)
        {
            box = contentBox;
        }
        if (box.Width < 1f || box.Height < 1f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        _field.Configure(box.Width, box.Height, ResolveCornerRadius(tokens, HasCustomContent));
        SyncVisualOverrides();
        EnsureTimer();
    }

    private void SyncFieldFromLayout()
    {
        if (_rootRef.Current is not { } el)
        {
            return;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width < 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (rect.IsFinite && rect.Width >= 1f && rect.Height >= 1f)
        {
            var tokens = ArcThemeManager.PeekTokens();
            _field.Configure(rect.Width, rect.Height, ResolveCornerRadius(tokens, HasCustomContent));
        }
    }

    private void ActivateByUser(Point? origin)
    {
        if (EffectiveIsRevealed)
        {
            if (IsToggleable)
            {
                Hide(origin);
            }
        }
        else
        {
            Reveal(origin);
        }
    }

    private void RequestRevealedChange(bool nextRevealed, Point? origin)
    {
        if (IsRevealed.HasValue)
        {
            // Controlled mode: remember origin for when parent echoes the new IsRevealed value.
            _pendingOrigin = origin;
            _hasPendingOrigin = true;
            OnRevealedChanged?.Invoke(nextRevealed);
            OnRevealedStateChanged?.Invoke(new SpoilerDustRevealedChangedArgs(nextRevealed, origin));
            return;
        }

        _uncontrolledRevealed = nextRevealed;
        ApplyRevealedTransition(nextRevealed, origin, raiseEvents: true);
    }

    private void ApplyRevealedTransition(bool revealed, Point? origin, bool raiseEvents)
    {
        _lastSyncedRevealed = revealed;
        SyncFieldFromLayout();

        float w = _field.Width;
        float h = _field.Height;
        float ox = origin.HasValue ? origin.Value.X : w * 0.5f;
        float oy = origin.HasValue ? origin.Value.Y : h * 0.5f;
        bool animate = CanAnimate();

        if (revealed)
        {
            _field.TriggerReveal(ox, oy, animate);
        }
        else
        {
            _field.TriggerHide(ox, oy, animate);
        }

        SyncVisualOverrides();
        InvalidateDust();
        EnsureTimer();
        AnnounceState(revealed);

        if (raiseEvents)
        {
            OnRevealedChanged?.Invoke(revealed);
            OnRevealedStateChanged?.Invoke(new SpoilerDustRevealedChangedArgs(revealed, origin));
        }
    }

    private bool CanAnimate()
        => IsMounted
           && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full
           && _field.Width >= 1f
           && _field.Height >= 1f;

    private void EnsureTimer()
    {
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!IsMounted || !fullMotion || !_field.NeedsLoop || Root?.Clock is not { } clock)
        {
            if (!fullMotion || !_field.NeedsLoop)
            {
                StopTimer();
            }
            return;
        }

        if (_timer is not null)
        {
            return;
        }

        _lastClock = clock.Now;
        _hasLastClock = true;
        _onFrameCallback ??= OnFrame;
        _timer = clock.Schedule(FrameInterval, _onFrameCallback);
    }

    private void OnFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clk)
        {
            return;
        }

        bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!full)
        {
            if (_field.IsTransitioning || _field.HasStir)
            {
                _field.SnapToTarget();
                SyncVisualOverrides();
                InvalidateDust();
            }
            return;
        }

        if (DemoViewport.Enabled && _field.Phase == SpoilerDustPhase.Concealed &&
            (_viewport ??= new(_rootRef, EnsureTimer)).WaitIfHidden(Root))
            return;

        double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
        _lastClock = clk.Now;
        _hasLastClock = true;
        if (dt <= 0.0001 || dt > 0.1)
        {
            dt = FrameDtSec;
        }

        bool keepGoing = _field.Step(dt);
        SyncVisualOverrides();
        InvalidateDust();

        if (keepGoing && _field.NeedsLoop)
        {
            _timer = clk.Schedule(FrameInterval, _onFrameCallback!);
        }
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void InvalidateDust() => (_dustRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private double ComputeTargetBlurPx()
    {
        if (_field.ContentOpacity <= 0.01)
        {
            return 0.0;
        }
        double maxBlur = double.IsFinite(BlurRadius) ? Math.Clamp(BlurRadius, 0.0, 128.0) : 0.0;
        if (maxBlur <= 0.0)
        {
            return 0.0;
        }
        double effectiveRadius = IsMediaMode
            ? maxBlur * _field.ContentBlurFraction
            : Math.Min(maxBlur, TextMaxBlurRadius) * _field.ContentBlurFraction;
        if (effectiveRadius <= 0.05)
        {
            return 0.0;
        }
        // Match Avalonia Skia BlurEffect radius -> Gaussian sigma conversion (sigma ≈ r * 0.57735 + 0.5).
        return effectiveRadius * 0.57735 + 0.5;
    }

    private void SyncVisualOverrides()
    {
        bool effectiveRevealed = EffectiveIsRevealed;
        bool concealedInteractive = _field.Phase is SpoilerDustPhase.Concealed or SpoilerDustPhase.Hiding;

        if (_rootRef.Current is { } rootEl)
        {
            bool isTransitioning = _field.IsTransitioning;
            string effectiveLabel = EffectiveLabel;
            if (_appliedRevealed != effectiveRevealed || !string.Equals(_appliedLabel, effectiveLabel, StringComparison.Ordinal))
            {
                _appliedRevealed = effectiveRevealed;
                _appliedLabel = effectiveLabel;
                rootEl.SetAttributeOverride("aria-label", BuildAccessibleName(effectiveRevealed));
                rootEl.SetAttributeOverride("aria-pressed", effectiveRevealed ? "true" : "false");
                rootEl.SetAttributeOverride("data-revealed", effectiveRevealed ? "true" : "false");
                rootEl.SetAttributeOverride("data-concealed", effectiveRevealed ? "false" : "true");
            }
            if (_appliedAnimating != isTransitioning)
            {
                _appliedAnimating = isTransitioning;
                rootEl.SetAttributeOverride("data-animating", isTransitioning ? "true" : "false");
            }

            string cursor = !effectiveRevealed || IsToggleable ? "pointer" : "default";
            if (!string.Equals(_appliedCursor, cursor, StringComparison.Ordinal))
            {
                _appliedCursor = cursor;
                rootEl.SetStyleOverride("cursor", cursor);
            }
        }

        if (_contentRef.Current is { } contentEl)
        {
            string opacityStr = FormatOpacity(_field.ContentOpacity);
            if (!string.Equals(_appliedOpacity, opacityStr, StringComparison.Ordinal))
            {
                _appliedOpacity = opacityStr;
                contentEl.SetStyleOverride("opacity", opacityStr);
            }

            string? filterStr = FormatBlurFilter(ComputeTargetBlurPx());
            if (!string.Equals(_appliedFilter, filterStr, StringComparison.Ordinal))
            {
                _appliedFilter = filterStr;
                contentEl.SetStyleOverride("filter", filterStr);
            }

            string? peStr = concealedInteractive ? "none" : null;
            if (!string.Equals(_appliedPointerEvents, peStr, StringComparison.Ordinal))
            {
                _appliedPointerEvents = peStr;
                contentEl.SetStyleOverride("pointer-events", peStr);
            }

            if (_appliedContentHidden != concealedInteractive)
            {
                _appliedContentHidden = concealedInteractive;
                contentEl.SetAttributeOverride("aria-hidden", concealedInteractive ? "true" : null);
            }
        }
    }

    private void AnnounceState(bool revealed)
    {
        if (_statusRef.Current is not { } statusEl)
        {
            return;
        }
        string label = EffectiveLabel;
        string capitalized = label.Length > 1
            ? char.ToUpperInvariant(label[0]) + label[1..]
            : char.ToUpperInvariant(label[0]).ToString();
        string message = revealed ? capitalized + " revealed" : capitalized + " hidden";
        _statusFlip = !_statusFlip;
        statusEl.SetAttributeOverride("aria-label", _statusFlip ? message : message + " ");
    }

    private string BuildAccessibleName(bool revealed)
        => revealed ? EffectiveLabel : "Reveal " + EffectiveLabel;

    private static string FormatOpacity(double opacity)
    {
        double clamped = Math.Clamp(opacity, 0.0, 1.0);
        if (clamped <= 0.001) return "0";
        if (clamped >= 0.999) return "1";
        return clamped.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string? FormatBlurFilter(double sigmaPx)
        => sigmaPx > 0.05 ? FormattableString.Invariant($"blur({sigmaPx:0.##}px)") : null;

    private bool TryGetLocalPoint(Point clientPos, out Point local, out Rect bounds)
    {
        if (_rootRef.Current is not { } el)
        {
            local = default;
            bounds = default;
            return false;
        }
        bounds = el.BoundingRect;
        if (!bounds.IsFinite || bounds.Width < 1f)
        {
            bounds = el.GetBoundingClientRect();
        }
        if (!bounds.IsFinite || bounds.Width < 1f || bounds.Height < 1f)
        {
            local = default;
            return false;
        }
        local = new Point(clientPos.X - bounds.Left, clientPos.Y - bounds.Top);
        return true;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }
        if (EffectiveIsRevealed && !IsToggleable)
        {
            return;
        }

        _pointerPressed = true;
        _pointerPressId = e.PointerId;
        _pointerPressPoint = e.Position;

        if (e.PointerType != PointerType.Touch)
        {
            _rootRef.Current?.Focus();
            if (!EffectiveIsRevealed)
            {
                // Intercept concealed presses so hidden text cannot be selected or dragged.
                e.PreventDefault();
            }
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        // Touch gestures belong to scrolling; only mouse and pen stir resting dust.
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        if (EffectiveIsRevealed || _field.IsTransitioning || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            return;
        }
        if (!TryGetLocalPoint(e.Position, out Point pos, out _))
        {
            return;
        }

        SyncFieldFromLayout();

        double vx = 0.0;
        double vy = 0.0;
        TimeSpan now = Root?.Clock?.Now ?? TimeSpan.Zero;
        if (_hasLastPointer && now > _lastPointerTime)
        {
            double dtSec = (now - _lastPointerTime).TotalSeconds;
            if (dtSec > 0.0005 && dtSec <= PointerVelocityWindowSec)
            {
                vx = (pos.X - _lastPointerPos.X) / dtSec;
                vy = (pos.Y - _lastPointerPos.Y) / dtSec;
            }
        }
        _lastPointerPos = pos;
        _lastPointerTime = now;
        _hasLastPointer = true;

        _field.Stir(pos.X, pos.Y, (float)vx, (float)vy);
        InvalidateDust();
        EnsureTimer();
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (!_pointerPressed || e.PointerId != _pointerPressId)
        {
            return;
        }
        _pointerPressed = false;

        if (EffectiveIsRevealed && !IsToggleable)
        {
            return;
        }
        if (!TryGetLocalPoint(e.Position, out Point local, out Rect bounds))
        {
            return;
        }

        double dx = e.Position.X - _pointerPressPoint.X;
        double dy = e.Position.Y - _pointerPressPoint.Y;
        bool inside = local.X >= 0f && local.Y >= 0f && local.X <= bounds.Width && local.Y <= bounds.Height;
        if (inside && dx * dx + dy * dy <= TapMoveTolerance * TapMoveTolerance)
        {
            if (e.PointerType == PointerType.Touch)
            {
                _rootRef.Current?.Focus();
            }
            ActivateByUser(local);
            e.PreventDefault();
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        _hasLastPointer = false;
        _field.ClearPointer();
        InvalidateDust();
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        _pointerPressed = false;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal)
            || string.Equals(e.Key, " ", StringComparison.Ordinal)
            || e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
        {
            if (!EffectiveIsRevealed || IsToggleable)
            {
                ActivateByUser(origin: null);
                e.PreventDefault();
            }
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _isFocused = true;
        InvalidateDust();
    }

    private void HandleBlur(FocusEvent e)
    {
        _isFocused = false;
        InvalidateDust();
    }
}
