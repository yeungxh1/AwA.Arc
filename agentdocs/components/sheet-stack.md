# Sheet stack

> Layered depth-scaled stacked modal sheets.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Surfaces`
- Class: `AwA.Arc.Special.SheetStack`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/sheet-stack
- Canonical markdown: https://awaui.com/arc/components/sheet-stack.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need layered depth-scaled stacked modal sheets.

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

new SheetStack();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Breakpoint` | `double` | `640` | `set` | `configuration` | Width at or above which Auto presents centered dialogs (default 640 px). |
| `CornerRadius` | `double?` | `null` | `set` | `configuration` | Optional container corner radius in pixels (defaults to RadiusSurface). |
| `IsContained` | `bool` | `false` | `set` | `configuration` | When true, the sheets and scrim cover only this control (clipped to its corner radius); when false (default when Content is supplied), they cover the whole window via Portal. |
| `Labels` | `SheetStackLabels` | `SheetStackLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MinHeight` | `double?` | `null` | `set` | `configuration` | Optional minimum height for the container stage. |
| `Mode` | `SheetStackMode` | `SheetStackMode.Auto` | `set` | `configuration` | Sheets, dialogs, or width-responsive (Auto, default). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to MotionLevel). |
| `DefaultStack` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial open sheet ids for uncontrolled mode. |
| `Sheets` | `IReadOnlyList<SheetStackSheet>?` | `null` | `set` | `data` | The declared levels the stack can open, bottom to top in any order; each needs a unique Id. |
| `Stack` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled open sheet ids, bottom first. When null, the stack manages its own open list. |
| `Content` | `Node?` | `null` | `set` | `slot` | Page content displayed underneath the modal sheet layer. |
| `OnReady` | `Action<SheetStack>?` | `null` | `set` | `callback` | Invoked when the component mounts so callers can hold a reference to call Push/Pop/PopTo/Close. |
| `OnStackChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Legacy callback invoked whenever the open stack changes. |
| `Pushing` | `Action<SheetStackPushingEventArgs>?` | `null` | `set` | `callback` | Cancelable event invoked before pushing a sheet id; set Cancel to keep it closed. |
| `StackChanged` | `Action<SheetStackChangedEventArgs>?` | `null` | `set` | `callback` | Rich event invoked whenever the open stack changes, including old stack, new stack, and change reason. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional child nodes displayed underneath the modal sheet layer when Content is null. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualMode` | `SheetStackMode` | `not extracted` | `get` | `read-only` | Read-only actual mode state exposed by the component. |
| `CurrentStack` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only current stack state exposed by the component. |
| `IsDragging` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dragging state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state exposed by the component. |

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

### `SheetStackChangeReason` (enum)

What changed the open stack of a SheetStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Push` | `` | `0` | A sheet was pushed (a trigger or Push). |
| `Back` | `` | `1` | The top sheet's back button. |
| `Close` | `` | `2` | The close button while one sheet is open. |
| `CloseAll` | `` | `3` | The close button while more than one sheet is open: it closes them all. |
| `Escape` | `` | `4` | The Escape key closed the top sheet. |
| `ScrimPress` | `` | `5` | A press on the scrim (or on the edge of a sheet below) closed the top sheet. |
| `Drag` | `` | `6` | The top sheet was dragged or flicked down. |
| `Programmatic` | `` | `7` | Pop, PopTo, Close, Clear, or a new Stack value. |

### `SheetStackChangedEventArgs` (class)

Event data of StackChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldStack` | `IReadOnlyList<string>` | `` | The open sheet ids before the change, bottom first. |
| `NewStack` | `IReadOnlyList<string>` | `` | The open sheet ids after the change, bottom first. |
| `Reason` | `SheetStackChangeReason` | `` | What caused the change. |

### `SheetStackContext` (class)

