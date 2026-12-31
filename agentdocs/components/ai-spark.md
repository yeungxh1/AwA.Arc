# AI spark

> Animated AI sparkle trigger button and aura.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AiSpark`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Mascots`
- Gallery: https://awaui.com/arc/ai/ai-spark
- Canonical markdown: https://awaui.com/arc/components/ai-spark.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need animated AI sparkle trigger button and aura.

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
new AiSpark { Size = 120, Luminescence = false };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | `set` | `configuration` | Accessible name override; null uses the label (in labelled variants) or the status phrase. |
| `Announce` | `bool` | `true` | `set` | `configuration` | Announces status changes as a polite live region when Status is explicitly set. |
| `InheritColor` | `Color?` | `null` | `set` | `configuration` | Optional inherited foreground color used when Tone is Inherit. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes the animation in place; resuming continues from the exact same phase. |
| `Label` | `string?` | `null` | `set` | `configuration` | Explicit label override for Pill, Button, and Inline variants ("Reading 12 files"). |
| `Labels` | `AiSparkLabels` | `AiSparkLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Luminescence` | `bool` | `true` | `set` | `configuration` | Enables soft OKLCH radial and conic luminescence behind the rays. |
| `MarkColor` | `Color?` | `null` | `set` | `configuration` | Explicit color override for the mark, taking precedence over Tone. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion override (Full, Reduced, Off). |
| `Size` | `float` | `NaN (auto)` | `set` | `configuration` | Mark or tile side in px; NaN uses the variant's designed default (24 / 32 / 16 / 16 / 14). |
| `Speed` | `double` | `1` | `set` | `configuration` | Speed multiplier applied to every loop and spin (1.0 is the designed pace). |
| `Status` | `AiSparkStatus?` | `null` | `set` | `configuration` | Idle, Thinking, Writing (Generating), Done, Error, or null for automatic self-play. |
| `Tone` | `AiSparkTone` | `Accent` | `set` | `configuration` | Accent, Foreground, Muted, Soft, or Inherit. Error always eases in OKLab toward a muted danger tone. |
| `Twinkle` | `bool` | `true` | `set` | `configuration` | Slow breathing twinkle while idle. Turn off for a completely still idle mark. |
| `Variant` | `AiSparkVariant` | `Mark` | `set` | `configuration` | Mark (24 px), Pill (28 px capsule), Avatar (32 px tile), Button (32 px interactive), or Inline (14 px text flow). |
| `OnClick` | `Action?` | `null` | `set` | `callback` | Invoked when the spark is clicked or activated via keyboard (Space/Enter in Button). |
| `OnReady` | `Action<AiSpark>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnStatusChanged` | `Action<AiSparkStatus>?` | `null` | `set` | `callback` | Invoked whenever EffectiveStatus changes (explicitly, via self-play, or via click cycling). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `EffectiveStatus` | `AiSparkStatus` | `not extracted` | `get` | `read-only` | Read-only effective status state exposed by the component. |
| `IsLabelCrossfading` | `bool` | `not extracted` | `get` | `read-only` | Read-only is label crossfading state exposed by the component. |
| `IsLabelShimmering` | `bool` | `not extracted` | `get` | `read-only` | Read-only is label shimmering state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `LabelText` | `string` | `not extracted` | `get` | `read-only` | Read-only label text state exposed by the component. |
| `Mark` | `AiSparkMark` | `not extracted` | `get` | `read-only` | Read-only mark state exposed by the component. |
| `ResolvedSize` | `float` | `not extracted` | `get` | `read-only` | Read-only resolved size state exposed by the component. |
| `SpokenName` | `string` | `not extracted` | `get` | `read-only` | The accessible name: AccessibleName, the visible label, or the spoken status phrase. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AiSparkLabels` (class)

Every word an AiSpark shows or announces, in English by default: the pill/button/inline status labels and the spoken phrases the mark uses as its accessible name. Replace the instance (or set its properties) to translate or reword. Matches official `TKCode.Arc.AiSparkLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `string` | `` | The label while idle. |
| `Thinking` | `string` | `` | The label while thinking. |
| `Writing` | `string` | `` | The label while writing / generating. |
| `Done` | `string` | `` | The label once done. |
| `Error` | `string` | `` | The label after an error. |
| `ReadyPhrase` | `string` | `` | The accessible name while idle. |
| `ThinkingPhrase` | `string` | `` | The accessible name while thinking. |
| `WritingPhrase` | `string` | `` | The accessible name while writing / generating. |
| `DonePhrase` | `string` | `` | The accessible name once done. |
| `ErrorPhrase` | `string` | `` | The accessible name after an error. |

