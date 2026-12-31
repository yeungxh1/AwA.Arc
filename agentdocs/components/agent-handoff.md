# Agent handoff

> Visual handoff card between specialized agents.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AgentHandoff`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/agent-handoff
- Canonical markdown: https://awaui.com/arc/components/agent-handoff.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need visual handoff card between specialized agents.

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
new AgentHandoff
{
    Title = "Order NW-48213",
    Subtitle = "Northwind",
    AssistantName = "Assistant",
    AssistantModel = "Claude Sonnet 5.5",
    ProviderName = "Intercom",
    ReplyEstimate = "2 min",
    Simulation = AgentHandoffSimulation.CreateOrderSupport(),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Agent` | `AgentHandoffAgent?` | `null` | `set` | `configuration` | Structured specialist profile shown on the join step, handoff card, and header once connected. |
| `AllowsCancelTransfer` | `bool` | `true` | `set` | `configuration` | Shows the Cancel button on the handoff card while transferring. |
| `AllowsRequestHuman` | `bool` | `true` | `set` | `configuration` | Shows the "Talk to a person" quick-reply pill under the assistant's last finished answer. |
| `AllowsRetry` | `bool` | `true` | `set` | `configuration` | Shows the Try again button on the handoff card when unavailable. |
| `AssistantMark` | `SvgDocument?` | `null` | `set` | `configuration` | Custom SVG mark for the assistant (defaults to Sparkles). |
| `AssistantMarkColor` | `Color?` | `null` | `set` | `configuration` | Optional custom color for the assistant mark (defaults to Accent). |
| `AssistantModel` | `string?` | `"claude-sonnet"` | `set` | `configuration` | Model name shown muted after AssistantName; null hides it. |
| `AssistantName` | `string` | `"Arc Support AI"` | `set` | `configuration` | Assistant name on the first timeline step. |
| `CardHeight` | `float` | `600` | `set` | `configuration` | Fixed height of the card in logical pixels (defaults to 600 px, matching official Arc). |
| `HumanAgentName` | `string` | `"Elena Park"` | `set` | `configuration` | Human specialist name (legacy shorthand; overridden when Agent is set). |
| `HumanAgentRole` | `string` | `"Billing Specialist"` | `set` | `configuration` | Human specialist role (legacy shorthand; overridden when Agent is set). |
| `IsSummaryExpanded` | `bool` | `true` | `set` | `configuration` | Whether the summary section inside the handoff card is expanded. |
| `Labels` | `AgentHandoffLabels` | `Default` | `set` | `configuration` | Complete localization table for all visible labels, placeholders, card text, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | `set` | `configuration` | One-off screen-reader notice announced once each time its value changes. |
| `Placeholder` | `string?` | `null` | `set` | `configuration` | Custom composer placeholder; null follows the current stage dynamically. |
| `ProviderMark` | `SvgDocument?` | `null` | `set` | `configuration` | Custom SVG mark for the provider on the handoff card's timeline row (defaults to Inbox). |
| `ProviderMarkColor` | `Color?` | `null` | `set` | `configuration` | Optional custom color for the provider mark. |
| `ProviderName` | `string` | `"Help desk"` | `set` | `configuration` | Help desk or provider name the conversation escalates to. |
| `ReplyEstimate` | `string?` | `"Usually replies in < 1 min"` | `set` | `configuration` | Typical reply wait shown on the handoff card while transferring. |
| `ShowsComposer` | `bool` | `true` | `set` | `configuration` | Shows the bottom message composer. |
| `Simulation` | `AgentHandoffSimulation?` | `null` | `set` | `configuration` | Scripted replay simulation with 3–8 word chunked streaming, Thinking shimmer, Transferring travel beam, breathing typing dots, and Unavailable/Retry. |
| `Stage` | `AgentHandoffStage?` | `null` | `set` | `configuration` | Lifecycle stage: Assistant, Transferring, Connected (Human), Resolved, or Unavailable. Leave null to run uncontrolled or play Simulation. |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Optional muted subtitle line rendered under the header title. |
| `Summary` | `AgentHandoffSummary?` | `null` | `set` | `configuration` | Structured summary passed from the assistant to the specialist (issue + facts). |
| `Title` | `string?` | `"Billing Support"` | `set` | `configuration` | Header title (defaults to `"Billing Support"`; setting null falls back to Title). |
| `Typing` | `AgentHandoffTyping` | `None` | `set` | `configuration` | Assistant renders the 1.8 s shimmering Thinking line; Agent renders 3 breathing 6 px typing dots. |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | `set` | `data` | Messages after the handoff card (waiting notes and conversation with the human specialist). |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>?` | `null` | `set` | `data` | Assistant conversation messages before the handoff card. |
| `SummaryFields` | `IReadOnlyList<AgentHandoffSummaryField>?` | `null` | `set` | `data` | Key-value metadata rows for the collapsible handoff summary (legacy &amp; shorthand API). |
| `OnCancelTransfer` | `Action?` | `null` | `set` | `callback` | Invoked when the cancel transfer event occurs; inspect the delegate signature for its event payload. |
| `OnHumanRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the human requested event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<AgentHandoff>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when the user requests a retry. |
| `OnSend` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the send event occurs; inspect the delegate signature for its event payload. |
| `OnStageChanged` | `Action<AgentHandoffStage>?` | `null` | `set` | `callback` | Invoked after stage changes; inspect the delegate signature for the updated value or event payload. |
| `OnSummaryExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after summary expanded changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BubbleFraction` | `double` | `not extracted` | `get` | `read-only` | Read-only bubble fraction state exposed by the component. |
| `DisplayedAgent` | `AgentHandoffAgent?` | `not extracted` | `get` | `read-only` | Effective specialist profile on screen. |
| `DisplayedPlaceholder` | `string` | `not extracted` | `get` | `read-only` | Read-only displayed placeholder state exposed by the component. |
| `DisplayedStage` | `AgentHandoffStage` | `not extracted` | `get` | `read-only` | Read-only displayed stage state exposed by the component. |
| `DisplayedSummary` | `AgentHandoffSummary?` | `not extracted` | `get` | `read-only` | Effective summary on screen. |
| `DisplayedTyping` | `AgentHandoffTyping` | `not extracted` | `get` | `read-only` | Read-only displayed typing state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsPinned` | `bool` | `not extracted` | `get` | `read-only` | Read-only is pinned state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | `get` | `read-only` | Read-only is simulated state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AgentHandoffAgent` (class)

