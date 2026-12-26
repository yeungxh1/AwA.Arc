# DataGrid (Spreadsheet)

> Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.DataGrid.DataGrid`
- Install package: `AwAUI.Arc.DataGrid`
- Gallery: https://awaui.com/arc/core/spreadsheet-grid
- Canonical markdown: https://awaui.com/arc/components/spreadsheet-grid.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.DataGrid
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.DataGrid.ArcDataGridControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var store = new DataGridStore(columns, rows);
new AwA.Arc.DataGrid.DataGrid
{
    Store = store,
    Title = "Enterprise ARR Ledger",
    ShowToolbar = true,
    ShowTotals = true,
    ShowStatusBar = true,
    Height = 460f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowAddRow` | `bool` | `false` | `set` | `configuration` | Controls the allow add row behavior or state. |
| `AutoRowHeight` | `bool` | `false` | `set` | `configuration` | Controls the auto row height behavior or state. |
| `Culture` | `CultureInfo?` | `null` | `set` | `configuration` | Controls the culture setting. |
| `DefaultDensity` | `DataGridDensity` | `DataGridDensity.Standard` | `set` | `configuration` | Selects the default density mode or option. |
| `DefaultFilterRowMode` | `DataGridFilterRowMode` | `DataGridFilterRowMode.Live` | `set` | `configuration` | Selects the default filter row mode mode or option. |
| `DefaultViewMode` | `DataGridViewMode` | `DataGridViewMode.Table` | `set` | `configuration` | Selects the default view mode mode or option. |
| `DetailRowHeight` | `float` | `160` | `set` | `configuration` | Controls the detail row height setting. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error message content. |
| `Height` | `float` | `460` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows the component's loading state and suppresses normal activation while loading. |
| `PageSize` | `int` | `50` | `set` | `configuration` | Controls the page size setting. |
| `PrintOptions` | `DataGridPrintOptions?` | `null` | `set` | `configuration` | Controls the print options setting. |
| `RemoteSource` | `IDataGridRemoteSource?` | `null` | `set` | `configuration` | Controls the remote source setting. |
| `SearchPlaceholder` | `string` | `"Search..."` | `set` | `configuration` | Placeholder text displayed in the search input. |
| `ShowCheckboxes` | `bool` | `true` | `set` | `configuration` | Controls whether the checkboxes is visible. |
| `ShowGroupFooters` | `bool` | `false` | `set` | `configuration` | When true, renders summary footer rows under each expanded group. |
| `ShowGroupPanel` | `bool` | `false` | `set` | `configuration` | When true, always displays the drag-and-drop group panel strip. |
| `ShowRowNumbers` | `bool` | `true` | `set` | `configuration` | Controls whether the row numbers is visible. |
| `ShowStatusBar` | `bool` | `true` | `set` | `configuration` | Controls whether the status bar is visible. |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Shows search, filter, grouping, density and export toolbar. |
| `ShowTotals` | `bool` | `true` | `set` | `configuration` | Displays bottom aggregation footer (Sum/Avg/Min/Max/Count). |
| `ShowValidationErrors` | `bool` | `false` | `set` | `configuration` | Controls whether the validation errors is visible. |
| `ShowViewSwitcher` | `bool` | `true` | `set` | `configuration` | When true, displays the view-mode switcher (Table/Card/Tile/Layout) in the toolbar. |
| `Store` | `DataGridStore?` | `null` | `set` | `configuration` | Column/row data store with validation, undo/redo, TSV paste and fill-series. |
| `Striped` | `bool` | `false` | `set` | `configuration` | Controls the striped behavior or state. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `ViewportWidth` | `double` | `0` | `set` | `configuration` | Optional explicit viewport width in pixels for deterministic horizontal column virtualization. |
| `ColumnGroups` | `IReadOnlyList<DataGridColumnGroup>?` | `null` | `set` | `data` | Optional multi-level banded column header groups. |
| `Columns` | `IReadOnlyList<DataGridColumn>?` | `null` | `set` | `data` | Column definitions used when Store is not provided. |
| `ConditionalFormatRules` | `IReadOnlyList<DataGridConditionalFormatRule>?` | `null` | `set` | `data` | Optional conditional formatting rules (styles, data bars, color scales, icon sets). |
| `DetailTabs` | `IReadOnlyList<DataGridDetailTab>?` | `null` | `set` | `data` | Collection or structured detail tabs data consumed by the component. |
| `Rows` | `IReadOnlyList<DataGridRow>?` | `null` | `set` | `data` | Row records used when Store is not provided. |
| `CardTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | `set` | `callback` | Invoked when the card template event occurs; inspect the delegate signature for its event payload. |
| `DetailAsyncLoader` | `Func<DataGridRow, CancellationToken, Task<Node>>?` | `null` | `set` | `callback` | Invoked when the detail async loader event occurs; inspect the delegate signature for its event payload. |
| `DetailRowBuilder` | `Func<DataGridRow, Node>?` | `null` | `set` | `callback` | Invoked when the detail row builder event occurs; inspect the delegate signature for its event payload. |
| `LayoutTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | `set` | `callback` | Invoked when the layout template event occurs; inspect the delegate signature for its event payload. |
| `NewRowFactory` | `Func<DataGridStore, DataGridRow>?` | `null` | `set` | `callback` | Invoked when the new row factory event occurs; inspect the delegate signature for its event payload. |
| `OnCellsChanged` | `Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>?` | `null` | `set` | `callback` | Invoked after cells changes; inspect the delegate signature for the updated value or event payload. |
| `OnExportPdf` | `Action<byte[]>?` | `null` | `set` | `callback` | Invoked when the export pdf event occurs; inspect the delegate signature for its event payload. |
| `OnExportText` | `Action<DataGridExportFormat, string>?` | `null` | `set` | `callback` | Invoked when the export text event occurs; inspect the delegate signature for its event payload. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | `set` | `callback` | Invoked when the export xlsx event occurs; inspect the delegate signature for its event payload. |
| `OnLayoutChanged` | `Action<DataGridLayoutState>?` | `null` | `set` | `callback` | Invoked after layout changes; inspect the delegate signature for the updated value or event payload. |
| `OnPrintRequested` | `Action<DataGridPrintOptions>?` | `null` | `set` | `callback` | Invoked when the print requested event occurs; inspect the delegate signature for its event payload. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when the user requests a retry. |
| `OnRowClick` | `Action<DataGridRow>?` | `null` | `set` | `callback` | Invoked when the row click event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<DataGridSelection>?` | `null` | `set` | `callback` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `TileTemplate` | `Func<DataGridRow, DataGridView, Node>?` | `null` | `set` | `callback` | Invoked when the tile template event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveStore` | `DataGridStore` | `not extracted` | `get` | `read-only` | Read-only active store state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `CurrentLayout` | `DataGridViewportLayout` | `not extracted` | `get` | `read-only` | Read-only current layout state exposed by the component. |
| `CurrentView` | `DataGridView` | `not extracted` | `get` | `read-only` | Read-only current view state exposed by the component. |
| `FindController` | `DataGridFindController` | `not extracted` | `get` | `read-only` | Read-only find controller state exposed by the component. |
| `LastCenterColumnWindow` | `ValueTuple<int, int, double, double>` | `not extracted` | `get` | `read-only` | Read-only last center column window state exposed by the component. |
| `Selection` | `DataGridSelection` | `not extracted` | `get` | `read-only` | Read-only selection state exposed by the component. |
| `ViewMode` | `DataGridViewMode` | `not extracted` | `get` | `read-only` | Read-only view mode state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `DataGridAggregate` (enum)

