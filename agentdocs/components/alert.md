# Alert

> Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.

## Identity

- Kind: `component`
- Section / category: `Components` / `Messages`
- Class: `AwA.Arc.Alert`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/alert
- Canonical markdown: https://awaui.com/arc/components/alert.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/alert (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.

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
new Alert
{
    Tone = AlertTone.Success,
    Title = "Domain verified",
    Description = "Emails from acme.dev will now be delivered.",
    Dismissible = true,
    OnDismiss = () => NotifyDismissed(),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Alert Tone="@AlertTone.Success"
       Title="Domain verified"
       Description="Emails from acme.dev will now be delivered."
       Dismissible="true"
       OnDismiss="OnDismiss" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional supporting message beneath the title. |
| `Dismissible` | `bool` | `false` | `set` | `configuration` | When true, renders a dismiss button that hides the alert. |
| `Icon` | `SvgDocument?` | `Tone default` | `set` | `configuration` | Optional custom Lucide glyph overriding the default tone icon. |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional bold heading displayed at the top of the alert. |
| `Tone` | `AlertTone` | `AlertTone.Neutral` | `set` | `configuration` | Semantic visual style: Neutral, Info, Success, Warning, or Danger. |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Invoked when the user dismisses the alert. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional custom body content rendered beneath the description. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AlertTone` (enum)

Visual tone of an Alert banner.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` |  |
| `Info` | `` | `1` |  |
| `Success` | `` | `2` |  |
| `Warning` | `` | `3` |  |
| `Danger` | `` | `4` |  |

## Implementation notes

Arc rounded-panel inline alert banner with semantic tint, tone icon, and optional dismiss control.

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

### Dismiss

Inline semantic status banner with automatic tone glyph and optional interactive dismissal.

````csharp
new Alert
{
    Tone = AlertTone.Success,
    Title = "Domain verified",
    Description = "Emails from acme.dev will now be delivered.",
    Dismissible = true,
    OnDismiss = () => NotifyDismissed(),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Alert Tone="@AlertTone.Success"
       Title="Domain verified"
       Description="Emails from acme.dev will now be delivered."
       Dismissible="true"
       OnDismiss="OnDismiss" />
````

### Tones

Five semantic tones communicate neutral context, information, confirmation, caution, and errors.

````csharp
new Alert { Tone = AlertTone.Neutral, Title = "Your card expires next month", Description = "Update your payment method to keep your plan active." };
new Alert { Tone = AlertTone.Success, Title = "Domain verified", Description = "Emails from acme.dev will now be delivered." };
new Alert { Tone = AlertTone.Warning, Title = "You're close to your storage limit", Description = "Free up space or upgrade before uploads pause." };
new Alert { Tone = AlertTone.Danger, Title = "Payment failed", Description = "We couldn't charge the card ending in 4242." };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex w-full max-w-xl flex-col gap-3">
    <Alert Tone="@AlertTone.Neutral" Title="Your card expires next month" Description="Update your payment method to keep your plan active." />
    <Alert Tone="@AlertTone.Success" Title="Domain verified" Description="Emails from acme.dev will now be delivered." />
    <Alert Tone="@AlertTone.Warning" Title="You're close to your storage limit" Description="Free up space or upgrade before uploads pause." />
    <Alert Tone="@AlertTone.Danger" Title="Payment failed" Description="We couldn't charge the card ending in 4242." />
</div>
````

## Related

- [Toast & stack](https://awaui.com/arc/components/toast.md): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Toast](https://awaui.com/arc/components/toast-card.md): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](https://awaui.com/arc/components/announcement-bar.md): Top-level release banner with accent pill badge, CTA link and dismiss control.
- [Cookie consent](https://awaui.com/arc/components/cookie-consent.md): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source and validation

- `src/AwA.Arc.Primitives/Messages/Alert.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
