# Rich text editor

> Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.RichTextEditor.RichTextEditor`
- Install package: `AwAUI.Arc.RichTextEditor`
- Gallery: https://awaui.com/arc/studio/rich-text-editor
- Canonical markdown: https://awaui.com/arc/components/rich-text-editor.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.RichTextEditor
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.RichTextEditor.ArcRichTextEditorControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new RichTextEditor
{
    Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
    ShowToolbar = true,
    ShowFloatingToolbar = true,
    ShowBlockHandles = true,
    ShowStatusBar = true,
    OnContentChanged = args => SyncExport(args.Markdown),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | `set` | `configuration` | Controlled or initial immutable structured document. |
| `Html` | `string?` | `null` | `set` | `configuration` | Initial or synced HTML document converted via RichTextHtmlConverter. |
| `Markdown` | `string?` | `null` | `set` | `configuration` | Initial or synced Markdown document converted via RichTextMarkdownConverter. |
| `Placeholder` | `string?` | `"Type '/' for commands, or start writing..."` | `set` | `configuration` | Placeholder displayed in empty paragraphs. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Disables editing interactions and hides editing chrome. |
| `ShowBlockHandles` | `bool` | `true` | `set` | `configuration` | Shows the left-gutter hover handle for turning, reordering, or deleting blocks. |
| `ShowFloatingToolbar` | `bool` | `true` | `set` | `configuration` | Shows the selection-anchored floating bubble formatting toolbar. |
| `ShowStatusBar` | `bool` | `true` | `set` | `configuration` | Displays active block kind and tabular word/character/block counts. |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Shows the top formatting, color, alignment, and block-type toolbar. |
| `OnCodeCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a code block's copy button is clicked. |
| `OnContentChanged` | `Action<RichTextContentChangedEventArgs>?` | `null` | `set` | `callback` | Raised on every document mutation for live Markdown/HTML preview sync. |
| `OnMarkdownChanged` | `Action<string>?` | `null` | `set` | `callback` | Convenience callback invoked with serialized Markdown whenever content changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root editor shell. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Engine` | `RichTextEditorEngine` | `—` | `get` | `read-only` | Underlying headless editing engine with undo/redo, find/replace, clipboard, and table mutations. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RichTextAlignment` (enum)

Horizontal text alignment for a RichTextBlock or table column.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `End` | `` | `2` |  |

### `RichTextBlock` (class)

An immutable block within a RichTextDocument: paragraph, heading, quote, list item, task item, fenced code block, horizontal rule, table, or image.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Kind` | `RichTextBlockKind` | `` | Structured data supplied by the consuming application. |
| `Runs` | `ImmutableArray<RichTextRun>` | `` | Collection data supplied by the consuming application. |
| `Language` | `string?` | `` | Text data supplied by the consuming application. |
| `IsChecked` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IndentLevel` | `int` | `` | Numeric value supplied by the consuming application. |
| `Alignment` | `RichTextAlignment` | `` | Structured data supplied by the consuming application. |
| `TableRows` | `ImmutableArray<RichTextTableRow>` | `` | Collection data supplied by the consuming application. |
| `ImageSrc` | `string?` | `` | Text data supplied by the consuming application. |
| `ImageAlt` | `string?` | `` | Text data supplied by the consuming application. |
| `PlainText` | `string` | `` | Plain text content of the block. |
| `Length` | `int` | `` | UTF-16 length of the block's inline text runs (0 for atomic/table blocks). |
| `IsListItem` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsHeading` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsAtomic` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsTextual` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `RichTextBlockKind` (enum)

Supported block kinds in a RichTextDocument.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Paragraph` | `` | `0` |  |
| `Heading1` | `` | `1` |  |
| `Heading2` | `` | `2` |  |
| `Heading3` | `` | `3` |  |
| `BlockQuote` | `` | `4` |  |
| `BulletListItem` | `` | `5` |  |
| `OrderedListItem` | `` | `6` |  |
| `TaskListItem` | `` | `7` |  |
| `CodeBlock` | `` | `8` |  |
| `HorizontalRule` | `` | `9` |  |
| `Table` | `` | `10` |  |
| `Image` | `` | `11` |  |

### `RichTextContentChangedEventArgs` (class)

Event payload raised when the editor document content changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Document` | `RichTextDocument` | `` | Structured data supplied by the consuming application. |
| `PlainText` | `string` | `` | Text data supplied by the consuming application. |
| `Markdown` | `string` | `` | Text data supplied by the consuming application. |
| `Html` | `string` | `` | Text data supplied by the consuming application. |

### `RichTextDocument` (class)

Immutable block-based rich text document. Always contains at least one block.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Blocks` | `ImmutableArray<RichTextBlock>` | `` | Collection data supplied by the consuming application. |
| `BlockCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `PlainText` | `string` | `` | Returns all blocks concatenated as plain text separated by newlines. |
| `WordCount` | `int` | `` | Counts whitespace-delimited words across all blocks. |
| `CharacterCount` | `int` | `` | Counts total characters across all block text. |

## Implementation notes

Full-featured WYSIWYG Rich Text Editor component for AwAUI powered by a direct-drawing DrawingSurface writing canvas (RichTextEditorSurface) with live inline formatting, Monarch syntax-highlighted code blocks, interactive resizable tables, floating selection toolbar, caret-anchored slash commands, left-gutter block handles, native IME &amp; Markdown input rules, find &amp; replace, and Markdown/HTML round-trip serialization.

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

## Examples

### WYSIWYG Canvas Rich Text Editor

Direct-drawing Writing Surface with live inline formatting, floating selection toolbar, slash commands ('/'), left-gutter block handles, Monarch syntax-highlighted editable code blocks, resizable interactive tables, and live Markdown / HTML export.

````csharp
new RichTextEditor
{
    Markdown = "# Release Notes\n\nBuilt with **AwAUI** and *Arc* tokens.",
    ShowToolbar = true,
    ShowFloatingToolbar = true,
    ShowBlockHandles = true,
    ShowStatusBar = true,
    OnContentChanged = args => SyncExport(args.Markdown),
};
````

### Docs-style minimal surface (floating toolbar + slash commands)

Hide the top toolbar for a clean Notion/Arc Docs surface: select text for the floating bubble bar, hover any block for the left-gutter handle, or type '/' and Markdown prefixes (# , - , [] , > , ```).

````csharp
new RichTextEditor
{
    ShowToolbar = false,
    ShowStatusBar = false,
    ShowFloatingToolbar = true,
    ShowBlockHandles = true,
    Html = "<h2>Launch checklist</h2><p>Select text for <strong>bold</strong> and <mark>highlight</mark>.</p>",
};
````

### Read-only rendered document

Set ReadOnly = true to display rich formatted documents, syntax-highlighted code blocks, and tables without editing chrome.

````csharp
new RichTextEditor { ReadOnly = true, Markdown = sampleMarkdown };
````

## Related

- [Dock layout](https://awaui.com/arc/components/dock-layout.md): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](https://awaui.com/arc/components/ribbon.md): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](https://awaui.com/arc/components/workflow-canvas.md): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [DataGrid (Spreadsheet)](https://awaui.com/arc/components/spreadsheet-grid.md): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](https://awaui.com/arc/components/a2ui-surface.md): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source and validation

- `src/AwA.Arc.RichTextEditor/Components/RichTextEditor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
