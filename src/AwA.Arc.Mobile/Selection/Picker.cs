using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Option descriptor for a mobile <see cref="Picker"/>.</summary>
public sealed record PickerOption(string Value, string Label);

/// <summary>Event data raised when a mobile <see cref="Picker"/> commits a new selection.</summary>
public sealed class PickerChangedEventArgs(string? oldValue, string? newValue, int oldIndex, int newIndex) : EventArgs
{
    public string? OldValue { get; } = oldValue;
    public string? NewValue { get; } = newValue;
    public int OldIndex { get; } = oldIndex;
    public int NewIndex { get; } = newIndex;
}

/// <summary>
/// Mobile picker row with a 44px touch trigger that opens a bottom <see cref="Sheet"/>
/// hosting a <see cref="WheelPicker"/> and Cancel / Done toolbar actions.
/// </summary>
public sealed partial class Picker : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly State<bool> _open = new(false);
    private readonly State<int> _pendingIndex = new(0);

    public IReadOnlyList<PickerOption>? Options { get; set; }
    public string? Value { get; set; }
    public string? DefaultValue { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public Action<PickerChangedEventArgs>? SelectionChanged { get; set; }
    public string? Label { get; set; }
    public string Placeholder { get; set; } = "Select…";
    public string? SheetTitle { get; set; }
    public string CancelLabel { get; set; } = "Cancel";
    public string DoneLabel { get; set; } = "Done";
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var options = Options ?? Array.Empty<PickerOption>();
        string currentValue = _value.Sync(Value, DefaultValue ?? "", ValueChanged);

        string placeholder = string.Equals(Placeholder, "Select…", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.Picker.Placeholder", "Select…")
            : Placeholder;
        string cancelLabel = string.Equals(CancelLabel, "Cancel", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.Picker.Cancel", "Cancel")
            : CancelLabel;
        string doneLabel = string.Equals(DoneLabel, "Done", StringComparison.Ordinal)
            ? ArcLocalization.Text(this, "arc.Mobile.Picker.Done", "Done")
            : DoneLabel;

        int currentIndex = -1;
        string displayText = placeholder;
        for (int i = 0; i < options.Count; i++)
        {
            if (string.Equals(options[i].Value, currentValue, StringComparison.Ordinal))
            {
                currentIndex = i;
                displayText = options[i].Label;
                break;
            }
        }

        bool isOpen = _open.Value;
        bool hasSelection = currentIndex >= 0;

        var triggerChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            triggerChildren.Add(new UIText(Label)
            {
                Class = "text-[15px] font-medium text-foreground shrink-0",
            });
        }

        triggerChildren.Add(new Div
        {
            Class = "flex min-w-0 flex-1 items-center justify-end gap-1.5",
            Children =
            [
                new UIText(displayText)
                {
                    Class = hasSelection
                        ? "text-[15px] text-secondary truncate"
                        : "text-[15px] text-muted truncate",
                },
                MobileParts.Glyph(ArcIcons.ChevronsUpDown, "size-4 shrink-0 text-muted pointer-events-none"),
            ],
        });

        var trigger = new UIButton
        {
            Disabled = Disabled,
            Class = "arc-mobile-row-press flex min-h-[44px] w-full items-center justify-between gap-3 rounded-control border border-border bg-surface px-3.5 py-2 text-left outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
            Children = triggerChildren,
            OnClick = e =>
            {
                if (Disabled)
                {
                    e.PreventDefault();
                    return;
                }
                Haptics.Trigger(HapticKind.Light);
                _pendingIndex.Value = currentIndex >= 0 ? currentIndex : 0;
                _open.Value = true;
            },
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-mobile-picker-trigger";
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-expanded"] = isOpen ? "true" : "false";
        MobileParts.TouchTarget(trigger);

        var rootChildren = new NodeList { trigger };

        if (isOpen && options.Count > 0)
        {
            string[] labels = new string[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                labels[i] = options[i].Label;
            }

            int pending = Math.Clamp(_pendingIndex.Value, 0, options.Count - 1);

            var actionBar = new Div
            {
                Class = "flex items-center justify-between gap-2 pb-2 border-b border-border-subtle",
                Children =
                [
                    new Button
                    {
                        Label = cancelLabel,
                        Variant = ButtonVariant.Plain,
                        OnClick = _ => _open.Value = false,
                    },
                    new UIText(SheetTitle ?? Label ?? "")
                    {
                        Class = "text-[15px] font-semibold text-foreground truncate",
                    },
                    new Button
                    {
                        Label = doneLabel,
                        Variant = ButtonVariant.Plain,
                        OnClick = _ =>
                        {
                            int committedIdx = Math.Clamp(_pendingIndex.Peek(), 0, options.Count - 1);
                            string nextVal = options[committedIdx].Value;
                            _open.Value = false;
                            if (!string.Equals(nextVal, currentValue, StringComparison.Ordinal))
                            {
                                Haptics.Trigger(HapticKind.Selection);
                                _value.Set(nextVal);
                                SelectionChanged?.Invoke(new PickerChangedEventArgs(
                                    hasSelection ? currentValue : null,
                                    nextVal,
                                    currentIndex,
                                    committedIdx));
                            }
                        },
                    },
                ],
            };
            actionBar.Attributes["data-slot"] = "arc-mobile-picker-toolbar";

            var wheel = new WheelPicker
            {
                Items = labels,
                SelectedIndex = pending,
                SelectedIndexChanged = idx => _pendingIndex.Value = idx,
                AriaLabel = SheetTitle ?? Label ?? "Options",
            };

            rootChildren.Add(new Sheet
            {
                Open = true,
                OpenChanged = nextOpen =>
                {
                    if (!nextOpen) _open.Value = false;
                },
                ShowGrabber = true,
                Children = [actionBar, wheel],
            });
        }

        var root = new Div { Children = rootChildren };
        root.Attributes["data-value"] = currentValue;
        root.Attributes["data-open"] = isOpen ? "true" : "false";

        return MobileParts.Style(
            root,
            "arc-mobile-picker",
            "flex w-full flex-col",
            Class,
            Rest);
    }
}
