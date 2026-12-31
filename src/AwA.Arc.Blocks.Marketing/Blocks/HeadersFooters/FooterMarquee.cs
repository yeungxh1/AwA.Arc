// Ported from Arc's footer-marquee block (MIT).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Headquarters location and time zone shown with a live local clock in <see cref="FooterMarquee"/>.</summary>
public sealed record FooterMarqueeLocation(string City, string TimeZoneId);

/// <summary>One navigation link inside <see cref="FooterMarquee"/>.</summary>
public sealed record FooterMarqueeLink(string Label, string? Href = null, string? Badge = null, bool IsExternal = false);

/// <summary>One titled column of links inside <see cref="FooterMarquee"/>.</summary>
public sealed record FooterMarqueeColumn(string Title, IReadOnlyList<FooterMarqueeLink> Links);

/// <summary>Navigation event emitted when a link inside <see cref="FooterMarquee"/> is clicked.</summary>
public sealed record FooterMarqueeNavigateEventArgs(FooterMarqueeLink Link, string Section);

/// <summary>
/// Marketing footer that closes with a moving wordmark: brand intro with a local clock, link columns, a legal row, and a strip that
/// cruises, slows under the pointer, follows drags and flings, speeds up with the page scroll, and leans with its velocity.
/// Below <see cref="ArcMotionLevel.Full"/> the strip is one still wordmark.
/// </summary>
/// <remarks>
/// The wordmarks are drawn once. Travel, lean and star rotation are compositor slots, so a moving strip runs no layout and paints
/// nothing, and the loop stops entirely while the strip is off screen.
/// </remarks>
public sealed partial class FooterMarquee : Component
{
    private const double HoverEnterTau = 0.16;
    private const double HoverExitTau = 0.22;
    private const double ScrollTargetDecayTau = 0.14;
    private const double FlingDecayTau = 0.55;
    private const double DragVelocityDecayTau = 0.08;
    private const double ScrollImpulseGain = 6.0;
    private const double MaxScrollVelocity = 2600.0;
    private const double MaxFlingVelocity = 3600.0;
    private const double SkewPerPixelPerSecond = 0.012;
    private const double StarRotationPerPixel = 0.008;
    private const double MinDisplayFontSize = 56.0;
    private const double MaxDisplayFontSize = 168.0;
    private const double Overhang = 40.0; // covers the corners of a strip leaning by the largest skew

