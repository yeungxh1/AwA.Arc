# PII redaction

> Interactive PII entity detection and one-click redaction preview.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.PiiRedaction`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/pii-redaction
- Canonical markdown: https://awaui.com/arc/components/pii-redaction.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need interactive PII entity detection and one-click redaction preview.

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
new PiiRedaction
{
    Simulation = PiiRedactionSimulation.CreateDuplicateCharge(),
    Labels = PiiRedactionLabels.DuplicateCharge,
    AutoPlay = true,
    ShowCopyButton = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ApiKeyColor` | `Color?` | `null` | `set` | `configuration` | Controls the api key color setting. |
| `AutoPlay` | `bool` | `false` | `set` | `configuration` | Plays Scan → Send → Stream → Restore on a loop under Full motion until user interaction. |
| `CardColor` | `Color?` | `null` | `set` | `configuration` | Controls the card color setting. |
| `EmailColor` | `Color?` | `null` | `set` | `configuration` | Controls the email color setting. |
| `InitialPhase` | `PiiRedactionPhase?` | `null` | `set` | `configuration` | Optional initial workflow phase. Null defaults to Idle when AutoPlay is true or the message is empty, and Redacted otherwise. |
| `IpAddressColor` | `Color?` | `null` | `set` | `configuration` | Controls the ip address color setting. |
| `IsEditable` | `bool` | `true` | `set` | `configuration` | Allows editing the message inline before a scan. |
| `Labels` | `PiiRedactionLabels` | `Default` | `set` | `configuration` | Complete localization table for all visible text, cell values, and live announcements. |
| `MaskStyle` | `PiiMaskStyle` | `Token` | `set` | `configuration` | Token ([EMAIL_1] colored pills) or BlackBar (animated redaction bar wipe-over). |
| `Message` | `string?` | `Default / Simulation` | `set` | `configuration` | Initial user prompt to scan and redact; null plays Simulation.Message. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | `set` | `configuration` | Model name shown on the flow strip and above the reply. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `NameColor` | `Color?` | `null` | `set` | `configuration` | Optional custom category colors (default to Arc design series tokens). |
| `PhoneColor` | `Color?` | `null` | `set` | `configuration` | Controls the phone color setting. |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Whether to show the Copy → Check button in the footer. |
| `ShowExtendedCategories` | `bool` | `false` | `set` | `configuration` | Whether to show the extended category cells (SSN, API Key, IP) even when none are detected. |
| `ShowOriginal` | `bool` | `false` | `set` | `configuration` | Initial state of the Show original switch. |
| `Simulation` | `PiiRedactionSimulation?` | `Default` | `set` | `configuration` | Self-contained prompt, names, model name, and placeholder reply for offline demos. |
| `SsnColor` | `Color?` | `null` | `set` | `configuration` | Controls the ssn color setting. |
| `Names` | `IReadOnlyList<string>?` | `Simulation names` | `set` | `data` | Known names always flagged in addition to built-in introduction patterns. |
| `Detector` | `Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>?` | `null` | `set` | `callback` | Optional async DLP/NER detector replacing the built-in [GeneratedRegex] PiiRedactor. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the Copy button is activated with the copied safe prompt. |
| `OnPhaseChanged` | `Action<PiiRedactionPhase>?` | `null` | `set` | `callback` | Invoked when the redaction phase changes. |
| `OnPhaseTransition` | `Action<PiiRedactionPhase, PiiRedactionPhase>?` | `null` | `set` | `callback` | Invoked with (oldPhase, newPhase) on every phase transition. |
| `OnReady` | `Action<PiiRedaction>?` | `null` | `set` | `callback` | Invoked once when mounted, exposing the live component instance. |
| `OnRedacted` | `Action<PiiRedactionResult>?` | `null` | `set` | `callback` | Invoked when a prompt is redacted. |
| `OnReplyRestored` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a model reply has local entities restored. |
| `OnReplyRestoredDetail` | `Action<PiiReplyRestoredInfo>?` | `null` | `set` | `callback` | Invoked with full raw + restored + simulated metadata when a reply is restored. |
| `Sender` | `Func<string, CancellationToken, Task<string>>?` | `null` | `set` | `callback` | Optional async model sender receiving the safe prompt and returning a raw reply with placeholders. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentMaskStyle` | `PiiMaskStyle` | `not extracted` | `get` | `read-only` | Read-only current mask style state exposed by the component. |
| `Entities` | `IReadOnlyList<PiiEntity>` | `not extracted` | `get` | `read-only` | Read-only entities state exposed by the component. |
| `IsShowingOriginal` | `bool` | `not extracted` | `get` | `read-only` | Read-only is showing original state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | `get` | `read-only` | Read-only is simulated state exposed by the component. |
| `Phase` | `PiiRedactionPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `Reply` | `string?` | `not extracted` | `get` | `read-only` | Read-only reply state exposed by the component. |
| `SafePrompt` | `string?` | `not extracted` | `get` | `read-only` | Read-only safe prompt state exposed by the component. |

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

