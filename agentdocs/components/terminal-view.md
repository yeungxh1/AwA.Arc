# Terminal

> High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media & 3D`
- Class: `AwA.Arc.Terminal.TerminalView`
- Install package: `AwAUI.Arc.Terminal`
- Gallery: https://awaui.com/arc/studio/terminal-view
- Canonical markdown: https://awaui.com/arc/components/terminal-view.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need high-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Terminal
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Terminal.ArcTerminalControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var vt = new ManagedVtBackend(columns: 78, rows: 16);
vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");
new TerminalView { Backend = vt, ShowHeader = true, Width = 760f, Height = 340f };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowOsc52ClipboardWrite` | `bool` | `true` | `set` | `configuration` | When (default), OSC 52 clipboard write payloads are written to Clipboard. |
| `Backend` | `ITerminalBackend?` | `null` | `set` | `configuration` | Terminal engine (e.g. ManagedVtBackend or PTY bridge). |
| `BoldIsBright` | `bool` | `false` | `set` | `configuration` | Controls the bold is bright behavior or state. |
| `CursorBarWidth` | `float` | `2` | `set` | `configuration` | Controls the cursor bar width setting. |
| `CursorBlink` | `TerminalCursorBlink` | `TerminalCursorBlink.Program` | `set` | `configuration` | Selects the cursor blink mode or option. |
| `CursorTextColor` | `Color?` | `null` | `set` | `configuration` | Controls the cursor text color setting. |
| `CustomGlyphs` | `bool` | `true` | `set` | `configuration` | Controls the custom glyphs behavior or state. |
| `EnableClipboardShortcuts` | `bool` | `true` | `set` | `configuration` | Enables built-in clipboard shortcuts using Clipboard (`Cmd+C`/`Cmd+V` on macOS; `Ctrl+Shift+C`/`Ctrl+Shift+V` on Windows/Linux). |
| `FillContainer` | `bool` | `false` | `set` | `configuration` | When (or when Width/Height is NaN or &lt;= 0), expands the terminal surface to fill its parent container dynamically. |
| `FontFamily` | `string` | `"ui-monospace, SFMono-Regular, Menlo, monospace"` | `set` | `configuration` | Text value controlling the component's font family content. |
| `FontSize` | `float` | `13` | `set` | `configuration` | Controls the font size setting. |
| `ForwardBackendOutput` | `bool` | `false` | `set` | `configuration` | When , protocol replies raised by an externally provided Backend via OutputReady are forwarded to OnData. Replies from the internally owned default backend are always forwarded. |
| `Height` | `float` | `400` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `ImeCompositionText` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's ime composition text content. |
| `IsFocused` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the focused state. |
| `LineHeight` | `double` | `1.25` | `set` | `configuration` | Controls the line height setting. |
| `LinkForeground` | `Color?` | `null` | `set` | `configuration` | Controls the link foreground setting. |
| `MinimumContrastRatio` | `double` | `1` | `set` | `configuration` | Controls the minimum contrast ratio setting. |
| `Padding` | `float` | `8` | `set` | `configuration` | Controls the padding setting. |
| `ShowBorder` | `bool` | `true` | `set` | `configuration` | When (default), wraps the terminal in a rounded panel border. Set to to embed flat and borderless inside IDE panels. |
| `ShowHeader` | `bool` | `false` | `set` | `configuration` | Displays the OSC 2 terminal title bar and status chrome. |
| `TextBlink` | `bool` | `true` | `set` | `configuration` | Controls the text blink behavior or state. |
| `UnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle` | `TerminalUnfocusedCursorStyle.Hollow` | `set` | `configuration` | Selects the unfocused cursor style mode or option. |
| `Width` | `float` | `720` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `HoveredLink` | `IReadOnlyList<CellSpan>?` | `null` | `set` | `data` | Collection or structured hovered link data consumed by the component. |
| `OnBell` | `Action?` | `null` | `set` | `callback` | Invoked when the bell event occurs; inspect the delegate signature for its event payload. |
| `OnClipboardRequested` | `Action<TerminalClipboardRequest>?` | `null` | `set` | `callback` | Raised when the backend receives an OSC 52 clipboard write or query request. |
| `OnData` | `Action<byte[]>?` | `null` | `set` | `callback` | Callback receiving encoded VT keystrokes and committed IME text. |
| `OnLinkClick` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the link click event occurs; inspect the delegate signature for its event payload. |
| `OnShellCommand` | `Action<TerminalShellCommandEvent>?` | `null` | `set` | `callback` | Raised when the backend receives OSC 133 shell integration markers (A/B/C/D). |
| `OnTitleChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after title changes; inspect the delegate signature for the updated value or event payload. |
| `OnViewportSizeChanged` | `Action<int, int>?` | `null` | `set` | `callback` | Raised whenever the measured terminal grid dimensions `(cols, rows)` derived from the surface content box and real font CellMetrics change. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveBackend` | `ITerminalBackend` | `not extracted` | `get` | `read-only` | Read-only active backend state exposed by the component. |
| `IsImeComposing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is ime composing state exposed by the component. |
| `Metrics` | `CellMetrics` | `not extracted` | `get` | `read-only` | Read-only metrics state exposed by the component. |
| `RowCache` | `TerminalRowCache` | `—` | `get` | `read-only` | Per-row dirty-check cache minimizing software/GPU repaints. |
| `TextInputClient` | `ITextInputClient` | `not extracted` | `get` | `read-only` | Read-only text input client state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CellMetrics` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CellWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `CellHeight` | `float` | `` | Numeric value supplied by the consuming application. |
| `Baseline` | `float` | `` | Numeric value supplied by the consuming application. |
| `UnderlineY` | `float` | `` | Numeric value supplied by the consuming application. |
| `StrikethroughY` | `float` | `` | Numeric value supplied by the consuming application. |
| `StrokeThickness` | `float` | `` | Numeric value supplied by the consuming application. |

