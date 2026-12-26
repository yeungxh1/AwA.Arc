# Form field

> Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.FormField`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/form-field
- Canonical markdown: https://awaui.com/arc/components/form-field.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/form-field (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.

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
new FormField
{
    Label = "Workspace name", Required = true, MaxLength = 24,
    Hint = "Use 3 to 24 characters.", Count = name.Value.Length,
    Error = name.Value.Length is 1 or 2 ? "Name is too short." : null,
    Success = name.Value.Length is >= 3 and <= 24 ? "Name looks good." : null,
    Child = new AwAUI.UI.Input { Value = name.Value, OnInput = e => name.Value = e.Value },
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Count` | `int?` | `null` | `set` | `configuration` | Override the observed length for a custom control. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables the control and mutes the label. |
| `Error` | `string?` | `null` | `set` | `configuration` | Validation message. Any value marks the control `aria-invalid` and turns its border to the danger color. |
| `Hint` | `string?` | `null` | `set` | `configuration` | Helper copy under the control. An error or success message takes its place on the same line; it returns when the message clears. |
| `Id` | `string?` | `null` | `set` | `configuration` | Control id. An id on the child itself wins; otherwise one is generated. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text, tied to the control with `for`. Required (or LabelNode). |
| `MaxLength` | `int?` | `null` | `set` | `configuration` | Show a counter and flag overflow without truncating input. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-instance motion level override (defaults to the theme's motion level). |
| `Optional` | `bool` | `false` | `set` | `configuration` | Shows a quiet Optional marker instead (read as part of the label). Use either marker consistently across a form. |
| `Required` | `bool` | `false` | `set` | `configuration` | Adds `aria-required` to the control and a quiet Required marker beside the label. Does not add the native `required` attribute, so no platform validation bubble ever appears. |
| `Success` | `string?` | `null` | `set` | `configuration` | Positive confirmation such as an available username. Shown with a check; ignored while there is an error. |
| `Child` | `Node?` | `null` | `set` | `slot` | Control associated with the label and message. |
| `ErrorNode` | `Node?` | `null` | `set` | `slot` | Custom error content (counts as an error when set). |
| `HintNode` | `Node?` | `null` | `set` | `slot` | Custom hint content. |
| `LabelNode` | `Node?` | `null` | `set` | `slot` | Custom label content when the label is not plain text. |
| `SuccessNode` | `Node?` | `null` | `set` | `slot` | Custom success content. |
| `ControlBuilder` | `Func<FormFieldControlProps, Node>?` | `null` | `set` | `callback` | Render prop: receives the control props to place yourself, e.g. on an input nested in an input group. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Alternative to Child for markup-style content; should hold one control. |
| `Class` | `string?` | `null` | `set` | `shared` | Classes merged onto the wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Inline styles on the wrapper. |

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

### `FormFieldControlProps` (record)

Control props a FormField wires onto its control: `id`, `aria-describedby`, `aria-invalid`, `aria-required` and `disabled`. Passed to ControlBuilder and provided as context, so a custom control rendered deeper than the field's direct child can read it with `TryUse&lt;FormFieldControlProps&gt;(out var control)` (Arc's `useFormField`; absent outside a field).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Control id. An id on the child itself wins; otherwise one is generated. |
| `AriaDescribedBy` | `string?` | `` | Text data supplied by the consuming application. |
| `AriaInvalid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `AriaRequired` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `` | Disables the control and mutes the label. |

## Implementation notes

Wraps one control with a label, a quiet Required or Optional marker, a hint, a character count and a validation message. The message line under the control is always reserved, so an error, a success note or the hint swap in place without moving the form below; a message that wraps opens its extra line on a spring. Ids, `aria-describedby`, `aria-invalid` and `aria-required` are wired for you.

## Accessibility and interaction

- Ids, `aria-describedby`, `aria-invalid` and `aria-required` are wired for you.

## Motion

- The message line under the control is always reserved, so an error, a success note or the hint swap in place without moving the form below; a message that wraps opens its extra line on a spring.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Workspace name

Enter at least three characters. The hint, error and success message share one line.

````csharp
new FormField
{
    Label = "Workspace name", Required = true, MaxLength = 24,
    Hint = "Use 3 to 24 characters.", Count = name.Value.Length,
    Error = name.Value.Length is 1 or 2 ? "Name is too short." : null,
    Success = name.Value.Length is >= 3 and <= 24 ? "Name looks good." : null,
    Child = new AwAUI.UI.Input { Value = name.Value, OnInput = e => name.Value = e.Value },
};
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.
- [Password strength](https://awaui.com/arc/components/password-strength.md): Four-segment strength meter that scores complexity live with semantic status colors.

## Source and validation

- `src/AwA.Arc.Primitives/Forms/FormField.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
