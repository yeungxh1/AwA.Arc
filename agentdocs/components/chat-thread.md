# Chat thread

> Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.ChatThread`
- Install package: `AwAUI.Arc.Chat`
- Gallery: https://awaui.com/arc/studio/chat-thread
- Canonical markdown: https://awaui.com/arc/components/chat-thread.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/chat-thread (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Chat
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
// This package does not expose an additional public control registrar;
// its Arc integration is self-contained or module-initialized.

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

new ChatThread
{
    Messages = messages,
    Participants = participants,
    CurrentUserId = "me",
    StreamReveal = StreamRevealOptions.BlurIn(unit: StreamRevealUnit.Word),
    IsComposerVisible = true,
    OnSendRequested = e => StreamAssistantReply(e.Draft.Text),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | `set` | `configuration` | Controls the culture setting. |
| `CurrentUserId` | `string?` | `null` | `set` | `configuration` | Participant id aligned to the outgoing right side. |
| `GroupWindow` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Controls the group window setting. |
| `InlineStyle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's inline style content. |
| `IsAttachmentEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the attachment enabled state. |
| `IsComposerVisible` | `bool` | `true` | `set` | `configuration` | Renders the integrated bottom ChatComposer. |
| `Label` | `string` | `"Conversation"` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `ChatThreadLabels` | `ChatThreadLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MarkdownServices` | `MarkdownServices?` | `null` | `set` | `configuration` | Controls the markdown services setting. |
| `MessageFormat` | `ChatMessageFormat` | `ChatMessageFormat.Markdown` | `set` | `configuration` | Selects the message format mode or option. |
| `Placeholder` | `string?` | `"Message"` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `ShowStreamCaret` | `bool` | `true` | `set` | `configuration` | Shows or hides the breathing stream caret during active message streaming. |
| `StreamReveal` | `StreamRevealOptions?` | `null` | `set` | `configuration` | Reveal effect & pacing unit applied to incremental AppendToMessage() replies. |
| `TimeZone` | `TimeZoneInfo?` | `null` | `set` | `configuration` | Controls the time zone setting. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | `set` | `data` | Collection or structured accepted file types data consumed by the component. |
| `Messages` | `IReadOnlyList<ChatMessage>?` | `null` | `set` | `data` | Observable or list collection of chat messages. |
| `Participants` | `IEnumerable<ChatParticipant>?` | `null` | `set` | `data` | Participant directory supplying author display names and avatars. |
| `Reactions` | `IReadOnlyList<string>` | `6 items` | `set` | `data` | Collection or structured reactions data consumed by the component. |
| `ReadBy` | `IReadOnlyDictionary<string, string>?` | `null` | `set` | `data` | Collection or structured read by data consumed by the component. |
| `TypingParticipantIds` | `IEnumerable<string>?` | `null` | `set` | `data` | Collection or structured typing participant ids data consumed by the component. |
| `OnAttachmentClicked` | `Action<ChatAttachmentEventArgs>?` | `null` | `set` | `callback` | Invoked when the attachment clicked event occurs; inspect the delegate signature for its event payload. |
| `OnReactionToggled` | `Action<ChatReactionToggledEventArgs>?` | `null` | `set` | `callback` | Invoked when the reaction toggled event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<ChatThread>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRetryRequested` | `Action<ChatRetryEventArgs>?` | `null` | `set` | `callback` | Invoked when the retry requested event occurs; inspect the delegate signature for its event payload. |
| `OnSendRequested` | `Action<ChatSendEventArgs>?` | `null` | `set` | `callback` | Raised when the user submits a message from the composer. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Composer` | `ChatComposer?` | `not extracted` | `get` | `read-only` | Read-only composer state exposed by the component. |
| `IsPinned` | `bool` | `not extracted` | `get` | `read-only` | Read-only is pinned state exposed by the component. |
| `UnreadCount` | `int` | `not extracted` | `get` | `read-only` | Read-only unread count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `ChatComposer`

Full type: `AwA.Arc.ChatComposer`

Standalone Arc chat composer with auto-growing multiline input, attachment tray (up to 10 files per add), Enter-to-send / Shift+Enter-for-newline keyboard handling, and accent-highlighted send button.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `InlineStyle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's inline style content. |
| `IsAttachmentEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the attachment enabled state. |
| `IsEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the enabled state. |
| `Labels` | `ChatComposerLabels` | `ChatComposerLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Placeholder` | `string?` | `"Message"` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `Text` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's text content. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `null` | `set` | `data` | Collection or structured accepted file types data consumed by the component. |
| `OnReady` | `Action<ChatComposer>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSent` | `Action<ChatSendEventArgs>?` | `null` | `set` | `callback` | Invoked when the sent event occurs; inspect the delegate signature for its event payload. |
| `OnTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after text changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Files` | `IReadOnlyList<ChatComposerFile>` | `not extracted` | `get` | `read-only` | Read-only files state exposed by the component. |
| `HasFiles` | `bool` | `not extracted` | `get` | `read-only` | Read-only has files state exposed by the component. |
| `IsReady` | `bool` | `not extracted` | `get` | `read-only` | Read-only is ready state exposed by the component. |

