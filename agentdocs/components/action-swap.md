# Action swap

> Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.ActionSwap`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/action-swap
- Canonical markdown: https://awaui.com/arc/components/action-swap.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/action-swap (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when one control cycles through related persistent states such as Follow/Following or Send/Sent.

### Do not use this when
- Use action-button for a one-shot commit, button for an unchanging label, and theme-switcher only for appearance switching.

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
new ActionSwap
{
    States =
    [
        new("send", "Send invite", ArcIcons.Send, ActionSwapTone.Accent),
        new("sent", "Sent", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: "Sending", HoldForMs: 1800),
    ],
    OnActionAsync = (next, _) => next.Id == "sent" ? Task.Delay(750) : null,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ActionSwap States="@_states" OnActionAsync="HandleSwapAsync" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string?` | `null` | `set` | `configuration` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `FailureLabel` | `string` | `"Try again"` | `set` | `configuration` | Label shown for 1.8s when OnActionAsync throws. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height preset: Small, Medium, or Large. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled active state Id. |
| `States` | `IReadOnlyList<ActionSwapItem>` | `[]` | `set` | `data` | Ordered list of states cycled on press. |
| `OnActionAsync` | `Func<ActionSwapItem, ActionSwapItem, Task>?` | `null` | `set` | `callback` | Optional async handler; returns Task to show 450ms+ working phase. |
| `ValueChanged` | `Action<string, ActionSwapItem>?` | `null` | `set` | `callback` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActionSwapItem` (record)

Descriptor for one state face inside an ActionSwap cycle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Tone` | `ActionSwapTone` | `` | Structured data supplied by the consuming application. |
| `PendingLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `HoldForMs` | `int` | `` | Numeric value supplied by the consuming application. |

### `ActionSwapTone` (enum)

Visual tone of an ActionSwapItem face.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` | Foreground fill with background text (default primary pill). |
| `Accent` | `` | `1` | Accent fill with accent-foreground text. |
| `Success` | `` | `2` | Success-tinted surface with success ink and optional stroke-draw check. |
| `Warning` | `` | `3` | Warning-tinted surface with warning ink. |
| `Quiet` | `` | `4` | Quiet bordered surface, typically for the already-active side of a toggle. |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

Arc multi-state morphing action button (e.g. Follow ↔ Following, Send → Sending → Sent): cycles through ordered States on press with P5 ArcSpringWidth, P4 TextMorph, P2 ArcBlurSwap icon transitions, P15 ArcStrokeDraw check, 450ms minimum async working phase (folding into a circular spinner when no PendingLabel is set), auto-advancing HoldForMs, and 1.8s failure feedback.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- Arc multi-state morphing action button (e.g.
- Follow ↔ Following, Send → Sending → Sent): cycles through ordered States on press with P5 ArcSpringWidth, P4 TextMorph, P2 ArcBlurSwap icon transitions, P15 ArcStrokeDraw check, 450ms minimum async working phase (folding into a circular spinner when no PendingLabel is set), auto-advancing HoldForMs, and 1.8s failure feedback.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Follow & Send Cycles

Morphs smoothly through ordered states with spring width, per-character TextMorph, async spinner fold, and auto-advancing confirmations.

````csharp
new ActionSwap
{
    States =
    [
        new("send", "Send invite", ArcIcons.Send, ActionSwapTone.Accent),
        new("sent", "Sent", ArcIcons.Check, ActionSwapTone.Success, PendingLabel: "Sending", HoldForMs: 1800),
    ],
    OnActionAsync = (next, _) => next.Id == "sent" ? Task.Delay(750) : null,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ActionSwap States="@_states" OnActionAsync="HandleSwapAsync" />
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](https://awaui.com/arc/components/button-group.md): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/ActionSwap.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
