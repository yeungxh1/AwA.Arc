# Ask your data

> Natural-language-to-SQL / chart data Q&A prompt card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AskYourData`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/ask-your-data
- Canonical markdown: https://awaui.com/arc/components/ask-your-data.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need natural-language-to-SQL / chart data Q&A prompt card.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new AskYourData
{
    Simulation = AskYourDataSimulation.CreateWeeklySignups(),
    AutoRun = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoRun` | `bool?` | `Auto for Simulation` | `set` | `configuration` | Automatically runs the initial question on mount. |
| `Chart` | `AskYourDataChartKind?` | `null` | `set` | `configuration` | Controlled chart view override; null lets each result pick its own chart or DefaultChart. |
| `DefaultChart` | `AskYourDataChartKind` | `AskYourDataChartKind.Bar` | `set` | `configuration` | Default visualization when a result does not specify one. |
| `Dialect` | `string` | `"PostgreSQL"` | `set` | `configuration` | Legacy/convenience SQL dialect shown in the SQL metadata (default `"PostgreSQL"`). |
| `InitialResult` | `AskYourDataResult?` | `null` | `set` | `configuration` | Optional pre-populated analytics result shown immediately on mount. |
| `InitialStage` | `AskYourDataStage?` | `null` | `set` | `configuration` | Optional initial stage override (e.g. Idle to start on the empty prompt state). |
| `KeepSqlOpen` | `bool` | `false` | `set` | `configuration` | Keeps the Generated SQL panel open after query execution starts instead of auto-folding. |
| `Labels` | `AskYourDataLabels` | `Default` | `set` | `configuration` | All localizable strings and count/duration formatters. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Placeholder` | `string` | `"Ask a question about your data"` | `set` | `configuration` | Placeholder of the empty question field. |
| `Question` | `string?` | `Simulation question` | `set` | `configuration` | Natural-language question shown in the input field. |
| `Simulation` | `AskYourDataSimulation?` | `Default analytics` | `set` | `configuration` | Built-in or custom simulation with keyword-matched answers, SQL, rows scanned, and chartable results. |
| `Source` | `AskYourDataSource?` | `analytics · PostgreSQL` | `set` | `configuration` | Database metadata (Name, Dialect, optional SVG Mark). |
| `SourceName` | `string` | `"analytics"` | `set` | `configuration` | Legacy/convenience database name shown in the field (default `"analytics"`). |
| `Suggestions` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Starter prompt suggestions. Null uses simulation's suggestions; empty list hides them. |
| `GenerateSql` | `Func<AskYourDataSqlRequest, Task<string>>?` | `null` | `set` | `callback` | Async SQL generator returning the complete SQL string (revealed 4 tokens / 34 ms). |
| `OnChartChanged` | `Action<AskYourDataChartKind>?` | `null` | `set` | `callback` | Called when the user switches between Bar, Line, and Table views. |
| `OnCopySql` | `Action<string>?` | `null` | `set` | `callback` | Called when the user clicks Copy SQL. |
| `OnFailed` | `Action<Exception, string, AskYourDataErrorStage>?` | `null` | `set` | `callback` | Called when SQL generation or query execution fails (not on user Stop). |
| `OnQuestionChanged` | `Action<string>?` | `null` | `set` | `callback` | Called when the question text changes. |
| `OnReady` | `Action<AskYourData>?` | `null` | `set` | `callback` | Called once mounted so callers/tests can invoke imperative APIs directly. |
| `OnResultReady` | `Action<AskYourDataResult>?` | `null` | `set` | `callback` | Called when a query result is ready (legacy signature preserved). |
| `OnResultReadyDetail` | `Action<AskYourDataResult, string, string>?` | `null` | `set` | `callback` | Detailed result-ready callback receiving `(result, question, sql)`. |
| `OnStageChanged` | `Action<AskYourDataStage>?` | `null` | `set` | `callback` | Called when Stage transitions. |
| `QueryHandler` | `Func<string, AskYourDataResult>?` | `null` | `set` | `callback` | Legacy synchronous query handler (100% preserved). |
| `RunQuery` | `Func<AskYourDataQueryRequest, Task<AskYourDataResult>>?` | `null` | `set` | `callback` | Execute read-only SQL, report row-scan progress, and return a chartable AskYourDataResult. |
| `StreamSql` | `Func<AskYourDataSqlRequest, IAsyncEnumerable<string>>?` | `null` | `set` | `callback` | Async streaming SQL generator yielding incremental chunks (takes precedence over GenerateSql). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `DisplayedChart` | `AskYourDataChartKind` | `not extracted` | `get` | `read-only` | Read-only displayed chart state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsSqlOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is sql open state exposed by the component. |
| `Result` | `AskYourDataResult?` | `not extracted` | `get` | `read-only` | Read-only result state exposed by the component. |
| `RowsScanned` | `long` | `not extracted` | `get` | `read-only` | Read-only rows scanned state exposed by the component. |
| `Sql` | `string` | `not extracted` | `get` | `read-only` | Read-only sql state exposed by the component. |
| `Stage` | `AskYourDataStage` | `not extracted` | `get` | `read-only` | Read-only stage state exposed by the component. |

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

### `AskYourDataChartKind` (enum)

Visualization mode of an AskYourData answer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bar` | `` | `0` | Bars: stacked when the result's series add up, side by side when they do not. |
| `Line` | `` | `1` | One line per series. |
| `Table` | `` | `2` | A table with a row per category and a column per series. |

