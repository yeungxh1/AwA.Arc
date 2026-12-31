# Record editor

> Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.

## Identity

- Kind: `component`
- Section / category: `Components` / `Forms`
- Class: `AwA.Arc.RecordEditor`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/record-editor
- Canonical markdown: https://awaui.com/arc/components/record-editor.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.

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
var doc = RecordDocument.ForObject(header, headerSchema, lines, lineSchema, id: "inv-42");
var lineCalc = new CalculatedFieldsEngine()
    .AddRule(CalculatedFieldRule.Decimal(
        "amount", ["qty", "unitPrice"],
        d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"),
        precision: 2));

new RecordEditor
{
    Title = "Sales Invoice",
    Document = doc,
    LineCalculations = lineCalc,
    Totals =
    [
        new("grand", "Grand Total", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"),
            Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
    ],
    OnSaveAsync = async (d, ct) => new RecordSaveResult(true, SavedTimestamp: "Saved"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowModeToggle` | `bool` | `true` | `set` | `configuration` | Shows an Edit / View toggle button in the action bar (default true). |
| `CanNavigateNext` | `bool` | `false` | `set` | `configuration` | Enables Next record navigation button. |
| `CanNavigatePrev` | `bool` | `false` | `set` | `configuration` | Enables Prev/Next record navigation buttons. |
| `DefaultMode` | `RecordEditorMode` | `RecordEditorMode.Edit` | `set` | `configuration` | Initial mode when uncontrolled (default Edit). |
| `DetailTitle` | `string` | `"Line Items"` | `set` | `configuration` | Optional title for the detail lines section. |
| `Document` | `RecordDocument?` | `null` | `set` | `configuration` | Master-detail document backing header and line records. |
| `HeaderCalculations` | `CalculatedFieldsEngine?` | `null` | `set` | `configuration` | Optional dependency-ordered calculation engine run against the header on edit. |
| `HeaderColumns` | `int` | `2` | `set` | `configuration` | Number of grid columns for header fields (1..4, default 2). |
| `LineCalculations` | `CalculatedFieldsEngine?` | `null` | `set` | `configuration` | Dependency-ordered calculated field engine for lines. |
| `Mode` | `RecordEditorMode?` | `null` | `set` | `configuration` | Controlled editor mode (Create, Edit, View). |
| `ShowCloseButton` | `bool` | `true` | `set` | `configuration` | Shows the Close button in the action bar (default true). |
| `ShowDetailSection` | `bool` | `true` | `set` | `configuration` | Shows the Detail lines section (default true when columns or template are supplied). |
| `Subtitle` | `string?` | `null` | `set` | `configuration` | Optional subtitle or document code shown beside the title. |
| `Title` | `string?` | `null` | `set` | `configuration` | Title displayed in the editor header bar. |
| `DetailColumns` | `IReadOnlyList<RecordDetailColumnDefinition>` | `[]` | `set` | `data` | Editable detail grid columns. |
| `HeaderFields` | `IReadOnlyList<RecordFieldDefinition>` | `[]` | `set` | `data` | Editable header field definitions. |
| `Totals` | `IReadOnlyList<RecordTotalDefinition>` | `[]` | `set` | `data` | Summary rows with optional currency and Chinese uppercase output. |
| `ActionBarTemplate` | `Func<RecordEditorActionsContext, Node>?` | `null` | `set` | `callback` | Optional custom action bar template. |
| `DetailTemplate` | `Func<RecordEditorDetailContext, Node>?` | `null` | `set` | `callback` | Optional custom detail lines template. |
| `HeaderTemplate` | `Func<RecordDocument, RecordEditorMode, Node>?` | `null` | `set` | `callback` | Optional custom header fields template. |
| `LineCloner` | `Func<IRecordData, IRecordData>?` | `null` | `set` | `callback` | Cloner invoked when duplicating an existing detail line. |
| `LineFactory` | `Func<IRecordData>?` | `null` | `set` | `callback` | Factory invoked when inserting a new detail line. |
| `ModeChanged` | `Action<RecordEditorMode>?` | `null` | `set` | `callback` | Callback invoked when editor mode changes. |
| `OnAfterSave` | `Action<RecordDocument, RecordSaveResult>?` | `null` | `set` | `callback` | Lifecycle hook invoked after a save completes successfully. |
| `OnBeforeSave` | `Func<RecordDocument, CancellationToken, Task<bool>>?` | `null` | `set` | `callback` | Optional guard callback invoked before OnSaveAsync; returning false cancels saving. |
| `OnCancel` | `Action?` | `null` | `set` | `callback` | Optional callback invoked after Cancel passes the unsaved-changes guard. |
| `OnClose` | `Action?` | `null` | `set` | `callback` | Optional callback invoked after Close passes the unsaved-changes guard. |
| `OnDirtyChanged` | `Action<bool>?` | `null` | `set` | `callback` | Lifecycle hook invoked when dirty state toggles. |
| `OnLineDeleted` | `Action<int, IRecordData>?` | `null` | `set` | `callback` | Lifecycle hook invoked when a line is deleted (index, line). |
| `OnLineDuplicated` | `Action<int, IRecordData>?` | `null` | `set` | `callback` | Lifecycle hook invoked when a line is duplicated (newIndex, copy). |
| `OnLineInserted` | `Action<int, IRecordData>?` | `null` | `set` | `callback` | Lifecycle hook invoked when a new line is inserted (index, line). |
| `OnLineLookupSelected` | `Action<IRecordData, int, string, LookupItem>?` | `null` | `set` | `callback` | Lifecycle hook invoked when a lookup item is chosen for a detail line. |
| `OnNavigateNext` | `Action?` | `null` | `set` | `callback` | Optional callback invoked after Next navigation passes the unsaved-changes guard. |
| `OnNavigatePrev` | `Action?` | `null` | `set` | `callback` | Optional callback invoked after Prev navigation passes the unsaved-changes guard. |
| `OnReady` | `Action<RecordEditor>?` | `null` | `set` | `callback` | Optional callback invoked once mounted and ready. |
| `OnRecalculate` | `Action<RecordDocument>?` | `null` | `set` | `callback` | Optional custom recalculation callback invoked after any header/line mutation. |
| `OnSaveAsync` | `Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>?` | `null` | `set` | `callback` | Async persistence handler. |
| `StatusBarTemplate` | `Func<RecordEditorStatusContext, Node>?` | `null` | `set` | `callback` | Optional custom status bar template. |
| `TotalsTemplate` | `Func<RecordEditorTotalsContext, Node>?` | `null` | `set` | `callback` | Optional custom totals summary template. |
| `ValidateRecord` | `Func<RecordDocument, IReadOnlyList<RecordValidationError>>?` | `null` | `set` | `callback` | Optional document-level validation callback returning additional errors. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Errors` | `IReadOnlyList<RecordValidationError>` | `not extracted` | `get` | `read-only` | Read-only errors state exposed by the component. |
| `IsDirty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is dirty state exposed by the component. |
| `IsUnsavedPromptOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is unsaved prompt open state exposed by the component. |
| `SaveState` | `RecordSaveState` | `not extracted` | `get` | `read-only` | Read-only save state state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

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

### `RecordDetailCellContext` (record)

Context passed to custom detail cell templates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Column` | `RecordDetailColumnDefinition` | `` | Structured data supplied by the consuming application. |
| `Line` | `IRecordData` | `` | Structured data supplied by the consuming application. |
| `LineIndex` | `int` | `` | Numeric value supplied by the consuming application. |
| `Document` | `RecordDocument` | `` | Structured data supplied by the consuming application. |
| `Mode` | `RecordEditorMode` | `` | Structured data supplied by the consuming application. |
| `IsReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Error` | `string?` | `` | Text data supplied by the consuming application. |
| `SetValue` | `Action<object>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordDetailColumnDefinition` (class)

Detail line column definition for RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Header` | `string` | `` | Header / master record data. |
| `Type` | `RecordFieldType` | `` | Structured data supplied by the consuming application. |
| `Width` | `string?` | `` | Text data supplied by the consuming application. |
| `AlignEnd` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Required` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultValue` | `object?` | `` | Structured data supplied by the consuming application. |
| `Options` | `IReadOnlyList<SelectOption>?` | `` | Collection data supplied by the consuming application. |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `` | Collection data supplied by the consuming application. |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `` | Collection data supplied by the consuming application. |
| `LookupLoader` | `LookupAsyncLoader?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Currency` | `string` | `` | Text data supplied by the consuming application. |
| `DisplayDigits` | `int?` | `` | Structured data supplied by the consuming application. |
| `StorageDigits` | `int?` | `` | Structured data supplied by the consuming application. |
| `Precision` | `int?` | `` | Structured data supplied by the consuming application. |
| `Min` | `double?` | `` | Structured data supplied by the consuming application. |
| `Max` | `double?` | `` | Structured data supplied by the consuming application. |
| `Step` | `double` | `` | Numeric value supplied by the consuming application. |
| `AllowNegative` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Unit` | `string?` | `` | Text data supplied by the consuming application. |
| `Validator` | `Func<object, IRecordData, int, RecordDocument, string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CustomTemplate` | `Func<RecordDetailCellContext, Node>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordDocument` (class)

Master-detail document container backed by reflection-free IRecordData instances.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `` | Optional logical record identifier. |
| `Header` | `IRecordData` | `` | Header / master record data. |
| `Lines` | `List<IRecordData>` | `` | Ordered detail line records. |

### `RecordEditorActionsContext` (record)

Context passed to ActionBarTemplate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `` | Structured data supplied by the consuming application. |
| `IsDirty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SaveState` | `RecordSaveState` | `` | Structured data supplied by the consuming application. |
| `CanPrev` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanNext` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Save` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Revert` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Cancel` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Close` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Prev` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Next` | `Action` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SetMode` | `Action<RecordEditorMode>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordEditorDetailContext` (record)

Context passed to DetailTemplate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `` | Structured data supplied by the consuming application. |
| `Mode` | `RecordEditorMode` | `` | Structured data supplied by the consuming application. |
| `IsReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `InsertLine` | `Action<int?>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DeleteLine` | `Action<int>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DuplicateLine` | `Action<int>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordEditorMode` (enum)

Edit mode of a RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Create` | `` | `0` |  |
| `Edit` | `` | `1` |  |
| `View` | `` | `2` |  |

### `RecordEditorStatusContext` (record)

Context passed to StatusBarTemplate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `` | Structured data supplied by the consuming application. |
| `IsDirty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SaveState` | `RecordSaveState` | `` | Structured data supplied by the consuming application. |
| `SaveMessage` | `string?` | `` | Text data supplied by the consuming application. |
| `LineCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `ErrorCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `RecordEditorTotalsContext` (record)

Context passed to TotalsTemplate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `` | Structured data supplied by the consuming application. |
| `Values` | `IReadOnlyList<ValueTuple<RecordTotalDefinition, decimal>>` | `` | Collection data supplied by the consuming application. |

### `RecordFieldContext` (record)

Context passed to custom header field templates.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Field` | `RecordFieldDefinition` | `` | Structured data supplied by the consuming application. |
| `Header` | `IRecordData` | `` | Header / master record data. |
| `Document` | `RecordDocument` | `` | Structured data supplied by the consuming application. |
| `Mode` | `RecordEditorMode` | `` | Structured data supplied by the consuming application. |
| `IsReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Error` | `string?` | `` | Text data supplied by the consuming application. |
| `SetValue` | `Action<object>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordFieldDefinition` (class)

Header/master field schema definition for RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Type` | `RecordFieldType` | `` | Structured data supplied by the consuming application. |
| `Placeholder` | `string?` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Required` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Span` | `int` | `` | Numeric value supplied by the consuming application. |
| `Options` | `IReadOnlyList<SelectOption>?` | `` | Collection data supplied by the consuming application. |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `` | Collection data supplied by the consuming application. |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `` | Collection data supplied by the consuming application. |
| `LookupLoader` | `LookupAsyncLoader?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Currency` | `string` | `` | Text data supplied by the consuming application. |
| `DisplayDigits` | `int?` | `` | Structured data supplied by the consuming application. |
| `StorageDigits` | `int?` | `` | Structured data supplied by the consuming application. |
| `Precision` | `int?` | `` | Structured data supplied by the consuming application. |
| `Min` | `double?` | `` | Structured data supplied by the consuming application. |
| `Max` | `double?` | `` | Structured data supplied by the consuming application. |
| `Step` | `double` | `` | Numeric value supplied by the consuming application. |
| `AllowNegative` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Unit` | `string?` | `` | Text data supplied by the consuming application. |
| `Validator` | `Func<object, RecordDocument, string>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `CustomTemplate` | `Func<RecordFieldContext, Node>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordFieldType` (enum)

Editor control type for header fields and detail columns in RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `` | `0` |  |
| `Multiline` | `` | `1` |  |
| `Number` | `` | `2` |  |
| `Money` | `` | `3` |  |
| `Date` | `` | `4` |  |
| `Select` | `` | `5` |  |
| `Boolean` | `` | `6` |  |
| `Lookup` | `` | `7` |  |
| `Custom` | `` | `8` |  |

### `RecordSaveResult` (record)

Outcome payload returned from OnSaveAsync.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ErrorMessage` | `string?` | `` | Text data supplied by the consuming application. |
| `SavedTimestamp` | `string?` | `` | Text data supplied by the consuming application. |

### `RecordSaveState` (enum)

Async save feedback state of a RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Saving` | `` | `1` |  |
| `Saved` | `` | `2` |  |
| `Error` | `` | `3` |  |

### `RecordTotalDefinition` (record)

Summary total line rendered in the totals section of RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Compute` | `Func<RecordDocument, decimal>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Currency` | `string?` | `` | Text data supplied by the consuming application. |
| `Format` | `string?` | `` | Text data supplied by the consuming application. |
| `IsGrandTotal` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ShowChineseUppercase` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `RecordValidationError` (record)

Validation error produced by RecordEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FieldKey` | `string` | `` | Text data supplied by the consuming application. |
| `Message` | `string` | `` | Text data supplied by the consuming application. |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `LineIndex` | `int?` | `` | Structured data supplied by the consuming application. |
| `ColumnKey` | `string?` | `` | Text data supplied by the consuming application. |
| `FocusKey` | `string` | `` | Text data supplied by the consuming application. |

### `SelectOption` (record)

An option item displayed inside Select and Combobox.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `` | Selected key. Supply null for no selection, or omit to use local state. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Reusable master-detail record editor container with header fields, editable detail lines (insert/delete/duplicate/lookup), live dependency-ordered recalculation &amp; totals summary, status bar, action bar, Create/Edit/View modes, dirty tracking, unsaved-changes confirmation guard, validation error summary with jump-to-first-error, async save lifecycle, custom templates, and reflection-free binding to ordinary objects or IDictionary{TKey, TValue}.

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

## Examples

### Master-detail invoice editor

Object-bound header and editable line items with live CalculatedFieldsEngine rollups, dirty tracking, and RMB uppercase totals.

````csharp
var doc = RecordDocument.ForObject(header, headerSchema, lines, lineSchema, id: "inv-42");
var lineCalc = new CalculatedFieldsEngine()
    .AddRule(CalculatedFieldRule.Decimal(
        "amount", ["qty", "unitPrice"],
        d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"),
        precision: 2));

new RecordEditor
{
    Title = "Sales Invoice",
    Document = doc,
    LineCalculations = lineCalc,
    Totals =
    [
        new("grand", "Grand Total", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"),
            Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
    ],
    OnSaveAsync = async (d, ct) => new RecordSaveResult(true, SavedTimestamp: "Saved"),
};
````

## Related

- [Form & item](https://awaui.com/arc/components/form.md): Structured form container and FormItem wrapper with labels, required markers and validation errors.

## Source and validation

- `src/AwA.Arc.Primitives/Forms/RecordEditor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
