# Report designer

> Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.

## Identity

- Kind: `component`
- Section / category: `Components` / `Reporting`
- Class: `AwA.Arc.Reporting.ReportDesigner`
- Install package: `AwAUI.Arc.Reporting`
- Gallery: https://awaui.com/arc/studio/report-designer
- Canonical markdown: https://awaui.com/arc/components/report-designer.md
- Generated from AwA.Arc `0.3.11`

## Agent selection contract

### Use this when
- Use when you need visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Reporting
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Reporting.ArcReportingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Reporting;

ArcReportingControls.Register();
new ReportDesigner
{
    Report = definition,
    DataSource = dataSource,
    GridSizeMm = 2.0,
    SnapToGrid = true,
    OnReportChanged = updated => SaveDraft(updated),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AccessibleLabel` | `string?` | `null` | `set` | `configuration` | Text used for the accessible label. |
| `CustomElementRegistry` | `ReportCustomElementRegistry?` | `null` | `set` | `configuration` | Optional custom element renderer registry forwarded to preview rendering. |
| `DataSource` | `ReportDataSource?` | `null` | `set` | `configuration` | Sample data used when toggling live preview. |
| `GridSizeMm` | `double` | `2.0` | `set` | `configuration` | Snap grid step in millimeters. |
| `Report` | `ReportDefinition?` | `null` | `set` | `configuration` | Controls the report setting. |
| `SnapToGrid` | `bool` | `true` | `set` | `configuration` | Snaps drag-move and resize operations to GridSizeMm. |
| `Template` | `PrintTemplateDefinition?` | `null` | `set` | `configuration` | Controls the template setting. |
| `OnJsonSaved` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the json saved event occurs; inspect the delegate signature for its event payload. |
| `OnReportChanged` | `Action<ReportDefinition>?` | `null` | `set` | `callback` | Invoked after report changes; inspect the delegate signature for the updated value or event payload. |
| `OnTemplateChanged` | `Action<PrintTemplateDefinition>?` | `null` | `set` | `callback` | Invoked after template changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `CurrentReport` | `ReportDefinition` | `not extracted` | `get` | `read-only` | Read-only current report state exposed by the component. |
| `CurrentTemplate` | `PrintTemplateDefinition?` | `not extracted` | `get` | `read-only` | Read-only current template state exposed by the component. |
| `IsPreviewMode` | `bool` | `not extracted` | `get` | `read-only` | Read-only is preview mode state exposed by the component. |
| `IsSnapToGrid` | `bool` | `not extracted` | `get` | `read-only` | Read-only is snap to grid state exposed by the component. |
| `SelectedBandId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected band id state exposed by the component. |
| `SelectedElementId` | `string?` | `not extracted` | `get` | `read-only` | Read-only selected element id state exposed by the component. |
| `StatusMessage` | `string` | `not extracted` | `get` | `read-only` | Read-only status message state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CrossTabDefinition` (class)

Dynamic row/column/measure pivot matrix configuration for a CrossTab band.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowField` | `string` | `` | Text data supplied by the consuming application. |
| `ColumnField` | `string` | `` | Text data supplied by the consuming application. |
| `ValueField` | `string` | `` | Text data supplied by the consuming application. |
| `Aggregate` | `CrossTabAggregate` | `` | Structured data supplied by the consuming application. |
| `DataKey` | `string?` | `` | Optional named sub-dataset key; when empty, aggregates the active band rows. |
| `ShowRowTotals` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowColumnTotals` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowGrandTotal` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CornerLabel` | `string` | `` | Text data supplied by the consuming application. |
| `TotalLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Format` | `string?` | `` | Text data supplied by the consuming application. |
| `RowHeaderWidthMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `ColumnWidthMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `RowHeightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `HeaderBackgroundColor` | `string` | `` | Text data supplied by the consuming application. |
| `TotalBackgroundColor` | `string` | `` | Text data supplied by the consuming application. |
| `BorderColor` | `string` | `` | Text data supplied by the consuming application. |
| `FontSizePt` | `double` | `` | Numeric value supplied by the consuming application. |

### `PrintTemplateDefinition` (class)

Pre-printed form overlay print template (套打) combining paper geometry, background form guide, physical X/Y calibration offsets, X/Y scale compensation, positioning grid, and a dynamic report layout.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Version` | `string` | `` | Text data supplied by the consuming application. |
| `PageSettings` | `ReportPageSettings` | `` | Structured data supplied by the consuming application. |
| `OffsetXMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `OffsetYMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `ScaleX` | `double` | `` | Numeric value supplied by the consuming application. |
| `ScaleY` | `double` | `` | Numeric value supplied by the consuming application. |
| `BackgroundImageBase64` | `string?` | `` | Text data supplied by the consuming application. |
| `BackgroundImageMimeType` | `string` | `` | Text data supplied by the consuming application. |
| `BackgroundImageOpacity` | `double` | `` | Numeric value supplied by the consuming application. |
| `ShowBackgroundOnPreview` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowBackgroundOnPrint` | `bool` | `` | False by default for 套打 so pre-printed paper stock is not over-printed with the guide image. |
| `GridSizeMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `SnapToGrid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowGrid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowCalibrationCrosshairs` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DetailRegionStartYMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `DetailRegionHeightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `DetailRowHeightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `RepeatDetailHeaders` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Report` | `ReportDefinition` | `` | Band-based report definition containing positioned fields and dynamic detail/table regions. |

### `ReportBand` (class)

Horizontal band container within a ReportDefinition.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Kind` | `ReportBandKind` | `` | Structured data supplied by the consuming application. |
| `HeightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `Visible` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `KeepTogether` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `PageBreakBefore` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `PageBreakAfter` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `GroupExpression` | `string?` | `` | Text data supplied by the consuming application. |
| `GroupLevel` | `int` | `` | Numeric value supplied by the consuming application. |
| `RepeatOnEveryPage` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SortAscending` | `bool?` | `` | When set, sorts rows by the group key ascending (true) or descending (false); null preserves input order. |
| `BackgroundColor` | `string?` | `` | Text data supplied by the consuming application. |
| `BorderColor` | `string?` | `` | Text data supplied by the consuming application. |
| `BorderWidthMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `Elements` | `List<ReportElement>` | `` | Collection data supplied by the consuming application. |
| `SubreportDefinition` | `ReportDefinition?` | `` | Structured data supplied by the consuming application. |
| `SubreportDataKey` | `string?` | `` | Text data supplied by the consuming application. |
| `CrossTab` | `CrossTabDefinition?` | `` | Structured data supplied by the consuming application. |

### `ReportBandKind` (enum)

Supported structural band kinds in a band-based report.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ReportHeader` | `` | `0` |  |
| `PageHeader` | `` | `1` |  |
| `GroupHeader` | `` | `2` |  |
| `Detail` | `` | `3` |  |
| `GroupFooter` | `` | `4` |  |
| `PageFooter` | `` | `5` |  |
| `ReportFooter` | `` | `6` |  |
| `Subreport` | `` | `7` |  |
| `CrossTab` | `` | `8` |  |

### `ReportCustomElementRegistry` (class)

Thread-safe registry mapping CustomTypeKey values to IReportCustomElementRenderer instances. Can be scoped per ReportRenderOptions or shared process-wide via Shared.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RegisteredKeys` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |

### `ReportDataSource` (class)

Zero-reflection report data source holding rows, optional report-level parameters, and named sub-datasets for Subreport, Table, and CrossTab.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rows` | `IReadOnlyList<IReportRow>` | `` | Collection data supplied by the consuming application. |
| `SubDatasets` | `IReadOnlyDictionary<string, ReportDataSource>` | `` | Collection data supplied by the consuming application. |
| `Parameters` | `IReadOnlyDictionary<string, object>` | `` | Collection data supplied by the consuming application. |

### `ReportDefinition` (class)

Declarative band-based report definition with AOT-safe JSON persistence.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Author` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Version` | `string` | `` | Text data supplied by the consuming application. |
| `Unit` | `ReportUnit` | `` | Structured data supplied by the consuming application. |
| `PageSettings` | `ReportPageSettings` | `` | Structured data supplied by the consuming application. |
| `Bands` | `List<ReportBand>` | `` | Collection data supplied by the consuming application. |
| `Parameters` | `Dictionary<string, string>` | `` | Collection data supplied by the consuming application. |

### `ReportMargins` (record)

Page margins specified in millimeters.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TopMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `RightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `BottomMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `LeftMm` | `double` | `` | Numeric value supplied by the consuming application. |

### `ReportOrientation` (enum)

Page orientation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Portrait` | `` | `0` |  |
| `Landscape` | `` | `1` |  |

### `ReportPageSettings` (class)

Physical paper, orientation, margin, and header/footer sizing for a report or print template.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PaperSize` | `ReportPaperSize` | `` | Structured data supplied by the consuming application. |
| `Orientation` | `ReportOrientation` | `` | Structured data supplied by the consuming application. |
| `CustomWidthMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `CustomHeightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `Margins` | `ReportMargins` | `` | Structured data supplied by the consuming application. |
| `PageHeaderHeightMm` | `double` | `` | Numeric value supplied by the consuming application. |
| `PageFooterHeightMm` | `double` | `` | Numeric value supplied by the consuming application. |

### `ReportPaperSize` (enum)

Standard physical paper sizes supported by reporting and print templates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `A4` | `` | `0` |  |
| `A3` | `` | `1` |  |
| `A5` | `` | `2` |  |
| `Letter` | `` | `3` |  |
| `Legal` | `` | `4` |  |
| `Custom` | `` | `5` |  |

### `ReportUnit` (enum)

Measurement unit for report layout coordinates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Millimeter` | `` | `0` |  |
| `Point` | `` | `1` |  |

## Implementation notes

Visual band-and-element report designer supporting band outline, toolbox (Text/Field/Image/Line/Rect/ CheckBox/Barcode/Table/Subreport/CrossTab), drag-move and corner resize with snap-to-grid, property inspector, 套打 X/Y offset &amp; scale calibration controls, undo/redo via AOT JSON snapshots, JSON save/load drawer, and instant preview toggle.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Visual band-and-element report designer with snap-to-grid drag/resize, property inspector, overlay calibration, undo/redo, JSON save/load and live preview.
- Visual band-and-element report designer supporting band outline, toolbox (Text/Field/Image/Line/Rect/ CheckBox/Barcode/Table/Subreport/CrossTab), drag-move and corner resize with snap-to-grid, property inspector, 套打 X/Y offset &amp; scale calibration controls, undo/redo via AOT JSON snapshots, JSON save/load drawer, and instant preview toggle.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Visual band & element designer

Drag/resize elements with snap-to-grid, inspect properties, calibrate overlay X/Y offsets, undo/redo via AOT JSON snapshots, and toggle live preview.

````csharp
using AwA.Arc.Reporting;

ArcReportingControls.Register();
new ReportDesigner
{
    Report = definition,
    DataSource = dataSource,
    GridSizeMm = 2.0,
    SnapToGrid = true,
    OnReportChanged = updated => SaveDraft(updated),
};
````

## Related

- [Report viewer](https://awaui.com/arc/components/report-viewer.md): Multi-page band report previewer with zoom, fit-width/page, pre-printed form overlay calibration, print settings and PDF/HTML/CSV/XLSX export.

## Source and validation

- `src/AwA.Arc.Reporting/UI/ReportDesigner.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