Summary aggregation function for totals and group headers/footers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Sum` | `` | `1` |  |
| `Avg` | `` | `2` |  |
| `Min` | `` | `3` |  |
| `Max` | `` | `4` |  |
| `Count` | `` | `5` |  |
| `Custom` | `` | `6` |  |

### `DataGridAlign` (enum)

Horizontal text alignment of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `DataGridCellAddress` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |

### `DataGridCellChange` (record)

Single cell mutation recorded in history and change events.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `` | Text data supplied by the consuming application. |
| `ColumnKey` | `string` | `` | Text data supplied by the consuming application. |
| `OldValue` | `object?` | `` | Structured data supplied by the consuming application. |
| `NewValue` | `object?` | `` | Structured data supplied by the consuming application. |

### `DataGridCellError` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `` | Text data supplied by the consuming application. |
| `ColumnKey` | `string` | `` | Text data supplied by the consuming application. |
| `Message` | `string` | `` | Text data supplied by the consuming application. |

### `DataGridCellFormat` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `DataGridColumnType` | `` | Structured data supplied by the consuming application. |
| `Decimals` | `int` | `` | Numeric value supplied by the consuming application. |
| `CurrencySymbol` | `string` | `` | Text data supplied by the consuming application. |
| `FormatString` | `string?` | `` | Text data supplied by the consuming application. |
| `IsNumeric` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridCellRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row0` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column0` | `int` | `` | Numeric value supplied by the consuming application. |
| `Row1` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column1` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinRow` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaxRow` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaxColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CellCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsSingleCell` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridChangeReason` (enum)

