# In-view title

> Staggered word-by-word kinetic display title reveal.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text effects`
- Class: `AwA.Arc.InViewTitle`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/in-view-title
- Canonical markdown: https://awaui.com/arc/components/in-view-title.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/in-view-title (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need staggered word-by-word kinetic display title reveal.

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
new InViewTitle
{
    Text = "Crafted for physical motion",
    Variant = InViewTitleVariant.Blur,
    Level = 1,
    IsReplayEnabled = true,
    InView = inView,
    ReplayKey = replayCount,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col items-start gap-4">
    <InViewTitle Text="Crafted for physical motion"
                 Variant="InViewTitleVariant.Blur"
                 Level="1"
                 IsReplayEnabled="true"
                 InView="@_inView.Value"
                 ReplayKey="@_replay.Value" />
    <div class="flex gap-2">
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _replay.Update(v => v + 1))">Replay</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _inView.Update(v => !v))">Toggle InView</Button>
    </div>
</div>

@code {
    readonly State<bool> _inView = new(true);
    readonly State<int> _replay = new(0);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Balance` | `bool` | `false` | `set` | `configuration` | Equalizes multi-line wrapping widths (CSS text-wrap: balance). |
| `BlurRadius` | `double` | `8.0` | `set` | `configuration` | Starting blur radius in px for the Blur variant. |
| `InView` | `bool` | `true` | `set` | `configuration` | Controls visibility trigger; set false to arm hidden and true to reveal. |
| `IsReplayEnabled` | `bool` | `false` | `set` | `configuration` | Plays a 180ms conceal fade when leaving view and replays on re-entry. |
| `Level` | `int` | `2` | `set` | `configuration` | Heading typography scale (1 = H1, 2 = H2, 3 = H3, 4 = paragraph/compact). |
| `ReplayKey` | `int` | `0` | `set` | `configuration` | Increment to restart the reveal sequence cleanly. |
| `SoftBlurRadius` | `double` | `4.0` | `set` | `configuration` | Starting blur radius in px for the Tracking variant. |
| `StaggerMs` | `int` | `60` | `set` | `configuration` | Base stagger delay between word units in ms (capped to 400ms total). |
| `Text` | `string` | `""` | `set` | `configuration` | Title text to reveal (also sets accessible name and sr-only content). |
| `Tracking` | `double` | `-0.025` | `set` | `configuration` | Display letter spacing in em. |
| `Variant` | `InViewTitleVariant` | `Blur` | `set` | `configuration` | Reveal choreography: Blur, Word, Line, Tracking, or Wipe. |
| `Lines` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Explicit lines for the Line variant without automatic reflow. |
| `Leading` | `double` | `1.1` | `set` | `slot` | Line height multiple (InViewTitleToken.TitleLeading). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the heading container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Number of times Build executed (stays strictly constant across all animation frames). |
| `CurrentProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only current progress state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsRevealed` | `bool` | `not extracted` | `get` | `read-only` | Read-only is revealed state exposed by the component. |
| `LineCount` | `int` | `not extracted` | `get` | `read-only` | Read-only line count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Number of times the retained DrawingSurface painted. |
| `RevealedCount` | `int` | `not extracted` | `get` | `read-only` | Read-only revealed count state exposed by the component. |
| `UnitCount` | `int` | `not extracted` | `get` | `read-only` | Read-only unit count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `InViewTitleVariant` (enum)

