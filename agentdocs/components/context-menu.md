# Context menu

> Right-click contextual action surface anchored cleanly to the pointer position.

## Identity

- Kind: `component`
- Section / category: `Components` / `Menus`
- Class: `AwA.Arc.ContextMenu`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/context-menu
- Canonical markdown: https://awaui.com/arc/components/context-menu.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/context-menu (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need right-click contextual action surface anchored cleanly to the pointer position.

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
new ContextMenu
{
    Items =
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
    Children = [fileTile],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ContextMenu Items="@fileActions">
    <div class="flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4">
        <text class="text-sm font-medium text-foreground">Q3 report.pdf</text>
        <text class="text-xs text-muted">PDF · 2.4 MB — right-click</text>
    </div>
</ContextMenu>

@code {
    IReadOnlyList<ArcMenuItem> fileActions =>
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state when uncontrolled. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Optional controlled open state. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | `set` | `data` | Contextual commands and separators shown on secondary click. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback raised whenever the context menu opens or dismisses. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Interactive target region that listens for right-click / Ctrl+click. |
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

Right-click (secondary pointer button) context menu anchored at the pointer position.

Always expose critical context-menu commands through a visible button or keyboard shortcut as well for discoverability.

## Accessibility and interaction

- Always expose critical context-menu commands through a visible button or keyboard shortcut as well for discoverability.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Right-click contextual action surface anchored cleanly to the pointer position.
- Right-click (secondary pointer button) context menu anchored at the pointer position.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### File Tiles

Right-click (or Control+click on macOS) either file card to open contextual actions anchored at the pointer.

````csharp
new ContextMenu
{
    Items =
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ],
    Children = [fileTile],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ContextMenu Items="@fileActions">
    <div class="flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4">
        <text class="text-sm font-medium text-foreground">Q3 report.pdf</text>
        <text class="text-xs text-muted">PDF · 2.4 MB — right-click</text>
    </div>
</ContextMenu>

@code {
    IReadOnlyList<ArcMenuItem> fileActions =>
    [
        new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
        new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
        ArcMenuItem.Separator(),
        new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
    ];
}
````

## Related

- [Dropdown menu](https://awaui.com/arc/components/dropdown-menu.md): Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
- [User menu](https://awaui.com/arc/components/user-menu.md): Compact avatar trigger with presence dot, account header block and profile actions.
- [Radial menu](https://awaui.com/arc/components/radial-menu.md): Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Source and validation

- `src/AwA.Arc.Primitives/Menus/ContextMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
