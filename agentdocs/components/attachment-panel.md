# Attachment panel

> Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.AttachmentPanel`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/attachment-panel
- Canonical markdown: https://awaui.com/arc/components/attachment-panel.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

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
new AttachmentPanel
{
    DefaultItems = items,
    GroupByCategory = true,
    ShowCategoryFilter = true,
    ShowViewToggle = true,
    OnCancelUpload = item => Cancel(item),
    OnRetryUpload = item => Retry(item),
    OnRename = (item, nextName) => Rename(item, nextName),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accept` | `string?` | `null` | `set` | `configuration` | Accepted format hint displayed inside the dropzone (e.g. `".pdf, .png, .xlsx"`). |
| `CategoryFilter` | `string?` | `null` | `set` | `configuration` | Controlled active category filter (`"All"` or empty shows every category). |
| `DefaultCategoryFilter` | `string` | `"All"` | `set` | `configuration` | Initial uncontrolled category filter. |
| `DefaultViewMode` | `AttachmentViewMode` | `AttachmentViewMode.List` | `set` | `configuration` | Initial uncontrolled view mode (default List). |
| `EmptyText` | `string` | `"No attachments yet."` | `set` | `configuration` | Empty state message displayed when no attachments match. |
| `EnableInlinePreview` | `bool` | `true` | `set` | `configuration` | When true (default), allows expanding inline preview for items with preview data when clicked. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Optional panel-level error message displayed as an error state banner. |
| `GroupByCategory` | `bool` | `false` | `set` | `configuration` | Groups visible items beneath category headings. |
| `Multiple` | `bool` | `true` | `set` | `configuration` | Allows selecting or dropping multiple files (default true). |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | When true, disables adding, renaming, canceling, retrying, and deleting items. |
| `ShowCategoryFilter` | `bool` | `true` | `set` | `configuration` | Displays category filter chips. |
| `ShowDropzone` | `bool` | `true` | `set` | `configuration` | Shows the upload dropzone target. |
| `ShowViewToggle` | `bool` | `true` | `set` | `configuration` | Shows the List / Thumbnail view toggle in the header (default true). |
| `Title` | `string` | `"Attachments"` | `set` | `configuration` | Panel heading text (default `"Attachments"`). |
| `ViewMode` | `AttachmentViewMode?` | `null` | `set` | `configuration` | Controlled view layout mode (List or Thumbnail). |
| `Categories` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional explicit category order for filter chips. Auto-derived from items when omitted. |
| `DefaultItems` | `IReadOnlyList<AttachmentItem>?` | `null` | `set` | `data` | Initial attachment list used in uncontrolled mode. |
| `Items` | `IReadOnlyList<AttachmentItem>?` | `null` | `set` | `data` | Controlled attachment list. Leave null for uncontrolled mode. |
| `CategoryFilterChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when the active category filter changes. |
| `ItemsChanged` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | `set` | `callback` | Callback invoked whenever the attachment list changes (add, rename, delete, cancel, retry). |
| `OnBrowseClick` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks the browse button or dropzone area. |
| `OnCancelUpload` | `Action<AttachmentItem>?` | `null` | `set` | `callback` | Invoked when the user cancels an in-flight upload. |
| `OnDelete` | `Action<AttachmentItem>?` | `null` | `set` | `callback` | Invoked when the user deletes an attachment. |
| `OnDownload` | `Action<AttachmentItem>?` | `null` | `set` | `callback` | Invoked when the user clicks Download for an attachment. |
| `OnFilesAdded` | `Action<IReadOnlyList<AttachmentItem>>?` | `null` | `set` | `callback` | Invoked when new files are dropped onto the panel. |
| `OnPreview` | `Action<AttachmentItem>?` | `null` | `set` | `callback` | Invoked when the user requests preview of an attachment. |
| `OnRename` | `Action<AttachmentItem, string>?` | `null` | `set` | `callback` | Invoked when the user confirms renaming an attachment. |
| `OnRetryError` | `Action?` | `null` | `set` | `callback` | Optional callback invoked when clicking Retry on the panel-level error state. |
| `OnRetryUpload` | `Action<AttachmentItem>?` | `null` | `set` | `callback` | Invoked when the user retries a failed or canceled upload. |
| `ViewModeChanged` | `Action<AttachmentViewMode>?` | `null` | `set` | `callback` | Callback invoked when the user switches between List and Thumbnail view. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AttachmentItem` (record)

Immutable descriptor representing one attachment inside AttachmentPanel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `SizeBytes` | `long` | `` | Numeric value supplied by the consuming application. |
| `ContentType` | `string?` | `` | Text data supplied by the consuming application. |
| `Category` | `string?` | `` | Text data supplied by the consuming application. |
| `Status` | `AttachmentStatus` | `` | Structured data supplied by the consuming application. |
| `Progress` | `double` | `` | Numeric value supplied by the consuming application. |
| `ErrorMessage` | `string?` | `` | Text data supplied by the consuming application. |
| `Url` | `string?` | `` | Text data supplied by the consuming application. |
| `UploadedAt` | `string?` | `` | Text data supplied by the consuming application. |
| `Thumbnail` | `Bitmap?` | `` | Structured data supplied by the consuming application. |
| `PreviewText` | `string?` | `` | Text data supplied by the consuming application. |
| `PreviewNode` | `Node?` | `` | Structured data supplied by the consuming application. |
| `ResolvedCategory` | `string` | `` | Text data supplied by the consuming application. |
| `HasInlinePreview` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AttachmentStatus` (enum)

Upload lifecycle state for an AttachmentItem.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pending` | `` | `0` |  |
| `Uploading` | `` | `1` |  |
| `Uploaded` | `` | `2` |  |
| `Failed` | `` | `3` |  |
| `Canceled` | `` | `4` |  |

### `AttachmentViewMode` (enum)

Presentation layout mode for AttachmentPanel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `List` | `` | `0` |  |
| `Thumbnail` | `` | `1` |  |

## Implementation notes

Reusable multi-file attachment manager extending FileDropzone conventions with per-file upload progress, cancel/retry hooks, list vs thumbnail view toggle, category grouping/filtering, inline rename, download, delete, inline or callback preview, and empty/error states. 100% NativeAOT-safe.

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

### Grouped attachment manager

Toggle list vs thumbnail views, filter by category, preview documents inline, rename, cancel, retry, and delete.

````csharp
new AttachmentPanel
{
    DefaultItems = items,
    GroupByCategory = true,
    ShowCategoryFilter = true,
    ShowViewToggle = true,
    OnCancelUpload = item => Cancel(item),
    OnRetryUpload = item => Retry(item),
    OnRename = (item, nextName) => Rename(item, nextName),
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.Extras/Editors/AttachmentPanel.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
