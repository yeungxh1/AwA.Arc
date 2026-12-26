# Observability trace

> Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.ObservabilityTrace`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/observability-trace
- Canonical markdown: https://awaui.com/arc/components/observability-trace.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new ObservabilityTrace();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | `set` | `configuration` | Color of the playhead, running spans, packets, and the slow span. Defaults to the accent token; errors stay on the danger token. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Optional visible caption under the diagram. |
| `HideMap` | `bool` | `false` | `set` | `configuration` | Show the waterfall alone. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible description of the diagram. Built from the spans, the slow span, and the failures when left out. |
| `Labels` | `ObservabilityTraceLabels` | `ObservabilityTraceLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (otherwise the theme's motion level). |
| `Paused` | `bool` | `false` | `set` | `configuration` | Hold the diagram still. |
| `Speed` | `double` | `1` | `set` | `configuration` | Scale playback speed. |
| `Title` | `string?` | `null` | `set` | `configuration` | Name of the traced request in the header. Defaults to the root span name. |
| `Services` | `IReadOnlyList<TraceService>?` | `null` | `set` | `data` | Name the services referenced by spans. |
| `Spans` | `IReadOnlyList<TraceSpan>?` | `null` | `set` | `data` | Supply operations with start and duration in milliseconds. |
| `CaptionContent` | `Node?` | `null` | `set` | `slot` | Optional rich caption content under the diagram (used instead of Caption when set). |
| `Class` | `string?` | `null` | `set` | `shared` | Extra classes on the root figure. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Inline styles on the root figure. |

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

### `ObservabilityTraceLabels` (record)

Words shown by ObservabilityTrace.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Slow` | `string` | `` | Text data supplied by the consuming application. |
| `Error` | `string` | `` | Text data supplied by the consuming application. |
| `Spans` | `string` | `` | The spans of one trace. Defaults to a 7 span checkout trace. |
| `Services` | `string` | `` | Names and marks for the service map. Defaults to Gateway, Auth, Checkout, Inventory, Postgres, Payments, Email. A service without an entry is named after its id. |

### `TraceService` (record)

Name and mark of one service in the ObservabilityTrace service map.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Accessible description of the diagram. Built from the spans, the slow span, and the failures when left out. |
| `Icon` | `string?` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `IconContent` | `Node?` | `` | Any node used as the mark instead of Icon (rendered at 16 by 16 over the node). |

### `TraceSpan` (record)

One span of the trace shown by ObservabilityTrace. StartMs and DurationMs are in milliseconds. Spans are ordered as a tree by ParentId, then by start.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Service` | `string` | `` | Text data supplied by the consuming application. |
| `StartMs` | `double` | `` | Numeric value supplied by the consuming application. |
| `DurationMs` | `double` | `` | Numeric value supplied by the consuming application. |
| `ParentId` | `string?` | `` | Text data supplied by the consuming application. |
| `Error` | `string?` | `` | Text data supplied by the consuming application. |
| `Slow` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Failed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsFailed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

An animated distributed trace illustration. A playhead sweeps the trace and the waterfall builds itself span by span: rows slide in as their span starts, bars grow in the accent while they run and settle to neutral when they end, and the trace duration counts up in the header. Beside it a small service map lights up each service as a packet carries the request along its edge. Once the trace completes, the slow span is highlighted with its duration and the path to its service lights up, while a failed span turns red with a badge and a dot on its service. Hovering a span or a service highlights both and shows a short tag (mouse only). The whole story is a pure function of time on a single DrawingSurface; the component never rebuilds per frame. The loop runs only while something moves: it stops when paused (after easing to rest), at speed 0, off screen, while the window is hidden, and under reduced motion (which shows the finished trace).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- An animated distributed trace illustration.
- The loop runs only while something moves: it stops when paused (after easing to rest), at speed 0, off screen, while the window is hidden, and under reduced motion (which shows the finished trace).

## Responsive and platform behavior

- Hovering a span or a service highlights both and shows a short tag (mouse only).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Checkout request

Follow the playhead through checkout. Find the slow payment call and the failed email request.

````csharp
new ObservabilityTrace();
````

### Compact waterfall

A paused request with a custom span tree and no service map.

````csharp
new ObservabilityTrace
{
    HideMap = true, Paused = true, Title = "GET /search",
    Spans = [new("root", "GET /search", "api", 0, 180), new("query", "index.lookup", "search", 15, 150, "root", Slow: true)],
};
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](https://awaui.com/arc/components/model-training.md): Live loss curve & gradient descent step training diagram.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/ObservabilityTrace.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
