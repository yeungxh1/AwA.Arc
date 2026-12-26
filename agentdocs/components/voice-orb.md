# Voice orb

> Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Audio and video`
- Class: `AwA.Arc.Special.VoiceOrb`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/voice-orb
- Canonical markdown: https://awaui.com/arc/components/voice-orb.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new VoiceOrb();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the ambient fluid animation runs automatically in Full motion (default true). |
| `InputLevel` | `double?` | `null` | `set` | `configuration` | Optional explicit microphone input level (0..1); null uses LevelSource or simulated speech. |
| `IsMuted` | `bool?` | `null` | `set` | `configuration` | Optional controlled mute state (applies while listening). |
| `Label` | `string?` | `null` | `set` | `configuration` | Fixed accessible name override; when null or default in pure mode, derives from Labels. |
| `Labels` | `VoiceOrbLabels` | `VoiceOrbLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LevelSource` | `IVoiceOrbLevelSource?` | `null` | `set` | `configuration` | Optional custom audio level source used when explicit levels are not set. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (e.g. for Reduced Motion demos). |
| `OutputLevel` | `double?` | `null` | `set` | `configuration` | Optional explicit assistant speech output level (0..1); null uses PulseOutput, LevelSource, or simulated speech. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Whether to render the state and mute controls beneath the orb (default true for standalone mode; set false for pure orb). |
| `ShowTranscript` | `bool` | `true` | `set` | `configuration` | Whether to show the live caption beneath the orb (default true for standalone mode; set false for pure orb). |
| `Size` | `float` | `208` | `set` | `configuration` | Diameter of the orb canvas in logical pixels (default 208; body is ~60 %, rest is halo and ripples). |
| `State` | `VoiceOrbState?` | `null` | `set` | `configuration` | Optional controlled orb state. |
| `Tint` | `Color?` | `null` | `set` | `configuration` | Primary tint color; defaults to the theme accent. |
| `Tint2` | `Color?` | `null` | `set` | `configuration` | Secondary tint color for marble veins; defaults to DeriveTint2 of the primary tint. |
| `Script` | `IReadOnlyList<VoiceOrbScriptTurn>?` | `null` | `set` | `data` | Optional script turns shown in the standalone transcript caption. |
| `OnMuteChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when mute is toggled. |
| `OnReady` | `Action<VoiceOrb>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can call PulseOutput. |
| `OnStateChanged` | `Action<VoiceOrbState>?` | `null` | `set` | `callback` | Invoked when the orb state changes interactively. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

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

### `VoiceOrbLabels` (class)

The accessible names a VoiceOrb gives itself, one per state (English defaults).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `` | The name while idle. |
| `Listening` | `string` | `` | The name while listening. |
| `Thinking` | `string` | `` | The name while thinking. |
| `Speaking` | `string` | `` | The name while speaking. |
| `Muted` | `string` | `` | The name while listening with the microphone muted. |

### `VoiceOrbScriptTurn` (record)

One conversational turn for a VoiceOrb demo script.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `User` | `string` | `` | The user's words: base size in the secondary text color. |
| `Assistant` | `string` | `` | The assistant's words: base size in the foreground color. |

### `VoiceOrbState` (enum)

What a voice assistant is currently doing inside VoiceOrb.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | The name while idle. |
| `Listening` | `` | `1` | The name while listening. |
| `Thinking` | `` | `2` | The name while thinking. |
| `Speaking` | `` | `3` | The name while speaking. |

## Implementation notes

Glowing fluid voice assistant sphere matching official Arc `VoiceOrb` 1:1: breathes gently at rest (5.027 s), swells with input level and emits dual concentric ripples while listening, draws in with a 160°/s luminous rim band and centre swirl while thinking, and grows organic 5-harmonic fluid marble lobes pulsing with output level while speaking. Muted while listening desaturates and quiets the sphere. Every state change glides on 10 coupled springs (k=55, c=17, preserving velocity on interruption). The sphere body is rendered from a reused CPU domain-warped Perlin marble texture clipped to a 96-point closed Catmull-Rom cubic Bézier outline inside DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds. When ShowControls and ShowTranscript are both , renders the pure frameless `Size × Size` orb (1:1 with `TKCode.Arc.VoiceOrb`) suitable for composing with VoiceTranscript and VoiceControls. By default both are for standalone studio usage and backwards compatibility.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Every state change glides on 10 coupled springs (k=55, c=17, preserving velocity on interruption).

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- The sphere body is rendered from a reused CPU domain-warped Perlin marble texture clipped to a 96-point closed Catmull-Rom cubic Bézier outline inside DrawingSurface via InvalidatePaint with zero per-frame DOM rebuilds.
- When ShowControls and ShowTranscript are both , renders the pure frameless `Size × Size` orb (1:1 with `TKCode.Arc.VoiceOrb`) suitable for composing with VoiceTranscript and VoiceControls.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### VoiceOrb

Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.

````csharp
using AwA.Arc.Special;

new VoiceOrb();
````

## Related

- [Now playing](https://awaui.com/arc/components/now-playing.md): Animated album bar & live audio visualizer pill.
- [Voice recorder](https://awaui.com/arc/components/voice-recorder.md): Interactive audio capture pill with live waveform, review playback, and send.

## Source and validation

- `src/AwA.Arc.Special.Visuals/AudioVideo/VoiceOrb.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
