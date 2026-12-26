using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A holographic collectible 5:7 card (Arc Holo card, design reference) with spring-damped 3D perspective tilt,
/// pointer-tracked rainbow diffraction foil (ColorDodge), parallax glitter constellation (Overlay),
/// radial specular glare (Overlay), 1 px luminous edge rim, leaning floating shadow, and smooth 180° double-sided flip.
/// Click left/right half (spins −180° / +180°) or press Enter/Space to turn it over; zero DOM rebuilds during animation.
/// </summary>
public sealed partial class HoloCard : Component
{
    // Exact physical springs fitted to Arc's measured step responses:
    // tilt ω 15.2, ζ 1.02; light & hover ω 11.0, ζ 0.91; flip ω 8.8, ζ 0.90.
    private static readonly SpringSpec s_tiltSpring = SpringSpec.FromPhysical(230.0, 31.0);
    private static readonly SpringSpec s_lightSpring = SpringSpec.FromPhysical(122.0, 20.0);
    private static readonly SpringSpec s_flipSpring = SpringSpec.FromPhysical(77.0, 15.8);
    private const double FadeDurationSeconds = 0.24;

    private static readonly SvgDocument s_lumenMarkFront = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#FFFFFF\" stroke-width=\"2.2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M12 2.5 A9.5 9.5 0 1 1 11.99 2.5 Z M7.5 15 L12 6.5 L16.5 15 M12 6.5 L12 17.5\"/></svg>");

