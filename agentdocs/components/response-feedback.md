# Response feedback

> Compact thumbs-up/down and reason tag rating bar.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ResponseFeedback`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/response-feedback
- Canonical markdown: https://awaui.com/arc/components/response-feedback.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need compact thumbs-up/down and reason tag rating bar.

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
ResponseFeedback.CreateQueryExample();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowComment` | `bool` | `true` | `set` | `configuration` | Controls the allow comment behavior or state. |
| `AllowUndo` | `bool` | `true` | `set` | `configuration` | Shows an Undo button inside the thank-you state. |
| `AllowsRegenerate` | `bool` | `true` | `set` | `configuration` | Controls the allows regenerate behavior or state. |
| `AllowsShare` | `bool` | `false` | `set` | `configuration` | Shows an optional Share action button in the leading row. |
| `CommentMaxLength` | `int` | `1000` | `set` | `configuration` | Maximum character length for the optional comment field. |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | `set` | `configuration` | Placeholder for the optional comment field. |
| `Compact` | `bool` | `false` | `set` | `configuration` | Compact conversation layout with the positive action next to the question. |
| `CopyText` | `string?` | `null` | `set` | `configuration` | Plain text for the copy action; when null, falls back to ReplyText. |
| `InitialRating` | `FeedbackRating` | `FeedbackRating.None` | `set` | `configuration` | Initial rating loaded from storage. |
| `IsRatingEnabled` | `bool` | `true` | `set` | `configuration` | Whether the rating thumbs are enabled (disable while reply is streaming). |
| `Labels` | `ResponseFeedbackLabels` | `Default` | `set` | `configuration` | Complete localization table for visible labels, placeholders, errors, and polite live announcements. |
| `MessageId` | `string?` | `"msg-42"` | `set` | `configuration` | Message identifier echoed on every FeedbackSubmission payload. |
| `ModelMark` | `SvgDocument?` | `null` | `set` | `configuration` | The model's 24×24 mark glyph drawn at 16 px; defaults to Sparkles. |
| `ModelName` | `string` | `"Arc Assistant"` | `set` | `configuration` | Text value controlling the component's model name content. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `PrivacyNote` | `string?` | `"Feedback is used to improve response quality."` | `set` | `configuration` | Text value controlling the component's privacy note content. |
| `PromptText` | `string?` | `"How can we cut cold-start latency on our edge worker without sacrificing streaming?"` | `set` | `configuration` | Text value controlling the component's prompt text content. |
| `ReplyText` | `string` | `"Keep the entry bundle under 40 KB by lazy-loading parser plugins, enable HTTP/2 chunked flushes before tool calls finish, and pre-warm DNS + TLS pools at boot."` | `set` | `configuration` | Text value controlling the component's reply text content. |
| `RequireSelectionToSubmit` | `bool` | `false` | `set` | `configuration` | When true, Submit/Send requires a selected chip or note (strict TKCode.Arc mode). |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Shows the Copy → Check action button in the leading row. |
| `ThanksDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long the thank-you confirmation holds before folding back into the row. |
| `ThanksMessage` | `string?` | `null` | `set` | `configuration` | Optional override for the thank-you state's second line. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured negative reasons data consumed by the component. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured positive reasons data consumed by the component. |
| `Trailing` | `Node?` | `null` | `set` | `slot` | Optional content pinned to the end of the action row (e.g., timestamp or token count). |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null (simulated)` | `set` | `callback` | Async persistence callback for both FeedbackStage.Rating and FeedbackStage.Details with cancellation & inline retry. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the copy event occurs; inspect the delegate signature for its event payload. |
| `OnFeedbackSubmitted` | `Action<FeedbackSubmission, bool>?` | `null` | `set` | `callback` | Invoked for every submission (both rating and details stages) with simulated flag. |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | `set` | `callback` | Invoked after rating changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<ResponseFeedback>?` | `null` | `set` | `callback` | Invoked once mounted with this instance. |
| `OnRegenerate` | `Action?` | `null` | `set` | `callback` | Invoked when the regenerate event occurs; inspect the delegate signature for its event payload. |
| `OnShare` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the Share button is clicked. |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | `set` | `callback` | Invoked when the submit feedback event occurs; inspect the delegate signature for its event payload. |
| `OnUndo` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Undo inside the thank-you state. |
| `SimulateSendError` | `Func<bool>?` | `null` | `set` | `callback` | Called when a simulated detail submission finishes. Return true to retain the form for retry. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Actions` | `FeedbackActions?` | `not extracted` | `get` | `read-only` | Read-only actions state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `FeedbackActions`