#### `ChatComposerFile` (class)

A file staged in the ChatComposer attachment tray.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `File` | `StorageFile` | `` | Structured data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Size` | `long?` | `` | Structured data supplied by the consuming application. |
| `IsImage` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `ChatComposerLabels` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `Attach` | `string` | `` | Text data supplied by the consuming application. |
| `Attachments` | `string` | `` | Text data supplied by the consuming application. |
| `RemoveFile` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

#### `ChatDraft` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Files` | `IReadOnlyList<StorageFile>` | `` | Collection data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<ChatAttachment>` | `` | Collection data supplied by the consuming application. |

#### `ChatSendEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Draft` | `ChatDraft` | `` | Structured data supplied by the consuming application. |
| `Handled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ChatAttachment` (class)

An image or file attachment on a ChatMessage.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Kind` | `ChatAttachmentKind` | `` | Structured data supplied by the consuming application. |
| `Url` | `string?` | `` | Text data supplied by the consuming application. |
| `File` | `StorageFile?` | `` | Structured data supplied by the consuming application. |
| `Size` | `long?` | `` | Structured data supplied by the consuming application. |
| `Width` | `double?` | `` | Structured data supplied by the consuming application. |
| `Height` | `double?` | `` | Structured data supplied by the consuming application. |
| `Alt` | `string?` | `` | Text data supplied by the consuming application. |

### `ChatAttachmentEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `` | Structured data supplied by the consuming application. |
| `Attachment` | `ChatAttachment` | `` | Structured data supplied by the consuming application. |
| `Handled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatComposer` (class)

Standalone Arc chat composer with auto-growing multiline input, attachment tray (up to 10 files per add), Enter-to-send / Shift+Enter-for-newline keyboard handling, and accent-highlighted send button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |
| `Placeholder` | `string?` | `` | Text data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsAttachmentEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `AcceptedFileTypes` | `IReadOnlyList<FilePickerFileType>?` | `` | Collection data supplied by the consuming application. |
| `Labels` | `ChatComposerLabels` | `` | Structured data supplied by the consuming application. |
| `Class` | `string?` | `` | Text data supplied by the consuming application. |
| `InlineStyle` | `string?` | `` | Text data supplied by the consuming application. |
| `OnReady` | `Action<ChatComposer>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnTextChanged` | `Action<string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnSent` | `Action<ChatSendEventArgs>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Files` | `IReadOnlyList<ChatComposerFile>` | `` | Collection data supplied by the consuming application. |
| `HasFiles` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsReady` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatComposerFile` (class)

A file staged in the ChatComposer attachment tray.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `File` | `StorageFile` | `` | Structured data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Size` | `long?` | `` | Structured data supplied by the consuming application. |
| `IsImage` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatComposerLabels` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `Attach` | `string` | `` | Text data supplied by the consuming application. |
| `Attachments` | `string` | `` | Text data supplied by the consuming application. |
| `RemoveFile` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `ChatDraft` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Files` | `IReadOnlyList<StorageFile>` | `` | Collection data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<ChatAttachment>` | `` | Collection data supplied by the consuming application. |

