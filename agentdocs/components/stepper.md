# Stepper

> Horizontal or vertical multi-step workflow indicator with completed, active and error states.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.Stepper`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/stepper
- Canonical markdown: https://awaui.com/arc/components/stepper.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/stepper (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need horizontal or vertical multi-step workflow indicator with completed, active and error states.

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
new Stepper
{
    ActiveIndex = step,
    OnStepClick = idx => step = idx,
    Steps =
    [
        new StepItem("Account", "Workspace details"),
        new StepItem("Tokens", "Accent & density"),
        new StepItem("Review", "Verify settings"),
        new StepItem("Launch", "Go live"),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Stepper ActiveIndex="@_step.Value"
         OnStepClick="idx => _step.Value = idx"
         Steps="@steps" />

@code {
    readonly State<int> _step = new(1);
    IReadOnlyList<StepItem> steps =>
    [
        new StepItem("Account", "Workspace details"),
        new StepItem("Tokens", "Accent & density"),
        new StepItem("Review", "Verify settings"),
        new StepItem("Launch", "Go live"),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveIndex` | `int` | `0` | `set` | `configuration` | Zero-based index of the current active step. |
| `Vertical` | `bool` | `false` | `set` | `configuration` | Switches layout from horizontal top rail to vertical timeline rail. |
| `Steps` | `IReadOnlyList<StepItem>?` | `null` | `set` | `data` | Ordered sequence of StepItem(Title, Description, Status). |
| `OnStepClick` | `Action<int>?` | `null` | `set` | `callback` | Makes step items interactive buttons and reports clicked indices. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `StepItem` (record)

Data model for a single step rendered by Stepper.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Status` | `StepStatus?` | `` | Structured data supplied by the consuming application. |
| `Icon` | `Node?` | `` | Optional custom icon node rendered inside the step indicator circle. |
| `IsDisabled` | `bool` | `` | When true, prevents clicking this step even when OnStepClick is set. |

### `StepStatus` (enum)

Completion state of an individual StepItem.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pending` | `` | `0` |  |
| `Active` | `` | `1` |  |
| `Completed` | `` | `2` |  |
| `Warning` | `` | `3` |  |
| `Skipped` | `` | `4` |  |
| `Error` | `` | `5` |  |

## Implementation notes

Horizontal or vertical multi-step progress indicator with numbered or checked circles and connector lines.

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

### Checkout

Interactive multi-step workflow indicator — click any step directly or advance with Back / Next.

````csharp
new Stepper
{
    ActiveIndex = step,
    OnStepClick = idx => step = idx,
    Steps =
    [
        new StepItem("Account", "Workspace details"),
        new StepItem("Tokens", "Accent & density"),
        new StepItem("Review", "Verify settings"),
        new StepItem("Launch", "Go live"),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Stepper ActiveIndex="@_step.Value"
         OnStepClick="idx => _step.Value = idx"
         Steps="@steps" />

@code {
    readonly State<int> _step = new(1);
    IReadOnlyList<StepItem> steps =>
    [
        new StepItem("Account", "Workspace details"),
        new StepItem("Tokens", "Accent & density"),
        new StepItem("Review", "Verify settings"),
        new StepItem("Launch", "Go live"),
    ];
}
````

### Vertical with Error

Set Vertical = true for narrow sidebars and override any StepItem.Status to highlight a failure.

````csharp
new Stepper
{
    Vertical = true,
    ActiveIndex = 2,
    Steps =
    [
        new StepItem("Compile binaries", "Completed in 4.2s"),
        new StepItem("Sign release bundle", "Certificate expired", StepStatus.Error),
        new StepItem("Publish artifacts", "Pending"),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Stepper Vertical="true" ActiveIndex="2" Steps="@releaseSteps" class="max-w-sm" />

@code {
    IReadOnlyList<StepItem> releaseSteps =>
    [
        new StepItem("Compile binaries", "Completed in 4.2s"),
        new StepItem("Run unit tests", "184 passed, 0 failed"),
        new StepItem("Sign release bundle", "Certificate expired", StepStatus.Error),
        new StepItem("Publish artifacts", "Pending"),
    ];
}
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](https://awaui.com/arc/components/onboarding-checklist.md): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/Stepper.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
