# Provider keys

> API key vault selector for OpenAI, Anthropic, Google and local models.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ProviderKeys`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/provider-keys
- Canonical markdown: https://awaui.com/arc/components/provider-keys.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need API key vault selector for OpenAI, Anthropic, Google and local models.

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
new ProviderKeys
{
    Providers = ProviderKeysPresets.DefaultProviders,
    Keys = ProviderKeysPresets.DefaultKeys,
    Simulation = new ProviderKeysSimulation(),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `"Keys are encrypted at rest and verified before saving."` | `set` | `configuration` | Subtitle text under the heading; null or empty hides it. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Displays placeholder skeleton bars with exact row geometry while keys load. |
| `Labels` | `ProviderKeysLabels` | `Default` | `set` | `configuration` | All visible copy, format messages, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance override. |
| `NarrowWidth` | `double` | `560` | `set` | `configuration` | Card width below which rows and form stack (default 560 px). |
| `RevealDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long a revealed key stays visible before masking itself again (default 5 seconds). |
| `Simulation` | `ProviderKeysSimulation?` | `Default simulation` | `set` | `configuration` | Built-in simulated verifier when TestKey is null; set explicitly to null to fail with Labels.NoKeyTest. |
| `Title` | `string?` | `"Provider API Keys"` | `set` | `configuration` | Card heading; null or empty hides it. |
| `UndoDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long Undo stays after a removal before OnKeyRemoved is invoked (default 5 seconds). |
| `Keys` | `IReadOnlyList<ProviderKey>?` | `DefaultKeys` | `set` | `data` | Stored keys per provider (Connected, Invalid, Unset); omit Value to keep full keys server-only. |
| `Providers` | `IReadOnlyList<ProviderKeyProvider>?` | `DefaultProviders` | `set` | `data` | Ordered provider catalog with key prefix, minimum length, monogram, and optional SVG mark/color. |
| `Footer` | `string?` | `"Keys are encrypted at rest and only used for requests you make."` | `set` | `slot` | Quiet encryption note under the list; null or empty hides it. |
| `OnKeyCopied` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a key is copied to the clipboard. |
| `OnKeyRemoved` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a removal's undo window closes and sticks (or immediately when UndoDuration is zero). |
| `OnKeySaved` | `Action<ProviderKey>?` | `null` | `set` | `callback` | Invoked when a key is added, rotated, or retested and connected (backward-compatible callback). |
| `OnKeySavedDetail` | `Action<ProviderKeySavedEventArgs>?` | `null` | `set` | `callback` | Invoked when a new or rotated key passed its test with mode detail (1:1 TKCode.Arc). |
| `OnKeysChanged` | `Action<ProviderKeysChangedEventArgs>?` | `null` | `set` | `callback` | Invoked on every change to the keys list (Added, Rotated, Removed, Restored, Retested). |
| `OnReady` | `Action<ProviderKeys>?` | `null` | `set` | `callback` | Optional mount callback exposing the live component instance for inspection/testing. |
| `TestKey` | `Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>?` | `null` | `set` | `callback` | Async server verification handler for Add, Rotate, and Retest actions. |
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

### `ProviderKey` (record)

Stored provider key state displayed in ProviderKeys. Pass Value to enable reveal and copy, or only Last4 when your server never returns full keys (the row then shows the masked key and disables both).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `` | The provider's id. |
| `Status` | `ProviderKeyStatus` | `` | Structured data supplied by the consuming application. |
| `Value` | `string?` | `` | Primary value carried by the model. |
| `Last4` | `string?` | `` | Text data supplied by the consuming application. |
| `LastUsed` | `string?` | `` | Text data supplied by the consuming application. |
| `Error` | `string?` | `` | Why the key was rejected ("401 Unauthorized"). |
| `LastUsedAt` | `DateTimeOffset?` | `` | When the key was last used for a request; null falls back to LastUsed or "Never used". |
| `CheckedAt` | `DateTimeOffset?` | `` | When the key was last tested. |
| `DisplayLast4` | `string` | `` | Text data supplied by the consuming application. |

### `ProviderKeyProvider` (record)

Provider definition describing id, name, key prefix, minimum length, and optional mark/monogram/tint.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `KeyPrefix` | `string` | `` | Text data supplied by the consuming application. |
| `MinimumLength` | `int` | `` | Numeric value supplied by the consuming application. |
| `MarkSvg` | `string?` | `` | Optional SVG markup for a custom 24x24 mark; null shows Monogram in a tinted square. |
| `Monogram` | `string?` | `` | Optional letters shown when there is no MarkSvg; null uses the first letter of Name. |
| `MarkColor` | `Color?` | `` | Optional mark tint color; null uses the foreground/surface-muted palette. |

### `ProviderKeySaveMode` (enum)

Whether a saved key was added to an empty row or replaced an existing key.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Add` | `` | `0` | The row had no key. |
| `Rotate` | `` | `1` | The key replaced the one the row had (rotation). |

