# Dropdown menu

> Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.

## Identity

- Kind: `component`
- Section / category: `Components` / `Menus`
- Class: `AwA.Arc.DropdownMenu`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/dropdown-menu
- Canonical markdown: https://awaui.com/arc/components/dropdown-menu.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/dropdown-menu (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new DropdownMenu
{
    Trigger = new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Actions"],
    },
    Items =
    [
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <DropdownMenu Trigger="@actionsTrigger" Items="@actionsItems" />
    <DropdownMenu Trigger="@shareTrigger" Items="@shareItems" />
</div>

@code {
    Node actionsTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Actions"],
    };

    IReadOnlyList<ArcMenuItem> actionsItems =>
    [
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Align` | `PopperAlign` | `PopperAlign.Start` | `set` | `configuration` | Alignment along the trigger cross-axis. |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `Side` | `Side` | `Side.Bottom` | `set` | `configuration` | Preferred edge relative to the trigger before collision flipping. |
| `SideOffset` | `float` | `6f` | `set` | `configuration` | Distance in pixels between trigger and menu surface. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | `set` | `data` | Menu items and separators rendered inside the floating surface. |
| `Trigger` | `Node?` | `null` | `set` | `slot` | Anchor element that toggles the menu when clicked. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMenuItem` (record)

Data model for an item or separator inside Arc dropdown, context, and user menus.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Danger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

## Implementation notes

Action dropdown menu with Arc elevated surface, danger tinting, shortcut hints, and Escape/outside-click dismiss.

Group destructive commands beneath an ArcMenuItem.Separator() and set Danger = true so they stand apart visually.

## Accessibility and interaction

- Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Actions

Elevated Arc action menus with icons, keyboard shortcut hints, separators, disabled items, and destructive commands.

````csharp
new DropdownMenu
{
    Trigger = new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Actions"],
    },
    Items =
    [
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <DropdownMenu Trigger="@actionsTrigger" Items="@actionsItems" />
    <DropdownMenu Trigger="@shareTrigger" Items="@shareItems" />
</div>

@code {
    Node actionsTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Actions"],
    };

    IReadOnlyList<ArcMenuItem> actionsItems =>
    [
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
````

### Placement & Alignment

Configure Side and Align to anchor menus cleanly near toolbar edges.

````csharp
new DropdownMenu
{
    Side = Side.Top,
    Align = PopperAlign.End,
    SideOffset = 8f,
    Trigger = new Button { Variant = ButtonVariant.Ghost, Children = ["More"] },
    Items = [new ArcMenuItem("export", "Export JSON", Icon: ArcIcons.Download)],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<DropdownMenu Side="@Side.Top"
              Align="@PopperAlign.End"
              SideOffset="8f"
              Trigger="@moreTrigger"
              Items="@moreItems" />

@code {
    Node moreTrigger => new Button { Variant = ButtonVariant.Ghost, Children = ["More"] };
    IReadOnlyList<ArcMenuItem> moreItems =>
    [
        new ArcMenuItem("inspect", "Inspect tokens", Icon: ArcIcons.Code),
        new ArcMenuItem("export", "Export JSON", Icon: ArcIcons.Download),
    ];
}
````

## Related

- [Context menu](https://awaui.com/arc/components/context-menu.md): Right-click contextual action surface anchored cleanly to the pointer position.
- [User menu](https://awaui.com/arc/components/user-menu.md): Compact avatar trigger with presence dot, account header block and profile actions.
- [Radial menu](https://awaui.com/arc/components/radial-menu.md): Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Source and validation

- `src/AwA.Arc.Primitives/Menus/DropdownMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