Full type: `AwA.Arc.Special.Ai.FeedbackActions`

Standalone AI reply feedback row + spring-expanding reason/comment drawer + thank-you confirmation (1:1 port of official `TKCode.Arc.FeedbackActions`). Engineered for extreme performance: zero per-frame DOM rebuilds (BuildCount strictly constant across all vote/expand/chip/submit/thanks/collapse frames), retained DrawingSurface glyphs, and zero idle timers when settled or unmounted.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowComment` | `bool` | `true` | `set` | `configuration` | Shows the optional note field after a thumbs down. |
| `AllowUndo` | `bool` | `true` | `set` | `configuration` | Shows an Undo button inside the thank-you state to clear feedback and fold away. |
| `CommentMaxLength` | `int` | `1000` | `set` | `configuration` | Maximum character length of the note field. |
| `CommentPlaceholder` | `string` | `"Add details (optional)"` | `set` | `configuration` | Placeholder for the optional note field. |
| `Compact` | `bool` | `false` | `set` | `configuration` | Controls the compact behavior or state. |
| `InitialRating` | `FeedbackRating` | `FeedbackRating.None` | `set` | `configuration` | Initial rating (e.g. loaded from a database). |
| `IsRatingEnabled` | `bool` | `true` | `set` | `configuration` | Whether the thumbs can be pressed (disable while the reply is still streaming). |
| `Labels` | `ResponseFeedbackLabels` | `ResponseFeedbackLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MessageId` | `string?` | `null` | `set` | `configuration` | Passed back on every submission so feedback can be stored against a message. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to Current). |
| `PrivacyNote` | `string?` | `"Shares this reply for review"` | `set` | `configuration` | Quiet privacy line next to Submit. Hidden below 400 px width; null hides it. |
| `RequireSelectionToSubmit` | `bool` | `false` | `set` | `configuration` | When true, Submit/Send requires at least one selected chip or non-empty comment (strict TKCode.Arc mode). Defaults to false so quick one-click submit remains backward compatible. |
| `ThanksDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long the thank-you state holds before folding back into the row. |
| `ThanksMessage` | `string?` | `null` | `set` | `configuration` | Optional override for the second line of the thank-you state. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Reason chips offered after a thumbs down. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Reason chips offered after a thumbs up. An empty list skips the follow-up panel. |
| `Leading` | `Node?` | `null` | `set` | `slot` | Optional leading nodes rendered before the thumbs (e.g. Copy, Regenerate, Share). |
| `Trailing` | `Node?` | `null` | `set` | `slot` | Optional trailing node pinned to the end of the row (e.g. timestamp or token count). |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async handler to persist feedback. Called with Rating on every thumb press and Details when reasons/note are submitted. Throw to show inline error + Try again. Null simulates sends. |
| `OnFeedbackSubmitted` | `Action<FeedbackSubmission, bool>?` | `null` | `set` | `callback` | Invoked for every submission (both Rating and Details). |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `null` | `set` | `callback` | Invoked when a thumb press changes the rating (including clearing it to None). |
| `OnReady` | `Action<FeedbackActions>?` | `null` | `set` | `callback` | Invoked once mounted with this instance for imperative control or testing. |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `null` | `set` | `callback` | Invoked synchronously for every details submission (and rating submissions when EmitRatingSubmissionsToCallback is true). |
| `OnUndo` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Undo inside the thank-you state. |
| `SimulateSendError` | `Func<bool>?` | `null` | `set` | `callback` | Invoked when the simulate send error event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `IsDetailsErrorShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only is details error shown state exposed by the component. |
| `IsPanelOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is panel open state exposed by the component. |
| `IsRatingErrorShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only is rating error shown state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is sending state exposed by the component. |
| `IsShowingThanks` | `bool` | `not extracted` | `get` | `read-only` | Read-only is showing thanks state exposed by the component. |
| `Rating` | `FeedbackRating` | `not extracted` | `get` | `read-only` | Read-only rating state exposed by the component. |

#### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

#### `FeedbackRating` (enum)

Rating chosen in ResponseFeedback and FeedbackActions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Not rated (or cleared by pressing the active thumb again). |
| `Up` | `` | `1` | Thumbs up: a good response. |
| `Down` | `` | `2` | Thumbs down: a bad response. |

#### `FeedbackStage` (enum)

Which part of the feedback a FeedbackSubmission carries (1:1 port of official `TKCode.Arc.FeedbackStage`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rating` | `` | `0` | A thumb press: the rating alone (None when cleared). |
| `Details` | `` | `1` | The reasons and optional note submitted from the panel, with the rating they belong to. |

