using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first 44px mobile search pill with search glyph, clear button, submit handling,
/// and optional Cancel button.
/// </summary>
public sealed partial class Searchbar : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly Ref<Element> _fallbackRef = new();

    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnSubmit { get; set; }
    public string Placeholder { get; set; } = "Search";
    public bool ShowCancelButton { get; set; }
    public string CancelLabel { get; set; } = "Cancel";
    public Action? OnCancel { get; set; }
    public bool Clearable { get; set; } = true;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var inputRef = Ref ?? _fallbackRef;
        string current = _value.Sync(Value, DefaultValue, ValueChanged);
        bool showClear = Clearable && !string.IsNullOrEmpty(current) && !Disabled;
        string placeholder = string.Equals(Placeholder, "Search", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.Searchbar.Placeholder", "Search")
            : Placeholder;
        string cancelLabel = string.Equals(CancelLabel, "Cancel", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.Searchbar.Cancel", "Cancel")
            : CancelLabel;

        var input = new UIInput
        {
            Value = current,
            Placeholder = placeholder,
            InputType = "search",
            Disabled = Disabled,
            Ref = inputRef,
            Class = "min-h-[44px] w-full min-w-0 flex-1 border-0 bg-transparent text-[16px] text-foreground placeholder:text-muted outline-none disabled:cursor-not-allowed",
            OnInput = e => _value.Set(e.Value),
            OnSubmit = _ => OnSubmit?.Invoke(_value.Value),
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    OnSubmit?.Invoke(_value.Value);
                }
                else if (e.Key == "Escape" && !string.IsNullOrEmpty(_value.Value))
                {
                    e.PreventDefault();
                    _value.Set("");
                }
            },
        };
        input.Attributes["data-slot"] = "arc-mobile-searchbar-input";
        input.Attributes["aria-label"] = placeholder;
        MobileParts.TouchTarget(input);

        var pillChildren = new NodeList
        {
            MobileParts.Glyph(ArcIcons.Search, "size-[18px] shrink-0 text-muted pointer-events-none"),
            input,
        };

        if (showClear)
        {
            var clearBtn = new UIButton
            {
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] -mr-2 shrink-0 items-center justify-center rounded-pill border-0 bg-transparent text-muted outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [MobileParts.Glyph(ArcIcons.CircleX, "size-4 pointer-events-none")],
                OnClick = e =>
                {
                    e.StopPropagation();
                    Haptics.Trigger(HapticKind.Light);
                    _value.Set("");
                    inputRef.Current?.Focus();
                },
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.Searchbar.Clear", "Clear search");
            clearBtn.Attributes["data-slot"] = "arc-mobile-searchbar-clear";
            MobileParts.TouchTarget(clearBtn);
            pillChildren.Add(clearBtn);
        }

        var pill = new Div
        {
            Class = MobileParts.Cn(
                "flex min-h-[44px] min-w-0 flex-1 items-center gap-2 rounded-pill border border-border bg-surface-muted/75 px-3.5 transition-colors focus-within:border-accent focus-within:bg-surface",
                Disabled ? "opacity-50 pointer-events-none" : null),
            Children = pillChildren,
        };
        pill.Attributes["data-slot"] = "arc-mobile-searchbar-pill";
        pill.Attributes["role"] = "search";
        MobileParts.TouchTarget(pill);

        var rowChildren = new NodeList { pill };

        if (ShowCancelButton)
        {
            var cancelBtn = new UIButton
            {
                Disabled = Disabled,
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center rounded-pill border-0 bg-transparent px-2 text-[15px] font-medium text-accent outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45",
                Children = [new UIText(cancelLabel)],
                OnClick = _ =>
                {
                    Haptics.Trigger(HapticKind.Light);
                    _value.Set("");
                    OnCancel?.Invoke();
                },
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-mobile-searchbar-cancel";
            MobileParts.TouchTarget(cancelBtn);
            rowChildren.Add(cancelBtn);
        }

        var root = new Div { Children = rowChildren };
        if (Disabled) root.Attributes["data-disabled"] = "true";

        return MobileParts.Style(
            root,
            "arc-mobile-searchbar",
            "flex w-full items-center gap-2",
            Class,
            Rest);
    }
}
