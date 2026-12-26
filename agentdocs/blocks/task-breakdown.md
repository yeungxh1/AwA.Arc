# Task breakdown

> Break a large task into subtasks suggested from its description, then edit each title, estimate and assignee, reorder them by dragging or with the keys, and see the total and each person's load before creating them.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Projects`
- Class: `AwA.Arc.Blocks.TaskBreakdown`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/task-breakdown
- Canonical markdown: https://awaui.com/arc/blocks/task-breakdown.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need break a large task into subtasks suggested from its description, then edit each title, estimate and assignee, reorder them by dragging or with the keys, and see the total and each person's load before creating them.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new TaskBreakdown();
var byName = BlockRegistry.Create("TaskBreakdown");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ParentSummary` | `string` | `"End-to-end enterprise authentication with Okta/Entra provisioning and audit events."` | `set` | `configuration` | Text value controlling the component's parent summary content. |
| `ParentTitle` | `string` | `"Launch SAML SSO & SCIM directory sync"` | `set` | `configuration` | Text value controlling the component's parent title content. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Task-to-subtasks planner: parent task, editable subtasks with estimate & assignee, move up/down reorder, workload bars, and Create action.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Task breakdown

Break a large task into subtasks suggested from its description, then edit each title, estimate and assignee, reorder them by dragging or with the keys, and see the total and each person's load before creating them.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new TaskBreakdown();
var byName = BlockRegistry.Create("TaskBreakdown");
````

## Related

- [Availability picker](https://awaui.com/arc/blocks/availability-picker.md): Find a meeting time across several people's calendars, see who is free at each time, and book the one that works.
- [Release readiness](https://awaui.com/arc/blocks/release-readiness.md): A release gate where a short list of checks unlocks one action, with a progress bar, the owners, a notify switch and the result in place.
- [Feedback board](https://awaui.com/arc/blocks/feedback-board.md): A public board of feature requests: filter by status, sort by top, newest or trending, vote with a rolling count, open a request to discuss it in a comment thread, and suggest new ones.
- [Smart scheduler](https://awaui.com/arc/blocks/smart-scheduler.md): Find a meeting time by saying what matters in plain words: the best slots appear on a week next to everyone's busy times, each with its reasons, ready to book.
- [Goal tracker](https://awaui.com/arc/blocks/goal-tracker.md): Team goals and key results for a period: progress bars marked where each result should be by today, owners, confidence, inline check-ins with a value and a note, and a timeline against the line to target.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/Projects/TaskBreakdown.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
