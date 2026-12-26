# Textarea

> Multi-line text editor with optional max-length clamping and live character counter.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.Textarea`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/textarea
- Canonical markdown: https://awaui.com/arc/components/textarea.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/textarea (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for multiline free-form text such as descriptions, comments, and messages.

### Do not use this when
- Use input for one-line values, markdown for rendered Markdown, and rich-text-editor when formatting/editing rich document structure is required.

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
new Textarea
{
    Value = notes.Value,
    ValueChanged = v => notes.Value = v,
    Placeholder = "Write release notes...",
    Rows = 4,
    MaxLength = 200,
    ShowCount = true,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Textarea Value="@_notes.Value"
          ValueChanged="v => _notes.Value = v"
          Placeholder="Write release notes..."
          Rows="4"
          MaxLength="200"
          ShowCount="true" />

@code {
    readonly State<string> _notes = new("AwA.Arc brings tactile spring physics and OKLCH design tokens to AwAUI.");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | `set` | `configuration` | Stable identifier used by the component or host application. |
| `Invalid` | `bool` | `false` | `set` | `configuration` | Highlights the border with the danger semantic color. |
| `MaxLength` | `int?` | `null` | `set` | `configuration` | Optional maximum character count enforced on input. |
| `Placeholder` | `string?` | `null` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while preserving normal readability and selection behavior. |
| `Rows` | `int` | `4` | `set` | `configuration` | Visible minimum line count determining initial height. |
| `ShowCount` | `bool` | `false` | `set` | `configuration` | Renders a live character count (or 'n / MaxLength') below the editor. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled multi-line text value. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback fired as the user edits text. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Arc multi-line textarea with optional row sizing, max length, and character counter.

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
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Preview

Multi-line text editor with automatic max-length clamping and a live tabular character counter.

````csharp
new Textarea
{
    Value = notes.Value,
    ValueChanged = v => notes.Value = v,
    Placeholder = "Write release notes...",
    Rows = 4,
    MaxLength = 200,
    ShowCount = true,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Textarea Value="@_notes.Value"
          ValueChanged="v => _notes.Value = v"
          Placeholder="Write release notes..."
          Rows="4"
          MaxLength="200"
          ShowCount="true" />

@code {
    readonly State<string> _notes = new("AwA.Arc brings tactile spring physics and OKLCH design tokens to AwAUI.");
}
````

### States

Invalid validation styling and disabled state.

````csharp
new Textarea { Rows = 2, Invalid = true, Value = "Release notes cannot be blank when publishing." };
new Textarea { Rows = 2, Disabled = true, Value = "Archived changelog entry (read-only)." };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-3 max-w-md">
    <Textarea Rows="2" Invalid="true" Value="Release notes cannot be blank when publishing." />
    <Textarea Rows="2" Disabled="true" Value="Archived changelog entry (read-only)." />
</div>
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.
- [Password strength](https://awaui.com/arc/components/password-strength.md): Four-segment strength meter that scores complexity live with semantic status colors.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/Textarea.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