How an InViewTitle reveals itself (1:1 port of official `TKCode.Arc.InViewTitleVariant`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Word` | `` | `0` | Each word rises 0.9em out of its own clip. |
| `Line` | `` | `1` | Each line (see Lines) rises out of its clip, 80ms apart. |
| `Blur` | `` | `2` | Words sharpen from an 8px blur while lifting 0.2em (default; suits most headings). |
| `Tracking` | `` | `3` | Tight letter spacing opens up while each word clears a soft blur. |
| `Wipe` | `` | `4` | A soft-edged mask uncovers the title from left to right. |

## Implementation notes

Kinetic display title ported 1:1 from official `TKCode.Arc/TextEffects/InViewTitle` (Arc P18 + P20): opacity leads, blur clears next, and movement settles last so the headline is readable before it finishes arriving. Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance. Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.

Use InViewTitle for hero and section display headlines. Under Reduced or Off motion it settles instantly without blur, movement, or masks.

## Accessibility and interaction

- Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance.

## Motion

- Kinetic display title ported 1:1 from official `TKCode.Arc/TextEffects/InViewTitle` (Arc P18 + P20): opacity leads, blur clears next, and movement settles last so the headline is readable before it finishes arriving.
- Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance.
- Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.
- Under Reduced or Off motion it settles instantly without blur, movement, or masks.

## Responsive and platform behavior

- Supports all 5 official reveal variants (Blur, Word, Line, Tracking, Wipe), CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and ArcMotionLevel compliance.
- Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.

## Performance

- Rendered on a single retained DrawingSurface with cached per-word TextLayouts and quantized blur filters so animation frames trigger zero DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Kinetic display title reveal

Opacity leads, blur clears next, and movement settles last so the headline is readable before it finishes arriving. Rendered on a single retained DrawingSurface with cached word TextLayouts and quantized blur filters — zero per-frame DOM rebuilds.

````csharp
new InViewTitle
{
    Text = "Crafted for physical motion",
    Variant = InViewTitleVariant.Blur,
    Level = 1,
    IsReplayEnabled = true,
    InView = inView,
    ReplayKey = replayCount,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col items-start gap-4">
    <InViewTitle Text="Crafted for physical motion"
                 Variant="InViewTitleVariant.Blur"
                 Level="1"
                 IsReplayEnabled="true"
                 InView="@_inView.Value"
                 ReplayKey="@_replay.Value" />
    <div class="flex gap-2">
        <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _replay.Update(v => v + 1))">Replay</Button>
        <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _inView.Update(v => !v))">Toggle InView</Button>
    </div>
</div>

@code {
    readonly State<bool> _inView = new(true);
    readonly State<int> _replay = new(0);
}
````

### All five reveal variants

Compare Blur (8px focus pull), Word (0.9em baseline clip rise), Line (explicit lines 80ms apart), Tracking (center-out letter spread), and Wipe (soft-edged 90° gradient mask) in sync.

````csharp
new InViewTitle { Text = "Blur sharpen reveal", Variant = InViewTitleVariant.Blur };
new InViewTitle { Text = "Masked word baseline rise", Variant = InViewTitleVariant.Word };
new InViewTitle { Text = "Lines rise together", Variant = InViewTitleVariant.Line, Lines = ["Lines rise cleanly", "one by one"] };
new InViewTitle { Text = "Tracking opens gently", Variant = InViewTitleVariant.Tracking };
new InViewTitle { Text = "Soft gradient wipe", Variant = InViewTitleVariant.Wipe };
````

### Editorial hierarchy & CJK balanced wrapping

Heading scales H1 through H4 share the same P20 stagger cadence, with automatic CJK tokenization and optional CSS text-wrap: balance line width equalization.

````csharp
new InViewTitle { Text = "Hero display headline (H1)", Level = 1 };
new InViewTitle { Text = "Section milestone heading (H2)", Level = 2 };
new InViewTitle { Text = "Compact card title (H3)", Level = 3 };
new InViewTitle { Text = "物理动效与极致性能的完美平衡", Level = 2, Variant = InViewTitleVariant.Word, Balance = true };
````

## Related

- [Text shimmer](https://awaui.com/arc/components/text-shimmer.md): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](https://awaui.com/arc/components/text-reveal.md): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](https://awaui.com/arc/components/text-morph.md): Highlights and smoothly transitions changed words using WordDiff.
- [Slot text](https://awaui.com/arc/components/slot-text.md): Odometer / slot-machine rolling glyph text readout.
- [Wave text](https://awaui.com/arc/components/wave-text.md): Interactive sine-wave kinetic typography with hover boost.

## Source and validation

- `src/AwA.Arc.Primitives/TextEffects/InViewTitle.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
