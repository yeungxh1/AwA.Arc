# Input

> Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.Input`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/input
- Canonical markdown: https://awaui.com/arc/components/input.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/input (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for single-line text, email, password, search-like, or numeric text entry.
- Use inside Field or FormField when the input needs a visible label, hint, or validation message.

### Do not use this when
- Use textarea for multiline prose, search-box for submit-oriented search, number-input for numeric stepping, and token-text-editor for structured mention/token input.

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
new FormItem
{
    Label = "Email",
    Children = [new Input { Placeholder = "you@example.com" }],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<FormItem Label="Email">
    <Input Placeholder="you@example.com" />
</FormItem>
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and dims opacity. |
| `Id` | `string?` | `null` | `set` | `configuration` | Stable identifier used by the component or host application. |
| `InputType` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's input type content. |
| `Invalid` | `bool` | `false` | `set` | `configuration` | Applies danger border/focus ring and aria-invalid='true'. |
| `Placeholder` | `string?` | `null` | `set` | `configuration` | Muted hint text displayed when empty. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Allows focus and copying while preventing edits. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height and padding: Small, Medium, or Large. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current text value of the input. |
| `Variant` | `FieldVariant` | `Outline` | `set` | `configuration` | Outline bordered chrome or borderless Ghost chrome. |
| `Leading` | `Node?` | `null` | `set` | `slot` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | `set` | `slot` | Content slot for trailing. |
| `OnChange` | `Action<InputEvent>?` | `null` | `set` | `callback` | Invoked when the change event occurs; inspect the delegate signature for its event payload. |
| `OnInput` | `Action<InputEvent>?` | `null` | `set` | `callback` | Invoked when the input event occurs; inspect the delegate signature for its event payload. |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | `set` | `callback` | Invoked when the user submits the current value. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked on every input event with the latest text. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Element reference used to measure, focus, or otherwise access the rendered root. |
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

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `FieldVariant` (enum)

Chrome of a select-like field's trigger.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Outline` | `` | `0` |  |
| `Ghost` | `` | `1` |  |

## Implementation notes

Arc text input field with outline/ghost chrome, size scale, and optional leading/trailing slots.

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
- Bind user input through Value plus OnInput or OnChange exactly as shown by the API table; do not invent HTML input event names.

## Examples

### Playground

Single-line text field paired with FormItem labels, descriptions, validation errors, and live controlled state.

````csharp
new FormItem
{
    Label = "Email",
    Children = [new Input { Placeholder = "you@example.com" }],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<FormItem Label="Email">
    <Input Placeholder="you@example.com" />
</FormItem>
````

### Sizes

Small (36px), Medium (44px, default), and Large (50px) field heights.

````csharp
new Div
{
    Class = "flex flex-col gap-4 max-w-[360px]",
    Children =
    [
        new FormItem { Label = "Small", Children = [new Input { Size = ControlSize.Small, Placeholder = "36px tall" }] },
        new FormItem { Label = "Medium", Children = [new Input { Placeholder = "44px tall (default)" }] },
        new FormItem { Label = "Large", Children = [new Input { Size = ControlSize.Large, Placeholder = "50px tall" }] },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-4 max-w-[360px]">
    <FormItem Label="Small">
        <Input Size="ControlSize.Small" Placeholder="36px tall" />
    </FormItem>
    <FormItem Label="Medium">
        <Input Placeholder="44px tall (default)" />
    </FormItem>
    <FormItem Label="Large">
        <Input Size="ControlSize.Large" Placeholder="50px tall" />
    </FormItem>
</div>
````

### Variants & Slots

Leading icons, trailing keycaps, and borderless Ghost chrome that appears on hover or focus.

````csharp
new Input
{
    Value = email.Value,
    ValueChanged = v => email.Value = v,
    Placeholder = "you@company.com",
    Leading = new AwAUI.UI.Svg(ArcIcons.Mail) { Class = "size-4 text-muted" },
    Trailing = new Kbd { Text = "@" },
};
new Input { Variant = FieldVariant.Ghost, Placeholder = "Ghost variant" };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-4 max-w-[360px]">
    <Input Value="@_email.Value"
           ValueChanged="v => _email.Value = v"
           Placeholder="you@company.com"
           Leading="_mailIcon"
           Trailing="_atBadge" />
    <Input Variant="FieldVariant.Ghost" Placeholder="Ghost variant — blends until hovered or focused" />
</div>
````

### Validation & States

Invalid danger ring paired with an alert message, read-only text selection, and disabled chrome.

````csharp
new FormItem
{
    Label = "Work email",
    Error = "Enter a valid email address.",
    Children = [new Input { Value = "invalid-email", Invalid = true }],
};
new Input { Value = "ws_01JX9ARC2026", ReadOnly = true };
new Input { Value = "Disabled field", Disabled = true };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-4 max-w-[360px]">
    <FormItem Label="Work email" Error="Enter a valid email address.">
        <Input Value="invalid-email" Invalid="true" />
    </FormItem>
    <FormItem Label="Workspace ID">
        <Input Value="ws_01JX9ARC2026" ReadOnly="true" />
    </FormItem>
    <FormItem Label="Locked field">
        <Input Value="Disabled field" Disabled="true" />
    </FormItem>
</div>
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.
- [Password strength](https://awaui.com/arc/components/password-strength.md): Four-segment strength meter that scores complexity live with semantic status colors.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/Input.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
