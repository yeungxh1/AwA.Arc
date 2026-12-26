# Form & item

> Structured form container and FormItem wrapper with labels, required markers and validation errors.

## Identity

- Kind: `component`
- Section / category: `Components` / `Forms`
- Class: `AwA.Arc.Form`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/form
- Canonical markdown: https://awaui.com/arc/components/form.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need structured form container and FormItem wrapper with labels, required markers and validation errors.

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
new Form
{
    OnSubmit = HandleSubmit,
    Children =
    [
        new FormItem
        {
            Label = "Full name",
            For = "demo-name",
            Required = true,
            Error = nameError,
            Children = [new Input { Id = "demo-name", Value = name.Value, ValueChanged = v => name.Value = v }],
        },
        new FormItem
        {
            Label = "Work email",
            For = "demo-email",
            Required = true,
            Description = "We'll only send release announcements here.",
            Error = emailError,
            Children = [new Input { Id = "demo-email", Value = email.Value, ValueChanged = v => email.Value = v }],
        },
        new Button { Variant = ButtonVariant.Primary, OnClick = _ => HandleSubmit(), Children = [new Text("Save profile")] },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<Form OnSubmit="HandleSubmit">
    <FormItem Label="Full name" For="demo-name" Required="true" Error="@_nameError.Value">
        <Input Id="demo-name" Value="@_name.Value" ValueChanged="v => _name.Value = v" />
    </FormItem>

    <FormItem Label="Work email"
              For="demo-email"
              Required="true"
              Description="Used for build notifications and release digests."
              Error="@_emailError.Value">
        <Input Id="demo-email" Value="@_email.Value" ValueChanged="v => _email.Value = v" />
    </FormItem>

    <div class="flex items-center gap-2.5 pt-1">
        <Button Variant="ButtonVariant.Primary" OnClick="_ => HandleSubmit()">Save profile</Button>
        <Button Variant="ButtonVariant.Secondary" OnClick="_ => Reset()">Clear</Button>
    </div>
</Form>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `OnSubmit` | `Action?` | `null` | `set` | `callback` | Invoked when the user submits the current value. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `FormItem`

Full type: `AwA.Arc.FormItem`

Arc form field wrapper pairing a label, required indicator, control slot, helper description, and danger error message.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Error` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's error content. |
| `For` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's for content. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Required` | `bool` | `false` | `set` | `configuration` | Controls the required behavior or state. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

## Implementation notes

Arc form container that arranges fields vertically and dispatches OnSubmit on submit buttons or Enter.

Pair FormItem.For with the child control's Id and clear FormItem.Error as soon as the user corrects an invalid field.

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

Structured Form and FormItem wrappers with required markers, inline validation errors, and live Toast submission.

````csharp
new Form
{
    OnSubmit = HandleSubmit,
    Children =
    [
        new FormItem
        {
            Label = "Full name",
            For = "demo-name",
            Required = true,
            Error = nameError,
            Children = [new Input { Id = "demo-name", Value = name.Value, ValueChanged = v => name.Value = v }],
        },
        new FormItem
        {
            Label = "Work email",
            For = "demo-email",
            Required = true,
            Description = "We'll only send release announcements here.",
            Error = emailError,
            Children = [new Input { Id = "demo-email", Value = email.Value, ValueChanged = v => email.Value = v }],
        },
        new Button { Variant = ButtonVariant.Primary, OnClick = _ => HandleSubmit(), Children = [new Text("Save profile")] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<Form OnSubmit="HandleSubmit">
    <FormItem Label="Full name" For="demo-name" Required="true" Error="@_nameError.Value">
        <Input Id="demo-name" Value="@_name.Value" ValueChanged="v => _name.Value = v" />
    </FormItem>

    <FormItem Label="Work email"
              For="demo-email"
              Required="true"
              Description="Used for build notifications and release digests."
              Error="@_emailError.Value">
        <Input Id="demo-email" Value="@_email.Value" ValueChanged="v => _email.Value = v" />
    </FormItem>

    <div class="flex items-center gap-2.5 pt-1">
        <Button Variant="ButtonVariant.Primary" OnClick="_ => HandleSubmit()">Save profile</Button>
        <Button Variant="ButtonVariant.Secondary" OnClick="_ => Reset()">Clear</Button>
    </div>
</Form>
````

## Related

- [Record editor](https://awaui.com/arc/components/record-editor.md): Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.

## Source and validation

- `src/AwA.Arc.Primitives/Forms/Form.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
