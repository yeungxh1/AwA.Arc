# Building blocks

> Animated modular AI capability stack illustration.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.BuildingBlocks`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Mascots`
- Gallery: https://awaui.com/arc/ai/building-blocks
- Canonical markdown: https://awaui.com/arc/components/building-blocks.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need animated modular AI capability stack illustration.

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
new BuildingBlocks();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsReplay` | `bool` | `false` | `set` | `configuration` | Shows the Replay button on Ready for app-driven builds (non-looping simulated builds always show Replay on Ready). |
| `Duration` | `TimeSpan?` | `null` | `set` | `configuration` | Optional TimeSpan duration override (takes precedence over DurationSeconds when set). |
| `DurationSeconds` | `double` | `4.8` | `set` | `configuration` | One build duration in seconds (split evenly over the three phases; clamped to at least 2.4 s). |
| `IsLabelVisible` | `bool` | `true` | `set` | `configuration` | Shows the status line under the stage: status mark, crossfading phase label, and Replay button. |
| `IsLooping` | `bool` | `true` | `set` | `configuration` | Replays simulated builds after a 1.6 s Ready hold, or re-assembles Building runs while active (Reduced/Off always play once). |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes the build clock and transitions cleanly with zero active timers. |
| `Labels` | `BuildingBlocksLabels` | `Default` | `set` | `configuration` | Custom wording for Idle, Layout, Components, Styling, Ready, Replay, and simulated accessible description. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `ProductImage` | `Bitmap?` | `null` | `set` | `configuration` | Optional photo to fade into the product card as styling finishes. Owned by the caller. |
| `Size` | `BuildingBlocksSize` | `BuildingBlocksSize.Medium` | `set` | `configuration` | Preset width the frame grows to: Small 280 px, Medium 400 px, Large 560 px (never past the container). |
| `StageWidth` | `float?` | `null` | `set` | `configuration` | Explicit stage width in pixels overriding Size when finite and positive. |
| `Status` | `BuildingBlocksStatus?` | `null` | `set` | `configuration` | Idle (dashed slots), Building (phased build), Done (fast-forward to Ready), or null for the simulated loop. |
| `Tint` | `Color?` | `null` | `set` | `configuration` | Explicit brand/product tint color overriding Tone. |
| `Tone` | `BuildingBlocksTone` | `BuildingBlocksTone.Accent` | `set` | `configuration` | Tint source when Tint is unset: Accent or Neutral (Monochrome). |
| `Portraits` | `IReadOnlyList<Bitmap>?` | `null` | `set` | `data` | Up to three portraits for the header and avatar row. Owned by the caller. |
| `OnPhaseChanged` | `Action<BuildingBlocksPhase>?` | `null` | `set` | `callback` | Callback invoked whenever the visible Phase changes. |
| `OnReady` | `Action<BuildingBlocks>?` | `null` | `set` | `callback` | Invoked on mount with this component instance. |
| `OnReplay` | `Action?` | `null` | `set` | `callback` | Callback invoked when the user activates Replay. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `DisplayedLabel` | `string` | `not extracted` | `get` | `read-only` | Read-only displayed label state exposed by the component. |
| `EffectiveDurationSeconds` | `double` | `not extracted` | `get` | `read-only` | Read-only effective duration seconds state exposed by the component. |
| `EffectiveLabels` | `BuildingBlocksLabels` | `not extracted` | `get` | `read-only` | Read-only effective labels state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is loop active state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `Phase` | `BuildingBlocksPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `ShowsReplay` | `bool` | `not extracted` | `get` | `read-only` | Read-only shows replay state exposed by the component. |
| `TargetWidth` | `float` | `not extracted` | `get` | `read-only` | Target width the frame grows to before container clamping (Small 280, Medium 400, Large 560, or explicit StageWidth). |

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

### `BuildingBlocksLabels` (class)

