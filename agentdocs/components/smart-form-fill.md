# Smart form fill

> AI auto-fill preview populating structured form fields.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.SmartFormFill`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/smart-form-fill
- Canonical markdown: https://awaui.com/arc/components/smart-form-fill.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need AI auto-fill preview populating structured form fields.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new SmartFormFill
{
    Simulation = SmartFormFillSimulation.CreateDefault(),
    AutoPlay = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Loops paste, fill, review, undo, and clear until user interaction. |
| `Description` | `string` | `"Paste a signature or notes..."` | `set` | `configuration` | Subtitle under the title; empty hides it. |
| `Labels` | `SmartFormFillLabels` | `SmartFormFillLabels.Default` | `set` | `configuration` | Localization strings and formatters. |
| `LayoutOverride` | `SmartFormFillLayout?` | `null` | `set` | `configuration` | Overrides responsive layout (SideBySide, Stacked, SingleColumn). |
| `ModelMark` | `SvgDocument?` | `null` | `set` | `configuration` | Model icon shown beside ModelName (defaults to Sparkles). |
| `ModelName` | `string?` | `"Claude Sonnet 4"` | `set` | `configuration` | Model name shown beside the paste well. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides theme motion level (Full, Reduced, Off). |
| `ReviewThreshold` | `double` | `0.80` | `set` | `configuration` | Confidence threshold below which a field asks for review and blocks Save. |
| `Simulation` | `SmartFormFillSimulation?` | `null` | `set` | `configuration` | Built-in simulation preset played when no extractor is wired. |
| `SubmitLabel` | `string` | `"Save contact"` | `set` | `configuration` | Primary action button label. |
| `Text` | `string?` | `null` | `set` | `configuration` | Optional initial source text. |
| `Title` | `string` | `"New contact"` | `set` | `configuration` | Card title (falls back to Simulation.Title when not explicitly set). |
| `DefaultValues` | `IReadOnlyDictionary<string, string>?` | `null` | `set` | `data` | Optional starting field values keyed by field id. |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `ContactFields()` | `set` | `data` | Form field schema with Kind, Placeholder, and FullSpan. |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `DefaultContactSamples()` | `set` | `data` | Sample paste snippets shown as pills and cycled by Try sample. |
| `ExtractAsync` | `Func<string, CancellationToken, Task<SmartFormFillResult>>?` | `null` | `set` | `callback` | Async extractor with cancellation support (Stop/Escape cancels). |
| `Extractor` | `Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>?` | `null` | `set` | `callback` | Synchronous extractor callback. |
| `OnFilled` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | `set` | `callback` | Fired when extraction completes. |
| `OnFilledDetailed` | `Action<SmartFormFillResult, int, int>?` | `null` | `set` | `callback` | Detailed fill callback matching `TKCode.Arc.SmartFormFillFilledEventArgs`. |
| `OnReady` | `Action<SmartFormFill>?` | `null` | `set` | `callback` | Invoked once mounted with this component instance for imperative control. |
| `OnSubmitted` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | `set` | `callback` | Fired when the form is saved. |
| `OnUndone` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | `set` | `callback` | Fired after Undo restores prior values. |
| `OnValuesChanged` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | `set` | `callback` | Invoked whenever field values change (typed, filled, undone, or cleared). |
| `SubmitAsyncHandler` | `Func<IReadOnlyDictionary<string, string>, Task>?` | `null` | `set` | `callback` | Optional async submit handler (1:1 with `TKCode.Arc.SmartFormFill.Submit`). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `CurrentText` | `string` | `not extracted` | `get` | `read-only` | Read-only current text state exposed by the component. |
| `Phase` | `SmartFormFillPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `ReviewCount` | `int` | `not extracted` | `get` | `read-only` | Read-only review count state exposed by the component. |
| `ShowingSource` | `bool` | `not extracted` | `get` | `read-only` | Read-only showing source state exposed by the component. |
| `StatusText` | `string` | `not extracted` | `get` | `read-only` | Read-only status text state exposed by the component. |
| `Values` | `IReadOnlyDictionary<string, string>` | `not extracted` | `get` | `read-only` | Read-only values state exposed by the component. |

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

### `SmartFormFillField` (record)

Field schema entry for SmartFormFill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Kind` | `SmartFormFillFieldKind` | `` | Structured data supplied by the consuming application. |
| `Placeholder` | `string?` | `` | Text data supplied by the consuming application. |
| `FullSpan` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Span` | `SmartFormFillSpan` | `` | Structured data supplied by the consuming application. |

### `SmartFormFillFieldKind` (enum)

