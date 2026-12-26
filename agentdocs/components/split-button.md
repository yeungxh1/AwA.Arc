# Split button

> Pairs a primary action with a secondary chevron menu for alternate commands.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.SplitButton`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/split-button
- Canonical markdown: https://awaui.com/arc/components/split-button.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/split-button (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need pairs a primary action with a secondary chevron menu for alternate commands.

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
new SplitButton
{
    Label = "Squash and merge",
    Icon = ArcIcons.GitBranch,
    OnPrimaryClick = _ => SquashAndMerge(),
    Items =
    [
        new SplitButtonItem("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
        new SplitButtonItem("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
        new SplitButtonItem("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<SplitButton Label="Squash and merge"
             Icon="ArcIcons.GitBranch"
             OnPrimaryClick="_ => SquashAndMerge()"
             Items="_mergeItems" />

@code {
    readonly SplitButtonItem[] _mergeItems =
    [
        new("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
        new("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
        new("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional leading Lucide glyph inside the primary button. |
| `Label` | `string` | `""` | `set` | `configuration` | Text displayed on the primary button half. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height scale for the split button. |
| `Variant` | `ButtonVariant` | `Primary` | `set` | `configuration` | Visual style shared across both button halves. |
| `Items` | `IReadOnlyList<SplitButtonItem>?` | `null` | `set` | `data` | Secondary menu actions displayed in the chevron popover. |
| `OnPrimaryClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Handler invoked when the primary button half is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ButtonVariant` (enum)

Visual hierarchy of an Arc Button.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Primary` | `` | `0` |  |
| `Secondary` | `` | `1` |  |
| `Ghost` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Text` | `` | `4` |  |

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `SplitButtonItem` (record)

An action entry in a SplitButton dropdown menu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `OnClick` | `Action?` | `` | Callback invoked when the item is activated. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsDanger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Arc split button: whole-pill press scale on primary press (120ms in, 580ms CSS spring release), stationary chevron menu anchor with spring rotation, P4 TextMorph + P5 ArcSpringWidth label, and staggered P19 menu items.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Arc split button: whole-pill press scale on primary press (120ms in, 580ms CSS spring release), stationary chevron menu anchor with spring rotation, P4 TextMorph + P5 ArcSpringWidth label, and staggered P19 menu items.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Merge strategies

Pairs a primary action trigger with an attached chevron opening nearby alternatives.

````csharp
new SplitButton
{
    Label = "Squash and merge",
    Icon = ArcIcons.GitBranch,
    OnPrimaryClick = _ => SquashAndMerge(),
    Items =
    [
        new SplitButtonItem("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
        new SplitButtonItem("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
        new SplitButtonItem("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<SplitButton Label="Squash and merge"
             Icon="ArcIcons.GitBranch"
             OnPrimaryClick="_ => SquashAndMerge()"
             Items="_mergeItems" />

@code {
    readonly SplitButtonItem[] _mergeItems =
    [
        new("Create a merge commit", MergeCommit, ArcIcons.GitBranch),
        new("Rebase and merge", RebaseAndMerge, ArcIcons.GitCompareArrows),
        new("Close without merging", ClosePr, ArcIcons.Trash2, IsDanger: true),
    ];
}
````

### Secondary & Disabled

Use Secondary for supporting toolbars or set Disabled = true when the command is unavailable.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-4",
    Children =
    [
        new SplitButton
        {
            Label = "Export",
            Icon = ArcIcons.Download,
            Variant = ButtonVariant.Secondary,
            OnPrimaryClick = _ => ExportPng(),
            Items =
            [
                new SplitButtonItem("Export as SVG", ExportSvg),
                new SplitButtonItem("Export tokens JSON", ExportJson),
                new SplitButtonItem("Export PDF (Pro)", null, Disabled: true),
            ],
        },
        new SplitButton { Label = "Deploy", Variant = ButtonVariant.Secondary, Disabled = true },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <SplitButton Label="Export"
                 Icon="ArcIcons.Download"
                 Variant="ButtonVariant.Secondary"
                 OnPrimaryClick="_ => ExportPng()"
                 Items="_exportItems" />
    <SplitButton Label="Deploy"
                 Icon="ArcIcons.Send"
                 Variant="ButtonVariant.Secondary"
                 Disabled="true" />
</div>
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/SplitButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
