using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>How a parent option in <see cref="Cascader"/> expands its children column.</summary>
public enum CascaderExpandTrigger
{
    Click,
    Hover,
}

/// <summary>Hierarchical option node for <see cref="Cascader"/>.</summary>
public sealed record CascaderOption(
    string Value,
    string Label,
    bool IsEnabled = true,
    IReadOnlyList<CascaderOption>? Children = null);

/// <summary>
/// Arc cascader: multi-column level-by-level hierarchical picker (e.g. Region / Country / City).
/// Clicking (or hovering) a parent opens its children in the next column to the right; supports <see cref="LeafOnly"/>,
/// <see cref="ShowFullPath"/>, <see cref="IsClearable"/>, and keyboard navigation.
/// </summary>
public sealed partial class Cascader : Component
{
    private const string ContentClass =
        "z-50 overflow-hidden rounded-[20px] border border-border bg-surface-raised p-1.5 text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private State<bool> _open => field ??= new(false);
    private State<IReadOnlyList<string>> _activeTrail => field ??= new(Array.Empty<string>());
    private List<ArcListHighlight> _columnHighlights => field ??= new(4);
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Root options (first column).</summary>
    public IReadOnlyList<CascaderOption> Options { get; set; } = Array.Empty<CascaderOption>();

    /// <summary>Controlled selected node value.</summary>
    public string? Value { get; set; }

    /// <summary>Initial selected value when uncontrolled.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the selected value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Callback invoked with the full selected path from root to selected node.</summary>
    public Action<IReadOnlyList<CascaderOption>>? SelectedPathChanged { get; set; }

    /// <summary>When true (default), only leaf nodes commit a selection; parent nodes expand their children column.</summary>
    public bool LeafOnly { get; set; } = true;

    /// <summary>Whether parents expand on Click or Hover.</summary>
    public CascaderExpandTrigger ExpandTrigger { get; set; } = CascaderExpandTrigger.Click;

    /// <summary>Displays the full path in the trigger (default true), or only the selected node label.</summary>
    public bool ShowFullPath { get; set; } = true;

    /// <summary>Separator between labels when <see cref="ShowFullPath"/> is true.</summary>
    public string PathSeparator { get; set; } = " / ";

    /// <summary>Shows a clear button while a selection exists (default true).</summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>Placeholder displayed when nothing is selected.</summary>
    public string Placeholder { get; set; } = "Select an option";

    /// <summary>Trigger size preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var roots = Options ?? Array.Empty<CascaderOption>();
        string current = _value.Sync(Value is not null, Value ?? "", DefaultValue, next =>
        {
            ValueChanged?.Invoke(next);
            SelectedPathChanged?.Invoke(FindPath(roots, next));
        });

