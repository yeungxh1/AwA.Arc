# Avatar group

> Overlapping bordered avatar stack with automatic +N overflow indicator.

## Identity

- Kind: `component`
- Section / category: `Components` / `Avatars`
- Class: `AwA.Arc.AvatarGroup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/avatar-group
- Canonical markdown: https://awaui.com/arc/components/avatar-group.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/avatar-group (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need overlapping bordered avatar stack with automatic +N overflow indicator.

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
new AvatarGroup
{
    Max = 4,
    Size = ControlSize.Medium,
    Items =
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<AvatarGroup Max="4" Size="@ControlSize.Medium" Items="@team" />

@code {
    IReadOnlyList<(string Name, string? Src)> team =>
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ];
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Max` | `int` | `4` | `set` | `configuration` | Maximum avatars shown before collapsing the remainder into +N. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Size applied to both visible avatars and the overflow badge. |
| `Items` | `IReadOnlyList<ValueTuple<string, string>>?` | `null` | `set` | `data` | Convenience tuple list rendered automatically as ringed Avatar nodes. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional custom Avatar children when Items is not provided. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |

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

Overlapping stack of circular Avatar items with an automatic `+N` overflow badge.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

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

### Team

Overlapping ring-bordered avatar stack that automatically collapses excess members into a +N overflow pill.

````csharp
new AvatarGroup
{
    Max = 4,
    Size = ControlSize.Medium,
    Items =
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<AvatarGroup Max="4" Size="@ControlSize.Medium" Items="@team" />

@code {
    IReadOnlyList<(string Name, string? Src)> team =>
    [
        ("Maya Lin", null),
        ("Devon Park", null),
        ("Nora Sato", null),
        ("Liam Brooks", null),
        ("Elena Vance", null),
        ("Theo Grant", null),
    ];
}
````

### Sizes & Limits

Spacing, ring width, and overflow pill sizing adapt automatically to ControlSize.

````csharp
new AvatarGroup { Max = 3, Size = ControlSize.Small, Items = team };
new AvatarGroup { Max = 3, Size = ControlSize.Medium, Items = team };
new AvatarGroup { Max = 3, Size = ControlSize.Large, Items = team };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-6">
    <AvatarGroup Max="3" Size="@ControlSize.Small" Items="@team" />
    <AvatarGroup Max="3" Size="@ControlSize.Medium" Items="@team" />
    <AvatarGroup Max="3" Size="@ControlSize.Large" Items="@team" />
</div>
````

## Related

- [Avatar](https://awaui.com/arc/components/avatar.md): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Badge](https://awaui.com/arc/components/badge.md): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](https://awaui.com/arc/components/status-dot.md): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](https://awaui.com/arc/components/kbd.md): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](https://awaui.com/arc/components/presence-stack.md): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source and validation

- `src/AwA.Arc.Primitives/Avatars/AvatarGroup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
