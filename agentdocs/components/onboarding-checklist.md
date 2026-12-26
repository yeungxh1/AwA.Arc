# Onboarding checklist

> Collapsible onboarding progress card with ProgressRing and interactive steps.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.OnboardingChecklist`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/onboarding-checklist
- Canonical markdown: https://awaui.com/arc/components/onboarding-checklist.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/onboarding-checklist (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need collapsible onboarding progress card with ProgressRing and interactive steps.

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
new OnboardingChecklist
{
    Title = "Launch your workspace",
    DoneTitle = "You’re all set",
    GroupCompleted = true,
    Steps = setupSteps,
    CompletedChanged = done => UpdateProgress(done),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CompletedMessage` | `string` | `"All set! You completed every onboarding step."` | `set` | `configuration` | Message shown in the completion banner when all steps are completed. |
| `DefaultCollapsed` | `bool` | `false` | `set` | `configuration` | Starts the checklist collapsed when true. |
| `Dismissible` | `bool` | `false` | `set` | `configuration` | Shows a dismiss button in the header when true. |
| `DoneTitle` | `string` | `"You’re all set"` | `set` | `configuration` | Heading shown once every step is completed (when UseDoneTitle is enabled). |
| `GroupCompleted` | `bool` | `true` | `set` | `configuration` | When true (default, matching `TKCode.Arc`), settled completed steps fold into a collapsible `N completed` disclosure row so open steps stay focused. |
| `IsHidden` | `bool?` | `null` | `set` | `configuration` | Controlled hidden/collapsed state (matches `TKCode.Arc` `IsHidden`). Overrides internal collapse state when non-null. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override. |
| `SettleDelayMs` | `int` | `720` | `set` | `configuration` | Delay in milliseconds a checked step stays visible (struck through) before folding into the completed row. Defaults to 720ms (matching `TKCode.Arc`). Set to 0 to settle immediately. |
| `Strings` | `OnboardingChecklistStrings` | `Default` | `set` | `configuration` | Localizable visible and screen-reader labels and format strings. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Optional subtitle shown beneath the title. When null, displays the live completion counter. |
| `Title` | `string` | `"Get started"` | `set` | `configuration` | Heading shown while steps remain. |
| `UseDoneTitle` | `bool` | `true` | `set` | `configuration` | When true, swaps the header title to DoneTitle once all steps are complete. |
| `CompletedIds` | `IReadOnlyCollection<string>?` | `null` | `set` | `data` | Controlled set of completed step IDs. When null, completion state is managed internally. |
| `Steps` | `IReadOnlyList<OnboardingStep>` | `[]` | `set` | `data` | Ordered onboarding steps with optional Description, ActionLabel, EstimatedTime, OnAction, and AsyncAction. |
| `CompletedChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked with the ordered list of completed step IDs whenever completion changes through user interaction. |
| `HiddenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when a user toggles visibility of the checklist body. |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Invoked when the user dismisses the checklist. |
| `OnReady` | `Action<OnboardingChecklist>?` | `null` | `set` | `callback` | Optional lifecycle hook invoked once the checklist is mounted. |
| `StepAction` | `Action<OnboardingStep>?` | `null` | `set` | `callback` | Invoked when a step's inline CTA button is clicked. |
| `StepToggled` | `Action<string, bool>?` | `null` | `set` | `callback` | Invoked when any step's completion state is toggled. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CompletedStepIds` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only completed step ids state exposed by the component. |
| `ExpandedStepId` | `string?` | `not extracted` | `get` | `read-only` | Read-only expanded step id state exposed by the component. |
| `IsComplete` | `bool` | `not extracted` | `get` | `read-only` | Read-only is complete state exposed by the component. |
| `IsCompletedGroupOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is completed group open state exposed by the component. |
| `StatusMessage` | `string` | `not extracted` | `get` | `read-only` | Read-only status message state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `OnboardingChecklistStrings` (class)

Fixed visible and spoken strings for OnboardingChecklist (1:1 port of `TKCode.Arc/Progress/OnboardingChecklist/OnboardingChecklistStrings.cs`). Assign a custom instance to localize labels; formats use `{0}`, `{1}`, and `{2}`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Show` | `string` | `` | Label of the button that shows a hidden checklist. |
| `Hide` | `string` | `` | Label of the button that hides the checklist. |
| `ShowChecklist` | `string` | `` | Accessible name of the show button. |
| `HideChecklist` | `string` | `` | Accessible name of the hide button. |
| `CountFormat` | `string` | `` | Text after the rolling count under the title; {0} is total steps. |
| `Completed` | `string` | `` | Text after the rolling count on the completed row. |
| `Progress` | `string` | `` | Accessible name of the progress ring. |
| `ProgressFormat` | `string` | `` | Spoken value of the progress ring; {0} is steps done, {1} is total steps. |
| `OpenSteps` | `string` | `` | Accessible name of the list of open steps. |
| `CompletedSteps` | `string` | `` | Accessible name of the list of completed steps. |
| `StepDoneFormat` | `string` | `` | Announced when a step is checked; {0} is title, {1} is done count, {2} is total. |
| `StepUndoneFormat` | `string` | `` | Announced when a step is unchecked; {0} is title, {1} is done count, {2} is total. |
| `AllDoneFormat` | `string` | `` | Announced when the last step is checked; {0} is total steps. |
| `ActionFailed` | `string` | `` | Shown when an async step action fails with an exception that has no message. |

