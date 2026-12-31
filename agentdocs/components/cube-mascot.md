# Cube mascot

> Geometric isometric cube companion with mood states.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.CubeMascot`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Mascots`
- Gallery: https://awaui.com/arc/ai/cube-mascot
- Canonical markdown: https://awaui.com/arc/components/cube-mascot.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need geometric isometric cube companion with mood states.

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
new CubeMascot { Size = 160, AssistantName = "Atlas" };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | `set` | `configuration` | Overrides the entire accessible label; null builds it from AssistantName and EffectiveStatus. |
| `Announce` | `bool` | `false` | `set` | `configuration` | Sets aria-live="polite" so status transitions announce to assistive tech. |
| `AssistantName` | `string` | `"Assistant"` | `set` | `configuration` | The assistant's name, used in the accessible label ("Assistant, thinking"). |
| `BodyColor` | `Color?` | `Theme Accent` | `set` | `configuration` | Base cube color; top and shaded side anchors mix automatically in OKLab. |
| `EnablePointerInteraction` | `bool` | `true` | `set` | `configuration` | Enables smooth pointer gaze/tilt tracking and tap dip impulse. |
| `FaceColor` | `Color?` | `Theme AccentForeground` | `set` | `configuration` | Color of eyes, worried brows, and mouth. |
| `FrontColor` | `Color?` | `null` | `set` | `configuration` | Overrides the front face's shading anchor; null uses BodyColor (shaded slightly in dark mode). |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes the current frame and stops the UIClock loop. |
| `Labels` | `CubeMascotLabels` | `English defaults` | `set` | `configuration` | Localizable status words and LabelFormat ("{0}, {1}"). |
| `LineColor` | `Color?` | `null` | `set` | `configuration` | Overrides the color of printed writing lines; null uses the theme's `TextMuted`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | `set` | `configuration` | Optional per-instance motion override (Full, Reduced, Off). |
| `ShadowColor` | `Color?` | `null` | `set` | `configuration` | Overrides the contact shadow color; null uses the theme's calibrated shadow tone. |
| `ShowsGround` | `bool` | `true` | `set` | `configuration` | Shows the contact shadow and writing lines (56px and up). |
| `SideColor` | `Color?` | `null` | `set` | `configuration` | Overrides the shaded side's anchor; null mixes BodyColor toward black. |
| `Size` | `float` | `96` | `set` | `configuration` | Square width and height in px (24–160+). Below 56px switches to compact mode. |
| `SparkleColor` | `Color?` | `null` | `set` | `configuration` | Overrides the done sparkle color; null uses the theme's `Accent`. |
| `Status` | `CubeMascotStatus?` | `null (self-play)` | `set` | `configuration` | Assistant state (Idle, Thinking, Writing, Done, Error). Null loops through all states. |
| `TopColor` | `Color?` | `null` | `set` | `configuration` | Overrides the top face's shading anchor; null mixes BodyColor toward white. |
| `OnReady` | `Action<CubeMascot>?` | `null` | `set` | `callback` | Callback invoked once mounted so demos and tests can inspect or drive the mascot imperatively. |
| `OnStatusChanged` | `Action<CubeMascotStatus>?` | `null` | `set` | `callback` | Callback invoked when the self-playing loop (when Status is null) advances to the next status. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS style declarations merged onto the root container. |
| `EffectiveStatus` | `CubeMascotStatus` | `not extracted` | `get` | `read-only` | Read-only effective status state exposed by the component. |
| `SpokenName` | `string` | `not extracted` | `get` | `read-only` | Read-only spoken name state exposed by the component. |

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

### `CubeMascotLabels` (class)

Every word a CubeMascot speaks, in English by default: the status words and the pattern that joins them with the assistant's name into the accessible label ("Assistant, thinking"). Replace the instance (or set its properties) to translate or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `` | The status word while idle. |
| `Thinking` | `string` | `` | The status word while thinking. |
| `Writing` | `string` | `` | The status word while writing. |
| `Done` | `string` | `` | The status word once done. |
| `Error` | `string` | `` | The status word after an error. |
| `LabelFormat` | `string` | `` | The accessible label pattern: {0} is the assistant's name, {1} the status word. |

### `CubeMascotStatus` (enum)

