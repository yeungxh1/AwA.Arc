# Context window

> Token budget meter visualizing system, prompt and history usage.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ContextWindow`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/context-window
- Canonical markdown: https://awaui.com/arc/components/context-window.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need token budget meter visualizing system, prompt and history usage.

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
ContextWindowPresets.CreateBilling();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoCompact` | `bool` | `true` | `set` | `configuration` | Automatically folds older messages 540 ms after crossing threshold or 600 ms after switching to a smaller model. |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Fixed width override for deterministic 640 px stacked and 420 px compact header layouts. |
| `KeepRecentMessages` | `int` | `2` | `set` | `configuration` | Number of newest conversation messages preserved during compaction. |
| `Labels` | `ContextWindowLabels` | `Default` | `set` | `configuration` | All visible strings, formatters, and screen-reader labels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides Full / Reduced / Off motion compliance. |
| `SelectedModel` | `ContextWindowModel?` | `First model` | `set` | `configuration` | Active model shown in the pill and driving the 200-cell budget arithmetic. |
| `ShowBudgetBar` | `bool` | `true` | `set` | `configuration` | Shows the proportional 5 px segmented token-budget meter bar above the 200-cell grid. |
| `ShowClearAction` | `bool` | `false` | `set` | `configuration` | Shows the optional "Clear" button in the footer (default false). |
| `ShowTrimAction` | `bool` | `false` | `set` | `configuration` | Shows the optional "Trim oldest" button in the footer (default false). |
| `Threshold` | `double` | `0.80` | `set` | `configuration` | Share of window (0.01..1.0) where the dashed line sits and auto-compaction fires. |
| `Files` | `IReadOnlyList<ContextWindowTurn>?` | `null` | `set` | `data` | Files added by Attach file (null uses built-in 3 files; empty hides Attach file). |
| `InitialItems` | `IReadOnlyList<ContextWindowItem>?` | `null` | `set` | `data` | Initial items seed (backward-compatible AwA.Arc API). When null and Items is null, loads default session. |
| `Items` | `IReadOnlyList<ContextWindowItem>?` | `null` | `set` | `data` | Items in the window (TKCode.Arc API). Takes precedence over InitialItems when set. |
| `Models` | `IReadOnlyList<ContextWindowModel>?` | `Atlas 1 / Cirrus M / Kestrel S` | `set` | `data` | Selectable model budgets with window size, output reserve, and optional SVG mark. |
| `Turns` | `IReadOnlyList<ContextWindowTurn>?` | `null` | `set` | `data` | Turns added by Send message (null uses built-in 5 turns; empty hides Send message). |
| `OnCompacted` | `Action<long>?` | `null` | `set` | `callback` | Invoked when the compacted event occurs; inspect the delegate signature for its event payload. |
| `OnCompactedDetail` | `Action<ContextWindowCompactedEventArgs>?` | `null` | `set` | `callback` | Invoked when the compacted detail event occurs; inspect the delegate signature for its event payload. |
| `OnItemsChanged` | `Action<ContextWindowItemsChangedEventArgs>?` | `null` | `set` | `callback` | Invoked after items changes; inspect the delegate signature for the updated value or event payload. |
| `OnModelChanged` | `Action<ContextWindowModel>?` | `null` | `set` | `callback` | Invoked after model changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ContextWindow>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Summarizer` | `Func<IReadOnlyList<ContextWindowItem>, long>?` | `6% (4K..24K)` | `set` | `callback` | Optional custom summary token estimator for folded messages. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveModel` | `ContextWindowModel?` | `not extracted` | `get` | `read-only` | Read-only active model state exposed by the component. |
| `CanCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only can compact state exposed by the component. |
| `FreeTokens` | `long` | `not extracted` | `get` | `read-only` | Read-only free tokens state exposed by the component. |
| `IsCompactHeader` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact header state exposed by the component. |
| `IsOver` | `bool` | `not extracted` | `get` | `read-only` | Read-only is over state exposed by the component. |
| `IsStacked` | `bool` | `not extracted` | `get` | `read-only` | Read-only is stacked state exposed by the component. |
| `IsWarning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is warning state exposed by the component. |
| `Phase` | `ContextWindowPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `UsedTokens` | `long` | `not extracted` | `get` | `read-only` | Read-only used tokens state exposed by the component. |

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

### `ContextWindowCategory` (enum)

Token budget category inside ContextWindow. The 200-cell grid fills in this order: System prompt, Tools, Files &amp; memory, Summary of folded messages, then Conversation messages.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `System` | `` | `0` | The system prompt and other fixed instructions. |
| `Tools` | `` | `1` | Tool definitions (function schemas, connected servers). |
| `Files` | `` | `2` | Attached files and memory. Compaction never folds them. |
| `Summary` | `` | `3` | The summary written in place of folded messages. Never folded again. |
| `Messages` | `` | `4` | Conversation turns (messages, tool results, replies). Compaction folds older ones. |

### `ContextWindowChange` (enum)

What changed the items of a ContextWindow (1:1 TKCode.Arc + Trim/Clear/Reset).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sent` | `` | `0` | Send message added the next turn. |
| `Attached` | `` | `1` | Attach file added the next file. |
| `Added` | `` | `2` | Code added an item with AddItem. |
| `Compacted` | `` | `3` | Compaction folded older messages into the summary. |
| `Trimmed` | `` | `4` | Trim removed the oldest removable item. |
| `Cleared` | `` | `5` | Clear removed conversation messages and summary. |
| `Reset` | `` | `6` | Reset restored the initial items. |

