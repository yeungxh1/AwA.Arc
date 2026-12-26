# Empty state

> Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Identity

- Kind: `component`
- Section / category: `Components` / `Cards`
- Class: `AwA.Arc.EmptyState`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/empty-state
- Canonical markdown: https://awaui.com/arc/components/empty-state.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/empty-state (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need centered zero-data placeholder with muted icon badge, guidance and primary CTA.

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
new EmptyState
{
    Icon = ArcIcons.Package,
    Title = "No projects yet",
    Description = "Projects keep your files, people and conversations in one place.",
    ActionLabel = "New project",
    OnAction = () => CreateProject(),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<EmptyState Icon="@ArcIcons.Package"
            Title="No projects yet"
            Description="Projects keep your files, people and conversations in one place."
            ActionLabel="New project"
            OnAction="CreateProject" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | `set` | `configuration` | Optional primary call-to-action button label. |
| `Description` | `string?` | `null` | `set` | `configuration` | Concise guidance explaining what appears here and how to populate it. |
| `Icon` | `SvgDocument?` | `ArcIcons.Inbox` | `set` | `configuration` | Lucide glyph shown inside the centered icon badge. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary empty-state headline. |
| `Actions` | `NodeList?` | `null` | `set` | `slot` | Optional custom action buttons rendered alongside or instead of ActionLabel. |
| `OnAction` | `Action?` | `null` | `set` | `callback` | Callback invoked when the primary call-to-action button is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Centered empty-state placeholder with a muted icon badge, title, description, and optional actions.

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

### First Use

Centered zero-data placeholder with a soft icon badge, clear guidance, and primary call-to-action.

````csharp
new EmptyState
{
    Icon = ArcIcons.Package,
    Title = "No projects yet",
    Description = "Projects keep your files, people and conversations in one place.",
    ActionLabel = "New project",
    OnAction = () => CreateProject(),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<EmptyState Icon="@ArcIcons.Package"
            Title="No projects yet"
            Description="Projects keep your files, people and conversations in one place."
            ActionLabel="New project"
            OnAction="CreateProject" />
````

### Zero Results

Provide custom button combinations via Actions when users need both a primary and secondary recovery path.

````csharp
new EmptyState
{
    Icon = ArcIcons.Search,
    Title = "No matching components",
    Description = "Try clearing your query or browsing all categories.",
    Actions =
    [
        new Button { Size = ControlSize.Small, Children = ["Reset filters"] },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<EmptyState Icon="@ArcIcons.Search"
            Title="No matching components"
            Description="Try clearing your query or browsing all categories."
            Actions="@recoveryActions" />

@code {
    NodeList recoveryActions =>
    [
        new Button { Size = ControlSize.Small, Children = ["Reset filters"], OnClick = _ => Reset() },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
    ];
}
````

## Related

- [Card](https://awaui.com/arc/components/card.md): Modular Arc surface container with Header, Title, Description, Content and Footer slots.
- [Metric card](https://awaui.com/arc/components/metric-card.md): KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- [Metric ticker](https://awaui.com/arc/components/metric-ticker.md): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.

## Source and validation

- `src/AwA.Arc.Primitives/Cards/EmptyState.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
