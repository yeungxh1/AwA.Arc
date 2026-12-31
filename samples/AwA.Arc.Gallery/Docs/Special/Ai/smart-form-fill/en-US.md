---
title: "Smart form fill"
summary: "A paste-to-fill AI form card: users paste an email signature, invoice, or messy notes, AI populates fields sequentially with confidence dots and highlighted source spans, low-confidence guesses flag for review, and Undo restores prior values."
---

<Demo name="Paste-to-fill AI contact card" />

## When to use

`SmartFormFill` turns unstructured pasted text into a verified form record. Users paste an email signature, forwarded message, invoice snippet, or call notes into the paste well; AI extracts structured fields (`SmartFormFillResult`) and populates each input sequentially (`140 ms` stagger) with a confidence dot and arrival breath tint. Meanwhile, the paste area switches into an interactive source view that lights up the exact text substring each field came from on fill, hover, or focus. Values below `ReviewThreshold` (`0.80`) show a warning ring, review note, and one-click Check button—blocking save until verified—while `Undo` restores prior field values cleanly.

- **Contact, lead, or CRM creation** from email signatures, LinkedIn bios, or call transcripts.
- **Invoice, billing, or shipping extraction** from unstructured emails or purchase orders via custom `Fields`.
- **AI-assisted data entry requiring human sign-off** where confidence scores, source provenance, and undoable fills matter.

## When not to use

- **Plain manual form entry** with no unstructured text source: compose [Input](/arc/input) and [Textarea](/arc/textarea) directly.
- **Long multi-page wizards**: use [Multi-step form](/arc/multi-step-form) and embed `SmartFormFill` on a single intake step.
- **Multi-document OCR / PDF table extraction**: use [Document extraction](/arc/document-extraction).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and writing controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Wire `ExtractAsync` (or synchronous `Extractor`) to map pasted text into a `SmartFormFillResult` keyed by field `Id`—each `SmartFormFillValue(Value, Confidence, Note, Source)` specifies the value, confidence in `[0, 1]`, optional review reason, and exact source substring to highlight. Fields omitted from the result retain their existing values. Wire `SubmitAsyncHandler` (or `OnSubmitted`) to save once all review flags are cleared.

```xml
@using AwA.Arc.Special.Ai

<SmartFormFill Title="New contact"
               Description="Paste a signature or notes. AI fills each field and shows where it found it."
               SubmitLabel="Save contact"
               ReviewThreshold="0.80"
               ExtractAsync="@ExtractContactAsync"
               SubmitAsyncHandler="@SaveContactAsync"
               OnFilled="@(values => TrackFill(values.Count))" />
```

```csharp
var form = new SmartFormFill
{
    Title = "New contact",
    ReviewThreshold = 0.80,
    ModelName = "Claude Sonnet 4",
    ExtractAsync = async (text, ct) =>
    {
        var extracted = await extractorClient.ExtractContactAsync(text, ct);
        var result = new SmartFormFillResult();
        foreach (var item in extracted.Fields)
        {
            result[item.Id] = new SmartFormFillValue(
                Value: item.Value,
                Confidence: item.Confidence,
                Note: item.Note,
                Source: item.Source);
        }
        return result;
    },
    SubmitAsyncHandler = values => crmApi.SaveContactAsync(values),
    OnFilledDetailed = (result, filled, review) => analytics.Track("smart_fill", filled, review),
    OnValuesChanged = values => draftStore.Save(values),
};
```

### Anatomy

1. The header shows `Title` and an optional `Description`.
2. Paste a message or press `Cmd/Ctrl + Enter` to extract it. `Try sample` cycles through two contact messages. During the fill, each field highlights its source. Focus or hover a field to find that passage again. `Edit text` restores the editor.
3. The form uses two columns where space permits and a single column on narrow screens. Each field shows its confidence or review state. Confirm a flagged value with its check button or edit it before saving.
4. The footer reports progress and pending reviews. `Undo` restores the previous fields and makes the pasted message editable. `ShowAdditionalActions` also exposes sample buttons, individual clear buttons and `Reset`.

### Invoice & billing extraction

Supply custom `Fields` and `Samples` (or a `SmartFormFillSimulation`) for domain schemas such as invoice and billing extraction. Click any sample pill or paste text and press `Fill` (or `Cmd/Ctrl + Enter`) to verify extraction, confidence review, and cross-card source highlights.

<Demo name="Invoice & billing extraction" />

