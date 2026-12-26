# Phone input

> International phone input with searchable country picker, national formatting and E.164 output.

## Identity

- Kind: `component`
- Section / category: `Components` / `Special inputs`
- Class: `AwA.Arc.PhoneInput`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/phone-input
- Canonical markdown: https://awaui.com/arc/components/phone-input.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/phone-input (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need international phone input with searchable country picker, national formatting and E.164 output.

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
new PhoneInput
{
    Label = "Phone number",
    DefaultCountry = "US",
    DefaultValue = "+14155550132",
    OnValueChanged = info => HandlePhone(info),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc

<PhoneInput
    Label="Phone number"
    DefaultCountry="US"
    DefaultValue="+14155550132"
    OnValueChanged="info => HandlePhone(info)" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllCountriesLabel` | `string` | `"All countries"` | `set` | `configuration` | Header label for the full country list when a Suggested group is shown. |
| `ClearNumberLabel` | `string` | `"Clear phone number"` | `set` | `configuration` | Accessible name of the phone number clear button. |
| `ClearSearchLabel` | `string` | `"Clear search"` | `set` | `configuration` | Accessible name of the search clear button. |
| `CloseListLabel` | `string` | `"Close country list"` | `set` | `configuration` | Accessible name of the close-picker chevron button. |
| `Country` | `string?` | `null` | `set` | `configuration` | Controlled ISO 3166-1 alpha-2 country code (default "US"). |
| `DefaultCountry` | `string` | `"US"` | `set` | `configuration` | Initial country ISO code when uncontrolled. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial E.164 phone number when uncontrolled. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional helper description. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction. |
| `ErrorMessage` | `string?` | `null` | `set` | `configuration` | Explicit error message overriding built-in validation. |
| `IsRequired` | `bool` | `false` | `set` | `configuration` | Marks the input as required for forms and assistive technology. |
| `IsValidationEnabled` | `bool` | `true` | `set` | `configuration` | Enables built-in country length validation after blur. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional visible field label. |
| `ListLabel` | `string` | `"Countries"` | `set` | `configuration` | Accessible name of the country listbox. |
| `NoMatchesTextFormat` | `string` | `"No countries match “{0}”"` | `set` | `configuration` | Empty search message format; `{0}` is the trimmed query. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents editing while keeping the value selectable and readable. |
| `SearchLabel` | `string` | `"Search countries or calling codes"` | `set` | `configuration` | Accessible name of the picker's search input. |
| `SearchPlaceholder` | `string` | `"Country or code"` | `set` | `configuration` | Placeholder of the picker's search input. |
| `ShowClearButton` | `bool` | `true` | `set` | `configuration` | Shows a clear button inside the field when digits are present. |
| `ShowFormatGuide` | `bool` | `true` | `set` | `configuration` | Displays the faint live typing guide in the country's expected format. |
| `Size` | `ControlSize` | `Medium` | `set` | `configuration` | Control height preset (Small, Medium, Large). |
| `SuggestedLabel` | `string` | `"Suggested"` | `set` | `configuration` | Header label for the preferred countries group. |
| `ValidationTextFormat` | `string` | `"Numbers in {0} have {1} digits"` | `set` | `configuration` | Built-in validation message format; `{0}` is country name, `{1}` is expected lengths. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled E.164 phone number (e.g. "+14155550132"). |
| `Countries` | `IReadOnlyList<string>?` | `null (all 210+)` | `set` | `data` | Optional ISO allow-list limiting the countries shown in the picker. |
| `PreferredCountries` | `IReadOnlyList<string>?` | `["US","CA","GB"]` | `set` | `data` | Pinned at the top under Suggested; pass an empty array to hide Suggested. |
| `CountryChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the selected country changes via picker or auto-detection. |
| `OnValueChanged` | `Action<PhoneInputValueChangedInfo>?` | `null` | `set` | `callback` | Rich change callback with OldValue, NewValue, Country, Formatted, Status, and IsValid. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the normalized E.164 value changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveOptionIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only active option index state exposed by the component. |
| `CurrentStatus` | `PhoneNumberStatus` | `not extracted` | `get` | `read-only` | Read-only current status state exposed by the component. |
| `FilteredCountryCount` | `int` | `not extracted` | `get` | `read-only` | Read-only filtered country count state exposed by the component. |
| `IsPickerOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is picker open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `RenderedOptionCount` | `int` | `not extracted` | `get` | `read-only` | Read-only rendered option count state exposed by the component. |
| `SelectedCountry` | `PhoneCountry` | `not extracted` | `get` | `read-only` | Read-only selected country state exposed by the component. |
| `TotalCountryCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total country count state exposed by the component. |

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

### `PhoneCountry` (class)

Country entry for PhoneInput. Patterns format the national significant number (no trunk prefix): `#` is a digit, anything else is a separator. Valid lengths are the digit capacities of Patterns.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Iso` | `string` | `` | ISO 3166-1 alpha-2 code, such as "US". |
| `Name` | `string` | `` | English country name, such as "United States". |
| `Dial` | `string` | `` | Calling code without the plus, such as "44". |
| `Patterns` | `IReadOnlyList<string>` | `` | National formats from shortest to longest. `#` is a digit, anything else is a separator. |
| `Example` | `string` | `` | Realistic national number used for placeholder and typing guide. |
| `Trunk` | `string` | `` | National trunk prefix people may type before the number (e.g. "0"); empty for none. |
| `AreaCodes` | `IReadOnlyList<string>?` | `` | Area codes that disambiguate this country when several share a calling code (e.g. Canada inside +1). |
| `Flag` | `string` | `` | Regional indicator flag glyph for Iso. |
| `Lengths` | `IReadOnlyList<int>` | `` | Collection data supplied by the consuming application. |
| `MinLength` | `int` | `` | Shortest valid national length. |
| `MaxLength` | `int` | `` | Longest valid national length. |

### `PhoneInputValueChangedInfo` (record)

Rich change payload emitted by OnValueChanged: previous and new E.164 values, selected country, formatted national display string, validation status, and IsValid.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldValue` | `string` | `` | Text data supplied by the consuming application. |
| `NewValue` | `string` | `` | Text data supplied by the consuming application. |
| `Country` | `PhoneCountry` | `` | Structured data supplied by the consuming application. |
| `Formatted` | `string` | `` | Text data supplied by the consuming application. |
| `Status` | `PhoneNumberStatus` | `` | Structured data supplied by the consuming application. |
| `IsValid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `PhoneNumberStatus` (enum)

Validation status of a national phone number against its country's expected lengths.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Empty` | `` | `0` | No national digits (a typed trunk prefix alone is still empty). |
| `Incomplete` | `` | `1` | Fewer digits than a valid length, or a length between two valid ones. |
| `Valid` | `` | `2` | A valid length for the country. |
| `TooLong` | `` | `3` | More digits than the longest valid length. |

## Implementation notes

Arc phone input: international phone number field with a virtualized searchable country picker (210+ countries with precomputed search index), live as-you-type national formatting, faint format guide overlay, E.164 output, automatic international number detection (including +1 Canada area codes and trunk-zero stripping), clear button, length validation, and Light/Dark + Full/Reduced/Off motion compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Arc phone input: international phone number field with a virtualized searchable country picker (210+ countries with precomputed search index), live as-you-type national formatting, faint format guide overlay, E.164 output, automatic international number detection (including +1 Canada area codes and trunk-zero stripping), clear button, length validation, and Light/Dark + Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Arc phone input: international phone number field with a virtualized searchable country picker (210+ countries with precomputed search index), live as-you-type national formatting, faint format guide overlay, E.164 output, automatic international number detection (including +1 Canada area codes and trunk-zero stripping), clear button, length validation, and Light/Dark + Full/Reduced/Off motion compliance.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Interactive playground

210+ country catalog with precomputed search index, virtualized picker listbox, live faint typing guide, as-you-type national formatting, and E.164 normalization. Type "+" in the number field to jump straight into calling-code search.

````csharp
new PhoneInput
{
    Label = "Phone number",
    DefaultCountry = "US",
    DefaultValue = "+14155550132",
    OnValueChanged = info => HandlePhone(info),
};
````

`.awaui` form:

````xml
@using AwA.Arc

<PhoneInput
    Label="Phone number"
    DefaultCountry="US"
    DefaultValue="+14155550132"
    OnValueChanged="info => HandlePhone(info)" />
````

### International auto-detection & paste

Pasting numbers with "+" or "00" automatically selects the matching country (longest calling code wins, +1 disambiguates Canada by area code, and trunk zeros like "+44 (0)7911..." are stripped cleanly).

````csharp
var parsed = PhoneNumbers.Parse("+1 416 555 0148");
// parsed.Value.Country.Iso == "CA"
// parsed.Value.National == "4165550148"
````

`.awaui` form:

````xml
<PhoneInput
    Label="International number"
    DefaultCountry="US"
    Value="@e164"
    Country="@country" />
````

### Preferred countries & regional pools

Pin frequent regions at the top under Suggested via PreferredCountries, or restrict the picker to a focused regional subset via Countries.

````csharp
new PhoneInput
{
    Label = "APAC support desk",
    DefaultCountry = "JP",
    Countries = ["JP", "SG", "CN", "KR", "AU", "NZ"],
    PreferredCountries = ["JP", "SG", "CN"],
};
````

### Validation, error, read-only & disabled states

Built-in length validation reports country-specific digit counts after blur, explicit ErrorMessage overrides it, and ReadOnly / Disabled preserve verified numbers.

````csharp
new PhoneInput
{
    Label = "SMS recovery",
    DefaultCountry = "US",
    DefaultValue = "+1415",
    ErrorMessage = "Enter a complete 10-digit US number.",
};
````

## Related

- [Number field](https://awaui.com/arc/components/number-field.md): Numeric stepper with +/- buttons, min/max clamping and keyboard arrow stepping.
- [Quantity morph](https://awaui.com/arc/components/quantity-morph.md): Add button that grows into a quantity stepper while its plus stays under your finger: rolling digits, minus turns into remove, folds back to Add at zero and shakes off presses past the limit.
- [Tag input](https://awaui.com/arc/components/tag-input.md): Multi-value pill token editor with Enter/comma creation and Backspace removal.
- [Shortcut recorder](https://awaui.com/arc/components/shortcut-recorder.md): Captures keyboard modifier combinations and renders Arc Kbd keycap badges.
- [Money input](https://awaui.com/arc/components/money-input.md): Formatted ISO 4217 currency input with currency menu, quick-add chips and range validation.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/PhoneInput.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
