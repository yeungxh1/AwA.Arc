# Team switcher

> Workspace/organization switcher pill with plan badges.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.TeamSwitcher`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/team-switcher
- Canonical markdown: https://awaui.com/arc/components/team-switcher.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need workspace/organization switcher pill with plan badges.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
TeamSwitcher.CreateWorkspaces();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowCreate` | `bool` | `true` | `set` | `configuration` | Shows the Create workspace action row in the menu (default true). |
| `AllowJoin` | `bool` | `true` | `set` | `configuration` | Shows the Join with invite action row in the menu (default true). |
| `DefaultOpen` | `bool` | `false` | `set` | `configuration` | Whether the menu starts open. |
| `IsOpen` | `bool` | `false` | `set` | `configuration` | Whether the menu is currently open. |
| `Labels` | `TeamSwitcherLabels` | `Default` | `set` | `configuration` | Complete localization table for headings, shortcuts, validation errors, and polite announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `SelectedId` | `string?` | `null` | `set` | `configuration` | Controlled or initial active workspace id (backward-compatible alias for Value). |
| `SimulatedDelay` | `TimeSpan` | `0 ms` | `set` | `configuration` | Duration of simulated switch, create, and join when no async handler is provided. |
| `Simulation` | `TeamSwitcherSimulation?` | `Default 6-workspace` | `set` | `configuration` | Demo workspaces, invite codes, and created plan/role when Workspaces is null. Set explicitly to null for empty state. |
| `Value` | `string?` | `null` | `set` | `configuration` | The id of the active workspace (1:1 TKCode.Arc alias for SelectedId). |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>?` | `Simulation list` | `set` | `data` | Workspaces shown in order; first 9 receive Cmd/Ctrl+1..9 shortcuts. |
| `CreateHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace>>?` | `null` | `set` | `callback` | Custom async handler to create a workspace from its name. Return the created workspace to add and switch to it (or null to only close the menu); throw to display the error under the field. |
| `JoinHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace>>?` | `null` | `set` | `callback` | Custom async handler to join a workspace from an invite link or code. Return the joined workspace to add and switch to it; throw to display the error under the field. |
| `OnOpenChanged` | `Action<TeamSwitcherOpenChangedEventArgs>?` | `null` | `set` | `callback` | Invoked when the menu opens or closes. |
| `OnReady` | `Action<TeamSwitcher>?` | `null` | `set` | `callback` | Invoked once mounted with this component instance (useful for imperative control &amp; tests). |
| `OnSwitch` | `Action<TeamSwitcherWorkspace>?` | `null` | `set` | `callback` | Backward-compatible callback invoked when a workspace switch completes. |
| `OnSwitchFailed` | `Action<TeamSwitcherSwitchFailedEventArgs>?` | `null` | `set` | `callback` | Invoked when SwitchHandler throws and the switcher reverts. |
| `OnValueChanged` | `Action<TeamSwitcherValueChangedEventArgs>?` | `null` | `set` | `callback` | Invoked when a workspace switch completes with new and previous workspaces. |
| `OnWorkspaceAdded` | `Action<TeamSwitcherWorkspaceAddedEventArgs>?` | `null` | `set` | `callback` | Invoked when a workspace is created or joined from the menu. |
| `OnWorkspaceCreated` | `Action<TeamSwitcherWorkspace>?` | `null` | `set` | `callback` | Backward-compatible callback invoked when a new workspace is created. |
| `SwitchHandler` | `Func<TeamSwitcherWorkspace, CancellationToken, Task>?` | `null (simulated)` | `set` | `callback` | Custom async workspace loader; throwing reverts to previous workspace and shows Danger alert for 4 seconds. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the outer root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `TeamSwitcherTile`

Full type: `AwA.Arc.Special.Ai.TeamSwitcherTile`

A workspace's avatar tile on its own (1:1 with `TKCode.Arc.TeamSwitcherTile`): draws the brand mark (Logo) on its brand color (TileBackground), or the first letter of the name in a square tinted from the theme's accent and series colors (deterministic by name). Rendered on a retained DrawingSurface with zero DOM churn.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `TileSize` | `float` | `28` | `set` | `configuration` | The tile's width and height in pixels; corner radius, letter, and mark scale proportionally. |
| `Workspace` | `TeamSwitcherWorkspace?` | `null` | `set` | `configuration` | The workspace to draw. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the outer element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

#### `TeamSwitcherWorkspace` (record)

Workspace entry (organization, team, project or store) shown in TeamSwitcher and TeamSwitcherTile. Backward-compatible positional record with optional brand mark and colors.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Plan` | `string?` | `` | The plan and member count. |
| `Members` | `int?` | `` | Structured data supplied by the consuming application. |
| `Role` | `string?` | `` | Text data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `` | Optional 24 × 24 brand mark drawn in the tile instead of the first letter, scaled with the tile. Null draws the uppercase monogram letter. |
| `TileBackground` | `Color?` | `` | Optional solid brand color for the tile background. Null tints the tile from the theme's accent and series colors deterministically from Name. |
| `TileForeground` | `Color?` | `` | Optional color for the letter or mark on TileBackground. Null selects light or dark ink via WCAG relative luminance contrast (or the tint color on a tinted tile). |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `TeamSwitcherAddKind` (enum)