### `ProviderKeySavedEventArgs` (record)

Arguments of OnKeySavedDetail.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `` | The provider's id. |
| `Key` | `string` | `` | The pasted key when adding or rotating; null when retesting the stored key (test it on your server by provider). |
| `Mode` | `ProviderKeySaveMode` | `` | Structured data supplied by the consuming application. |

### `ProviderKeyStatus` (enum)

Connection health of a stored API key in ProviderKeys.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Unset` | `` | `0` | No key is stored for the provider: the row reads "Not set" and offers Add key. |
| `Connected` | `` | `1` | The key passed its last test. |
| `Invalid` | `` | `2` | The provider rejected the key; Error says why. |

### `ProviderKeyTestRequest` (class)

What TestKey is asked to test.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `` | The provider's id. |
| `Key` | `string?` | `` | The pasted key when adding or rotating; null when retesting the stored key (test it on your server by provider). |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the form closes or the card leaves the screen. |

### `ProviderKeyTestResult` (class)

The outcome of a key test.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsOk` | `bool` | `` | Whether the provider accepted the key. |
| `Detail` | `string?` | `` | An optional note on success ("12 models available"). |
| `Error` | `string?` | `` | Why the key was rejected ("401 Unauthorized"). |

### `ProviderKeysChange` (enum)

What changed in Keys.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Added` | `` | `0` | A key was added to an empty row and passed its test. |
| `Rotated` | `` | `1` | A key was replaced by a new one that passed its test. |
| `Removed` | `` | `2` | A key was removed (Undo is still on screen). |
| `Restored` | `` | `3` | A removed key was put back with Undo. |
| `Retested` | `` | `4` | A stored key was tested again and its status updated. |

### `ProviderKeysChangedEventArgs` (record)

Arguments of OnKeysChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Keys` | `IReadOnlyList<ProviderKey>` | `` | Collection data supplied by the consuming application. |
| `Provider` | `string` | `` | The provider's id. |
| `Change` | `ProviderKeysChange` | `` | Structured data supplied by the consuming application. |

### `ProviderKeysLabels` (class)

