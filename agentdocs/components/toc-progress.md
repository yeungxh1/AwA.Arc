# ToC progress

> Scroll-linked reading progress table-of-contents rail.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Controls`
- Class: `AwA.Arc.Special.TocProgress`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Surfaces`
- Gallery: https://awaui.com/arc/ai/toc-progress
- Canonical markdown: https://awaui.com/arc/components/toc-progress.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need scroll-linked reading progress table-of-contents rail.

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

new TocProgress();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActivationRatio` | `double` | `0.25` | `set` | `configuration` | Where the reading line sits as a fraction of viewport height from the top (0..1); used when ReadingOffset is NaN. |
| `ActiveIndex` | `int?` | `null` | `set` | `configuration` | Optional controlled active section index (standalone mode when Target is not set). |
| `DisplayMode` | `TocProgressDisplayMode` | `TocProgressDisplayMode.Auto` | `set` | `configuration` | Presentation mode: Auto, List/Sidebar, or Compact. |
| `Labels` | `TocProgressLabels` | `TocProgressLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Progress` | `double?` | `null` | `set` | `configuration` | Optional controlled overall progress 0..1 (standalone mode when Target is not set). |
| `ReadingOffset` | `double` | `NaN` | `set` | `configuration` | Where the reading line sits in pixels below the viewport top (NaN uses ActivationRatio). |
| `ReadingTime` | `double` | `NaN` | `set` | `configuration` | Reading time of the whole article in minutes. NaN estimates from article words at 230 wpm (or 5 min standalone). |
| `ScrollMargin` | `double` | `16` | `set` | `configuration` | Room left above a heading when jumping to it while ReadingOffset is NaN (default 16px). |
| `ShowsPercent` | `bool` | `true` | `set` | `configuration` | Whether the percentage read shows beside the title when ShowsTimeLeft is false. |
| `ShowsTimeLeft` | `bool` | `true` | `set` | `configuration` | Whether the rolling minutes-left readout shows beside the title (ending on Finished with a check). |
| `Target` | `ScrollController?` | `null` | `set` | `configuration` | Optional Ref{T} to the heading element inside a scrolled article. |
| `Title` | `string` | `"On this page"` | `set` | `configuration` | The heading over the list, and the navigation landmark's accessible name. |
| `Entries` | `IReadOnlyList<TocProgressEntry>?` | `null` | `set` | `data` | Explicit sections in article order. Leave null/empty to auto-collect headings marked with Heading{T} inside Target. |
| `OnActiveChanged` | `Action<int, TocProgressEntry>?` | `null` | `set` | `callback` | Backwards-compatible active section change callback. |
| `OnActiveIndexChanged` | `Action<TocProgressActiveChangedArgs>?` | `null` | `set` | `callback` | Full active section change callback including old index and nullable entry (mirrors `TKCode.Arc.TocProgress.ActiveChanged`). |
| `OnReady` | `Action<TocProgress>?` | `null` | `set` | `callback` | Called once mounted so callers/tests can invoke ScrollTo, Refresh, or inspect state. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentActiveIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current active index state exposed by the component. |
| `CurrentProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only current progress state exposed by the component. |
| `CurrentReading` | `double` | `not extracted` | `get` | `read-only` | Read-only current reading state exposed by the component. |
| `DisplayedHeaderText` | `string` | `not extracted` | `get` | `read-only` | Read-only displayed header text state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPopupOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is popup open state exposed by the component. |
| `LineLength` | `double` | `not extracted` | `get` | `read-only` | Read-only line length state exposed by the component. |
| `MarkerDistance` | `double` | `not extracted` | `get` | `read-only` | Read-only marker distance state exposed by the component. |
| `MarkerPoint` | `Point` | `not extracted` | `get` | `read-only` | Read-only marker point state exposed by the component. |
| `Sections` | `IReadOnlyList<TocProgressEntry>` | `not extracted` | `get` | `read-only` | Read-only sections state exposed by the component. |
| `TotalMinutes` | `double` | `not extracted` | `get` | `read-only` | Effective total reading time in minutes (ReadingTime or article word-count estimate). |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TocProgressActiveChangedArgs` (record)

Arguments raised when the active section changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `NewIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Entry` | `TocProgressEntry?` | `` | Structured data supplied by the consuming application. |

### `TocProgressDisplayMode` (enum)

How a TocProgress presents itself.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | The full list in wide viewports, the compact pill button in narrow ones (below 640px). |
| `List` | `` | `1` | Always the full list with its stepped S-bend rail. |
| `Compact` | `` | `2` | Always one compact pill button with a 20px progress ring and the current section; opens the list in a popup. |
| `Sidebar` | `` | `1` | Backwards-compatible alias for List. |

### `TocProgressEntry` (record)

One heading entry inside TocProgress.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | The heading over the list, and the navigation landmark's accessible name. |
| `Level` | `int` | `` | Numeric value supplied by the consuming application. |
| `Position` | `double` | `` | Numeric value supplied by the consuming application. |
| `Target` | `Ref<Element>?` | `` | Optional Ref{T} to the heading element inside a scrolled article. |
| `TargetId` | `string?` | `` | Optional DOM `id` of the heading element inside a scrolled article. |
| `ClampedLevel` | `int` | `` | Numeric value supplied by the consuming application. |

### `TocProgressLabels` (class)

Words shown and announced by TocProgress (English by default). Directly mirrors `TKCode.Arc.TocProgressLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The heading over the list, and the navigation landmark's accessible name. |
| `Percent` | `Func<int, string>` | `` | The percentage beside the heading when ShowsTimeLeft is false. |
| `Current` | `string` | `` | Announced for the active section row. |
| `Read` | `string` | `` | Announced for already-read section rows. |
| `CompactName` | `Func<string, int, string>` | `` | Compact button accessible name: "Contents, Setup, 42% read". |
| `CompactIdle` | `string` | `` | Compact button label before the first section is reached. |
| `TimeLeft` | `Func<int, string>` | `` | Time left beside the heading from whole minutes left: "4 min left". |
| `Finished` | `string` | `` | Shown with a green checkmark beside the heading once the whole article is read. |

## Implementation notes

A table of contents for a long article that keeps pace with the reader. A thin line runs down the headings and steps sideways into each level's indent with a 14px cubic S-bend; the read part fills in section by section in the accent color, and a 7px marker with a 2px clear gap rides its tip. Minutes left roll beside the title and end on Finished with a check. Choosing a heading glides the article there while the line traces every section. Faithfully ports `TKCode.Arc.Special/Navigation/TocProgress` 1:1 natively to AwAUI with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Choosing a heading glides the article there while the line traces every section.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### TocProgress

Scroll-linked reading progress table-of-contents rail.

````csharp
using AwA.Arc.Special;

new TocProgress();
````

## Related

- [Undo toast](https://awaui.com/arc/components/undo-toast.md): Actionable countdown undo toast bar with vector ring sweep.
- [Confirm popover](https://awaui.com/arc/components/confirm-popover.md): Compact anchored destructive confirmation popover.
- [Window range](https://awaui.com/arc/components/window-range.md): Sliding time-window range selector with live area chart.

## Source and validation

- `src/AwA.Arc.Special.Surfaces/Navigation/TocProgress.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