    private static readonly SpringSpec s_scrollSpring = SpringSpec.FromPhysical(180, 26);
    private static readonly SpringSpec s_skewSpring = SpringSpec.FromPhysical(220, 26);
    private static readonly string[] s_displayFonts = ["-apple-system", "SF Pro Display", "Inter", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif"];
    private static readonly VectorPath s_unitStarPath = BuildUnitStarPath();

    private static VectorPath BuildUnitStarPath()
    {
        // Unit-radius concave 4-point editorial star centered at origin
        var pb = new PathBuilder();
        pb.MoveTo(new Point(0f, -1f));
        pb.CubicTo(new Point(0.14f, -0.34f), new Point(0.34f, -0.14f), new Point(1f, 0f));
        pb.CubicTo(new Point(0.34f, 0.14f), new Point(0.14f, 0.34f), new Point(0f, 1f));
        pb.CubicTo(new Point(-0.14f, 0.34f), new Point(-0.34f, 0.14f), new Point(-1f, 0f));
        pb.CubicTo(new Point(-0.34f, -0.14f), new Point(-0.14f, -0.34f), new Point(0f, -1f));
        pb.Close();
        return pb.ToPath();
    }

    private readonly State<bool> _isPaused = new(false);

    private readonly Ref<Element> _stripRef = new();
    private readonly Ref<Element> _leanOuterRef = new();
    private readonly Ref<Element> _leanInnerRef = new();
    private readonly Ref<Element> _trackRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly List<Ref<Element>> _starRefs = new(6);
    private readonly SiteFrameLoop _loop;
    private readonly SiteViewObserver _view;
    private readonly Action<UIRoot> _onLayout;
    private readonly Action<ScrollEvent> _onScrolled;
    private UIRoot? _layoutRoot;
    private ScrollController? _scroller;
    private double _lastScrollY;
    private bool _visible;
    private int _copies = 1;

    // Strip text is laid out once per width, font and wordmark
    private TextEngine? _lastTextEngine;
    private string? _cachedWordmark;
    private string? _cachedSeparator;
    private float _cachedFontSize = -1f;
    private float _cachedWidth = -1f;
    private bool _cachedStatic;
    private TextLayout? _wordLayout;
    private TextLayout? _sepLayout;
    private double _wordW;
    private double _wordH;
    private double _sepGap;
    private double _starRadius;
    private double _unitWidth;
    private bool _useStarSep = true;

    // Kinetic strip physics state
    private double _position;
    private double _cruiseDirection = -1.0;
    private double _hoverFactor = 1.0;
    private double _scrollTargetVelocity;
    private double _scrollVelocity;
    private double _scrollAccel;
    private double _flingVelocity;
    private double _dragVelocity;
    private double _skewDegrees;
    private double _skewVelocity;
    private double _starAngle;

    private bool _isHovered;
    private bool _isDragging;
    private double _lastDragX;
    private TimeSpan _lastDragAt;

    private bool _readyFired;

    public FooterMarquee()
    {
        _loop = new SiteFrameLoop(Step);
        _view = new SiteViewObserver(_stripRef, OnView);
        _onLayout = _ => OnLayout();
        _onScrolled = _ => OnScrolled();
    }

    internal int BuildCount { get; private set; }
    internal int StripPaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _loop.IsActive;

    public string Wordmark { get; set; } = "Northwind";
    public string? Tagline { get; set; } = "Operations software for teams that move physical things.";
    public string Company { get; set; } = "Northwind Labs";
    public int? Year { get; set; }
    public FooterMarqueeLocation? Location { get; set; } = DefaultLocation;
    public IReadOnlyList<FooterMarqueeColumn>? Columns { get; set; }
    public IReadOnlyList<FooterMarqueeLink>? LegalLinks { get; set; }
    public string? SeparatorText { get; set; } = "✦";
    public double BaseSpeed { get; set; } = 68.0;
    public double HoverSpeedFactor { get; set; } = 0.18;
    public double MaxSkewDegrees { get; set; } = 12.0;
    public double ScrollBoost { get; set; } = 1.8;
    public bool IsDraggable { get; set; } = true;
    public bool IsBackToTopVisible { get; set; } = true;
    public bool ShowTopBorder { get; set; } = true;
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<FooterMarqueeNavigateEventArgs>? OnNavigate { get; set; }
    public Action? OnBackToTop { get; set; }
    public Action<FooterMarquee>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public bool IsPaused => _isPaused.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Toggles strip cruise motion on/off.</summary>
    public void TogglePause()
    {
        _isPaused.Value = !_isPaused.Peek();
        Run();
    }

    /// <summary>Applies a vertical scroll delta impulse into marquee speed and dynamic skew.</summary>
    public void ApplyScrollDelta(double deltaY)
    {
        if (!Animates || ScrollBoost <= 0 || Math.Abs(deltaY) < 0.1) return;
        double impulse = -deltaY * ScrollImpulseGain * ScrollBoost;
        _scrollTargetVelocity = Math.Clamp(_scrollTargetVelocity + impulse, -MaxScrollVelocity, MaxScrollVelocity);
        Run();
    }

    protected override void OnMount()
    {
        base.OnMount();
        _layoutRoot = Root;
        if (_layoutRoot is not null) _layoutRoot.LayoutCompleted += _onLayout;
        _view.Attach(Root);
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        _loop.Stop();
        _view.Detach();
        AttachScroller(null);
        if (_layoutRoot is not null) _layoutRoot.LayoutCompleted -= _onLayout;
        _layoutRoot = null;
        base.OnUnmount();
    }

    /// <summary>Runs only while the strip is on screen and something moves.</summary>
    private void Run()
    {
        if (IsMounted && _visible && Animates && NeedsFrames()) _loop.Start(Root?.Clock);
    }

    private void OnView(double shown)
    {
        bool visible = shown > 0;
        if (visible == _visible) return;
        _visible = visible;
        if (visible) Run();
        else _loop.Stop();
    }

    private void OnLayout()
    {
        if (!IsMounted || _stripRef.Current is not { IsAttached: true } strip) return;
        AttachScroller(strip.GetScrollContainer());
        if ((_surfaceRef.Current as DrawingSurfaceElement)?.TextEngine is not { } engine) return;

        float width = strip.BoundingRect.Width;
        if (width <= 2f) return;
        bool moving = Animates;
        if (!EnsureStripLayouts(engine, width, !moving)) return;
        int copies = moving ? (int)Math.Ceiling((width + Overhang * 2.0 + _unitWidth) / _unitWidth) : 1;
        double trackWidth = moving ? copies * _unitWidth : width;
        _surfaceRef.Current.SetStyleOverride("width", string.Create(CultureInfo.InvariantCulture, $"{trackWidth:0.##}px"));
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (copies != _copies)
        {
            _copies = copies;
            InvalidateFromLayout();
        }
        PlaceStars();
        ApplyStrip();
    }

    private void AttachScroller(ScrollController? scroller)
    {
        if (ReferenceEquals(scroller, _scroller)) return;
        if (_scroller is not null) _scroller.Scrolled -= _onScrolled;
        _scroller = scroller;
        if (scroller is null) return;
        _lastScrollY = scroller.OffsetY;
        scroller.Scrolled += _onScrolled;
    }

    private void OnScrolled()
    {
        if (_scroller is not { } scroller) return;
        double y = scroller.OffsetY;
        double delta = y - _lastScrollY;
        _lastScrollY = y;
        if (_visible) ApplyScrollDelta(delta);
    }

    private bool NeedsFrames() =>
        !_isPaused.Peek() || _isDragging
        || Math.Abs(_flingVelocity) > 1.0
        || Math.Abs(_scrollVelocity) > 0.5 || Math.Abs(_scrollTargetVelocity) > 0.5
        || Math.Abs(_skewDegrees) > 0.02 || Math.Abs(_skewVelocity) > 0.05;

    private bool Step(double dt)
    {
        if (!IsMounted) return false;
        if (!Animates)
        {
            _skewDegrees = 0;
            _skewVelocity = 0;
            _flingVelocity = 0;
            _scrollVelocity = 0;
            ApplyStrip();
            return false;
        }
        if (!(dt > 0)) return true;

        // Smooth hover speed factor
        double targetHover = _isHovered ? Math.Clamp(HoverSpeedFactor, 0.0, 1.0) : 1.0;
        _hoverFactor = SiteMotion.Approach(_hoverFactor, targetHover, _isHovered ? HoverEnterTau : HoverExitTau, dt, 0.002);

        // Exponential decay of scroll impulse target & closed-form spring velocity tracking
        _scrollTargetVelocity = SiteMotion.Approach(_scrollTargetVelocity, 0.0, ScrollTargetDecayTau, dt, 0.5);
        var (svDisp, svVel) = SpringSolver.Evaluate(s_scrollSpring, _scrollVelocity - _scrollTargetVelocity, _scrollAccel, dt);
        _scrollVelocity = _scrollTargetVelocity + svDisp;
        _scrollAccel = svVel;
        if (Math.Abs(_scrollVelocity) < 0.25 && Math.Abs(_scrollTargetVelocity) < 0.25 && Math.Abs(_scrollAccel) < 1.0)
        {
            _scrollVelocity = 0;
            _scrollAccel = 0;
        }

        if (!_isDragging) _flingVelocity = SiteMotion.Approach(_flingVelocity, 0.0, FlingDecayTau, dt, 1.0);
        // Holding still while dragging lets go of the speed, so releasing after a pause does not fling
        _dragVelocity = SiteMotion.Approach(_dragVelocity, 0.0, DragVelocityDecayTau, dt, 1.0);

        double cruise = _isPaused.Peek() || _isDragging ? 0.0 : _cruiseDirection * Math.Max(0, BaseSpeed) * _hoverFactor;
        double velocity = _isDragging ? _dragVelocity : cruise + _scrollVelocity + _flingVelocity;
        if (!_isDragging) Travel(velocity * dt);

        // Dynamic velocity-coupled horizontal skew
        double targetSkew = Math.Clamp(-velocity * SkewPerPixelPerSecond, -MaxSkewDegrees, MaxSkewDegrees);
        var (skDisp, skVel) = SpringSolver.Evaluate(s_skewSpring, _skewDegrees - targetSkew, _skewVelocity, dt);
        _skewDegrees = targetSkew + skDisp;
        _skewVelocity = skVel;
        if (Math.Abs(_skewDegrees - targetSkew) < 0.01 && Math.Abs(_skewVelocity) < 0.05)
        {
            _skewDegrees = targetSkew;
            _skewVelocity = 0;
        }

        ApplyStrip();
        return NeedsFrames();
    }

    private void Travel(double delta)
    {
        _position += delta;
        _starAngle = (_starAngle + delta * StarRotationPerPixel) % (Math.PI * 2.0);
        WrapPosition();
    }

    private void WrapPosition()
    {
        if (_unitWidth <= 1.0) return;
        _position %= _unitWidth;
        if (_position > 0) _position -= _unitWidth;
    }

    private void ApplyStrip()
    {
        bool moving = Animates;
        _trackRef.Current?.SetVisualOverride(new VisualProps { TranslateX = moving ? (float)(_position - Overhang) : 0f });
        for (int i = 0; i < _starRefs.Count; i++)
            _starRefs[i].Current?.SetVisualOverride(new VisualProps { RotationRad = (float)_starAngle });

        // Slots cannot shear. A shear is rotation, stretch, rotation, so two nested slots around the same centre make the lean
        double shear = moving ? Math.Tan(_skewDegrees * Math.PI / 180.0) : 0.0;
        if (Math.Abs(shear) < 1e-4)
        {
            _leanInnerRef.Current?.SetVisualOverride(VisualProps.Identity);
            _leanOuterRef.Current?.SetVisualOverride(VisualProps.Identity);
            return;
        }
        double half = shear * 0.5;
        double mean = Math.Sqrt(1.0 + half * half);
        double sum = Math.Atan(-half);
        _leanInnerRef.Current?.SetVisualOverride(new VisualProps { RotationRad = (float)((sum - Math.PI * 0.5) * 0.5) });
        _leanOuterRef.Current?.SetVisualOverride(new VisualProps
        {
            ScaleX = (float)(mean + half),
            ScaleY = (float)(mean - half),
            RotationRad = (float)((sum + Math.PI * 0.5) * 0.5),
        });
    }

    /// <summary>Puts each star in the gap after its wordmark.</summary>
    private void PlaceStars()
    {
        string size = string.Create(CultureInfo.InvariantCulture, $"{_starRadius * 2.0:0.##}px");
        string margin = string.Create(CultureInfo.InvariantCulture, $"{-_starRadius:0.##}px");
        for (int i = 0; i < _starRefs.Count; i++)
        {
            if (_starRefs[i].Current is not { } star) continue;
            star.SetStyleOverride("left", string.Create(CultureInfo.InvariantCulture, $"{i * _unitWidth + _wordW + _sepGap:0.##}px"));
            star.SetStyleOverride("width", size);
            star.SetStyleOverride("height", size);
            star.SetStyleOverride("margin-top", margin);
        }
    }

    /// <summary>Lays the strip text out again when its inputs changed. Returns whether it did.</summary>
    private bool EnsureStripLayouts(TextEngine te, float width, bool isStatic)
    {
        string word = string.IsNullOrWhiteSpace(Wordmark) ? "Northwind" : Wordmark;
        string sep = SeparatorText ?? "✦";
        float fontSize = (float)Math.Clamp(width * 0.145, MinDisplayFontSize, MaxDisplayFontSize);
        if (isStatic) fontSize = MathF.Min(fontSize, MathF.Max(36f, (width - 48f) / MathF.Max(3f, word.Length * 0.62f)));
        fontSize = MathF.Round(fontSize);

        if (ReferenceEquals(_lastTextEngine, te)
            && string.Equals(_cachedWordmark, word, StringComparison.Ordinal)
            && string.Equals(_cachedSeparator, sep, StringComparison.Ordinal)
            && MathF.Abs(_cachedFontSize - fontSize) < 0.5f
            && _wordLayout is not null
            && _cachedStatic == isStatic
            && MathF.Abs(_cachedWidth - width) < 0.5f)
        {
            return false;
        }
        _cachedStatic = isStatic;
        _cachedWidth = width;

        _lastTextEngine = te;
        _cachedWordmark = word;
        _cachedSeparator = sep;
        _cachedFontSize = fontSize;

        var wordStyle = new TextStyle
        {
            FontFamilies = s_displayFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.SemiBold,
            LetterSpacing = -fontSize * 0.035f,
            Color = Color.Black,
        };
        _wordLayout = te.CreateLayout(word, new ParagraphStyle { TextStyle = wordStyle, MaxLines = 1 }, float.PositiveInfinity);
        _wordW = _wordLayout.Width;
        _wordH = _wordLayout.Height;

        _useStarSep = string.IsNullOrWhiteSpace(sep) || sep.Trim() == "✦";
        _sepGap = fontSize * 0.42;
        if (_useStarSep)
        {
            _sepLayout = null;
            _starRadius = fontSize * 0.24;
            _unitWidth = _wordW + _sepGap * 2.0 + _starRadius * 2.0;
        }
        else
        {
            var sepStyle = new TextStyle
            {
                FontFamilies = s_displayFonts,
                FontSize = fontSize * 0.72f,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            };
            _sepLayout = te.CreateLayout(sep, new ParagraphStyle { TextStyle = sepStyle, MaxLines = 1 }, float.PositiveInfinity);
            _unitWidth = _wordW + _sepGap * 2.0 + _sepLayout.Width;
        }
        _unitWidth = Math.Max(40.0, _unitWidth);
        WrapPosition();
        return true;
    }

    /// <summary>Draws the whole track: every wordmark copy, plus text separators. Stars are elements of their own.</summary>
    private void PaintTrack(DrawingSurfacePaintContext ctx, Color wordColor, Color separatorColor)
    {
        StripPaintCount++;
        var bounds = ctx.ContentBox;
        if (_wordLayout is null || bounds.Width <= 2f || bounds.Height <= 2f) return;

        var dc = ctx.DrawingContext;
        var wordPaint = new Paint(wordColor);
        float textY = bounds.Top + (bounds.Height - (float)_wordH) * 0.5f;
        if (_cachedStatic)
        {
            _wordLayout.Paint(dc, new Point(bounds.Left + (bounds.Width - (float)_wordW) * 0.5f, textY), wordPaint);
            return;
        }
        var separatorPaint = new Paint(separatorColor);
        for (int i = 0; i < _copies; i++)
        {
            float x = (float)(bounds.Left + i * _unitWidth);
            _wordLayout.Paint(dc, new Point(x, textY), wordPaint);
            _sepLayout?.Paint(dc, new Point(x + (float)(_wordW + _sepGap), bounds.Top + (bounds.Height - _sepLayout.Height) * 0.5f), separatorPaint);
        }
    }

    private static void PaintStar(DrawingSurfacePaintContext ctx, Color color)
    {
        var bounds = ctx.ContentBox;
        float radius = MathF.Min(bounds.Width, bounds.Height) * 0.5f;
        if (radius <= 0.5f) return;
        var dc = ctx.DrawingContext;
        dc.Save();
        dc.Transform(new Matrix3x2(radius, 0f, 0f, radius, bounds.Left + bounds.Width * 0.5f, bounds.Top + bounds.Height * 0.5f));
        dc.FillPath(s_unitStarPath, color);
        dc.Restore();
    }

    // ---- Pointer Drag & Fling + Hover + Wheel ----

    private void OnStripPointerEnter(PointerEvent e)
    {
        _isHovered = e.PointerType == PointerType.Mouse;
        Run();
    }

    private void OnStripPointerLeave(PointerEvent e)
    {
        _isHovered = false;
        Run();
    }

    private void OnStripPointerDown(PointerEvent e)
    {
        if (!IsDraggable || !Animates || e.Button != PointerButtons.Left) return;
        _isDragging = true;
        _lastDragX = e.Position.X;
        _lastDragAt = e.Timestamp;
        _dragVelocity = 0;
        _flingVelocity = 0;
        // Captured, so a drag keeps going when the pointer slips off the strip
        _stripRef.Current?.SetPointerCapture(e.PointerId);
        Run();
    }

    private void OnStripPointerMove(PointerEvent e)
    {
        if (!_isDragging) return;
        double dt = Math.Clamp((e.Timestamp - _lastDragAt).TotalSeconds, 0.004, 0.05);
        double dx = e.Position.X - _lastDragX;
        _lastDragX = e.Position.X;
        _lastDragAt = e.Timestamp;
        Travel(dx);
        _dragVelocity = _dragVelocity * 0.45 + (dx / dt) * 0.55;
        ApplyStrip();
    }

    private void EndDrag(PointerEvent e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        _stripRef.Current?.ReleasePointerCapture(e.PointerId);
        double v = Math.Clamp(_dragVelocity, -MaxFlingVelocity, MaxFlingVelocity);
        if (Math.Abs(v) > 40.0)
        {
            _flingVelocity = v;
            _cruiseDirection = v >= 0 ? 1.0 : -1.0;
        }
        Run();
    }

    private void OnStripWheel(WheelEvent e)
    {
        // When the page around the strip can scroll, its scroll offset already carries this
        if (_scroller is { } scroller && scroller.MaxOffset.Y > 0.5f) return;
        ApplyScrollDelta(e.DeltaY);
    }

    // ---- Build ----

    private IReadOnlyList<FooterMarqueeColumn> EffectiveColumns() =>
        Columns is { Count: > 0 } custom ? custom : DefaultColumns;

    private IReadOnlyList<FooterMarqueeLink> EffectiveLegal() =>
        LegalLinks is { Count: > 0 } custom ? custom : DefaultLegalLinks;

    private bool UsesStars => string.IsNullOrWhiteSpace(SeparatorText) || SeparatorText.Trim() == "✦";

    /// <summary>Joins the wide classes with the ones for narrow containers; <see cref="CompactLayout"/> forces the narrow ones.</summary>
    private string Responsive(string wide, string narrow, string container) =>
        CompactLayout ? narrow : $"{wide} {container}";

    private Node BuildLinkButton(FooterMarqueeLink link, string section)
    {
        var kids = new NodeList { new UIText(link.Label) };
        if (!string.IsNullOrEmpty(link.Badge))
        {
            kids.Add(new Span
            {
                Class = "ml-1.5 rounded-full bg-surface-muted border border-border px-1.5 py-[1px] text-[10.5px] font-medium text-secondary",
                Children = [new UIText(link.Badge)],
            });
        }
        if (link.IsExternal)
        {
            kids.Add(BlockParts.Glyph(SiteArtwork.ArrowUpRightSvg, "size-[13px] text-muted ml-0.5 shrink-0 transition-transform duration-[160ms] group-hover:translate-x-px group-hover:-translate-y-px"));
        }

        var btn = new UIButton
        {
            Class = "group border-0 bg-transparent inline-flex items-center gap-0.5 px-0 py-0.5 text-sm text-secondary hover:text-foreground focus-visible:text-foreground cursor-pointer transition-colors duration-[160ms]",
            OnClick = _ => OnNavigate?.Invoke(new FooterMarqueeNavigateEventArgs(link, section)),
            Children = kids,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    protected override Node Build()
    {
        BuildCount++;
        bool paused = _isPaused.Value;
        var tokens = ArcThemeManager.Tokens;
        bool animates = Animates;
        int year = Year ?? DateTime.Now.Year;
        string copyright = $"© {year} {Company}";

        // Top-left brand intro
        var introKids = new NodeList
        {
            new Div
            {
                Class = "inline-flex items-center gap-2 text-base font-medium text-foreground",
                Children =
                [
                    BlockParts.Glyph(SiteArtwork.EditorialStarSvg, "size-4 text-foreground shrink-0"),
                    new UIText(Wordmark) { Class = "font-medium tracking-tight text-foreground" },
                ],
            },
        };
        if (!string.IsNullOrEmpty(Tagline))
            introKids.Add(new UIText(Tagline) { Class = "max-w-[290px] text-sm leading-relaxed text-secondary" });
        if (Location is { } location) introKids.Add(new LocalClock { Location = location });

        // Top-right 4 columns
        var cols = EffectiveColumns();
        var colNodes = new NodeList(cols.Count);
        for (int c = 0; c < cols.Count; c++)
        {
            var col = cols[c];
            var linkNodes = new NodeList(col.Links.Count);
            for (int li = 0; li < col.Links.Count; li++)
                linkNodes.Add(BuildLinkButton(col.Links[li], col.Title));

            colNodes.Add(new Div
            {
                Class = "flex flex-col",
                Children =
                [
                    new UIText(col.Title) { Class = "text-sm font-medium text-foreground mb-3" },
                    new Div { Class = "flex flex-col gap-2 items-start", Children = linkNodes },
                ],
            });
        }

        // Legal links + utility buttons
        var legal = EffectiveLegal();
        var legalNodes = new NodeList(legal.Count);
        for (int i = 0; i < legal.Count; i++)
            legalNodes.Add(BuildLinkButton(legal[i], "Legal"));

        var utilityKids = new NodeList();
        if (animates)
        {
            var pauseBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-full border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => TogglePause(),
                Children =
                [
                    BlockParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3"),
                    new UIText(paused ? "Resume" : "Pause"),
                ],
            };
            pauseBtn.Attributes["type"] = "button";
            utilityKids.Add(pauseBtn);
        }
        if (IsBackToTopVisible)
        {
            var topBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 h-8 px-3 rounded-full border border-border bg-surface text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => OnBackToTop?.Invoke(),
                Children =
                [
                    new UIText("Back to top"),
                    BlockParts.Glyph(SiteArtwork.ArrowUpSvg, "size-3"),
                ],
            };
            topBtn.Attributes["type"] = "button";
            utilityKids.Add(topBtn);
        }

        // Rebuilding repaints the track: the theme colors are captured here
        Color wordColor = tokens.Foreground, separatorColor = tokens.TextMuted;
        var track = new NodeList
        {
            new DrawingSurface(ctx => PaintTrack(ctx, wordColor, separatorColor))
            {
                Key = "words",
                Ref = _surfaceRef,
                Class = "block h-full w-full",
                // The stationary strip clips the entire track, including its transforms.
                // A second, moving clip would rasterize a fresh mask on every tick.
                ClipToBounds = false,
            },
        };
        int stars = animates && UsesStars ? _copies : 0;
        while (_starRefs.Count < stars) _starRefs.Add(new Ref<Element>());
        if (_starRefs.Count > stars) _starRefs.RemoveRange(stars, _starRefs.Count - stars);
        for (int i = 0; i < stars; i++)
        {
            track.Add(new DrawingSurface(ctx => PaintStar(ctx, separatorColor))
            {
                Key = $"star-{i}",
                Ref = _starRefs[i],
                Class = "absolute top-1/2 block",
            });
        }
        UseEffect(() =>
        {
            _cachedWidth = -1f; // place the track again after a rebuild
            ApplyStrip();
            Run();
            return null;
        }, animates, SeparatorText, Wordmark, stars);

        var strip = new Div
        {
            Ref = _stripRef,
            Class = BlockParts.Cn(
                "relative h-full w-full overflow-hidden select-none",
                IsDraggable && animates ? "cursor-grab active:cursor-grabbing" : null),
            OnPointerEnter = OnStripPointerEnter,
            OnPointerLeave = OnStripPointerLeave,
            OnPointerDown = OnStripPointerDown,
            OnPointerMove = OnStripPointerMove,
            OnPointerUp = EndDrag,
            OnPointerCancel = EndDrag,
            OnWheel = OnStripWheel,
            Children =
            [
                new Div
                {
                    Ref = _leanOuterRef,
                    Class = "pointer-events-none absolute inset-0",
                    Children =
                    [
                        new Div
                        {
                            Ref = _leanInnerRef,
                            Class = "absolute inset-0",
                            Children = [new Div { Ref = _trackRef, Class = "absolute inset-0", Children = track }],
                        },
                    ],
                },
            ],
        };
        strip.Attributes["aria-label"] = Wordmark;
        strip.Attributes["role"] = "img";

        var root = new Div
        {
            Class = BlockParts.Cn(
                "@container w-full bg-background flex flex-col overflow-hidden",
                ShowTopBorder ? "border-t border-border" : "",
                Class),
            Children =
            [
                // Editorial top grid
                new Div
                {
                    Class = Responsive(
                        "px-6 pt-12 pb-10 grid grid-cols-[minmax(0,260px)_minmax(0,1fr)] gap-12 items-start",
                        "px-4 pt-10 pb-8 grid grid-cols-1 gap-10",
                        "@max-[860px]:grid-cols-1 @max-[860px]:gap-10 @max-[560px]:px-4"),
                    Children =
                    [
                        new Div { Class = "flex flex-col gap-3", Children = introKids },
                        new Div
                        {
                            Class = Responsive("grid grid-cols-4 gap-6", "grid grid-cols-2 gap-x-4 gap-y-8", "@max-[560px]:grid-cols-2 @max-[560px]:gap-x-4 @max-[560px]:gap-y-8"),
                            Children = colNodes,
                        },
                    ],
                },
                // Legal + utility row
                new Div
                {
                    Class = CompactLayout
                        ? "mx-4 py-5 border-t border-border-subtle flex flex-col items-start gap-3"
                        : "mx-6 py-5 border-t border-border-subtle flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-x-5 gap-y-2",
                            Children =
                            [
                                new UIText(copyright) { Class = "text-[13px] text-muted" },
                                new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = legalNodes },
                            ],
                        },
                        new Div { Class = "flex items-center gap-2", Children = utilityKids },
                    ],
                },
                // Full-bleed kinetic wordmark strip
                new Div
                {
                    Class = Responsive(
                        "w-full h-[172px] border-t border-border-subtle bg-background",
                        "w-full h-[108px] border-t border-border-subtle bg-background",
                        "@max-[560px]:h-[108px]"),
                    Children = [strip],
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-block-footer-marquee";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }

    /// <summary>The headquarters clock. It is its own component, so a new minute rebuilds one line of text.</summary>
    private sealed partial class LocalClock : Component
    {
        private readonly State<int> _tick = new(0);
        private IDisposable? _timer;

        public FooterMarqueeLocation Location { get; set; } = DefaultLocation;

        protected override void OnMount()
        {
            base.OnMount();
            ScheduleNextMinute();
        }

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
            base.OnUnmount();
        }

        private void ScheduleNextMinute()
        {
            var now = DateTime.UtcNow;
            var untilNext = TimeSpan.FromMilliseconds(60_050 - now.Second * 1000 - now.Millisecond);
            _timer = Root?.Clock?.Schedule(untilNext, () =>
            {
                _tick.Value++;
                ScheduleNextMinute();
            });
        }

        private string Label()
        {
            try
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById(Location.TimeZoneId);
                return string.Create(CultureInfo.InvariantCulture, $"{Location.City} · {TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone):HH:mm}");
            }
            catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                return string.Create(CultureInfo.InvariantCulture, $"{Location.City} · {DateTime.UtcNow:HH:mm} UTC");
            }
        }

