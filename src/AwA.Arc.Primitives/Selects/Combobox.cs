using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Searchable dropdown selector backed by <see cref="PopoverPrimitive"/> with live filtering.</summary>
public sealed partial class Combobox : Component
{
    private const string ContentClass =
        "z-50 min-w-[max(14rem,var(--aw-popper-anchor-width,0px))] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private static readonly Cva<ControlSize> TriggerSizes = new(
        "inline-flex w-full min-w-0 items-center justify-between gap-2 rounded-control border border-border bg-surface text-left " +
        "transition-[border-color,background-color,box-shadow] outline-none select-none cursor-pointer " +
        "hover:border-border-strong hover:bg-surface-muted focus-visible:border-border-strong focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:pointer-events-none disabled:opacity-50",
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "h-[var(--arc-control-sm)] px-3 text-[13px]",
            [ControlSize.Medium] = "h-[var(--arc-control-md)] px-3.5 text-sm",
            [ControlSize.Large] = "h-[var(--arc-control-lg)] px-4 text-[15px]",
        });

    private InputValue<string?> _valueProp;
    private ControllableState<string?> _value => field ??= new(StringComparer.Ordinal);
    private State<bool> _open => field ??= new(false);
    private State<string> _query => field ??= new("");
    private Ref<Element> _searchRef => field ??= new();
    private ArcListHighlight _highlight => field ??= new();
    private List<Ref<Element>> _itemRefs => field ??= new();
    private int _activeIndex;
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
    public string? Placeholder { get; set; } = "Select...";
    public string? SearchPlaceholder { get; set; } = "Search...";
    public string? EmptyText { get; set; } = "No results found.";
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string? Class { get; set; }

    private void OnValueChanged(string? next)
    {
        if (next is not null) ValueChanged?.Invoke(next);
    }

    protected override bool CanAdoptProps(Component other) =>
        other is Combobox next && _valueProp.IsSpecified == next._valueProp.IsSpecified;

    protected override Node Build()
    {
        _buildCount++;
        var options = Options ?? Array.Empty<SelectOption>();
        string? current = _value.Sync(_valueProp.IsSpecified, Value, DefaultValue, OnValueChanged);
        bool open = !Disabled && _open.Value;
        string query = _query.Value;

        SelectOption? selected = FindSelected(options, current);
        List<SelectOption> filtered = open ? FilterOptions(options, query) : new List<SelectOption>(0);
        int activeIndex = filtered.Count == 0 ? -1 : Math.Clamp(_activeIndex, 0, filtered.Count - 1);
        _activeIndex = activeIndex;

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
                _searchRef.Current?.Focus();
                Root?.RequestAfterLayout(SyncHighlightOnOpen);
            }
            else
            {
                _highlight.Reset();
            }
            return null;
        }, open, query, filtered.Count);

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

        var trigger = new UIButton
        {
            Disabled = Disabled,
            Role = Role.ComboBox,
            Class = TriggerSizes.Of(Size, Class),
            Children =
            [
                valueRow,
                ArcParts.Glyph(ArcIcons.ChevronsUpDown, "size-4 shrink-0 text-muted pointer-events-none"),
            ],
            OnKeyDown = e =>
            {
                if (Disabled) return;
                if (!open && (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ||
                              string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)))
                {
                    e.PreventDefault();
                    OpenPopup();
                }
            },
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-combobox-trigger";
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";

        var popupChildren = new NodeList();
        _renderedItemCount = open ? filtered.Count : 0;
        if (open)
        {
            var searchInput = new UIInput
            {
                Ref = _searchRef,
                Value = query,
                Placeholder = SearchPlaceholder,
                Class = "h-9 min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                OnInput = e =>
                {
                    _activeIndex = 0;
                    _query.Value = e.Value;
                },
                OnKeyDown = e => HandleSearchKeyDown(e, filtered),
            };
            searchInput.Attributes["data-slot"] = "arc-combobox-search";

            var searchRow = new Div
            {
                Class = "flex items-center gap-2 border-b border-border px-3 py-1",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"),
                    searchInput,
                ],
            };
            if (query.Length > 0)
            {
                searchRow.Children.Add(ArcParts.IconButton(
                    ArcIcons.X,
                    "Clear filter",
                    _ =>
                    {
                        _activeIndex = 0;
                        _query.Value = "";
                        _searchRef.Current?.Focus();
                    },
                    "size-6 rounded-pill"));
            }

            var list = new Div
            {
                Ref = _highlight.ContainerRef,
                Role = Role.ListBox,
                Class = "relative isolate flex max-h-60 flex-col gap-0.5 overflow-y-auto overscroll-contain p-1.5",
            };
            list.Attributes["data-slot"] = "arc-combobox-list";

            if (filtered.Count == 0)
            {
                var empty = new UIText(EmptyText ?? "No results found.")
                {
                    Class = "py-6 text-center text-sm text-muted",
                };
                empty.Attributes["data-slot"] = "arc-combobox-empty";
                list.Children.Add(empty);
            }
            else
            {
                for (int i = 0; i < _itemRefs.Count; i++)
                {
                    _itemRefs[i].Current?.SetAttributeOverride("data-highlighted", null);
                }
                while (_itemRefs.Count < filtered.Count)
                {
                    _itemRefs.Add(new Ref<Element>());
                }

                list.Children.Add(_highlight.BuildGlider("rounded-[12px]"));

                for (int i = 0; i < filtered.Count; i++)
                {
                    int index = i;
                    var option = filtered[i];
                    bool isSelected = string.Equals(option.Value, current, StringComparison.Ordinal);
                    bool isHighlighted = index == activeIndex && option.IsEnabled;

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
                        Class = ArcParts.Cn(
                            "relative z-10 flex w-full items-center justify-start gap-2.5 rounded-[12px] px-2.5 py-2 text-left text-sm transition-colors outline-none select-none cursor-pointer " +
                            "disabled:pointer-events-none disabled:opacity-40",
                            isSelected ? "bg-accent-subtle/60" : null),
                        OnPointerEnter = _ =>
                        {
                            if (option.IsEnabled) SetActiveIndex(index);
                        },
                        OnClick = _ => SelectItem(option),
                    };
                    itemBtn.Attributes["type"] = "button";
                    itemBtn.Attributes["data-slot"] = "arc-combobox-item";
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

            popupChildren.Add(searchRow);
            popupChildren.Add(list);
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
                    OpenPopup();
                }
                else
                {
                    ClosePopup();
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
                            SideOffset = 6,
                            Align = PopperAlign.Start,
                            Class = ContentClass,
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e =>
                            {
                                e.PreventDefault();
                                _searchRef.Current?.Focus();
                            },
                            Children = popupChildren,
                        },
                    ],
                },
            ],
        };
    }

    private void OpenPopup()
    {
        _query.Value = "";
        _activeIndex = 0;
        _open.Value = true;
    }

    private void ClosePopup()
    {
        _open.Value = false;
        _query.Value = "";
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
        else
        {
            _highlight.Hide();
        }
    }

    private void SelectItem(SelectOption option)
    {
        if (!option.IsEnabled) return;
        _value.Set(option.Value);
        ClosePopup();
    }

    private void HandleSearchKeyDown(KeyEvent e, List<SelectOption> filtered)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (filtered.Count > 0)
                {
                    SetActiveIndex(StepEnabled(filtered, _activeIndex, 1));
                }
                break;
            case "ArrowUp":
                e.PreventDefault();
                if (filtered.Count > 0)
                {
                    SetActiveIndex(StepEnabled(filtered, _activeIndex, -1));
                }
                break;
            case "Enter":
                e.PreventDefault();
                if (filtered.Count > 0)
                {
                    int idx = Math.Clamp(_activeIndex, 0, filtered.Count - 1);
                    if (filtered[idx].IsEnabled)
                    {
                        SelectItem(filtered[idx]);
                    }
                }
                break;
            case "Escape":
                e.PreventDefault();
                ClosePopup();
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

    private static List<SelectOption> FilterOptions(IReadOnlyList<SelectOption> options, string query)
    {
        string trimmed = query.Trim();
        var result = new List<SelectOption>(options.Count);
        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            if (trimmed.Length == 0 ||
                opt.Label.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                opt.Value.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                (opt.Description is not null && opt.Description.Contains(trimmed, StringComparison.OrdinalIgnoreCase)))
            {
                result.Add(opt);
            }
        }
        return result;
    }

    private static int StepEnabled(List<SelectOption> options, int current, int delta)
    {
        int count = options.Count;
        if (count == 0) return 0;
        int start = Math.Clamp(current, 0, count - 1);
        for (int step = 1; step <= count; step++)
        {
            int next = (start + delta * step) % count;
            if (next < 0) next += count;
            if (options[next].IsEnabled) return next;
        }
        return start;
    }
}