#### `FeedbackSubmission` (record)

Submission payload emitted by ResponseFeedback and FeedbackActions. Backward-compatible 4-argument record constructor plus 5-argument FeedbackStage overload.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MessageId` | `string?` | `` | Text data supplied by the consuming application. |
| `Rating` | `FeedbackRating` | `` | A thumb press: the rating alone (None when cleared). |
| `Reasons` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Comment` | `string?` | `` | Text data supplied by the consuming application. |
| `Stage` | `FeedbackStage` | `` | Whether this submission came from a thumb press or the details panel. |

#### `ResponseFeedbackLabels` (class)

Every word FeedbackActions and ResponseFeedback show or announce, in English by default (1:1 port of official `TKCode.Arc.ResponseFeedbackLabels`). Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `GoodResponse` | `string` | `` | The thumbs up button's accessible name and tooltip. |
| `BadResponse` | `string` | `` | The thumbs down button's accessible name and tooltip. |
| `NegativeTitle` | `string` | `` | The panel's title after a thumbs down; it also names the reasons group. |
| `PositiveTitle` | `string` | `` | The follow-up row's title after a thumbs up; it also names the reasons group. |
| `Other` | `string` | `` | The reason that moves focus to the note and changes its placeholder. |
| `OtherPlaceholder` | `string` | `` | The note's placeholder while Other is selected. |
| `Submit` | `string` | `` | Sends the reasons and the note after a thumbs down. |
| `Send` | `string` | `` | Sends the chips of the follow-up row after a thumbs up. |
| `Skip` | `string` | `` | Closes the follow-up row after a thumbs up without sending. |
| `Cancel` | `string` | `` | Closes the panel without sending. |
| `Close` | `string` | `` | The accessible name and tooltip of the panel's close button. |
| `TryAgain` | `string` | `` | Takes the place of Submit or Send after a failed send, and retries a failed rating in the row. |
| `Note` | `string` | `` | The note field's accessible name. |
| `Thanks` | `string` | `` | The first line of the thank-you state. |
| `ThanksMessage` | `string` | `` | The second line of the thank-you state when the feedback was sent. |
| `SimulatedThanks` | `string` | `` | The second line of the thank-you state when the send was simulated (no handler). |
| `SendFailed` | `string` | `` | The error next to the actions when the details could not be sent. |
| `RatingFailed` | `string` | `` | The error in the row when the rating could not be saved. |
| `Sending` | `string` | `` | Announced while a send is in flight. |
| `RatedUp` | `string` | `` | Announced after a thumbs up. |
| `RatedDown` | `string` | `` | Announced after a thumbs down. |
| `RatingCleared` | `string` | `` | Announced when the rating is cleared. |
| `Simulated` | `string` | `` | Added to an announcement when the send was simulated. |
| `CopyReply` | `string` | `` | The copy action of ResponseFeedback. |
| `Copied` | `string` | `` | The copied state label of ResponseFeedback. |
| `Regenerate` | `string` | `` | The regenerate action of ResponseFeedback. |
| `Share` | `string` | `` | The optional share action of ResponseFeedback. |
| `Undo` | `string` | `` | The undo action shown inside the thank-you state. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `FeedbackActions` (class)

