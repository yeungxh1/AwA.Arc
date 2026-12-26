# Share access

> Collaborative sharing panel with email invites, per-member role cycling, link scope control and Copy link.

## Identity

- Kind: `component`
- Section / category: `Components` / `Overlays`
- Class: `AwA.Arc.Pro.ShareAccess`
- Install package: `AwAUI.Arc.Pro`
- Gallery: https://awaui.com/arc/core/share-access
- Canonical markdown: https://awaui.com/arc/components/share-access.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/share-access (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need collaborative sharing panel with email invites, per-member role cycling, link scope control and Copy link.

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

new ShareAccess
{
    Title = "Share “Q3 launch plan”",
    OrganizationName = "Fieldwork",
    SelfId = "m1",
    ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
    DefaultScope = ShareLinkScope.Restricted,
    DefaultMembers = members,
    Directory = workspaceDirectory,
    OnInvite = m => Notify($"Invited {m.Email}"),
    OnRoleChange = (m, role) => SaveRole(m.Id, role),
    OnRemoveMember = m => RevokeAccess(m.Id),
    OnScopeChange = (scope, role) => SaveLinkPolicy(scope, role),
    OnDone = () => CloseDialog(),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Pro

<ShareAccess Title="Share “Q3 launch plan”"
             OrganizationName="Fieldwork"
             SelfId="m1"
             ShareUrl="https://uiarc.dev/files/q3-launch-plan"
             DefaultMembers="@_members"
             Directory="@_directory" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CurrentUserEmail` | `string?` | `null` | `set` | `configuration` | Optional email of the current user (case-insensitive fallback for the `(you)` badge). |
| `DefaultInviteRole` | `ShareRole` | `ShareRole.Editor` | `set` | `configuration` | Initial role selected for new invitations (defaults to Editor). |
| `DefaultLinkRole` | `ShareRole` | `ShareRole.Viewer` | `set` | `configuration` | Initial link permission role when scope is not Restricted (defaults to Viewer). |
| `DefaultScope` | `ShareLinkScope` | `ShareLinkScope.Restricted` | `set` | `configuration` | Initial general access link scope. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional subtitle displayed beneath the panel heading. |
| `DocumentName` | `string?` | `null` | `set` | `configuration` | Optional document name formatted via Title (TKCode.Arc parity). |
| `Labels` | `ShareAccessLabels` | `English defaults` | `set` | `configuration` | Localizes every label, validation message, and ARIA live announcement. |
| `MotionLevel` | `ArcMotionLevel?` | `null (theme)` | `set` | `configuration` | Optional per-instance Full / Reduced / Off motion policy override. |
| `OrganizationName` | `string` | `""` | `set` | `configuration` | Organization/workspace name shown in the Workspace general access scope. |
| `SelfId` | `string?` | `null` | `set` | `configuration` | Member Id of the current user; their row displays the `(you)` badge. |
| `ShareUrl` | `string` | `"https://uiarc.dev/files/q3-launch-plan"` | `set` | `configuration` | Document URL copied by the Copy link button; null or empty disables Copy link. |
| `Title` | `string` | `"Share “Q3 launch plan”"` | `set` | `configuration` | Explicit panel heading. When left at default and DocumentName is set, Labels formats the title. |
| `UndoTimeoutMs` | `int` | `6000` | `set` | `configuration` | Auto-dismiss timeout for the inline Undo removal banner in ms (0 disables auto-dismiss). |
| `DefaultMembers` | `IReadOnlyList<ShareMember>?` | `null` | `set` | `data` | Initial collaborators shown in the People with access list. |
| `Directory` | `IReadOnlyList<ShareContact>?` | `null` | `set` | `data` | Workspace directory contacts suggested in the ranked autocomplete popover while typing. |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | `set` | `callback` | Optional clipboard copy override (primarily for headless tests and custom platforms). |
| `InviteHandler` | `Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async invitation hook; spins the Invite button and keeps chips intact on error. |
| `OnCopyLink` | `Action<string>?` | `null` | `set` | `callback` | Raised after the share link is copied. |
| `OnDone` | `Action?` | `null` | `set` | `callback` | Raised when the Done button is clicked. |
| `OnInvite` | `Action<ShareMember>?` | `null` | `set` | `callback` | Raised for each newly invited collaborator. |
| `OnPeopleInvited` | `Action<IReadOnlyList<ShareMember>, ShareRole>?` | `null` | `set` | `callback` | Raised once per invite batch with all added members and their assigned role. |
| `OnReady` | `Action<ShareAccess>?` | `null` | `set` | `callback` | Optional callback invoked once mounted with this component instance. |
| `OnRemoveMember` | `Action<ShareMember>?` | `null` | `set` | `callback` | Raised after a collaborator's access is removed. |
| `OnRoleChange` | `Action<ShareMember, ShareRole>?` | `null` | `set` | `callback` | Raised after a collaborator's role is updated. |
| `OnScopeChange` | `Action<ShareLinkScope, ShareRole>?` | `null` | `set` | `callback` | Raised after general access link scope or link role changes. |
| `OnUndoRemove` | `Action<ShareMember, int>?` | `null` | `set` | `callback` | Raised after a removed collaborator is restored via the inline Undo bar. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root panel. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `Chips` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only chips state exposed by the component. |
| `CurrentInviteRole` | `ShareRole` | `not extracted` | `get` | `read-only` | Read-only current invite role state exposed by the component. |
| `CurrentLinkRole` | `ShareRole` | `not extracted` | `get` | `read-only` | Read-only current link role state exposed by the component. |
| `CurrentScope` | `ShareLinkScope` | `not extracted` | `get` | `read-only` | Read-only current scope state exposed by the component. |
| `CurrentScopeMorphProgress` | `double` | `not extracted` | `get` | `read-only` | Read-only current scope morph progress state exposed by the component. |
| `CurrentShakeX` | `double` | `not extracted` | `get` | `read-only` | Read-only current shake x state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `IsInviting` | `bool` | `not extracted` | `get` | `read-only` | Read-only is inviting state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `IsScopeMorphActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is scope morph active state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `Members` | `IReadOnlyList<ShareMember>` | `not extracted` | `get` | `read-only` | Read-only members state exposed by the component. |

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

### `ShareAccessLabels` (class)

Customizable labels and screen-reader announcements for ShareAccess, matching official `TKCode.Arc.ShareAccessLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `` | The dialog's heading when DocumentName is used: e.g. "Share “Trail notes”". |
| `InviteField` | `string` | `` | Accessible name of the email address input. |
| `InvitePlaceholder` | `string` | `` | Placeholder of the email address input when empty. |
| `InviteAnotherPlaceholder` | `string` | `` | Placeholder of the email address input when at least one chip is present. |
| `InviteRole` | `string` | `` | Accessible name of the role picker beside the address field. |
| `Invite` | `string` | `` | The invite submit button text. |
| `People` | `string` | `` | The heading over the list of people. |
| `General` | `string` | `` | The heading over the link settings. |
| `Role` | `Func<ShareRole, string>` | `` | Display name of a role in pickers, menus, and announcements. |
| `RoleDescription` | `Func<ShareRole, string>` | `` | Short description of a role displayed inside role popovers. |
| `Owner` | `string` | `` | Plain label shown for the document owner. |
| `Scope` | `Func<ShareLinkScope, string, string>` | `` | The name of a link scope; the organization name is passed in. |
| `ScopeDescription` | `Func<ShareLinkScope, string, string>` | `` | The description under the link scope; the organization name is passed in. |
| `ScopePicker` | `string` | `` | Accessible name of the link scope picker. |
| `LinkRolePicker` | `string` | `` | Accessible name of the link role picker. |
| `Remove` | `string` | `` | The menu entry that removes a member's access. |
| `RoleButton` | `Func<string, string, string>` | `` | Accessible name of a person's role button. |
| `You` | `string` | `` | Badge shown beside the current user's name. |
| `Pending` | `string` | `` | Pill shown for a pending invitation. |
| `CopyLink` | `string` | `` | Copy link button idle label. |
| `Copied` | `string` | `` | Copy link button confirmation label. |
| `Done` | `string` | `` | Done button label. |
| `Undo` | `string` | `` | Undo button label inside the removal banner. |
| `RemovedBanner` | `Func<string, string>` | `` | Removal banner text: removed member's display name. |
| `ChangesSaved` | `string` | `` | Default footer status message when OnDone is null. |
| `NotAnEmail` | `Func<string, string>` | `` | Inline validation message when text is not a valid email address. |
| `AlreadyShared` | `Func<string, string>` | `` | Inline validation message when an address already has access. |
| `DuplicateChip` | `Func<string, string>` | `` | Inline validation message when an address is already queued as a chip. |
| `InvitedAnnouncement` | `Func<int, string, string>` | `` | Screen-reader announcement after inviting people. |
| `RoleAnnouncement` | `Func<string, string, string>` | `` | Screen-reader announcement after changing a role. |
| `RemovedAnnouncement` | `Func<string, string>` | `` | Screen-reader announcement after removing a person. |
| `RestoredAnnouncement` | `Func<string, string>` | `` | Screen-reader announcement after restoring a removed person via Undo. |
| `LinkCopiedAnnouncement` | `string` | `` | Screen-reader announcement after copying the link. |
| `InviteFailed` | `Func<string, string>` | `` | Inline error and announcement when an async invite handler fails. |

### `ShareContact` (record)

Directory contact suggested while typing in ShareAccess.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |

### `ShareLinkScope` (enum)

General link visibility scope in ShareAccess.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Restricted` | `` | `0` |  |
| `Workspace` | `` | `1` |  |
| `AnyoneWithLink` | `` | `2` |  |

### `ShareMember` (record)

Collaborator entry rendered inside ShareAccess.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Email` | `string` | `` | Text data supplied by the consuming application. |
| `Role` | `ShareRole` | `` | Display name of a role in pickers, menus, and announcements. |
| `IsOwner` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Pending` | `bool` | `` | Pill shown for a pending invitation. |

### `ShareRole` (enum)

Access role assigned to a collaborator in ShareAccess.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Viewer` | `` | `0` |  |
| `Commenter` | `` | `1` |  |
| `Editor` | `` | `2` |  |
| `Admin` | `` | `3` |  |

## Implementation notes

Arc Pro share access dialog/panel rebuilt with 1:1 fidelity against official `TKCode.Arc.ShareAccess` and zero-rebuild micro-animations: Validated multi-email chip input (comma/Enter/Space/Tab commit, multi-email paste, Backspace removal, inline error with stiff-spring shake, duplicate detection). Ranked prefix/substring directory autocomplete popover with ArrowUp/ArrowDown/Enter/Tab/Escape keyboard navigation. Zero-rebuild directional rolling collaborator count, deterministic OKLCH avatars, Owner &amp; (you) badges, pending invite pill, and fading newly-invited row accent highlight. Per-member floating role popover (Viewer / Commenter / Editor / Admin + destructive Remove access) with morphing labels and check marks. Inline Remove-with-Undo banner restoring removed collaborators at their exact original index. General access section with retained DrawingSurface Lock ↔ Users ↔ Globe icon morph, scope selector popover, conditional link-role dropdown, and fixed-width Copy link button with zero layout shift. Light/Dark theme tokens, responsive narrow layout (&lt; 460 px), and Full / Reduced / Off motion compliance.

Place ShareAccess inside a Dialog, Popover, or settings card to manage per-person permissions alongside link-sharing policy. Provide Directory contacts for instant prefix/substring autocomplete, wire InviteHandler for server-validated invites with automatic error recovery, and rely on built-in Undo restoration to protect against accidental removals.

## Accessibility and interaction

- Ranked prefix/substring directory autocomplete popover with ArrowUp/ArrowDown/Enter/Tab/Escape keyboard navigation.

## Motion

- Arc Pro share access dialog/panel rebuilt with 1:1 fidelity against official `TKCode.Arc.ShareAccess` and zero-rebuild micro-animations: Validated multi-email chip input (comma/Enter/Space/Tab commit, multi-email paste, Backspace removal, inline error with stiff-spring shake, duplicate detection).
- Per-member floating role popover (Viewer / Commenter / Editor / Admin + destructive Remove access) with morphing labels and check marks.
- General access section with retained DrawingSurface Lock ↔ Users ↔ Globe icon morph, scope selector popover, conditional link-role dropdown, and fixed-width Copy link button with zero layout shift.
- Light/Dark theme tokens, responsive narrow layout (&lt; 460 px), and Full / Reduced / Off motion compliance.

## Responsive and platform behavior

- General access section with retained DrawingSurface Lock ↔ Users ↔ Globe icon morph, scope selector popover, conditional link-role dropdown, and fixed-width Copy link button with zero layout shift.
- Light/Dark theme tokens, responsive narrow layout (&lt; 460 px), and Full / Reduced / Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Type an email or name to pick from the ranked directory popover (ArrowUp/ArrowDown/Enter/Escape) or commit multiple chips with Comma, Enter, Space, or Tab. Change per-member roles or remove access with inline Undo, switch General access with the Lock ↔ Users ↔ Globe morph, and copy the link with zero layout shift.

````csharp
using AwA.Arc.Pro;

new ShareAccess
{
    Title = "Share “Q3 launch plan”",
    OrganizationName = "Fieldwork",
    SelfId = "m1",
    ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
    DefaultScope = ShareLinkScope.Restricted,
    DefaultMembers = members,
    Directory = workspaceDirectory,
    OnInvite = m => Notify($"Invited {m.Email}"),
    OnRoleChange = (m, role) => SaveRole(m.Id, role),
    OnRemoveMember = m => RevokeAccess(m.Id),
    OnScopeChange = (scope, role) => SaveLinkPolicy(scope, role),
    OnDone = () => CloseDialog(),
};
````

`.awaui` form:

````xml
@using AwA.Arc.Pro

<ShareAccess Title="Share “Q3 launch plan”"
             OrganizationName="Fieldwork"
             SelfId="m1"
             ShareUrl="https://uiarc.dev/files/q3-launch-plan"
             DefaultMembers="@_members"
             Directory="@_directory" />
````

### Narrow dialog & localization

Below 460 px the panel automatically switches to 16 px padding and stacks the invite role picker and Invite button beneath the address field. Supply ShareAccessLabels to translate every visible word and screen-reader announcement.

````csharp
new ShareAccess
{
    DocumentName = "Notes de terrain",
    OrganizationName = "Atelier Nord",
    ShareUrl = "https://atelier.example/docs/terrain",
    DefaultScope = ShareLinkScope.Workspace,
    Labels = new ShareAccessLabels
    {
        Title = name => $"Partager « {name} »",
        InvitePlaceholder = "Ajouter par e-mail...",
        Invite = "Inviter",
        People = "Personnes ayant accès",
        General = "Accès général",
        CopyLink = "Copier le lien",
        Copied = "Lien copié",
        Done = "Terminé",
    },
};
````

### Reduced & Off motion

Under Reduced motion, the rolling count, row highlight, scope icon morph, and copy check degrade to brief crossfades with zero shake or spatial slide. Under Off motion every state change snaps immediately with zero animation timers.

````csharp
new ShareAccess
{
    Title = "Share “Design tokens”",
    MotionLevel = ArcMotionLevel.Reduced,
    DefaultMembers = members,
};
````

## Related

- [Dialog](https://awaui.com/arc/components/dialog.md): Centered modal surface with scrim backdrop, Arc surface radius and spring entrance.
- [Drawer](https://awaui.com/arc/components/drawer.md): Edge-docked sliding modal panel supporting Left, Right, Top and Bottom sides.
- [Bottom sheet](https://awaui.com/arc/components/bottom-sheet.md): Bottom-docked modal sheet with a drag handle pill and backdrop dismissal.
- [Popover](https://awaui.com/arc/components/popover.md): Anchored floating panel with collision flipping and directional popup animation.
- [Hover card](https://awaui.com/arc/components/hover-card.md): Rich preview card triggered on hover/focus with configurable open and close delays.

## Source and validation

- `src/AwA.Arc.Pro/Overlays/ShareAccess.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
