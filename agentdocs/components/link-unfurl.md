# Link unfurl

> Rich URL preview unfurl card with metadata and favicon.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.LinkUnfurl`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/link-unfurl
- Canonical markdown: https://awaui.com/arc/components/link-unfurl.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need rich URL preview unfurl card with metadata and favicon.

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

new LinkUnfurl();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoExpand` | `bool` | `true` | `set` | `configuration` | Unfurls a preview card immediately upon resolution (default true). When false, links stay folded until activated. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Pastes the first sample 1.1s after mount unless someone has interacted or IsPaused is true. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Opens and folds cards instantly without morphing, freezes the loading sweep, and disables autoplay. |
| `Label` | `string` | `"Message #trail-club"` | `set` | `configuration` | The message field's accessible name (e.g. `"Message #trail-club"`). |
| `Labels` | `LinkUnfurlLabels` | `LinkUnfurlLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LinkAccent` | `Color?` | `null` | `set` | `configuration` | Optional accent color for unfurled inline link chips; null uses theme Accent. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `Placeholder` | `string` | `"Message #trail-club"` | `set` | `configuration` | Placeholder text shown when the message is empty. |
| `Speed` | `double` | `1` | `set` | `configuration` | Time multiplier for the unfurl morph and simulated fetch (0.1 to 10, default 1.0). |
| `Text` | `string?` | `null` | `set` | `configuration` | Initial or controlled message text (null defaults to Message). |
| `Width` | `double?` | `null` | `set` | `configuration` | Optional explicit composer width in pixels (defaults to responsive max-width 576px). |
| `Samples` | `IReadOnlyList<LinkUnfurlPreview>?` | `null` | `set` | `data` | Sample links offered as pill buttons in the toolbar; null defaults to Previews, while an empty list hides the sample buttons and `"Try"` label. |
| `OnLinkResolved` | `Action<LinkUnfurlPreview>?` | `null` | `set` | `callback` | Backwards-compatible callback invoked when a link resolves to a preview. |
| `OnReady` | `Action<LinkUnfurl>?` | `null` | `set` | `callback` | Callback invoked once the component instance is mounted so callers can call Replay, Paste, etc. |
| `OnSend` | `Action<string, IReadOnlyList<LinkUnfurlPreview>>?` | `null` | `set` | `callback` | Backwards-compatible send callback receiving `(messageText, resolvedPreviews)`. |
| `Resolver` | `Func<string, CancellationToken, Task<LinkUnfurlPreview>>?` | `null` | `set` | `callback` | Optional async resolver fetching a LinkUnfurlPreview for a pasted address. Returning null marks the link as Failed (stays inline and retries on click). When null, matches Samples by address or builds a plain preview after the simulated 1.15s fetch. |
| `SendHandler` | `Func<LinkUnfurlMessage, Task>?` | `null` | `set` | `callback` | Optional async handler invoked on send: holds the composer with a spinner until completed, then clears and shows the success check; throws to display an error alert under the composer while keeping the message. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentText` | `string` | `not extracted` | `get` | `read-only` | Read-only current text state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is sending state exposed by the component. |
| `Links` | `IReadOnlyList<LinkUnfurlLink>` | `not extracted` | `get` | `read-only` | Read-only links state exposed by the component. |
| `SendError` | `string?` | `not extracted` | `get` | `read-only` | Read-only send error state exposed by the component. |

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

### `LinkUnfurlLabels` (class)

Customizable UI labels and accessible announcements for LinkUnfurl (English by default).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `KeyHint` | `string` | `` | Text data supplied by the consuming application. |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `Sending` | `string` | `` | Text data supplied by the consuming application. |
| `Try` | `string` | `` | Text data supplied by the consuming application. |
| `SamplesGroup` | `string` | `` | Text data supplied by the consuming application. |
| `SamplePaste` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SampleLoading` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SampleCollapse` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SampleShow` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LinkLoading` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LinkReady` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LinkFailed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Card` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CollapsePreview` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RemoveLink` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceAdded` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceShown` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceReady` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceCollapsed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRemoved` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceFailed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceSent` | `string` | `` | Text data supplied by the consuming application. |
| `SendFailed` | `string` | `` | Text data supplied by the consuming application. |

### `LinkUnfurlLink` (class)

