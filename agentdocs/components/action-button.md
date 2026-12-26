# Action button

> Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.ActionButton`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/action-button
- Canonical markdown: https://awaui.com/arc/components/action-button.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/action-button (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for a single async commit such as Save, Publish, or Submit when pending and success feedback belongs on the button.
- Use when the button should reset itself after the success acknowledgement.

### Do not use this when
- Use button with IsLoading for plain submits that do not need a success state.
- Use action-swap when the control remains in a persistent alternate state.
- Use hold-to-confirm when the operation is destructive.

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
new ActionButton
{
    Label = "Deploy release",
    LoadingLabel = "Deploying...",
    SuccessLabel = "Deployed",
    Icon = ArcIcons.Send,
    OnActionAsync = () => Task.Delay(850),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ActionButton Label="Deploy release"
              LoadingLabel="Deploying..."
              SuccessLabel="Deployed"
              Icon="ArcIcons.Send"
              OnActionAsync="() => Task.Delay(850)" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultState` | `ActionButtonState` | `ActionButtonState.Idle` | `set` | `configuration` | Selects the default state mode or option. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `ErrorLabel` | `string?` | `null` | `set` | `configuration` | Text paired with an alert glyph when the action throws. |
| `FeedbackDurationMs` | `int` | `1600` | `set` | `configuration` | Milliseconds to show success/error feedback before resetting to Idle. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon rendered by the control. |
| `Label` | `string?` | `null` | `set` | `configuration` | Idle label displayed before activation. |
| `LoadingLabel` | `string?` | `null` | `set` | `configuration` | Text displayed while OnActionAsync is awaiting completion. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Selects the component size and spacing scale. |
| `State` | `ActionButtonState?` | `null` | `set` | `configuration` | Controls the state setting. |
| `SuccessLabel` | `string?` | `null` | `set` | `configuration` | Text paired with a check glyph after completion. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | `set` | `configuration` | Selects the visual or behavioral variant exposed by the component. |
| `OnAction` | `Action?` | `null` | `set` | `callback` | Invoked when the control's primary action is triggered. |
| `OnActionAsync` | `Func<Task>?` | `null` | `set` | `callback` | Asynchronous action driving loading -> success/error transitions. |
| `StateChanged` | `Action<ActionButtonState>?` | `null` | `set` | `callback` | Invoked after state changes; inspect the delegate signature for the updated value or event payload. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActionButtonState` (enum)

Execution feedback state for ActionButton.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Loading` | `` | `1` |  |
| `Success` | `` | `2` |  |
| `Error` | `` | `3` |  |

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

Arc asynchronous action button with P4 per-character TextMorph, P5 ArcSpringWidth morphing, directional arrow/glyph swap (ArcBlurSwap), and P15 ArcStrokeDraw check.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- Arc asynchronous action button with P4 per-character TextMorph, P5 ArcSpringWidth morphing, directional arrow/glyph swap (ArcBlurSwap), and P15 ArcStrokeDraw check.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.
- Return or wire the real asynchronous operation instead of faking success with a timer in production code.

## Examples

### Default

A submit button that shows work on itself: a pending label and spinner while running, a success check, or an error state before returning to idle.

````csharp
new ActionButton
{
    Label = "Deploy release",
    LoadingLabel = "Deploying...",
    SuccessLabel = "Deployed",
    Icon = ArcIcons.Send,
    OnActionAsync = () => Task.Delay(850),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ActionButton Label="Deploy release"
              LoadingLabel="Deploying..."
              SuccessLabel="Deployed"
              Icon="ArcIcons.Send"
              OnActionAsync="() => Task.Delay(850)" />
````

### Labels & Sizes

Custom pending and success labels across Small, Medium, and Large heights.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new ActionButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, Icon = ArcIcons.RefreshCw, Label = "Refresh", SuccessLabel = "Fresh", OnAction = RefreshCache },
        new ActionButton { Size = ControlSize.Medium, Variant = ButtonVariant.Secondary, Icon = ArcIcons.Download, Label = "Export CSV", SuccessLabel = "Exported", OnAction = ExportCsv },
        new ActionButton { Size = ControlSize.Large, Variant = ButtonVariant.Primary, Icon = ArcIcons.Sparkles, Label = "Publish build", LoadingLabel = "Publishing...", SuccessLabel = "Published", OnActionAsync = PublishAsync },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <ActionButton Size="ControlSize.Small" Variant="ButtonVariant.Secondary" Icon="ArcIcons.RefreshCw" Label="Refresh" SuccessLabel="Fresh" OnAction="RefreshCache" />
    <ActionButton Variant="ButtonVariant.Secondary" Icon="ArcIcons.Download" Label="Export CSV" SuccessLabel="Exported" OnAction="ExportCsv" />
    <ActionButton Size="ControlSize.Large" Icon="ArcIcons.Sparkles" Label="Publish build" LoadingLabel="Publishing..." SuccessLabel="Published" OnActionAsync="PublishAsync" />
</div>
````

### Disabled

Prevents triggering the async lifecycle while disabled.

````csharp
new ActionButton { Label = "Save", Disabled = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<ActionButton Label="Save" Disabled="true" />
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.
- [Button group](https://awaui.com/arc/components/button-group.md): Joins related buttons along a horizontal or vertical seam with merged corner radii and gliding hover highlight.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/ActionButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
