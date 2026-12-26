# Spreadsheet

> Calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots.

## Identity

- Kind: `component`
- Section / category: `Components` / `Spreadsheet`
- Class: `AwA.Arc.Spreadsheet.Spreadsheet`
- Install package: `AwAUI.Arc.Spreadsheet`
- Gallery: https://awaui.com/arc/studio/spreadsheet
- Canonical markdown: https://awaui.com/arc/components/spreadsheet.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need calculable multi-sheet workbook grid with Excel-compatible formula engine, dependency graph, cycle detection, merged cells, freeze panes, undo/redo, XLSX/CSV/TSV and JSON snapshots.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Spreadsheet
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Spreadsheet.ArcSpreadsheetControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Spreadsheet;

ArcSpreadsheetControls.Register();
var wb = new SpreadsheetWorkbook("Q4 Budget");
wb.ActiveSheet.SetFreezePanes(1, 1);
wb.SetCellInput("A1", "Category");
wb.SetCellInput("B1", "Planned");
wb.SetCellInput("B2", "12000");
wb.SetCellInput("B3", "=SUM(B2:B2)");

new Spreadsheet { Workbook = wb, Height = 460f };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string` | `"Spreadsheet"` | `set` | `configuration` | Accessible label for the workbook region. |
| `Culture` | `CultureInfo?` | `null` | `set` | `configuration` | Controls the culture setting. |
| `Height` | `float` | `—` | `set` | `configuration` | Control height in logical pixels. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while preserving normal readability and selection behavior. |
| `ShowFormulaBar` | `bool` | `true` | `set` | `configuration` | Controls whether the formula bar is visible. |
| `ShowSheetTabs` | `bool` | `true` | `set` | `configuration` | Controls whether the sheet tabs is visible. |
| `ShowStatusBar` | `bool` | `true` | `set` | `configuration` | Controls whether the status bar is visible. |
| `ShowToolbar` | `bool` | `true` | `set` | `configuration` | Controls whether the toolbar is visible. |
| `ViewportWidth` | `double` | `Auto` | `set` | `configuration` | Optional explicit grid viewport width. |
| `Workbook` | `SpreadsheetWorkbook?` | `Internal` | `set` | `configuration` | External workbook model backing sheets, formulas, merges, and history. |
| `OnCopyText` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the copy text event occurs; inspect the delegate signature for its event payload. |
| `OnExportCsv` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the export csv event occurs; inspect the delegate signature for its event payload. |
| `OnExportJson` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the export json event occurs; inspect the delegate signature for its event payload. |
| `OnExportTsv` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the export tsv event occurs; inspect the delegate signature for its event payload. |
| `OnExportXlsx` | `Action<byte[]>?` | `null` | `set` | `callback` | Invoked when the export xlsx event occurs; inspect the delegate signature for its event payload. |
| `OnImportRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the import requested event occurs; inspect the delegate signature for its event payload. |
| `OnPasteTextRequested` | `Func<string>?` | `null` | `set` | `callback` | Invoked when the paste text requested event occurs; inspect the delegate signature for its event payload. |
| `OnSelectionChanged` | `Action<SpreadsheetSelection>?` | `null` | `set` | `callback` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `OnWorkbookChanged` | `Action<SpreadsheetChangeEvent>?` | `null` | `set` | `callback` | Invoked after workbook changes; inspect the delegate signature for the updated value or event payload. |
| `ReadSystemClipboard` | `Func<string>?` | `null` | `set` | `callback` | Invoked when the read system clipboard event occurs; inspect the delegate signature for its event payload. |
| `WriteSystemClipboard` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the write system clipboard event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSheet` | `SpreadsheetSheet` | `not extracted` | `get` | `read-only` | Read-only active sheet state exposed by the component. |
| `ActiveWorkbook` | `SpreadsheetWorkbook` | `not extracted` | `get` | `read-only` | Read-only active workbook state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `IsEditing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is editing state exposed by the component. |
| `Selection` | `SpreadsheetSelection` | `not extracted` | `get` | `read-only` | Read-only selection state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SpreadsheetAddress` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsValid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SpreadsheetChangeEvent` (record)

Workbook mutation notification payload.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reason` | `SpreadsheetChangeReason` | `` | Structured data supplied by the consuming application. |
| `SheetId` | `string?` | `` | Text data supplied by the consuming application. |
| `AffectedCells` | `int` | `` | Numeric value supplied by the consuming application. |

### `SpreadsheetChangeReason` (enum)

Category of workbook change notification.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Edit` | `` | `0` |  |
| `Paste` | `` | `1` |  |
| `Cut` | `` | `2` |  |
| `Clear` | `` | `3` |  |
| `Fill` | `` | `4` |  |
| `Style` | `` | `5` |  |
| `Merge` | `` | `6` |  |
| `Unmerge` | `` | `7` |  |
| `Resize` | `` | `8` |  |
| `Freeze` | `` | `9` |  |
| `Sheet` | `` | `10` |  |
| `Recalculate` | `` | `11` |  |
| `Undo` | `` | `12` |  |
| `Redo` | `` | `13` |  |
| `Import` | `` | `14` |  |