### `AskYourDataErrorStage` (enum)

Which step of an AskYourData run failed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sql` | `` | `0` | The SQL to run (read only). |
| `Query` | `` | `1` | Running the query. |

### `AskYourDataLabels` (class)

Every word AskYourData shows or says, in English by default. Replace the whole object to localize or reword; counts and times are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `` | The name of the question field. |
| `Ask` | `string` | `` | The Ask button. |
| `Stop` | `string` | `` | The Ask button while a run is in progress (it stops it). |
| `EmptyTitle` | `Func<string, string>` | `` | The empty state's line, from the source name: "Ask a question about analytics". |
| `EmptyHint` | `string` | `` | The empty state's quiet line. |
| `Suggestions` | `string` | `` | The heading over the suggestions. |
| `GeneratedSql` | `string` | `` | The title of the SQL panel's row. |
| `WritingMeta` | `string` | `` | The SQL meta while the model writes. |
| `RunningMeta` | `string` | `` | The SQL meta while the query runs. |
| `CopySql` | `string` | `` | The name of the Copy SQL button. |
| `SqlCode` | `string` | `` | The name of the scrollable code well. |
| `WritingSql` | `string` | `` | The stage header while the model writes. |
| `RunningQuery` | `string` | `` | The stage header while the query runs. |
| `RowsScanned` | `string` | `` | The rows scanned after the rolling count: "rows scanned". |
| `NoData` | `string` | `` | The stage header when the query matched no rows. |
| `NoDataHint` | `string` | `` | The quiet line under NoData. |
| `SqlFailed` | `string` | `` | The stage header when writing the SQL failed. |
| `QueryFailed` | `string` | `` | The stage header when running the query failed. |
| `Stopped` | `string` | `` | The stage header after the person stopped the run. |
| `StoppedHint` | `string` | `` | The quiet line under Stopped. |
| `TryAgain` | `string` | `` | The Try again button of a failed run. |
| `ChartView` | `string` | `` | The chart switch's name and its options. |
| `Bar` | `string` | `` | Text data supplied by the consuming application. |
| `Line` | `string` | `` | Text data supplied by the consuming application. |
| `RunAgain` | `string` | `` | Text data supplied by the consuming application. |
| `NothingElse` | `string` | `` | Text data supplied by the consuming application. |
| `SqlIncomplete` | `string` | `` | Text data supplied by the consuming application. |
| `QueryStopped` | `string` | `` | Text data supplied by the consuming application. |
| `Unmatched` | `string` | `` | Text data supplied by the consuming application. |
| `DifferentQuestion` | `string` | `` | Text data supplied by the consuming application. |
| `RowUnit` | `string` | `` | Text data supplied by the consuming application. |
| `Schema` | `string` | `` | Text data supplied by the consuming application. |
| `ReadOnly` | `string` | `` | Text data supplied by the consuming application. |
| `LinesCount` | `string` | `` | Text data supplied by the consuming application. |
| `UnknownQuery` | `string` | `` | Text data supplied by the consuming application. |
| `Bars` | `string` | `` | The bar view. |
| `Lines` | `string` | `` | The line view. |
| `Table` | `string` | `` | The table view. |
| `Total` | `string` | `` | The total in the readout and the table's last column. |
| `Category` | `string` | `` | The table's first column when the result names none. |
| `Rows` | `Func<long, string>` | `` | The rows the query returned: "48 rows", "1 row". |
| `Duration` | `Func<double, string>` | `` | The query time from milliseconds: "214ms", "1.2s". |
| `Simulated` | `string` | `` | The live region after a simulated run. |
| `ChartName` | `Func<string, string>` | `` | The name of the chart, from the result title: "Weekly signups by plan, chart". |
| `ChartHint` | `string` | `` | The hint of the chart group. |

### `AskYourDataLegendValue` (enum)

What follows each label in an AskYourData legend.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sum` | `` | `0` | The series total, for flows such as signups. |
| `Last` | `` | `1` | The latest value, for levels such as MRR. |
| `None` | `` | `2` | Nothing. |

