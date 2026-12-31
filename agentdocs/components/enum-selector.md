# Enum selector

> AOT-safe enum radio and [Flags] bitmask three-state checkbox selector.

## Identity

- Kind: `component`
- Section / category: `Components` / `Toggles`
- Class: `AwA.Arc.EnumSelector`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/enum-selector
- Canonical markdown: https://awaui.com/arc/components/enum-selector.md
- Generated from AwA.Arc `0.4.0`
- React Arc design counterpart: https://uiarc.dev/components/enum-selector (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need AOT-safe enum radio and [Flags] bitmask three-state checkbox selector.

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
new EnumSelector<Track1Priority>
{
    Header = "Issue priority",
    Value = priority,
    ValueChanged = v => priority = v,
};

new EnumSelector<Track1DemoPermissions>
{
    Header = "Token scopes ([Flags])",
    Value = perms,
    ValueChanged = v => perms = v,
    Columns = 2,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Columns` | `int` | `1` | `set` | `configuration` | Number of columns in the option grid. |
| `DefaultBits` | `ulong` | `0` | `set` | `configuration` | Initial bitmask / ordinal value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables all enum options. |
| `DisplayMode` | `EnumSelectorDisplayMode` | `Auto` | `set` | `configuration` | Auto (Radio for plain, Check for Flags), Radio, or Check. |
| `IsFlags` | `bool` | `false` | `set` | `configuration` | Whether the represented enum has `[Flags]` bitmask semantics. |
| `SelectedBits` | `ulong?` | `null` | `set` | `configuration` | Controlled selected bitmask / ordinal value. |
| `Options` | `IReadOnlyList<EnumSelectorOption>` | `[]` | `set` | `data` | Options representing enum members. |
| `Header` | `string?` | `null` | `set` | `slot` | Optional heading displayed above the options. |
| `SelectedBitsChanged` | `Action<ulong>?` | `null` | `set` | `callback` | Callback invoked when the selected bitmask / ordinal value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `EnumSelectorDisplayMode` (enum)

How an EnumSelector{TEnum} or EnumSelector presents its options.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Radio buttons for a plain enum; checkboxes for a `[Flags]` enum. |
| `Radio` | `` | `1` | Radio buttons (single choice, including composite members of a `[Flags]` enum). |
| `Check` | `` | `2` | Checkboxes (bitmask combination for `[Flags]` enums; mutually exclusive check for plain enums). |

### `EnumSelectorOption` (record)

Descriptor for an option displayed inside EnumSelector.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `BitValue` | `ulong` | `` | Numeric value supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

AOT-safe generic enum selector: renders radio options for plain enums and bitmask three-state checkboxes for `[Flags]` enums (composite members show an indeterminate dash when partially set, and zero members clear all bits).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- AOT-safe generic enum selector: renders radio options for plain enums and bitmask three-state checkboxes for `[Flags]` enums (composite members show an indeterminate dash when partially set, and zero members clear all bits).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Plain enum & [Flags] bitmask

AOT-safe EnumSelector renders radio choices for plain enums and combining three-state checkboxes for [Flags] bitmask enums.

````csharp
new EnumSelector<Track1Priority>
{
    Header = "Issue priority",
    Value = priority,
    ValueChanged = v => priority = v,
};

new EnumSelector<Track1DemoPermissions>
{
    Header = "Token scopes ([Flags])",
    Value = perms,
    ValueChanged = v => perms = v,
    Columns = 2,
};
````

### Display modes & custom labels

Override DisplayMode between Auto, Radio, and Check, or supply a LabelFormatter for friendly copy.

````csharp
new EnumSelector<Track1Priority>
{
    Header = "Custom formatted labels",
    LabelFormatter = p => $"P{(int)p} · {p}",
};
````

### Multi-column grid & disabled state

Arrange dense options across Columns = 2 or 3, or lock selections with Disabled.

````csharp
new EnumSelector<ControlSize> { Header = "Density", Columns = 3 };
new EnumSelector<Track1DemoPermissions> { Header = "Locked", Disabled = true };
````

## Related

- [Switch](https://awaui.com/arc/components/switch.md): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.
- [Eclipse toggle](https://awaui.com/arc/components/eclipse-toggle.md): Cinematic solar-eclipse dark/light toggle with a 3D cratered moon sphere, recessed porcelain track, volumetric corona, and bidirectional swirling spiral particle vortex.
- [Checkbox](https://awaui.com/arc/components/checkbox.md): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Radio group](https://awaui.com/arc/components/radio-group.md): Mutually exclusive option list with crisp accent indicator dots.
- [Radio cards](https://awaui.com/arc/components/radio-cards.md): Rich selectable option cards with titles, descriptions, badges and active accent rings.

## Source and validation

- `src/AwA.Arc.Primitives/Toggles/EnumSelector.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
