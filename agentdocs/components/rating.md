# Rating

> Interactive star rating control with hover preview and keyboard arrow stepping.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.Rating`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/rating
- Canonical markdown: https://awaui.com/arc/components/rating.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/rating (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need interactive star rating control with hover preview and keyboard arrow stepping.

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
new Rating
{
    Value = score.Value,
    ValueChanged = v => score.Value = v,
    Max = 5,
    Size = ControlSize.Large,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex items-center gap-3">
    <Rating Value="@_score.Value"
            ValueChanged="v => _score.Value = v"
            Max="5"
            Size="ControlSize.Large" />
    <Badge>@_score.Value / 5</Badge>
</div>

@code {
    readonly State<int> _score = new(4);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `int` | `0` | `set` | `configuration` | Initial rating when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Max` | `int` | `5` | `set` | `configuration` | Total number of stars rendered. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Displays filled stars without hover or click interaction. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Star glyph size: Small, Medium, or Large. |
| `Value` | `int?` | `null` | `set` | `configuration` | Controlled star rating between 0 and Max. |
| `ValueChanged` | `Action<int>?` | `null` | `set` | `callback` | Callback fired when a star is clicked or stepped via keyboard. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

Interactive star rating control with zero-rebuild hover preview, keyboard stepping, and optional read-only mode.

## Accessibility and interaction

- Interactive star rating control with hover preview and keyboard arrow stepping.
- Interactive star rating control with zero-rebuild hover preview, keyboard stepping, and optional read-only mode.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Interactive star rating control with hover preview and keyboard arrow stepping.
- Interactive star rating control with zero-rebuild hover preview, keyboard stepping, and optional read-only mode.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Interactive star rating with pointer hover preview and Left/Right arrow keyboard stepping.

````csharp
new Rating
{
    Value = score.Value,
    ValueChanged = v => score.Value = v,
    Max = 5,
    Size = ControlSize.Large,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex items-center gap-3">
    <Rating Value="@_score.Value"
            ValueChanged="v => _score.Value = v"
            Max="5"
            Size="ControlSize.Large" />
    <Badge>@_score.Value / 5</Badge>
</div>

@code {
    readonly State<int> _score = new(4);
}
````

### Sizes & Read-only

Small, Medium, and Large star scales alongside a non-interactive read-only display.

````csharp
new Div
{
    Class = "flex flex-col gap-3",
    Children =
    [
        new Rating { Size = ControlSize.Small, DefaultValue = 3 },
        new Rating { Size = ControlSize.Medium, DefaultValue = 4 },
        new Rating { Size = ControlSize.Large, DefaultValue = 5 },
        new Rating { DefaultValue = 4, ReadOnly = true },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-3">
    <Rating Size="ControlSize.Small" DefaultValue="3" />
    <Rating Size="ControlSize.Medium" DefaultValue="4" />
    <Rating Size="ControlSize.Large" DefaultValue="5" />
    <Rating DefaultValue="4" ReadOnly="true" />
</div>
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Eclipse toggle](https://awaui.com/arc/components/eclipse-toggle.md): Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.
- [Checkbox](https://awaui.com/arc/components/checkbox.md): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](https://awaui.com/arc/components/radio-cards.md): Rich selectable option cards with titles, descriptions, badges and active accent rings.

## Source and validation

- `src/AwA.Arc.Primitives/Toggles/Rating.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