Reason why cells or rows were mutated.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Edit` | `` | `0` |  |
| `Paste` | `` | `1` |  |
| `Cut` | `` | `2` |  |
| `Clear` | `` | `3` |  |
| `Fill` | `` | `4` |  |
| `RowAdd` | `` | `5` |  |
| `RowDelete` | `` | `6` |  |
| `Replace` | `` | `7` |  |
| `Undo` | `` | `8` |  |
| `Redo` | `` | `9` |  |

### `DataGridColumn` (class)

Column definition for DataGrid and DataGridStore.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Unique column key matching row dictionary keys. |
| `Header` | `string` | `` | Display header text. |
| `ColumnType` | `DataGridColumnType` | `` | Column value type controlling formatting, sorting, filtering, and editing. |
| `Width` | `double` | `` | Initial or preferred column width in pixels. |
| `MinWidth` | `double` | `` | Minimum allowed width in pixels during resizing. |
| `MaxWidth` | `double` | `` | Maximum allowed width in pixels during resizing. |
| `PinSide` | `DataGridPinSide` | `` | Horizontal pinning edge (None, Left, or Right). |
| `Sortable` | `bool` | `` | Whether clicking the header sorts by this column. |
| `Filterable` | `bool` | `` | Whether the column participates in filter row expressions. |
| `Editable` | `bool` | `` | Whether cells in this column can be edited inline, pasted into, cleared, or filled. |
| `Hidden` | `bool` | `` | Whether the column is hidden by default. |
| `Align` | `DataGridAlign?` | `` | Explicit alignment; when null, numeric columns align right, booleans align center, and others align left. |
| `Format` | `string?` | `` | Optional format string (e.g. `"N2"`, `"C2"`, `"P1"`, `"yyyy-MM-dd"`). |
| `Decimals` | `int` | `` | Number of decimal places when formatting numeric values without an explicit numeric format specifier. |
| `CurrencySymbol` | `string` | `` | Currency symbol for Currency columns. |
| `SelectOptions` | `IReadOnlyList<string>?` | `` | Allowed options for Select columns. |
| `Aggregate` | `DataGridAggregate` | `` | Summary aggregation function displayed in totals and group header rows. |
| `Validator` | `Func<object, DataGridValidationResult>?` | `` | Optional validator invoked before committing edits to cells in this column. |
| `ValidationRules` | `IReadOnlyList<DataGridValidationRule>?` | `` | Declarative validation rules evaluated alongside Validator. |
| `Band` | `string?` | `` | Optional column band/group header path (e.g. `"Sales"` or `"Sales/Q1"`) for multi-level headers. |
| `WrapText` | `bool` | `` | When true, cell text wraps across multiple lines instead of single-line ellipsis truncation. |
| `MaxLines` | `int?` | `` | Optional max wrapped lines when WrapText is enabled. |
| `MergeSameValue` | `bool` | `` | When true, contiguous rows with equal values merge vertically in this column. |
| `MergePredicate` | `Func<DataGridRow, DataGridRow, DataGridColumn, bool>?` | `` | Optional custom predicate determining whether two contiguous rows merge vertically. |
| `CustomAggregate` | `Func<IReadOnlyList<object>, decimal?>?` | `` | Optional custom aggregate delegate used when Aggregate is Custom. |
| `CustomAggregateText` | `Func<IReadOnlyList<object>, string>?` | `` | Optional custom text formatter aggregate delegate. |
| `AdditionalAggregates` | `IReadOnlyList<DataGridAggregateDefinition>?` | `` | Additional summary definitions displayed alongside Aggregate (multi-summary per column). |
| `UseStepper` | `bool` | `` | When true on numeric columns, renders +/- stepper controls inside the inline editor. |
| `NumberStep` | `decimal` | `` | Step increment for numeric stepper editors. |
| `NumberMin` | `decimal?` | `` | Optional minimum allowed value for numeric stepper editors. |
| `NumberMax` | `decimal?` | `` | Optional maximum allowed value for numeric stepper editors. |
| `LookupProvider` | `Func<string, IReadOnlyList<string>>?` | `` | Optional callback providing filtered options for Lookup inline editors. |
| `InputMask` | `string?` | `` | Optional input mask for Masked editors (e.g. `"(###) ###-####"`). |
| `SparklineMode` | `DataGridSparklineMode` | `` | Sparkline rendering mode for Sparkline columns. |
| `SparklineColor` | `string?` | `` | Optional stroke/fill CSS color for sparklines. |
| `ImageSize` | `double` | `` | Thumbnail pixel size for Image cells. |
| `CellTemplate` | `Func<DataGridCellRenderContext, Node>?` | `` | Optional custom cell content renderer for non-editing cells. When set and returning a non-null Node, replaces the built-in typed display renderer; returning falls back to the built-in renderer for that cell. |
| `CellEditorTemplate` | `Func<DataGridCellEditorContext, Node>?` | `` | Optional custom inline cell editor factory. When set and returning a non-null Node, replaces the built-in inline editor while reusing DataGridEditSession, DataGridStore validation, undo/redo, change events, and focus restoration. Returning falls back to the built-in editor for that cell. |
| `IsNumeric` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `EffectiveAlign` | `DataGridAlign` | `` | Structured data supplied by the consuming application. |
| `CellFormat` | `DataGridCellFormat` | `` | Resolved format descriptor combining ColumnType, Decimals, CurrencySymbol, and Format. |

### `DataGridColumnGroup` (class)

Banded / multi-level column header group definition.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Header` | `string` | `` | Text data supplied by the consuming application. |
| `ColumnKeys` | `IReadOnlyList<string>` | `` | Column keys belonging directly to this band header. |
| `Children` | `IReadOnlyList<DataGridColumnGroup>?` | `` | Optional nested child column groups for multi-level banded headers. |

