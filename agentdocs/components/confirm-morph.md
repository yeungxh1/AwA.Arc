# Confirm morph

> In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.ConfirmMorph`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/confirm-morph
- Canonical markdown: https://awaui.com/arc/components/confirm-morph.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/confirm-morph (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need in-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.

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
new ConfirmMorph
{
    Label = "Delete project",
    Prompt = "Delete project?",
    ConfirmMode = ConfirmMorphMode.Press,
    ConfirmAction = () => Task.Delay(650),
    UndoAction = () => Task.Delay(500),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ConfirmMorph Label="Delete project"
              Prompt="Delete project?"
              ConfirmMode="ConfirmMorphMode.Press" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | `set` | `configuration` | Text used for the cancel label. |
| `ConfirmLabel` | `string` | `"Delete"` | `set` | `configuration` | Text used for the confirm label. |
| `ConfirmMode` | `ConfirmMorphMode` | `Press` | `set` | `configuration` | Confirmation mode: Press, Hold, or Countdown. |
| `ConfirmTimeoutMs` | `int` | `6000` | `set` | `configuration` | Controls the confirm timeout ms setting. |
| `CountdownSeconds` | `int` | `3` | `set` | `configuration` | Controls the countdown seconds setting. |
| `DefaultState` | `ConfirmMorphState` | `ConfirmMorphState.Idle` | `set` | `configuration` | Selects the default state mode or option. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `DoneLabel` | `string` | `"Deleted"` | `set` | `configuration` | Text used for the done label. |
| `ErrorLabel` | `string` | `"Couldn't finish"` | `set` | `configuration` | Text used for the error label. |
| `HoldDurationMs` | `int` | `1000` | `set` | `configuration` | Controls the hold duration ms setting. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `Label` | `string` | `"Delete project"` | `set` | `configuration` | Resting trigger label. |
| `PendingLabel` | `string` | `"Deleting"` | `set` | `configuration` | Text used for the pending label. |
| `Prompt` | `string?` | `null` | `set` | `configuration` | Inline question shown in Confirming state; defaults to Label + '?'. |
| `ResultTimeoutMs` | `int` | `5000` | `set` | `configuration` | Controls the result timeout ms setting. |
| `RetryLabel` | `string` | `"Retry"` | `set` | `configuration` | Text used for the retry label. |
| `State` | `ConfirmMorphState?` | `null` | `set` | `configuration` | Controls the state setting. |
| `Tone` | `ConfirmMorphTone` | `Danger` | `set` | `configuration` | Danger or Neutral tone for the confirmation button. |
| `UndoLabel` | `string` | `"Undo"` | `set` | `configuration` | Text used for the undo label. |
| `UndoingLabel` | `string` | `"Restoring"` | `set` | `configuration` | Text used for the undoing label. |
| `ConfirmAction` | `Func<Task>?` | `null` | `set` | `callback` | Async action showing Pending spinner before Done/Error. |
| `OnCancel` | `Action?` | `null` | `set` | `callback` | Invoked when the cancel event occurs; inspect the delegate signature for its event payload. |
| `OnConfirm` | `Action?` | `null` | `set` | `callback` | Invoked when the confirm event occurs; inspect the delegate signature for its event payload. |
| `OnUndo` | `Action?` | `null` | `set` | `callback` | Invoked when the undo event occurs; inspect the delegate signature for its event payload. |
| `StateChanged` | `Action<ConfirmMorphState>?` | `null` | `set` | `callback` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `UndoAction` | `Func<Task>?` | `null` | `set` | `callback` | Optional async Undo action displayed on Done face. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ConfirmMorphMode` (enum)

Confirmation interaction mode for ConfirmMorph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Press` | `` | `0` | Single click on Confirm (after 280ms arming delay). |
| `Hold` | `` | `1` | Press and hold Confirm until its edge-inverted fill sweeps to 100%. |
| `Countdown` | `` | `2` | Press Confirm to start a short cancellable countdown. |

### `ConfirmMorphState` (enum)

Lifecycle phase of a ConfirmMorph confirmation pill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Confirming` | `` | `1` |  |
| `Pending` | `` | `2` |  |
| `Done` | `` | `3` |  |
| `Error` | `` | `4` |  |

### `ConfirmMorphTone` (enum)

Semantic tone for the ConfirmMorph confirmation button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Danger` | `` | `0` |  |
| `Neutral` | `` | `1` |  |

## Implementation notes

Arc in-place confirmation pill: morphs smoothly in width (Morph growing, Smooth shrinking) through Idle → Confirming (Press / Hold / Countdown) → Pending → Done (with optional Undo) or Error (with Retry), featuring a 280ms arming delay, hover-pausable timeouts, staggered blur-swap faces, and P15 ArcStrokeDraw completion check.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Arc in-place confirmation pill: morphs smoothly in width (Morph growing, Smooth shrinking) through Idle → Confirming (Press / Hold / Countdown) → Pending → Done (with optional Undo) or Error (with Retry), featuring a 280ms arming delay, hover-pausable timeouts, staggered blur-swap faces, and P15 ArcStrokeDraw completion check.

## Responsive and platform behavior

- In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- Arc in-place confirmation pill: morphs smoothly in width (Morph growing, Smooth shrinking) through Idle → Confirming (Press / Hold / Countdown) → Pending → Done (with optional Undo) or Error (with Retry), featuring a 280ms arming delay, hover-pausable timeouts, staggered blur-swap faces, and P15 ArcStrokeDraw completion check.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Press, Hold & Countdown

Danger confirmation pill that morphs in place without a modal dialog, supporting one-tap confirm with 280ms arming guard, hold-to-fill, and cancellable countdown with Undo.

````csharp
new ConfirmMorph
{
    Label = "Delete project",
    Prompt = "Delete project?",
    ConfirmMode = ConfirmMorphMode.Press,
    ConfirmAction = () => Task.Delay(650),
    UndoAction = () => Task.Delay(500),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ConfirmMorph Label="Delete project"
              Prompt="Delete project?"
              ConfirmMode="ConfirmMorphMode.Press" />
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](https://awaui.com/arc/components/button-group.md): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/ConfirmMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
