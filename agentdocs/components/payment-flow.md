# Payment flow

> Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.PaymentFlow`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/payment-flow
- Canonical markdown: https://awaui.com/arc/components/payment-flow.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/payment-flow (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.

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
new PaymentFlow
{
    Amount = 42.50m,
    Fee = 1.53m,
    InitialBalance = 1284.10m,
    Currency = "USD",
    Caption = "Approved in about a second, paid out the next business day.",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Controls the accent color setting. |
| `Amount` | `decimal` | `42.5` | `set` | `configuration` | Gross payment charge (default 42.50). |
| `AuthorizationMs` | `int` | `1340` | `set` | `configuration` | Authorization time counted to in the left progress step. |
| `Badge` | `string?` | `null` | `set` | `configuration` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | `set` | `configuration` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | `set` | `configuration` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Caption text rendered with the component. |
| `CardLast4` | `string` | `"4242"` | `set` | `configuration` | Last four digits of the card (kept for API compatibility). |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO currency code or symbol for all formatted amounts. |
| `DeclineEvery` | `int` | `0` | `set` | `configuration` | Decline every N-th payment when &gt; 0 (default 0, matching official Arc where every loop approves and settles). |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Controls the default playing behavior or state. |
| `Fee` | `decimal` | `1.53` | `set` | `configuration` | Processor fee deducted at settlement (default 1.53). |
| `HideSteps` | `bool` | `false` | `set` | `configuration` | Hides the bottom Authorization / Settlement progress bar row. |
| `InitialBalance` | `decimal` | `1284.1` | `set` | `configuration` | Starting merchant balance before payouts accumulate (default 1,284.10). |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `PaymentFlowLabels` | `PaymentFlowLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MerchantName` | `string` | `"Your balance"` | `set` | `configuration` | Optional merchant card title override (default `"Your balance"`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | `set` | `configuration` | Controls the paused setting. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnPaymentCompleted` | `Action<PaymentOutcome, decimal>?` | `null` | `set` | `callback` | Callback invoked with outcome and updated balance on each decision. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Balance` | `decimal` | `not extracted` | `get` | `read-only` | Read-only balance state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `NetAmount` | `decimal` | `not extracted` | `get` | `read-only` | Read-only net amount state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `PaymentCount` | `int` | `not extracted` | `get` | `read-only` | Read-only payment count state exposed by the component. |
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

### `PaymentFlowLabels` (class)

Every visible word of a PaymentFlow (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Terminal` | `string` | `` | Text data supplied by the consuming application. |
| `TerminalMeta` | `string` | `` | Text data supplied by the consuming application. |
| `TerminalHover` | `string` | `` | Text data supplied by the consuming application. |
| `Processor` | `string` | `` | Text data supplied by the consuming application. |
| `ProcessorMeta` | `string` | `` | Text data supplied by the consuming application. |
| `ProcessorHover` | `string` | `` | Text data supplied by the consuming application. |
| `Network` | `string` | `` | Text data supplied by the consuming application. |
| `NetworkMeta` | `string` | `` | Text data supplied by the consuming application. |
| `NetworkHover` | `string` | `` | Text data supplied by the consuming application. |
| `Issuer` | `string` | `` | Text data supplied by the consuming application. |
| `IssuerMeta` | `string` | `` | Text data supplied by the consuming application. |
| `IssuerHover` | `string` | `` | Text data supplied by the consuming application. |
| `Merchant` | `string` | `` | Text data supplied by the consuming application. |
| `MerchantHover` | `string` | `` | Text data supplied by the consuming application. |
| `Authorizing` | `string` | `` | Text data supplied by the consuming application. |
| `CheckingRisk` | `string` | `` | Text data supplied by the consuming application. |
| `RiskChecked` | `string` | `` | Text data supplied by the consuming application. |
| `RoutedToBank` | `string` | `` | Text data supplied by the consuming application. |
| `FundsHeld` | `string` | `` | Text data supplied by the consuming application. |
| `Approved` | `string` | `` | Text data supplied by the consuming application. |
| `Declined` | `string` | `` | Text data supplied by the consuming application. |
| `Cleared` | `string` | `` | Text data supplied by the consuming application. |
| `Settled` | `string` | `` | Text data supplied by the consuming application. |
| `AuthorizationPhase` | `string` | `` | Text data supplied by the consuming application. |
| `SettlementPhase` | `string` | `` | Text data supplied by the consuming application. |
| `SettlementTime` | `string` | `` | Text data supplied by the consuming application. |
| `FeeText` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `PaymentOutcome` (enum)

Outcome of a single payment cycle in PaymentFlow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Approved` | `` | `0` |  |
| `Declined` | `` | `1` |  |

## Implementation notes

Official Arc animated Payment Flow illustration: four horizontal stops (`Checkout → Stripe → Mastercard → Bank`) plus a bottom-left `Your balance` payout card connected via a two-rail authorization &amp; settlement topology. Amount chips travel along the top authorization rail (literally slipping underneath each card during processing), return with an `✓ Approved` chip repainting the path in emerald green, and then settle down the bottom rail through vertical dashed waypoints—crossfading from gross to net amount at the processor fee waypoint—before rolling up the merchant balance. A bottom step row tracks authorization seconds and next-business-day settlement progress.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Official Arc animated Payment Flow illustration: four horizontal stops (`Checkout → Stripe → Mastercard → Bank`) plus a bottom-left `Your balance` payout card connected via a two-rail authorization &amp; settlement topology.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Authorization & next-business-day settlement

Official Arc Payment Flow: a $42.50 chip glides from Checkout → Stripe → Mastercard → Bank (slipping underneath each card as its status updates), returns with ✓ Approved repainting the wire in green, then settles down the bottom rail—deducting the $1.53 fee to crossfade into $40.97—and rolls up Your balance ($1,284.10).

````csharp
new PaymentFlow
{
    Amount = 42.50m,
    Fee = 1.53m,
    InitialBalance = 1284.10m,
    Currency = "USD",
    Caption = "Approved in about a second, paid out the next business day.",
};
````

### EUR settlement (reduced-motion still frame)

Under Reduced motion, PaymentFlow renders the settled frame right after the processor fee is deducted ($40.97 heading into Your balance).

````csharp
new PaymentFlow
{
    Amount = 128.50m,
    Fee = 3.98m,
    InitialBalance = 4820.00m,
    Currency = "EUR",
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Data flow](https://awaui.com/arc/components/data-flow.md): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/PaymentFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
