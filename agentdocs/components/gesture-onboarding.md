# Gesture onboarding

> Animated pointer/touch gesture cue for first-run walkthroughs.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Cursor`
- Class: `AwA.Arc.Special.GestureOnboarding`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/gesture-onboarding
- Canonical markdown: https://awaui.com/arc/components/gesture-onboarding.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need animated pointer/touch gesture cue for first-run walkthroughs.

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

new GestureOnboarding();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent color overriding ripples, trail, rings, archive tray, heart burst and completion marks. |
| `AutoAdvance` | `bool` | `true` | `set` | `configuration` | Whether completing a step automatically advances to the next slide after 1.3 s (default true). |
| `CoachDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long the animated coach waits before reappearing after user interaction stops (default 2.4 s). |
| `Compact` | `bool?` | `null` | `set` | `configuration` | Optional layout mode override (when null, automatically switches to compact below 600 px). |
| `CurrentIndex` | `int?` | `null` | `set` | `configuration` | Optional controlled active slide index. |
| `IsCompleted` | `bool?` | `null` | `set` | `configuration` | Optional controlled completion state. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Holds the animated coach in its canonical key pose while keeping all interactive gestures active. |
| `Label` | `string` | `"Gesture onboarding"` | `set` | `configuration` | Accessible name for the onboarding carousel. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to MotionLevel). |
| `ShowProgress` | `bool` | `true` | `set` | `configuration` | Whether to show the step list / progress dots and completion ring (default true). |
| `ShowSkip` | `bool` | `true` | `set` | `configuration` | Whether to show the Skip control on incomplete slides (default true). |
| `Speed` | `double` | `1` | `set` | `configuration` | Speed multiplier of the animated coach hint; 0 holds the coach in its canonical key pose (default 1.0). |
| `Steps` | `IReadOnlyList<GestureOnboardingStep>?` | `null` | `set` | `data` | Optional custom slides; defaults to the four curated gesture steps. |
| `OnCompleted` | `Action?` | `null` | `set` | `callback` | Invoked when the entire tour finishes. |
| `OnReady` | `Action<GestureOnboarding>?` | `null` | `set` | `callback` | Invoked once when the component mounts, passing this instance for programmatic control. |
| `OnSelectionChanged` | `Action<int>?` | `null` | `set` | `callback` | Invoked when the active slide index changes. |
| `OnSkipped` | `Action?` | `null` | `set` | `callback` | Invoked when the user skips a step via the Skip button or Escape key. |
| `OnStepCompleted` | `Action<GestureOnboardingStep, int>?` | `null` | `set` | `callback` | Invoked whenever an individual gesture step is completed. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Optional inline CSS style appended to the root container. |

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

### `GestureKind` (enum)

Interactive gesture practiced in a GestureOnboardingStep.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Swipe` | `` | `0` | Swipe an inbox message row horizontally past the threshold to reveal and trigger Archive. |
| `PressAndHold` | `` | `1` | Press and hold a target while a radial ring fills to open a peek preview and quick actions. |
| `DoubleTap` | `` | `2` | Double tap a media card to pop a springy heart burst at the tap point and like the post. |
| `PullToRefresh` | `` | `3` | Pull an activity feed downward with rubber-band resistance to spin the indicator and load a new row. |

### `GestureOnboardingStep` (record)

One interactive onboarding slide for GestureOnboarding.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Gesture` | `GestureKind` | `` | Structured data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `Hint` | `string` | `` | Text data supplied by the consuming application. |
| `CompletedLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Accessible name for the onboarding carousel. |
| `IsEnabled` | `bool` | `` | Whether this step can be selected and practiced (default ). |
| `IsVisible` | `bool` | `` | Whether this step is shown in the carousel (default ). |

## Implementation notes

An interactive gesture-teaching onboarding carousel matching official Arc `GestureOnboarding` 1:1. Each slide pairs a live 10:9 mini-interface (inbox swipe, photo album press-and-hold peek, media post double-tap heart burst, and activity pull-to-refresh) with a translucent animated hand coach, floating done pill, smooth progress ring, labelled step list (wide) / expanding dot strip (compact), and full keyboard &amp; reduced-motion support.

## Accessibility and interaction

- Each slide pairs a live 10:9 mini-interface (inbox swipe, photo album press-and-hold peek, media post double-tap heart burst, and activity pull-to-refresh) with a translucent animated hand coach, floating done pill, smooth progress ring, labelled step list (wide) / expanding dot strip (compact), and full keyboard &amp; reduced-motion support.

## Motion

- Animated pointer/touch gesture cue for first-run walkthroughs.
- Each slide pairs a live 10:9 mini-interface (inbox swipe, photo album press-and-hold peek, media post double-tap heart burst, and activity pull-to-refresh) with a translucent animated hand coach, floating done pill, smooth progress ring, labelled step list (wide) / expanding dot strip (compact), and full keyboard &amp; reduced-motion support.

## Responsive and platform behavior

- Animated pointer/touch gesture cue for first-run walkthroughs.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### GestureOnboarding

Animated pointer/touch gesture cue for first-run walkthroughs.

````csharp
using AwA.Arc.Special;

new GestureOnboarding();
````

## Related

- [Cursor trail draw](https://awaui.com/arc/components/cursor-trail-draw.md): Freehand fading ink & laser trail canvas following pointer gestures.
- [Dot grid](https://awaui.com/arc/components/dot-grid.md): Spring-animated dot matrix with radial lens glow and click shockwave ripples.
- [Gravity well](https://awaui.com/arc/components/gravity-well.md): Orbital particle canvas with gravitational lensing pull and click shockwaves.
- [Image trail](https://awaui.com/arc/components/image-trail.md): Kinetic stack of preview frames trailing behind cursor movement.
- [Ink fluid](https://awaui.com/arc/components/ink-fluid.md): Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.

## Source and validation

- `src/AwA.Arc.Special.Motion/Cursor/GestureOnboarding.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
