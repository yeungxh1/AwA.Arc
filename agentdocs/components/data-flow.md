# Data flow

> Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.DataFlow`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/data-flow
- Canonical markdown: https://awaui.com/arc/components/data-flow.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/data-flow (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.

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
new DataFlow
{
    Sources = DataFlow.DefaultSources,
    Destinations = DataFlow.DefaultDestinations,
    Core = new DataFlowCore("Transform", CountLabel: "processed", CountStart: 12_480),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | `set` | `configuration` | Color of processed squares, outgoing trails, and active highlights. |
| `Badge` | `string?` | `null` | `set` | `configuration` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | `set` | `configuration` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | `set` | `configuration` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Caption text rendered with the component. |
| `Core` | `DataFlowCore` | `Transform / 12,480 processed` | `set` | `configuration` | Central processing core label, hover tag, count word, and starting count. |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Controls the default playing behavior or state. |
| `EventsPerSecond` | `double` | `18` | `set` | `configuration` | Event rate multiplier hint (clamped to 1–60; default 18 matches 1× pace). |
| `FilterRatio` | `double` | `0.14` | `set` | `configuration` | Fraction of records thinned out on partial destinations when custom destinations are not supplied (0–0.5; default 0.14). |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `DataFlowLabels` | `DataFlowLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | `set` | `configuration` | Controls the paused setting. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Destinations` | `IReadOnlyList<DataFlowDestination>?` | `Warehouse, Dashboard, Alerts` | `set` | `data` | Right-column consumers with Share (0–1) thinning (Alerts defaults to 0.34). |
| `Sources` | `IReadOnlyList<DataFlowSource>?` | `App, Database, Events` | `set` | `data` | Left-column producers with label, meta, hover detail, and brand mark. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `DashboardUpdates` | `long` | `not extracted` | `get` | `read-only` | Read-only dashboard updates state exposed by the component. |
| `EventsFiltered` | `long` | `not extracted` | `get` | `read-only` | Read-only events filtered state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `ProcessedCount` | `long` | `not extracted` | `get` | `read-only` | Read-only processed count state exposed by the component. |
| `RowsStored` | `long` | `not extracted` | `get` | `read-only` | Read-only rows stored state exposed by the component. |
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

### `DataFlowCore` (record)

Configuration for the central processing core of DataFlow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `HoverDetail` | `string?` | `` | Text data supplied by the consuming application. |
| `CountLabel` | `string` | `` | Text data supplied by the consuming application. |
| `CountStart` | `long` | `` | Numeric value supplied by the consuming application. |

### `DataFlowDestination` (record)

A destination node in DataFlow with optional Share thinning (0–1).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |
| `HoverDetail` | `string?` | `` | Text data supplied by the consuming application. |
| `Share` | `double` | `` | Numeric value supplied by the consuming application. |
| `Mark` | `IllustrationBrandMark` | `` | Structured data supplied by the consuming application. |

### `DataFlowLabels` (class)

Every visible word of a DataFlow (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stream` | `string` | `` | Text data supplied by the consuming application. |
| `StreamDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Transform` | `string` | `` | Text data supplied by the consuming application. |
| `TransformDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Warehouse` | `string` | `` | Text data supplied by the consuming application. |
| `WarehouseDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Realtime` | `string` | `` | Text data supplied by the consuming application. |
| `RealtimeDetail` | `string` | `` | Text data supplied by the consuming application. |
| `ProcessedWord` | `string` | `` | Text data supplied by the consuming application. |
| `EventsPerSecond` | `Func<int, string>` | `` | Event rate multiplier hint (clamped to 1–60; default 18 matches 1× pace). |
| `Rows` | `Func<long, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Updates` | `Func<long, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Ingest` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TransformStep` | `string` | `` | Text data supplied by the consuming application. |
| `StoreStep` | `string` | `` | Text data supplied by the consuming application. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `DataFlowSource` (record)

A source node in DataFlow (label/name, optional meta subtitle, hover detail, and brand mark).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `HoverDetail` | `string?` | `` | Text data supplied by the consuming application. |
| `Mark` | `IllustrationBrandMark` | `` | Structured data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |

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

## Implementation notes

Official Arc animated Data Flow illustration: sources (App, Database, Events) on the left, a central Transform processing core with a rotating dashed ring, ripple pulse, and live processed counter, and destinations (Warehouse, Dashboard, Alerts with `share: 0.34`) on the right. Raw records leave as hollow dots with curved trails, morph inside the core into solid accent squares, and fan out smoothly; hovering any node slows the flow on a spring, highlights its path, and displays its detail tag.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- Official Arc animated Data Flow illustration: sources (App, Database, Events) on the left, a central Transform processing core with a rotating dashed ring, ripple pulse, and live processed counter, and destinations (Warehouse, Dashboard, Alerts with `share: 0.34`) on the right.
- Raw records leave as hollow dots with curved trails, morph inside the core into solid accent squares, and fan out smoothly; hovering any node slows the flow on a spring, highlights its path, and displays its detail tag.

## Responsive and platform behavior

- Raw records leave as hollow dots with curved trails, morph inside the core into solid accent squares, and fan out smoothly; hovering any node slows the flow on a spring, highlights its path, and displays its detail tag.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Sources → Transform core → Destinations

Official Arc Data Flow: App, Database (Supabase), and Events (Stripe webhooks) emit hollow dots along curved paths into the Transform core (rotating dashed ring + ripple + live processed count), where they morph into solid accent squares and fan out to Warehouse, Dashboard, and Alerts (Slack, share: 0.34). Hover any node to slow the flow and highlight its path.

````csharp
new DataFlow
{
    Sources = DataFlow.DefaultSources,
    Destinations = DataFlow.DefaultDestinations,
    Core = new DataFlowCore("Transform", CountLabel: "processed", CountStart: 12_480),
};
````

### Custom pipeline & reduced-motion poster

Configure domain Sources, Destinations (with per-destination Share thinning), and Core metadata. Reduced motion renders a still frame with raw dots on incoming paths and solid squares on outgoing paths.

````csharp
new DataFlow
{
    MotionLevelOverride = ArcMotionLevel.Reduced,
    Core = new DataFlowCore("Enrich", CountLabel: "events", CountStart: 48_210),
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/DataFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