### `AiSparkMark` (class)

The drawn spark engine of AiSpark, ported 1:1 from official `TKCode.Arc.AiSparkMark` onto AwAUI's retained DrawingSurface with zero per-frame simulation allocations: four tapered primary rays, four lighter diagonals (dots under 18 px), a soft core, subtle OKLCH radial &amp; conic luminescence, two orbiting satellite particles while writing (40 px and up), and for the avatar a round tinted tile. Every status transition blends from the mark's live pose and velocity on a critically damped spring (Blend), done gathers toward the core while spin glides home monotonically on a cubic Hermite curve to the next quarter turn, and error plays a decaying shake while easing to a muted danger tone in OKLab.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `EffectiveStatus` | `AiSparkStatus` | `` | Structured data supplied by the consuming application. |
| `IsSelfPlaying` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `RequestedStatus` | `AiSparkStatus?` | `` | Structured data supplied by the consuming application. |
| `IsTile` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Angle` | `double` | `` | Numeric value supplied by the consuming application. |
| `SpinSpeedNow` | `double` | `` | Numeric value supplied by the consuming application. |
| `IsBlending` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ErrorMix` | `double` | `` | Numeric value supplied by the consuming application. |
| `ParticleOpacity` | `double` | `` | Numeric value supplied by the consuming application. |
| `GatherNow` | `double` | `` | Numeric value supplied by the consuming application. |
| `ShakeNow` | `double` | `` | Numeric value supplied by the consuming application. |
| `Pose` | `ReadOnlySpan<double>` | `` | Structured data supplied by the consuming application. |
| `RayColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `SoftColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `DimColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `TileColor` | `Color` | `` | Structured data supplied by the consuming application. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `` | Structured data supplied by the consuming application. |
| `MarkSide` | `double` | `` | Numeric value supplied by the consuming application. |
| `HoverBoost` | `double` | `` | Hover luminescence boost [0, 1] used by interactive variants. |

### `AiSparkStatus` (enum)

What the AI behind an AiSpark is doing; each status has its own pose and motion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Ready: a slow breath of the whole mark while one diagonal at a time reaches out (see Twinkle). |
| `Thinking` | `` | `1` | Thinking: one crest ripples around the ring every 1.9 s while the mark turns at 26 degrees per second. |
| `Writing` | `` | `2` | Writing / Generating: a lub-dub heartbeat every 1.04 s, axes firing in sequence, turning at 46 degrees per second. |
| `Generating` | `` | `2` | Official `TKCode.Arc` alias for Writing. |
| `Done` | `` | `3` | Done: the rays gather toward the center and settle at rest while the spin glides home. |
| `Error` | `` | `4` | Failed or aborted: one small decaying shake, shorter rays, dimmer diagonals and a muted danger tone. |

### `AiSparkTone` (enum)

The semantic color of an AiSpark; the diagonals and the core use a lighter tone of it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` | The theme accent color. |
| `Foreground` | `` | `1` | The foreground text color. |
| `Muted` | `` | `2` | The muted text color. |
| `Soft` | `` | `3` | A softened accent tone mixed toward the surface (backward-compatible Arc tone). |
| `Inherit` | `` | `4` | The inherited foreground color of the surrounding text. |

### `AiSparkVariant` (enum)

