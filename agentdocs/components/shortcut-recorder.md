# Shortcut recorder

> Captures keyboard modifier combinations and renders Arc Kbd keycap badges.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.ShortcutRecorder`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/shortcut-recorder
- Canonical markdown: https://awaui.com/arc/components/shortcut-recorder.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/shortcut-recorder (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need captures keyboard modifier combinations and renders Arc Kbd keycap badges.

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
new ShortcutRecorder
{
    Label = "Command palette",
    DefaultShortcut = "mod+k",
    ResetShortcut = "mod+k",
    Bindings = [new ShortcutBinding("mod+s", "Save"), new ShortcutBinding("mod+p", "Quick open")],
    Description = "Press Enter or click to record a new shortcut.",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
<ShortcutRecorder Label="Command palette" DefaultShortcut="mod+k" ResetShortcut="mod+k" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CancelText` | `string` | `"Cancel"` | `set` | `configuration` | Conflict action text that keeps the previous shortcut (default `"Cancel"`). |
| `ClearText` | `string` | `"Clear shortcut"` | `set` | `configuration` | Accessible name of the clear button (default `"Clear shortcut"`). |
| `DefaultShortcut` | `string` | `""` | `set` | `configuration` | Initial shortcut string when uncontrolled. |
| `DefaultValue` | `KeyGesture?` | `null` | `set` | `configuration` | Initial typed gesture when uncontrolled. |
| `Description` | `string?` | `null` | `set` | `configuration` | Helper copy under the field, shown while no recording hint, nudge, or conflict is active. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and recording. |
| `IsLabelVisible` | `bool` | `true` | `set` | `configuration` | When false the label is only read by assistive technology (default true). |
| `IsModifierRequired` | `bool` | `true` | `set` | `configuration` | Requires ⌘, Ctrl, or ⌥/Alt (function keys F1–F24 always allowed). |
| `IsReservedWarningEnabled` | `bool` | `true` | `set` | `configuration` | Warns on browser/system reserved shortcuts (mod+W, mod+C, mod+V, etc.). |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional field label (also prefixes the recorder's accessible name). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides theme motion level (Full, Reduced, Off). |
| `Placeholder` | `string?` | `"Record shortcut"` | `set` | `configuration` | Shown while there is no shortcut (default `"Record shortcut"`). |
| `Platform` | `ShortcutPlatform?` | `null` | `set` | `configuration` | Overrides keycap conventions (Mac vs Other); null auto-detects. |
| `RecordingHint` | `string` | `"Esc to cancel, Backspace to clear"` | `set` | `configuration` | Helper message under the field while recording (default `"Esc to cancel, Backspace to clear"`). |
| `RecordingPlaceholder` | `string` | `"Press keys"` | `set` | `configuration` | Shown while recording before a modifier key is held (default `"Press keys"`). |
| `ResetShortcut` | `string?` | `null` | `set` | `configuration` | Convenience string counterpart to ResetValue (e.g. `"mod+k"`). |
| `ResetValue` | `KeyGesture?` | `null` | `set` | `configuration` | Default gesture restored by the Reset button. |
| `Shortcut` | `string?` | `null` | `set` | `configuration` | Backward-compatible controlled shortcut string (e.g. "Cmd+K"). |
| `UseAnywayText` | `string` | `"Use anyway"` | `set` | `configuration` | Conflict action text that takes the shortcut (default `"Use anyway"`). |
| `Value` | `KeyGesture?` | `null` | `set` | `configuration` | Controlled typed shortcut gesture. |
| `Bindings` | `IReadOnlyList<ShortcutBinding>?` | `null` | `set` | `data` | Shortcuts already in use; recording one prompts Use anyway / Cancel. |
| `OnReady` | `Action<ShortcutRecorder>?` | `null` | `set` | `callback` | Optional callback invoked once the component instance is mounted and ready. |
| `OnValueChanged` | `Action<ShortcutRecorderValueChange>?` | `null` | `set` | `callback` | Rich change event including OldValue, NewValue, and Replaced binding. |
| `ShortcutChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked with canonical shortcut string (empty when cleared). |
| `ValueChanged` | `Action<KeyGesture?>?` | `null` | `set` | `callback` | Callback invoked when the recorded KeyGesture changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCaps` | `IReadOnlyList<ShortcutKeyCap>` | `not extracted` | `get` | `read-only` | Read-only active caps state exposed by the component. |
| `CurrentGesture` | `KeyGesture?` | `not extracted` | `get` | `read-only` | Read-only current gesture state exposed by the component. |
| `CurrentShortcut` | `string` | `not extracted` | `get` | `read-only` | Read-only current shortcut state exposed by the component. |
| `EffectivePlatform` | `ShortcutPlatform` | `not extracted` | `get` | `read-only` | Read-only effective platform state exposed by the component. |
| `FormattedShortcut` | `string` | `not extracted` | `get` | `read-only` | Read-only formatted shortcut state exposed by the component. |
| `HasPendingConflict` | `bool` | `not extracted` | `get` | `read-only` | Read-only has pending conflict state exposed by the component. |
| `IsBreathing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is breathing state exposed by the component. |
| `IsRecording` | `bool` | `not extracted` | `get` | `read-only` | Read-only is recording state exposed by the component. |
| `IsSettled` | `bool` | `not extracted` | `get` | `read-only` | Read-only is settled state exposed by the component. |
| `IsShaking` | `bool` | `not extracted` | `get` | `read-only` | Read-only is shaking state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `MessageText` | `string?` | `not extracted` | `get` | `read-only` | Read-only message text state exposed by the component. |
| `Palette` | `ShortcutRecorderPalette` | `not extracted` | `get` | `read-only` | Read-only palette state exposed by the component. |
| `SpokenShortcut` | `string` | `not extracted` | `get` | `read-only` | Read-only spoken shortcut state exposed by the component. |
| `SubtreeStats` | `ShortcutRecorderSubtreeStats` | `not extracted` | `get` | `read-only` | Read-only subtree stats state exposed by the component. |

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

### `ShortcutBinding` (class)

A shortcut that is already in use, such as "Save" on ⌘S. A ShortcutRecorder asks before it takes one of its Bindings.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Gesture` | `KeyGesture?` | `` | The key combination. |
| `Label` | `string` | `` | The action it runs, shown in the conflict message ("Already used by Save"). |

### `ShortcutKeyCap` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Spoken` | `string` | `` | Text data supplied by the consuming application. |

### `ShortcutPlatform` (enum)

The keyboard conventions a ShortcutRecorder and ShortcutFormatter follow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mac` | `` | `0` | Apple keyboards: ⌃ ⌥ ⇧ ⌘ glyphs, and "mod" (the command modifier) is Command (Meta). |
| `Other` | `` | `1` | Windows and Linux keyboards: Ctrl Alt Shift Win names, and "mod" is Ctrl (Control). |

### `ShortcutRecorderPalette` (record)

Resolved Light/Dark OKLCH palette for ShortcutRecorder derived from ArcDesignTokens, mirroring official `TKCode.Arc/SpecialInputs/ShortcutRecorder/ShortcutRecorderToken.cs`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Foreground` | `Color` | `` | Structured data supplied by the consuming application. |
| `TextSecondary` | `Color` | `` | Structured data supplied by the consuming application. |
| `TextMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceRaised` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `AccentStrong` | `Color` | `` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapEdge` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapFill` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapInk` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapPressedEdge` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapPressedFill` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapPressedInk` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapWarningEdge` | `Color` | `` | Structured data supplied by the consuming application. |
| `KeyCapWarningFill` | `Color` | `` | Structured data supplied by the consuming application. |
| `RecordingTint` | `Color` | `` | Structured data supplied by the consuming application. |

### `ShortcutRecorderSubtreeStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ActiveKeyCaps` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsRecording` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `HasPendingConflict` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ActiveAnimationTimers` | `int` | `` | Numeric value supplied by the consuming application. |
| `ImperativeFrames` | `int` | `` | Numeric value supplied by the consuming application. |
| `DomBuilds` | `int` | `` | Numeric value supplied by the consuming application. |

### `ShortcutRecorderValueChange` (record)

Rich change payload for OnValueChanged, mirroring `TKCode.Arc.ShortcutRecorderValueChangedEventArgs`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldValue` | `KeyGesture?` | `` | Structured data supplied by the consuming application. |
| `NewValue` | `KeyGesture?` | `` | Structured data supplied by the consuming application. |
| `OldShortcut` | `string` | `` | Text data supplied by the consuming application. |
| `NewShortcut` | `string` | `` | Text data supplied by the consuming application. |
| `Replaced` | `ShortcutBinding?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Arc shortcut recorder (1:1 port of official `TKCode.Arc/SpecialInputs/ShortcutRecorder`): interactive click-to-record pill with platform-aware keycaps (macOS `⌃ ⌥ ⇧ ⌘` vs Windows/Linux `Ctrl+Alt+Shift+Win`), live held-modifier preview keycaps lighting up while building a chord, pulsing recording indicator dot, `Escape` cancel, `Backspace`/`Delete` clear, `Tab` exit, reserved/binding conflict validation with refusal shake &amp; inline "Use anyway" / "Cancel" actions, Reset-to-default action, Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance. All animations (recording dot pulse, refusal shake spring, staggered 35ms keycap pop-in) run imperatively via SetStyleOverride with zero per-frame DOM rebuilds and zero idle timers when not recording, settled, or unmounted.

## Accessibility and interaction

- Captures keyboard modifier combinations and renders Arc Kbd keycap badges.

## Motion

- Arc shortcut recorder (1:1 port of official `TKCode.Arc/SpecialInputs/ShortcutRecorder`): interactive click-to-record pill with platform-aware keycaps (macOS `⌃ ⌥ ⇧ ⌘` vs Windows/Linux `Ctrl+Alt+Shift+Win`), live held-modifier preview keycaps lighting up while building a chord, pulsing recording indicator dot, `Escape` cancel, `Backspace`/`Delete` clear, `Tab` exit, reserved/binding conflict validation with refusal shake &amp; inline "Use anyway" / "Cancel" actions, Reset-to-default action, Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.
- All animations (recording dot pulse, refusal shake spring, staggered 35ms keycap pop-in) run imperatively via SetStyleOverride with zero per-frame DOM rebuilds and zero idle timers when not recording, settled, or unmounted.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Captures keyboard modifier combinations and renders Arc Kbd keycap badges.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive ShortcutRecorder

Click the pill or press Enter/Space to record. Held modifiers light up live as keycaps, Esc cancels, Backspace/Delete clears, bare keys trigger a refusal shake when a modifier is required, and conflicts with existing bindings or browser/system shortcuts (⌘W, ⌘C, Ctrl+S) prompt with Use anyway / Cancel — driven with 0 per-frame DOM rebuilds.

````csharp
new ShortcutRecorder
{
    Label = "Command palette",
    DefaultShortcut = "mod+k",
    ResetShortcut = "mod+k",
    Bindings = [new ShortcutBinding("mod+s", "Save"), new ShortcutBinding("mod+p", "Quick open")],
    Description = "Press Enter or click to record a new shortcut.",
};
````

`.awaui` form:

````xml
<ShortcutRecorder Label="Command palette" DefaultShortcut="mod+k" ResetShortcut="mod+k" />
````

### Keybindings settings studio

Multiple coordinated shortcuts sharing a live bindings table. Reassigning one action to another action's shortcut prompts to confirm and automatically unbinds the replaced action via OnValueChanged.Replaced.

````csharp
new ShortcutRecorder
{
    Label = "Global search",
    Value = _search.Value,
    ResetValue = ShortcutFormatter.Parse("mod+shift+f", platform),
    Bindings = otherBindings,
    OnValueChanged = change => HandleChange(change),
};
````

### Platform keycap conventions

Compare macOS glyph keycaps (⌃ ⌥ ⇧ ⌘ ↩ ⌫ ⇥) against Windows/Linux text keycaps (Ctrl+Alt+Shift+Win+Enter) side by side.

````csharp
new ShortcutRecorder { Label = "macOS", Platform = ShortcutPlatform.Mac, DefaultShortcut = "ctrl+alt+shift+cmd+enter" };
new ShortcutRecorder { Label = "Windows / Linux", Platform = ShortcutPlatform.Other, DefaultShortcut = "ctrl+alt+shift+enter" };
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](https://awaui.com/arc/components/phone-input.md): International phone input with searchable country picker, national formatting and E.164 output.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/ShortcutRecorder.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