Semantic kind of a field inside SmartFormFill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` | Plain text (a name, a job title, an address). |
| `Email` | `` | `1` | An email address. |
| `Phone` | `` | `2` | A phone number. |
| `Url` | `` | `3` | A web address. |
| `Company` | `` | `4` | A company name, with its logo (or a monogram) at the start of the input. |

### `SmartFormFillLabels` (class)

Every visible word and screen-reader string SmartFormFill displays or announces, matching official `TKCode.Arc.SmartFormFillLabels` 1:1.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PasteHeading` | `string` | `` | The heading of the paste well. |
| `PastePlaceholder` | `string` | `` | The hint in the empty paste area. |
| `PastedText` | `string` | `` | The accessible name of the paste area and of the pasted text view. |
| `ReadBy` | `Func<string, string>` | `` | The model chip beside the paste well: "Read by" and the name (empty without one). |
| `TrySample` | `string` | `` | The button that pastes the next sample. |
| `TrySampleNamed` | `Func<string, string>` | `` | The accessible name of Try sample, from the sample's label: "Try sample: Email signature". |
| `Fill` | `string` | `` | The button that reads the text. |
| `Stop` | `string` | `` | The button that stops a read. |
| `EditText` | `string` | `` | The button that returns from the pasted text view to the paste area. |
| `Undo` | `string` | `` | The Undo button. |
| `Reset` | `string` | `` | The Reset button. |
| `Review` | `string` | `` | The badge of a field that asks for review. |
| `Checked` | `string` | `` | The badge of a field the user confirmed. |
| `Edited` | `string` | `` | The badge of a filled field the user changed. |
| `Confidence` | `Func<double, string>` | `` | The badge of a confident field, from the confidence 0 to 1: "94%". |
| `CheckField` | `Func<string, string>` | `` | The accessible name of a field's check button: "Mark Phone as checked". |
| `ClearField` | `Func<string, string>` | `` | The accessible name of a field's clear button: "Clear Phone". |
| `ConfidenceDescription` | `Func<double, string>` | `` | The input's description for a confident field: "Filled by AI, 94% confident". |
| `ReviewDescription` | `Func<double, string, string>` | `` | The input's description for a field that needs review. |
| `ReviewNote` | `string` | `` | The note under a field that needs review when the reader gave no reason. |
| `Ready` | `string` | `` | The status before anything was read. |
| `Reading` | `Func<string, string>` | `` | The status while reading: "Reading with Claude Sonnet 4", or "Reading" without a model name. |
| `Filling` | `string` | `` | The status while values flow in. |
| `Filled` | `Func<int, int, string>` | `` | The status after a read: "Filled 6 fields, 1 to review". |
| `AllChecked` | `string` | `` | The status once every field that asked for review was checked or edited. |
| `CheckedField` | `Func<string, int, string>` | `` | The status when a field was checked and others still ask for review. |
| `NothingFound` | `string` | `` | The status when a read found nothing. |
| `Stopped` | `string` | `` | The status after Stop or Escape during a read. |
| `ReadFailed` | `string` | `` | The status when the read failed. |
| `Undone` | `string` | `` | The status after Undo. |
| `SaveBlocked` | `Func<int, string>` | `` | The status when Save is pressed while fields still need review. |
| `Saving` | `string` | `` | The status while saving. |
| `Saved` | `string` | `` | The status after a save. |
| `SaveFailed` | `string` | `` | The status when the save failed. |
| `Simulated` | `string` | `` | Appended to the live announcement when the built-in simulated reader ran. |

### `SmartFormFillLayout` (enum)

Responsive container layout of SmartFormFill matching official container query breakpoints.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SideBySide` | `` | `0` | Content width &gt;= 720 px: paste well left (5*), form grid right (7*). |
| `Stacked` | `` | `1` | 440 px &lt;= content width &lt; 720 px: paste well stacked on top of 2-column form grid. |
| `SingleColumn` | `` | `2` | Content width &lt; 440 px: paste well stacked on top of 1-column form grid, footer stacked. |

### `SmartFormFillPhase` (enum)

Execution phase of SmartFormFill (1:1 with official `TKCode.Arc.SmartFormFillPhase`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Waiting for text; the form can be typed in. |
| `Reading` | `` | `1` | The pasted text is being read; Stop or Escape cancels and nothing changes. |
| `Filling` | `` | `2` | The read values are flowing into the fields one by one. |
| `Filled` | `` | `3` | A read has filled the form; low-confidence fields may ask for review and Undo can restore the old values. |
| `Saving` | `` | `4` | The form is being saved. |
| `Saved` | `` | `5` | The form was saved. |
| `Failed` | `` | `6` | A read or a save failed; the status says which. |

### `SmartFormFillResult` (class)

Result of one extraction pass: a SmartFormFillValue per field id. Fields omitted from the result keep their existing values.

### `SmartFormFillSample` (record)

Preset unstructured text snippet users can load into SmartFormFill.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Text` | `string` | `` | Plain text (a name, a job title, an address). |
| `Extracted` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `` | Collection data supplied by the consuming application. |
| `Result` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `` | Collection data supplied by the consuming application. |

