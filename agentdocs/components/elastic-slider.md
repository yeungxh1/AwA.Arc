# Elastic slider

> Signature Arc slider with rubber-band overscroll past ends and snappy spring return.

## Identity

- Kind: `component`
- Section / category: `Components` / `Sliders`
- Class: `AwA.Arc.ElasticSlider`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/elastic-slider
- Canonical markdown: https://awaui.com/arc/components/elastic-slider.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/elastic-slider (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need signature Arc slider with rubber-band overscroll past ends and snappy spring return.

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
new ElasticSlider
{
    Label = "Volume",
    DefaultValue = 40,
    StartIcon = ArcIcons.Minus,
    EndIcon = ArcIcons.Volume2,
    ValueFormatter = v => $"{v:0}%",
    Class = "max-w-[360px]",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | `set` | `configuration` | Initial uncontrolled numeric value. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction, removes from tab order, and renders at 50% opacity. |
| `EndIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Alias for TrailingIcon matching official Arc's `EndIcon` property. |
| `IsBubbleVisible` | `bool` | `true` | `set` | `configuration` | Shows the floating velocity-swaying value tag above the thumb while dragging or keying. |
| `IsEnabled` | `bool` | `true` | `set` | `configuration` | Inverse alias for Disabled matching official Arc's `IsEnabled`. |
| `IsValueVisible` | `bool` | `true` | `set` | `configuration` | Shows the right-aligned readout beside the label; fades out while the floating tag rides the thumb. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label above the track; also serves as the slider's accessible name. |
| `LargeChange` | `double?` | `null` | `set` | `configuration` | Step for Shift+Arrow and PageUp/PageDown (defaults to a tenth of the range on the step grid). |
| `LargeStep` | `double?` | `null` | `set` | `configuration` | Alias for LargeChange. |
| `LeadingIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Icon before the track; pushed outward when stretched past minimum. |
| `Max` | `double` | `100` | `set` | `configuration` | Maximum bound (default 100). |
| `Maximum` | `double` | `100` | `set` | `configuration` | Alias for Max matching official Arc's `Maximum` property. |
| `Min` | `double` | `0` | `set` | `configuration` | Minimum bound (default 0). |
| `Minimum` | `double` | `0` | `set` | `configuration` | Alias for Min matching official Arc's `Minimum` property. |
| `SmallChange` | `double` | `1` | `set` | `configuration` | Alias for Step matching official Arc's `SmallChange` property. |
| `StartIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Alias for LeadingIcon matching official Arc's `StartIcon` property. |
| `Step` | `double` | `1` | `set` | `configuration` | Step the value snaps to (default 1). |
| `ThumbDiameter` | `double` | `24` | `set` | `configuration` | Diameter of the thumb disc in device-independent pixels (swells to 1.28x while dragged). |
| `TrackThickness` | `double` | `8` | `set` | `configuration` | Thickness of the track pill in device-independent pixels (thickens +45% on press, thins -32% at max stretch). |
| `TrailingIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Icon after the track; pushed outward when stretched past maximum. |
| `Value` | `double?` | `null` | `set` | `configuration` | Controlled numeric value (omit for uncontrolled mode). |
| `Marks` | `IReadOnlyList<SliderMark>?` | `null` | `set` | `data` | Magnetic detents (7 px reach) with tick pop; labeled marks render clickable labels below the track. |
| `ValueChanged` | `Action<double>?` | `null` | `set` | `callback` | Fires on every step during dragging, keyboard stepping, or mark clicks. |
| `ValueCommitted` | `Action<double>?` | `null` | `set` | `callback` | Fires once on release, on a key press that changes the value, or on a clicked mark label. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats the readout, floating value tag, and spoken accessibility text. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SliderMark` (class)

A mark on an ElasticSlider track. A mark without a label draws a detent tick; a mark with a Label also prints it under the track, and clicking the label moves the thumb there. On an elastic slider, marks act as magnetic detents the dragged thumb clicks into within 7 px.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `` | Where the mark sits, in the slider's value units. |
| `Label` | `string?` | `` | Text printed under the track; when null or empty, the mark renders as a bare tick. |

## Implementation notes

Arc's signature elastic slider: a single-value slider made of something that gives. The thumb swells to 1.28x under the finger, the track thickens on press (+45%) and stretches like rubber up to 26 px past either end while thinning vertically to conserve volume (-32%), snapping back with release velocity on a lively spring (0.5 s, bounce 0.42). End icons push outward with the stretch, a floating value tag hangs off the thumb on a soft follower spring and sways up to 11 degrees with speed, and optional Marks act as magnetic detents within 7 px with a 1 -> 2.1 -> 1 tick pop and clickable labels under the track. Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

Use ElasticSlider for a single setting people adjust by feel where physical limit feedback helps (volume, brightness, exposure, opacity). Use Slider for quiet forms, ranges with two thumbs, or repeated rows in a list, and NumberField when exact numeric entry is required.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Signature Arc slider with rubber-band overscroll past ends and snappy spring return.
- The thumb swells to 1.28x under the finger, the track thickens on press (+45%) and stretches like rubber up to 26 px past either end while thinning vertically to conserve volume (-32%), snapping back with release velocity on a lively spring (0.5 s, bounce 0.42).
- End icons push outward with the stretch, a floating value tag hangs off the thumb on a soft follower spring and sways up to 11 degrees with speed, and optional Marks act as magnetic detents within 7 px with a 1 -> 2.1 -> 1 tick pop and clickable labels under the track.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Rendered via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Rubber band

Drag past either end to feel the track stretch up to 26 px and thin to conserve volume while the end icon pushes outward, then release to snap back on a lively spring (0.5 s, bounce 0.42). A value tag rides the thumb and sways up to 11 degrees with speed.

````csharp
new ElasticSlider
{
    Label = "Volume",
    DefaultValue = 40,
    StartIcon = ArcIcons.Minus,
    EndIcon = ArcIcons.Volume2,
    ValueFormatter = v => $"{v:0}%",
    Class = "max-w-[360px]",
};
````

### Detents

Marks act as magnetic detents within 7 px while dragging: the thumb clicks onto each mark and its tick pops (1 -> 2.1 -> 1). Labeled marks print under the track and can be clicked directly.

````csharp
new ElasticSlider
{
    Label = "Brightness",
    DefaultValue = 50,
    StartIcon = ArcIcons.Moon,
    EndIcon = ArcIcons.Sparkles,
    Marks =
    [
        new SliderMark(0, "Off"),
        new SliderMark(25, "25"),
        new SliderMark(50, "50"),
        new SliderMark(75, "75"),
        new SliderMark(100, "Max"),
    ],
    Class = "max-w-[360px]",
};
````

### Steps and format

SmallChange sets the snapping step, ValueFormatter formats the readout, floating tag, and spoken value, and unlabeled marks create silent detent ticks without adding a label row.

````csharp
new ElasticSlider
{
    Label = "Zoom",
    Minimum = 0.5,
    Maximum = 3,
    SmallChange = 0.1,
    DefaultValue = 1,
    StartIcon = ArcIcons.ZoomOut,
    EndIcon = ArcIcons.ZoomIn,
    ValueFormatter = v => $"{v:0.0}×",
    Marks = [new SliderMark(1), new SliderMark(2)],
    Class = "max-w-[360px]",
};
````

### Photo editor adjustments

A multi-slider inspector combining labeled neutral detents, an unlabeled zero detent for contrast, and a clean unmarked layer opacity track.

````csharp
new ElasticSlider
{
    Label = "Exposure",
    Minimum = -100,
    Maximum = 100,
    DefaultValue = 25,
    StartIcon = ArcIcons.Moon,
    EndIcon = ArcIcons.Sun,
    Marks = [new(-100, "-100"), new(0, "0"), new(100, "100")],
};
````

### Disabled

Disabled renders the slider at 50% opacity, shows a not-allowed cursor, removes it from the tab order, and ignores pointer and keyboard input.

````csharp
new ElasticSlider
{
    Label = "Contrast",
    DefaultValue = 30,
    Disabled = true,
    Class = "max-w-[360px]",
};
````

## Related

- [Slider](https://awaui.com/arc/components/slider.md): Range slider with pointer drag capture, keyboard arrows and Arc thumb shadow.
- [Lens range](https://awaui.com/arc/components/lens-range.md): Dual-thumb dock-magnified tick range slider with fusing bubbles and presets.
- [Range histogram slider](https://awaui.com/arc/components/range-histogram-slider.md): Binned distribution histogram integrated directly above a dual-thumb range slider.
- [Ruler slider](https://awaui.com/arc/components/ruler-slider.md): Precision horizontal ruler-tape slider scrubbing beneath a fixed center needle.

## Source and validation

- `src/AwA.Arc.Primitives/Sliders/ElasticSlider.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
