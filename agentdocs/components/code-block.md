# Code block

> Monospace code viewer with filename/language header, line numbers and copy confirmation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Tables`
- Class: `AwA.Arc.CodeBlock`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/code-block
- Canonical markdown: https://awaui.com/arc/components/code-block.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/code-block (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need monospace code viewer with filename/language header, line numbers and copy confirmation.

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
new CodeBlock
{
    FileName = "ArcSetup.cs",
    Language = "csharp",
    Code = "ArcTheme.Apply(t => t.Dark().Accent(ArcAccentPreset.Violet));",
    ShowLineNumbers = true,
    ShowCopyButton = true,
    OnCopy = text => CopyToClipboard(text),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<CodeBlock FileName="TelemetryCard.awaui"
           Language="awaui"
           ShowLineNumbers="true"
           ShowCopyButton="true"
           Code="@_source"
           OnCopy="@HandleCopy" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Code` | `string` | `""` | `set` | `configuration` | Source code string split into monospace lines. |
| `FileName` | `string?` | `null` | `set` | `configuration` | Optional filename shown with a FileCode icon in the header. |
| `Language` | `string?` | `null` | `set` | `configuration` | Optional language badge displayed in the header bar. |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Renders the Copy button with timed Copied confirmation. |
| `ShowLineNumbers` | `bool` | `true` | `set` | `configuration` | Displays a tabular-nums line number gutter. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked with the Code payload when the user clicks Copy. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Framed code display surface with optional filename/language header bar, line number gutter, and copy action button with timed check-mark confirmation.

Include FileName for multi-line source files and turn off ShowLineNumbers for single-line shell install commands.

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

### Default

Framed monospace viewer with file badge, language pill, tabular line number gutter, and animated copy confirmation.

````csharp
new CodeBlock
{
    FileName = "ArcSetup.cs",
    Language = "csharp",
    Code = "ArcTheme.Apply(t => t.Dark().Accent(ArcAccentPreset.Violet));",
    ShowLineNumbers = true,
    ShowCopyButton = true,
    OnCopy = text => CopyToClipboard(text),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<CodeBlock FileName="TelemetryCard.awaui"
           Language="awaui"
           ShowLineNumbers="true"
           ShowCopyButton="true"
           Code="@_source"
           OnCopy="@HandleCopy" />
````

### Minimal command bar

Disable line numbers for single-line CLI commands while preserving one-click copy feedback.

````csharp
new CodeBlock
{
    Language = "bash",
    ShowLineNumbers = false,
    Code = "dotnet add package AwAUI.Arc",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<CodeBlock Language="bash"
           ShowLineNumbers="false"
           Code="dotnet add package AwAUI.Arc" />
````

## Related

- [Table](https://awaui.com/arc/components/table.md): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](https://awaui.com/arc/components/tree-table.md): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](https://awaui.com/arc/components/reorderable-list.md): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](https://awaui.com/arc/components/filter-toolbar.md): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](https://awaui.com/arc/components/text-filter-box.md): Compact text filter input with cycling string comparison operator pill.

## Source and validation

- `src/AwA.Arc.Primitives/Tables/CodeBlock.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