Visual presentation variant of an AiSpark.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mark` | `` | `0` | The spark mark alone (24 px default). |
| `Pill` | `` | `1` | The spark with a crossfading, busy-shimmering status label in a quiet bordered 28 px capsule (16 px mark). |
| `Avatar` | `` | `2` | The spark in a round, lightly tinted tile (32 px default; mark is 56% of the tile). |
| `Button` | `` | `3` | An interactive 32 px capsule button pairing the spark mark with a crossfading label, hover/press feedback, and keyboard activation. |
| `Inline` | `` | `4` | A compact frameless inline spark + label designed to sit inside a line of text (14 px default mark). |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

An animated Arc AI spark mark: four tapered primary rays and four lighter diagonal rays (dots under 18 px) around a soft core with OKLCH radial/conic luminescence and writing satellite sparks (40 px and up). Ported 1:1 from official `TKCode.Arc.AiSpark` onto a single retained DrawingSurface driven by UIClock → InvalidatePaint with zero per-frame DOM rebuilds. Each status is its own motion: a 6.4 s breath &amp; diagonal twinkle at rest, a 1.9 s ripple spin while thinking, a 1.04 s lub-dub heartbeat with orbiting particles while writing, a gather &amp; monotonic spin glide home when done, and a decaying shake with OKLab danger tone easing on error. Leave Status unset ( ) for self-play through idle, thinking, writing, and done.

Use AiSpark as a compact 16–24 px mark inside chat messages or headers, Pill for live status updates with crossfading shimmering labels, Avatar for round assistant badges, Button for AI action triggers, and Inline inside prose.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated AI sparkle trigger button and aura.
- An animated Arc AI spark mark: four tapered primary rays and four lighter diagonal rays (dots under 18 px) around a soft core with OKLCH radial/conic luminescence and writing satellite sparks (40 px and up).
- Each status is its own motion: a 6.4 s breath &amp; diagonal twinkle at rest, a 1.9 s ripple spin while thinking, a 1.04 s lub-dub heartbeat with orbiting particles while writing, a gather &amp; monotonic spin glide home when done, and a decaying shake with OKLab danger tone easing on error.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive state blend & self-play

Every state change blends smoothly from the mark's live pose and velocity via a critically damped spring (0.48 s visual duration), with monotonic cubic-Hermite spin glide home, done gather, error shake, and 0 per-frame DOM rebuilds.

````csharp
new AiSpark { Size = 120, Luminescence = false };
````

### All five variants

Mark (24 px standalone), Pill (28 px capsule with crossfading & shimmering label), Avatar (32 px OKLab tinted tile with 56% mark ratio), Button (32 px interactive capsule), and Inline (compact text-flow status).

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Thinking },
        new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking },
        new AiSpark { Variant = AiSparkVariant.Avatar, Status = AiSparkStatus.Writing },
        new AiSpark { Variant = AiSparkVariant.Button, Status = AiSparkStatus.Idle, Label = "Ask AI" },
        new AiSpark { Variant = AiSparkVariant.Inline, Status = AiSparkStatus.Writing, Label = "drafting reply" },
    ],
};
````

### Optical weight hinting & satellite particles

Rays automatically thicken below 32 px on a log scale (1.3× at 16 px), diagonals simplify into crisp dots below 18 px, and two orbiting satellite sparks fade in while writing at 40 px and above.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 14f },
        new AiSpark { Variant = AiSparkVariant.Mark, Status = AiSparkStatus.Writing, Size = 48f },
    ],
};
````

### Semantic tones & custom MarkColor

Diagonals, core, luminescence, and avatar tiles are derived automatically in OKLab from Accent, Foreground, Muted, Soft, Inherit, or any explicit MarkColor.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiSpark { Variant = AiSparkVariant.Avatar, Tone = AiSparkTone.Accent, Size = 40f },
        new AiSpark { Variant = AiSparkVariant.Avatar, MarkColor = Color.FromRgb(0x7C, 0x3A, 0xED), Size = 40f },
    ],
};
````

### Motion levels (Full, Reduced, Off)

Full runs continuous loops, spin, gather, shake, particles, and shimmer. Reduced uses calm still poses with a 200 ms ease-out blend and no spin/shake. Off switches immediately with zero active timers.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Reduced },
        new AiSpark { Variant = AiSparkVariant.Pill, Status = AiSparkStatus.Thinking, MotionLevelOverride = ArcMotionLevel.Off },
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

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiSpark.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
