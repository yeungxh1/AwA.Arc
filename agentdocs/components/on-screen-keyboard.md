# On-screen keyboard

> Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.OnScreenKeyboard`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/on-screen-keyboard
- Canonical markdown: https://awaui.com/arc/components/on-screen-keyboard.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/on-screen-keyboard (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new OnScreenKeyboard
{
    Preset = OnScreenKeyboardPreset.Qwerty,
    OnKeyInvoked = (key, text) => AppendInput(key, text),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentPage` | `string?` | `null` | `set` | `configuration` | Controlled active page name. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables all keys. |
| `Layout` | `OnScreenKeyboardLayout?` | `null` | `set` | `configuration` | Custom multi-page key layout overriding Preset. |
| `Preset` | `OnScreenKeyboardPreset` | `Qwerty` | `set` | `configuration` | Built-in layout preset: Qwerty, Numeric, SignedNumeric, or Digits. |
| `ShiftState` | `OnScreenKeyboardShiftState?` | `Off` | `set` | `configuration` | Off, On (one-shot), or Locked (Caps Lock). |
| `Target` | `Ref<Element>?` | `null` | `set` | `configuration` | Optional explicit target element ref receiving synthesized text and key events. |
| `TargetElement` | `Element?` | `null` | `set` | `configuration` | Optional explicit target element instance receiving synthesized text and key events. |
| `CurrentPageChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when active page changes. |
| `OnHideRequested` | `Action?` | `null` | `set` | `callback` | Raised when the dismiss key is pressed. |
| `OnKeyDispatched` | `Action<OnScreenKeyboardKey, string>?` | `null` | `set` | `callback` | Callback invoked immediately after a key event has been dispatched to the target element. |
| `OnKeyInvoked` | `Action<OnScreenKeyboardKey, string>?` | `null` | `set` | `callback` | Callback fired on every key press. |
| `ShiftStateChanged` | `Action<OnScreenKeyboardShiftState>?` | `null` | `set` | `callback` | Callback invoked when Shift state changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the keyboard panel. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `OnScreenKeyboardKey` (record)

Definition of a single key on an OnScreenKeyboardPage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `OnScreenKeyboardKeyKind` | `` | Structured data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |
| `ShiftText` | `string?` | `` | Text data supplied by the consuming application. |
| `TargetPage` | `string?` | `` | Text data supplied by the consuming application. |
| `Width` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsAccent` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `OnScreenKeyboardKeyKind` (enum)

Action kind performed by a key in OnScreenKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` |  |
| `Space` | `` | `1` |  |
| `Backspace` | `` | `2` |  |
| `Enter` | `` | `3` |  |
| `Tab` | `` | `4` |  |
| `Shift` | `` | `5` |  |
| `Left` | `` | `6` |  |
| `Right` | `` | `7` |  |
| `Page` | `` | `8` |  |
| `Hide` | `` | `9` |  |
| `Custom` | `` | `10` |  |
| `Spacer` | `` | `11` |  |

### `OnScreenKeyboardLayout` (record)

Multi-page key layout for OnScreenKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pages` | `IReadOnlyList<OnScreenKeyboardPage>` | `` | Collection data supplied by the consuming application. |

### `OnScreenKeyboardPage` (record)

A named page of rows inside an OnScreenKeyboardLayout.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Rows` | `IReadOnlyList<IReadOnlyList<OnScreenKeyboardKey>>` | `` | Collection data supplied by the consuming application. |

### `OnScreenKeyboardPreset` (enum)

Built-in keyboard layout presets for OnScreenKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Qwerty` | `` | `0` |  |
| `Numeric` | `` | `1` |  |
| `SignedNumeric` | `` | `2` |  |
| `Digits` | `` | `3` |  |

### `OnScreenKeyboardShiftState` (enum)

Shift / Caps Lock state of OnScreenKeyboard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Off` | `` | `0` |  |
| `On` | `` | `1` |  |
| `Locked` | `` | `2` |  |

## Implementation notes

Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts. Never steals keyboard focus from the active input; dispatches text and control keys to the focused element (or Target) and notifies OnKeyInvoked.

## Accessibility and interaction

- Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts.
- Never steals keyboard focus from the active input; dispatches text and control keys to the focused element (or Target) and notifies OnKeyInvoked.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts.

## Performance

- Touch virtual keyboard with QWERTY, Numeric, SignedNumeric and Digits presets.
- Touch-friendly virtual on-screen keyboard supporting built-in QWERTY, Numeric, SignedNumeric, and Digits presets as well as custom multi-page layouts.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive touch keyboard & preset switcher

Switch between QWERTY, Numeric, SignedNumeric, and Digits presets and type directly into the live kiosk preview without stealing input focus.

````csharp
new OnScreenKeyboard
{
    Preset = OnScreenKeyboardPreset.Qwerty,
    OnKeyInvoked = (key, text) => AppendInput(key, text),
};
````

### Numeric keypad & PIN entry

Pair Digits or SignedNumeric presets with POS kiosks, calculators, or verification code dialogs.

````csharp
new OnScreenKeyboard
{
    Preset = OnScreenKeyboardPreset.Digits,
    OnKeyInvoked = (key, text) => HandlePinKey(key, text),
};
````

### Disabled state

Disable key presses while verifying a PIN or awaiting kiosk hardware.

````csharp
new OnScreenKeyboard { Preset = OnScreenKeyboardPreset.Numeric, Disabled = true };
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/OnScreenKeyboard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