### `AskYourDataQueryRequest` (class)

What RunQuery receives.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sql` | `string` | `` | The SQL to run (read only). |
| `Question` | `string` | `` | The question as asked. |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the person presses Stop or asks again. Honour it. |

### `AskYourDataResult` (record)

Structured analytics result returned for a natural-language question.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string?` | `` | Text data supplied by the consuming application. |
| `Categories` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Series` | `IReadOnlyList<AskYourDataSeries>` | `` | Collection data supplied by the consuming application. |
| `Sql` | `string` | `` | The SQL to run (read only). |
| `Insight` | `string` | `` | Text data supplied by the consuming application. |
| `Stacked` | `bool` | `` | Whether the series add up (default true): bars stack, and the legend, readout and table show totals. Set false for rates and averages; bars then group side by side. |
| `LegendValue` | `AskYourDataLegendValue?` | `` | What follows each legend label; Sum when stacked, else none, when null. |
| `Chart` | `AskYourDataChartKind?` | `` | The view this result opens on; the card's DefaultChart when null. |
| `CategoryLabel` | `string?` | `` | The header of the table's first column, such as "Week"; "Category" when null. |
| `FormatValue` | `Func<double, string>?` | `` | Formats axis ticks, legend values, the readout and table cells (such as $258k or 3.9%); en-US grouping when null. |
| `RowCount` | `long?` | `` | The rows the query returned, shown in the SQL meta as "48 rows". |
| `DurationMs` | `double?` | `` | The query time in milliseconds, shown as 214ms or 1.2s. |
| `HasData` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AskYourDataSeries` (record)

