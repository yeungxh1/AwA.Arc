---
title: "Agent timeline"
summary: "A synchronized multi-agent Gantt execution timeline showing each agent's thinking, tool calls, waiting intervals, elbow handoffs, live streaming mode, floating span inspector card, and parallel speedup summary."
---

<Demo name="Multi-agent incident investigation" />

## When to use

`AgentTimeline` renders an orchestrated multi-agent run on one synchronized time axis. The orchestrator sits on the top row with each subagent listed underneath alongside its color dot, name, and model mark. Spans distinguish thinking (tinted fill), tool calls (solid fill), and waiting (hatched fill), while thin elbow connectors trace work dispatched down to subagents and results returning up. A sweeping playhead, interactive scrubber, and floating span inspector card let users replay, pin handoff paths, or follow an in-progress run live.

- **Run history and trace inspection**: Visualize where time went across a multi-agent execution, which subagents ran in parallel, and which spans only waited.
- **Failure & retry debugging**: Spot failed tool calls (`Status = Failed`) and their subsequent retries (`IsRetry = true`), then click or press `Enter` on any span to pin and highlight its full handoff path.
- **Live orchestration monitoring**: Set `IsLive = true` with `AgentTimelineLiveDriver` or live backend events so open spans grow in real time as the axis steps smoothly outward.
- **Product demos and release notes**: Replay realistic multi-agent traces at `1x`, `2x`, or `4x` speed with live token and cost counters.

## When not to use

- **Single-agent step transcript and payloads**: Use [Tool call](/arc/tool-call) rows inside [Chat thread](/arc/chat-thread) or [Agent plan](/arc/agent-plan) when users need full step arguments and prose output rather than timing.
- **Compact live status indicator**: Use [Agent status](/arc/agent-status) for a single-agent 40 px header pill.
- **General distributed tracing**: Service-to-service RPC traces belong in a generic tracing view; `AgentTimeline` models agent-specific concepts (`Thinking`, `Tool`, `Waiting`, `Handoffs`, tokens, and model cost).
- **Conceptual agent loop diagrams**: Use [Agent loop](/arc/agent-loop) when illustrating how an agent cycle works conceptually rather than inspecting an actual run.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<AgentTimeline>` with optional playback speed and auto-play settings:

```xml
@using AwA.Arc.Special.Ai

<AgentTimeline
    Title="Incident investigation"
    AutoPlay="true"
    Speed="1.0"
    MotionLevelOverride="ArcMotionLevel.Full" />
