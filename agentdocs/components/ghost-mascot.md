# Ghost mascot

> Playful floating ghost assistant with reactive eyes.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.GhostMascot`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Mascots`
- Gallery: https://awaui.com/arc/ai/ghost-mascot
- Canonical markdown: https://awaui.com/arc/components/ghost-mascot.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need playful floating ghost assistant with reactive eyes.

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
new GhostMascot { Size = 152, AssistantName = "Atlas", ShowStatusLabel = false };
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Special.Ai

<GhostMascot Size="152" AssistantName="Atlas" ShowStatusLabel="false" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | `set` | `configuration` | Full accessible name override. |
| `Announce` | `bool` | `false` | `set` | `configuration` | Sets aria-live="polite" when true. |
| `AssistantName` | `string` | `"Assistant"` | `set` | `configuration` | Name interpolated into SpokenName / aria-label. |
| `EyeColor` | `Color?` | `null` | `set` | `configuration` | Custom color for eyes, happy/sleepy arcs, and smile. |
| `FollowPointer` | `bool` | `true` | `set` | `configuration` | Subtly steers the critically damped eyes toward the cursor on hover. |
| `GroundColor` | `Color?` | `null` | `set` | `configuration` | Custom floating drop shadow color. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes the animation clock on the exact current frame and resumes cleanly. |
| `Labels` | `GhostMascotLabels` | `new()` | `set` | `configuration` | Localizable status words and LabelFormat string. |
| `MarkColor` | `Color?` | `null` | `set` | `configuration` | Custom color for thinking swirl, writing pen & line, done sparkle, and sleep Z marks. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `ShadeColor` | `Color?` | `null` | `set` | `configuration` | Custom clipped form shade color. |
| `SheetColor` | `Color?` | `null` | `set` | `configuration` | Custom sheet fill overriding Tone; automatically derives dark OKLab eyes unless EyeColor is set. |
| `ShowGround` | `bool` | `true` | `set` | `configuration` | Draws the height-responsive floating ground shadow at 56 px and up. |
| `ShowStatusLabel` | `bool` | `true` | `set` | `configuration` | Shows the compact status pill beneath the mascot (updated via fine-grained text binding with 0 DOM rebuilds). |
| `Size` | `float` | `96f` | `set` | `configuration` | Square canvas size in logical px (8..1024). Below 56 px activates the compact drawing. |
| `Status` | `GhostMascotStatus?` | `null` | `set` | `configuration` | Explicit pose (Idle, Listening, Thinking, Writing, Done, Error, Sleeping). Null runs the 6-state self-play showcase. |
| `TapBounce` | `bool` | `true` | `set` | `configuration` | Triggers a volume-preserving squash-and-stretch hop when tapped. |
| `Tone` | `GhostMascotTone` | `Accent` | `set` | `configuration` | Theme palette: Accent, Sheet (raised + hairline), Ink, Neutral, or Muted. |
| `OnReady` | `Action<GhostMascot>?` | `null` | `set` | `callback` | Optional callback delivering the mounted component instance for imperative control or testing. |
| `OnStatusChanged` | `Action<GhostMascotStatus>?` | `null` | `set` | `callback` | Callback raised when self-play advances to a new state. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BlinkNow` | `double` | `not extracted` | `get` | `read-only` | Read-only blink now state exposed by the component. |
| `BodyGeometry` | `VectorPath` | `not extracted` | `get` | `read-only` | Read-only body geometry state exposed by the component. |
| `BounceNow` | `ValueTuple<double, double, double>` | `not extracted` | `get` | `read-only` | Read-only bounce now state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `Clock` | `double` | `not extracted` | `get` | `read-only` | Read-only clock state exposed by the component. |
| `EffectiveStatus` | `GhostMascotStatus` | `not extracted` | `get` | `read-only` | Read-only effective status state exposed by the component. |
| `FloatOffset` | `double` | `not extracted` | `get` | `read-only` | Read-only float offset state exposed by the component. |
| `FloatPhase` | `double` | `not extracted` | `get` | `read-only` | Read-only float phase state exposed by the component. |
| `FloatVelocity` | `double` | `not extracted` | `get` | `read-only` | Read-only float velocity state exposed by the component. |
| `Gaze` | `ValueTuple<double, double>` | `not extracted` | `get` | `read-only` | Read-only gaze state exposed by the component. |
| `HasHairline` | `bool` | `not extracted` | `get` | `read-only` | Read-only has hairline state exposed by the component. |
| `HemPhase` | `double` | `not extracted` | `get` | `read-only` | Read-only hem phase state exposed by the component. |
| `IsBlending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is blending state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `IsSelfPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is self playing state exposed by the component. |
| `IsStill` | `bool` | `not extracted` | `get` | `read-only` | Read-only is still state exposed by the component. |
| `Layout` | `GhostMascotLayout` | `not extracted` | `get` | `read-only` | Read-only layout state exposed by the component. |
| `Pose` | `ReadOnlySpan<double>` | `not extracted` | `get` | `read-only` | Read-only pose state exposed by the component. |
| `ResolvedBodyColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only resolved body color state exposed by the component. |
| `ResolvedEyeColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only resolved eye color state exposed by the component. |
| `ResolvedGroundColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only resolved ground color state exposed by the component. |
| `ResolvedMarkColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only resolved mark color state exposed by the component. |
| `ResolvedShadeColor` | `Color` | `not extracted` | `get` | `read-only` | Read-only resolved shade color state exposed by the component. |
| `SparkleGrowNow` | `double` | `not extracted` | `get` | `read-only` | Read-only sparkle grow now state exposed by the component. |
| `SpokenName` | `string` | `not extracted` | `get` | `read-only` | The accessible label now: AccessibleName, or the formatted assistant name and status word. |
| `SwirlNow` | `ValueTuple<double, double>` | `not extracted` | `get` | `read-only` | Read-only swirl now state exposed by the component. |
| `SwirlPhase` | `double` | `not extracted` | `get` | `read-only` | Read-only swirl phase state exposed by the component. |
| `WobbleNow` | `double` | `not extracted` | `get` | `read-only` | Read-only wobble now state exposed by the component. |
| `WritePhase` | `double` | `not extracted` | `get` | `read-only` | Read-only write phase state exposed by the component. |
| `WritingNow` | `ValueTuple<double, double, double>` | `not extracted` | `get` | `read-only` | Read-only writing now state exposed by the component. |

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

### `GhostMascotLabels` (class)

Every word a GhostMascot speaks, in English by default: the status words of its accessible label and the pattern that joins the assistant's name to them ("Assistant, thinking"). Replace the instance (or set its properties) to translate or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `` | The status word while idle. |
| `Listening` | `string` | `` | The status word while listening. |
| `Thinking` | `string` | `` | The status word while thinking. |
| `Writing` | `string` | `` | The status word while writing. |
| `Done` | `string` | `` | The status word once done. |
| `Error` | `string` | `` | The status word after an error. |
| `Sleeping` | `string` | `` | The status word while sleeping. |
| `LabelFormat` | `string` | `` | The accessible label pattern: `{0}` is the assistant's name, `{1}` the status word. |

### `GhostMascotLayout` (class)

Where a GhostMascot draws its parts, in a 100 unit square: the regular drawing (56px and up) and the compact one, which frames the ghost tighter and enlarges the eyes and marks so they stay legible at 24px.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Frame` | `double` | `` | The ghost's scale within the square (the compact drawing zooms in around FramePivot). |
| `FramePivot` | `Point` | `` | The point the compact framing zooms around. |
| `EyeScale` | `double` | `` | The eyes' size relative to the regular drawing. |
| `Stroke` | `double` | `` | The marks' stroke weight relative to the regular drawing. |
| `Motion` | `double` | `` | How far the ghost moves (float, lift, lean) relative to the regular drawing. |
| `SwirlCenter` | `Point` | `` | The center of the thinking swirl. |
| `SwirlRadius` | `double` | `` | The outer radius of the swirl. |
| `SparkleCenter` | `Point` | `` | The center of the done sparkle. |
| `SparkleSize` | `double` | `` | The sparkle's half size. |
| `LineY` | `double` | `` | The writing line's height. |
| `LineStart` | `double` | `` | Where the writing line starts. |
| `LineEnd` | `double` | `` | Where the writing line ends. |
| `PenLength` | `double` | `` | The pen's length. |
| `HasGround` | `bool` | `` | Whether the floating ground shadow can be drawn. |

