# Button group

> Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.ButtonGroup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/button-group
- Canonical markdown: https://awaui.com/arc/components/button-group.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/button-group (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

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
new ButtonGroup
{
    Orientation = Orientation.Horizontal,
    Attached = true,
    Children =
    [
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Day")] },
        new Button { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new Text("Week")] },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Month")] },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ButtonGroup Attached="true">
    <Button Variant="@VariantFor("day")" Size="ControlSize.Small" OnClick="_ => Select("day")">Day</Button>
    <Button Variant="@VariantFor("week")" Size="ControlSize.Small" OnClick="_ => Select("week")">Week</Button>
    <Button Variant="@VariantFor("month")" Size="ControlSize.Small" OnClick="_ => Select("month")">Month</Button>
</ButtonGroup>

@code {
    readonly State<string> _range = new("week");

    ButtonVariant VariantFor(string key) => _range.Value == key ? ButtonVariant.Primary : ButtonVariant.Secondary;
    void Select(string key) => _range.Value = key;
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Attached` | `bool` | `true` | `set` | `configuration` | Merges touching borders and corner radii when true; uses gap-2 when false. |
| `Orientation` | `Orientation` | `Horizontal` | `set` | `configuration` | Arranges grouped buttons horizontally or vertically. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Button elements placed inside the group. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind utility classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Groups adjacent buttons horizontally or vertically with shared borders, inner content press-sink (group frame stays stationary), and a zero-rebuild gliding hover highlight across attached segments.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.
- Groups adjacent buttons horizontally or vertically with shared borders, inner content press-sink (group frame stays stationary), and a zero-rebuild gliding hover highlight across attached segments.

## Responsive and platform behavior

- Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.
- Groups adjacent buttons horizontally or vertically with shared borders, inner content press-sink (group frame stays stationary), and a zero-rebuild gliding hover highlight across attached segments.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Document actions

Joins related actions along a shared horizontal seam with merged inner border radii and live toggle state.

````csharp
new ButtonGroup
{
    Orientation = Orientation.Horizontal,
    Attached = true,
    Children =
    [
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Day")] },
        new Button { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new Text("Week")] },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Month")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ButtonGroup Attached="true">
    <Button Variant="@VariantFor("day")" Size="ControlSize.Small" OnClick="_ => Select("day")">Day</Button>
    <Button Variant="@VariantFor("week")" Size="ControlSize.Small" OnClick="_ => Select("week")">Week</Button>
    <Button Variant="@VariantFor("month")" Size="ControlSize.Small" OnClick="_ => Select("month")">Month</Button>
</ButtonGroup>

@code {
    readonly State<string> _range = new("week");

    ButtonVariant VariantFor(string key) => _range.Value == key ? ButtonVariant.Primary : ButtonVariant.Secondary;
    void Select(string key) => _range.Value = key;
}
````

### Vertical & Detached

Switch to vertical stacking or set Attached = false for spaced button clusters.

````csharp
new ButtonGroup
{
    Orientation = Orientation.Vertical,
    Attached = true,
    Children =
    [
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Zoom in")] },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("100%")] },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [new Text("Zoom out")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-start gap-8">
    <ButtonGroup Orientation="Orientation.Vertical" Attached="true">
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">Zoom in</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">100%</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">Zoom out</Button>
    </ButtonGroup>

    <ButtonGroup Attached="false">
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small">Cancel</Button>
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small">Save changes</Button>
    </ButtonGroup>
</div>
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/ButtonGroup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