    private static readonly SvgDocument s_lumenMarkBack = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"72\" height=\"72\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#EBEBEB\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M12 2.5 A9.5 9.5 0 1 1 11.99 2.5 Z M7.5 15 L12 6.5 L16.5 15 M12 6.5 L12 17.5\"/></svg>");

    private static readonly SvgDocument s_defaultSunsetArt = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"290\" height=\"268\" viewBox=\"0 0 290 268\" preserveAspectRatio=\"xMidYMax slice\">" +
        "<circle cx=\"202\" cy=\"94\" r=\"42\" fill=\"#FFF1BC\"/>" +
        "<path fill=\"#8C7DAB\" d=\"M0 170 L60 120 L110 150 L170 95 L230 140 L290 110 L290 268 L0 268 Z\"/>" +
        "<path fill=\"#464873\" d=\"M0 205 L50 170 L120 200 L190 150 L250 185 L290 165 L290 268 L0 268 Z\"/>" +
        "<path fill=\"#1F2742\" d=\"M0 240 L80 210 L150 232 L230 200 L290 222 L290 268 L0 268 Z\"/>" +
        "</svg>");

    private readonly Ref<Element> _cardRef = new();
    private readonly Ref<Element> _shadowRef = new();
    private readonly Ref<Element> _frontFaceRef = new();
    private readonly Ref<Element> _backFaceRef = new();
    private readonly Ref<Element> _frontSheenRef = new();
    private readonly Ref<Element> _backSheenRef = new();
    private readonly Ref<Element> _focusRingRef = new();

    private readonly HoloCardSheenBaker _frontSheen = new();
    private readonly HoloCardSheenBaker _backSheen = new();

    // Spring-driven continuous motion state (never stored in State<T> to guarantee zero DOM rebuilds).
    private double _tiltX;
    private double _tiltY;
    private double _tiltVx;
    private double _tiltVy;
    private double _tiltTargetX;
    private double _tiltTargetY;

    private double _lightX = 0.5;
    private double _lightY = 0.5;
    private double _lightVx;
    private double _lightVy;
    private double _lightTargetX = 0.5;
    private double _lightTargetY = 0.5;

    private double _hover;
    private double _hoverVel;
    private double _hoverTarget;

    private double _flipAngle;
    private double _flipVel;
    private double _flipTarget;

    private double _fade;
    private double _fadeStart;
    private double _fadeTarget;
    private double _fadeElapsed = FadeDurationSeconds;

    private bool _initialized;
    private bool _uncontrolledFlipped;
    private bool _isFlipping;
    private bool _pressed;
    private long _touchPointerId = -1;
    private Point _touchStart;
    private bool _touchMoved;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private IDisposable? _animTimer;

    // Last committed style values to skip redundant CSS string formatting & style invalidations
    private double _lastShadowOx = double.NaN;
    private double _lastShadowOy = double.NaN;
    private double _lastShadowAlpha = double.NaN;
    private string? _lastShadowCss;
    private string? _lastTiltTransform;
    private string? _lastFrontTransform;
    private string? _lastBackTransform;
    private float _lastFrontOpacity = float.NaN;
    private float _lastBackOpacity = float.NaN;
    private bool? _lastAttrFlipped;
    private bool? _lastAttrFlipping;

    /// <summary>Custom front face content, stretched over the whole 5:7 card and clipped to its corners.</summary>
    public Node? Front { get; set; }

    /// <summary>Custom back face content. When <see cref="Front"/> is set and <see cref="Back"/> is null, the card only tilts.</summary>
    public Node? Back { get; set; }

    /// <summary>Controlled flip state. Setting it smoothly turns the card (+180°) without raising flip callbacks.</summary>
    public bool? IsFlipped { get; set; }

    /// <summary>Maximum tilt angle in degrees at the card's edges (0..60; 0 disables tilt). Default 14.</summary>
    public double MaxTilt { get; set; } = HoloCardMath.DefaultMaxTilt;

    /// <summary>Strength of the foil, glitter, and glare (0..1; 0 leaves the content plain). Default 1.</summary>
    public double Intensity { get; set; } = 1.0;

    /// <summary>Optional explicit card width in px (5:7 aspect ratio). Defaults to 300 px.</summary>
    public double? Width { get; set; }

    /// <summary>Corner radius in px. Default 22.</summary>
    public double CornerRadius { get; set; } = HoloCardMath.DefaultCornerRadius;

    /// <summary>Accessible name for the card.</summary>
    public string Label { get; set; } = "Holographic member card";

    /// <summary>Accessible role description when flippable (default <c>"flip card"</c>).</summary>
    public string RoleDescription { get; set; } = "flip card";

    /// <summary>Optional per-instance reduced motion override.</summary>
    public bool? ReducedMotion { get; set; }

    /// <summary>Optional per-instance motion level override (<see cref="ArcMotionLevel.Full"/>, <see cref="ArcMotionLevel.Reduced"/>, <see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional controlled X tilt override in degrees.</summary>
    public double? TiltX { get; set; }

    /// <summary>Optional controlled Y tilt override in degrees.</summary>
    public double? TiltY { get; set; }

    /// <summary>When true, disables flipping even when using built-in default faces.</summary>
    public bool TiltOnly { get; set; }

    /// <summary>Raised when a click, tap, keyboard press, or <see cref="Flip(HoloCardFlipSide)"/> turns the card over.</summary>
    public Action<bool>? OnFlippedChanged { get; set; }

    /// <summary>Raised with full <see cref="HoloCardFlippedEventArgs"/> (including flip direction) on user or programmatic flip.</summary>
    public Action<HoloCardFlippedEventArgs>? FlippedChanged { get; set; }

    // Default curated card content properties (preserved for backwards compatibility when Front/Back are omitted).
    public string BadgeText { get; set; } = "Patron";
    public string FrontTitle { get; set; } = "Mira Okafor";
    public string FrontSubtitle { get; set; } = "Night observer";
    public string SerialNumber { get; set; } = "Pass LX-0417-MO";
    public string BackTitle { get; set; } = "Clear skies";
    public string BackDetail { get; set; } = "Telescope bay 4, Fridays at dusk";

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Whether the card has a back and can flip (otherwise it only tilts).</summary>
    public bool CanFlip => !TiltOnly && (Back is not null || Front is null);

    /// <summary>Current effective flipped state (target side once settled).</summary>
    public bool EffectiveIsFlipped => CanFlip && (IsFlipped ?? _uncontrolledFlipped);

    /// <summary>Current spring-evaluated tilt around X (degrees).</summary>
    public double CurrentTiltX => TiltX ?? _tiltX;

    /// <summary>Current spring-evaluated tilt around Y (degrees).</summary>
    public double CurrentTiltY => TiltY ?? _tiltY;

    /// <summary>Current spring-evaluated light X position (0..1).</summary>
    public double CurrentLightX => _lightX;

    /// <summary>Current spring-evaluated light Y position (0..1).</summary>
    public double CurrentLightY => _lightY;

    /// <summary>Current spring-evaluated hover progress (0..1).</summary>
    public double CurrentHover => _hover;

    /// <summary>Current accumulated flip angle in degrees.</summary>
    public double CurrentFlipAngle => _flipAngle;

    /// <summary>Current flip target angle in degrees.</summary>
    public double CurrentFlipTarget => _flipTarget;

    /// <summary>Current reduced-motion cross-fade progress (0 = front, 1 = back).</summary>
    public double CurrentFade => _fade;

    /// <summary>Whether a 3D flip spring is currently in motion.</summary>
    public bool IsFlipping => _isFlipping;

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _pressed = false;
        _touchPointerId = -1;
        _frontSheen.Dispose();
        _backSheen.Dispose();
    }

    /// <summary>Turns the card over (+180°) and raises flip callbacks. Does nothing in tilt-only mode.</summary>
    public void Flip() => Flip(HoloCardFlipSide.Programmatic);

    /// <summary>
    /// Turns the card over: +180° to the right, or −180° back to the left for <see cref="HoloCardFlipSide.Left"/>.
    /// Raises <see cref="OnFlippedChanged"/> and <see cref="FlippedChanged"/>. Does nothing in tilt-only mode.
    /// </summary>
    public void Flip(HoloCardFlipSide side)
    {
        if (!CanFlip)
        {
            return;
        }

        _flipTarget = HoloCardMath.NextFlipTarget(_flipTarget, side);
        bool nextFlipped = HoloCardMath.IsFlippedAt(_flipTarget);
        _uncontrolledFlipped = nextFlipped;
        StartFlip(ResolveMotionLevel(subscribe: false));
        OnFlippedChanged?.Invoke(nextFlipped);
        FlippedChanged?.Invoke(new HoloCardFlippedEventArgs(nextFlipped, side));
    }

    protected override Node Build()
    {
        ArcMotionLevel motion = ResolveMotionLevel(subscribe: true);
        bool canFlip = CanFlip;
        double maxTilt = HoloCardMath.CoerceMaxTilt(MaxTilt);
        double intensity = HoloCardMath.CoerceIntensity(Intensity);
        float radius = (float)Math.Clamp(double.IsFinite(CornerRadius) ? CornerRadius : HoloCardMath.DefaultCornerRadius, 0.0, 64.0);
        double resolvedWidth = Width is { } w && double.IsFinite(w) && w > 0.0 ? w : HoloCardMath.DefaultMaxWidth;
        var cardSize = HoloCardMath.CardSize(resolvedWidth, double.PositiveInfinity, resolvedWidth);

        SyncPropsOnBuild(motion, canFlip, maxTilt);

        bool full = motion == ArcMotionLevel.Full;
        ComputeFrameState(
            full,
            canFlip,
            maxTilt,
            out double effTiltX,
            out double effTiltY,
            out double effHover,
            out double effFlip,
            out double effFade,
            out double effLightX,
            out double effLightY);

        string tiltTransform = full ? FormatTiltTransform(effHover, effTiltX, effTiltY) : "none";
        string shadowCss = FormatShadowCss(effTiltX, effTiltY, effHover);
        string frontTransform = full ? FormatFaceTransform(effHover, effTiltX, effTiltY + effFlip) : "none";
        string backTransform = full ? FormatFaceTransform(effHover, effTiltX, effTiltY + effFlip + 180.0) : "none";
        float frontOpacity = full ? 1f : (float)Math.Clamp(1.0 - effFade, 0.0, 1.0);
        float backOpacity = full ? 1f : (float)Math.Clamp(effFade, 0.0, 1.0);
        bool flipped = canFlip && HoloCardMath.IsFlippedAt(_flipTarget);

        var shadow = new Div
        {
            Ref = _shadowRef,
            Class = "pointer-events-none absolute",
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"left: {HoloCardMath.ShadowInsetX * 100.0:0.##}%; right: {HoloCardMath.ShadowInsetX * 100.0:0.##}%; top: {HoloCardMath.ShadowInsetY * 100.0:0.##}%; bottom: {HoloCardMath.ShadowInsetY * 100.0:0.##}%; border-radius: {radius:0.##}px; transform-origin: 50% 50%; transform: {tiltTransform}; box-shadow: {shadowCss};"),
        };
        shadow.Attributes["data-slot"] = "arc-holo-card-shadow";
        shadow.Attributes["aria-hidden"] = "true";

        var frontSheenCanvas = new DrawingSurface(ctx => PaintSheen(ctx, isFront: true))
        {
            Ref = _frontSheenRef,
            Width = cardSize.Width,
            Height = cardSize.Height,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };
        frontSheenCanvas.Attributes["aria-hidden"] = "true";

        Node frontContent = Front ?? BuildDefaultFront();
        var frontFace = new Div
        {
            Ref = _frontFaceRef,
            Class = "pointer-events-none absolute inset-0 overflow-hidden bg-surface-raised",
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"border-radius: {radius:0.##}px; backface-visibility: hidden; transform-origin: 50% 50%; transform: {frontTransform}; opacity: {frontOpacity:0.###};"),
            Children = [frontContent, frontSheenCanvas],
        };
        frontFace.Attributes["data-slot"] = "arc-holo-card-front";

        var cardChildren = new NodeList(4) { shadow, frontFace };

        if (canFlip)
        {
            var backSheenCanvas = new DrawingSurface(ctx => PaintSheen(ctx, isFront: false))
            {
                Ref = _backSheenRef,
                Width = cardSize.Width,
                Height = cardSize.Height,
                Class = "pointer-events-none absolute inset-0 h-full w-full",
            };
            backSheenCanvas.Attributes["aria-hidden"] = "true";

            Node backContent = Back ?? BuildDefaultBack();
            var backFace = new Div
            {
                Ref = _backFaceRef,
                Class = "pointer-events-none absolute inset-0 overflow-hidden bg-surface-raised",
                Style = string.Create(
                    CultureInfo.InvariantCulture,
                    $"border-radius: {radius:0.##}px; backface-visibility: hidden; transform-origin: 50% 50%; transform: {backTransform}; opacity: {backOpacity:0.###};"),
                Children = [backContent, backSheenCanvas],
            };
            backFace.Attributes["data-slot"] = "arc-holo-card-back";
            cardChildren.Add(backFace);

            var focusRing = new Div
            {
                Ref = _focusRingRef,
                Class = "pointer-events-none absolute border-2 border-focus-ring opacity-0 group-focus-visible:opacity-100",
                Style = FormattableString.Invariant(
                    $"inset: -4px; border-radius: {radius + 4f:0.##}px; transform-origin: 50% 50%; transform: {tiltTransform};"),
            };
            focusRing.Attributes["data-slot"] = "arc-holo-card-focus-ring";
            focusRing.Attributes["aria-hidden"] = "true";
            cardChildren.Add(focusRing);
        }

        // Keep refs coherent if intensity/tilt/motion changed during a parent rebuild.
        _ = intensity;
        _ = effLightX;
        _ = effLightY;
        if (_initialized && _cardRef.Current is not null)
        {
            ApplyMotionToElements();
        }

        var card = new Div
        {
            Ref = _cardRef,
            TabIndex = canFlip ? 0 : null,
            Class = canFlip
                ? "group relative select-none cursor-pointer outline-none"
                : "relative select-none cursor-default outline-none",
            Style = FormattableString.Invariant($"width: {cardSize.Width:0.##}px; height: {cardSize.Height:0.##}px;"),
            OnPointerEnter = HandlePointerMove,
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnKeyDown = HandleKeyDown,
            Children = cardChildren,
        };
        card.Attributes["role"] = canFlip ? "button" : "group";
        card.Attributes["aria-label"] = Label;
        if (canFlip)
        {
            card.Attributes["aria-roledescription"] = RoleDescription;
            card.Attributes["aria-pressed"] = flipped ? "true" : "false";
        }
        card.Attributes["data-slot"] = "arc-holo-card-face";
        card.Attributes["data-flipped"] = flipped ? "true" : "false";
        card.Attributes["data-flipping"] = _isFlipping ? "true" : "false";
        card.Attributes["data-tilt-only"] = canFlip ? "false" : "true";

        return ArcSpecialParts.Style(
            new Div { Children = [card] },
            "arc-holo-card",
            "inline-flex flex-col items-center justify-center",
            Class,
            Rest);
    }

    private void SyncPropsOnBuild(ArcMotionLevel motion, bool canFlip, double maxTilt)
    {
        if (!_initialized)
        {
            _initialized = true;
            _lastMotionLevel = motion;
            bool startFlipped = canFlip && (IsFlipped ?? false);
            _uncontrolledFlipped = startFlipped;
            _flipTarget = startFlipped ? 180.0 : 0.0;
            _flipAngle = _flipTarget;
            _flipVel = 0.0;
            _fade = startFlipped ? 1.0 : 0.0;
            _fadeStart = _fade;
            _fadeTarget = _fade;
            _fadeElapsed = FadeDurationSeconds;
            return;
        }

        if (_lastMotionLevel != motion)
        {
            _lastMotionLevel = motion;
            if (motion != ArcMotionLevel.Full)
            {
                ResetTiltToRest(jump: true);
                _flipAngle = _flipTarget;
                _flipVel = 0.0;
                _isFlipping = false;
                double snappedFade = canFlip && HoloCardMath.IsFlippedAt(_flipTarget) ? 1.0 : 0.0;
                _fade = snappedFade;
                _fadeStart = snappedFade;
                _fadeTarget = snappedFade;
                _fadeElapsed = FadeDurationSeconds;
            }
        }

        if (!canFlip)
        {
            _uncontrolledFlipped = false;
            _flipTarget = 0.0;
            _flipAngle = 0.0;
            _flipVel = 0.0;
            _isFlipping = false;
            _fade = 0.0;
            _fadeStart = 0.0;
            _fadeTarget = 0.0;
            _fadeElapsed = FadeDurationSeconds;
            return;
        }

        if (IsFlipped.HasValue && HoloCardMath.IsFlippedAt(_flipTarget) != IsFlipped.Value)
        {
            _flipTarget = HoloCardMath.NextFlipTarget(_flipTarget, HoloCardFlipSide.Programmatic);
            _uncontrolledFlipped = IsFlipped.Value;
            StartFlip(motion);
        }

        if (_hoverTarget > 0.0)
        {
            (_tiltTargetX, _tiltTargetY) = HoloCardMath.Tilt(_lightTargetX, _lightTargetY, maxTilt);
        }
    }

    private void PaintSheen(DrawingSurfacePaintContext ctx, bool isFront)
    {
        ArcMotionLevel motion = ResolveMotionLevel(subscribe: false);
        bool full = motion == ArcMotionLevel.Full;
        bool canFlip = CanFlip;
        double maxTilt = HoloCardMath.CoerceMaxTilt(MaxTilt);
        double intensity = HoloCardMath.CoerceIntensity(Intensity);
        float radius = (float)Math.Clamp(double.IsFinite(CornerRadius) ? CornerRadius : HoloCardMath.DefaultCornerRadius, 0.0, 64.0);

        ComputeFrameState(
            full,
            canFlip,
            maxTilt,
            out _,
            out _,
            out double effHover,
            out double effFlip,
            out _,
            out double effLightX,
            out double effLightY);

        double shine = HoloCardMath.Shine(effHover, effFlip);
        var baker = isFront ? _frontSheen : _backSheen;
        baker.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.Scale,
            effLightX,
            effLightY,
            shine,
            effFlip,
            intensity,
            showsGlitter: isFront && full,
            cornerRadius: radius);
    }

    // ---- Input handling ----

    private void HandlePointerMove(PointerEvent e)
    {
        if (_touchPointerId >= 0 && e.PointerId == _touchPointerId)
        {
            if (Distance(e.Position, _touchStart) > HoloCardMath.TapSlop)
            {
                _touchMoved = true;
            }
            Follow(e.Position, hover: false);
            return;
        }

        if (e.PointerType == PointerType.Touch)
        {
            return;
        }

        if (TryGetCardRect(out var rect) && Contains(rect, e.Position))
        {
            Follow(e.Position, hover: true);
        }
        else
        {
            ResetTiltToRest(jump: false);
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_touchPointerId < 0)
        {
            ResetTiltToRest(jump: false);
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (!TryGetCardRect(out var rect) || !Contains(rect, e.Position))
        {
            return;
        }

        if (e.PointerType == PointerType.Touch)
        {
            _touchPointerId = e.PointerId;
            _touchStart = e.Position;
            _touchMoved = false;
            _cardRef.Current?.SetPointerCapture(e.PointerId);
            Follow(e.Position, hover: false);
        }
        else if (e.Button == PointerButtons.Left || (e.Buttons & PointerButtons.Left) != 0)
        {
            _pressed = true;
        }
        else
        {
            return;
        }

        if (CanFlip)
        {
            _cardRef.Current?.Focus();
        }
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (_touchPointerId >= 0 && e.PointerId == _touchPointerId)
        {
            bool tapped = !_touchMoved;
            _touchPointerId = -1;
            _cardRef.Current?.ReleasePointerCapture(e.PointerId);
            ResetTiltToRest(jump: false);
            if (tapped && TryGetCardRect(out var touchRect) && Contains(touchRect, e.Position))
            {
                FlipFrom(e.Position, touchRect);
            }
            return;
        }

        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        if (e.Button == PointerButtons.Left && TryGetCardRect(out var rect) && Contains(rect, e.Position))
        {
            FlipFrom(e.Position, rect);
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_touchPointerId >= 0 && e.PointerId == _touchPointerId)
        {
            _touchPointerId = -1;
            _cardRef.Current?.ReleasePointerCapture(e.PointerId);
            ResetTiltToRest(jump: false);
        }
        _pressed = false;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || !CanFlip || e.Modifiers != KeyModifiers.None)
        {
            return;
        }

        if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) ||
            string.Equals(e.Key, " ", StringComparison.Ordinal) ||
            e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space)
        {
            e.PreventDefault();
            Flip(HoloCardFlipSide.Keyboard);
        }
    }

    private void FlipFrom(Point position, Rect rect)
    {
        if (!CanFlip)
        {
            return;
        }

        HoloCardFlipSide side = position.X < rect.Left + rect.Width * 0.5f
            ? HoloCardFlipSide.Left
            : HoloCardFlipSide.Right;
        Flip(side);
    }

    private void Follow(Point position, bool hover)
    {
        if (ResolveMotionLevel(subscribe: false) != ArcMotionLevel.Full)
        {
            return;
        }

        if (!TryGetCardRect(out var rect))
        {
            return;
        }

        var (px, py) = HoloCardMath.Normalize(position.X - rect.Left, position.Y - rect.Top, rect.Width, rect.Height);
        double maxTilt = HoloCardMath.CoerceMaxTilt(MaxTilt);
        (_tiltTargetX, _tiltTargetY) = HoloCardMath.Tilt(px, py, maxTilt);
        _lightTargetX = px;
        _lightTargetY = py;
        if (hover)
        {
            _hoverTarget = 1.0;
        }
        EnsureAnim();
    }

    private void ResetTiltToRest(bool jump)
    {
        _tiltTargetX = 0.0;
        _tiltTargetY = 0.0;
        _lightTargetX = 0.5;
        _lightTargetY = 0.5;
        _hoverTarget = 0.0;

        if (jump)
        {
            _tiltX = 0.0;
            _tiltY = 0.0;
            _tiltVx = 0.0;
            _tiltVy = 0.0;
            _lightX = 0.5;
            _lightY = 0.5;
            _lightVx = 0.0;
            _lightVy = 0.0;
            _hover = 0.0;
            _hoverVel = 0.0;
            ApplyMotionToElements();
            return;
        }

        EnsureAnim();
    }

    private void StartFlip(ArcMotionLevel motion)
    {
        bool flipped = HoloCardMath.IsFlippedAt(_flipTarget);
        if (motion == ArcMotionLevel.Full)
        {
            _fade = flipped ? 1.0 : 0.0;
            _fadeStart = _fade;
            _fadeTarget = _fade;
            _fadeElapsed = FadeDurationSeconds;
            _isFlipping = true;
            EnsureAnim();
        }
        else if (motion == ArcMotionLevel.Reduced)
        {
            // Reduced motion: no 3D spin; smooth 240 ms cross-fade between faces.
            _flipAngle = _flipTarget;
            _flipVel = 0.0;
            _isFlipping = false;
            _fadeStart = _fade;
            _fadeTarget = flipped ? 1.0 : 0.0;
            _fadeElapsed = 0.0;
            EnsureAnim();
        }
        else
        {
            // Off motion: snap immediately.
            _flipAngle = _flipTarget;
            _flipVel = 0.0;
            _isFlipping = false;
            _fade = flipped ? 1.0 : 0.0;
            _fadeStart = _fade;
            _fadeTarget = _fade;
            _fadeElapsed = FadeDurationSeconds;
            ApplyMotionToElements();
        }
    }

    private void EnsureAnim()
    {
        ArcMotionLevel motion = ResolveMotionLevel(subscribe: false);
        if (motion == ArcMotionLevel.Off || Root?.Clock is null)
        {
            _tiltX = _tiltTargetX;
            _tiltY = _tiltTargetY;
            _tiltVx = 0.0;
            _tiltVy = 0.0;
            _lightX = _lightTargetX;
            _lightY = _lightTargetY;
            _lightVx = 0.0;
            _lightVy = 0.0;
            _hover = _hoverTarget;
            _hoverVel = 0.0;
            _flipAngle = _flipTarget;
            _flipVel = 0.0;
            _isFlipping = false;
            _fade = _fadeTarget;
            _fadeStart = _fadeTarget;
            _fadeElapsed = FadeDurationSeconds;
            ApplyMotionToElements();
            return;
        }

        ApplyMotionToElements();
        if (_animTimer is not null)
        {
            return;
        }
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted)
            {
                return;
            }

            const double dt = 1.0 / 60.0;
            ArcMotionLevel motion = ResolveMotionLevel(subscribe: false);
            bool active = false;

            if (motion == ArcMotionLevel.Full)
            {
                bool tx = StepSpring(ref _tiltX, ref _tiltVx, _tiltTargetX, dt, in s_tiltSpring, 0.01, 0.05);
                bool ty = StepSpring(ref _tiltY, ref _tiltVy, _tiltTargetY, dt, in s_tiltSpring, 0.01, 0.05);
                bool lx = StepSpring(ref _lightX, ref _lightVx, _lightTargetX, dt, in s_lightSpring, 0.001, 0.005);
                bool ly = StepSpring(ref _lightY, ref _lightVy, _lightTargetY, dt, in s_lightSpring, 0.001, 0.005);
                bool hv = StepSpring(ref _hover, ref _hoverVel, _hoverTarget, dt, in s_lightSpring, 0.001, 0.005);
                bool fl = StepSpring(ref _flipAngle, ref _flipVel, _flipTarget, dt, in s_flipSpring, 0.02, 0.08);
                _isFlipping = fl;
                active = tx || ty || lx || ly || hv || fl;
            }
            else if (motion == ArcMotionLevel.Reduced)
            {
                if (_fadeElapsed < FadeDurationSeconds)
                {
                    _fadeElapsed = Math.Min(FadeDurationSeconds, _fadeElapsed + dt);
                    double u = _fadeElapsed / FadeDurationSeconds;
                    // Standard ease-out curve approximating cubic-bezier(0.2, 0, 0, 1).
                    double eased = 1.0 - Math.Pow(1.0 - u, 3.0);
                    _fade = _fadeStart + (_fadeTarget - _fadeStart) * eased;
                    active = _fadeElapsed < FadeDurationSeconds;
                    if (!active)
                    {
                        _fade = _fadeTarget;
                    }
                }
            }

            ApplyMotionToElements();
            if (active)
            {
                ScheduleTick();
            }
        });
    }

    private void ApplyMotionToElements()
    {
        ArcMotionLevel motion = ResolveMotionLevel(subscribe: false);
        bool full = motion == ArcMotionLevel.Full;
        bool canFlip = CanFlip;
        double maxTilt = HoloCardMath.CoerceMaxTilt(MaxTilt);
        double intensity = HoloCardMath.CoerceIntensity(Intensity);

        ComputeFrameState(
            full,
            canFlip,
            maxTilt,
            out double effTiltX,
            out double effTiltY,
            out double effHover,
            out double effFlip,
            out double effFade,
            out double effLightX,
            out double effLightY);

        string tiltTransform = full ? FormatTiltTransform(effHover, effTiltX, effTiltY) : "none";
        var (sox, soy) = HoloCardMath.ShadowOffset(effTiltX, effTiltY);
        double shadowAlpha = Math.Clamp(HoloCardMath.ShadowAlpha(effHover), 0.0, 1.0);
        bool shadowChanged = _lastShadowCss is null
            || double.IsNaN(_lastShadowAlpha)
            || Math.Abs(sox - _lastShadowOx) >= 0.05
            || Math.Abs(soy - _lastShadowOy) >= 0.05
            || Math.Abs(shadowAlpha - _lastShadowAlpha) >= 0.002;
        if (shadowChanged)
        {
            _lastShadowOx = sox;
            _lastShadowOy = soy;
            _lastShadowAlpha = shadowAlpha;
            _lastShadowCss = FormattableString.Invariant(
                $"{sox:0.##}px {soy:0.##}px {HoloCardMath.ShadowBlur:0}px {HoloCardMath.ShadowSpread:0}px rgba(0, 0, 0, {shadowAlpha:0.###})");
        }
        bool tiltChanged = !string.Equals(_lastTiltTransform, tiltTransform, StringComparison.Ordinal);
        _lastTiltTransform = tiltTransform;

        string frontTransform = full ? FormatFaceTransform(effHover, effTiltX, effTiltY + effFlip) : "none";
        string backTransform = full ? FormatFaceTransform(effHover, effTiltX, effTiltY + effFlip + 180.0) : "none";
        float frontOpacity = full ? 1f : (float)Math.Clamp(1.0 - effFade, 0.0, 1.0);
        float backOpacity = full ? 1f : (float)Math.Clamp(effFade, 0.0, 1.0);
        bool flipped = canFlip && HoloCardMath.IsFlippedAt(_flipTarget);

        if (_shadowRef.Current is { } shadowEl && (shadowChanged || tiltChanged))
        {
            if (shadowChanged && tiltChanged)
            {
                shadowEl.SetStyleOverrides([
                    new("transform", tiltTransform),
                    new("box-shadow", _lastShadowCss!),
                ]);
            }
            else if (tiltChanged)
            {
                shadowEl.SetStyleOverride("transform", tiltTransform);
            }
            else
            {
                shadowEl.SetStyleOverride("box-shadow", _lastShadowCss!);
            }
        }

        if (_focusRingRef.Current is { } ringEl
            && tiltChanged
            && (_cardRef.Current?.States.HasFlag(PseudoStates.FocusVisible) ?? false))
        {
            ringEl.SetStyleOverride("transform", tiltTransform);
        }

        double shine = HoloCardMath.Shine(effHover, effFlip);
        bool frontFacing = !full || Math.Cos(HoloCardMath.Radians(effTiltY + effFlip)) >= -0.15;
        bool backFacing = canFlip && (!full || Math.Cos(HoloCardMath.Radians(effTiltY + effFlip + 180.0)) >= -0.15);

        if (_frontFaceRef.Current is { } frontEl && (frontFacing || _isFlipping || !full))
        {
            bool tfDirty = !string.Equals(_lastFrontTransform, frontTransform, StringComparison.Ordinal);
            bool opDirty = float.IsNaN(_lastFrontOpacity) || MathF.Abs(_lastFrontOpacity - frontOpacity) >= 0.001f;
            if (tfDirty || opDirty)
            {
                _lastFrontTransform = frontTransform;
                _lastFrontOpacity = frontOpacity;
                if (tfDirty && opDirty)
                {
                    frontEl.SetStyleOverrides([
                        new("transform", frontTransform),
                        new("opacity", frontOpacity.ToString("0.###", CultureInfo.InvariantCulture)),
                    ]);
                }
                else if (tfDirty)
                {
                    frontEl.SetStyleOverride("transform", frontTransform);
                }
                else
                {
                    frontEl.SetStyleOverride("opacity", frontOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                }
            }
        }

        if (_backFaceRef.Current is { } backEl && (backFacing || _isFlipping || !full))
        {
            bool tfDirty = !string.Equals(_lastBackTransform, backTransform, StringComparison.Ordinal);
            bool opDirty = float.IsNaN(_lastBackOpacity) || MathF.Abs(_lastBackOpacity - backOpacity) >= 0.001f;
            if (tfDirty || opDirty)
            {
                _lastBackTransform = backTransform;
                _lastBackOpacity = backOpacity;
                if (tfDirty && opDirty)
                {
                    backEl.SetStyleOverrides([
                        new("transform", backTransform),
                        new("opacity", backOpacity.ToString("0.###", CultureInfo.InvariantCulture)),
                    ]);
                }
                else if (tfDirty)
                {
                    backEl.SetStyleOverride("transform", backTransform);
                }
                else
                {
                    backEl.SetStyleOverride("opacity", backOpacity.ToString("0.###", CultureInfo.InvariantCulture));
                }
            }
        }

        if (_cardRef.Current is { } cardEl && (_lastAttrFlipped != flipped || _lastAttrFlipping != _isFlipping))
        {
            _lastAttrFlipped = flipped;
            _lastAttrFlipping = _isFlipping;
            cardEl.SetAttributeOverride("data-flipped", flipped ? "true" : "false");
            cardEl.SetAttributeOverride("data-flipping", _isFlipping ? "true" : "false");
            if (canFlip)
            {
                cardEl.SetAttributeOverride("aria-pressed", flipped ? "true" : "false");
            }
        }

        if (frontFacing && _frontSheen.NeedsBake(effLightX, effLightY, shine, effFlip, intensity, showsGlitter: full))
        {
            (_frontSheenRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (backFacing && _backSheen.NeedsBake(effLightX, effLightY, shine, effFlip, intensity, showsGlitter: false))
        {
            (_backSheenRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void ComputeFrameState(
        bool full,
        bool canFlip,
        double maxTilt,
        out double effTiltX,
        out double effTiltY,
        out double effHover,
        out double effFlip,
        out double effFade,
        out double effLightX,
        out double effLightY)
    {
        if (!full)
        {
            effTiltX = 0.0;
            effTiltY = 0.0;
            effHover = 0.0;
            effFlip = 0.0;
            effFade = canFlip ? Math.Clamp(_fade, 0.0, 1.0) : 0.0;
            effLightX = 0.5;
            effLightY = 0.5;
            return;
        }

        bool controlledTilt = TiltX.HasValue || TiltY.HasValue;
        effTiltX = TiltX ?? _tiltX;
        effTiltY = TiltY ?? _tiltY;
        effFlip = canFlip ? _flipAngle : 0.0;
        effFade = canFlip && HoloCardMath.IsFlippedAt(_flipTarget) ? 1.0 : 0.0;

        if (controlledTilt)
        {
            double range = Math.Max(1.0, maxTilt);
            effLightX = Math.Clamp(0.5 + effTiltY / (2.0 * range), 0.0, 1.0);
            effLightY = Math.Clamp(0.5 - effTiltX / (2.0 * range), 0.0, 1.0);
            effHover = Math.Abs(effTiltX) > 0.01 || Math.Abs(effTiltY) > 0.01 ? 1.0 : _hover;
        }
        else
        {
            effLightX = _lightX;
            effLightY = _lightY;
            effHover = _hover;
        }
    }

    private ArcMotionLevel ResolveMotionLevel(bool subscribe)
    {
        if (MotionLevel.HasValue)
        {
            return MotionLevel.Value;
        }
        if (ReducedMotion.HasValue)
        {
            return ReducedMotion.Value ? ArcMotionLevel.Reduced : ArcMotionLevel.Full;
        }
        return subscribe ? ArcThemeManager.MotionLevel : ArcThemeManager.Peek().MotionLevel;
    }

    private bool TryGetCardRect(out Rect rect)
    {
        if (_cardRef.Current is not { } el)
        {
            rect = default;
            return false;
        }
        rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        return rect.IsFinite && rect.Width > 1f && rect.Height > 1f;
    }

    private static bool Contains(Rect rect, Point p)
        => p.X >= rect.Left && p.X <= rect.Right && p.Y >= rect.Top && p.Y <= rect.Bottom;

    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double epsPos, double epsVel)
    {
        double dx = value - target;
        if (Math.Abs(dx) < epsPos && Math.Abs(velocity) < epsVel)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        if (Math.Abs(nextDx) < epsPos && Math.Abs(nextV) < epsVel)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    private static string FormatTiltTransform(double hover, double rotateX, double rotateY)
    {
        double scale = HoloCardMath.Scale(hover);
        return FormattableString.Invariant(
            $"perspective({HoloCardMath.Perspective:0}px) scale({scale:0.####}) rotateX({rotateX:0.###}deg) rotateY({rotateY:0.###}deg)");
    }

    private static string FormatFaceTransform(double hover, double rotateX, double yaw)
    {
        double scale = HoloCardMath.Scale(hover);
        return FormattableString.Invariant(
            $"perspective({HoloCardMath.Perspective:0}px) scale({scale:0.####}) rotateX({rotateX:0.###}deg) rotateY({yaw:0.###}deg)");
    }

    private static string FormatShadowCss(double rotateX, double rotateY, double hover)
    {
        var (ox, oy) = HoloCardMath.ShadowOffset(rotateX, rotateY);
        double alpha = Math.Clamp(HoloCardMath.ShadowAlpha(hover), 0.0, 1.0);
        return FormattableString.Invariant(
            $"{ox:0.##}px {oy:0.##}px {HoloCardMath.ShadowBlur:0}px {HoloCardMath.ShadowSpread:0}px rgba(0, 0, 0, {alpha:0.###})");
    }

    // ---- Built-in default curated pass (Lumen Society Patron pass, matching official Preview) ----

    private Node BuildDefaultFront()
    {
        return new Div
        {
            Class = "relative flex h-full w-full flex-col justify-end",
            Style = "background: #0D0D0D;",
            Children =
            [
                // Top 66% art stage: dusk sky gradient + sun + three mountain ridges + seamless stock fade
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 top-0 overflow-visible",
                    Style = "height: 66%; background: linear-gradient(180deg, #F8E5CB 0%, #F1AA92 70%, #F1AA92 100%);",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_defaultSunsetArt)
                        {
                            Class = "block h-full w-full",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute inset-x-0 top-0",
                            Style = "bottom: -24px; background: linear-gradient(180deg, rgba(13, 13, 13, 0) 50.5%, #0D0D0D 91.8%, #0D0D0D 100%);",
                        },
                    ],
                },
                // Top emblem + Patron pill overlay
                new Div
                {
                    Class = "absolute flex items-center justify-between",
                    Style = "left: 20px; right: 20px; top: 20px; height: 24px;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_lumenMarkFront)
                        {
                            Class = "block shrink-0",
                            Style = "width: 24px; height: 24px;",
                        },
                        new Span(BadgeText)
                        {
                            Class = "inline-flex items-center rounded-full font-medium",
                            Style = "background: #EBEBEB; color: #0D0D0D; padding: 2px 10px; font-size: 12px; line-height: 16.8px;",
                        },
                    ],
                },
                // Bottom 34% typography + stats (never clips into bottom edge)
                new Div
                {
                    Class = "relative z-10 flex flex-col shrink-0",
                    Style = "padding: 0 20px 20px 20px; gap: 2px;",
                    Children =
                    [
                        new UIText(FrontTitle)
                        {
                            Class = "font-medium",
                            Style = "font-size: 26px; line-height: 30px; letter-spacing: -0.28px; color: #F5F5F5; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;",
                        },
                        new UIText(FrontSubtitle)
                        {
                            Style = "font-size: 14px; line-height: 19.6px; color: #B7B7B7; margin-bottom: 12px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;",
                        },
                        new Div
                        {
                            Class = "grid grid-cols-2",
                            Style = "border-top: 1px solid rgba(255, 255, 255, 0.14); padding-top: 12px; gap: 12px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new UIText("Hours logged") { Style = "font-size: 12px; line-height: 16.8px; color: #9E9E9E;" },
                                        new UIText("1184") { Class = "font-medium", Style = "font-size: 14px; line-height: 19.6px; color: #F5F5F5;" },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new UIText("Sky photos") { Style = "font-size: 12px; line-height: 16.8px; color: #9E9E9E;" },
                                        new UIText("312") { Class = "font-medium", Style = "font-size: 14px; line-height: 19.6px; color: #F5F5F5;" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildDefaultBack()
    {
        return new Div
        {
            Class = "relative flex h-full w-full flex-col items-center justify-center",
            Style = "background: #0D0D0D;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center text-center",
                    Style = "padding: 24px; gap: 8px;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_lumenMarkBack)
                        {
                            Class = "block",
                            Style = "width: 72px; height: 72px; margin-bottom: 16px;",
                        },
                        new UIText(BackTitle)
                        {
                            Class = "font-medium text-center",
                            Style = "font-size: 28px; line-height: 30.8px; color: #F5F5F5;",
                        },
                        new UIText(BackDetail)
                        {
                            Class = "text-center",
                            Style = "font-size: 14px; line-height: 19.6px; color: #B1B1B1;",
                        },
                    ],
                },
                new UIText(SerialNumber)
                {
                    Class = "absolute inset-x-0 text-center",
                    Style = "bottom: 20px; font-size: 12px; line-height: 16.8px; color: #929292;",
                },
            ],
        };
    }
}
