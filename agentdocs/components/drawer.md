# Drawer

> Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.Drawer`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/drawer
- Canonical markdown: https://awaui.com/arc/components/drawer.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/drawer (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for edge-docked detail, navigation, filters, or secondary workflows that benefit from more vertical space.

### Do not use this when
- Use dialog for a centered blocking decision and popover for lightweight non-modal anchored content.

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
new Drawer
{
    Children =
    [
        new DrawerTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Open Filters"] }],
        },
        new DrawerContent
        {
            Side = DrawerSide.Right,
            Children =
            [
                new DrawerHeader
                {
                    Children =
                    [
                        new DrawerTitle { Children = ["Filters"] },
                        new DrawerDescription { Children = ["Narrow the list without leaving it."] },
                    ],
                },
                new DrawerFooter
                {
                    Children = [new DrawerClose { AsChild = true, Children = [new Button { Children = ["Apply"] }] }],
                },
            ],
        },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Drawer>
    <DrawerTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Open Filters</Button>
    </DrawerTrigger>
    <DrawerContent Side="@DrawerSide.Right">
        <DrawerHeader>
            <DrawerTitle>Filters</DrawerTitle>
            <DrawerDescription>Narrow the list without leaving it.</DrawerDescription>
        </DrawerHeader>
        <Switch Label="Only open invoices" DefaultChecked="true" />
        <DrawerFooter>
            <DrawerClose AsChild="true">
                <Button>Apply</Button>
            </DrawerClose>
        </DrawerFooter>
    </DrawerContent>
</Drawer>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `Modal` | `bool` | `true` | `set` | `configuration` | Locks background pointer events and traps keyboard focus while open. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Callback invoked when open state changes. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `DrawerClose`

Full type: `AwA.Arc.DrawerClose`

Element that closes the enclosing Drawer on click.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DrawerContent`

Full type: `AwA.Arc.DrawerContent`

Sliding drawer panel with directional slide animation driven by `data-side`.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseLabel` | `string` | `"Close"` | `set` | `configuration` | Text used for the close label. |
| `ShowCloseButton` | `bool` | `true` | `set` | `configuration` | Controls whether the close button is visible. |
| `Side` | `DrawerSide` | `DrawerSide.Right` | `set` | `configuration` | Selects the side mode or option. |
| `ZOrder` | `int` | `0` | `set` | `configuration` | Controls the z order setting. |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | `set` | `callback` | Invoked when the close auto focus event occurs; inspect the delegate signature for its event payload. |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the escape key down event occurs; inspect the delegate signature for its event payload. |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the focus outside event occurs; inspect the delegate signature for its event payload. |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the interact outside event occurs; inspect the delegate signature for its event payload. |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | `set` | `callback` | Invoked when the open auto focus event occurs; inspect the delegate signature for its event payload. |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the pointer down outside event occurs; inspect the delegate signature for its event payload. |
| `RenderBody` | `Func<Node>?` | `null` | `set` | `callback` | Lazy body factory invoked only while the drawer portal is mounted (avoids eager construction when closed). |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

#### `DrawerSide` (enum)

Viewport edge from which a Drawer slides in.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Right` | `` | `0` |  |
| `Left` | `` | `1` |  |
| `Top` | `` | `2` |  |
| `Bottom` | `` | `3` |  |

### `DrawerDescription`

Full type: `AwA.Arc.DrawerDescription`

Accessible description for a Drawer.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DrawerFooter`

Full type: `AwA.Arc.DrawerFooter`

Footer action row pinned to the bottom of a Drawer.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DrawerHeader`

Full type: `AwA.Arc.DrawerHeader`

Header stack for a Drawer.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DrawerTitle`

Full type: `AwA.Arc.DrawerTitle`

Accessible heading for a Drawer.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DrawerTrigger`

Full type: `AwA.Arc.DrawerTrigger`

Element that opens the enclosing Drawer on click.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Edge-docked modal drawer root built on DialogPrimitive.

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

Edge-docked modal drawer with backdrop blur scrim, spring slide-in, and focus trapping.

````csharp
new Drawer
{
    Children =
    [
        new DrawerTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Open Filters"] }],
        },
        new DrawerContent
        {
            Side = DrawerSide.Right,
            Children =
            [
                new DrawerHeader
                {
                    Children =
                    [
                        new DrawerTitle { Children = ["Filters"] },
                        new DrawerDescription { Children = ["Narrow the list without leaving it."] },
                    ],
                },
                new DrawerFooter
                {
                    Children = [new DrawerClose { AsChild = true, Children = [new Button { Children = ["Apply"] }] }],
                },
            ],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Drawer>
    <DrawerTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Open Filters</Button>
    </DrawerTrigger>
    <DrawerContent Side="@DrawerSide.Right">
        <DrawerHeader>
            <DrawerTitle>Filters</DrawerTitle>
            <DrawerDescription>Narrow the list without leaving it.</DrawerDescription>
        </DrawerHeader>
        <Switch Label="Only open invoices" DefaultChecked="true" />
        <DrawerFooter>
            <DrawerClose AsChild="true">
                <Button>Apply</Button>
            </DrawerClose>
        </DrawerFooter>
    </DrawerContent>
</Drawer>
````

### Sides

Dock a Drawer along any of the four viewport edges: Right, Left, Top, or Bottom.

````csharp
new DrawerContent
{
    Side = DrawerSide.Left,
    Children = [header, body, footer],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Drawer>
        <DrawerTrigger AsChild="true"><Button Variant="@ButtonVariant.Secondary">Right</Button></DrawerTrigger>
        <DrawerContent Side="@DrawerSide.Right">...</DrawerContent>
    </Drawer>
    <Drawer>
        <DrawerTrigger AsChild="true"><Button Variant="@ButtonVariant.Secondary">Left</Button></DrawerTrigger>
        <DrawerContent Side="@DrawerSide.Left">...</DrawerContent>
    </Drawer>
</div>
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](https://awaui.com/arc/components/hover-card-profile.md): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/Drawer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
