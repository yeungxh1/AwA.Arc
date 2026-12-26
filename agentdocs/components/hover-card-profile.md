# Hover card profile

> Rich user profile card with avatar, role badge, bio, stats and follow toggle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.HoverCardProfile`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/hover-card-profile
- Canonical markdown: https://awaui.com/arc/components/hover-card-profile.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/hover-card-profile (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need rich user profile card with avatar, role badge, bio, stats and follow toggle.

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
new HoverCardProfile
{
    Name = "Ada Lovelace",
    Handle = "@ada",
    RoleBadge = "Maintainer",
    Presence = PresenceStatus.Online,
    Bio = "Designing deterministic spring motion and OKLCH systems.",
    ActionLabel = "Follow",
    Stats = [new("Repos", "42"), new("Followers", "3.8k")],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActionLabel` | `string?` | `null` | `set` | `configuration` | Optional primary action button label (e.g. "Follow"). |
| `ActiveActionLabel` | `string` | `"Following"` | `set` | `configuration` | Label shown when Following is true (default "Following"). |
| `Bio` | `string?` | `null` | `set` | `configuration` | Optional biographical summary. |
| `DefaultFollowing` | `bool` | `false` | `set` | `configuration` | Initial uncontrolled toggle state. |
| `Following` | `bool?` | `null` | `set` | `configuration` | Controlled toggle state for the action button. |
| `Handle` | `string?` | `null` | `set` | `configuration` | Optional handle or email (e.g. "@ada"). |
| `Initials` | `string?` | `null` | `set` | `configuration` | Optional initials override for the avatar. |
| `Meta` | `string?` | `null` | `set` | `configuration` | Optional metadata footer line (e.g. location or join date). |
| `Name` | `string` | `""` | `set` | `configuration` | Display name of the person or entity. |
| `Presence` | `PresenceStatus` | `None` | `set` | `configuration` | Online, Away, Busy, Offline, or None. |
| `RoleBadge` | `string?` | `null` | `set` | `configuration` | Optional role or status pill badge. |
| `Stats` | `IReadOnlyList<HoverCardProfileStat>?` | `null` | `set` | `data` | Footer metric label/value pairs. |
| `FollowingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the action/follow button toggles. |
| `OnAction` | `Action?` | `null` | `set` | `callback` | Invoked whenever the action button is clicked. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the profile container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `HoverCardProfileStat` (record)

Key/value metric displayed in the footer of HoverCardProfile.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `string` | `` | Primary value carried by the model. |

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

Structured rich user or workspace profile card built for HoverCardContent (or standalone use) featuring avatar, verified/role badge, bio, stats, and follow/action toggle.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Structured rich user or workspace profile card built for HoverCardContent (or standalone use) featuring avatar, verified/role badge, bio, stats, and follow/action toggle.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Team directory profile cards

Rich collaborator cards with presence indicators, role badges, bios, metrics, and interactive Follow / Following toggles.

````csharp
new HoverCardProfile
{
    Name = "Ada Lovelace",
    Handle = "@ada",
    RoleBadge = "Maintainer",
    Presence = PresenceStatus.Online,
    Bio = "Designing deterministic spring motion and OKLCH systems.",
    ActionLabel = "Follow",
    Stats = [new("Repos", "42"), new("Followers", "3.8k")],
};
````

### Triggered inside HoverCard

Hover or click an inline mention to reveal HoverCardProfile inside a floating HoverCard surface.

````csharp
new HoverCard
{
    Trigger = new Span("@ada"),
    Content = new HoverCardProfile { Name = "Ada Lovelace", Handle = "@ada", ActionLabel = "Follow" },
};
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source and validation

- `src/AwA.Arc.Primitives/Overlays/HoverCardProfile.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
