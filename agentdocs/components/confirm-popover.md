# Confirm popover

> Compact anchored destructive confirmation popover.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Controls`
- Class: `AwA.Arc.Special.ConfirmPopover`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/confirm-popover
- Canonical markdown: https://awaui.com/arc/components/confirm-popover.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need compact anchored destructive confirmation popover.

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

new ConfirmPopover();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Alignment` | `ConfirmPopoverAlignment` | `ConfirmPopoverAlignment.Center` | `set` | `configuration` | Alignment along the trigger edge (defaults to Center). |
| `CancelText` | `string` | `"Cancel"` | `set` | `configuration` | Cancel action label. |
| `Command` | `ICommand?` | `null` | `set` | `configuration` | Optional ICommand executed after confirmation succeeds. |
| `CommandParameter` | `object?` | `null` | `set` | `configuration` | Optional parameter passed to Command. |
| `ConfirmText` | `string` | `"Delete"` | `set` | `configuration` | Confirm action verb label (e.g. "Delete", "Publish", "Revoke key"). |
| `ConfirmationPlaceholder` | `string?` | `null` | `set` | `configuration` | Optional placeholder for the typed confirmation input. |
| `Icon` | `SvgDocument?` | `SvgDocument` | `set` | `configuration` | Mark glyph beside the question (defaults to TriangleAlert); set to `null` to hide the mark. |
| `InitialFocus` | `ConfirmPopoverFocus` | `ConfirmPopoverFocus.Cancel` | `set` | `configuration` | Which button receives keyboard focus when the popover opens (defaults to Cancel). |
| `IsDestructive` | `bool` | `true` | `set` | `configuration` | True (default) for a destructive action using Danger color tokens; false uses Accent/Primary unless Tone is specified. |
| `IsOpen` | `bool?` | `null` | `set` | `configuration` | Controlled open state; when null, the popover manages its own open state. |
| `Message` | `string?` | `"All environments, deployments, and logs will be permanently removed."` | `set` | `configuration` | Optional secondary line explaining the consequence; null or empty hides it. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (Full / Reduced / Off). |
| `Offset` | `double` | `6` | `set` | `configuration` | Gap between trigger edge and popover/caret tip in logical pixels (default 6 px). |
| `Placement` | `ConfirmPopoverPlacement` | `ConfirmPopoverPlacement.Bottom` | `set` | `configuration` | Preferred side of the trigger (flips automatically when near a viewport edge). |
| `RequireConfirmationText` | `string?` | `null` | `set` | `configuration` | Optional confirmation phrase the user must type before Confirm becomes enabled. |
| `ShowArrow` | `bool` | `true` | `set` | `configuration` | Whether to render the integrated directional pointer caret facing the trigger (default true). |
| `Title` | `string` | `"Delete this project?"` | `set` | `configuration` | Short, specific confirmation question (e.g. "Delete these notes?"). |
| `Tone` | `ConfirmPopoverTone?` | `null` | `set` | `configuration` | Optional explicit semantic tone overriding IsDestructive (Destructive, Accent, Warning, Neutral). |
| `TriggerText` | `string` | `"Delete project"` | `set` | `configuration` | Label for the built-in trigger button when Trigger is not supplied. |
| `ZOrder` | `int` | `60` | `set` | `configuration` | Optional portal Z-order override (default 60). |
| `Trigger` | `Node?` | `null` | `set` | `slot` | Optional custom trigger node (mirrors `ConfirmPopover.Trigger` / `ConfirmPopover.Attach`). |
| `ConfirmHandler` | `Func<Task<bool>>?` | `null` | `set` | `callback` | Optional async work to run on confirm; shows a spinner and disables Cancel until it returns true (closes) or false/throws (stays open with retry shake). |
| `OnCancel` | `Action?` | `null` | `set` | `callback` | Invoked when the popover is cancelled or dismissed. |
| `OnCancelled` | `Action<ConfirmPopoverCancelledEventArgs>?` | `null` | `set` | `callback` | Detailed cancel callback carrying ConfirmPopoverDismissReason. |
| `OnConfirm` | `Action?` | `null` | `set` | `callback` | Invoked when the action is confirmed. |
| `OnOpenChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when open state changes. |
| `OnReady` | `Action<ConfirmPopover>?` | `null` | `set` | `callback` | Optional callback invoked once mounted with this component instance for imperative control (e.g. ConfirmAsync). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes on the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualPlacement` | `ConfirmPopoverPlacement` | `not extracted` | `get` | `read-only` | Read-only actual placement state exposed by the component. |
| `IsBusy` | `bool` | `not extracted` | `get` | `read-only` | Read-only is busy state exposed by the component. |
| `IsOpenState` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state state exposed by the component. |
| `LastResult` | `string?` | `not extracted` | `get` | `read-only` | Read-only last result state exposed by the component. |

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

### `ConfirmPopoverAlignment` (enum)

