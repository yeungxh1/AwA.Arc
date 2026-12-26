# Text morph

> Highlights and smoothly transitions changed words using WordDiff.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text effects`
- Class: `AwA.Arc.TextMorph`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/text-morph
- Canonical markdown: https://awaui.com/arc/components/text-morph.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/text-morph (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need highlights and smoothly transitions changed words using WordDiff.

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
new TextMorph
{
    Text = statuses[index],
    Matching = TextMorphMatching.Occurrence,
    Spring = ArcSpring.Morph,
    Class = "text-2xl font-semibold tracking-tight",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <TextMorph Text="@_statuses[_index.Value]" Class="text-2xl font-semibold tracking-tight" />
    <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@NextStatus">Next status</Button>
</div>

@code {
    static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
    readonly State<int> _index = new(0);
    void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BlurRadius` | `double` | `4.0` | `set` | `configuration` | Peak blur radius in px for entering and exiting tokens (0 disables blur). |
| `EnterRiseEm` | `double` | `0.14` | `set` | `configuration` | Vertical rise distance for entering tokens in em (TextMorphToken.EnterRiseEm). |
| `ExitLiftEm` | `double` | `0.10` | `set` | `configuration` | Vertical lift distance for exiting tokens in em (TextMorphToken.ExitLiftEm). |
| `Matching` | `TextMorphMatching` | `Occurrence` | `set` | `configuration` | Token pairing strategy: Occurrence (per-char), PrefixSuffix (pinned ends), or Word (word-level X/Y glide). |
| `Spring` | `ArcSpring` | `Morph` | `set` | `configuration` | Spring preset driving token glide and container size transitions. |
| `Text` | `string` | `""` | `set` | `configuration` | Target string morphed smoothly from the previous value. |
| `Wrap` | `bool` | `false` | `set` | `configuration` | Enables multi-line wrapping with smooth container width and height spring interpolation. |
| `Leading` | `double` | `0` | `set` | `slot` | Optional explicit line-height multiplier (0 uses inherited font metrics). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGlyphCount` | `int` | `not extracted` | `get` | `read-only` | Read-only active glyph count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays strictly constant across all animation frames). |
| `CurrentHeight` | `double` | `not extracted` | `get` | `read-only` | Read-only current height state exposed by the component. |
| `CurrentWidth` | `double` | `not extracted` | `get` | `read-only` | Read-only current width state exposed by the component. |
| `DisplayText` | `string` | `not extracted` | `get` | `read-only` | Read-only display text state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `LeavingGlyphCount` | `int` | `not extracted` | `get` | `read-only` | Read-only leaving glyph count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |
| `TargetHeight` | `double` | `not extracted` | `get` | `read-only` | Read-only target height state exposed by the component. |
| `TargetWidth` | `double` | `not extracted` | `get` | `read-only` | Read-only target width state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcSpring` (enum)

Arc spring presets.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Smooth` | `` | `0` |  |
| `Snappy` | `` | `1` |  |
| `Morph` | `` | `2` |  |
| `Responsive` | `` | `3` |  |
| `Gentle` | `` | `4` |  |
| `Quick` | `` | `5` |  |
| `Settle` | `` | `6` |  |

### `TextMorphMatching` (enum)

How TextMorph pairs tokens between the old and new text (1:1 TKCode.Arc + word mode).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Occurrence` | `` | `0` | By character and occurrence: the second "i" pairs with the second "i" (official Arc TextMorph default). |
| `PrefixSuffix` | `` | `1` | Shared leading and trailing runs (&gt;= 2 characters) keep their identity; the middle is replaced (official Arc CopyButton / ActionButton). |
| `Word` | `` | `2` | Word-level occurrence matching: shared words smoothly glide to their new X/Y positions across single or wrapped lines. |

## Implementation notes

Kinetic text morphing component ported 1:1 from official `TKCode.Arc/TextEffects/TextMorph` (Arc P4): shared letters or words smoothly glide on Morph to their new X/Y positions while removed tokens blur, shrink, and lift away and newly inserted tokens stagger-rise and sharpen in with smooth spring-interpolated container width and height. Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.

Use TextMorph for concise status pills, button labels, plan prices, and morphing subheadlines. Inherits foreground color via text-current and animates with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Highlights and smoothly transitions changed words using WordDiff.
- Kinetic text morphing component ported 1:1 from official `TKCode.Arc/TextEffects/TextMorph` (Arc P4): shared letters or words smoothly glide on Morph to their new X/Y positions while removed tokens blur, shrink, and lift away and newly inserted tokens stagger-rise and sharpen in with smooth spring-interpolated container width and height.
- Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.
- Use TextMorph for concise status pills, button labels, plan prices, and morphing subheadlines.

## Responsive and platform behavior

- Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.

## Performance

- Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Kinetic status morph

Shared characters glide smoothly on ArcSpring.Morph while exiting letters blur and lift away and new letters stagger-rise into focus. Container width follows on the same spring with zero per-frame DOM rebuilds.

````csharp
new TextMorph
{
    Text = statuses[index],
    Matching = TextMorphMatching.Occurrence,
    Spring = ArcSpring.Morph,
    Class = "text-2xl font-semibold tracking-tight",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <TextMorph Text="@_statuses[_index.Value]" Class="text-2xl font-semibold tracking-tight" />
    <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@NextStatus">Next status</Button>
</div>

@code {
    static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
    readonly State<int> _index = new(0);
    void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
}
````

### Prefix and suffix pricing

Pin shared leading and trailing runs (>= 2 chars) with Matching = PrefixSuffix so currency signs and billing units glide smoothly while only the changed digits morph.

````csharp
string[] prices = ["$12 / month", "$120 / year", "$10 / month"];

new TextMorph
{
    Text = prices[index],
    Matching = TextMorphMatching.PrefixSuffix,
    Class = "text-2xl font-semibold tracking-tight tabular-nums",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <TextMorph Text="@_prices[_index.Value]"
               Matching="TextMorphMatching.PrefixSuffix"
               Class="text-2xl font-semibold tracking-tight tabular-nums" />
    <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@ChangePlan">Change plan</Button>
</div>

@code {
    static readonly string[] _prices = ["$12 / month", "$120 / year", "$10 / month"];
    readonly State<int> _index = new(0);
    void ChangePlan(PointerEvent _) => _index.Update(v => (v + 1) % _prices.Length);
}
````

### Word-level multi-line morph

With Matching = Word and Wrap = true, shared words spring smoothly across X and Y coordinates while exiting words fade+blur out, entering words rise+sharpen in, and container height springs cleanly.

````csharp
new TextMorph
{
    Text = headlines[index],
    Matching = TextMorphMatching.Word,
    Wrap = true,
    Class = "text-xl font-semibold tracking-tight",
};
````

## Related

- [Text shimmer](https://awaui.com/arc/components/text-shimmer.md): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](https://awaui.com/arc/components/text-reveal.md): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [In-view title](https://awaui.com/arc/components/in-view-title.md): Staggered word-by-word kinetic display title reveal.
- [Slot text](https://awaui.com/arc/components/slot-text.md): Odometer / slot-machine rolling glyph text readout.
- [Wave text](https://awaui.com/arc/components/wave-text.md): Interactive sine-wave kinetic typography with hover boost.

## Source and validation

- `src/AwA.Arc.Primitives/TextEffects/TextMorph.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