### `DataGridColumnType` (enum)

Data type, formatting, and editor mode of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` |  |
| `Number` | `` | `1` |  |
| `Currency` | `` | `2` |  |
| `Percent` | `` | `3` |  |
| `Boolean` | `` | `4` |  |
| `Date` | `` | `5` |  |
| `Select` | `` | `6` |  |
| `Badge` | `` | `7` |  |
| `DateTime` | `` | `8` |  |
| `MultilineText` | `` | `9` |  |
| `Image` | `` | `10` |  |
| `Sparkline` | `` | `11` |  |
| `Lookup` | `` | `12` |  |
| `Masked` | `` | `13` |  |

### `DataGridConditionalFormatRule` (class)

Declarative conditional formatting rule supporting style highlights, data bars, color scales, and icon sets.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `ColumnKey` | `string` | `` | Target column key; empty or null applies when RowLevel is true or across matching cells. |
| `RuleType` | `DataGridConditionalRuleType` | `` | Structured data supplied by the consuming application. |
| `VisualType` | `DataGridConditionalVisualType` | `` | Structured data supplied by the consuming application. |
| `Priority` | `int` | `` | Evaluation priority (lower numbers take precedence). |
| `Enabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Operator` | `DataGridFilterOperator` | `` | Structured data supplied by the consuming application. |
| `Value` | `string?` | `` | Primary value carried by the model. |
| `ValueTo` | `string?` | `` | Text data supplied by the consuming application. |
| `Expression` | `string?` | `` | Text data supplied by the consuming application. |
| `TextPattern` | `string?` | `` | Text data supplied by the consuming application. |
| `TopNCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `TopNIsPercent` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `TopNBottom` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Predicate` | `Func<object, DataGridRow, bool>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RowLevel` | `bool` | `` | When true, applies style formatting across the whole row. |
| `BackgroundCss` | `string?` | `` | Text data supplied by the consuming application. |
| `ForegroundCss` | `string?` | `` | Text data supplied by the consuming application. |
| `FontWeight` | `string?` | `` | Text data supplied by the consuming application. |
| `BorderCss` | `string?` | `` | Text data supplied by the consuming application. |
| `BarColorCss` | `string` | `` | Text data supplied by the consuming application. |
| `BarMin` | `decimal?` | `` | Structured data supplied by the consuming application. |
| `BarMax` | `decimal?` | `` | Structured data supplied by the consuming application. |
| `ShowValue` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ScaleLowHex` | `string` | `` | Text data supplied by the consuming application. |
| `ScaleMidHex` | `string` | `` | Text data supplied by the consuming application. |
| `ScaleHighHex` | `string` | `` | Text data supplied by the consuming application. |
| `IconSet` | `DataGridConditionalIconSet` | `` | Structured data supplied by the consuming application. |
| `LowThreshold` | `decimal?` | `` | Structured data supplied by the consuming application. |
| `HighThreshold` | `decimal?` | `` | Structured data supplied by the consuming application. |

### `DataGridConditionalIconSet` (enum)

Built-in icon set presets for conditional formatting.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Arrows` | `` | `0` |  |
| `TrafficLights` | `` | `1` |  |
| `Trend` | `` | `2` |  |
| `Checks` | `` | `3` |  |

### `DataGridConditionalRuleType` (enum)

Condition matching kind for conditional formatting rules.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `` | `0` |  |
| `Expression` | `` | `1` |  |
| `Text` | `` | `2` |  |
| `Date` | `` | `3` |  |
| `Duplicate` | `` | `4` |  |
| `TopN` | `` | `5` |  |
| `Custom` | `` | `6` |  |

### `DataGridConditionalVisualType` (enum)

Visual renderer type for conditional formatting rules.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Style` | `` | `0` |  |
| `DataBar` | `` | `1` |  |
| `ColorScale` | `` | `2` |  |
| `IconSet` | `` | `3` |  |

