# Mobile text edit menu

> 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.TextEditMenu`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-text-fields
- Canonical markdown: https://awaui.com/arc/components/mobile-text-edit-menu.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

```csharp
var control = new AwA.Arc.Mobile.TextEditMenu();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CanCopy` | `bool` | `true` | `set` | `configuration` | Controls the can copy behavior or state. |
| `CanCut` | `bool` | `true` | `set` | `configuration` | Controls the can cut behavior or state. |
| `CanPaste` | `bool` | `true` | `set` | `configuration` | Controls the can paste behavior or state. |
| `CanSelectAll` | `bool` | `true` | `set` | `configuration` | Controls the can select all behavior or state. |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `X` | `double` | `0` | `set` | `configuration` | Controls the x setting. |
| `Y` | `double` | `0` | `set` | `configuration` | Controls the y setting. |
| `OnAction` | `Action<TextEditMenuAction>?` | `null` | `set` | `callback` | Invoked when the control's primary action is triggered. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TextEditMenuAction` (enum)

Actions offered by a mobile TextEditMenu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Cut` | `` | `0` |  |
| `Copy` | `` | `1` |  |
| `Paste` | `` | `2` |  |
| `SelectAll` | `` | `3` |  |

## Implementation notes

Floating mobile touch text-edit callout bar offering Cut, Copy, Paste, and Select All 44px+ buttons positioned at (X, Y).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- Floating mobile touch text-edit callout bar offering Cut, Copy, Paste, and Select All 44px+ buttons positioned at (X, Y).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Mobile text fields](https://awaui.com/arc/components/mobile-text-fields.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile text field](https://awaui.com/arc/components/mobile-text-field.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile text area](https://awaui.com/arc/components/mobile-text-area.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile searchbar](https://awaui.com/arc/components/mobile-searchbar.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.
- [Mobile PIN input](https://awaui.com/arc/components/mobile-pin-input.md): 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

## Source and validation

- `src/AwA.Arc.Mobile/TextFields/TextEditMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
