# User menu

> Compact avatar trigger with presence dot, account header block and profile actions.

## Identity

- Kind: `component`
- Section / category: `Components` / `Menus`
- Class: `AwA.Arc.UserMenu`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/user-menu
- Canonical markdown: https://awaui.com/arc/components/user-menu.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/user-menu (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need compact avatar trigger with presence dot, account header block and profile actions.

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
new UserMenu
{
    Name = "Maya Lin",
    Email = "maya@arc.design",
    StatusColor = "bg-success",
    Items =
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<UserMenu Name="Maya Lin"
          Email="maya@arc.design"
          StatusColor="bg-success"
          Items="@accountItems" />

@code {
    IReadOnlyList<ArcMenuItem> accountItems =>
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Align` | `PopperAlign` | `PopperAlign.End` | `set` | `configuration` | Selects the align mode or option. |
| `Email` | `string?` | `null` | `set` | `configuration` | Secondary email line rendered inside the dropdown header. |
| `Initials` | `string?` | `null` | `set` | `configuration` | Optional explicit initials overriding automatic derivation from Name. |
| `Name` | `string` | `""` | `set` | `configuration` | Display name shown in the trigger pill and menu header. |
| `Side` | `Side` | `Side.Bottom` | `set` | `configuration` | Selects the side mode or option. |
| `StatusColor` | `string?` | `null` | `set` | `configuration` | Tailwind bg-* class or CSS color for the avatar presence dot. |
| `Items` | `IReadOnlyList<ArcMenuItem>?` | `null` | `set` | `data` | Account actions rendered beneath the profile header. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMenuItem` (record)

Data model for an item or separator inside Arc dropdown, context, and user menus.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Danger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |

## Implementation notes

Compact avatar pill trigger paired with an elevated Arc menu containing a profile header and actions.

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

### Top Bar

Compact avatar pill trigger with live presence indicator, account summary header, and workspace actions.

````csharp
new UserMenu
{
    Name = "Maya Lin",
    Email = "maya@arc.design",
    StatusColor = "bg-success",
    Items =
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<UserMenu Name="Maya Lin"
          Email="maya@arc.design"
          StatusColor="bg-success"
          Items="@accountItems" />

@code {
    IReadOnlyList<ArcMenuItem> accountItems =>
    [
        new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
        new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
        ArcMenuItem.Separator(),
        new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
    ];
}
````

### Presence

Pass any semantic Tailwind background token or CSS color via StatusColor to reflect user availability.

````csharp
new UserMenu
{
    Name = "Nora Sato",
    Email = "nora@arc.design",
    StatusColor = "bg-warning",
    Items = [new ArcMenuItem("status", "Resume notifications", Icon: ArcIcons.Bell)],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <UserMenu Name="Devon Park" Email="devon@arc.design" StatusColor="bg-success" Items="@items" />
    <UserMenu Name="Nora Sato" Email="nora@arc.design" StatusColor="bg-warning" Items="@items" />
    <UserMenu Name="Liam Brooks" Initials="LB" Email="liam@arc.design" StatusColor="bg-danger" Items="@items" />
</div>
````

## Related

- [Dropdown menu](https://awaui.com/arc/components/dropdown-menu.md): Elevated Arc menu surface with icons, keyboard shortcut hints, separators and danger actions.
- [Context menu](https://awaui.com/arc/components/context-menu.md): Right-click contextual action surface anchored cleanly to the pointer position.
- [Radial menu](https://awaui.com/arc/components/radial-menu.md): Circular pie command menu with self-drawn sector plate and keyboard navigation.

## Source and validation

- `src/AwA.Arc.Primitives/Menus/UserMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
