# Avatar

> Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.

## Identity

- Kind: `component`
- Section / category: `Components` / `Avatars`
- Class: `AwA.Arc.Avatar`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/avatar
- Canonical markdown: https://awaui.com/arc/components/avatar.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/avatar (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.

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
new Avatar { Name = "Maya Lin", Status = PresenceStatus.Online };
new Avatar { Name = "Devon Park", Status = PresenceStatus.Away };
new Avatar { Name = "Nora Sato", Status = PresenceStatus.Busy };
new Avatar { Name = "Liam Brooks", Status = PresenceStatus.Offline };
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Avatar Name="Maya Lin" Status="@PresenceStatus.Online" />
    <Avatar Name="Devon Park" Status="@PresenceStatus.Away" />
    <Avatar Name="Nora Sato" Status="@PresenceStatus.Busy" />
    <Avatar Name="Liam Brooks" Status="@PresenceStatus.Offline" />
</div>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Initials` | `string?` | `null` | `set` | `configuration` | Optional explicit 1-2 character initials overriding Name derivation. |
| `Name` | `string?` | `null` | `set` | `configuration` | Full display name used for aria-label, initials fallback, and deterministic OKLCH hue. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Avatar diameter preset (Small 32px, Medium 40px, Large 48px). |
| `Src` | `string?` | `null` | `set` | `configuration` | Optional image URI, resource, or file path. |
| `Status` | `PresenceStatus` | `PresenceStatus.None` | `set` | `configuration` | Bottom-right presence dot: None, Online, Away, Busy, Offline. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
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

### `PresenceStatus` (enum)

Presence status indicator rendered on an Avatar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `Online` | `` | `1` |  |
| `Away` | `` | `2` |  |
| `Busy` | `` | `3` |  |
| `Offline` | `` | `4` |  |

## Implementation notes

Circular Arc avatar with deterministic OKLCH tint, image support, initials fallback, and presence dot.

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

### Status

Circular identity badge with deterministic OKLCH tint derived from Name, initials fallback, and presence status dot.

````csharp
new Avatar { Name = "Maya Lin", Status = PresenceStatus.Online };
new Avatar { Name = "Devon Park", Status = PresenceStatus.Away };
new Avatar { Name = "Nora Sato", Status = PresenceStatus.Busy };
new Avatar { Name = "Liam Brooks", Status = PresenceStatus.Offline };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Avatar Name="Maya Lin" Status="@PresenceStatus.Online" />
    <Avatar Name="Devon Park" Status="@PresenceStatus.Away" />
    <Avatar Name="Nora Sato" Status="@PresenceStatus.Busy" />
    <Avatar Name="Liam Brooks" Status="@PresenceStatus.Offline" />
</div>
````

### Sizes & Explicit Initials

Avatars scale cleanly across Small, Medium, and Large presets with optional manual Initials.

````csharp
new Avatar { Name = "Ada Lovelace", Size = ControlSize.Small };
new Avatar { Name = "Alan Turing", Size = ControlSize.Medium };
new Avatar { Name = "Grace Hopper", Size = ControlSize.Large, Status = PresenceStatus.Online };
new Avatar { Name = "Arc Bot", Initials = "AI", Size = ControlSize.Large };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Avatar Name="Ada Lovelace" Size="@ControlSize.Small" Status="@PresenceStatus.Online" />
    <Avatar Name="Alan Turing" Size="@ControlSize.Medium" Status="@PresenceStatus.Online" />
    <Avatar Name="Grace Hopper" Size="@ControlSize.Large" Status="@PresenceStatus.Online" />
    <Avatar Name="Arc Bot" Initials="AI" Size="@ControlSize.Large" />
</div>
````

## Related

- [Avatar group](https://awaui.com/arc/components/avatar-group.md): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](https://awaui.com/arc/components/badge.md): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](https://awaui.com/arc/components/status-dot.md): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](https://awaui.com/arc/components/kbd.md): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- [Presence stack](https://awaui.com/arc/components/presence-stack.md): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source and validation

- `src/AwA.Arc.Primitives/Avatars/Avatar.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
