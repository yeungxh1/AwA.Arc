using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.Arc.Ribbon;

/// <summary>Display size of a command inside a <see cref="RibbonGroup"/>.</summary>
public enum RibbonItemSize
{
    /// <summary>Icon-only compact command, stacked up to three rows high in a column.</summary>
    Small = 0,

    /// <summary>Compact horizontal icon + label command, stacked up to three rows high in a column.</summary>
    Medium = 1,

    /// <summary>Full-height vertical icon over label command occupying a column of its own.</summary>
    Large = 2,
}

/// <summary>Adaptive layout variant assigned to a <see cref="RibbonGroup"/> by the progressive collapse solver.</summary>
public enum RibbonGroupVariant
{
    /// <summary>Commands render at their declared sizes (Large, Medium, or Small).</summary>
    Large = 0,

    /// <summary>Large commands step down to Medium (stopping at each item's <see cref="RibbonCommandItem.MinSize"/>).</summary>
    Medium = 1,

    /// <summary>Commands step down to Small icon-only form (stopping at each item's <see cref="RibbonCommandItem.MinSize"/>).</summary>
    Small = 2,

    /// <summary>The entire group collapses into a single dropdown trigger button whose popup reveals the full group.</summary>
    Collapsed = 3,
}

/// <summary>Position of the <see cref="QuickAccessToolBar"/> relative to the <see cref="Ribbon"/>.</summary>
public enum RibbonQuickAccessPlacement
{
    /// <summary>Rendered in a compact chrome bar above the ribbon tab strip.</summary>
    Above = 0,

    /// <summary>Rendered in a compact bar directly below the ribbon command surface.</summary>
    Below = 1,
}

/// <summary>Control kind represented by a <see cref="RibbonCommandItem"/>.</summary>
public enum RibbonCommandKind
{
    /// <summary>Standard push button (<see cref="RibbonButton"/>).</summary>
    Button = 0,

    /// <summary>Stateful toggle button (<see cref="RibbonToggleButton"/>).</summary>
    Toggle = 1,

    /// <summary>Button that opens a menu popup (<see cref="RibbonDropDownButton"/>).</summary>
    DropDown = 2,

    /// <summary>Primary action button paired with a secondary dropdown menu trigger (<see cref="RibbonSplitButton"/>).</summary>
    Split = 3,

    /// <summary>Vertical column separator (<see cref="RibbonSeparator"/>).</summary>
    Separator = 4,
}

/// <summary>A menu entry inside a <see cref="RibbonDropDownButton"/>, <see cref="RibbonSplitButton"/>, or Application menu.</summary>
public sealed record RibbonMenuItem(
    string Id = "",
    string Label = "",
    SvgDocument? Icon = null,
    string? Description = null,
    string? Shortcut = null,
    bool IsSeparator = false,
    bool IsEnabled = true,
    bool IsChecked = false,
    bool IsDanger = false,
    Action? OnClick = null)
{
    /// <summary>Creates a visual horizontal menu divider.</summary>
    public static RibbonMenuItem Separator(string? id = null)
        => new(Id: id ?? "", IsSeparator: true);
}

/// <summary>
/// Declarative descriptor for a command or separator inside a <see cref="RibbonGroup"/>.
/// Supports standard buttons, toggle buttons, dropdown buttons, split buttons, separators, and optional custom nodes.
/// </summary>
public sealed class RibbonCommandItem
{
    /// <summary>Unique identifier for this command (used for keys, Quick Access pinning, and invocation events).</summary>
    public string Id { get; set; } = "";

    /// <summary>Visible label and accessible name of the command.</summary>
    public string Label { get; set; } = "";

    /// <summary>Optional 24x24 stroked <see cref="SvgDocument"/> glyph (e.g. from <see cref="ArcIcons"/>).</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Kind of ribbon command to render (default <see cref="RibbonCommandKind.Button"/>).</summary>
    public RibbonCommandKind Kind { get; set; } = RibbonCommandKind.Button;

