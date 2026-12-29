using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag,
/// smooth spring double-click reset, and keyboard resizing.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class ResizablePanels : Component
{
    private ControllableState<double> _ratio => field ??= new();
    private MotionValue _resetMotion => field ??= new(0.5);
    private Ref<Element> _containerRef => field ??= new();
    private Ref<Element> _firstPaneRef => field ??= new();
    private Ref<Element> _handleRef => field ??= new();
    private PointerDragSession<double> _drag;
    private double _liveRatio = 0.5;
    private bool _hasLiveRatio;
    private bool _isDragging;
    private bool _hasLastDown;
    private double _lastDownMs;
    private Point _lastDownPosition;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _resetMotion.IsAnimating;
    internal double CurrentRatio => _hasLiveRatio ? _liveRatio : Clamp(InitialRatio);

    public bool Vertical { get; set; }
    public double InitialRatio { get; set; } = 0.5;
    public double MinRatio { get; set; } = 0.15;
    public double MaxRatio { get; set; } = 0.85;
    /// <summary>Optional first pane limits in logical pixels, along the split axis.</summary>
    public double? MinFirstSize { get; set; }
    public double? MaxFirstSize { get; set; }
    /// <summary>Temporarily fix the first pane to this many logical pixels (zero hides it).
    /// Removes the handle without losing the last split or remounting the second pane.</summary>
    public double? FixedFirstSize { get; set; }
    public double? Ratio { get; set; }
    public Action<double>? RatioChanged { get; set; }
    public Node? First { get; set; }
    public Node? Second { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _drag.End();
        _isDragging = false;
        _resetMotion.Dispose();
    }

    private void ApplyRatioOverride(double ratio)
    {
        double clamped = Clamp(ratio);
        _liveRatio = clamped;
        _hasLiveRatio = true;

        if (_firstPaneRef.Current is { IsAttached: true } pane)
        {
            pane.SetStyleOverride("flex", "0 0 " + FormatPercent(clamped) + "%");
        }
        if (_handleRef.Current is { IsAttached: true } handle)
        {
            handle.SetAttributeOverride("aria-valuenow", Math.Round(clamped * 100.0).ToString(CultureInfo.InvariantCulture));
        }
    }

    private void ClearRatioOverride()
    {
        _firstPaneRef.Current?.SetStyleOverride("flex", null);
        _handleRef.Current?.SetAttributeOverride("aria-valuenow", null);
    }

    protected override Node Build()
    {
        _buildCount++;
        _resetMotion.OnUpdate ??= ApplyRatioOverride;
        double ratio = Clamp(_ratio.Sync(Ratio, Clamp(InitialRatio), RatioChanged));
        if (!_isDragging && !_resetMotion.IsAnimating)
        {
            _liveRatio = ratio;
            _hasLiveRatio = true;
        }
        bool horizontal = !Vertical;
        double renderRatio = (_isDragging || _resetMotion.IsAnimating) && _hasLiveRatio ? _liveRatio : ratio;
        bool fixedSize = FixedFirstSize is >= 0 and < double.PositiveInfinity;
        UseEffect(() =>
        {
            if (fixedSize)
            {
                _drag.End();
                _isDragging = _hasLastDown = false;
                _resetMotion.Stop();
                ClearRatioOverride();
            }
            return null;
        }, fixedSize);
        string basis = fixedSize ? Pixels(FixedFirstSize.GetValueOrDefault()) : FormatPercent(renderRatio) + "%";
        string axis = horizontal ? "width" : "height";
        string limits = "";
        if (!fixedSize && MinFirstSize is > 0 and < double.PositiveInfinity)
            limits += $"min-{axis}: {Pixels(MinFirstSize.Value)};";
        if (!fixedSize && MaxFirstSize is >= 0 and < double.PositiveInfinity)
            limits += $"max-{axis}: {Pixels(MaxFirstSize.Value)};";

        var firstPane = new Div
        {
            Ref = _firstPaneRef,
            Class = FixedFirstSize == 0 ? "hidden" : "min-h-0 min-w-0 overflow-auto",
            Style = $"flex: 0 0 {basis}; min-width: 0; min-height: 0; box-sizing: border-box; {limits}",
            Children = First is null ? [] : [First],
        };
        firstPane.Attributes["data-slot"] = "arc-resizable-pane";

        var gripIcon = ArcParts.Glyph(
            horizontal ? ArcIcons.GripVertical : ArcIcons.GripHorizontal,
            "size-3.5 shrink-0 text-muted group-hover/arc-grip:text-foreground transition-colors pointer-events-none");

        var hitArea = new Div
        {
            Class = horizontal
                ? "absolute inset-y-0 -left-1.5 -right-1.5 bg-transparent"
                : "absolute inset-x-0 -top-1.5 -bottom-1.5 bg-transparent",
            Style = horizontal ? "cursor: col-resize;" : "cursor: row-resize;",
        };
        hitArea.Attributes["aria-hidden"] = "true";

        var gripPill = new Div
        {
            Class = horizontal
                ? "absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 z-10 flex h-8 w-4 shrink-0 items-center justify-center rounded-pill border border-border bg-surface-raised shadow-resting transition-colors group-hover/arc-grip:border-border-strong group-focus-visible/arc-grip:border-accent group-focus-visible/arc-grip:ring-2 group-focus-visible/arc-grip:ring-focus-ring"
                : "absolute top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 z-10 flex h-4 w-8 shrink-0 items-center justify-center rounded-pill border border-border bg-surface-raised shadow-resting transition-colors group-hover/arc-grip:border-border-strong group-focus-visible/arc-grip:border-accent group-focus-visible/arc-grip:ring-2 group-focus-visible/arc-grip:ring-focus-ring",
            Style = horizontal ? "cursor: col-resize;" : "cursor: row-resize;",
            Children = [gripIcon],
        };
        gripPill.Attributes["data-slot"] = "arc-resizable-grip";

        var handle = new Div
        {
            Ref = _handleRef,
            Role = Role.Separator,
            TabIndex = 0,
            Class = horizontal
                ? "group/arc-grip relative z-10 flex w-px shrink-0 items-center justify-center overflow-visible bg-border outline-none select-none transition-colors hover:bg-border-strong focus-visible:bg-accent"
                : "group/arc-grip relative z-10 flex h-px shrink-0 items-center justify-center overflow-visible bg-border outline-none select-none transition-colors hover:bg-border-strong focus-visible:bg-accent",
            Style = "touch-action: none; " + (horizontal ? "cursor: col-resize;" : "cursor: row-resize;"),
            Children = [hitArea, gripPill],
            OnPointerDown = e => HandlePointerDown(e),
            OnPointerMove = e => HandlePointerMove(e, horizontal),
            OnPointerUp = e => HandlePointerEnd(e),
            OnPointerCancel = _ => HandlePointerCancel(),
            OnKeyDown = e => HandleKeyDown(e, horizontal),
        };
        handle.AriaLabel = ArcLocalization.Text(this, "arc.ResizablePanels.Resize", "Resize panels");
        handle.Attributes["data-slot"] = "arc-resizable-handle";
        handle.Attributes["data-dragging"] = _isDragging ? "true" : "false";
        handle.Attributes["aria-orientation"] = horizontal ? "vertical" : "horizontal";
        handle.Attributes["aria-valuemin"] = Math.Round(MinRatio * 100).ToString(CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuemax"] = Math.Round(MaxRatio * 100).ToString(CultureInfo.InvariantCulture);
        handle.Attributes["aria-valuenow"] = Math.Round(renderRatio * 100).ToString(CultureInfo.InvariantCulture);

        var secondPane = new Div
        {
            Class = "min-h-0 min-w-0 flex-1 overflow-auto",
            Style = "flex: 1 1 0%; min-width: 0; min-height: 0; box-sizing: border-box;",
            Children = Second is null ? [] : [Second],
        };
        secondPane.Attributes["data-slot"] = "arc-resizable-pane";

        var container = ArcParts.Style(
            new Div
            {
                Ref = _containerRef,
                Children = [firstPane, fixedSize ? new Div { Class = "hidden" } : handle, secondPane],
            },
            "arc-resizable-panels",
            horizontal
                ? "flex h-full w-full flex-row min-h-0 min-w-0 overflow-hidden rounded-panel border border-border bg-surface"
                : "flex h-full w-full flex-col min-h-0 min-w-0 overflow-hidden rounded-panel border border-border bg-surface",
            Class,
            Rest);
        container.Attributes["data-orientation"] = horizontal ? "horizontal" : "vertical";
        return container;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.DefaultPrevented || e.Button != PointerButtons.Left || e.CurrentTarget is not { IsDisabled: false } handle)
            return;

        double now = e.Timestamp.TotalMilliseconds;
        bool doubleClick = _hasLastDown
            && now - _lastDownMs <= 400
            && Math.Abs(e.Position.X - _lastDownPosition.X) <= 4
            && Math.Abs(e.Position.Y - _lastDownPosition.Y) <= 4;
        _hasLastDown = true;
        _lastDownMs = now;
        _lastDownPosition = e.Position;

        e.PreventDefault();
        if (doubleClick)
        {
            double target = Clamp(InitialRatio);
            double from = CurrentRatio;
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full &&
                Root?.Clock is { } clock &&
                Math.Abs(from - target) > 0.002)
            {
                _resetMotion.Jump(from);
                _resetMotion.AnimateTo(clock, target, ArcSpring.Smooth, onSettled: () =>
                {
                    if (!IsMounted) return;
                    ClearRatioOverride();
                    _ratio.Set(target);
                });
            }
            else
            {
                _resetMotion.Stop();
                ClearRatioOverride();
                _ratio.Set(target);
            }
            return;
        }

        _resetMotion.Stop();
        double startRatio = ConstrainToPane(CurrentRatio);
        _drag.Begin(handle, e, startRatio);
        _isDragging = true;
        _handleRef.Current?.SetAttributeOverride("data-dragging", "true");
    }

    private void HandlePointerMove(PointerEvent e, bool horizontal)
    {
        if (!_drag.IsActiveFor(e) || _containerRef.Current is not { } container)
            return;

        var rect = container.BoundingRect;
        float extent = horizontal ? rect.Width : rect.Height;
        if (!(extent > 0f))
            return;

        var start = _drag.StartPosition;
        double delta = (horizontal ? e.Position.X - start.X : e.Position.Y - start.Y) / extent;
        double next = ConstrainToPane(_drag.State + delta);
        if (Math.Abs(next - _liveRatio) < 1e-5)
            return;

        // Zero-rebuild live drag: update pane flex & ARIA imperatively without rebuilding both child subtrees!
        ApplyRatioOverride(next);
        if (Ratio.HasValue)
        {
            RatioChanged?.Invoke(next);
        }
    }

    private void HandlePointerEnd(PointerEvent e)
    {
        if (!_drag.EndIfMatches(e))
            return;

        _isDragging = false;
        _handleRef.Current?.SetAttributeOverride("data-dragging", "false");
        double committed = CurrentRatio;
        ClearRatioOverride();
        _ratio.Set(committed);
    }

    private void HandlePointerCancel()
    {
        if (!_drag.End())
            return;

        _isDragging = false;
        _handleRef.Current?.SetAttributeOverride("data-dragging", "false");
        double committed = CurrentRatio;
        ClearRatioOverride();
        _ratio.Set(committed);
    }

    private void HandleKeyDown(KeyEvent e, bool horizontal)
    {
        if (e.DefaultPrevented || e.Modifiers is not (KeyModifiers.None or KeyModifiers.Shift))
            return;

        double step = (e.Modifiers & KeyModifiers.Shift) != 0 ? 0.1 : 0.02;
        double cur = ConstrainToPane(CurrentRatio);
        double? next = e.Key switch
        {
            "ArrowLeft" when horizontal => cur - step,
            "ArrowRight" when horizontal => cur + step,
            "ArrowUp" when !horizontal => cur - step,
            "ArrowDown" when !horizontal => cur + step,
            "Home" => MinRatio,
            "End" => MaxRatio,
            _ => null,
        };
        if (next is not { } value)
            return;

        e.PreventDefault();
        _resetMotion.Stop();
        ClearRatioOverride();
        _ratio.Set(ConstrainToPane(value));
    }

    private double ConstrainToPane(double ratio)
    {
        double result = Clamp(ratio);
        if ((!MinFirstSize.HasValue && !MaxFirstSize.HasValue) || _containerRef.Current is not { } container)
            return result;
        double extent = Vertical ? container.BoundingRect.Height : container.BoundingRect.Width;
        if (extent <= 0) return result;
        if (MaxFirstSize is >= 0 and < double.PositiveInfinity) result = Math.Min(result, MaxFirstSize.Value / extent);
        if (MinFirstSize is > 0 and < double.PositiveInfinity) result = Math.Max(result, MinFirstSize.Value / extent);
        return Clamp(result);
    }

    private double Clamp(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return 0.5;
        double min = Math.Clamp(MinRatio, 0.05, 0.95);
        double max = Math.Clamp(MaxRatio, min, 0.95);
        return Math.Clamp(value, min, max);
    }

    private static string FormatPercent(double ratio)
        => (ratio * 100d).ToString("0.###", CultureInfo.InvariantCulture);

    private static string Pixels(double size) => size.ToString("0.###", CultureInfo.InvariantCulture) + "px";
}
