# Tool call

> Expandable structured tool invocation arguments & result card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ToolCall`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/tool-call
- Canonical markdown: https://awaui.com/arc/components/tool-call.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use to present an agent tool invocation, arguments, output, approval state, and retry/expand affordances.

### Do not use this when
- Use chat-thread for conversational messages and code-block for static source output without tool invocation semantics.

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
new ToolCallGroup
{
    Simulation = ToolCallSimulation.CreateRelease(),
    AutoCollapse = true,
    Class = "max-w-full",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `true` | `set` | `configuration` | Initial expanded state when uncontrolled. Defaults to `true` standalone, `false` when IsFlush. |
| `IsExpanded` | `bool?` | `null` | `set` | `configuration` | Controlled expanded state; null (default) manages expand/collapse internally from DefaultExpanded. |
| `IsFlush` | `bool` | `false` | `set` | `configuration` | Drops the 16 px Surface frame for seamless placement inside ToolCallGroup. |
| `Item` | `ToolCallItem?` | `Default showcase` | `set` | `configuration` | Tool invocation payload (Id, ToolName, ToolMark, Title, RunningTitle/ApprovalTitle/ErrorTitle, Status, Arguments, StructuredOutput, Message, Duration). Assign null explicitly for the empty state. |
| `Labels` | `ToolCallLabels` | `Default` | `set` | `configuration` | Full localization table for headings, copy prompts, fold labels, buttons, durations, group headers, and screen-reader announcements. |
| `ManagedActions` | `bool` | `false` | `set` | `configuration` | When true, clicking Allow, Deny, or Retry only invokes callbacks without auto-transitioning internal status. Defaults to false for backward compatibility with standalone self-simulating cards. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `ShowLiveDuration` | `bool` | `false` | `set` | `configuration` | Renders a live tabular elapsed duration timer while Running with 0 DOM rebuilds. |
| `ShowRetry` | `bool` | `true` | `set` | `configuration` | When true (default), renders the Retry button on failed tool calls. |
| `OnApprove` | `Action<ToolCallItem>?` | `null` | `set` | `callback` | Invoked when the approve event occurs; inspect the delegate signature for its event payload. |
| `OnCopied` | `Action<ToolCallItem, string>?` | `null` | `set` | `callback` | Invoked when the copied event occurs; inspect the delegate signature for its event payload. |
| `OnDeny` | `Action<ToolCallItem>?` | `null` | `set` | `callback` | Invoked when the deny event occurs; inspect the delegate signature for its event payload. |
| `OnExpandedChanged` | `Action<bool, bool>?` | `null` | `set` | `callback` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ToolCall>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetry` | `Action<ToolCallItem>?` | `null` | `set` | `callback` | Invoked when the user requests a retry. |
| `OutputTemplate` | `Func<ToolCallItem, Node>?` | `null` | `set` | `callback` | Custom result renderer for the Output well; returns null to fall back to built-in List/Table/JSON/Text views. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `DisplayedItem` | `ToolCallItem` | `not extracted` | `get` | `read-only` | Read-only displayed item state exposed by the component. |
| `EffectiveExpanded` | `bool` | `not extracted` | `get` | `read-only` | Whether the Input/Output panel is currently expanded. |
| `EffectiveStatus` | `ToolCallStatus` | `not extracted` | `get` | `read-only` | Read-only effective status state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `MetaText` | `string?` | `not extracted` | `get` | `read-only` | Read-only meta text state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `ToolCallGroup`

Full type: `AwA.Arc.Special.Ai.ToolCallGroup`

