# Markdown

> Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.Markdown`
- Install package: `AwAUI.Arc.Markdown`
- Gallery: https://awaui.com/arc/studio/markdown
- Canonical markdown: https://awaui.com/arc/components/markdown.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/markdown (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use to render streaming or static Markdown with GFM, code highlighting, diagrams, and math support.

### Do not use this when
- Use rich-text-editor for editing rich documents and code-editor for editing source code.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Markdown
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
// This package does not expose an additional public control registrar;
// its Arc integration is self-contained or module-initialized.

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

var stream = new MarkdownStream(
    reveal: StreamRevealOptions.SoftEdge(
        edgeChars: 18,
        tint: 0.85,
        hueDegrees: 140,
        unit: StreamRevealUnit.Letter,
        charsPerSecond: 110));

new Markdown { Stream = stream };
stream.Push("The lighthouse had not been lit in forty years...");
stream.Complete();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BlockSpacing` | `double` | `12` | `set` | `configuration` | Controls the block spacing setting. |
| `FontSize` | `double` | `14` | `set` | `configuration` | Controls the font size setting. |
| `ImageBaseUri` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's image base uri content. |
| `ImageMaxSize` | `Size?` | `null` | `set` | `configuration` | Controls the image max size setting. |
| `InlineStyle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's inline style content. |
| `IsPaced` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the paced state. |
| `IsTaskInteractionEnabled` | `bool` | `false` | `set` | `configuration` | Controls whether the component is in the task interaction enabled state. |
| `LineHeight` | `double` | `NaN` | `set` | `configuration` | Controls the line height setting. |
| `OpensLinks` | `bool` | `true` | `set` | `configuration` | Opens safe clicked URLs via the host launcher. |
| `RevealFadeDuration` | `TimeSpan?` | `null` | `set` | `configuration` | Controls the reveal fade duration setting. |
| `RevealFadeInReducedMotion` | `bool` | `true` | `set` | `configuration` | Controls the reveal fade in reduced motion behavior or state. |
| `Services` | `MarkdownServices?` | `null` | `set` | `configuration` | Optional plugins (MermaidPlugin, RaTeXPlugin, MarkdownHighlightPlugin) and link/image policies. |
| `ShowStreamCaret` | `bool` | `true` | `set` | `configuration` | Shows or hides the breathing stream caret at the active tail. |
| `Stream` | `MarkdownStream?` | `null` | `set` | `configuration` | Live incremental stream with pacing and reveal effects. |
| `StreamReveal` | `StreamRevealOptions?` | `null` | `set` | `configuration` | Configures reveal effect (Fade, SoftEdge, Decode, PixelTrail, BlurIn, Rise), pacing unit (Letter, Word, Phrase), and speed for Append() streams. |
| `StyleOverride` | `MarkdownStyle?` | `null` | `set` | `configuration` | Controls the style override setting. |
| `Text` | `string?` | `""` | `set` | `configuration` | Markdown content to render. |
| `UseMonarchHighlighting` | `bool` | `true` | `set` | `configuration` | Enables built-in 89-language Monarch syntax coloring for fenced code blocks. |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured font family data consumed by the component. |
| `MonospaceFontFamily` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured monospace font family data consumed by the component. |
| `Leading` | `double` | `1.6` | `set` | `slot` | Content slot for leading. |
| `OnDocumentReady` | `Action?` | `null` | `set` | `callback` | Invoked when the document ready event occurs; inspect the delegate signature for its event payload. |
| `OnLinkClicked` | `Action<LinkClickedEventArgs>?` | `null` | `set` | `callback` | Invoked when the link clicked event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<Markdown>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSearchChanged` | `Action?` | `null` | `set` | `callback` | Invoked after search changes; inspect the delegate signature for the updated value or event payload. |
| `OnSelectionChanged` | `Action?` | `null` | `set` | `callback` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `OnTaskToggleRequested` | `Action<TaskToggleRequestedEventArgs>?` | `null` | `set` | `callback` | Invoked when the task toggle requested event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `CurrentMatchIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current match index state exposed by the component. |
| `HasSelection` | `bool` | `not extracted` | `get` | `read-only` | Read-only has selection state exposed by the component. |
| `IsDocumentReady` | `bool` | `not extracted` | `get` | `read-only` | Read-only is document ready state exposed by the component. |
| `IsStreaming` | `bool` | `not extracted` | `get` | `read-only` | Read-only is streaming state exposed by the component. |
| `MatchCount` | `int` | `not extracted` | `get` | `read-only` | Read-only match count state exposed by the component. |
| `View` | `MarkdownView?` | `not extracted` | `get` | `read-only` | Read-only view state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `MarkdownView`

Full type: `StreamMark.AwAUI.MarkdownView`

渲染单个 Markdown 文档（非虚拟化，高度随内容增长）。 支持静态 Markdown 文本、增量 Document 与流式 Stream， 以及选区、查找、目录/锚点/源码同步导航、阅读锚点、全文无闪烁刷新 RefreshMarkdown、交互式任务复选框与右键菜单。

No public Arc-declared properties were extracted for this composition part.

## Implementation notes

Arc-styled Markdown component backed by MarkdownView (StreamMark). Supports static text, incremental MarkdownStream streaming (or convenience Append/Complete), reactive Arc theme tokens, Monarch/custom code highlighting, outline &amp; anchor navigation, search, selection &amp; clipboard copy, reading-anchor preservation on RefreshMarkdown, interactive task toggles, and link launching.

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

### Streaming Reveal Playground

Interactive playground for StreamMark's 5 streaming reveal effects (Soft edge, Decode, Pixel trail, Blur in, Rise) with Letter / Word / Phrase pacing units, live parameter sliders, and EN/中文 switching.

````csharp
using AwA.Arc;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

var stream = new MarkdownStream(
    reveal: StreamRevealOptions.SoftEdge(
        edgeChars: 18,
        tint: 0.85,
        hueDegrees: 140,
        unit: StreamRevealUnit.Letter,
        charsPerSecond: 110));

new Markdown { Stream = stream };
stream.Push("The lighthouse had not been lit in forty years...");
stream.Complete();
````

### Full Markdown Preview

Self-drawn streaming Markdown powered by StreamMark with GFM tables, alerts, unified diff blocks, Monarch syntax coloring, native SVG Mermaid diagrams, and KaTeX/RaTeX math rendering.

````csharp
using AwA.Arc;
using StreamMark.AwAUI.Extensions;
using StreamMark.Mermaid;
using StreamMark.RaTeX;

new Markdown
{
    Text = markdownSource,
    Services = new MarkdownServices
    {
        Plugins = [new MermaidPlugin(), new RaTeXPlugin()],
    },
};
````

## Related

- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](https://awaui.com/arc/components/attachment-panel.md): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source and validation

- `src/AwA.Arc.Markdown/Markdown.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
