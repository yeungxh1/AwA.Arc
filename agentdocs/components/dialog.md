# Dialog

> Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.Dialog`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/dialog
- Canonical markdown: https://awaui.com/arc/components/dialog.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/dialog (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for a focused modal task that must interrupt the current flow, such as confirmation or a short form.

### Do not use this when
- Use drawer for side-panel detail or navigation, bottom-sheet for mobile-first contextual actions, popover for non-modal anchored content, and toast for transient status.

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
new Dialog
{
    Children =
    [
        new DialogTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Rename project"] }],
        },
        new DialogContent
        {
            Children =
            [
                new DialogHeader
                {
                    Children =
                    [
                        new DialogTitle { Children = ["Rename project"] },
                        new DialogDescription { Children = ["Choose a short name your team will recognize."] },
                    ],
                },
                new Input { Placeholder = "Atlas redesign" },
                new DialogFooter
                {
                    Children =
                    [
                        new DialogClose { AsChild = true, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }] },
                        new Button { Children = ["Save"], OnClick = _ => Save() },
                    ],
                },
            ],
        },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Dialog>
    <DialogTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Rename project</Button>
    </DialogTrigger>
    <DialogContent>
        <DialogHeader>
            <DialogTitle>Rename project</DialogTitle>
            <DialogDescription>Choose a short name your team will recognize.</DialogDescription>
        </DialogHeader>
        <Input @bind-Value="_name" Placeholder="Atlas redesign" />
        <DialogFooter>
            <DialogClose AsChild="true">
                <Button Variant="@ButtonVariant.Secondary">Cancel</Button>
            </DialogClose>
            <Button @onclick="Save">Save</Button>
        </DialogFooter>
    </DialogContent>
</Dialog>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state when uncontrolled. |
| `Modal` | `bool` | `true` | `set` | `configuration` | Traps focus and blocks pointer interaction with background elements. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; omit for uncontrolled DialogTrigger toggling. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the dialog opens or dismisses via backdrop, Escape, or DialogClose. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `DialogClose`

Full type: `AwA.Arc.DialogClose`

Element that closes the enclosing Dialog on click.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DialogContent`

Full type: `AwA.Arc.DialogContent`

Centered Arc modal surface with scrim backdrop, entrance/exit animations, and close button.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseLabel` | `string` | `"Close"` | `set` | `configuration` | Text used for the close label. |
| `ShowCloseButton` | `bool` | `true` | `set` | `configuration` | Controls whether the close button is visible. |
| `ZOrder` | `int` | `0` | `set` | `configuration` | Controls the z order setting. |
| `OnCloseAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | `set` | `callback` | Invoked when the close auto focus event occurs; inspect the delegate signature for its event payload. |
| `OnEscapeKeyDown` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the escape key down event occurs; inspect the delegate signature for its event payload. |
| `OnFocusOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the focus outside event occurs; inspect the delegate signature for its event payload. |
| `OnInteractOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the interact outside event occurs; inspect the delegate signature for its event payload. |
| `OnOpenAutoFocus` | `Action<FocusScopeAutoFocusEvent>?` | `null` | `set` | `callback` | Invoked when the open auto focus event occurs; inspect the delegate signature for its event payload. |
| `OnPointerDownOutside` | `Action<DismissableLayerEvent<Element>>?` | `null` | `set` | `callback` | Invoked when the pointer down outside event occurs; inspect the delegate signature for its event payload. |
| `RenderBody` | `Func<Node>?` | `null` | `set` | `callback` | Lazy body factory invoked only while the dialog portal is mounted (avoids eager construction when closed). |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DialogDescription`

Full type: `AwA.Arc.DialogDescription`

Accessible secondary description for a Dialog.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DialogFooter`

Full type: `AwA.Arc.DialogFooter`

Action row positioned at the bottom of a Dialog.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DialogHeader`

Full type: `AwA.Arc.DialogHeader`

Header stack for a Dialog title and description.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DialogTitle`

Full type: `AwA.Arc.DialogTitle`

Accessible heading for a Dialog.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `DialogTrigger`

Full type: `AwA.Arc.DialogTrigger`

Element that opens the enclosing Dialog on click.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Modal dialog root with controlled or uncontrolled open state.

Always provide DialogTitle and DialogDescription inside DialogHeader so screen readers announce the modal context.

## Accessibility and interaction

- Always provide DialogTitle and DialogDescription inside DialogHeader so screen readers announce the modal context.

## Motion

- Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Short Form

Centered modal dialog with backdrop blur scrim, focus trapping, Escape dismissal, and spring pop-in.

````csharp
new Dialog
{
    Children =
    [
        new DialogTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Rename project"] }],
        },
        new DialogContent
        {
            Children =
            [
                new DialogHeader
                {
                    Children =
                    [
                        new DialogTitle { Children = ["Rename project"] },
                        new DialogDescription { Children = ["Choose a short name your team will recognize."] },
                    ],
                },
                new Input { Placeholder = "Atlas redesign" },
                new DialogFooter
                {
                    Children =
                    [
                        new DialogClose { AsChild = true, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }] },
                        new Button { Children = ["Save"], OnClick = _ => Save() },
                    ],
                },
            ],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Dialog>
    <DialogTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Secondary">Rename project</Button>
    </DialogTrigger>
    <DialogContent>
        <DialogHeader>
            <DialogTitle>Rename project</DialogTitle>
            <DialogDescription>Choose a short name your team will recognize.</DialogDescription>
        </DialogHeader>
        <Input @bind-Value="_name" Placeholder="Atlas redesign" />
        <DialogFooter>
            <DialogClose AsChild="true">
                <Button Variant="@ButtonVariant.Secondary">Cancel</Button>
            </DialogClose>
            <Button @onclick="Save">Save</Button>
        </DialogFooter>
    </DialogContent>
</Dialog>
````

### Confirmation

Pair Dialog with a Danger primary action for irreversible operations.

````csharp
new Dialog
{
    Children =
    [
        new DialogTrigger { AsChild = true, Children = [new Button { Variant = ButtonVariant.Danger, Children = ["Delete project"] }] },
        new DialogContent
        {
            Children =
            [
                new DialogHeader { Children = [new DialogTitle { Children = ["Delete Atlas redesign?"] }] },
                new DialogFooter { Children = [new DialogClose { AsChild = true, Children = [new Button { Variant = ButtonVariant.Danger, Children = ["Delete project"] }] }] },
            ],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Dialog>
    <DialogTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Danger">Delete project</Button>
    </DialogTrigger>
    <DialogContent class="sm:max-w-md">
        <DialogHeader>
            <DialogTitle>Delete Atlas redesign?</DialogTitle>
            <DialogDescription>This action cannot be undone.</DialogDescription>
        </DialogHeader>
        <DialogFooter>
            <DialogClose AsChild="true">
                <Button Variant="@ButtonVariant.Secondary">Keep project</Button>
            </DialogClose>
            <DialogClose AsChild="true">
                <Button Variant="@ButtonVariant.Danger" @onclick="Delete">Delete project</Button>
            </DialogClose>
        </DialogFooter>
    </DialogContent>
</Dialog>
````

## Related

- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](https://awaui.com/arc/components/hover-card-profile.md): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/Dialog.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
