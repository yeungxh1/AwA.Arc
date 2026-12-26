# Undo toast

> Actionable countdown undo toast bar with vector ring sweep.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Controls`
- Class: `AwA.Arc.Special.UndoToast`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/undo-toast
- Canonical markdown: https://awaui.com/arc/components/undo-toast.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need actionable countdown undo toast bar with vector ring sweep.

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

new UndoToast();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoStart` | `bool` | `true` | `set` | `configuration` | Whether the countdown ticks automatically while shown (default true). |
| `DefaultOpen` | `bool` | `true` | `set` | `configuration` | Initial open state when IsOpen is null (default true for immediate standalone preview; set false when driving via ShowAsync). |
| `Duration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long the action can be undone (5 seconds by default); time under the pointer or with focus inside does not count. |
| `IsCountdownVisible` | `bool` | `true` | `set` | `configuration` | Whether the 28px countdown ring with centered seconds is shown (default true). |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Controlled visibility override. Leave null for uncontrolled / imperative Show(string, TimeSpan?) usage. |
| `IsShortcutEnabled` | `bool` | `true` | `set` | `configuration` | Whether Ctrl+Z / Cmd+Z undoes the action while the toast is open, unless a text input has focus (default true). |
| `IsSwipeToDismissEnabled` | `bool` | `true` | `set` | `configuration` | Whether horizontal/downward swipe-to-dismiss with rubber-band physics is enabled (default true). |
| `Labels` | `UndoToastLabels` | `UndoToastLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MaxToastWidth` | `double` | `416` | `set` | `configuration` | Maximum toast width in logical pixels (official token: 416px). |
| `Message` | `string` | `"Conversation archived"` | `set` | `configuration` | The message of the action the toast was showing. |
| `MinToastWidth` | `double` | `280` | `set` | `configuration` | Minimum toast width in logical pixels (official token: 280px). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to theme ArcThemeManager motion level). |
| `ReopenText` | `string` | `"Trigger toast"` | `set` | `configuration` | Label for the optional reopen trigger button when ShowReopenTrigger is true. |
| `ShowProgressBar` | `bool` | `false` | `set` | `configuration` | Whether to draw an additional subtle bottom progress hairline synced to the countdown (default false). |
| `ShowReopenTrigger` | `bool` | `false` | `set` | `configuration` | Whether to render a compact reopen trigger pill when the toast is closed (default false: collapses cleanly to zero footprint). |
| `ShowUndoConfirmation` | `bool` | `true` | `set` | `configuration` | Whether clicking Undo plays a brief checkmark + "Restored" confirmation morph before exiting (default true). |
| `UndoCommand` | `ICommand?` | `null` | `set` | `configuration` | Optional command executed when the action is undone. |
| `UndoCommandParameter` | `object?` | `null` | `set` | `configuration` | Optional parameter passed to UndoCommand. |
| `UndoText` | `string` | `"Undo"` | `set` | `configuration` | The undo button's label. |
| `OnClosed` | `Action<UndoToastCloseReason>?` | `null` | `set` | `callback` | Raised when the toast closes with the close reason. |
| `OnClosedDetailed` | `Action<UndoToastClosedEventArgs>?` | `null` | `set` | `callback` | Raised when the toast closes with full UndoToastClosedEventArgs (reason + message). |
| `OnReady` | `Action<UndoToast>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can hold a reference for Show(string, TimeSpan?) and ShowAsync. |
| `OnUndo` | `Action?` | `null` | `set` | `callback` | Raised when the action is undone. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer toast container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `DisplaySeconds` | `int` | `not extracted` | `get` | `read-only` | Read-only display seconds state exposed by the component. |
| `IsPaused` | `bool` | `not extracted` | `get` | `read-only` | Read-only is paused state exposed by the component. |
| `IsShowing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is showing state exposed by the component. |
| `Progress` | `double` | `not extracted` | `get` | `read-only` | Read-only progress state exposed by the component. |
| `Remaining` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only remaining state exposed by the component. |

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

### `UndoToastCloseReason` (enum)

Why an UndoToast closed. Mirrors `TKCode.Arc.UndoToastCloseReason` with backwards-compatible aliases.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TimedOut` | `` | `0` | The countdown ran out: the action stands. |
| `Timeout` | `` | `0` | Backwards-compatible alias for TimedOut. |
| `Undone` | `` | `1` | The Undo button, the undo shortcut or Undo: the action is to be reverted. |
| `Dismissed` | `` | `2` | The dismiss button, Escape, swipe-to-dismiss, or Dismiss: the action stands. |
| `Replaced` | `` | `3` | A newer action was shown in the same toast: the earlier one stands. |
| `Programmatic` | `` | `4` | Closed programmatically. |

### `UndoToastClosedEventArgs` (class)

Detailed close notification arguments mirroring `TKCode.Arc.UndoToastClosedEventArgs`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reason` | `UndoToastCloseReason` | `` | How the toast closed; only Undone asks for the action to be reverted. |
| `Message` | `string?` | `` | The message of the action the toast was showing. |
| `IsUndone` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ReasonName` | `string` | `` | Text data supplied by the consuming application. |

### `UndoToastLabels` (class)

The words an UndoToast gives assistive technology and confirmation feedback, in English by default. Replace the whole object to translate or reword them. Mirrors `TKCode.Arc.UndoToastLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dismiss` | `string` | `` | The dismiss button's accessible name. |
| `UndoName` | `Func<string, string, string>` | `` | The undo button's accessible name, from its label and the message: "Undo: Conversation archived". |
| `ShortcutHint` | `Func<string, string>` | `` | The toast's shortcut help text: "Press Ctrl+Z to undo" or "Press ⌘Z to undo". |
| `Restored` | `string` | `` | Confirmation label shown briefly when the action is undone and confirmation morph is enabled. |

## Implementation notes

A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance. Rendered via DrawingSurface + imperative SetStyleOverrides with zero per-frame DOM rebuilds.

## Accessibility and interaction

- A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.

## Motion

- A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- A floating undo toast for reversible actions ("Conversation archived") with a 28px vector countdown ring and centered tabular seconds, pointer/focus hover pause with smooth ring dim, spring entrance/exit (slide + scale + blur), swipe-to-dismiss rubber-band physics, Undo confirmation morph ("Restored" + checkmark), global Ctrl/Cmd+Z undo shortcut (respecting focused text inputs), Escape/Enter keyboard support, and Full/Reduced/Off motion compliance.

## Performance

- Rendered via DrawingSurface + imperative SetStyleOverrides with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### UndoToast

Actionable countdown undo toast bar with vector ring sweep.

````csharp
using AwA.Arc.Special;

new UndoToast();
````

## Related

- [ToC progress](https://awaui.com/arc/components/toc-progress.md): Scroll-linked reading progress table-of-contents rail.
- [Confirm popover](https://awaui.com/arc/components/confirm-popover.md): Compact anchored destructive confirmation popover.
- [Window range](https://awaui.com/arc/components/window-range.md): Sliding time-window range selector with live area chart.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Messages/UndoToast.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
