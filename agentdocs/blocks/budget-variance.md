# Budget variance

> Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Finance`
- Class: `AwA.Arc.Blocks.BudgetVariance`
- Install package: `AwAUI.Arc.Blocks.Analytics`
- Gallery: https://awaui.com/arc/blocks/budget-variance
- Canonical markdown: https://awaui.com/arc/blocks/budget-variance.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new BudgetVariance();
var byName = BlockRegistry.Create("BudgetVariance");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Currency` | `string` | `"$"` | `set` | `configuration` | Currency symbol prefix (default `"$"`). |
| `DefaultExpanded` | `string?` | `"engineering"` | `set` | `configuration` | Initial expanded department ID (single-open accordion). Defaults to `"engineering"`. |
| `DefaultPeriod` | `string?` | `null` | `set` | `configuration` | Initial reporting period ID. Falls back to the first item in Periods. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle override; when null, shows the active period's description. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override for testing or local control. |
| `Ranges` | `ValueTuple<double, double>` | `ValueTuple`2` | `set` | `configuration` | Controls the ranges setting. |
| `Title` | `string` | `"Budget vs actual"` | `set` | `configuration` | Block heading title. |
| `Departments` | `IReadOnlyList<BudgetDepartment>` | `7 items` | `set` | `data` | Departments and their nested budget line items. |
| `Periods` | `IReadOnlyList<BudgetPeriod>` | `3 items` | `set` | `data` | Selectable reporting periods rendered in the header segmented switch. |
| `OnDepartmentToggle` | `Action<string, bool>?` | `null` | `set` | `callback` | Invoked when a department row expands or collapses (`(departmentId, isOpen)`). |
| `OnPeriodChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the active reporting period changes. |
| `OnPlanThreshold` | `double` | `0.005` | `set` | `callback` | Absolute fractional variance below which a row is classified as on plan (default 0.005 = 0.5%). |
| `OnReady` | `Action<BudgetVariance>?` | `null` | `set` | `callback` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer card root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePeriod` | `string` | `not extracted` | `get` | `read-only` | Read-only active period state exposed by the component. |
| `ExpandedDepartmentId` | `string?` | `not extracted` | `get` | `read-only` | Read-only expanded department id state exposed by the component. |
| `ScaleMax` | `double` | `not extracted` | `get` | `read-only` | Read-only scale max state exposed by the component. |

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

### `BudgetDepartment` (record)

Department budget vs actual spend record in BudgetVariance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Owner` | `BudgetOwner` | `` | Structured data supplied by the consuming application. |
| `Lines` | `IReadOnlyList<BudgetLineItem>` | `` | Collection data supplied by the consuming application. |

### `BudgetLineItem` (record)

Sub-line budget item revealed when expanding a department row in BudgetVariance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Budget` | `IReadOnlyDictionary<string, double>` | `` | Collection data supplied by the consuming application. |
| `Actual` | `IReadOnlyDictionary<string, double>` | `` | Collection data supplied by the consuming application. |

### `BudgetOwner` (record)

Department owner identity shown on each department row in BudgetVariance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Avatar` | `string?` | `` | Text data supplied by the consuming application. |

### `BudgetPeriod` (record)

Reporting period descriptor for BudgetVariance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string` | `` | Optional subtitle override; when null, shows the active period's description. |
| `Phrase` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.

## Accessibility and interaction

- Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.
- Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.

## Motion

- Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.
- Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.

## Responsive and platform behavior

- Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Budget variance

Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new BudgetVariance();
var byName = BlockRegistry.Create("BudgetVariance");
````

## Source and validation

- `src/AwA.Arc.Blocks.Analytics/Blocks/Finance/BudgetVariance.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
