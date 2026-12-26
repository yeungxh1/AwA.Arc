# Icon morph

> Crossfades and rotates cleanly between two Lucide icons when toggled.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.IconMorph`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/icon-morph
- Canonical markdown: https://awaui.com/arc/components/icon-morph.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/icon-morph (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need crossfades and rotates cleanly between two Lucide icons when toggled.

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
new IconMorph
{
    Icon = ArcIcons.Play,
    SecondaryIcon = ArcIcons.Pause,
    IsToggled = isPlaying.Value,
    AriaLabel = "Toggle playback",
    OnClick = _ => isPlaying.Value = !isPlaying.Peek(),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<IconMorph Icon="ArcIcons.Play"
           SecondaryIcon="ArcIcons.Pause"
           IsToggled="@_playing.Value"
           AriaLabel="Toggle playback"
           OnClick="_ => _playing.Value = !_playing.Peek()" />

@code {
    readonly State<bool> _playing = new(false);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | `set` | `configuration` | Accessible label announced by screen readers. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | `set` | `configuration` | Primary SVG glyph shown when IsToggled is false. |
| `IsToggled` | `bool` | `false` | `set` | `configuration` | Controls which icon layer is visible and drives P16 path morphing. |
| `SecondaryIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Secondary SVG glyph shown when IsToggled is true. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Icon box and button dimensions (Small, Medium, Large). |
| `OnClick` | `Action<PointerEvent>?` | `null` | `set` | `callback` | When provided, wraps the morphing icon in an accessible button. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

P16 PathMorph icon transition: geometrically interpolates aligned vector contours between two built-in ArcIcons glyphs on Morph, falling back to a smooth blur-scale swap for custom SvgDocument inputs without raw path data.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Crossfades and rotates cleanly between two Lucide icons when toggled.
- P16 PathMorph icon transition: geometrically interpolates aligned vector contours between two built-in ArcIcons glyphs on Morph, falling back to a smooth blur-scale swap for custom SvgDocument inputs without raw path data.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Eight pairs

Geometrically interpolates aligned vector contours between two ArcIcons glyphs on ArcSpring.Morph—click any tile to morph.

````csharp
new IconMorph
{
    Icon = ArcIcons.Play,
    SecondaryIcon = ArcIcons.Pause,
    IsToggled = isPlaying.Value,
    AriaLabel = "Toggle playback",
    OnClick = _ => isPlaying.Value = !isPlaying.Peek(),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<IconMorph Icon="ArcIcons.Play"
           SecondaryIcon="ArcIcons.Pause"
           IsToggled="@_playing.Value"
           AriaLabel="Toggle playback"
           OnClick="_ => _playing.Value = !_playing.Peek()" />

@code {
    readonly State<bool> _playing = new(false);
}
````

### Sizes

Small (16px), Medium (20px), and Large (24px) morphing glyph scales.

````csharp
new Div
{
    Class = "flex items-center gap-4",
    Children =
    [
        new IconMorph { Icon = ArcIcons.Menu, SecondaryIcon = ArcIcons.X, IsToggled = open.Value, Size = ControlSize.Small, OnClick = _ => Toggle() },
        new IconMorph { Icon = ArcIcons.Menu, SecondaryIcon = ArcIcons.X, IsToggled = open.Value, Size = ControlSize.Medium, OnClick = _ => Toggle() },
        new IconMorph { Icon = ArcIcons.Menu, SecondaryIcon = ArcIcons.X, IsToggled = open.Value, Size = ControlSize.Large, OnClick = _ => Toggle() },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex items-center gap-4">
    <IconMorph Icon="ArcIcons.Menu" SecondaryIcon="ArcIcons.X" IsToggled="@_open.Value" Size="ControlSize.Small" OnClick="_ => Toggle()" />
    <IconMorph Icon="ArcIcons.Menu" SecondaryIcon="ArcIcons.X" IsToggled="@_open.Value" Size="ControlSize.Medium" OnClick="_ => Toggle()" />
    <IconMorph Icon="ArcIcons.Menu" SecondaryIcon="ArcIcons.X" IsToggled="@_open.Value" Size="ControlSize.Large" OnClick="_ => Toggle()" />
</div>

@code {
    readonly State<bool> _open = new(false);
    void Toggle() => _open.Value = !_open.Peek();
}
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/IconMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
