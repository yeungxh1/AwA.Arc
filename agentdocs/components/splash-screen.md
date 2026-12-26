# Splash screen

> Launch splash overlay with brand emblem, progress bar and optional auto-close.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.SplashScreen`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/splash-screen
- Canonical markdown: https://awaui.com/arc/components/splash-screen.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/splash-screen (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need launch splash overlay with brand emblem, progress bar and optional auto-close.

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
new SplashScreen
{
    Title = "AwA.Arc Workbench",
    Subtitle = "Version 2.4.0",
    StatusMessage = "Hydrating OKLCH theme ramps…",
    Progress = 72,
    Dismissible = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoCloseMs` | `int` | `0` | `set` | `configuration` | Optional auto-dismiss timeout in milliseconds. Values &lt;= 0 disable auto-dismiss. |
| `DefaultOpen` | `bool` | `true` | `set` | `configuration` | Initial uncontrolled visibility (default true). |
| `Dismissible` | `bool` | `false` | `set` | `configuration` | Shows a Skip / Dismiss button when true. |
| `Fullscreen` | `bool` | `false` | `set` | `configuration` | Renders as a fixed viewport portal overlay. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional brand icon displayed inside the centered emblem badge. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled visibility of the splash screen. |
| `Progress` | `double?` | `null` | `set` | `configuration` | Determinate 0..100 progress, or indeterminate when null. |
| `StatusMessage` | `string?` | `"Initializing workspace..."` | `set` | `configuration` | Current loading status message displayed beneath the progress bar. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Optional subtitle or version line. |
| `Title` | `string` | `"AwA.Arc"` | `set` | `configuration` | Primary product or application name. |
| `Logo` | `Node?` | `null` | `set` | `slot` | Optional custom logo node overriding Icon. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the splash screen opens or closes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the splash surface. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Application launch / loading splash screen overlay with brand emblem, title, live status readout, determinate or indeterminate progress bar, optional auto-close timer, and fullscreen portal support.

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

### Interactive launch sequence

Step through startup milestones (0% → 35% → 72% → 100%) or switch to indeterminate mode with live status messages.

````csharp
new SplashScreen
{
    Title = "AwA.Arc Workbench",
    Subtitle = "Version 2.4.0",
    StatusMessage = "Hydrating OKLCH theme ramps…",
    Progress = 72,
    Dismissible = true,
};
````

### Indeterminate boot card

Pass Progress = null to display a continuous indeterminate progress bar when startup duration is unknown.

````csharp
new SplashScreen
{
    Title = "Arc Studio",
    Subtitle = "NativeAOT Edition",
    Icon = ArcIcons.Sparkles,
    StatusMessage = "Connecting to workspace daemon…",
};
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/SplashScreen.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