### `DataGridDensity` (enum)

Row height density preset (Compact 32px / Standard 40px / Comfortable 48px).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Compact` | `` | `0` |  |
| `Standard` | `` | `1` |  |
| `Comfortable` | `` | `2` |  |

### `DataGridDetailTab` (class)

Descriptor for a tab inside an expanded master-detail row panel.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `ContentBuilder` | `Func<DataGridRow, Node>?` | `` | Custom content builder rendered when this tab is selected. |
| `SubColumns` | `IReadOnlyList<DataGridColumn>?` | `` | Optional sub-table column definitions rendered inside this tab. |
| `SubRowsSelector` | `Func<DataGridRow, IReadOnlyList<DataGridRow>>?` | `` | Optional selector returning sub-table rows for the expanded parent row. |
| `AsyncLoader` | `Func<DataGridRow, CancellationToken, Task<Node>>?` | `` | Optional async lazy-loading content builder with loading/error/retry support. |

### `DataGridExportFormat` (enum)

Export serialization format.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Csv` | `` | `0` |  |
| `Tsv` | `` | `1` |  |
| `Json` | `` | `2` |  |
| `Xlsx` | `` | `3` |  |
| `Html` | `` | `4` |  |
| `Pdf` | `` | `5` |  |

### `DataGridExportScope` (enum)

Row scope for export and print operations.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `All` | `` | `0` |  |
| `Filtered` | `` | `1` |  |
| `Selected` | `` | `2` |  |

### `DataGridFilterCombinator` (enum)

Logical combinator for compound filter rules and groups.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `And` | `` | `0` |  |
| `Or` | `` | `1` |  |

### `DataGridFilterGroupState` (class)

Serializable compound filter group DTO for AOT-safe layout persistence.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Combinator` | `DataGridFilterCombinator` | `` | Structured data supplied by the consuming application. |
| `Rules` | `List<DataGridFilterRuleState>` | `` | Collection data supplied by the consuming application. |
| `Groups` | `List<DataGridFilterGroupState>` | `` | Collection data supplied by the consuming application. |

### `DataGridFilterOperator` (enum)

Type-aware filter condition operator.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Contains` | `` | `0` |  |
| `NotContains` | `` | `1` |  |
| `Equals` | `` | `2` |  |
| `NotEquals` | `` | `3` |  |
| `StartsWith` | `` | `4` |  |
| `EndsWith` | `` | `5` |  |
| `GreaterThan` | `` | `6` |  |
| `GreaterThanOrEqual` | `` | `7` |  |
| `LessThan` | `` | `8` |  |
| `LessThanOrEqual` | `` | `9` |  |
| `Between` | `` | `10` |  |
| `IsEmpty` | `` | `11` |  |
| `IsNotEmpty` | `` | `12` |  |

### `DataGridFilterRowMode` (enum)

Trigger mode for inline filter row editors.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Live` | `` | `0` |  |
| `Enter` | `` | `1` |  |

### `DataGridFilterState` (class)

Serializable column filter entry inside DataGridLayoutState.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Expression` | `string?` | `` | Text data supplied by the consuming application. |
| `Values` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `Combinator` | `DataGridFilterCombinator` | `` | Structured data supplied by the consuming application. |
| `Rules` | `List<DataGridFilterRuleState>?` | `` | Collection data supplied by the consuming application. |

### `DataGridFindController` (class)

Find-and-replace controller scanning visible cells in row-major order with next/previous navigation, optional AOT-safe regex matching, and O(1) cell highlight lookup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Query` | `string` | `` | Text data supplied by the consuming application. |
| `MatchCase` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `MatchWholeCell` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `UseRegex` | `bool` | `` | When true, interprets Query as an AOT-safe regular expression. |
| `RegexError` | `string?` | `` | Non-null error message when UseRegex is true and Query is invalid. |
| `Matches` | `IReadOnlyList<DataGridCellAddress>` | `` | Collection data supplied by the consuming application. |
| `MatchCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CurrentIndex` | `int` | `` | Zero-based index into Matches (-1 when there are no matches). |
| `CurrentMatch` | `DataGridCellAddress?` | `` | Structured data supplied by the consuming application. |

### `DataGridGroupNode` (class)

Collapsible group header node in a grouped DataGridView.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ColumnKey` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `object?` | `` | Primary value carried by the model. |
| `DisplayLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Level` | `int` | `` | Numeric value supplied by the consuming application. |
| `SourceIndices` | `int[]` | `` | Collection data supplied by the consuming application. |
| `RowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Children` | `IReadOnlyList<DataGridGroupNode>?` | `` | Collection data supplied by the consuming application. |
| `Aggregates` | `IReadOnlyDictionary<string, decimal?>` | `` | Collection data supplied by the consuming application. |
| `AllAggregates` | `IReadOnlyDictionary<string, IReadOnlyList<DataGridAggregateResult>>` | `` | All computed summaries per column (supports multiple aggregates and custom delegates). |

