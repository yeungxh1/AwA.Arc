# Resizable panels

> Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Expand`
- Class: `AwA.Arc.ResizablePanels`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/resizable-panels
- Canonical markdown: https://awaui.com/arc/components/resizable-panels.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/resizable-panels (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need draggable two-pane split layout with keyboard-accessible Arc grip handle.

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
new ResizablePanels
{
    InitialRatio = 0.36,
    MinRatio = 0.2,
    MaxRatio = 0.8,
    Class = "h-56 w-full",
    First = foldersPane,
    Second = readingPane,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ResizablePanels InitialRatio="0.36"
                 MinRatio="0.2"
                 MaxRatio="0.8"
                 Ratio="@_ratio.Value"
                 RatioChanged="r => _ratio.Value = r"
                 First="@foldersPane"
                 Second="@readingPane"
                 class="h-48 w-full" />

@code {
    readonly State<double> _ratio = new(0.36);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `InitialRatio` | `double` | `0.5` | `set` | `configuration` | Starting split ratio (0..1) and double-click reset target. |
| `MaxRatio` | `double` | `0.85` | `set` | `configuration` | Controls the max ratio setting. |
| `MinRatio` | `double` | `0.15` | `set` | `configuration` | Controls the min ratio setting. |
| `Ratio` | `double?` | `null` | `set` | `configuration` | Controls the ratio setting. |
| `Vertical` | `bool` | `false` | `set` | `configuration` | Stacks panes top-to-bottom when true, or side-by-side when false. |
| `First` | `Node?` | `null` | `set` | `slot` | Content slot for first. |
| `Second` | `Node?` | `null` | `set` | `slot` | Content slot for second. |
| `RatioChanged` | `Action<double>?` | `null` | `set` | `callback` | Invoked after ratio changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.

## Accessibility and interaction

- Draggable two-pane split layout with keyboard-accessible Arc grip handle.
- Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.

## Motion

- Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.

## Responsive and platform behavior

- Draggable two-pane split layout with keyboard-accessible Arc grip handle.
- Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Default

Drag the divider handle (or focus and press arrow keys; double-click to reset) to resize mail folders and reading panes smoothly.

````csharp
new ResizablePanels
{
    InitialRatio = 0.36,
    MinRatio = 0.2,
    MaxRatio = 0.8,
    Class = "h-56 w-full",
    First = foldersPane,
    Second = readingPane,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ResizablePanels InitialRatio="0.36"
                 MinRatio="0.2"
                 MaxRatio="0.8"
                 Ratio="@_ratio.Value"
                 RatioChanged="r => _ratio.Value = r"
                 First="@foldersPane"
                 Second="@readingPane"
                 class="h-48 w-full" />

@code {
    readonly State<double> _ratio = new(0.36);
}
````

### Vertical

Set Vertical = true to stack panes top-to-bottom with a horizontal resize handle.

````csharp
new ResizablePanels
{
    Vertical = true,
    InitialRatio = 0.55,
    Class = "h-64 w-full",
    First = topPane,
    Second = bottomConsole,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ResizablePanels Vertical="true"
                 InitialRatio="0.55"
                 MinRatio="0.25"
                 MaxRatio="0.75"
                 First="@editorPane"
                 Second="@consolePane"
                 class="h-64 w-full" />
````

## Related

- [Accordion](https://awaui.com/arc/components/accordion.md): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](https://awaui.com/arc/components/expandable-card.md): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](https://awaui.com/arc/components/expandable-text.md): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](https://awaui.com/arc/components/expandable-content.md): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](https://awaui.com/arc/components/scroll-area.md): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

## Source and validation

- `src/AwA.Arc.Primitives/Expand/ResizablePanels.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
