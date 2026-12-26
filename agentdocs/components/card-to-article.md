# Card to article

> Summary card expanding smoothly into a full editorial article.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.CardToArticle`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/card-to-article
- Canonical markdown: https://awaui.com/arc/components/card-to-article.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need summary card expanding smoothly into a full editorial article.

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

new CardToArticle();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AspectRatio` | `double` | `1.333` | `set` | `configuration` | Width-to-height aspect ratio of the cards and article hero (default 4:3). |
| `ColumnBreakpoint` | `double` | `520` | `set` | `configuration` | Grid width at or below which the grid switches from 2 columns to 1 column (default 520). |
| `DismissOnBackdropClick` | `bool` | `true` | `set` | `configuration` | Whether clicking the blurred backdrop outside the sheet closes the article (default true). |
| `Labels` | `CardToArticleLabels` | `CardToArticleLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override. |
| `OpenItemId` | `string?` | `null` | `set` | `configuration` | Optional controlled open story id; null when closed. |
| `ReducedMotion` | `bool?` | `null` | `set` | `configuration` | Convenience reduced-motion override. |
| `Width` | `double?` | `null` | `set` | `configuration` | Optional explicit width in logical pixels (defaults to responsive 100% up to 680px). |
| `Items` | `IReadOnlyList<CardToArticleItem>?` | `null` | `set` | `data` | The stories, in grid order. Falls back to the four curated sample stories when null or empty. |
| `BodyTemplate` | `Func<object, Node>?` | `null` | `set` | `callback` | Optional template that builds a node for BodyData. |
| `OnOpenItemChanged` | `Action<CardToArticleItem>?` | `null` | `set` | `callback` | Backwards-compatible callback invoked with the newly opened item (or null when closed). |
| `OpenItemChanged` | `Action<CardToArticleOpenChangedEventArgs>?` | `null` | `set` | `callback` | Detailed callback raised whenever the open article changes, including old/new id and cause. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentOpenItemId` | `string?` | `not extracted` | `get` | `read-only` | Read-only current open item id state exposed by the component. |
| `OpenItem` | `CardToArticleItem?` | `not extracted` | `get` | `read-only` | Read-only open item state exposed by the component. |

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

### `CardToArticleChangeReason` (enum)

What opened, switched, or closed a CardToArticle article.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Programmatic` | `` | `0` | Code: OpenItemId changed, or Open / Close was called. |
| `Click` | `` | `1` | A pointer clicked or tapped a story card. |
| `Keyboard` | `` | `2` | Enter or Space activated a focused story card. |
| `CloseButton` | `` | `3` | The article's circular close button. |
| `Escape` | `` | `4` | The Escape key. |
| `Drag` | `` | `5` | The article was pulled down and released past the threshold or flicked downward. |
| `Wheel` | `` | `6` | The mouse wheel or trackpad scrolled up past the top of the article. |
| `Backdrop` | `` | `7` | The frosted backdrop outside the article sheet was clicked. |

### `CardToArticleItem` (record)

One editorial story card inside CardToArticle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Tag` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Meta` | `string` | `` | Text data supplied by the consuming application. |
| `Author` | `string` | `` | Text data supplied by the consuming application. |
| `Published` | `string` | `` | Text data supplied by the consuming application. |
| `Body` | `string` | `` | Text data supplied by the consuming application. |
| `SceneIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `ImageAlt` | `string?` | `` | Accessible text alternative for the hero illustration/image. |
| `Image` | `Bitmap?` | `` | Optional raster image cover-cropped over the card and article hero. |
| `Artwork` | `Action<DrawingContext, Rect>?` | `` | Optional custom vector painter drawn into the hero bounds. |
| `Avatar` | `Bitmap?` | `` | Optional author avatar bitmap; when null, renders author initials on a series color circle. |
| `BodyNode` | `Node?` | `` | Optional custom AwAUI node rendered as the article body instead of prose text. |
| `BodyData` | `object?` | `` | Optional arbitrary body data rendered via BodyTemplate. |

### `CardToArticleLabels` (class)

Customizable labels and accessible names for CardToArticle (English by default).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Close` | `string` | `` | The accessible name of the article's close button. |
| `CardName` | `Func<CardToArticleItem, string>` | `` | The accessible name of a card (default: title + reading time meta when present). |
| `ArticleName` | `Func<CardToArticleItem, string>` | `` | The accessible name of the open article dialog (default: the story's title). |

### `CardToArticleOpenChangedEventArgs` (class)

Event data raised when the open article of a CardToArticle changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldId` | `string?` | `` | The id of the article that was open before; null when none was. |
| `NewId` | `string?` | `` | The id of the article that is open now; null when closed. |
| `Reason` | `CardToArticleChangeReason` | `` | What caused the change. |

## Implementation notes

Editorial grid of story cards that morph smoothly via shared-element FLIP spring physics into a full centered reading sheet (Arc Card to article, design reference). Each card renders its cover-cropped illustration, bottom scrim, frosted tag pill, balanced headline, and reading time at proportional fractions of its width W so the card and article hero are geometrically identical at two scales. Opening grows the sheet out of the card on a critically damped 0.52s spring while counter-scaling the body and close button, compensating corner radii for non-uniform scale, blurring the page backdrop, staggering the body rise, and popping in the circular frosted close button. Closing flies the sheet back onto the card on a 0.44s spring with momentum-preserving mid-flight reversal.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Editorial grid of story cards that morph smoothly via shared-element FLIP spring physics into a full centered reading sheet (Arc Card to article, design reference).
- Opening grows the sheet out of the card on a critically damped 0.52s spring while counter-scaling the body and close button, compensating corner radii for non-uniform scale, blurring the page backdrop, staggering the body rise, and popping in the circular frosted close button.
- Closing flies the sheet back onto the card on a 0.44s spring with momentum-preserving mid-flight reversal.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Each card renders its cover-cropped illustration, bottom scrim, frosted tag pill, balanced headline, and reading time at proportional fractions of its width W so the card and article hero are geometrically identical at two scales.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### CardToArticle

Summary card expanding smoothly into a full editorial article.

````csharp
using AwA.Arc.Special;

new CardToArticle();
````

## Related

- [Holo card](https://awaui.com/arc/components/holo-card.md): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](https://awaui.com/arc/components/card-mirror-form.md): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Control center](https://awaui.com/arc/components/control-center.md): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](https://awaui.com/arc/components/link-unfurl.md): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](https://awaui.com/arc/components/sheet-stack.md): Layered depth-scaled stacked modal sheets.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardToArticle.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
