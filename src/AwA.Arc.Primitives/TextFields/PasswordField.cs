using System;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Arc password input with reveal/hide visibility toggle.</summary>
public sealed partial class PasswordField : Component
{
    private State<bool> _revealed => field ??= new(false);

    public string? Value { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public FieldVariant Variant { get; set; } = FieldVariant.Outline;
    public bool Invalid { get; set; }
    public bool Disabled { get; set; }
    public bool ReadOnly { get; set; }
    public string? Id { get; set; }
    public Node? Leading { get; set; }
    public Ref<Element>? Ref { get; set; }
    public Action<SubmitEvent>? OnSubmit { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool revealed = _revealed.Value;

        var toggle = ArcParts.IconButton(
            revealed ? ArcIcons.EyeOff : ArcIcons.Eye,
            revealed ? "Hide password" : "Show password",
            _ => _revealed.Value = !_revealed.Peek(),
            "size-7 -mr-1",
            Disabled);
        toggle.Attributes["data-slot"] = "arc-password-toggle";
        toggle.Attributes["aria-pressed"] = revealed ? "true" : "false";

        return new Input
        {
            Id = Id,
            Value = Value,
            ValueChanged = ValueChanged,
            Placeholder = Placeholder,
            InputType = revealed ? "text" : "password",
            Size = Size,
            Variant = Variant,
            Invalid = Invalid,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Leading = Leading,
            Trailing = toggle,
            Ref = Ref,
            OnSubmit = OnSubmit,
            Class = Class,
            Rest = Rest,
        };
    }
}