What the assistant behind a CubeMascot is doing; each status has its own pose, face and motion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Ready: the cube tilts, sways and floats on slow sines, glances around and blinks now and then. |
| `Thinking` | `` | `1` | Thinking (waiting for the first token): eyes up, the cube turns a quarter turn in eased steps. |
| `Writing` | `` | `2` | Writing (streaming): the face tips down and lines print onto the ground in front of it. |
| `Done` | `` | `3` | Done: the cube dips once and settles with a happy squint and a sparkle. |
| `Error` | `` | `4` | Failed: the cube shakes once and shows worried brows and a frown. |

## Implementation notes

An isometric cube character that shows what an assistant is doing (Arc cube mascot), drawn from real 3D math: a rounded silhouette, three faces shaded by how they face the upper-left light in OKLab space, subtle top-ridge specular bevels, and an expressive face painted on the front side through its projected affine plane. Idle tilts, floats, glances and blinks; thinking turns the cube a quarter turn in eased steps while the face fades onto the arriving side; writing tips the face down while lines print onto the ground in front of it; done dips once and settles with a happy squint and a twinkling sparkle; error shakes once and stops the loop once settled. Status changes blend smoothly from the pose on screen over 420ms (240ms into error). Leave Status unset and the cube plays through every state on a loop. Rendered via a retained DrawingSurface driven by UIClock and InvalidatePaint with strictly zero per-frame DOM rebuilds.

Use Size = 24–40 for compact inline presence beside assistant replies, and Size = 88–128 with ShowsGround = true for dedicated empty or thinking states. Enable Announce on at most one status-carrying mascot per view.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Idle tilts, floats, glances and blinks; thinking turns the cube a quarter turn in eased steps while the face fades onto the arriving side; writing tips the face down while lines print onto the ground in front of it; done dips once and settles with a happy squint and a twinkling sparkle; error shakes once and stops the loop once settled.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Rendered via a retained DrawingSurface driven by UIClock and InvalidatePaint with strictly zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive states & 420ms pose blending

Switch between Idle, Thinking, Writing, Done, Error, and Self-play to see continuous 420ms cubic-eased pose blends, quarter-turn thinking with arriving faces, writing ground lines, done dip + sparkle, and damped error shake. Hover to guide its gaze or click for a playful tap impulse.

````csharp
new CubeMascot { Size = 160, AssistantName = "Atlas" };
````

### All five assistant states

Every state is computed from real orthographic 3D rotation, convex-hull silhouette clipping, OKLab three-anchor shading (Top, Front, Side), and a face projected through the active side's affine frame.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new CubeMascot { Status = CubeMascotStatus.Idle },
        new CubeMascot { Status = CubeMascotStatus.Thinking },
        new CubeMascot { Status = CubeMascotStatus.Writing },
        new CubeMascot { Status = CubeMascotStatus.Done },
        new CubeMascot { Status = CubeMascotStatus.Error },
    ],
};
````

### Size scale & compact drawing (< 56px)

From 24px inline beside a chat message up to 144px empty states. Below 56px the compact drawing takes over automatically: a larger cube in the frame, bolder eyes, and no mouth, shadow, or printed lines.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        // Inline compact mascot (< 56px)
        new CubeMascot { Size = 24f, Status = CubeMascotStatus.Thinking },

        // Standard 96px mascot with ground shadow and writing lines
        new CubeMascot { Size = 96f, Status = CubeMascotStatus.Writing },
    ],
};
````

### OKLab custom palettes & reduced motion

Set BodyColor alone and top/side shading anchors derive automatically in OKLab space. Under Reduced or Off motion every state renders its crisp still pose with zero animation loop.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new CubeMascot
        {
            Status = CubeMascotStatus.Done,
            BodyColor = Color.FromRgba(0x10, 0xB9, 0x81, 0xFF),
            FaceColor = Color.White,
            SparkleColor = Color.FromRgba(0x10, 0xB9, 0x81, 0xFF),
        },

        // Reduced motion: still pose with 3 resting writing lines, zero clock loop
        new CubeMascot
        {
            Status = CubeMascotStatus.Writing,
            MotionLevelOverride = ArcMotionLevel.Reduced,
        },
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

- `src/AwA.Arc.Special.Ai.Mascots/Ai/CubeMascot.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
