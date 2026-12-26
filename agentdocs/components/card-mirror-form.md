# Card mirror form

> Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.CardMirrorForm`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/card-mirror-form
- Canonical markdown: https://awaui.com/arc/components/card-mirror-form.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new CardMirrorForm
{
    TestCards = [new("Visa", "4242424242424242", "Emma Collins", "1234", "123")],
    OnSubmit = _ => Task.Delay(900),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | `set` | `configuration` | Color of the lens around the focused field, mixed with the card ink so it reads on every material. Defaults to the theme accent. |
| `DefaultValues` | `CardMirrorValues?` | `null` | `set` | `configuration` | Initial values, applied once on first build. Spaces in the number are ignored; expiry takes MMYY digits or "MM / YY". |
| `Issuer` | `string` | `"Fieldnote"` | `set` | `configuration` | Printed top left on the front and bottom left on the back of the card (default `"Fieldnote"`). |
| `MaskNumber` | `bool` | `true` | `set` | `configuration` | Mask the number on the mirrored card. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the theme motion level). |
| `NamePlaceholder` | `string` | `"Your name"` | `set` | `configuration` | Printed on the card until a name is typed (default `"Your name"`). |
| `PendingLabel` | `string` | `"Processing"` | `set` | `configuration` | Shown with a spinner and announced while the task returned from OnSubmit is pending (default `"Processing"`). |
| `Speed` | `double` | `1` | `set` | `configuration` | Typing speed multiplier for test cards (default 1). |
| `SubmitLabel` | `string` | `"Pay $48.00"` | `set` | `configuration` | Submit button text (default `"Pay $48.00"`). Put the amount in it. |
| `SuccessLabel` | `string` | `"Paid"` | `set` | `configuration` | Shown with a check and announced with the brand and last four digits once the payment succeeds (default `"Paid"`). |
| `Tilt` | `bool` | `true` | `set` | `configuration` | Follow pointer movement with the card. |
| `Title` | `string` | `"Pay with card"` | `set` | `configuration` | Heading above the fields (default `"Pay with card"`). Pass an empty string to leave it out; the form is then named "Card details". |
| `TestCards` | `IReadOnlyList<CardMirrorTestCard>?` | `null` | `set` | `data` | Offer sample cards for a test checkout. |
| `OnBrandChange` | `Action<CardBrand>?` | `null` | `set` | `callback` | Observe changes to the detected network. |
| `OnSubmit` | `Func<CardMirrorSubmit, Task>?` | `null` | `set` | `callback` | Handle validated details and signal completion. |
| `Class` | `string?` | `null` | `set` | `shared` | Extra Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Inline styles applied to the root element. |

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

### `CardBrand` (enum)

Detected payment card network for CardMirrorForm.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Unknown` | `` | `0` |  |
| `Visa` | `` | `1` |  |
| `Mastercard` | `` | `2` |  |
| `Amex` | `` | `3` |  |
| `Discover` | `` | `4` |  |

### `CardMirrorSubmit` (record)

Validated card payload delivered to OnSubmit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Number` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Month` | `int` | `` | Numeric value supplied by the consuming application. |
| `Year` | `int` | `` | Numeric value supplied by the consuming application. |
| `Cvc` | `string` | `` | Text data supplied by the consuming application. |
| `Brand` | `CardBrand` | `` | Structured data supplied by the consuming application. |
| `Last4` | `string` | `` | Text data supplied by the consuming application. |

### `CardMirrorTestCard` (record)

A sample card offered as a button under the fields of CardMirrorForm (test mode and demos only).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Number` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Expiry` | `string` | `` | Text data supplied by the consuming application. |
| `Cvc` | `string` | `` | Text data supplied by the consuming application. |

### `CardMirrorValues` (record)

Initial values for CardMirrorForm. Every member is optional. Spaces in the number are ignored; the expiry accepts MMYY digits or `"MM / YY"`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Number` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Expiry` | `string` | `` | Text data supplied by the consuming application. |
| `Cvc` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

A card payment form mirrored live onto a realistic ID-1 card. Each digit drops into its slot as it is typed and the number regroups itself when the network changes (4 4 4 4 for Visa, 4 6 5 for American Express). Brand detection wipes a new material across the card from the logo corner (ink blue for Visa, warm black for Mastercard, brushed platinum for American Express, paper white for Discover) while the network logo springs in. A glass lens glides between the printed fields as focus moves, and the card flips to its back for the security code, or stays on the front and frames the four digit code for American Express. Hover tilts the card toward the pointer, dragging spins it and lands on the nearer face, and tapping a printed field focuses its input.

## Accessibility and interaction

- Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- A glass lens glides between the printed fields as focus moves, and the card flips to its back for the security code, or stays on the front and frames the four digit code for American Express.
- Hover tilts the card toward the pointer, dragging spins it and lands on the nearer face, and tapping a printed field focuses its input.

## Motion

- Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- Brand detection wipes a new material across the card from the logo corner (ink blue for Visa, warm black for Mastercard, brushed platinum for American Express, paper white for Discover) while the network logo springs in.
- A glass lens glides between the printed fields as focus moves, and the card flips to its back for the security code, or stays on the front and frames the four digit code for American Express.

## Responsive and platform behavior

- Hover tilts the card toward the pointer, dragging spins it and lands on the nearer face, and tapping a printed field focuses its input.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Test checkout

Use a sample card and focus the security code to flip the card. This demo simulates payment locally.

````csharp
new CardMirrorForm
{
    TestCards = [new("Visa", "4242424242424242", "Emma Collins", "1234", "123")],
    OnSubmit = _ => Task.Delay(900),
};
````

## Related

- [Holo card](https://awaui.com/arc/components/holo-card.md): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card to article](https://awaui.com/arc/components/card-to-article.md): Summary card expanding smoothly into a full editorial article.
- [Control center](https://awaui.com/arc/components/control-center.md): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](https://awaui.com/arc/components/link-unfurl.md): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](https://awaui.com/arc/components/sheet-stack.md): Layered depth-scaled stacked modal sheets.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardMirrorForm.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
