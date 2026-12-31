# Enrich column

> Spreadsheet column AI batch enrichment progress card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.EnrichColumn`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/enrich-column
- Canonical markdown: https://awaui.com/arc/components/enrich-column.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need spreadsheet column AI batch enrichment progress card.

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
new EnrichColumn
{
    Simulation = EnrichColumnSimulation.CreateAccounts(),
    AutoRun = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoRun` | `bool` | `true` | `set` | `configuration` | Automatically runs on mount when no cells are pre-populated. |
| `Column` | `EnrichColumnDefinition?` | `null` | `set` | `configuration` | AI column name and prompt (takes precedence over ColumnName/Prompt). |
| `ColumnName` | `string` | `"Pricing model"` | `set` | `configuration` | AI column heading. |
| `Concurrency` | `int` | `2` | `set` | `configuration` | Maximum cells running concurrently (staggered 140 ms apart). |
| `DensityOverride` | `EnrichColumnDensity?` | `null` | `set` | `configuration` | Overrides responsive density (Regular, Compact, Narrow). |
| `IsEditable` | `bool` | `true` | `set` | `configuration` | Shows the inline column editor pencil button. |
| `Labels` | `EnrichColumnLabels` | `EnrichColumnLabels.Default` | `set` | `configuration` | Localization and screen-reader wording. |
| `Model` | `EnrichColumnModel?` | `null` | `set` | `configuration` | Model name, detail, and mark shown in the footer. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | `set` | `configuration` | Model name shown in the footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides theme motion level (Full, Reduced, Off). |
| `Note` | `string?` | `null` | `set` | `configuration` | Short note shown after the row count in the top bar (defaults to "sample data" while simulated). |
| `Prompt` | `string` | `"Find starting price and whether a free tier exists"` | `set` | `configuration` | Prompt run for each row. |
| `Simulation` | `EnrichColumnSimulation?` | `CreateDefault()` | `set` | `configuration` | Built-in simulation played when Rows is null; set explicitly to null for an empty frame. |
| `Title` | `string` | `"Prospects"` | `set` | `configuration` | Table name in the top bar (falls back to Simulation.Title when not explicitly set). |
| `InitialCells` | `IReadOnlyDictionary<string, EnrichColumnCell>?` | `null` | `set` | `data` | Pre-populated cells keyed by row ID. |
| `Rows` | `IReadOnlyList<EnrichColumnRow>?` | `null` | `set` | `data` | Rows to enrich; null plays Simulation.Rows. |
| `Enrich` | `Func<EnrichColumnRow, string, int, EnrichColumnResult>?` | `null` | `set` | `callback` | Synchronous enrichment delegate (row, prompt, attempt). |
| `EnrichAsync` | `Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>>?` | `null` | `set` | `callback` | Async enrichment delegate with SetActivity and CancellationToken. |
| `OnCellChanged` | `Action<EnrichColumnRow, EnrichColumnCellStatus, string>?` | `null` | `set` | `callback` | Fired whenever a cell transitions state. |
| `OnCellStateChanged` | `Action<EnrichColumnRow, EnrichColumnCell>?` | `null` | `set` | `callback` | TKCode.Arc parity callback with full immutable EnrichColumnCell. |
| `OnColumnChanged` | `Action<EnrichColumnDefinition>?` | `null` | `set` | `callback` | TKCode.Arc parity callback invoked when the column name/prompt is edited and saved. |
| `OnPromptChanged` | `Action<string>?` | `null` | `set` | `callback` | Backward-compatible callback invoked when the prompt is edited and saved. |
| `OnReady` | `Action<EnrichColumn>?` | `null` | `set` | `callback` | Optional callback invoked on mount with the component instance (for programmatic control/tests). |
| `OnRunCompleted` | `Action<int, int>?` | `null` | `set` | `callback` | Fired when a full run finishes with (doneCount, failedCount). |
| `OnRunSettled` | `Action<IReadOnlyDictionary<string, EnrichColumnCell>, bool>?` | `null` | `set` | `callback` | TKCode.Arc parity callback invoked when a run finishes or stops (cellsSnapshot, wasStopped). |
| `OnSourceRequested` | `Action<EnrichColumnRow, EnrichColumnSource>?` | `null` | `set` | `callback` | Fired when a user clicks a source citation link. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Cells` | `IReadOnlyDictionary<string, EnrichColumnCell>` | `not extracted` | `get` | `read-only` | Read-only cells state exposed by the component. |
| `IsEditing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is editing state exposed by the component. |
| `IsRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is running state exposed by the component. |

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

### `EnrichColumnCell` (class)

Immutable snapshot of one cell of the AI column: its status and, once settled, its value and source or the reason it failed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `EnrichColumnCellStatus` | `` | Where the cell is. |
| `Value` | `string?` | `` | The value, once done. |
| `Source` | `EnrichColumnSource?` | `` | Where the value came from, once done. |
| `Error` | `string?` | `` | Why it failed, once failed. |
| `Activity` | `string?` | `` | What the cell is doing while it runs ("Searching for the company"). |
| `Attempt` | `int` | `` | How many times the cell has been run (1 on the first run). |
| `HasValue` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `EnrichColumnCellStatus` (enum)

Execution state of a single enriched cell in EnrichColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Not run yet: a dash. |
| `Running` | `` | `1` | Working: a spinner and a shimmering activity label. |
| `Done` | `` | `2` | Settled into a value, with its source when there is one. |
| `Failed` | `` | `3` | Failed: an alert, "Failed" and the reason, with a retry control. |
| `Queued` | `` | `4` | Waiting for a free worker: a clock and "Queued". |

### `EnrichColumnContext` (class)

Context passed to an async enrichment delegate for each row: the column and prompt, a cancellation token, the attempt number, and SetActivity for the shimmering label.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Row` | `EnrichColumnRow` | `` | The row being enriched. |
| `Column` | `EnrichColumnDefinition` | `` | The column as it was when this cell started. |
| `Prompt` | `string` | `` | Text data supplied by the consuming application. |
| `Attempt` | `int` | `` | How many times the cell has been run (1 on the first run). |
| `CancellationToken` | `CancellationToken` | `` | Fires when the run is stopped or replaced. |

