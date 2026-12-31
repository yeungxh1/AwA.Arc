# AI mascot

> Expressive animated Arc AI assistant character.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AiMascot`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Mascots`
- Gallery: https://awaui.com/arc/ai/ai-mascot
- Canonical markdown: https://awaui.com/arc/components/ai-mascot.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need expressive animated Arc AI assistant character.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
AiMascotSamples.CreateAtlas();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Announce` | `bool` | `false` | `set` | `configuration` | Announces status transitions in a polite live region. |
| `AssistantName` | `string?` | `null` | `set` | `configuration` | Assistant name used in AccessibleLabel (defaults to Labels.DefaultName = "Assistant"). |
| `BlendDuration` | `TimeSpan?` | `420 ms` | `set` | `configuration` | Duration of the critically damped spring blend between statuses. |
| `BodyColor` | `Color?` | `null` | `set` | `configuration` | Custom body color; automatically derives dark OKLab-mixed eyes unless EyeColor is set. |
| `DotColor` | `Color?` | `null` | `set` | `configuration` | Custom color for the companion dot and done sparkle. |
| `EyeColor` | `Color?` | `null` | `set` | `configuration` | Custom color for pill eyes, happy squint arcs, and worried brows. |
| `FollowPointer` | `AiMascotPointerFollow` | `Hover` | `set` | `configuration` | When eyes follow the pointer: Hover, Page, or Never (touch ignored; Thinking/Writing keep their own gaze). |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes the mascot on the current frame and resumes without a jump. |
| `Label` | `string?` | `null` | `set` | `configuration` | Overrides the entire accessible label. |
| `Labels` | `AiMascotLabels` | `Default` | `set` | `configuration` | Localizable status words and accessible label formatter. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (Full, Reduced, Off). |
| `ShowCompanion` | `bool` | `true` | `set` | `configuration` | Shows the companion dot / done sparkle. |
| `ShowGround` | `bool` | `true` | `set` | `configuration` | Shows the soft contact shadow and writing line at 56 px and up. |
| `Size` | `float` | `96` | `set` | `configuration` | Fixed square width & height in logical px (>= 8). Below 56 px compact framing takes over. |
| `Status` | `AiMascotStatus?` | `null` | `set` | `configuration` | Current assistant state (Idle, Listening, Thinking, Writing, Done, Error); null plays the self-playing tour. |
| `Tone` | `AiMascotTone` | `Accent` | `set` | `configuration` | Body palette source: Accent, Ink, or Soft (muted fill with 1 px border). |
| `OnReady` | `Action<AiMascot>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can inspect or drive it programmatically. |
| `OnStatusChanged` | `Action<AiMascotStatus>?` | `null` | `set` | `callback` | Callback invoked when the self-playing tour moves to the next state. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleLabel` | `string` | `not extracted` | `get` | `read-only` | Read-only accessible label state exposed by the component. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only announcement history state exposed by the component. |
| `DisplayedStatus` | `AiMascotStatus` | `not extracted` | `get` | `read-only` | Read-only displayed status state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AiMascotLabels` (class)

Every word an AiMascot says, in English by default. Replace the instance (or set its properties) to translate or reword; the accessible label is a function so that the word order can change.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `` | The assistant's name when AssistantName is not set. |
| `Idle` | `string` | `` | The idle state's word. |
| `Listening` | `string` | `` | The listening state's word. |
| `Thinking` | `string` | `` | The thinking state's word. |
| `Writing` | `string` | `` | The writing state's word. |
| `Done` | `string` | `` | The done state's word. |
| `Error` | `string` | `` | The error state's word. |
| `Label` | `Func<string, string, string>` | `` | The accessible label and the announcement: the name and the state's word, "Assistant, thinking". |

### `AiMascotPointerFollow` (enum)

When an AiMascot's eyes follow the pointer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Hover` | `` | `0` | While the pointer is over the mascot. |
| `Page` | `` | `1` | Anywhere in the window (good for an empty state). |
| `Never` | `` | `2` | Never. |

### `AiMascotStatus` (enum)

What the assistant behind an AiMascot is doing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Waiting: it breathes, floats, blinks and glances around while the dot drifts beside it. |
| `Listening` | `` | `1` | The microphone is open: it leans in with wider eyes while the dot pulses like a voice level. |
| `Thinking` | `` | `2` | Waiting for the first token: the head tilts, the eyes look up and the dot orbits the head. |
| `Writing` | `` | `3` | Streaming: it looks down and reads along the line the dot writes under it. |
| `Done` | `` | `4` | Finished: a happy squint while the dot turns into a sparkle. |
| `Error` | `` | `5` | Failed: one shake that dies down, worried brows and a drooping dot. |

