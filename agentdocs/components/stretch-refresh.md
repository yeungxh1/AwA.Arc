# Stretch refresh

> Elastic pull-down stretch-to-refresh spring indicator.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.StretchRefresh`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/stretch-refresh
- Canonical markdown: https://awaui.com/arc/components/stretch-refresh.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need elastic pull-down stretch-to-refresh spring indicator.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new StretchRefresh();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Height` | `float?` | `null` | `set` | `configuration` | Optional height in logical pixels (defaults to 368 px). |
| `Labels` | `StretchRefreshLabels` | `StretchRefreshLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MaxWidth` | `float?` | `null` | `set` | `configuration` | Optional max width in logical pixels (defaults to 376 px when Width is unset). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (Full, Reduced, or Off). |
| `Narrow` | `bool?` | `null` | `set` | `configuration` | Optional override forcing frameless narrow mode (auto-enabled when viewport width &lt;= 475 px). |
| `SimulatedLatency` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Simulated latency used when neither RefreshHandler nor custom async timing is supplied (default 1150 ms). |
| `Subtitle` | `string?` | `"Updated 12 min ago"` | `set` | `configuration` | A short status under the heading, such as "Updated 12 min ago". Changes rise in. |
| `Threshold` | `float` | `72` | `set` | `configuration` | The pull, in px after resistance, that arms a refresh (72 by default). |
| `Title` | `string` | `"Northbeam activity"` | `set` | `configuration` | The heading above the feed; also names the feed region for screen readers. |
| `Width` | `float?` | `null` | `set` | `configuration` | Optional fixed width in logical pixels. |
| `Items` | `IReadOnlyList<StretchRefreshActivity>?` | `null` | `set` | `data` | Backwards-compatible activity list; prefer ItemsSource for generic or observable collections. |
| `ItemsSource` | `IEnumerable?` | `null` | `set` | `data` | The rows, newest first. Supports any IEnumerable and animates INotifyCollectionChanged updates. |
| `ItemKeySelector` | `Func<object, object>?` | `null` | `set` | `callback` | Stable key for each item across refreshes. Null defaults to Id or the item itself. |
| `ItemTemplate` | `Func<object, Node>?` | `null` | `set` | `callback` | Custom row builder. When null, StretchRefreshActivity renders as StretchRefreshActivityRow and other items as text. |
| `OnReady` | `Action<StretchRefresh>?` | `null` | `set` | `callback` | Callback invoked on mount with this instance for imperative control (RefreshAsync, Reset). |
| `OnRefresh` | `Func<IReadOnlyList<StretchRefreshActivity>>?` | `null` | `set` | `callback` | Backwards-compatible synchronous refresh callback returning newly prepended activities. |
| `OnRefreshCompleted` | `Action<int>?` | `null` | `set` | `callback` | Backwards-compatible completion callback receiving the number of prepended items. |
| `OnRefreshCompletedDetail` | `Action<StretchRefreshCompletedEventArgs>?` | `null` | `set` | `callback` | Raised when a refresh completes (or fails), with the result text or exception. |
| `OnRefreshStarted` | `Action<StretchRefreshStartedEventArgs>?` | `null` | `set` | `callback` | Raised when a refresh starts, before the handler runs. |
| `RefreshHandler` | `Func<CancellationToken, Task<string>>?` | `null` | `set` | `callback` | Official async refresh handler. Update ItemsSource before returning a short result string (null/empty uses Done). Throwing enters Failed. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline style declarations applied to the component root. |
| `HasBuiltinChanges` | `bool` | `not extracted` | `get` | `read-only` | Read-only has builtin changes state exposed by the component. |
| `IsBusy` | `bool` | `not extracted` | `get` | `read-only` | Read-only is busy state exposed by the component. |
| `IsRefreshing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is refreshing state exposed by the component. |
| `PullOffset` | `double` | `not extracted` | `get` | `read-only` | Read-only pull offset state exposed by the component. |
| `RunPosition` | `double` | `not extracted` | `get` | `read-only` | Read-only run position state exposed by the component. |
| `RunPulse` | `double` | `not extracted` | `get` | `read-only` | Read-only run pulse state exposed by the component. |
| `SpinAngle` | `double` | `not extracted` | `get` | `read-only` | Read-only spin angle state exposed by the component. |
| `State` | `StretchRefreshState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |
| `Tension` | `double` | `not extracted` | `get` | `read-only` | Read-only tension state exposed by the component. |
| `TrackScale` | `double` | `not extracted` | `get` | `read-only` | Read-only track scale state exposed by the component. |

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

### `StretchRefreshActivity` (record)

One entry of an activity feed, shown by StretchRefreshActivityRow (the default row StretchRefresh uses when it has no ItemTemplate): a sentence " Actor action Target ", an optional quote and 4:3 photo, a meta line ("Billing · 12 min ago") and an unread dot.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Actor` | `string` | `` | Text data supplied by the consuming application. |
| `Action` | `string` | `` | Text data supplied by the consuming application. |
| `Target` | `string?` | `` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |
| `Quote` | `string?` | `` | Text data supplied by the consuming application. |
| `Tone` | `StretchRefreshActivityTone` | `` | Structured data supplied by the consuming application. |
| `IsUnread` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `AvatarSeed` | `int` | `` | Numeric value supplied by the consuming application. |
| `PhotoSeed` | `int?` | `` | Structured data supplied by the consuming application. |
| `Sentence` | `string` | `` | Text data supplied by the consuming application. |

### `StretchRefreshActivityTone` (enum)

The leading mark of a StretchRefreshActivity row.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` | A neutral receipt glyph (a payment, an invoice). |
| `Success` | `` | `1` | A green circled check (a passing build, a finished job). |
| `Danger` | `` | `2` | A red circled cross (a failed build, a rejected payment). |
| `Person` | `` | `3` | A round avatar for Actor (a generated OKLCH gradient). |