        protected override Node Build()
        {
            _ = _tick.Value;
            return new Div
            {
                Class = "mt-1 inline-flex items-center gap-2 text-xs text-muted tabular-nums",
                Children = [new Div { Class = "size-1.5 rounded-full bg-success" }, new UIText(Label())],
            };
        }
    }

    public static FooterMarqueeLocation DefaultLocation { get; } = new("Zurich", "Europe/Zurich");

    public static IReadOnlyList<FooterMarqueeColumn> DefaultColumns { get; } =
    [
        new("Product",
        [
            new("Dispatch", "/dispatch"),
            new("Inventory", "/inventory"),
            new("Routes", "/routes", Badge: "New"),
            new("Integrations", "/integrations"),
            new("Changelog", "/changelog"),
        ]),
        new("Solutions",
        [
            new("Warehousing", "/solutions/warehousing"),
            new("Cold chain", "/solutions/cold-chain"),
            new("Field fleet", "/solutions/field-fleet"),
            new("Customs", "/solutions/customs"),
        ]),
        new("Resources",
        [
            new("Documentation", "/docs"),
            new("API reference", "/docs/api"),
            new("System guides", "/guides"),
            new("Status", "https://status.northwind.example", IsExternal: true),
        ]),
        new("Company",
        [
            new("About", "/about"),
            new("Customers", "/customers"),
            new("Careers", "/careers", Badge: "Hiring"),
            new("Partner portal", "https://partners.northwind.example", IsExternal: true),
            new("Contact", "/contact"),
        ]),
    ];

    public static IReadOnlyList<FooterMarqueeLink> DefaultLegalLinks { get; } =
    [
        new("Privacy", "/privacy"),
        new("Terms", "/terms"),
        new("Security", "/security"),
        new("Cookies", "/cookies"),
    ];
}
