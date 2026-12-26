# Action morph

> Morphing toolbar pill expanding from icon into contextual actions.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Docks and tabs`
- Class: `AwA.Arc.Special.ActionMorph`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/action-morph
- Canonical markdown: https://awaui.com/arc/components/action-morph.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need morphing toolbar pill expanding from icon into contextual actions.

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

new ActionMorph();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Anchor` | `ActionMorphAnchor` | `ActionMorphAnchor.Auto` | `set` | `configuration` | Optional explicit anchor alignment overriding Corner. |
| `BackLabel` | `string` | `"Back"` | `set` | `configuration` | Accessible name of the composer's back button (default `"Back"`). |
| `BusyLabel` | `string` | `"Saving"` | `set` | `configuration` | Text shown beside the spinner while SubmitHandler runs (default `"Saving"`). |
| `CloseLabel` | `string` | `"Close"` | `set` | `configuration` | Accessible name of the close buttons (default `"Close"`). |
| `CloseOnOutsideClick` | `bool` | `true` | `set` | `configuration` | Whether clicking outside the expanded surface collapses it (default `true`). |
| `Corner` | `ActionMorphCorner` | `ActionMorphCorner.End` | `set` | `configuration` | The bottom corner holding the button (End = bottom-right, Start = bottom-left). |
| `EmptyHint` | `string` | `"Write something first"` | `set` | `configuration` | Shown under an empty field on submit when the action specifies no EmptyHint. |
| `ErrorMessage` | `string` | `"Not saved. Try again."` | `set` | `configuration` | Shown under the field when SubmitHandler throws (default `"Not saved. Try again."`). |
| `IsExpanded` | `bool?` | `null` | `set` | `configuration` | Optional controlled expanded state. |
| `Label` | `string` | `"Create"` | `set` | `configuration` | The button's accessible name and the menu's title (default `"Create"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `ResetAfter` | `TimeSpan?` | `null` | `set` | `configuration` | Optional TimeSpan override for ResetAfterMs (mirrors official `ResetAfter`). |
| `ResetAfterMs` | `int` | `1600` | `set` | `configuration` | Milliseconds the success checkmark stays on the button before returning to `+` (default 1600 ms). |
| `Actions` | `IReadOnlyList<ActionMorphAction>?` | `null` | `set` | `data` | The actions shown as menu rows; defaults to a 3-action planner set when null or empty. |
| `OnCollapsed` | `Action?` | `null` | `set` | `callback` | Invoked when the surface folds back into the button. |
| `OnExpanded` | `Action?` | `null` | `set` | `callback` | Invoked when the surface expands from the button. |
| `OnExpandedChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever the expanded state changes (`true` on expand, `false` on collapse). |
| `OnReady` | `Action<ActionMorph>?` | `null` | `set` | `callback` | Invoked with this component instance on mount for imperative control. |
| `OnSubmit` | `Action<ActionMorphSubmission>?` | `null` | `set` | `callback` | Invoked after a submission is accepted. |
| `SubmitHandler` | `Func<ActionMorphSubmission, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async save handler. While running, the submit button swaps to a spinner and BusyLabel; throwing keeps the composer open with its draft and displays ErrorMessage with a shake. Going back or collapsing cancels the token. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentAction` | `ActionMorphAction?` | `not extracted` | `get` | `read-only` | Currently open composer action, or null when not in composer view. |
| `IsSubmitting` | `bool` | `not extracted` | `get` | `read-only` | Read-only is submitting state exposed by the component. |
| `IsSuccess` | `bool` | `not extracted` | `get` | `read-only` | Read-only is success state exposed by the component. |
| `View` | `ActionMorphView` | `not extracted` | `get` | `read-only` | Read-only view state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ActionMorphAction` (class)

One quick action row and its inline composer configuration in ActionMorph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | The button's accessible name and the menu's title (default `"Create"`). |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Glyph` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `` | Text data supplied by the consuming application. |
| `Title` | `string?` | `` | Display title shown in the UI. |
| `Placeholder` | `string?` | `` | Text data supplied by the consuming application. |
| `IsMultiline` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ChoicesLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `Choices` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `DefaultChoice` | `string?` | `` | Text data supplied by the consuming application. |
| `SubmitLabel` | `string` | `` | Text data supplied by the consuming application. |
| `SuccessLabel` | `string` | `` | Text data supplied by the consuming application. |
| `EmptyHint` | `string?` | `` | Shown under an empty field on submit when the action specifies no EmptyHint. |
| `Tag` | `object?` | `` | Structured data supplied by the consuming application. |

### `ActionMorphAnchor` (enum)

Optional explicit anchor alignment for ActionMorph's expanding surface.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Follows Corner (End = bottom-right, Start = bottom-left). |
| `BottomRight` | `` | `1` | Pinned to bottom-right; grows upward and leftward. |
| `BottomLeft` | `` | `2` | Pinned to bottom-left; grows upward and rightward. |
| `TopRight` | `` | `3` | Pinned to top-right; grows downward and leftward. |
| `TopLeft` | `` | `4` | Pinned to top-left; grows downward and rightward. |
| `Center` | `` | `5` | Centered on the trigger; expands symmetrically in all directions. |

### `ActionMorphCorner` (enum)

The bottom corner that holds an ActionMorph's button; the surface opens upward and away from it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `End` | `` | `0` | Bottom-right (default): the surface grows up and to the left. |
| `Start` | `` | `1` | Bottom-left: the surface grows up and to the right. |

### `ActionMorphSubmission` (record)

Payload emitted when an ActionMorph composer submits.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Action` | `ActionMorphAction` | `` | Structured data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Choice` | `string?` | `` | Text data supplied by the consuming application. |

### `ActionMorphView` (enum)

What an ActionMorph's surface currently shows.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Button` | `` | `0` | The 56 × 56 round button (plus, or animated checkmark after submit). |
| `Menu` | `` | `1` | The quick-action menu with gliding highlight and shortcut keycaps. |
| `Composer` | `` | `2` | The inline composer form of one action. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

A corner quick-entry button matching official Arc `ActionMorph` 1:1: a 56 × 56 round button that springs into a 256 px quick-action menu with a gliding highlight and staggered row reveal, reshapes into a 320 px inline composer (preserving per-action drafts, single-line or multiline input, gliding radio choices, async busy spinner, and stiff-spring validation shake), and folds back into the button with a progressive stroke-drawn checkmark. All continuous animations run via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Morphing toolbar pill expanding from icon into contextual actions.
- A corner quick-entry button matching official Arc `ActionMorph` 1:1: a 56 × 56 round button that springs into a 256 px quick-action menu with a gliding highlight and staggered row reveal, reshapes into a 320 px inline composer (preserving per-action drafts, single-line or multiline input, gliding radio choices, async busy spinner, and stiff-spring validation shake), and folds back into the button with a progressive stroke-drawn checkmark.
- All continuous animations run via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ActionMorph

Morphing toolbar pill expanding from icon into contextual actions.

````csharp
using AwA.Arc.Special;

new ActionMorph();
````

## Related

- [Gooey menu](https://awaui.com/arc/components/gooey-menu.md): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](https://awaui.com/arc/components/liquid-tab-bar.md): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](https://awaui.com/arc/components/magnify-dock.md): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](https://awaui.com/arc/components/morph-nav.md): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](https://awaui.com/arc/components/orbit-menu.md): Radial orbital command wheel with spring-deployed actions.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ActionMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
