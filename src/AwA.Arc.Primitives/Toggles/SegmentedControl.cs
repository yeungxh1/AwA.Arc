using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Option descriptor for <see cref="SegmentedControl"/>.</summary>
public sealed record SegmentedOption(
    string Value,
    string Label,
    SvgDocument? Icon = null,
    bool IsEnabled = true);

/// <summary>
/// Pill track segmented control with an elevated active segment surface.
/// </summary>
public sealed partial class SegmentedControl : Component
{
    // Always reserve a 1px border so removing SegmentFallbackActiveClass when the sliding thumb
    // mounts on frame 1 does not shift active segment geometry and trigger a spurious mount transition.
    private const string SegmentBaseClass =
        "relative z-10 inline-flex items-center justify-center gap-1.5 rounded-[calc(var(--arc-radius-control)-3px)] border border-transparent font-medium whitespace-nowrap transition-colors outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring " +
        "disabled:pointer-events-none disabled:opacity-45 " +
        "data-[state=active]:text-foreground " +
        "data-[state=inactive]:bg-transparent data-[state=inactive]:text-muted data-[state=inactive]:hover:text-foreground";

    private const string SegmentFallbackActiveClass =
        "data-[state=active]:bg-surface data-[state=active]:border-border data-[state=active]:shadow-resting";

    // Use a 2-function affine translation so smooth spring interpolation stays active while avoiding
    // single-function leaf translation slots whose generation can go stale in cached parent display lists.
    private static string FormatThumbTransform(Rect bounds) =>
        FormattableString.Invariant($"translateX({bounds.Left:0.##}px) translateY({bounds.Top:0.##}px)");

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private Ref<Element> _trackRef => field ??= new();
    private Ref<Element> _thumbRef => field ??= new();
    private Dictionary<string, Ref<Element>>? _itemRefs;
    private State<bool> _thumbReady => field ??= new(false);
    private Rect _thumbBounds;