Runtime actions passed to dynamic SheetStackSheet body/footer builders.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SheetId` | `string` | `` | Id of the sheet currently being built. |
| `Depth` | `int` | `` | Depth below the top sheet (0 for the top sheet). |
| `IsTop` | `bool` | `` | True when this sheet is at the top of the stack. |
| `ActualMode` | `SheetStackMode` | `` | Current presentation mode (Sheet or Dialog). |

### `SheetStackLabels` (class)

Every word a SheetStack shows or gives its buttons as an accessible name, in English by default. Replace the instance (or set its properties) to translate or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Close` | `string` | `` | The close button while one sheet is open. |
| `CloseAll` | `string` | `` | The close button while more than one sheet is open: it closes them all. |
| `BackName` | `Func<string, string>` | `` | The back button's accessible name from the label it shows (the sheet below's BackLabel or title). The default is the label itself, so the button reads exactly what it says. |

### `SheetStackMode` (enum)

Presentation mode of SheetStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Bottom sheets while the layer is narrower than Breakpoint, centered dialogs at or above it. |
| `Dialog` | `` | `1` | Always centered dialogs, 440 wide. |
| `Sheet` | `` | `2` | Always bottom sheets: anchored to the bottom edge, at most 560 wide, with a grabber. |

### `SheetStackPushingEventArgs` (class)

Event data of Pushing: set Cancel to keep the sheet closed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The id of the sheet about to open. |
| `Trigger` | `object?` | `` | The trigger element that asked for it, or null for programmatic Push. |

### `SheetStackSheet` (record)

One nested modal level inside SheetStack: header (back pill, centered title, circular close button), optional description line, scrolling body, and optional pinned footer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The id of the sheet about to open. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string` | `` | Text data supplied by the consuming application. |
| `NextSheetId` | `string?` | `` | Text data supplied by the consuming application. |
| `NextActionLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Optional centered line under the header that describes the panel (accessible help text). |
| `BackLabel` | `string?` | `` | What the back button of a level opened from this one shows; null shows this level's Title. |
| `IsDismissible` | `bool` | `` | Whether dragging or flicking the panel down closes it (default true). When false, the panel still follows a drag with rubber-band resistance and springs back; back/close buttons, Escape, and scrim still close it. |
| `Content` | `Node?` | `` | Static body content rendered inside the scrolling body area. |
| `ContentBuilder` | `Func<SheetStackContext, Node>?` | `` | Dynamic body builder receiving SheetStackContext. |
| `Footer` | `Node?` | `` | Static footer content pinned under the scrolling body, right-aligned. |
| `FooterBuilder` | `Func<SheetStackContext, Node>?` | `` | Dynamic footer builder receiving SheetStackContext. |

## Implementation notes

A stack of nested modal sheets for short drill-down flows (settings, filters, account details): each level opens on top of the last while levels below scale down by 5%, darken, and keep a strip of their top edge in view (10 px for bottom sheets, 14 px for centered dialogs). Below Breakpoint levels are bottom sheets with a grabber that can be dragged or flicked down to close with iOS rubber-band overshoot; at or above it they become 440 px centered dialogs.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Below Breakpoint levels are bottom sheets with a grabber that can be dragged or flicked down to close with iOS rubber-band overshoot; at or above it they become 440 px centered dialogs.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### SheetStack

Layered depth-scaled stacked modal sheets.

````csharp
using AwA.Arc.Special;

new SheetStack();
````

## Related

- [Holo card](https://awaui.com/arc/components/holo-card.md): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](https://awaui.com/arc/components/card-mirror-form.md): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](https://awaui.com/arc/components/card-to-article.md): Summary card expanding smoothly into a full editorial article.
- [Control center](https://awaui.com/arc/components/control-center.md): Compact quick-settings tile grid inspired by OS control centers.
- [Link unfurl](https://awaui.com/arc/components/link-unfurl.md): Rich URL preview unfurl card with metadata and favicon.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Surfaces/SheetStack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
