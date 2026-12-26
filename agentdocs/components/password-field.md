# Password field

> Masked credential input with an inline show/hide eye toggle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.PasswordField`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/password-field
- Canonical markdown: https://awaui.com/arc/components/password-field.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/password-field (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need masked credential input with an inline show/hide eye toggle.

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
new PasswordField
{
    Value = secret.Value,
    ValueChanged = v => secret.Value = v,
    Placeholder = "Enter password...",
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<PasswordField Value="@_password.Value"
               ValueChanged="v => _password.Value = v"
               Placeholder="Enter password..." />

@code {
    readonly State<string> _password = new("ArcSpring#2026");
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables both the text input and reveal toggle button. |
| `Id` | `string?` | `null` | `set` | `configuration` | Stable identifier used by the component or host application. |
| `Invalid` | `bool` | `false` | `set` | `configuration` | Applies danger border and aria-invalid attribute. |
| `Placeholder` | `string?` | `null` | `set` | `configuration` | Hint text shown when empty. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height scale: Small, Medium, or Large. |
| `Value` | `string?` | `null` | `set` | `configuration` | Current password string. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback fired when the password changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

## Implementation notes

Arc password input with reveal/hide visibility toggle.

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

Masked credential field with an inline accessible eye toggle to reveal or conceal the secret.

````csharp
new PasswordField
{
    Value = secret.Value,
    ValueChanged = v => secret.Value = v,
    Placeholder = "Enter password...",
};
````

`.awaui` form:

````xml
@using AwA.Arc

<PasswordField Value="@_password.Value"
               ValueChanged="v => _password.Value = v"
               Placeholder="Enter password..." />

@code {
    readonly State<string> _password = new("ArcSpring#2026");
}
````

### Sizes & States

Compact Small height, Invalid ring, and Disabled state.

````csharp
new PasswordField { Size = ControlSize.Small, Placeholder = "Small password field" };
new PasswordField { Invalid = true, Value = "short" };
new PasswordField { Disabled = true, Value = "locked-secret" };
````

`.awaui` form:

````xml
@using AwA.Arc

<div class="flex flex-col gap-3 max-w-sm">
    <PasswordField Size="ControlSize.Small" Placeholder="Small password field" />
    <PasswordField Value="short" Invalid="true" />
    <PasswordField Value="locked-secret" Disabled="true" />
</div>
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password strength](https://awaui.com/arc/components/password-strength.md): Four-segment strength meter that scores complexity live with semantic status colors.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/PasswordField.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
