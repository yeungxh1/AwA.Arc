# Toggle group

> Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.ToggleGroup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/toggle-group
- Canonical markdown: https://awaui.com/arc/components/toggle-group.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/toggle-group (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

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
new ToggleGroup
{
    Mode = ToggleGroupMode.Multiple,
    DefaultSelectedValues = ["bold", "italic"],
    Options =
    [
        new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
        new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
        new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | `set` | `configuration` | Default selected value when uncontrolled in Single mode. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction across all options. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name of the group (e.g. "Alignment" or "Text formatting"). |
| `Mode` | `ToggleGroupMode` | `Single` | `set` | `configuration` | Single (gliding highlight) or Multiple (fused active pills). |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Small, Medium, or Large height. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected value (convenience for Single mode). |
| `DefaultSelectedValues` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial selected values when uncontrolled. |
| `Options` | `IReadOnlyList<ToggleGroupOption>` | `[]` | `set` | `data` | Toggle buttons rendered in the row. |
| `SelectedValues` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled list of selected values (for Multiple or Single mode). |
| `SelectedValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Callback invoked when the set of selected values changes. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when the single selected value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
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

### `ToggleGroupMode` (enum)

Selection mode for ToggleGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Single` | `` | `0` | At most one option is pressed; selecting another moves the gliding active fill. |
| `Multiple` | `` | `1` | Each option toggles independently; adjacent active options join into a unified highlight band. |

### `ToggleGroupOption` (record)

Option descriptor for ToggleGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Controlled selected value (convenience for Single mode). |
| `Label` | `string?` | `` | Accessible name of the group (e.g. "Alignment" or "Text formatting"). |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `AriaLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Arc toggle group: a flat row of toggle buttons on the surface. In Single mode, one active fill glides smoothly between options; in Multiple mode, each option toggles independently and adjacent pressed neighbors fuse their corners cleanly.

Use ToggleGroup in toolbars for view switching or text formatting. For tabbing between separate panels, use SegmentedControl or Tabs.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.
- In Single mode, one active fill glides smoothly between options; in Multiple mode, each option toggles independently and adjacent pressed neighbors fuse their corners cleanly.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

A row of toggle buttons for one gliding choice (Single) or several independent fused-corner options (Multiple).

````csharp
new ToggleGroup
{
    Mode = ToggleGroupMode.Multiple,
    DefaultSelectedValues = ["bold", "italic"],
    Options =
    [
        new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
        new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
        new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
    ],
};
````

### Text formatting & live preview

Multiple mode joins adjacent active toggles into a continuous highlight band — ideal for rich text formatting bars.

````csharp
new ToggleGroup
{
    Label = "Text formatting",
    Mode = ToggleGroupMode.Multiple,
    SelectedValues = activeStyles,
    SelectedValuesChanged = v => activeStyles = v,
    Options = formattingOptions,
};
````

### Sizes & disabled options

Compare Small, Medium, and Large heights, or disable individual options without locking the whole group.

````csharp
new ToggleGroup
{
    Size = ControlSize.Large,
    Options =
    [
        new("list", "List", ArcIcons.List),
        new("board", "Board (Pro)", ArcIcons.Columns2, IsEnabled: false),
    ],
};
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Eclipse toggle](https://awaui.com/arc/components/eclipse-toggle.md): Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.
- [Checkbox](https://awaui.com/arc/components/checkbox.md): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](https://awaui.com/arc/components/radio-cards.md): Rich selectable option cards with titles, descriptions, badges and active accent rings.

## Source and validation

- `src/AwA.Arc.Primitives/Toggles/ToggleGroup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