Standalone AI reply feedback row + spring-expanding reason/comment drawer + thank-you confirmation (1:1 port of official `TKCode.Arc.FeedbackActions`). Engineered for extreme performance: zero per-frame DOM rebuilds (BuildCount strictly constant across all vote/expand/chip/submit/thanks/collapse frames), retained DrawingSurface glyphs, and zero idle timers when settled or unmounted.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Leading` | `Node?` | `` | Optional leading nodes rendered before the thumbs (e.g. Copy, Regenerate, Share). |
| `Trailing` | `Node?` | `` | Optional trailing node pinned to the end of the row (e.g. timestamp or token count). |
| `MessageId` | `string?` | `` | Passed back on every submission so feedback can be stored against a message. |
| `InitialRating` | `FeedbackRating` | `` | Initial rating (e.g. loaded from a database). |
| `FeedbackHandler` | `Func<FeedbackSubmission, CancellationToken, Task>?` | `` | Optional async handler to persist feedback. Called with Rating on every thumb press and Details when reasons/note are submitted. Throw to show inline error + Try again. Null simulates sends. |
| `NegativeReasons` | `IReadOnlyList<string>?` | `` | Reason chips offered after a thumbs down. |
| `PositiveReasons` | `IReadOnlyList<string>?` | `` | Reason chips offered after a thumbs up. An empty list skips the follow-up panel. |
| `AllowComment` | `bool` | `` | Shows the optional note field after a thumbs down. |
| `CommentPlaceholder` | `string` | `` | Placeholder for the optional note field. |
| `CommentMaxLength` | `int` | `` | Maximum character length of the note field. |
| `PrivacyNote` | `string?` | `` | Quiet privacy line next to Submit. Hidden below 400 px width; null hides it. |
| `ThanksMessage` | `string?` | `` | Optional override for the second line of the thank-you state. |
| `ThanksDuration` | `TimeSpan` | `` | How long the thank-you state holds before folding back into the row. |
| `IsRatingEnabled` | `bool` | `` | Whether the thumbs can be pressed (disable while the reply is still streaming). |
| `RequireSelectionToSubmit` | `bool` | `` | When true, Submit/Send requires at least one selected chip or non-empty comment (strict TKCode.Arc mode). Defaults to false so quick one-click submit remains backward compatible. |
| `AllowUndo` | `bool` | `` | Shows an Undo button inside the thank-you state to clear feedback and fold away. |
| `Labels` | `ResponseFeedbackLabels` | `` | Structured data supplied by the consuming application. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `` | Optional per-instance motion level override (defaults to Current). |
| `OnRatingChanged` | `Action<FeedbackRating>?` | `` | Invoked when a thumb press changes the rating (including clearing it to None). |
| `OnSubmitFeedback` | `Action<FeedbackSubmission>?` | `` | Invoked synchronously for every details submission (and rating submissions when EmitRatingSubmissionsToCallback is true). |
| `OnFeedbackSubmitted` | `Action<FeedbackSubmission, bool>?` | `` | Invoked for every submission (both Rating and Details). |
| `OnUndo` | `Action?` | `` | Invoked when the user clicks Undo inside the thank-you state. |
| `OnReady` | `Action<FeedbackActions>?` | `` | Invoked once mounted with this instance for imperative control or testing. |
| `Class` | `string?` | `` | Optional extra CSS classes on the root container. |
| `Rest` | `AttributeDictionary?` | `` | Collection data supplied by the consuming application. |
| `Rating` | `FeedbackRating` | `` | Structured data supplied by the consuming application. |
| `IsPanelOpen` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsShowingThanks` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSending` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsRatingErrorShown` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsDetailsErrorShown` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Announcement` | `string?` | `` | Text data supplied by the consuming application. |
| `Compact` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SimulateSendError` | `Func<bool>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `FeedbackRating` (enum)

Rating chosen in ResponseFeedback and FeedbackActions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Not rated (or cleared by pressing the active thumb again). |
| `Up` | `` | `1` | Thumbs up: a good response. |
| `Down` | `` | `2` | Thumbs down: a bad response. |

### `FeedbackStage` (enum)

