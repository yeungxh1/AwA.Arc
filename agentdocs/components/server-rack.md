# Server rack

> Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Data`
- Class: `AwA.Arc.Special.ServerRack`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/server-rack
- Canonical markdown: https://awaui.com/arc/components/server-rack.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use for infrastructure or homelab-style operational status where a physical rack metaphor makes state scanning immediate.

### Do not use this when
- Do not use as a generic dashboard decoration; use metric-card, data-grid, or monitoring blocks when the physical metaphor adds no meaning.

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
new ServerRack
{
    Title = "Rack B4",
    Location = "Frankfurt, hall 2, row C",
    AutoOpenFault = true,
    OnPowerCycleRequested = e => Log($"Power cycling {e.Unit.Name}"),
    OnUnitStatusChanged = e => Log($"{e.UnitId}: {e.OldStatus} -> {e.NewStatus}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | `set` | `configuration` | Optional override for activity LEDs, LCD readouts, and sparklines (defaults to theme Series1). |
| `AutoOpenFault` | `bool` | `true` | `set` | `configuration` | Automatically slides out the first faulty unit shortly after entrance when no open unit is set. |
| `DefaultOpenUnitId` | `string?` | `null` | `set` | `configuration` | Unit that automatically slides open after entrance when OpenUnitId is unset. |
| `HintText` | `string?` | `"Click a unit or drag..."` | `set` | `configuration` | Instructional caption below the stage; set empty or null to hide. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes live telemetry on its current frame while drawers, drags, and power cycles remain interactive. |
| `Label` | `string?` | `null` | `set` | `configuration` | Accessible name of the rack group. Defaults to Title. |
| `Location` | `string?` | `"Frankfurt, hall 2, row C"` | `set` | `configuration` | Site subtitle; total rack height in U is appended automatically. Set empty or null to hide. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (used by Reduced/Off motion showcases and tests). |
| `OpenUnitId` | `string?` | `null` | `set` | `configuration` | Controlled identifier of the currently open drawer, or null when all drawers are closed. |
| `RestartDuration` | `TimeSpan` | `2800 ms` | `set` | `configuration` | Duration of the power-cycle sequence: shutdown, off, lamp test, and boot (minimum 800 ms). |
| `Speed` | `double` | `1.0` | `set` | `configuration` | Telemetry speed multiplier for LED blinks, fan rotation, and sparkline scrolling. |
| `Title` | `string` | `"Rack B4"` | `set` | `configuration` | Rack name displayed as the card heading. |
| `WidthHint` | `float?` | `null` | `set` | `configuration` | Optional width hint in logical pixels for responsive narrow/compact containers. |
| `ItemsSource` | `IEnumerable<ServerRackUnit>?` | `null` | `set` | `data` | Optional enumerable source of rack units (alias matching `TKCode.Arc.ServerRack.ItemsSource`). |
| `Units` | `IReadOnlyList<ServerRackUnit>?` | `null` | `set` | `data` | Devices from top of the rack to bottom. When null/empty and ItemsSource is null, eight default units are shown. |
| `OnOpenUnitChanged` | `Action<ServerRackOpenUnitChangedEventArgs>?` | `null` | `set` | `callback` | Callback raised when a unit drawer opens, switches, or closes. |
| `OnPowerCycleRequested` | `Action<ServerRackPowerCycleEventArgs>?` | `null` | `set` | `callback` | Callback raised when a power cycle starts from a faceplate button, lid button, or PowerCycle(string). |
| `OnReady` | `Action<ServerRack>?` | `null` | `set` | `callback` | Callback raised once mounted so demos and tests can inspect or drive the rack imperatively. |
| `OnUnitStatusChanged` | `Action<ServerRackUnitStatusChangedEventArgs>?` | `null` | `set` | `callback` | Callback raised when a unit starts restarting or comes back online. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root card container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline CSS style declarations merged onto the root card container. |
| `ActiveUnits` | `IReadOnlyList<ServerRackUnit>` | `not extracted` | `get` | `read-only` | Read-only active units state exposed by the component. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `CurrentOpenUnitId` | `string?` | `not extracted` | `get` | `read-only` | Read-only current open unit id state exposed by the component. |
| `CurrentPowerDraw` | `double` | `not extracted` | `get` | `read-only` | Read-only current power draw state exposed by the component. |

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

### `ServerRackOpenUnitChangedEventArgs` (class)

Event arguments raised when the open drawer in a ServerRack changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldUnitId` | `string?` | `` | Identifier of the previously open unit, or null if all drawers were closed. |
| `NewUnitId` | `string?` | `` | Identifier of the newly open unit, or null if all drawers are now closed. |

### `ServerRackPowerCycleEventArgs` (class)