### `GhostMascotStatus` (enum)

What the assistant behind a GhostMascot is doing; each status has its own pose, face and marks.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Ready: the ghost floats, blinks now and then and glances around. |
| `Listening` | `` | `1` | Listening (a microphone is open): it comes forward with wide eyes and a small head tilt. |
| `Thinking` | `` | `2` | Thinking (waiting for the first token): it drifts up, turns translucent and looks up at a swirl that curls in and out. |
| `Writing` | `` | `3` | Writing (streaming): it leans toward a line it writes with a tiny pen, eyes on the tip. |
| `Done` | `` | `4` | Done: it lifts with happy eyes, a small smile and a sparkle. |
| `Error` | `` | `5` | Failed: it wobbles once, sinks and droops its eyes. |
| `Sleeping` | `` | `6` | Sleeping (standby): settles gently with peacefully closed eyes and slow floating Z marks. |

### `GhostMascotTone` (enum)

The theme color a GhostMascot's sheet takes when no SheetColor is set. Preserves legacy Neutral and Muted values alongside official Accent, Sheet, and Ink treatments.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` | Foreground ink sheet with background-colored eyes (legacy alias of Ink). |
| `Accent` | `` | `1` | The accent color with accent-foreground eyes (default). |
| `Muted` | `` | `2` | Soft muted surface sheet with a hairline edge and foreground eyes (marks keep the accent). |
| `Sheet` | `` | `3` | The classic pale ghost: a raised surface with a hairline edge and foreground eyes; the marks keep the accent. |
| `Ink` | `` | `4` | The foreground ink with background-colored eyes. |

