---
title: "Building blocks"
summary: "An animated generative-UI assembly illustration: six rounded UI blocks fly into a miniature app frame with zero bounce, fill with realistic content, and adopt the brand tint while the status line steps from Laying out to Ready."
---

<Demo name="Interactive build lifecycle & phase controls" />

## When to use

`BuildingBlocks` provides an animated loading and onboarding illustration tailored for AI app, page, and dashboard builders. Six rounded UI modules—a navigation bar, a hero card with a product photo, a sparkline chart, an avatar row with generated portraits, a settings row with a sliding switch, and a pill CTA button—fly into dashed slots on a critically damped spring (`0.52 s`, `40 ms` stagger), crossfade from tinted placeholders into neutral content as bars and chart lines draw in, and finish with a semantic styling pass while the status line advances through `Laying out`, `Adding components`, `Styling`, and `Ready`.

- **Generative UI loading states**: Show an application, page, or dashboard taking shape while generated code or layout streams from the model.
- **Assistant replies returning live UI**: Give users a calm, structured visual inside the reply bubble before the interactive UI mounts.
- **Landing pages & empty states**: Communicate how an AI builder works in seconds using `Status = null` (simulated loop) or single-pass `AllowsReplay`.

## When not to use

- **Plain text generation**: Use [AiSpark](/arc/ai-spark) or [Text shimmer](/arc/text-shimmer) when the assistant only returns prose.
- **Real step-by-step execution logs**: Use [Agent status](/arc/agent-status) or [Agent plan](/arc/agent-plan) when users need concrete tool names, failures, and measured durations rather than an ambient build pace.
- **Skeleton placeholders mirroring a known static page**: Use [Skeleton](/arc/skeleton) when you want shimmer placeholders matching the exact geometry of an existing screen.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<BuildingBlocks>` with a preset `Size`, `Tone`, and optional `Status`:

```xml
@using AwA.Arc.Special.Ai

<BuildingBlocks
    Size="BuildingBlocksSize.Medium"
    Tone="BuildingBlocksTone.Accent"
    DurationSeconds="4.8"
    AllowsReplay="true" />
```

In C#, map your generation request directly to `Status` (`Idle` → `Building` → `Done`), setting `Duration` (or `DurationSeconds`) close to your typical generation latency; setting `Status = BuildingBlocksStatus.Done` mid-build cleanly fast-forwards any remaining phases to `Ready` without snapping:

```csharp
var blocks = new BuildingBlocks
{
    Size = BuildingBlocksSize.Medium,
    Tone = BuildingBlocksTone.Accent,
    Duration = TimeSpan.FromSeconds(4.8),
    AllowsReplay = true,
    OnPhaseChanged = phase => LogPhase(phase),
    OnReplay = () => RestartGeneration(),
};

