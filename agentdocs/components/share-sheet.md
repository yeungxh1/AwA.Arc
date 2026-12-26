# Share sheet

> Expandable share targets bar with quick copy confirmation.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.ShareSheet`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/share-sheet
- Canonical markdown: https://awaui.com/arc/components/share-sheet.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need expandable share targets bar with quick copy confirmation.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new ShareSheet();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Access` | `string?` | `null` | `set` | `configuration` | Selected Value; null or unknown falls back to the first access level. |
| `Align` | `ShareSheetAlign` | `ShareSheetAlign.Start` | `set` | `configuration` | Where the floating panel is anchored to the trigger button. |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Whether clicking outside the floating panel folds it back (default `true`). |
| `Glyph` | `SvgDocument?` | `SvgDocument` | `set` | `configuration` | The 24 × 24 stroked glyph before the trigger label; null shows text alone. |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Optional controlled open state. |
| `Label` | `string` | `"Share"` | `set` | `configuration` | The Share trigger button's label (default `"Share"`). |
| `Labels` | `ShareSheetLabels` | `ShareSheetLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Link` | `string?` | `"https://arc.design/s/q4-system"` | `set` | `configuration` | The URL to share; null or empty hides the link row. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to Tokens). |
| `SheetOnPhones` | `bool` | `true` | `set` | `configuration` | Whether viewports &lt;= 520 px render as a draggable bottom sheet with dimmed scrim (default `true`). |
| `Title` | `string` | `"Q4 Design System"` | `set` | `configuration` | The item's name, shown in the heading via Title. |
| `AccessLevels` | `IReadOnlyList<ShareSheetAccess>?` | `null` | `set` | `data` | The access levels under the link. Null uses defaults; an explicit empty list hides the access row. |
| `Channels` | `IReadOnlyList<ShareSheetChannel>?` | `null` | `set` | `data` | The channel pill buttons under the link card. Null uses defaults; an explicit empty list hides the channels row. |
| `People` | `IReadOnlyList<ShareSheetPerson>?` | `null` | `set` | `data` | The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section. |
| `ChannelHandler` | `Func<ShareSheetChannel, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async handler awaited when a channel button is clicked; throwing displays ChannelFailed. |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | `set` | `callback` | Optional clipboard copy override (returns `false` to simulate clipboard refusal and show `"Retry"`). |
| `OnAccessChanged` | `Action<string>?` | `null` | `set` | `callback` | Raised when the user picks a different access level. |
| `OnChannelShared` | `Action<ShareSheetChannel>?` | `null` | `set` | `callback` | Raised after a channel finishes posting successfully. |
| `OnLinkCopied` | `Action<string, ShareSheetAccess>?` | `null` | `set` | `callback` | Raised after Copy puts the link on the clipboard. |
| `OnOpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Raised when the open state changes. |
| `OnReady` | `Action<ShareSheet>?` | `null` | `set` | `callback` | Optional callback delivering this component instance once mounted. |
| `OnSendUndone` | `Action<ShareSheetSubmission>?` | `null` | `set` | `callback` | Raised when Undo on the confirmation takes the last send back. |
| `OnSent` | `Action<ShareSheetSubmission>?` | `null` | `set` | `callback` | Raised after Send succeeds. |
| `SendHandler` | `Func<ShareSheetSubmission, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async handler awaited when Send is clicked; throwing shows SendFailed and keeps the panel open. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ChosenAccess` | `ShareSheetAccess?` | `not extracted` | `get` | `read-only` | Read-only chosen access state exposed by the component. |
| `CurrentFace` | `ShareSheetFaceKind` | `not extracted` | `get` | `read-only` | Read-only current face state exposed by the component. |
| `IsBottomSheetMode` | `bool` | `not extracted` | `get` | `read-only` | Read-only is bottom sheet mode state exposed by the component. |
| `IsCurrentlyOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is currently open state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | `get` | `read-only` | Read-only is sending state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `SelectedPeople` | `IReadOnlyList<ShareSheetPerson>` | `not extracted` | `get` | `read-only` | Read-only selected people state exposed by the component. |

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

### `ShareSheetAccess` (class)

An access permission option for the shared link in ShareSheet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | The Share trigger button's label (default `"Share"`). |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Glyph` | `SvgDocument?` | `` | The 24 × 24 stroked glyph before the trigger label; null shows text alone. |

### `ShareSheetAlign` (enum)

Anchor alignment for ShareSheet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `End` | `` | `0` | Anchored at the button's top end corner (top right in LTR); the panel extends toward the start and downward. |
| `Start` | `` | `1` | Anchored at the button's top start corner; the panel extends toward the end and downward. |
| `Center` | `` | `2` | Anchored at the button's center; the panel expands and collapses symmetrically around it. |

### `ShareSheetChannel` (class)

A channel pill button (Email, Team chat, Feed, etc.) in ShareSheet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | The Share trigger button's label (default `"Share"`). |
| `DoneLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Glyph` | `SvgDocument?` | `` | The 24 × 24 stroked glyph before the trigger label; null shows text alone. |

### `ShareSheetFaceKind` (enum)

