# Wallet stack

> Interactive vertical stack of layered pass/payment cards.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.WalletStack`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/wallet-stack
- Canonical markdown: https://awaui.com/arc/components/wallet-stack.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive vertical stack of layered pass/payment cards.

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
using AwA.Arc.Special;

new WalletStack();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | `set` | `configuration` | Culture used to format balances, activity amounts, and header integers (`en-US` when null). |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO 4217 currency code for balances and activity (default `"USD"`). |
| `CurrencySymbol` | `string` | `"$"` | `set` | `configuration` | Backwards-compatible currency symbol override when set to a value other than `"$"` with default Currency. |
| `IsFanEnabled` | `bool` | `true` | `set` | `configuration` | Whether hovering with a mouse fans the stack and lifts hovered cards (default true). |
| `IsTiltEnabled` | `bool` | `true` | `set` | `configuration` | Whether hovered cards tilt toward the mouse and shift their specular light (default true). |
| `Label` | `string` | `"Mira’s wallet"` | `set` | `configuration` | The heading above the stack, also its accessible name. |
| `Labels` | `WalletStackLabels?` | `null` | `set` | `configuration` | Optional localized labels override; when null, defaults resolve from the active localization catalogs. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `Position` | `int?` | `null` | `set` | `configuration` | Optional initial/controlled index of the front card. |
| `SelectedCard` | `WalletStackCard?` | `null` | `set` | `configuration` | Optional initial/controlled open card. |
| `SelectedCardId` | `string?` | `null` | `set` | `configuration` | Optional initial/controlled open card id. |
| `Width` | `double?` | `null` | `set` | `configuration` | Optional explicit wallet width in px (defaults to max 296px; scales every cqw detail proportionally). |
| `Cards` | `IReadOnlyList<WalletStackCard>?` | `null` | `set` | `data` | Cards in stack order (index 0 in front). Defaults to Cards. |
| `OnCardSelectionChanged` | `Action<WalletStackCard, WalletStackCard>?` | `null` | `set` | `callback` | Rich selection callback receiving `(oldCard, newCard)`. |
| `OnPositionChanged` | `Action<int, int, WalletStackCard>?` | `null` | `set` | `callback` | Callback invoked when another card comes to the front: `(oldPosition, newPosition, frontCard)`. |
| `OnSelectedCardChanged` | `Action<WalletStackCard>?` | `null` | `set` | `callback` | Backwards-compatible callback invoked when a card opens, switches, or returns to the stack. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelectedCard` | `WalletStackCard?` | `not extracted` | `get` | `read-only` | Read-only current selected card state exposed by the component. |
| `FrontIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only front index state exposed by the component. |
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

### `WalletStackCard` (record)

A single payment, transit, or membership card inside WalletStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Issuer` | `string` | `` | Text data supplied by the consuming application. |
| `Product` | `string` | `` | Text data supplied by the consuming application. |
| `LastFour` | `string` | `` | Text data supplied by the consuming application. |
| `Holder` | `string` | `` | Text data supplied by the consuming application. |
| `Expires` | `string?` | `` | Text data supplied by the consuming application. |
| `Material` | `WalletStackMaterial` | `` | Structured data supplied by the consuming application. |
| `Balance` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `BalanceLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Transactions` | `IReadOnlyList<WalletStackTransaction>` | `` | Collection data supplied by the consuming application. |
| `Tint` | `Color?` | `` | Structured data supplied by the consuming application. |
| `ShowNetwork` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `NetworkMark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Artwork` | `Bitmap?` | `` | Structured data supplied by the consuming application. |

### `WalletStackLabels` (class)