### `OnboardingStep` (record)

Single step item inside OnboardingChecklist.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Heading shown while steps remain. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Completed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ActionLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `OnAction` | `Action?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `EstimatedTime` | `string?` | `` | Text data supplied by the consuming application. |
| `AsyncAction` | `Func<Task>?` | `` | Optional asynchronous action invoked when the step's CTA button is clicked. While running, the step shows a pending spinner; on completion it checks the step off; on exception it reveals an inline error message and lets the user retry. |

## Implementation notes

Arc onboarding checklist (1:1 port of official `TKCode.Arc/Progress/OnboardingChecklist` with 100% AwA.Arc backward compatibility): Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (&le;380px), and zero idle timers or per-frame DOM rebuilds.

## Accessibility and interaction

- Arc onboarding checklist (1:1 port of official `TKCode.Arc/Progress/OnboardingChecklist` with 100% AwA.Arc backward compatibility): Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (&le;380px), and zero idle timers or per-frame DOM rebuilds.

## Motion

- Arc onboarding checklist (1:1 port of official `TKCode.Arc/Progress/OnboardingChecklist` with 100% AwA.Arc backward compatibility): Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (&le;380px), and zero idle timers or per-frame DOM rebuilds.

## Responsive and platform behavior

- Arc onboarding checklist (1:1 port of official `TKCode.Arc/Progress/OnboardingChecklist` with 100% AwA.Arc backward compatibility): Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (&le;380px), and zero idle timers or per-frame DOM rebuilds.

## Performance

- Arc onboarding checklist (1:1 port of official `TKCode.Arc/Progress/OnboardingChecklist` with 100% AwA.Arc backward compatibility): Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (&le;380px), and zero idle timers or per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive workspace setup guide

1:1 Arc onboarding checklist with a retained DrawingSurface progress ring, stroke-drawn completion tick, 720ms settling strikethrough into a collapsible completed group, auto-advancing step expansion, and keyboard navigation.

````csharp
new OnboardingChecklist
{
    Title = "Launch your workspace",
    DoneTitle = "You’re all set",
    GroupCompleted = true,
    Steps = setupSteps,
    CompletedChanged = done => UpdateProgress(done),
};
````

### Async step actions & inline error recovery

Steps with AsyncAction run asynchronously with a pending indicator, automatically check off on success, and surface inline errors with one-click retry on failure.

````csharp
new OnboardingStep(
    "dns",
    "Verify custom domain",
    "Check TXT record propagation for docs.awaui.com.",
    ActionLabel: "Verify DNS")
{
    AsyncAction = () => VerifyDomainAsync(),
}
````

### Dismissible & compact bar

Users can hide the body into a compact header bar or dismiss the checklist once they are ready.

````csharp
new OnboardingChecklist
{
    Title = "Quick start",
    Dismissible = true,
    OnDismiss = () => dismissed = true,
    Steps = quickSteps,
};
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/OnboardingChecklist.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
