# Radio cards

> Rich selectable option cards with titles, descriptions, badges and active accent rings.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.RadioCards`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/radio-cards
- Canonical markdown: https://awaui.com/arc/components/radio-cards.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/radio-cards (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need rich selectable option cards with titles, descriptions, badges and active accent rings.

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
new RadioCards
{
    Columns = 3,
    Value = plan.Value,
    ValueChanged = v => plan.Value = v,
    Options =
    [
        new RadioCardOption("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new RadioCardOption("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new RadioCardOption("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<RadioCards Columns="3"
            Options="_plans"
            Value="@_plan.Value"
            ValueChanged="v => _plan.Value = v" />

@code {
    readonly State<string> _plan = new("pro");
    readonly RadioCardOption[] _plans =
    [
        new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Columns` | `int` | `2` | `set` | `configuration` | Number of grid columns used to lay out the cards. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial active card value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables all cards in the group. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled active card value. |
| `Options` | `IReadOnlyList<RadioCardOption>?` | `null` | `set` | `data` | Card option records (Value, Title, Description, Badge, Icon, IsEnabled). |
| `OnValueChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a different card is selected. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RadioCardOption` (record)

Option descriptor for RadioCards.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Grid of selectable bordered option cards with accent active ring and check dot indicator.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Selectable bordered option cards with Lucide icons, badges, descriptions, and active accent rings.

````csharp
new RadioCards
{
    Columns = 3,
    Value = plan.Value,
    ValueChanged = v => plan.Value = v,
    Options =
    [
        new RadioCardOption("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new RadioCardOption("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new RadioCardOption("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<RadioCards Columns="3"
            Options="_plans"
            Value="@_plan.Value"
            ValueChanged="v => _plan.Value = v" />

@code {
    readonly State<string> _plan = new("pro");
    readonly RadioCardOption[] _plans =
    [
        new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ];
}
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Eclipse toggle](https://awaui.com/arc/components/eclipse-toggle.md): Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.
- [Checkbox](https://awaui.com/arc/components/checkbox.md): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Segmented control](https://awaui.com/arc/components/segmented-control.md): Compact pill/rounded mode selector with an elevated active thumb.

## Source and validation

- `src/AwA.Arc.Primitives/Toggles/RadioCards.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
