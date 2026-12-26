# Charge session

> EV/battery charging progress session readout with pulse.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.ChargeSession`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/charge-session
- Canonical markdown: https://awaui.com/arc/components/charge-session.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need EV/battery charging progress session readout with pulse.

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

new ChargeSession();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | `set` | `configuration` | Optional accent color override for the energy, fill, LED, travelled curve, and live point; null uses theme Accent. |
| `AccessibleLabel` | `string?` | `null` | `set` | `configuration` | The card's accessible name; null uses Title. |
| `Capacity` | `double?` | `null` | `set` | `configuration` | Optional usable battery capacity in kWh (official `TKCode.Arc` alias overriding CapacityKwh). |
| `CapacityKwh` | `double` | `82` | `set` | `configuration` | Usable battery capacity in kWh (backwards-compatible property name). |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO 4217 code of the cost's currency (default `"USD"`). |
| `CurrencySymbol` | `string` | `"$"` | `set` | `configuration` | Legacy currency symbol override when set to a non-`"$"` value with default `"USD"`. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Holds the session and the flow on their current frame. The limit and action button still work. |
| `Labels` | `ChargeSessionLabels` | `ChargeSessionLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Limit` | `double` | `80` | `set` | `configuration` | Charge limit in whole percent, between MinLimit and 100. |
| `Locale` | `string` | `"en-US"` | `set` | `configuration` | Locale name used to format the cost and numbers (e.g. `"en-US"`, `"de-DE"`). |
| `Location` | `string` | `"Lantern Quay depot, 180 kW"` | `set` | `configuration` | The line under the title; empty hides it. |
| `MaxPower` | `double?` | `null` | `set` | `configuration` | Optional peak charging power in kW (official `TKCode.Arc` alias overriding MaxPowerKw). |
| `MaxPowerKw` | `double` | `180` | `set` | `configuration` | Peak charging power in kW (backwards-compatible property name). |
| `MinLimit` | `double` | `50` | `set` | `configuration` | Lowest limit the marker can be set to, in percent (default 50). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override; null follows theme MotionLevel. |
| `Rate` | `decimal?` | `null` | `set` | `configuration` | Optional price per kWh (official `TKCode.Arc` alias overriding RatePerKwh). |
| `RatePerKwh` | `decimal` | `0.39` | `set` | `configuration` | Price per kWh in the session currency (backwards-compatible property name). |
| `Speed` | `double` | `1` | `set` | `configuration` | Multiplies simulated time: at 1, one second on screen is 40 seconds of charging. 0 holds the session while packets flow. |
| `StartCharge` | `double` | `28` | `set` | `configuration` | State of charge in percent when a session starts, and where StartNewSession returns to. |
| `TaperAt` | `double` | `55` | `set` | `configuration` | State of charge in percent where power starts to taper toward full (default 55). |
| `Title` | `string` | `"Bay 6 rapid point"` | `set` | `configuration` | The charger or device name, shown as the card's heading. |
| `Width` | `double?` | `null` | `set` | `configuration` | Optional explicit card width in logical pixels (e.g. 520 stacked or 340 compact). |
| `LimitChanged` | `Action<ChargeSessionLimitChangedEventArgs>?` | `null` | `set` | `callback` | Rich settled limit-changed callback matching official `TKCode.Arc.ChargeSession.LimitChanged`. |
| `OnLimitChanged` | `Action<double>?` | `null` | `set` | `callback` | Legacy settled limit-changed callback receiving the new limit in percent. |
| `OnReady` | `Action<ChargeSession>?` | `null` | `set` | `callback` | Optional callback invoked on mount with this live instance for imperative control. |
| `OnStateChanged` | `Action<ChargeSessionState>?` | `null` | `set` | `callback` | Legacy state-changed callback receiving the new ChargeSessionState. |
| `PowerCurve` | `Func<double, double>?` | `null` | `set` | `callback` | Optional custom charge curve mapping state of charge (0..1) to power share (0..1). |
| `StateChanged` | `Action<ChargeSessionStateChangedEventArgs>?` | `null` | `set` | `callback` | Rich state-changed callback matching official `TKCode.Arc.ChargeSession.StateChanged`. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Charge` | `double` | `not extracted` | `get` | `read-only` | Read-only charge state exposed by the component. |
| `Cost` | `decimal` | `not extracted` | `get` | `read-only` | Read-only cost state exposed by the component. |
| `CurrentLimit` | `double` | `not extracted` | `get` | `read-only` | Read-only current limit state exposed by the component. |
| `EnergyAdded` | `double` | `not extracted` | `get` | `read-only` | Read-only energy added state exposed by the component. |
| `MinutesToLimit` | `double?` | `not extracted` | `get` | `read-only` | Read-only minutes to limit state exposed by the component. |
| `Power` | `double` | `not extracted` | `get` | `read-only` | Read-only power state exposed by the component. |
| `State` | `ChargeSessionState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |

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

### `ChargeSessionDetail` (record)

The session's figures at one moment: what StateChanged reports.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Charge` | `double` | `` | Numeric value supplied by the consuming application. |
| `EnergyAdded` | `double` | `` | Numeric value supplied by the consuming application. |
| `Cost` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `Limit` | `double` | `` | The settled limit in percent. |

