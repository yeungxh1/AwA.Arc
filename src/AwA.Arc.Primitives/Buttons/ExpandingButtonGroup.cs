using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Descriptor for one expandable action inside an <see cref="ExpandingButtonGroup"/>.</summary>
public sealed record ExpandingButtonItem(
    string Id,
    string Label,
    SvgDocument Icon,
    Action? OnSelect = null,
    Func<Task<bool>>? OnSelectAsync = null,
    string? DoneLabel = null,
    bool IsDanger = false,
    bool Disabled = false);

/// <summary>
/// Arc compact pill of icon actions where the pointed or focused item expands smoothly on a P5
/// <see cref="ArcSpring.Morph"/> width spring to reveal its label while neighbors glide aside, and
/// actions confirm in place with a P15 <see cref="ArcStrokeDraw"/> check and past-tense <see cref="ExpandingButtonItem.DoneLabel"/>.
/// </summary>
public sealed partial class ExpandingButtonGroup : Component
{
    private State<string?> _doneId => field ??= new((string?)null);
    private State<string?> _busyId => field ??= new((string?)null);
    private Ref<Element> _rootRef => field ??= new();
    private Dictionary<string, State<bool>> _segmentExpanded => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, Action> _hoverEnterHandlers => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, Action> _focusEnterHandlers => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, Action> _focusExitHandlers => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, Action> _activateHandlers => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, ExpandingButtonItem> _itemsById => field ??= new(StringComparer.Ordinal);

    private string? _hoveredId;
    private string? _focusedId;
    private string? _restId;
    private string? _currentExpandedId;
    private IDisposable? _confirmTimer;
    private int _generation;
    private bool _unmounted;

    public IReadOnlyList<ExpandingButtonItem> Items { get; set; } = Array.Empty<ExpandingButtonItem>();
    public string Label { get; set; } = "Actions";
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public string? DefaultExpandedId { get; set; }
    public int ConfirmDurationMs { get; set; } = 1400;
    public Action<ExpandingButtonItem>? OnAction { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _unmounted = true;
        _generation++;
        _confirmTimer?.Dispose();
        _confirmTimer = null;
    }

    protected override Node Build()
    {
        _unmounted = false;
        var items = Items ?? Array.Empty<ExpandingButtonItem>();
        bool small = Size == ControlSize.Small;

        string? doneId = _doneId.Value;
        string? busyId = _busyId.Value;

        string? restId = ResolveDefaultExpandedId(items, DefaultExpandedId);
        _restId = restId;
        string? expandedId = busyId ?? doneId ?? _hoveredId ?? _focusedId ?? restId;
        _currentExpandedId = expandedId;
        _itemsById.Clear();

        var children = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            string id = item.Id.Length > 0 ? item.Id : i.ToString(CultureInfo.InvariantCulture);
            _itemsById[id] = item;
            bool isExpanded = string.Equals(expandedId, id, StringComparison.Ordinal);
            bool isDone = string.Equals(doneId, id, StringComparison.Ordinal);
            bool isBusy = string.Equals(busyId, id, StringComparison.Ordinal);

            if (!_segmentExpanded.TryGetValue(id, out var expState))
            {
                expState = new State<bool>(isExpanded);
                _segmentExpanded[id] = expState;
            }

            if (!_hoverEnterHandlers.TryGetValue(id, out var onHoverEnter))
            {
                string cid = id;
                onHoverEnter = () => SetHoveredId(cid);
                _hoverEnterHandlers[id] = onHoverEnter;
            }
            if (!_focusEnterHandlers.TryGetValue(id, out var onFocusEnter))
            {
                string cid = id;
                onFocusEnter = () => SetFocusedId(cid);
                _focusEnterHandlers[id] = onFocusEnter;
            }
            if (!_focusExitHandlers.TryGetValue(id, out var onFocusExit))
            {
                string cid = id;
                onFocusExit = () =>
                {
                    if (string.Equals(_focusedId, cid, StringComparison.Ordinal))
                    {
                        SetFocusedId(null);
                    }
                };
                _focusExitHandlers[id] = onFocusExit;
            }
            if (!_activateHandlers.TryGetValue(id, out var onActivate))
            {
                string cid = id;
                onActivate = () =>
                {
                    if (_itemsById.TryGetValue(cid, out var cur))
                    {
                        Activate(cur, cid);
                    }
                };
                _activateHandlers[id] = onActivate;
            }

            children.Add(new ExpandingButtonSegment
            {
                Key = id,
                Item = item,
                Small = small,
                ExpandedState = expState,
                IsDone = isDone,
                IsBusy = isBusy,
                OnHoverEnter = onHoverEnter,
                OnFocusEnter = onFocusEnter,
                OnFocusExit = onFocusExit,
                OnActivate = onActivate,
            });
        }

