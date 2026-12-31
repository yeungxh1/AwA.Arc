using System;
using System.Globalization;
using AwAUI.UI;
using UILabel = AwAUI.UI.Label;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Placement of a <see cref="Field"/> label relative to its editor.</summary>
public enum FieldLabelPlacement
{
    /// <summary>Label sits above the editor (default).</summary>
    Top,

    /// <summary>Label sits in a column to the left of the editor, with description and error below the editor.</summary>
    Left,
}

/// <summary>
/// Arc field layout around any editor: a visible (or screen-reader-only) <see cref="Label"/>,
/// the editor content, and helper <see cref="Description"/> / <see cref="ErrorMessage"/> rows.
/// A non-empty <see cref="ErrorMessage"/> automatically marks the field as invalid.
/// </summary>
public sealed partial class Field : Component
{
    private Ref<Element> _contentRef => field ??= new();

    /// <summary>Visible label (and accessible name) for the field.</summary>
    public string? Label { get; set; }

    /// <summary>Optional target input id associated with the label.</summary>
    public string? For { get; set; }

    /// <summary>Helper text rendered below the editor.</summary>
    public string? Description { get; set; }

    /// <summary>Error message rendered below the editor; non-empty implies <see cref="Invalid"/>.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Marks the field invalid even when <see cref="ErrorMessage"/> is empty.</summary>
    public bool Invalid { get; set; }

    /// <summary>When false, hides the label visually while retaining it for assistive technology.</summary>
    public bool LabelVisible { get; set; } = true;

    /// <summary>Displays a required indicator next to the label.</summary>
    public bool Required { get; set; }

    /// <summary>Where the label sits relative to the editor (Top or Left).</summary>
    public FieldLabelPlacement LabelPlacement { get; set; } = FieldLabelPlacement.Top;

    /// <summary>Optional explicit label column width in pixels when <see cref="LabelPlacement"/> is <see cref="FieldLabelPlacement.Left"/>.</summary>
    public double? LabelWidth { get; set; }

    /// <summary>Field size; Small uses compact 12px label typography.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Additional Tailwind classes merged onto the field container.</summary>
    public string? Class { get; set; }

    /// <summary>Editor control(s) hosted by the field.</summary>
    public NodeList? Children { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool hasError = !string.IsNullOrEmpty(ErrorMessage);
        bool isInvalid = Invalid || hasError;
        bool isLeft = LabelPlacement == FieldLabelPlacement.Left && LabelVisible && !string.IsNullOrEmpty(Label);

        string labelTextClass = Size switch
        {
            ControlSize.Small => "text-xs font-medium leading-4",
            ControlSize.Large => "text-[15px] font-medium leading-5",
            _ => "text-[13px] font-medium leading-5",
        };

        UILabel? labelNode = null;
        if (!string.IsNullOrEmpty(Label))
        {
            string? leftStyle = null;
            if (isLeft && LabelWidth is { } w && double.IsFinite(w) && w > 0)
            {
                leftStyle = "width: " + w.ToString("0.##", CultureInfo.InvariantCulture) + "px;";
            }

            labelNode = new UILabel
            {
                For = For,
                Class = ArcParts.Cn(
                    LabelVisible ? "inline-flex items-center gap-1 select-none cursor-pointer" : "sr-only",
                    labelTextClass,
                    isInvalid ? "text-danger" : "text-foreground",
                    isLeft ? "shrink-0 pt-2.5" : null),
                Style = leftStyle,
                OnClick = _ => FocusFirstEditor(),
                Children = [new UIText(Label)],
            };
            labelNode.Attributes["data-slot"] = "arc-field-label";

            if (Required && LabelVisible)
            {
                var asterisk = new Span("*") { Class = "text-danger" };
                asterisk.Attributes["aria-hidden"] = "true";
                labelNode.Children.Add(asterisk);
            }
        }

        var editorCol = new Div
        {
            Ref = _contentRef,
            Class = "flex min-w-0 flex-1 flex-col gap-1.5",
            Children = Children ?? new NodeList(),
        };
        editorCol.Attributes["data-slot"] = "arc-field-content";

        if (!string.IsNullOrEmpty(Description))
        {
            var desc = new UIText(Description)
            {
                Class = "text-xs leading-relaxed text-secondary",
            };
            desc.Attributes["data-slot"] = "arc-field-description";
            editorCol.Children.Add(desc);
        }

        if (hasError)
        {
            var errRow = new Div
            {
                Role = Role.Alert,
                Class = "inline-flex items-center gap-1.5 text-xs font-medium text-danger",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(ErrorMessage!),
                ],
            };
            errRow.Attributes["data-slot"] = "arc-field-error";
            editorCol.Children.Add(errRow);
        }

        var rootChildren = new NodeList();
        if (labelNode is not null)
        {
            rootChildren.Add(labelNode);
        }
        rootChildren.Add(editorCol);

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-field",
            isLeft ? "flex w-full flex-row items-start gap-4" : "flex w-full flex-col gap-1.5",
            Class,
            Rest);

        root.Attributes["data-placement"] = isLeft ? "left" : "top";
        root.Attributes["data-size"] = Size switch
        {
            ControlSize.Small => "sm",
            ControlSize.Large => "lg",
            _ => "md",
        };
        if (isInvalid) root.Attributes["data-invalid"] = "true";
        return root;
    }

    private void FocusFirstEditor()
    {
        var host = _contentRef.Current;
        if (host is null) return;
        Element? button = null;
        var editor = FindEditor(host, ref button);
        (editor ?? button)?.Focus();
    }

    private static Element? FindEditor(Element root, ref Element? button)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            var child = root.Children[i];
            if (child.GetAttribute("disabled") is null)
            {
                if (string.Equals(child.Tag, "input", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(child.Tag, "textarea", StringComparison.OrdinalIgnoreCase)) return child;
                if (string.Equals(child.Tag, "button", StringComparison.OrdinalIgnoreCase)) button ??= child;
            }
            var nested = FindEditor(child, ref button);
            if (nested is not null) return nested;
        }
        return null;
    }
}
