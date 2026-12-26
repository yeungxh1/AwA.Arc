# Multi-region failover

> 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.MultiRegionFailover`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/multi-region-failover
- Canonical markdown: https://awaui.com/arc/components/multi-region-failover.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/multi-region-failover (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.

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
new MultiRegionFailover
{
    Hostname = "api.acme.dev",
    RequestsPerSecond = 12_000,
    LatencyMs = 38,
    Regions = ["us-east-1", "eu-west-1"],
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
| `Controls` | `bool` | `true` | `set` | `configuration` | Shows the 6-step scrubber bar and Pause button below the stage (default true). |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Controls the default playing behavior or state. |
| `Hostname` | `string` | `"api.acme.dev"` | `set` | `configuration` | Hostname displayed beneath the load balancer pedestal. |
| `IsAutomatic` | `bool` | `true` | `set` | `configuration` | When true (default), loops automatically through all 6 failover stages; when false, stays balanced until FailRegion or step click. |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `MultiRegionFailoverLabels` | `MultiRegionFailoverLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LatencyMs` | `double` | `38` | `set` | `configuration` | Baseline p50 latency in ms of the primary region at 50/50 split (default 38 ms). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | `set` | `configuration` | Controls the paused setting. |
| `PrimaryRegionLabel` | `string?` | `null` | `set` | `configuration` | Optional display name for the primary region (defaults to friendly name derived from region code, e.g. `"US East"`). |
| `RequestsPerSecond` | `double` | `12000` | `set` | `configuration` | Total requests per second emitted by worldwide users (default 12,000). |
| `SecondaryRegionLabel` | `string?` | `null` | `set` | `configuration` | Optional display name for the secondary region (defaults to friendly name derived from region code, e.g. `"EU West"`). |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Regions` | `IReadOnlyList<string>?` | `us-east-1, eu-west-1` | `set` | `data` | Region codes displayed above/below the two 6-instance slabs. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `PrimaryRegionChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked with the promoted region code. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePrimaryName` | `string` | `not extracted` | `get` | `read-only` | Read-only active primary name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `PrimaryRegion` | `int` | `not extracted` | `get` | `read-only` | Read-only primary region state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | `get` | `read-only` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | `get` | `read-only` | Read-only step count state exposed by the component. |
| `TrafficRegion` | `int` | `not extracted` | `get` | `read-only` | Read-only traffic region state exposed by the component. |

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

### `MultiRegionFailoverLabels` (class)

Every visible word of a MultiRegionFailover (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Users` | `string` | `` | Text data supplied by the consuming application. |
| `UsersDetail` | `string` | `` | Text data supplied by the consuming application. |
| `UsersHover` | `string` | `` | Text data supplied by the consuming application. |
| `Balancer` | `string` | `` | Text data supplied by the consuming application. |
| `BalancerDetail` | `string` | `` | Text data supplied by the consuming application. |
| `BalancerHover` | `string` | `` | Text data supplied by the consuming application. |
| `PrimaryHover` | `string` | `` | Text data supplied by the consuming application. |
| `SecondaryHover` | `string` | `` | Text data supplied by the consuming application. |
| `Healthy` | `string` | `` | Text data supplied by the consuming application. |
| `NoErrors` | `string` | `` | Text data supplied by the consuming application. |
| `OutOfRotation` | `string` | `` | Text data supplied by the consuming application. |
| `Recovering` | `string` | `` | Text data supplied by the consuming application. |
| `StepBalanced` | `string` | `` | Text data supplied by the consuming application. |
| `StepDegrade` | `string` | `` | Text data supplied by the consuming application. |
| `StepFailOver` | `string` | `` | Text data supplied by the consuming application. |
| `StepOneRegion` | `string` | `` | Text data supplied by the consuming application. |
| `StepRecover` | `string` | `` | Text data supplied by the consuming application. |
| `StepRebalance` | `string` | `` | Text data supplied by the consuming application. |
| `BalancedCaption` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DegradeCaption` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FailOverCaption` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OneRegionCaption` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RecoverCaption` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RebalanceCaption` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Official Arc animated Multi-Region Failover illustration on a layered 2.5D isometric stage: worldwide users stream requests along parabolic 3D arcs with floor shadows through a global load balancer (circular weight dial + split bar) to two six-instance isometric region platforms. The primary degrades, fails three `GET /healthz` checks, traffic shifts smoothly to the healthy region, then recovers with `200 OK` checks and ramps back to an even 50/50 split. Includes an interactive 6-step scrubber bar and full manual FailRegion / RecoverRegion drill API.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Official Arc animated Multi-Region Failover illustration on a layered 2.5D isometric stage: worldwide users stream requests along parabolic 3D arcs with floor shadows through a global load balancer (circular weight dial + split bar) to two six-instance isometric region platforms.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### 2.5D isometric failover stage

Official Arc Multi-Region Failover: worldwide users stream requests along parabolic 3D arcs with floor shadows through a global load balancer (circular weight dial + split bar) to two 6-instance isometric region slabs. Click any scrubber step (Balanced, Degrade, Fail over, One region, Recover, Rebalance) or click US East to jump directly.

````csharp
new MultiRegionFailover
{
    Hostname = "api.acme.dev",
    RequestsPerSecond = 12_000,
    LatencyMs = 38,
    Regions = ["us-east-1", "eu-west-1"],
};
````

### Custom regions & reduced-motion failover frame

Customize Hostname, region codes/names, and baseline traffic; under Reduced motion the stage shows the settled failover state and the step bar switches between settled frames.

````csharp
new MultiRegionFailover
{
    Hostname = "edge.northwind.cloud",
    RequestsPerSecond = 24_000,
    Regions = ["us-west-2", "ap-northeast-1"],
    PrimaryRegionLabel = "US West",
    SecondaryRegionLabel = "Tokyo",
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Data flow](https://awaui.com/arc/components/data-flow.md): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Payment flow](https://awaui.com/arc/components/payment-flow.md): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/MultiRegionFailover.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