```

In C#, pass an `AgentTimelineRun` (ordered `Agents`, `Spans`, and `Handoffs`) and listen to `OnSpanSelected`, `OnPlaybackChanged`, and `OnCompleted`:

```csharp
var timeline = new AgentTimeline
{
    Run = new AgentTimelineRun
    {
        Title = "Monthly refund summary",
        Agents =
        [
            new AgentTimelineAgent("planner", "Planner", "Claude Sonnet", Price: 8.0),
            new AgentTimelineAgent("clerk", "Data clerk", "Qwen Flash", Price: 0.2),
        ],
        Spans =
        [
            new AgentTimelineSpan("s1", "planner", "Outlined the summary", AgentTimelineSpanKind.Thinking, 0, 1.2, 1100),
            new AgentTimelineSpan("s2", "planner", "Waiting on the data clerk", AgentTimelineSpanKind.Waiting, 1.2, 5.8, 0),
            new AgentTimelineSpan("s3", "clerk", "Exported last month's refunds", AgentTimelineSpanKind.Tool, 1.5, 3.9, 2200, Tool: "Ledger", ToolMark: ArcIcons.Database),
        ],
        Handoffs =
        [
            new AgentTimelineHandoff("s1", "s3", 1.2, "Which refund reasons grew?"),
        ],
    },
    OnSpanSelected = span => InspectSpan(span),
    OnPlaybackChanged = ev => LogPlayback(ev.Action, ev.Time, ev.Speed),
};
```

Leave `Run`, `Agents`, and `Spans` unset to display the built-in incident investigation run (`CreateIncidentRun()`); set `Run = null` explicitly for an empty state (`IsEmpty == true`).

### Anatomy

1. **Header**: `Title` (falling back to `Run.Title` or `"Agent run"`) and a live status line counting state (`Running`, `Paused`, `Ready`, `Live`), elapsed seconds, accrued tokens, and cost—crossfading to a check and parallel speedup summary once finished.
2. **Agent label column**: 44 px rows with the orchestrator first, showing a color dot, agent name, and model mark/name (176 px wide, narrowing to 132 px below 520 px).
3. **Plot & spans**: Shared time axis with grid ticks, rounded completed spans, square-leading active spans with a sweeping shine, and elbow handoff connectors.
4. **Playhead & scrubber**: Thin vertical playhead and draggable time scrubber knob along the bottom axis.
5. **Footer**: Play/Pause/Replay, Restart, segmented speed presets (`Speeds`, default `[1, 2, 4]`), and a responsive legend (`Thinking`, `Tool call`, `Waiting`, `Handoff`, `Failed`).
6. **Floating inspector card**: 280 px retained `AgentTimelineCardEngine` card displaying agent, model, tool mark, duration, token count, and handoff, failure, or retry notes on hover, focus, or pin.

### Live streaming mode with AgentTimelineLiveDriver

<Demo name="Live streaming mode with AgentTimelineLiveDriver" />

Set `IsLive = true` to follow an in-progress run against `Run.StartedAt` (or a custom `Clock`). Open spans (`End = double.NaN` or `IsOpen = true`) grow continuously to the current wall clock, playback controls hide while live, and the time axis expands in calm stepped increments (`5 s -> 8 s -> 12 s -> ...`) whenever elapsed time passes 90% of the axis. Use `AgentTimelineLiveDriver` to stream a recorded `AgentTimelineRun` into a live timeline incrementally for demos and tests; setting `IsLive = false` settles onto the summary and invokes `OnCompleted`.

### Pinned handoff path & failure inspection

<Demo name="Pinned handoff path & failure inspection" />

Click any span—or press `Enter` / `Space` while focused on it—to pin it (`PinnedSpan`). The inspector card stays open and all spans outside that span's handoff path dim smoothly to 28% opacity (with connectors dimming to 16%), making multi-agent causal chains, failed tool calls, and retry spans immediately scannable. Call `Play()`, `Pause()`, `Restart()`, `Seek(seconds)`, `Pin(span)`, or `Unpin()` imperatively from host code at any time.

### Narrow responsive container (< 520 px)

<Demo name="Narrow responsive container (< 520 px)" />

Below 520 px width (or via `ContainerWidthOverride`), the left agent label column narrows from 176 px to 132 px and hides secondary model lines (keeping model details inside the floating inspector card). The plot enforces a 300 px minimum width and scrolls horizontally while keeping agent labels pinned behind a subtle divider.

### Composition and shell properties

`AgentTimeline` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root card, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Playhead & active span growth**: Playhead position, scrubber knob, and open spans advance smoothly via `UIClock` without per-frame DOM rebuilds or layout passes.
- **Span shine & completion**: Active thinking and tool spans carry a sweeping 28 px shine every 1.5 s; upon completion, corners round, failures transition over 160 ms, and elbow handoff connectors draw in over 360 ms with a 160 ms dot pop.
- **Floating inspector glide**: The 280 px inspector card glides between spans on a critically damped spring, resizes smoothly, and crossfades content (`100 ms` out / `160 ms` in).
- **Motion compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`. Under `Reduced` or `Off`, runs open finished rather than auto-playing on mount.

## Accessibility and keyboard

