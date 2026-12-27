using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first horizontal carousel pager with swipe gesture navigation, keyboard arrows,
/// programmatic <see cref="Next"/> / <see cref="Previous"/> / <see cref="GoTo"/>, and tappable dot indicators.
/// </summary>
public sealed partial class CarouselPager : Component
{
    private const double SwipeThreshold = 40;
    private const double DragSlop = 8;

    private readonly ControllableState<int> _selectedIndex = new();
    private readonly Ref<Element> _trackRef = new();
    private long? _pointerId;
    private double _startX;
    private double _startY;
    private double _liveDragOffset;
    private bool _pointerCaptured;
    private int _lastPageCount;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; }
    public Action<int>? SelectedIndexChanged { get; set; }
    public bool ShowIndicators { get; set; } = true;
    public bool Loop { get; set; }
    public IReadOnlyList<Node>? Items { get; set; }
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Total number of pages currently available.</summary>
    public int PageCount => Items?.Count ?? Children?.Count ?? _lastPageCount;

    /// <summary>Advances to the next page (wraps to 0 if <see cref="Loop"/> is true).</summary>
    public void Next()
    {
        int count = PageCount;
        if (count <= 1) return;
        int current = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, count - 1);
        int target = current + 1;
        if (target >= count)
        {
            if (!Loop) return;
            target = 0;
        }
        GoTo(target);
    }

    /// <summary>Moves to the previous page (wraps to the last page if <see cref="Loop"/> is true).</summary>
    public void Previous()
    {
        int count = PageCount;
        if (count <= 1) return;
        int current = Math.Clamp(SelectedIndex ?? _selectedIndex.Value, 0, count - 1);
        int target = current - 1;
        if (target < 0)
        {
            if (!Loop) return;
            target = count - 1;
        }
        GoTo(target);
    }

    /// <summary>Navigates directly to the clamped zero-based page index.</summary>
    public void GoTo(int index)
    {
        int count = PageCount;
        if (count <= 0) return;
        int clamped = Math.Clamp(index, 0, count - 1);
        int current = SelectedIndex ?? _selectedIndex.Value;
        if (clamped != current)
        {
            Haptics.Trigger(HapticKind.Selection);
            _selectedIndex.Set(clamped);
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        var pages = ResolvePages();
        int count = pages.Count;
        _lastPageCount = count;

        int rawDefault = count > 0 ? Math.Clamp(DefaultSelectedIndex, 0, count - 1) : 0;
        int current = count > 0
            ? Math.Clamp(_selectedIndex.Sync(SelectedIndex, rawDefault, SelectedIndexChanged), 0, count - 1)
            : 0;

        var trackChildren = new NodeList();
        for (int i = 0; i < count; i++)
        {
            var slide = new Div
            {
                Key = "slide-" + i.ToString(CultureInfo.InvariantCulture),
                Class = "w-full shrink-0 basis-full",
                Children = [pages[i]],
            };
            slide.Attributes["data-slot"] = "arc-mobile-carousel-slide";
            slide.Attributes["data-active"] = i == current ? "true" : "false";
            slide.Attributes["aria-hidden"] = i == current ? "false" : "true";
            trackChildren.Add(slide);
        }

        string transform = string.Concat(
            "transform: translateX(-",
            (current * 100).ToString(CultureInfo.InvariantCulture),
            "%)");

        var track = new Div
        {
            Ref = _trackRef,
            Class = MobileParts.Cn(
                "flex w-full",
                !MobileParts.IsReducedMotion ? "transition-transform duration-300" : null),
            Style = transform,
            Children = trackChildren,
        };
        track.Attributes["data-slot"] = "arc-mobile-carousel-track";

        var viewport = new Div
        {
            Class = "relative w-full overflow-hidden touch-pan-y select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[16px]",
            Children = [track],
            OnPointerDown = e =>
            {
                if (count <= 1) return;
                _pointerId = e.PointerId;
                _startX = e.Position.X;
                _startY = e.Position.Y;
                _liveDragOffset = 0;
                _pointerCaptured = false;
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId) return;
                double dx = e.Position.X - _startX;
                if (!_pointerCaptured)
                {
                    double dy = e.Position.Y - _startY;
                    if (Math.Abs(dx) <= DragSlop || Math.Abs(dy) > Math.Abs(dx)) return;
                    _pointerCaptured = true;
                    _trackRef.Current?.SetStyleOverride("transition", "none");
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }
                _liveDragOffset = dx;
                if (_trackRef.Current is { IsAttached: true } trackEl)
                {
                    trackEl.SetStyleOverride(
                        "transform",
                        FormattableString.Invariant($"translateX(calc(-{current * 100}% + {dx:0.##}px))"));
                }
            },
            OnPointerUp = e => FinishSwipe(e, current, count, cancelled: false),
            OnPointerCancel = e => FinishSwipe(e, current, count, cancelled: true),
            OnKeyDown = e =>
            {
                if (count <= 1) return;
                switch (e.Key)
                {
                    case "ArrowRight":
                        e.PreventDefault();
                        Next();
                        break;
                    case "ArrowLeft":
                        e.PreventDefault();
                        Previous();
                        break;
                    case "Home":
                        e.PreventDefault();
                        GoTo(0);
                        break;
                    case "End":
                        e.PreventDefault();
                        GoTo(count - 1);
                        break;
                }
            },
        };
        viewport.Attributes["tabindex"] = "0";
        viewport.Attributes["data-slot"] = "arc-mobile-carousel-viewport";

        var rootChildren = new NodeList { viewport };

        if (ShowIndicators && count > 1)
        {
            var dots = new NodeList();
            for (int i = 0; i < count; i++)
            {
                int targetIndex = i;
                bool active = i == current;
                var dotVisual = new Span
                {
                    Class = active
                        ? "block h-2 w-5 rounded-pill bg-accent transition-all"
                        : "block size-2 rounded-pill bg-border-strong transition-all",
                };
                dotVisual.Attributes["aria-hidden"] = "true";

                var dotBtn = new UIButton
                {
                    Key = "dot-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "inline-flex min-h-[44px] min-w-[44px] items-center justify-center border-0 bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill",
                    Children = [dotVisual],
                    OnClick = _ => GoTo(targetIndex),
                };
                dotBtn.Attributes["type"] = "button";
                dotBtn.Attributes["data-slot"] = "arc-mobile-carousel-dot";
                dotBtn.Attributes["data-active"] = active ? "true" : "false";
                dotBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.Carousel.GoToPage", "Go to page {0}", i + 1);
                dotBtn.Attributes["aria-current"] = active ? "true" : null;
                MobileParts.TouchTarget(dotBtn);
                dots.Add(dotBtn);
            }

            var indicatorBar = new Div
            {
                Class = "flex items-center justify-center",
                Children = dots,
            };
            indicatorBar.Attributes["data-slot"] = "arc-mobile-carousel-indicators";
            rootChildren.Add(indicatorBar);
        }

        var root = new Div { Children = rootChildren };
        root.Attributes["data-index"] = current.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-page-count"] = count.ToString(CultureInfo.InvariantCulture);
        root.Attributes["role"] = "region";
        root.Attributes["aria-roledescription"] = "carousel";

        return MobileParts.Style(
            root,
            "arc-mobile-carousel-pager",
            "flex w-full flex-col gap-2",
            Class,
            Rest);
    }

    private void FinishSwipe(PointerEvent e, int current, int count, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        }
        double delta = _liveDragOffset;
        _liveDragOffset = 0;
        if (_trackRef.Current is { } trackEl)
        {
            trackEl.SetStyleOverride("transition", null);
            trackEl.SetStyleOverride("transform", null);
        }

        if (cancelled || count <= 1) return;

        if (delta <= -SwipeThreshold)
        {
            if (current < count - 1 || Loop) Next();
        }
        else if (delta >= SwipeThreshold)
        {
            if (current > 0 || Loop) Previous();
        }
    }

    private IReadOnlyList<Node> ResolvePages()
    {
        if (Items is not null) return Items;
        if (Children is { Count: > 0 })
        {
            var list = new List<Node>(Children.Count);
            for (int i = 0; i < Children.Count; i++)
            {
                list.Add(Children[i]);
            }
            return list;
        }
        return Array.Empty<Node>();
    }
}
