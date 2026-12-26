# Ribbon

> Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.Ribbon.Ribbon`
- Install package: `AwAUI.Arc.Ribbon`
- Gallery: https://awaui.com/arc/studio/ribbon
- Canonical markdown: https://awaui.com/arc/components/ribbon.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Ribbon
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Ribbon.ArcRibbonControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new Ribbon
{
    Tabs = tabs,
    ApplicationButtonLabel = "File",
    ShowQuickAccessToolBar = true,
    DefaultPinnedCommandIds = ["paste", "copy", "run"],
    AvailableWidth = 880,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ApplicationButtonIcon` | `SvgDocument?` | `null` | `set` | `configuration` | Optional icon displayed inside the Application / File button. |
| `ApplicationButtonKeyTip` | `string?` | `null` | `set` | `configuration` | Optional Office-style KeyTip badge displayed on the Application / File button (e.g. `"F"`). |
| `ApplicationButtonLabel` | `string?` | `null` | `set` | `configuration` | Optional leading application menu button label (e.g. File). |
| `AvailableWidth` | `double?` | `null` | `set` | `configuration` | Viewport width driving RibbonResponsiveLayout progressive collapse priorities. |
| `DefaultIsMinimized` | `bool` | `false` | `set` | `configuration` | Initial uncontrolled minimized state (default `false`). |
| `DefaultQuickAccessPlacement` | `RibbonQuickAccessPlacement` | `RibbonQuickAccessPlacement.Above` | `set` | `configuration` | Initial uncontrolled placement of the QuickAccessToolBar (default Above). |
| `DefaultSelectedIndex` | `int` | `0` | `set` | `configuration` | Initial uncontrolled selected tab index (default `0`). |
| `GroupSpacing` | `double` | `8` | `set` | `configuration` | Spacing between adjacent groups in logical pixels (default `8`). |
| `IsMinimized` | `bool?` | `null` | `set` | `configuration` | Collapses the command band down to the tab strip header. |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `null` | `set` | `configuration` | Optional custom layout metrics passed to RibbonResponsiveLayout. |
| `QuickAccessPlacement` | `RibbonQuickAccessPlacement?` | `null` | `set` | `configuration` | Controlled placement of the QuickAccessToolBar. |
| `SelectedIndex` | `int?` | `null` | `set` | `configuration` | Controlled selected tab index. |
| `SelectedTabId` | `string?` | `null` | `set` | `configuration` | Optional controlled selected tab identifier (takes precedence over SelectedIndex when set). |
| `ShowKeyTips` | `bool` | `false` | `set` | `configuration` | Shows Office-style KeyTip badges on commands when `true`. |
| `ShowQuickAccessToolBar` | `bool` | `true` | `set` | `configuration` | Displays the Quick Access Toolbar above or below the ribbon. |
| `ApplicationMenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `null` | `set` | `data` | Optional menu items opened in a dropdown when clicking the Application / File button. |
| `DefaultPinnedCommandIds` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Command IDs pinned into the Quick Access Toolbar. |
| `PinnedCommandIds` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled list of command IDs pinned to the Quick Access Toolbar. |
| `QuickAccessStaticItems` | `IReadOnlyList<RibbonCommandItem>?` | `null` | `set` | `data` | Optional always-visible commands rendered at the start of the Quick Access Toolbar. |
| `Tabs` | `IReadOnlyList<RibbonTab>` | `[]` | `set` | `data` | Standard and contextual tabs rendered in the tab strip. |
| `LeftContent` | `Node?` | `null` | `set` | `slot` | Optional custom content placed at the start of the tab row (after the Application button). |
| `RightContent` | `Node?` | `null` | `set` | `slot` | Optional custom content placed at the trailing end of the tab row (before the minimize toggle). |
| `OnApplicationButtonClick` | `Action?` | `null` | `set` | `callback` | Click handler invoked when the Application / File button is pressed. |
| `OnApplicationMenuSelect` | `Action<RibbonMenuItem>?` | `null` | `set` | `callback` | Callback invoked when an entry in ApplicationMenuItems is selected. |
| `OnIsMinimizedChange` | `Action<bool>?` | `null` | `set` | `callback` | Invoked whenever IsMinimized changes. |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `null` | `set` | `callback` | Invoked whenever any command across the ribbon, a collapsed group popup, or the Quick Access Toolbar runs. |
| `OnPinnedCommandIdsChange` | `Action<IReadOnlyList<string>>?` | `null` | `set` | `callback` | Invoked whenever commands are pinned or unpinned on the Quick Access Toolbar. |
| `OnQuickAccessPlacementChange` | `Action<RibbonQuickAccessPlacement>?` | `null` | `set` | `callback` | Invoked when the user switches the Quick Access Toolbar between Above and Below the ribbon. |
| `OnSelectedIndexChange` | `Action<int>?` | `null` | `set` | `callback` | Invoked whenever the selected tab index changes. |
| `OnSelectionChanged` | `Action<RibbonSelectionChangedEventArgs>?` | `null` | `set` | `callback` | Invoked whenever the selected tab changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the ribbon root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveKeyTipPrefix` | `string` | `not extracted` | `get` | `read-only` | Read-only active key tip prefix state exposed by the component. |
| `IsKeyTipModeActive` | `bool` | `not extracted` | `get` | `read-only` | Read-only is key tip mode active state exposed by the component. |
| `IsKeyTipTabScoped` | `bool` | `not extracted` | `get` | `read-only` | Read-only is key tip tab scoped state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `RibbonCommandItem` (class)

