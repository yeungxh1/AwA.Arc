# Market terminal

> A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.

## Identity

- Kind: `screen`
- Section / category: `Screens` / `Dashboards`
- Class: `AwA.Arc.Blocks.MarketTerminal`
- Install package: `AwAUI.Arc.Blocks.Screens`
- Implementation package: `AwAUI.Arc.Blocks.Screens.Workspace`
- Gallery: https://awaui.com/arc/blocks/market-terminal
- Canonical markdown: https://awaui.com/arc/screens/market-terminal.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensWorkspaceControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new MarketTerminal();
var byName = BlockRegistry.Create("MarketTerminal");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultPage` | `string` | `"trade"` | `set` | `configuration` | Text value controlling the component's default page content. |
| `DefaultRange` | `string` | `"6M"` | `set` | `configuration` | Text value controlling the component's default range content. |
| `DefaultTicker` | `string` | `"NVDA"` | `set` | `configuration` | Text value controlling the component's default ticker content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Title` | `string` | `"Market terminal"` | `set` | `configuration` | Primary title displayed by the component. |
| `OnReady` | `Action<MarketTerminal>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveAccountId` | `string` | `not extracted` | `get` | `read-only` | Read-only active account id state exposed by the component. |
| `ActiveBarCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active bar count state exposed by the component. |
| `ActiveBuyingPower` | `double` | `not extracted` | `get` | `read-only` | Read-only active buying power state exposed by the component. |
| `ActiveHoldingCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active holding count state exposed by the component. |
| `ActiveOrderCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active order count state exposed by the component. |
| `ActivePage` | `string` | `not extracted` | `get` | `read-only` | Read-only active page state exposed by the component. |
| `ActivePrice` | `double` | `not extracted` | `get` | `read-only` | Read-only active price state exposed by the component. |
| `ActiveRangeId` | `string` | `not extracted` | `get` | `read-only` | Read-only active range id state exposed by the component. |
| `ActiveTicker` | `string` | `not extracted` | `get` | `read-only` | Read-only active ticker state exposed by the component. |
| `ActiveWatchlistId` | `string` | `not extracted` | `get` | `read-only` | Read-only active watchlist id state exposed by the component. |
| `InspectedPositionTicker` | `string?` | `not extracted` | `get` | `read-only` | Read-only inspected position ticker state exposed by the component. |
| `IsLivePaused` | `bool` | `not extracted` | `get` | `read-only` | Read-only is live paused state exposed by the component. |
| `IsSignedOut` | `bool` | `not extracted` | `get` | `read-only` | Read-only is signed out state exposed by the component. |
| `OrderShares` | `int` | `not extracted` | `get` | `read-only` | Read-only order shares state exposed by the component. |
| `OrderSide` | `string` | `not extracted` | `get` | `read-only` | Read-only order side state exposed by the component. |
| `OrderType` | `string` | `not extracted` | `get` | `read-only` | Read-only order type state exposed by the component. |
| `ShowMa20` | `bool` | `not extracted` | `get` | `read-only` | Read-only show ma20 state exposed by the component. |
| `ShowMa50` | `bool` | `not extracted` | `get` | `read-only` | Read-only show ma50 state exposed by the component. |
| `VisibleSpan` | `double` | `not extracted` | `get` | `read-only` | Read-only visible span state exposed by the component. |
| `WorkingOrderCount` | `int` | `not extracted` | `get` | `read-only` | Read-only working order count state exposed by the component. |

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

## Implementation notes

Full-page Kestrel brokerage market terminal screen (1:1 port of official `uiarc.dev/components/screens/market-terminal`): Features account switching (`Individual` / `Roth IRA`), 4 navigation views (`Trade`, `Positions`, `Orders`, `Activity`), switchable &amp; reorderable watchlists across 13 official equities with crisp vector brand marks, a single retained 60fps DrawingSurface OHLC candlestick + volume + MA 20/MA 50 + limit-line + scrub crosshair chart with zoom/pan/keyboard inspection and zero VDOM rebuilds, a live Market/Limit Buy/Sell order ticket with buying-power &amp; position validation, open orders queue, sortable Positions table with allocation bars and slide-over Position Details Drawer (including tax lots), Orders &amp; Activity filters, and Sign-out overlay.

## Accessibility and interaction

- Full-page Kestrel brokerage market terminal screen (1:1 port of official `uiarc.dev/components/screens/market-terminal`): Features account switching (`Individual` / `Roth IRA`), 4 navigation views (`Trade`, `Positions`, `Orders`, `Activity`), switchable &amp; reorderable watchlists across 13 official equities with crisp vector brand marks, a single retained 60fps DrawingSurface OHLC candlestick + volume + MA 20/MA 50 + limit-line + scrub crosshair chart with zoom/pan/keyboard inspection and zero VDOM rebuilds, a live Market/Limit Buy/Sell order ticket with buying-power &amp; position validation, open orders queue, sortable Positions table with allocation bars and slide-over Position Details Drawer (including tax lots), Orders &amp; Activity filters, and Sign-out overlay.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Full-page Kestrel brokerage market terminal screen (1:1 port of official `uiarc.dev/components/screens/market-terminal`): Features account switching (`Individual` / `Roth IRA`), 4 navigation views (`Trade`, `Positions`, `Orders`, `Activity`), switchable &amp; reorderable watchlists across 13 official equities with crisp vector brand marks, a single retained 60fps DrawingSurface OHLC candlestick + volume + MA 20/MA 50 + limit-line + scrub crosshair chart with zoom/pan/keyboard inspection and zero VDOM rebuilds, a live Market/Limit Buy/Sell order ticket with buying-power &amp; position validation, open orders queue, sortable Positions table with allocation bars and slide-over Position Details Drawer (including tax lots), Orders &amp; Activity filters, and Sign-out overlay.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Market terminal

A trading screen with a candlestick chart you zoom and pan, a live watchlist with sparklines and flashing prices, and a market and limit order ticket with its order list.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new MarketTerminal();
var byName = BlockRegistry.Create("MarketTerminal");
````

## Related

- [Metrics dashboard](https://awaui.com/arc/screens/metrics-dashboard.md): A one-screen analytics overview with a range switch, metric tabs that count to their totals, an inspectable area chart that can overlay the previous period, and two ranked lists.

## Source and validation

- `src/AwA.Arc.Blocks.Screens.Workspace/Screens/Dashboards/MarketTerminal.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