### `AiMascotTone` (enum)

Where an AiMascot's body color comes from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` | The accent with accent-foreground eyes. |
| `Ink` | `` | `1` | The foreground ink with background eyes. |
| `Soft` | `` | `2` | A muted surface with a hairline border and foreground eyes. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

A small assistant character that shows what an AI is doing (1:1 port of official `TKCode.Arc.AiMascot`): a soft pebble with pill eyes, a quiet analytical crescent form shade, contact shadow, and expressive companion dot. Idle breathes, floats, blinks and glances around. Listening leans in with wider eyes while the dot pulses like a voice level. Thinking tilts the head and looks up as the dot orbits behind and in front. Writing looks down and reads along a seamless line the dot writes, then the pen lifts and returns. Done squints happily as the dot turns into a 4-point sparkle. Error shakes once and shows worried brows. Set Status from your assistant's phases; leave it to play through every state on a loop. The mascot is a fixed square of Size px (from 8 px up; below 56 px a compact framing takes over). Powered by a retained DrawingSurface and a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.

Use AiMascot to communicate live AI assistant phases without cluttering the layout. Keep Announce enabled only on the primary status-bearing mascot, and prefer compact sizes (< 56 px) inline next to chat messages.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Expressive animated Arc AI assistant character.

## Responsive and platform behavior

- Use AiMascot to communicate live AI assistant phases without cluttering the layout.

## Performance

- Powered by a retained DrawingSurface and a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Overview

Leave Status unset to play through every state on a loop, or pick any status to watch the 420 ms critically damped pose blend. Move the pointer across the mascot for spring-driven gaze tracking, or click it for a tactile bounce.

````csharp
AiMascotSamples.CreateAtlas();
````

### All states

Each assistant phase has its own continuous kinematics: Idle breathing & glances, Listening voice-level pulse, Thinking dual-layer orbit, seamless Writing pen cycle, Done happy squint & sparkle, and Error decaying shake with worried brows.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiMascot { Status = AiMascotStatus.Idle, Size = 84f },
        new AiMascot { Status = AiMascotStatus.Listening, Size = 84f },
        new AiMascot { Status = AiMascotStatus.Thinking, Size = 84f },
        new AiMascot { Status = AiMascotStatus.Writing, Size = 84f },
        new AiMascot { Status = AiMascotStatus.Done, Size = 84f },
        new AiMascot { Status = AiMascotStatus.Error, Size = 84f },
    ],
};
````

### Sizes & compact framing

The mascot is a fixed square of Size px that never reflows its parent. Below 56 px the compact framing takes over: tighter crop around the body, enlarged eyes/dot/sparkle, and no ground shadow.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiMascot { Status = AiMascotStatus.Idle, Size = 24f },   // inline compact
        new AiMascot { Status = AiMascotStatus.Thinking, Size = 40f }, // compact
        new AiMascot { Status = AiMascotStatus.Writing, Size = 56f },  // regular threshold
        new AiMascot { Status = AiMascotStatus.Listening, Size = 96f },
        new AiMascot { Status = AiMascotStatus.Done, Size = 144f },    // empty-state hero
    ],
};
````

### Tones & custom colors

Choose Accent, Ink, or Soft (muted surface with a 1 px hairline border), or pass BodyColor to automatically derive high-contrast OKLab dark-mixed eyes.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiMascot { Status = AiMascotStatus.Idle, Tone = AiMascotTone.Accent },
        new AiMascot { Status = AiMascotStatus.Idle, Tone = AiMascotTone.Ink },
        new AiMascot { Status = AiMascotStatus.Idle, Tone = AiMascotTone.Soft },
        new AiMascot { Status = AiMascotStatus.Done, BodyColor = Color.FromRgb(0x77, 0x47, 0xFF) },
        new AiMascot
        {
            Status = AiMascotStatus.Thinking,
            BodyColor = Color.FromRgb(0x14, 0xB8, 0xA6),
            EyeColor = Color.White,
            DotColor = Color.FromRgb(0xF5, 0x9E, 0x0B),
        },
    ],
};
````

### Pointer gaze & reduced motion

Eyes follow the pointer on a critically damped spring (except during Thinking and Writing, which keep their own focus). Under Reduced motion, each state snaps in place to its crisp still representative pose.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiMascot { Status = AiMascotStatus.Idle, FollowPointer = AiMascotPointerFollow.Page },
        new AiMascot { Status = AiMascotStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Reduced },
    ],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiMascot.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
