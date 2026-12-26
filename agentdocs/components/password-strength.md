# Password strength

> Four-segment strength meter that scores complexity live with semantic status colors.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.PasswordStrength`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/password-strength
- Canonical markdown: https://awaui.com/arc/components/password-strength.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/password-strength (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need four-segment strength meter that scores complexity live with semantic status colors.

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
    Class = "flex flex-col gap-2.5 max-w-sm",
    Children =
    [
        new PasswordField { Value = pw.Value, ValueChanged = v => pw.Value = v, Placeholder = "Create a strong password" },
        new PasswordStrength { Password = pw.Value, ShowLabel = true },
    ],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<div class="flex flex-col gap-2.5 max-w-sm">
    <PasswordField Value="@_password.Value"
                   ValueChanged="v => _password.Value = v"
                   Placeholder="Create a strong password" />
    <PasswordStrength Password="@_password.Value" ShowLabel="true" />
</div>

@code {
    readonly State<string> _password = new("Arc2026!");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Password` | `string?` | `null` | `set` | `configuration` | Password string scored on length, case mix, digits, and symbols (0..4). |
| `ShowLabel` | `bool` | `true` | `set` | `configuration` | Displays the semantic status label (Weak, Fair, Good, Strong). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the container. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Password strength meter scoring 0..4 with 4 animated Arc pill bars and strength label.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Password strength meter scoring 0..4 with 4 animated Arc pill bars and strength label.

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

Type in the password field or click a sample tier to watch the 4-bar complexity meter react live.

````csharp
new Div
{
    Class = "flex flex-col gap-2.5 max-w-sm",
    Children =
    [
        new PasswordField { Value = pw.Value, ValueChanged = v => pw.Value = v, Placeholder = "Create a strong password" },
        new PasswordStrength { Password = pw.Value, ShowLabel = true },
    ],
};
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-2.5 max-w-sm">
    <PasswordField Value="@_password.Value"
                   ValueChanged="v => _password.Value = v"
                   Placeholder="Create a strong password" />
    <PasswordStrength Password="@_password.Value" ShowLabel="true" />
</div>

@code {
    readonly State<string> _password = new("Arc2026!");
}
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/PasswordStrength.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
