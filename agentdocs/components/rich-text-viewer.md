# Rich text viewer

> Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.RichTextEditor.RichTextViewer`
- Install package: `AwAUI.Arc.RichTextEditor`
- Gallery: https://awaui.com/arc/studio/rich-text-viewer
- Canonical markdown: https://awaui.com/arc/components/rich-text-viewer.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.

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
using AwA.Arc.RichTextEditor;

ArcRichTextEditorControls.Register();
new RichTextViewer
{
    Markdown = "# Release Notes\n\nRead-only **rich text**.",
    ShowCodeCopyButton = true,
    OnCodeCopy = code => CopyToClipboard(code),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Document` | `RichTextDocument?` | `null` | `set` | `configuration` | Structured document (takes precedence over Markdown, Html, and Json). |
| `Html` | `string?` | `null` | `set` | `configuration` | Optional HTML input parsed into a RichTextDocument when Document and Markdown are null. |
| `Json` | `string?` | `null` | `set` | `configuration` | Optional JSON input parsed via RichTextJsonConverter when higher-precedence inputs are null. |
| `Markdown` | `string?` | `null` | `set` | `configuration` | Optional Markdown input parsed into a RichTextDocument when Document is null. |
| `ShowCodeCopyButton` | `bool` | `true` | `set` | `configuration` | Displays a copy button in code block headers. |
| `OnCodeCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a code block copy button is clicked. |
| `OnLinkClick` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a link inside the document is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional additional Tailwind classes merged onto the viewer root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ResolvedDocument` | `RichTextDocument` | `not extracted` | `get` | `read-only` | Read-only resolved document state exposed by the component. |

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

Lightweight, read-only renderer for RichTextDocument (or Markdown/HTML/JSON input). Intentionally allocates zero editing infrastructure: no RichTextEditorEngine, no RichTextEditorSurface, no `TextInputClient`, no caret blink timer, and no undo history.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Lightweight read-only renderer for RichTextDocument, Markdown, HTML, and JSON with zero editing engine overhead.
- Lightweight, read-only renderer for RichTextDocument (or Markdown/HTML/JSON input).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Read-only Markdown rendering

Renders rich document blocks without allocating RichTextEditorEngine or undo/caret infrastructure.

````csharp
using AwA.Arc.RichTextEditor;

ArcRichTextEditorControls.Register();
new RichTextViewer
{
    Markdown = "# Release Notes\n\nRead-only **rich text**.",
    ShowCodeCopyButton = true,
    OnCodeCopy = code => CopyToClipboard(code),
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.RichTextEditor/Components/RichTextViewer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
