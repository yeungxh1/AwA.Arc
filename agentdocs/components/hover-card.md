# Hover card

> Rich preview card triggered on hover/focus with configurable open and close delays.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.HoverCard`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/hover-card
- Canonical markdown: https://awaui.com/arc/components/hover-card.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/hover-card (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need rich preview card triggered on hover/focus with configurable open and close delays.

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
new HoverCard
{
    OpenDelayMs = 200,
    CloseDelayMs = 150,
    Children =
    [
        new HoverCardTrigger { AsChild = true, Children = [new Button { Variant = ButtonVariant.Ghost, Children = ["@maya"] }] },
        new HoverCardContent
        {
            Children = [new Text("Maya Chen — Product designer, Payments.")],
        },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<HoverCard OpenDelayMs="200" CloseDelayMs="150">
    <HoverCardTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Ghost">@@maya</Button>
    </HoverCardTrigger>
    <HoverCardContent class="w-80">
        <div class="flex items-start gap-3">
            <Avatar Name="Maya Chen" Status="@PresenceStatus.Online" />
            <div class="flex flex-col gap-1">
                <text class="text-sm font-semibold">Maya Chen</text>
                <text class="text-xs text-secondary">Product designer, Payments.</text>
            </div>
        </div>
    </HoverCardContent>
</HoverCard>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `150` | `set` | `configuration` | Grace period in milliseconds before closing after pointer leave. |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `OpenDelayMs` | `int` | `250` | `set` | `configuration` | Delay in milliseconds before opening on pointer hover. |
| `OnOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `HoverCardContent`

Full type: `AwA.Arc.HoverCardContent`

Floating preview card surface that stays open while either trigger or card is hovered.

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
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `HoverCardTrigger`

Full type: `AwA.Arc.HoverCardTrigger`

Anchor element that opens the enclosing HoverCard on pointer hover or keyboard focus.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | `set` | `shared` | Uses the child element as the interactive root instead of rendering an additional wrapper. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Hover- and focus-triggered floating card with configurable open and close delays.

Use HoverCard for read-only supplementary context; use Popover when the user needs to click inputs or submit forms.

## Accessibility and interaction

- Rich preview card triggered on hover/focus with configurable open and close delays.
- Hover- and focus-triggered floating card with configurable open and close delays.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Rich preview card triggered on hover/focus with configurable open and close delays.
- Hover- and focus-triggered floating card with configurable open and close delays.
- Use HoverCard for read-only supplementary context; use Popover when the user needs to click inputs or submit forms.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Mention

Rich profile card triggered on pointer hover or keyboard focus with configurable open and close delays.

````csharp
new HoverCard
{
    OpenDelayMs = 200,
    CloseDelayMs = 150,
    Children =
    [
        new HoverCardTrigger { AsChild = true, Children = [new Button { Variant = ButtonVariant.Ghost, Children = ["@maya"] }] },
        new HoverCardContent
        {
            Children = [new Text("Maya Chen — Product designer, Payments.")],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<HoverCard OpenDelayMs="200" CloseDelayMs="150">
    <HoverCardTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Ghost">@@maya</Button>
    </HoverCardTrigger>
    <HoverCardContent class="w-80">
        <div class="flex items-start gap-3">
            <Avatar Name="Maya Chen" Status="@PresenceStatus.Online" />
            <div class="flex flex-col gap-1">
                <text class="text-sm font-semibold">Maya Chen</text>
                <text class="text-xs text-secondary">Product designer, Payments.</text>
            </div>
        </div>
    </HoverCardContent>
</HoverCard>
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card profile](https://awaui.com/arc/components/hover-card-profile.md): Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/HoverCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