blocks.Status = BuildingBlocksStatus.Building;
var artifact = await GenerateUiAsync(prompt);
blocks.Status = BuildingBlocksStatus.Done;
```

Leave `Status` `null` to run the built-in simulated build (which loops after a 1.6 s `Ready` hold when `IsLooping = true`, or pauses on `Ready` with `Replay` when `IsLooping = false`).

### Anatomy

1. **Miniature app frame**: Muted canvas holding dashed target slots for all six blocks, scaling proportionally across `Small` (`280 px`), `Medium` (`400 px`), `Large` (`560 px`), or any explicit `StageWidth` without overflowing its parent container.
2. **Six animated blocks**: Navigation bar, hero card with product photo, sparkline chart, avatar row with portraits, settings row with sliding toggle, and pill CTA button.
3. **Status line (`IsLabelVisible`)**: Fixed-height footer beneath the frame pairing a 4-block running mark (or check mark on `Ready`), crossfading phase label (`Laying out` → `Adding components` → `Styling` → `Ready`), and optional `Replay` button.

### Preset sizes & proportional scaling

<Demo name="Preset sizes & proportional scaling" />

Choose `Small` (`280 px`), `Medium` (`400 px`, default), or `Large` (`560 px`), or pass any positive pixel width via `StageWidth`. Radii, strokes, chart weights, and portraits scale proportionally from 240 px to 880 px without ever overflowing the container; below `320 px` (`IsNarrow == true`), the status label drops to `12 px` type for clean framing.

### Semantic tones & custom OKLCH brand Tint

<Demo name="Semantic tones & custom OKLCH brand Tint" />

Switch `Tone` between `Accent` and `Neutral` (monochrome foreground tint; alias `Monochrome`), or pass any custom brand color to `Tint`. The CTA button foreground ink automatically selects light or dark contrast in OKLCH/WCAG against custom tints.

### Custom wording & Replay action

<Demo name="Custom wording & Replay action" />

Supply a `BuildingBlocksLabels` instance to localize phase labels or name the specific artifact being generated (`Ready = "Your dashboard is ready"`), and enable `AllowsReplay="true"` to surface the `Replay` button on `Ready` and handle `OnReplay`.

### Motion levels (Full, Reduced, Off)

<Demo name="Motion levels (Full, Reduced, Off)" />

Under `Full` motion, blocks fly in with a 40 ms stagger, chart bars and lines draw in, the toggle slides, and the 4-block mark cycles its 300 ms running light. Under `Reduced` motion, phases advance once with calm 240 ms crossfades and zero spatial travel. Under `Off`, states settle immediately with zero active timers. Use `IsPaused = true` to freeze the build clock cleanly on any frame.

### Composition and shell properties

`BuildingBlocks` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Bounce-free block flight**: Six blocks fly into their dashed slots on a critically damped `0.52 s` spring (`40 ms` stagger, all launching within `200 ms`).
- **Content fill & styling pass**: Placeholders crossfade into neutral content over `320 ms` (`60 ms` stagger) as bars grow from the left edge and the sparkline draws over `600 ms`; the styling pass fades in tints, photos, portraits, and the sliding switch over `400 ms`.
- **Phase label & status mark**: Phase labels crossfade (`100 ms` out / `160 ms` in + 2 px rise) inside a fixed line height while a running highlight cycles through the four status-mark squares every `300 ms`.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock` with zero per-frame DOM rebuilds or heap allocations, pausing automatically off-screen.

## Accessibility and keyboard

- **Decorative stage with spoken phases**: The animated miniature frame carries `aria-hidden="true"`, while a polite live region (`aria-live="polite"`) announces phase transitions (`Laying out`, `Adding components`, `Styling`, `Ready`) and attaches `Labels.Simulated` (`aria-description`) when running the built-in loop without repeating announcements on every loop cycle.
- **Accessible Replay button**: When `ShowsReplay` is `true`, `Replay` renders as a real focusable Arc button with a visible label and `OnReplay` activation.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves keyboard focus to the `Replay` button when visible on `Ready` (the decorative frame takes no focus). |
| `Enter` / `Space` | Activates the focused `Replay` button to restart the build animation. |

## API reference

