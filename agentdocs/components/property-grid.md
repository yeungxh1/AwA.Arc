# Property grid

> Categorized AOT-safe property inspector with typed inline editors and description bar.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.PropertyGrid`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/property-grid
- Canonical markdown: https://awaui.com/arc/components/property-grid.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/property-grid (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need categorized AOT-safe property inspector with typed inline editors and description bar.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new PropertyGrid
{
    Title = "Surface Inspector",
    Items =
    [
        new("title", "Title", PropertyGridKind.Text, "Arc Surface Card", "General", "Heading displayed inside the preview card.", DefaultValue: "Arc Surface Card"),
        new("visible", "Visible", PropertyGridKind.Boolean, true, "General", "Controls whether the preview card is shown.", DefaultValue: true),
        new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout", "Horizontal alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
        new("padding", "Padding", PropertyGridKind.Slider, 20.0, "Layout", "Inner spacing in logical pixels.", DefaultValue: 20.0, Min: 8, Max: 36, Step: 2, Unit: "px"),
        new("radius", "Corner radius", PropertyGridKind.Number, 16.0, "Appearance", "Panel corner radius.", DefaultValue: 16.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
        new("accent", "Accent tint", PropertyGridKind.Color, "#2F6BFF", "Appearance", "Hex color applied to the accent bar.", DefaultValue: "#2F6BFF"),
    ],
    PropertyChanged = (k, v) => Apply(k, v),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
<PropertyGrid Title="Surface Inspector" Items="@_items" PropertyChanged="Apply" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Categorized` | `bool` | `true` | `set` | `configuration` | Groups properties under collapsible category headers (default true). Used as the initial sort mode when SortMode is null. |
| `DefaultExpandNested` | `bool` | `false` | `set` | `configuration` | When true, nested Children start expanded. |
| `DefaultLabelWidth` | `double` | `140` | `set` | `configuration` | Initial label column width in pixels; drag the column splitter to resize with zero DOM rebuilds. |
| `Density` | `PropertyGridDensity?` | `null` | `set` | `configuration` | Regular (40px rows) or Compact (30px rows); follows ArcThemeManager density when null. |
| `EmptyText` | `string` | `"No matching properties."` | `set` | `configuration` | Message shown when there are no properties or nothing matches the search query. |
| `FilterText` | `string?` | `null` | `set` | `configuration` | Controlled search filter text. When null, managed internally. |
| `LabelWidth` | `double?` | `null` | `set` | `configuration` | Controlled label column width in logical pixels. |
| `MinEditorWidth` | `double` | `96` | `set` | `configuration` | Minimum editor column width in logical pixels (TKCode.Arc default: 96px). |
| `MinLabelWidth` | `double` | `64` | `set` | `configuration` | Minimum label column width in logical pixels (TKCode.Arc default: 64px). |
| `MiscCategoryText` | `string` | `"General"` | `set` | `configuration` | Category name assigned to properties with an empty category (default `"General"`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides ArcThemeManager motion (Full, Reduced, or Off) for chevron and switch transitions. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Disables all inline editors. |
| `SearchPlaceholder` | `string` | `"Search properties..."` | `set` | `configuration` | Placeholder text for the search input. |
| `SelectedKey` | `string?` | `null` | `set` | `configuration` | Controlled selected property key. |
| `ShowDescription` | `bool` | `true` | `set` | `configuration` | Displays the bottom description bar with selected property name, type badge, and help copy. |
| `ShowResetAll` | `bool` | `true` | `set` | `configuration` | Shows the Reset All button in the toolbar (default true). |
| `ShowSearch` | `bool` | `true` | `set` | `configuration` | Displays the instant search filter bar with match count and clear button. |
| `ShowSortToggle` | `bool` | `true` | `set` | `configuration` | Displays the Categorized / Alphabetical segmented toggle and Expand/Collapse All button. |
| `SortMode` | `PropertyGridSortMode?` | `null` | `set` | `configuration` | Controlled Categorized or Alphabetical ordering (defaults to Categorized). |
| `Source` | `IPropertyGridSource?` | `null` | `set` | `configuration` | Optional reflection-free IPropertyGridSource adapter (wins over Items). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional inspector header title. |
| `Items` | `IReadOnlyList<PropertyGridItem>` | `[]` | `set` | `data` | AOT-safe descriptors supporting Text, Number, Boolean, Choice, Color, Slider, and ReadOnly. |
| `CustomEditor` | `Func<PropertyGridEditorContext, Node>?` | `null` | `set` | `callback` | Optional custom inline editor factory invoked before built-in editors. |
| `FilterTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the search query changes. |
| `LabelWidthChanged` | `Action<double>?` | `null` | `set` | `callback` | Invoked when the user finishes dragging or resets the column splitter. |
| `OnBrowseFile` | `Action<PropertyGridItem, Action<string>>?` | `null` | `set` | `callback` | Optional browse handler for FilePath rows without an item-level OnBrowse. |
| `OnReady` | `Action<PropertyGrid>?` | `null` | `set` | `callback` | Invoked once when the component is mounted for programmatic control or test inspection. |
| `PropertyChanged` | `Action<string, object>?` | `null` | `set` | `callback` | Invoked when any property value is edited or reset to its DefaultValue. |
| `SelectedKeyChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a property row is selected. |
| `SortModeChanged` | `Action<PropertyGridSortMode>?` | `null` | `set` | `callback` | Invoked when the sort mode changes. |
| `Validator` | `Func<PropertyGridItem, object, string>?` | `null` | `set` | `callback` | Optional global validation callback invoked for each property in addition to Validate. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSelectedKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only active selected key state exposed by the component. |
| `ActiveSortMode` | `PropertyGridSortMode` | `not extracted` | `get` | `read-only` | Read-only active sort mode state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of Build executions (remains constant during imperative splitter drags). |
| `CurrentLabelWidth` | `double` | `not extracted` | `get` | `read-only` | Read-only current label width state exposed by the component. |
| `ErrorCount` | `int` | `not extracted` | `get` | `read-only` | Read-only error count state exposed by the component. |
| `ProjectionCount` | `int` | `not extracted` | `get` | `read-only` | Read-only projection count state exposed by the component. |
| `RealizedRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only realized row count state exposed by the component. |
| `TotalMatchedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total matched count state exposed by the component. |
| `ValidationErrors` | `IReadOnlyDictionary<string, string>` | `not extracted` | `get` | `read-only` | Read-only validation errors state exposed by the component. |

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

### `PropertyGridDensity` (enum)

Density mode for PropertyGrid matching TKCode.Arc's Regular and Compact tokens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Regular` | `` | `0` |  |
| `Compact` | `` | `1` |  |

### `PropertyGridEditorContext` (record)

Context passed to CustomEditor when rendering a custom inline editor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Item` | `PropertyGridItem` | `` | Structured data supplied by the consuming application. |
| `Value` | `object?` | `` | Primary value carried by the model. |
| `IsReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsModified` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SetValue` | `Action<object>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ResetValue` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `PropertyGridItem` (record)

AOT-safe property descriptor for PropertyGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Kind` | `PropertyGridKind` | `` | Structured data supplied by the consuming application. |
| `Value` | `object?` | `` | Primary value carried by the model. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `DefaultValue` | `object?` | `` | Structured data supplied by the consuming application. |
| `Choices` | `IReadOnlyList<string>?` | `` | Collection data supplied by the consuming application. |
| `Min` | `double` | `` | Numeric value supplied by the consuming application. |
| `Max` | `double` | `` | Numeric value supplied by the consuming application. |
| `Step` | `double` | `` | Numeric value supplied by the consuming application. |
| `Unit` | `string?` | `` | Text data supplied by the consuming application. |
| `ReadOnly` | `bool` | `` | Disables all inline editors. |
| `TypeName` | `string?` | `` | Optional explicit type label displayed in the bottom description bar (e.g. `"Vector2"`, `"Color"`). |
| `EditorKey` | `string?` | `` | Optional custom editor key passed through PropertyGridEditorContext. |
| `Order` | `int` | `` | Optional display order within a category (default 0 preserves declaration order). |
| `Children` | `IReadOnlyList<PropertyGridItem>?` | `` | Optional nested sub-object or collection child property descriptors. |
| `DefaultExpanded` | `bool` | `` | When true, nested Children start expanded. |
| `Validate` | `Func<object, string>?` | `` | Optional validation callback returning an error message when invalid, or null when valid. |
| `FileFilter` | `string?` | `` | Optional file filter hint used by FilePath. |
| `OnBrowse` | `Func<string, string>?` | `` | Optional synchronous browse callback for FilePath. |

### `PropertyGridKind` (enum)

Editor control kind rendered by PropertyGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` |  |
| `Number` | `` | `1` |  |
| `Boolean` | `` | `2` |  |
| `Choice` | `` | `3` |  |
| `Color` | `` | `4` |  |
| `Slider` | `` | `5` |  |
| `ReadOnly` | `` | `6` | Disables all inline editors. |
| `SearchableChoice` | `` | `7` |  |
| `Date` | `` | `8` |  |
| `DateTime` | `` | `9` |  |
| `Flags` | `` | `10` |  |
| `FilePath` | `` | `11` |  |
| `List` | `` | `12` |  |

### `PropertyGridSortMode` (enum)

Row ordering mode for PropertyGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Categorized` | `` | `0` |  |
| `Alphabetical` | `` | `1` |  |

## Implementation notes

High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories &amp; nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering &amp; toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance. 100% NativeAOT-safe with zero reflection.

## Accessibility and interaction

- High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories &amp; nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering &amp; toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Motion

- High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories &amp; nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering &amp; toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes, instant search filtering, lazy collapsible categories &amp; nested child rows with rotating chevrons, reflection-free IPropertyGridSource / PropertyGridObjectBinding{T} support, validation callbacks with inline error rendering &amp; toolbar summary badge, toolbar Reset All button, imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot, keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive PropertyGrid

Categorized & Alphabetical sort modes, instant search, lazy collapsed categories, imperative zero-rebuild draggable label/value column splitter, typed inline editors, per-property modified dot + reset-to-default, keyboard row navigation, and live description bar — 100% NativeAOT-safe with zero reflection.

````csharp
new PropertyGrid
{
    Title = "Surface Inspector",
    Items =
    [
        new("title", "Title", PropertyGridKind.Text, "Arc Surface Card", "General", "Heading displayed inside the preview card.", DefaultValue: "Arc Surface Card"),
        new("visible", "Visible", PropertyGridKind.Boolean, true, "General", "Controls whether the preview card is shown.", DefaultValue: true),
        new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout", "Horizontal alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
        new("padding", "Padding", PropertyGridKind.Slider, 20.0, "Layout", "Inner spacing in logical pixels.", DefaultValue: 20.0, Min: 8, Max: 36, Step: 2, Unit: "px"),
        new("radius", "Corner radius", PropertyGridKind.Number, 16.0, "Appearance", "Panel corner radius.", DefaultValue: 16.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
        new("accent", "Accent tint", PropertyGridKind.Color, "#2F6BFF", "Appearance", "Hex color applied to the accent bar.", DefaultValue: "#2F6BFF"),
    ],
    PropertyChanged = (k, v) => Apply(k, v),
};
````

`.awaui` form:

````xml
<PropertyGrid Title="Surface Inspector" Items="@_items" PropertyChanged="Apply" />
````

### Custom editor factory & compact telemetry

Supply CustomEditor to inject domain-specific inline editors (such as a quick preset bar) alongside Compact read-only runtime metrics.

````csharp
new PropertyGrid
{
    Title = "Renderer Config",
    Density = PropertyGridDensity.Compact,
    CustomEditor = ctx => ctx.Item.EditorKey == "preset" ? BuildPresetPills(ctx) : null,
    Items = _rendererItems,
};
````

`.awaui` form:

````xml
<PropertyGrid Title="Renderer Config" Density="PropertyGridDensity.Compact" CustomEditor="ResolveEditor" Items="@_rendererItems" />
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.Extras/Editors/PropertyGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
