# Checkbox

> Rounded checkbox supporting checked, unchecked and indeterminate mixed states.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.Checkbox`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/checkbox
- Canonical markdown: https://awaui.com/arc/components/checkbox.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/checkbox (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for an independent boolean choice or multi-select item.

### Do not use this when
- Use switch when the change applies immediately like a setting, and radio controls for mutually exclusive choices.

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
new Checkbox
{
    Label = "Include all Arc modules",
    Checked = allSelected,
    Indeterminate = someSelected && !allSelected,
    CheckedChanged = next => SetAll(next),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col gap-2.5">
    <Checkbox Label="Include all Arc modules"
              Checked="@AllSelected"
              Indeterminate="@(SomeSelected && !AllSelected)"
              CheckedChanged="SetAll" />
    <div class="ml-6 flex flex-col gap-2 border-l border-border pl-4">
        <Checkbox Label="Design tokens (OKLCH ramps)" Checked="@_tokens.Value" CheckedChanged="v => _tokens.Value = v" />
        <Checkbox Label="Physical spring motion" Checked="@_springs.Value" CheckedChanged="v => _springs.Value = v" />
        <Checkbox Label="Corner shape themes" Checked="@_corners.Value" CheckedChanged="v => _corners.Value = v" />
    </div>
</div>

@code {
    readonly State<bool> _tokens = new(true);
    readonly State<bool> _springs = new(true);
    readonly State<bool> _corners = new(false);
    bool AllSelected => _tokens.Value && _springs.Value && _corners.Value;
    bool SomeSelected => _tokens.Value || _springs.Value || _corners.Value;
    void SetAll(bool next) { _tokens.Value = next; _springs.Value = next; _corners.Value = next; }
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | `set` | `configuration` | Controlled checked value. |
| `DefaultChecked` | `bool` | `false` | `set` | `configuration` | Initial checked value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | `set` | `configuration` | Stable identifier used by the component or host application. |
| `Indeterminate` | `bool` | `false` | `set` | `configuration` | Renders the mixed dash indicator and aria-checked='mixed'. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional clickable label adjacent to the checkbox. |
| `CheckedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when checked state changes. |
| `IndeterminateChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked with false when an indeterminate box is clicked. |
| `OnCheckedChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Invoked when the user activates the control. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Arc 18×18 checkbox with checked, unchecked, and indeterminate states plus optional label.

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

Supports unchecked, checked, and mixed indeterminate states—try toggling individual items below.

````csharp
new Checkbox
{
    Label = "Include all Arc modules",
    Checked = allSelected,
    Indeterminate = someSelected && !allSelected,
    CheckedChanged = next => SetAll(next),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-2.5">
    <Checkbox Label="Include all Arc modules"
              Checked="@AllSelected"
              Indeterminate="@(SomeSelected && !AllSelected)"
              CheckedChanged="SetAll" />
    <div class="ml-6 flex flex-col gap-2 border-l border-border pl-4">
        <Checkbox Label="Design tokens (OKLCH ramps)" Checked="@_tokens.Value" CheckedChanged="v => _tokens.Value = v" />
        <Checkbox Label="Physical spring motion" Checked="@_springs.Value" CheckedChanged="v => _springs.Value = v" />
        <Checkbox Label="Corner shape themes" Checked="@_corners.Value" CheckedChanged="v => _corners.Value = v" />
    </div>
</div>

@code {
    readonly State<bool> _tokens = new(true);
    readonly State<bool> _springs = new(true);
    readonly State<bool> _corners = new(false);
    bool AllSelected => _tokens.Value && _springs.Value && _corners.Value;
    bool SomeSelected => _tokens.Value || _springs.Value || _corners.Value;
    void SetAll(bool next) { _tokens.Value = next; _springs.Value = next; _corners.Value = next; }
}
````

### States

Static overview of unchecked, checked, indeterminate, and disabled checkboxes.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-6",
    Children =
    [
        new Checkbox { Label = "Unchecked" },
        new Checkbox { Label = "Checked", DefaultChecked = true },
        new Checkbox { Label = "Indeterminate", Indeterminate = true },
        new Checkbox { Label = "Disabled", DefaultChecked = true, Disabled = true },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-6">
    <Checkbox Label="Unchecked" />
    <Checkbox Label="Checked" DefaultChecked="true" />
    <Checkbox Label="Indeterminate" Indeterminate="true" />
    <Checkbox Label="Disabled" DefaultChecked="true" Disabled="true" />
</div>
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Eclipse toggle](https://awaui.com/arc/components/eclipse-toggle.md): Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](https://awaui.com/arc/components/radio-cards.md): Rich selectable option cards with titles, descriptions, badges and active accent rings.
- [Segmented control](https://awaui.com/arc/components/segmented-control.md): Compact pill/rounded mode selector with an elevated active thumb.

## Source and validation

- `src/AwA.Arc.Primitives/Toggles/Checkbox.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
