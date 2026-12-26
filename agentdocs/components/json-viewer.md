# JSON viewer

> Interactive collapsible JSON tree with syntax-colored primitives and item counts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.JsonViewer`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Tables`
- Gallery: https://awaui.com/arc/core/json-viewer
- Canonical markdown: https://awaui.com/arc/components/json-viewer.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/json-viewer (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive collapsible JSON tree with syntax-colored primitives and item counts.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new JsonViewer
{
    Json = webhookJson,
    InitialExpandDepth = 2,
    OnCopied = (kind, path, text) => Console.WriteLine($"{kind}: {path}"),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<JsonViewer Json="@_webhookJson" InitialExpandDepth="2" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultExpandDepth` | `int?` | `null` | `set` | `configuration` | TKCode.Arc alias overriding InitialExpandDepth when set. |
| `Density` | `JsonViewerDensity?` | `null` | `set` | `configuration` | Regular (30 px) or Compact (24 px) row height density. |
| `Element` | `JsonElement?` | `null` | `set` | `configuration` | Optional JsonElement input (cloned safely). |
| `FilterMatchesOnly` | `bool` | `true` | `set` | `configuration` | Preserves matching nodes and ancestor paths while filtering out non-matches. |
| `InitialExpandDepth` | `int` | `2` | `set` | `configuration` | Tree nesting depth expanded automatically on initial load. |
| `IsCopyable` | `bool` | `true` | `set` | `configuration` | Shows hover Copy-Value and Copy-JSON-Path actions with Copy → Check confirmation. |
| `IsPathVisible` | `bool` | `true` | `set` | `configuration` | Displays the bottom active JSON path bar with type badge and copy button. |
| `IsSearchable` | `bool` | `true` | `set` | `configuration` | Enables instant case-insensitive key & value search with match count. |
| `Json` | `string` | `"{}"` | `set` | `configuration` | Raw JSON text parsed via zero-reflection System.Text.Json.JsonDocument. |
| `MaxTreeHeight` | `double` | `420` | `set` | `configuration` | Maximum scrollable height of the tree body in px (default 420). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Motion level override. When null, follows MotionLevel. |
| `Overscan` | `int` | `5` | `set` | `configuration` | Extra rows materialized above and below the visible viewport window (default 5). |
| `PageSize` | `int` | `0` | `set` | `configuration` | Optional per-branch child page size (0 = unlimited, relying on viewport virtualization; &gt; 0 shows "Show N more"). |
| `Query` | `string?` | `null` | `set` | `configuration` | Controlled search query. When null, search is managed internally. |
| `RootName` | `string` | `"$"` | `set` | `configuration` | Root prefix used for JSONPath formatting (e.g. $.user.roles[0]). |
| `SearchPlaceholder` | `string` | `"Search keys and values"` | `set` | `configuration` | Placeholder text for the search input. |
| `ShowGuides` | `bool` | `true` | `set` | `configuration` | Draws 1px vertical indent guide hairlines with active-branch highlighting. |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Displays the search box and Expand All / Collapse All toolbar. |
| `Value` | `JsonNode?` | `null` | `set` | `configuration` | Optional JsonNode input (takes precedence over Json). |
| `ViewportHeight` | `double?` | `null` | `set` | `configuration` | Explicit scrollable viewport height in px (defaults to MaxTreeHeight). |
| `VirtualizationThreshold` | `int` | `40` | `set` | `configuration` | Row count threshold above which virtualization automatically activates (default 40). |
| `Virtualized` | `bool` | `true` | `set` | `configuration` | Enables viewport row virtualization above VirtualizationThreshold. |
| `OnCopied` | `Action<JsonViewerCopyKind, string, string>?` | `null` | `set` | `callback` | Callback fired with (kind, path, copiedText) on copy. |
| `OnReady` | `Action<JsonViewer>?` | `null` | `set` | `callback` | Invoked once after initial mount with this component instance. |
| `OnRowSelected` | `Action<string, JsonViewerValueType>?` | `null` | `set` | `callback` | Callback fired when the active row changes. |
| `QueryChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the search query changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveMatchIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active match index state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentPath` | `string?` | `not extracted` | `get` | `read-only` | Read-only current path state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `IsVirtualized` | `bool` | `not extracted` | `get` | `read-only` | Read-only is virtualized state exposed by the component. |
| `MatchCount` | `int` | `not extracted` | `get` | `read-only` | Read-only match count state exposed by the component. |
| `ParseError` | `string?` | `not extracted` | `get` | `read-only` | Read-only parse error state exposed by the component. |
| `RealizedRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only realized row count state exposed by the component. |
| `TotalVisibleRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total visible row count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `JsonViewerCopyKind` (enum)

What a JsonViewer copy action copies.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `` | `0` |  |
| `Path` | `` | `1` |  |

### `JsonViewerDensity` (enum)

Row density mode for JsonViewer matching TKCode.Arc's Regular and Compact tokens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Regular` | `` | `0` |  |
| `Compact` | `` | `1` |  |

### `JsonViewerValueType` (enum)

Type of a JSON value shown by JsonViewer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Object` | `` | `0` |  |
| `Array` | `` | `1` |  |
| `String` | `` | `2` |  |
| `Number` | `` | `3` |  |
| `Boolean` | `` | `4` |  |
| `Null` | `` | `5` |  |

## Implementation notes

High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value &amp; Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.

Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized. Use InitialExpandDepth = 1 or 2 for clean initial scannability.

## Accessibility and interaction

- High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value &amp; Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.

## Motion

- High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value &amp; Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.

## Responsive and platform behavior

- High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value &amp; Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.
- Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized.

## Performance

- High-performance 1:1 Arc JSON inspector powered by a zero-reflection JsonDocument tree model, syntax-colored Light/Dark OKLCH primitives, collapsed summary previews, crisp vertical indent guide hairlines, Expand All / Collapse All / DefaultExpandDepth, instant ancestor-preserving search with match stepping, hover Copy-Value &amp; Copy-JSON-Path actions with Copy → Check confirmation, full WAI-ARIA tree keyboard navigation, ArcMotionLevel compliance, and viewport row virtualization.
- Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive inspector

Zero-reflection JsonDocument tree with OKLCH syntax coloring, indent guide hairlines, search filtering, Expand/Collapse All, and hover copy actions.

````csharp
new JsonViewer
{
    Json = webhookJson,
    InitialExpandDepth = 2,
    OnCopied = (kind, path, text) => Console.WriteLine($"{kind}: {path}"),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<JsonViewer Json="@_webhookJson" InitialExpandDepth="2" />
````

### 5,000-node virtualized viewport

Flat visible-row projection with viewport windowing materializes only ~15–30 DOM rows even when all 5,000 nodes are expanded.

````csharp
new JsonViewer
{
    Json = large5000NodeJson,
    InitialExpandDepth = 4,
    ViewportHeight = 320,
    Density = JsonViewerDensity.Compact,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<JsonViewer Json="@_large5kJson" InitialExpandDepth="4" ViewportHeight="320" Density="JsonViewerDensity.Compact" />
````

### Malformed JSON error state

Gracefully catches JsonException and displays an inline accessible danger diagnostic.

````csharp
new JsonViewer { Json = "{ \"broken\": [1, 2, }" };
````

`.awaui` form:

````xml
@using AwA.Arc

<JsonViewer Json="@("{ \"broken\": [1, 2, }")" />
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.

## Source and validation

- `src/AwA.Arc.Tables/Tables/JsonViewer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
