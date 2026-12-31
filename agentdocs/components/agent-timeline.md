# Agent timeline

> Chronological trace of agent steps, latency and tokens.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AgentTimeline`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/agent-timeline
- Canonical markdown: https://awaui.com/arc/components/agent-timeline.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need chronological trace of agent steps, latency and tokens.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new AgentTimeline
{
    Run = AgentTimelineRun.CreateCheckoutRun(),
    FitPlot = true,
    Speeds = [1, 2],
    AutoPlay = true,
    Labels = new AgentTimelineLabels
    {
        Speedup = factor => FormattableString.Invariant($"{factor:0.0}× faster"),
    },
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Replays from zero on mount under Full motion. Reduced/Off motion opens finished. |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional width override in px to preview wide vs narrow (< 520 px) layout. |
| `FitPlot` | `bool` | `false` | `set` | `configuration` | Use the compact time axis, narrower labels and touch-friendly tick spacing on small cards. |
| `IsLive` | `bool` | `false` | `set` | `configuration` | Follows an in-progress run with growing open spans, stepped live axis, and hidden controls. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes the animation loop when true (stops timers completely). |
| `IsPlaying` | `bool` | `false` | `set` | `configuration` | True while actively replaying; set to play or pause imperatively. |
| `Labels` | `AgentTimelineLabels` | `Default` | `set` | `configuration` | Localization strings and formatters for status words, summary, card notes, and accessibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional Full/Reduced/Off motion override. |
| `PinnedSpan` | `AgentTimelineSpan?` | `null` | `set` | `configuration` | Pinned span whose handoff path stays highlighted while off-path spans dim to 28%. |
| `Run` | `AgentTimelineRun?` | `CreateIncidentRun()` | `set` | `configuration` | Orchestrated run (agents, spans, handoffs, duration, StartedAt). Set null explicitly for empty state. |
| `Speed` | `double` | `1.0` | `set` | `configuration` | Playback speed multiplier (clamped to (0, 16]). |
| `Title` | `string?` | `null` | `set` | `configuration` | Optional heading; falls back to Run.Title then Labels.DefaultTitle. |
| `Agents` | `IReadOnlyList<AgentTimelineAgent>?` | `null` | `set` | `data` | Overrides Run.Agents (each agent renders a 44 px row with dot, name, model mark & name). |
| `Handoffs` | `IReadOnlyList<AgentTimelineHandoff>?` | `null` | `set` | `data` | Overrides Run.Handoffs (supports both TKCode.Arc agent-ID and legacy span-ID handoffs). |
| `Spans` | `IReadOnlyList<AgentTimelineSpan>?` | `null` | `set` | `data` | Overrides Run.Spans (Thinking, Tool, Waiting; open spans have End = double.NaN). |
| `Speeds` | `IReadOnlyList<double>?` | `[1, 2, 4]` | `set` | `data` | Speed presets shown in the footer segmented control (hides when <= 1 option). |
| `Clock` | `Func<DateTimeOffset>?` | `null` | `set` | `callback` | Optional custom UTC wall clock (used in live mode &amp; deterministic tests). |
| `OnCompleted` | `Action?` | `null` | `set` | `callback` | Callback raised when playback finishes or live mode stops. |
| `OnPlaybackChanged` | `Action<AgentTimelinePlaybackEvent>?` | `null` | `set` | `callback` | Callback raised on Play, Pause, Restart, Seek, or Speed change. |
| `OnReady` | `Action<AgentTimeline>?` | `null` | `set` | `callback` | Invoked once on mount with this component instance (for imperative control &amp; tests). |
| `OnSpanSelected` | `Action<AgentTimelineSpan>?` | `null` | `set` | `callback` | Callback raised when a span is pinned or unpinned. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes for the root card. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualTitle` | `string` | `not extracted` | `get` | `read-only` | Read-only actual title state exposed by the component. |
| `CurrentTime` | `double` | `not extracted` | `get` | `read-only` | Read-only current time state exposed by the component. |
| `Duration` | `double` | `not extracted` | `get` | `read-only` | Read-only duration state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `Phase` | `AgentTimelinePhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `Summary` | `AgentTimelineSummary` | `not extracted` | `get` | `read-only` | Read-only summary state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AgentTimelineAgent` (record)