        var root = ArcParts.Style(
            new Div
            {
                Ref = _rootRef,
                Role = Role.Toolbar,
                OnPointerLeave = _ => SetHoveredId(null),
                Children = children,
            },
            "arc-expanding-button-group",
            "inline-flex w-fit items-center gap-1 rounded-pill border border-border bg-surface p-1 shadow-resting",
            Class,
            Rest);

        root.Attributes["aria-label"] ??= Label;
        root.Attributes["data-expanded"] = expandedId ?? "";

        UseEffect(() =>
        {
            foreach (var kv in _segmentExpanded)
            {
                bool shouldExpand = string.Equals(kv.Key, _currentExpandedId, StringComparison.Ordinal);
                if (kv.Value.Peek() != shouldExpand)
                {
                    kv.Value.Value = shouldExpand;
                }
            }
            return null;
        }, doneId, busyId, restId);

        return root;
    }

    private void SetHoveredId(string? id)
    {
        if (string.Equals(_hoveredId, id, StringComparison.Ordinal)) return;
        _hoveredId = id;
        SyncExpandedSegment();
    }

    private void SetFocusedId(string? id)
    {
        if (string.Equals(_focusedId, id, StringComparison.Ordinal)) return;
        _focusedId = id;
        SyncExpandedSegment();
    }

    private void SyncExpandedSegment()
    {
        string? nextExpanded = _busyId.Peek() ?? _doneId.Peek() ?? _hoveredId ?? _focusedId ?? _restId;
        if (string.Equals(nextExpanded, _currentExpandedId, StringComparison.Ordinal))
        {
            return;
        }
        string? prev = _currentExpandedId;
        _currentExpandedId = nextExpanded;

        if (prev is not null && _segmentExpanded.TryGetValue(prev, out var prevState) && prevState.Peek())
        {
            prevState.Value = false;
        }
        if (nextExpanded is not null && _segmentExpanded.TryGetValue(nextExpanded, out var nextState) && !nextState.Peek())
        {
            nextState.Value = true;
        }
        _rootRef.Current?.SetAttributeOverride("data-expanded", nextExpanded ?? "");
    }

    private void Activate(ExpandingButtonItem item, string id)
    {
        if (item.Disabled || _busyId.Peek() is not null) return;

        OnAction?.Invoke(item);
        int gen = ++_generation;
        _confirmTimer?.Dispose();
        _confirmTimer = null;

        if (item.OnSelectAsync is { } asyncAction)
        {
            _busyId.Value = id;
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            _ = ExecuteAsync(asyncAction, item, id, gen, dispatcher);
            return;
        }

        item.OnSelect?.Invoke();
        ShowConfirmed(item, id, gen);
    }

    private async Task ExecuteAsync(Func<Task<bool>> action, ExpandingButtonItem item, string id, int gen, IDispatcher? dispatcher)
    {
        bool confirmed;
#pragma warning disable CA1031
        try
        {
            confirmed = await action().ConfigureAwait(false);
        }
        catch (Exception)
        {
            confirmed = false;
        }
#pragma warning restore CA1031

        void Finish()
        {
            if (_unmounted || gen != _generation) return;
            _busyId.Value = null;
            if (confirmed)
            {
                ShowConfirmed(item, id, gen);
            }
        }

        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(Finish);
        }
        else
        {
            Finish();
        }
    }

    private void ShowConfirmed(ExpandingButtonItem item, string id, int gen)
    {
        if (string.IsNullOrEmpty(item.DoneLabel))
        {
            return;
        }

        _doneId.Value = id;
        if (ConfirmDurationMs > 0 && Root?.Clock is { } clock)
        {
            _confirmTimer?.Dispose();
            _confirmTimer = clock.Schedule(TimeSpan.FromMilliseconds(ConfirmDurationMs), () =>
            {
                _confirmTimer = null;
                if (!_unmounted && gen == _generation && string.Equals(_doneId.Peek(), id, StringComparison.Ordinal))
                {
                    _doneId.Value = null;
                }
            });
        }
    }

    private static string? ResolveDefaultExpandedId(IReadOnlyList<ExpandingButtonItem> items, string? preferred)
    {
        if (!string.IsNullOrEmpty(preferred))
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, preferred, StringComparison.Ordinal))
                {
                    return preferred;
                }
            }
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (!items[i].Disabled)
            {
                return items[i].Id.Length > 0 ? items[i].Id : i.ToString(CultureInfo.InvariantCulture);
            }
        }
        return items.Count > 0 ? items[0].Id : null;
    }
}

