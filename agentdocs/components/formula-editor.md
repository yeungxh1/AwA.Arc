# Formula editor

> Excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.FormulaEditor`
- Install package: `AwAUI.Arc.Editor.Controls`
- Gallery: https://awaui.com/arc/studio/formula-editor
- Canonical markdown: https://awaui.com/arc/components/formula-editor.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Editor;

ArcEditorControls.Register();
new FormulaEditor
{
    DefaultValue = "ROUND((subtotal - discount) * (1 + taxRate), 2)",
    Variables = variables,
    SampleValues = sampleValues,
    ShowPickerPanel = true,
    ShowPreviewBar = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowUnknownVariables` | `bool` | `false` | `set` | `configuration` | Suppresses errors for undeclared variable names. |
| `AriaLabel` | `string` | `"Formula editor"` | `set` | `configuration` | Optional accessible label for the formula editor region. |
| `DefaultValue` | `string` | `""` | `set` | `configuration` | Initial uncontrolled formula expression text. |
| `EditorHeight` | `string` | `"84px"` | `set` | `configuration` | Optional height (CSS length) for the embedded CodeEditor surface (default `"84px"`). |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | When true, prevents editing formula text or inserting from the picker. |
| `ShowErrorBar` | `bool` | `true` | `set` | `configuration` | Displays parser/semantic diagnostics below the editor. |
| `ShowPickerPanel` | `bool` | `true` | `set` | `configuration` | Shows the variable & function insertion panel. |
| `ShowPreviewBar` | `bool` | `true` | `set` | `configuration` | Displays live evaluated result and type. |
| `Value` | `string?` | `null` | `set` | `configuration` | Controlled formula expression text (when non-null). |
| `SampleValues` | `IReadOnlyDictionary<string, FormulaValue>?` | `null` | `set` | `data` | Sample values used for live preview evaluation. |
| `Variables` | `IReadOnlyList<FormulaVariable>?` | `null` | `set` | `data` | Declared identifiers exposed in picker and autocomplete. |
| `OnEvaluationChange` | `Action<FormulaEvaluationResult>?` | `null` | `set` | `callback` | Invoked whenever the formula evaluation result updates. |
| `OnValueChange` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the formula text changes. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentText` | `string` | `not extracted` | `get` | `read-only` | Read-only current text state exposed by the component. |
| `Document` | `EditorDocument?` | `not extracted` | `get` | `read-only` | Read-only document state exposed by the component. |
| `LastEvaluation` | `FormulaEvaluationResult` | `not extracted` | `get` | `read-only` | Read-only last evaluation state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `EditorDocument` (class)

UI-thread-owned buffer and undo history. Pass the same document to multiple CodeEditor views; dispose it when the last owner closes, not when an individual view unmounts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Resource` | `Uri` | `` | Structured data supplied by the consuming application. |
| `LanguageId` | `string` | `` | Text data supplied by the consuming application. |
| `IsDisposed` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsReadOnly` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ViewCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `AlternativeVersion` | `int` | `` | Numeric value supplied by the consuming application. |
| `LineCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndOfLine` | `string` | `` | Text data supplied by the consuming application. |
| `EndOfLineSequence` | `EndOfLineSequence` | `` | Structured data supplied by the consuming application. |
| `CanUndo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `EndOfLineSequence` (enum)

The line ending of a text buffer (Monaco's `EndOfLineSequence`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LF` | `` | `0` | Line feed (`\n`). |
| `CRLF` | `` | `1` |  |

### `FormulaDiagnostic` (record)

Diagnostic emitted by formula lexing, parsing, type-checking, or evaluation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |
| `Message` | `string` | `` | Text data supplied by the consuming application. |
| `Severity` | `CodeEditorDiagnosticSeverity` | `` | Structured data supplied by the consuming application. |
| `Code` | `string?` | `` | Text data supplied by the consuming application. |

### `FormulaEvaluationResult` (record)

Result of parsing, type-checking, and optionally evaluating a formula expression.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Value` | `FormulaValue` | `` | Primary value carried by the model. |
| `InferredType` | `FormulaValueKind` | `` | Structured data supplied by the consuming application. |
| `Diagnostics` | `IReadOnlyList<FormulaDiagnostic>` | `` | Collection data supplied by the consuming application. |
| `Tokens` | `IReadOnlyList<FormulaToken>` | `` | Collection data supplied by the consuming application. |

### `FormulaToken` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `FormulaTokenKind` | `` | Structured data supplied by the consuming application. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |

### `FormulaValue` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `FormulaValueKind` | `` | Structured data supplied by the consuming application. |
| `NumberValue` | `double` | `` | Numeric value supplied by the consuming application. |
| `TextValue` | `string` | `` | Text data supplied by the consuming application. |
| `BoolValue` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsError` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `FormulaValueKind` (enum)

Primitive value categories supported by the pure-C# FormulaEngine.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Empty` | `` | `0` |  |
| `Number` | `` | `1` |  |
| `String` | `` | `2` |  |
| `Boolean` | `` | `3` |  |
| `Error` | `` | `4` |  |

### `FormulaVariable` (record)

Metadata describing a variable exposed in FormulaEditor autocomplete and picker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Type` | `FormulaValueKind` | `` | Structured data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `SampleValue` | `FormulaValue?` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Reusable Excel-style formula editor control built on CodeEditor and the pure-C# FormulaEngine. Provides Monarch syntax highlighting (`"formula"`), bracket matching, variable &amp; function autocomplete, function signature help, real-time error diagnostic squiggles via SetDiagnostics, error message bar, filterable variable/function insertion picker panel, and live evaluation preview bar.

## Accessibility and interaction

- Excel-style formula editor powered by CodeEditor with live preview, variable/function picker, diagnostics, autocomplete and signature help.
- Provides Monarch syntax highlighting (`"formula"`), bracket matching, variable &amp; function autocomplete, function signature help, real-time error diagnostic squiggles via SetDiagnostics, error message bar, filterable variable/function insertion picker panel, and live evaluation preview bar.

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

### Excel-style formula editor

Powered by CodeEditor with live evaluation preview, variable/function insertion picker, diagnostics squiggles, autocomplete, and signature help.

````csharp
using AwA.Arc.Editor;

ArcEditorControls.Register();
new FormulaEditor
{
    DefaultValue = "ROUND((subtotal - discount) * (1 + taxRate), 2)",
    Variables = variables,
    SampleValues = sampleValues,
    ShowPickerPanel = true,
    ShowPreviewBar = true,
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Source and validation

- `src/AwA.Arc.Editor.Controls/FormulaEditor/FormulaEditor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
