# Feedback morph

> Button morphing seamlessly into thumbs/rating feedback pill.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Loaders`
- Class: `AwA.Arc.Special.FeedbackMorph`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Motion`
- Gallery: https://awaui.com/arc/ai/feedback-morph
- Canonical markdown: https://awaui.com/arc/components/feedback-morph.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need button morphing seamlessly into thumbs/rating feedback pill.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new FeedbackMorph();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Align` | `FeedbackMorphAlign` | `FeedbackMorphAlign.Center` | `set` | `configuration` | Which horizontal point of the button the panel stays anchored to (Center by default). |
| `CaptionHint` | `string` | `"Tap the face closest to how you feel"` | `set` | `configuration` | The caption under the faces until one is hovered or picked. |
| `CloseLabel` | `string` | `"Close feedback form"` | `set` | `configuration` | The close button's accessible name. |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Whether pressing outside the open panel folds it (default true). |
| `EmptyHint` | `string` | `"Tap a face or add a few words"` | `set` | `configuration` | Shown beside the send button and announced when there is nothing to send yet. |
| `ErrorMessage` | `string` | `"Not sent. Please try once more."` | `set` | `configuration` | Shown beside the send button and announced when a send failed. |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Optional controlled/initial open state. |
| `Label` | `string` | `"Give feedback"` | `set` | `configuration` | The trigger button's text and accessible name. |
| `MaxLength` | `int` | `500` | `set` | `configuration` | The note's character limit (the status line counts down to it). |
| `Message` | `string?` | `null` | `set` | `configuration` | Optional initial/controlled note text. |
| `MoodsLabel` | `string` | `"Mood"` | `set` | `configuration` | The accessible name of the row of faces. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to ArcThemeManager). |
| `Placeholder` | `string` | `"Share what's on your mind"` | `set` | `configuration` | The note's prompt while no face is picked (a picked face shows its own Prompt). |
| `RemainingLabel` | `string` | `"left"` | `set` | `configuration` | The word after the remaining-characters count in the status line ("480 left"). |
| `ResetAfter` | `TimeSpan?` | `null` | `set` | `configuration` | How long the thank-you pill stays before folding back into the button (defaults to ResetAfterMs / 3200 ms). |
| `ResetAfterMs` | `int` | `3200` | `set` | `configuration` | Milliseconds version of ResetAfter for backwards compatibility (default 3200). |
| `SelectedMood` | `FeedbackMood?` | `null` | `set` | `configuration` | Optional initial/controlled picked mood. |
| `SendLabel` | `string` | `"Send"` | `set` | `configuration` | The send button's text. |
| `SendingLabel` | `string` | `"Sending"` | `set` | `configuration` | The send button's text while SubmitHandler runs, also announced. |
| `Side` | `FeedbackMorphSide` | `FeedbackMorphSide.Bottom` | `set` | `configuration` | Whether the panel grows down from the button (Bottom) or up (Top). |
| `SuccessLabel` | `string` | `"Got it, thank you for writing"` | `set` | `configuration` | The words of the thank-you pill, also announced after a successful send. |
| `Title` | `string` | `"How are we doing?"` | `set` | `configuration` | The question at the top of the panel; also the panel's accessible name. |
| `Moods` | `IReadOnlyList<FeedbackMood>?` | `null` | `set` | `data` | The mood scale, from unhappy to happy; null uses the five built-in faces. |
| `OnMessageChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the note text changes. |
| `OnOpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when open state toggles. |
| `OnReady` | `Action<FeedbackMorph>?` | `null` | `set` | `callback` | Invoked on mount with this component instance so parent code can call Open, Close, Submit, or ClearDraft. |
| `OnSelectionChanged` | `Action<FeedbackMood, FeedbackMood>?` | `null` | `set` | `callback` | Invoked when the selected mood changes with (oldMood, newMood). |
| `OnStateChanged` | `Action<FeedbackMorphState>?` | `null` | `set` | `callback` | Invoked whenever State changes. |
| `OnStateTransition` | `Action<FeedbackMorphState, FeedbackMorphState, Exception>?` | `null` | `set` | `callback` | Invoked whenever State changes with (oldState, newState, error). |
| `OnSubmit` | `Action<FeedbackMood, string>?` | `null` | `set` | `callback` | Backwards-compatible submit callback invoked with (mood, note) on accepted submission. |
| `OnSubmitted` | `Action<FeedbackMorphSubmission>?` | `null` | `set` | `callback` | Official submission callback invoked with full FeedbackMorphSubmission (even when only a note was entered). |
| `SubmitHandler` | `Func<FeedbackMorphSubmission, CancellationToken, Task>?` | `null` | `set` | `callback` | Async submission handler. While its task runs, the send button spins and the note is read-only; on completion the thank-you pill shows; on exception the panel stays open with ErrorMessage and the draft. Null accepts every submission immediately. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentMessage` | `string` | `not extracted` | `get` | `read-only` | Read-only current message state exposed by the component. |
| `CurrentMood` | `FeedbackMood?` | `not extracted` | `get` | `read-only` | Read-only current mood state exposed by the component. |
| `HasContent` | `bool` | `not extracted` | `get` | `read-only` | Read-only has content state exposed by the component. |
| `LastError` | `Exception?` | `not extracted` | `get` | `read-only` | Read-only last error state exposed by the component. |
| `State` | `FeedbackMorphState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |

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