### `ContextWindowCompactReason` (enum)

Why a ContextWindow compaction ran (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Manual` | `` | `0` | User clicked Compact now or code called Compact. |
| `Threshold` | `` | `1` | A message, file, or added item crossed the compaction threshold. |
| `ModelSwitch` | `` | `2` | Switching to a smaller model left the window past its threshold. |

### `ContextWindowCompactedEventArgs` (class)

Arguments raised when a compaction lands (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FoldedItems` | `IReadOnlyList<ContextWindowItem>` | `` | Collection data supplied by the consuming application. |
| `FoldedCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `FoldedTokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `SummaryTokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `Before` | `long` | `` | Numeric value supplied by the consuming application. |
| `After` | `long` | `` | Numeric value supplied by the consuming application. |
| `Reason` | `ContextWindowCompactReason` | `` | Structured data supplied by the consuming application. |
| `IsAutomatic` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SavedTokens` | `long` | `` | Numeric value supplied by the consuming application. |

### `ContextWindowItem` (record)

One token-consuming item inside ContextWindow (100% backward compatible with AwA.Arc + 1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Category` | `ContextWindowCategory` | `` | Structured data supplied by the consuming application. |
| `Tokens` | `long` | `` | Numeric value supplied by the consuming application. |

### `ContextWindowItemsChangedEventArgs` (class)

Arguments raised after items changed (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<ContextWindowItem>` | `` | Collection data supplied by the consuming application. |
| `Change` | `ContextWindowChange` | `` | Structured data supplied by the consuming application. |
| `Item` | `ContextWindowItem?` | `` | Structured data supplied by the consuming application. |

### `ContextWindowLabels` (class)

Every user-facing string and accessible label of ContextWindow (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `` | Text data supplied by the consuming application. |
| `OfTokens` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Used` | `string` | `` | Text data supplied by the consuming application. |
| `FreeTokens` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CellSize` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CompactsAt` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SystemPrompt` | `string` | `` | Text data supplied by the consuming application. |
| `Tools` | `string` | `` | Tool definitions (function schemas, connected servers). |
| `Files` | `string` | `` | Attached files and memory. Compaction never folds them. |
| `Summary` | `string` | `` | The summary written in place of folded messages. Never folded again. |
| `Messages` | `string` | `` | Conversation turns (messages, tool results, replies). Compaction folds older ones. |
| `Free` | `string` | `` | Text data supplied by the consuming application. |
| `Reserve` | `string` | `` | Text data supplied by the consuming application. |
| `NoSummary` | `string` | `` | Text data supplied by the consuming application. |
| `SummaryItem` | `string` | `` | Text data supplied by the consuming application. |
| `Legend` | `string` | `` | Text data supplied by the consuming application. |
| `LegendRow` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `Attach` | `string` | `` | Text data supplied by the consuming application. |
| `Compact` | `string` | `` | Text data supplied by the consuming application. |
| `Trim` | `string` | `` | Text data supplied by the consuming application. |
| `Clear` | `string` | `` | Text data supplied by the consuming application. |
| `ModelPill` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ModelOption` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ModelMenu` | `string` | `` | Text data supplied by the consuming application. |
| `GridPart` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `GridDescription` | `Func<string, string, string, string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Idle` | `Func<int, string>` | `` | Idle; actions and model switcher are available. |
| `Sent` | `Func<string, string, string>` | `` | Send message added the next turn. |
| `Attached` | `Func<string, string, string>` | `` | Attach file added the next file. |
| `Added` | `Func<string, string, string>` | `` | Code added an item with AddItem. |
| `NearThreshold` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PastThreshold` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Folding` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FoldingPastThreshold` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FoldingForModel` | `Func<string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Folded` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StillOver` | `Func<string, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NothingToFold` | `string` | `` | Text data supplied by the consuming application. |
| `Switched` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OverModel` | `Func<string, int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Trimmed` | `Func<string, string, string>` | `` | Trim removed the oldest removable item. |
| `Cleared` | `Func<string, string>` | `` | Clear removed conversation messages and summary. |
| `NothingToClear` | `string` | `` | Text data supplied by the consuming application. |

### `ContextWindowModel` (record)

Selectable LLM context window budget specification (100% backward compatible with AwA.Arc + 1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `WindowTokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `ReserveTokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Window` | `long` | `` | Numeric value supplied by the consuming application. |
| `Reserve` | `long` | `` | Numeric value supplied by the consuming application. |

### `ContextWindowPhase` (enum)

Compaction activity phase of ContextWindow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Idle; actions and model switcher are available. |
| `Summarizing` | `` | `1` | Older messages are being folded into a summary; actions and model switcher are disabled. |

### `ContextWindowTurn` (record)

A queued turn or file added by Send message or Attach file (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Tokens` | `long` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

Interactive LLM context-window token budget visualizer (1:1 fidelity rebuild of official `TKCode.Arc.Special.Ai.ContextWindow`) built on retained DrawingSurface layers driven by a single UIClock frame loop with 0 per-frame DOM rebuilds and 0 idle timers: Header readout: 36 px display rolling token count (400 ms ease-out cubic), baseline-aligned window size, used percentage (can exceed 100% on overflow) with warning/critical tinting, free tokens, and interactive model switcher pill with spring-rotating chevron and keyboard-navigable dropdown menu. Proportional 5 px segmented token-budget meter bar + 200-cell (20×10) OKLab waffle grid with dashed compaction threshold line on row boundary, cumulative half-away-from-zero rounding, Append (9 ms/cell), Insert (3 ms/cell), and Relayout (1.4 ms/cell) OKLab premultiplied recolor waves, and 720 ms fold sweep. 7-row interactive breakdown legend (System prompt, Tools, Files &amp; memory, Summary, Conversation, Free, Output reserve) with rolling tabular counts &amp; percentages, 160 ms hover/click category isolation (cells 0.28, rows 0.45), and crisp floating OKLCH cell hover tooltip. Send message, Attach file, Compact now (plus optional Trim oldest &amp; Clear actions) with automatic threshold (540 ms) and smaller-model (600 ms) compaction, 700 ms summarizing phase, crossfading status line, responsive breakpoints (640 px stacked legend, 420 px stacked header), Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Accessibility and interaction

- Interactive LLM context-window token budget visualizer (1:1 fidelity rebuild of official `TKCode.Arc.Special.Ai.ContextWindow`) built on retained DrawingSurface layers driven by a single UIClock frame loop with 0 per-frame DOM rebuilds and 0 idle timers: Header readout: 36 px display rolling token count (400 ms ease-out cubic), baseline-aligned window size, used percentage (can exceed 100% on overflow) with warning/critical tinting, free tokens, and interactive model switcher pill with spring-rotating chevron and keyboard-navigable dropdown menu.

## Motion

- Interactive LLM context-window token budget visualizer (1:1 fidelity rebuild of official `TKCode.Arc.Special.Ai.ContextWindow`) built on retained DrawingSurface layers driven by a single UIClock frame loop with 0 per-frame DOM rebuilds and 0 idle timers: Header readout: 36 px display rolling token count (400 ms ease-out cubic), baseline-aligned window size, used percentage (can exceed 100% on overflow) with warning/critical tinting, free tokens, and interactive model switcher pill with spring-rotating chevron and keyboard-navigable dropdown menu.
- Send message, Attach file, Compact now (plus optional Trim oldest &amp; Clear actions) with automatic threshold (540 ms) and smaller-model (600 ms) compaction, 700 ms summarizing phase, crossfading status line, responsive breakpoints (640 px stacked legend, 420 px stacked header), Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Responsive and platform behavior

- Proportional 5 px segmented token-budget meter bar + 200-cell (20×10) OKLab waffle grid with dashed compaction threshold line on row boundary, cumulative half-away-from-zero rounding, Append (9 ms/cell), Insert (3 ms/cell), and Relayout (1.4 ms/cell) OKLab premultiplied recolor waves, and 720 ms fold sweep.
- 7-row interactive breakdown legend (System prompt, Tools, Files &amp; memory, Summary, Conversation, Free, Output reserve) with rolling tabular counts &amp; percentages, 160 ms hover/click category isolation (cells 0.28, rows 0.45), and crisp floating OKLCH cell hover tooltip.
- Send message, Attach file, Compact now (plus optional Trim oldest &amp; Clear actions) with automatic threshold (540 ms) and smaller-model (600 ms) compaction, 700 ms summarizing phase, crossfading status line, responsive breakpoints (640 px stacked legend, 420 px stacked header), Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Performance

- 7-row interactive breakdown legend (System prompt, Tools, Files &amp; memory, Summary, Conversation, Free, Output reserve) with rolling tabular counts &amp; percentages, 160 ms hover/click category isolation (cells 0.28, rows 0.45), and crisp floating OKLCH cell hover tooltip.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive 200-cell context window

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: hover any grid cell for a floating OKLCH tooltip, click any cell or legend row to isolate a category, switch models to trigger a 1.4 ms/cell relayout wave, or send turns until crossing the 80% threshold to watch automatic compaction fold older messages.

````csharp
ContextWindowPresets.CreateBilling();
````

### Trim, Compact & Clear context controls

Enable ShowTrimAction and ShowClearAction to expose direct Trim oldest and Clear actions alongside Send message, Attach file, and Compact now — every action reflows the 200-cell grid in OKLab space and smoothly rolls all 8 tabular counters.

````csharp
new ContextWindow
{
    ShowTrimAction = true,
    ShowClearAction = true,
    AutoCompact = false,
};
````

### Near-threshold & Overflow protection

On a compact 400K Kestrel S window with large attached files and AutoCompact disabled, usage pushes past 100% (112% used, 0 free) while the outlined output reserve stays protected at the end of the 200-cell grid and warning/critical tinting activates.

````csharp
Node BuildExample()
{
    var models = ContextWindowPresets.CreateModels();
    return new ContextWindow
    {
        Models = models,
        SelectedModel = models[2], // Kestrel S (400K)
        AutoCompact = false,
        ShowTrimAction = true,
        ShowClearAction = true,
    };
}
````

### Responsive breakpoints (640 px stacked & 420 px compact header)

Breakpoints follow card content width (card width minus 48 px padding): at ≤ 640 px the legend stacks below the grid and cells tighten from 3 px to 2 px gap/radius; at ≤ 420 px the model pill moves below the readout.

````csharp
new Div
{
    Class = "flex w-full min-w-0 flex-col gap-4",
    Children =
    [
        new ContextWindow { Class = "max-w-[600px]" },
        new ContextWindow { Class = "max-w-[440px]" },
    ],
};
````

### Custom labels & Reduced motion

Every displayed sentence, legend row, caption, and screen-reader announcement can be localized via ContextWindowLabels. Under Reduced or Off motion, all cell recolors, number rolls, hover dims, and compaction phases settle immediately without idle timers.

````csharp
new ContextWindow
{
    Threshold = 0.60,
    MotionLevelOverride = ArcMotionLevel.Reduced,
    Labels = new ContextWindowLabels
    {
        Send = "Envoyer",
        Compact = "Compacter",
        Idle = p => $"Compactage auto à {p} %",
    },
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Reasoning block](https://awaui.com/arc/components/reasoning-block.md): Collapsible chain-of-thought reasoning disclosure block.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/ContextWindow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