Which part of the feedback a FeedbackSubmission carries (1:1 port of official `TKCode.Arc.FeedbackStage`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rating` | `` | `0` | A thumb press: the rating alone (None when cleared). |
| `Details` | `` | `1` | The reasons and optional note submitted from the panel, with the rating they belong to. |

### `FeedbackSubmission` (record)

Submission payload emitted by ResponseFeedback and FeedbackActions. Backward-compatible 4-argument record constructor plus 5-argument FeedbackStage overload.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MessageId` | `string?` | `` | Text data supplied by the consuming application. |
| `Rating` | `FeedbackRating` | `` | A thumb press: the rating alone (None when cleared). |
| `Reasons` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Comment` | `string?` | `` | Text data supplied by the consuming application. |
| `Stage` | `FeedbackStage` | `` | Whether this submission came from a thumb press or the details panel. |

### `ResponseFeedbackLabels` (class)

Every word FeedbackActions and ResponseFeedback show or announce, in English by default (1:1 port of official `TKCode.Arc.ResponseFeedbackLabels`). Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `GoodResponse` | `string` | `` | The thumbs up button's accessible name and tooltip. |
| `BadResponse` | `string` | `` | The thumbs down button's accessible name and tooltip. |
| `NegativeTitle` | `string` | `` | The panel's title after a thumbs down; it also names the reasons group. |
| `PositiveTitle` | `string` | `` | The follow-up row's title after a thumbs up; it also names the reasons group. |
| `Other` | `string` | `` | The reason that moves focus to the note and changes its placeholder. |
| `OtherPlaceholder` | `string` | `` | The note's placeholder while Other is selected. |
| `Submit` | `string` | `` | Sends the reasons and the note after a thumbs down. |
| `Send` | `string` | `` | Sends the chips of the follow-up row after a thumbs up. |
| `Skip` | `string` | `` | Closes the follow-up row after a thumbs up without sending. |
| `Cancel` | `string` | `` | Closes the panel without sending. |
| `Close` | `string` | `` | The accessible name and tooltip of the panel's close button. |
| `TryAgain` | `string` | `` | Takes the place of Submit or Send after a failed send, and retries a failed rating in the row. |
| `Note` | `string` | `` | The note field's accessible name. |
| `Thanks` | `string` | `` | The first line of the thank-you state. |
| `ThanksMessage` | `string` | `` | The second line of the thank-you state when the feedback was sent. |
| `SimulatedThanks` | `string` | `` | The second line of the thank-you state when the send was simulated (no handler). |
| `SendFailed` | `string` | `` | The error next to the actions when the details could not be sent. |
| `RatingFailed` | `string` | `` | The error in the row when the rating could not be saved. |
| `Sending` | `string` | `` | Announced while a send is in flight. |
| `RatedUp` | `string` | `` | Announced after a thumbs up. |
| `RatedDown` | `string` | `` | Announced after a thumbs down. |
| `RatingCleared` | `string` | `` | Announced when the rating is cleared. |
| `Simulated` | `string` | `` | Added to an announcement when the send was simulated. |
| `CopyReply` | `string` | `` | The copy action of ResponseFeedback. |
| `Copied` | `string` | `` | The copied state label of ResponseFeedback. |
| `Regenerate` | `string` | `` | The regenerate action of ResponseFeedback. |
| `Share` | `string` | `` | The optional share action of ResponseFeedback. |
| `Undo` | `string` | `` | The undo action shown inside the thank-you state. |

## Implementation notes

AI response card with copy → check spring morph, regenerate, optional share, thumbs up/down rating, spring-expanding reason chips &amp; optional comment drawer, animated thank-you tick confirmation &amp; undo (1:1 fidelity rebuild of official `TKCode.Arc.ResponseFeedback` with strictly 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- AI response card with copy → check spring morph, regenerate, optional share, thumbs up/down rating, spring-expanding reason chips &amp; optional comment drawer, animated thank-you tick confirmation &amp; undo (1:1 fidelity rebuild of official `TKCode.Arc.ResponseFeedback` with strictly 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted).

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Rate a reply, choose reasons, submit details or try a simulated send failure.

````csharp
ResponseFeedback.CreateQueryExample();
````

### Standalone FeedbackActions Bar

Use FeedbackActions directly inside your own chat bubble layout with optional Trailing metadata (timestamps, token counts) and zero extra chrome.

````csharp
new FeedbackActions
{
    MessageId = "msg-edge-9",
    Trailing = new Text("09:42 · 86 tok") { Class = "text-xs text-muted" },
};
````

### Async Persistence & Retry Recovery

Wire FeedbackHandler to persist both Rating and Details stages. If the first details request fails, the drawer stays open with an inline alert and switches Submit to Try again.

````csharp
Node BuildExample()
{
    int attempts = 0;
    return new ResponseFeedback
    {
        MessageId = "msg-retry-1",
        FeedbackHandler = async (submission, ct) =>
        {
            await Task.Delay(600, ct);
            if (++attempts == 1) throw new InvalidOperationException("Connection lost. Please retry.");
        },
    };
}
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/ResponseFeedback.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