Grouped agent tool calls for one assistant turn (1:1 fidelity port of official `TKCode.Arc.ToolCallGroup`): Quiet 1 px Border Surface card (radius 16) that takes zero space when empty and grows in on the first call. 48 px header with overlapping ToolCallMarkStackEngine tool discs (up to 4, 20 px, 4 px overlap, 0.42 s spring join), shimmering/swapping status label (`"Waiting for approval"` / `"Using N tools"` / `"Used N tools"`), crossfading tabular meta (`"K failed"` or summed successful duration), and spring-rotating chevron. Spring-height collapsible list of flush ToolCall rows with 20 ms staggered 6 px entrance settling, automatic expansion on Error/Approval, and 450 ms AutoCollapse after all calls settle (skipped once the user toggles the group or any row). Built-in ToolCallSimulation lifecycle binding and action bubbling for Allow / Deny / Retry with 0 per-frame DOM rebuilds and 0 idle timers.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoCollapse` | `bool` | `true` | `set` | `configuration` | Folds the group AutoCollapseDelay after all calls settle (unless user toggled group/row). |
| `AutoCollapseDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Delay before auto-collapsing once settled (default 450 ms). |
| `HeaderMark` | `SvgDocument?` | `null` | `set` | `configuration` | Optional single icon used when HeaderMarkMode is Single (defaults to Wrench). |
| `HeaderMarkMode` | `ToolCallGroupHeaderMarkMode` | `ToolCallGroupHeaderMarkMode.Stack` | `set` | `configuration` | Controls how tool marks render in the group header (Stack by default). |
| `IsActive` | `bool?` | `null` | `set` | `configuration` | Whether the agent is actively working between calls; null follows any running call or active simulation. |
| `IsExpanded` | `bool?` | `null` | `set` | `configuration` | Controlled expanded state; null lets the group auto-open on active/error/approval and auto-collapse when settled. |
| `Labels` | `ToolCallLabels` | `ToolCallLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion override (defaults to MotionLevel). |
| `ShowLiveDuration` | `bool` | `false` | `set` | `configuration` | Forwards live elapsed duration display while running to child rows. |
| `ShowRetry` | `bool?` | `null` | `set` | `configuration` | Controls whether failed child rows show a Retry button. Defaults to showing Retry only when OnRetry or a Simulation is attached. |
| `Simulation` | `ToolCallSimulation?` | `null` | `set` | `configuration` | Scripted turn played while Items is null. Starts when mounted and stops when unmounted. |
| `Items` | `IReadOnlyList<ToolCallItem>?` | `null` | `set` | `data` | Ordered calls shown in the group. Wins over Simulation when set. |
| `OnApprove` | `Action<ToolCallItem>?` | `null` | `set` | `callback` | Invoked when the approve event occurs; inspect the delegate signature for its event payload. |
| `OnDeny` | `Action<ToolCallItem>?` | `null` | `set` | `callback` | Invoked when the deny event occurs; inspect the delegate signature for its event payload. |
| `OnExpandedChanged` | `Action<bool, bool>?` | `null` | `set` | `callback` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ToolCallGroup>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetry` | `Action<ToolCallItem>?` | `null` | `set` | `callback` | Invoked when the user requests a retry. |
| `OutputTemplate` | `Func<ToolCallItem, Node>?` | `null` | `set` | `callback` | Optional custom output renderer forwarded to every child ToolCall. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveIsExpanded` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective is expanded state exposed by the component. |
| `FailedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only failed count state exposed by the component. |
| `HeaderText` | `string` | `not extracted` | `get` | `read-only` | Read-only header text state exposed by the component. |
| `IsCollapsePending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is collapse pending state exposed by the component. |
| `IsTouched` | `bool` | `not extracted` | `get` | `read-only` | Read-only is touched state exposed by the component. |
| `ShownItems` | `IReadOnlyList<ToolCallItem>` | `not extracted` | `get` | `read-only` | Read-only shown items state exposed by the component. |
| `ShownSimulation` | `ToolCallSimulation?` | `not extracted` | `get` | `read-only` | Read-only shown simulation state exposed by the component. |
| `TotalDuration` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only total duration state exposed by the component. |

#### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

#### `ToolCallArgument` (record)

Key-value input parameter displayed in ToolCall's monospace Input list.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `string` | `` | The parsed JSON value. |

#### `ToolCallGroupHeaderMarkMode` (enum)

Controls how tool marks appear in a ToolCallGroup header.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Stack` | `` | `0` | Default overlapping stack of up to 4 distinct tool marks. |
| `Single` | `` | `1` | Single clean icon (HeaderMark or Wrench) without stacked discs. |
| `None` | `` | `2` | Hides the header mark completely. |

#### `ToolCallItem` (record)

