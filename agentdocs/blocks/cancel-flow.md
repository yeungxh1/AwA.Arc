# Cancel flow

> A considerate cancellation: ask why, offer a fitting alternative, show what ends, hold to confirm, and allow a quick return.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Settings`
- Class: `AwA.Arc.Blocks.CancelFlow`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/cancel-flow
- Canonical markdown: https://awaui.com/arc/blocks/cancel-flow.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a considerate cancellation: ask why, offer a fitting alternative, show what ends, hold to confirm, and allow a quick return.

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
var block = new CancelFlow();
var byName = BlockRegistry.Create("CancelFlow");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `PlanName` | `string` | `"Pro Workspace"` | `set` | `configuration` | Text value controlling the component's plan name content. |
| `RenewalDate` | `string` | `"Jun 1, 2026"` | `set` | `configuration` | Text value controlling the component's renewal date content. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Empathetic 4-step cancellation flow: reason picker -> tailored retention offer -> impact summary -> HoldToConfirm cancel with Keep Plan return.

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

### Cancel flow

A considerate cancellation: ask why, offer a fitting alternative, show what ends, hold to confirm, and allow a quick return.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new CancelFlow();
var byName = BlockRegistry.Create("CancelFlow");
````

## Related

- [Settings page](https://awaui.com/arc/blocks/settings-page.md): A full settings page: section navigation with an account card, the chosen section beside it, and a save bar for unsaved changes.
- [Settings command](https://awaui.com/arc/blocks/settings-command.md): Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard.
- [Security settings](https://awaui.com/arc/blocks/security-settings.md): A security checkup, password change, two-step verification and signed-in sessions, each handled in place.
- [Billing overview](https://awaui.com/arc/blocks/billing-overview.md): The current plan, next charge, payment method and invoice history on one page, with the actions next to each.
- [Usage billing](https://awaui.com/arc/blocks/usage-billing.md): A metered billing period: spend so far, a projected total, daily spend, overage per meter and a spending limit.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/Settings/CancelFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