### `DataGridLayoutState` (class)

Serializable snapshot of a grid's user layout: column order, widths, visibility, left/right pinning, multi-column sorts, filters, compound filter group, grouping, group footers, aggregates, density, view mode, wrapping, auto row height, filter row mode, and conditional rule toggles. Uses source-generated DataGridJsonContext for full NativeAOT and trimming compatibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColumnOrder` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `ColumnWidths` | `Dictionary<string, double>?` | `` | Collection data supplied by the consuming application. |
| `HiddenColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `LeftPinnedColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `RightPinnedColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `SortDescriptions` | `List<DataGridSort>` | `` | Collection data supplied by the consuming application. |
| `Filters` | `Dictionary<string, DataGridFilterState>` | `` | Collection data supplied by the consuming application. |
| `FilterGroup` | `DataGridFilterGroupState?` | `` | Structured data supplied by the consuming application. |
| `FilterRowMode` | `DataGridFilterRowMode` | `` | Structured data supplied by the consuming application. |
| `GroupBy` | `List<string>` | `` | Collection data supplied by the consuming application. |
| `ShowGroupFooters` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `AggregateOverrides` | `Dictionary<string, List<DataGridAggregateState>>?` | `` | Collection data supplied by the consuming application. |
| `ConditionalRuleEnabled` | `Dictionary<string, bool>?` | `` | Collection data supplied by the consuming application. |
| `WrapTextColumns` | `List<string>?` | `` | Collection data supplied by the consuming application. |
| `AutoRowHeight` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ViewMode` | `DataGridViewMode` | `` | Structured data supplied by the consuming application. |
| `Density` | `DataGridDensity` | `` | Structured data supplied by the consuming application. |

### `DataGridPageOrientation` (enum)

Page orientation for print preview and PDF export.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Portrait` | `` | `0` |  |
| `Landscape` | `` | `1` |  |

### `DataGridPageSize` (enum)

Paper size presets for print preview and PDF export.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `A4` | `` | `0` |  |
| `Letter` | `` | `1` |  |
| `Legal` | `` | `2` |  |

### `DataGridPinSide` (enum)

Horizontal pinning edge of a DataGridColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Left` | `` | `1` |  |
| `Right` | `` | `2` |  |

### `DataGridPrintOptions` (class)

Page setup options for print preview and PDF/HTML printing.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scope` | `DataGridExportScope` | `` | Structured data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `PageSize` | `DataGridPageSize` | `` | Structured data supplied by the consuming application. |
| `Orientation` | `DataGridPageOrientation` | `` | Structured data supplied by the consuming application. |
| `MarginPoints` | `double` | `` | Numeric value supplied by the consuming application. |
| `FontSizePoints` | `double` | `` | Numeric value supplied by the consuming application. |
| `RepeatHeaders` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowGridLines` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowTotals` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowPageNumbers` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `FitToWidth` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridRow` (class)

Row record for DataGrid and DataGridStore, supporting keyed cell values and vertical row pinning (Top / Bottom).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique stable identifier for this row. |
| `PinSide` | `DataGridRowPinSide` | `` | Vertical pinning side for frozen top/bottom rows. |
| `Values` | `IReadOnlyDictionary<string, object>` | `` | Collection data supplied by the consuming application. |

### `DataGridRowPinSide` (enum)

Vertical pinning edge of a DataGridRow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Top` | `` | `1` |  |
| `Bottom` | `` | `2` |  |

### `DataGridSelection` (class)

