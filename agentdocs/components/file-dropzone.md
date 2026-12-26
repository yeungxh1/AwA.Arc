# File dropzone

> Dashed upload target with browse trigger and removable file list formatted with ArcFormatting.Bytes.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.FileDropzone`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/file-dropzone
- Canonical markdown: https://awaui.com/arc/components/file-dropzone.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/file-dropzone (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need dashed upload target with browse trigger and removable file list formatted with ArcFormatting.Bytes.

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
IReadOnlyList<DroppedFileInfo> files =
[
    new("design-tokens.json", 18_420, "application/json"),
    new("hero-preview.webp", 284_910, "image/webp"),
];

new FileDropzone
{
    Files = files,
    FilesChanged = next => files = next,
    Accept = ".json, .webp, .png, .pdf",
    Multiple = true,
    OnBrowseClick = () => AttachSampleFile(),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<FileDropzone Files="@_files.Value"
              FilesChanged="@(next => _files.Value = next)"
              Accept=".json, .webp, .svg, .pdf"
              Multiple="true"
              OnBrowseClick="@AttachSampleFile" />

@code {
    readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(
        new DroppedFileInfo[]
        {
            new("design-tokens.json", 18_420, "application/json"),
            new("hero-preview.webp", 284_910, "image/webp"),
        });
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accept` | `string?` | `null` | `set` | `configuration` | Accepted file extensions or MIME filter shown in the hint. |
| `Multiple` | `bool` | `true` | `set` | `configuration` | Allows accumulating multiple dropped files when true. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Secondary hint line displayed beneath the heading. |
| `Title` | `string?` | `null` | `set` | `configuration` | Custom dropzone heading text. |
| `Files` | `IReadOnlyList<DroppedFileInfo>?` | `null` | `set` | `data` | Controlled file list. Leave null for uncontrolled mode. |
| `FilesChanged` | `Action<IReadOnlyList<DroppedFileInfo>>?` | `null` | `set` | `callback` | Callback fired whenever files are dropped or removed. |
| `OnBrowseClick` | `Action?` | `null` | `set` | `callback` | Shows a Browse files button and handles drop area clicks. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DroppedFileInfo` (record)

Metadata describing a file selected or dropped into a FileDropzone.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `SizeBytes` | `long` | `` | Numeric value supplied by the consuming application. |
| `ContentType` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Dashed Arc file dropzone supporting drag-and-drop, browse action, and a removable selected file list.

State accepted formats and file limits in Accept or Subtitle up front so users know what the drop target expects before dragging.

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

### Upload

Drag-and-drop upload surface with browse handler, ArcFormatting.Bytes size display, and per-file removal.

````csharp
IReadOnlyList<DroppedFileInfo> files =
[
    new("design-tokens.json", 18_420, "application/json"),
    new("hero-preview.webp", 284_910, "image/webp"),
];

new FileDropzone
{
    Files = files,
    FilesChanged = next => files = next,
    Accept = ".json, .webp, .png, .pdf",
    Multiple = true,
    OnBrowseClick = () => AttachSampleFile(),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<FileDropzone Files="@_files.Value"
              FilesChanged="@(next => _files.Value = next)"
              Accept=".json, .webp, .svg, .pdf"
              Multiple="true"
              OnBrowseClick="@AttachSampleFile" />

@code {
    readonly State<IReadOnlyList<DroppedFileInfo>> _files = new(
        new DroppedFileInfo[]
        {
            new("design-tokens.json", 18_420, "application/json"),
            new("hero-preview.webp", 284_910, "image/webp"),
        });
}
````

### Single file

Set Multiple = false and custom heading copy for single-document uploads such as signed agreements.

````csharp
new FileDropzone
{
    Multiple = false,
    Accept = ".pdf",
    Title = "Upload signed agreement",
    Subtitle = "Single PDF document up to 10 MB",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<FileDropzone Multiple="false"
              Accept=".pdf"
              Title="Upload signed agreement"
              Subtitle="Single PDF document up to 10 MB" />
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.Extras/Editors/FileDropzone.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