### Stacked & narrow responsive layouts

`SmartFormFill` measures its own content width (or honors `LayoutOverride`): at `>= 720 px` it renders `SideBySide` (`5*` paste well left, `7*` form grid right); below `720 px` it switches to `Stacked` (paste well above a 2-column form grid); below `440 px` it becomes `SingleColumn` (full-width fields and stacked footer), holding cleanly down to `360 px` with zero horizontal scroll.

<Demo name="Stacked & narrow responsive layouts" />

### Simulation, localization, and design tokens

When no external extractor is wired, `SmartFormFill` uses `Simulation` samples (falling back to a deterministic rule-based parser for arbitrary pasted text) and announces simulated mode. Set `AutoPlay="false"` in production UI. Replace `Labels` with a `SmartFormFillLabels` instance to localize every heading, badge, button, and aria description.

`SmartFormFill` honors `Class` and `Rest`, drawing its retained surfaces against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

All staggered field fills, arrival tints, source highlights, badges, and status transitions run on one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Sequential field fill | 140 ms stagger in form order, 200 ms fade + 900 ms accent tint breath | All at once, no tint | Instant snap |
| Source highlight on fill / hover / focus | Highlight tint intensifies over 160 ms | Same 160 ms tint | Instant snap |
| Badges, company logo, and status | 100 ms out / 160 ms in + 2 px rise | Short crossfade | Instant snap |
| Reading label & review ring | Calm shimmer & 160 ms warning ring fade | Static label, instant ring | Static label, instant ring |
| AutoPlay loop | Loops paste → fill → review → undo → clear while visible | Disabled | Disabled |

## Accessibility and keyboard

- **Confidence & review descriptions**: filled inputs expose `aria-description` reporting exact confidence (`"Filled by AI, 94% confident"`) or review reason; each check button is named for its field (`"Mark Phone as checked"`), and attempting to save with unresolved guesses focuses the first remaining review field.
- **Polite live announcements**: the footer status exposes `aria-live="polite"` to announce reading, filled/review counts, field confirmations, undo, and save results.
- **Keyboard-triggered source highlights**: focusing any filled input highlights its matching source substring identically to hovering, so cause and effect never depend on a pointer.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through the paste area / source view, `Try sample`, `Fill`, every form input, per-field Check/Clear buttons, `Undo`, `Reset`, and Save. |
| `Cmd/Ctrl + V` | Pastes into the paste area and starts reading immediately. |
| `Cmd/Ctrl + Enter` | Reads typed text in the paste area. |
| `Escape` | Cancels an in-flight read (`Stop`) cleanly without altering existing field values. |
| `Enter` / `Space` | Activates the focused button (`Fill`, `Stop`, `Check`, `Undo`, `Reset`, or Save). |

## API reference