## Implementation notes

A floating ghost mascot that shows what an assistant is doing (1:1 port of official `TKCode.Arc`'s `GhostMascot`): a soft sheet whose two-wave hem ripples while it hovers, a quiet form shade clipped to the sheet, two expressive eyes on a critically damped spring, pointer follow, playful tap bounce, and per-status poses (Idle, Listening, Thinking, Writing, Done, Error, Sleeping). Every status change blends from the pose on screen over 400ms on a velocity-preserving cubic Hermite. Rendered on a retained DrawingSurface driven by UIClock -> InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- A floating ghost mascot that shows what an assistant is doing (1:1 port of official `TKCode.Arc`'s `GhostMascot`): a soft sheet whose two-wave hem ripples while it hovers, a quiet form shade clipped to the sheet, two expressive eyes on a critically damped spring, pointer follow, playful tap bounce, and per-status poses (Idle, Listening, Thinking, Writing, Done, Error, Sleeping).

## Responsive and platform behavior

- A floating ghost mascot that shows what an assistant is doing (1:1 port of official `TKCode.Arc`'s `GhostMascot`): a soft sheet whose two-wave hem ripples while it hovers, a quiet form shade clipped to the sheet, two expressive eyes on a critically damped spring, pointer follow, playful tap bounce, and per-status poses (Idle, Listening, Thinking, Writing, Done, Error, Sleeping).

## Performance

- Rendered on a retained DrawingSurface driven by UIClock -> InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive Ghost Mascot

Hover over the mascot so its critically damped eyes follow your cursor, tap to bounce, or switch statuses to watch every pose value blend over 400ms on a velocity-preserving cubic Hermite with zero per-frame DOM rebuilds.

````csharp
new GhostMascot { Size = 152, AssistantName = "Atlas", ShowStatusLabel = false };
````

`.awaui` form:

````xml
@using AwA.Arc.Special.Ai

<GhostMascot Size="152" AssistantName="Atlas" ShowStatusLabel="false" />
````

### All Assistant States

Idle floats and glances, Listening leans forward with wide eyes, Thinking drifts translucent toward an inward spiral swirl, Writing tracks a tiny pen word by word, Done smiles with twin four-point sparkles, Error wobbles once and droops, and Sleeping rests with rising Z marks.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new GhostMascot { Status = GhostMascotStatus.Thinking, Size = 88f },
        new GhostMascot { Status = GhostMascotStatus.Writing, Size = 88f },
        new GhostMascot { Status = GhostMascotStatus.Done, Size = 88f },
    ],
};
````

### Tones & Custom OKLab Palette

Choose Accent, classic pale Sheet (with 1px hairline border), Ink, or Muted — or pass any custom SheetColor and let OKLab automatically derive high-contrast eyes and clipped form shade.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new GhostMascot { Tone = GhostMascotTone.Sheet, Status = GhostMascotStatus.Thinking },
        new GhostMascot { SheetColor = Color.FromRgb(0x63, 0x66, 0xF1), MarkColor = Color.FromRgb(0xF5, 0x9E, 0x0B) },
    ],
};
````

### Sizes & Compact Mode (< 56 px)

Below 56 px, GhostMascot switches to its compact framing: 1.2x zoom around the head, 1.35x eye scale, 1.75x mark strokes, gentler motion, and no ground shadow so 24 px inline badges stay crisp.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new GhostMascot { Size = 24f, Status = GhostMascotStatus.Thinking, ShowStatusLabel = false },
        new GhostMascot { Size = 96f, Status = GhostMascotStatus.Thinking },
    ],
};
````

### Motion Levels (Full / Reduced / Off)

Under Reduced or Off motion, the mascot switches directly to crisp representative poses (half-drawn swirl, half-written line, full sparkle) without floating, blinking, or wobbling, stopping its clock when idle.

````csharp
new GhostMascot { Status = GhostMascotStatus.Writing, MotionLevelOverride = ArcMotionLevel.Reduced };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Mascots/Ai/GhostMascot.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