One link inside LinkUnfurl: its id, normalized URL, original address text, status, and preview.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The link's unique id within its composer. |
| `Url` | `string` | `` | The normalized URL (`https://` added before bare `www.`). |
| `Address` | `string` | `` | The address as it appears in the message text. |
| `Status` | `LinkUnfurlStatus` | `` | Whether the preview is loading, ready, or failed. |
| `Preview` | `LinkUnfurlPreview?` | `` | The resolved preview; null while loading or after failure. |
| `IsExpanded` | `bool` | `` | Whether the link's preview card is currently expanded (or expanding). |

### `LinkUnfurlMessage` (class)

Payload sent by LinkUnfurl: plain text with link addresses and resolved previews in document order.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The message text with every link written out as its address. |
| `Previews` | `IReadOnlyList<LinkUnfurlPreview>` | `` | The resolved previews in the order their links appear. |

### `LinkUnfurlPreview` (record)

Resolved link metadata card inside LinkUnfurl (Open Graph / oEmbed preview): site, title, optional description, optional 1.91:1 share image or procedural artwork, and optional 16px favicon. A preview without media shows a text-only card; one without a favicon draws the site's initial monogram.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Address` | `string` | `` | The address as it appears in the message text. |
| `SiteName` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `ArtKind` | `int` | `` | Numeric value supplied by the consuming application. |
| `Url` | `string` | `` | The normalized URL (`https://` added before bare `www.`). |
| `Site` | `string` | `` | Text data supplied by the consuming application. |
| `Image` | `Bitmap?` | `` | Optional raster share image rendered cover-fitted at 1.91:1. |
| `ImageAlt` | `string?` | `` | Accessible description of the preview image; null/empty marks it decorative. |
| `Favicon` | `Bitmap?` | `` | Optional raster favicon drawn at 16px in inline chips and cards (14px on sample buttons). |
| `ArtworkPainter` | `Action<DrawingContext, Rect>?` | `` | Optional procedural vector painter for the 1.91:1 share media box. |
| `FaviconPainter` | `Action<DrawingContext, Rect>?` | `` | Optional procedural vector painter for the square favicon slot. |
| `HasMedia` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Monogram` | `string` | `` | First letter or digit of SiteName in upper case (drawn when no favicon is supplied). |

### `LinkUnfurlStatus` (enum)

Lifecycle state of a link inside LinkUnfurl.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Loading` | `` | `0` | The preview is being fetched: the inline chip shows its short address under a loading sweep with a breathing globe. |
| `Ready` | `` | `1` | The preview resolved: the inline chip shows its favicon and title and can unfurl into its card. |
| `Failed` | `` | `2` | No preview could be found: the link keeps its short address, has no card, and retries when activated. |

## Implementation notes

Message composer with continuous inline link unfurling (Arc Link unfurl, design reference). Paste an address, type one followed by a space, or tap a sample pill to turn it into an inline link chip with a loading shimmer sweep and breathing globe. Once resolved, the favicon pops in, the title rolls up, the chip eases to its natural width, and the preview card continuously morphs directly out of the chip (width leading, height following, favicon locked onto the chip's favicon, flight lift shadow, 1.91:1 cover media settling from 1.08× zoom) while the toolbar glides smoothly underneath. Click the chip, press Alt+Enter after it, click the card's collapse button, or drag the card upward to fold it back into the inline chip with velocity-preserving spring physics. Zero DOM rebuilds occur during sweeps, morphs, drags, sends, or state updates.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Once resolved, the favicon pops in, the title rolls up, the chip eases to its natural width, and the preview card continuously morphs directly out of the chip (width leading, height following, favicon locked onto the chip's favicon, flight lift shadow, 1.91:1 cover media settling from 1.08× zoom) while the toolbar glides smoothly underneath.
- Click the chip, press Alt+Enter after it, click the card's collapse button, or drag the card upward to fold it back into the inline chip with velocity-preserving spring physics.
- Zero DOM rebuilds occur during sweeps, morphs, drags, sends, or state updates.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### LinkUnfurl

Rich URL preview unfurl card with metadata and favicon.

````csharp
using AwA.Arc.Special;

new LinkUnfurl();
````

## Related

- [Holo card](https://awaui.com/arc/components/holo-card.md): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](https://awaui.com/arc/components/card-mirror-form.md): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](https://awaui.com/arc/components/card-to-article.md): Summary card expanding smoothly into a full editorial article.
- [Control center](https://awaui.com/arc/components/control-center.md): Compact quick-settings tile grid inspired by OS control centers.
- [Sheet stack](https://awaui.com/arc/components/sheet-stack.md): Layered depth-scaled stacked modal sheets.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/LinkUnfurl.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