- **Accessible span navigation**: Each span exposes an accessible button description combining agent name, span kind, tool name, failure/retry status, label, time range, and token count, plus `aria-pressed` when pinned.
- **Slider scrubber**: The time scrubber exposes `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext` (e.g., `"12.4s of 26.8s"`).
- **Polite live announcements**: User-triggered playback changes (`Playing at 1x`, `Paused at 11.1s`, and the finished summary) announce via `aria-live="polite"`, while the decorative inspector card carries `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across the spans group, the time scrubber, `Play`/`Pause`/`Replay`, `Restart`, and speed presets. |
| `ArrowLeft` / `ArrowRight` (on spans) | Moves focus to the previous or next span in the same agent row. |
| `ArrowUp` / `ArrowDown` (on spans) | Moves focus to the temporally closest span in the row above or below. |
| `Home` / `End` (on spans) | Jumps to the first or last span in the current agent row. |
| `Enter` / `Space` (on spans) | Pins or unpins the focused span to inspect its handoff path. |
| `Escape` (on spans) | Unpins the currently pinned span. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` (on scrubber) | Seeks backward or forward by 0.5 s and pauses playback (`Shift` + arrow or `PageUp`/`PageDown` seeks 5 s; `Home`/`End` jumps to start or end). |

## API reference