Declarative descriptor for a command or separator inside a RibbonGroup. Supports standard buttons, toggle buttons, dropdown buttons, split buttons, separators, and optional custom nodes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier for this command (used for keys, Quick Access pinning, and invocation events). |
| `Label` | `string` | `` | Visible label and accessible name of the command. |
| `Icon` | `SvgDocument?` | `` | Optional 24x24 stroked SvgDocument glyph (e.g. from ArcIcons). |
| `Kind` | `RibbonCommandKind` | `` | Kind of ribbon command to render (default Button). |
| `Size` | `RibbonItemSize` | `` | Preferred size when the group has room (default Medium). |
| `MinSize` | `RibbonItemSize` | `` | Smallest size allowed when the group shrinks (default Small). |
| `Tooltip` | `string?` | `` | Optional tooltip title (falls back to Label). |
| `Description` | `string?` | `` | Optional extended description shown in tooltips. |
| `KeyTip` | `string?` | `` | Optional Office-style keyboard access hint (e.g. `"V"`, `"B"`). |
| `Shortcut` | `string?` | `` | Optional keyboard shortcut label shown in tooltips (e.g. `"Ctrl+V"`). |
| `IsEnabled` | `bool` | `` | Whether the command is interactive (default `true`). |
| `IsVisible` | `bool` | `` | Whether the command is shown in layout and rendering (default `true`). |
| `IsChecked` | `bool` | `` | Checked state for Toggle commands. |
| `CanPinToQuickAccess` | `bool` | `` | Whether this command may be pinned to the QuickAccessToolBar (default `true`). |
| `QuickAccessKey` | `string?` | `` | Optional explicit Quick Access key (defaults to Id when null or empty). |
| `OnClick` | `Action?` | `` | Primary click callback for button, toggle, and split commands. |
| `OnCheckedChange` | `Action<bool>?` | `` | Checked-state callback for Toggle commands. |
| `MenuItems` | `IReadOnlyList<RibbonMenuItem>?` | `` | Dropdown menu items for DropDown and Split commands. |
| `OnSelectItem` | `Action<RibbonMenuItem>?` | `` | Callback invoked when an entry from MenuItems is selected. |
| `CustomContent` | `Node?` | `` | Optional arbitrary AwAUI Node to embed in a group column instead of a built-in button. |
| `MeasuredWidth` | `double?` | `` | Optional explicit width override (in logical px) used by the deterministic layout solver. |
| `EffectiveQuickAccessKey` | `string` | `` | Text data supplied by the consuming application. |

### `RibbonCommandKind` (enum)