### `ChargeSessionLabels` (class)

Every word a ChargeSession shows or announces, in English by default. Replace the instance (or set its properties) to translate or reword; texts with numbers are functions so that the word order can change.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Charging` | `string` | `` | The status line while charging. |
| `Stopped` | `string` | `` | The status line after Stop. |
| `Complete` | `string` | `` | The status line once the limit is reached. |
| `Stop` | `string` | `` | The action button while charging. |
| `Resume` | `string` | `` | The action button after Stop. |
| `NewSession` | `string` | `` | The action button once the limit is reached. |
| `CurveTitle` | `string` | `` | The heading over the curve, also its accessible name. |
| `CurveReading` | `Func<string, string, string>` | `` | The reading beside the curve heading: power and charge, "150 kW at 40%". |
| `Percent` | `Func<string, string>` | `` | A percentage: the whole number, "80%". |
| `Power` | `Func<string, string>` | `` | A power: the number, "150 kW". |
| `Energy` | `Func<string, string>` | `` | An energy: the number with one decimal, "22.8 kWh". |
| `PowerStat` | `string` | `` | The power stat's name. |
| `EnergyStat` | `string` | `` | The energy stat's name. |
| `TimeStat` | `Func<string, string>` | `` | The time stat's name: the limit, "Time to 80%". |
| `CostStat` | `string` | `` | The cost stat's name. |
| `TimePaused` | `string` | `` | The time stat while stopped. |
| `TimeDone` | `string` | `` | The time stat once the limit is reached. |
| `Time` | `Func<double, string>` | `` | The time stat while charging: minutes at full power, "Under 1 min", "23 min", "1 h 05 min". |
| `Remaining` | `Func<double, string>` | `` | The time left in words for the limit's value text and announcement. |
| `Hint` | `string` | `` | The hint under the card, which also describes the limit marker. |
| `Limit` | `string` | `` | The settled limit in percent. |
| `LimitValue` | `Func<string, string, string>` | `` | The limit marker's value text: the limit and, while it is above the charge, the time left in words (else null). |
| `StoppedAnnouncement` | `Func<string, string, string, string>` | `` | Announced on Stop. |
| `ResumedAnnouncement` | `Func<string, string>` | `` | Announced on Resume or when a raised limit restarts charging. |
| `CompleteAnnouncement` | `Func<string, string, string, string>` | `` | Announced when the limit is reached. |
| `NewSessionAnnouncement` | `Func<string, string, string>` | `` | Announced on Start new session. |
| `LimitAnnouncement` | `Func<string, string, string>` | `` | Announced when a limit change settles. |

### `ChargeSessionLimitChangedEventArgs` (class)

Arguments of LimitChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Limit` | `double` | `` | The settled limit in percent. |

### `ChargeSessionState` (enum)

Live phase of a ChargeSession.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Charging` | `` | `0` | The status line while charging. |
| `Stopped` | `` | `1` | The status line after Stop. |
| `Complete` | `` | `2` | The status line once the limit is reached. |
| `Tapering` | `` | `3` | Legacy compatibility value (not produced by the live session state machine). |
| `Paused` | `` | `4` | Legacy compatibility value (see Stopped). |

### `ChargeSessionStateChangedEventArgs` (class)

Arguments of StateChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `State` | `ChargeSessionState` | `` | The new state. |
| `PreviousState` | `ChargeSessionState` | `` | The state before the change. |
| `IsNewSession` | `bool` | `` | Whether a new session started (charge back to the start, energy and cost back to zero). |
| `Detail` | `ChargeSessionDetail` | `` | Charge, energy, cost and limit at the moment of the change. |

## Implementation notes

Live EV/device charging session card (Arc Charge session, 1:1 fidelity with `TKCode.Arc.ChargeSession`): brushed-metal charger whose S-cable carries energy packets into a horizontal battery pack toward a draggable charge limit, paired with a tapering power curve with live dot, 2x2 tabular telemetry grid (Power, Energy added, Time to limit, Cost), responsive container breakpoints (wide / stacked / compact), and a fixed-width crossfading action button. All frame updates render imperatively via InvalidatePaint with zero DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Live EV/device charging session card (Arc Charge session, 1:1 fidelity with `TKCode.Arc.ChargeSession`): brushed-metal charger whose S-cable carries energy packets into a horizontal battery pack toward a draggable charge limit, paired with a tapering power curve with live dot, 2x2 tabular telemetry grid (Power, Energy added, Time to limit, Cost), responsive container breakpoints (wide / stacked / compact), and a fixed-width crossfading action button.

## Performance

- All frame updates render imperatively via InvalidatePaint with zero DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ChargeSession

EV/battery charging progress session readout with pulse.

````csharp
using AwA.Arc.Special;

new ChargeSession();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Dot matrix loader](https://awaui.com/arc/components/dot-matrix-loader.md): Animated LED dot-matrix progress pattern loader.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/ChargeSession.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
