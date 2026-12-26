# Lookup

> Multi-column dropdown and modal table picker with code/name/mnemonic search, pagination, recent items, favorites and quick-create.

## Identity

- Kind: `component`
- Section / category: `Components` / `Selects`
- Class: `AwA.Arc.Lookup`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/lookup
- Canonical markdown: https://awaui.com/arc/components/lookup.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need multi-column dropdown and modal table picker with code/name/mnemonic search, pagination, recent items, favorites and quick-create.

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
new Lookup
{
    Items = items,
    Columns =
    [
        new("code", "Code", Width: "100px"),
        new("name", "Name"),
        new("region", "Region", Width: "96px"),
    ],
    PageSize = 5,
    MnemonicMatcher = (item, q) =>
        item.Mnemonic?.Contains(q, StringComparison.OrdinalIgnoreCase) == true,
    OnQuickCreate = q => CreateBranch(q),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowExpandToModal` | `bool` | `true` | `set` | `configuration` | When in Dropdown mode, shows a button allowing the user to expand the picker into a Modal dialog. |
| `DebounceMs` | `int` | `150` | `set` | `configuration` | Debounce delay in milliseconds for async searches (default 150ms; 0 runs immediately). |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Default selected item key when uncontrolled (Single mode). |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables user interaction and applies the component's disabled visual semantics. |
| `EmptyText` | `string` | `"No matching records."` | `set` | `configuration` | Text value controlling the component's empty text content. |
| `IsClearable` | `bool` | `true` | `set` | `configuration` | Shows clear button when a selection exists. |
| `MaxRecentItems` | `int` | `5` | `set` | `configuration` | Maximum number of recent items tracked (default 5). |
| `MaxVisibleChips` | `int` | `2` | `set` | `configuration` | Maximum chips shown in Multiple mode trigger before folding into "+N". |
| `ModalTitle` | `string` | `"Select Record"` | `set` | `configuration` | Text value controlling the component's modal title content. |
| `Mode` | `LookupMode` | `Dropdown` | `set` | `configuration` | Dropdown popover table or Modal picker with draft confirmation. |
| `PageSize` | `int` | `10` | `set` | `configuration` | Rows per page for local or remote pagination. |
| `Placeholder` | `string` | `"Select record..."` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `QuickCreateLabel` | `string` | `"Create new"` | `set` | `configuration` | Optional quick-create button label (displayed when OnQuickCreate is set). |
| `SearchPlaceholder` | `string` | `"Search code, name, mnemonic..."` | `set` | `configuration` | Placeholder text displayed in the search input. |
| `SelectionMode` | `LookupSelectionMode` | `Single` | `set` | `configuration` | Single or Multiple selection mode. |
| `ShowFavorites` | `bool` | `true` | `set` | `configuration` | Shows star toggles and the Favorites filter tab (default true). |
| `ShowRecent` | `bool` | `true` | `set` | `configuration` | Shows the Recent filter tab (default true). |
| `Size` | `ControlSize` | `ControlSize.Medium` | `set` | `configuration` | Selects the component size and spacing scale. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled selected item key (Single mode). |
| `Columns` | `IReadOnlyList<LookupColumn>?` | `Code/Name/Mnemonic` | `set` | `data` | Table columns rendered inside the dropdown or modal grid. |
| `DefaultFavoriteKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial favorite item keys when uncontrolled. |
| `DefaultRecentKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial recent item keys when uncontrolled. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Default selected keys when uncontrolled (Multiple mode). |
| `FavoriteKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled favorite item keys. |
| `Items` | `IReadOnlyList<LookupItem>` | `[]` | `set` | `data` | Local item collection for filtering, recents, and favorites. |
| `RecentKeys` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled recent item keys. |
| `Values` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled selected keys (Multiple mode). |
| `FavoriteKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Callback invoked when favorite items toggle. |
| `ItemSelected` | `Action<LookupItem>?` | `null` | `set` | `callback` | Callback invoked with the selected LookupItem (or null when cleared) in Single mode. |
| `LoadAsync` | `LookupAsyncLoader?` | `null` | `set` | `callback` | Optional debounced, cancellable async query handler. |
| `MnemonicMatcher` | `Func<LookupItem, string, bool>?` | `null` | `set` | `callback` | Custom initial/pinyin matching predicate. |
| `OnQuickCreate` | `Action<string>?` | `null` | `set` | `callback` | Optional quick-create callback receiving the search query. |
| `OnReady` | `Action<Lookup>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `QuickCreateSlot` | `Func<string, Node>?` | `null` | `set` | `callback` | Optional custom quick-create node factory receiving the current search query. |
| `RecentKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Callback invoked when recent items update. |
| `ValueChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when single selection changes. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Callback invoked when multi-selection changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSurface` | `LookupMode` | `not extracted` | `get` | `read-only` | Read-only active surface state exposed by the component. |
| `IsLoading` | `bool` | `not extracted` | `get` | `read-only` | Shows the component's loading state and suppresses normal activation while loading. |
| `IsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is open state exposed by the component. |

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

### `LookupColumn` (record)

Column definition for the multi-column table inside Lookup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Header` | `string` | `` | Text data supplied by the consuming application. |
| `Width` | `string?` | `` | Text data supplied by the consuming application. |
| `AlignEnd` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ValueAccessor` | `Func<LookupItem, string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `LookupItem` (record)

Reflection-free row item model for Lookup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Code` | `string` | `` | Text data supplied by the consuming application. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mnemonic` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Fields` | `IReadOnlyDictionary<string, string>?` | `` | Collection data supplied by the consuming application. |

### `LookupMode` (enum)

Presentation surface mode for Lookup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Dropdown` | `` | `0` | Anchored multi-column dropdown table. |
| `Modal` | `` | `1` | Centered modal dialog with multi-column table picker. |

### `LookupSelectionMode` (enum)

Selection cardinality for Lookup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Single` | `` | `0` |  |
| `Multiple` | `` | `1` |  |

## Implementation notes

Reusable multi-column lookup control supporting both dropdown and modal table pickers, search across code/name/mnemonic (with custom pinyin/initial matcher callback), debounced cancellable async loading, local and remote pagination, single/multi-select, recent items, favorites toggle, optional quick-create action/slot, and full keyboard/ARIA support.

## Accessibility and interaction

- Reusable multi-column lookup control supporting both dropdown and modal table pickers, search across code/name/mnemonic (with custom pinyin/initial matcher callback), debounced cancellable async loading, local and remote pagination, single/multi-select, recent items, favorites toggle, optional quick-create action/slot, and full keyboard/ARIA support.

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

### Dropdown multi-column lookup

Search by code, name, or mnemonic initials with pagination, recents, favorites, and quick-create.

````csharp
new Lookup
{
    Items = items,
    Columns =
    [
        new("code", "Code", Width: "100px"),
        new("name", "Name"),
        new("region", "Region", Width: "96px"),
    ],
    PageSize = 5,
    MnemonicMatcher = (item, q) =>
        item.Mnemonic?.Contains(q, StringComparison.OrdinalIgnoreCase) == true,
    OnQuickCreate = q => CreateBranch(q),
};
````

### Modal multi-select

Open a modal picker that drafts multi-selection until explicitly confirmed.

````csharp
new Lookup
{
    Mode = LookupMode.Modal,
    SelectionMode = LookupSelectionMode.Multiple,
    Items = items,
    DefaultValues = ["bj", "sh"],
};
````

## Related

- [Select](https://awaui.com/arc/components/select.md): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](https://awaui.com/arc/components/combobox.md): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](https://awaui.com/arc/components/chip-group.md): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](https://awaui.com/arc/components/multi-select.md): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](https://awaui.com/arc/components/tree-select.md): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source and validation

- `src/AwA.Arc.Primitives/Selects/Lookup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
