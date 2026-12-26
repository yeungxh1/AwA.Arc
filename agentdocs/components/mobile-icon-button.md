# Mobile icon button

> 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

## Identity

- Kind: `component`
- Section / category: `Components` / `Mobile`
- Class: `AwA.Arc.Mobile.IconButton`
- Install package: `AwAUI.Arc.Mobile`
- Gallery: https://awaui.com/arc/blocks/mobile-actions
- Canonical markdown: https://awaui.com/arc/components/mobile-icon-button.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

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
var control = new AwA.Arc.Mobile.IconButton();
```

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `Variant` | `IconButtonVariant` | `IconButtonVariant.Plain` | `set` | `configuration` | Selects the visual or behavioral variant exposed by the component. |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `IconButtonVariant` (enum)

How prominent a mobile IconButton is.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Plain` | `` | `0` | An accent icon with no background: bar actions. |
| `Tinted` | `` | `1` | An accent icon on a soft accent-tinted circle: a secondary action. |
| `Filled` | `` | `2` | An accent circle with a contrasting icon: the main action of a view. |
| `Fab` | `` | `3` | A floating action button: a 56px accent circle with shadow. |

## Implementation notes

Touch-first 44x44 (or 56x56 FAB) icon-only mobile button with tactile press feedback and Haptics. Always set AriaLabel for screen-reader accessibility.

## Accessibility and interaction

- Always set AriaLabel for screen-reader accessibility.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.
- Touch-first 44x44 (or 56x56 FAB) icon-only mobile button with tactile press feedback and Haptics.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Related

- [Touch actions](https://awaui.com/arc/components/mobile-actions.md): 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.
- [Mobile button](https://awaui.com/arc/components/mobile-button.md): 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

## Source and validation

- `src/AwA.Arc.Mobile/Actions/IconButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