The person who takes over an AgentHandoff conversation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The person's name; the avatar shows its initials unless AvatarUrl is set. |
| `Role` | `string?` | `` | The person's role, such as "Support specialist". |
| `AvatarUrl` | `string?` | `` | Optional avatar URL; null renders deterministic OKLCH initials avatar. |
| `JoinedAt` | `string?` | `` | When the person joined, such as "14:05"; shown on the join step. |
| `FirstName` | `string` | `` | The first name, used in short labels such as "With Jordan". |
| `Initials` | `string` | `` | Text data supplied by the consuming application. |

### `AgentHandoffLabels` (class)

Every word AgentHandoff shows or says, in English by default (1:1 port of official `TKCode.Arc.AgentHandoffLabels`). Replace the whole object to localize or reword; texts that name the person are format functions of their first or full name.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The header title when none is set. |
| `AssistantStatus` | `string` | `` | The status while the assistant answers. |
| `Transferring` | `string` | `` | The status while transferring. |
| `With` | `Func<string, string>` | `` | The status once a person has joined: "With Jordan". |
| `Resolved` | `string` | `` | The status once resolved. |
| `Unavailable` | `string` | `` | The status when nobody picked the transfer up. |
| `TalkToPerson` | `string` | `` | The quick reply under the assistant's last answer. |
| `Thinking` | `string` | `` | The Thinking line while the assistant is typing. |
| `IsTyping` | `Func<string, string>` | `` | The name of the typing dots: "Jordan is typing". |
| `CardTransferring` | `string` | `` | The handoff card's title while transferring. |
| `CardConnected` | `Func<string, string, string>` | `` | The handoff card's title once a person has joined: "Jordan joined from Help desk". |
| `CardResolved` | `Func<string, string>` | `` | The handoff card's title when resolved: "Resolved by Jordan". |
| `CardUnavailable` | `string` | `` | The handoff card's title when nobody picked the transfer up. |
| `TypicalReply` | `Func<string, string>` | `` | The line under the card's title while transferring: "Typical reply 2 min". |
| `UnavailableHint` | `string` | `` | The line under the card's title when nobody picked the transfer up. |
| `ViaProvider` | `Func<string, string>` | `` | The line under the card's title once a person has joined: the provider it moved to. |
| `Cancel` | `string` | `` | The Cancel button on the card while transferring. |
| `TryAgain` | `string` | `` | The Try again button on the card when nobody is available. |
| `SummaryShared` | `string` | `` | The summary toggle. |
| `ShowSummary` | `string` | `` | The name of the summary toggle when it is closed. |
| `HideSummary` | `string` | `` | The name of the summary toggle when it is open. |
| `Joined` | `Func<string, string>` | `` | The join step: "Jordan Reyes joined". |
| `ResolvedStep` | `string` | `` | The resolved step at the end of the thread. |
| `AgentFallback` | `string` | `` | The name of the person when no agent is given. |
| `PlaceholderAssistant` | `string` | `` | The composer placeholder while the assistant answers. |
| `PlaceholderTransferring` | `string` | `` | The composer placeholder while transferring: notes for the team. |
| `PlaceholderAgent` | `Func<string, string>` | `` | The composer placeholder once a person has joined: "Message Jordan". |
| `PlaceholderUnavailable` | `string` | `` | The composer placeholder when nobody is available. |
| `Composer` | `string` | `` | The name of the composer's text box. |
| `Send` | `string` | `` | The name of the send button. |
| `Thread` | `string` | `` | The name of the thread (a log that keyboard users can scroll). |
| `SimulatedNotice` | `string` | `` | Said once when the built-in simulation starts. |
| `AnnounceTransferring` | `string` | `` | Said when the transfer starts. |
| `AnnounceConnected` | `Func<string, string>` | `` | Said when a person joins: "Jordan Reyes joined the chat.". |
| `AnnounceResolved` | `string` | `` | Said when the conversation is resolved. |
| `AnnounceUnavailable` | `string` | `` | Said when nobody picked the transfer up. |
| `AnnounceAssistant` | `string` | `` | Said when the transfer is cancelled and the assistant is back. |

