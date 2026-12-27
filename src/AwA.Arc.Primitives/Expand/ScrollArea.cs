using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Layout;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Scrollable axes supported by <see cref="ScrollArea"/>.</summary>
public enum ScrollOrientation
{
    Vertical,
    Horizontal,
    Both,
}

/// <summary>
/// Styled overflow scroll container backed by a stable <see cref="ScrollController"/>
/// with themeable Arc overlay <see cref="Scrollbar"/> tracks (<c>--arc-scrollbar-*</c> tokens)
/// and optional zero-rebuild progressive scroll edge fade masks.
/// </summary>
public sealed partial class ScrollArea : Component
{
    private ScrollController _controller => field ??= new() { ScrollbarWidth = ScrollbarWidth.None };
    private Ref<Element> _viewportRef => field ??= new();
    private ArcScrollAreaScope _scope => field ??= new();
    private Ref<Element> _topFadeRef => field ??= new();
    private Ref<Element> _bottomFadeRef => field ??= new();
    private Ref<Element> _leftFadeRef => field ??= new();
    private Ref<Element> _rightFadeRef => field ??= new();
    private float _lastTopOp = -1f;
    private float _lastBottomOp = -1f;
    private float _lastLeftOp = -1f;
    private float _lastRightOp = -1f;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public string? MaxHeight { get; set; }
    public ScrollOrientation Orientation { get; set; } = ScrollOrientation.Vertical;
    public ScrollController? ScrollController { get; set; }

    /// <summary>Visibility mode for the themed Arc overlay scrollbars (default <see cref="ScrollbarVisibility.Auto"/>).</summary>
    public ScrollbarVisibility Scrollbars { get; set; } = ScrollbarVisibility.Auto;

    /// <summary>Thumb/track sizing preset (<see cref="ScrollbarSize.Default"/> or <see cref="ScrollbarSize.Touch"/>).</summary>
    public ScrollbarSize ScrollbarSize { get; set; } = ScrollbarSize.Default;

    /// <summary>Hide delay in milliseconds for <see cref="ScrollbarVisibility.Hover"/> and <see cref="ScrollbarVisibility.Scroll"/> modes (default 600).</summary>
    public int ScrollHideDelay { get; set; } = 600;

    /// <summary>Optional explicit text direction for RTL scrollbar placement and horizontal dragging.</summary>
    public Direction? Dir { get; set; }

    /// <summary>Shows subtle progressive gradient masks on scrollable edges when overflow exists (default true, zero rebuilds on scroll).</summary>
    public bool ShowFadeMask { get; set; } = true;

    /// <summary>Fade mask depth in logical pixels (default 24).</summary>
    public int FadeSizePx { get; set; } = 24;

    public string? Class { get; set; }

    /// <summary>Additional Tailwind classes merged onto the inner scrollable viewport (e.g. padding so scrollbars stay flush at the outer edges).</summary>
    public string? ViewportClass { get; set; }

    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var controller = ScrollController ?? _controller;
        int fadePx = Math.Clamp(FadeSizePx, 8, 64);
        bool showFade = ShowFadeMask;

        var viewportChildren = new NodeList();
        var explicitBars = new NodeList();
        var explicitCorners = new NodeList();
        var effectiveOrientation = Orientation;
        bool hasVerticalBar = false;
        bool hasHorizontalBar = false;

        if (Children is not null)
        {
            foreach (var child in Children)
            {
                if (child is Scrollbar bar)
                {
                    explicitBars.Add(bar);
                    if (bar.Orientation == ScrollOrientation.Horizontal)
                    {
                        hasHorizontalBar = true;
                        if (effectiveOrientation == ScrollOrientation.Vertical)
                            effectiveOrientation = ScrollOrientation.Both;
                    }
                    else if (bar.Orientation == ScrollOrientation.Vertical)
                    {
                        hasVerticalBar = true;
                        if (effectiveOrientation == ScrollOrientation.Horizontal)
                            effectiveOrientation = ScrollOrientation.Both;
                    }
                    else
                    {
                        hasVerticalBar = true;
                        hasHorizontalBar = true;
                        effectiveOrientation = ScrollOrientation.Both;
                    }
                }
                else if (child is ScrollAreaCorner corner)
                {
                    explicitCorners.Add(corner);
                }
                else
                {
                    viewportChildren.Add(child);
                }
            }
        }

