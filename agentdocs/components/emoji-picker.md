# Emoji picker

> Searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents and live preview footer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Pickers`
- Class: `AwA.Arc.Pro.EmojiPicker`
- Install package: `AwAUI.Arc.Pro`
- Gallery: https://awaui.com/arc/core/emoji-picker
- Canonical markdown: https://awaui.com/arc/components/emoji-picker.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/emoji-picker (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need searchable 9-column emoji grid with 6 skin-tone modifiers, category tabs, recents and live preview footer.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Pro;

new EmojiPicker
{
    InitialRecent = ["🚀", "✨", "👍", "🔥", "🎉", "✅"],
    OnEmojiSelected = info => InsertEmoji(info.Emoji),
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
@using AwA.Arc.Pro

<EmojiPicker
    InitialRecent="@recents"
    OnEmojiSelected="info => InsertEmoji(info.Emoji)" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `IsPreviewVisible` | `bool` | `true` | `set` | `configuration` | Shows or hides the 40px hover preview footer. |
| `IsSearchVisible` | `bool` | `true` | `set` | `configuration` | Shows or hides the search field and skin-tone selector row. |
| `Labels` | `EmojiPickerLabels` | `EmojiPickerLabels.Default` | `set` | `configuration` | Customizable labels for search, category titles, skin tones, empty state, and preview hint. |
| `MaxEmojiVersion` | `double` | `15.0` | `set` | `configuration` | Excludes emoji and skin-tone variants newer than this Unicode version. |
| `MaxRecent` | `int` | `24` | `set` | `configuration` | LRU recent cap; set to 0 to hide the Recently used section. |
| `SearchPlaceholder` | `string` | `"Search emoji..."` | `set` | `configuration` | Placeholder text inside the search field. |
| `SearchText` | `string?` | `null` | `set` | `configuration` | Optional controlled/initial search query. |
| `SkinTone` | `EmojiSkinTone` | `Default` | `set` | `configuration` | Active Fitzpatrick skin tone applied to all tone-supporting emoji including ZWJ/VS16 sequences. |
| `Entries` | `IReadOnlyList<EmojiEntry>?` | `Unicode 16.0 (1,905)` | `set` | `data` | Custom emoji dataset; defaults to the full official Unicode 16.0 + CLDR English catalog. |
| `InitialRecent` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Optional initial recently-used emoji list (base or toned glyphs). |
| `OnEmojiSelected` | `Action<EmojiSelectedInfo>?` | `null` | `set` | `callback` | Raised with rich selection metadata (toned emoji, base emoji, name, category, entry). |
| `OnRecentChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Raised when the LRU recent list updates after picking an emoji. |
| `OnSearchTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Raised whenever the search query changes. |
| `OnSelect` | `Action<string, EmojiEntry>?` | `null` | `set` | `callback` | Raised with the tone-adjusted glyph and descriptor when an emoji is picked. |
| `OnSkinToneChanged` | `Action<EmojiSkinTone>?` | `null` | `set` | `callback` | Raised when the user switches skin tone. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS classes merged onto the outer panel. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCategory` | `EmojiCategory` | `not extracted` | `get` | `read-only` | Read-only active category state exposed by the component. |
| `CurrentSkinTone` | `EmojiSkinTone` | `not extracted` | `get` | `read-only` | Read-only current skin tone state exposed by the component. |
| `Recent` | `IReadOnlyList<string>` | `not extracted` | `get` | `read-only` | Read-only recent state exposed by the component. |
| `RenderedCellCount` | `int` | `not extracted` | `get` | `read-only` | Number of emoji cells currently materialized in the viewport DOM window. |
| `RenderedRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only rendered row count state exposed by the component. |
| `TotalEmojiCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total emoji count state exposed by the component. |
| `TotalRowCount` | `int` | `not extracted` | `get` | `read-only` | Read-only total row count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `EmojiCategory` (enum)

Sections of an EmojiPicker: recently used, then the nine official Unicode emoji groups in CLDR order, plus Gestures preserved for backward compatibility with custom EmojiEntry catalogs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Recent` | `` | `0` | The emoji picked most recently. |
| `Smileys` | `` | `1` |  |
| `People` | `` | `2` |  |
| `Nature` | `` | `3` |  |
| `Food` | `` | `4` |  |
| `Travel` | `` | `5` |  |
| `Activities` | `` | `6` |  |
| `Objects` | `` | `7` |  |
| `Symbols` | `` | `8` |  |
| `Flags` | `` | `9` |  |
| `Gestures` | `` | `10` | Backward-compatible category preserved for custom EmojiEntry catalogs. |

### `EmojiEntry` (record)

Single emoji descriptor with searchable keywords and optional skin-tone support.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Glyph` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Category` | `EmojiCategory` | `` | Display title of each category section. |
| `Keywords` | `string` | `` | Text data supplied by the consuming application. |
| `SupportsSkinTone` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `EmojiPickerLabels` (class)

Every word an EmojiPicker shows or announces, in English by default. Replace the whole object to translate or reword the UI.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Search` | `string` | `` | The search field's placeholder and accessible label. |
| `SearchResults` | `string` | `` | The title of the search results section. |
| `NoResults` | `string` | `` | Empty state text when no emoji match the query. |
| `ResultCount` | `Func<int, string>` | `` | Match count announcement for screen readers, e.g. "12 emoji found". |
| `Categories` | `string` | `` | Accessible name of the category strip. |
| `Grid` | `string` | `` | Accessible name of the emoji grid. |
| `Category` | `Func<EmojiCategory, string>` | `` | Display title of each category section. |
| `SkinTone` | `string` | `` | Accessible label for the skin tone button. |
| `Tone` | `Func<EmojiSkinTone, string>` | `` | Display name of each Fitzpatrick skin tone. |
| `PreviewHint` | `string` | `` | Preview footer hint when no emoji is active. |
| `Position` | `Func<int, int, string>` | `` | Position text for screen readers, e.g. "3 of 168". |