### `CellSpan` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `StartColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndColumn` | `int` | `` | Numeric value supplied by the consuming application. |

### `TerminalClipboardRequest` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Selection` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |
| `IsQuery` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TerminalCursorBlink` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Off` | `` | `0` |  |
| `On` | `` | `1` |  |
| `Program` | `` | `2` |  |

### `TerminalRowCache` (class)

Content-hash keyed row cache avoiding redundant color/run resolution for unchanged rows.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Hits` | `long` | `` | Numeric value supplied by the consuming application. |
| `Misses` | `long` | `` | Numeric value supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |

### `TerminalShellCommandEvent` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Phase` | `TerminalShellCommandPhase` | `` | Structured data supplied by the consuming application. |
| `ExitCode` | `int?` | `` | Structured data supplied by the consuming application. |
| `RawPayload` | `string?` | `` | Text data supplied by the consuming application. |

### `TerminalShellCommandPhase` (enum)

Shell integration semantic lifecycle phase from OSC 133.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PromptStart` | `` | `0` |  |
| `CommandStart` | `` | `1` |  |
| `CommandExecuted` | `` | `2` |  |
| `CommandFinished` | `` | `3` |  |

### `TerminalUnfocusedCursorStyle` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Hollow` | `` | `1` |  |
| `Solid` | `` | `2` |  |

## Implementation notes

Interactive VT100/ANSI/xterm terminal view component for AwAUI backed by ITerminalBackend (defaulting to a built-in pure-managed ManagedVtBackend). Supports SGR 16/256/TrueColor, native GPU/AwAUI.Text monospace rendering with ASCII GlyphRun batching and full Unicode/CJK shaping, row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights, keyboard encoding, and IME composition preview.

## Accessibility and interaction

- Supports SGR 16/256/TrueColor, native GPU/AwAUI.Text monospace rendering with ASCII GlyphRun batching and full Unicode/CJK shaping, row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights, keyboard encoding, and IME composition preview.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- Supports SGR 16/256/TrueColor, native GPU/AwAUI.Text monospace rendering with ASCII GlyphRun batching and full Unicode/CJK shaping, row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights, keyboard encoding, and IME composition preview.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### VT100 / xterm Terminal Emulator

Managed virtual terminal supporting TrueColor SGR, Unicode box drawing, curly underlines, OSC 8 hyperlinks, CJK wide glyphs, scrollback search and quick CLI command injection.

````csharp
var vt = new ManagedVtBackend(columns: 78, rows: 16);
vt.Feed("\x1b]2;AwA Terminal\x07\x1b[32mPASS\x1b[0m Ready\r\n");
new TerminalView { Backend = vt, ShowHeader = true, Width = 760f, Height = 340f };
````

## Related

- [PDF viewer](https://awaui.com/arc/components/pdf-viewer.md): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Audio player](https://awaui.com/arc/components/audio-player.md): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Video player](https://awaui.com/arc/components/video-player.md): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.
- [Graphics 3D](https://awaui.com/arc/components/graphics-3d.md): GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Source and validation

- `src/AwA.Arc.Terminal/Rendering/TerminalView.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