        bool renderCustomBars = Scrollbars != ScrollbarVisibility.Hidden;
        if (renderCustomBars && (explicitBars.Count == 0 || effectiveOrientation == ScrollOrientation.Both))
        {
            if (effectiveOrientation != ScrollOrientation.Horizontal && !hasVerticalBar)
            {
                explicitBars.Add(new Scrollbar { Key = "__arc-scrollbar-v", Orientation = ScrollOrientation.Vertical });
                hasVerticalBar = true;
            }
            if (effectiveOrientation != ScrollOrientation.Vertical && !hasHorizontalBar)
            {
                explicitBars.Add(new Scrollbar { Key = "__arc-scrollbar-h", Orientation = ScrollOrientation.Horizontal });
                hasHorizontalBar = true;
            }
        }
        if (renderCustomBars && hasVerticalBar && hasHorizontalBar && explicitCorners.Count == 0)
        {
            explicitCorners.Add(new ScrollAreaCorner { Key = "__arc-scroll-area-corner" });
        }

        bool hasVertical = effectiveOrientation is ScrollOrientation.Vertical or ScrollOrientation.Both;
        bool hasHorizontal = effectiveOrientation is ScrollOrientation.Horizontal or ScrollOrientation.Both;

        _scope.Controller = controller;
        _scope.Viewport = _viewportRef;
        _scope.Visibility = Scrollbars;
        _scope.Size = ScrollbarSize;
        _scope.Dir = Dir;
        _scope.ScrollHideDelay = ScrollHideDelay;
        _scope.HasBothTracks = hasVerticalBar && hasHorizontalBar;
        _scope.VerticalEnabled = hasVertical;
        _scope.HorizontalEnabled = hasHorizontal;

        UseEffect(() =>
        {
            if (!showFade)
            {
                return null;
            }

            void SyncFades()
            {
                if (!IsMounted) return;
                float denom = MathF.Max(8f, fadePx);

                if (hasVertical)
                {
                    float maxY = controller.MaxOffset.Y;
                    float y = (float)controller.OffsetY;
                    float topOp = maxY > 1f ? Math.Clamp(y / denom, 0f, 1f) : 0f;
                    float bottomOp = maxY > 1f ? Math.Clamp((maxY - y) / denom, 0f, 1f) : 0f;
                    ApplyFadeOpacity(_topFadeRef.Current, ref _lastTopOp, topOp);
                    ApplyFadeOpacity(_bottomFadeRef.Current, ref _lastBottomOp, bottomOp);
                }

                if (hasHorizontal)
                {
                    float maxX = controller.MaxOffset.X;
                    float x = (float)controller.OffsetX;
                    float leftOp = maxX > 1f ? Math.Clamp(x / denom, 0f, 1f) : 0f;
                    float rightOp = maxX > 1f ? Math.Clamp((maxX - x) / denom, 0f, 1f) : 0f;
                    ApplyFadeOpacity(_leftFadeRef.Current, ref _lastLeftOp, leftOp);
                    ApplyFadeOpacity(_rightFadeRef.Current, ref _lastRightOp, rightOp);
                }
            }

            Action<ScrollEvent> onScrolled = _ => SyncFades();
            controller.Scrolled += onScrolled;
            Root?.RequestAfterLayout(SyncFades);

            return () =>
            {
                controller.Scrolled -= onScrolled;
            };
        }, controller, showFade, effectiveOrientation, fadePx);

        string overflowClass = effectiveOrientation switch
        {
            ScrollOrientation.Horizontal => "overflow-x-auto overflow-y-hidden",
            ScrollOrientation.Both => "overflow-auto",
            _ => "overflow-x-hidden overflow-y-auto",
        };