Alignment of a ConfirmPopover along its trigger edge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` |  |
| `Center` | `` | `1` |  |
| `End` | `` | `2` |  |

### `ConfirmPopoverCancelledEventArgs` (class)

Event arguments raised when a ConfirmPopover closes without confirming.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reason` | `ConfirmPopoverDismissReason` | `` | How the question was dismissed: Cancel button (Programmatic), Escape, or a press outside. |

### `ConfirmPopoverDismissReason` (enum)

How a ConfirmPopover was dismissed without confirming. Mirrors `TKCode.Arc.Primitives.DismissReason`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Programmatic` | `` | `0` | Dismissed via the Cancel button, trigger toggle, or Close. |
| `Escape` | `` | `1` | Dismissed by pressing Escape. |
| `PressOutside` | `` | `2` | Dismissed by pressing or focusing outside the popover and its trigger. |

### `ConfirmPopoverFocus` (enum)

Initial button focused when a ConfirmPopover opens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Cancel` | `` | `0` | The cancel button (default): a stray Enter keeps the item. |
| `Confirm` | `` | `1` | The confirm button, for actions that are easy to take back. |

### `ConfirmPopoverPlacement` (enum)

Placement side of a ConfirmPopover relative to its trigger.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Bottom` | `` | `0` |  |
| `Top` | `` | `1` |  |
| `Left` | `` | `2` |  |
| `Right` | `` | `3` |  |

### `ConfirmPopoverTone` (enum)

Semantic tone of a ConfirmPopover.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Destructive` | `` | `0` | Destructive action using Arc Danger color tokens. |
| `Accent` | `` | `1` | Non-destructive affirmative action using Arc Accent / Primary tokens. |
| `Warning` | `` | `2` | Cautionary action using Arc Warning tokens. |
| `Neutral` | `` | `3` | Neutral confirmation using muted surface &amp; foreground tokens. |

## Implementation notes

A compact confirmation popover anchored to the control that asks it ("Delete these notes?" with Cancel and an action). Faithfully ports `TKCode.Arc.ConfirmPopover` + `OverlayAnchoredPresence` natively to AwAUI: Unified DrawingSurface floating surface (`SurfaceRaised`, 1 px `Border`, `ShadowFloating`) with seamless directional pointer caret. Official `OverlayAnchoredMotion.Popover` spring scale (0.97 → 1.0, 5 px directional travel on 580 ms `CssSpring`, 160 ms fade; 160 ms exit at half travel / 0.98) with mid-flight reversal and origin-aligned transform. Viewport collision flipping &amp; clamping so the surface and caret always stay in bounds. Destructive, Accent, Warning, and Neutral semantic tones; optional custom Icon (null hides mark). Async ConfirmHandler with 60 fps DrawingSurface spinner cross-fade, disabled Cancel while busy, retry error shake on failure, and confirmed checkmark morph. Optional typed confirmation phrase (RequireConfirmationText), ConfirmAsync awaitable API, and ICommand execution. Initial focus on Cancel (or Confirm), Tab focus trapping, Left/Right arrow switching, Escape &amp; outside-click dismiss with focus restoration, and Full/Reduced/Off motion compliance. All animations execute via InvalidatePaint and imperative SetStyleOverrides with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Initial focus on Cancel (or Confirm), Tab focus trapping, Left/Right arrow switching, Escape &amp; outside-click dismiss with focus restoration, and Full/Reduced/Off motion compliance.

## Motion

- Official `OverlayAnchoredMotion.Popover` spring scale (0.97 → 1.0, 5 px directional travel on 580 ms `CssSpring`, 160 ms fade; 160 ms exit at half travel / 0.98) with mid-flight reversal and origin-aligned transform.
- Async ConfirmHandler with 60 fps DrawingSurface spinner cross-fade, disabled Cancel while busy, retry error shake on failure, and confirmed checkmark morph.
- Initial focus on Cancel (or Confirm), Tab focus trapping, Left/Right arrow switching, Escape &amp; outside-click dismiss with focus restoration, and Full/Reduced/Off motion compliance.
- All animations execute via InvalidatePaint and imperative SetStyleOverrides with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- Faithfully ports `TKCode.Arc.ConfirmPopover` + `OverlayAnchoredPresence` natively to AwAUI: Unified DrawingSurface floating surface (`SurfaceRaised`, 1 px `Border`, `ShadowFloating`) with seamless directional pointer caret.
- Viewport collision flipping &amp; clamping so the surface and caret always stay in bounds.

## Performance

- Async ConfirmHandler with 60 fps DrawingSurface spinner cross-fade, disabled Cancel while busy, retry error shake on failure, and confirmed checkmark morph.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ConfirmPopover

Compact anchored destructive confirmation popover.

````csharp
using AwA.Arc.Special;

new ConfirmPopover();
````

## Related

- [Undo toast](https://awaui.com/arc/components/undo-toast.md): Actionable countdown undo toast bar with vector ring sweep.
- [ToC progress](https://awaui.com/arc/components/toc-progress.md): Scroll-linked reading progress table-of-contents rail.
- [Window range](https://awaui.com/arc/components/window-range.md): Sliding time-window range selector with live area chart.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Overlays/ConfirmPopover.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
