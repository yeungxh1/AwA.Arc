# Search box

> Search input paired with a non-focus-stealing anchored popup surface.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.SearchBox`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/search-box
- Canonical markdown: https://awaui.com/arc/components/search-box.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/search-box (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need search input paired with a non-focus-stealing anchored popup surface.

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
new SearchBox
{
    Placeholder = "Search files, commands or people...",
    ShortcutHint = "⌘K",
    OpenOnFocus = true,
    OpenOnInput = true,
    PopupContent = resultsList,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseOnEscape` | `bool` | `true` | `set` | `configuration` | When true (default), pressing Escape closes the popup without clearing text; a second Escape clears text. |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial popup open state when uncontrolled. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial query when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables input and prevents opening the popup. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled popup open state. |
| `OpenOnFocus` | `bool` | `false` | `set` | `configuration` | When true, focusing or clicking the search input opens the popup automatically. |
| `OpenOnInput` | `bool` | `false` | `set` | `configuration` | When true, typing non-empty text opens the popup automatically. |
| `Placeholder` | `string?` | `"Search..."` | `set` | `configuration` | Placeholder hint shown in the empty search input. |
| `PopupClass` | `string?` | `null` | `set` | `configuration` | Optional classes merged onto the popup surface. |
| `ShortcutHint` | `string?` | `null` | `set` | `configuration` | Optional trailing keyboard shortcut badge (e.g. ⌘K). |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Field height preset. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled query string. |
| `PopupContent` | `Node?` | `null` | `set` | `slot` | Custom content rendered inside the anchored surface. |
| `OnSubmit` | `Action<string>?` | `null` | `set` | `callback` | Raised when pressing Enter. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when the popup opens or closes. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Raised on every input change. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional classes merged onto the outer field frame. |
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

## Implementation notes

Arc search input paired with an anchored custom popup panel that never steals keyboard focus from the search input. Pressing Escape closes the open popup first without clearing Value; pressing Escape again clears the query.

Use SearchBox when you need full control over the anchored dropdown results (tabs, grouped previews, filters) while preserving focus in the search field.

## Accessibility and interaction

- Search input paired with a non-focus-stealing anchored popup surface.
- Arc search input paired with an anchored custom popup panel that never steals keyboard focus from the search input.
- Use SearchBox when you need full control over the anchored dropdown results (tabs, grouped previews, filters) while preserving focus in the search field.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

A search input with an anchored custom popup panel that never steals keyboard focus while typing.

````csharp
new SearchBox
{
    Placeholder = "Search files, commands or people...",
    ShortcutHint = "⌘K",
    OpenOnFocus = true,
    OpenOnInput = true,
    PopupContent = resultsList,
};
````

### Sizes & disabled state

Match toolbar density with Small, Medium, or Large sizes and communicate read-only search states with Disabled.

````csharp
new SearchBox { Size = ControlSize.Small, Placeholder = "Small search...", ShortcutHint = "/" };
new SearchBox { Size = ControlSize.Large, Placeholder = "Large search...", ShortcutHint = "⌘F" };
new SearchBox { DefaultValue = "Offline index rebuilding", Disabled = true };
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/SearchBox.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