### `EnrichColumnDefinition` (record)

The AI column: its name in the header and the prompt that runs down every row.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The model's display name. |
| `Prompt` | `string` | `` | Text data supplied by the consuming application. |

### `EnrichColumnDensity` (enum)

Responsive density breakpoints matching official `TKCode.Arc.EnrichColumnDensity`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Regular` | `` | `0` | 560 px and wider: everything shows. |
| `Compact` | `` | `1` | Below 560 px: domain, source text, and model detail fold away. |
| `Narrow` | `` | `2` | Below 440 px: 16 px gutters, values wrap to two lines in 60 px rows, failure reasons hide behind "Failed". |

### `EnrichColumnLabels` (class)

Every word EnrichColumn shows or says, in English by default. Matches official `TKCode.Arc.EnrichColumnLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowHeader` | `string` | `` | The header of the row column. |
| `Rows` | `Func<int, string>` | `` | The row count in the top bar: "5 rows". |
| `SampleNote` | `string` | `` | The note after the row count when the column runs its built-in simulation. |
| `RunColumn` | `string` | `` | The column button before anything has run. |
| `Stop` | `string` | `` | The column button while it runs. |
| `Rerun` | `string` | `` | The column button once cells have values. |
| `Reset` | `string` | `` | The reset button label. |
| `RetryFailed` | `string` | `` | The retry-failed action label. |
| `EditColumn` | `string` | `` | The name of the edit control on the column header. |
| `ColumnName` | `string` | `` | The editor's name field. |
| `Prompt` | `string` | `` | The editor's prompt field. |
| `SaveHint` | `string` | `` | The editor's hint under the fields ("⌘ + Enter" on macOS). |
| `SaveAndRun` | `string` | `` | The editor's save button. |
| `Cancel` | `string` | `` | The editor's cancel button. |
| `NotRun` | `string` | `` | A cell that has not run, for screen readers (the cell shows a dash). |
| `RerunColumn` | `string` | `` | Text data supplied by the consuming application. |
| `NotRunYet` | `string` | `` | Text data supplied by the consuming application. |
| `Retry` | `string` | `` | Text data supplied by the consuming application. |
| `SaveAllHint` | `string` | `` | Text data supplied by the consuming application. |
| `DoneCount` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Queued` | `string` | `` | A cell waiting for a worker. |
| `Working` | `Func<EnrichColumnRow, string>` | `` | The running label before the enrich delegate sets one: "Researching Linear". |
| `Failed` | `string` | `` | A failed cell's label. |
| `UnknownError` | `string` | `` | The reason of a failure that came without a message. |
| `RunRow` | `Func<string, string>` | `` | The name of a row's run control: "Run Linear". |
| `RetryRow` | `Func<string, string>` | `` | The name of a failed row's retry control: "Retry Stripe". |
| `OpenSource` | `Func<string, string>` | `` | The name of a source link: "linear.app/pricing, opens in a new tab". |
| `Progress` | `Func<int, int, string>` | `` | The footer's progress: "4 of 5 enriched". |
| `FailedCount` | `Func<int, string>` | `` | The footer's failure count: "1 failed". |
| `AnnounceRun` | `Func<int, string>` | `` | Announced when a run starts: "Enriching 5 rows." |
| `AnnounceStopped` | `Func<int, int, string>` | `` | Announced when the person stops a run: "Stopped. 3 of 5 rows enriched." |
| `AnnounceFinished` | `Func<int, int, int, string>` | `` | Announced when a run finishes: "Done. 4 of 5 rows enriched, 1 failed." |
| `AnnounceSimulated` | `string` | `` | Added to the run announcement when the values come from the built-in simulation. |

