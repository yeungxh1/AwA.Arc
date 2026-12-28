# Scroll area

> Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

## Identity

- Kind: `component`
- Section / category: `Components` / `Expand`
- Class: `AwA.Arc.ScrollArea`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/scroll-area
- Canonical markdown: https://awaui.com/arc/components/scroll-area.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/scroll-area (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new ScrollArea
{
    MaxHeight = "220px",
    Orientation = ScrollOrientation.Vertical,
    Class = "w-full max-w-md border border-border bg-surface",
    Children = [changelogList],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ScrollArea MaxHeight="220px" Orientation="@ScrollOrientation.Vertical" class="w-full max-w-md border border-border bg-surface">
    <div class="flex flex-col divide-y divide-border-subtle">
        <div class="px-4 py-2.5 text-sm">v0.1.0 — Initial Arc component suite</div>
        <div class="px-4 py-2.5 text-sm">v0.1.1 — OKLCH accent generator &amp; 8 presets</div>
        <div class="px-4 py-2.5 text-sm">v0.1.2 — Spring press-scale &amp; ElasticSlider</div>
    </div>
</ScrollArea>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Dir` | `Direction?` | `null` | `set` | `configuration` | Optional explicit text direction for RTL scrollbar placement and horizontal dragging. |
| `FadeSizePx` | `int` | `24` | `set` | `configuration` | Fade mask depth in logical pixels (default 24). |
| `MaxHeight` | `string?` | `null` | `set` | `configuration` | Optional CSS max-height constraint applied to the root and viewport. |
| `Orientation` | `ScrollOrientation` | `Vertical` | `set` | `configuration` | Scrollable axis configuration: Vertical, Horizontal, or Both. |
| `ScrollController` | `ScrollController?` | `null` | `set` | `configuration` | Optional external ScrollController for programmatic scrolling. |
| `ScrollHideDelay` | `int` | `600` | `set` | `configuration` | Hide delay in milliseconds for Hover and Scroll modes (default 600). |
| `ScrollbarSize` | `ScrollbarSize` | `ScrollbarSize.Default` | `set` | `configuration` | Thumb/track sizing preset (Default or Touch). |
| `Scrollbars` | `ScrollbarVisibility` | `ScrollbarVisibility.Auto` | `set` | `configuration` | Visibility mode for the themed Arc overlay scrollbars (default Auto). |
| `ShowFadeMask` | `bool` | `true` | `set` | `configuration` | Shows subtle progressive gradient masks on scrollable edges when overflow exists (default true, zero rebuilds on scroll). |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Content rendered inside the scrollable viewport. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ScrollOrientation` (enum)

Scrollable axes supported by ScrollArea.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Vertical` | `` | `0` |  |
| `Horizontal` | `` | `1` |  |
| `Both` | `` | `2` |  |

### `ScrollbarSize` (enum)

Interactive size preset for Scrollbar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | Standard desktop thickness driven by `--arc-scrollbar-size` (8px compact / 10px comfortable). |
| `Touch` | `` | `1` | Expanded touch-friendly track and thumb target (18px track, 44px minimum thumb length). |

### `ScrollbarVisibility` (enum)

Visibility behavior for Arc themed scrollbars.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Visible whenever the scroll container overflows. |
| `Always` | `` | `1` | Track is always visible (thumb stays hidden when there is no overflow). |
| `Hover` | `` | `2` | Visible while the pointer hovers the scroll area or during active scrolling, then fades after ScrollHideDelay. |
| `Scroll` | `` | `3` | Visible while scrolling or interacting with the scrollbar, then fades after ScrollHideDelay. |
| `Hidden` | `` | `4` | Hides the Arc custom overlay scrollbar (falls back to platform/native scrolling behavior). |

## Implementation notes

Styled overflow scroll container backed by a stable ScrollController with themeable Arc overlay Scrollbar tracks (`--arc-scrollbar-*` tokens) and optional zero-rebuild progressive scroll edge fade masks.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Styled overflow scroll container backed by a stable ScrollController with themeable Arc overlay Scrollbar tracks (`--arc-scrollbar-*` tokens) and optional zero-rebuild progressive scroll edge fade masks.

## Responsive and platform behavior

- Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Vertical

Bounded vertical scroll viewport backed by a stable ScrollController and keyboard focus ring.

````csharp
new ScrollArea
{
    MaxHeight = "220px",
    Orientation = ScrollOrientation.Vertical,
    Class = "w-full max-w-md border border-border bg-surface",
    Children = [changelogList],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ScrollArea MaxHeight="220px" Orientation="@ScrollOrientation.Vertical" class="w-full max-w-md border border-border bg-surface">
    <div class="flex flex-col divide-y divide-border-subtle">
        <div class="px-4 py-2.5 text-sm">v0.1.0 — Initial Arc component suite</div>
        <div class="px-4 py-2.5 text-sm">v0.1.1 — OKLCH accent generator &amp; 8 presets</div>
        <div class="px-4 py-2.5 text-sm">v0.1.2 — Spring press-scale &amp; ElasticSlider</div>
    </div>
</ScrollArea>
````

### Horizontal Strip

Set Orientation = ScrollOrientation.Horizontal for overflowing galleries and card strips.

````csharp
new ScrollArea
{
    Orientation = ScrollOrientation.Horizontal,
    Class = "w-full max-w-lg border border-border p-3",
    Children = [new Div { Class = "flex flex-row gap-3 w-max", Children = cards }],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ScrollArea Orientation="@ScrollOrientation.Horizontal" class="w-full max-w-lg border border-border p-3">
    <div class="flex flex-row gap-3 w-max">
        <div class="h-20 w-36 shrink-0 rounded-control border border-border bg-surface-raised p-3">Indigo</div>
        <div class="h-20 w-36 shrink-0 rounded-control border border-border bg-surface-raised p-3">Emerald</div>
        <div class="h-20 w-36 shrink-0 rounded-control border border-border bg-surface-raised p-3">Amber</div>
    </div>
</ScrollArea>
````

## Related

- [Accordion](https://awaui.com/arc/components/accordion.md): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](https://awaui.com/arc/components/expandable-card.md): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](https://awaui.com/arc/components/expandable-text.md): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](https://awaui.com/arc/components/expandable-content.md): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Resizable panels](https://awaui.com/arc/components/resizable-panels.md): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source and validation

- `src/AwA.Arc.Primitives/Expand/ScrollArea.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
