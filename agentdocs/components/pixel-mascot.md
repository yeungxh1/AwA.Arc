# Pixel mascot

> Retro pixel-art AI sprite mascot with idle animation.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.PixelMascot`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Mascots`
- Gallery: https://awaui.com/arc/ai/pixel-mascot
- Canonical markdown: https://awaui.com/arc/components/pixel-mascot.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need retro pixel-art AI sprite mascot with idle animation.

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
new PixelMascot { Scale = 6, HeadOnly = true, AssistantName = "Atlas", ShowStatusLabel = false };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent override for the antenna light, chest light/bar, sparkles, and OKLCH-lifted eye glow (defaults to theme Accent). |
| `Announce` | `bool?` | `null` | `set` | `configuration` | Controls aria-live polite announcements (null = polite when Status is set, off for built-in loop). |
| `AssistantName` | `string` | `"Assistant"` | `set` | `configuration` | Assistant name interpolated into PixelMascotLabels for aria-label announcements. |
| `DangerColor` | `Color?` | `null` | `set` | `configuration` | Optional danger ink override for crossed error eyes, screen tint, and error antenna (defaults to theme danger). |
| `HeadOnly` | `bool` | `false` | `set` | `configuration` | Use a floating head with a sliding keyboard instead of the full body sprite. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes animation on the exact current frame without resetting pose or tick count. |
| `Label` | `string?` | `null` | `set` | `configuration` | Overrides the generated accessible label when non-null. |
| `Labels` | `PixelMascotLabels` | `Default` | `set` | `configuration` | Templates for each status's accessible description ({0} = AssistantName). |
| `Loop` | `PixelMascotLoop?` | `null` | `set` | `configuration` | Optional shared boundary-clock loop to keep multiple uncontrolled mascots strictly synchronized. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional Full / Reduced / Off motion override. |
| `OutlineColor` | `Color?` | `null` | `set` | `configuration` | Optional outline ink override (defaults to theme-derived neutral). |
| `Scale` | `int` | `4` | `set` | `configuration` | Logical pixel size of each sprite pixel, clamped to 1..8 (24px to 192px) and snapped to whole device pixels. |
| `ScreenColor` | `Color?` | `null` | `set` | `configuration` | Optional face screen ink override (defaults to dark theme-derived screen color). |
| `ShadeColor` | `Color?` | `null` | `set` | `configuration` | Optional shaded underside ink override (defaults to theme-derived neutral). |
| `ShadowColor` | `Color?` | `null` | `set` | `configuration` | Optional floor shadow ink override (defaults to theme border color). |
| `ShellColor` | `Color?` | `null` | `set` | `configuration` | Optional shell ink override (defaults to theme-derived neutral). |
| `ShowStatusLabel` | `bool` | `true` | `set` | `configuration` | Displays a zero-allocation retained status pill beneath the sprite. |
| `Status` | `PixelMascotStatus?` | `null` | `set` | `configuration` | Explicit assistant status (Idle, Thinking, Writing/Typing, Done, Error). Leave null to play the built-in 7-step loop or follow Loop. |
| `OnReady` | `Action<PixelMascot>?` | `null` | `set` | `callback` | Callback raised once mounted so demos and tests can inspect or drive the mascot imperatively. |
| `OnShownStatusChanged` | `Action<PixelMascotStatusChangedEventArgs>?` | `null` | `set` | `callback` | Invoked when ShownStatus changes with both old and new status. |
| `OnStatusChanged` | `Action<PixelMascotStatus>?` | `null` | `set` | `callback` | Invoked when the displayed status changes (backward-compatible callback). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS style declarations merged onto the root container. |
| `AccessibleLabel` | `string` | `not extracted` | `get` | `read-only` | Read-only accessible label state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build has executed (verifies 0 per-frame DOM rebuilds). |
| `CurrentPose` | `PixelMascotPose` | `not extracted` | `get` | `read-only` | Read-only current pose state exposed by the component. |
| `EdgesX` | `ReadOnlySpan<double>` | `not extracted` | `get` | `read-only` | Read-only edges x state exposed by the component. |
| `EdgesY` | `ReadOnlySpan<double>` | `not extracted` | `get` | `read-only` | Read-only edges y state exposed by the component. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `not extracted` | `get` | `read-only` | Read-only effective motion level state exposed by the component. |
| `IsHovered` | `bool` | `not extracted` | `get` | `read-only` | Read-only is hovered state exposed by the component. |
| `IsLivePolite` | `bool` | `not extracted` | `get` | `read-only` | Read-only is live polite state exposed by the component. |
| `IsTimerActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is timer active state exposed by the component. |
| `ShownStatus` | `PixelMascotStatus` | `Idle` | `get` | `read-only` | Read-only currently displayed status (explicit Status, shared Loop, or built-in loop step). |
| `TickCount` | `int` | `not extracted` | `get` | `read-only` | Read-only tick count state exposed by the component. |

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

### `PixelMascotLabels` (class)

Every word PixelMascot says, in English by default: the accessible label for each status, where `{0}` is the assistant's name. Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `` | The label while idle ("Assistant is idle"). |
| `Thinking` | `string` | `` | The label while thinking ("Assistant is thinking"). |
| `Writing` | `string` | `` | The label while writing ("Assistant is writing"). |
| `Done` | `string` | `` | The label once done ("Assistant is done"). |
| `Error` | `string` | `` | The label after a failure ("Assistant ran into an error"). |

### `PixelMascotLoop` (class)

The built-in status loop of PixelMascot (idle, thinking, writing, done, idle, thinking, error) as a shared clock. A mascot without a Status plays this loop on its own; pass one shared PixelMascotLoop to several mascots' Loop property to keep them in step. It switches only at step boundaries (one timer tick every few seconds), never per frame. Incorporates the official `TKCode.Arc` (`c5af74c8`) lazy-start and weak-reference timer cleanup fix: no timer is started until observed, a collected loop never keeps a timer alive, and Stop / Dispose immediately cancels pending timers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `PixelMascotStatus` | `` | The status the loop is on. Reading starts the timer when a clock is attached and IsEnabled is true. |
| `IsEnabled` | `bool` | `` | Whether the loop moves on. False holds the current status and cancels any pending timer. |
| `StepIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsTimerActive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `PixelMascotPose` (struct)