### `StretchRefreshCompletedEventArgs` (class)

Data of a refresh completion notification.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `` | What started the refresh. |
| `ResultText` | `string` | `` | The text the indicator shows and the status region announces: the handler's result, or the done or error label. |
| `Error` | `Exception?` | `` | The exception the refresh handler threw, or null when it succeeded. |
| `IsFailed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `StretchRefreshLabels` (class)

Every word a StretchRefresh shows or announces, in English by default. Replace the instance (or set its properties before the control is shown) to translate or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PullHint` | `string` | `` | The hint under the line while pulling: "Pull to refresh". |
| `ReleaseHint` | `string` | `` | The hint once the pull is past the threshold: "Release to refresh". |
| `Refreshing` | `string` | `` | Shown and announced while the refresh runs: "Refreshing". |
| `Done` | `string` | `` | The result when the refresh handler returns no text: "Up to date". |
| `Error` | `string` | `` | The exception the refresh handler threw, or null when it succeeded. |
| `RefreshButton` | `string` | `` | The accessible name of the refresh button: "Refresh". |

### `StretchRefreshStartedEventArgs` (class)

Data of a refresh start notification.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `` | What started the refresh. |

### `StretchRefreshState` (enum)

Where a StretchRefresh is in its pull and refresh cycle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | At rest: the sheet covers the well. |
| `Pulling` | `` | `1` | Being pulled, not yet far enough to refresh on release. |
| `Armed` | `` | `2` | Pulled past Threshold: letting go starts a refresh. |
| `Refreshing` | `` | `3` | Shown and announced while the refresh runs: "Refreshing". |
| `Done` | `` | `4` | The result when the refresh handler returns no text: "Up to date". |
| `Failed` | `` | `5` | The work failed; the error label shows until the sheet has settled again. |

### `StretchRefreshTrigger` (enum)

What started a refresh of a StretchRefresh.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pull` | `` | `0` | A mouse, pen or touch pull released past the threshold. |
| `Wheel` | `` | `1` | A wheel or trackpad pull at the top of the feed that went idle past the threshold. |
| `Button` | `` | `2` | The refresh button (pointer, Enter or Space). |
| `Code` | `` | `3` | A call to RefreshAsync. |

## Implementation notes

A feed that refreshes when it is pulled down past its top (1:1 AwAUI port of official TKCode.Arc StretchRefresh). A header with title, rise-swapping subtitle, and 36 px round refresh button sits over a muted well; the rows lie on a surface sheet that covers the well. Pulling the sheet down at the top of the feed (mouse, pen, touch, or wheel/trackpad scrolling up) moves it with rubber-band resistance `280·d / (d + 400)` while the sheet's top corners peel to 26 px, rows spread apart (`index · tension · 0.05`), and a 72 × 3 pill line grows from its centre until it reaches full length exactly at Threshold. Releasing past it runs RefreshHandler (or OnRefresh / built-in sample feed): the sheet rests at 60 px, the line runs back and forth, and the header glyph spins; on completion the result shows with a stroke-drawn check (or cross on failure), new rows drop in staggered while surviving rows FLIP-slide, and the sheet springs back. All continuous animations (pull, spring return, peel radius, meter fill/run/over-stretch, header icon spin/swap, status mark stroke-draw, row spread, FLIP slide, and row entrance) run via DrawingSurface + InvalidatePaint and imperative SetStyleOverride with ZERO per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Elastic pull-down stretch-to-refresh spring indicator.
- Releasing past it runs RefreshHandler (or OnRefresh / built-in sample feed): the sheet rests at 60 px, the line runs back and forth, and the header glyph spins; on completion the result shows with a stroke-drawn check (or cross on failure), new rows drop in staggered while surviving rows FLIP-slide, and the sheet springs back.
- All continuous animations (pull, spring return, peel radius, meter fill/run/over-stretch, header icon spin/swap, status mark stroke-draw, row spread, FLIP slide, and row entrance) run via DrawingSurface + InvalidatePaint and imperative SetStyleOverride with ZERO per-frame DOM rebuilds.

## Responsive and platform behavior

- Pulling the sheet down at the top of the feed (mouse, pen, touch, or wheel/trackpad scrolling up) moves it with rubber-band resistance `280·d / (d + 400)` while the sheet's top corners peel to 26 px, rows spread apart (`index · tension · 0.05`), and a 72 × 3 pill line grows from its centre until it reaches full length exactly at Threshold.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### StretchRefresh

Elastic pull-down stretch-to-refresh spring indicator.

````csharp
using AwA.Arc.Special;

new StretchRefresh();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/StretchRefresh.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
