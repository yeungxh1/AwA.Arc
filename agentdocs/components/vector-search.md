# Vector search

> Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.VectorSearch`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/vector-search
- Canonical markdown: https://awaui.com/arc/components/vector-search.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/vector-search (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new VectorSearch
{
    Query = "How do I rotate a leaked API key?",
    TopK = 3,
    Dimensions = 1536,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Controls the accent color setting. |
| `Badge` | `string?` | `null` | `set` | `configuration` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | `set` | `configuration` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | `set` | `configuration` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Caption text rendered with the component. |
| `Controls` | `bool` | `true` | `set` | `configuration` | Shows the top 4-stage interactive step bar and Pause button. |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Controls the default playing behavior or state. |
| `Dimensions` | `int` | `1536` | `set` | `configuration` | Embedding dimension label displayed in the readout heading (default 1,536). |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `VectorSearchLabels` | `VectorSearchLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | `set` | `configuration` | Controls the paused setting. |
| `Query` | `string?` | `"How do I rotate a leaked API key?"` | `set` | `configuration` | Optional single query override (matches official Arc's `query` prop). |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `TopK` | `int` | `3` | `set` | `configuration` | Number of nearest documents highlighted and ranked (1–5; default 3). |
| `Documents` | `IReadOnlyList<VectorSearchDocument>?` | `18 articles (Billing, Access, Deploys)` | `set` | `data` | Corpus embedded and clustered onto the tilted 2.5D plane. |
| `Queries` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Preset queries cycled through across loops (defaults to 3 semantic queries). |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnResultsChanged` | `Action<string, IReadOnlyList<VectorSearchResult>>?` | `null` | `set` | `callback` | Callback invoked with query and ranked hits when results update. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `Results` | `IReadOnlyList<VectorSearchResult>` | `not extracted` | `get` | `read-only` | Read-only results state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | `get` | `read-only` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | `get` | `read-only` | Read-only step count state exposed by the component. |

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

### `IllustrationBrandMark` (enum)

Built-in crisp vector brand marks rendered natively via DrawingContext without external assets (100% NativeAOT &amp; NetWasm safe).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `AppWindow` | `` | `1` |  |
| `Supabase` | `` | `2` |  |
| `Stripe` | `` | `3` |  |
| `Warehouse` | `` | `4` |  |
| `Dashboard` | `` | `5` |  |
| `Slack` | `` | `6` |  |
| `Mastercard` | `` | `7` |  |
| `Bank` | `` | `8` |  |
| `Store` | `` | `9` |  |
| `NfcTap` | `` | `10` |  |
| `Cloudflare` | `` | `11` |  |
| `GitHub` | `` | `12` |  |
| `Notion` | `` | `13` |  |
| `Linear` | `` | `14` |  |
| `Database` | `` | `15` |  |
| `Webhook` | `` | `16` |  |
| `Server` | `` | `17` |  |

### `IllustrationPalette` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `` | Structured data supplied by the consuming application. |
| `Ink` | `Color` | `` | Structured data supplied by the consuming application. |
| `Secondary` | `Color` | `` | Structured data supplied by the consuming application. |
| `Muted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Success` | `Color` | `` | Structured data supplied by the consuming application. |
| `SuccessSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `` | Structured data supplied by the consuming application. |
| `WarningSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `` | Structured data supplied by the consuming application. |
| `DangerSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series1` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series2` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series3` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series4` | `Color` | `` | Structured data supplied by the consuming application. |

### `VectorSearchDocument` (record)

A document in a VectorSearch index.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Topic` | `string` | `` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `` | Text data supplied by the consuming application. |
| `SourceMark` | `IllustrationBrandMark` | `` | Structured data supplied by the consuming application. |
| `PlaneX` | `double?` | `` | Structured data supplied by the consuming application. |
| `PlaneY` | `double?` | `` | Structured data supplied by the consuming application. |

### `VectorSearchLabels` (class)

Every visible word of a VectorSearch (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `EmbedStep` | `string` | `` | Text data supplied by the consuming application. |
| `IndexStep` | `string` | `` | Text data supplied by the consuming application. |
| `QueryStep` | `string` | `` | Text data supplied by the consuming application. |
| `RankStep` | `string` | `` | Text data supplied by the consuming application. |
| `EmbeddedMetric` | `string` | `` | Text data supplied by the consuming application. |
| `LinksMetric` | `string` | `` | Text data supplied by the consuming application. |
| `HopsMetric` | `string` | `` | Text data supplied by the consuming application. |
| `EmbeddingHeading` | `string` | `` | Text data supplied by the consuming application. |
| `QueryHeading` | `string` | `` | Text data supplied by the consuming application. |
| `QueryChip` | `string` | `` | Text data supplied by the consuming application. |
| `ResultsHeading` | `string` | `` | Text data supplied by the consuming application. |
| `EmbedCaption` | `string` | `` | Text data supplied by the consuming application. |
| `IndexCaption` | `string` | `` | Text data supplied by the consuming application. |
| `QueryCaption` | `string` | `` | Text data supplied by the consuming application. |
| `RankCaption` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `VectorSearchResult` (record)

One result of a VectorSearch query.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Document` | `VectorSearchDocument` | `` | Structured data supplied by the consuming application. |
| `Score` | `double` | `` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Official Arc animated Vector Search illustration: documents drop onto a tilted 2.5D isometric embedding plane as tiny pages and fold into topic-colored points, dashed topic clusters and k-NN index links draw in, a semantic query is typed, embedded into a 16-bar signed bipolar vector, and lowered onto the plane on a vertical stem; a search signal hops along real shortest-path links toward the query before a widening elliptical ring lights the Top-K nearest documents with halos, connecting lines, floating similarity score chips, and a ranked readout list.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Official Arc animated Vector Search illustration: documents drop onto a tilted 2.5D isometric embedding plane as tiny pages and fold into topic-colored points, dashed topic clusters and k-NN index links draw in, a semantic query is typed, embedded into a 16-bar signed bipolar vector, and lowered onto the plane on a vertical stem; a search signal hops along real shortest-path links toward the query before a widening elliptical ring lights the Top-K nearest documents with halos, connecting lines, floating similarity score chips, and a ranked readout list.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Tilted 2.5D embedding plane & graph retrieval

Official Arc Vector Search: 18 help articles drop onto a tilted 2.5D embedding plane and fold into topic clusters (Billing, Access, Deploys); k-NN links connect neighbors, the query is typed and lowered on a vertical stem, a signal hops along shortest-path edges, and a widening ring lights the Top-K nearest documents with score chips and a ranked list.

````csharp
new VectorSearch
{
    Query = "How do I rotate a leaked API key?",
    TopK = 3,
    Dimensions = 1536,
};
````

### Custom corpus & reduced-motion answer frame

Index any custom document corpus and query; under Reduced motion every point, cluster, shortest path, match line, score chip, and ranked row renders immediately while the step bar still jumps between stages.

````csharp
new VectorSearch
{
    TopK = 3,
    MotionLevelOverride = ArcMotionLevel.Reduced,
    Query = "How do I configure spring physics?",
    Documents = customDocs,
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Data flow](https://awaui.com/arc/components/data-flow.md): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/VectorSearch.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
