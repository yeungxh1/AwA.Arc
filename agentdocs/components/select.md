# Select

> Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.Select`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/select
- Canonical markdown: https://awaui.com/arc/components/select.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/select (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for choosing one option from a compact list.
- Use when the option set is too large or visually repetitive for radio cards.

### Do not use this when
- Use radio-group or radio-cards for a small set that benefits from always-visible choices, multi-select for multiple values, and combobox-style search controls when filtering is central.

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
new FormItem
{
    Label = "Region",
    Description = "Where your workspace data is stored.",
    Children =
    [
        new Select
        {
            Placeholder = "Select a region",
            Options =
            [
                new SelectOption("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
                new SelectOption("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
                new SelectOption("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
            ],
        },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<FormItem Label="Region" Description="Where your workspace data is stored.">
    <Select Options="_regions" Placeholder="Select a region" />
</FormItem>

@code {
    readonly SelectOption[] _regions =
    [
        new("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
        new("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
        new("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables opening the dropdown and dims the trigger. |
| `Placeholder` | `string?` | `"Select an option..."` | `set` | `configuration` | Muted trigger hint shown when no option is selected. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Trigger height and typography scale. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected option value. |
| `Variant` | `FieldVariant` | `Outline` | `set` | `configuration` | Trigger chrome: Outline or Ghost. |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | `set` | `data` | Option records with Value, Label, Description, Icon, and IsEnabled. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback fired when the user picks an option. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `FormItem`

Full type: `AwA.Arc.FormItem`

Arc form field wrapper pairing a label, required indicator, control slot, helper description, and danger error message.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Error` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error content. |
| `For` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's for content. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Required` | `bool` | `false` | `set` | `configuration` | Controls the required behavior or state. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `FieldVariant` (enum)

Chrome of a select-like field's trigger.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Outline` | `` | `0` |  |
| `Ghost` | `` | `1` |  |

### `SelectOption` (record)

An option item displayed inside Select and Combobox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Selected key. Supply null for no selection, or omit to use local state. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Arc dropdown select control backed by PopoverPrimitive with keyboard and click selection.

## Accessibility and interaction

- Arc dropdown select control backed by PopoverPrimitive with keyboard and click selection.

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

### Playground

Dropdown field for one value from a short, fixed list, with icons, descriptions, checkmarks, and keyboard navigation.

````csharp
new FormItem
{
    Label = "Region",
    Description = "Where your workspace data is stored.",
    Children =
    [
        new Select
        {
            Placeholder = "Select a region",
            Options =
            [
                new SelectOption("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
                new SelectOption("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
                new SelectOption("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
            ],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<FormItem Label="Region" Description="Where your workspace data is stored.">
    <Select Options="_regions" Placeholder="Select a region" />
</FormItem>

@code {
    readonly SelectOption[] _regions =
    [
        new("na", "North America", "12 ms · Primary cluster", ArcIcons.Globe),
        new("eu", "Europe", "28 ms · GDPR compliant", ArcIcons.Server),
        new("apac", "Asia Pacific", "64 ms · Edge replica", ArcIcons.Cloud),
    ];
}
````

### Variant

Borderless Ghost triggers sit quietly inside table headers and filter toolbars until hovered or opened.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-6",
    Children =
    [
        new Select { Variant = FieldVariant.Ghost, DefaultValue = "newest", Options = sortOptions },
        new Select { Variant = FieldVariant.Ghost, DefaultValue = "annual", Options = billingOptions },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-6">
    <Select Variant="FieldVariant.Ghost" DefaultValue="newest" Options="_sortOptions" />
    <Select Variant="FieldVariant.Ghost" DefaultValue="annual" Options="_billingOptions" />
</div>
````

### Sizes & Disabled

Small, Medium, and Large heights alongside a locked disabled Select and disabled option rows.

````csharp
new Select { Size = ControlSize.Small, DefaultValue = "light", Options = themeOptions };
new Select { DefaultValue = "pro", Disabled = true, Options = planOptions };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="grid grid-cols-1 gap-3 max-w-xs">
    <Select Size="ControlSize.Small" DefaultValue="light" Options="_themeOptions" />
    <FormItem Label="Plan">
        <Select DefaultValue="pro" Disabled="true" Options="_planOptions" />
    </FormItem>
</div>
````

## Related

- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.
- [Cascader](https://awaui.com/arc/components/cascader.md): Multi-column level-by-level hierarchical picker with path display and clear button.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/Select.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