Metadata and payload for a single agent tool invocation. Preserves the exact 9-parameter positional record signature for 100% backward compatibility while adding full `TKCode.Arc.ToolCallItem` capabilities (custom tool mark/color, per-status titles, rich ToolCallOutput, and TimeSpan duration).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ToolName` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Status` | `ToolCallStatus` | `` | Structured data supplied by the consuming application. |
| `Arguments` | `IReadOnlyList<ToolCallArgument>` | `` | Collection data supplied by the consuming application. |
| `Summary` | `string?` | `` | Text data supplied by the consuming application. |
| `Message` | `string?` | `` | Text data supplied by the consuming application. |
| `Output` | `string?` | `` | Text data supplied by the consuming application. |
| `DurationMs` | `int?` | `` | Structured data supplied by the consuming application. |
| `Input` | `IReadOnlyList<ToolCallArgument>` | `` | Collection data supplied by the consuming application. |
| `ToolMark` | `SvgDocument?` | `` | The tool's 24×24 stroked SVG mark (drawn at 16 px in rows and 12 px in group mark stacks). Null uses Wrench. |
| `ToolMarkColor` | `Color?` | `` | Optional explicit color for ToolMark; null follows theme Foreground. |
| `RunningTitle` | `string?` | `` | Present-tense verb phrase shown while Running (e.g. "Searching tickets"). Null uses Title. |
| `ApprovalTitle` | `string?` | `` | Request verb phrase shown while Approval. Null uses Title. |
| `ErrorTitle` | `string?` | `` | Failure verb phrase shown while Error. Null uses Title. |
| `StructuredOutput` | `ToolCallOutput?` | `` | Structured output (ToolCallListOutput, ToolCallTableOutput, ToolCallJsonOutput, or ToolCallTextOutput). |
| `Duration` | `TimeSpan?` | `` | Explicit duration; takes precedence over DurationMs when set. |
| `EffectiveDuration` | `TimeSpan?` | `` | Structured data supplied by the consuming application. |
| `EffectiveOutput` | `ToolCallOutput?` | `` | Effective structured output: StructuredOutput when set, or auto-parsed JSON / text from Output. |

#### `ToolCallLabels` (class)