### `SpreadsheetHistory` (class)

Bounded Undo/Redo command history stack for SpreadsheetWorkbook.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MaxEntries` | `int` | `` | Numeric value supplied by the consuming application. |
| `UndoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `NextUndoDescription` | `string?` | `` | Text data supplied by the consuming application. |
| `NextRedoDescription` | `string?` | `` | Text data supplied by the consuming application. |

### `SpreadsheetRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `SpreadsheetAddress` | `` | Structured data supplied by the consuming application. |
| `End` | `SpreadsheetAddress` | `` | Structured data supplied by the consuming application. |
| `MinRow` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaxRow` | `int` | `` | Numeric value supplied by the consuming application. |
| `MinColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `MaxColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `RowCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `ColumnCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `CellCount` | `long` | `` | Numeric value supplied by the consuming application. |
| `IsSingleCell` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SpreadsheetSelection` (class)

Tracks the active cell, selection anchor, and normalized selection range (merge-aware).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ActiveCell` | `SpreadsheetAddress` | `` | Structured data supplied by the consuming application. |
| `AnchorCell` | `SpreadsheetAddress` | `` | Structured data supplied by the consuming application. |
| `Range` | `SpreadsheetRange` | `` | Structured data supplied by the consuming application. |

### `SpreadsheetSheet` (class)

Single worksheet with sparse cell storage, merged cell ranges, freeze panes, per-column widths, per-row heights, and read-only protection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `ReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `TabColor` | `string?` | `` | Text data supplied by the consuming application. |
| `GridLinesVisible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultColumnWidth` | `double` | `` | Numeric value supplied by the consuming application. |
| `DefaultRowHeight` | `double` | `` | Numeric value supplied by the consuming application. |
| `FrozenRows` | `int` | `` | Numeric value supplied by the consuming application. |
| `FrozenColumns` | `int` | `` | Numeric value supplied by the consuming application. |
| `PopulatedCellCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `MergedRanges` | `IReadOnlyList<SpreadsheetMergeRange>` | `` | Collection data supplied by the consuming application. |
| `ColumnWidths` | `IReadOnlyDictionary<int, double>` | `` | Collection data supplied by the consuming application. |
| `RowHeights` | `IReadOnlyDictionary<int, double>` | `` | Collection data supplied by the consuming application. |
| `RowCount` | `int` | `` | Visible grid row count (at least DefaultSheetRows, expands with content). |
| `ColumnCount` | `int` | `` | Visible grid column count (at least DefaultSheetColumns, expands with content). |

### `SpreadsheetSheetCellRef` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SheetName` | `string` | `` | Text data supplied by the consuming application. |
| `Row` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |
| `Address` | `SpreadsheetAddress` | `` | Structured data supplied by the consuming application. |

### `SpreadsheetWorkbook` (class)

Multi-sheet calculable workbook holding worksheets, formula dependency graph, bounded Undo/Redo history, incremental recalculation, and clipboard/fill formula shifting.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sheets` | `IReadOnlyList<SpreadsheetSheet>` | `` | Collection data supplied by the consuming application. |
| `History` | `SpreadsheetHistory` | `` | Structured data supplied by the consuming application. |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `ActiveSheetIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `ActiveSheet` | `SpreadsheetSheet` | `` | Structured data supplied by the consuming application. |
| `TodayProvider` | `Func<DateTime>` | `` | Optional injectable clock used by the `TODAY()` formula function (defaults to local date). |
| `LastRecalculatedCount` | `int` | `` | Count of formula cells evaluated during the most recent recalculation pass. |
| `LastRecalculatedCells` | `IReadOnlyList<SpreadsheetSheetCellRef>` | `` | Exact cells evaluated during the most recent recalculation pass (diagnostics &amp; tests). |

## Implementation notes

Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.

## Accessibility and interaction

- Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.

## Performance

- Calculable multi-sheet Excel-style Spreadsheet control for AwAUI: sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport, formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar, relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation, zero-dependency OOXML `.xlsx` import/export, CSV/TSV, and AOT-safe JSON snapshots.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Calculable multi-sheet workbook

Excel-compatible formula engine with dependency graph, cycle detection, frozen panes, merged cells, sheet tabs, undo/redo, and zero-dependency XLSX/CSV/JSON export.

````csharp
using AwA.Arc.Spreadsheet;

ArcSpreadsheetControls.Register();
var wb = new SpreadsheetWorkbook("Q4 Budget");
wb.ActiveSheet.SetFreezePanes(1, 1);
wb.SetCellInput("A1", "Category");
wb.SetCellInput("B1", "Planned");
wb.SetCellInput("B2", "12000");
wb.SetCellInput("B3", "=SUM(B2:B2)");

new Spreadsheet { Workbook = wb, Height = 460f };
````

## Source and validation

- `src/AwA.Arc.Spreadsheet/UI/Spreadsheet.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