One data series charted inside AskYourData.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Values` | `IReadOnlyList<double>` | `` | Collection data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `AskYourDataSimulation` (class)

A model and a database an AskYourData plays while the app wires neither: the question it asks on its own, the suggestions, the source, and the answers it knows. A question that contains one of an answer's Keywords gets that answer (the first match in order); any other gets Fallback.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Question` | `string?` | `` | The question as asked. |
| `Suggestions` | `IReadOnlyList<string>?` | `` | The questions offered in the empty state and after an empty result (the card's own Suggestions win). |
| `Source` | `AskYourDataSource?` | `` | The database it runs against. |
| `Answers` | `IList<AskYourDataSimulationAnswer>?` | `` | The answers, checked in order against the question. |
| `Fallback` | `AskYourDataSimulationAnswer?` | `` | The answer to a question no other answer matches; null writes no SQL and finds no rows. |

### `AskYourDataSimulationAnswer` (class)

One answer of an AskYourDataSimulation: the words that pick it, the SQL, the rows scanned and the result.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Keywords` | `IList<string>` | `` | Words that pick this answer when the question contains one (case does not matter). |
| `Sql` | `string` | `` | The SQL to run (read only). |
| `RowsScanned` | `long` | `` | The rows the query scans: the running state's count rolls up to it. |
| `Result` | `AskYourDataResult?` | `` | The chart ready result; null finds no rows. |

### `AskYourDataSource` (class)

The database an AskYourData question runs against.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The name shown in the field and the empty state, such as "analytics". Empty shows no name. |
| `Dialect` | `string?` | `` | The SQL dialect, which leads the SQL meta ("PostgreSQL · 48 rows · 214ms"). Null leaves it out. |
| `Mark` | `SvgDocument?` | `` | An optional stroked SVG glyph for the source; a database cylinder when null. |

### `AskYourDataSqlRequest` (class)

What GenerateSql and StreamSql receive.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Question` | `string` | `` | The question as asked. |
| `Source` | `AskYourDataSource` | `` | The database it runs against. |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the person presses Stop or asks again. Honour it. |

### `AskYourDataStage` (enum)

Execution stage of an AskYourData query.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing asked yet: the empty state with the source and the suggestions. |
| `Writing` | `` | `1` | The model is writing the SQL, which streams into the Generated SQL panel. |
| `Running` | `` | `2` | The query runs; the rows scanned roll in. |
| `Done` | `` | `3` | The answer is charted. |
| `Empty` | `` | `4` | The query matched no rows: a message and the suggestions. |
| `Error` | `` | `5` | Writing or running failed: the error verbatim and Try again. |
| `Stopped` | `` | `6` | The person stopped the run. |

## Implementation notes

Natural-language database analytics card (1:1 fidelity rebuild of official `TKCode.Arc.AskYourData`) engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly 0 per-frame DOM rebuilds and 0 idle timers: Question bar with source badge, natural-language input, and Ask / Stop circular action. Collapsible Generated SQL panel with spinning/success/error/stopped status glyph, crossfading dialect/rows/duration meta, Copy → Check 1.9 s morph button, spring-rotated chevron, and syntax-highlighted streaming SQL reveal (140 ms per-chunk fades, Light/Dark OKLCH palette). Running state with rolling tabular rows-scanned odometer over a 12-bar breathing skeleton (1.6 s sine). Switchable Bar (stacked or grouped), Line, and Table result views in a fixed 200 px plot area with hover/keyboard column spotlight, dashed crosshair, ringed dots, and auto-flipping floating tooltip card. Streaming AI narrative insight below the chart with 2-line reserved height and 140 ms per-chunk fades. Full GenerateSql, StreamSql, RunQuery, QueryHandler, and Simulation support, Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.

Use AskYourData to turn natural-language questions into inspectable SQL, live query progress, interactive Bar/Line/Table charts, and a streamed narrative takeaway.

## Accessibility and interaction

- Switchable Bar (stacked or grouped), Line, and Table result views in a fixed 200 px plot area with hover/keyboard column spotlight, dashed crosshair, ringed dots, and auto-flipping floating tooltip card.

## Motion

- Collapsible Generated SQL panel with spinning/success/error/stopped status glyph, crossfading dialect/rows/duration meta, Copy → Check 1.9 s morph button, spring-rotated chevron, and syntax-highlighted streaming SQL reveal (140 ms per-chunk fades, Light/Dark OKLCH palette).
- Streaming AI narrative insight below the chart with 2-line reserved height and 140 ms per-chunk fades.
- Full GenerateSql, StreamSql, RunQuery, QueryHandler, and Simulation support, Light/Dark OKLCH parity, `Full / Reduced / Off` motion compliance, and 100% backward compatibility.

## Responsive and platform behavior

- Switchable Bar (stacked or grouped), Line, and Table result views in a fixed 200 px plot area with hover/keyboard column spotlight, dashed crosshair, ringed dots, and auto-flipping floating tooltip card.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Ask-Your-Data analytics card

Watch a read-only query run on sample data. Inspect the SQL, explore the chart or compare weekly totals in the table.

````csharp
new AskYourData
{
    Simulation = AskYourDataSimulation.CreateWeeklySignups(),
    AutoRun = true,
};
````

### Empty state & starter prompt suggestions

Starting in Idle with AutoRun = false displays the source-aware prompt, quiet hint, and clickable starter prompt pills that launch the full Writing → Running → Done pipeline.

````csharp
new AskYourData
{
    Simulation = AskYourDataSimulation.CreateDefault(),
    AutoRun = false,
};
````

### Compact width & SQL drawer kept open

Below 520 px the source keeps only its cylinder glyph and the chart switcher moves cleanly into the result body. KeepSqlOpen = true leaves the syntax-highlighted SQL drawer expanded.

````csharp
new Div
{
    Class = "max-w-[460px]",
    Children = [new AskYourData { KeepSqlOpen = true, DefaultChart = AskYourDataChartKind.Line }],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/AskYourData.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
