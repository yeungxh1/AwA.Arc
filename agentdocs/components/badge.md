# Badge

> Compact pill label supporting 7 semantic variants and optional live status dots.

## Identity

- Kind: `component`
- Section / category: `Components` / `Avatars`
- Class: `AwA.Arc.Badge`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/badge
- Canonical markdown: https://awaui.com/arc/components/badge.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/badge (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need compact pill label supporting 7 semantic variants and optional live status dots.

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
new Badge { Variant = BadgeVariant.Default, Children = ["Default"] };
new Badge { Variant = BadgeVariant.Accent, Children = ["Accent"] };
new Badge { Variant = BadgeVariant.Secondary, Children = ["Secondary"] };
new Badge { Variant = BadgeVariant.Outline, Children = ["Outline"] };
new Badge { Variant = BadgeVariant.Success, Children = ["Success"] };
new Badge { Variant = BadgeVariant.Warning, Children = ["Warning"] };
new Badge { Variant = BadgeVariant.Danger, Children = ["Danger"] };
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Badge Variant="@BadgeVariant.Default">Default</Badge>
    <Badge Variant="@BadgeVariant.Accent">Accent</Badge>
    <Badge Variant="@BadgeVariant.Secondary">Secondary</Badge>
    <Badge Variant="@BadgeVariant.Outline">Outline</Badge>
    <Badge Variant="@BadgeVariant.Success">Success</Badge>
    <Badge Variant="@BadgeVariant.Warning">Warning</Badge>
    <Badge Variant="@BadgeVariant.Danger">Danger</Badge>
</div>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ShowDot` | `bool` | `false` | `set` | `configuration` | Prepends a small tone-matched indicator dot before Children. |
| `Variant` | `BadgeVariant` | `BadgeVariant.Default` | `set` | `configuration` | Semantic style: Default, Accent, Secondary, Outline, Success, Warning, Danger. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Badge text or inline icon + text content. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the pill. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BadgeVariant` (enum)

Visual style variant for Badge.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` |  |
| `Accent` | `` | `1` |  |
| `Secondary` | `` | `2` |  |
| `Outline` | `` | `3` |  |
| `Success` | `` | `4` |  |
| `Warning` | `` | `5` |  |
| `Danger` | `` | `6` |  |

## Implementation notes

Compact Arc pill badge with CVA semantic variants and an optional leading status dot.

## Accessibility and interaction

- Compact pill label supporting 7 semantic variants and optional live status dots.
- Compact Arc pill badge with CVA semantic variants and an optional leading status dot.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Tones

Compact pill labels across all seven semantic variants with optional status dots.

````csharp
new Badge { Variant = BadgeVariant.Default, Children = ["Default"] };
new Badge { Variant = BadgeVariant.Accent, Children = ["Accent"] };
new Badge { Variant = BadgeVariant.Secondary, Children = ["Secondary"] };
new Badge { Variant = BadgeVariant.Outline, Children = ["Outline"] };
new Badge { Variant = BadgeVariant.Success, Children = ["Success"] };
new Badge { Variant = BadgeVariant.Warning, Children = ["Warning"] };
new Badge { Variant = BadgeVariant.Danger, Children = ["Danger"] };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Badge Variant="@BadgeVariant.Default">Default</Badge>
    <Badge Variant="@BadgeVariant.Accent">Accent</Badge>
    <Badge Variant="@BadgeVariant.Secondary">Secondary</Badge>
    <Badge Variant="@BadgeVariant.Outline">Outline</Badge>
    <Badge Variant="@BadgeVariant.Success">Success</Badge>
    <Badge Variant="@BadgeVariant.Warning">Warning</Badge>
    <Badge Variant="@BadgeVariant.Danger">Danger</Badge>
</div>
````

### Status Dots

Set ShowDot = true to prepend a tone-matched circular indicator for live statuses.

````csharp
new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = ["Operational"] };
new Badge { Variant = BadgeVariant.Warning, ShowDot = true, Children = ["Degraded"] };
new Badge { Variant = BadgeVariant.Danger, ShowDot = true, Children = ["Outage"] };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Badge Variant="@BadgeVariant.Success" ShowDot="true">Operational</Badge>
    <Badge Variant="@BadgeVariant.Warning" ShowDot="true">Degraded</Badge>
    <Badge Variant="@BadgeVariant.Danger" ShowDot="true">Outage</Badge>
    <Badge Variant="@BadgeVariant.Secondary" ShowDot="true">Beta</Badge>
</div>
````

## Related

- [Avatar](https://awaui.com/arc/components/avatar.md): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](https://awaui.com/arc/components/avatar-group.md): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Status dot](https://awaui.com/arc/components/status-dot.md): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](https://awaui.com/arc/components/kbd.md): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](https://awaui.com/arc/components/presence-stack.md): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source and validation

- `src/AwA.Arc.Primitives/Avatars/Badge.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
