# Card stack

> Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Identity

- Kind: `component`
- Section / category: `Components` / `Gestures`
- Class: `AwA.Arc.CardStack`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/card-stack
- Canonical markdown: https://awaui.com/arc/components/card-stack.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/card-stack (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new CardStack
{
    Label = "Destinations",
    LeftLabel = "Pass",
    RightLabel = "Keep",
    LeftOutcome = "skipped",
    RightOutcome = "shortlisted",
    Items = destinationItems,
    ItemTemplate = item => BuildDestinationCard(item),
    OnDecided = (item, decision) => Log($"{item.Title}: {(decision == CardDecision.Right ? "shortlisted" : "skipped")}"),
    OnDecisionUndone = (item, _) => Log($"{item.Title}: restored"),
    OnReset = () => Log("All cards are back in the stack."),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CardHeight` | `double?` | `304 (280 compact)` | `set` | `configuration` | Optional explicit card height in logical pixels; stage reserves +24px for peeking cards behind. |
| `EmptyTitle` | `string` | `"All cards reviewed"` | `set` | `configuration` | Default heading shown once every card has been decided. |
| `Label` | `string` | `"Cards"` | `set` | `configuration` | Accessible group name of the focusable card-stack stage. |
| `LeftLabel` | `string` | `"Pass"` | `set` | `configuration` | Label for the left/pass button and drag stamp (default "Pass"). |
| `LeftOutcome` | `string?` | `null` | `set` | `configuration` | Past tense of the left action for announcements (e.g. "skipped"). |
| `RightLabel` | `string` | `"Keep"` | `set` | `configuration` | Label for the right/keep button and drag stamp (default "Keep"). |
| `RightOutcome` | `string?` | `null` | `set` | `configuration` | Past tense of the right action for announcements (e.g. "shortlisted"). |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Renders the Neutral Left, Quiet Undo, and Primary Right button row beneath the stage. |
| `Items` | `IReadOnlyList<CardStackItem>` | `[]` | `set` | `data` | Ordered deck of cards. Changing the item ID sequence restarts the stack cleanly. |
| `EmptyContent` | `Node?` | `null` | `set` | `slot` | Optional custom node replacing the default empty state once every card is decided. |
| `EmptyContentBuilder` | `Func<Action, Node>?` | `null` | `set` | `callback` | Optional factory receiving the stack's Reset callback to build custom empty-state content. |
| `ItemTemplate` | `Func<CardStackItem, Node>?` | `null` | `set` | `callback` | Custom card face renderer filling the 320×304 card surface; falls back to Title/Subtitle/Badge/Content. |
| `LabelSelector` | `Func<CardStackItem, string>?` | `null` | `set` | `callback` | Returns the short card name for accessible labels and announcements. |
| `OnDecided` | `Action<CardStackItem, CardDecision>?` | `null` | `set` | `callback` | Invoked when a card is decided left or right. |
| `OnDecisionUndone` | `Action<CardStackItem, CardDecision>?` | `null` | `set` | `callback` | Invoked when the last decision is undone. |
| `OnReset` | `Action?` | `null` | `set` | `callback` | Invoked when the stack is reset back to the first card. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only current index state exposed by the component. |
| `IsMotionRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is motion running state exposed by the component. |
| `LastAnnouncement` | `string?` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CardDecision` (enum)

A card stack decision: thrown left (Arc "Pass") or right ("Keep").

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Left` | `` | `0` |  |
| `Right` | `` | `1` |  |

### `CardStackItem` (record)

Card model displayed inside CardStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Subtitle` | `string?` | `` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `Content` | `Node?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

A deck of cards reviewed one at a time (1:1 port of official Arc `CardStack`): drag or flick the top card left or right, or use the buttons and arrow keys. The top card tilts from its grab point (top half follows drag, bottom half opposes), shows Pass/Keep stamp pills scaling smoothly with drag distance, lifts cards behind as it moves away, projects velocity-preserving fly-off throws vs snappy Morph spring snap-backs, flies undone cards back from their exact exit vector, deals Reset cards back deepest-first, and animates every frame imperatively via SetStyleOverride with zero per-frame DOM rebuilds.

Use CardStack for focused one-by-one triage where each item deserves deliberate attention—shortlisting destinations, screening candidates, or approving product listings. Pair clear action verbs (Reject / Approve) with past-tense outcomes so screen-reader announcements read naturally.

## Accessibility and interaction

- Use CardStack for focused one-by-one triage where each item deserves deliberate attention—shortlisting destinations, screening candidates, or approving product listings.

## Motion

- The top card tilts from its grab point (top half follows drag, bottom half opposes), shows Pass/Keep stamp pills scaling smoothly with drag distance, lifts cards behind as it moves away, projects velocity-preserving fly-off throws vs snappy Morph spring snap-backs, flies undone cards back from their exact exit vector, deals Reset cards back deepest-first, and animates every frame imperatively via SetStyleOverride with zero per-frame DOM rebuilds.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Shortlist

Drag or flick the top card left or right, click the action buttons, or focus the deck and press ← / → and Backspace / Ctrl+Z. Underneath cards rise, scale, and un-darken continuously as the top card leaves.

````csharp
new CardStack
{
    Label = "Destinations",
    LeftLabel = "Pass",
    RightLabel = "Keep",
    LeftOutcome = "skipped",
    RightOutcome = "shortlisted",
    Items = destinationItems,
    ItemTemplate = item => BuildDestinationCard(item),
    OnDecided = (item, decision) => Log($"{item.Title}: {(decision == CardDecision.Right ? "shortlisted" : "skipped")}"),
    OnDecisionUndone = (item, _) => Log($"{item.Title}: restored"),
    OnReset = () => Log("All cards are back in the stack."),
};
````

### Custom actions & empty state

Tailor LeftLabel and RightLabel to domain verbs such as "Not now" and "Interview", and provide EmptyContentBuilder to wire a custom post-review screen back to Reset.

````csharp
new CardStack
{
    Label = "Candidates",
    LeftLabel = "Not now",
    RightLabel = "Interview",
    Items = candidateItems,
    ItemTemplate = item => new Div
    {
        Class = "flex h-full flex-col items-center justify-center gap-3.5 p-6 text-center",
        Children =
        [
            new Avatar { Name = item.Title, Size = ControlSize.Large, Class = "size-16 text-lg" },
            new Text(item.Title) { Class = "text-[18px] font-medium text-foreground" },
            new Text(item.Subtitle ?? "") { Class = "text-[14px] text-secondary" },
        ],
    },
    EmptyContentBuilder = reset => BuildCustomEmptyState(reset),
};
````

### Product listing review

Official merchandising approval layout: fixed-height product cards with Reject / Undo / Approve controls and past-tense announcements.

````csharp
new CardStack
{
    Label = "Listings awaiting review",
    LeftLabel = "Reject",
    RightLabel = "Approve",
    LeftOutcome = "rejected",
    RightOutcome = "approved",
    Items = listingItems,
    ItemTemplate = item => BuildProductCard(item),
};
````

### Compact & narrow responsive deck

CardStack adapts to its own column width: below 416px cards shorten to 280px, and below 360px the Undo button collapses to an icon-only control so all three actions stay on one row.

````csharp
new Div
{
    Class = "w-[320px] max-w-full",
    Children = [new CardStack { Label = "Destinations", Items = destinationItems, ItemTemplate = BuildDestinationCard }],
};
````

## Related

- [Hold to confirm](https://awaui.com/arc/components/hold-to-confirm.md): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Reactions](https://awaui.com/arc/components/reactions.md): Pill reaction counters that toggle active accent state and update counts interactively.
- [Swipe actions](https://awaui.com/arc/components/swipe-actions.md): Coordinated swipeable rows revealing leading and trailing contextual action trays.

## Source and validation

- `src/AwA.Arc.Extras/Media/CardStack.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