### `EnrichColumnModel` (class)

The model shown in the footer of an EnrichColumn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The model's display name. |
| `Detail` | `string?` | `` | A quiet detail after the name, such as the tools it uses ("web search"); folds away below 560 px. |
| `Mark` | `SvgDocument?` | `` | A 24×24 stroked SVG glyph before the name; null draws Sparkles. |
| `MarkColor` | `Color?` | `` | The mark's color; null uses the Accent token. |

### `EnrichColumnResult` (record)

Resolved enrichment result (or failure) for a row. Backward-compatible with `(Value, Source, Error, Activity)` and supports rich EnrichColumnSource.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | The value, once done. |
| `Source` | `string?` | `` | Where the value came from, once done. |
| `Error` | `string?` | `` | Why it failed, once failed. |
| `Activity` | `string?` | `` | What the cell is doing while it runs ("Searching for the company"). |
| `SourceInfo` | `EnrichColumnSource?` | `` | Optional structured source (label + href); takes precedence over Source when set. |

### `EnrichColumnRow` (record)

One input row in an EnrichColumn table: the record the prompt runs on (a company, a lead, a ticket). Backward-compatible with `(Id, Primary, Secondary)` while supporting official `TKCode.Arc.EnrichColumnRow` logo and domain semantics.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Primary` | `string` | `` | Text data supplied by the consuming application. |
| `Secondary` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | The model's display name. |
| `Domain` | `string?` | `` | Text data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `` | Optional 24×24 stroked SVG glyph drawn at 16 px before the name; null draws a letter monogram in a tinted square. |
| `LogoColor` | `Color?` | `` | Optional logo tint color; null uses the foreground color. |

### `EnrichColumnSimulation` (class)

A table an EnrichColumn plays on its own while no custom Rows and enrich delegate are provided. Matches official `TKCode.Arc.EnrichColumnSimulation` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `` | The table's name in the top bar (the column's own Title wins when set). |
| `Column` | `EnrichColumnDefinition?` | `` | The AI column's name and prompt (the column's own Column wins when set). |
| `Model` | `EnrichColumnModel?` | `` | The model named in the footer (the column's own Model wins when set). |
| `Rows` | `IList<EnrichColumnRow>?` | `` | The rows, in order. |
| `Answers` | `IList<EnrichColumnSimulationAnswer>?` | `` | What each row settles into, matched by RowId. |

### `EnrichColumnSimulationAnswer` (class)

What one row of an EnrichColumnSimulation settles into, and how it gets there.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `RowId` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Source` | `EnrichColumnSource?` | `` | Structured data supplied by the consuming application. |
| `Steps` | `IList<EnrichColumnSimulationStep>` | `` | Collection data supplied by the consuming application. |
| `Error` | `string?` | `` | Text data supplied by the consuming application. |

