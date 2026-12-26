# Tooltip

> High-contrast pill hint displayed on pointer hover or keyboard focus.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.Tooltip`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/tooltip
- Canonical markdown: https://awaui.com/arc/components/tooltip.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/tooltip (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for a short label or clarification attached to a control.

### Do not use this when
- Do not place essential interactive controls inside a tooltip; use popover or hover-card instead.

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
new Tooltip
{
    Content = "Copy link",
    Side = Side.Top,
    DelayMs = 150,
    Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Hover or focus me"] }],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Tooltip Content="Copy link" Side="@Side.Top" DelayMs="150">
    <Button Variant="@ButtonVariant.Secondary">Hover or focus me</Button>
</Tooltip>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `100` | `set` | `configuration` | Delay in milliseconds before hiding after pointer leave. |
| `DelayMs` | `int` | `300` | `set` | `configuration` | Hover delay in milliseconds before showing the tooltip. |
| `Side` | `Side` | `Side.Top` | `set` | `configuration` | Preferred edge relative to the wrapped trigger. |
| `SideOffset` | `float` | `6f` | `set` | `configuration` | Distance in pixels between trigger and tooltip pill. |
| `Content` | `string?` | `null` | `set` | `slot` | Short plain-text hint displayed inside the high-contrast pill. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Ergonomic hover/focus tooltip built on PopoverPrimitive with high-contrast Arc pill styling.

## Accessibility and interaction

- High-contrast pill hint displayed on pointer hover or keyboard focus.
- Ergonomic hover/focus tooltip built on PopoverPrimitive with high-contrast Arc pill styling.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- High-contrast pill hint displayed on pointer hover or keyboard focus.
- Ergonomic hover/focus tooltip built on PopoverPrimitive with high-contrast Arc pill styling.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

High-contrast pill hint displayed on pointer hover or keyboard focus with configurable placement and delay.

````csharp
new Tooltip
{
    Content = "Copy link",
    Side = Side.Top,
    DelayMs = 150,
    Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Hover or focus me"] }],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Tooltip Content="Copy link" Side="@Side.Top" DelayMs="150">
    <Button Variant="@ButtonVariant.Secondary">Hover or focus me</Button>
</Tooltip>
````

### Sides

Anchor hints to any edge; tooltips automatically flip if they would overflow the viewport.

````csharp
new Tooltip { Content = "Copy link", Side = Side.Top, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Top"] }] };
new Tooltip { Content = "Share with your team", Side = Side.Bottom, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Bottom"] }] };
new Tooltip { Content = "Archive", Side = Side.Left, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Left"] }] };
new Tooltip { Content = "Delete forever", Side = Side.Right, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Right"] }] };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <Tooltip Content="Copy link" Side="@Side.Top"><Button Variant="@ButtonVariant.Secondary">Top</Button></Tooltip>
    <Tooltip Content="Share with your team" Side="@Side.Bottom"><Button Variant="@ButtonVariant.Secondary">Bottom</Button></Tooltip>
    <Tooltip Content="Archive" Side="@Side.Left"><Button Variant="@ButtonVariant.Secondary">Left</Button></Tooltip>
    <Tooltip Content="Delete forever" Side="@Side.Right"><Button Variant="@ButtonVariant.Secondary">Right</Button></Tooltip>
</div>
````

### Icon Toolbar

Pair concise keyboard-shortcut tooltips with icon-only buttons for accessible compact toolbars.

````csharp
new Tooltip
{
    Content = "Bold (⌘B)",
    DelayMs = 120,
    Children = [new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [icon] }],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="inline-flex items-center gap-1 rounded-panel border border-border bg-surface p-1">
    <Tooltip Content="Bold (⌘B)" DelayMs="120">
        <Button Variant="@ButtonVariant.Ghost" Size="@ControlSize.Small" @onclick="ToggleBold">B</Button>
    </Tooltip>
    <Tooltip Content="Italic (⌘I)" DelayMs="120">
        <Button Variant="@ButtonVariant.Ghost" Size="@ControlSize.Small" @onclick="ToggleItalic">I</Button>
    </Tooltip>
</div>
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/Tooltip.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
