# Countdown

> Live UIClock-driven countdown display with tabular digit tiles and playback controls.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.Countdown`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/countdown
- Canonical markdown: https://awaui.com/arc/components/countdown.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/countdown (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need live UIClock-driven countdown display with tabular digit tiles and playback controls.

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
new Countdown
{
    Duration = TimeSpan.FromMinutes(2.5),
    AutoStart = true,
    ShowControls = true,
    OnCompleted = () => toasts.Show("Timer complete", tone: ToastTone.Success),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Countdown Duration="@TimeSpan.FromMinutes(2.5)"
           AutoStart="true"
           ShowControls="true"
           OnCompleted="OnTimerDone" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | `set` | `configuration` | Starts ticking immediately when mounted. |
| `Duration` | `TimeSpan` | `1 minute` | `set` | `configuration` | Initial countdown duration; displays HRS automatically when >= 1 hour. |
| `ShowControls` | `bool` | `false` | `set` | `configuration` | Renders Start/Pause and Reset pill buttons beneath the digit tiles. |
| `OnCompleted` | `Action?` | `null` | `set` | `callback` | Invoked once when the remaining time reaches zero. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Live clock-driven countdown timer rendering crisp tabular time cards with optional Start/Pause/Reset controls.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Live clock-driven countdown timer rendering crisp tabular time cards with optional Start/Pause/Reset controls.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Duration with Pause

Live UIClock-driven countdown timer with tabular digit tiles and built-in Pause / Start / Reset controls.

````csharp
new Countdown
{
    Duration = TimeSpan.FromMinutes(2.5),
    AutoStart = true,
    ShowControls = true,
    OnCompleted = () => toasts.Show("Timer complete", tone: ToastTone.Success),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Countdown Duration="@TimeSpan.FromMinutes(2.5)"
           AutoStart="true"
           ShowControls="true"
           OnCompleted="OnTimerDone" />
````

### Launch Window

Durations of 1 hour or longer automatically include an HRS segment; test a short 5-second timer with Start.

````csharp
new Countdown
{
    Duration = TimeSpan.FromHours(1.75),
    AutoStart = true,
    ShowControls = false,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Countdown Duration="@TimeSpan.FromHours(1.75)" AutoStart="true" ShowControls="false" />
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](https://awaui.com/arc/components/skeleton.md): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/Countdown.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