/// <summary>Individual animated segment of <see cref="ExpandingButtonGroup"/> with P5 Morph width spring on its label slot.</summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
internal sealed partial class ExpandingButtonSegment : Component
{
    private const string CheckPathData = "M4 12l5 5L20 6";

    private MotionValue _labelWidth => field ??= new(0);
    private Ref<Element> _labelMeasureRef => field ??= new();
    private Ref<Element> _clipRef => field ??= new();
    private KeyValuePair<string, string>[] _clipStyleBuf => field ??= new KeyValuePair<string, string>[2];
    private bool _initialized;
    private bool _wasExpanded;
    private double _naturalLabelWidth = 56.0;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _labelWidth.IsAnimating;

    public ExpandingButtonItem Item { get; set; } = null!;
    public bool Small { get; set; }
    public State<bool>? ExpandedState { get; set; }
    public bool IsExpanded { get; set; }
    public bool IsDone { get; set; }
    public bool IsBusy { get; set; }
    public Action? OnHoverEnter { get; set; }
    public Action? OnFocusEnter { get; set; }
    public Action? OnFocusExit { get; set; }
    public Action? OnActivate { get; set; }

    protected override void OnUnmount() => _labelWidth.Dispose();

    private void ApplyClipOverride(double width)
    {
        if (_clipRef.Current is not { IsAttached: true } clip) return;
        double w = Math.Max(0.0, width);
        bool expanded = ExpandedState?.Peek() ?? IsExpanded;
        double opacity = _naturalLabelWidth > 1.0 ? Math.Clamp(w / _naturalLabelWidth, 0.0, 1.0) : (expanded ? 1.0 : 0.0);
        _clipStyleBuf[0] = new KeyValuePair<string, string>("width", FormattableString.Invariant($"{w:0.##}px"));
        _clipStyleBuf[1] = new KeyValuePair<string, string>("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture));
        clip.SetStyleOverrides(_clipStyleBuf);
    }

    protected override Node Build()
    {
        _buildCount++;
        _labelWidth.OnUpdate ??= ApplyClipOverride;
        var tokens = ArcThemeManager.Tokens;
        var item = Item;
        bool expanded = ExpandedState is not null ? ExpandedState.Value : IsExpanded;
        bool done = IsDone;
        bool busy = IsBusy;

        UseEffect(() =>
        {
            void MeasureLabel()
            {
                if (!IsMounted || _labelMeasureRef.Current is not { IsAttached: true } el) return;
                var rect = el.BoundingRect;
                if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
                if (rect.IsFinite && rect.Width > 0.5f)
                {
                    _naturalLabelWidth = rect.Width;
                }
            }

            if (!_initialized)
            {
                _initialized = true;
                _wasExpanded = expanded;
                Root?.RequestAfterLayout(() =>
                {
                    MeasureLabel();
                    _labelWidth.Jump(expanded ? _naturalLabelWidth : 0);
                });
                return null;
            }

            if (expanded == _wasExpanded)
            {
                return null;
            }
            _wasExpanded = expanded;

            MeasureLabel();
            double target = expanded ? _naturalLabelWidth : 0;
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
            {
                _labelWidth.AnimateTo(clock, target, ArcSpring.Morph);
            }
            else
            {
                _labelWidth.Jump(target);
            }
            return null;
        }, expanded, item.Label, item.DoneLabel);

        double currentW = Math.Max(0, _labelWidth.Peek());
        double revealFraction = _naturalLabelWidth > 1 ? Math.Clamp(currentW / _naturalLabelWidth, 0, 1) : (expanded ? 1 : 0);

        float iconPx = Small ? 14f : 16f;
        string iconBox = Small ? "size-3.5 shrink-0" : "size-4 shrink-0";

        Node iconContent = busy
            ? new ArcSpinner { Key = "exp-busy", Class = iconBox + " pointer-events-none" }
            : done
                ? new ArcStrokeDraw
                {
                    Key = "exp-check",
                    PathData = CheckPathData,
                    Size = iconPx,
                    StrokeWidth = 2.0f,
                    StrokeColor = tokens.Success,
                    Spring = ArcSpring.Snappy,
                }
                : ArcParts.Glyph(item.Icon, iconBox + " pointer-events-none");

        var iconSlot = new ArcBlurSwap
        {
            ContentKey = busy ? "busy" : done ? "done" : "idle",
            Mode = ArcSwapMode.Pop,
            Class = iconBox,
            Content = iconContent,
        };

        string idleText = item.Label;
        string doneText = item.DoneLabel ?? idleText;
        string visibleText = done ? doneText : idleText;

        // Reserve widest label (Label vs DoneLabel) inside the measuring span
        var idleSizer = new Span(idleText) { Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap" };
        idleSizer.Attributes["aria-hidden"] = "true";
        var doneSizer = new Span(doneText) { Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap" };
        doneSizer.Attributes["aria-hidden"] = "true";
        var liveLabel = new Span
        {
            Class = "col-start-1 row-start-1 inline-flex items-center whitespace-nowrap",
            Children =
            [
                new ArcBlurSwap
                {
                    ContentKey = visibleText,
                    Mode = ArcSwapMode.BlurSwap,
                    Content = new UIText(visibleText),
                },
            ],
        };

        var labelInner = new Span
        {
            Ref = _labelMeasureRef,
            Class = "inline-grid items-center pl-1.5 pr-1 text-left whitespace-nowrap",
            Children = [idleSizer, doneSizer, liveLabel],
        };

        var labelClip = new Span
        {
            Ref = _clipRef,
            Class = "inline-flex items-center overflow-hidden whitespace-nowrap",
            Style = _initialized
                ? FormattableString.Invariant($"width: {currentW:0.##}px; opacity: {revealFraction:0.###};")
                : (expanded ? "opacity: 1;" : "width: 0px; opacity: 0;"),
            Children = [labelInner],
        };
        labelClip.Attributes["aria-hidden"] = "true";

        string heightClass = Small ? "h-[28px] px-[7px] text-xs" : "h-[36px] px-[10px] text-[13px]";
        string toneClass = done
            ? "bg-success-subtle text-success"
            : item.IsDanger
                ? (expanded ? "bg-danger-subtle text-danger" : "bg-transparent text-secondary hover:text-danger")
                : (expanded ? "bg-surface-muted text-foreground" : "bg-transparent text-secondary hover:text-foreground");

        var btn = new UIButton
        {
            Disabled = item.Disabled,
            Class = ArcParts.Cn(
                "inline-flex shrink-0 items-center justify-center rounded-pill border-0 font-medium whitespace-nowrap transition-colors outline-none select-none cursor-pointer " +
                "active:[&_[data-slot=arc-blur-swap]]:scale-90 focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45",
                heightClass,
                toneClass),
            OnPointerEnter = _ => OnHoverEnter?.Invoke(),
            OnFocusIn = _ => OnFocusEnter?.Invoke(),
            OnFocusOut = _ => OnFocusExit?.Invoke(),
            OnClick = e =>
            {
                if (!e.DefaultPrevented) OnActivate?.Invoke();
            },
            Children = [iconSlot, labelClip],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-expanding-item";
        btn.Attributes["data-expanded"] = expanded ? "true" : "false";
        if (done) btn.Attributes["data-done"] = "true";
        btn.Attributes["aria-label"] = item.Label;
        return btn;
    }
}
