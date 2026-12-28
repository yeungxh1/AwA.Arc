# Copy button

> Copies text to the clipboard and morphs its glyph into a check confirmation.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.CopyButton`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/copy-button
- Canonical markdown: https://awaui.com/arc/components/copy-button.md
- Generated from AwA.Arc `0.3.11`
- React Arc design counterpart: https://uiarc.dev/components/copy-button (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need copies text to the clipboard and morphs its glyph into a check confirmation.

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
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new CopyButton { Text = "dotnet add package AwAUI.Arc", Label = "Copy", CopiedLabel = "Copied", Size = ControlSize.Medium },
        new CopyButton { Text = "sk_live_51H...", Label = "Copy key", CopiedLabel = "Key copied", Size = ControlSize.Medium },
        new CopyButton { Text = "https://arc.awaui.dev", Size = ControlSize.Medium },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <CopyButton Text="dotnet add package AwAUI.Arc" Label="Copy" CopiedLabel="Copied" Size="ControlSize.Medium" />
    <CopyButton Text="sk_live_51H..." Label="Copy key" CopiedLabel="Key copied" Size="ControlSize.Medium" />
    <CopyButton Text="https://arc.awaui.dev" Size="ControlSize.Medium" />
</div>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CopiedLabel` | `string?` | `null` | `set` | `configuration` | Optional label shown during the confirmation window. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `IconOnly` | `bool?` | `null` | `set` | `configuration` | Explicitly forces icon-only or labeled presentation. When null, infers icon-only when both Label and CopiedLabel are empty. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional idle label; omit for a square icon-only button. |
| `ResetDelayMs` | `int` | `1800` | `set` | `configuration` | Duration in milliseconds before reverting back to the copy icon. |
| `Size` | `ControlSize` | `ControlSize.Small` | `set` | `configuration` | Selects the component size and spacing scale. |
| `Text` | `string` | `""` | `set` | `configuration` | String payload written to the clipboard on click. |
| `Variant` | `ButtonVariant` | `Secondary` | `set` | `configuration` | Underlying Arc Button visual variant. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked with the copied string. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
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

## Implementation notes

Arc copy button: copies Text to the clipboard with in-place P15 ArcStrokeDraw check, P2 Pop icon swap, P4 TextMorph label morph, and reserved max-label width so layout never shifts.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Copies text to the clipboard and morphs its glyph into a check confirmation.
- Arc copy button: copies Text to the clipboard with in-place P15 ArcStrokeDraw check, P2 Pop icon swap, P4 TextMorph label morph, and reserved max-label width so layout never shifts.

## Responsive and platform behavior

- Arc copy button: copies Text to the clipboard with in-place P15 ArcStrokeDraw check, P2 Pop icon swap, P4 TextMorph label morph, and reserved max-label width so layout never shifts.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Outline

Copies text to the system clipboard and draws an animated green check confirmation before resetting.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new CopyButton { Text = "dotnet add package AwAUI.Arc", Label = "Copy", CopiedLabel = "Copied", Size = ControlSize.Medium },
        new CopyButton { Text = "sk_live_51H...", Label = "Copy key", CopiedLabel = "Key copied", Size = ControlSize.Medium },
        new CopyButton { Text = "https://arc.awaui.dev", Size = ControlSize.Medium },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <CopyButton Text="dotnet add package AwAUI.Arc" Label="Copy" CopiedLabel="Copied" Size="ControlSize.Medium" />
    <CopyButton Text="sk_live_51H..." Label="Copy key" CopiedLabel="Key copied" Size="ControlSize.Medium" />
    <CopyButton Text="https://arc.awaui.dev" Size="ControlSize.Medium" />
</div>
````

### Plain

Use Ghost chrome for compact inline color tokens, code lines, and table cells.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new CopyButton { Text = "#7C5CFF", Label = "Copy hex", CopiedLabel = "Copied", Variant = ButtonVariant.Ghost, Size = ControlSize.Medium },
        new CopyButton { Text = "rgb(124 92 255)", Variant = ButtonVariant.Ghost, Size = ControlSize.Medium },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <CopyButton Text="#7C5CFF" Label="Copy hex" CopiedLabel="Copied" Variant="ButtonVariant.Ghost" Size="ControlSize.Medium" />
    <CopyButton Text="rgb(124 92 255)" Variant="ButtonVariant.Ghost" Size="ControlSize.Medium" />
</div>
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/CopyButton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.11. Do not edit this file directly; update the generator or its curated metadata.