One orchestrated agent row inside AgentTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Model` | `string` | `` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Role` | `string?` | `` | What the agent is for, in a few words; read by screen readers with the row's spans. Optional. |
| `Price` | `double?` | `` | A blended price in US dollars per million tokens, used for cost calculation; null leaves its tokens out of cost. |
| `ModelMark` | `SvgDocument?` | `` | Optional 24x24 stroked SVG mark shown next to Model; defaults to Sparkles. |
| `ModelMarkColor` | `Color?` | `` | Optional tint color for ModelMark; defaults to theme secondary ink. |

### `AgentTimelineHandoff` (record)

Directed handoff connector between two agents (or two spans, for backward compatibility) at a moment of the run. Drawn as a thin elbow connector with a 7 px corner and a port dot where it meets the upper row.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FromSpanId` | `string` | `` | Text data supplied by the consuming application. |
| `ToSpanId` | `string` | `` | Text data supplied by the consuming application. |
| `At` | `double` | `` | Numeric value supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `From` | `string` | `` | Text data supplied by the consuming application. |
| `To` | `string` | `` | Text data supplied by the consuming application. |

### `AgentTimelineLabels` (class)

Every word an AgentTimeline shows or speaks, with English defaults (1:1 port of official `TKCode.Arc.AgentTimelineLabels`). Replace the whole object to localize the timeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DefaultTitle` | `string` | `` | The heading when neither Title nor the run's title is set. |
| `Running` | `string` | `` | The status word while the replay plays (it shimmers). |
| `Paused` | `string` | `` | The status word while the replay is paused part way. |
| `Ready` | `string` | `` | The status word at the start of the run. |
| `Live` | `string` | `` | The status word while a live run is followed. |
| `Thinking` | `string` | `` | The thinking kind (legend, span card, accessible names). |
| `ToolCall` | `string` | `` | The tool call kind (legend, accessible names). |
| `Waiting` | `string` | `` | The waiting kind (legend, span card, accessible names). |
| `Handoff` | `string` | `` | The handoff entry of the legend. |
| `Failed` | `string` | `` | The failed entry of the legend, and the word in a failed span's accessible name. |
| `TokensUnit` | `string` | `` | The unit after the token counter in the status line. |
| `FinishedPrefix` | `string` | `` | Read before the summary by screen readers ("Finished: 5 agents, ..."). |
| `Play` | `string` | `` | The play button while paused. |
| `Pause` | `string` | `` | The play button while playing. |
| `Replay` | `string` | `` | The play button once the run has finished. |
| `Restart` | `string` | `` | The restart button. |
| `PlaybackSpeed` | `string` | `` | The speed control's accessible name. |
| `Legend` | `string` | `` | The legend's accessible name. |
| `RunTime` | `string` | `` | The time scrubber's accessible name. |
| `Spans` | `string` | `` | The spans' accessible name as a group. |
| `Time` | `Func<double, string>` | `` | A time: 26.4 -> "26.4s" (one decimal; "1m 05.3s" from a minute). |
| `SpeedOption` | `Func<double, string>` | `` | A playback speed option: 2 -> "2x". |
| `Cost` | `Func<double, string>` | `` | A cost in US dollars: 0.151 -> "$0.15". |
| `Tokens` | `Func<long, string>` | `` | A token count in the card: 2050 -> "2,050 tokens". |
| `Agents` | `Func<int, string>` | `` | The agent count of the summary: 5 -> "5 agents". |
| `Speedup` | `Func<double, string>` | `` | The speedup of the summary (busy time over wall time; waiting does not count as work): 1.515 -> "1.5x parallel speedup"; under 1.05 -> "no parallel speedup". |
| `AgentsWorking` | `Func<int, string>` | `` | Added to the counting status line's accessible name while agents work: 3 -> ", 3 agents busy". |
| `ScrubberValue` | `Func<double, double, string>` | `` | The scrubber's value text: (12.4, 26.8) -> "12.4s of 26.8s". |
| `PlayingAt` | `Func<double, string>` | `` | Announced when the replay starts or resumes or the speed changes while it plays: 2 -> "Playing at 2x". |
| `PausedAt` | `Func<double, string>` | `` | Announced when the replay pauses or the scrubber moves: 11.1 -> "Paused at 11.1s". |
| `RunComplete` | `Func<AgentTimelineSummary, string>` | `` | Announced when the replay reaches the end or a live run ends. |
| `HandoffFrom` | `Func<string, string, string>` | `` | The card note of a span that received work: (agent, label) -> "From Coordinator: Write up the incident". |
| `HandoffTo` | `Func<string, string, string>` | `` | The card note of a span that handed work on: (agent, label) -> "To Coordinator: Note drafted". |
| `HandoffsDuring` | `Func<int, string>` | `` | The card note of a span with several handoffs: 5 -> "5 handoffs in this span". |
| `FailedNote` | `Func<string, string>` | `` | The card note of a failed span: its detail -> "Failed: Scan ran past the time limit". |
| `RetryNote` | `string` | `` | The card note of a retry without a detail. |
| `SpanName` | `Func<AgentTimelineAgent, AgentTimelineSpan, string>?` | `` | A span's accessible name; null uses DescribeSpan: "Log reader, Tool call, Mail logs, failed: Bounce scan took too long, 3.1s to 5.2s, 430 tokens". |

