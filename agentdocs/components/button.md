# Button

> Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.Button`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/button
- Canonical markdown: https://awaui.com/arc/components/button.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/button (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for one clear action in a page, toolbar, form, card, or dialog.
- Use when a short async operation can be represented with IsLoading without moving feedback elsewhere.
- Use Variant to communicate hierarchy instead of inventing raw colors or custom button markup.

### Do not use this when
- Use action-button when the button itself should complete through pending and success states.
- Use action-swap when the control toggles between lasting states such as Follow and Following.
- Use hold-to-confirm or confirm-morph for destructive actions that need deliberate confirmation.
- Use split-button when one primary action has closely related alternate commands.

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
new Button
{
    Variant = ButtonVariant.Primary,
    Children = [new Text("Save changes")],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Button Variant="ButtonVariant.Primary">Save changes</Button>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and reduces button opacity. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows a centered spinner while keeping the label's width and swallowing clicks. |
| `IsPressScaleEnabled` | `bool` | `true` | `set` | `configuration` | Enables Arc's tactile spring press-scale animation. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height and padding scale: Small, Medium, or Large. |
| `Variant` | `ButtonVariant` | `Primary` | `set` | `configuration` | Visual hierarchy: Primary, Secondary, Ghost, Danger, or Text. |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Click handler invoked on pointer activation. |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ButtonVariant` (enum)

Visual hierarchy of an Arc Button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Primary` | `` | `0` |  |
| `Secondary` | `` | `1` |  |
| `Ghost` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Text` | `` | `4` |  |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

Arc tactile button with asymmetric P1 press/release spring scale (120ms standard down, Snappy/CSS spring release), P2 BlurSwap + P5 SpringWidth label morphing, width-preserving loading spinner, and `AsChild` slot support.

Use a single Primary button per section for the main call to action, pairing it with Secondary or Ghost buttons for supporting actions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- Arc tactile button with asymmetric P1 press/release spring scale (120ms standard down, Snappy/CSS spring release), P2 BlurSwap + P5 SpringWidth label morphing, width-preserving loading spinner, and `AsChild` slot support.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.
- This is the default single-action control; do not compose AwAUI.UI.Button manually unless the Arc Button behavior is intentionally unwanted.
- Pass changing text through Children so the width morph and label transition remain intact.
- Prefer Variant and Size over ad-hoc Tailwind color, radius, or height utilities.

## Examples

### Playground

The default button for one action, in primary, secondary, ghost, danger, and text weights, three sizes, and a loading state that keeps its width.

````csharp
new Button
{
    Variant = ButtonVariant.Primary,
    Children = [new Text("Save changes")],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Button Variant="ButtonVariant.Primary">Save changes</Button>
````

### Variants

Five visual weights: Primary for the single main action, Secondary beside it, Ghost for low-emphasis toolbars, Danger for destructive commands, and Text for inline links.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new Button { Variant = ButtonVariant.Primary, Children = [new Text("Save changes")] },
        new Button { Variant = ButtonVariant.Secondary, Children = [new Text("Cancel")] },
        new Button { Variant = ButtonVariant.Ghost, Children = [new Text("Learn more")] },
        new Button { Variant = ButtonVariant.Danger, Children = [new Text("Delete project")] },
        new Button { Variant = ButtonVariant.Text, Children = [new Text("Edit")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <Button Variant="ButtonVariant.Primary">Save changes</Button>
    <Button Variant="ButtonVariant.Secondary">Cancel</Button>
    <Button Variant="ButtonVariant.Ghost">Learn more</Button>
    <Button Variant="ButtonVariant.Danger">Delete project</Button>
    <Button Variant="ButtonVariant.Text">Edit</Button>
</div>
````

### Sizes

Three control heights: Small (36px), Medium (44px, default), and Large (50px).

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new Button { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, Children = [new Text("Small")] },
        new Button { Size = ControlSize.Medium, Variant = ButtonVariant.Secondary, Children = [new Text("Medium")] },
        new Button { Size = ControlSize.Large, Variant = ButtonVariant.Secondary, Children = [new Text("Large")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary">Small</Button>
    <Button Size="ControlSize.Medium" Variant="ButtonVariant.Secondary">Medium</Button>
    <Button Size="ControlSize.Large" Variant="ButtonVariant.Secondary">Large</Button>
</div>
````

### Loading morph

Click Save to morph into the centered loading spinner while keeping the label's exact width, then settle on Saved and return to idle.

````csharp
// Clicking Save sets IsLoading = true for 900ms, shows "Saved" for 1600ms, then resets.
new Button
{
    Variant = ButtonVariant.Primary,
    IsLoading = isLoading.Value,
    OnClick = _ => TriggerSave(),
    Children = [new Text(label.Value)],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Button Variant="ButtonVariant.Primary"
        IsLoading="@_loading.Value"
        OnClick="_ => Save()">
    @_label.Value
</Button>

@code {
    readonly State<bool> _loading = new(false);
    readonly State<string> _label = new("Save");

    void Save()
    {
        if (_loading.Peek()) return;
        _loading.Value = true;
        Root?.Clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
        {
            _loading.Value = false;
            _label.Value = "Saved";
            Root?.Clock.Schedule(TimeSpan.FromMilliseconds(1600), () => _label.Value = "Save");
        });
    }
}
````

### Disabled

Disabled state dims opacity and prevents pointer activation across Primary, Secondary, Ghost, and Danger weights.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new Button { Variant = ButtonVariant.Primary, Disabled = true, Children = [new Text("Primary")] },
        new Button { Variant = ButtonVariant.Secondary, Disabled = true, Children = [new Text("Secondary")] },
        new Button { Variant = ButtonVariant.Ghost, Disabled = true, Children = [new Text("Ghost")] },
        new Button { Variant = ButtonVariant.Danger, Disabled = true, Children = [new Text("Danger")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <Button Disabled="true">Primary</Button>
    <Button Variant="ButtonVariant.Secondary" Disabled="true">Secondary</Button>
    <Button Variant="ButtonVariant.Ghost" Disabled="true">Ghost</Button>
    <Button Variant="ButtonVariant.Danger" Disabled="true">Danger</Button>
</div>
````

## Related

- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](https://awaui.com/arc/components/button-group.md): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/Button.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
