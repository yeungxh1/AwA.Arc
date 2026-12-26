# Keycap keyboard

> Interactive 3D mechanical keycap row highlighting pressed keys.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Type`
- Class: `AwA.Arc.Special.KeycapKeyboard`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/keycap-keyboard
- Canonical markdown: https://awaui.com/arc/components/keycap-keyboard.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive 3D mechanical keycap row highlighting pressed keys.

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

new KeycapKeyboard();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent override for the accent key, glow, press tint, and caret. Defaults to the theme accent. |
| `ActiveModifiers` | `KeyModifiers?` | `null` | `set` | `configuration` | Optional controlled active modifiers. When null, modifiers are driven by real keys and clicked sticky modifiers. |
| `IsClickable` | `bool` | `true` | `set` | `configuration` | Whether keys can be clicked and focused. Real presses still light them when false. |
| `IsDisabled` | `bool` | `false` | `set` | `configuration` | Disables pointer and keyboard interaction and dims the keyboard to 50% opacity. |
| `KeySize` | `double?` | `null` | `set` | `configuration` | Largest key unit in px when set; keys shrink below it to fit. When null, keys grow up to 54 px. |
| `Label` | `string` | `"Keyboard"` | `set` | `configuration` | Accessible name of the board. |
| `Layout` | `KeycapLayout` | `KeycapLayout.Compact` | `set` | `configuration` | The built-in board: a compact 60% board (default) or letters only. Rows replaces it when non-empty. |
| `MaxBoardWidth` | `double` | `760` | `set` | `configuration` | Maximum board width in px (defaults to 760 px). |
| `MaxLength` | `int` | `280` | `set` | `configuration` | The longest text kept; older characters drop off the start. 0 or less keeps everything. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to theme MotionLevel). |
| `Placeholder` | `string` | `"Type something"` | `set` | `configuration` | Shown in the text area while the text is empty. |
| `Platform` | `KeycapPlatform` | `KeycapPlatform.Mac` | `set` | `configuration` | Which labels the modifier keys of the compact board carry, and in which order they sit. |
| `Shortcut` | `string?` | `null` | `set` | `configuration` | The shortcut to light up in the accent, such as "Ctrl+Shift+P" or "⌘K". Null or empty lights up nothing. |
| `ShowsFunctionRow` | `bool` | `false` | `set` | `configuration` | Whether the compact board has a row of Esc and F1 to F12 on top. |
| `ShowsText` | `bool` | `true` | `set` | `configuration` | Whether the text area above the board is shown. Turn it off when you show Value yourself. |
| `Tracking` | `KeycapTracking` | `KeycapTracking.WhenFocused` | `set` | `configuration` | Which real key presses the keyboard hears: none, presses while focused (default), or every press in the window. |
| `Value` | `string?` | `null` | `set` | `configuration` | Optional controlled typed text. When null, the keyboard manages its own value starting empty. |
| `Bindings` | `IReadOnlyList<KeycapBinding>?` | `null` | `set` | `data` | Shortcuts whose labels print small on their keys while their modifiers are held. |
| `Rows` | `IReadOnlyList<KeycapRow>?` | `null` | `set` | `data` | Custom rows that replace Layout, top first, such as a single row "g o ! backspace" for a macro pad. |
| `ControllerRef` | `Action<KeycapKeyboard>?` | `null` | `set` | `callback` | Optional controller callback invoked with this instance when mounted. |
| `OnActiveModifiersChanged` | `Action<KeyModifiers>?` | `null` | `set` | `callback` | Raised whenever the effective active modifiers change. |
| `OnKeyInvoked` | `Action<string>?` | `null` | `set` | `callback` | Raised with the invoked key name when a non-modifier key is activated. |
| `OnKeyInvokedDetail` | `Action<KeycapKeyInvokedEventArgs>?` | `null` | `set` | `callback` | Raised with detailed key, modifier, and matching binding info when a non-modifier key is activated. |
| `OnValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Raised with the new typed text whenever the value changes. |
| `OnValueChangedDetail` | `Action<KeycapKeyboardValueChangedEventArgs>?` | `null` | `set` | `callback` | Raised with old and new text whenever the value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional CSS classes appended to the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentModifiers` | `KeyModifiers` | `not extracted` | `get` | `read-only` | Read-only current modifiers state exposed by the component. |
| `CurrentValue` | `string` | `not extracted` | `get` | `read-only` | Read-only current value state exposed by the component. |
| `IsMac` | `bool` | `not extracted` | `get` | `read-only` | Read-only is mac state exposed by the component. |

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

### `KeycapBinding` (class)

A shortcut shown on a KeycapKeyboard: while its modifiers are held, its key shows Label.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Gesture` | `string?` | `` | The shortcut, such as "Ctrl+S", "Cmd+Shift+P" or "⌘K". A key with no modifiers shows when none are held. |
| `Label` | `string?` | `` | What the shortcut does, in a word or two, printed small on its key. |
| `Modifiers` | `KeyModifiers` | `` | The modifiers held with it. |
| `Key` | `PhysicalKey` | `` | The key, by its place on a US keyboard (Unknown for a custom key with no place on it). |