### `ChatMessage` (class)

A message in a ChatThread. Supports zero-allocation incremental streaming via AppendToMessage / CompleteMessage and live updates via INotifyPropertyChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `AuthorId` | `string` | `` | Text data supplied by the consuming application. |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |
| `CreatedAt` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<ChatAttachment>?` | `` | Collection data supplied by the consuming application. |
| `Reactions` | `IReadOnlyList<ChatReaction>?` | `` | Collection data supplied by the consuming application. |
| `Status` | `ChatMessageStatus?` | `` | Structured data supplied by the consuming application. |
| `Format` | `ChatMessageFormat?` | `` | Structured data supplied by the consuming application. |

### `ChatMessageFormat` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PlainText` | `` | `0` |  |
| `Markdown` | `` | `1` |  |

### `ChatMessageStatus` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sending` | `` | `0` |  |
| `Sent` | `` | `1` |  |
| `Delivered` | `` | `2` |  |
| `Read` | `` | `3` |  |
| `Failed` | `` | `4` |  |

### `ChatParticipant` (class)

A participant in a ChatThread.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Avatar` | `string?` | `` | Text data supplied by the consuming application. |

### `ChatReaction` (record)

Public record used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `` | Text data supplied by the consuming application. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `Mine` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatReactionToggledEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `` | Structured data supplied by the consuming application. |
| `Emoji` | `string` | `` | Text data supplied by the consuming application. |
| `Handled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatRetryEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Message` | `ChatMessage` | `` | Structured data supplied by the consuming application. |
| `Handled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatSendEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Draft` | `ChatDraft` | `` | Structured data supplied by the consuming application. |
| `Handled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ChatThreadLabels` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sending` | `string` | `` | Text data supplied by the consuming application. |
| `Sent` | `string` | `` | Text data supplied by the consuming application. |
| `Delivered` | `string` | `` | Text data supplied by the consuming application. |
| `Read` | `string` | `` | Text data supplied by the consuming application. |
| `Failed` | `string` | `` | Text data supplied by the consuming application. |
| `Retry` | `string` | `` | Text data supplied by the consuming application. |
| `ReadBy` | `Func<IReadOnlyList<string>, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Today` | `string` | `` | Text data supplied by the consuming application. |
| `Yesterday` | `string` | `` | Text data supplied by the consuming application. |
| `Typing` | `Func<IReadOnlyList<string>, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NewMessages` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `JumpToLatest` | `string` | `` | Text data supplied by the consuming application. |
| `UnknownAuthor` | `string` | `` | Text data supplied by the consuming application. |
| `AddReaction` | `string` | `` | Text data supplied by the consuming application. |
| `Reactions` | `string` | `` | Text data supplied by the consuming application. |
| `ReactWith` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ReactionCount` | `Func<string, int, bool, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

## Implementation notes

Arc conversation thread: grouped messages by author and time window, day separators, outgoing/incoming bubbles, Markdown (with live incremental streaming via AppendToMessage / CompleteMessage) or PlainText rendering, reactions with emoji picker, delivery status &amp; retry, read receipts, typing indicator, scroll pinning with unread jump pill, and integrated ChatComposer.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Arc conversation thread: grouped messages by author and time window, day separators, outgoing/incoming bubbles, Markdown (with live incremental streaming via AppendToMessage / CompleteMessage) or PlainText rendering, reactions with emoji picker, delivery status &amp; retry, read receipts, typing indicator, scroll pinning with unread jump pill, and integrated ChatComposer.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Preview

Conversational thread with grouped author messages, live Markdown streaming replies with configurable reveal effects, emoji reactions, delivery badges, and integrated composer.

````csharp
using AwA.Arc;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;

new ChatThread
{
    Messages = messages,
    Participants = participants,
    CurrentUserId = "me",
    StreamReveal = StreamRevealOptions.BlurIn(unit: StreamRevealUnit.Word),
    IsComposerVisible = true,
    OnSendRequested = e => StreamAssistantReply(e.Draft.Text),
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](https://awaui.com/arc/components/attachment-panel.md): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source and validation

- `src/AwA.Arc.Chat/ChatThread.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