Which face of ShareSheet's morphing surface is currently active.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Button` | `` | `0` | The compact Share trigger pill button. |
| `Panel` | `` | `1` | The expanded sharing panel (title, link/access card, channels, recipients, people, send). |
| `Sent` | `` | `2` | The post-send confirmation face (overlapping avatars with success badge, Undo and Done). |

### `ShareSheetLabels` (class)

Customizable strings and screen-reader announcements for ShareSheet, mirroring official `TKCode.Arc.ShareSheetLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `` | The item's name, shown in the heading via Title. |
| `Close` | `string` | `` | Text data supplied by the consuming application. |
| `Copy` | `string` | `` | Text data supplied by the consuming application. |
| `Copied` | `string` | `` | Text data supplied by the consuming application. |
| `CopyRetry` | `string` | `` | Text data supplied by the consuming application. |
| `CopyLink` | `string` | `` | Text data supplied by the consuming application. |
| `AccessList` | `string` | `` | Text data supplied by the consuming application. |
| `Channels` | `string` | `` | The channel pill buttons under the link card. Null uses defaults; an explicit empty list hides the channels row. |
| `ChannelFailed` | `string` | `` | Text data supplied by the consuming application. |
| `Recipients` | `string` | `` | Text data supplied by the consuming application. |
| `RecipientsHint` | `string` | `` | Text data supplied by the consuming application. |
| `People` | `string` | `` | The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section. |
| `Remove` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `SendTo` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Sending` | `string` | `` | Text data supplied by the consuming application. |
| `SendFailed` | `string` | `` | Text data supplied by the consuming application. |
| `SentTitle` | `Func<IReadOnlyList<ShareSheetPerson>, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SentDetail` | `Func<ShareSheetAccess, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Undo` | `string` | `` | Text data supplied by the consuming application. |
| `Done` | `string` | `` | Text data supplied by the consuming application. |
| `LinkCopiedAnnouncement` | `string` | `` | Text data supplied by the consuming application. |
| `CopyFailedAnnouncement` | `string` | `` | Text data supplied by the consuming application. |
| `AddedAnnouncement` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RemovedAnnouncement` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NobodyAnnouncement` | `string` | `` | Text data supplied by the consuming application. |
| `ChannelAnnouncement` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `UndoneAnnouncement` | `string` | `` | Text data supplied by the consuming application. |

### `ShareSheetPerson` (class)

A suggested recipient in ShareSheet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string?` | `` | Text data supplied by the consuming application. |
| `AccentColor` | `Color?` | `` | Structured data supplied by the consuming application. |
| `Avatar` | `Bitmap?` | `` | Optional avatar bitmap; null draws the deterministic 3-color OKLCH gradient seeded by Id. |
| `Tag` | `object?` | `` | Optional user payload not read by ShareSheet. |
| `ShortName` | `string` | `` | The first word of Name, shown under the avatar and in recipient chips. |
| `DisplayName` | `string` | `` | Text data supplied by the consuming application. |
| `Initials` | `string` | `` | Text data supplied by the consuming application. |

### `ShareSheetSubmission` (record)

Payload emitted when ShareSheet sends to selected people.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `People` | `IReadOnlyList<ShareSheetPerson>` | `` | The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section. |
| `Access` | `ShareSheetAccess?` | `` | Selected Value; null or unknown falls back to the first access level. |

## Implementation notes

Morphing share button and sharing sheet matching official Arc `ShareSheet` 1:1: a pill trigger that springs into a 384 px floating panel (or a draggable bottom sheet on viewports &lt;= 520 px) featuring scheme-stripped copyable link with green "Copied" / "Retry" pill, collapsible access-level accordion, async spinning channel pills, deterministic OKLCH-seeded quick-share avatars with flying-avatar recipient chips and accent selection rings/check badges, rolling Send count button with stiff-spring empty-recipients shake, and a 304 px post-send confirmation card with overlapping avatars, Undo, and Done. All continuous motion runs via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Morphing share button and sharing sheet matching official Arc `ShareSheet` 1:1: a pill trigger that springs into a 384 px floating panel (or a draggable bottom sheet on viewports &lt;= 520 px) featuring scheme-stripped copyable link with green "Copied" / "Retry" pill, collapsible access-level accordion, async spinning channel pills, deterministic OKLCH-seeded quick-share avatars with flying-avatar recipient chips and accent selection rings/check badges, rolling Send count button with stiff-spring empty-recipients shake, and a 304 px post-send confirmation card with overlapping avatars, Undo, and Done.
- All continuous motion runs via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Morphing share button and sharing sheet matching official Arc `ShareSheet` 1:1: a pill trigger that springs into a 384 px floating panel (or a draggable bottom sheet on viewports &lt;= 520 px) featuring scheme-stripped copyable link with green "Copied" / "Retry" pill, collapsible access-level accordion, async spinning channel pills, deterministic OKLCH-seeded quick-share avatars with flying-avatar recipient chips and accent selection rings/check badges, rolling Send count button with stiff-spring empty-recipients shake, and a 304 px post-send confirmation card with overlapping avatars, Undo, and Done.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ShareSheet

Expandable share targets bar with quick copy confirmation.

````csharp
using AwA.Arc.Special;

new ShareSheet();
````

## Related

- [Action morph](https://awaui.com/arc/components/action-morph.md): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ShareSheet.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