Public properties and callbacks on `SmartFormFill`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Loops paste, fill, review, undo, and clear until user interaction (`null` enables only when `Simulation` plays without an extractor). |
| `Description` | `string` | `"Paste a signature or notes..."` | Subtitle under `Title`; empty hides it. |
| `Labels` | `SmartFormFillLabels` | `Default` | Localization strings, formatters, and aria descriptions. |
| `LayoutOverride` | `SmartFormFillLayout?` | `null` | Overrides automatic responsive layout (`SideBySide`, `Stacked`, `SingleColumn`). |
| `ModelMark` | `SvgDocument?` | `null` | Optional 24 × 24 model icon beside `ModelName` (defaults to `Sparkles`). |
| `ModelName` | `string?` | `"Claude Sonnet 4"` | Model name credited beside the paste well. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme `MotionLevel` (`Full`, `Reduced`, `Off`). |
| `PastePlaceholder` | `string?` | `null` | Replaces the paste hint and the example text. |
| `ShowAdditionalActions` | `bool?` | `null` | Shows sample buttons, per-field clear buttons and Reset. When unset, these actions appear only without a simulation. |
| `ReviewThreshold` | `double` | `0.80` | Confidence threshold below which a field flags `Review` and blocks Save until confirmed or edited. |
| `Simulation` | `SmartFormFillSimulation?` | `null` | Built-in simulation preset played when no extractor is wired. |
| `SubmitLabel` | `string` | `"Save contact"` | Primary submit button label. |
| `Text` | `string?` | `null` | Optional initial source text placed in the paste well. |
| `Title` | `string` | `"New contact"` | Card heading (falls back to `Simulation.Title` when unset). |
| `DefaultValues` | `IReadOnlyDictionary<string, string>?` | `null` | Optional starting field values keyed by field `Id`. |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `ContactFields` | Form field schema defining `Id`, `Label`, `Kind`, `Placeholder`, and `Span`. |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `DefaultContactSamples` | Sample paste snippets shown as pills and cycled by `Try sample`. |
| `ExtractAsync` | `Func<string, CancellationToken, Task<SmartFormFillResult>>?` | `null` | Async extractor callback honoring `CancellationToken` (cancelled on `Stop` / `Escape`). |
| `Extractor` | `Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>?` | `null` | Synchronous extractor callback returning values keyed by field `Id`. |
| `OnFilled` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Fired when extraction finishes with the updated field values snapshot. |
| `OnFilledDetailed` | `Action<SmartFormFillResult, int, int>?` | `null` | Detailed fill callback receiving `(result, filledCount, reviewCount)`. |
| `OnReady` | `Action<SmartFormFill>?` | `null` | Invoked once mounted with this component instance. |
| `OnSubmitted` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Fired when the form is saved. |
| `OnUndone` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Fired after `Undo` restores prior values. |
| `OnValuesChanged` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | Invoked whenever field values change (typed, filled, undone, or cleared). |
| `SubmitAsyncHandler` | `Func<IReadOnlyDictionary<string, string>, Task>?` | `null` | Optional async submit handler displaying saving state while awaiting. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `""` | Read-only latest polite live-region announcement. |
| `CanUndo` | `bool` | `false` | Read-only flag indicating whether an Undo snapshot is available. |
| `CurrentText` | `string` | `""` | Read-only current text in the paste well or source view. |
| `Phase` | `SmartFormFillPhase` | `Idle` | Read-only current workflow phase. |
| `ReviewCount` | `int` | `0` | Read-only count of fields currently awaiting review. |
| `ShowingSource` | `bool` | `false` | Read-only flag indicating whether the highlighted source view is active. |
| `StatusText` | `string` | `""` | Read-only footer status line text. |
| `Values` | `IReadOnlyDictionary<string, string>` | `Empty` | Read-only snapshot of all current field values keyed by field `Id`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 140 ms sequential field fills, arrival tints, highlight fades, and crossfades. |
| `Reduced` | `1` | Reduced motion: fields populate at once with short crossfades and no arrival tint. |
| `Off` | `2` | Motion disabled: fills, badges, highlights, and status changes snap immediately. |

### `SmartFormFillField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique field identifier matching keys in `SmartFormFillResult` and `Values`. |
| `Label` | `string` | `—` | Visible form label above the field input. |
| `Kind` | `SmartFormFillFieldKind` | `—` | Semantic field kind (`Text`, `Email`, `Phone`, `Url`, `Company`). |
| `Placeholder` | `string?` | `—` | Optional placeholder displayed when the field is empty. |
| `FullSpan` | `bool` | `—` | Legacy boolean shortcut indicating full-row span (`Span.Full`). |
| `Span` | `SmartFormFillSpan` | `—` | Grid column span (`Half` or `Full`). |

### `SmartFormFillFieldKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | General plain text (name, title, address, invoice number). |
| `Email` | `1` | Email address field. |
| `Phone` | `2` | Phone number field. |
| `Url` | `3` | Web URL field. |
| `Company` | `4` | Company or vendor name displaying a leading monogram/logo slot. |

### `SmartFormFillLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PasteHeading` | `string` | `—` | Heading above the paste well. |
| `PastePlaceholder` | `string` | `—` | Placeholder hint inside the empty paste area. |
| `PastedText` | `string` | `—` | Accessible name of the paste area and highlighted source view. |
| `ReadBy` | `Func<string, string>` | `—` | Model badge formatter beside the paste well (`"Read by Claude Sonnet 4"`). |
| `TrySample` | `string` | `—` | Button label cycling through preset samples. |
| `TrySampleNamed` | `Func<string, string>` | `—` | Accessible name formatter for `Try sample` (`"Try sample: Email signature"`). |
| `Fill` | `string` | `—` | Button label starting AI extraction. |
| `Stop` | `string` | `—` | Button label cancelling an in-flight extraction. |
| `EditText` | `string` | `—` | Button label returning from highlighted source view to editable paste area. |
| `Undo` | `string` | `—` | Undo button label restoring pre-fill values. |
| `Reset` | `string` | `—` | Reset button label clearing pasted text and fields. |
| `Review` | `string` | `—` | Badge label on fields below `ReviewThreshold`. |
| `Checked` | `string` | `—` | Badge label after a user confirms a flagged field. |
| `Edited` | `string` | `—` | Badge label after a user manually edits an AI-filled field. |
| `Confidence` | `Func<double, string>` | `—` | Badge formatter for confident fields (`"94%"`). |
| `CheckField` | `Func<string, string>` | `—` | Accessible name formatter for a field's Check button (`"Mark Phone as checked"`). |
| `ClearField` | `Func<string, string>` | `—` | Accessible name formatter for a field's Clear button (`"Clear Phone"`). |
| `ConfidenceDescription` | `Func<double, string>` | `—` | `aria-description` formatter for confident fields (`"Filled by AI, 94% confident"`). |
| `ReviewDescription` | `Func<double, string, string>` | `—` | `aria-description` formatter for fields requiring review. |
| `ReviewNote` | `string` | `—` | Fallback review note shown when `SmartFormFillValue.Note` is `null`. |