Public properties and callbacks on `BuildingBlocks`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsReplay` | `bool` | `false` | Shows the `Replay` button on `Ready` for app-driven builds (non-looping simulated builds always show `Replay`). |
| `Duration` | `TimeSpan?` | `null` | Optional `TimeSpan` override for one complete build (takes precedence over `DurationSeconds`). |
| `DurationSeconds` | `double` | `4.8` | Build duration in seconds split evenly across the three build phases (clamped to `>= 2.4 s`). |
| `IsLabelVisible` | `bool` | `true` | Shows the status footer beneath the frame (4-block mark, phase label, and `Replay` button). |
| `IsLooping` | `bool` | `true` | Loops simulated builds after a 1.6 s `Ready` hold, or re-assembles active `Building` runs (`Reduced`/`Off` always play once). |
| `IsPaused` | `bool` | `false` | Freezes the build clock cleanly on the current frame with zero active timers. |
| `Labels` | `BuildingBlocksLabels` | `Default` | Localization strings for `Idle`, `Layout`, `Components`, `Styling`, `Ready`, `Replay`, and `Simulated`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (`Full`, `Reduced`, or `Off`). |
| `Size` | `BuildingBlocksSize` | `Medium` | Preset width (`Small` 280 px, `Medium` 400 px, `Large` 560 px), clamped to container width. |
| `StageWidth` | `float?` | `null` | Explicit stage width in logical pixels overriding `Size` when positive and finite. |
| `Status` | `BuildingBlocksStatus?` | `null` | Lifecycle state (`Idle`, `Building`, `Done`), or `null` for the built-in simulated loop. |
| `ProductImage` | `Bitmap?` | `null` | Product photo shown during styling. The caller owns the bitmap. |
| `Portraits` | `IReadOnlyList<Bitmap>?` | `null` | Up to three caller-owned portraits for the avatar row and header. |
| `Tint` | `Color?` | `null` | Explicit brand/product tint color overriding `Tone`. |
| `Tone` | `BuildingBlocksTone` | `Accent` | Tint source when `Tint` is unset (`Accent`, `Neutral`, or `Monochrome`). |
| `OnPhaseChanged` | `Action<BuildingBlocksPhase>?` | `null` | Raised whenever the visible `Phase` changes. |
| `OnReady` | `Action<BuildingBlocks>?` | `null` | Raised once on mount with the mounted `BuildingBlocks` instance. |
| `OnReplay` | `Action?` | `null` | Raised when the user clicks or activates `Replay`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` | Read-only structural build counter for diagnostics. |
| `DisplayedLabel` | `string` | `""` | Read-only current text rendered in the status line. |
| `EffectiveDurationSeconds` | `double` | `4.8` | Read-only resolved build duration in seconds after clamping. |
| `EffectiveLabels` | `BuildingBlocksLabels` | `Default` | Read-only resolved `BuildingBlocksLabels` table in use. |
| `IsLoopActive` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `IsNarrow` | `bool` | `false` | Read-only flag (`true` when stage width is below 320 px). |
| `Phase` | `BuildingBlocksPhase` | `Idle` | Read-only current build phase (`Idle`, `Layout`, `Components`, `Styling`, `Ready`). |
| `ShowsReplay` | `bool` | `false` | Read-only flag indicating whether the `Replay` button is currently shown. |
| `TargetWidth` | `float` | `400` | Target stage width in logical pixels before container clamping (`280`, `400`, `560`, or `StageWidth`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full staggered spring block flights, chart draw-in, sliding toggle, and running mark light. |
| `Reduced` | `1` | Reduced motion: single-pass build with 240 ms calm crossfades and zero spatial travel. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

### `BuildingBlocksLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `"Waiting"` | Status label for an empty dashed frame before building starts. |
| `Layout` | `string` | `"Laying out"` | Status label while blocks fly into their slots. |
| `Components` | `string` | `"Adding components"` | Status label while placeholders crossfade to neutral UI content. |
| `Styling` | `string` | `"Styling"` | Status label during the semantic tint, photo, and switch pass. |
| `Ready` | `string` | `"Ready"` | Status label once the build settles on `Ready`. |
| `Replay` | `string` | `"Replay"` | Label for the Replay button displayed on `Ready`. |
| `Simulated` | `string` | `"Simulated build, nothing was generated"` | Accessible description explaining that the looping preview is simulated. |

### `BuildingBlocksPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Empty frame displaying dashed slots and `Labels.Idle`. |
| `Layout` | `1` | Blocks fly in on a 0.52 s spring and land as tinted placeholders. |
| `Components` | `2` | Placeholders fill with neutral UI content while bars and chart lines draw in. |
| `Styling` | `3` | Brand tint, product photos, portraits, and sliding toggle appear. |
| `Ready` | `4` | Build complete; check mark and optional `Replay` button appear. |

### `BuildingBlocksSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Preset `280 px` target width (uses compact `12 px` status text). |
| `Medium` | `1` | Preset `400 px` target width (default). |
| `Large` | `2` | Preset `560 px` target width. |

### `BuildingBlocksStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Empty frame waiting for a generation prompt. |
| `Building` | `1` | Actively stepping through `Layout` → `Components` → `Styling` (re-assembling while `IsLooping` is true). |
| `Done` | `2` | Generation finished; fast-forwards any remaining phases cleanly to `Ready`. |

### `BuildingBlocksTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Uses the active theme accent color for placeholders, chart, toggle, and button. |
| `Neutral` | `1` | Uses monochrome foreground ink across the stage. |
| `Monochrome` | `1` | Backward-compatible alias for `Neutral`. |

## Related

- [Agent status](/arc/agent-status): Live status pill for real multi-step agent runs.
- [Agent plan](/arc/agent-plan): Editable step-by-step agent checklist with durations.
- [Skeleton](/arc/skeleton): Static shimmer placeholders mirroring an existing page layout.
- [AiSpark](/arc/ai-spark): Animated AI spark emblem and interactive trigger button.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/BuildingBlocks.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
