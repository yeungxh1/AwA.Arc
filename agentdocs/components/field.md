# Field & frame

> Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.Field`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/field
- Canonical markdown: https://awaui.com/arc/components/field.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/field (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.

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
new Field
{
    Label = "Workspace slug",
    Required = true,
    Description = "Used in your team's public URL.",
    Children =
    [
        new FieldFrame
        {
            Prefix = new Span("https://"),
            Suffix = new Span(".awaui.dev"),
            Children = [new AwAUI.UI.Input { Placeholder = "studio-core" }],
        },
    ],
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Description` | `string?` | `null` | `set` | `configuration` | Helper text shown below the editor. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Error copy; non-empty implies Invalid. |
| `For` | `string?` | `null` | `set` | `configuration` | Optional target input id associated with the label. |
| `Invalid` | `bool` | `false` | `set` | `configuration` | Marks the field invalid even when ErrorMessage is empty. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label (and accessible name) for the field. |
| `LabelPlacement` | `FieldLabelPlacement` | `Top` | `set` | `configuration` | Top or Left column label layout. |
| `LabelVisible` | `bool` | `true` | `set` | `configuration` | When false, hides the label visually while retaining it for assistive technology. |
| `LabelWidth` | `double?` | `null` | `set` | `configuration` | Fixed label column width in px when LabelPlacement is Left. |
| `Required` | `bool` | `false` | `set` | `configuration` | Shows a required indicator next to the label. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control sizing for Field and FieldFrame. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Editor control(s) hosted by the field. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the field container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `FieldFrame`

Full type: `AwA.Arc.FieldFrame`

Shared Arc input shell used by text fields, special inputs, pickers, and select triggers: a 1px `border-border-strong` border on `bg-surface` with `rounded-control` corners, optional Prefix and Suffix slots, and the Arc hover/focus/invalid/disabled/readonly state language.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Dims and disables pointer interaction on the frame. |
| `FocusActive` | `bool` | `false` | `set` | `configuration` | Explicitly marks the frame as focus-active when focus is managed externally. |
| `Invalid` | `bool` | `false` | `set` | `configuration` | Highlights the frame border with the danger semantic token. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Marks the frame as read-only (suppresses hover border emphasis). |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Control height preset (Small 36px, Medium 44px, Large 50px). |
| `Variant` | `FieldVariant` | `FieldVariant.Outline` | `set` | `configuration` | Visual chrome variant (Outline or Ghost). |
| `Prefix` | `Node?` | `null` | `set` | `slot` | Optional content rendered before the main editor (icon, currency, country trigger). |
| `Suffix` | `Node?` | `null` | `set` | `slot` | Optional content rendered after the main editor (clear, reveal, unit, chevron). |
| `OnPointerDown` | `Action<PointerEvent>?` | `null` | `set` | `callback` | Optional pointer-down handler on the frame container. |
| `Children` | `NodeList?` | `null` | `set` | `shared` | Main editor content inside the frame. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the frame. |
| `Ref` | `Ref<Element>?` | `null` | `set` | `shared` | Optional element ref forwarded to the frame container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

#### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

#### `FieldVariant` (enum)

Chrome of a select-like field's trigger.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Outline` | `` | `0` |  |
| `Ghost` | `` | `1` |  |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ControlSize` (enum)

Arc control sizes (ControlSizeSM / MD / LG): 36 / 44 / 50 px default, 28 / 34 / 40 px compact.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `Large` | `` | `2` |  |

### `FieldLabelPlacement` (enum)

Placement of a Field label relative to its editor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Top` | `` | `0` | Label sits above the editor (default). |
| `Left` | `` | `1` | Label sits in a column to the left of the editor, with description and error below the editor. |

## Implementation notes

Arc field layout around any editor: a visible (or screen-reader-only) Label, the editor content, and helper Description / ErrorMessage rows. A non-empty ErrorMessage automatically marks the field as invalid.

Use Field to provide consistent spacing, required indicators, descriptions, and validation alerts around any custom editor. Wrap bare inputs inside FieldFrame when you need leading/trailing affixes.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- Arc field layout around any editor: a visible (or screen-reader-only) Label, the editor content, and helper Description / ErrorMessage rows.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Playground

Arc Field and FieldFrame pair an accessible label, required marker, prefix/suffix frame slots, helper copy, and validation alerts.

````csharp
new Field
{
    Label = "Workspace slug",
    Required = true,
    Description = "Used in your team's public URL.",
    Children =
    [
        new FieldFrame
        {
            Prefix = new Span("https://"),
            Suffix = new Span(".awaui.dev"),
            Children = [new AwAUI.UI.Input { Placeholder = "studio-core" }],
        },
    ],
};
````

### Horizontal label alignment

Set LabelPlacement to Left with a shared LabelWidth for compact inspector and settings forms.

````csharp
new Field
{
    Label = "Billing email",
    LabelPlacement = FieldLabelPlacement.Left,
    LabelWidth = 116,
    Description = "Invoices and receipts go here.",
    Children = [new Input { DefaultValue = "finance@arclabs.dev" }],
};
````

### FieldFrame variants, sizes & states

FieldFrame supports Outline and Ghost variants, Small/Medium/Large heights, ReadOnly, Invalid, and Disabled styling.

````csharp
new FieldFrame
{
    Variant = FieldVariant.Ghost,
    Size = ControlSize.Medium,
    ReadOnly = true,
    Children = [new AwAUI.UI.Input { DefaultValue = "arc_live_98f2e4", ReadOnly = true }],
};
````

## Related

- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.
- [Password strength](https://awaui.com/arc/components/password-strength.md): Four-segment strength meter that scores complexity live with semantic status colors.

## Source and validation

- `src/AwA.Arc.Primitives/TextFields/Field.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