Control kind represented by a RibbonCommandItem.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Button` | `` | `0` | Standard push button (RibbonButton). |
| `Toggle` | `` | `1` | Stateful toggle button (RibbonToggleButton). |
| `DropDown` | `` | `2` | Button that opens a menu popup (RibbonDropDownButton). |
| `Split` | `` | `3` | Primary action button paired with a secondary dropdown menu trigger (RibbonSplitButton). |
| `Separator` | `` | `4` | Vertical column separator (RibbonSeparator). |

### `RibbonGroup` (class)

A labelled group of commands on a RibbonTab (e.g. Clipboard, Font, Alignment). Commands pack into vertical columns via RibbonGroupLayout: Large commands and RibbonSeparators take full-height columns while Medium and Small commands stack 2 or 3 high. When Variant reaches Collapsed, the group becomes a single dropdown button whose popup reveals the full group.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier of this group. |
| `Header` | `string` | `` | Group title shown in the bottom footer row and on the collapsed dropdown button. |
| `Icon` | `SvgDocument?` | `` | Optional icon displayed when the group collapses into a single dropdown button (defaults to ellipsis). |
| `CollapsePriority` | `int` | `` | Adaptive shrink priority: higher values shrink before lower values. Groups with equal priority (default `0`) step down in turns from right to left. |
| `CanCollapse` | `bool` | `` | Whether the group may enter Collapsed as the final shrink step (default `true`). |
| `DialogLauncherCallback` | `Action?` | `` | Optional callback for the small bottom-right dialog launcher button (button is shown when non-null). |
| `DialogLauncherKeyTip` | `string?` | `` | Optional Office-style KeyTip badge displayed on the group's dialog launcher button. |
| `Items` | `IReadOnlyList<RibbonCommandItem>` | `` | Ordered command descriptors rendered inside this group. |
| `Variant` | `RibbonGroupVariant` | `` | Active adaptive layout variant computed by RibbonResponsiveLayout. |
| `IsCollapsed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsDropDownOpen` | `bool?` | `` | Optional controlled open state for the collapsed group's dropdown popup. |
| `OnDropDownOpenChange` | `Action<bool>?` | `` | Callback invoked whenever the collapsed dropdown popup opens or closes. |
| `OnItemInvoked` | `Action<RibbonItemInvokedEventArgs>?` | `` | Optional callback bubbling command invocations up to the owning Ribbon. |
| `OnToggleQuickAccessPin` | `Action<string>?` | `` | Optional callback invoked to pin or unpin a command on the Quick Access Toolbar. |
| `IsPinnedToQuickAccess` | `Func<string, bool>?` | `` | Optional predicate indicating whether a command key is currently pinned to Quick Access. |
| `ShowKeyTips` | `bool` | `` | Shows KeyTip badges when `true`. |
| `KeyTipPrefix` | `string?` | `` | Active KeyTip prefix used to filter and highlight matching KeyTip badges. |
| `ShowTrailingDivider` | `bool` | `` | Draws a subtle trailing vertical divider between groups (default `true`). |
| `LayoutMetrics` | `RibbonLayoutMetrics?` | `` | Optional layout metrics used for column packing. |
| `Class` | `string?` | `` | Additional Tailwind classes merged onto the group root. |
| `Rest` | `AttributeDictionary?` | `` | Collection data supplied by the consuming application. |

### `RibbonItemInvokedEventArgs` (class)

Event payload raised when any command or menu entry is invoked from a Ribbon or QuickAccessToolBar.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ItemId` | `string` | `` | Identifier of the invoked command or menu entry. |
| `Label` | `string?` | `` | Display label of the invoked command or menu entry. |
| `Command` | `RibbonCommandItem?` | `` | Originating RibbonCommandItem descriptor, if available. |
| `MenuItem` | `RibbonMenuItem?` | `` | Originating RibbonMenuItem when invoked from a dropdown or split menu. |
| `Source` | `string` | `` | Surface that originated the invocation (e.g. `"ribbon"`, `"quick-access"`, `"group-dropdown"`). |

### `RibbonItemSize` (enum)

Display size of a command inside a RibbonGroup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Small` | `` | `0` | Icon-only compact command, stacked up to three rows high in a column. |
| `Medium` | `` | `1` | Compact horizontal icon + label command, stacked up to three rows high in a column. |
| `Large` | `` | `2` | Full-height vertical icon over label command occupying a column of its own. |

### `RibbonLayoutMetrics` (record)

Configurable sizing metrics used by RibbonGroupLayout and RibbonResponsiveLayout.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ContentHeight` | `double` | `` | Total height of the command area inside a group (fits three 24px stacked rows by default). |
| `RowHeight` | `double` | `` | Height of a single Medium or Small command row. |
| `MaxStackedRows` | `int` | `` | Maximum number of Medium/Small commands stacked vertically in one column (2 or 3; default 3). |
| `ColumnSpacing` | `double` | `` | Horizontal spacing between command columns within a group. |
| `GroupSpacing` | `double` | `` | Horizontal spacing between adjacent groups in a tab. |
| `GroupChromeWidth` | `double` | `` | Horizontal chrome width (left/right padding + divider) added to a group's content width. |
| `LargeMinWidth` | `double` | `` | Minimum width of a Large vertical button. |
| `SmallButtonWidth` | `double` | `` | Base width of a Small icon-only button. |
| `MediumBaseWidth` | `double` | `` | Base width (icon + horizontal padding) of a Medium horizontal button before label text. |
| `CharWidth` | `double` | `` | Average logical width per character for Medium labels and group headers. |
| `LargeCharWidth` | `double` | `` | Average logical width per character for Large button labels. |
| `DropDownChevronWidth` | `double` | `` | Extra width reserved for a dropdown chevron indicator. |
| `SplitChevronWidth` | `double` | `` | Extra width reserved for a split button's secondary chevron segment in Medium/Small form. |
| `SeparatorWidth` | `double` | `` | Width of a vertical RibbonSeparator column. |
| `CollapsedMinWidth` | `double` | `` | Minimum width of a collapsed group dropdown button. |
| `LauncherWidth` | `double` | `` | Width reserved in the header row when a dialog launcher button is present. |
| `DefaultCustomWidth` | `double` | `` | Fallback width for custom embedded nodes when MeasuredWidth is not set. |

