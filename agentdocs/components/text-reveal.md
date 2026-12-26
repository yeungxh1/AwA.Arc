# Text reveal

> Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text effects`
- Class: `AwA.Arc.TextReveal`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/text-reveal
- Canonical markdown: https://awaui.com/arc/components/text-reveal.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/text-reveal (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need staggered word-by-word reveal timed by UIClock and honoring MotionLevel.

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
new TextReveal
{
    Text = "Interfaces that feel considered from the first frame",
    Level = TextLevel.H2,
    MaxWidthInChars = 24,
    ReplayKey = replayCount,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<TextReveal Text="Interfaces that feel considered from the first frame"
            Level="TextLevel.H2"
            MaxWidthInChars="24"
            ReplayKey="@_replay.Value" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BalanceLines` | `bool` | `true` | `set` | `configuration` | Balances wrapped line widths evenly (CSS text-wrap: balance) with CJK punctuation rules. |
| `BlurRadius` | `double?` | `null` | `set` | `configuration` | Starting Gaussian blur radius in px (defaults to 8px for headings, 4px for Paragraph). |
| `CapTotalStagger` | `bool` | `true` | `set` | `configuration` | When true (default, 1:1 TKCode.Arc), shortens per-unit stagger so total stagger stays under 480ms. |
| `CharStaggerMs` | `int?` | `null` | `set` | `configuration` | Optional explicit per-character stagger in milliseconds when RevealBy is Character. |
| `Delay` | `TimeSpan?` | `null` | `set` | `configuration` | Optional TimeSpan initial delay overriding DelayMs (1:1 TKCode.Arc). |
| `DelayMs` | `int` | `0` | `set` | `configuration` | Initial wait in milliseconds before the first unit rises. |
| `FadeDurationMs` | `int` | `440` | `set` | `configuration` | Opacity fade-in duration in milliseconds on Standard cubic-bezier. |
| `FocusDurationMs` | `int` | `580` | `set` | `configuration` | Blur-to-crisp sharpen duration in milliseconds on Enter cubic-bezier. |
| `IsTriggered` | `bool` | `true` | `set` | `configuration` | When false, waits hidden with clock stopped until set true or Trigger() is called. |
| `Level` | `TextLevel` | `H2` | `set` | `configuration` | Heading level (H1–H3 set role='heading' & aria-level 1–3, 8px blur, 1.1 leading; Paragraph uses 4px blur, 1.4 leading). |
| `MaxWidthInChars` | `double` | `24` | `set` | `configuration` | Line length limit in '0' glyph widths (0 disables the limit). |
| `ReplayKey` | `int` | `0` | `set` | `configuration` | Changing this key restarts the staggered entrance from frame 0. |
| `RevealBy` | `TextRevealUnit` | `Word` | `set` | `configuration` | Stagger granularity: Word (default, 40ms) or Character (16ms, kerning-preserved). |
| `RiseDurationMs` | `int` | `760` | `set` | `configuration` | Vertical 0.62em rise duration in milliseconds on Enter cubic-bezier. |
| `StaggerMs` | `int` | `40` | `set` | `configuration` | Per-word stagger in milliseconds (automatically capped under 480ms when CapTotalStagger is true). |
| `Text` | `string` | `""` | `set` | `configuration` | Headline or paragraph text; use \n for deliberate line breaks. |
| `Tracking` | `double?` | `null` | `set` | `configuration` | Optional letter spacing in `em` (defaults to `-0.03` for headings, `-0.01` for paragraphs). |
| `Leading` | `double?` | `null` | `set` | `slot` | Optional line height multiplier (defaults to `1.1` for headings, `1.4` for paragraphs). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | `get` | `read-only` | Read-only accessible name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays strictly constant across animation frames). |
| `ElapsedSeconds` | `double` | `not extracted` | `get` | `read-only` | Read-only elapsed seconds state exposed by the component. |
| `HeadingLevel` | `int` | `not extracted` | `get` | `read-only` | Read-only heading level state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsRevealing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is revealing state exposed by the component. |
| `IsWaiting` | `bool` | `not extracted` | `get` | `read-only` | Read-only is waiting state exposed by the component. |
| `LineCount` | `int` | `not extracted` | `get` | `read-only` | Read-only line count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |
| `TotalDurationSeconds` | `double` | `not extracted` | `get` | `read-only` | Read-only total duration seconds state exposed by the component. |
| `TotalUnits` | `int` | `not extracted` | `get` | `read-only` | Read-only total units state exposed by the component. |
| `VisibleUnitCount` | `int` | `not extracted` | `get` | `read-only` | Read-only visible unit count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TextLevel` (enum)

Heading level of a text effect; H1–H3 set `role="heading"` and `aria-level` 1–3 (1:1 TKCode.Arc).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `H1` | `` | `0` |  |
| `H2` | `` | `1` |  |
| `H3` | `` | `2` |  |
| `Paragraph` | `` | `3` | A paragraph: body type, 1.4 leading, and softer 4px blur. |

### `TextRevealUnit` (enum)

Granularity of staggered entrance units in TextReveal.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Word` | `` | `0` | Staggered word-by-word reveal (official TKCode.Arc default). |
| `Character` | `` | `1` | Staggered character-by-character reveal with exact kerning offsets. |