Every word ToolCall and ToolCallGroup show or announce, in English by default (1:1 port of `TKCode.Arc.ToolCallLabels`). Replace the object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Input` | `string` | `` | The Input section heading. |
| `Output` | `string` | `` | The Output section heading. |
| `Error` | `string` | `` | The Output section heading when the call failed. |
| `CopyInput` | `string` | `` | The Input copy button accessible name. |
| `CopyOutput` | `string` | `` | The Output copy button accessible name. |
| `CopyError` | `string` | `` | The Error copy button accessible name. |
| `Copied` | `string` | `` | Announcement suffix after a successful copy ("Copy input: Copied"). |
| `CopyFailed` | `string` | `` | Announcement suffix when clipboard copy failed. |
| `ShowMoreLines` | `Func<int, string>` | `` | Fold button label for a JSON or text block with `n` hidden lines. |
| `ShowMoreRows` | `Func<int, string>` | `` | Fold button label for a list or table with `n` hidden rows. |
| `ShowLess` | `string` | `` | Fold button label once everything is expanded. |
| `EmptyTitle` | `string` | `` | Title of a row with no call (empty state). |
| `Retry` | `string` | `` | Retry button text on a failed call. |
| `Allow` | `string` | `` | Allow button text on a call waiting for approval. |
| `Deny` | `string` | `` | Deny button text on a call waiting for approval. |
| `ActionName` | `Func<string, string, string>` | `` | Action button accessible name ("Allow: Post a status note to #finance-ops"). |
| `DeniedMeta` | `string` | `` | Quiet meta of a denied call. |
| `ApprovalPlaceholder` | `string` | `` | Output placeholder while waiting for approval. |
| `DeniedPlaceholder` | `string` | `` | Output placeholder for a denied call. |
| `RunningPlaceholder` | `string` | `` | Output placeholder while running. |
| `EmptyOutput` | `string` | `` | Output placeholder when a successful call returned nothing. |
| `Results` | `Func<int, string>` | `` | Derived summary of a list output with `n` entries. |
| `Rows` | `Func<int, string>` | `` | Derived summary of a table output with `n` rows. |
| `Fields` | `Func<int, string>` | `` | Derived summary of a JSON object with `n` keys. |
| `Items` | `Func<int, string>` | `` | Derived summary of a JSON array with `n` elements. |
| `Duration` | `Func<TimeSpan, string>` | `` | Duration formatter: "760ms" under 1s, "1.2s" from 1s, "1m 05s" from 1m. |
| `RunningStatus` | `string` | `` | Status words for a running call. |
| `DoneStatus` | `Func<string, string, string>` | `` | Status words for a successful call, combining summary and duration. |
| `FailedStatus` | `Func<string, string>` | `` | Status words for a failed call. |
| `ApprovalStatus` | `string` | `` | Status words for a call waiting for approval. |
| `DeniedStatus` | `string` | `` | Status words for a denied call. |
| `RowName` | `Func<string, string, string, string>` | `` | Row accessible name from tool, phrase, and status words. |
| `AnnounceRunning` | `Func<string, string, string>` | `` | Live announcement when a call starts running. |
| `AnnounceSuccess` | `Func<string, string, string, string>` | `` | Live announcement when a call succeeds. |
| `AnnounceError` | `Func<string, string, string, string>` | `` | Live announcement when a call fails. |
| `AnnounceApproval` | `Func<string, string, string>` | `` | Live announcement when a call waits for approval. |
| `AnnounceDenied` | `Func<string, string, string>` | `` | Live announcement when a call is denied. |
| `SimulatedNote` | `string` | `` | Appended when a simulation handles an unhandled Allow or Retry action. |
| `Using` | `Func<int, string>` | `` | Group header while the agent is working with `n` calls so far. |
| `Used` | `Func<int, string>` | `` | Group header once the agent stopped with `n` calls. |
| `WaitingForApproval` | `string` | `` | Group header while any call waits for approval (wins over Using/Used). |
| `Failed` | `Func<int, string>` | `` | Group meta when `n` calls failed. |

#### `ToolCallOutput` (class)

Structured output returned by a ToolCall (1:1 with `TKCode.Arc.ToolCallOutput`): ToolCallListOutput, ToolCallTableOutput, ToolCallJsonOutput, or ToolCallTextOutput.

#### `ToolCallSimulation` (class)

Scripted agent turn replay engine (1:1 port of `TKCode.Arc.ToolCallSimulation`): appends calls on exact measured delays, runs each call to success/failure/approval, waits for Retry / Approve / Deny, and exposes live Items, State, and IsWorking.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ToolCallItem>` | `` | Collection data supplied by the consuming application. |
| `Script` | `IReadOnlyList<ToolCallSimulationStep>` | `` | Scripted steps played in order. Replacing while active restarts from the top. |
| `State` | `ToolCallSimulationState` | `` | Current playback state. |
| `IsWorking` | `bool` | `` | True while appending or running calls (including the 225 ms gap between calls). |
| `WasDenied` | `bool` | `` | Whether any call was denied during this run. |
| `WaitingCall` | `ToolCallItem?` | `` | Structured data supplied by the consuming application. |

#### `ToolCallSimulationOutcome` (enum)