Every word ProviderKeys shows or says, in English by default. Replace the whole object to localize or reword; words that name a provider, a prefix, a time or an error are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Connected` | `string` | `` | The status of a key that passed its last test. |
| `Invalid` | `string` | `` | The status of a key the provider rejected. |
| `NotSet` | `string` | `` | The status of a row without a key. |
| `Testing` | `string` | `` | The status while a stored key is tested again. |
| `NoKey` | `string` | `` | The key line of a row without a key. |
| `KeyRemoved` | `string` | `` | The key line after a removal, while Undo is on screen. |
| `NeverUsed` | `string` | `` | The last-used line of a key that has never been used. |
| `LastUsed` | `Func<TimeSpan, string>` | `` | The last-used line, from how long ago the key was used: "Used just now", "Used 5 min ago". |
| `Rejected` | `string` | `` | The last-used line of an invalid key without an error of its own. |
| `AddKey` | `string` | `` | The Add key button of an empty row. |
| `Undo` | `string` | `` | The Undo button after a removal. |
| `Cancel` | `string` | `` | The form's Cancel button. |
| `Save` | `string` | `` | The form's Save button. |
| `InputLabel` | `Func<string, string>` | `` | The form's input label, from the provider's name: "{provider} API key". |
| `FormHint` | `Func<string, string, string>` | `` | The helper line before anything is typed, from the provider's name and prefix. |
| `WrongPrefix` | `Func<string, string, string>` | `` | The format error of a key with the wrong start, from the provider's name and prefix. |
| `BadCharacters` | `string` | `` | The format error of a key with characters keys never have. |
| `TooShort` | `string` | `` | The format error of a key that is too short. |
| `LooksRight` | `string` | `` | The helper line of a key whose format looks right. |
| `TestingConnection` | `string` | `` | The helper line while a pasted key is tested. |
| `ConnectedDetail` | `Func<string, string>` | `` | The helper line once a pasted key passed, with the test's note when it gave one. |
| `RejectedDetail` | `Func<string, string>` | `` | The helper line of a rejected key, from the error. |
| `UnknownError` | `string` | `` | The error used when a test fails without saying why. |
| `NoKeyTest` | `string` | `` | The reason a test fails when the card has neither a key test nor a simulation. |
| `RevealName` | `Func<string, string>` | `` | The name of the reveal toggle, from the provider's name. |
| `CopyName` | `Func<string, string>` | `` | The name of the copy button, from the provider's name. |
| `RotateName` | `Func<string, string>` | `` | The name of the rotate button, from the provider's name. |
| `RemoveName` | `Func<string, string>` | `` | The name of the remove button, from the provider's name. |
| `AddName` | `Func<string, string>` | `` | The name of the Add key button, from the provider's name. |
| `UndoName` | `Func<string, string>` | `` | The name of the Undo button, from the provider's name. |
| `RetestName` | `Func<string, string, string, string>` | `` | The name of the status button, from the provider's name, the status and the rejection reason (or null). |
| `ValueHidden` | `string` | `` | Why reveal and copy are off when only the last four characters are known. |
| `RevealedAnnouncement` | `Func<string, int, string>` | `` | Announced when a key is revealed, from the provider's name and the seconds it stays. |
| `HiddenAnnouncement` | `Func<string, string>` | `` | Announced when a revealed key is masked again. |
| `CopiedAnnouncement` | `Func<string, string>` | `` | Announced when a key was copied. |
| `PassedAnnouncement` | `Func<string, string>` | `` | Announced when a key passed its test. |
| `FailedAnnouncement` | `Func<string, string, string>` | `` | Announced when a key was rejected, from the provider's name and the error. |
| `SavedAnnouncement` | `Func<string, ProviderKeySaveMode, string>` | `` | Announced when a new key was saved. |
| `RemovedAnnouncement` | `Func<string, int, string>` | `` | Announced when a key was removed, from the provider's name and the seconds Undo stays. |
| `RestoredAnnouncement` | `Func<string, string>` | `` | Announced when Undo put a key back. |
| `Simulated` | `string` | `` | Added to test announcements when no TestKey is set. |

### `ProviderKeysSimulation` (class)

Simulated key tests for a ProviderKeys without TestKey, for demos and prototypes: after Delay, retesting a stored key whose status is Invalid fails again with its own error (or RejectedError), and every other test connects. Nothing is sent anywhere, and the card adds "Simulated, nothing was sent." to what it announces.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `` | How long a simulated test takes (700ms by default: under a second). |
| `RejectedError` | `string?` | `` | The error a stored invalid key fails with when it has none of its own; null uses the card's unknown error. |

## Implementation notes

Bring-your-own-key settings card (1:1 fidelity port of official `TKCode.Arc.ProviderKeys`) built on retained DrawingSurface layers and imperative DOM overrides driven by a single UIClock loop with zero per-frame DOM rebuilds : Per-provider rows with tinted mark/monogram, crossfading masked key (`sk-••••4f2a`), icon+label status (`Connected`, `Invalid`, `Not set`, `Testing`), and relative last-used metadata. Timed 5-second reveal with Eye/EyeOff scale+fade swap and linearly draining hairline countdown ring, one-click Copy with 1.5 s check morph, Rotate, and Remove with inline draining Undo ring. Spring-animated inline Add/Rotate form drawer with live prefix/character/length validation, async TestKey or Simulation verification, 270° spinner, animated green checkmark draw-in, 650 ms Connected hold, and cancellation on close/unmount. Loading skeleton shimmer rows, ProviderKeysLabels localization, responsive wide/narrow layout, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

1:1 fidelity Arc ProviderKeys BYOK vault built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Timed 5-second reveal with Eye/EyeOff scale+fade swap and linearly draining hairline countdown ring, one-click Copy with 1.5 s check morph, Rotate, and Remove with inline draining Undo ring.
- Spring-animated inline Add/Rotate form drawer with live prefix/character/length validation, async TestKey or Simulation verification, 270° spinner, animated green checkmark draw-in, 650 ms Connected hold, and cancellation on close/unmount.
- Loading skeleton shimmer rows, ProviderKeysLabels localization, responsive wide/narrow layout, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Loading skeleton shimmer rows, ProviderKeysLabels localization, responsive wide/narrow layout, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive BYOK vault with verification & countdown rings

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: reveal a key for 5 s with a hairline countdown ring, copy with 1.5 s check morph, click any status to retest with a 270° spinner, expand the spring Add/Rotate drawer for live prefix validation, or remove a key with a 5 s Undo ring.

````csharp
new ProviderKeys
{
    Providers = ProviderKeysPresets.DefaultProviders,
    Keys = ProviderKeysPresets.DefaultKeys,
    Simulation = new ProviderKeysSimulation(),
};
````

### Server-only keys (Last4 only)

When your backend never returns full API keys to the client, pass only Last4 and leave Value null. Masked keys still display cleanly, Reveal and Copy automatically disable, and Rotate / Retest / Remove continue working.

````csharp
new ProviderKeys
{
    Keys = ProviderKeysPresets.ServerOnlyKeys,
};
````

### Loading skeleton shimmer

Set IsLoading = true while fetching stored keys from your API to preserve exact row geometry with an OKLab-interpolated shimmer pulse.

````csharp
new ProviderKeys
{
    IsLoading = true,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderKeys.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