Event arguments raised when a unit in a ServerRack begins a power cycle.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Unit` | `ServerRackUnit` | `` | The unit that was asked to power cycle. |

### `ServerRackUnit` (class)

One rack-mounted device in a ServerRack (a 1U or 2U server, top-of-rack switch, or storage shelf). Property mutations dynamically notify any mounted ServerRack observing this unit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier of the unit within the rack. Falls back to Name when empty. |
| `Name` | `string` | `` | Short hostname displayed on the faceplate, such as `api-03`. |
| `Role` | `string?` | `` | Short description of the unit's job, shown under Name. |
| `Kind` | `ServerRackUnitKind` | `` | Hardware faceplate layout: server, switch or storage shelf. Default Server. |
| `Size` | `int` | `` | Rack height in U: `1` (1U) or `2` (2U). Default `1`. |
| `Load` | `double` | `` | Typical CPU load from 0 to 1. Default 0.4. |
| `Memory` | `double` | `` | Typical memory utilization from 0 to 1. Default 0.5. |
| `Network` | `double` | `` | Typical network throughput in Gb/s. Default 2.0. |
| `Status` | `ServerRackUnitStatus` | `` | Current reported status of the unit. Set to Error to raise a fault. |
| `Issue` | `string?` | `` | Fault summary displayed on the lid when Status is Error. |
| `UptimeDays` | `double` | `` | Initial uptime in days when the rack first mounts. Default 30. |

### `ServerRackUnitKind` (enum)

Hardware faceplate type of a unit in a ServerRack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Server` | `` | `0` | A 1U server with horizontal vent slots or a 2U server with spinning fans behind a hex grille. |
| `Switch` | `` | `1` | A top-of-rack network switch with 24 RJ45 ports and per-port activity lights. |
| `Storage` | `` | `2` | A storage shelf with 12 hot-swap drive bays and per-drive activity lights. |

### `ServerRackUnitStatus` (enum)

Operational health state of a unit in a ServerRack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Healthy` | `` | `0` | The unit is operating normally. |
| `Error` | `` | `1` | The unit reports a fault: its health light pulses amber and its lid displays the issue. |
| `Restarting` | `` | `2` | The unit is mid-power-cycle (shutdown, off, lamp test and boot). |

### `ServerRackUnitStatusChangedEventArgs` (class)

Event arguments raised when a unit in a ServerRack transitions between operational states.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `UnitId` | `string` | `` | Identifier of the unit whose status changed. |
| `Unit` | `ServerRackUnit` | `` | The unit that was asked to power cycle. |
| `OldStatus` | `ServerRackUnitStatus` | `` | Previous operational status. |
| `NewStatus` | `ServerRackUnitStatus` | `` | New operational status. |

## Implementation notes

An infrastructure status view drawn as a rack of brushed metal 1U and 2U units: servers with vents or spinning fans behind hex grilles, a top-of-rack switch with 24 RJ45 port lights, and a storage shelf with 12 hot-swap drive bays. Ported 1:1 from official `TKCode.Arc.ServerRack` onto retained DrawingSurface surfaces with pre-baked procedural hardware textures, cached static DisplayList layers, and zero per-frame DOM rebuilds.

Use ServerRack for infrastructure health dashboards, colocation status pages, and interactive incident drills where operators need both fleet-wide glanceability (status chip, kW draw, per-unit LEDs and readouts) and deep per-host telemetry without leaving the overview.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Ported 1:1 from official `TKCode.Arc.ServerRack` onto retained DrawingSurface surfaces with pre-baked procedural hardware textures, cached static DisplayList layers, and zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Rack B4 — Live Fleet

Zero-config 11U rack with a 24-port switch, 1U web/API/cache servers, 2U dual-fan database servers, and a 2U 12-bay storage shelf. Click or drag any faceplate downward to pull it out on telescopic rails; click a power button or Power cycle on the lid to run a full restart.

````csharp
new ServerRack
{
    Title = "Rack B4",
    Location = "Frankfurt, hall 2, row C",
    AutoOpenFault = true,
    OnPowerCycleRequested = e => Log($"Power cycling {e.Unit.Name}"),
    OnUnitStatusChanged = e => Log($"{e.UnitId}: {e.OldStatus} -> {e.NewStatus}"),
};
````

### Custom Cluster & Fault Injection

Provide your own ServerRackUnit fleet and mutate unit Status at runtime to trigger LED jolts, fault chip shakes, live status announcements, and recovery light-sweep glints.

````csharp
var units = new ServerRackUnit[]
{
    new() { Id = "edge-sw", Name = "edge-sw", Role = "Top of rack switch", Kind = ServerRackUnitKind.Switch, Load = 0.30, Network = 22 },
    new() { Id = "app-01", Name = "app-01", Role = "Checkout API", Load = 0.52, Memory = 0.61, Network = 1.8, UptimeDays = 12 },
    new() { Id = "pg-01", Name = "pg-01", Role = "Postgres primary", Size = 2, Load = 0.66, Memory = 0.80, Network = 3.2 },
    new() { Id = "san-01", Name = "san-01", Role = "NVMe array", Kind = ServerRackUnitKind.Storage, Size = 2, Load = 0.22, Memory = 0.45, Network = 6.4 },
};

new ServerRack
{
    Title = "Rack A2",
    Location = "Amsterdam, hall 1",
    Units = units,
    Accent = Oklch.ToColor(0.65, 0.17, 225),
};
````

### Compact Narrow & Reduced Motion

Under 480 px the rack smoothly tightens padding, U-height, ears, and readout width; under Reduced motion drawers snap cleanly and idle telemetry holds steady.

````csharp
new ServerRack
{
    Title = "Edge Closet",
    Location = "Zurich, pop 3",
    WidthHint = 420f,
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Activity rings](https://awaui.com/arc/components/activity-rings.md): Concentric fitness-style multi-ring completion gauges.
- [Booking pill](https://awaui.com/arc/components/booking-pill.md): Compact interactive reservation pill with slot confirmation.
- [Date reel](https://awaui.com/arc/components/date-reel.md): Tactile horizontal scrolling date picker reel.
- [Time dial](https://awaui.com/arc/components/time-dial.md): Rotary circular time dial with radial hand selection.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Data/ServerRack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
