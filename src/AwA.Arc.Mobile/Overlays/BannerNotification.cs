using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Semantic tone of a mobile <see cref="BannerNotification"/>.</summary>
public enum BannerTone
{
    Info,
    Success,
    Warning,
    Danger,
}

/// <summary>
/// Mobile top banner notification with semantic tone styling, optional inline action button,
/// swipe-up or tap dismiss, and tone-matched <see cref="Haptics"/>.
/// </summary>
public sealed partial class BannerNotification : Component
{
    private const double DragSlop = 8;

    private readonly ControllableState<bool> _open = new();
    private readonly Ref<Element> _cardRef = new();
    private bool _wasOpen;
    private long? _pointerId;
    private double _startX;
    private double _startY;
    private double _liveDragY;
    private bool _pointerCaptured;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Title { get; set; }
    public string? Message { get; set; }
    public BannerTone Tone { get; set; } = BannerTone.Info;
    public SvgDocument? Icon { get; set; }
    public string? ActionLabel { get; set; }
    public Action? OnAction { get; set; }
    public bool Dismissible { get; set; } = true;
    public Action? OnDismiss { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        var tone = Tone;

        UseEffect(() =>
        {
            if (isOpen && !_wasOpen)
            {
                Haptics.Trigger(tone switch
                {
                    BannerTone.Success => HapticKind.Success,
                    BannerTone.Warning => HapticKind.Warning,
                    BannerTone.Danger => HapticKind.Error,
                    _ => HapticKind.Light,
                });
            }
            _wasOpen = isOpen;
            if (!isOpen && _liveDragY != 0)
            {
                _liveDragY = 0;
                _cardRef.Current?.SetStyleOverride("transform", null);
                _cardRef.Current?.SetStyleOverride("opacity", null);
            }
            return null;
        }, isOpen, tone);

        if (!isOpen)
        {
            return new Fragment();
        }

        string toneSurfaceClass = tone switch
        {
            BannerTone.Success => "border-success/30 bg-surface-raised text-foreground",
            BannerTone.Warning => "border-warning/30 bg-surface-raised text-foreground",
            BannerTone.Danger => "border-danger/35 bg-surface-raised text-foreground",
            _ => "border-border bg-surface-raised text-foreground",
        };

        string iconColorClass = tone switch
        {
            BannerTone.Success => "bg-success-subtle text-success",
            BannerTone.Warning => "bg-warning-subtle text-warning",
            BannerTone.Danger => "bg-danger-subtle text-danger",
            _ => "bg-accent-subtle text-accent",
        };

        SvgDocument resolvedIcon = Icon ?? tone switch
        {
            BannerTone.Success => ArcIcons.CircleCheck,
            BannerTone.Warning => ArcIcons.TriangleAlert,
            BannerTone.Danger => ArcIcons.CircleAlert,
            _ => ArcIcons.Info,
        };

        var rowChildren = new NodeList
        {
            new Div
            {
                Class = MobileParts.Cn("flex size-9 shrink-0 items-center justify-center rounded-pill", iconColorClass),
                Children = [MobileParts.Glyph(resolvedIcon, "size-5 pointer-events-none")],
            },
        };

        var textChildren = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            textChildren.Add(new UIText(Title)
            {
                Class = "text-sm font-semibold leading-snug text-foreground",
            });
        }
        if (!string.IsNullOrEmpty(Message))
        {
            textChildren.Add(new UIText(Message)
            {
                Class = "text-xs leading-relaxed text-secondary",
            });
        }
        rowChildren.Add(new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
            Children = textChildren,
        });

        if (!string.IsNullOrEmpty(ActionLabel))
        {
            var actionBtn = new UIButton
            {
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center rounded-pill border-0 bg-accent-subtle px-3 text-xs font-semibold text-accent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [new UIText(ActionLabel)],
                OnClick = _ =>
                {
                    Haptics.Trigger(HapticKind.Light);
                    OnAction?.Invoke();
                    Dismiss();
                },
            };
            actionBtn.Attributes["type"] = "button";
            actionBtn.Attributes["data-slot"] = "arc-mobile-banner-action";
            MobileParts.TouchTarget(actionBtn);
            rowChildren.Add(actionBtn);
        }

        if (Dismissible)
        {
            var closeBtn = new UIButton
            {
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center rounded-pill border-0 bg-transparent text-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [MobileParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
                OnClick = _ => Dismiss(),
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.Banner.Dismiss", "Dismiss notification");
            closeBtn.Attributes["data-slot"] = "arc-mobile-banner-dismiss";
            MobileParts.TouchTarget(closeBtn);
            rowChildren.Add(closeBtn);
        }

        var card = new Div
        {
            Ref = _cardRef,
            Class = MobileParts.Cn(
                "arc-mobile-sheet mx-auto flex w-full max-w-[500px] items-center gap-3 rounded-[18px] border px-3.5 py-2.5 shadow-floating touch-none",
                toneSurfaceClass),
            Children = rowChildren,
            OnPointerDown = e =>
            {
                if (!Dismissible) return;
                _pointerId = e.PointerId;
                _startX = e.Position.X;
                _startY = e.Position.Y;
                _liveDragY = 0;
                _pointerCaptured = false;
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId || !Dismissible) return;
                double delta = e.Position.Y - _startY;
                if (!_pointerCaptured)
                {
                    double deltaX = e.Position.X - _startX;
                    if (Math.Abs(delta) <= DragSlop || Math.Abs(deltaX) > Math.Abs(delta)) return;
                    _pointerCaptured = true;
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }
                double dy = Math.Min(16, delta);
                _liveDragY = dy;
                if (_cardRef.Current is { IsAttached: true } cardEl)
                {
                    double opacity = dy < 0 ? Math.Clamp(1.0 + dy / 96.0, 0.35, 1.0) : 1.0;
                    cardEl.SetStyleOverrides(
                    [
                        new("transform", FormattableString.Invariant($"translateY({dy:0.##}px)")),
                        new("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture)),
                    ]);
                }
            },
            OnPointerUp = e => FinishDrag(e, cancelled: false),
            OnPointerCancel = e => FinishDrag(e, cancelled: true),
        };
        card.Attributes["data-slot"] = "arc-mobile-banner-card";
        card.Attributes["role"] = "status";
        card.Attributes["aria-live"] = "polite";

        var root = new Div { Children = [card] };
        root.Attributes["data-tone"] = tone switch
        {
            BannerTone.Success => "success",
            BannerTone.Warning => "warning",
            BannerTone.Danger => "danger",
            _ => "info",
        };
        root.Attributes["data-state"] = "open";

        return MobileParts.Style(
            root,
            "arc-mobile-banner-notification",
            "fixed inset-x-0 top-0 z-50 p-3 pointer-events-auto",
            Class,
            Rest);
    }

    private void FinishDrag(PointerEvent e, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        }
        double offset = _liveDragY;
        _liveDragY = 0;
        _cardRef.Current?.SetStyleOverride("transform", null);
        _cardRef.Current?.SetStyleOverride("opacity", null);
        if (!cancelled && Dismissible && offset <= -32)
        {
            Dismiss();
        }
    }

    private void Dismiss()
    {
        _open.Set(false);
        OnDismiss?.Invoke();
    }
}