### `KeycapKeyInvokedEventArgs` (class)

Event data for key invocations on KeycapKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `PhysicalKey` | `` | The key, by its place on a US keyboard (Unknown for a custom key with no place on it). |
| `KeyName` | `string` | `` | The key as it is printed or read: "K", "Return", "Space". |
| `Modifiers` | `KeyModifiers` | `` | The modifiers held with it. |
| `Binding` | `KeycapBinding?` | `` | The shortcut in Bindings that the key and modifiers make, or null. |

### `KeycapKeyboardValueChangedEventArgs` (class)

Event data for value changes on KeycapKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldValue` | `string` | `` | The text before the change. |
| `NewValue` | `string` | `` | The text after the change. |

### `KeycapLayout` (enum)

The built-in key layouts of a KeycapKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Compact` | `` | `0` | A 60% board: numbers, letters, punctuation, Delete, Tab, Caps, Return, both Shifts and the modifiers (default). |
| `Letters` | `` | `1` | Three rows of letters with Shift and Delete, and a space bar. |

### `KeycapPlatform` (enum)

Which labels a KeycapKeyboard prints on its modifier keys.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Mac labels on macOS and iOS, Windows labels elsewhere. |
| `Windows` | `` | `1` | ctrl, win and alt, in that order from the left. |
| `Mac` | `` | `2` | ctrl, opt and cmd, in that order from the left. |

### `KeycapRow` (class)

One row of a custom KeycapKeyboard board (Rows): its keys written as tokens separated by spaces, such as "k e y backspace".

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Keys` | `string?` | `` | The keys, left to right, separated by spaces: single characters, or "space", "backspace", "enter", "shift", "tab" and "caps". Unknown words are skipped. |
| `IsEnabled` | `bool` | `` | Whether the row's keys can be pressed with the pointer or by keyboard focus. Real key presses still light them. |
| `IsVisible` | `bool` | `` | Whether the row is shown. A hidden row takes no space and its keys do not light up. |

### `KeycapTracking` (enum)

Which real key presses a KeycapKeyboard hears.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | None: the keyboard only reacts to the pointer, to Tab and Enter/Space on a key, and to Shortcut. |
| `WhenFocused` | `` | `1` | Presses while the keyboard or one of its keys has keyboard focus (default). |
| `Window` | `` | `2` | Every press in the window, wherever the focus is. Presses are watched, never taken: a press meant for a text field still lights its key but types nothing, and shortcuts with Ctrl, Alt or the Command key pass through untouched. |

## Implementation notes

A board of sculpted mechanical keycaps with the typed text above it. Real typing and clicks press the matching cap into its housing, light a soft glow under it and add the character to Value. Layout picks a compact 60% board or letters only, and Rows builds any custom board such as a macro pad. Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Layout picks a compact 60% board or letters only, and Rows builds any custom board such as a macro pad.

## Performance

- Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### KeycapKeyboard

Interactive 3D mechanical keycap row highlighting pressed keys.

````csharp
using AwA.Arc.Special;

new KeycapKeyboard();
````

## Related

- [Code magic move](https://awaui.com/arc/components/code-magic-move.md): Keynote-style Magic Move token diff animator for code slides.
- [Sand text](https://awaui.com/arc/components/sand-text.md): Particle-dispersing kinetic sand typography canvas.
- [Typewriter terminal](https://awaui.com/arc/components/typewriter-terminal.md): Scripted streaming typewriter CLI playback block.

## Source and validation

- `src/AwA.Arc.Special.Motion/Type/KeycapKeyboard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
