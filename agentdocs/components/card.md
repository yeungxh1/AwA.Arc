# Card

> Modular Arc surface container with Header, Title, Description, Content and Footer slots.

## Identity

- Kind: `component`
- Section / category: `Components` / `Cards`
- Class: `AwA.Arc.Card`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/card
- Canonical markdown: https://awaui.com/arc/components/card.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/card (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use as a semantic grouped surface with optional header, content, and footer regions.

### Do not use this when
- Do not use a card merely to add a border; use Div with Arc surface tokens when no card semantics are needed.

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
new Card
{
    Class = "w-full max-w-md",
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Weekly digest"] },
                new CardDescription { Children = ["Highlights from every team, every Friday."] },
            ],
        },
        new CardContent { Children = [bodyNode] },
        new CardFooter { Children = [new Button { Children = ["Deploy now"] }] },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Card class="w-full max-w-md">
    <CardHeader>
        <CardTitle>Weekly digest</CardTitle>
        <CardDescription>Highlights from every team, every Friday.</CardDescription>
    </CardHeader>
    <CardContent>
        <text class="text-sm text-secondary">Active release: v0.1.0-rc4</text>
    </CardContent>
    <CardFooter class="justify-end">
        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small">View logs</Button>
        <Button Size="@ControlSize.Small">Deploy now</Button>
    </CardFooter>
</Card>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Elevated` | `bool` | `false` | `set` | `configuration` | Applies bg-surface-raised and shadow-raised instead of resting chrome. |
| `Interactive` | `bool` | `false` | `set` | `configuration` | Enables pointer cursor and hover border/shadow transitions. |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Optional click handler; automatically enables interactive styling. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Modular CardHeader, CardTitle, CardDescription, CardContent, and CardFooter slots. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the card container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `CardContent`

Full type: `AwA.Arc.CardContent`

Main body slot of a Card.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Card body nodes (typically CardHeader, CardContent, CardFooter). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `CardDescription`

Full type: `AwA.Arc.CardDescription`

Supporting muted subtitle rendered inside a CardHeader.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Card body nodes (typically CardHeader, CardContent, CardFooter). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `CardFooter`

Full type: `AwA.Arc.CardFooter`

Footer action row of a Card.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Card body nodes (typically CardHeader, CardContent, CardFooter). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `CardHeader`

Full type: `AwA.Arc.CardHeader`

Header section of a Card.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Card body nodes (typically CardHeader, CardContent, CardFooter). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

### `CardTitle`

Full type: `AwA.Arc.CardTitle`

Title heading rendered inside a CardHeader.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Card body nodes (typically CardHeader, CardContent, CardFooter). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Arc rounded-panel surface container with optional elevation and interactive hover treatment.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Arc rounded-panel surface container with optional elevation and interactive hover treatment.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Status Updates

Modular Arc surface container composed with CardHeader, CardTitle, CardDescription, CardContent, and CardFooter.

````csharp
new Card
{
    Class = "w-full max-w-md",
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Weekly digest"] },
                new CardDescription { Children = ["Highlights from every team, every Friday."] },
            ],
        },
        new CardContent { Children = [bodyNode] },
        new CardFooter { Children = [new Button { Children = ["Deploy now"] }] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Card class="w-full max-w-md">
    <CardHeader>
        <CardTitle>Weekly digest</CardTitle>
        <CardDescription>Highlights from every team, every Friday.</CardDescription>
    </CardHeader>
    <CardContent>
        <text class="text-sm text-secondary">Active release: v0.1.0-rc4</text>
    </CardContent>
    <CardFooter class="justify-end">
        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small">View logs</Button>
        <Button Size="@ControlSize.Small">Deploy now</Button>
    </CardFooter>
</Card>
````

### Elevated & Interactive

Toggle Elevated for raised shadow hierarchy and Interactive (or OnClick) for clickable card surfaces.

````csharp
new Card { Elevated = true, Children = [header] };
new Card { Interactive = true, OnClick = _ => Select(), Children = [header] };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="grid w-full max-w-xl grid-cols-1 gap-4 sm:grid-cols-2">
    <Card Elevated="true">
        <CardHeader>
            <CardTitle>Elevated surface</CardTitle>
            <CardDescription>Uses bg-surface-raised and shadow-raised.</CardDescription>
        </CardHeader>
    </Card>
    <Card Interactive="true" @onclick="SelectCard">
        <CardHeader>
            <CardTitle>Interactive card</CardTitle>
            <CardDescription>Hover to see border emphasis.</CardDescription>
        </CardHeader>
    </Card>
</div>
````

## Related

- [Metric card](https://awaui.com/arc/components/metric-card.md): KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- [Metric ticker](https://awaui.com/arc/components/metric-ticker.md): Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.
- [Empty state](https://awaui.com/arc/components/empty-state.md): Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Source and validation

- `src/AwA.Arc.Primitives/Cards/Card.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
