# Window range

> Sliding time-window range selector with live area chart.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Controls`
- Class: `AwA.Arc.Special.WindowRange`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/window-range
- Canonical markdown: https://awaui.com/arc/components/window-range.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need sliding time-window range selector with live area chart.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new WindowRange();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | `set` | `configuration` | Optional single override color for both frame and chart line. |
| `ChartHeight` | `float` | `112` | `set` | `configuration` | Height of the chart plot in pixels, clamped to [64, 240] (default 112). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables pointer and keyboard interaction and dims the control. |
| `End` | `double?` | `null` | `set` | `configuration` | End of the window in domain units; null defaults to the end of the domain. |
| `IsLive` | `bool` | `false` | `set` | `configuration` | Pulses a dot on the latest data point to indicate live updates. |
| `Label` | `string` | `"Date range"` | `set` | `configuration` | Names the group and prefixes the names of the start, window, and end sliders. |
| `LargeStep` | `double?` | `null` | `set` | `configuration` | Distance moved by PageUp/PageDown and Shift+Arrow; null defaults to a tenth of the domain. |
| `MaxSpan` | `double?` | `null` | `set` | `configuration` | Widest allowed window (`end - start`); null defaults to the whole domain. |
| `Maximum` | `double?` | `null` | `set` | `configuration` | End of the domain; null defaults to `Minimum + Math.Max(count - 1, 0)`. |
| `MinSpan` | `double?` | `null` | `set` | `configuration` | Narrowest allowed window (`end - start`); null defaults to one Step. |
| `Minimum` | `double` | `0` | `set` | `configuration` | Start of the domain (default 0). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to active ArcThemeManager setting). |
| `ShowSpan` | `bool` | `true` | `set` | `configuration` | Shows the middle length readout between start and end. |
| `Start` | `double?` | `null` | `set` | `configuration` | Start of the window in domain units; null defaults to the start of the last quarter. |
| `Step` | `double` | `1` | `set` | `configuration` | Both ends snap to multiples of this counted from Minimum. |
| `Data` | `IReadOnlyList<double>?` | `null` | `set` | `data` | Series values spread evenly from Minimum to Maximum. |
| `Ticks` | `IEnumerable<WindowRangeTick>?` | `null` | `set` | `data` | Axis tick labels under the chart. |
| `OnReady` | `Action<WindowRange>?` | `null` | `set` | `callback` | Called on mount with this component instance so hosts can invoke SetRange or SetData. |
| `OnValueChanged` | `Action<double, double>?` | `null` | `set` | `callback` | Raised on every change of the window (during drag, coast, keys, wheel, or code). |
| `OnValueCommitted` | `Action<double, double>?` | `null` | `set` | `callback` | Raised once the window settles after a drag, flick coast, wheel zoom, or key press. |
| `SpanFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats the middle span readout from `end - start`. |
| `ValueFormatter` | `Func<double, string>?` | `null` | `set` | `callback` | Formats the start and end readouts and assistive descriptions. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `WindowEnd` | `double` | `not extracted` | `get` | `read-only` | Read-only window end state exposed by the component. |
| `WindowStart` | `double` | `not extracted` | `get` | `read-only` | Read-only window start state exposed by the component. |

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

### `WindowRangeTick` (record)

Labeled tick marker along the WindowRange horizontal axis.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `` | Primary value carried by the model. |
| `Label` | `string` | `` | Names the group and prefixes the names of the start, window, and end sliders. |

## Implementation notes

A movable, resizable time window over a live monotone area chart. Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end). Mirrors `TKCode.Arc.Special/Sliders/WindowRange` 1:1 with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).

## Motion

- Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).

## Responsive and platform behavior

- Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### WindowRange

Sliding time-window range selector with live area chart.

````csharp
using AwA.Arc.Special;

new WindowRange();
````

## Related

- [Undo toast](https://awaui.com/arc/components/undo-toast.md): Actionable countdown undo toast bar with vector ring sweep.
- [ToC progress](https://awaui.com/arc/components/toc-progress.md): Scroll-linked reading progress table-of-contents rail.
- [Confirm popover](https://awaui.com/arc/components/confirm-popover.md): Compact anchored destructive confirmation popover.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Sliders/WindowRange.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