### `RibbonMenuItem` (record)

A menu entry inside a RibbonDropDownButton, RibbonSplitButton, or Application menu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier for this command (used for keys, Quick Access pinning, and invocation events). |
| `Label` | `string` | `` | Visible label and accessible name of the command. |
| `Icon` | `SvgDocument?` | `` | Optional 24x24 stroked SvgDocument glyph (e.g. from ArcIcons). |
| `Description` | `string?` | `` | Optional extended description shown in tooltips. |
| `Shortcut` | `string?` | `` | Optional keyboard shortcut label shown in tooltips (e.g. `"Ctrl+V"`). |
| `IsSeparator` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Whether the command is interactive (default `true`). |
| `IsChecked` | `bool` | `` | Checked state for Toggle commands. |
| `IsDanger` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `` | Primary click callback for button, toggle, and split commands. |

### `RibbonQuickAccessPlacement` (enum)

Position of the QuickAccessToolBar relative to the Ribbon.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Above` | `` | `0` | Rendered in a compact chrome bar above the ribbon tab strip. |
| `Below` | `` | `1` | Rendered in a compact bar directly below the ribbon command surface. |

### `RibbonSelectionChangedEventArgs` (class)

Event payload raised when the selected RibbonTab changes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `` | Previously selected tab index, or `-1`. |
| `NewIndex` | `int` | `` | Newly selected tab index, or `-1`. |
| `OldTab` | `RibbonTab?` | `` | Previously selected tab, or `null`. |
| `NewTab` | `RibbonTab?` | `` | Newly selected tab, or `null`. |

### `RibbonTab` (class)

A tab on a Ribbon containing an ordered list of RibbonGroups. Supports contextual tab groups with a colored header banner via ContextualGroup and ContextualAccent.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Unique identifier of the tab. |
| `Header` | `string` | `` | Visible header text shown in the tab strip. |
| `KeyTip` | `string?` | `` | Optional Office-style keyboard access hint (e.g. `"H"`, `"PT"`) shown in KeyTip mode. |
| `ContextualGroup` | `string?` | `` | Optional contextual group title (e.g. `"Picture Tools"`, `"Table Design"`). Non-empty marks the tab as contextual. |
| `ContextualAccent` | `string?` | `` | Optional CSS color or Arc CSS variable accenting this tab's contextual group banner and indicator. |
| `IsVisible` | `bool` | `` | Whether the tab is visible in the tab strip (default `true`). |
| `IsEnabled` | `bool` | `` | Whether the tab can be selected (default `true`). |
| `Groups` | `IReadOnlyList<RibbonGroup>` | `` | Ordered command groups shown when this tab is selected. |
| `IsContextual` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanSelect` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.

## Accessibility and interaction

- Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.

## Motion

- Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.

## Responsive and platform behavior

- Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- Office-style adaptive Ribbon component: optional QuickAccessToolBar (above or below), optional Application/File button, tab strip with contextual tab groups and gliding active indicator, progressive collapse layout engine (RibbonResponsiveLayout), minimize/expand toggle (double-click tab, chevron button, or Ctrl+F1) with minimized flyout popup, and full keyboard navigation.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Responsive Office Command Ribbon

Complete Office-style command ribbon with Home / Insert / View tabs, toggleable contextual Table Tools tab, Quick Access Toolbar and an interactive width slider demonstrating live progressive collapse.

````csharp
new Ribbon
{
    Tabs = tabs,
    ApplicationButtonLabel = "File",
    ShowQuickAccessToolBar = true,
    DefaultPinnedCommandIds = ["paste", "copy", "run"],
    AvailableWidth = 880,
};
````

## Related

- [Dock layout](https://awaui.com/arc/components/dock-layout.md): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Workflow canvas](https://awaui.com/arc/components/workflow-canvas.md): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](https://awaui.com/arc/components/rich-text-editor.md): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](https://awaui.com/arc/components/spreadsheet-grid.md): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](https://awaui.com/arc/components/a2ui-surface.md): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source and validation

- `src/AwA.Arc.Ribbon/Ribbon/Ribbon.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
