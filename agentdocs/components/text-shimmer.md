# Text shimmer

> Subtle animated shimmer treatment for AI status and loading headlines.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text effects`
- Class: `AwA.Arc.TextShimmer`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/text-shimmer
- Canonical markdown: https://awaui.com/arc/components/text-shimmer.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/text-shimmer (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need subtle animated shimmer treatment for AI status and loading headlines.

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
new TextShimmer
{
    Text = "Reading 14 files...",
    IsActive = true,
    SweepDurationMs = 1800,
    BandAngleDeg = 15,
    Class = "text-lg font-semibold tracking-tight",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<TextShimmer Text="Reading 14 files..."
             SweepDurationMs="1800"
             BandAngleDeg="15"
             Class="text-lg font-semibold tracking-tight" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BandAngleDeg` | `double` | `15` | `set` | `configuration` | Tilt angle of the linear-gradient light band in degrees (0° = strictly vertical). |
| `BandSpreadEm` | `double` | `2.2` | `set` | `configuration` | Half-width of the 7-stop bell highlight band in em. |
| `BaseColor` | `Color?` | `null` | `set` | `configuration` | Optional explicit resting base color overriding the OKLab BaseMix calculation. |
| `BaseMix` | `double` | `0.12` | `set` | `configuration` | OKLab mix ratio of foreground color into TextMuted for the resting base. |
| `HighlightColor` | `Color?` | `null` | `set` | `configuration` | Optional explicit peak highlight color overriding inherited foreground. |
| `HighlightIntensity` | `double` | `1.0` | `set` | `configuration` | Peak highlight intensity multiplier in [0, 1]. |
| `IsActive` | `bool` | `true` | `set` | `configuration` | Sweeps continuously while active; turning false glides any in-flight band off and settles to solid text. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Pauses the sweep in place without resetting Sweep and stops UIClock immediately. |
| `SweepDuration` | `TimeSpan?` | `null` | `set` | `configuration` | Optional TimeSpan sweep duration overriding SweepDurationMs (1:1 TKCode.Arc). |
| `SweepDurationMs` | `int` | `1800` | `set` | `configuration` | Duration of one left-to-right light pass in milliseconds (followed by a 32% rest pause). |
| `Text` | `string` | `""` | `set` | `configuration` | Status text to display; changing while mounted plays a blur-rise swap with Morph width spring. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays strictly constant across animation frames). |
| `EffectiveSweepDurationSeconds` | `double` | `not extracted` | `get` | `read-only` | Read-only effective sweep duration seconds state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsSweeping` | `bool` | `not extracted` | `get` | `read-only` | Read-only is sweeping state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |
| `Settle` | `double` | `not extracted` | `get` | `read-only` | Read-only settle state exposed by the component. |
| `Sweep` | `double` | `not extracted` | `get` | `read-only` | Read-only sweep state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

P21 calm angled light band sweeping continuously across a short status line, ported 1:1 from official `TKCode.Arc/TextEffects/TextShimmer`. A 7-stop bell-shaped linear-gradient highlight band (BandSpreadEm = 2.2em, BandAngleDeg = 15°) glides across an OKLab-mixed muted base (BaseMix = 12%), pauses briefly between passes (32% of sweep duration), glides off smoothly when IsActive turns false, pauses/resumes in place via IsPaused / Pause / Play, and transitions text updates with a blur-rise swap and Morph width spring. Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted. The endless sweep ticks on the shared ArcCoalescedClock together with spinners and streamed text, so a status line does not hold the window at the display's refresh rate; swaps, glide-off and settle run on every frame. A shimmer hidden under `display:none` (a kept-alive tab) does not tick at all and resumes when it is painted again.

Keep shimmer copy to one short active status line ('Reading 14 files...', 'Drafting a plan...'). Set IsActive = false as soon as work finishes so any band in flight glides smoothly off and the clock stops.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Subtle animated shimmer treatment for AI status and loading headlines.
- A 7-stop bell-shaped linear-gradient highlight band (BandSpreadEm = 2.2em, BandAngleDeg = 15°) glides across an OKLab-mixed muted base (BaseMix = 12%), pauses briefly between passes (32% of sweep duration), glides off smoothly when IsActive turns false, pauses/resumes in place via IsPaused / Pause / Play, and transitions text updates with a blur-rise swap and Morph width spring.
- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted.
- The endless sweep ticks on the shared ArcCoalescedClock together with spinners and streamed text, so a status line does not hold the window at the display's refresh rate; swaps, glide-off and settle run on every frame.

## Responsive and platform behavior

- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted.

## Performance

- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames trigger zero DOM rebuilds (BuildCount strictly constant across frames) and stop the UIClock immediately when paused, settled, under Reduced/Off motion, or unmounted.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive shimmer & agent status

A 7-stop bell-shaped linear-gradient highlight band sweeps across an OKLab-mixed muted base on a retained DrawingSurface with zero per-frame DOM rebuilds. Changing the label plays a blur-rise swap with an ArcSpring.Morph width transition.

````csharp
new TextShimmer
{
    Text = "Reading 14 files...",
    IsActive = true,
    SweepDurationMs = 1800,
    BandAngleDeg = 15,
    Class = "text-lg font-semibold tracking-tight",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<TextShimmer Text="Reading 14 files..."
             SweepDurationMs="1800"
             BandAngleDeg="15"
             Class="text-lg font-semibold tracking-tight" />
````

### Band angle, spread & cadence

Compare official TKCode.Arc vertical sweep (0°), refined angled sheen (15°), wide diffused highlight (3.4em), and brisk cadence (1100ms).

````csharp
new TextShimmer { Text = "Generating structured summary...", BandAngleDeg = 15, BandSpreadEm = 2.2 };
new TextShimmer { Text = "Evaluating spring trajectories...", BandAngleDeg = 0 };
new TextShimmer { Text = "Compiling cross-platform shaders...", BandAngleDeg = 25, BandSpreadEm = 3.4, SweepDurationMs = 2400 };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-3">
    <TextShimmer Text="Generating structured summary..." BandAngleDeg="15" BandSpreadEm="2.2" />
    <TextShimmer Text="Evaluating spring trajectories..." BandAngleDeg="0" />
    <TextShimmer Text="Compiling cross-platform shaders..." BandAngleDeg="25" BandSpreadEm="3.4" SweepDurationMs="2400" />
</div>
````

### Typography & contrast scale

OKLab 12% foreground-to-muted base mixing maintains calm legibility and crisp highlight contrast across Light and Dark themes at every size.

````csharp
new TextShimmer { Text = "Indexing workspace symbols...", Class = "text-xs font-medium" };
new TextShimmer { Text = "Synthesizing OKLCH palette...", Class = "text-base font-medium" };
new TextShimmer { Text = "Building release bundle...", Class = "text-2xl font-semibold tracking-tight" };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col items-start gap-3">
    <TextShimmer Text="Indexing workspace symbols..." Class="text-xs font-medium" />
    <TextShimmer Text="Synthesizing OKLCH palette..." Class="text-base font-medium" />
    <TextShimmer Text="Building release bundle..." Class="text-2xl font-semibold tracking-tight" />
</div>
````

## Related

- [Text reveal](https://awaui.com/arc/components/text-reveal.md): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](https://awaui.com/arc/components/text-morph.md): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](https://awaui.com/arc/components/in-view-title.md): Staggered word-by-word kinetic display title reveal.
- [Slot text](https://awaui.com/arc/components/slot-text.md): Odometer / slot-machine rolling glyph text readout.
- [Wave text](https://awaui.com/arc/components/wave-text.md): Interactive sine-wave kinetic typography with hover boost.

## Source and validation

- `src/AwA.Arc.Primitives/TextEffects/TextShimmer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
