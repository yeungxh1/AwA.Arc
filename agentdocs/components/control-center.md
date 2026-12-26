# Control center

> Compact quick-settings tile grid inspired by OS control centers.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.ControlCenter`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/control-center
- Canonical markdown: https://awaui.com/arc/components/control-center.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need compact quick-settings tile grid inspired by OS control centers.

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

new ControlCenter();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveDetail` | `ControlCenterDetail` | `ControlCenterDetail.None` | `set` | `configuration` | Which detail is currently open (None, Focus, or Notifications). |
| `AreNotificationsOn` | `bool` | `true` | `set` | `configuration` | Whether notifications are enabled (default true). |
| `FocusSession` | `ControlCenterFocusSession?` | `null` | `set` | `configuration` | Optional running focus session. |
| `InitialFocusMinutes` | `int?` | `null` | `set` | `configuration` | Optional initial focus duration in minutes when InitialFocusModeId is specified. |
| `InitialFocusModeId` | `string?` | `null` | `set` | `configuration` | Convenience prop to start a focus session in a named mode on initial mount (e.g. "recharge"). |
| `IsFlush` | `bool?` | `null` | `set` | `configuration` | Optional explicit flush-layout override (drops outer border, radius, shadow, and fill). |
| `IsPresenting` | `bool` | `false` | `set` | `configuration` | Whether presenting mode is active (default false). |
| `Labels` | `ControlCenterLabels` | `ControlCenterLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional explicit motion level override (Full, Reduced, or Off). |
| `PanelWidth` | `double?` | `null` | `set` | `configuration` | Optional explicit panel width (clamped to 360px; &lt;= 312px enters compact layout). |
| `TextSize` | `int` | `100` | `set` | `configuration` | Text size in percent, 85 to 130 in steps of 5 (default 100). |
| `TimeProvider` | `TimeProvider?` | `null` | `set` | `configuration` | Clock for session end times (defaults to System). |
| `Title` | `string` | `"Studio controls"` | `set` | `configuration` | Panel accessible name (synced with Labels when Labels is not explicitly supplied). |
| `Volume` | `int` | `64` | `set` | `configuration` | Alert volume, 0 to 100 (default 64). |
| `Channels` | `IReadOnlyList<ControlCenterChannel>?` | `null` | `set` | `data` | Notification channels shown in the Notifications detail; defaults to the 3 sample channels. |
| `FocusModes` | `IReadOnlyList<ControlCenterFocusMode>?` | `null` | `set` | `data` | Focus modes shown in the mode bar; defaults to the 3 studio sample modes. |
| `People` | `IReadOnlyList<ControlCenterPerson>?` | `null` | `set` | `data` | People always let through; pass an empty array to hide the footer row, or null for the 3 sample people. |
| `OnDetailClosed` | `Action<ControlCenterDetail>?` | `null` | `set` | `callback` | Raised when a detail starts to close. |
| `OnDetailOpened` | `Action<ControlCenterDetail>?` | `null` | `set` | `callback` | Raised when a detail starts to open. |
| `OnStateChange` | `Action<ControlCenterState, ControlCenterChangeReason>?` | `null` | `set` | `callback` | Raised after every state change with both state snapshot and ControlCenterChangeReason. |
| `OnStateChanged` | `Action<ControlCenterState>?` | `null` | `set` | `callback` | Raised after every state change with the full ControlCenterState snapshot. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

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

### `ControlCenterChangeReason` (enum)

What changed in a ControlCenter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FocusStarted` | `` | `0` | A focus session started (from the tile or Start session). |
| `FocusUpdated` | `` | `1` | The running session got a new mode or length (Update session). |
| `FocusEnded` | `` | `2` | The session ended (from the tile or End session). |
| `NotificationsToggled` | `` | `3` | Notifications were turned on or off (the tile or the master switch). |
| `ChannelToggled` | `` | `4` | A channel's switch changed. |
| `PresentingToggled` | `` | `5` | Presenting was turned on or off. |
| `VolumeChanged` | `` | `6` | The alert volume changed (once per whole percent while dragging). |
| `TextSizeChanged` | `` | `7` | The text size changed (once per step while dragging). |