Spreadsheet selection model supporting active cell, rectangular ranges, multi-range selection, row/column header selection, select-all, and keyboard navigation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ActiveCell` | `DataGridCellAddress?` | `` | Active anchor cell. |
| `Extent` | `DataGridCellAddress?` | `` | Structured data supplied by the consuming application. |
| `PrimaryRange` | `DataGridCellRange?` | `` | Structured data supplied by the consuming application. |
| `Ranges` | `IReadOnlyList<DataGridCellRange>` | `` | Collection data supplied by the consuming application. |
| `SelectedRowIds` | `IReadOnlySet<string>` | `` | Collection data supplied by the consuming application. |
| `SelectedColumns` | `IReadOnlySet<int>` | `` | Collection data supplied by the consuming application. |
| `HasSelection` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridSort` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Direction` | `DataGridSortDirection` | `` | Structured data supplied by the consuming application. |

### `DataGridSparklineMode` (enum)

Rendering style for Sparkline cells.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Line` | `` | `0` |  |
| `Bar` | `` | `1` |  |

### `DataGridStore` (class)

High-performance mutable backing store for DataGrid with lazy column-major value caching, cell validation, clipboard paste, smart fill handle execution, and full Undo/Redo command history.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Columns` | `IReadOnlyList<DataGridColumn>` | `` | Collection data supplied by the consuming application. |
| `Rows` | `IReadOnlyList<DataGridRow>` | `` | Collection data supplied by the consuming application. |
| `ColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Version` | `int` | `` | Monotonically incremented on any structural or data mutation. |
| `StructureVersion` | `int` | `` | Monotonically incremented when row or column collections change. |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `UndoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `UndoLimit` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowValidator` | `Func<DataGridRow, IReadOnlyList<DataGridCellError>>?` | `` | Optional cross-field / row-level validator invoked during ValidateAll and ValidateRow. |

### `DataGridView` (class)

Materialized view pipeline over a DataGridStore: resolves visible/pinned columns, filters rows (expression + global search), sorts stably across multiple keys, separates top/bottom pinned rows, builds nested collapsible groups with per-column aggregates, and computes totals. Designed for 10,000+ rows.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `StoreVersion` | `int` | `` | Numeric value supplied by the consuming application. |
| `LeftPinnedColumns` | `IReadOnlyList<DataGridColumn>` | `` | Visible columns pinned to the left edge. |
| `CenterColumns` | `IReadOnlyList<DataGridColumn>` | `` | Visible scrollable center columns. |
| `RightPinnedColumns` | `IReadOnlyList<DataGridColumn>` | `` | Visible columns pinned to the right edge. |
| `VisibleColumns` | `IReadOnlyList<DataGridColumn>` | `` | All visible columns in display order: LeftPinned -> Center -> RightPinned. |
| `FilteredSourceIndices` | `int[]` | `` | Source indices of all filtered rows (including top/bottom pinned and collapsed groups). |
| `FilteredRows` | `IReadOnlyList<DataGridRow>` | `` | All filtered rows in display order. |
| `TopPinnedRows` | `IReadOnlyList<DataGridRow>` | `` | Rows pinned to the top edge (frozen above scrollable body). |
| `BottomPinnedRows` | `IReadOnlyList<DataGridRow>` | `` | Rows pinned to the bottom edge (frozen below scrollable body, above totals). |
| `BodyLines` | `IReadOnlyList<DataGridViewLine>` | `` | Scrollable body lines (group headers + unpinned data rows outside collapsed groups). |
| `DisplayRows` | `IReadOnlyList<DataGridRow>` | `` | All visible data rows in selection row space (TopPinned + visible Body data rows + BottomPinned). |
| `Groups` | `IReadOnlyList<DataGridGroupNode>?` | `` | Top-level group nodes when grouping is active; null when ungrouped. |
| `IsGrouped` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Totals` | `IReadOnlyDictionary<string, decimal?>` | `` | Summary totals keyed by column key across all filtered rows. |
| `AllTotals` | `IReadOnlyDictionary<string, IReadOnlyList<DataGridAggregateResult>>` | `` | All summary totals per column (supports multiple aggregates and custom delegates). |

### `DataGridViewLine` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsGroupHeader` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Group` | `DataGridGroupNode?` | `` | Structured data supplied by the consuming application. |
| `Row` | `DataGridRow?` | `` | Structured data supplied by the consuming application. |
| `SourceIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `DisplayRowIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsGroupFooter` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `DataGridViewMode` (enum)

Active pluggable display mode of a DataGrid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Table` | `` | `0` |  |
| `Card` | `` | `1` |  |
| `Tile` | `` | `2` |  |
| `Layout` | `` | `3` |  |

### `DataGridViewportLayout` (class)

