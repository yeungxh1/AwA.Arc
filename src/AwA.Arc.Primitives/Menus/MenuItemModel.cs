using System;
using System.Collections.Generic;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>Data model for an item, submenu parent, or separator inside Arc dropdown, context, and user menus.</summary>
public sealed record ArcMenuItem(
    string? Id = null,
    string Label = "",
    string? Shortcut = null,
    SvgDocument? Icon = null,
    bool Danger = false,
    bool IsSeparator = false,
    bool IsEnabled = true,
    Action? OnClick = null,
    IReadOnlyList<ArcMenuItem>? Children = null)
{
    /// <summary>Returns <c>true</c> when this non-separator item declares one or more nested submenu items.</summary>
    public bool HasChildren => !IsSeparator && Children is { Count: > 0 };

    /// <summary>Creates a visual menu divider item.</summary>
    public static ArcMenuItem Separator(string? id = null) => new(Id: id, IsSeparator: true);

    /// <summary>Creates a submenu parent item containing nested child items.</summary>
    public static ArcMenuItem Submenu(
        string label,
        IReadOnlyList<ArcMenuItem> children,
        string? id = null,
        SvgDocument? icon = null,
        bool isEnabled = true,
        bool danger = false)
        => new(Id: id, Label: label, Icon: icon, Danger: danger, IsEnabled: isEnabled, Children: children);
}
