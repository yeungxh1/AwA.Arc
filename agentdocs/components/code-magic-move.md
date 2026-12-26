# Code magic move

> Keynote-style Magic Move token diff animator for code slides.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Type`
- Class: `AwA.Arc.Special.CodeMagicMove`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/code-magic-move
- Canonical markdown: https://awaui.com/arc/components/code-magic-move.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need keynote-style Magic Move token diff animator for code slides.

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

new CodeMagicMove();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent override for the caret, changed-line bands, and active dot fill. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the walkthrough automatically advances through steps, looping from last back to first. |
| `FileName` | `string?` | `null` | `set` | `configuration` | Default file name shown in the header when a step's own FileName is empty. |
| `Interval` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long autoplay rests on a step before moving on; the active dot fills meanwhile. |
| `IsPaused` | `bool?` | `null` | `set` | `configuration` | Optional controlled pause flag. Stepping, dragging, or clicking pause sets local pause. |
| `Label` | `string` | `"Code Magic Move"` | `set` | `configuration` | The accessible name of the walkthrough. |
| `Language` | `string` | `"csharp"` | `set` | `configuration` | Language used to highlight the code (e.g. `tsx`, `csharp`, `json`). |
| `Speed` | `double` | `1` | `set` | `configuration` | Multiplies the pace of every move (must be finite and positive; defaults to 1). |
| `Value` | `int?` | `null` | `set` | `configuration` | Optional controlled step index. When null, the component manages its own index. |
| `Steps` | `IReadOnlyList<CodeMagicMoveStep>?` | `null` | `set` | `data` | The ordered code versions to walk through. |
| `ControllerRef` | `Action<CodeMagicMove>?` | `null` | `set` | `callback` | Optional controller callback invoked with this instance once mounted (for imperative control in demos/tests). |
| `OnPausedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when the pause state changes. |
| `OnValueChanged` | `Action<int, CodeMagicMoveStep>?` | `null` | `set` | `callback` | Raised when a move starts toward a different step or when a drag commits to one. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional custom CSS classes appended to the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AddedLines` | `int` | `not extracted` | `get` | `read-only` | Lines added in the current step relative to the previous step (0 on step 0). |
| `CurrentFileName` | `string` | `not extracted` | `get` | `read-only` | Read-only current file name state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | `get` | `read-only` | The currently active step index. |
| `CurrentStep` | `CodeMagicMoveStep?` | `not extracted` | `get` | `read-only` | The step currently shown. |
| `IsMoving` | `bool` | `not extracted` | `get` | `read-only` | Read-only is moving state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `RemovedLines` | `int` | `not extracted` | `get` | `read-only` | Lines removed in the current step relative to the previous step (0 on step 0). |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CodeMagicMoveStep` (record)

One code snapshot step inside CodeMagicMove.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `FileName` | `string` | `` | Default file name shown in the header when a step's own FileName is empty. |
| `Code` | `string` | `` | Text data supplied by the consuming application. |
| `Caption` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |

## Implementation notes

A code block that moves between versions of a snippet: words that stay glide to their new line and column, removed words fade and lift out, and new code types in behind an accent caret while the block grows or shrinks to the new line count. Step dots, arrow keys, and a sideways drag walk through each change, rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A code block that moves between versions of a snippet: words that stay glide to their new line and column, removed words fade and lift out, and new code types in behind an accent caret while the block grows or shrinks to the new line count.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Step dots, arrow keys, and a sideways drag walk through each change, rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### CodeMagicMove

Keynote-style Magic Move token diff animator for code slides.

````csharp
using AwA.Arc.Special;

new CodeMagicMove();
````

## Related

- [Keycap keyboard](https://awaui.com/arc/components/keycap-keyboard.md): Interactive 3D mechanical keycap row highlighting pressed keys.
- [Sand text](https://awaui.com/arc/components/sand-text.md): Particle-dispersing kinetic sand typography canvas.
- [Typewriter terminal](https://awaui.com/arc/components/typewriter-terminal.md): Scripted streaming typewriter CLI playback block.

## Source and validation

- `src/AwA.Arc.Special.Motion/Type/CodeMagicMove.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