Public properties and callbacks on `AgentTimeline`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Replays from zero on mount under `Full` motion; `Reduced`/`Off` opens finished. |
| `FitPlot` | `bool` | `false` | Use the checkout example’s responsive axis. On small screens agent names occupy 112 px and the plot can shrink to 180 px. |
| `ContainerWidthOverride` | `double?` | `null` | Optional width override in logical pixels to preview wide vs narrow (`< 520 px`) layouts. |
| `IsLive` | `bool` | `false` | Follows an in-progress run with growing open spans, stepped live axis, and hidden playback controls. |
| `IsPaused` | `bool` | `false` | Freezes the animation loop when `true` and stops timers completely. |
| `IsPlaying` | `bool` | `false` | Indicates active replay; set imperatively to start or pause playback. |
| `Labels` | `AgentTimelineLabels` | `Default` | Localization strings and formatters for status words, summary, card notes, and accessibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance `Full` / `Reduced` / `Off` motion override. |
| `PinnedSpan` | `AgentTimelineSpan?` | `null` | Currently pinned span whose handoff path stays highlighted while off-path spans dim to 28%. |
| `Run` | `AgentTimelineRun?` | `CreateIncidentRun()` | Orchestrated run data (`Agents`, `Spans`, `Handoffs`, `Duration`, `StartedAt`). Set `null` for empty state. |
| `Speed` | `double` | `1.0` | Playback speed multiplier clamped to `(0, 16]`. |
| `Title` | `string?` | `null` | Optional heading overriding `Run.Title` and `Labels.DefaultTitle`. |
| `Agents` | `IReadOnlyList<AgentTimelineAgent>?` | `null` | Overrides `Run.Agents` (each renders a 44 px row with dot, name, model mark, and model name). |
| `Handoffs` | `IReadOnlyList<AgentTimelineHandoff>?` | `null` | Overrides `Run.Handoffs` (supports both agent-ID and span-ID handoffs). |
| `Spans` | `IReadOnlyList<AgentTimelineSpan>?` | `null` | Overrides `Run.Spans` (`Thinking`, `Tool`, `Waiting`; open spans use `End = double.NaN`). |
| `Speeds` | `IReadOnlyList<double>?` | `[1, 2, 4]` | Speed presets shown in the footer segmented control (hidden when <= 1 option). |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional UTC wall clock provider for live mode and deterministic tests. |
| `OnCompleted` | `Action?` | `null` | Raised when playback reaches the end or live mode stops. |
| `OnPlaybackChanged` | `Action<AgentTimelinePlaybackEvent>?` | `null` | Raised on `Play`, `Pause`, `Restart`, `Seek`, or `Speed` changes. |
| `OnReady` | `Action<AgentTimeline>?` | `null` | Raised once on mount with the mounted `AgentTimeline` instance. |
| `OnSpanSelected` | `Action<AgentTimelineSpan>?` | `null` | Raised when a span is pinned or unpinned. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualTitle` | `string` | `computed` | Read-only resolved heading displayed in the card header. |
| `CurrentTime` | `double` | `0` | Read-only current playhead position in seconds. |
| `Duration` | `double` | `computed` | Read-only total axis duration in seconds. |
| `IsEmpty` | `bool` | `false` | Read-only flag indicating an empty timeline with no rows or spans. |
| `Phase` | `AgentTimelinePhase` | `Ready` | Read-only current playback or live phase. |
| `Summary` | `AgentTimelineSummary` | `computed` | Read-only aggregate metrics (`AgentCount`, `Duration`, `Speedup`, `Tokens`, `Cost`). |

## Supporting types

### `AgentTimelineAgent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique agent identifier referenced by spans and handoffs. |
| `Name` | `string` | `—` | Agent display name shown in the left label column. |
| `Model` | `string` | `—` | Model name displayed beneath the agent name and in the inspector card. |
| `Color` | `Color?` | `null` | Optional row accent color; defaults to neutral for orchestrator and series colors for subagents. |
| `Role` | `string?` | `null` | Optional short role description read by screen readers with the row's spans. |
| `Price` | `double?` | `null` | Optional blended price in USD per million tokens used to calculate cost. |
| `ModelMark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG mark shown next to `Model` (defaults to `ArcIcons.Sparkles`). |
| `ModelMarkColor` | `Color?` | `null` | Optional tint color for `ModelMark`; defaults to theme secondary ink. |

### `AgentTimelineHandoff` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `FromSpanId` | `string` | `—` | Source span identifier for span-anchored handoffs. |
| `ToSpanId` | `string` | `—` | Target span identifier for span-anchored handoffs. |
| `At` | `double` | `—` | Timestamp in seconds where the elbow connector transitions between rows. |
| `Label` | `string?` | `null` | Short handoff prompt or summary shown in the inspector card. |
| `From` | `string` | `""` | Source agent identifier for agent-anchored handoffs. |
| `To` | `string` | `""` | Target agent identifier for agent-anchored handoffs. |

### `AgentTimelineLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultTitle` | `string` | `"Agent run"` | Fallback header title when neither `Title` nor `Run.Title` is set. |
| `Running` | `string` | `"Running"` | Shimmering status word while replaying. |
| `Paused` | `string` | `"Paused"` | Status word while playback is paused mid-run. |
| `Ready` | `string` | `"Ready"` | Status word at the start of the run. |
| `Live` | `string` | `"Live"` | Status word while `IsLive` follows an active run. |
| `Thinking` | `string` | `"Thinking"` | Legend, inspector card, and accessible label for thinking spans. |
| `ToolCall` | `string` | `"Tool call"` | Legend and accessible label for tool spans. |
| `Waiting` | `string` | `"Waiting"` | Legend, inspector card, and accessible label for waiting spans. |
| `Handoff` | `string` | `"Handoff"` | Legend entry label for elbow handoff connectors. |
| `Failed` | `string` | `"Failed"` | Legend entry and accessible label for failed spans. |
| `TokensUnit` | `string` | `"tokens"` | Unit appended to the token counter in the header status line. |
| `FinishedPrefix` | `string` | `"Finished"` | Spoken prefix before the completion summary for screen readers. |
| `Play` | `string` | `"Play"` | Accessible label for the play button while paused. |
| `Pause` | `string` | `"Pause"` | Accessible label for the pause button while playing. |
| `Replay` | `string` | `"Replay"` | Accessible label for the play button once finished. |
| `Restart` | `string` | `"Restart"` | Accessible label for the restart button. |
| `PlaybackSpeed` | `string` | `"Playback speed"` | Accessible label for the speed segmented control. |
| `Legend` | `string` | `"Legend"` | Accessible label for the footer legend. |
| `RunTime` | `string` | `"Run time"` | Accessible name for the axis time scrubber. |
| `Spans` | `string` | `"Timeline spans"` | Accessible group name for the spans collection. |

### `AgentTimelinePhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Paused at `0.0s` before playback starts. |
| `Running` | `1` | Replay clock is actively advancing. |
| `Paused` | `2` | Replay is paused mid-run. |
| `Finished` | `3` | Playhead reached the end of the run and header displays `Summary`. |
| `Live` | `4` | Following an active run in real time (`IsLive == true`). |