    /// <summary>Preferred size when the group has room (default <see cref="RibbonItemSize.Medium"/>).</summary>
    public RibbonItemSize Size { get; set; } = RibbonItemSize.Medium;

    /// <summary>Smallest size allowed when the group shrinks (default <see cref="RibbonItemSize.Small"/>).</summary>
    public RibbonItemSize MinSize { get; set; } = RibbonItemSize.Small;

    /// <summary>Optional tooltip title (falls back to <see cref="Label"/>).</summary>
    public string? Tooltip { get; set; }

    /// <summary>Optional extended description shown in tooltips.</summary>
    public string? Description { get; set; }

    /// <summary>Optional Office-style keyboard access hint (e.g. <c>"V"</c>, <c>"B"</c>).</summary>
    public string? KeyTip { get; set; }

    /// <summary>Optional keyboard shortcut label shown in tooltips (e.g. <c>"Ctrl+V"</c>).</summary>
    public string? Shortcut { get; set; }

    /// <summary>Whether the command is interactive (default <c>true</c>).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Whether the command is shown in layout and rendering (default <c>true</c>).</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Checked state for <see cref="RibbonCommandKind.Toggle"/> commands.</summary>
    public bool IsChecked
    {
        get => CheckedState.Value;
        set => CheckedState.Value = value;
    }

    // KeyTips, group buttons and quick access share one uncontrolled toggle state.
    private State<bool> CheckedState => field ??= new(false);

    internal void ChangeChecked(bool next)
    {
        if (OnCheckedChange is not null) OnCheckedChange(next);
        else IsChecked = next;
    }

    /// <summary>Whether this command may be pinned to the <see cref="QuickAccessToolBar"/> (default <c>true</c>).</summary>
    public bool CanPinToQuickAccess { get; set; } = true;

    /// <summary>Optional explicit Quick Access key (defaults to <see cref="Id"/> when null or empty).</summary>
    public string? QuickAccessKey { get; set; }

    /// <summary>Primary click callback for button, toggle, and split commands.</summary>
    public Action? OnClick { get; set; }

    /// <summary>Checked-state callback for <see cref="RibbonCommandKind.Toggle"/> commands.</summary>
    public Action<bool>? OnCheckedChange { get; set; }

    /// <summary>Dropdown menu items for <see cref="RibbonCommandKind.DropDown"/> and <see cref="RibbonCommandKind.Split"/> commands.</summary>
    public IReadOnlyList<RibbonMenuItem>? MenuItems { get; set; }

    /// <summary>Callback invoked when an entry from <see cref="MenuItems"/> is selected.</summary>
    public Action<RibbonMenuItem>? OnSelectItem { get; set; }

    /// <summary>Optional arbitrary AwAUI <see cref="Node"/> to embed in a group column instead of a built-in button.</summary>
    public Node? CustomContent { get; set; }

    /// <summary>Optional explicit width override (in logical px) used by the deterministic layout solver.</summary>
    public double? MeasuredWidth { get; set; }

    /// <summary>Effective key used when pinning this command to a <see cref="QuickAccessToolBar"/>.</summary>
    public string EffectiveQuickAccessKey => string.IsNullOrEmpty(QuickAccessKey) ? Id : QuickAccessKey;

    /// <summary>Creates a vertical <see cref="RibbonSeparator"/> descriptor.</summary>
    public static RibbonCommandItem Separator(string? id = null)
        => new()
        {
            Id = id ?? "",
            Kind = RibbonCommandKind.Separator,
            CanPinToQuickAccess = false,
        };

    /// <summary>
    /// Computes the effective display size of this command under an optional group size cap,
    /// respecting <see cref="MinSize"/> (never growing larger than <see cref="Size"/>).
    /// </summary>
    public RibbonItemSize ResolveEffectiveSize(RibbonItemSize? sizeCap)
    {
        if (sizeCap is null)
        {
            return Size;
        }

        int declared = (int)Size;
        int floor = Math.Min(declared, (int)MinSize);
        int capped = Math.Min(declared, (int)sizeCap.Value);
        return (RibbonItemSize)Math.Max(capped, floor);
    }
}
