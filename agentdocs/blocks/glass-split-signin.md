# Glass split sign in

> A split sign in card with fanned clear glass panes over soft blue-violet, coral and amber fields, a testimonial and a complete email, password and provider form.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Auth`
- Class: `AwA.Arc.Blocks.GlassSplitSignIn`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/glass-split-signin
- Canonical markdown: https://awaui.com/arc/blocks/glass-split-signin.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a split sign in card with fanned clear glass panes over soft blue-violet, coral and amber fields, a testimonial and a complete email, password and provider form.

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
var block = new GlassSplitSignIn();
var byName = BlockRegistry.Create("GlassSplitSignIn");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Author` | `GlassSplitAuthor?` | `GlassSplitAuthor` | `set` | `configuration` | Author attribution displayed beneath Quote. |
| `Brand` | `string` | `"Halden"` | `set` | `configuration` | Product name shown beside the mark, in the footnote, and in signed-in confirmation. |
| `DefaultEmail` | `string` | `"maya@northwind.com"` | `set` | `configuration` | Initial prefilled email for a returning user. Pass an empty string for a blank field. |
| `Description` | `string?` | `"Welcome back. Pick up where your team left off."` | `set` | `configuration` | Concise subtitle displayed beneath the heading; null or empty hides it. |
| `Image` | `GlassSplitImage?` | `null` | `set` | `configuration` | Optional custom light/dark portrait image override. When null, renders procedural Cycles-inspired glass panes. |
| `Quote` | `string?` | `"We moved four teams onto Halden in a week. Reviews that took days now close before lunch."` | `set` | `configuration` | Testimonial displayed over the calm lower-left of the glass panel from 760px; null or empty hides it. |
| `ShowQuote` | `bool` | `true` | `set` | `configuration` | Controls whether the testimonial overlay is shown on wide viewports. |
| `Title` | `string` | `"Sign in to Halden"` | `set` | `configuration` | Primary form heading (28px display scale). |
| `Providers` | `IReadOnlyList<string>` | `2 items` | `set` | `data` | Ordered provider identifiers (e.g. `google`, `github`). Pass an empty list to hide providers and divider. |
| `Logo` | `Node?` | `null` | `set` | `slot` | Optional custom brand mark. Defaults to the Halden layered-panes SVG mark. |
| `OnCreateAccount` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks `Create an account` in the footnote. |
| `OnForgotPassword` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks `Forgot password?`; the polite footnote confirms a reset link was sent. |
| `OnProvider` | `Func<string, Task>?` | `null` | `set` | `callback` | Async OAuth provider callback. Throw an exception to display its message under Password. When null, simulates a brief provider sign-in flow showing a spinner on the active button while disabling sibling actions. |
| `OnSignIn` | `Func<GlassSplitCredentials, Task>?` | `null` | `set` | `callback` | Async sign-in callback invoked after client validation passes. Throw an exception to display its message under Password. When null, simulates a 0.9s request rejecting `"password"` and accepting any 8+ character password. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root section. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `GlassSplitAuthor` (record)

Attribution details for the testimonial shown on the glass panel of GlassSplitSignIn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `Avatar` | `string?` | `` | Text data supplied by the consuming application. |

### `GlassSplitCredentials` (record)

Email and password credentials submitted by GlassSplitSignIn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Password` | `string` | `` | Text data supplied by the consuming application. |

### `GlassSplitImage` (record)

Optional light and dark portrait image paths overriding the procedural Cycles glass artwork.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Light` | `string` | `` | Text data supplied by the consuming application. |
| `Dark` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Official Arc UI split sign-in card pairing a Cycles-inspired fanned clear glass panes visual (rendered procedurally on DrawingSurface or via custom light/dark image override) and calm lower-left testimonial beside a complete email, password, and OAuth sign-in form.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Official Arc UI split sign-in card pairing a Cycles-inspired fanned clear glass panes visual (rendered procedurally on DrawingSurface or via custom light/dark image override) and calm lower-left testimonial beside a complete email, password, and OAuth sign-in form.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Glass split sign in

A split sign in card with fanned clear glass panes over soft blue-violet, coral and amber fields, a testimonial and a complete email, password and provider form.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new GlassSplitSignIn();
var byName = BlockRegistry.Create("GlassSplitSignIn");
````

## Related

- [Login](https://awaui.com/arc/blocks/login.md): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](https://awaui.com/arc/blocks/onboarding-illustration.md): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](https://awaui.com/arc/blocks/otp-input.md): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](https://awaui.com/arc/blocks/multi-step-form.md): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Two-factor setup](https://awaui.com/arc/blocks/two-factor-setup.md): Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
