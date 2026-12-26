# Kbd

> Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.

## Identity

- Kind: `component`
- Section / category: `Components` / `Avatars`
- Class: `AwA.Arc.Kbd`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/kbd
- Canonical markdown: https://awaui.com/arc/components/kbd.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/kbd (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.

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
new Kbd { Keys = "shift+k", Listen = true };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Keys` | `string?` | `null` | `set` | `configuration` | Shortcut separated by +. Use mod for Command or Control. |
| `Listen` | `bool` | `false` | `set` | `configuration` | Depress the caps while the shortcut is held. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the theme's motion level). |
| `Platform` | `KbdPlatform` | `Auto` | `set` | `configuration` | Select Mac or Pc to override the system convention. |
| `Pressed` | `bool` | `false` | `set` | `configuration` | Press every cap, for example for 150ms after the same action runs from a click. Default false. |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Cap height: Small 18px (running text), Medium 22px (menus, lists), Large 28px (hero hints). Default Medium. |
| `Text` | `string?` | `null` | `set` | `configuration` | One custom cap drawn verbatim when no keys are set, e.g. `"Esc"`. Also works with Listen. |
| `KeyList` | `IReadOnlyList<string>?` | `null` | `set` | `data` | The shortcut as ordered key names such as `["mod", "enter"]` (wins over Keys). |
| `OnTrigger` | `Action<KeyEvent>?` | `null` | `set` | `callback` | Called when the chord matches. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Custom content for one cap when no keys are set. |
| `Class` | `string?` | `null` | `set` | `shared` | Classes merged onto the outer `&lt;kbd&gt;` element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Inline styles on the outer `&lt;kbd&gt;` element. |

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

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `KbdPlatform` (enum)

Which symbols Kbd draws for modifier and special keys.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Apple symbols on macOS, PC key names elsewhere (follows UseMacConventions). |
| `Mac` | `` | `1` | Apple symbols (`⌘`, `⌥`, `⇧`, `⌃`, `↵`). |
| `Pc` | `` | `2` | Windows/Linux labels (`Ctrl`, `Alt`, `Shift`, `Enter`). |

## Implementation notes

Keyboard keys and shortcuts drawn as crisp key caps (native `&lt;kbd&gt;`), `⌘` or `Ctrl` by platform. Each cap rests on a hairline ledge; with Listen a cap sinks onto it while its key is held anywhere in the window and springs back on release. OnTrigger binds the shortcut in the same place it is shown.

## Accessibility and interaction

- Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.
- Keyboard keys and shortcuts drawn as crisp key caps (native `&lt;kbd&gt;`), `⌘` or `Ctrl` by platform.

## Motion

- Each cap rests on a hairline ledge; with Listen a cap sinks onto it while its key is held anywhere in the window and springs back on release.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Listen for a shortcut

Press Shift + K to see the keys move together. The shortcut is not consumed.

````csharp
new Kbd { Keys = "shift+k", Listen = true };
````

### Platform conventions

The same command on macOS and Windows or Linux.

````csharp
new Kbd { Keys = "mod+shift+p", Platform = KbdPlatform.Mac };
new Kbd { Keys = "mod+shift+p", Platform = KbdPlatform.Pc };
````

## Related

- [Avatar](https://awaui.com/arc/components/avatar.md): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](https://awaui.com/arc/components/avatar-group.md): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](https://awaui.com/arc/components/badge.md): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](https://awaui.com/arc/components/status-dot.md): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Presence stack](https://awaui.com/arc/components/presence-stack.md): Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Source and validation

- `src/AwA.Arc.Primitives/Avatars/Kbd.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