        var viewport = new Div
        {
            Ref = _viewportRef,
            ScrollController = controller,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "box-border size-full min-h-0 min-w-0 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                renderCustomBars ? "scrollbar-none" : null,
                overflowClass,
                ViewportClass),
            Children = viewportChildren,
        };
        viewport.Attributes["data-slot"] = "arc-scroll-area-viewport";

        if (!string.IsNullOrWhiteSpace(MaxHeight))
        {
            viewport.Style = "max-height: " + MaxHeight;
        }

        var rootChildren = new NodeList(8) { viewport };
        if (showFade)
        {
            if (hasVertical)
            {
                var topFade = new Div
                {
                    Key = "__arc-scroll-fade-top",
                    Ref = _topFadeRef,
                    Class = "pointer-events-none absolute inset-x-0 top-0 z-10 transition-opacity duration-150",
                    Style = FormattableString.Invariant(
                        $"height: {fadePx}px; opacity: 0; background: linear-gradient(180deg, var(--arc-surface) 0%, transparent 100%);"),
                };
                topFade.Attributes["aria-hidden"] = "true";
                topFade.Attributes["data-slot"] = "arc-scroll-area-fade-top";
                rootChildren.Add(topFade);

                var bottomFade = new Div
                {
                    Key = "__arc-scroll-fade-bottom",
                    Ref = _bottomFadeRef,
                    Class = "pointer-events-none absolute inset-x-0 bottom-0 z-10 transition-opacity duration-150",
                    Style = FormattableString.Invariant(
                        $"height: {fadePx}px; opacity: 0; background: linear-gradient(0deg, var(--arc-surface) 0%, transparent 100%);"),
                };
                bottomFade.Attributes["aria-hidden"] = "true";
                bottomFade.Attributes["data-slot"] = "arc-scroll-area-fade-bottom";
                rootChildren.Add(bottomFade);
            }

            if (hasHorizontal)
            {
                var leftFade = new Div
                {
                    Key = "__arc-scroll-fade-left",
                    Ref = _leftFadeRef,
                    Class = "pointer-events-none absolute inset-y-0 left-0 z-10 transition-opacity duration-150",
                    Style = FormattableString.Invariant(
                        $"width: {fadePx}px; opacity: 0; background: linear-gradient(90deg, var(--arc-surface) 0%, transparent 100%);"),
                };
                leftFade.Attributes["aria-hidden"] = "true";
                leftFade.Attributes["data-slot"] = "arc-scroll-area-fade-left";
                rootChildren.Add(leftFade);

                var rightFade = new Div
                {
                    Key = "__arc-scroll-fade-right",
                    Ref = _rightFadeRef,
                    Class = "pointer-events-none absolute inset-y-0 right-0 z-10 transition-opacity duration-150",
                    Style = FormattableString.Invariant(
                        $"width: {fadePx}px; opacity: 0; background: linear-gradient(270deg, var(--arc-surface) 0%, transparent 100%);"),
                };
                rightFade.Attributes["aria-hidden"] = "true";
                rightFade.Attributes["data-slot"] = "arc-scroll-area-fade-right";
                rootChildren.Add(rightFade);
            }
        }

        if (renderCustomBars)
        {
            foreach (var bar in explicitBars) rootChildren.Add(bar);
            foreach (var corner in explicitCorners) rootChildren.Add(corner);
        }

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-scroll-area",
            "relative overflow-hidden",
            Class,
            Rest);
        root.Attributes["data-scrollbars"] = Scrollbars.ToString().ToLowerInvariant();
        if (Dir is { } d)
        {
            root.Attributes["dir"] = d == Direction.Rtl ? "rtl" : "ltr";
        }
        root.OnPointerEnter = EventComposition.Chain(root.OnPointerEnter, _ => _scope.SetHovered(true));
        root.OnPointerLeave = EventComposition.Chain(root.OnPointerLeave, _ => _scope.SetHovered(false));

        if (!string.IsNullOrWhiteSpace(MaxHeight))
        {
            string existing = root.Style.Text?.Trim().TrimEnd(';') ?? "";
            root.Style = existing.Length == 0
                ? "max-height: " + MaxHeight
                : existing + "; max-height: " + MaxHeight;
        }

        return Provide(_scope, root);
    }

    private static void ApplyFadeOpacity(Element? el, ref float cached, float next)
    {
        if (el is not { IsAttached: true }) return;
        if (MathF.Abs(cached - next) <= 0.005f) return;
        cached = next;
        el.SetStyleOverride("opacity", next.ToString("0.###", CultureInfo.InvariantCulture));
    }
}
