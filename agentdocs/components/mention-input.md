# Mention input

> Multi-line composer with @people and #channel suggestion popovers and structured MentionValue.

## Identity

- Kind: `component`
- Section / category: `Components` / `Text fields`
- Class: `AwA.Arc.MentionInput`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/mention-input
- Canonical markdown: https://awaui.com/arc/components/mention-input.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/mention-input (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-line composer with @people and #channel suggestion popovers and structured MentionValue.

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
new MentionInput
{
    People = teamMembers,
    Channels = workspaceChannels,
    Value = mentionValue,
    ValueChanged = v => mentionValue = v,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultValue` | `MentionValue?` | `null` | `set` | `configuration` | Initial value when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables editing. |
| `IsSubmitOnEnter` | `bool` | `false` | `set` | `configuration` | Submits on Enter (Shift+Enter inserts newline). |
| `MaxLines` | `int` | `6` | `set` | `configuration` | Maximum lines before scrolling (default 6). |
| `MaxSuggestions` | `int` | `6` | `set` | `configuration` | Maximum number of suggestions listed in the popup (default 6). |
| `MinLines` | `int` | `2` | `set` | `configuration` | Minimum lines (default 2). |
| `Placeholder` | `string` | `"Write a message... type @ to mention or # for channels"` | `set` | `configuration` | Placeholder hint. |
| `Value` | `MentionValue?` | `null` | `set` | `configuration` | Controlled mention value (plain text + structured mention spans). |
| `Channels` | `IReadOnlyList<MentionChannel>` | `[]` | `set` | `data` | Channels suggested after typing #. |
| `People` | `IReadOnlyList<MentionPerson>` | `[]` | `set` | `data` | People suggested after typing @. |
| `OnMentionAdded` | `Action<Mention>?` | `null` | `set` | `callback` | Callback invoked when a mention suggestion is inserted. |
| `OnSubmit` | `Action<MentionValue>?` | `null` | `set` | `callback` | Callback invoked when Enter submits (when IsSubmitOnEnter is true). |
| `ValueChanged` | `Action<MentionValue>?` | `null` | `set` | `callback` | Callback invoked whenever the text or mentions change. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `Mention` (record)

A structured mention inside Text.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `MentionKind` | `` | Structured data supplied by the consuming application. |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

### `MentionChannel` (record)

Channel offered after typing `#` in MentionInput.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Description` | `string?` | `` | Human-readable descriptive text. |

### `MentionKind` (enum)

Mention target kind: person (`@`) or channel (`#`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Person` | `` | `0` |  |
| `Channel` | `` | `1` |  |

### `MentionPerson` (record)

Person offered after typing `@` in MentionInput.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Role` | `string?` | `` | Text data supplied by the consuming application. |

### `MentionValue` (class)

Immutable value of MentionInput combining plain text with structured mention spans.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Mentions` | `IReadOnlyList<Mention>` | `` | Collection data supplied by the consuming application. |

## Implementation notes

Arc mention input: multi-line composer built on TokenTextEditor supporting `@` people and `#` channel mentions with live filtered suggestion popovers, keyboard navigation, and structured MentionValue output.

## Accessibility and interaction

- Arc mention input: multi-line composer built on TokenTextEditor supporting `@` people and `#` channel mentions with live filtered suggestion popovers, keyboard navigation, and structured MentionValue output.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Incident reply composer & structured Mentions

Type @ for people or # for channels. The inspector beneath mirrors every structured Mention span in real time.

````csharp
new MentionInput
{
    People = teamMembers,
    Channels = workspaceChannels,
    Value = mentionValue,
    ValueChanged = v => mentionValue = v,
};
````

### Submit on Enter chat thread

Enable IsSubmitOnEnter = true to build an instant chat composer with Shift+Enter newlines.

````csharp
new MentionInput
{
    IsSubmitOnEnter = true,
    MinLines = 1,
    MaxLines = 4,
    People = teamMembers,
    Channels = workspaceChannels,
    OnSubmit = val => PostComment(val),
};
````

### Disabled state

Lock threads while preserving prefilled mention tokens.

````csharp
new MentionInput { Disabled = true, DefaultValue = lockedMentionValue };
````

## Related

- [Field & frame](https://awaui.com/arc/components/field.md): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](https://awaui.com/arc/components/form-field.md): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](https://awaui.com/arc/components/input.md): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](https://awaui.com/arc/components/textarea.md): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](https://awaui.com/arc/components/password-field.md): Masked credential input with an inline show/hide eye toggle.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/MentionInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
