# Slot text

> Odometer / slot-machine rolling glyph text readout.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text effects`
- Class: `AwA.Arc.SlotText`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/slot-text
- Canonical markdown: https://awaui.com/arc/components/slot-text.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/slot-text (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need odometer / slot-machine rolling glyph text readout.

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
new SlotText
{
    Value = 14_820.50,
    Format = n => $"${n:#,##0.00}",
    Spins = 1,
    Duration = TimeSpan.FromSeconds(0.9),
    Stagger = TimeSpan.FromSeconds(0.07),
    Class = "text-4xl font-bold tracking-tight",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <SlotText Value="@_amount.Value"
              Format="@(n => $"${n:#,##0.00}")"
              Class="text-4xl font-bold tracking-tight text-foreground" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Primary" OnClick="@(_ => _amount.Update(v => v + 345.25))">+$345.25</Button>
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 999.00)">$999.00</Button>
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 1000.00)">$1,000.00</Button>
    </div>
</div>

@code {
    readonly State<double> _amount = new(14_820.50);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Align` | `SlotTextAlign?` | `null` | `set` | `configuration` | End matches reels from the last char (numbers); Start matches from the first (text). |
| `Announce` | `bool` | `false` | `set` | `configuration` | Sets aria-live="polite" to announce updated values to screen readers. |
| `CellPitchEm` | `double` | `1.6` | `set` | `configuration` | Distance between two cells of a reel in `em` (TKCode.Arc `SlotTextToken.CellPitchEm = 1.6`). |
| `Duration` | `TimeSpan` | `0.9s` | `set` | `configuration` | Spin duration for the first reel; later reels add Stagger each. |
| `EdgeFadeEm` | `double` | `0.24` | `set` | `configuration` | Height over which moving glyphs fade at the window's top and bottom edges in `em` (TKCode.Arc `0.24`). |
| `LineHeightEm` | `double` | `1.15` | `set` | `configuration` | Height of the text line in `em` (TKCode.Arc `SlotTextToken.LineHeightEm = 1.15`). |
| `ReplayKey` | `int` | `0` | `set` | `configuration` | Incrementing or changing this key triggers a reel replay under Full motion. |
| `ReplayOnHover` | `bool` | `false` | `set` | `configuration` | Replays a slot spin across all reels on pointer enter with zero DOM rebuilds. |
| `RollSteps` | `int` | `6` | `set` | `configuration` | Legacy roll step count (default `6`). When customized without changing Duration, derives spin duration as `RollSteps * StepDurationMs`. |
| `Spins` | `int` | `1` | `set` | `configuration` | Extra full turns a digit reel makes before landing (0 rolls straight to target). |
| `Stagger` | `TimeSpan` | `0.07s` | `set` | `configuration` | Delay between reels stopping left-to-right. |
| `StepDurationMs` | `int` | `40` | `set` | `configuration` | Legacy milliseconds per roll tick (default `40`). When customized without changing Duration, scales spin duration. |
| `Tabular` | `bool` | `true` | `set` | `configuration` | Enables tabular numeral font features (tnum) for zero horizontal jitter. |
| `Text` | `string` | `""` | `set` | `configuration` | Target string readout when Value is null. |
| `Value` | `object?` | `null` | `set` | `configuration` | Number or text to display. Numbers go through Format (default en-US grouping); takes precedence over Text when non-null. |
| `WindowInsetXEm` | `double` | `0.08` | `set` | `configuration` | How far a reel's clip window reaches past the slot horizontally in `em` (TKCode.Arc `0.08`). |
| `WindowInsetYEm` | `double` | `0.22` | `set` | `configuration` | How far a reel's clip window reaches past the line at the top and bottom in `em` (TKCode.Arc `0.22`). |
| `Format` | `Func<double, string>?` | `null` | `set` | `callback` | Custom formatter for numeric Value (null uses en-US #,##0.###). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays constant across all animation frames). |
| `DisplayText` | `string` | `not extracted` | `get` | `read-only` | Read-only display text state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsSettled` | `bool` | `not extracted` | `get` | `read-only` | Read-only is settled state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SlotTextAlign` (enum)

Which end of a SlotText its reels are matched from when the length changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` | Reels are matched from the first character; new ones grow on the right. |
| `End` | `` | `1` | Reels are matched from the last character; new ones grow on the left, so 999 to 1,000 keeps the ones. |

## Implementation notes

Arc slot text: text and numbers that spin into their new value like slot machine reels (1:1 port of official `TKCode.Arc/TextEffects/SlotText`). Every character is a reel; digits count through the wheel in the direction the number moved, letters shuffle deterministically through their alphabet, and reels stop left-to-right with a soft cubic-bezier landing that never passes the target. Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.

Use SlotText for high-impact metric reveals, prices, release tags, and status transitions. Digits turn directionally through the wheel while letters shuffle deterministically — all painted directly on DrawingSurface with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.
- Use SlotText for high-impact metric reveals, prices, release tags, and status transitions.

## Responsive and platform behavior

- Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.

## Performance

- Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Mechanical slot-machine reel text

Every character is an independent reel rendered on a retained DrawingSurface with cached glyphs, vertical edge-fade masking, and velocity-proportional motion blur — running with zero per-frame DOM rebuilds. Leading currency symbols stay pinned while digits roll directionally and new columns spring in cleanly.

````csharp
new SlotText
{
    Value = 14_820.50,
    Format = n => $"${n:#,##0.00}",
    Spins = 1,
    Duration = TimeSpan.FromSeconds(0.9),
    Stagger = TimeSpan.FromSeconds(0.07),
    Class = "text-4xl font-bold tracking-tight",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <SlotText Value="@_amount.Value"
              Format="@(n => $"${n:#,##0.00}")"
              Class="text-4xl font-bold tracking-tight text-foreground" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Primary" OnClick="@(_ => _amount.Update(v => v + 345.25))">+$345.25</Button>
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 999.00)">$999.00</Button>
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 1000.00)">$1,000.00</Button>
    </div>
</div>

@code {
    readonly State<double> _amount = new(14_820.50);
}
````

### Alphabetic shuffle & length morphing

Text values match reels from the start, shuffle letters deterministically through their own case, and spring-shrink departing reels cleanly.

````csharp
new SlotText
{
    Value = statusWord,
    Align = SlotTextAlign.Start,
    Spins = 1,
    Class = "text-3xl font-bold tracking-tight",
};
````

### Hover replay & tabular KPI strip

Enable ReplayOnHover for tactile metric cards, and keep Tabular = true so numeric readouts never jitter horizontally.

````csharp
new SlotText { Value = 128_450, Format = n => $"${n:#,##0}", ReplayOnHover = true };
new SlotText { Text = "v2.4.0", ReplayOnHover = true, Class = "text-accent" };
new SlotText { Value = 18.4, Format = n => $"{n:0.0} ms", ReplayOnHover = true };
````

## Related

- [Text shimmer](https://awaui.com/arc/components/text-shimmer.md): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](https://awaui.com/arc/components/text-reveal.md): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](https://awaui.com/arc/components/text-morph.md): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](https://awaui.com/arc/components/in-view-title.md): Staggered word-by-word kinetic display title reveal.
- [Wave text](https://awaui.com/arc/components/wave-text.md): Interactive sine-wave kinetic typography with hover boost.

## Source and validation

- `src/AwA.Arc.Primitives/TextEffects/SlotText.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
