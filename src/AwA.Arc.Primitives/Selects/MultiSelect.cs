using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc multi-select dropdown: displays selected options as removable chips inside a single-line trigger,
/// folds overflow past <see cref="MaxVisibleChips"/> into a "+N" badge, provides a quick clear button,
/// and supports optional live search filtering inside the popover menu.
/// </summary>
public sealed partial class MultiSelect : Component
{
    private const string ContentClass =
        "z-50 min-w-[max(14rem,var(--aw-popper-anchor-width,0px))] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private static readonly Cva<FieldVariant, ControlSize> TriggerVariants = new(
        "inline-flex w-full min-w-0 items-center justify-between gap-2 rounded-control text-left " +
        "transition-[border-color,background-color,box-shadow] outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-50",
        new Dictionary<FieldVariant, string>
        {
            [FieldVariant.Outline] = "border border-border bg-surface hover:border-border-strong data-[state=open]:border-border-strong",
            [FieldVariant.Ghost] = "border border-transparent bg-transparent hover:bg-surface-muted data-[state=open]:bg-surface-muted",
        },
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "min-h-[var(--arc-control-sm)] px-2.5 py-1 text-[13px]",
            [ControlSize.Medium] = "min-h-[var(--arc-control-md)] px-3 py-1.5 text-sm",
            [ControlSize.Large] = "min-h-[var(--arc-control-lg)] px-3.5 py-1.5 text-[15px]",
        });

    private InputValue<IReadOnlyList<string>?> _valuesProp;
    private ControllableState<IReadOnlyList<string>> _values => field ??= new(StringListComparer.Instance);
    private State<bool> _open => field ??= new(false);
    private State<string> _query => field ??= new("");
    private Ref<Element> _searchRef => field ??= new();
    private ArcListHighlight _highlight => field ??= new();
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Selectable options.</summary>
    public IReadOnlyList<SelectOption> Options { get; set; } = Array.Empty<SelectOption>();

    /// <summary>Controlled list of selected option values.</summary>
    public IReadOnlyList<string>? Values
    {
        get => _valuesProp.Value;
        set => _valuesProp.Assign(value, IsMounted);
    }

    /// <summary>Initial selected option values when uncontrolled.</summary>
    public IReadOnlyList<string>? DefaultValues { get; set; }

    /// <summary>Callback invoked when the selected values list changes.</summary>
    public Action<IReadOnlyList<string>>? ValuesChanged { get; set; }

    /// <summary>Placeholder shown when nothing is selected.</summary>
    public string Placeholder { get; set; } = "Select options";

    /// <summary>Maximum visible chips inside the trigger before folding into "+N" (default 2).</summary>
    public int MaxVisibleChips { get; set; } = 2;

    /// <summary>When true, displays a search input at the top of the dropdown.</summary>
    public bool IsSearchable { get; set; }

    /// <summary>Placeholder text for the search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search...";

    /// <summary>Empty-state copy shown when search matches no options.</summary>
    public string EmptyText { get; set; } = "No matches found.";

    /// <summary>Shows a clear-all button when one or more options are selected (default true).</summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>Trigger size preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Trigger visual chrome.</summary>
    public FieldVariant Variant { get; set; } = FieldVariant.Outline;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override bool CanAdoptProps(Component other) =>
        other is MultiSelect next && _valuesProp.IsSpecified == next._valuesProp.IsSpecified;

    protected override Node Build()
    {
        _buildCount++;
        var options = Options ?? Array.Empty<SelectOption>();
        var current = _values.Sync(
            _valuesProp.IsSpecified,
            Values ?? Array.Empty<string>(),
            DefaultValues ?? Array.Empty<string>(),
            ValuesChanged);

        bool open = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                _open.Value = false;
                _query.Value = "";
            }
            return null;
        }, Disabled);
        string query = _query.Value;
        var selectedSet = new HashSet<string>(current, StringComparer.Ordinal);

        UseEffect(() =>
        {
            if (open && IsSearchable)
            {
                _searchRef.Current?.Focus();
            }
            return null;
        }, open, IsSearchable);

        // Resolve selected options in selection order
        var selectedOptions = new List<SelectOption>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            for (int j = 0; j < options.Count; j++)
            {
                if (string.Equals(options[j].Value, current[i], StringComparison.Ordinal))
                {
                    selectedOptions.Add(options[j]);
                    break;
                }
            }
        }

        int maxChips = Math.Max(0, MaxVisibleChips);
        var chipsRow = new Div { Class = "flex min-w-0 flex-1 flex-wrap items-center gap-1" };
        if (selectedOptions.Count == 0)
        {
            chipsRow.Children.Add(new UIText(Placeholder) { Class = "truncate text-muted" });
        }
        else
        {
            int visibleCount = Math.Min(selectedOptions.Count, maxChips);
            for (int i = 0; i < visibleCount; i++)
            {
                var opt = selectedOptions[i];
                var chip = new Div
                {
                    Key = opt.Value,
                    Class = "inline-flex max-w-[140px] items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted py-0.5 pr-1 pl-2 text-xs font-medium text-foreground",
                    Children = [new UIText(opt.Label) { Class = "truncate" }],
                };
                chip.Attributes["data-slot"] = "arc-multi-select-chip";

                if (!Disabled)
                {
                    string valToRemove = opt.Value;
                    var rmBtn = new UIButton
                    {
                        Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-pill text-muted hover:bg-control-track hover:text-foreground cursor-pointer",
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            ToggleValue(current, valToRemove);
                        },
                        Children = [ArcParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
                    };
                    rmBtn.Attributes["type"] = "button";
                    rmBtn.Attributes["aria-label"] = "Remove " + opt.Label;
                    rmBtn.Attributes["data-slot"] = "arc-multi-select-chip-remove";
                    chip.Children.Add(rmBtn);
                }
                chipsRow.Children.Add(chip);
            }

            int overflow = selectedOptions.Count - visibleCount;
            if (overflow > 0)
            {
                var overflowChip = new Span("+" + overflow.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "inline-flex items-center rounded-pill bg-accent-subtle px-2 py-0.5 text-xs font-medium tabular-nums text-accent",
                };
                overflowChip.Attributes["data-slot"] = "arc-multi-select-overflow";
                chipsRow.Children.Add(overflowChip);
            }
        }

        var trailing = new Div { Class = "flex shrink-0 items-center gap-1" };
        if (IsClearable && selectedOptions.Count > 0 && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear selection",
                e =>
                {
                    e.StopPropagation();
                    _values.Set(Array.Empty<string>());
                },
                "size-5 rounded-pill");
            clearBtn.Attributes["data-slot"] = "arc-multi-select-clear";
            trailing.Children.Add(clearBtn);
        }
        trailing.Children.Add(ArcParts.Glyph(
            ArcIcons.ChevronDown,
            ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", open ? "rotate-180 text-foreground" : null)));

        var trigger = ArcParts.Style(
            new Div
            {
                Role = Role.ComboBox,
                TabIndex = Disabled ? -1 : 0,
                Children = [chipsRow, trailing],
                OnClick = e =>
                {
                    if (Disabled || e.DefaultPrevented) return;
                    _open.Value = !open;
                    if (!open) _query.Value = "";
                },
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) ||
                        string.Equals(e.Key, " ", StringComparison.Ordinal) ||
                        string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        _open.Value = true;
                    }
                    else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && open)
                    {
                        e.PreventDefault();
                        _open.Value = false;
                    }
                },
            },
            "arc-multi-select-trigger",
            TriggerVariants.Of(Variant, Size, Disabled ? "pointer-events-none opacity-50" : null),
            Class,
            Rest);
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-state"] = open ? "open" : "closed";

        var popupChildren = new NodeList();
        if (open)
        {
            if (IsSearchable)
            {
                var searchInput = new UIInput
                {
                    Ref = _searchRef,
                    Value = query,
                    Placeholder = SearchPlaceholder,
                    Class = "h-8 min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                    OnInput = e => _query.Value = e.Value,
                    OnKeyDown = e =>
                    {
                        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                        {
                            e.PreventDefault();
                            _open.Value = false;
                        }
                    },
                };
                searchInput.Attributes["data-slot"] = "arc-multi-select-search";
                popupChildren.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border px-3 py-1",
                    Children = [ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"), searchInput],
                });
            }

            var filtered = FilterOptions(options, query);
            var list = new Div
            {
                Ref = _highlight.ContainerRef,
                Role = Role.ListBox,
                Class = "relative isolate flex max-h-60 flex-col gap-0.5 overflow-y-auto overscroll-contain p-1.5",
                OnPointerLeave = _ => _highlight.Hide(),
            };
            list.Attributes["data-slot"] = "arc-multi-select-list";
            list.Attributes["aria-multiselectable"] = "true";

            if (filtered.Count == 0)
            {
                list.Children.Add(new UIText(EmptyText) { Class = "py-6 text-center text-sm text-muted" });
            }
            else
            {
                list.Children.Add(_highlight.BuildGlider("rounded-[12px]"));
                for (int i = 0; i < filtered.Count; i++)
                {
                    var opt = filtered[i];
                    bool isSelected = selectedSet.Contains(opt.Value);

                    var box = new Span
                    {
                        Class = ArcParts.Cn(
                            "inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border transition-colors",
                            isSelected
                                ? "border-control-on bg-control-on text-control-glyph"
                                : "border-border-strong bg-surface"),
                        Children = isSelected ? [ArcParts.Glyph(ArcIcons.Check, "size-2.5 pointer-events-none")] : [],
                    };

                    var textCol = new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col text-left",
                        Children = [new UIText(opt.Label) { Class = "truncate text-sm font-medium text-foreground" }],
                    };
                    if (!string.IsNullOrEmpty(opt.Description))
                    {
                        textCol.Children.Add(new UIText(opt.Description) { Class = "truncate text-xs text-secondary" });
                    }

                    string val = opt.Value;
                    var itemRef = new Ref<Element>();
                    var itemBtn = new UIButton
                    {
                        Key = opt.Value,
                        Ref = itemRef,
                        Role = Role.Option,
                        Disabled = !opt.IsEnabled,
                        Class = ArcParts.Cn(
                            "relative z-10 flex w-full min-h-[34px] items-center gap-2.5 rounded-[12px] px-2.5 py-1.5 text-left text-sm transition-colors outline-none select-none cursor-pointer " +
                            "disabled:pointer-events-none disabled:opacity-45",
                            isSelected ? "bg-accent-subtle/50" : null),
                        OnPointerEnter = _ =>
                        {
                            if (opt.IsEnabled) _highlight.MoveTo(itemRef.Current, isScrollable: true);
                        },
                        OnFocusIn = _ =>
                        {
                            if (opt.IsEnabled) _highlight.MoveTo(itemRef.Current, isScrollable: true);
                        },
                        OnClick = _ =>
                        {
                            if (opt.IsEnabled) ToggleValue(current, val);
                        },
                        Children = [box, textCol],
                    };
                    itemBtn.Attributes["type"] = "button";
                    itemBtn.Attributes["data-slot"] = "arc-multi-select-option";
                    itemBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                    list.Children.Add(itemBtn);
                }
            }

            popupChildren.Add(list);
        }

        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-multi-select-content" };

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                _open.Value = next;
                if (!next)
                {
                    _query.Value = "";
                    _highlight.Reset();
                }
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 4,
                            Class = ContentClass,
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                if (IsSearchable) _searchRef.Current?.Focus();
                            },
                            Children = popupChildren,
                        },
                    ],
                },
            ],
        };
    }

    private void ToggleValue(IReadOnlyList<string> current, string value)
    {
        var next = new List<string>(current.Count + 1);
        bool removed = false;
        for (int i = 0; i < current.Count; i++)
        {
            if (string.Equals(current[i], value, StringComparison.Ordinal))
            {
                removed = true;
            }
            else
            {
                next.Add(current[i]);
            }
        }
        if (!removed)
        {
            next.Add(value);
        }
        _values.Set(next);
    }

    private static List<SelectOption> FilterOptions(IReadOnlyList<SelectOption> options, string query)
    {
        string trimmed = query.Trim();
        var list = new List<SelectOption>(options.Count);
        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            if (trimmed.Length == 0 ||
                opt.Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                opt.Value.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                (opt.Description is not null && opt.Description.Contains(trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(opt);
            }
        }
        return list;
    }

    private sealed class StringListComparer : IEqualityComparer<IReadOnlyList<string>>
    {
        internal static readonly StringListComparer Instance = new();

        public bool Equals(IReadOnlyList<string>? x, IReadOnlyList<string>? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null || x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
            {
                if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public int GetHashCode(IReadOnlyList<string> obj)
        {
            var hash = new HashCode();
            for (int i = 0; i < obj.Count; i++) hash.Add(obj[i], StringComparer.Ordinal);
            return hash.ToHashCode();
        }
    }
}
