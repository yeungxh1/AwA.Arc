using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>An option item displayed inside <see cref="Select"/> and <see cref="Combobox"/>.</summary>
public sealed record SelectOption(
    string Value,
    string Label,
    string? Description = null,
    SvgDocument? Icon = null,
    bool IsEnabled = true);

/// <summary>Arc dropdown select control backed by <see cref="PopoverPrimitive"/> with keyboard and click selection.</summary>
public sealed partial class Select : Component
{
    private const string ContentClass =
        "z-50 min-w-[max(12rem,var(--aw-popper-anchor-width,0px))] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised p-[5px] text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private static readonly Cva<FieldVariant, ControlSize> TriggerVariants = new(
        "inline-flex w-full min-w-0 items-center justify-between gap-2 rounded-control text-left " +
        "transition-[border-color,background-color,box-shadow] outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background disabled:pointer-events-none disabled:opacity-50",
        new Dictionary<FieldVariant, string>
        {
            [FieldVariant.Outline] = "border border-border bg-surface hover:border-border-strong hover:bg-surface-muted data-[state=open]:border-border-strong data-[state=open]:bg-surface-muted",
            [FieldVariant.Ghost] = "border border-transparent bg-transparent hover:bg-surface-muted data-[state=open]:bg-surface-muted",
        },
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "h-[var(--arc-control-sm)] px-3 text-[13px]",
            [ControlSize.Medium] = "h-[var(--arc-control-md)] px-3 text-sm",
            [ControlSize.Large] = "h-[var(--arc-control-lg)] px-4 text-[15px]",
        });

    private InputValue<string?> _valueProp;
    private ControllableState<string?> _value => field ??= new(StringComparer.Ordinal);
    private State<bool> _open => field ??= new(false);
    private ArcListHighlight _highlight => field ??= new();
    private List<Ref<Element>> _itemRefs => field ??= new();
    private int _activeIndex = -1;
    private int _renderedItemCount;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public IReadOnlyList<SelectOption> Options { get; set; } = Array.Empty<SelectOption>();
    /// <summary>Selected key. Supply null for no selection, or omit to use local state.</summary>
    public string? Value
    {
        get => _valueProp.Value;
        set => _valueProp.Assign(value, IsMounted);
    }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; } = "Select an option...";
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public FieldVariant Variant { get; set; } = FieldVariant.Outline;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private void OnValueChanged(string? next)
    {
        if (next is not null) ValueChanged?.Invoke(next);
    }

    protected override bool CanAdoptProps(Component other) =>
        other is Select next && _valueProp.IsSpecified == next._valueProp.IsSpecified;

    protected override Node Build()
    {
        _buildCount++;
        var options = Options ?? Array.Empty<SelectOption>();
        string? current = _value.Sync(_valueProp.IsSpecified, Value, DefaultValue, OnValueChanged);
        bool open = !Disabled && _open.Value;
        int activeIndex = _activeIndex;

        SelectOption? selected = FindSelected(options, current);

        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                _open.Value = false;
            }
            return null;
        }, Disabled);

        UseEffect(() =>
        {
            if (open)
            {
                Root?.RequestAfterLayout(SyncHighlightOnOpen);
            }
            else
            {
                _highlight.Reset();
            }
            return null;
        }, open, options.Count);

        var valueRow = new Div { Class = "flex min-w-0 flex-1 items-center gap-2 text-left" };
        if (selected is not null)
        {
            if (selected.Icon is not null)
            {
                valueRow.Children.Add(ArcParts.Glyph(selected.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
            }
            valueRow.Children.Add(new UIText(selected.Label) { Class = "truncate text-foreground" });
        }
        else
        {
            valueRow.Children.Add(new UIText(Placeholder ?? "") { Class = "truncate text-muted" });
        }

        var chevron = ArcParts.Glyph(
            ArcIcons.ChevronDown,
            ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", open ? "rotate-180 text-foreground" : null));

        var trigger = ArcParts.Style(
            new UIButton
            {
                Disabled = Disabled,
                Role = Role.ComboBox,
                Children = [valueRow, chevron],
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    if (!open && (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ||
                                  string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)))
                    {
                        e.PreventDefault();
                        OpenDropdown(options, current);
                    }
                },
            },
            "arc-select-trigger",
            TriggerVariants.Of(Variant, Size),
            Class,
            Rest);
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-state"] = open ? "open" : "closed";

        var list = new Div
        {
            Ref = _highlight.ContainerRef,
            Role = Role.ListBox,
            TabIndex = -1,
            Class = "relative isolate flex max-h-64 flex-col gap-0.5 overflow-y-auto overscroll-contain outline-none",
            OnKeyDown = e => HandleListKeyDown(e, options),
        };
        list.Attributes["data-slot"] = "arc-select-list";

        // Only construct option buttons & closures while the dropdown is open (zero wasted subtree when closed)
        _renderedItemCount = open ? options.Count : 0;
        if (open)
        {
            for (int i = 0; i < _itemRefs.Count; i++)
            {
                _itemRefs[i].Current?.SetAttributeOverride("data-highlighted", null);
            }
            while (_itemRefs.Count < options.Count)
            {
                _itemRefs.Add(new Ref<Element>());
            }

            list.Children.Add(_highlight.BuildGlider("rounded-[14px]"));

            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                var option = options[i];
                bool isSelected = string.Equals(option.Value, current, StringComparison.Ordinal);
                bool isHighlighted = index == activeIndex;

                var textCol = new Div { Class = "flex min-w-0 flex-1 flex-col text-left" };
                textCol.Children.Add(new UIText(option.Label) { Class = "truncate text-sm font-medium text-foreground" });
                if (!string.IsNullOrEmpty(option.Description))
                {
                    textCol.Children.Add(new UIText(option.Description) { Class = "truncate text-xs text-secondary" });
                }

                var itemBtn = new UIButton
                {
                    Ref = _itemRefs[i],
                    Role = Role.Option,
                    Disabled = !option.IsEnabled,
                    Class = "relative z-10 flex w-full min-h-[36px] items-center justify-start gap-2.5 rounded-[14px] px-[11px] py-1.5 text-left text-sm transition-colors outline-none select-none cursor-pointer " +
                            "disabled:pointer-events-none disabled:opacity-45",
                    OnPointerEnter = _ =>
                    {
                        if (option.IsEnabled) SetActiveIndex(index);
                    },
                    OnClick = _ => SelectItem(option),
                };
                itemBtn.Attributes["type"] = "button";
                itemBtn.Attributes["data-slot"] = "arc-select-item";
                itemBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                itemBtn.Attributes["data-highlighted"] = isHighlighted ? "true" : "false";

                if (option.Icon is not null)
                {
                    itemBtn.Children.Add(ArcParts.Glyph(option.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
                }
                itemBtn.Children.Add(textCol);
                if (isSelected)
                {
                    itemBtn.Children.Add(ArcParts.Glyph(ArcIcons.Check, "size-4 shrink-0 text-foreground pointer-events-none"));
                }

                list.Children.Add(itemBtn);
            }
        }

        var contentAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-select-content",
        };

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                if (next)
                {
                    OpenDropdown(options, current);
                }
                else
                {
                    _open.Value = false;
                }
            },
            Children =
            [
                new PopoverPrimitive.Trigger { AsChild = true, Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            SideOffset = 4,
                            Align = PopperAlign.Start,
                            Class = ContentClass,
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                _highlight.ContainerRef.Current?.Focus();
                            },
                            Children = [list],
                        },
                    ],
                },
            ],
        };
    }

    private void OpenDropdown(IReadOnlyList<SelectOption> options, string? current)
    {
        int selectedIndex = -1;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].IsEnabled && string.Equals(options[i].Value, current, StringComparison.Ordinal))
            {
                selectedIndex = i;
                break;
            }
        }
        if (selectedIndex < 0)
        {
            selectedIndex = FindFirstEnabled(options);
        }
        _activeIndex = selectedIndex;
        _open.Value = true;
    }

    private void SetActiveIndex(int nextIndex)
    {
        if (nextIndex != _activeIndex)
        {
            if ((uint)_activeIndex < (uint)_renderedItemCount)
            {
                _itemRefs[_activeIndex].Current?.SetAttributeOverride("data-highlighted", "false");
            }
            _activeIndex = nextIndex;
            if ((uint)_activeIndex < (uint)_renderedItemCount)
            {
                _itemRefs[_activeIndex].Current?.SetAttributeOverride("data-highlighted", "true");
            }
        }

        if ((uint)_activeIndex < (uint)_renderedItemCount)
        {
            _highlight.MoveTo(_itemRefs[_activeIndex].Current, isScrollable: true);
        }
        else
        {
            _highlight.Hide();
        }
    }

    private void SyncHighlightOnOpen()
    {
        SyncHighlightToActive(allowGlide: false);
        // PopoverPrimitive.Content measures the trigger and writes --aw-popper-anchor-width in its own
        // RequestAfterLayout pass; re-sync once that layout settles so width matches the widened list.
        Root?.RequestAfterLayout(SyncHighlightAfterPopper);
    }

    private void SyncHighlightAfterPopper() => SyncHighlightToActive(allowGlide: false);

    private void SyncHighlightToActive(bool allowGlide = false)
    {
        if (!IsMounted || !_open.Peek()) return;
        if ((uint)_activeIndex < (uint)_renderedItemCount)
        {
            _highlight.MoveTo(_itemRefs[_activeIndex].Current, isScrollable: true, allowGlide: allowGlide);
        }
    }

    private void SelectItem(SelectOption option)
    {
        if (!option.IsEnabled) return;
        _value.Set(option.Value);
        _open.Value = false;
    }

    private void HandleListKeyDown(KeyEvent e, IReadOnlyList<SelectOption> options)
    {
        if (options.Count == 0) return;

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                SetActiveIndex(StepEnabled(options, _activeIndex, 1));
                break;
            case "ArrowUp":
                e.PreventDefault();
                SetActiveIndex(StepEnabled(options, _activeIndex, -1));
                break;
            case "Home":
                e.PreventDefault();
                SetActiveIndex(FindFirstEnabled(options));
                break;
            case "End":
                e.PreventDefault();
                SetActiveIndex(FindLastEnabled(options));
                break;
            case "Enter":
            case " ":
                e.PreventDefault();
                int idx = _activeIndex;
                if ((uint)idx < (uint)options.Count && options[idx].IsEnabled)
                {
                    SelectItem(options[idx]);
                }
                break;
            case "Escape":
                e.PreventDefault();
                _open.Value = false;
                break;
        }
    }

    private static SelectOption? FindSelected(IReadOnlyList<SelectOption> options, string? value)
    {
        for (int i = 0; i < options.Count; i++)
        {
            if (string.Equals(options[i].Value, value, StringComparison.Ordinal))
            {
                return options[i];
            }
        }
        return null;
    }

    private static int FindFirstEnabled(IReadOnlyList<SelectOption> options)
    {
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i].IsEnabled) return i;
        }
        return -1;
    }

    private static int FindLastEnabled(IReadOnlyList<SelectOption> options)
    {
        for (int i = options.Count - 1; i >= 0; i--)
        {
            if (options[i].IsEnabled) return i;
        }
        return -1;
    }

    private static int StepEnabled(IReadOnlyList<SelectOption> options, int current, int delta)
    {
        int count = options.Count;
        if (count == 0) return -1;
        int start = current < 0 ? (delta > 0 ? -1 : count) : current;
        for (int step = 1; step <= count; step++)
        {
            int next = (start + delta * step) % count;
            if (next < 0) next += count;
            if (options[next].IsEnabled) return next;
        }
        return current;
    }
}