### `AgentHandoffMessage` (record)

A single chat message inside AgentHandoff. Preserves the original 5-argument positional constructor while supporting official TKCode.Arc From, Time, and IsStreaming chunk-fade semantics.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Sender` | `AgentHandoffSender` | `` | Structured data supplied by the consuming application. |
| `Author` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Timestamp` | `string` | `` | Text data supplied by the consuming application. |
| `From` | `AgentHandoffSender` | `` | Structured data supplied by the consuming application. |
| `Time` | `string?` | `` | Text data supplied by the consuming application. |
| `IsStreaming` | `bool` | `` | Whether the message text is actively streaming in; newly appended chunks fade in over 140 ms at Full motion. |

### `AgentHandoffScenario` (enum)

Which story an AgentHandoffSimulation plays.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Handoff` | `` | `0` | The assistant hands off, a person joins, resolves the issue and the chat. |
| `Unavailable` | `` | `1` | Nobody picked the transfer up: the card says so and can offer Try again. |

### `AgentHandoffScript` (class)

The words of the support chat an AgentHandoffSimulation plays, in the order they come: the customer opens, the assistant answers, the customer asks for a person, the assistant hands off with a Summary, the customer adds a note, the person (Agent) joins, greets, resolves and closes. A line left null is skipped. Share one script between simulations; it is only read. (1:1 port of official `TKCode.Arc.AgentHandoffScript`.)

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CustomerOpening` | `string?` | `` | The customer's first message. |
| `AssistantAnswer` | `string?` | `` | The assistant's answer, streamed in chunks. |
| `CustomerRequest` | `string?` | `` | The customer asking for a person. |
| `AssistantHandoff` | `string?` | `` | The assistant's message as it hands off, streamed in chunks. |
| `Summary` | `AgentHandoffSummary?` | `` | What the assistant passes to the person, shown in the handoff card. |
| `CustomerNote` | `string?` | `` | A note the customer adds while the transfer waits. |
| `Agent` | `AgentHandoffAgent?` | `` | The person who joins. |
| `AgentGreeting` | `string?` | `` | The person's first message. |
| `AgentResolution` | `string?` | `` | The person's message that resolves the issue. |
| `ResolutionNotice` | `string?` | `` | Said to screen readers with the resolution, such as "Refund issued.". |
| `CustomerThanks` | `string?` | `` | The customer's thanks. |
| `AgentClosing` | `string?` | `` | The person's closing message, before the chat is resolved. |
| `AssistantCancelled` | `string?` | `` | The assistant's reply when the customer cancels the transfer. |
| `AssistantReply` | `string?` | `` | The assistant's reply to a message the customer types. |
| `AgentReply` | `string?` | `` | The person's reply to a message the customer types. |