### `SmartFormFillLayout` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `SideBySide` | `0` | Content width `>= 720 px`: paste well left (`5*`), 2-column form grid right (`7*`). |
| `Stacked` | `1` | `440 px <=` content width `< 720 px`: paste well stacked over 2-column form grid. |
| `SingleColumn` | `2` | Content width `< 440 px`: paste well over 1-column form grid with stacked footer. |

### `SmartFormFillPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting for pasted text; form inputs remain manually editable. |
| `Reading` | `1` | Extraction is in flight; `Stop` or `Escape` cancels without modifying fields. |
| `Filling` | `2` | Extracted values are animating into fields sequentially. |
| `Filled` | `3` | Extraction completed; low-confidence fields may request review and `Undo` is active. |
| `Saving` | `4` | `SubmitAsyncHandler` is currently running. |
| `Saved` | `5` | Form submission completed successfully. |
| `Failed` | `6` | Extraction or save failed; footer status displays the failure reason. |

### `SmartFormFillResult` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `ICollection<string>` | `—` | Field IDs populated in this extraction result (`Dictionary<string, SmartFormFillValue>`). |
| `Values` | `ICollection<SmartFormFillValue>` | `—` | Extracted field values with confidence, review note, and source substring. |
| `Count` | `int` | `—` | Number of extracted fields in the result dictionary. |

### `SmartFormFillSample` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable slug identifier for the sample snippet. |
| `Label` | `string` | `—` | Pill label displayed in the paste well. |
| `Text` | `string` | `—` | Unstructured sample text pasted when selected. |
| `Extracted` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `—` | Optional precomputed extraction values for simulated reads. |
| `Result` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `—` | Alias exposing `Extracted` for `SmartFormFillSimulation`. |

### `SmartFormFillSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `—` | Preset snippets cycled by sample pills and `Try sample`. |
| `Example` | `string?` | `null` | Example text beneath the hint in the empty editor. |
| `ModelName` | `string?` | `—` | Model name shown beside the paste well when `SmartFormFill.ModelName` is unset. |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `—` | Optional field schema override for this simulation preset. |
| `Title` | `string?` | `—` | Optional card title override for this preset. |
| `Description` | `string?` | `—` | Optional card subtitle override for this preset. |
| `SubmitLabel` | `string?` | `—` | Optional submit button label override for this preset. |

### `SmartFormFillSpan` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Half` | `0` | Occupies half of a 2-column row (automatically expands to full width below `440 px`). |
| `Full` | `1` | Spans the full row width across all breakpoints. |

### `SmartFormFillValue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Extracted string value placed into the target field. |
| `Confidence` | `double` | `—` | Extraction confidence score in `[0, 1]`; values below `ReviewThreshold` flag for review. |
| `Note` | `string?` | `—` | Optional explanation displayed under a low-confidence field. |
| `Source` | `string?` | `—` | Exact substring from the pasted text highlighted when filling, hovering, or focusing the field. |
| `ClampedConfidence` | `double` | `—` | Read-only confidence clamped safely to `[0, 1]`. |

## Related

- [Document extraction](/arc/document-extraction): Structured field extraction from uploaded files and multi-page documents.
- [Multi-step form](/arc/multi-step-form): Guided multi-page workflow when data entry spans several steps.
- [Input](/arc/input): Single-line form input used for manual entry.
- [Textarea](/arc/textarea): Multiline text input for free-form notes.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and output card.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/SmartFormFill.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
