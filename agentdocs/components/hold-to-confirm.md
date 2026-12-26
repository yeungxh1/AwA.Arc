# Hold to confirm

> Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.

## Identity

- Kind: `component`
- Section / category: `Components` / `Gestures`
- Class: `AwA.Arc.HoldToConfirm`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/hold-to-confirm
- Canonical markdown: https://awaui.com/arc/components/hold-to-confirm.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/hold-to-confirm (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.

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
new HoldToConfirm
{
    Label = "Hold to delete project",
    ConfirmingLabel = "Keep holding...",
    ConfirmedLabel = "Deleted",
    HoldDurationMs = 1000,
    Variant = ButtonVariant.Danger,
    OnConfirm = () => toasts.Show("Confirmed", "Project removed.", ToastTone.Danger),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<HoldToConfirm Label="Hold to delete project"
               ConfirmingLabel="Keep holding..."
               ConfirmedLabel="Deleted"
               HoldDurationMs="1000"
               Variant="ButtonVariant.Danger"
               OnConfirm="DeleteProject" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ConfirmedLabel` | `string?` | `null` | `set` | `configuration` | Optional label paired with a check icon upon completion. |
| `ConfirmingLabel` | `string?` | `null` | `set` | `configuration` | Optional label shown while progress is filling. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `HoldDurationMs` | `int` | `900` | `set` | `configuration` | Required continuous press duration in milliseconds. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `Label` | `string` | `"Hold to confirm"` | `set` | `configuration` | Idle label before the user starts pressing. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Selects the component size and spacing scale. |
| `Variant` | `ButtonVariant` | `Danger` | `set` | `configuration` | Button and progress fill styling variant. |
| `OnConfirm` | `Action?` | `null` | `set` | `callback` | Invoked once the hold gesture reaches 100%. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ButtonVariant` (enum)

Visual hierarchy of an Arc Button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Primary` | `` | `0` |  |
| `Secondary` | `` | `1` |  |
| `Ghost` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Text` | `` | `4` |  |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

P22 + P29 press-and-hold confirmation button: sweeps a solid edge-inverted fill layer across the label over HoldDurationMs, springs smoothly back on early release via MotionValue, and morphs to an ArcStrokeDraw check + blur-swapped confirmation label on completion.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- P22 + P29 press-and-hold confirmation button: sweeps a solid edge-inverted fill layer across the label over HoldDurationMs, springs smoothly back on early release via MotionValue, and morphs to an ArcStrokeDraw check + blur-swapped confirmation label on completion.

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

Confirm a destructive action by pressing and holding to sweep the progress fill to 100%; releasing early cancels safely.

````csharp
new HoldToConfirm
{
    Label = "Hold to delete project",
    ConfirmingLabel = "Keep holding...",
    ConfirmedLabel = "Deleted",
    HoldDurationMs = 1000,
    Variant = ButtonVariant.Danger,
    OnConfirm = () => toasts.Show("Confirmed", "Project removed.", ToastTone.Danger),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<HoldToConfirm Label="Hold to delete project"
               ConfirmingLabel="Keep holding..."
               ConfirmedLabel="Deleted"
               HoldDurationMs="1000"
               Variant="ButtonVariant.Danger"
               OnConfirm="DeleteProject" />
````

### Variants & Disabled

Compare Danger, Secondary, and Primary hold variants, longer durations, and disabled state.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new HoldToConfirm { Label = "Hold to delete", ConfirmedLabel = "Deleted", Variant = ButtonVariant.Danger },
        new HoldToConfirm { Label = "Hold to archive", ConfirmedLabel = "Archived", Variant = ButtonVariant.Secondary },
        new HoldToConfirm { Label = "Hold 2s to revoke", HoldDurationMs = 2000, ConfirmedLabel = "Revoked", Variant = ButtonVariant.Danger },
        new HoldToConfirm { Label = "Hold to delete", Disabled = true },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <HoldToConfirm Label="Hold to delete" ConfirmedLabel="Deleted" Variant="ButtonVariant.Danger" />
    <HoldToConfirm Label="Hold to archive" ConfirmedLabel="Archived" Variant="ButtonVariant.Secondary" />
    <HoldToConfirm Label="Hold 2s to revoke" HoldDurationMs="2000" ConfirmedLabel="Revoked" />
    <HoldToConfirm Label="Hold to delete" Disabled="true" />
</div>
````

## Related

- [Reactions](https://awaui.com/arc/components/reactions.md): Pill reaction counters that toggle active accent state and update counts interactively.
- [Swipe actions](https://awaui.com/arc/components/swipe-actions.md): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Card stack](https://awaui.com/arc/components/card-stack.md): Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Source and validation

- `src/AwA.Arc.Primitives/Gestures/HoldToConfirm.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