Every text a WalletStack shows or speaks, with English defaults. Replace properties to localize headers, card face labels, and announcements.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CountBefore` | `Func<int, string>` | `` | Text before the front card's number in the header count ("" in English). |
| `CountAfter` | `Func<int, string>` | `` | Text after the front card's number in the header count, given total cards (" of 4"). |
| `AllCards` | `string` | `` | The header pill button that returns the open card to the stack. |
| `ValidThru` | `string` | `` | Small label printed above the expiry date on each card face. |
| `NetworkName` | `string` | `` | Wordmark next to the built-in fictional network mark. |
| `KeyboardHint` | `string` | `` | Keyboard hint describing the stack to screen readers. |
| `CardName` | `Func<WalletStackCard, int, int, string, string>` | `` | Accessible name for one card given the card, its 1-based position, total count, and formatted balance. |
| `FrontAnnouncement` | `Func<WalletStackCard, int, int, string>` | `` | Announcement when another card comes to the front. |
| `OpenAnnouncement` | `Func<WalletStackCard, string>` | `` | Announcement when a card opens. |
| `ActivityName` | `Func<WalletStackCard, string>` | `` | Accessible name of the open card's activity region. |
| `TransactionsName` | `Func<WalletStackCard, string>` | `` | Accessible name of the open card's transaction list. |

### `WalletStackMaterial` (enum)

Physical card finish rendered by WalletStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Metal` | `` | `0` | Brushed metal: turned radial grain, fine horizontal brushing, and a soft glint. The default. |
| `Black` | `` | `1` | A dark card with fine grain and an engraved guilloche rosette. |
| `Glass` | `` | `2` | Frosted glass: cards and background behind show through, blurred and saturated. |
| `Color` | `` | `3` | A deep solid color picked by Tint. |

### `WalletStackTransaction` (record)

One recent transaction listed beneath an expanded WalletStackCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Merchant` | `string` | `` | Text data supplied by the consuming application. |
| `Detail` | `string` | `` | Text data supplied by the consuming application. |
| `Amount` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Avatar` | `Bitmap?` | `` | Structured data supplied by the consuming application. |
| `AvatarInitials` | `string?` | `` | Text data supplied by the consuming application. |

## Implementation notes

Interactive digital wallet stack (Arc Wallet stack, design reference): brushed metal, guilloche black, frosted glass (with real compositor backdrop blur), and deep OKLCH color finishes; gold/silver EMV chip, contactless mark, embossed card number, orbit network mark, and pointer-tracked specular light. Hover to fan the deck and lift/tilt cards, drag vertically (1:1 with iOS rubber-banding and 0.2s momentum projection) or use arrow keys to cycle cards, and click/Enter to raise a card into its counting-up balance and staggered recent activity. Zero DOM rebuilds occur during springs, hover, tilt, drags, count rolls, or activity transitions.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Interactive digital wallet stack (Arc Wallet stack, design reference): brushed metal, guilloche black, frosted glass (with real compositor backdrop blur), and deep OKLCH color finishes; gold/silver EMV chip, contactless mark, embossed card number, orbit network mark, and pointer-tracked specular light.
- Zero DOM rebuilds occur during springs, hover, tilt, drags, count rolls, or activity transitions.

## Responsive and platform behavior

- Interactive digital wallet stack (Arc Wallet stack, design reference): brushed metal, guilloche black, frosted glass (with real compositor backdrop blur), and deep OKLCH color finishes; gold/silver EMV chip, contactless mark, embossed card number, orbit network mark, and pointer-tracked specular light.
- Hover to fan the deck and lift/tilt cards, drag vertically (1:1 with iOS rubber-banding and 0.2s momentum projection) or use arrow keys to cycle cards, and click/Enter to raise a card into its counting-up balance and staggered recent activity.
- Zero DOM rebuilds occur during springs, hover, tilt, drags, count rolls, or activity transitions.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### WalletStack

Interactive vertical stack of layered pass/payment cards.

````csharp
using AwA.Arc.Special;

new WalletStack();
````

## Related

- [Holo card](https://awaui.com/arc/components/holo-card.md): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](https://awaui.com/arc/components/card-mirror-form.md): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](https://awaui.com/arc/components/card-to-article.md): Summary card expanding smoothly into a full editorial article.
- [Control center](https://awaui.com/arc/components/control-center.md): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](https://awaui.com/arc/components/link-unfurl.md): Rich URL preview unfurl card with metadata and favicon.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/WalletStack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
