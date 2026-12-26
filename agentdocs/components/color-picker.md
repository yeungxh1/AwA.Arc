# Color picker

> Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.ColorPicker`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/color-picker
- Canonical markdown: https://awaui.com/arc/components/color-picker.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/color-picker (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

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
new ColorPicker
{
    Label = "Accent",
    DefaultColor = Color.Parse("#2F6BFF"),
    ShowAlpha = true,
    ShowContrast = true,
    AllowSaveSwatches = true,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
<ColorPicker Label="Accent" DefaultColor="@Color.Parse(&quot;#2F6BFF&quot;)" AllowSaveSwatches="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AgainstBackgroundText` | `string` | `"against background"` | `set` | `configuration` | Helper text next to the WCAG contrast ratio (default `"against background"`). |
| `AllowSaveSwatches` | `bool` | `false` | `set` | `configuration` | Enables the dashed '+' save-swatch button and reorderable/removable saved swatches row. |
| `Color` | `Color?` | `null` | `set` | `configuration` | Controlled selected color. Leave null for uncontrolled mode. |
| `ContrastBackground` | `Color?` | `null` | `set` | `configuration` | Explicit background for WCAG contrast; when null, provides a Light/Dark toggle. |
| `DefaultColor` | `Color?` | `Arc Blue` | `set` | `configuration` | Initial color when uncontrolled. |
| `DefaultFormat` | `ColorPickerFormat` | `Hex` | `set` | `configuration` | Initial value field format when uncontrolled. |
| `Format` | `ColorPickerFormat?` | `null` | `set` | `configuration` | Controlled value field format (Hex, Rgb, Hsl, Oklch). |
| `InvalidColorText` | `string` | `"Enter a hex, RGB, HSL, or OKLCH color"` | `set` | `configuration` | Validation error text shown when an invalid color string is submitted. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional label displayed above the live hex readout in the header. |
| `MaxSwatches` | `int` | `7` | `set` | `configuration` | Maximum saved swatches retained (newest first). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides global motion level (Full, Reduced, Off). |
| `ShowAlpha` | `bool` | `true` | `set` | `configuration` | Shows or hides the Alpha/Opacity slider with checkerboard backdrop. |
| `ShowContrast` | `bool` | `true` | `set` | `configuration` | Shows or hides the live WCAG 2.1 contrast sample, ratio counter, and grade pill. |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Shows or hides the Copy → Check button next to the value input. |
| `ShowOklchInfo` | `bool` | `true` | `set` | `configuration` | Displays the live OKLCH (L, C, H) numeric readout strip. |
| `SavedSwatches` | `IReadOnlyList<ColorSwatch>?` | `null` | `set` | `data` | Controlled saved swatches list (newest first). |
| `Swatches` | `IReadOnlyList<Color>?` | `8 Arc accents` | `set` | `data` | Curated preset swatches displayed with active ring. |
| `ColorChanged` | `Action<Color>?` | `null` | `set` | `callback` | Callback invoked when the selected color changes. |
| `FormatChanged` | `Action<ColorPickerFormat>?` | `null` | `set` | `callback` | Callback invoked when the active format cycles. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Optional callback invoked with the formatted color text when copied. |
| `SavedSwatchesChanged` | `Action<IReadOnlyList<ColorSwatch>>?` | `null` | `set` | `callback` | Callback invoked when saved swatches are added, reordered, or removed. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Additional HTML/ARIA attributes merged onto the root container. |
| `ContrastGrade` | `string` | `not extracted` | `get` | `read-only` | Read-only contrast grade state exposed by the component. |
| `ContrastRatio` | `double` | `not extracted` | `get` | `read-only` | Read-only contrast ratio state exposed by the component. |
| `FormattedValue` | `string` | `not extracted` | `get` | `read-only` | Read-only formatted value state exposed by the component. |
| `HexValue` | `string` | `not extracted` | `get` | `read-only` | Read-only hex value state exposed by the component. |
| `IsInputInvalid` | `bool` | `not extracted` | `get` | `read-only` | Read-only is input invalid state exposed by the component. |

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

### `ColorPickerFormat` (enum)

