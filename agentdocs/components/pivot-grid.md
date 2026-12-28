# Pivot grid

> Multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.

## Identity

- Kind: `component`
- Section / category: `Components` / `Planning`
- Class: `AwA.Arc.Planning.PivotGrid`
- Install package: `AwAUI.Arc.Planning`
- Gallery: https://awaui.com/arc/studio/pivot-grid
- Canonical markdown: https://awaui.com/arc/components/pivot-grid.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need multi-dimension pivot table with field zone configurator, subtotals/grand totals, Top N filter, drill-down and async remote OLAP source support.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new PivotGrid
{
    Fields =
    [
        PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
        PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
    ],
    Rows = sales,
    ShowConfigurator = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Pivot grid"` | `set` | `configuration` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `RemoteSource` | `IPivotRemoteSource?` | `null` | `set` | `configuration` | Optional async OLAP source with cancellation and Retry. |
| `ShowConfigurator` | `bool` | `true` | `set` | `configuration` | Displays the interactive field zone configurator. |
| `TopN` | `PivotTopNFilter?` | `null` | `set` | `configuration` | Optional Top N dimension filter. |
| `Fields` | `IReadOnlyList<PivotField>?` | `null` | `set` | `data` | Dimension and measure descriptors assigned to Row/Column/Value zones. |
| `Rows` | `IReadOnlyList<object>?` | `null` | `set` | `data` | Typed records or dictionary rows aggregated without reflection. |
| `OnDrillDown` | `Action<PivotDrillDownArgs>?` | `null` | `set` | `callback` | Invoked when the drill down event occurs; inspect the delegate signature for its event payload. |
| `OnFieldsChange` | `Action<IReadOnlyList<PivotField>>?` | `null` | `set` | `callback` | Invoked after fields changes; inspect the delegate signature for the updated value or event payload. |
| `OnTopNChange` | `Action<PivotTopNFilter>?` | `null` | `set` | `callback` | Invoked after top n changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentResult` | `PivotResult?` | `not extracted` | `get` | `read-only` | Read-only current result state exposed by the component. |
| `ErrorMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only error message state exposed by the component. |
| `IsLoading` | `bool` | `not extracted` | `get` | `read-only` | Shows the component's loading state and suppresses normal activation while loading. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `PivotAggregate` (enum)

Aggregation function supported by PivotGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sum` | `` | `0` |  |
| `Average` | `` | `1` |  |
| `Count` | `` | `2` |  |
| `Min` | `` | `3` |  |
| `Max` | `` | `4` |  |
| `DistinctCount` | `` | `5` |  |
| `Custom` | `` | `6` |  |

### `PivotAxisNode` (record)

Hierarchical row or column axis node produced by PivotEngine.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PathKey` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Path` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Depth` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsSubtotal` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsGrandTotal` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `HasChildren` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsCollapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `PivotDrillDownArgs` (record)

Payload emitted when a user clicks a data/subtotal/grand-total cell to drill down.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowPath` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `ColumnPath` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `MeasureKey` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `double?` | `` | Primary value carried by the model. |
| `MatchingRows` | `IReadOnlyList<object>` | `` | Collection data supplied by the consuming application. |

### `PivotField` (record)

Generic pivot schema field accepting either strongly-typed getters (zero reflection!) or automatic IDictionary{TKey,TValue} / IReadOnlyDictionary{TKey,TValue} lookup when Getter is null.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Zone` | `PivotZone` | `` | Structured data supplied by the consuming application. |
| `Aggregate` | `PivotAggregate` | `` | Structured data supplied by the consuming application. |
| `NumberFormat` | `string?` | `` | Text data supplied by the consuming application. |
| `Getter` | `Func<object, object>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NumericGetter` | `Func<object, double?>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SortDirection` | `PivotSortDirection` | `` | Structured data supplied by the consuming application. |
| `IncludedMembers` | `IReadOnlySet<string>?` | `` | Collection data supplied by the consuming application. |
| `MinValue` | `double?` | `` | Structured data supplied by the consuming application. |
| `MaxValue` | `double?` | `` | Structured data supplied by the consuming application. |
| `CustomAggregate` | `Func<IReadOnlyList<object>, double?>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `PivotResult` (record)

Computed pivot matrix ready for rendering or remote transport.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<PivotAxisNode>` | `` | Collection data supplied by the consuming application. |
| `Columns` | `IReadOnlyList<PivotAxisNode>` | `` | Collection data supplied by the consuming application. |
| `MeasureFields` | `IReadOnlyList<PivotField>` | `` | Collection data supplied by the consuming application. |
| `Values` | `double?[]` | `` | Collection data supplied by the consuming application. |
| `FormattedValues` | `string[]` | `` | Collection data supplied by the consuming application. |
| `FilteredRowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `TotalRowCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `PivotSortDirection` (enum)

Sort ordering for pivot headers and measures.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Ascending` | `` | `1` |  |
| `Descending` | `` | `2` |  |

### `PivotTopNFilter` (record)

Top N / Bottom N ranking filter applied to a dimension by a measure.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DimensionKey` | `string` | `` | Text data supplied by the consuming application. |
| `MeasureKey` | `string` | `` | Text data supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `Ascending` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `PivotZone` (enum)

Zone where a PivotField is placed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Unused` | `` | `0` |  |
| `Rows` | `` | `1` |  |
| `Columns` | `` | `2` |  |
| `Values` | `` | `3` |  |
| `Filters` | `` | `4` |  |

## Implementation notes

Generic, controlled PivotGrid supporting typed getters or dictionary rows, nested multi-dimension rows &amp; columns, drag/click field zone configurator, expand/collapse, subtotals &amp; grand totals, Top N filter, sort &amp; value filters, drill-down detail callback, and async remote mode (IPivotRemoteSource with cancellation, loading, error, and Retry).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Multi-dimension pivot table

Reflection-free typed getters with nested row/column dimensions, subtotals, grand totals, field zone configurator, and drill-down callbacks.

````csharp
using AwA.Arc.Planning;

ArcPlanningControls.Register();
new PivotGrid
{
    Fields =
    [
        PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
        PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
    ],
    Rows = sales,
    ShowConfigurator = true,
};
````

## Related

- [Gantt chart](https://awaui.com/arc/components/gantt-chart.md): Virtualized WBS Gantt chart with zoom scales, drag move/resize/progress, milestones, dependencies, critical path, baselines and working calendars.
- [Scheduler](https://awaui.com/arc/components/scheduler.md): Six-view calendar scheduler (Day, WorkWeek, Week, Month, Agenda, ResourceTimeline) with RRULE recurrence, conflict detection and overlap clustering.
- [Kanban view](https://awaui.com/arc/components/kanban-view.md): Swimlane Kanban board with soft/hard WIP limits, custom card templates, drag/keyboard reordering and AOT-safe layout snapshots.
- [Dashboard host](https://awaui.com/arc/components/dashboard-host.md): Draggable/resizable dashboard host with global filter bus, per-widget refresh/stale indicators, error boundary isolation and JSON layout persistence.
- [Org chart](https://awaui.com/arc/components/org-chart.md): Hierarchical organization chart with custom node templates, pan/zoom/fit, cycle-guarded reparenting, search highlighting and SVG export.

## Source and validation

- `src/AwA.Arc.Planning/Pivot/PivotGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
