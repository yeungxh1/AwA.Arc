# Signature pad

> Freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.SignaturePad`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/signature-pad
- Canonical markdown: https://awaui.com/arc/components/signature-pad.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/signature-pad (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear.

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
new SignaturePad
{
    Width = 420f,
    Height = 160f,
    StrokeWidth = 2.5f,
    OnChanged = () => Console.WriteLine("Signature updated"),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<SignaturePad Width="420"
              Height="160"
              StrokeWidth="2.5"
              OnChanged="@OnSignatureChanged" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Data` | `SignatureData?` | `null` | `set` | `configuration` | Optional signature data bound for declarative import / read-only replay. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables drawing and editing controls. |
| `Height` | `float` | `160` | `set` | `configuration` | Canvas height in logical pixels. |
| `PressureSensitive` | `bool` | `true` | `set` | `configuration` | Enables pen pressure-sensitive stroke width modulation (default true). |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Read-only replay/echo mode that renders imported signature data without editing controls. |
| `ShowReplayButton` | `bool` | `true` | `set` | `configuration` | Shows a Replay button in read-only mode when strokes are present (default true). |
| `StrokeWidth` | `float` | `2.5` | `set` | `configuration` | Freehand ink stroke width in logical pixels. |
| `Width` | `float` | `420` | `set` | `configuration` | Canvas width in logical pixels. |
| `OnChanged` | `Action?` | `null` | `set` | `callback` | Invoked when strokes are drawn, undone, or cleared. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `IsEmpty` | `bool` | `true` | `get` | `read-only` | Read-only flag indicating whether the canvas has ink. |
| `IsReplaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is replaying state exposed by the component. |
| `StrokeCount` | `int` | `0` | `get` | `read-only` | Read-only count of committed strokes. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SignatureData` (record)

Portable, reflection-free signature stroke payload for import/export and read-only replay.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Width` | `float` | `` | Numeric value supplied by the consuming application. |
| `Height` | `float` | `` | Numeric value supplied by the consuming application. |
| `StrokeWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `Strokes` | `IReadOnlyList<SignatureStroke>` | `` | Collection data supplied by the consuming application. |

### `SignatureStroke` (record)

One completed freehand stroke stored by SignaturePad.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Points` | `IReadOnlyList<SignaturePoint>` | `` | Collection data supplied by the consuming application. |
| `BaseWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `HasPressure` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Freehand vector signature pad rendered on a retained DrawingSurface with smooth quadratic curves, pen pressure-sensitive stroke width, Undo/Redo stacks, Disabled &amp; ReadOnly replay/echo modes, stroke data import/export, and pure-C# SVG &amp; PNG export.

Keep the signature pad at least 320px wide so mouse, trackpad, and stylus strokes feel natural above the dashed signing baseline.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Freehand vector drawing pad rendered via PaintSurface + DrawingContext with undo and clear.
- Freehand vector signature pad rendered on a retained DrawingSurface with smooth quadratic curves, pen pressure-sensitive stroke width, Undo/Redo stacks, Disabled &amp; ReadOnly replay/echo modes, stroke data import/export, and pure-C# SVG &amp; PNG export.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Sign

Draw freehand quadratic-smoothed strokes directly on PaintSurface with Undo, Clear, and adjustable nib weight.

````csharp
new SignaturePad
{
    Width = 420f,
    Height = 160f,
    StrokeWidth = 2.5f,
    OnChanged = () => Console.WriteLine("Signature updated"),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<SignaturePad Width="420"
              Height="160"
              StrokeWidth="2.5"
              OnChanged="@OnSignatureChanged" />
````

### Ink and compact approval pad

Adjust Width, Height, and StrokeWidth to embed a fine-nib signature field inside approval cards.

````csharp
new SignaturePad
{
    Width = 320f,
    Height = 120f,
    StrokeWidth = 1.8f,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<SignaturePad Width="320" Height="120" StrokeWidth="1.8" />
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.Extras/Editors/SignaturePad.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
