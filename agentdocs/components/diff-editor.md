# Diff editor

> Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.DiffEditor`
- Install package: `AwAUI.Arc.Editor.Controls`
- Gallery: https://awaui.com/arc/studio/diff-editor
- Canonical markdown: https://awaui.com/arc/components/diff-editor.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/diff-editor (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc;

new DiffEditor
{
    OriginalText = beforeText,
    ModifiedText = afterText,
    LanguageId = "csharp",
    RenderSideBySide = true,
    HideUnchangedRegions = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `FontSize` | `double` | `13.5` | `set` | `configuration` | Controls the font size setting. |
| `HideUnchangedRegions` | `bool` | `false` | `set` | `configuration` | Collapses long unchanged spans to expandable regions. |
| `IgnoreTrimWhitespace` | `bool` | `true` | `set` | `configuration` | Ignores leading/trailing whitespace differences. |
| `InlineStyle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's inline style content. |
| `IsReadOnly` | `bool` | `false` | `set` | `configuration` | Controls whether the component is in the read only state. |
| `LanguageId` | `string` | `"plaintext"` | `set` | `configuration` | Text value controlling the component's language id content. |
| `ModifiedText` | `string` | `""` | `set` | `configuration` | Editable modified text. |
| `OriginalText` | `string` | `""` | `set` | `configuration` | Read-only baseline text. |
| `RenderSideBySide` | `bool` | `true` | `set` | `configuration` | Toggles aligned side-by-side panes vs. inline removed-line zones. |
| `OnDiffComputed` | `Action<DiffComputedEventArgs>?` | `null` | `set` | `callback` | Invoked when the diff computed event occurs; inspect the delegate signature for its event payload. |
| `OnModifiedTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after modified text changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<DiffEditor>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DiffComputedEventArgs` (class)

What DiffComputed reports: the size of the diff that was just computed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ChangeCount` | `int` | `` | The number of changes (runs of changed lines). |
| `InsertedLineCount` | `int` | `` | The number of lines of the modified text that are new or changed. |
| `RemovedLineCount` | `int` | `` | The number of lines of the original text that were removed or changed. |
| `MovedBlockCount` | `int` | `` | The number of blocks of lines that moved. |
| `IsIdentical` | `bool` | `` | Whether the two texts are the same, character for character. |
| `HitTimeout` | `bool` | `` | Whether the computation ran out of time; the diff is then an approximation. |

## Implementation notes

Full Monaco-parity DiffEditor control for AwAUI: side-by-side (aligned dual CodeEditors with synchronized scrolling, moved-blocks visual connector strip, gutter +/− indicators, revert-hunk arrows, collapsed unchanged regions, and diff overview ruler) AND inline mode (single editor with deleted-lines view zones), plus `F7` / `Shift+F7` change navigation and live debounced recomputation on edits.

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

### Preview

Monaco-architecture diff viewer with synchronized side-by-side panes, inline removed-line view zones, collapsed unchanged regions, F7 navigation, and single-click hunk revert.

````csharp
using AwA.Arc;

new DiffEditor
{
    OriginalText = beforeText,
    ModifiedText = afterText,
    LanguageId = "csharp",
    RenderSideBySide = true,
    HideUnchangedRegions = false,
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](https://awaui.com/arc/components/attachment-panel.md): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source and validation

- `src/AwA.Arc.Editor.Controls/DiffEditor/DiffEditor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
