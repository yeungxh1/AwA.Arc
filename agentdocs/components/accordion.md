# Accordion

> Single or multi-open disclosure sections with rotating chevrons and clean dividers.

## Identity

- Kind: `component`
- Section / category: `Components` / `Expand`
- Class: `AwA.Arc.Accordion`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/accordion
- Canonical markdown: https://awaui.com/arc/components/accordion.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/accordion (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for stacked sections that users can expand independently or as a single-open group.

### Do not use this when
- Use tabs when exactly one peer panel should be visible and expandable-card for one rich card detail region.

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
new Accordion
{
    DefaultValue = "free-plan",
    Collapsible = true,
    Children =
    [
        new AccordionItem
        {
            Value = "free-plan",
            Title = "What is included in the free plan?",
            Children = ["Unlimited projects, three collaborators and a week of version history."],
        },
        new AccordionItem
        {
            Value = "change-plans",
            Title = "Can I change plans later?",
            Children = ["Yes. Plan changes apply immediately and the difference is prorated on your next invoice."],
        },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Accordion DefaultValue="free-plan" Collapsible="true" class="w-full max-w-xl">
    <AccordionItem Value="free-plan" Title="What is included in the free plan?">
        <text>Unlimited projects, three collaborators and a week of version history.</text>
    </AccordionItem>
    <AccordionItem Value="change-plans" Title="Can I change plans later?">
        <text>Yes. Plan changes apply immediately and the difference is prorated on your next invoice.</text>
    </AccordionItem>
    <AccordionItem Value="refunds" Title="How do refunds work?">
        <text>Annual plans can be refunded within 30 days.</text>
    </AccordionItem>
    <AccordionItem Value="nonprofits" Title="Do you offer discounts for nonprofits?">
        <text>Registered nonprofits and schools get 50% off every paid plan.</text>
    </AccordionItem>
</Accordion>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Collapsible` | `bool` | `true` | `set` | `configuration` | Allows closing the currently open item in single-open mode. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Multiple` | `bool` | `false` | `set` | `configuration` | Allows more than one AccordionItem to remain open at once. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current value controlled by the component. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured default values data consumed by the component. |
| `Values` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured values data consumed by the component. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked after values changes; inspect the delegate signature for the updated value or event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `AccordionItem`

Full type: `AwA.Arc.AccordionItem`

A collapsible section within an Accordion with rotating chevron and optional subtitle.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `""` | `set` | `configuration` | Primary title displayed by the component. |
| `Value` | `string` | `""` | `set` | `configuration` | Current value controlled by the component. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Vertically stacked disclosure sections supporting single or multiple open items.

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

Multi-item FAQ disclosure list with spring-driven height transitions, rotating chevrons, and hairline dividers.

````csharp
new Accordion
{
    DefaultValue = "free-plan",
    Collapsible = true,
    Children =
    [
        new AccordionItem
        {
            Value = "free-plan",
            Title = "What is included in the free plan?",
            Children = ["Unlimited projects, three collaborators and a week of version history."],
        },
        new AccordionItem
        {
            Value = "change-plans",
            Title = "Can I change plans later?",
            Children = ["Yes. Plan changes apply immediately and the difference is prorated on your next invoice."],
        },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Accordion DefaultValue="free-plan" Collapsible="true" class="w-full max-w-xl">
    <AccordionItem Value="free-plan" Title="What is included in the free plan?">
        <text>Unlimited projects, three collaborators and a week of version history.</text>
    </AccordionItem>
    <AccordionItem Value="change-plans" Title="Can I change plans later?">
        <text>Yes. Plan changes apply immediately and the difference is prorated on your next invoice.</text>
    </AccordionItem>
    <AccordionItem Value="refunds" Title="How do refunds work?">
        <text>Annual plans can be refunded within 30 days.</text>
    </AccordionItem>
    <AccordionItem Value="nonprofits" Title="Do you offer discounts for nonprofits?">
        <text>Registered nonprofits and schools get 50% off every paid plan.</text>
    </AccordionItem>
</Accordion>
````

### Multiple

Enable Multiple = true so users can keep several FAQ sections expanded simultaneously.

````csharp
new Accordion
{
    Multiple = true,
    DefaultValues = ["free-plan", "change-plans"],
    Children =
    [
        new AccordionItem { Value = "free-plan", Title = "What is included in the free plan?", Children = ["..."] },
        new AccordionItem { Value = "change-plans", Title = "Can I change plans later?", Children = ["..."] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Accordion Multiple="true" DefaultValues="@openKeys" class="w-full max-w-xl">
    <AccordionItem Value="free-plan" Title="What is included in the free plan?">
        <text>Unlimited projects, three collaborators and a week of version history.</text>
    </AccordionItem>
    <AccordionItem Value="change-plans" Title="Can I change plans later?">
        <text>Yes. Plan changes apply immediately and the difference is prorated.</text>
    </AccordionItem>
    <AccordionItem Value="enterprise" Title="Custom SSO agreement (disabled)" Disabled="true">
        <text>Managed directly by your account team.</text>
    </AccordionItem>
</Accordion>

@code {
    IReadOnlyList<string> openKeys => ["free-plan", "change-plans"];
}
````

## Related

- [Expandable card](https://awaui.com/arc/components/expandable-card.md): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](https://awaui.com/arc/components/expandable-text.md): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](https://awaui.com/arc/components/expandable-content.md): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](https://awaui.com/arc/components/scroll-area.md): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](https://awaui.com/arc/components/resizable-panels.md): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source and validation

- `src/AwA.Arc.Primitives/Expand/Accordion.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