### `EnrichColumnSource` (record)

Where a value came from: a short label and the address it opens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

1:1 fidelity rebuild of official `TKCode.Arc.EnrichColumn` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Table card with an AI enrichment column: top bar (title, row count + sample note, Reset, Retry failed, Run/Stop/Re-run), header row (row header + AI column sparkle, name, prompt, edit control), critically damped fold-down column editor, 2 px progress hairline, rows with 16 px logo/monogram + 16 px multi-glyph status icon + crossfading/shimmering cell + source citation link + per-row Run/Retry control, and footer with model attribution + rolling tabular completion counter. Concurrent worker queue (Concurrency workers staggered 140 ms apart) backed by UIClock for deterministic execution, supporting both backward-compatible synchronous Enrich and async EnrichAsync delegates plus built-in Simulation playback. Retained DrawingSurface rendering + imperative `SetStyleOverride`/`SetAttributeOverride` so BuildCount stays strictly constant across 150+ enrichment run frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Retained DrawingSurface rendering + imperative `SetStyleOverride`/`SetAttributeOverride` so BuildCount stays strictly constant across 150+ enrichment run frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- 1:1 fidelity rebuild of official `TKCode.Arc.EnrichColumn` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Table card with an AI enrichment column: top bar (title, row count + sample note, Reset, Retry failed, Run/Stop/Re-run), header row (row header + AI column sparkle, name, prompt, edit control), critically damped fold-down column editor, 2 px progress hairline, rows with 16 px logo/monogram + 16 px multi-glyph status icon + crossfading/shimmering cell + source citation link + per-row Run/Retry control, and footer with model attribution + rolling tabular completion counter.
- Retained DrawingSurface rendering + imperative `SetStyleOverride`/`SetAttributeOverride` so BuildCount stays strictly constant across 150+ enrichment run frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### AI spreadsheet column enrichment

Run the column to research five accounts. Retry a missing source or edit the prompt and run all rows again.

````csharp
new EnrichColumn
{
    Simulation = EnrichColumnSimulation.CreateAccounts(),
    AutoRun = false,
};
````

### Series B compliance table (7 rows · 3 concurrent workers)

Multi-step simulated web research across 7 enterprise accounts, demonstrating staggered 3-worker execution, mid-run Stop & state restoration, and single-row Retry on timeout.

````csharp
new EnrichColumn
{
    Simulation = EnrichColumnSimulation.CreateEnterpriseLeads(),
    Concurrency = 3,
    AutoRun = false,
};
````

### Narrow density & Reduced motion

Below 440 px gutters tighten to 16 px, domains & source labels fold away, values wrap to 2 lines in 60 px rows, and failure reasons tuck behind Failed. Under Reduced motion, spinners turn at half speed and check draw-in settles immediately.

````csharp
new EnrichColumn
{
    Simulation = EnrichColumnSimulation.CreateDefault(),
    AutoRun = false,
    DensityOverride = EnrichColumnDensity.Narrow,
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/EnrichColumn.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