One frame of the sprite as whole-pixel part states. Every part moves one step per 40ms tick toward the target of the current status (the vertical offset up to two), so a status change never cuts and a change mid-animation reverses from wherever the parts are.

### `PixelMascotStatus` (enum)

What the assistant behind a PixelMascot is doing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Waiting: the robot bobs, blinks and glances now and then. |
| `Thinking` | `` | `1` | Working on an answer: a thought bubble cycles three dots while the eyes look up at it. |
| `Writing` | `` | `2` | Writing the answer: a keyboard steps in, the hands type and a bar on the chest fills stroke by stroke. |
| `Typing` | `` | `2` | Backward-compatible alias for Writing. |
| `Done` | `` | `3` | Finished: the robot jumps with its arms up, happy eyes and a sparkle. |
| `Error` | `` | `4` | Something failed: crossed eyes on a tinted screen and one shake. |

### `PixelMascotStatusChangedEventArgs` (class)

Arguments raised when ShownStatus or Status changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldStatus` | `PixelMascotStatus` | `` | The status the mascot showed before. |
| `NewStatus` | `PixelMascotStatus` | `` | The status the mascot shows now. |

## Implementation notes

A pixel-art robot on a 24 × 24 grid that shows what an assistant is doing (1:1 port of official `TKCode.Arc.PixelMascot`). It idles, thinks, writes, celebrates and errors in frame-stepped sprite animations on a fixed 40ms clock, and status changes morph from the current pose one pixel at a time. Every sprite pixel is Scale device-independent pixels, snapped to whole device pixels, rendered via a reusable 24 × 24 Bitmap with nearest-neighbor sampling on a retained DrawingSurface for zero per-frame DOM rebuilds and zero per-frame paint allocations.

Use PixelMascot as an expressive, ultra-lightweight AI presence indicator beside chat headers, agent status cards, or empty states. Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Retro pixel-art AI sprite mascot with idle animation.
- It idles, thinks, writes, celebrates and errors in frame-stepped sprite animations on a fixed 40ms clock, and status changes morph from the current pose one pixel at a time.
- Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Every sprite pixel is Scale device-independent pixels, snapped to whole device pixels, rendered via a reusable 24 × 24 Bitmap with nearest-neighbor sampling on a retained DrawingSurface for zero per-frame DOM rebuilds and zero per-frame paint allocations.
- Because it renders a single 24×24 nearest-neighbor bitmap on a retained DrawingSurface with zero per-frame DOM rebuilds, dozens of mascots can animate smoothly side by side.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Pixel Mascot

Frame-stepped 24×24 pixel robot on a fixed 40ms clock. Switch states mid-animation to watch eyes close before morphing shapes, the thought bubble expand before its dots light, and the keyboard slide cleanly in or reverse mid-stroke. Hover while idle to guide its gaze, or click to cycle states.

````csharp
new PixelMascot { Scale = 6, HeadOnly = true, AssistantName = "Atlas", ShowStatusLabel = false };
````

### All Five States & Accent Palettes

Every status has a distinct resting silhouette and frame-stepped animation: Idle (2s bob, 8s blink & glance), Thinking (1.12s thought-bubble dots), Writing (1.6s 8-stroke chest bar + alternating hands), Done (jump curve + corner sparkles), and Error (crossed danger eyes + screen tint + shake).

````csharp
new Div
{
    Class = "flex flex-wrap items-end justify-center gap-6",
    Children =
    [
        new PixelMascot { Status = PixelMascotStatus.Idle },
        new PixelMascot { Status = PixelMascotStatus.Thinking },
        new PixelMascot { Status = PixelMascotStatus.Writing },
        new PixelMascot { Status = PixelMascotStatus.Done },
        new PixelMascot { Status = PixelMascotStatus.Error },
    ],
};
````

### Crisp Integer Scales & Shared Loop

Each sprite pixel snaps to whole device pixels from Scale 1 (24px) to Scale 8 (192px). Pass a single PixelMascotLoop to keep multiple mascots synchronized on one boundary timer with zero per-frame loop overhead.

````csharp
Node BuildExample()
{
    var sharedLoop = new PixelMascotLoop();

    return new Div
    {
        Class = "flex flex-wrap items-end justify-center gap-6",
        Children =
        [
            new PixelMascot { Loop = sharedLoop, Scale = 1, ShowStatusLabel = false },
            new PixelMascot { Loop = sharedLoop, Scale = 2, ShowStatusLabel = false },
            new PixelMascot { Loop = sharedLoop, Scale = 4 },
            new PixelMascot { Loop = sharedLoop, Scale = 6, ShowStatusLabel = false },
        ],
    };
}
````

### Motion Compliance & Localization

Full motion plays the 40ms step machine; Reduced motion holds clear resting poses while uncontrolled loops still step at state boundaries; Off motion stops all timers completely. Replace PixelMascotLabels for localized accessible names.

````csharp
new PixelMascot
{
    Status = PixelMascotStatus.Thinking,
    MotionLevelOverride = ArcMotionLevel.Reduced,
    AssistantName = "Atlas",
    Labels = new PixelMascotLabels
    {
        Thinking = "{0} is analyzing your request",
    },
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Mascots/Ai/PixelMascot.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