### `AgentTimelinePhase` (enum)

Playback phase of AgentTimeline, shown as the word in its status line.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `` | `0` | Paused at the start of the run. |
| `Running` | `` | `1` | The replay is playing. |
| `Paused` | `` | `2` | Paused part way through the run. |
| `Finished` | `` | `3` | At the end of the run: the status line shows the summary. |
| `Live` | `` | `4` | Following a run in progress (IsLive). |

### `AgentTimelinePlaybackAction` (enum)

A playback action a user took on an AgentTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Play` | `` | `0` | Play (or resume, or replay from the end). |
| `Pause` | `` | `1` | Pause. |
| `Restart` | `` | `2` | Start over from zero and play. |
| `Seek` | `` | `3` | Move to a time on the axis (dragging, clicking or a scrubber key); the replay pauses. |
| `Speed` | `` | `4` | A new playback speed. |

### `AgentTimelinePlaybackEvent` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Action` | `AgentTimelinePlaybackAction` | `` | Structured data supplied by the consuming application. |
| `Time` | `double` | `` | Numeric value supplied by the consuming application. |
| `Speed` | `double` | `` | Numeric value supplied by the consuming application. |

### `AgentTimelineRun` (class)

One orchestrated run for an AgentTimeline: its agents (rows, orchestrator first), their spans, and handoffs between them. Call mutation helpers or NotifyChanged to push live updates to any attached AgentTimeline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `` | The heading; Title wins when explicitly set. |
| `Agents` | `List<AgentTimelineAgent>` | `` | The agents, one row each, in order; the first one is the orchestrator. |
| `Spans` | `List<AgentTimelineSpan>` | `` | What each agent did and when. Order does not matter. |
| `Handoffs` | `List<AgentTimelineHandoff>` | `` | Work handed between agents. |
| `Duration` | `double?` | `` | The length of the run in seconds; null uses the last span end or handoff. |
| `StartedAt` | `DateTimeOffset?` | `` | When the run started (wall clock); a live timeline counts time from it. Null counts from when live mode starts. |

### `AgentTimelineSpan` (record)

One timed activity span on an agent row inside AgentTimeline: thinking, a tool call, or waiting, from Start to End in seconds from the start of the run. Set End to NaN (or use Open) for an open span that grows to current time in a live run.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `AgentId` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Kind` | `AgentTimelineSpanKind` | `` | Structured data supplied by the consuming application. |
| `Start` | `double` | `` | Numeric value supplied by the consuming application. |
| `End` | `double` | `` | Numeric value supplied by the consuming application. |
| `Tokens` | `int` | `` | Numeric value supplied by the consuming application. |
| `Status` | `AgentTimelineSpanStatus` | `` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Tool` | `string?` | `` | The tool's name for a tool call (e.g. "Web search"); shown with ToolMark in the inspector card. |
| `ToolMark` | `SvgDocument?` | `` | The tool's 24x24 stroked SVG mark. Null uses Wrench. |
| `Cost` | `double?` | `` | Explicit cost in US dollars for this span; null computes cost from Tokens and the agent's Price. |
| `IsRetry` | `bool` | `` | True for the call that retried a failed one: shows a retry icon once it ends. |
| `IsOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AgentTimelineSpanKind` (enum)

Kind of work represented by an AgentTimelineSpan.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Thinking` | `` | `0` | The model is reasoning or writing: a tint of the agent's color. |
| `Tool` | `` | `1` | The tool's name for a tool call (e.g. "Web search"); shown with ToolMark in the inspector card. |
| `Waiting` | `` | `2` | Blocked on other agents: hatched, and left out of the parallel speedup. |

### `AgentTimelineSpanStatus` (enum)

Completion outcome of an AgentTimelineSpan.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ok` | `` | `0` | It ended normally. |
| `Failed` | `` | `1` | It failed (a tool call that errored or timed out): a cross and a Failed note once it ends. |