### `FeedbackFace` (enum)

The built-in face drawings of a FeedbackMood, from unhappy to delighted.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Upset` | `` | `0` | Lowered brows and a deep frown. |
| `Sad` | `` | `1` | A gentle frown. |
| `Neutral` | `` | `2` | A straight mouth. |
| `Happy` | `` | `3` | A soft smile. |
| `Delighted` | `` | `4` | Smiling eyes and an open grin. |

### `FeedbackMood` (record)

One point of a FeedbackMorph's mood scale: a face button with a name, and the question the note asks once it is picked. Preserves backwards-compatible `(Id, Label, Value)` construction while supporting official Arc Face, Prompt, GlyphPath, and Tag metadata.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Identifier carried in Mood (e.g. "happy"). |
| `Label` | `string` | `` | The face's name: shown in the caption under the faces and used as the button's accessible name. |
| `Value` | `int` | `` | Numeric face index (0..4 matching FeedbackFace). |
| `Face` | `FeedbackFace` | `` | The built-in drawing of the face. |
| `Prompt` | `string?` | `` | Replaces the note's placeholder while this face is picked; null keeps Placeholder. |
| `GlyphPath` | `string?` | `` | Optional custom 24 × 24 SVG stroke path data instead of Face; null draws the built-in face. |
| `Tag` | `object?` | `` | Arbitrary user data attached to this mood. |

### `FeedbackMorphAlign` (enum)

Which horizontal point of the button a FeedbackMorph's panel and thank-you pill stay anchored to.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` | The left edge: the panel grows to the right. |
| `Center` | `` | `1` | The centre: the panel grows to both sides. |
| `End` | `` | `2` | The right edge: the panel grows to the left. |

### `FeedbackMorphSide` (enum)

Which way a FeedbackMorph's panel grows from the button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bottom` | `` | `0` | The panel grows downward; the button's top edge stays where it is. |
| `Top` | `` | `1` | The panel grows upward; the button's bottom edge stays where it is (a button near the bottom of a page). |

### `FeedbackMorphState` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Closed` | `` | `0` |  |
| `Open` | `` | `1` |  |
| `Sending` | `` | `2` |  |
| `Submitting` | `` | `2` |  |
| `Sent` | `` | `3` |  |
| `Submitted` | `` | `3` |  |

### `FeedbackMorphSubmission` (class)

What a FeedbackMorph sends upon submission.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mood` | `string?` | `` | Text data supplied by the consuming application. |
| `MoodItem` | `FeedbackMood?` | `` | The picked mood, or null when no face was picked. |
| `Message` | `string` | `` | The note with surrounding white space removed (may be empty when a face was picked). |

## Implementation notes

A feedback button that becomes a small form and then a thank-you pill, all in one morphing shape, achieving 1:1 visual, algorithmic, and interaction fidelity with official Arc `FeedbackMorph`. The trigger pill springs open on a critically damped 0.36 s spring into a 352 px panel with staggered rows, five 24-unit stroked mood faces fanned from the center outward over a gliding 48 px circular highlight, blur-swapped captions and per-mood note prompts, rolling remaining-character digits, an empty-send horizontal nudge spring, an async busy spinner swap with error recovery, and a thank-you confirmation pill whose ring and checkmark draw themselves while the thank-you words rise one by one. All continuous animations run via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Button morphing seamlessly into thumbs/rating feedback pill.
- A feedback button that becomes a small form and then a thank-you pill, all in one morphing shape, achieving 1:1 visual, algorithmic, and interaction fidelity with official Arc `FeedbackMorph`.
- The trigger pill springs open on a critically damped 0.36 s spring into a 352 px panel with staggered rows, five 24-unit stroked mood faces fanned from the center outward over a gliding 48 px circular highlight, blur-swapped captions and per-mood note prompts, rolling remaining-character digits, an empty-send horizontal nudge spring, an async busy spinner swap with error recovery, and a thank-you confirmation pill whose ring and checkmark draw themselves while the thank-you words rise one by one.
- All continuous animations run via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### FeedbackMorph

Button morphing seamlessly into thumbs/rating feedback pill.

````csharp
using AwA.Arc.Special;

new FeedbackMorph();
````

## Related

- [Black hole](https://awaui.com/arc/components/black-hole.md): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](https://awaui.com/arc/components/shatter-button.md): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](https://awaui.com/arc/components/arming-switch.md): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](https://awaui.com/arc/components/celebrate-button.md): Confetti-bursting milestone confirmation button.
- [Charge session](https://awaui.com/arc/components/charge-session.md): EV/battery charging progress session readout with pulse.

## Source and validation

- `src/AwA.Arc.Special.Motion/Loaders/FeedbackMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
