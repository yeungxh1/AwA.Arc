# Announcement bar

> Top-level release banner with accent pill badge, CTA link and dismiss control.

## Identity

- Kind: `component`
- Section / category: `Components` / `Messages`
- Class: `AwA.Arc.AnnouncementBar`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/announcement-bar
- Canonical markdown: https://awaui.com/arc/components/announcement-bar.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/announcement-bar (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need top-level release banner with accent pill badge, CTA link and dismiss control.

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
new AnnouncementBar
{
    Badge = "New",
    Message = "AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion.",
    ActionLabel = "Read changelog",
    OnAction = () => OpenChangelog(),
    Dismissible = true,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<AnnouncementBar Badge="New"
                 Message="AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion."
                 ActionLabel="Read changelog"
                 OnAction="OpenChangelog"
                 Dismissible="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | `set` | `configuration` | Optional inline action button label. |
| `Badge` | `string?` | `null` | `set` | `configuration` | Optional accent pill rendered before the announcement message. |
| `Dismissible` | `bool` | `true` | `set` | `configuration` | Displays a close button that hides the bar when clicked. |
| `Message` | `string?` | `null` | `set` | `configuration` | Main single-line announcement copy. |
| `OnAction` | `Action?` | `null` | `set` | `callback` | Callback invoked when the inline action button is clicked. |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Callback fired after the user dismisses the bar. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Sleek top announcement strip with an accent badge pill, optional call-to-action, and dismiss button.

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

### Remembered Dismissal

Top-level announcement strip with an accent pill badge, inline CTA arrow button, and interactive dismiss control.

````csharp
new AnnouncementBar
{
    Badge = "New",
    Message = "AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion.",
    ActionLabel = "Read changelog",
    OnAction = () => OpenChangelog(),
    Dismissible = true,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<AnnouncementBar Badge="New"
                 Message="AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion."
                 ActionLabel="Read changelog"
                 OnAction="OpenChangelog"
                 Dismissible="true" />
````

### Persistent Notice

Set Dismissible = false for critical maintenance or staging notices that should remain visible.

````csharp
new AnnouncementBar
{
    Badge = "Staging",
    Message = "Scheduled maintenance tonight — staging resets at 00:00 UTC.",
    ActionLabel = "Switch to prod",
    Dismissible = false,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<AnnouncementBar Badge="Staging"
                 Message="Scheduled maintenance tonight — staging resets at 00:00 UTC."
                 ActionLabel="Switch to prod"
                 Dismissible="false" />
````

## Related

- [Alert](https://awaui.com/arc/components/alert.md): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast & stack](https://awaui.com/arc/components/toast.md): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Toast](https://awaui.com/arc/components/toast-card.md): Standalone presentational and dismissible Arc toast notification card.
- [Cookie consent](https://awaui.com/arc/components/cookie-consent.md): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source and validation

- `src/AwA.Arc.Primitives/Messages/AnnouncementBar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
