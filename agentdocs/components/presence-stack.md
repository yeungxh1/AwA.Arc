# Presence stack

> Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

## Identity

- Kind: `component`
- Section / category: `Components` / `Avatars`
- Class: `AwA.Arc.Pro.PresenceStack`
- Install package: `AwAUI.Arc.Pro`
- Gallery: https://awaui.com/arc/core/presence-stack
- Canonical markdown: https://awaui.com/arc/components/presence-stack.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/presence-stack (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Pro;

new PresenceStack
{
    MaxVisible = 4,
    SelfId = "u1",
    Heading = "Here now",
    Users = collaborators,
    OnUserClick = user => FollowCollaborator(user.Id),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Pro

<PresenceStack MaxVisible="4"
               SelfId="u1"
               Heading="Here now"
               Users="@_collaborators" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AnnouncesChanges` | `bool` | `true` | `set` | `configuration` | Polite aria-live announcements for post-mount joins and leaves. |
| `CountLabel` | `string?` | `null` | `set` | `configuration` | Optional suffix after the rolling count (e.g. "viewing"); null uses default Arc Pro copy. |
| `GroupRosterByActivity` | `bool` | `true` | `set` | `configuration` | Groups and sorts roster rows by live activity (Typing → Editing → Viewing → Idle). |
| `Heading` | `string` | `"Here now"` | `set` | `configuration` | Header title inside the expandable roster popover. |
| `IdleText` | `string` | `"Idle"` | `set` | `configuration` | Word used for idle collaborators in badges, tooltips, and accessible descriptions (default `"Idle"`). |
| `IsNewestFirst` | `bool` | `false` | `set` | `configuration` | When true, displays the most recent collaborator first and on top (TKCode.Arc parity). |
| `Label` | `string` | `"Viewing now"` | `set` | `configuration` | Accessible landmark label for the stack (default `"Viewing now"`). |
| `MaxVisible` | `int` | `4` | `set` | `configuration` | Maximum visible faces before folding the rest into the rolling +N overflow chip (clamped 1..12). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion override (Full, Reduced, Off); null inherits theme motion. |
| `SelfId` | `string?` | `null` | `set` | `configuration` | Collaborator Id marked with " (you)" in the gliding pill, roster, and accessible labels. |
| `ShowCount` | `bool` | `true` | `set` | `configuration` | Displays the rolling collaborator count pill beside the avatar stack. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Avatar diameter preset: Small (32 px), Medium (40 px), or Large (48 px). |
| `Users` | `IReadOnlyList<PresenceUser>` | `[]` | `set` | `data` | Online collaborators with activity state (Editing, Viewing, Typing, Idle), detail, optional AvatarSrc, and RingColor. |
| `OnHoverChange` | `Action<PresenceUser>?` | `null` | `set` | `callback` | Invoked when the hovered/focused avatar changes (null when hover leaves). |
| `OnReady` | `Action<PresenceStack>?` | `null` | `set` | `callback` | Optional callback invoked once mounted with this component instance. |
| `OnRosterOpenChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the expandable roster popover opens or closes. |
| `OnUserClick` | `Action<PresenceUser>?` | `null` | `set` | `callback` | Invoked when a collaborator row in the roster popover is clicked (e.g. follow cursor). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only announcement history state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentLabelLiftY` | `double` | `not extracted` | `get` | `read-only` | Read-only current label lift y state exposed by the component. |
| `CurrentLabelOpacity` | `double` | `not extracted` | `get` | `read-only` | Read-only current label opacity state exposed by the component. |
| `CurrentLabelWidth` | `double` | `not extracted` | `get` | `read-only` | Read-only current label width state exposed by the component. |
| `CurrentLabelX` | `double` | `not extracted` | `get` | `read-only` | Read-only current label x state exposed by the component. |
| `HasActiveTimers` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active timers state exposed by the component. |
| `HasTypingAnimation` | `bool` | `not extracted` | `get` | `read-only` | Read-only has typing animation state exposed by the component. |
| `HoveredIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only hovered index state exposed by the component. |
| `HoveredUser` | `PresenceUser?` | `not extracted` | `get` | `read-only` | Read-only hovered user state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsRosterOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is roster open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `LastHoveredUser` | `PresenceUser?` | `not extracted` | `get` | `read-only` | Read-only last hovered user state exposed by the component. |
| `OrderedUsers` | `IReadOnlyList<PresenceUser>` | `not extracted` | `get` | `read-only` | Read-only ordered users state exposed by the component. |
| `OverflowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only overflow count state exposed by the component. |
| `TargetLabelWidth` | `double` | `not extracted` | `get` | `read-only` | Read-only target label width state exposed by the component. |
| `TargetLabelX` | `double` | `not extracted` | `get` | `read-only` | Read-only target label x state exposed by the component. |
| `ViewerCount` | `int` | `not extracted` | `get` | `read-only` | Read-only viewer count state exposed by the component. |
| `VisibleCount` | `int` | `not extracted` | `get` | `read-only` | Read-only visible count state exposed by the component. |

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

### `PresenceActivity` (enum)

Live presence activity of a collaborator in PresenceStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Editing` | `` | `0` |  |
| `Viewing` | `` | `1` |  |
| `Typing` | `` | `2` |  |
| `Idle` | `` | `3` |  |

### `PresenceUser` (record)

Online collaborator descriptor for PresenceStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `ActivityDetail` | `string?` | `` | Text data supplied by the consuming application. |
| `Activity` | `PresenceActivity` | `` | Structured data supplied by the consuming application. |
| `AvatarSrc` | `string?` | `` | Optional avatar image URI/path; initials stand in when null or empty. |
| `RingColor` | `Color?` | `` | Optional explicit ring color; null assigns a deterministic FNV-1a series color. |

## Implementation notes

Arc Pro live presence stack rebuilt with 1:1 fidelity against official `TKCode.Arc.PresenceStack` and extreme zero-rebuild performance: Tight overlapping circular avatars (Small 32 px / Medium 40 px / Large 48 px) in deterministic 2 px identity rings that NEVER push neighbours on hover. Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides. Single gliding name + activity pill floating above the stack, spring-interpolating X position and width seamlessly across avatars while preserving the last text during smooth fade-out. Newcomer scale-in spring + 720 ms expanding join pulse ring, horizontal reorder slide, and polite `aria-live` join/leave announcements. Rolling `+N` overflow counter chip and expandable roster popover grouped/sorted by live activity with Typing/Editing/Viewing/Idle badges, retained DrawingSurface 3-dot typing waves, `(you)` marker, click-to-follow callback, outside-click and Escape dismissal. Full keyboard navigation (ArrowLeft/Right/Up/Down, Home, End, Escape), Light/Dark theme tokens, Reduced/Off motion compliance, zero per-frame DOM rebuilds, and zero idle timers at rest.

## Accessibility and interaction

- Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides.
- Newcomer scale-in spring + 720 ms expanding join pulse ring, horizontal reorder slide, and polite `aria-live` join/leave announcements.
- Full keyboard navigation (ArrowLeft/Right/Up/Down, Home, End, Escape), Light/Dark theme tokens, Reduced/Off motion compliance, zero per-frame DOM rebuilds, and zero idle timers at rest.

## Motion

- Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides.
- Single gliding name + activity pill floating above the stack, spring-interpolating X position and width seamlessly across avatars while preserving the last text during smooth fade-out.
- Newcomer scale-in spring + 720 ms expanding join pulse ring, horizontal reorder slide, and polite `aria-live` join/leave announcements.
- Full keyboard navigation (ArrowLeft/Right/Up/Down, Home, End, Escape), Light/Dark theme tokens, Reduced/Off motion compliance, zero per-frame DOM rebuilds, and zero idle timers at rest.

## Responsive and platform behavior

- Live collaborative avatar stack with activity rings, hover fan-out readout and expandable +N roster popover.
- Arc Pro live presence stack rebuilt with 1:1 fidelity against official `TKCode.Arc.PresenceStack` and extreme zero-rebuild performance: Tight overlapping circular avatars (Small 32 px / Medium 40 px / Large 48 px) in deterministic 2 px identity rings that NEVER push neighbours on hover.
- Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained SetStyleOverrides.

## Performance

- Arc Pro live presence stack rebuilt with 1:1 fidelity against official `TKCode.Arc.PresenceStack` and extreme zero-rebuild performance: Tight overlapping circular avatars (Small 32 px / Medium 40 px / Large 48 px) in deterministic 2 px identity rings that NEVER push neighbours on hover.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Hover or arrow-key across faces to glide the single floating name + activity pill without shifting any neighbour. Simulate joins (scale-in + 720 ms pulse ring + polite announcement), toggle Typing/Editing/Viewing/Idle states, or open the grouped roster popover to click-to-follow.

````csharp
using AwA.Arc.Pro;

new PresenceStack
{
    MaxVisible = 4,
    SelfId = "u1",
    Heading = "Here now",
    Users = collaborators,
    OnUserClick = user => FollowCollaborator(user.Id),
};
````

`.awaui` form:

````xml
@using AwA.Arc.Pro

<PresenceStack MaxVisible="4"
               SelfId="u1"
               Heading="Here now"
               Users="@_collaborators" />
````

### Sizes, ring identities & count formats

Small (32 px), Medium (40 px), and Large (48 px) circular avatars in deterministic FNV-1a series rings (or custom cursor colors) that dim to 0.45 opacity when idle. Use CountLabel for TKCode.Arc-style rolling "N viewing" counters.

````csharp
new PresenceStack
{
    Size = ControlSize.Small,
    MaxVisible = 4,
    CountLabel = "viewing",
    Users = viewers,
};
````

### Reduced & Off motion

Under Reduced motion, hover lift, join pulse rings, spatial pill glide, and typing dot waves settle quietly into brief opacity crossfades. Under Off motion every state change snaps immediately with zero animation timers.

````csharp
new PresenceStack
{
    MotionLevel = ArcMotionLevel.Reduced,
    MaxVisible = 4,
    Users = collaborators,
};
````

## Related

- [Avatar](https://awaui.com/arc/components/avatar.md): Circular identity badge with deterministic OKLCH tint, initials fallback and presence dot.
- [Avatar group](https://awaui.com/arc/components/avatar-group.md): Overlapping bordered avatar stack with automatic +N overflow indicator.
- [Badge](https://awaui.com/arc/components/badge.md): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Status dot](https://awaui.com/arc/components/status-dot.md): Small status mark for online, busy, away, degraded or offline with distinct shapes, synchronized live halo pulse and width-springing label morph.
- [Kbd](https://awaui.com/arc/components/kbd.md): Keyboard keys and shortcuts drawn as crisp key caps, ⌘ or Ctrl by platform, that press down in sync when the shortcut is used.

## Source and validation

- `src/AwA.Arc.Pro/Avatars/PresenceStack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
