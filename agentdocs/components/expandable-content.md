# Expandable content

> Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Expand`
- Class: `AwA.Arc.ExpandableContent`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/expandable-content
- Canonical markdown: https://awaui.com/arc/components/expandable-content.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/expandable-content (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.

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
new ExpandableContent
{
    Lines = 3,
    Content = releaseNotesNode,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AlwaysShowToggle` | `bool` | `true` | `set` | `configuration` | Always displays the toggle button even when layout height has not been measured yet (default true). |
| `CollapsedHeight` | `double?` | `null` | `set` | `configuration` | Optional explicit collapsed height override in logical pixels. |
| `DefaultExpanded` | `bool` | `false` | `set` | `configuration` | Initial uncontrolled expanded state. |
| `Expanded` | `bool?` | `null` | `set` | `configuration` | Controlled expanded state. |
| `IsFadeEnabled` | `bool` | `true` | `set` | `configuration` | Applies a soft bottom gradient mask while collapsed. |
| `LessLabel` | `string` | `"Show less"` | `set` | `configuration` | Toggle label when expanded. |
| `LineHeight` | `double` | `24` | `set` | `configuration` | Height of one line in logical pixels (default 24). |
| `Lines` | `int` | `3` | `set` | `configuration` | Number of visible lines when collapsed (default 3). |
| `MoreLabel` | `string` | `"Read more"` | `set` | `configuration` | Toggle label when collapsed. |
| `Content` | `Node?` | `null` | `set` | `slot` | Single rich content node to clamp (takes precedence over Children when set). |
| `ExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when expanded state toggles. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Arbitrary child nodes to clamp. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Rich-content expandable container wrapping arbitrary UI Content or Children with ExpandableClamp's line clamping, bottom fade mask, and Read more / Show less toggle.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- Rich-content expandable container wrapping arbitrary UI Content or Children with ExpandableClamp's line clamping, bottom fade mask, and Read more / Show less toggle.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Release changelog disclosure with soft fade

Clamps arbitrary rich UI nodes to a fixed number of lines with a smooth bottom fade mask and Read more / Show less toggle.

````csharp
new ExpandableContent
{
    Lines = 3,
    Content = releaseNotesNode,
};
````

### Custom labels & fade disabled

Customize MoreLabel and LessLabel or turn off IsFadeEnabled for hard-clipped technical logs.

````csharp
new ExpandableContent
{
    Lines = 2,
    IsFadeEnabled = false,
    MoreLabel = "Show full specification",
    LessLabel = "Collapse specification",
    Content = logNode,
};
````

## Related

- [Accordion](https://awaui.com/arc/components/accordion.md): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](https://awaui.com/arc/components/expandable-card.md): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](https://awaui.com/arc/components/expandable-text.md): Long copy preview with inline Show more / Show less expansion.
- [Scroll area](https://awaui.com/arc/components/scroll-area.md): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](https://awaui.com/arc/components/resizable-panels.md): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source and validation

- `src/AwA.Arc.Primitives/Expand/ExpandableClamp.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