### `AgentHandoffSender` (enum)

Sender role for a message in AgentHandoff.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `User` | `` | `0` | The customer: a bubble on the right (legacy alias for Customer). |
| `Customer` | `` | `0` | The customer: a bubble on the right. |
| `Assistant` | `` | `1` | The AI assistant answers; Talk to a person can be offered under its last answer. |
| `Human` | `` | `2` | A person has accepted the transfer and takes over (legacy alias for Connected). |
| `Agent` | `` | `2` | The person who took over: a bubble on the left. |
| `System` | `` | `3` | System-level informational note. |

### `AgentHandoffSimulation` (class)

A simulated support chat for AgentHandoff (1:1 port of official `TKCode.Arc.AgentHandoffSimulation`), for demos, prototypes, and deterministic tests: plays the Script you pass and exposes the stage, messages, typing state, summary, person, and screen-reader notice, while accepting the same actions as the view (RequestHuman, CancelTransfer, Retry, Send). In Handoff, the assistant streams answers in chunks of 3–8 words every ~34 ms, hands off with a summary, a specialist joins, resolves the issue, and restarts 6 s later (Full motion) or plays once (Reduced/Off motion). In Unavailable, nobody picks up and it waits for Retry.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scenario` | `AgentHandoffScenario` | `` | Which story to play: a handoff a person picks up, or one nobody picks up. Changing while playing restarts. |
| `Script` | `AgentHandoffScript?` | `` | The words of the chat; null plays an empty chat that still moves through the stages. |
| `IsReduced` | `bool` | `` | Whether replies appear whole and the story plays once (set from motion level). |
| `Stage` | `AgentHandoffStage` | `` | Structured data supplied by the consuming application. |
| `Messages` | `IReadOnlyList<AgentHandoffMessage>` | `` | Collection data supplied by the consuming application. |
| `AgentMessages` | `IReadOnlyList<AgentHandoffMessage>` | `` | Collection data supplied by the consuming application. |
| `Typing` | `AgentHandoffTyping` | `` | Structured data supplied by the consuming application. |
| `Summary` | `AgentHandoffSummary?` | `` | Structured data supplied by the consuming application. |
| `Agent` | `AgentHandoffAgent?` | `` | Structured data supplied by the consuming application. |
| `Notice` | `string?` | `` | Text data supplied by the consuming application. |
| `IsPlaying` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsWaiting` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AgentHandoffStage` (enum)

Lifecycle stage of an AgentHandoff conversation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Assistant` | `` | `0` | The AI assistant answers; Talk to a person can be offered under its last answer. |
| `Transferring` | `` | `1` | The assistant has handed off: the handoff card shows the summary and the typical wait. |
| `Human` | `` | `2` | A person has accepted the transfer and takes over (legacy alias for Connected). |
| `Connected` | `` | `2` | A person has accepted the transfer and takes over. |
| `Resolved` | `` | `3` | The person has resolved the conversation. |
| `Unavailable` | `` | `4` | Nobody picked the transfer up: the card says so and can offer Try again. |

### `AgentHandoffSummary` (class)

