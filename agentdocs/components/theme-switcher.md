# Theme switcher

> Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.

## Identity

- Kind: `component`
- Section / category: `Components` / `Buttons`
- Class: `AwA.Arc.ThemeSwitcher`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/theme-switcher
- Canonical markdown: https://awaui.com/arc/components/theme-switcher.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/theme-switcher (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.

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
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Reveal },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Reveal, IsIconOnly = true },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse, IsIconOnly = true },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Split },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Split, IsIconOnly = true },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Rise },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Rise, IsIconOnly = true },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" IsIconOnly="true" />
</div>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | `set` | `configuration` | Renders a square icon-only sun/moon button when true (and ShowLabel is false). |
| `ShowLabel` | `bool` | `false` | `set` | `configuration` | Forces the label to remain visible even when IsIconOnly is set. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control size scale (Small, Medium, Large). |
| `Text` | `string` | `"Switch theme"` | `set` | `configuration` | Button label text; set to empty string to display dynamic 'Light' / 'Dark' text. |
| `Transition` | `ThemeSwitcherVariant` | `Reveal` | `set` | `configuration` | Full-viewport snapshot transition: Reveal, Eclipse, Split, or Rise. |
| `Variant` | `ButtonVariant` | `Secondary` | `set` | `configuration` | Arc Button style variant for the trigger. |
| `OnToggle` | `Action<bool>?` | `null` | `set` | `callback` | Invoked with true when switching to Dark mode, false for Light. |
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

### `ThemeSwitcherVariant` (enum)

Viewport reveal transition style for ThemeSwitcher.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reveal` | `` | `0` |  |
| `Eclipse` | `` | `1` |  |
| `Split` | `` | `2` |  |
| `Rise` | `` | `3` |  |

## Implementation notes

Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.

## Accessibility and interaction

- Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.

## Motion

- Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon.
- Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.

## Responsive and platform behavior

- Interactive light/dark appearance toggle bound reactively to Current, with +/-30deg Sun/Moon rotation swap, per-variant dark nudge on CSS spring, and full-viewport snapshot reveal transitions.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Variants

Click any pair (labeled or icon-only) to trigger all four full-window Arc viewport reveal transitions: Reveal, Eclipse, Split, and Rise.

````csharp
new Div
{
    Class = "flex flex-wrap items-center gap-3",
    Children =
    [
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Reveal },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Reveal, IsIconOnly = true },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Eclipse, IsIconOnly = true },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Split },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Split, IsIconOnly = true },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Rise },
        new ThemeSwitcher { Transition = ThemeSwitcherVariant.Rise, IsIconOnly = true },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" IsIconOnly="true" />
</div>
````

### Handling the toggle

Listen to OnToggle to persist the user's light/dark preference or synchronize external chrome.

````csharp
new ThemeSwitcher
{
    Transition = ThemeSwitcherVariant.Rise,
    Text = "",
    ShowLabel = true,
    OnToggle = isDark => status.Value = isDark ? "Applied Dark appearance" : "Applied Light appearance",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise"
                   Text=""
                   ShowLabel="true"
                   OnToggle="HandleToggle" />
    <text class="text-sm text-secondary">@_status.Value</text>
</div>

@code {
    readonly State<string> _status = new("Click to persist appearance");

    void HandleToggle(bool isDark) =>
        _status.Value = isDark ? "Applied Dark appearance" : "Applied Light appearance";
}
````

## Related

- [Button](https://awaui.com/arc/components/button.md): Primary, secondary, ghost, danger and text actions with snappy spring press scale and loading state.
- [Action button](https://awaui.com/arc/components/action-button.md): Stateful action trigger that transitions smoothly through idle, loading, success and error feedback.
- [Action swap](https://awaui.com/arc/components/action-swap.md): Multi-state morphing pill (Follow / Following, Send / Sent) with spring width, per-char morph and async spinner fold.
- [Confirm morph](https://awaui.com/arc/components/confirm-morph.md): In-place destructive confirmation pill supporting press, hold and countdown modes with undo and hover-pausable timeouts.
- [Cart fly](https://awaui.com/arc/components/cart-fly.md): Add-to-cart button that lifts a copy of the product photo off its card and drops it into the cart along a parabolic arc, with additive bag catch impulses and rolling badge digits.

## Source and validation

- `src/AwA.Arc.Primitives/Buttons/ThemeSwitcher.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
