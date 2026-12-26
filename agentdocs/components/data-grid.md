# Data grid

> Interactive data grid with live filtering, multi-column sorting, column visibility, density and bulk actions.

## Identity

- Kind: `component`
- Section / category: `Components` / `Advanced charts`
- Class: `AwA.Arc.AdvancedCharts.DataGrid`
- Install package: `AwAUI.Arc.AdvancedCharts`
- Gallery: https://awaui.com/arc/core/data-grid
- Canonical markdown: https://awaui.com/arc/components/data-grid.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/data-grid (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for dense interactive tabular data with filtering, sorting, column visibility, density, or bulk operations.

### Do not use this when
- Use table for straightforward static or lightly interactive rows, tree-table for hierarchical rows, and property-grid for editing object properties.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.AdvancedCharts
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.AdvancedCharts.ArcAdvancedChartsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.AdvancedCharts;

new DataGrid
{
    Title = "Renewals",
    PageSize = 0, // Virtualized scrolling (10,000 rows)
    MaxHeight = 420f,
    ShowReset = true,
    Columns = columns,
    Rows = renewalRows,
    OnBulkExport = picked => ExportCsv(picked),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.AdvancedCharts

<DataGrid Title="Renewals"
          PageSize="0"
          MaxHeight="420"
          ShowReset="true"
          Columns="@_columns"
          Rows="@_rows" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | `set` | `configuration` | Selects the default density mode or option. |
| `MaxHeight` | `float` | `400` | `set` | `configuration` | Controls the max height setting. |
| `PageSize` | `int` | `0` | `set` | `configuration` | 0 enables virtualized scrolling; > 0 enables classic pagination. |
| `SearchPlaceholder` | `string` | `"Search"` | `set` | `configuration` | Placeholder text displayed in the search input. |
| `Selectable` | `bool` | `true` | `set` | `configuration` | Controls the selectable behavior or state. |
| `ShowReset` | `bool` | `false` | `set` | `configuration` | Controls whether the reset is visible. |
| `ShowRowNumbers` | `bool` | `true` | `set` | `configuration` | Controls whether the row numbers is visible. |
| `ShowSelectionStats` | `bool` | `true` | `set` | `configuration` | Controls whether the selection stats is visible. |
| `ShowTotals` | `bool` | `true` | `set` | `configuration` | Controls whether the totals is visible. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Columns` | `IReadOnlyList<DataGridColumn>` | `[]` | `set` | `data` | Collection or structured columns data consumed by the component. |
| `Rows` | `IReadOnlyList<DataGridRow>` | `[]` | `set` | `data` | Collection or structured rows data consumed by the component. |
| `OnBulkExport` | `Action<IReadOnlyList<DataGridRow>>?` | `null` | `set` | `callback` | Invoked when the bulk export event occurs; inspect the delegate signature for its event payload. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | `set` | `callback` | Invoked when the row click event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DataGridAlign` (enum)

Horizontal alignment of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `DataGridColumn` (record)

Column definition for Arc Pro spreadsheet DataGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Header` | `string` | `` | Text data supplied by the consuming application. |
| `Align` | `DataGridAlign` | `` | Structured data supplied by the consuming application. |
| `Sortable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Numeric` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsBadge` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `WidthClass` | `string?` | `` | Text data supplied by the consuming application. |
| `Editable` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsPercent` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Type` | `DataGridColumnType` | `` | Structured data supplied by the consuming application. |
| `Width` | `float` | `` | Numeric value supplied by the consuming application. |
| `MinWidth` | `float` | `` | Numeric value supplied by the consuming application. |
| `Pinned` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Options` | `IReadOnlyList<string>?` | `` | Collection data supplied by the consuming application. |

### `DataGridColumnType` (enum)

Typed formatting and editing mode for a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` |  |
| `Number` | `` | `1` |  |
| `Currency` | `` | `2` |  |
| `Percent` | `` | `3` |  |
| `Select` | `` | `4` |  |
| `Date` | `` | `5` |  |

### `DataGridDensity` (enum)

Row height density preset for DataGrid (32px / 40px / 48px).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Compact` | `` | `0` |  |
| `Standard` | `` | `1` |  |
| `Comfortable` | `` | `2` |  |

### `DataGridRow` (record)

Row payload for Arc Pro DataGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Cells` | `IReadOnlyDictionary<string, string>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Arc Pro spreadsheet data grid: virtualized scrolling for 10,000+ rows, sticky header &amp; rolling totals, pinned left gutter &amp; columns, drag-resizable column widths, active cell &amp; rectangular range selection, draggable series-extending fill handle, inline typed cell editing (text/number/currency/percent/select), multi-column sorting (Shift-click), column header menu (group by / pin / hide), per-column expression filters, clipboard TSV copy/paste, row deletion with full Undo/Redo, and animated cell flash feedback.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Arc Pro spreadsheet data grid: virtualized scrolling for 10,000+ rows, sticky header &amp; rolling totals, pinned left gutter &amp; columns, drag-resizable column widths, active cell &amp; rectangular range selection, draggable series-extending fill handle, inline typed cell editing (text/number/currency/percent/select), multi-column sorting (Shift-click), column header menu (group by / pin / hide), per-column expression filters, clipboard TSV copy/paste, row deletion with full Undo/Redo, and animated cell flash feedback.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Arc Pro spreadsheet data grid: virtualized scrolling for 10,000+ rows, sticky header &amp; rolling totals, pinned left gutter &amp; columns, drag-resizable column widths, active cell &amp; rectangular range selection, draggable series-extending fill handle, inline typed cell editing (text/number/currency/percent/select), multi-column sorting (Shift-click), column header menu (group by / pin / hide), per-column expression filters, clipboard TSV copy/paste, row deletion with full Undo/Redo, and animated cell flash feedback.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

10,000-row virtualized Renewals spreadsheet grid with pinned Account column, range selection (drag or Shift-click), bottom-right fill handle, typed inline editing (Select/Number/Currency/Percent), Undo/Redo, per-column filter expressions, column grouping, resizing, and rolling totals.

````csharp
using AwA.Arc.AdvancedCharts;

new DataGrid
{
    Title = "Renewals",
    PageSize = 0, // Virtualized scrolling (10,000 rows)
    MaxHeight = 420f,
    ShowReset = true,
    Columns = columns,
    Rows = renewalRows,
    OnBulkExport = picked => ExportCsv(picked),
};
````

`.awaui` form:

````xml
@using AwA.Arc.AdvancedCharts

<DataGrid Title="Renewals"
          PageSize="0"
          MaxHeight="420"
          ShowReset="true"
          Columns="@_columns"
          Rows="@_rows" />
````

## Related

- [Sunburst](https://awaui.com/arc/components/sunburst-chart.md): Hierarchical multi-ring radial sunburst chart with spring sweep, drill-down breadcrumb and spotlighting.
- [Sankey flow](https://awaui.com/arc/components/sankey-flow.md): Cubic Bézier flow ribbon diagram with interactive node path tracing and flow volume readout.
- [Funnel chart](https://awaui.com/arc/components/funnel-chart.md): Multi-stage conversion funnel with step-to-step retention percentages and overall conversion readout.
- [Radar chart](https://awaui.com/arc/components/radar-chart.md): Multi-series polygonal spider chart with spring bloom, interactive series isolation and legend toggle.
- [Realtime stream](https://awaui.com/arc/components/realtime-stream.md): Live UIClock-driven rolling telemetry area chart with play/pause control and current/avg/peak readouts.

## Source and validation

- `src/AwA.Arc.AdvancedCharts/DataGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