### `ControlCenterChannel` (record)

A notification channel of a ControlCenter: a row with its own switch in the Notifications detail. Its on/off state survives turning all notifications off and on again.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `DefaultOn` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ControlCenterDetail` (enum)

Which detail of a ControlCenter is open.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No detail: the tiles and meters are showing. |
| `Focus` | `` | `1` | The Focus detail: mode switch, session-length dial and session buttons. |
| `Notifications` | `` | `2` | The Notifications detail: the master switch, one switch per channel and who is always let through. |

### `ControlCenterFocusMode` (record)

A focus mode of a ControlCenter: one segment of the mode switch in the Focus detail, with the icon the Focus tile shows while a session in this mode runs, a one-line description under the switch and the session length the dial jumps to when the mode is picked.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `DefaultMinutes` | `int` | `` | Numeric value supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |

### `ControlCenterFocusSession` (record)

A running focus session: the mode, its length and the moment it ends.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ModeId` | `string` | `` | Text data supplied by the consuming application. |
| `Minutes` | `int` | `` | Numeric value supplied by the consuming application. |
| `Until` | `DateTimeOffset` | `` | The line with the end of a session, given the formatted time ("Until 12:13 PM"). |

### `ControlCenterLabels` (class)

The words and formats of a ControlCenter: tile titles and states, meter labels, detail titles, button names and the accessible names and value texts. Replace the object (or set its properties) to translate or reword; sentences with numbers or times are delegates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `PanelName` | `string` | `` | The panel's accessible name ("Quick settings"). |
| `FocusTitle` | `string` | `` | The Focus tile's title while no session runs, and the Focus detail's title ("Focus"). |
| `NotificationsTitle` | `string` | `` | The Notifications tile's title and the Notifications detail's title ("Notifications"). |
| `PresentingTitle` | `string` | `` | The Presenting tile's title ("Presenting"). |
| `Off` | `string` | `` | The state line of a tile that is off ("Off"). |
| `NotificationsPaused` | `string` | `` | The Notifications tile's state line while notifications are off ("Paused"). |
| `PresentingOn` | `string` | `` | The Presenting tile's state line while presenting ("Popups held back"). |
| `VolumeLabel` | `string` | `` | The volume meter's label ("Alert volume"). |
| `TextSizeLabel` | `string` | `` | The text-size meter's label ("Text size"). |
| `TextPreview` | `string` | `` | The sample that grows and shrinks with the text size ("Aa"). |
| `FocusSettingsName` | `string` | `` | The Focus tile's chevron ("Focus session settings"). |
| `ChannelSettingsName` | `string` | `` | The Notifications tile's chevron ("Notification channels"). |
| `Close` | `string` | `` | The detail's close button ("Close"). |
| `ModeGroupName` | `string` | `` | The accessible name of the mode switch ("Mode"). |
| `SessionLengthName` | `string` | `` | The accessible name of the dial ("Session length"). |
| `MinutesUnit` | `string` | `` | The unit after the dial's number ("min"). |
| `StartSession` | `string` | `` | The button that starts a session ("Start session"). |
| `UpdateSession` | `string` | `` | The button that applies a new mode or length to the running session ("Update session"). |
| `EndSession` | `string` | `` | The button that ends the running session ("End session"). |
| `AllNotifications` | `string` | `` | The master switch's label in the Notifications detail ("Every notification"). |
| `AllNotificationsDescription` | `string` | `` | The master switch's second line ("Master switch for every channel"). |
| `FormatTime` | `Func<DateTimeOffset, string>` | `` | Formats a clock time: the end of a session. The default is the short en-US time without a leading zero ("12:13 PM"), whatever the current culture. |
| `Until` | `Func<string, string>` | `` | The line with the end of a session, given the formatted time ("Until 12:13 PM"). |
| `ChannelCount` | `Func<int, int, string>` | `` | The Notifications tile's state line: channels on, channels in all ("2 of 3 channels"). |
| `Percent` | `Func<int, string>` | `` | A meter's value ("64%"). |
| `DialValueText` | `Func<int, string, string>` | `` | The dial's value text for assistive technology: minutes and the formatted end ("50 minutes, until 12:13 PM"). |
| `PeopleSentence` | `Func<IReadOnlyList<string>, string>` | `` | The footer of the Notifications detail, given the first names of the people ("Always let through: Mara, Oskar and Ines"; four or more: "Always let through: Mara, Oskar and 2 more"). |

