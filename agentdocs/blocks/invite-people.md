# Invite people

> Invite people by name or email into a workspace, with a role for each, a seat meter against the plan, and avatars that fly from the suggestions into chips and on into a pending list.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `People`
- Class: `AwA.Arc.Blocks.InvitePeople`
- Install package: `AwAUI.Arc.Blocks.App`
- Gallery: https://awaui.com/arc/blocks/invite-people
- Canonical markdown: https://awaui.com/arc/blocks/invite-people.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need invite people by name or email into a workspace, with a role for each, a seat meter against the plan, and avatars that fly from the suggestions into chips and on into a pending list.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new InvitePeople();
var byName = BlockRegistry.Create("InvitePeople");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ActiveSeats` | `int` | `9` | `set` | `configuration` | Controls the active seats setting. |
| `SeatLimit` | `int` | `15` | `set` | `configuration` | Controls the seat limit setting. |
| `Suggestions` | `IReadOnlyList<BlockPerson>` | `3 items` | `set` | `data` | Collection or structured suggestions data consumed by the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `BlockPerson` (record)

Shared person model used across People, Projects, Support, and Screen blocks.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string` | `` | Text data supplied by the consuming application. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Team` | `string?` | `` | Text data supplied by the consuming application. |
| `Initials` | `string?` | `` | Text data supplied by the consuming application. |
| `Status` | `PresenceStatus` | `` | Structured data supplied by the consuming application. |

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

Workspace invite composer: add by email or suggestion chips, per-invite role selector, seat UsageMeter, and pending invites with revoke.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Invite people

Invite people by name or email into a workspace, with a role for each, a seat meter against the plan, and avatars that fly from the suggestions into chips and on into a pending list.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new InvitePeople();
var byName = BlockRegistry.Create("InvitePeople");
````

## Related

- [Team members](https://awaui.com/arc/blocks/team-members.md): The members page of a workspace: invite by typing or pasting addresses that fly into pending invites as the seat count rolls, change roles, search, and remove people with an inline confirm.
- [Roles and permissions](https://awaui.com/arc/blocks/roles-permissions.md): A matrix of roles and permissions with group checkboxes that ripple, locked owner access, role copies and a review bar that saves every change at once.
- [Profile page](https://awaui.com/arc/blocks/profile-page.md): A person's profile as one page: a cover and avatar, an about column with stats, Activity and Projects tabs, and an edit sheet whose saved fields glow once.

## Source and validation

- `src/AwA.Arc.Blocks.App/Blocks/People/InvitePeople.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
