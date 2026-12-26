# Typewriter terminal

> Scripted streaming typewriter CLI playback block.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Type`
- Class: `AwA.Arc.Special.TypewriterTerminal`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/typewriter-terminal
- Canonical markdown: https://awaui.com/arc/components/typewriter-terminal.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need scripted streaming typewriter CLI playback block.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new TypewriterTerminal();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the script plays on its own once mounted (true); otherwise call Play. |
| `CaretColor` | `Color?` | `null` | `set` | `configuration` | Optional caret color override; defaults to TextSecondary. |
| `CaretStyle` | `TypewriterTerminalCaretStyle` | `TypewriterTerminalCaretStyle.Block` | `set` | `configuration` | Shape of the terminal caret (Block by default, matching official Arc). |
| `CommandDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | The pause between a command's last keystroke and its output, as if Enter was pressed and the program started. |
| `Height` | `double?` | `null` | `set` | `configuration` | Optional fixed terminal window height in pixels; enables scrolling to follow the newest line. |
| `IsLooping` | `bool` | `false` | `set` | `configuration` | Whether the script starts over after LoopDelay at the final prompt. |
| `LoopDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long a looping script rests at the final prompt before it starts over. |
| `MaxWidth` | `double?` | `null` | `set` | `configuration` | Optional maximum terminal width in pixels. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override; defaults to the active Arc theme motion level. |
| `OutputDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | The pause between two lines of output. |
| `Prompt` | `string` | `"$"` | `set` | `configuration` | The prompt drawn before each command (a space follows it). |
| `ReplayText` | `string` | `"Replay"` | `set` | `configuration` | The label of the Replay button. |
| `ShowsControls` | `bool` | `false` | `set` | `configuration` | Whether optional inline Play/Pause and Speed controls show in the title bar. |
| `ShowsCopy` | `bool` | `false` | `set` | `configuration` | Whether an optional Copy-commands icon button shows in the title bar. |
| `ShowsReplay` | `bool` | `true` | `set` | `configuration` | Whether a Replay button shows in the title bar once a non-looping script has finished. |
| `SpeedMultiplier` | `double` | `1` | `set` | `configuration` | Optional playback speed multiplier applied to TypingSpeed (default 1.0). |
| `Title` | `string?` | `"Terminal"` | `set` | `configuration` | The title in the window's bar, also its accessible name. |
| `TypingSpeed` | `double` | `28` | `set` | `configuration` | The typing pace in characters per second; each keystroke varies around it (default 28). |
| `Lines` | `IReadOnlyList<TypewriterTerminalLine>?` | `null` | `set` | `data` | The script, in order: commands to type and lines of output. |
| `ControllerRef` | `Action<TypewriterTerminal>?` | `null` | `set` | `callback` | Optional controller callback invoked with this instance once mounted (for imperative control in demos/tests). |
| `OnCompleted` | `Action?` | `null` | `set` | `callback` | Raised when the last line is out. |
| `OnCopied` | `Action<string>?` | `null` | `set` | `callback` | Raised when the Copy button or CopyCommands is invoked, passing the copied commands. |
| `OnLineCompleted` | `Action<int, TypewriterTerminalLine>?` | `null` | `set` | `callback` | Raised when a line is complete: a command after its Enter, an output line as it appears. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional custom CSS classes appended to the outer terminal window. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CommandTranscript` | `string` | `not extracted` | `get` | `read-only` | Read-only command transcript state exposed by the component. |
| `CompletedLines` | `int` | `not extracted` | `get` | `read-only` | Read-only completed lines state exposed by the component. |
| `CurrentChars` | `int` | `not extracted` | `get` | `read-only` | Read-only current chars state exposed by the component. |
| `IsCaretShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only is caret shown state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `Transcript` | `string` | `not extracted` | `get` | `read-only` | Read-only transcript state exposed by the component. |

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

### `TypewriterTerminalCaretStyle` (enum)

Visual shape of the terminal caret drawn at the active typing or idle prompt position.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Block` | `` | `0` | Classic solid terminal block caret (official Arc default). |
| `Bar` | `` | `1` | Slim 2px vertical bar caret. |
| `Underline` | `` | `2` | 2px horizontal underline caret. |

### `TypewriterTerminalLine` (record)

One line of a TypewriterTerminal script: a command to type or a line of output.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Kind` | `TypewriterTerminalLineKind` | `` | Structured data supplied by the consuming application. |
| `Tone` | `TypewriterTerminalTone` | `` | Structured data supplied by the consuming application. |
| `Pause` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `Spans` | `IReadOnlyList<TypewriterTerminalSpan>?` | `` | Collection data supplied by the consuming application. |

### `TypewriterTerminalLineKind` (enum)

Whether a TypewriterTerminalLine is typed at a prompt or printed by the program.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Command` | `` | `0` | Typed character by character after the prompt. |
| `Output` | `` | `1` | Printed whole, as a program's output. |

### `TypewriterTerminalSpan` (record)

A styled semantic text run inside a TypewriterTerminalLine.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Tone` | `TypewriterTerminalTone` | `` | Structured data supplied by the consuming application. |
| `Bold` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Dim` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TypewriterTerminalTone` (enum)

Semantic color tone of a TypewriterTerminalLine or span.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | The terminal's text color. |
| `Muted` | `` | `1` | Quieter text, for progress and comments. |
| `Accent` | `` | `2` | The accent color, for links and highlights. |
| `Success` | `` | `3` | The success color. |
| `Warning` | `` | `4` | The warning color. |
| `Danger` | `` | `5` | The danger color, for errors. |

## Implementation notes

A terminal window that plays a script: each command is typed after the prompt at a person's uneven pace, its output follows line by line, and a block caret blinks whenever the terminal waits. Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds and 1:1 visual, algorithmic, and keyboard fidelity with official `TKCode.Arc.TypewriterTerminal`.

## Accessibility and interaction

- Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds and 1:1 visual, algorithmic, and keyboard fidelity with official `TKCode.Arc.TypewriterTerminal`.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds and 1:1 visual, algorithmic, and keyboard fidelity with official `TKCode.Arc.TypewriterTerminal`.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### TypewriterTerminal

Scripted streaming typewriter CLI playback block.

````csharp
using AwA.Arc.Special;

new TypewriterTerminal();
````

## Related

- [Code magic move](https://awaui.com/arc/components/code-magic-move.md): Keynote-style Magic Move token diff animator for code slides.
- [Keycap keyboard](https://awaui.com/arc/components/keycap-keyboard.md): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Sand text](https://awaui.com/arc/components/sand-text.md): Particle-dispersing kinetic sand typography canvas.

## Source and validation

- `src/AwA.Arc.Special.Motion/Type/TypewriterTerminal.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