        bool open = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                _open.Value = false;
            }
            return null;
        }, Disabled);
        var selectedPath = FindPath(roots, current);
        string displayText;
        if (selectedPath.Count == 0)
        {
            displayText = Placeholder;
        }
        else if (ShowFullPath)
        {
            string[] labels = new string[selectedPath.Count];
            for (int i = 0; i < selectedPath.Count; i++) labels[i] = selectedPath[i].Label;
            displayText = string.Join(PathSeparator, labels);
        }
        else
        {
            displayText = selectedPath[selectedPath.Count - 1].Label;
        }

        var trailing = new Div { Class = "flex shrink-0 items-center gap-1" };
        if (IsClearable && selectedPath.Count > 0 && !Disabled)
        {
            var clearBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Clear selection",
                e =>
                {
                    e.StopPropagation();
                    _value.Set("");
                    _activeTrail.Value = Array.Empty<string>();
                },
                "size-5 rounded-pill");
            clearBtn.Attributes["data-slot"] = "arc-cascader-clear";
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
                Children =
                [
                    new UIText(displayText)
                    {
                        Class = ArcParts.Cn("min-w-0 flex-1 truncate", selectedPath.Count > 0 ? "text-foreground" : "text-muted"),
                    },
                    trailing,
                ],
                OnClick = e =>
                {
                    if (Disabled || e.DefaultPrevented) return;
                    if (!open) OpenMenu(selectedPath);
                    else _open.Value = false;
                },
                OnKeyDown = e =>
                {
                    if (Disabled) return;
                    if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ||
                        string.Equals(e.Key, "Enter", StringComparison.Ordinal) ||
                        string.Equals(e.Key, " ", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        if (!open) OpenMenu(selectedPath);
                    }
                    else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && open)
                    {
                        e.PreventDefault();
                        _open.Value = false;
                    }
                },
            },
            "arc-cascader-trigger",
            ArcParts.Cn(
                "inline-flex w-full min-w-[200px] items-center justify-between gap-2 rounded-control border border-border bg-surface text-left transition-colors hover:border-border-strong outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                ArcParts.SizeInputHeightClass(Size),
                Disabled ? "pointer-events-none opacity-50" : null),
            Class,
            Rest);
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        trigger.Attributes["data-state"] = open ? "open" : "closed";

        var columnsRow = new Div { Class = "flex flex-row divide-x divide-border-subtle" };
        columnsRow.Attributes["data-slot"] = "arc-cascader-columns";

        if (open)
        {
            var trail = _activeTrail.Value;
            IReadOnlyList<CascaderOption>? levelOptions = roots;
            int level = 0;

            while (levelOptions is { Count: > 0 })
            {
                string? activeAtLevel = level < trail.Count ? trail[level] : null;
                CascaderOption? nextParent = null;

                while (_columnHighlights.Count <= level)
                {
                    _columnHighlights.Add(new ArcListHighlight());
                }
                var colHighlight = _columnHighlights[level];

                var col = new Div
                {
                    Key = "col-" + level.ToString(CultureInfo.InvariantCulture),
                    Ref = colHighlight.ContainerRef,
                    Class = "relative isolate flex max-h-[280px] min-w-[168px] flex-col gap-0.5 overflow-y-auto overscroll-contain p-1",
                    OnPointerLeave = _ => colHighlight.Hide(),
                };
                col.Attributes["data-slot"] = "arc-cascader-column";
                col.Attributes["data-level"] = level.ToString(CultureInfo.InvariantCulture);
                col.Children.Add(colHighlight.BuildGlider("rounded-[10px]"));

                int capturedLevel = level;
                for (int i = 0; i < levelOptions.Count; i++)
                {
                    var opt = levelOptions[i];
                    bool hasChildren = opt.Children is { Count: > 0 };
                    bool isTrailActive = string.Equals(opt.Value, activeAtLevel, StringComparison.Ordinal);
                    bool isSelected = string.Equals(opt.Value, current, StringComparison.Ordinal);

                    if (isTrailActive && hasChildren)
                    {
                        nextParent = opt;
                    }

                    var capturedOpt = opt;
                    var itemRef = new Ref<Element>();
                    var itemBtn = new UIButton
                    {
                        Key = opt.Value,
                        Ref = itemRef,
                        Role = Role.Option,
                        Disabled = !opt.IsEnabled,
                        Class = ArcParts.Cn(
                            "relative z-10 flex w-full min-h-[34px] items-center justify-between gap-2 rounded-[10px] px-2.5 py-1.5 text-left text-sm transition-colors outline-none select-none cursor-pointer " +
                            "disabled:pointer-events-none disabled:opacity-45",
                            isSelected
                                ? "bg-accent-subtle font-medium text-accent"
                                : isTrailActive
                                    ? "bg-surface-muted font-medium text-foreground"
                                    : "text-foreground"),
                        OnPointerEnter = _ =>
                        {
                            if (capturedOpt.IsEnabled)
                            {
                                colHighlight.MoveTo(itemRef.Current, isScrollable: true);
                                if (ExpandTrigger == CascaderExpandTrigger.Hover && hasChildren)
                                {
                                    UpdateTrail(capturedLevel, capturedOpt.Value);
                                }
                            }
                        },
                        OnFocusIn = _ =>
                        {
                            if (capturedOpt.IsEnabled) colHighlight.MoveTo(itemRef.Current, isScrollable: true);
                        },
                        OnClick = _ =>
                        {
                            if (!capturedOpt.IsEnabled) return;
                            UpdateTrail(capturedLevel, capturedOpt.Value);
                            if (!hasChildren)
                            {
                                _value.Set(capturedOpt.Value);
                                _open.Value = false;
                            }
                            else if (!LeafOnly)
                            {
                                _value.Set(capturedOpt.Value);
                            }
                        },
                        Children =
                        [
                            new UIText(opt.Label) { Class = "min-w-0 flex-1 truncate" },
                            hasChildren
                                ? ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 shrink-0 text-muted pointer-events-none")
                                : isSelected
                                    ? ArcParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent pointer-events-none")
                                    : new Div { Class = "size-3.5 shrink-0" },
                        ],
                    };
                    itemBtn.Attributes["type"] = "button";
                    itemBtn.Attributes["data-slot"] = "arc-cascader-option";
                    itemBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
                    col.Children.Add(itemBtn);
                }

                columnsRow.Children.Add(col);
                levelOptions = nextParent?.Children;
                level++;
            }
        }

        var contentAttrs = new AttributeDictionary { ["data-slot"] = "arc-cascader-content" };

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (Disabled) return;
                if (next) OpenMenu(selectedPath);
                else
                {
                    _open.Value = false;
                    for (int h = 0; h < _columnHighlights.Count; h++) _columnHighlights[h].Reset();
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
                            Children = [columnsRow],
                        },
                    ],
                },
            ],
        };
    }

    private void OpenMenu(List<CascaderOption> selectedPath)
    {
        if (selectedPath.Count > 0)
        {
            string[] trail = new string[selectedPath.Count];
            for (int i = 0; i < selectedPath.Count; i++) trail[i] = selectedPath[i].Value;
            _activeTrail.Value = trail;
        }
        else
        {
            _activeTrail.Value = Array.Empty<string>();
        }
        _open.Value = true;
    }

    private void UpdateTrail(int level, string value)
    {
        var prev = _activeTrail.Peek();
        var next = new string[level + 1];
        for (int i = 0; i < level && i < prev.Count; i++)
        {
            next[i] = prev[i];
        }
        next[level] = value;
        _activeTrail.Value = next;
    }

    internal static List<CascaderOption> FindPath(IReadOnlyList<CascaderOption> roots, string value)
    {
        var path = new List<CascaderOption>();
        if (string.IsNullOrEmpty(value)) return path;

        bool Search(IReadOnlyList<CascaderOption> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var opt = list[i];
                path.Add(opt);
                if (string.Equals(opt.Value, value, StringComparison.Ordinal))
                {
                    return true;
                }
                if (opt.Children is { Count: > 0 } && Search(opt.Children))
                {
                    return true;
                }
                path.RemoveAt(path.Count - 1);
            }
            return false;
        }

        Search(roots);
        return path;
    }
}
