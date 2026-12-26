# Agent gallery

> A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Agents`
- Class: `AwA.Arc.Blocks.AgentGallery`
- Install package: `AwAUI.Arc.Blocks.Ai`
- Gallery: https://awaui.com/arc/blocks/agent-gallery
- Canonical markdown: https://awaui.com/arc/blocks/agent-gallery.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new AgentGallery();
var byName = BlockRegistry.Create("AgentGallery");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Browsable gallery of ready-made agents with category filters, highlighted search, sorting, detail inspector, and install/uninstall controls.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Agent gallery

A browsable gallery of ready-made agents: category pills, a search that marks its hits, a sort switch and a responsive grid of cards, each opening a detail view with abilities, the access it needs and prompts to try, where it installs with progress or uninstalls.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new AgentGallery();
var byName = BlockRegistry.Create("AgentGallery");
````

## Related

- [Agent run](https://awaui.com/arc/blocks/agent-run.md): One AI agent run shown live: the goal, a timeline of thinking, tool calls with their input and result, files touched and messages, the clock, cost and tokens, and Stop or Retry.
- [Agent tasks](https://awaui.com/arc/blocks/agent-tasks.md): A board of tasks handed to AI agents: Queued, Running, Needs you and Done columns of cards with the owner agent, progress or question, an agent filter, and a press that opens the task's run.
- [Agent approvals](https://awaui.com/arc/blocks/agent-approvals.md): A queue of actions agents want to take that need a person's yes: each request with the agent's reason, the facts, its risk and an optional note, approved or denied, with an extra check for risky ones.
- [Agent routines](https://awaui.com/arc/blocks/agent-routines.md): Scheduled agent routines: cron schedules in plain words with the next run, a strip of recent outcomes, a switch to pause or resume, Run now, and the instructions and run history on demand.
- [Agent orchestrator](https://awaui.com/arc/blocks/agent-orchestrator.md): A lead agent handing work to sub-agents, shown live: a graph where every task, question and result travels as a dot between the agents, a message log, and a detail panel with each agent's task, current step and result.

## Source and validation

- `src/AwA.Arc.Blocks.Ai/Blocks/Agents/AgentGallery.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