### `PiiEntity` (record)

Redacted entity mapping an original sensitive value to its numbered placeholder token.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `` | Structured data supplied by the consuming application. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Token` | `string` | `` | Colored numbered placeholder pills such as `[EMAIL_1]` (official TKCode.Arc default). |
| `PromptStart` | `int` | `` | Numeric value supplied by the consuming application. |
| `Placeholder` | `string` | `` | Text data supplied by the consuming application. |
| `PromptEnd` | `int` | `` | Numeric value supplied by the consuming application. |

### `PiiMaskStyle` (enum)

Visual masking style for redacted spans in PiiRedaction.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Token` | `` | `0` | Colored numbered placeholder pills such as `[EMAIL_1]` (official TKCode.Arc default). |
| `BlackBar` | `` | `1` | Animated redaction black-bar / `[REDACTED]` wipe-over mask. |

### `PiiMatch` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `` | Structured data supplied by the consuming application. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |

### `PiiRedactionLabels` (class)

Every word a PiiRedaction shows or announces, in English by default (1:1 port of official `TKCode.Arc.PiiRedactionLabels`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The card's title and the guard node of the flow. |
| `CardName` | `string` | `` | The card's accessible name. |
| `Simulated` | `string` | `` | The tag beside the title while the reply is simulated. |
| `SimulatedNotice` | `string` | `` | Added to the announcement of a simulated reply. |
| `Message` | `string` | `` | The message section's label before a scan. |
| `SafePrompt` | `string` | `` | The message section's label while it shows the safe prompt. |
| `Original` | `string` | `` | The message section's label while it shows the original message after a scan. |
| `Placeholder` | `string` | `` | The placeholder of the empty message field. |
| `ShowOriginal` | `string` | `` | The label of the switch that flips between the safe prompt and the original. |
| `Name` | `string` | `` | The type cells' names. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Phone` | `string` | `` | Text data supplied by the consuming application. |
| `Card` | `string` | `` | Text data supplied by the consuming application. |
| `Ssn` | `string` | `` | Text data supplied by the consuming application. |
| `ApiKey` | `string` | `` | Text data supplied by the consuming application. |
| `IpAddress` | `string` | `` | Text data supplied by the consuming application. |
| `NotChecked` | `string` | `` | A type cell before a scan. |
| `Checking` | `string` | `` | A type cell while the scan runs. |
| `NoneFound` | `string` | `` | A type cell with nothing of its type. |
| `FilterOff` | `string` | `` | A type cell whose category filter has been disabled. |
| `Tokens` | `Func<IReadOnlyList<string>, string>` | `` | A type cell's value from its tokens: "EMAIL_1", or "EMAIL_1 +1" when there are more. |
| `MaskedBadge` | `Func<int, string>` | `` | The rolling badge suffix next to the title. |
| `MarkName` | `Func<string, string, string>` | `` | The name of a mark in the original message, from the type's name and its token. |
| `You` | `string` | `` | The person's node of the flow. |
| `Model` | `string` | `` | The model's step on the flow when no model name is given. |
| `ReplyPlaceholder` | `string` | `` | The reply section's text before a reply arrives. |
| `Scan` | `string` | `` | The primary action before a scan. |
| `Stop` | `string` | `` | The primary action while something runs. |
| `Send` | `string` | `` | The primary action once the message is redacted. |
| `RunAgain` | `string` | `` | The primary action once the reply is restored. |
| `Retry` | `string` | `` | The primary action after a failure. |
| `Reset` | `string` | `` | The button that returns to the editable message. |
| `Copy` | `string` | `` | Copy redacted prompt button labels. |
| `Copied` | `string` | `` | Text data supplied by the consuming application. |
| `Ready` | `string` | `` | The status before a scan. |
| `Scanning` | `string` | `` | The status while scanning. |
| `Redacted` | `Func<int, string>` | `` | The status once redacted, from the number of entities. |
| `NothingFound` | `string` | `` | The status once a scan found nothing. |
| `Sending` | `string` | `` | The status while the safe prompt travels to the model. |
| `Thinking` | `Func<string, string>` | `` | The status while the model works, from its name. |
| `Streaming` | `Func<string, string>` | `` | The status while the reply streams in, from the model's name. |
| `Restoring` | `string` | `` | The status while the values are put back. |
| `Done` | `string` | `` | The status once the reply is restored. |
| `ScanStopped` | `string?` | `` | Optional status when a scan is cancelled before a safe prompt exists. |
| `Stopped` | `string` | `` | The status after Stop. |
| `Failed` | `string` | `` | The status of a failure without a message of its own. |

### `PiiRedactionPhase` (enum)

Workflow stage of PiiRedaction.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `` | `0` | Nothing has run: the message can be edited and Scan starts. |
| `Idle` | `` | `0` | Alias for Ready matching official `TKCode.Arc.PiiRedactionPhase.Idle`. |
| `Scanning` | `` | `1` | The detector runs and each entity is marked in turn. |
| `Redacted` | `` | `2` | The message is redacted: the safe prompt shows and Send starts. |
| `Replied` | `` | `3` | The reply is restored for the person. |
| `Done` | `` | `3` | Alias for Replied matching official `TKCode.Arc.PiiRedactionPhase.Done`. |
| `Sending` | `` | `4` | The safe prompt travels from the person through the guard to the model. |
| `Thinking` | `` | `5` | The model is working on the reply. |
| `Streaming` | `` | `6` | The reply streams in with its placeholders. |
| `Restoring` | `` | `7` | The guard puts the original values back into the reply. |
| `Error` | `` | `8` | The detector or the model failed; Retry runs the failed step again. |

### `PiiRedactionResult` (record)

Result of redacting a prompt.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SafePrompt` | `string` | `` | Text data supplied by the consuming application. |
| `Entities` | `IReadOnlyList<PiiEntity>` | `` | Collection data supplied by the consuming application. |
| `Prompt` | `string` | `` | Text data supplied by the consuming application. |

### `PiiRedactionSimulation` (class)

A conversation a PiiRedaction plays without a live model (1:1 port of official `TKCode.Arc.PiiRedactionSimulation`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Message` | `string?` | `` | The message to check. |
| `Names` | `IReadOnlyList<string>?` | `` | Names the built-in detector always flags when the card has no Names. |
| `ModelName` | `string?` | `` | The model the safe prompt goes to when the card has no ModelName. |
| `Reply` | `string?` | `` | The model's reply to Message, with placeholders such as `[NAME_1]` that the guard restores. Null, or an edited message, gets a deterministic stand-in reply. |

### `PiiReplyRestoredInfo` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Raw` | `string` | `` | Text data supplied by the consuming application. |
| `Restored` | `string` | `` | Text data supplied by the consuming application. |
| `IsSimulated` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Privacy-preserving AI guardrail &amp; PII redaction workbench (1:1 port of official `TKCode.Arc.PiiRedaction`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Zero-reflection `[GeneratedRegex]` PiiRedactor detecting names (explicit + introductions), emails, phone numbers, Luhn-valid payment cards, SSNs, API keys, and IPv4 addresses. Interactive category filter cells (`Name`, `Email`, `Phone`, `Card`, plus `SSN`, `API Key`, `IP`) that toggle detection per category in place with rolling redacted-count badge. Staggered 120 ms scan mark tinting, colored `[TOKEN]` pills or animated black-bar / `[REDACTED]` wipe-over, crossfading `Show original` switch, and click-to-temporarily-peek individual redacted spans. 3-node `You → PII guard → Model` flow strip with 460 ms ease-in-out travelling dots, 3–6 word chunked streaming reply with 160 ms per-chunk fades, and local value restoration with colored mark highlights. Copy redacted prompt → Check spring morph, AutoPlay loop, Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Staggered 120 ms scan mark tinting, colored `[TOKEN]` pills or animated black-bar / `[REDACTED]` wipe-over, crossfading `Show original` switch, and click-to-temporarily-peek individual redacted spans.
- 3-node `You → PII guard → Model` flow strip with 460 ms ease-in-out travelling dots, 3–6 word chunked streaming reply with 160 ms per-chunk fades, and local value restoration with colored mark highlights.
- Copy redacted prompt → Check spring morph, AutoPlay loop, Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Scan a duplicate charge, send the safe prompt to the simulated model and restore the customer's details locally.

````csharp
new PiiRedaction
{
    Simulation = PiiRedactionSimulation.CreateDuplicateCharge(),
    Labels = PiiRedactionLabels.DuplicateCharge,
    AutoPlay = true,
    ShowCopyButton = false,
};
````

### Security Incident & Black-Bar Wipe

Detects leaked API keys, IPv4 addresses, and US SSNs alongside names and emails, masking them with an animated black-bar [REDACTED] wipe-over while preserving local reply restoration.

````csharp
new PiiRedaction
{
    Simulation = PiiRedactionSimulation.CreateSecurityIncident(),
    ModelName = "GPT-5",
    MaskStyle = PiiMaskStyle.BlackBar,
    ShowExtendedCategories = true,
};
````

### AutoPlay Guardrail Loop

Plays the complete Scan → Send → Stream → Restore → Reset guardrail sequence on a continuous loop under Full motion until the reader interacts.

````csharp
new PiiRedaction
{
    Simulation = PiiRedactionSimulation.CreateDefault(),
    AutoPlay = true,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/PiiRedaction.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
