# Tag input

> Multi-value pill token editor with Enter/comma creation and Backspace removal.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.TagInput`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/tag-input
- Canonical markdown: https://awaui.com/arc/components/tag-input.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/tag-input (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-value pill token editor with Enter/comma creation and Backspace removal.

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
new TagInput
{
    Tags = tags.Value,
    TagsChanged = next => tags.Value = next,
    Placeholder = "Type tag and press Enter...",
    MaxTags = 6,
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<TagInput Tags="@_tags.Value"
          TagsChanged="next => _tags.Value = next"
          Placeholder="Type tag and press Enter..."
          MaxTags="6" />

@code {
    readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowDuplicates` | `bool` | `false` | `set` | `configuration` | Allows case-insensitive duplicate tags when true. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `MaxTags` | `int?` | `null` | `set` | `configuration` | Optional maximum tag count; hides the inline input when reached. |
| `Placeholder` | `string?` | `"Add tag..."` | `set` | `configuration` | Placeholder text shown when no tags are present. |
| `DefaultTags` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial tags when uncontrolled. |
| `Tags` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled list of tag strings. |
| `TagsChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Callback invoked whenever a tag is added or removed. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Implementation notes

Arc multi-tag input field with removable pill chips, Enter/comma creation, and Backspace deletion.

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

Multi-value token editor: type a tag and press Enter or comma to add, or press Backspace to remove the last pill.

````csharp
new TagInput
{
    Tags = tags.Value,
    TagsChanged = next => tags.Value = next,
    Placeholder = "Type tag and press Enter...",
    MaxTags = 6,
};
````

`.awaui` form:

````xml
@using AwA.Arc

<TagInput Tags="@_tags.Value"
          TagsChanged="next => _tags.Value = next"
          Placeholder="Type tag and press Enter..."
          MaxTags="6" />

@code {
    readonly State<IReadOnlyList<string>> _tags = new((IReadOnlyList<string>)["design-system", "oklch", "springs"]);
}
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.
- [Phone input](https://awaui.com/arc/components/phone-input.md): International phone input with searchable country picker, national formatting and E.164 output.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/TagInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
