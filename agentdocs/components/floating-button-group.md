# Floating button group

> Quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.FloatingButtonGroup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/floating-button-group
- Canonical markdown: https://awaui.com/arc/components/floating-button-group.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/floating-button-group (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips.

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
new FloatingButtonGroup
{
    Label = "Canvas actions",
    Variant = FloatingButtonGroupVariant.Floating,
    Items =
    [
        new("undo", "Undo", ArcIcons.Undo2, Shortcut: "⌘Z"),
        new("redo", "Redo", ArcIcons.Redo2, Shortcut: "⇧⌘Z"),
        FloatingButtonItem.Separator(),
        new("share", "Share", ArcIcons.Share2),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<FloatingButtonGroup Label="Canvas actions" Items="@_items" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | `set` | `configuration` | Renders every button as icon-only with automatic Arc Tooltips. |
| `Label` | `string` | `"Actions"` | `set` | `configuration` | Visible label text rendered by the control. |
| `Orientation` | `Orientation` | `Horizontal` | `set` | `configuration` | Horizontal row or Vertical column layout. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Small (30px) or Medium (36px) button height. |
| `TooltipPlacement` | `Side?` | `null` | `set` | `configuration` | Controls the tooltip placement setting. |
| `Variant` | `FloatingButtonGroupVariant` | `Muted` | `set` | `configuration` | Muted translucent tray or Floating raised overlay. |
| `Items` | `IReadOnlyList<FloatingButtonItem>` | `[]` | `set` | `data` | Toolbar action items and separators. |
| `OnAction` | `Action<FloatingButtonItem>?` | `null` | `set` | `callback` | Invoked when the control's primary action is triggered. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `FloatingButtonGroupVariant` (enum)

Surface style of a FloatingButtonGroup toolbar tray.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Muted` | `` | `0` | Quiet translucent surface that stays legible on muted backgrounds (default). |
| `Floating` | `` | `1` | Elevated overlay tray with floating shadow and hairline border. |

### `FloatingButtonItem` (record)

Descriptor for a button or separator inside FloatingButtonGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `OnSelect` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `IsIconOnly` | `bool?` | `` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Pressed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Arc floating toolbar tray with separate soft buttons and one shared P7 gliding highlight (`Morph` spring position &amp; size, `0.965x` deepen on press while buttons stay still), automatic Tooltip hints for icon-only/shortcut items, and horizontal or vertical layout.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Quiet floating toolbar tray with one P7 morphing highlight gliding between actions and shortcut tooltips.
- Arc floating toolbar tray with separate soft buttons and one shared P7 gliding highlight (`Morph` spring position &amp; size, `0.965x` deepen on press while buttons stay still), automatic Tooltip hints for icon-only/shortcut items, and horizontal or vertical layout.

## Responsive and platform behavior

- Arc floating toolbar tray with separate soft buttons and one shared P7 gliding highlight (`Morph` spring position &amp; size, `0.965x` deepen on press while buttons stay still), automatic Tooltip hints for icon-only/shortcut items, and horizontal or vertical layout.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Muted & Floating Trays

Canvas and editor toolbars with a single P7 morphing highlight gliding between items, deepening to 0.965x on press while buttons stay still.

````csharp
new FloatingButtonGroup
{
    Label = "Canvas actions",
    Variant = FloatingButtonGroupVariant.Floating,
    Items =
    [
        new("undo", "Undo", ArcIcons.Undo2, Shortcut: "⌘Z"),
        new("redo", "Redo", ArcIcons.Redo2, Shortcut: "⇧⌘Z"),
        FloatingButtonItem.Separator(),
        new("share", "Share", ArcIcons.Share2),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<FloatingButtonGroup Label="Canvas actions" Items="@_items" />
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/FloatingButtonGroup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
