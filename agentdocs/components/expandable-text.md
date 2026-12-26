# Expandable text

> Long copy preview with inline Show more / Show less expansion.

## Identity

- Kind: `component`
- Section / category: `Components` / `Expand`
- Class: `AwA.Arc.ExpandableText`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/expandable-text
- Canonical markdown: https://awaui.com/arc/components/expandable-text.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/expandable-text (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need long copy preview with inline Show more / Show less expansion.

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
new ExpandableText
{
    PreviewLength = 150,
    MoreLabel = "Show more",
    LessLabel = "Show less",
    Text = "Long release notes or product description...",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<ExpandableText PreviewLength="150"
                MoreLabel="Show more"
                LessLabel="Show less"
                Text="AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, and accessible primitives into a cohesive cross-platform UI kit." />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `false` | `set` | `configuration` | Controls the default expanded behavior or state. |
| `Expanded` | `bool?` | `null` | `set` | `configuration` | Controls the expanded setting. |
| `IsFadeEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the fade enabled state. |
| `LessLabel` | `string` | `"Show less"` | `set` | `configuration` | Toggle label displayed while expanded. |
| `Lines` | `int` | `3` | `set` | `configuration` | Controls the lines setting. |
| `MoreLabel` | `string` | `"Show more"` | `set` | `configuration` | Toggle label displayed while collapsed. |
| `PreviewLength` | `int` | `160` | `set` | `configuration` | Character threshold beyond which text is truncated with an ellipsis. |
| `Text` | `string` | `""` | `set` | `configuration` | Full text content to display or truncate. |
| `ExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Long-copy disclosure block that clamps smoothly to Lines lines with a soft bottom fade mask, springs cleanly to full height on Smooth (interruptible mid-flight), and morphs its Show more / Show less toggle with ArcBlurSwap and a spring-rotated chevron.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Long-copy disclosure block that clamps smoothly to Lines lines with a soft bottom fade mask, springs cleanly to full height on Smooth (interruptible mid-flight), and morphs its Show more / Show less toggle with ArcBlurSwap and a spring-rotated chevron.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Default

Long-form copy truncated cleanly at PreviewLength with an inline accent toggle button.

````csharp
new ExpandableText
{
    PreviewLength = 150,
    MoreLabel = "Show more",
    LessLabel = "Show less",
    Text = "Long release notes or product description...",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ExpandableText PreviewLength="150"
                MoreLabel="Show more"
                LessLabel="Show less"
                Text="AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, and accessible primitives into a cohesive cross-platform UI kit." />
````

### Custom Toggle Labels

Customize MoreLabel and LessLabel to match editorial or changelog copy.

````csharp
new ExpandableText
{
    PreviewLength = 95,
    MoreLabel = "Read full release note",
    LessLabel = "Collapse note",
    Text = "Release 0.1.0 introduces 67 components...",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<ExpandableText PreviewLength="95"
                MoreLabel="Read full release note"
                LessLabel="Collapse note"
                Text="Release 0.1.0 introduces 67 components across 22 categories, including interactive charts and NativeAOT compilation." />
````

## Related

- [Accordion](https://awaui.com/arc/components/accordion.md): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](https://awaui.com/arc/components/expandable-card.md): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable content](https://awaui.com/arc/components/expandable-content.md): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](https://awaui.com/arc/components/scroll-area.md): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](https://awaui.com/arc/components/resizable-panels.md): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source and validation

- `src/AwA.Arc.Primitives/Expand/ExpandableText.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