### `AgentTimelineSummary` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `AgentCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Duration` | `double` | `` | Numeric value supplied by the consuming application. |
| `Speedup` | `double` | `` | Numeric value supplied by the consuming application. |
| `Tokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `Cost` | `double` | `` | Numeric value supplied by the consuming application. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Multi-agent orchestrated execution timeline (1:1 port of official `TKCode.Arc.AgentTimeline`) built on retained DrawingSurface layers driven by a single UIClock loop with zero per-frame DOM rebuilds: Synchronized Gantt plot (AgentTimelinePlotEngine) with per-agent rows (color dot, name, model mark &amp; name), Thinking/Tool/Waiting/Failed/Retry span bars, active square leading edge &amp; 1.5 s shine sweep, 7 px rounded elbow cross-agent handoff connectors with directional arrowheads &amp; 360 ms reveal sweep, and 160 ms popping port dots. Sweeping playhead with interactive drag-to-scrub axis knob, Play/Pause/Replay, Restart, configurable playback speed (`1x`/`2x`/`4x`), and keyboard navigation across both spans and scrubber. Crossfading AgentTimelineStatusEngine telemetry line (shimmering Running/Live word, width-reserved tabular time, tokens, and cost settling into parallel speedup summary). Retained floating 280 px span inspector card (AgentTimelineCardEngine) with spring glide, handoff/failure/retry notes, and click/Enter pin-to-highlight handoff path dimming. Live streaming mode (IsLive + AgentTimelineLiveDriver) with calm live axis growth steps, Light/Dark OKLCH palette, responsive narrow layout (&lt;520 px), and Full/Reduced/Off compliance.

Synchronized multi-agent Gantt execution timeline with elbow handoffs, sweeping playhead, interactive scrubber, floating span inspector card, live streaming mode, and 0 per-frame DOM rebuilds.

## Accessibility and interaction

- Sweeping playhead with interactive drag-to-scrub axis knob, Play/Pause/Replay, Restart, configurable playback speed (`1x`/`2x`/`4x`), and keyboard navigation across both spans and scrubber.

## Motion

- Retained floating 280 px span inspector card (AgentTimelineCardEngine) with spring glide, handoff/failure/retry notes, and click/Enter pin-to-highlight handoff path dimming.

## Responsive and platform behavior

- Live streaming mode (IsLive + AgentTimelineLiveDriver) with calm live axis growth steps, Light/Dark OKLCH palette, responsive narrow layout (&lt;520 px), and Full/Reduced/Off compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Multi-agent incident investigation

Investigate a checkout regression with five agents. Hover a span to inspect it, click to pin a handoff path, or drag the time axis to scrub.

````csharp
new AgentTimeline
{
    Run = AgentTimelineRun.CreateCheckoutRun(),
    FitPlot = true,
    Speeds = [1, 2],
    AutoPlay = true,
    Labels = new AgentTimelineLabels
    {
        Speedup = factor => FormattableString.Invariant($"{factor:0.0}× faster"),
    },
};
````

### Live streaming mode with AgentTimelineLiveDriver

Follows an active orchestration in real time: open spans grow smoothly to the live clock, the axis expands in calm stepped increments (5s -> 8s -> 12s -> ...), playback controls hide while live, and the timeline settles into its parallel speedup summary once complete.

````csharp
new AgentTimeline
{
    AutoPlay = false,
    OnReady = timeline =>
    {
        var driver = new AgentTimelineLiveDriver(AgentTimelineRun.CreateRefundRun());
        driver.Start(timeline);
    },
};
````

### Pinned handoff path & failure inspection

Clicking a span pins it and smoothly dims every span off its handoff path to 28% (connectors to 16%), keeping the floating inspector card visible with failure notes, tool marks, duration, and token totals.

````csharp
Node BuildExample()
{
    var run = AgentTimelineRun.CreateIncidentRun();
    var failed = run.Spans.First(s => s.Status == AgentTimelineSpanStatus.Failed);
    return new AgentTimeline
    {
        Run = run,
        AutoPlay = false,
        PinnedSpan = failed,
    };
}
````

### Narrow responsive container (< 520 px)

Below 520 px the label column collapses from 176 px to 132 px (hiding model lines while keeping them in the inspector card) and the plot preserves its 300 px minimum width with horizontal scrolling.

````csharp
new AgentTimeline
{
    Run = AgentTimelineRun.CreateRefundRun(),
    AutoPlay = false,
    Class = "max-w-[440px]",
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](https://awaui.com/arc/components/reasoning-block.md): Collapsible chain-of-thought reasoning disclosure block.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentTimeline.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