Virtualization engine that computes visible row ranges in O(1) and visible column ranges in O(log C) from scroll offsets and viewport dimensions for 10,000+ rows.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TotalRowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowHeight` | `double` | `` | Numeric value supplied by the consuming application. |
| `FirstVisibleRow` | `int` | `` | First visible (including overscan) row index; 0 when empty. |
| `LastVisibleRow` | `int` | `` | Last visible (including overscan) row index, inclusive; -1 when there are no rows. |
| `VisibleRowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `TotalContentHeight` | `double` | `` | Numeric value supplied by the consuming application. |
| `TopSpacerHeight` | `double` | `` | Numeric value supplied by the consuming application. |
| `BottomSpacerHeight` | `double` | `` | Numeric value supplied by the consuming application. |
| `HasVariableRowHeights` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ColumnLefts` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `ColumnWidths` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `TotalColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `FirstVisibleColumn` | `int` | `` | First visible (including overscan) column index; 0 when empty. |
| `LastVisibleColumn` | `int` | `` | Last visible (including overscan) column index, inclusive; -1 when there are no columns. |
| `VisibleColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `TotalContentWidth` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling (vertical &amp; horizontal) for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, banded column headers, drag-to-reorder columns and group chips, multi-column sorting, header filter popups (checklist + type-aware condition operators + AND/OR), bottom active filter chips, filter history &amp; builder, typed filter row, nested grouping with group footers &amp; custom/multiple aggregates, master-detail expandable rows (custom/tabs/sub-table/async lazy-load), auto row height, text wrap, cell merging, conditional formatting (rules/data bars/color scales/icon sets), sparklines, richer inline editors, declarative validation &amp; error summary, multi-range clipboard (TSV/CSV/HTML + tile paste), full Undo/Redo, find &amp; replace (with regex &amp; highlight), CSV/TSV/JSON/XLSX/HTML/PDF export with scope selector &amp; print preview, remote server-side paging mode, pluggable Card/Tile/Layout views, and AOT-safe JSON layout state persistence.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling (vertical &amp; horizontal) for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, banded column headers, drag-to-reorder columns and group chips, multi-column sorting, header filter popups (checklist + type-aware condition operators + AND/OR), bottom active filter chips, filter history &amp; builder, typed filter row, nested grouping with group footers &amp; custom/multiple aggregates, master-detail expandable rows (custom/tabs/sub-table/async lazy-load), auto row height, text wrap, cell merging, conditional formatting (rules/data bars/color scales/icon sets), sparklines, richer inline editors, declarative validation &amp; error summary, multi-range clipboard (TSV/CSV/HTML + tile paste), full Undo/Redo, find &amp; replace (with regex &amp; highlight), CSV/TSV/JSON/XLSX/HTML/PDF export with scope selector &amp; print preview, remote server-side paging mode, pluggable Card/Tile/Layout views, and AOT-safe JSON layout state persistence.

## Performance

- Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- Full-featured spreadsheet-grade interactive DataGrid component for AwAUI: virtualized scrolling (vertical &amp; horizontal) for 10,000+ rows, pinned left/right columns, pinned top/bottom rows, banded column headers, drag-to-reorder columns and group chips, multi-column sorting, header filter popups (checklist + type-aware condition operators + AND/OR), bottom active filter chips, filter history &amp; builder, typed filter row, nested grouping with group footers &amp; custom/multiple aggregates, master-detail expandable rows (custom/tabs/sub-table/async lazy-load), auto row height, text wrap, cell merging, conditional formatting (rules/data bars/color scales/icon sets), sparklines, richer inline editors, declarative validation &amp; error summary, multi-range clipboard (TSV/CSV/HTML + tile paste), full Undo/Redo, find &amp; replace (with regex &amp; highlight), CSV/TSV/JSON/XLSX/HTML/PDF export with scope selector &amp; print preview, remote server-side paging mode, pluggable Card/Tile/Layout views, and AOT-safe JSON layout state persistence.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Virtualized Spreadsheet DataGrid

High-density 8-column enterprise revenue ledger with pinned Account/Status columns, Region/Tier grouping, quick filters, formula recalculation (=Seats×Price×12), totals and CSV/TSV/JSON/XLSX export.

````csharp
var store = new DataGridStore(columns, rows);
new AwA.Arc.DataGrid.DataGrid
{
    Store = store,
    Title = "Enterprise ARR Ledger",
    ShowToolbar = true,
    ShowTotals = true,
    ShowStatusBar = true,
    Height = 460f,
};
````

## Related

- [Dock layout](https://awaui.com/arc/components/dock-layout.md): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](https://awaui.com/arc/components/ribbon.md): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](https://awaui.com/arc/components/workflow-canvas.md): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](https://awaui.com/arc/components/rich-text-editor.md): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [A2UI surface](https://awaui.com/arc/components/a2ui-surface.md): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source and validation

- `src/AwA.Arc.DataGrid/UI/DataGrid.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
