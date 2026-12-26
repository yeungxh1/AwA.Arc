# Tabs

> Pill and Line tab strips coordinating active triggers and tab panels.

## Identity

- Kind: `component`
- Section / category: `Components` / `Navigation`
- Class: `AwA.Arc.Tabs`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/tabs
- Canonical markdown: https://awaui.com/arc/components/tabs.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/tabs (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use to switch between a small number of peer panels within the same page or card.

### Do not use this when
- Use navigation components for moving between different pages, and accordion for independently expandable stacked sections.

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
new Tabs
{
    DefaultValue = "overview",
    Variant = TabsVariant.Pill,
    Children =
    [
        new TabsList
        {
            Children =
            [
                new TabsTrigger { Value = "overview", Icon = ArcIcons.LayoutGrid, Children = ["Overview"] },
                new TabsTrigger { Value = "activity", Icon = ArcIcons.Activity, Children = ["Activity"] },
                new TabsTrigger { Value = "settings", Icon = ArcIcons.Settings, Children = ["Settings"] },
            ],
        },
        new TabsContent { Value = "overview", Children = [new Text("Revenue is up 12% this quarter.")] },
        new TabsContent { Value = "activity", Children = [new Text("Maya merged Billing v2 · 2h ago")] },
        new TabsContent { Value = "settings", Children = [new Text("Workspace settings")] },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Tabs DefaultValue="overview" Variant="@TabsVariant.Pill" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="overview" Icon="@ArcIcons.LayoutGrid">Overview</TabsTrigger>
        <TabsTrigger Value="activity" Icon="@ArcIcons.Activity">Activity</TabsTrigger>
        <TabsTrigger Value="settings" Icon="@ArcIcons.Settings">Settings</TabsTrigger>
    </TabsList>
    <TabsContent Value="overview">
        <text>Revenue is up 12% this quarter.</text>
    </TabsContent>
    <TabsContent Value="activity">
        <text>Maya merged "Billing v2" · 2h ago</text>
    </TabsContent>
    <TabsContent Value="settings">
        <text>Workspace name, members and billing live here.</text>
    </TabsContent>
</Tabs>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | `set` | `configuration` | Initial value used before the host application or user changes it. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `Variant` | `TabsVariant` | `TabsVariant.Pill` | `set` | `configuration` | Visual style of the tab strip (Pill or Line). |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback fired whenever the active tab changes. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `TabsContent`

Full type: `AwA.Arc.TabsContent`

Content panel displayed when its Value matches the active Tabs selection.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ForceMount` | `bool` | `false` | `set` | `configuration` | Controls the force mount behavior or state. |
| `Value` | `string` | `""` | `set` | `configuration` | Current value controlled by the component. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `TabsList`

Full type: `AwA.Arc.TabsList`

Horizontal strip containing TabsTrigger buttons.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `TabsTrigger`

Full type: `AwA.Arc.TabsTrigger`

Selectable tab button inside a TabsList.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `Value` | `string` | `""` | `set` | `configuration` | Current value controlled by the component. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TabsVariant` (enum)

Visual style for Tabs triggers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pill` | `` | `0` | Segmented pill container with elevated active trigger. |
| `Line` | `` | `1` | Minimal bottom-bordered tab strip with accent underline. |

## Implementation notes

Tab container coordinating active selection across TabsTrigger and TabsContent.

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

### Default

Sliding-indicator tab bar coordinating active triggers and blur-swapped tab panels across Pill and Line variants.

````csharp
new Tabs
{
    DefaultValue = "overview",
    Variant = TabsVariant.Pill,
    Children =
    [
        new TabsList
        {
            Children =
            [
                new TabsTrigger { Value = "overview", Icon = ArcIcons.LayoutGrid, Children = ["Overview"] },
                new TabsTrigger { Value = "activity", Icon = ArcIcons.Activity, Children = ["Activity"] },
                new TabsTrigger { Value = "settings", Icon = ArcIcons.Settings, Children = ["Settings"] },
            ],
        },
        new TabsContent { Value = "overview", Children = [new Text("Revenue is up 12% this quarter.")] },
        new TabsContent { Value = "activity", Children = [new Text("Maya merged Billing v2 · 2h ago")] },
        new TabsContent { Value = "settings", Children = [new Text("Workspace settings")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Tabs DefaultValue="overview" Variant="@TabsVariant.Pill" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="overview" Icon="@ArcIcons.LayoutGrid">Overview</TabsTrigger>
        <TabsTrigger Value="activity" Icon="@ArcIcons.Activity">Activity</TabsTrigger>
        <TabsTrigger Value="settings" Icon="@ArcIcons.Settings">Settings</TabsTrigger>
    </TabsList>
    <TabsContent Value="overview">
        <text>Revenue is up 12% this quarter.</text>
    </TabsContent>
    <TabsContent Value="activity">
        <text>Maya merged "Billing v2" · 2h ago</text>
    </TabsContent>
    <TabsContent Value="settings">
        <text>Workspace name, members and billing live here.</text>
    </TabsContent>
</Tabs>
````

### Line Variant

Minimal bottom-bordered tab strip with a gliding accent underline indicator for page-level sections.

````csharp
new Tabs
{
    DefaultValue = "tokens",
    Variant = TabsVariant.Line,
    Children =
    [
        new TabsList
        {
            Children =
            [
                new TabsTrigger { Value = "tokens", Children = ["Tokens"] },
                new TabsTrigger { Value = "motion", Children = ["Motion"] },
                new TabsTrigger { Value = "legacy", Disabled = true, Children = ["Deprecated"] },
            ],
        },
        new TabsContent { Value = "tokens", Children = [new Text("Token overview")] },
        new TabsContent { Value = "motion", Children = [new Text("Motion overview")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Tabs DefaultValue="tokens" Variant="@TabsVariant.Line" class="w-full max-w-lg">
    <TabsList>
        <TabsTrigger Value="tokens">Tokens</TabsTrigger>
        <TabsTrigger Value="motion">Motion</TabsTrigger>
        <TabsTrigger Value="legacy" Disabled="true">Deprecated</TabsTrigger>
    </TabsList>
    <TabsContent Value="tokens">
        <text>Semantic OKLCH ramps adapt automatically between light and dark appearances.</text>
    </TabsContent>
    <TabsContent Value="motion">
        <text>Physical spring presets respect ArcMotionLevel (Full, Reduced, Off).</text>
    </TabsContent>
</Tabs>
````

## Related

- [Fluid tab control](https://awaui.com/arc/components/fluid-tab-control.md): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Breadcrumb](https://awaui.com/arc/components/breadcrumb.md): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](https://awaui.com/arc/components/pagination.md): Smart page selector with ellipsis collapsing and prev/next navigation.
- [Mega menu morph](https://awaui.com/arc/components/mega-menu-morph.md): Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

## Source and validation

- `src/AwA.Arc.Primitives/Navigation/Tabs.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
