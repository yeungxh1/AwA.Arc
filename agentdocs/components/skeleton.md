# Skeleton

> Shimmering loading placeholders in rectangle, circle and multi-line text shapes.

## Identity

- Kind: `component`
- Section / category: `Components` / `Progress`
- Class: `AwA.Arc.Skeleton`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/skeleton
- Canonical markdown: https://awaui.com/arc/components/skeleton.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/skeleton (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need shimmering loading placeholders in rectangle, circle and multi-line text shapes.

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
new Div
{
    Class = "flex items-center gap-3",
    Children =
    [
        new Skeleton { Shape = SkeletonShape.Circle, Width = "44px" },
        new Skeleton { Shape = SkeletonShape.Text, Lines = 2 },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col gap-4 rounded-panel border border-border bg-surface p-5">
    <div class="flex items-center gap-3">
        <Skeleton Shape="@SkeletonShape.Circle" Width="44px" />
        <div class="flex flex-1 flex-col gap-2">
            <Skeleton Shape="@SkeletonShape.Text" Width="45%" />
            <Skeleton Shape="@SkeletonShape.Text" Width="30%" Height="10px" />
        </div>
    </div>
    <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
</div>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Height` | `string?` | `null` | `set` | `configuration` | Optional CSS height override (for example `"40px"`). |
| `IsLoading` | `bool` | `true` | `set` | `configuration` | Whether the skeleton placeholder is loading (default true). When false, reveals Children. |
| `Lines` | `int` | `1` | `set` | `configuration` | Number of text lines rendered when Shape is SkeletonShape.Text. |
| `Shape` | `SkeletonShape` | `Rectangle` | `set` | `configuration` | Preset geometry: Rectangle, Circle, or Text. |
| `Width` | `string?` | `null` | `set` | `configuration` | Optional CSS width override (for example `"120px"` or `"60%"`). |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Optional content revealed with blur-swap motion once IsLoading becomes false. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the placeholder root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `SkeletonShape` (enum)

Shape preset for Skeleton loading placeholders.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rectangle` | `` | `0` |  |
| `Circle` | `` | `1` |  |
| `Text` | `` | `2` |  |

## Implementation notes

Muted surface placeholder with a sweeping sheen wave while loading. When IsLoading is false and Children are provided, reveals content with blur-swap motion.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- When IsLoading is false and Children are provided, reveals content with blur-swap motion.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Into Content

Shimmering placeholders shaped to match your loaded card layout — toggle to compare loading vs. loaded states.

````csharp
new Div
{
    Class = "flex items-center gap-3",
    Children =
    [
        new Skeleton { Shape = SkeletonShape.Circle, Width = "44px" },
        new Skeleton { Shape = SkeletonShape.Text, Lines = 2 },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-4 rounded-panel border border-border bg-surface p-5">
    <div class="flex items-center gap-3">
        <Skeleton Shape="@SkeletonShape.Circle" Width="44px" />
        <div class="flex flex-1 flex-col gap-2">
            <Skeleton Shape="@SkeletonShape.Text" Width="45%" />
            <Skeleton Shape="@SkeletonShape.Text" Width="30%" Height="10px" />
        </div>
    </div>
    <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
</div>
````

### Lines & Shapes

Built-in Rectangle, Circle, and multi-line Text presets cover avatars, thumbnails, and copy blocks.

````csharp
new Skeleton { Shape = SkeletonShape.Circle, Width = "48px" };
new Skeleton { Shape = SkeletonShape.Text, Lines = 3 };
new Skeleton { Shape = SkeletonShape.Rectangle, Height = "72px" };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex w-full max-w-md flex-col gap-4">
    <div class="flex items-center gap-3">
        <Skeleton Shape="@SkeletonShape.Circle" Width="36px" />
        <Skeleton Shape="@SkeletonShape.Circle" Width="48px" />
        <Skeleton Shape="@SkeletonShape.Rectangle" Width="140px" Height="36px" />
    </div>
    <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
    <Skeleton Shape="@SkeletonShape.Rectangle" Height="72px" />
</div>
````

## Related

- [Progress](https://awaui.com/arc/components/progress.md): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](https://awaui.com/arc/components/progress-ring.md): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Stepper](https://awaui.com/arc/components/stepper.md): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](https://awaui.com/arc/components/wizard.md): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](https://awaui.com/arc/components/onboarding-checklist.md): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source and validation

- `src/AwA.Arc.Primitives/Progress/Skeleton.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
