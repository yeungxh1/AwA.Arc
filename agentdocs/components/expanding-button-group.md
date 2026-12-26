# Expanding button group

> Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.ExpandingButtonGroup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/expanding-button-group
- Canonical markdown: https://awaui.com/arc/components/expanding-button-group.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/expanding-button-group (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.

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
new ExpandingButtonGroup
{
    Label = "Message actions",
    DefaultExpandedId = "reply",
    Items =
    [
        new("reply", "Reply", ArcIcons.Reply, DoneLabel: "Replied"),
        new("copy", "Copy", ArcIcons.Copy, DoneLabel: "Copied"),
        new("archive", "Archive", ArcIcons.Archive, DoneLabel: "Archived"),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ExpandingButtonGroup Label="Message actions"
                      DefaultExpandedId="reply"
                      Items="@_items" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ConfirmDurationMs` | `int` | `1400` | `set` | `configuration` | Milliseconds the in-place check + DoneLabel stay visible. |
| `DefaultExpandedId` | `string?` | `null` | `set` | `configuration` | Item id expanded at rest; defaults to first enabled item. |
| `Label` | `string` | `"Actions"` | `set` | `configuration` | Visible label text rendered by the control. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Small (28px) or Medium (36px) pill height. |
| `Items` | `IReadOnlyList<ExpandingButtonItem>` | `[]` | `set` | `data` | Icon actions with optional DoneLabel and async handlers. |
| `OnAction` | `Action<ExpandingButtonItem>?` | `null` | `set` | `callback` | Callback raised when an item is activated. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `ExpandingButtonItem` (record)

Descriptor for one expandable action inside an ExpandingButtonGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument` | `` | Structured data supplied by the consuming application. |
| `OnSelect` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnSelectAsync` | `Func<Task<bool>>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `IsDanger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Arc compact pill of icon actions where the pointed or focused item expands smoothly on a P5 Morph width spring to reveal its label while neighbors glide aside, and actions confirm in place with a P15 ArcStrokeDraw check and past-tense DoneLabel.

## Accessibility and interaction

- Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.
- Arc compact pill of icon actions where the pointed or focused item expands smoothly on a P5 Morph width spring to reveal its label while neighbors glide aside, and actions confirm in place with a P15 ArcStrokeDraw check and past-tense DoneLabel.

## Motion

- Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.
- Arc compact pill of icon actions where the pointed or focused item expands smoothly on a P5 Morph width spring to reveal its label while neighbors glide aside, and actions confirm in place with a P15 ArcStrokeDraw check and past-tense DoneLabel.

## Responsive and platform behavior

- Compact icon pill where the hovered or focused action expands its label on a morph spring and confirms in place.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Message & File Actions

Hover or focus an icon to glide its label open on a Morph spring while neighbors slide aside; click to confirm in place with an animated check.

````csharp
new ExpandingButtonGroup
{
    Label = "Message actions",
    DefaultExpandedId = "reply",
    Items =
    [
        new("reply", "Reply", ArcIcons.Reply, DoneLabel: "Replied"),
        new("copy", "Copy", ArcIcons.Copy, DoneLabel: "Copied"),
        new("archive", "Archive", ArcIcons.Archive, DoneLabel: "Archived"),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ExpandingButtonGroup Label="Message actions"
                      DefaultExpandedId="reply"
                      Items="@_items" />
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/ExpandingButtonGroup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
