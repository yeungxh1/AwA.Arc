using System;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Gestures;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Lifecycle state of a <see cref="PullToRefresh"/> container.</summary>
public enum PullToRefreshState
{
    Idle,
    Pulling,
    Ready,
    Refreshing,
}

/// <summary>
/// Mobile pull-to-refresh container with vertical rubber-band pull physics, threshold haptic cue,
/// rotating pull arrow / loading spinner header, and programmatic <see cref="TriggerRefresh"/>.
/// </summary>
public sealed partial class PullToRefresh : Component
{
    private const double MaxStretch = 160;
    private const double PullSlop = 8;

    private readonly ControllableState<bool> _refreshing = new();
    private readonly State<PullToRefreshState> _pullPhase = new(PullToRefreshState.Idle);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _indicatorRef = new();
    private readonly Ref<Element> _arrowRef = new();
    private long? _pointerId;
    private double _startX;
    private double _startY;
    private double _livePullDistance;
    private bool _isPulling;
    private bool _pointerCaptured;
    private bool _thresholdReached;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public bool? IsRefreshing { get; set; }
    public bool DefaultIsRefreshing { get; set; }
    public Action<bool>? IsRefreshingChanged { get; set; }
    public double PullThreshold { get; set; } = 64;
    public Action? OnRefresh { get; set; }
    public Func<Task>? OnRefreshAsync { get; set; }
    public string PullingText { get; set; } = "Pull to refresh";
    public string ReadyText { get; set; } = "Release to refresh";
    public string RefreshingText { get; set; } = "Refreshing…";
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current pull distance in pixels.</summary>
    public double PullDistance => _isPulling ? _livePullDistance : 0;

    /// <summary>Current refresh lifecycle state.</summary>
    public PullToRefreshState State
    {
        get
        {
            bool isRefreshing = IsRefreshing ?? _refreshing.Value;
            if (isRefreshing) return PullToRefreshState.Refreshing;
            double dist = _isPulling ? _livePullDistance : 0;
            if (dist <= 0.5) return PullToRefreshState.Idle;
            double threshold = Math.Max(1, PullThreshold);
            return dist >= threshold ? PullToRefreshState.Ready : PullToRefreshState.Pulling;
        }
    }

    /// <summary>Programmatically initiates a refresh cycle.</summary>
    public void TriggerRefresh()
    {
        if (Disabled || (IsRefreshing ?? _refreshing.Value))
        {
            return;
        }
        _isPulling = false;
        _livePullDistance = 0;
        _thresholdReached = false;
        ClearPullOverrides();
        if (_pullPhase.Peek() != PullToRefreshState.Idle)
        {
            _pullPhase.Value = PullToRefreshState.Idle;
        }
        _refreshing.Set(true);
        Haptics.Trigger(HapticKind.Medium);
        OnRefresh?.Invoke();

        if (OnRefreshAsync is { } asyncHandler)
        {
            _ = RunAsyncRefresh(asyncHandler);
        }
    }

