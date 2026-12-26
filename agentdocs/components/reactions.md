# Reactions

> Pill reaction counters that toggle active accent state and update counts interactively.

## Identity

- Kind: `component`
- Section / category: `Components` / `Gestures`
- Class: `AwA.Arc.Reactions`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/reactions
- Canonical markdown: https://awaui.com/arc/components/reactions.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/reactions (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need pill reaction counters that toggle active accent state and update counts interactively.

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
new Reactions
{
    Items =
    [
        new ReactionItem("fire", "🔥", "Ship it", Count: 12, Reacted: true),
        new ReactionItem("heart", "❤️", "Love", Count: 8),
        new ReactionItem("rocket", "🚀", "Fast", Count: 5),
        new ReactionItem("eyes", "👀", "Watching", Count: 3),
    ],
    OnToggle = updated => Console.WriteLine($"{updated.Id}: {updated.Count}"),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Reactions Items="_items" OnToggle="HandleToggle" />

@code {
    readonly ReactionItem[] _items =
    [
        new("fire", "🔥", "Ship it", Count: 12, Reacted: true),
        new("heart", "❤️", "Love", Count: 8),
        new("rocket", "🚀", "Fast", Count: 5),
        new("eyes", "👀", "Watching", Count: 3),
    ];

    void HandleToggle(ReactionItem updated) => Console.WriteLine($"{updated.Id}: {updated.Count}");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables all reaction chips in the group. |
| `Items` | `IReadOnlyList<ReactionItem>?` | `null` | `set` | `data` | Reaction pill descriptors (Id, Emoji, Label, Count, Reacted). |
| `OnToggle` | `Action<ReactionItem>?` | `null` | `set` | `callback` | Invoked with the updated ReactionItem record after a chip toggles. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the group container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ReactionItem` (record)

Reaction chip model rendered by Reactions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Emoji` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Count` | `int` | `` | Numeric value supplied by the consuming application. |
| `Reacted` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Interactive pill reaction chips that toggle active accent styling, increment or decrement counts, and pop with P27 physical velocity-impulse spring overshoot on tap (zero per-frame VDOM rebuilds).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Interactive pill reaction chips that toggle active accent styling, increment or decrement counts, and pop with P27 physical velocity-impulse spring overshoot on tap (zero per-frame VDOM rebuilds).

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Default

Acknowledge a post in one tap with interactive reaction pills that toggle active accent styling and adjust counts immediately.

````csharp
new Reactions
{
    Items =
    [
        new ReactionItem("fire", "🔥", "Ship it", Count: 12, Reacted: true),
        new ReactionItem("heart", "❤️", "Love", Count: 8),
        new ReactionItem("rocket", "🚀", "Fast", Count: 5),
        new ReactionItem("eyes", "👀", "Watching", Count: 3),
    ],
    OnToggle = updated => Console.WriteLine($"{updated.Id}: {updated.Count}"),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Reactions Items="_items" OnToggle="HandleToggle" />

@code {
    readonly ReactionItem[] _items =
    [
        new("fire", "🔥", "Ship it", Count: 12, Reacted: true),
        new("heart", "❤️", "Love", Count: 8),
        new("rocket", "🚀", "Fast", Count: 5),
        new("eyes", "👀", "Watching", Count: 3),
    ];

    void HandleToggle(ReactionItem updated) => Console.WriteLine($"{updated.Id}: {updated.Count}");
}
````

### Disabled

Read-only or locked threads disable reaction toggling while keeping counts visible.

````csharp
new Reactions
{
    Disabled = true,
    Items =
    [
        new ReactionItem("thumbs", "👍", "Approved", Count: 14, Reacted: true),
        new ReactionItem("party", "🎉", "Celebrated", Count: 9),
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Reactions Disabled="true" Items="_lockedItems" />
````

## Related

- [Hold to confirm](https://awaui.com/arc/components/hold-to-confirm.md): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Swipe actions](https://awaui.com/arc/components/swipe-actions.md): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Card stack](https://awaui.com/arc/components/card-stack.md): Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Source and validation

- `src/AwA.Arc.Primitives/Gestures/Reactions.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
