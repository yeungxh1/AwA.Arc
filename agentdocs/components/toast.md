# Toast & stack

> FIFO reactive notification queue with auto-dismiss clock, tones and inline action buttons.

## Identity

- Kind: `component`
- Section / category: `Components` / `Messages`
- Class: `AwA.Arc.ToastStack`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/toast
- Canonical markdown: https://awaui.com/arc/components/toast.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/toast (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for transient status feedback that does not require immediate action.

### Do not use this when
- Use alert for persistent contextual status, dialog for required acknowledgement, and undo-toast when a destructive action needs an undo affordance.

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
// Mount once near your root:
new ToastStack { Store = toasts, Position = ToastPosition.BottomRight };

// Trigger from anywhere:
toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
toasts.Show(new ToastOptions
{
    Title = "Conversation archived",
    Description = "Moved to Archive folder.",
    ActionLabel = "Undo",
    DurationMs = 6000,
    OnAction = () => toasts.Show("Restored", tone: ToastTone.Success),
});
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifySuccess">Success</Button>
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifyInfo">Info</Button>
    <Button Variant="@ButtonVariant.Primary" @onclick="NotifyUndo">With Undo</Button>
</div>

<ToastStack Store="@_toasts" Position="@ToastPosition.BottomRight" />

@code {
    readonly ToastStore _toasts = new();

    void NotifySuccess() => _toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
    void NotifyInfo() => _toasts.Show("Update available", "AwA.Arc v0.2.0 is ready.", ToastTone.Info);
    void NotifyUndo() => _toasts.Show(new ToastOptions
    {
        Title = "Conversation archived",
        Description = "Moved to Archive folder.",
        ActionLabel = "Undo",
        DurationMs = 6000,
        OnAction = () => _toasts.Show("Restored", tone: ToastTone.Success),
    });
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Position` | `ToastPosition` | `BottomRight` | `set` | `configuration` | Viewport anchor: TopRight, BottomRight, TopCenter, or BottomCenter. |
| `Store` | `ToastStore?` | `null` | `set` | `configuration` | Reactive store managing active toast entries and dismissal. |
| `VisibleToasts` | `int` | `3` | `set` | `configuration` | Number of visible stacked layers when collapsed; hover or focus fans out all entries and pauses timers. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the stack container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ToastEntry` (record)

Immutable toast item stored inside a ToastStore.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Optional explicit identifier; generated automatically when omitted. |
| `Title` | `string?` | `` | Primary toast heading. |
| `Description` | `string?` | `` | Optional supporting description. |
| `Tone` | `ToastTone` | `` | Visual tone of the toast. |
| `ActionLabel` | `string?` | `` | Optional inline action button label. |
| `OnAction` | `Action?` | `` | Callback invoked when the inline action button is clicked. |
| `DurationMs` | `int` | `` | Auto-dismiss timeout in milliseconds. Values &lt;= 0 disable auto-dismiss. |
| `Dismissible` | `bool` | `` | Whether a close button is rendered on the toast. |
| `CreatedAt` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |

### `ToastPosition` (enum)

Viewport anchor position for ToastStack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `TopRight` | `` | `0` |  |
| `BottomRight` | `` | `1` |  |
| `TopCenter` | `` | `2` |  |
| `BottomCenter` | `` | `3` |  |

### `ToastStore` (class)

Reactive store managing active toast notifications.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Entries` | `ToastEntry[]` | `` | Collection data supplied by the consuming application. |

### `ToastTone` (enum)

Visual tone of a toast notification.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` |  |
| `Success` | `` | `1` |  |
| `Warning` | `` | `2` |  |
| `Danger` | `` | `3` |  |
| `Info` | `` | `4` |  |
| `Loading` | `` | `5` |  |

## Implementation notes

Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.

Mount a single ToastStack at your application root and pass its ToastStore down to features or callbacks.

## Accessibility and interaction

- Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.

## Motion

- Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.

## Responsive and platform behavior

- Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.

## Performance

- Renders Arc P28 depth-stacked floating toast cards from a ToastStore: collapses behind the front toast (14px offset, -0.05 scale per layer) at rest, smoothly fans out on hover/focus on Arc's Morph spring, and pauses auto-dismiss timers while hovered or focused.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### From Anywhere

Click any button below to enqueue live notifications into the gallery's global ToastStore with clock-driven auto-dismiss.

````csharp
// Mount once near your root:
new ToastStack { Store = toasts, Position = ToastPosition.BottomRight };

// Trigger from anywhere:
toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
toasts.Show(new ToastOptions
{
    Title = "Conversation archived",
    Description = "Moved to Archive folder.",
    ActionLabel = "Undo",
    DurationMs = 6000,
    OnAction = () => toasts.Show("Restored", tone: ToastTone.Success),
});
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-2.5">
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifySuccess">Success</Button>
    <Button Variant="@ButtonVariant.Secondary" @onclick="NotifyInfo">Info</Button>
    <Button Variant="@ButtonVariant.Primary" @onclick="NotifyUndo">With Undo</Button>
</div>

<ToastStack Store="@_toasts" Position="@ToastPosition.BottomRight" />

@code {
    readonly ToastStore _toasts = new();

    void NotifySuccess() => _toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
    void NotifyInfo() => _toasts.Show("Update available", "AwA.Arc v0.2.0 is ready.", ToastTone.Info);
    void NotifyUndo() => _toasts.Show(new ToastOptions
    {
        Title = "Conversation archived",
        Description = "Moved to Archive folder.",
        ActionLabel = "Undo",
        DurationMs = 6000,
        OnAction = () => _toasts.Show("Restored", tone: ToastTone.Success),
    });
}
````

## Related

- [Alert](https://awaui.com/arc/components/alert.md): Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones.
- [Toast](https://awaui.com/arc/components/toast-card.md): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](https://awaui.com/arc/components/announcement-bar.md): Top-level release banner with accent pill badge, CTA link and dismiss control.
- [Cookie consent](https://awaui.com/arc/components/cookie-consent.md): Privacy consent banner with Accept all, Reject optional and granular category toggles.

## Source and validation

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