How a scripted call ends in a ToolCallSimulation (1:1 with `TKCode.Arc.ToolCallSimulationOutcome`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Succeeds` | `` | `0` | The call runs, then succeeds. |
| `FailsUntilRetried` | `` | `1` | The call runs, then fails; waits for Retry, then runs again and succeeds. |
| `NeedsApproval` | `` | `2` | The call appears waiting for approval; Allow runs it to success, Deny marks it denied and continues. |

#### `ToolCallSimulationState` (enum)

Where a ToolCallSimulation stands.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Not started, or stopped. |
| `Working` | `` | `1` | Calls are being appended and run. |
| `WaitingForRetry` | `` | `2` | A failed call waits for Retry. |
| `WaitingForApproval` | `` | `3` | A call waits for Approve or Deny. |
| `Finished` | `` | `4` | Every scripted call has settled. |

#### `ToolCallSimulationStep` (class)

One scripted call of a ToolCallSimulation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Call` | `ToolCallItem` | `` | Template item cloned on each replay. |
| `Outcome` | `ToolCallSimulationOutcome` | `` | Scripted outcome. |
| `Delay` | `TimeSpan` | `` | Delay before appending this call (225 ms default, matching TKCode.Arc). |
| `RunFor` | `TimeSpan?` | `` | How long the call runs before settling/failing; null uses Call.EffectiveDuration or 1s. |
| `RetryRunFor` | `TimeSpan` | `` | How long a retried call runs before succeeding (700 ms default). |

#### `ToolCallStatus` (enum)

Execution state of a ToolCall row (1:1 with `TKCode.Arc.ToolCallStatus`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Running` | `` | `0` | The call is running: the title shimmers and a spinner turns. |
| `Success` | `` | `1` | The call finished: a check draws in, with quiet summary and duration. |
| `Error` | `` | `2` | The call failed: the reason shows under the title with a Retry button. |
| `Approval` | `` | `3` | The call waits for approval: an accent tint/outline, reason line, and Deny / Allow actions. |
| `Denied` | `` | `4` | A person denied the call, so it never ran. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `ToolCallArgument` (record)

Key-value input parameter displayed in ToolCall's monospace Input list.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Value` | `string` | `` | The parsed JSON value. |

### `ToolCallItem` (record)

Metadata and payload for a single agent tool invocation. Preserves the exact 9-parameter positional record signature for 100% backward compatibility while adding full `TKCode.Arc.ToolCallItem` capabilities (custom tool mark/color, per-status titles, rich ToolCallOutput, and TimeSpan duration).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `ToolName` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Status` | `ToolCallStatus` | `` | Structured data supplied by the consuming application. |
| `Arguments` | `IReadOnlyList<ToolCallArgument>` | `` | Collection data supplied by the consuming application. |
| `Summary` | `string?` | `` | Text data supplied by the consuming application. |
| `Message` | `string?` | `` | Text data supplied by the consuming application. |
| `Output` | `string?` | `` | Text data supplied by the consuming application. |
| `DurationMs` | `int?` | `` | Structured data supplied by the consuming application. |
| `Input` | `IReadOnlyList<ToolCallArgument>` | `` | Collection data supplied by the consuming application. |
| `ToolMark` | `SvgDocument?` | `` | The tool's 24×24 stroked SVG mark (drawn at 16 px in rows and 12 px in group mark stacks). Null uses Wrench. |
| `ToolMarkColor` | `Color?` | `` | Optional explicit color for ToolMark; null follows theme Foreground. |
| `RunningTitle` | `string?` | `` | Present-tense verb phrase shown while Running (e.g. "Searching tickets"). Null uses Title. |
| `ApprovalTitle` | `string?` | `` | Request verb phrase shown while Approval. Null uses Title. |
| `ErrorTitle` | `string?` | `` | Failure verb phrase shown while Error. Null uses Title. |
| `StructuredOutput` | `ToolCallOutput?` | `` | Structured output (ToolCallListOutput, ToolCallTableOutput, ToolCallJsonOutput, or ToolCallTextOutput). |
| `Duration` | `TimeSpan?` | `` | Explicit duration; takes precedence over DurationMs when set. |
| `EffectiveDuration` | `TimeSpan?` | `` | Structured data supplied by the consuming application. |
| `EffectiveOutput` | `ToolCallOutput?` | `` | Effective structured output: StructuredOutput when set, or auto-parsed JSON / text from Output. |

### `ToolCallLabels` (class)

Every word ToolCall and ToolCallGroup show or announce, in English by default (1:1 port of `TKCode.Arc.ToolCallLabels`). Replace the object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Input` | `string` | `` | The Input section heading. |
| `Output` | `string` | `` | The Output section heading. |
| `Error` | `string` | `` | The Output section heading when the call failed. |
| `CopyInput` | `string` | `` | The Input copy button accessible name. |
| `CopyOutput` | `string` | `` | The Output copy button accessible name. |
| `CopyError` | `string` | `` | The Error copy button accessible name. |
| `Copied` | `string` | `` | Announcement suffix after a successful copy ("Copy input: Copied"). |
| `CopyFailed` | `string` | `` | Announcement suffix when clipboard copy failed. |
| `ShowMoreLines` | `Func<int, string>` | `` | Fold button label for a JSON or text block with `n` hidden lines. |
| `ShowMoreRows` | `Func<int, string>` | `` | Fold button label for a list or table with `n` hidden rows. |
| `ShowLess` | `string` | `` | Fold button label once everything is expanded. |
| `EmptyTitle` | `string` | `` | Title of a row with no call (empty state). |
| `Retry` | `string` | `` | Retry button text on a failed call. |
| `Allow` | `string` | `` | Allow button text on a call waiting for approval. |
| `Deny` | `string` | `` | Deny button text on a call waiting for approval. |
| `ActionName` | `Func<string, string, string>` | `` | Action button accessible name ("Allow: Post a status note to #finance-ops"). |
| `DeniedMeta` | `string` | `` | Quiet meta of a denied call. |
| `ApprovalPlaceholder` | `string` | `` | Output placeholder while waiting for approval. |
| `DeniedPlaceholder` | `string` | `` | Output placeholder for a denied call. |
| `RunningPlaceholder` | `string` | `` | Output placeholder while running. |
| `EmptyOutput` | `string` | `` | Output placeholder when a successful call returned nothing. |
| `Results` | `Func<int, string>` | `` | Derived summary of a list output with `n` entries. |
| `Rows` | `Func<int, string>` | `` | Derived summary of a table output with `n` rows. |
| `Fields` | `Func<int, string>` | `` | Derived summary of a JSON object with `n` keys. |
| `Items` | `Func<int, string>` | `` | Derived summary of a JSON array with `n` elements. |
| `Duration` | `Func<TimeSpan, string>` | `` | Duration formatter: "760ms" under 1s, "1.2s" from 1s, "1m 05s" from 1m. |
| `RunningStatus` | `string` | `` | Status words for a running call. |
| `DoneStatus` | `Func<string, string, string>` | `` | Status words for a successful call, combining summary and duration. |
| `FailedStatus` | `Func<string, string>` | `` | Status words for a failed call. |
| `ApprovalStatus` | `string` | `` | Status words for a call waiting for approval. |
| `DeniedStatus` | `string` | `` | Status words for a denied call. |
| `RowName` | `Func<string, string, string, string>` | `` | Row accessible name from tool, phrase, and status words. |
| `AnnounceRunning` | `Func<string, string, string>` | `` | Live announcement when a call starts running. |
| `AnnounceSuccess` | `Func<string, string, string, string>` | `` | Live announcement when a call succeeds. |
| `AnnounceError` | `Func<string, string, string, string>` | `` | Live announcement when a call fails. |
| `AnnounceApproval` | `Func<string, string, string>` | `` | Live announcement when a call waits for approval. |
| `AnnounceDenied` | `Func<string, string, string>` | `` | Live announcement when a call is denied. |
| `SimulatedNote` | `string` | `` | Appended when a simulation handles an unhandled Allow or Retry action. |
| `Using` | `Func<int, string>` | `` | Group header while the agent is working with `n` calls so far. |
| `Used` | `Func<int, string>` | `` | Group header once the agent stopped with `n` calls. |
| `WaitingForApproval` | `string` | `` | Group header while any call waits for approval (wins over Using/Used). |
| `Failed` | `Func<int, string>` | `` | Group meta when `n` calls failed. |

### `ToolCallOutput` (class)

Structured output returned by a ToolCall (1:1 with `TKCode.Arc.ToolCallOutput`): ToolCallListOutput, ToolCallTableOutput, ToolCallJsonOutput, or ToolCallTextOutput.

### `ToolCallStatus` (enum)

Execution state of a ToolCall row (1:1 with `TKCode.Arc.ToolCallStatus`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Running` | `` | `0` | The call is running: the title shimmers and a spinner turns. |
| `Success` | `` | `1` | The call finished: a check draws in, with quiet summary and duration. |
| `Error` | `` | `2` | The call failed: the reason shows under the title with a Retry button. |
| `Approval` | `` | `3` | The call waits for approval: an accent tint/outline, reason line, and Deny / Allow actions. |
| `Denied` | `` | `4` | A person denied the call, so it never ran. |

## Implementation notes

One tool call of an agent transcript (1:1 fidelity rebuild of official `TKCode.Arc.ToolCall`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header: tool mark (16 px SVG), shimmering/swapping verb-phrase title (ToolCallTextEngine), quiet tabular meta (`"4 results · 1.2s"` or live running timer), inline pill actions (Retry / Deny + Allow), 16 px vector status glyph (450°/s spinner, 330 ms check stroke draw-in, circle-alert, shield-question, ban), and spring-rotating chevron. Collapsible Input / Output panel: smooth spring height animation, monospace Input key/value grid, and rich Output well (List, Table, syntax-tinted JSON via ToolCallJsonEngine, Text, Error, placeholders, or custom OutputTemplate), with smooth spring folding (`"Show N more lines/rows"`) and morphing Copy → Check buttons (1.9 s hold). Responsive `&lt; 440 px` compact and `&lt; 370 px` tight breakpoints, standalone 16 px frame vs flush group mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

Use ToolCall for a single inspectable agent tool invocation, or wrap a turn's tool calls inside ToolCallGroup so overlapping tool marks, shimmering active status, staggered entrance, decision auto-open, and settled auto-collapse work together.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- One tool call of an agent transcript (1:1 fidelity rebuild of official `TKCode.Arc.ToolCall`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header: tool mark (16 px SVG), shimmering/swapping verb-phrase title (ToolCallTextEngine), quiet tabular meta (`"4 results · 1.2s"` or live running timer), inline pill actions (Retry / Deny + Allow), 16 px vector status glyph (450°/s spinner, 330 ms check stroke draw-in, circle-alert, shield-question, ban), and spring-rotating chevron.
- Collapsible Input / Output panel: smooth spring height animation, monospace Input key/value grid, and rich Output well (List, Table, syntax-tinted JSON via ToolCallJsonEngine, Text, Error, placeholders, or custom OutputTemplate), with smooth spring folding (`"Show N more lines/rows"`) and morphing Copy → Check buttons (1.9 s hold).
- Responsive `&lt; 440 px` compact and `&lt; 370 px` tight breakpoints, standalone 16 px frame vs flush group mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Responsive `&lt; 440 px` compact and `&lt; 370 px` tight breakpoints, standalone 16 px frame vs flush group mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive tool invocation card

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: shimmering running title (1.8 s 4.4 em bell band), 450°/s spinner & 330 ms check draw-in, smooth spring-height Input/Output disclosure, syntax-tinted foldable JSON/List/Table/Text outputs, morphing Copy → Check buttons (1.9 s hold), and Allow / Deny / Retry inline actions.

````csharp
new ToolCallGroup
{
    Simulation = ToolCallSimulation.CreateRelease(),
    AutoCollapse = true,
    Class = "max-w-full",
};
````

### ToolCallGroup with live ToolCallSimulation replay

Groups every tool call of an assistant turn into one quiet card with overlapping ToolCallMarkStack discs (up to 4, 20 px, 4 px overlap), shimmering 'Using N tools' header, staggered 20 ms row entrance, Retry on failure, Allow/Deny approval gate, and 450 ms AutoCollapse once settled.

````csharp
new ToolCallGroup
{
    Simulation = ToolCallSimulation.CreateDefault(),
    AutoCollapse = true,
};
````

### Structured outputs: List, Table, Tinted JSON & Error

Outputs automatically render as 32 px lead/title/tag lists (folded after 5 rows), 30 px tabular tables (folded after 5 rows), OKLab-tinted mono JSON (folded after 10 lines), or wrapped error diagnostics with one-click copy.

````csharp
new ToolCall { Item = new ToolCallItem(
        "demo-Success-LongJson", "Export", "Fetched close export job snapshot", ToolCallStatus.Success,
        [new("channel", "#finance-ops"), new("period", "2026-10"), new("include_deltas", "true")],
        Message: null, DurationMs: 640)
    {
        ToolMark = ArcIcons.Terminal,
        RunningTitle = "Fetching close export job snapshot",
        ApprovalTitle = "Post monthly close summary to #finance-ops",
        ErrorTitle = "Could not read the export job snapshot",
        StructuredOutput = ToolCallJsonOutput.Parse("""
            {
              "job_id": "exp_2026_10_final",
              "status": "verified",
              "reconciled": true,
              "items_checked": 4,
              "delta_usd": 0,
              "currency": "USD",
              "signed_by": "close-bot",
              "artifacts": {
                "csv": "s3://finance-close/2026-10/summary.csv",
                "pdf": "s3://finance-close/2026-10/close-pack.pdf"
              },
              "checksum_sha256": "9f86d081884c7d659a2feaa0c55ad015",
              "verified_at": "2026-10-31T21:14:09Z",
              "warnings": null
            }
            """),
    } };
````

### Compact (< 440 px) & Tight (< 370 px) responsive breakpoints

Below 440 px, action buttons stack cleanly beneath the reason line, body left inset tightens from 38 px to 12 px, and meta keeps only duration. Below 370 px, meta hides automatically with zero per-frame rebuilds.

````csharp
new Div { Class = "max-w-[390px]", Children = [new ToolCall { DefaultExpanded = false }] };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](https://awaui.com/arc/components/reasoning-block.md): Collapsible chain-of-thought reasoning disclosure block.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/ToolCall.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
