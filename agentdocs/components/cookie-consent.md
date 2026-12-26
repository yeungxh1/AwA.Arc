# Cookie consent

> Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Identity

- Kind: `component`
- Section / category: `Components` / `Messages`
- Class: `AwA.Arc.CookieConsent`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/cookie-consent
- Canonical markdown: https://awaui.com/arc/components/cookie-consent.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/cookie-consent (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need privacy consent banner with Accept all, Reject optional and granular category toggles.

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
new CookieConsent
{
    Categories = privacyCategories,
    OnConsentSaved = prefs => SaveConsent(prefs),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AcceptAllLabel` | `string` | `"Accept all"` | `set` | `configuration` | Label for the primary accept-all CTA. |
| `CustomizeLabel` | `string` | `"Customize"` | `set` | `configuration` | Label for the customize preferences toggle. |
| `DefaultOpen` | `bool` | `true` | `set` | `configuration` | Initial uncontrolled visibility (default true). |
| `Description` | `string` | `"We use essential cookies to keep this app running smoothly and optional cookies to measure reliability."` | `set` | `configuration` | Supporting explanation copy. |
| `Open` | `bool?` | `null` | `set` | `configuration` | Controlled visibility of the consent banner. |
| `RejectOptionalLabel` | `string` | `"Reject optional"` | `set` | `configuration` | Label for the reject-optional CTA. |
| `SaveLabel` | `string` | `"Save preferences"` | `set` | `configuration` | Label for the save custom preferences button. |
| `Title` | `string` | `"We value your privacy"` | `set` | `configuration` | Banner title. |
| `Categories` | `IReadOnlyList<CookieConsentCategory>` | `DefaultCategories` | `set` | `data` | Configurable privacy categories (Required categories stay locked on). |
| `OnConsentSaved` | `Action<IReadOnlyDictionary<string, bool>>?` | `null` | `set` | `callback` | Raised with final category selections. |
| `OpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when visibility changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the consent card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CookieConsentCategory` (record)

Cookie preference category shown inside CookieConsent.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Banner title. |
| `Description` | `string` | `` | Supporting explanation copy. |
| `Required` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Privacy &amp; cookie consent banner offering Accept all, Reject optional, and an expandable granular preferences panel with per-category toggles.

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

### Interactive privacy consent & category preferences

Click Accept all, Reject optional, or Customize to toggle per-category switches and observe the saved consent dictionary.

````csharp
new CookieConsent
{
    Categories = privacyCategories,
    OnConsentSaved = prefs => SaveConsent(prefs),
};
````

### Compact compliance banner

Customize Title, Description, and button labels for minimal two-category deployments.

````csharp
new CookieConsent
{
    Title = "Telemetry preferences",
    AcceptAllLabel = "Allow diagnostics",
    RejectOptionalLabel = "Essential only",
    Categories = categories,
};
````

## Related

- [Alert](https://awaui.com/arc/components/alert.md): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast & stack](https://awaui.com/arc/components/toast.md): FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.
- [Toast](https://awaui.com/arc/components/toast-card.md): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](https://awaui.com/arc/components/announcement-bar.md): Top-level release banner with accent pill badge, CTA link and dismiss control.

## Source and validation

- `src/AwA.Arc.Primitives/Messages/CookieConsent.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
