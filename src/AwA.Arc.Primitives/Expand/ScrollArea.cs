using System;
using System.Globalization;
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
/// with optional zero-rebuild progressive scroll edge fade masks.
/// </summary>
public sealed partial class ScrollArea : Component
{
    private ScrollController _controller => field ??= new();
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
        bool hasVertical = Orientation is ScrollOrientation.Vertical or ScrollOrientation.Both;
        bool hasHorizontal = Orientation is ScrollOrientation.Horizontal or ScrollOrientation.Both;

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
        }, controller, showFade, Orientation, fadePx);

        string overflowClass = Orientation switch
        {
            ScrollOrientation.Horizontal => "overflow-x-auto overflow-y-hidden",
            ScrollOrientation.Both => "overflow-auto",
            _ => "overflow-x-hidden overflow-y-auto",
        };

        var viewport = new Div
        {
            ScrollController = controller,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "box-border size-full min-h-0 min-w-0 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                overflowClass,
                ViewportClass),
            Children = Children ?? new NodeList(),
        };
        viewport.Attributes["data-slot"] = "arc-scroll-area-viewport";

        if (!string.IsNullOrWhiteSpace(MaxHeight))
        {
            viewport.Style = "max-height: " + MaxHeight;
        }

        var rootChildren = new NodeList(5) { viewport };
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

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-scroll-area",
            "relative overflow-hidden",
            Class,
            Rest);

        if (!string.IsNullOrWhiteSpace(MaxHeight))
        {
            string existing = root.Style.Text?.Trim().TrimEnd(';') ?? "";
            root.Style = existing.Length == 0
                ? "max-height: " + MaxHeight
                : existing + "; max-height: " + MaxHeight;
        }

        return root;
    }

    private static void ApplyFadeOpacity(Element? el, ref float cached, float next)
    {
        if (el is not { IsAttached: true }) return;
        if (MathF.Abs(cached - next) <= 0.005f) return;
        cached = next;
        el.SetStyleOverride("opacity", next.ToString("0.###", CultureInfo.InvariantCulture));
    }
}