How a workspace joined the list of a TeamSwitcher.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Created` | `` | `0` | Made with Create workspace. |
| `Joined` | `` | `1` | Joined with an invite link or code. |

### `TeamSwitcherLabels` (class)

Every word TeamSwitcher shows or says, in English by default (1:1 with `TKCode.Arc.TeamSwitcherLabels`). Replace the whole object to localize or reword; texts with values in them are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Trigger` | `Func<string, string, string>` | `` | The trigger's accessible name, from the workspace and its plan: "Northwind, Enterprise plan". |
| `PlanLine` | `Func<string, int?, string>` | `` | The line under a name: the plan and the member count, "Enterprise · 214 members". |
| `NoWorkspace` | `string` | `` | The trigger's name line, and the menu's list, when there is no workspace. |
| `Switching` | `string` | `` | The shimmering line on the trigger while a workspace loads. |
| `Search` | `string` | `` | The search field's placeholder and accessible name. |
| `Workspaces` | `string` | `` | The heading over the list. |
| `ListName` | `string` | `` | The list's accessible name for screen readers. |
| `NoMatches` | `Func<string, string>` | `` | What the list says when nothing matches the search. |
| `NoMatchesHint` | `string` | `` | The hint under NoMatches: Enter opens Create workspace with the name filled in. |
| `Shortcut` | `Func<int, bool, string>` | `` | The keyboard shortcut of the nth workspace (1 to 9). The flag is true on macOS/iOS (Command), false elsewhere (Ctrl). |
| `ShortcutName` | `Func<int, bool, string>` | `` | The shortcut as screen readers read it: "Command 1", "Control 1". |
| `Current` | `string` | `` | Added to the accessible name of the active workspace's row. |
| `CreateWorkspace` | `string` | `` | The action row and the title of the create view. |
| `JoinWorkspace` | `string` | `` | The action row and the title of the join view. |
| `Back` | `string` | `` | The back button of the create and join views. |
| `NameLabel` | `string` | `` | The create view's field label. |
| `NamePlaceholder` | `string` | `` | The create view's field placeholder. |
| `NameDescription` | `string` | `` | The create view's note under the field. |
| `Create` | `string` | `` | The create view's submit button. |
| `InviteLabel` | `string` | `` | The join view's field label. |
| `InvitePlaceholder` | `string` | `` | The join view's field placeholder. |
| `InviteDescription` | `string` | `` | The join view's note under the field (a simulation shows its invite codes here instead). |
| `SampleInvites` | `Func<string, string>` | `` | The join view's note while a simulation with invites runs: the codes it accepts. |
| `Join` | `string` | `` | The join view's submit button. |
| `Cancel` | `string` | `` | The cancel button of the create and join views. |
| `NameRequired` | `string` | `` | The error when the name is empty. |
| `InviteRequired` | `string` | `` | The error when the invite is empty. |
| `NameTaken` | `Func<string, string>` | `` | The simulated create's error for a name already in the list. |
| `InviteInvalid` | `string` | `` | The simulated join's error for an invite it does not know. |
| `AlreadyMember` | `Func<string, string>` | `` | The simulated join's error for an invite to a workspace you are already in. |
| `GenericError` | `string` | `` | The fallback error when a delegate throws an exception without a message. |
| `SwitchingTo` | `Func<string, string>` | `` | Announced when a switch starts. |
| `SwitchedTo` | `Func<string, string>` | `` | Announced when a switch has finished. |
| `SwitchFailed` | `Func<string, string, string>` | `` | Announced when a switch failed (with the error's message). |
| `Created` | `Func<string, string>` | `` | Announced when a workspace was created. |
| `Joined` | `Func<string, string>` | `` | Announced when a workspace was joined. |
| `Simulated` | `string` | `` | Added to an announcement when a simulated switch, create or join did the work. |

### `TeamSwitcherOpenChangedEventArgs` (class)

Arguments for OnOpenChanged.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsOpen` | `bool` | `` | True when the menu opened, false when it closed. |

### `TeamSwitcherSimulation` (class)

Simulated workspaces for a TeamSwitcher that has no Workspaces, for demos and prototypes: the list it shows, the invites its simulated join accepts, and what its simulated create makes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>` | `` | The workspaces the switcher shows, in order (the first nine get Cmd/Ctrl+1 to 9). |
| `Invites` | `IReadOnlyList<TeamSwitcherSimulationInvite>` | `` | The invites the simulated join accepts. |
| `CreatedPlan` | `string?` | `` | The plan of a workspace the simulated create makes, such as "Free"; null shows none. |
| `CreatedRole` | `string?` | `` | Your role in a workspace the simulated create makes, such as "Owner"; null shows none. |

### `TeamSwitcherSimulationInvite` (class)

An invite the simulated join of a TeamSwitcherSimulation accepts, and the workspace it joins.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `` | The code, such as "ADATUM-4821"; matches ignoring case, on its own or as the last path segment of a link. |
| `Workspace` | `TeamSwitcherWorkspace?` | `` | The workspace the code joins. |

### `TeamSwitcherSwitchFailedEventArgs` (class)

Arguments for OnSwitchFailed: the workspace that could not load and why.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `` | The workspace that is now active. |
| `Error` | `Exception` | `` | What the switch delegate threw; its message is shown on the trigger. |

### `TeamSwitcherValueChangedEventArgs` (class)

Arguments for OnValueChanged: the workspace that is now active.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Workspace` | `TeamSwitcherWorkspace` | `` | The workspace that is now active. |
| `Previous` | `TeamSwitcherWorkspace?` | `` | The workspace that was active before, if any. |

### `TeamSwitcherWorkspace` (record)

Workspace entry (organization, team, project or store) shown in TeamSwitcher and TeamSwitcherTile. Backward-compatible positional record with optional brand mark and colors.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Plan` | `string?` | `` | The plan and member count. |
| `Members` | `int?` | `` | Structured data supplied by the consuming application. |
| `Role` | `string?` | `` | Text data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `` | Optional 24 × 24 brand mark drawn in the tile instead of the first letter, scaled with the tile. Null draws the uppercase monogram letter. |
| `TileBackground` | `Color?` | `` | Optional solid brand color for the tile background. Null tints the tile from the theme's accent and series colors deterministically from Name. |
| `TileForeground` | `Color?` | `` | Optional color for the letter or mark on TileBackground. Null selects light or dark ink via WCAG relative luminance contrast (or the tint color on a tinted tile). |

### `TeamSwitcherWorkspaceAddedEventArgs` (class)

Arguments for OnWorkspaceAdded: a workspace created or joined from the menu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `` | The workspace that is now active. |
| `Kind` | `TeamSwitcherAddKind` | `` | Whether it was created or joined. |
| `IsSimulated` | `bool` | `` | True when the switcher's built-in simulation created or joined it (no delegate was set). |

## Implementation notes

Multi-tenant SaaS workspace &amp; team switcher (1:1 fidelity rebuild of official `TKCode.Arc.TeamSwitcher`) engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: Trigger with retained DrawingSurface face (32 px brand/monogram tile, workspace name, plan &amp; member count) with independent label-swap crossfades (`100 ms` out / `160 ms` in + `2 px` rise), shimmering `Switching…` state, Danger `CircleAlert` error recovery, and spring-rotated `ChevronsUpDown` / rotating `LoaderCircle` spinner. Dropdown popover with `180 ms` enter / `120 ms` exit scale+fade presence, zero-DOM-rebuild search filter (name, plan, role), single bounce-free spring gliding highlight (`0.24 s`), stroke-drawn active check, `⌘1..9` / `Ctrl 1..9` shortcut keycaps &amp; keyboard handler, and full `ArrowUp`/`ArrowDown`/`PageUp`/`PageDown`/`Home`/`End`/`Enter`/`Escape`/`Tab` navigation. Inline Create workspace and Join with invite forms crossfading in place (`±6 px` directional slide, fixed panel height) with custom async delegates or deterministic UIClock simulation. Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, NativeAOT safe, and 100% backward compatible.

## Accessibility and interaction

- Dropdown popover with `180 ms` enter / `120 ms` exit scale+fade presence, zero-DOM-rebuild search filter (name, plan, role), single bounce-free spring gliding highlight (`0.24 s`), stroke-drawn active check, `⌘1..9` / `Ctrl 1..9` shortcut keycaps &amp; keyboard handler, and full `ArrowUp`/`ArrowDown`/`PageUp`/`PageDown`/`Home`/`End`/`Enter`/`Escape`/`Tab` navigation.

## Motion

- Multi-tenant SaaS workspace &amp; team switcher (1:1 fidelity rebuild of official `TKCode.Arc.TeamSwitcher`) engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: Trigger with retained DrawingSurface face (32 px brand/monogram tile, workspace name, plan &amp; member count) with independent label-swap crossfades (`100 ms` out / `160 ms` in + `2 px` rise), shimmering `Switching…` state, Danger `CircleAlert` error recovery, and spring-rotated `ChevronsUpDown` / rotating `LoaderCircle` spinner.
- Dropdown popover with `180 ms` enter / `120 ms` exit scale+fade presence, zero-DOM-rebuild search filter (name, plan, role), single bounce-free spring gliding highlight (`0.24 s`), stroke-drawn active check, `⌘1..9` / `Ctrl 1..9` shortcut keycaps &amp; keyboard handler, and full `ArrowUp`/`ArrowDown`/`PageUp`/`PageDown`/`Home`/`End`/`Enter`/`Escape`/`Tab` navigation.
- Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, NativeAOT safe, and 100% backward compatible.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Multi-tenant SaaS workspace &amp; team switcher (1:1 fidelity rebuild of official `TKCode.Arc.TeamSwitcher`) engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: Trigger with retained DrawingSurface face (32 px brand/monogram tile, workspace name, plan &amp; member count) with independent label-swap crossfades (`100 ms` out / `160 ms` in + `2 px` rise), shimmering `Switching…` state, Danger `CircleAlert` error recovery, and spring-rotated `ChevronsUpDown` / rotating `LoaderCircle` spinner.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Search by workspace, plan or role. Switch with the keyboard, create a workspace, or use a sample invite to join one.

````csharp
TeamSwitcher.CreateWorkspaces();
````

### Async Switch & Error Recovery

Demonstrates custom SwitchHandler latency and error recovery: toggle failure mode to watch the trigger crossfade to the target workspace, fail with a Danger CircleAlert message, and revert cleanly.

````csharp
Node BuildExample()
{
    int attempts = 0;
    return new TeamSwitcher
    {
        Workspaces = [
        new("brand-arc", "Arc Cloud", "Enterprise", 340, "Owner")
        {
            Logo = ArcIcons.Zap,
            TileBackground = Color.FromRgb(0x18, 0x18, 0x1B),
        },
        new("brand-amber", "Solaris Labs", "Pro", 28, "Admin")
        {
            Logo = ArcIcons.Sparkles,
            TileBackground = Color.FromRgb(0xFB, 0xBF, 0x24),
        },
        new("brand-ocean", "Oceanic Data", "Business", 94, "Member")
        {
            Logo = ArcIcons.Database,
            TileBackground = Color.FromRgb(0x02, 0x84, 0xC7),
        },
        new("brand-mint", "Veridian AI", "Team", 14, "Owner"),
    ],
        SwitchHandler = async (ws, ct) =>
        {
            await Task.Delay(500, ct);
            if (++attempts == 1) throw new InvalidOperationException("SSO session expired.");
        },
    };
}
````

### TeamSwitcherTile Brand Marks & Monograms

Standalone workspace tiles drawn on retained DrawingSurfaces: solid brand colors pick WCAG-contrasting ink automatically, while untinted workspaces hash deterministically onto Accent and Series 1–4.

````csharp
new Div
{
    Class = "flex flex-wrap items-center justify-center gap-4",
    Children =
    [
        new TeamSwitcherTile { Workspace = new("arc", "Arc Cloud", "Enterprise", 340, "Owner") { Logo = ArcIcons.Zap }, TileSize = 32f },
        new TeamSwitcherTile { Workspace = new("ocean", "Oceanic Data", "Pro", 28, "Admin"), TileSize = 28f },
    ],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Growth/Ai/TeamSwitcher.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