### `AgentTimelinePlaybackAction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Play` | `0` | Started, resumed, or replayed playback from the end. |
| `Pause` | `1` | Paused playback. |
| `Restart` | `2` | Reset playhead to zero and started playing. |
| `Seek` | `3` | Moved playhead via pointer drag, click, or scrubber keys (pauses replay). |
| `Speed` | `4` | Changed playback speed preset. |

### `AgentTimelinePlaybackEvent` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `AgentTimelinePlaybackAction` | `—` | Playback action performed by the user or host. |
| `Time` | `double` | `—` | Playhead time in seconds when the event occurred. |
| `Speed` | `double` | `—` | Active playback speed multiplier. |

### `AgentTimelineRun` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Run title displayed in the header unless overridden by `AgentTimeline.Title`. |
| `Agents` | `List<AgentTimelineAgent>` | `—` | Ordered agent rows (orchestrator first). |
| `Spans` | `List<AgentTimelineSpan>` | `—` | Execution spans across all agents in any order. |
| `Handoffs` | `List<AgentTimelineHandoff>` | `—` | Handoff connectors linking spans or agents. |
| `Duration` | `double?` | `null` | Explicit run length in seconds; `null` infers from the latest span end or handoff. |
| `StartedAt` | `DateTimeOffset?` | `null` | Wall-clock start time used as time zero in `IsLive` mode. |

### `AgentTimelineSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique span identifier referenced by handoffs and pinning. |
| `AgentId` | `string` | `—` | Identifier of the `AgentTimelineAgent` owning this row. |
| `Label` | `string` | `—` | Past-tense description of what the agent did during this span. |
| `Kind` | `AgentTimelineSpanKind` | `—` | Visual and semantic span category (`Thinking`, `Tool`, or `Waiting`). |
| `Start` | `double` | `—` | Start time in seconds relative to run start. |
| `End` | `double` | `—` | End time in seconds (use `double.NaN` for an open live span). |
| `Tokens` | `int` | `—` | Total tokens attributed evenly across the span duration. |
| `Status` | `AgentTimelineSpanStatus` | `Ok` | Completion outcome (`Ok` or `Failed`). |
| `Detail` | `string?` | `null` | Optional failure or retry note shown in the inspector card. |
| `Tool` | `string?` | `null` | Tool name displayed with `ToolMark` in the inspector card for `Tool` spans. |
| `ToolMark` | `SvgDocument?` | `null` | Optional 24×24 stroked SVG icon for the tool (defaults to `Wrench`). |
| `Cost` | `double?` | `null` | Explicit USD cost for this span; `null` computes from `Tokens` and agent `Price`. |
| `IsRetry` | `bool` | `false` | Displays a retry badge in the span and inspector card once ended. |
| `IsOpen` | `bool` | `false` | True when the span is still open and growing in live mode. |

### `AgentTimelineSpanKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Thinking` | `0` | Model reasoning or drafting (tinted agent color fill). |
| `Tool` | `1` | External tool invocation (solid fill with optional `Tool` and `ToolMark`). |
| `Waiting` | `2` | Blocked waiting on another agent (hatched fill excluded from parallel speedup). |

### `AgentTimelineSpanStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ok` | `0` | Span completed normally. |
| `Failed` | `1` | Span errored or timed out; renders a cross glyph and `Failed` note. |

### `AgentTimelineSummary` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AgentCount` | `int` | `—` | Total number of participating agents in the run. |
| `Duration` | `double` | `—` | Total run duration in seconds. |
| `Speedup` | `double` | `—` | Parallel speedup ratio (total active work time divided by wall duration). |
| `Tokens` | `long` | `—` | Total token count across all spans. |
| `Cost` | `double` | `—` | Aggregate estimated cost in USD across all spans. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring card glide, active span shine, connector draw-in, and auto-play. |
| `Reduced` | `1` | Reduced motion: opens finished with instant transitions and brief card fades. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Agent status](/arc/agent-status): Compact live status pill for a single running agent.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent plan](/arc/agent-plan): Step-by-step editable and executable agent plan checklist.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt, and history usage.
- [Agent loop](/arc/agent-loop): Conceptual illustration of how a single agent loops through context and tools.

## Source

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentTimeline.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