    public IReadOnlyList<SegmentedOption>? Options { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnValueChange { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    /// <summary>Use a single tab stop and select the next enabled segment with the arrow keys, Home or End.</summary>
    public bool UseRovingFocus { get; set; }
    public bool FullWidth { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _itemRefs?.Clear();
        _itemRefs = null;
        _thumbBounds = default;
    }

    private Ref<Element> GetItemRef(string key)
    {
        _itemRefs ??= new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        if (!_itemRefs.TryGetValue(key, out var itemRef))
        {
            itemRef = new Ref<Element>();
            _itemRefs[key] = itemRef;
        }
        return itemRef;
    }

    private static readonly RovingFocusOptions s_navigation = new() { Loop = true };

    private void Navigate(KeyEvent e, int selected)
    {
        if (e.DefaultPrevented || Disabled || Options is not { Count: > 0 } options) return;
        int index = RovingFocus.HandleKeyDown(e.Key, e.Modifiers, selected, options.Count,
            i => options[i].IsEnabled, s_navigation);
        if (index < 0 || !options[index].IsEnabled) return;
        e.PreventDefault();
        e.StopPropagation();
        string value = options[index].Value;
        string key = value.Length > 0 ? value : index.ToString(CultureInfo.InvariantCulture);
        GetItemRef(key).Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        _value.Set(value);
    }

    protected override Node Build()
    {
        string fallbackDefault = DefaultValue.Length > 0
            ? DefaultValue
            : (Options is { Count: > 0 } ? Options[0].Value : "");

        string selectedValue = _value.Sync(Value, fallbackDefault, ValueChanged + OnValueChange);
        bool thumbReady = _thumbReady.Value;

        string segmentSizeClass = Size switch
        {
            ControlSize.Small => "min-h-[30px] px-2.5 text-xs",
            ControlSize.Large => "min-h-[42px] px-4 text-sm",
            _ => "min-h-[var(--arc-control-sm)] px-3 text-sm",
        };

        string glyphSizeClass = Size switch
        {
            ControlSize.Small => "size-3.5 shrink-0 pointer-events-none",
            ControlSize.Large => "size-[18px] shrink-0 pointer-events-none",
            _ => "size-4 shrink-0 pointer-events-none",
        };

        int selectedIndex = -1;
        string? activeKey = null;
        var optionsHash = new HashCode();
        var items = new NodeList();
        if (Options is not null)
        {
            if (UseRovingFocus)
            {
                for (int i = 0; i < Options.Count; i++)
                {
                    if (!Options[i].IsEnabled) continue;
                    if (selectedIndex < 0) selectedIndex = i;
                    if (Options[i].Value != selectedValue) continue;
                    selectedIndex = i;
                    break;
                }
            }
            optionsHash.Add(Options.Count);
            for (int i = 0; i < Options.Count; i++)
            {
                SegmentedOption option = Options[i];
                optionsHash.Add(option.Value, StringComparer.Ordinal);
                optionsHash.Add(option.Label, StringComparer.Ordinal);
                optionsHash.Add(option.Icon is not null);
                string itemKey = option.Value.Length > 0 ? option.Value : i.ToString(CultureInfo.InvariantCulture);
                bool active = option.Value.Length > 0 && string.Equals(option.Value, selectedValue, StringComparison.Ordinal);
                if (active)
                {
                    activeKey = itemKey;
                }
                bool disabled = Disabled || !option.IsEnabled;

                var children = new NodeList();
                if (option.Icon is not null)
                {
                    children.Add(ArcParts.Glyph(option.Icon, glyphSizeClass));
                }
                if (!string.IsNullOrEmpty(option.Label))
                {
                    children.Add(new UIText(option.Label));
                }

                var segment = new UIButton
                {
                    Key = itemKey,
                    Ref = GetItemRef(itemKey),
                    Role = Role.Radio,
                    TabIndex = UseRovingFocus ? i == selectedIndex ? 0 : -1 : null,
                    Disabled = disabled,
                    Class = ArcParts.Cn(
                        SegmentBaseClass,
                        thumbReady ? null : SegmentFallbackActiveClass,
                        segmentSizeClass,
                        FullWidth ? "flex-1" : null),
                    OnClick = e =>
                    {
                        if (!e.DefaultPrevented && !disabled)
                        {
                            _value.Set(option.Value);
                        }
                    },
                    Children = children,
                };
                segment.Attributes["type"] = "button";
                segment.Attributes["data-slot"] = "arc-segmented-item";
                segment.Attributes["data-state"] = active ? "active" : "inactive";
                segment.Attributes["aria-checked"] = active ? "true" : "false";
                segment.Attributes["data-disabled"] = disabled ? "" : null;
                items.Add(segment);
            }
        }

        if (thumbReady && activeKey is not null)
        {
            var slidingThumb = new Span
            {
                Key = "__arc-segmented-thumb",
                Ref = _thumbRef,
                Class = "pointer-events-none absolute top-0 left-0 z-0 rounded-[calc(var(--arc-radius-control)-3px)] border border-border bg-surface shadow-resting",
                Style = FormattableString.Invariant(
                    $"transform: {FormatThumbTransform(_thumbBounds)}; width: {_thumbBounds.Width:0.##}px; height: {_thumbBounds.Height:0.##}px;"),
            };
            slidingThumb.Attributes["aria-hidden"] = "true";
            slidingThumb.Attributes["data-slot"] = "arc-segmented-thumb";
            items.Add(slidingThumb);
        }

        int optionsSignature = optionsHash.ToHashCode();

        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;
                if (_trackRef.Current is not { IsAttached: true } trackEl) return;
                if (activeKey is null || _itemRefs is null || !_itemRefs.TryGetValue(activeKey, out var activeRef) || activeRef.Current is not { IsAttached: true } itemEl)
                {
                    if (_thumbReady.Peek()) _thumbReady.Value = false;
                    return;
                }

                var trackRect = trackEl.BoundingRect;
                var itemRect = itemEl.BoundingRect;
                if (!trackRect.IsFinite || !itemRect.IsFinite || trackRect.Width <= 0f || itemRect.Width <= 0f) return;

                // Pure scroll translates both track and item identically; skip ComputedStyle reads when relative geometry is unchanged.
                // The indicator is positioned inside the track border. Measure both axes
                // so a wrapped group can slide to the second row without resizing the track.
                var style = trackEl.ComputedStyle;
                float borderLeft = style is not null && style.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? style.BorderLeftWidth : 0f;
                float borderTop = style is not null && style.BorderTopStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? style.BorderTopWidth : 0f;
                float left = itemRect.Left - trackRect.Left - borderLeft;
                float top = itemRect.Top - trackRect.Top - borderTop;
                if (left < -1f || top < -1f || itemRect.Height <= 0f) return;
                var bounds = new Rect(Math.Max(0f, left), Math.Max(0f, top), itemRect.Width, itemRect.Height);
                if (_thumbReady.Peek() && Math.Abs(_thumbBounds.Left - bounds.Left) <= 0.25f
                    && Math.Abs(_thumbBounds.Top - bounds.Top) <= 0.25f
                    && Math.Abs(_thumbBounds.Width - bounds.Width) <= 0.25f
                    && Math.Abs(_thumbBounds.Height - bounds.Height) <= 0.25f) return;

                _thumbBounds = bounds;
                if (_thumbReady.Peek() && _thumbRef.Current is { IsAttached: true } thumbEl)
                {
                    thumbEl.SetStyleOverrides([
                        new("transform", FormatThumbTransform(bounds)),
                        new("width", FormattableString.Invariant($"{bounds.Width:0.##}px")),
                        new("height", FormattableString.Invariant($"{bounds.Height:0.##}px")),
                    ]);
                }
                else
                {
                    _thumbReady.Value = true;
                }
            }

            if (Root is { } root)
            {
                Action measure = Measure;
                var watch = ArcLayoutWatch.Subscribe(root, measure);
                root.RequestAfterLayout(measure);
                if (_thumbReady.Peek()) Measure();
                return watch.Dispose;
            }

            Measure();
            return null;
        }, activeKey, selectedValue, optionsSignature, Size, FullWidth);

        var track = ArcParts.Style(
            new Div
            {
                Ref = _trackRef,
                OnKeyDown = UseRovingFocus ? e => Navigate(e, selectedIndex) : null,
                Children = items,
            },
            "arc-segmented-control",
            ArcParts.Cn(
                "relative isolate inline-flex items-center gap-0.5 rounded-control border border-border bg-surface-muted p-[3px]",
                FullWidth ? "w-full" : "w-fit"),
            Class,
            Rest);
        track.Attributes["role"] = "radiogroup";
        track.Attributes["data-orientation"] = "horizontal";
        return track;
    }
}
