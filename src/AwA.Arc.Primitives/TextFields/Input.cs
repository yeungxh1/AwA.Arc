using System;
using System.Collections.Generic;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc;

/// <summary>Arc text input field with outline/ghost chrome, size scale, and optional leading/trailing slots.</summary>
public sealed partial class Input : Component
{
    internal const string InnerInputClass =
        "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-foreground placeholder:text-muted " +
        "placeholder-shown:overflow-hidden placeholder-shown:text-ellipsis outline-none disabled:cursor-not-allowed";

    private static readonly Cva<FieldVariant, ControlSize> Variants = new(
        "inline-flex w-full min-w-0 items-center rounded-control transition-[border-color,background-color,box-shadow] outline-none",
        new Dictionary<FieldVariant, string>
        {
            [FieldVariant.Outline] = "border border-border-strong bg-surface hover:border-foreground focus-within:border-foreground",
            [FieldVariant.Ghost] = "border border-transparent bg-transparent hover:bg-surface-muted focus-within:border-border focus-within:bg-surface",
        },
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "h-[var(--arc-control-sm)] gap-2 px-3 text-[13px]",
            [ControlSize.Medium] = "h-[var(--arc-control-md)] gap-2.5 px-3.5 text-sm",
            [ControlSize.Large] = "h-[var(--arc-control-lg)] gap-2.5 px-4 text-[15px]",
        });

    private Ref<Element> _fallbackRef => field ??= new();

    public string? Value { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; }
    public string? InputType { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public FieldVariant Variant { get; set; } = FieldVariant.Outline;
    public bool Invalid { get; set; }
    public bool Disabled { get; set; }
    public bool ReadOnly { get; set; }
    public string? Id { get; set; }
    public Node? Leading { get; set; }
    public Node? Trailing { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    public Action<InputEvent>? OnInput { get; set; }
    public Action<InputEvent>? OnChange { get; set; }
    public Action<SubmitEvent>? OnSubmit { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var inputRef = Ref ?? _fallbackRef;

        var input = new UIInput
        {
            Id = Id,
            Value = Value,
            Placeholder = Placeholder,
            InputType = InputType,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Ref = inputRef,
            OnInput = OnInput,
            OnChange = OnChange,
            OnSubmit = OnSubmit,
        };
        input.MergeAttributes(Rest);
        if (input.Attributes["data-slot"] is null)
        {
            input.Attributes["data-slot"] = "arc-input-control";
        }
        if (Invalid)
        {
            input.Attributes["aria-invalid"] = "true";
        }
        input.Class = TailwindMerge.Cn(InnerInputClass, input.Class.Text);

        if (ValueChanged is { } changed)
        {
            var existing = input.OnInput;
            input.OnInput = e =>
            {
                changed(e.Value);
                existing?.Invoke(e);
            };
        }

        string wrapperClass = Variants.Of(
            Variant,
            Size,
            ArcParts.Cn(
                Invalid ? "border-danger hover:border-danger focus-within:border-danger" : null,
                Disabled ? "pointer-events-none bg-surface-muted opacity-50" : null,
                Class));

        var wrapper = new Div
        {
            Class = wrapperClass,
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
        wrapper.Attributes["data-slot"] = "arc-input";
        wrapper.Attributes["data-variant"] = Variant == FieldVariant.Ghost ? "ghost" : "outline";
        wrapper.Attributes["data-size"] = Size switch
        {
            ControlSize.Small => "sm",
            ControlSize.Large => "lg",
            _ => "md",
        };
        if (Invalid) wrapper.Attributes["data-invalid"] = "true";
        if (Disabled) wrapper.Attributes["data-disabled"] = "true";

        if (Leading is not null)
        {
            var leadingSlot = new Div { Class = "flex shrink-0 items-center text-secondary", Children = [Leading] };
            leadingSlot.Attributes["data-slot"] = "arc-input-leading";
            wrapper.Children.Add(leadingSlot);
        }

        wrapper.Children.Add(input);

        if (Trailing is not null)
        {
            var trailingSlot = new Div { Class = "flex shrink-0 items-center text-secondary", Children = [Trailing] };
            trailingSlot.Attributes["data-slot"] = "arc-input-trailing";
            wrapper.Children.Add(trailingSlot);
        }

        return wrapper;
    }
}
