# Bottom sheet

> Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.BottomSheet`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/bottom-sheet
- Canonical markdown: https://awaui.com/arc/components/bottom-sheet.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/bottom-sheet (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need bottom-docked modal sheet with a drag handle pill and backdrop dismissal.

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
new BottomSheet
{
    Title = "Weekend in Lisbon",
    Description = "Drag the handle downward or click the scrim to dismiss.",
    Trigger = new Button { Variant = ButtonVariant.Secondary, Children = ["Open bottom sheet"] },
    Children =
    [
        new Button { Variant = ButtonVariant.Ghost, Children = ["Copy share link"] },
        new Button { Variant = ButtonVariant.Ghost, Children = ["Invite teammates"] },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<BottomSheet Title="Weekend in Lisbon"
             Description="Drag the handle downward or click the scrim to dismiss."
             Trigger="@openTrigger">
    <Button Variant="@ButtonVariant.Ghost">Copy share link</Button>
    <Button Variant="@ButtonVariant.Ghost">Invite teammates</Button>
</BottomSheet>

@code {
    Node openTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Open bottom sheet"],
    };
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveDetentIndex` | `int?` | `null` | `set` | `configuration` | Controlled active detent index into Detents. |
| `DefaultDetentIndex` | `int` | `0` | `set` | `configuration` | Initial detent index when uncontrolled (default 0). |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `Description` | `string?` | `null` | `set` | `configuration` | Supporting copy rendered beneath the title. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `ShowCloseButton` | `bool` | `false` | `set` | `configuration` | Optional 32px circular close button aligned with the header. |
| `Title` | `string?` | `null` | `set` | `configuration` | Accessible sheet heading rendered below the drag handle. |
| `Detents` | `double[]?` | `null` | `set` | `data` | Optional ascending viewport height fractions (e.g. `[0.45, 0.92]`). Omit for intrinsic content height. |
| `Trigger` | `Node?` | `null` | `set` | `slot` | Element that opens the sheet when clicked. |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Raised when the active detent changes via drag or keyboard. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Scrollable sheet body content. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Bottom-docked Arc modal sheet with multi-detent snapping, upward RubberBand overscroll, MomentumProjector flick physics, continuous scrim opacity, and keyboard-accessible grabber.

Grab the top pill handle and drag downward to dismiss, or tap outside the sheet on the scrim backdrop.

## Accessibility and interaction

- Bottom-docked Arc modal sheet with multi-detent snapping, upward RubberBand overscroll, MomentumProjector flick physics, continuous scrim opacity, and keyboard-accessible grabber.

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

Bottom-docked modal sheet with backdrop blur scrim, spring slide-in, and interactive drag-to-dismiss handle.

````csharp
new BottomSheet
{
    Title = "Weekend in Lisbon",
    Description = "Drag the handle downward or click the scrim to dismiss.",
    Trigger = new Button { Variant = ButtonVariant.Secondary, Children = ["Open bottom sheet"] },
    Children =
    [
        new Button { Variant = ButtonVariant.Ghost, Children = ["Copy share link"] },
        new Button { Variant = ButtonVariant.Ghost, Children = ["Invite teammates"] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<BottomSheet Title="Weekend in Lisbon"
             Description="Drag the handle downward or click the scrim to dismiss."
             Trigger="@openTrigger">
    <Button Variant="@ButtonVariant.Ghost">Copy share link</Button>
    <Button Variant="@ButtonVariant.Ghost">Invite teammates</Button>
</BottomSheet>

@code {
    Node openTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["Open bottom sheet"],
    };
}
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.
- [Hover card profile](https://awaui.com/arc/components/hover-card-profile.md): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/BottomSheet.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
