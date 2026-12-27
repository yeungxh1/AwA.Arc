using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first mobile text input with 44px+ minimum height, optional label, leading/trailing slots,
/// 44x44 clear button, helper text, and error messaging.
/// </summary>
public sealed partial class TextField : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly Ref<Element> _fallbackRef = new();

    public string? Label { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; }
    public string? HelperText { get; set; }
    public string? ErrorText { get; set; }
    public bool Clearable { get; set; }
    public Node? Leading { get; set; }
    public Node? Trailing { get; set; }
    public string? InputType { get; set; }
    public bool Disabled { get; set; }
    public bool ReadOnly { get; set; }
    public string? Id { get; set; }
    public Action<SubmitEvent>? OnSubmit { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var inputRef = Ref ?? _fallbackRef;
        string current = _value.Sync(Value, DefaultValue, ValueChanged);
        bool hasError = !string.IsNullOrEmpty(ErrorText);
        bool showClear = Clearable && !string.IsNullOrEmpty(current) && !Disabled && !ReadOnly;

        var input = new UIInput
        {
            Id = Id,
            Value = current,
            Placeholder = Placeholder,
            InputType = InputType,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Ref = inputRef,
            Class = "min-h-[44px] w-full min-w-0 flex-1 border-0 bg-transparent text-[16px] text-foreground placeholder:text-muted outline-none disabled:cursor-not-allowed",
            OnInput = e => _value.Set(e.Value),
            OnSubmit = OnSubmit,
        };
        input.Attributes["data-slot"] = "arc-mobile-text-field-input";
        if (hasError) input.Attributes["aria-invalid"] = "true";
        MobileParts.TouchTarget(input);

        var rowChildren = new NodeList();
        if (Leading is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "flex shrink-0 items-center text-secondary",
                Children = [Leading],
            });
        }
        rowChildren.Add(input);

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
            clearBtn.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.TextField.Clear", "Clear text");
            clearBtn.Attributes["data-slot"] = "arc-mobile-text-field-clear";
            MobileParts.TouchTarget(clearBtn);
            rowChildren.Add(clearBtn);
        }

        if (Trailing is not null)
        {
            rowChildren.Add(new Div
            {
                Class = "flex shrink-0 items-center text-secondary",
                Children = [Trailing],
            });
        }

        var box = new Div
        {
            Class = MobileParts.Cn(
                "flex min-h-[44px] w-full items-center gap-2 rounded-[14px] border bg-surface px-3.5 transition-colors focus-within:border-accent",
                hasError ? "border-danger focus-within:border-danger" : "border-border-strong",
                Disabled ? "opacity-50 pointer-events-none bg-surface-muted" : null),
            Children = rowChildren,
            OnPointerDown = e =>
            {
                if (Disabled || e.DefaultPrevented) return;
                if (inputRef.Current is { } el && e.Target is not null && !el.IsInclusiveAncestorOf(e.Target))
                {
                    if (!string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                    {
                        el.Focus();
                    }
                }
            },
        };
        box.Attributes["data-slot"] = "arc-mobile-text-field-box";
        MobileParts.TouchTarget(box);

        var wrapperChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            var labelNode = new UIText(Label)
            {
                Class = "text-xs font-semibold text-secondary px-1",
            };
            labelNode.Attributes["data-slot"] = "arc-mobile-text-field-label";
            wrapperChildren.Add(labelNode);
        }

        wrapperChildren.Add(box);

        if (hasError)
        {
            var errNode = new UIText(ErrorText!)
            {
                Class = "text-xs font-medium text-danger px-1",
            };
            errNode.Attributes["data-slot"] = "arc-mobile-text-field-error";
            errNode.Attributes["role"] = "alert";
            wrapperChildren.Add(errNode);
        }
        else if (!string.IsNullOrEmpty(HelperText))
        {
            var helperNode = new UIText(HelperText!)
            {
                Class = "text-xs text-muted px-1",
            };
            helperNode.Attributes["data-slot"] = "arc-mobile-text-field-helper";
            wrapperChildren.Add(helperNode);
        }

        var root = new Div { Children = wrapperChildren };
        if (hasError) root.Attributes["data-invalid"] = "true";
        if (Disabled) root.Attributes["data-disabled"] = "true";

        return MobileParts.Style(
            root,
            "arc-mobile-text-field",
            "flex w-full flex-col gap-1.5",
            Class,
            Rest);
    }
}
