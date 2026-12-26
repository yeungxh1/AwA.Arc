# Login immersive

> Full-bleed immersive sign-in layout over an atmospheric backdrop.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Auth`
- Class: `AwA.Arc.Blocks.LoginImmersive`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/login-immersive
- Canonical markdown: https://awaui.com/arc/blocks/login-immersive.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need full-bleed immersive sign-in layout over an atmospheric backdrop.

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
var block = new LoginImmersive();
var byName = BlockRegistry.Create("LoginImmersive");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Studio"` | `set` | `configuration` | Product or brand name rendered by the component. |
| `Headline` | `string` | `"Step back into your workspace"` | `set` | `configuration` | Primary headline copy displayed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Atmospheric full-bleed backdrop sign-in layout with translucent glass card and live status feedback.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-bleed immersive sign-in layout over an atmospheric backdrop.
- Atmospheric full-bleed backdrop sign-in layout with translucent glass card and live status feedback.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Login immersive

Full-bleed immersive sign-in layout over an atmospheric backdrop.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new LoginImmersive();
var byName = BlockRegistry.Create("LoginImmersive");
````

## Related

- [Login](https://awaui.com/arc/blocks/login.md): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](https://awaui.com/arc/blocks/onboarding-illustration.md): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](https://awaui.com/arc/blocks/otp-input.md): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](https://awaui.com/arc/blocks/multi-step-form.md): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Two-factor setup](https://awaui.com/arc/blocks/two-factor-setup.md): Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginImmersive.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
