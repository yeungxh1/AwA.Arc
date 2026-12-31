using System;
using System.Collections.Generic;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;

namespace AwA.Arc;

/// <summary>Action dropdown menu with Arc elevated surface, recursive submenus, danger tinting, shortcut hints, and Escape/outside-click dismiss.</summary>
public sealed partial class DropdownMenu : Component
{
    public Node? Trigger { get; set; }
    public IReadOnlyList<ArcMenuItem>? Items { get; set; }
    public PopperAlign Align { get; set; } = PopperAlign.Start;
    public Side Side { get; set; } = Side.Bottom;
    public float SideOffset { get; set; } = 6f;
    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var children = new NodeList();
        if (Trigger is not null)
        {
            var triggerAttrs = ArcParts.AttributesFor("arc-dropdown-trigger", null, null, null);
            triggerAttrs["aria-haspopup"] = "menu";
            children.Add(new PopoverPrimitive.Trigger
            {
                AsChild = Trigger is ElementNode or SlottableComponent,
                Children = [Trigger],
                Attributes = triggerAttrs,
            });
        }

        children.Add(new ArcMenuSurface
        {
            Items = Items,
            Side = Side,
            Align = Align,
            SideOffset = SideOffset,
            Class = Class,
            Rest = Rest,
        });

        return new PopoverPrimitive.Root
        {
            Open = Open,
            DefaultOpen = DefaultOpen,
            OnOpenChange = OpenChanged,
            Children = children,
        };
    }
}
