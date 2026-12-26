# CTA section

> A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.CtaSection`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/cta-section
- Canonical markdown: https://awaui.com/arc/blocks/cta-section.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

new CtaSection
{
    Variant = CtaVariant.Centered,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Heading` | `string?` | `null` | `set` | `configuration` | Primary heading displayed by the component. |
| `IsDismissible` | `bool` | `false` | `set` | `configuration` | Shows dismiss button on Banner with smooth spring height collapse. |
| `IsSecondaryActionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the secondary action visible state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Note` | `string?` | `"No credit card required"` | `set` | `configuration` | Text value controlling the component's note content. |
| `PrimaryAction` | `CtaAction?` | `null` | `set` | `configuration` | Controls the primary action setting. |
| `SecondaryAction` | `CtaAction?` | `null` | `set` | `configuration` | Controls the secondary action setting. |
| `SetupWorkspace` | `string` | `"Northwind"` | `set` | `configuration` | Workspace name & initial mark on the Split setup card. |
| `ShowFaces` | `bool` | `true` | `set` | `configuration` | Controls whether the faces is visible. |
| `Subheading` | `string?` | `null` | `set` | `configuration` | Secondary heading displayed beneath the primary heading. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Variant` | `CtaVariant` | `Centered` | `set` | `configuration` | Centered, Split (with self-completing setup card), or Banner (dismissible). |
| `Points` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured points data consumed by the component. |
| `SetupSteps` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured setup steps data consumed by the component. |
| `Visual` | `Node?` | `null (setup card)` | `set` | `slot` | Optional custom Node replacing the Split setup card. |
| `OnActionInvoked` | `Action<CtaActionEventArgs>?` | `null` | `set` | `callback` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Invoked when the dismiss event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<CtaSection>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CompletedSteps` | `int` | `not extracted` | `get` | `read-only` | Read-only completed steps state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `CtaAction` (record)

An action button or link inside CtaSection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `ConfirmedLabel` | `string?` | `` | Text data supplied by the consuming application. |

### `CtaActionEventArgs` (record)

Event payload raised when a CtaSection action is activated.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Action` | `CtaAction` | `` | Structured data supplied by the consuming application. |
| `IsPrimary` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsConfirmed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `CtaVariant` (enum)

Presentation variant of CtaSection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Centered` | `` | `0` | Centered closing card with headline, description, two actions, overlapping faces, and note. |
| `Split` | `` | `1` | Two-column layout with benefit checklist on the left and a self-completing workspace setup card on the right. |
| `Banner` | `` | `2` | Compact single-row dismissible banner with smooth spring height collapse. |

## Implementation notes

Call to action ported from Arc's cta-section block: a closing card (Centered), copy beside a setup card that completes itself once it is in view (Split), and a banner that closes its gap when dismissed (Banner). It adapts to the width of its container.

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

### CTA section

Switch between Centered (tinted closing card with overlapping portraits), Split (two-column layout beside the self-completing Northwind workspace setup card), and Banner (single-line dismissible strip with smooth spring height collapse).

````csharp
using AwA.Arc.Blocks;

new CtaSection
{
    Variant = CtaVariant.Centered,
};
````

### Split · Self-completing setup card

Watch Northwind create the workspace, import 214 issues, and invite 4 teammates automatically (or click Replay).

````csharp
new CtaSection
{
    Variant = CtaVariant.Split,
    SetupWorkspace = "Northwind",
};
````

### Custom visual

Pass any custom Node into Visual to replace the default setup card inside the Split stage.

````csharp
new CtaSection
{
    Variant = CtaVariant.Split,
    Visual = deploymentStatusCard,
};
````

### Narrow container

Stacks actions full-width and tightens padding below 560px.

````csharp
new CtaSection
{
    Variant = CtaVariant.Centered,
    CompactLayout = true,
};
````

## Related

- [Site header](https://awaui.com/arc/blocks/site-header.md): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](https://awaui.com/arc/blocks/site-footer.md): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [Newsletter signup](https://awaui.com/arc/blocks/newsletter-signup.md): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](https://awaui.com/arc/blocks/footer-marquee.md): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/CtaSection.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
