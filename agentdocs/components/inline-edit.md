# Inline edit

> Click-to-edit text display that swaps into an inline input and commits on Enter or blur.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.InlineEdit`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/inline-edit
- Canonical markdown: https://awaui.com/arc/components/inline-edit.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/inline-edit (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need click-to-edit text display that swaps into an inline input and commits on Enter or blur.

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
new InlineEdit
{
    Value = title.Value,
    ValueChanged = v => title.Value = v,
    Placeholder = "Untitled project",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col gap-2 max-w-md rounded-panel border border-border bg-surface p-4">
    <InlineEdit Value="@_title.Value"
                ValueChanged="v => _title.Value = v"
                Placeholder="Untitled project"
                Class="font-semibold" />
    <InlineEdit Value="@_subtitle.Value"
                ValueChanged="v => _subtitle.Value = v"
                Placeholder="Add a short tagline..." />
</div>

@code {
    readonly State<string> _title = new("AwA.Arc Design System");
    readonly State<string> _subtitle = new("OKLCH tokens + physical springs");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Prevents entering edit mode. |
| `Placeholder` | `string?` | `"Click to edit..."` | `set` | `configuration` | Fallback muted text displayed when empty. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled committed text value. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked only when an edit is committed via Enter or blur. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Inline click-to-edit text field: displays a subtle hover pill, commits on Enter/blur, cancels on Escape.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Click-to-edit text display that swaps into an inline input and commits on Enter or blur.
- Inline click-to-edit text field: displays a subtle hover pill, commits on Enter/blur, cancels on Escape.

## Responsive and platform behavior

- Inline click-to-edit text field: displays a subtle hover pill, commits on Enter/blur, cancels on Escape.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Rename in place

Click any text below to edit inline without shifting layout. Press Enter or blur to commit, or Escape to discard.

````csharp
new InlineEdit
{
    Value = title.Value,
    ValueChanged = v => title.Value = v,
    Placeholder = "Untitled project",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-2 max-w-md rounded-panel border border-border bg-surface p-4">
    <InlineEdit Value="@_title.Value"
                ValueChanged="v => _title.Value = v"
                Placeholder="Untitled project"
                Class="font-semibold" />
    <InlineEdit Value="@_subtitle.Value"
                ValueChanged="v => _subtitle.Value = v"
                Placeholder="Add a short tagline..." />
</div>

@code {
    readonly State<string> _title = new("AwA.Arc Design System");
    readonly State<string> _subtitle = new("OKLCH tokens + physical springs");
}
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/InlineEdit.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