What the assistant passes to the person: the issue in a sentence or two and a few structured facts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Issue` | `string` | `` | The issue in a sentence or two. |
| `Fields` | `List<AgentHandoffSummaryField>` | `` | Facts shown as label and value rows under the issue. |

### `AgentHandoffSummaryField` (record)

Key-value metadata row inside the collapsible handoff summary.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `string` | `` | Primary value carried by the model. |

### `AgentHandoffTyping` (enum)

Who is typing in an AgentHandoff.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Nobody. |
| `Assistant` | `` | `1` | The AI assistant answers; Talk to a person can be offered under its last answer. |
| `Agent` | `` | `2` | The person who took over: a bubble on the left. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Support conversation card showing an AI-to-human escalation (1:1 fidelity rebuild of official `TKCode.Arc.AgentHandoff`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header with crossfading 32×32 assistant mark / person initials avatar, pulsing transfer ring, title &amp; optional muted subtitle, and crossfading status pill with 450°/s spinner. Fixed-height scrollable thread (`role="log"`) with keyboard scrolling (Arrows, PageUp/PageDown, Home/End) and smart auto-pinning to the newest message. 24 px left timeline rail connecting assistant step, handoff card (with provider mark, glowing transfer beam, and 1.6 s travelling Accent dot while transferring), person join step, and resolution step. Wrapped message bubbles with 140 ms per-chunk streaming fade-in on DrawingSurface, 1.8 s shimmering Thinking line, and 1.2 s staggered breathing typing dots. Handoff card with crossfading status title, Cancel / Try again actions, connected specialist row, and spring-animated collapsible context summary drawer. Built-in AgentHandoffSimulation scripted replay, responsive &lt; 400 px compact mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

Use AgentHandoff whenever an AI support assistant needs to smoothly escalate a conversation to a human specialist while preserving full conversation history, structured context summary, live transfer progress, and seamless specialist takeover.

## Accessibility and interaction

- Fixed-height scrollable thread (`role="log"`) with keyboard scrolling (Arrows, PageUp/PageDown, Home/End) and smart auto-pinning to the newest message.

## Motion

- Wrapped message bubbles with 140 ms per-chunk streaming fade-in on DrawingSurface, 1.8 s shimmering Thinking line, and 1.2 s staggered breathing typing dots.
- Handoff card with crossfading status title, Cancel / Try again actions, connected specialist row, and spring-animated collapsible context summary drawer.
- Built-in AgentHandoffSimulation scripted replay, responsive &lt; 400 px compact mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Built-in AgentHandoffSimulation scripted replay, responsive &lt; 400 px compact mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live AI-to-human escalation simulation

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: watch the assistant stream answers in 3–8 word chunks (140 ms linear fade), hand off with a collapsible summary and animated 1.6 s travelling Accent dot + beam, connect a human specialist with breathing typing dots, and resolve the thread—or jump in at any point with Talk to a person, Cancel, Try again, or the composer.

````csharp
new AgentHandoff
{
    Title = "Order NW-48213",
    Subtitle = "Northwind",
    AssistantName = "Assistant",
    AssistantModel = "Claude Sonnet 5.5",
    ProviderName = "Intercom",
    ReplyEstimate = "2 min",
    Simulation = AgentHandoffSimulation.CreateOrderSupport(),
};
````

### Controlled stage switcher & interactive escalation

Drive every stage from your support backend by setting Stage explicitly. Switch stages below or interact with Talk to a person, Cancel, Try again, summary collapse, and composer send.

````csharp
Node BuildExample()
{
    var handoff = new AgentHandoff
    {
        Stage = AgentHandoffStage.Assistant,
        Title = "Invoice #INV-4821",
        Subtitle = "Northwind Home support",
        Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", "14:05"),
        Summary = new AgentHandoffSummary(
            "Duplicate $240 charge on invoice #INV-4821.",
            new AgentHandoffSummaryField("Workspace", "Northwind Labs (Pro)"),
            new AgentHandoffSummaryField("Priority", "Refund approval")),
    };
    handoff.OnHumanRequested = () => handoff.Stage = AgentHandoffStage.Transferring;
    handoff.OnCancelTransfer = () => handoff.Stage = AgentHandoffStage.Assistant;
    handoff.OnRetry = () => handoff.Stage = AgentHandoffStage.Transferring;
    return handoff;
}
````

### Compact responsive card (< 400 px)

Below 400 px card width, header/thread/composer paddings tighten automatically and message bubbles widen from 80% to 92% with zero DOM rebuilds.

````csharp
new Div
{
    Class = "max-w-[356px]",
    Children = [new AgentHandoff { Stage = AgentHandoffStage.Transferring, ReplyEstimate = "2 min" }],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentHandoff.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
