# Popover

> Anchored floating panel with collision flipping and directional popup animation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.Popover`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/popover
- Canonical markdown: https://awaui.com/arc/components/popover.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/popover (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for lightweight anchored content or actions that should not block the underlying page.

### Do not use this when
- Use tooltip for a short non-interactive hint and dialog/drawer when focus must be trapped in a modal workflow.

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
new Popover
{
    Children =
    [
        new PopoverTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Filter"] }],
        },
        new PopoverContent
        {
            Side = Side.Bottom,
            Align = PopperAlign.Center,
            Children = [new Input { Placeholder = "Any" }, new Button { Children = ["Apply"] }],
        },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Popover>
    <PopoverTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Filter</Button>
    </PopoverTrigger>
    <PopoverContent Side="@Side.Bottom" Align="@PopperAlign.Center" class="w-72">
        <text class="text-sm font-semibold">Status</text>
        <Input Size="@ControlSize.Small" Placeholder="Any" />
        <Button Size="@ControlSize.Small" class="w-full">Apply</Button>
    </PopoverContent>
</Popover>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `Modal` | `bool` | `false` | `set` | `configuration` | When true, traps focus and blocks outside pointer events. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `PopoverContent`

Full type: `AwA.Arc.PopoverContent`

Elevated Arc popover surface positioned relative to its PopoverTrigger.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Align` | `PopperAlign` | `PopperAlign.Center` | `set` | `configuration` | Selects the align mode or option. |
| `AlignOffset` | `float` | `0` | `set` | `configuration` | Controls the align offset setting. |
| `AvoidCollisions` | `bool` | `true` | `set` | `configuration` | Controls the avoid collisions behavior or state. |
| `CollisionPadding` | `float` | `8` | `set` | `configuration` | Controls the collision padding setting. |
| `HideWhenDetached` | `bool` | `false` | `set` | `configuration` | Controls the hide when detached behavior or state. |
| `Side` | `Side` | `Side.Bottom` | `set` | `configuration` | Selects the side mode or option. |
| `SideOffset` | `float` | `6` | `set` | `configuration` | Controls the side offset setting. |
| `Sticky` | `PopperSticky` | `PopperSticky.Partial` | `set` | `configuration` | Selects the sticky mode or option. |
| `ZOrder` | `int` | `0` | `set` | `configuration` | Controls the z order setting. |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | `set` | `callback` | Invoked when the close auto focus event occurs; inspect the delegate signature for its event payload. |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the escape key down event occurs; inspect the delegate signature for its event payload. |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the focus outside event occurs; inspect the delegate signature for its event payload. |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the interact outside event occurs; inspect the delegate signature for its event payload. |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | `set` | `callback` | Invoked when the open auto focus event occurs; inspect the delegate signature for its event payload. |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the pointer down outside event occurs; inspect the delegate signature for its event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `PopoverTrigger`

Full type: `AwA.Arc.PopoverTrigger`

Element that toggles the enclosing Popover on click.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Anchored floating popover root with controlled or uncontrolled open state.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Anchored floating panel with collision flipping and directional popup animation.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Small Form

Anchored floating panel with collision flipping and directional popup animation.

````csharp
new Popover
{
    Children =
    [
        new PopoverTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Filter"] }],
        },
        new PopoverContent
        {
            Side = Side.Bottom,
            Align = PopperAlign.Center,
            Children = [new Input { Placeholder = "Any" }, new Button { Children = ["Apply"] }],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Popover>
    <PopoverTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Filter</Button>
    </PopoverTrigger>
    <PopoverContent Side="@Side.Bottom" Align="@PopperAlign.Center" class="w-72">
        <text class="text-sm font-semibold">Status</text>
        <Input Size="@ControlSize.Small" Placeholder="Any" />
        <Button Size="@ControlSize.Small" class="w-full">Apply</Button>
    </PopoverContent>
</Popover>
````

### Sides

Popovers automatically flip on viewport collisions while honoring your preferred Side.

````csharp
new PopoverContent
{
    Side = Side.Right,
    SideOffset = 8f,
    AvoidCollisions = true,
    Children = [new Text("Opens on the right side.")],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Popover>
    <PopoverTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Right</Button>
    </PopoverTrigger>
    <PopoverContent Side="@Side.Right" SideOffset="8f" AvoidCollisions="true">
        <text>Opens on the right side.</text>
    </PopoverContent>
</Popover>
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](https://awaui.com/arc/components/hover-card-profile.md): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/Popover.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
