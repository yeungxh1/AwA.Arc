# Radial menu

> Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Menus`
- Class: `AwA.Arc.RadialMenu`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/radial-menu
- Canonical markdown: https://awaui.com/arc/components/radial-menu.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/radial-menu (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need circular pie command menu with self-drawn sector plate and keyboard navigation.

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
new RadialMenu
{
    Label = "Canvas tools",
    CenterLabel = "Tools",
    Items =
    [
        new("select", "Select", ArcIcons.Move),
        new("pen", "Pen", ArcIcons.Pencil),
        new("text", "Text", ArcIcons.Type),
        new("shape", "Shape", ArcIcons.Square),
        new("image", "Image", ArcIcons.Image),
        new("comment", "Comment", ArcIcons.MessageSquare),
        new("duplicate", "Duplicate", ArcIcons.Copy),
        new("delete", "Delete", ArcIcons.Trash2, Danger: true),
    ],
    OnItemSelected = item => status = $"Tool: {item.Label}",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CenterLabel` | `string` | `"Menu"` | `set` | `configuration` | Fallback text shown in the centre while no item is highlighted. |
| `CenterLabelPadding` | `double` | `10` | `set` | `configuration` | Distance between the centre label and the edge of the centre dead zone (default 10 px). |
| `CloseOnSelect` | `bool` | `false` | `set` | `configuration` | Automatically closes the ring after choosing a slice. |
| `DefaultOpen` | `bool` | `true` | `set` | `configuration` | Initial uncontrolled open state. |
| `InnerRadius` | `double` | `44` | `set` | `configuration` | Radius of the centre dead zone and label area in logical px. |
| `IsCenterLabelVisible` | `bool` | `true` | `set` | `configuration` | Shows the highlighted item's full label in the centre dead zone. |
| `IsItemLabelVisible` | `bool` | `true` | `set` | `configuration` | Shows each sector's text label below its icon; disable for icon-only or swatch rings. |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Alias for Open matching TKCode.Arc `IsOpen`. |
| `Label` | `string` | `"Radial menu"` | `set` | `configuration` | Accessible name for the radial menu (default "Radial menu"). |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state of the radial ring (null = uncontrolled). |
| `OuterRadius` | `double` | `124` | `set` | `configuration` | Radius of the sectors' outer edge (default 124 px, matching TKCode.Arc). |
| `PlatePadding` | `double` | `6` | `set` | `configuration` | Distance the raised plate extends past the sector band. |
| `Radius` | `float` | `124` | `set` | `configuration` | Outer radius of the radial ring in logical pixels (backwards-compatible alias for OuterRadius; defaults to TKCode.Arc's 124 px). |
| `SectorGap` | `double` | `4` | `set` | `configuration` | Constant-width parallel gap between neighbouring sectors in logical px. |
| `SelectedId` | `string?` | `null` | `set` | `configuration` | Controlled or initial selected/highlighted item ID. |
| `ShowCollapsedHub` | `bool` | `true` | `set` | `configuration` | Displays a compact toggle hub disc when an inline menu is closed. |
| `ShowGestureTrail` | `bool` | `false` | `set` | `configuration` | Renders an accent trail during press-drag-release marking gestures. |
| `StartAngle` | `double` | `0` | `set` | `configuration` | Where items start in degrees clockwise from 12 o'clock (centred on first item in full circle, leading edge in sector). |
| `SweepAngle` | `double` | `360` | `set` | `configuration` | Angular arc shared by items in degrees: 360 for a full circle, less for a sector. |
| `Items` | `IReadOnlyList<RadialMenuItem>` | `[]` | `set` | `data` | Command slices with Id, Label, Icon, Disabled, Danger, OnInvoke, SwatchColor, and Visible. |
| `OnClosed` | `Action?` | `null` | `set` | `callback` | Invoked when the menu finishes closing. |
| `OnItemSelected` | `Action<RadialMenuItem>?` | `null` | `set` | `callback` | Raised when an item is chosen via click, marking gesture, or keyboard. |
| `OnOpened` | `Action?` | `null` | `set` | `callback` | Invoked when the menu opens. |
| `OnSelectionChanged` | `Action<RadialMenuItem>?` | `null` | `set` | `callback` | Raised whenever the highlighted item changes. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when open state changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `RadialMenuTriggerZone`

Full type: `AwA.Arc.RadialMenuTriggerZone`

Interactive surface / trigger host that attaches a floating RadialMenu to any board or button with 1:1 TKCode.Arc behavior: RightPress, 400 ms Hold (8 px slop), Click, keyboard `ContextMenu` / `Shift+F10`, edge-avoidance viewport shifting via Shift, live press-drag-release marking gesture (including optional accent trail polyline), and outside-click dismissal.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CenterLabel` | `string` | `""` | `set` | `configuration` | Fallback center text when nothing is highlighted. |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state for previews/tests (default false). |
| `DrawGestureTrail` | `bool` | `false` | `set` | `configuration` | Draws a persistent marking-gesture polyline trail on the board (for MarkingMenu demo). |
| `InnerRadius` | `double` | `44` | `set` | `configuration` | Inner dead-zone radius (default 44). |
| `IsCenterLabelVisible` | `bool` | `true` | `set` | `configuration` | Whether the center shows the highlighted item's label (default true). |
| `IsItemLabelVisible` | `bool` | `true` | `set` | `configuration` | Whether sectors display labels under icons (default true). |
| `Label` | `string` | `"Radial menu"` | `set` | `configuration` | Accessible menu label. |
| `OuterRadius` | `double` | `124` | `set` | `configuration` | Outer sector radius (default 124). |
| `Placement` | `RadialMenuPlacement` | `RadialMenuPlacement.Center` | `set` | `configuration` | Where a Click trigger centres the ring (default Center). |
| `SectorGap` | `double` | `4` | `set` | `configuration` | Constant-width sector gap (default 4). |
| `SelectedId` | `string?` | `null` | `set` | `configuration` | Optional selected item ID. |
| `StartAngle` | `double` | `0` | `set` | `configuration` | Start angle in degrees clockwise from 12 o'clock (default 0). |
| `SweepAngle` | `double` | `360` | `set` | `configuration` | Angular sweep in degrees (default 360). |
| `Trigger` | `RadialMenuTrigger` | `RadialMenuTrigger.RightPress, Hold` | `set` | `configuration` | Which pointer gestures open the floating menu (default RightPress \| Hold). |
| `ViewportMargin` | `double` | `8` | `set` | `configuration` | Edge-avoidance viewport margin (default 8). |
| `Items` | `IReadOnlyList<RadialMenuItem>` | `[]` | `set` | `data` | Items shown in the floating RadialMenu. |
| `OnItemSelected` | `Action<RadialMenuItem>?` | `null` | `set` | `callback` | Invoked when an item is chosen. |
| `OnSelectionChanged` | `Action<RadialMenuItem>?` | `null` | `set` | `callback` | Invoked when highlight changes. |
| `Children` | `NodeList` | `[]` | `set` | `shared` | Content rendered inside the trigger zone (instructions, button, etc.). |
| `Class` | `string?` | `null` | `set` | `shared` | Optional Tailwind classes merged on the board container. |

#### `RadialMenuItem` (record)

Command slice inside a RadialMenu. Preserves the backwards-compatible constructor signature while supporting color swatches and visibility compaction.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Danger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SwatchColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Visible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `RadialMenuPlacement` (enum)

Where a click trigger or programmatic open centres a floating RadialMenu (1:1 mirror of TKCode.Arc `RadialMenuPlacement`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Center` | `` | `0` | On the centre of the target. |
| `Pointer` | `` | `1` | Where the pointer last was over the target (falls back to centre when unknown). |

#### `RadialMenuTrigger` (enum)

Which gestures open a floating RadialMenu attached to a trigger surface (1:1 mirror of TKCode.Arc `RadialMenuTrigger`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No pointer gesture opens the menu (keyboard ContextMenu/Shift+F10 and code still do). |
| `RightPress` | `` | `1` | A right-button press opens the menu at the pointer; hold, move toward an item and release to choose it. |
| `Hold` | `` | `2` | Pressing and holding still for 400 ms opens the menu at the press point as a marking gesture. |
| `Click` | `` | `4` | A primary click or tap on the trigger opens the menu, centred as RadialMenuPlacement specifies. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RadialMenuItem` (record)

Command slice inside a RadialMenu. Preserves the backwards-compatible constructor signature while supporting color swatches and visibility compaction.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Danger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnInvoke` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SwatchColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Visible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

A pie / radial command menu arranging commands in a full circle or a sector around a central dead-zone hub. 1:1 port of TKCode.Arc's `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select &amp; hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

Use RadialMenu for 4 to 8 frequently switched commands (drawing tools, canvas edits, quick insert arcs) where directional muscle memory speeds up selection. Keep item order stable so marking gestures stay predictable, and use Sector layouts (SweepAngle < 360) near screen edges.

## Accessibility and interaction

- Circular pie command menu with self-drawn sector plate and keyboard navigation.
- 1:1 port of TKCode.Arc's `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select &amp; hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Motion

- 1:1 port of TKCode.Arc's `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select &amp; hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Keep item order stable so marking gestures stay predictable, and use Sector layouts (SweepAngle < 360) near screen edges.

## Performance

- 1:1 port of TKCode.Arc's `RadialMenu`: exact rounded annular sector geometry with constant-width parallel gaps, polar angle hit-testing, press-drag-release marking gestures, click-to-select &amp; hub toggle, full keyboard navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively on AwAUI's DrawingSurface with zero per-frame DOM rebuilds.
- Use RadialMenu for 4 to 8 frequently switched commands (drawing tools, canvas edits, quick insert arcs) where directional muscle memory speeds up selection.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Canvas tools

Commands arranged in a 360° ring around a central dead-zone hub. Hover or press sectors, drag from the hub as a marking gesture, or use Arrow keys, type-ahead letters, Enter, and Escape.

````csharp
new RadialMenu
{
    Label = "Canvas tools",
    CenterLabel = "Tools",
    Items =
    [
        new("select", "Select", ArcIcons.Move),
        new("pen", "Pen", ArcIcons.Pencil),
        new("text", "Text", ArcIcons.Type),
        new("shape", "Shape", ArcIcons.Square),
        new("image", "Image", ArcIcons.Image),
        new("comment", "Comment", ArcIcons.MessageSquare),
        new("duplicate", "Duplicate", ArcIcons.Copy),
        new("delete", "Delete", ArcIcons.Trash2, Danger: true),
    ],
    OnItemSelected = item => status = $"Tool: {item.Label}",
};
````

### Sector layout

Set StartAngle = -90 and SweepAngle = 180 for a half-ring sector above a bottom action button. The plate becomes a rounded annular band with a drop shadow plus a small centre disc.

````csharp
new RadialMenu
{
    Label = "Add to note",
    CenterLabel = "Add",
    StartAngle = -90,
    SweepAngle = 180,
    Items =
    [
        new("photo", "Photo", ArcIcons.Image),
        new("camera", "Camera", ArcIcons.Camera),
        new("file", "File", ArcIcons.File),
        new("link", "Link", ArcIcons.Link),
        new("note", "Note", ArcIcons.SquarePen),
    ],
    OnItemSelected = item => status = $"Added: {item.Label}",
};
````

### Marking menus

Right-press or press and hold anywhere on the board, flick toward a compass direction (up Copy, right Redo, down Paste, left Undo) and let go. Direction chooses even past the ring; returning to the centre cancels.

````csharp
new RadialMenuTriggerZone
{
    Label = "Edit",
    Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold,
    DrawGestureTrail = true,
    Items =
    [
        new("copy", "Copy", ArcIcons.Copy),
        new("redo", "Redo", ArcIcons.Redo2),
        new("paste", "Paste", ArcIcons.ClipboardPaste),
        new("undo", "Undo", ArcIcons.Undo2),
    ],
    OnItemSelected = item => status = $"{item.Label} ({++count} so far)",
};
````

### Custom item content

Use SwatchColor with IsItemLabelVisible = false to display color swatches inside each sector while the centre hub announces the highlighted swatch name.

````csharp
new RadialMenu
{
    Label = "Highlight color",
    IsItemLabelVisible = false,
    SelectedId = selectedId,
    Items = swatches,
    OnItemSelected = item => selected = item,
};
````

### Commands and dynamic tools

Dynamically add or remove tools while the ring re-divides its sectors automatically, or lock the canvas to disable the Delete command sector.

````csharp
new RadialMenu
{
    Label = "Tools",
    CenterLabel = currentTool,
    Items = dynamicTools, // Delete sets Disabled: isLocked
    OnItemSelected = item => ActivateAndRemember(item),
};
````

## Related

- [Dropdown menu](https://awaui.com/arc/components/dropdown-menu.md): Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
- [Context menu](https://awaui.com/arc/components/context-menu.md): Right-click contextual action surface anchored cleanly to the pointer position.
- [User menu](https://awaui.com/arc/components/user-menu.md): Compact avatar trigger with presence dot, account header block and profile actions.

## Source and validation

- `src/AwA.Arc.Primitives/Menus/RadialMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
