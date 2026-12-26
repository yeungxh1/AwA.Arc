# Expanding search

> Icon button that expands into a ranked, grouped search field with match highlighting.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.ExpandingSearch`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/expanding-search
- Canonical markdown: https://awaui.com/arc/components/expanding-search.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/expanding-search (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need icon button that expands into a ranked, grouped search field with match highlighting.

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
new ExpandingSearch
{
    Label = "Search projects and docs",
    Suggestions = recentItems,
    Items = consoleItems,
    OnSelect = item => Navigate(item.Id),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Anchor` | `ExpandingSearchAnchor` | `End` | `set` | `configuration` | Edge where the collapsed icon button rests (Start or End). |
| `DefaultExpanded` | `bool` | `false` | `set` | `configuration` | Initial expanded state when uncontrolled. |
| `DefaultQuery` | `string` | `""` | `set` | `configuration` | Initial query text when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `EmptyHint` | `string` | `"Try a shorter word or check the spelling."` | `set` | `configuration` | Helper copy shown beneath the empty state. |
| `Expanded` | `bool?` | `null` | `set` | `configuration` | Controlled expanded state. |
| `ExpandedWidth` | `double` | `340` | `set` | `configuration` | Expanded search field width in logical pixels. |
| `Label` | `string` | `"Search"` | `set` | `configuration` | Accessible name of the trigger button and search field. |
| `MaxResults` | `int` | `6` | `set` | `configuration` | Maximum number of ranked results shown (default 6). |
| `Placeholder` | `string?` | `null` | `set` | `configuration` | Placeholder inside the expanded search field; defaults to Label. |
| `Query` | `string?` | `null` | `set` | `configuration` | Controlled query text. |
| `SuggestionsLabel` | `string` | `"Recent"` | `set` | `configuration` | Heading shown above Suggestions (default "Recent"). |
| `Items` | `IReadOnlyList<ExpandingSearchItem>` | `[]` | `set` | `data` | Searchable entries ranked by match quality and grouped by Group. |
| `Suggestions` | `IReadOnlyList<ExpandingSearchItem>?` | `null` | `set` | `data` | Recent or suggested entries shown before the user types. |
| `ExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when expanded state changes. |
| `OnSelect` | `Action<ExpandingSearchItem>?` | `null` | `set` | `callback` | Invoked when a suggestion or match is activated. |
| `QueryChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when query text changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional classes merged onto the outer lane container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ExpandingSearchAnchor` (enum)

The edge an ExpandingSearch trigger button sits on; the field grows away from it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` |  |
| `End` | `` | `1` |  |

### `ExpandingSearchItem` (record)

One searchable entry of an ExpandingSearch.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |
| `Group` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Keywords` | `IReadOnlyList<string>?` | `` | Collection data supplied by the consuming application. |
| `Tag` | `object?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Arc expanding search: waits as a compact circular icon button until activated, smoothly springs open via Morph into a search field with zero per-frame VDOM rebuilds, and displays Suggestions when empty and ranked, grouped results with highlighted match spans while typing. ArrowUp/ArrowDown navigate, Enter invokes, Escape collapses back into the trigger.

Use ExpandingSearch in crowded app headers where search should stay an unobtrusive icon until invoked.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Arc expanding search: waits as a compact circular icon button until activated, smoothly springs open via Morph into a search field with zero per-frame VDOM rebuilds, and displays Suggestions when empty and ranked, grouped results with highlighted match spans while typing.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Console header search

An icon trigger docked at the end of a header bar that morphs into a search field with recent suggestions and ranked, grouped results.

````csharp
new ExpandingSearch
{
    Label = "Search projects and docs",
    Suggestions = recentItems,
    Items = consoleItems,
    OnSelect = item => Navigate(item.Id),
};
````

### Anchored at start

Pin the collapsed button to the leading edge with Anchor = Start so the field expands rightward into toolbar space.

````csharp
new ExpandingSearch
{
    Label = "Find a dashboard",
    Anchor = ExpandingSearchAnchor.Start,
    ExpandedWidth = 310,
    Items = dashboardItems,
};
````

### Controlled query & disabled state

Drive expansion and query externally or lock search while data loads.

````csharp
new ExpandingSearch
{
    Label = "Search disabled",
    Disabled = true,
    Items = items,
};
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/ExpandingSearch.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