Text format of a ColorPicker value field (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Hex` | `` | `0` | #RRGGBB, or #RRGGBBAA when translucent (CSS order). |
| `Rgb` | `` | `1` | rgb(47 107 255 / 80%). |
| `Hsl` | `` | `2` | hsl(223 100% 59%). |
| `Oklch` | `` | `3` | oklch(56.2% 0.214 263.5). |

### `ColorSwatch` (record)

A saved swatch. Id keeps its identity while the row is reordered (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Color` | `Color` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Full-fidelity Arc color picker ported 1:1 from official `TKCode.Arc/Pickers/ColorPicker`. Features a 2D Saturation/Value color pad with spring-following draggable crosshair thumb, rubber-band edge stretch, and keyboard arrow stepping (`Shift` for 10× coarse steps); spectrum Hue and optional Alpha/Opacity sliders with crisp 5px checkerboard backdrop; `HEX`/`RGB`/`HSL`/`OKLCH` format switcher with tolerant parser and Copy → Check button; live WCAG 2.1 contrast ratio readout (`ColorPickerRatioText` + `AAA`/`AA`/`AA large`/`Fails` pill) against Light/Dark or custom backgrounds; curated preset swatch row with active ring; optional saved swatches with reorder/delete; and live OKLCH (L, C, H) readout. All continuous visual surfaces (live preview chip/hex, 2D pad, Hue rail, Alpha rail, WCAG contrast row) render on retained DrawingSurfaces with cached gradients and pre-shaped glyph TextLayouts — strictly 0 per-frame DOM rebuilds during 60/120Hz drags and 0 idle timers once settled or unmounted.

## Accessibility and interaction

- Features a 2D Saturation/Value color pad with spring-following draggable crosshair thumb, rubber-band edge stretch, and keyboard arrow stepping (`Shift` for 10× coarse steps); spectrum Hue and optional Alpha/Opacity sliders with crisp 5px checkerboard backdrop; `HEX`/`RGB`/`HSL`/`OKLCH` format switcher with tolerant parser and Copy → Check button; live WCAG 2.1 contrast ratio readout (`ColorPickerRatioText` + `AAA`/`AA`/`AA large`/`Fails` pill) against Light/Dark or custom backgrounds; curated preset swatch row with active ring; optional saved swatches with reorder/delete; and live OKLCH (L, C, H) readout.

## Motion

- Features a 2D Saturation/Value color pad with spring-following draggable crosshair thumb, rubber-band edge stretch, and keyboard arrow stepping (`Shift` for 10× coarse steps); spectrum Hue and optional Alpha/Opacity sliders with crisp 5px checkerboard backdrop; `HEX`/`RGB`/`HSL`/`OKLCH` format switcher with tolerant parser and Copy → Check button; live WCAG 2.1 contrast ratio readout (`ColorPickerRatioText` + `AAA`/`AA`/`AA large`/`Fails` pill) against Light/Dark or custom backgrounds; curated preset swatch row with active ring; optional saved swatches with reorder/delete; and live OKLCH (L, C, H) readout.

## Responsive and platform behavior

- All continuous visual surfaces (live preview chip/hex, 2D pad, Hue rail, Alpha rail, WCAG contrast row) render on retained DrawingSurfaces with cached gradients and pre-shaped glyph TextLayouts — strictly 0 per-frame DOM rebuilds during 60/120Hz drags and 0 idle timers once settled or unmounted.

## Performance

- All continuous visual surfaces (live preview chip/hex, 2D pad, Hue rail, Alpha rail, WCAG contrast row) render on retained DrawingSurfaces with cached gradients and pre-shaped glyph TextLayouts — strictly 0 per-frame DOM rebuilds during 60/120Hz drags and 0 idle timers once settled or unmounted.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive ColorPicker

Full 2D Saturation/Value color pad, spectrum Hue & Alpha checkerboard rails, HEX/RGB/HSL/OKLCH format switcher with tolerant parser, live WCAG contrast readout (AAA/AA/AA large/Fails), Copy → Check, and curated + saved swatches — rendered on retained DrawingSurfaces with 0 per-frame DOM rebuilds during 60/120Hz drags.

````csharp
new ColorPicker
{
    Label = "Accent",
    DefaultColor = Color.Parse("#2F6BFF"),
    ShowAlpha = true,
    ShowContrast = true,
    AllowSaveSwatches = true,
};
````

`.awaui` form:

````xml
<ColorPicker Label="Accent" DefaultColor="@Color.Parse(&quot;#2F6BFF&quot;)" AllowSaveSwatches="true" />
````

### Live theme accent studio

Drag the 2D pad or Hue rail and apply the picked color directly as the live OKLCH accent seed for the entire gallery.

````csharp
new ColorPicker
{
    Color = _picked.Value,
    ColorChanged = c => _picked.Value = c,
    Label = "Theme Accent",
    ShowAlpha = false,
};
````

`.awaui` form:

````xml
<ColorPicker Color="@_picked.Value" ColorChanged="c => _picked.Value = c" Label="Theme Accent" ShowAlpha="false" />
````

### Custom editorial palette & dark contrast

Supply a curated Swatches list and an explicit dark ContrastBackground to verify AAA/AA legibility for dark-surface tokens.

````csharp
new ColorPicker
{
    DefaultColor = Color.Parse("#38BDF8"),
    ContrastBackground = Color.Parse("#0F172A"),
    AgainstBackgroundText = "on Slate 900",
    Swatches = editorialSwatches,
};
````

`.awaui` form:

````xml
<ColorPicker DefaultColor="@Color.Parse(&quot;#38BDF8&quot;)" ContrastBackground="@Color.Parse(&quot;#0F172A&quot;)" AgainstBackgroundText="on Slate 900" />
````

## Related

- [Calendar](https://awaui.com/arc/components/calendar.md): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](https://awaui.com/arc/components/date-picker.md): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](https://awaui.com/arc/components/date-range-picker.md): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](https://awaui.com/arc/components/date-period-picker.md): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](https://awaui.com/arc/components/time-picker.md): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Source and validation

- `src/AwA.Arc.Primitives/Pickers/ColorPicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