### `ControlCenterPerson` (record)

Someone whose messages are always let through during a focus session, shown as an avatar in the footer of the Notifications detail. Without an Avatar bitmap the avatar shows the initials on a generated OKLCH gradient.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Avatar` | `Bitmap?` | `` | Structured data supplied by the consuming application. |

### `ControlCenterState` (record)

Snapshot of everything a ControlCenter controls, reported after every change. Keeps the original 5 positional properties first for full backwards compatibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Volume` | `int` | `` | Numeric value supplied by the consuming application. |
| `TextSize` | `int` | `` | Numeric value supplied by the consuming application. |
| `AreNotificationsOn` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsPresenting` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ActiveFocusModeId` | `string?` | `` | Text data supplied by the consuming application. |
| `Focus` | `ControlCenterFocusSession?` | `` | The Focus detail: mode switch, session-length dial and session buttons. |
| `Channels` | `IReadOnlyDictionary<string, bool>?` | `` | Collection data supplied by the consuming application. |
| `NotificationsOn` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Presenting` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

A quick settings panel (Arc Control center, design reference): a 360 × 396 surface with a wide Focus tile, Notifications and Presenting tiles, and two 28-segment elastic meters for alert volume and text size. A tile toggles in place with icon blur-pop and status blur-roll swaps; the chevron of Focus and Notifications morphs the tile into an in-panel detail over a light scrim while the main tiles become inert. The Focus detail picks a mode with a spring-gliding pill bar, sets session length on a 120-minute dial (relative angular drag, angle unwrapping, rubber-band resistance past 5 and 120, 5-minute snap), and starts, updates, or ends the session. The Notifications detail offers a master switch, per-channel switches (dimmed to 0.45 when paused yet still interactive), and an overlapping OKLCH avatar strip for people always let through. All animations run via DrawingSurface + imperative style overrides with ZERO per-frame DOM rebuilds.

## Accessibility and interaction

- A quick settings panel (Arc Control center, design reference): a 360 × 396 surface with a wide Focus tile, Notifications and Presenting tiles, and two 28-segment elastic meters for alert volume and text size.
- A tile toggles in place with icon blur-pop and status blur-roll swaps; the chevron of Focus and Notifications morphs the tile into an in-panel detail over a light scrim while the main tiles become inert.
- The Focus detail picks a mode with a spring-gliding pill bar, sets session length on a 120-minute dial (relative angular drag, angle unwrapping, rubber-band resistance past 5 and 120, 5-minute snap), and starts, updates, or ends the session.

## Motion

- A tile toggles in place with icon blur-pop and status blur-roll swaps; the chevron of Focus and Notifications morphs the tile into an in-panel detail over a light scrim while the main tiles become inert.
- The Focus detail picks a mode with a spring-gliding pill bar, sets session length on a 120-minute dial (relative angular drag, angle unwrapping, rubber-band resistance past 5 and 120, 5-minute snap), and starts, updates, or ends the session.
- All animations run via DrawingSurface + imperative style overrides with ZERO per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ControlCenter

Compact quick-settings tile grid inspired by OS control centers.

````csharp
using AwA.Arc.Special;

new ControlCenter();
````

## Related

- [Holo card](https://awaui.com/arc/components/holo-card.md): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](https://awaui.com/arc/components/card-mirror-form.md): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](https://awaui.com/arc/components/card-to-article.md): Summary card expanding smoothly into a full editorial article.
- [Link unfurl](https://awaui.com/arc/components/link-unfurl.md): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](https://awaui.com/arc/components/sheet-stack.md): Layered depth-scaled stacked modal sheets.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/ControlCenter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
