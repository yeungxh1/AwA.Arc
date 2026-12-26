# Wizard

> Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.Wizard`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/wizard
- Canonical markdown: https://awaui.com/arc/components/wizard.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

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
new Wizard
{
    Steps =
    [
        new("details", "Details", () => new Text("Enter workspace details"))
        {
            Validate = () => string.IsNullOrWhiteSpace(name) ? "Name is required." : null,
        },
        new("extras", "Optional extras", () => new Text("Configure notifications"))
        {
            CanSkip = true,
        },
        new("confirm", "Confirm", () => new Text("Review and submit")),
    ],
    OnFinishAsync = async ct => new WizardSubmitResult(true),
    CompletedContent = new Text("Workspace provisioned."),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveIndex` | `int?` | `null` | `set` | `configuration` | Controlled active step index. |
| `AllowStepClick` | `bool` | `true` | `set` | `configuration` | Allows clicking steps in the Stepper to navigate directly (subject to Linear and IsLocked). |
| `AriaLabel` | `string` | `"Wizard"` | `set` | `configuration` | Accessible label for the wizard region. |
| `BackLabel` | `string` | `"Back"` | `set` | `configuration` | Text used for the back label. |
| `CancelLabel` | `string` | `"Cancel"` | `set` | `configuration` | Text used for the cancel label. |
| `CancelOperationLabel` | `string` | `"Cancel operation"` | `set` | `configuration` | Text used for the cancel operation label. |
| `DefaultActiveIndex` | `int` | `0` | `set` | `configuration` | Initial step index when uncontrolled. |
| `FinishLabel` | `string` | `"Finish"` | `set` | `configuration` | Text used for the finish label. |
| `Linear` | `bool` | `true` | `set` | `configuration` | When true, prevents jumping forward via step clicks to unvisited steps. |
| `NextLabel` | `string` | `"Next"` | `set` | `configuration` | Text used for the next label. |
| `ShowCancelButton` | `bool` | `true` | `set` | `configuration` | Shows the Cancel button in the action bar (default true). |
| `ShowSkipButton` | `bool` | `true` | `set` | `configuration` | When true, shows the Skip button whenever the current step allows skipping. |
| `SkipLabel` | `string` | `"Skip"` | `set` | `configuration` | Text used for the skip label. |
| `SubmittingLabel` | `string` | `"Submitting..."` | `set` | `configuration` | Text used for the submitting label. |
| `ValidatingLabel` | `string` | `"Validating..."` | `set` | `configuration` | Text used for the validating label. |
| `Vertical` | `bool` | `false` | `set` | `configuration` | Lays out the wrapped Stepper and step panel side-by-side when true. |
| `Steps` | `IReadOnlyList<WizardStep>` | `[]` | `set` | `data` | Ordered step definitions with content factory, validation, and skip/lock flags. |
| `CompletedContent` | `Node?` | `null` | `set` | `slot` | Optional completion view shown after OnFinishAsync succeeds. |
| `FooterExtra` | `Node?` | `null` | `set` | `slot` | Optional extra node rendered on the left side of the footer bar. |
| `Header` | `Node?` | `null` | `set` | `slot` | Optional header content rendered above the stepper. |
| `ActiveIndexChanged` | `Action<int>?` | `null` | `set` | `callback` | Callback invoked when the active step index changes. |
| `OnCancel` | `Action?` | `null` | `set` | `callback` | Optional callback invoked when Cancel is pressed (after aborting any in-flight operation). |
| `OnFinish` | `Action?` | `null` | `set` | `callback` | Optional sync callback invoked after finishing successfully. |
| `OnFinishAsync` | `Func<CancellationToken, Task<WizardSubmitResult>>?` | `null` | `set` | `callback` | Final async submission handler. |
| `OnReady` | `Action<Wizard>?` | `null` | `set` | `callback` | Optional callback invoked once mounted and ready. |
| `OnStepChanged` | `Action<int, int>?` | `null` | `set` | `callback` | Optional callback invoked with (previousIndex, nextIndex) whenever the step changes. |
| `OnStepSkipped` | `Action<int>?` | `null` | `set` | `callback` | Raised when the user skips an optional step. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentError` | `string?` | `not extracted` | `get` | `read-only` | Read-only current error state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current index state exposed by the component. |
| `CurrentState` | `WizardState` | `Idle` | `get` | `read-only` | Idle, Validating, Submitting, Error, or Completed. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `WizardState` (enum)

Execution state of a Wizard orchestration lifecycle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Validating` | `` | `1` |  |
| `Submitting` | `` | `2` |  |
| `Error` | `` | `3` |  |
| `Completed` | `` | `4` |  |

### `WizardStep` (class)

Step definition for Wizard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the step. |
| `Title` | `string` | `` | Step display title. |
| `Description` | `string?` | `` | Optional subtitle shown below the title in Stepper. |
| `Icon` | `Node?` | `` | Optional custom icon node passed to Icon. |
| `HasWarning` | `bool` | `` | When true, displays a warning indicator until resolved or overridden. |
| `CanSkip` | `bool` | `` | Allows skipping this step without running validation. |
| `IsLocked` | `bool` | `` | When true, prevents entering or jumping to this step until unlocked. |
| `Content` | `Func<Node>` | `` | Render factory for the step body content. |
| `Validate` | `Func<string>?` | `` | Optional synchronous validator returning an error message, or null when valid. |
| `ValidateAsync` | `Func<CancellationToken, Task<string>>?` | `` | Optional asynchronous validator returning an error message, or null when valid. |
| `OnEnter` | `Action?` | `` | Optional callback invoked when entering the step. |
| `OnLeave` | `Action?` | `` | Optional callback invoked when leaving the step. |

### `WizardSubmitResult` (record)

Outcome returned by OnFinishAsync.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ErrorMessage` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Multi-step workflow orchestrator wrapping Stepper with step skipping, locking, Back/Next/Finish/Cancel actions, sync and async per-step validation with cancellation, and final async submit lifecycle.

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

## Examples

### Multi-step workflow wizard

Orchestrates Stepper navigation with per-step sync/async validation, optional skippable steps, locking, and final async submission.

````csharp
new Wizard
{
    Steps =
    [
        new("details", "Details", () => new Text("Enter workspace details"))
        {
            Validate = () => string.IsNullOrWhiteSpace(name) ? "Name is required." : null,
        },
        new("extras", "Optional extras", () => new Text("Configure notifications"))
        {
            CanSkip = true,
        },
        new("confirm", "Confirm", () => new Text("Review and submit")),
    ],
    OnFinishAsync = async ct => new WizardSubmitResult(true),
    CompletedContent = new Text("Workspace provisioned."),
};
````

### ChineseCurrencyFormatter helper

Zero-reflection RMB uppercase currency converter used alongside RecordEditor totals and MoneyInput.

````csharp
using AwA.Arc;

string text = ChineseCurrencyFormatter.Format(1234.56m);
// -> "壹仟贰佰叁拾肆元伍角陆分"

string zero = ChineseCurrencyFormatter.Format(-0.001m);
// -> "零元整"

string negative = ChineseCurrencyFormatter.Format(-123.45m, includeCurrencyPrefix: true);
// -> "人民币负壹佰贰拾叁元肆角伍分"
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Onboarding checklist](https://awaui.com/arc/components/onboarding-checklist.md): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/Wizard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