## Implementation notes

Staggered headline and paragraph reveal ported 1:1 from official `TKCode.Arc/TextEffects/TextReveal`. Each word (or character when RevealBy is Character) rises `0.62em` out of a feathered bottom clip mask over `760ms` (`Enter` cubic-bezier) while fading in over `440ms` (`Standard`) and sharpening from Gaussian blur (`8px` headings, `4px` paragraphs) over `580ms` (`Enter`). Lines balance cleanly within MaxWidthInChars (default `24ch`) with CJK punctuation-aware wrapping, and total stagger stays capped under `480ms`. Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.

Reserve TextReveal for hero headlines and onboarding leads that enter once. Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- Each word (or character when RevealBy is Character) rises `0.62em` out of a feathered bottom clip mask over `760ms` (`Enter` cubic-bezier) while fading in over `440ms` (`Standard`) and sharpening from Gaussian blur (`8px` headings, `4px` paragraphs) over `580ms` (`Enter`).
- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.
- Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.

## Responsive and platform behavior

- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.

## Performance

- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.
- Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Feathered blur-rise headline reveal

Each word rises 0.62em out of a feathered bottom clip mask while sharpening from 8px Gaussian blur and fading in on cubic-bezier tracks (760ms rise · 440ms fade · 580ms focus). Rendered on a retained DrawingSurface with zero per-frame DOM rebuilds.

````csharp
new TextReveal
{
    Text = "Interfaces that feel considered from the first frame",
    Level = TextLevel.H2,
    MaxWidthInChars = 24,
    ReplayKey = replayCount,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<TextReveal Text="Interfaces that feel considered from the first frame"
            Level="TextLevel.H2"
            MaxWidthInChars="24"
            ReplayKey="@_replay.Value" />
````

### Word-by-word vs. character-by-character

Switch between TKCode.Arc's default word stagger (40ms capped under 480ms) and kerning-accurate character stagger (16ms).

````csharp
new TextReveal { Text = "Crafted down to every subpixel", RevealBy = TextRevealUnit.Word };
new TextReveal { Text = "Crafted down to every subpixel", RevealBy = TextRevealUnit.Character };
````

`.awaui` form:

````xml
@using AwA.Arc

<TextReveal Text="Crafted down to every subpixel" RevealBy="TextRevealUnit.Word" />
<TextReveal Text="Crafted down to every subpixel" RevealBy="TextRevealUnit.Character" />
````

### Typography levels & CJK balanced wrapping

Headings (H1–H3) use tight display tracking, 1.1 leading, and 8px blur; Paragraph switches to body type, 1.4 leading, and a softer 4px blur. CJK runs break per character while keeping punctuation glued cleanly.

````csharp
new TextReveal { Text = "A quieter way to ship", Level = TextLevel.H3 };
new TextReveal { Text = "交给 Arc，让文字在每一帧都恰如其分。", Level = TextLevel.Paragraph, MaxWidthInChars = 24 };
````

`.awaui` form:

````xml
@using AwA.Arc

<TextReveal Text="A quieter way to ship" Level="TextLevel.H3" />
<TextReveal Text="交给 Arc，让文字在每一帧都恰如其分。" Level="TextLevel.Paragraph" />
````

## Related

- [Text shimmer](https://awaui.com/arc/components/text-shimmer.md): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text morph](https://awaui.com/arc/components/text-morph.md): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](https://awaui.com/arc/components/in-view-title.md): Staggered word-by-word kinetic display title reveal.
- [Slot text](https://awaui.com/arc/components/slot-text.md): Odometer / slot-machine rolling glyph text readout.
- [Wave text](https://awaui.com/arc/components/wave-text.md): Interactive sine-wave kinetic typography with hover boost.

## Source and validation

- `src/AwA.Arc.Primitives/TextEffects/TextReveal.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