    private async Task RunAsyncRefresh(Func<Task> handler)
    {
        try
        {
            await handler().ConfigureAwait(false);
        }
        finally
        {
            if (IsMounted && IsRefreshing is null)
            {
                _refreshing.Set(false);
            }
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        bool refreshing = _refreshing.Sync(IsRefreshing, DefaultIsRefreshing, IsRefreshingChanged);
        double threshold = Math.Max(1, PullThreshold);
        PullToRefreshState phase = _pullPhase.Value;
        double pull = refreshing ? threshold : (_isPulling ? _livePullDistance : 0);
        PullToRefreshState state = refreshing ? PullToRefreshState.Refreshing : phase;

        double progress = Math.Clamp(pull / threshold, 0, 1);
        double arrowAngle = progress * 180.0;

        string refreshingText = string.Equals(RefreshingText, "Refreshing…", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.PullToRefresh.Refreshing", "Refreshing…")
            : RefreshingText;
        string readyText = string.Equals(ReadyText, "Release to refresh", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.PullToRefresh.Ready", "Release to refresh")
            : ReadyText;
        string pullingText = string.Equals(PullingText, "Pull to refresh", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.PullToRefresh.Pulling", "Pull to refresh")
            : PullingText;

        var indicatorChildren = new NodeList();
        if (refreshing)
        {
            indicatorChildren.Add(new ArcSpinner { Class = "size-4 shrink-0 text-accent pointer-events-none" });
            indicatorChildren.Add(new UIText(refreshingText) { Class = "text-xs font-medium text-secondary" });
        }
        else if (state != PullToRefreshState.Idle)
        {
            var arrowWrap = new Span
            {
                Ref = _arrowRef,
                Class = "inline-flex items-center justify-center text-secondary",
                Style = string.Concat("transform: rotate(", arrowAngle.ToString("0.#", CultureInfo.InvariantCulture), "deg)"),
                Children = [MobileParts.Glyph(ArcIcons.ArrowDown, "size-4 shrink-0 pointer-events-none")],
            };
            indicatorChildren.Add(arrowWrap);
            indicatorChildren.Add(new UIText(state == PullToRefreshState.Ready ? readyText : pullingText)
            {
                Class = "text-xs font-medium text-secondary",
            });
        }

        double indicatorHeight = state == PullToRefreshState.Idle ? 0 : Math.Max(44, pull);
        var indicator = new Div
        {
            Ref = _indicatorRef,
            Class = MobileParts.Cn(
                "flex w-full items-center justify-center gap-2 overflow-hidden bg-surface-muted/40",
                state == PullToRefreshState.Idle ? "h-0 opacity-0" : "min-h-[44px] opacity-100"),
            Style = state == PullToRefreshState.Idle
                ? "height: 0px"
                : "height: " + indicatorHeight.ToString("0.##", CultureInfo.InvariantCulture) + "px",
            Children = indicatorChildren,
        };
        indicator.Attributes["data-slot"] = "arc-mobile-pull-to-refresh-indicator";
        indicator.Attributes["role"] = "status";
        indicator.Attributes["aria-live"] = "polite";

        var content = new Div
        {
            Class = "flex flex-1 flex-col",
            Children = Children ?? new NodeList(),
        };
        content.Attributes["data-slot"] = "arc-mobile-pull-to-refresh-content";

        var root = new Div
        {
            Ref = _rootRef,
            Children = [indicator, content],
            OnPointerDown = e =>
            {
                if (Disabled || refreshing) return;
                _pointerId = e.PointerId;
                _startX = e.Position.X;
                _startY = e.Position.Y;
                _isPulling = false;
                _pointerCaptured = false;
                _livePullDistance = 0;
                _thresholdReached = false;
            },
            OnPointerMove = e =>
            {
                if (_pointerId != e.PointerId || Disabled || refreshing) return;
                double deltaY = e.Position.Y - _startY;
                if (!_isPulling)
                {
                    double deltaX = e.Position.X - _startX;
                    if (deltaY <= PullSlop || Math.Abs(deltaX) > deltaY || IsAncestorScrolledDown())
                    {
                        return;
                    }
                    _isPulling = true;
                    _pointerCaptured = true;
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }

                double stretched = deltaY <= 0 ? 0 : RubberBand.Apply(deltaY, MaxStretch, 0.8);
                _livePullDistance = stretched;
                bool reached = stretched >= threshold;
                if (reached && !_thresholdReached)
                {
                    Haptics.Trigger(HapticKind.Medium);
                }
                _thresholdReached = reached;

                PullToRefreshState nextPhase = stretched <= 0.5
                    ? PullToRefreshState.Idle
                    : reached
                        ? PullToRefreshState.Ready
                        : PullToRefreshState.Pulling;
                if (nextPhase != _pullPhase.Peek())
                {
                    _pullPhase.Value = nextPhase;
                }

                ApplyPullVisual(stretched, threshold);
            },
            OnPointerUp = e => EndPull(e, threshold, cancelled: false),
            OnPointerCancel = e => EndPull(e, threshold, cancelled: true),
        };

        root.Attributes["data-state"] = state switch
        {
            PullToRefreshState.Pulling => "pulling",
            PullToRefreshState.Ready => "ready",
            PullToRefreshState.Refreshing => "refreshing",
            _ => "idle",
        };
        root.Attributes["data-pull-distance"] = pull.ToString("0.##", CultureInfo.InvariantCulture);

        return MobileParts.Style(
            root,
            "arc-mobile-pull-to-refresh",
            "relative flex w-full shrink-0 flex-col",
            Class,
            Rest);
    }

    private void ApplyPullVisual(double stretched, double threshold)
    {
        _rootRef.Current?.SetAttributeOverride("data-pull-distance", stretched.ToString("0.##", CultureInfo.InvariantCulture));
        if (_indicatorRef.Current is { IsAttached: true } indEl)
        {
            double h = stretched <= 0.5 ? 0 : Math.Max(44, stretched);
            indEl.SetStyleOverrides(
            [
                new("height", FormattableString.Invariant($"{h:0.##}px")),
                new("opacity", stretched <= 0.5 ? "0" : "1"),
            ]);
        }
        if (_arrowRef.Current is { IsAttached: true } arrowEl)
        {
            double angle = Math.Clamp(stretched / threshold, 0, 1) * 180.0;
            arrowEl.SetStyleOverride("transform", FormattableString.Invariant($"rotate({angle:0.#}deg)"));
        }
    }

    private void ClearPullOverrides()
    {
        _rootRef.Current?.SetAttributeOverride("data-pull-distance", null);
        if (_indicatorRef.Current is { } indEl)
        {
            indEl.SetStyleOverride("height", null);
            indEl.SetStyleOverride("opacity", null);
        }
        _arrowRef.Current?.SetStyleOverride("transform", null);
    }

    private bool IsAncestorScrolledDown()
    {
        for (var el = _rootRef.Current?.Parent; el is not null; el = el.Parent)
        {
            if (el.ScrollController.OffsetY > 0.5)
            {
                return true;
            }
        }
        return false;
    }

    private void EndPull(PointerEvent e, double threshold, bool cancelled)
    {
        if (_pointerId != e.PointerId)
        {
            return;
        }
        _pointerId = null;
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        }
        double pulled = _livePullDistance;
        _isPulling = false;
        _livePullDistance = 0;
        _thresholdReached = false;
        ClearPullOverrides();
        if (_pullPhase.Peek() != PullToRefreshState.Idle)
        {
            _pullPhase.Value = PullToRefreshState.Idle;
        }

        if (!cancelled && !Disabled && pulled >= threshold)
        {
            TriggerRefresh();
        }
    }
}
