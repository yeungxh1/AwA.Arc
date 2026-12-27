using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc;

/// <summary>
/// Arc search input paired with an anchored custom popup panel that never steals keyboard focus from the search input.
/// Pressing Escape closes the open popup first without clearing <see cref="Value"/>; pressing Escape again clears the query.
/// </summary>
public sealed partial class SearchBox : Component
{
    private const string PopupSurfaceClass =
        "z-50 min-w-[max(16rem,var(--aw-popper-anchor-width,0px))] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised p-3.5 text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private ControllableState<bool> _open => field ??= new();
    private Ref<Element> _inputRef => field ??= new();
    private Ref<Element> _frameRef => field ??= new();

    /// <summary>Controlled query text. Leave null for uncontrolled mode.</summary>
    public string? Value { get; set; }

    /// <summary>Initial query text when uncontrolled.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the query text changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Callback invoked when the user presses Enter in the search input.</summary>
    public Action<string>? OnSubmit { get; set; }

    /// <summary>Controlled popup open state.</summary>
    public bool? Open { get; set; }

    /// <summary>Initial popup open state when uncontrolled.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Callback invoked when the popup opens or closes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>When true, focusing or clicking the search input opens the popup automatically.</summary>
    public bool OpenOnFocus { get; set; }

    /// <summary>When true, typing non-empty text opens the popup automatically.</summary>
    public bool OpenOnInput { get; set; }

    /// <summary>When true (default), pressing Escape closes the popup without clearing text; a second Escape clears text.</summary>
    public bool CloseOnEscape { get; set; } = true;

    /// <summary>Placeholder hint shown in the empty search input.</summary>
    public string? Placeholder { get; set; } = "Search...";

    /// <summary>Optional keyboard shortcut badge shown when empty (e.g. "⌘K").</summary>
    public string? ShortcutHint { get; set; }

    /// <summary>Field height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables input and prevents opening the popup.</summary>
    public bool Disabled { get; set; }

    /// <summary>Custom content hosted inside the anchored popup surface.</summary>
    public Node? PopupContent { get; set; }

    /// <summary>Optional classes merged onto the popup surface.</summary>
    public string? PopupClass { get; set; }

    /// <summary>Additional classes merged onto the outer field frame.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string current = _value.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        bool isOpen = !Disabled && _open.Sync(Open, DefaultOpen, OpenChanged);

        UseEffect(() =>
        {
            if (Disabled && isOpen)
            {
                _open.Set(false);
            }
            return null;
        }, Disabled, isOpen);

        Node? trailing = null;
        if (current.Length > 0 && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear search",
                e =>
                {
                    e.StopPropagation();
                    _value.Set("");
                    _inputRef.Current?.Focus();
                },
                "size-6 -mr-1 rounded-pill",
                Disabled);
            clearBtn.Attributes["data-slot"] = "arc-search-box-clear";
            trailing = clearBtn;
        }
        else if (!string.IsNullOrEmpty(ShortcutHint))
        {
            trailing = new Kbd { Text = ShortcutHint };
        }

        var input = new UIInput
        {
            Ref = _inputRef,
            Value = current,
            Placeholder = Placeholder,
            InputType = "search",
            Disabled = Disabled,
            Class = Input.InnerInputClass,
            OnFocus = _ =>
            {
                if (!Disabled && OpenOnFocus)
                {
                    _open.Set(true);
                }
            },
            OnInput = e =>
            {
                _value.Set(e.Value);
                if (!Disabled && OpenOnInput && e.Value.Length > 0)
                {
                    _open.Set(true);
                }
            },
            OnSubmit = e => OnSubmit?.Invoke(e.Value),
            OnKeyDown = e =>
            {
                if (Disabled) return;
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    if (isOpen && CloseOnEscape)
                    {
                        e.PreventDefault();
                        _open.Set(false);
                    }
                    else if (current.Length > 0)
                    {
                        e.PreventDefault();
                        _value.Set("");
                    }
                }
                else if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) && !isOpen && PopupContent is not null)
                {
                    e.PreventDefault();
                    _open.Set(true);
                }
            },
        };
        input.Attributes["data-slot"] = "arc-search-box-input";
        input.Attributes["role"] = "combobox";
        input.Attributes["aria-expanded"] = isOpen ? "true" : "false";
        input.Attributes["aria-haspopup"] = "dialog";

        var anchorAttrs = new AttributeDictionary(Rest);
        anchorAttrs["data-slot"] = "arc-search-box";
        anchorAttrs["data-state"] = isOpen ? "open" : "closed";

        var frame = new FieldFrame
        {
            Ref = _frameRef,
            Size = Size,
            Disabled = Disabled,
            FocusActive = isOpen,
            Prefix = ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"),
            Suffix = trailing,
            Class = Class,
            Rest = anchorAttrs,
            OnPointerDown = e =>
            {
                if (Disabled || e.DefaultPrevented) return;
                if (e.Target is not null && !string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                {
                    _inputRef.Current?.Focus();
                    if (OpenOnFocus)
                    {
                        _open.Set(true);
                    }
                }
            },
            Children = [input],
        };

        var contentAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-search-box-popup",
        };

        return new PopoverPrimitive.Root
        {
            Open = isOpen,
            OnOpenChange = next =>
            {
                if (!Disabled)
                {
                    _open.Set(next);
                }
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [frame] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 6,
                            Class = ArcParts.Cn(PopupSurfaceClass, PopupClass),
                            Attributes = contentAttrs,
                            OnOpenAutoFocus = e => e.PreventDefault(),
                            OnCloseAutoFocus = e => e.PreventDefault(),
                            OnFocusOutside = e =>
                            {
                                if (e.Target is not null && _frameRef.Current?.IsInclusiveAncestorOf(e.Target) == true)
                                {
                                    e.PreventDefault();
                                }
                            },
                            OnPointerDownOutside = e =>
                            {
                                if (e.Target is not null && _frameRef.Current?.IsInclusiveAncestorOf(e.Target) == true)
                                {
                                    e.PreventDefault();
                                }
                            },
                            Children = PopupContent is not null ? [PopupContent] : [],
                        },
                    ],
                },
            ],
        };
    }
}
