# Search field

> Search input with leading magnifying glass, shortcut badge and instant clear button.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.SearchField`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/search-field
- Canonical markdown: https://awaui.com/arc/components/search-field.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/search-field (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need search input with leading magnifying glass, shortcut badge and instant clear button.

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
new SearchField
{
    Value = query.Value,
    ValueChanged = v => query.Value = v,
    OnSubmit = q => RunSearch(q),
    Placeholder = "Filter components...",
    ShortcutHint = "⌘K",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<SearchField Value="@_query.Value"
             ValueChanged="v => _query.Value = v"
             OnSubmit="RunSearch"
             Placeholder="Filter components..."
             ShortcutHint="⌘K" />

@code {
    readonly State<string> _query = new("");
    void RunSearch(string term) => Console.WriteLine(term);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Placeholder` | `string?` | `"Search..."` | `set` | `configuration` | Hint displayed when the field is empty. |
| `ShortcutHint` | `string?` | `null` | `set` | `configuration` | Optional Kbd badge displayed while the query is empty. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height scale: Small, Medium, or Large. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled search query string. |
| `OnSubmit` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user presses Enter in the search field. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback fired as the query updates or clears. |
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

## Implementation notes

Arc search field with leading search icon, optional shortcut badge, and clear button.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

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

### Filter list

Search input with leading magnifying glass, shortcut keycap badge when empty, and one-click clear button.

````csharp
new SearchField
{
    Value = query.Value,
    ValueChanged = v => query.Value = v,
    OnSubmit = q => RunSearch(q),
    Placeholder = "Filter components...",
    ShortcutHint = "⌘K",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<SearchField Value="@_query.Value"
             ValueChanged="v => _query.Value = v"
             OnSubmit="RunSearch"
             Placeholder="Filter components..."
             ShortcutHint="⌘K" />

@code {
    readonly State<string> _query = new("");
    void RunSearch(string term) => Console.WriteLine(term);
}
````

### Sizes

Small, Medium, and Large search field heights.

````csharp
new SearchField { Size = ControlSize.Small, Placeholder = "Small search..." };
new SearchField { Size = ControlSize.Medium, Placeholder = "Medium search...", ShortcutHint = "⌘K" };
new SearchField { Size = ControlSize.Large, Placeholder = "Large search..." };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-3 max-w-sm">
    <SearchField Size="ControlSize.Small" Placeholder="Small search..." />
    <SearchField Placeholder="Medium search..." ShortcutHint="⌘K" />
    <SearchField Size="ControlSize.Large" Placeholder="Large search..." />
</div>
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/SearchField.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