### `SmartFormFillSimulation` (class)

Simulation preset for SmartFormFill when no external extractor is wired: supplies the samples behind Try sample (each with known extracted values and source substrings), optional custom fields, and the model name shown beside the paste well. Ported 1:1 from official `TKCode.Arc.SmartFormFillSimulation`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `` | The texts behind Try sample / sample pills, cycled in order. |
| `ModelName` | `string?` | `` | The model named beside the paste area when ModelName is unset. |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `` | Optional field schema override for this simulation preset. |
| `Title` | `string?` | `` | Optional card title for this preset. |
| `Description` | `string?` | `` | Optional card description for this preset. |
| `SubmitLabel` | `string?` | `` | Optional primary action label for this preset. |

### `SmartFormFillSpan` (enum)

How much of a form row a SmartFormFillField takes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Half` | `` | `0` | Half the row; two half fields share a row. Under 440 px every field takes the full row. |
| `Full` | `` | `1` | The full row. |

### `SmartFormFillValue` (record)

Extracted field value with confidence score, optional review note, and optional source substring that highlights in the pasted text view.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Confidence` | `double` | `` | Numeric value supplied by the consuming application. |
| `Note` | `string?` | `` | Text data supplied by the consuming application. |
| `Source` | `string?` | `` | Text data supplied by the consuming application. |
| `ClampedConfidence` | `double` | `` | Numeric value supplied by the consuming application. |

## Implementation notes

1:1 fidelity rebuild of official `TKCode.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide &ge;720 px, Stacked &lt;720 px, SingleColumn &lt;440 px), and footer with animated status &amp; Undo / Reset / Submit actions. Staggered 140 ms field population with 900 ms accent arrival tint breath, 6 px confidence/review/checked/edited badges, company monogram logo slot, warning ring + review note + one-click Check confirmation, inline editing, per-field clear, and Undo snapshot restoration. Retained DrawingSurface rendering + imperative `SetValue`/`SetStyleOverride`/`SetAttributeOverride` driven by a unified UIClock frame loop so BuildCount stays strictly constant across 150+ animation frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- 1:1 fidelity rebuild of official `TKCode.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide &ge;720 px, Stacked &lt;720 px, SingleColumn &lt;440 px), and footer with animated status &amp; Undo / Reset / Submit actions.
- Retained DrawingSurface rendering + imperative `SetValue`/`SetStyleOverride`/`SetAttributeOverride` driven by a unified UIClock frame loop so BuildCount stays strictly constant across 150+ animation frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- 1:1 fidelity rebuild of official `TKCode.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide &ge;720 px, Stacked &lt;720 px, SingleColumn &lt;440 px), and footer with animated status &amp; Undo / Reset / Submit actions.

## Performance

- 1:1 fidelity rebuild of official `TKCode.Arc.SmartFormFill` engineered for extreme performance (0 per-frame DOM rebuilds, 0 idle timers when settled/unmounted, NativeAOT-safe): Paste-to-fill AI form card with sample pills, editable paste well, highlighted source view (`DecoratedTextBlock` parity), 2-column responsive form grid (SideBySide &ge;720 px, Stacked &lt;720 px, SingleColumn &lt;440 px), and footer with animated status &amp; Undo / Reset / Submit actions.
- Retained DrawingSurface rendering + imperative `SetValue`/`SetStyleOverride`/`SetAttributeOverride` driven by a unified UIClock frame loop so BuildCount stays strictly constant across 150+ animation frames, with Light/Dark OKLCH palette and Full/Reduced/Off motion compliance.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Paste-to-fill AI contact card

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with strictly 0 per-frame DOM rebuilds: paste an email signature, CRM handoff note, or forwarded intro; AI reads it with a shimmering scanline, populates fields staggered 140 ms apart with 900 ms accent tint breaths, highlights each field's source range on hover/focus, and holds Save until low-confidence fields are checked or edited.

````csharp
new SmartFormFill
{
    Simulation = SmartFormFillSimulation.CreateDefault(),
    AutoPlay = true,
};
````

### Invoice & billing extraction

Custom field schemas work seamlessly with the same extraction, confidence review, and source highlight pipeline. Click any sample pill or paste your own text and press Fill (or Cmd/Ctrl+Enter).

````csharp
new SmartFormFill
{
    Simulation = SmartFormFillSimulation.CreateInvoice(),
    AutoPlay = false,
};
````

### Stacked & narrow responsive layouts

Below 720 px content width the paste well stacks above the 2-column form grid; below 440 px every field spans full width and the footer stacks cleanly.

````csharp
new SmartFormFill { LayoutOverride = SmartFormFillLayout.Stacked };
new SmartFormFill { LayoutOverride = SmartFormFillLayout.SingleColumn };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/SmartFormFill.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