Every word BuildingBlocks shows or says, in English by default. Replace the whole object to localize or to name the thing being built (`Ready = "Your dashboard is ready"`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `` | The label of an empty frame, before the first prompt. |
| `Layout` | `string` | `` | The label while the blocks fly in. |
| `Components` | `string` | `` | The label while the placeholders fill with content. |
| `Styling` | `string` | `` | The label of the styling pass. |
| `Ready` | `string` | `` | The label once the app is built. |
| `Replay` | `string` | `` | The Replay button on Ready. |
| `Simulated` | `string` | `` | What assistive technology hears about the built-in sample: nothing was really generated. |

### `BuildingBlocksPhase` (enum)

The phase a BuildingBlocks shows in its status line.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing is being built yet: the frame shows its dashed slots and the idle label. |
| `Layout` | `` | `1` | The blocks fly in and land as tinted placeholders ("Laying out"). |
| `Components` | `` | `2` | The placeholders fill with neutral content ("Adding components"). |
| `Styling` | `` | `3` | The tint, the photos and the switch arrive ("Styling"). |
| `Ready` | `` | `4` | The app is built ("Ready"). |

### `BuildingBlocksSize` (enum)

The width a BuildingBlocks grows to (it never grows past its container).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` | 280px. |
| `Medium` | `` | `1` | 400px. |
| `Large` | `` | `2` | 560px. |

### `BuildingBlocksStatus` (enum)

What the app tells a BuildingBlocks about its generation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing is being built yet: the frame shows its dashed slots and the idle label. |
| `Building` | `` | `1` | The request runs: the phases play over the configured duration and re-assemble while looping. |
| `Done` | `` | `2` | The result has arrived: the remaining phases fast forward and the stage settles on Ready. |

### `BuildingBlocksTone` (enum)

Where the tint of a BuildingBlocks comes from when no Tint is set.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Accent` | `` | `0` | The theme's accent. |
| `Neutral` | `` | `1` | The foreground color, for a monochrome build. |
| `Monochrome` | `` | `1` | Backward-compatible alias for Neutral. |

## Implementation notes

An animated "AI is building your app" visual ported 1:1 from official `TKCode.Arc.BuildingBlocks` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations. Six rounded blocks (nav bar, hero card with generated gradient photo, sparkline chart, avatar row with generated portraits, settings row with sliding switch, and pill CTA button) fly in on a bounce-free critically damped spring (0.52 s, 40 ms stagger), land as tinted placeholders, crossfade into neutral content while bars and chart lines draw in, and pick up the semantic tint in a styling pass — while the status line steps through Laying out, Adding components, Styling, and Ready. Map your request to Status: Building while running, Done when the result arrives (fast-forwarding remaining layers), or Idle before the first prompt. Leave Status to play the built-in simulated build.

Bind Status to your generation request (Idle before submit, Building while streaming, Done when the artifact is ready) so BuildingBlocks fast-forwards cleanly without jarring cuts. Leave Status null for documentation previews and landing-page illustrations.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated modular AI capability stack illustration.
- An animated "AI is building your app" visual ported 1:1 from official `TKCode.Arc.BuildingBlocks` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.
- Six rounded blocks (nav bar, hero card with generated gradient photo, sparkline chart, avatar row with generated portraits, settings row with sliding switch, and pill CTA button) fly in on a bounce-free critically damped spring (0.52 s, 40 ms stagger), land as tinted placeholders, crossfade into neutral content while bars and chart lines draw in, and pick up the semantic tint in a styling pass — while the status line steps through Laying out, Adding components, Styling, and Ready.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- An animated "AI is building your app" visual ported 1:1 from official `TKCode.Arc.BuildingBlocks` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive build lifecycle & phase controls

Six modular blocks (nav bar, hero card with a product photo, sparkline chart, avatar row with three portraits, settings row with sliding toggle, and pill CTA) fly in on a critically damped 520 ms spring with 0 per-frame DOM rebuilds.

````csharp
new BuildingBlocks();
````

### Preset sizes & proportional scaling

Small (280 px, narrow 12 px status label), Medium (400 px reference width), and Large (560 px). Frame radii, block radii, strokes, charts, and portraits all scale smoothly with width while never overflowing the container.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new BuildingBlocks { Size = BuildingBlocksSize.Small },
        new BuildingBlocks { Size = BuildingBlocksSize.Medium },
        new BuildingBlocks { Size = BuildingBlocksSize.Large },
    ],
};
````

### Semantic tones & custom OKLCH brand Tint

Switch between Accent, Neutral (Monochrome), or any explicit Tint color. Button foreground ink automatically chooses white or black by WCAG contrast ratio against custom tints.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new BuildingBlocks { Tone = BuildingBlocksTone.Neutral },
        new BuildingBlocks { Tint = Color.FromRgb(0x16, 0xA3, 0x4A) },
    ],
};
````

### Custom wording & Replay action

Supply a BuildingBlocksLabels instance to localize every phase or describe the artifact being generated, paired with AllowsReplay on Ready.

````csharp
new BuildingBlocks
{
    Status = BuildingBlocksStatus.Done,
    AllowsReplay = true,
    Labels = new BuildingBlocksLabels
    {
        Ready = "Your analytics workspace is ready",
        Replay = "Build again",
    },
};
````

### Motion levels (Full, Reduced, Off)

Full runs staggered bounce-free flights, chart draw-in, sliding toggle, and the 300 ms running mark light. Reduced plays once with calm 240 ms crossfades and no travel. Off settles immediately with zero active timers.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new BuildingBlocks { MotionLevelOverride = ArcMotionLevel.Full },
        new BuildingBlocks { MotionLevelOverride = ArcMotionLevel.Reduced },
        new BuildingBlocks { MotionLevelOverride = ArcMotionLevel.Off },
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

- `src/AwA.Arc.Special.Ai.Mascots/Ai/BuildingBlocks.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
