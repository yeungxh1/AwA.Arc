# Toast

> Standalone presentational and dismissible Arc toast notification card.

## Identity

- Kind: `component`
- Section / category: `Components` / `Messages`
- Class: `AwA.Arc.Toast`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/toast-card
- Canonical markdown: https://awaui.com/arc/components/toast-card.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/toast-card (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need standalone presentational and dismissible Arc toast notification card.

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
new Toast { Title = "Deployment succeeded", Description = "v2.4.0 is live.", Tone = ToastTone.Success, ActionLabel = "View logs" };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | `set` | `configuration` | Optional inline action button label. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional supporting description. |
| `Dismissible` | `bool` | `true` | `set` | `configuration` | Whether a close button is rendered on the toast. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional custom icon overriding the tone's default icon. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled visibility override. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary toast heading. |
| `Tone` | `ToastTone` | `Default` | `set` | `configuration` | Default, Info, Success, Warning, or Danger. |
| `OnAction` | `Action?` | `null` | `set` | `callback` | Callback invoked when the inline action button is clicked. |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks the dismiss button. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the stack container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ToastTone` (enum)

Visual tone of a toast notification.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` |  |
| `Success` | `` | `1` |  |
| `Warning` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Info` | `` | `4` |  |
| `Loading` | `` | `5` |  |

## Implementation notes

Standalone presentational &amp; interactive Arc toast notification card usable directly in layouts, inline previews, or custom notification hosts independently of ToastStack.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Standalone presentational &amp; interactive Arc toast notification card usable directly in layouts, inline previews, or custom notification hosts independently of ToastStack.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

Use standalone Toast cards for inline previews or custom notification hosts alongside ToastStore.

````csharp
new Toast { Title = "Deployment succeeded", Description = "v2.4.0 is live.", Tone = ToastTone.Success, ActionLabel = "View logs" };
````

### All five semantic tones

Compare Default, Info, Success, Warning, and Danger cards stacked in a notification feed.

````csharp
new Toast { Title = "Build succeeded", Tone = ToastTone.Success };
new Toast { Title = "Webhook delivery failed", Tone = ToastTone.Danger, ActionLabel = "Retry" };
````

## Related

- [Alert](https://awaui.com/arc/components/alert.md): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast & stack](https://awaui.com/arc/components/toast.md): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Announcement bar](https://awaui.com/arc/components/announcement-bar.md): Top-level release banner with accent pill badge, CTA link and dismiss control.
- [Cookie consent](https://awaui.com/arc/components/cookie-consent.md): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source and validation

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