### `EmojiSelectedInfo` (record)

Rich selection payload raised by OnEmojiSelected.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Emoji` | `string` | `` | Text data supplied by the consuming application. |
| `BaseEmoji` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Category` | `EmojiCategory` | `` | Display title of each category section. |
| `Entry` | `EmojiEntry` | `` | Structured data supplied by the consuming application. |

### `EmojiSkinTone` (enum)

The Fitzpatrick skin tone an EmojiPicker applies to tone-supporting emoji.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | The default (yellow) form. |
| `Light` | `` | `1` |  |
| `MediumLight` | `` | `2` |  |
| `Medium` | `` | `3` |  |
| `MediumDark` | `` | `4` |  |
| `Dark` | `` | `5` |  |

## Implementation notes

Arc Pro emoji picker matching official TKCode.Arc geometry and behavior 1:1: 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 &amp; version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.

## Accessibility and interaction

- Arc Pro emoji picker matching official TKCode.Arc geometry and behavior 1:1: 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 &amp; version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.

## Motion

- Arc Pro emoji picker matching official TKCode.Arc geometry and behavior 1:1: 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 &amp; version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.

## Responsive and platform behavior

- Arc Pro emoji picker matching official TKCode.Arc geometry and behavior 1:1: 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 &amp; version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.

## Performance

- Arc Pro emoji picker matching official TKCode.Arc geometry and behavior 1:1: 352px raised panel, full Unicode 16.0 + CLDR English dataset (1,905 emoji across 9 groups), virtualized 9-column × 36px cell grid (288px viewport rendering only visible rows + 2 overscan rows), pinned sticky section headers with push-off motion, instant inverted-index search, 6-tone Fitzpatrick selector with ZWJ/VS16 &amp; version-aware composition, gliding spring category tabs, LRU recent picks, full keyboard grid navigation, and isolated 40px hover preview footer.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Chat composer

Full Unicode 16.0 emoji picker embedded inside a live team message composer. Features 352px panel geometry, virtualized 9×36px cell grid, sticky section headers, gliding spring category indicator, 6 Fitzpatrick skin tones, LRU recents, and an isolated 40px hover preview footer.

````csharp
using AwA.Arc.Pro;

new EmojiPicker
{
    InitialRecent = ["🚀", "✨", "👍", "🔥", "🎉", "✅"],
    OnEmojiSelected = info => InsertEmoji(info.Emoji),
};
````

`.awaui` form:

````xml
@using AwA.Arc.Pro

<EmojiPicker
    InitialRecent="@recents"
    OnEmojiSelected="info => InsertEmoji(info.Emoji)" />
````

### Interactive playground & version gating

Tune MaxEmojiVersion (13.0 through 16.0), SkinTone, MaxRecent, search bar, and preview footer visibility live. Notice how version gating filters both newer emoji (e.g. 🫠 Melting face in 14.0) and newer tone forms (e.g. 🤝 Handshake tones in 14.0).

````csharp
new EmojiPicker
{
    SkinTone = EmojiSkinTone.Medium,
    MaxEmojiVersion = 15.0,
    MaxRecent = 24,
    IsSearchVisible = true,
    IsPreviewVisible = true,
    OnSkinToneChanged = tone => _tone = tone,
    OnEmojiSelected = info => HandlePick(info),
};
````

`.awaui` form:

````xml
<EmojiPicker
    SkinTone="EmojiSkinTone.Medium"
    MaxEmojiVersion="15.0"
    MaxRecent="24"
    IsSearchVisible="true"
    IsPreviewVisible="true" />
````

### Custom catalog & localized labels

Supply a curated Entries list alongside custom EmojiPickerLabels to tailor the picker for reaction bars, issue trackers, or localized interfaces.

````csharp
new EmojiPicker
{
    Entries = customReactions,
    Labels = new EmojiPickerLabels
    {
        Search = "Filter reactions...",
        PreviewHint = "Hover a reaction",
        NoResults = "No matching reaction",
    },
    MaxRecent = 9,
};
````

`.awaui` form:

````xml
<EmojiPicker Entries="@customReactions" Labels="@customLabels" MaxRecent="9" />
````

## Related

- [Calendar](https://awaui.com/arc/components/calendar.md): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](https://awaui.com/arc/components/date-picker.md): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](https://awaui.com/arc/components/date-range-picker.md): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](https://awaui.com/arc/components/date-period-picker.md): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](https://awaui.com/arc/components/time-picker.md): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Source and validation

- `src/AwA.Arc.Pro/Pickers/EmojiPicker.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
