# Code editor

> Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.CodeEditor`
- Install package: `AwAUI.Arc.Editor.Controls`
- Gallery: https://awaui.com/arc/studio/code-editor
- Canonical markdown: https://awaui.com/arc/components/code-editor.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/code-editor (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use for full source-code editing with syntax highlighting, folding, minimap, multi-cursor, IME, snippets, and language-service integration.

### Do not use this when
- Use diff-editor for comparing versions, markdown for rendering Markdown, and simpler text inputs for plain text.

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
using AwA.Arc;

new CodeEditor
{
    Text = sourceCode,
    LanguageId = "csharp",
    ShowLineNumbers = true,
    ShowMinimap = true,
    ShowIndentGuides = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AcceptSuggestionOnEnter` | `string` | `"on"` | `set` | `configuration` | Controls whether pressing Enter accepts the active suggestion: `"on"`, `"smart"`, or `"off"`. |
| `AccessibilityPageSize` | `int` | `500` | `set` | `configuration` | Number of lines exposed per screen-reader accessibility page, clamped to `1..10000`. |
| `Borderless` | `bool` | `false` | `set` | `configuration` | When , omits the outer rounded panel border and surface frame classes from the root container so the editor sits flush inside IDE tab wells and split panes. |
| `BracketPairColorizationEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether rainbow bracket pair colorization is applied to matching brackets. |
| `ColorDecorators` | `bool` | `true` | `set` | `configuration` | Controls the color decorators behavior or state. |
| `CursorBlinking` | `string` | `"blink"` | `set` | `configuration` | Caret blink mode: `"blink"`, `"smooth"`, `"phase"`, `"expand"`, or `"solid"`. `"solid"` disables cursor blinking. |
| `CursorSmoothCaretAnimation` | `string` | `"off"` | `set` | `configuration` | Controls smooth caret position animation: `"off"`, `"explicit"` (navigation/clicks), or `"on"` (all cursor moves). |
| `CursorStyle` | `string` | `"line"` | `set` | `configuration` | Caret rendering style: `"line"`, `"block"`, `"underline"`, `"line-thin"`, `"block-outline"`, or `"underline-thin"`. |
| `FindAutoFindInSelection` | `string` | `"never"` | `set` | `configuration` | Controls automatic Find-in-Selection scoping on open: `"never"`, `"always"`, or `"multiline"`. |
| `FindSeedSearchStringFromSelection` | `string` | `"always"` | `set` | `configuration` | Controls how Find seeds its search query on open: `"never"`, `"always"`, or `"selection"`. |
| `FontSize` | `double` | `13.5` | `set` | `configuration` | Controls the font size setting. |
| `FormatOnPaste` | `bool` | `false` | `set` | `configuration` | Controls the format on paste behavior or state. |
| `FormatOnType` | `bool` | `false` | `set` | `configuration` | Controls the format on type behavior or state. |
| `HoverDelayMs` | `int` | `300` | `set` | `configuration` | Delay in milliseconds before opening a mouse hover tooltip, clamped to `0..2000`. |
| `HoverEnabled` | `bool` | `true` | `set` | `configuration` | Controls whether mouse hover tooltips open automatically on hover. |
| `InlineStyle` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's inline style content. |
| `InsertSpaces` | `bool` | `true` | `set` | `configuration` | Controls the insert spaces behavior or state. |
| `IsReadOnly` | `bool` | `false` | `set` | `configuration` | Prevents edits while preserving selection, search, and navigation. |
| `LanguageId` | `string` | `"plaintext"` | `set` | `configuration` | Monarch language id or display name (89 built-in languages). |
| `LineHeightPx` | `double` | `0` | `set` | `configuration` | Explicit line height in pixels (`0` computes line height automatically from FontSize; positive values are clamped to `10..120`). |
| `LineNumbersMode` | `string` | `"on"` | `set` | `configuration` | Gutter line numbers display mode: `"on"`, `"off"`, or `"relative"` (active line shows its absolute line number while all other lines show distance from the active line). |
| `LinkedEditing` | `bool` | `false` | `set` | `configuration` | Controls the linked editing behavior or state. |
| `MinimapMaxColumn` | `int` | `120` | `set` | `configuration` | Maximum number of columns rendered on the minimap, clamped to `40..240`. |
| `MinimapRenderCharacters` | `bool` | `true` | `set` | `configuration` | When , renders token-separated character runs in the minimap; otherwise renders solid color blocks. |
| `MinimapScale` | `int` | `1` | `set` | `configuration` | Minimap character and line scale factor, clamped to `1..3`. |
| `MinimapShowSlider` | `string` | `"always"` | `set` | `configuration` | Controls when the minimap viewport slider is displayed: `"always"` or `"mouseover"`. |
| `QuickSuggestions` | `bool` | `true` | `set` | `configuration` | Controls whether auto-completions trigger while typing identifiers. |
| `RenderWhitespace` | `string` | `"selection"` | `set` | `configuration` | Controls whitespace indicator rendering: `"none"`, `"boundary"`, `"selection"`, `"trailing"`, or `"all"`. |
| `SemanticHighlighting` | `bool` | `true` | `set` | `configuration` | Controls the semantic highlighting behavior or state. |
| `ShowCodeLens` | `bool` | `true` | `set` | `configuration` | Controls whether inline CodeLens annotations above declarations are displayed. |
| `ShowGlyphMargin` | `bool` | `false` | `set` | `configuration` | Controls whether the glyph margin is visible. |
| `ShowIndentGuides` | `bool` | `true` | `set` | `configuration` | Controls whether the indent guides is visible. |
| `ShowLineNumbers` | `bool` | `true` | `set` | `configuration` | Controls whether line numbers are displayed in the gutter; synchronized with LineNumbersMode. |
| `ShowMinimap` | `bool` | `true` | `set` | `configuration` | Renders the interactive minimap gutter. |
| `SmoothScrolling` | `bool` | `false` | `set` | `configuration` | Controls the smooth scrolling behavior or state. |
| `StickyScroll` | `bool` | `true` | `set` | `configuration` | Controls the sticky scroll behavior or state. |
| `StickyScrollMaxLineCount` | `int` | `5` | `set` | `configuration` | Controls the sticky scroll max line count setting. |
| `SuggestOnTriggerCharacters` | `bool` | `true` | `set` | `configuration` | Controls whether completion providers trigger automatically on trigger characters. |
| `TabSize` | `int` | `4` | `set` | `configuration` | Controls the tab size setting. |
| `Text` | `string` | `""` | `set` | `configuration` | Document text synced with the piece-tree TextModel. |
| `UseVsCodeDarkModernPalette` | `bool` | `false` | `set` | `configuration` | Applies the VS Code Dark Modern editor surface palette (`#1F1F1F` background/gutter, transparent gutter divider, `#6E7681`/`#CCCCCC` line numbers, `#264F78` selection, `#404040`/`#707070` indent guides) and activates the dark token theme. |
| `WordWrap` | `bool` | `false` | `set` | `configuration` | Wraps long lines at the viewport column boundary. |
| `FontFamily` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Collection or structured font family data consumed by the component. |
| `ExternalCommandHandler` | `Func<CodeEditorCommand, CancellationToken, Task<bool>>?` | `null` | `set` | `callback` | Optional host handler for commands attached to code actions. When set, replaces the editor's local command dispatch for code action commands. |
| `ExternalWorkspaceEditHandler` | `Func<CodeEditorWorkspaceEdit, string, CancellationToken, Task<bool>>?` | `null` | `set` | `callback` | Optional host handler for multi-file workspace edits produced by code actions or symbol rename. When set, replaces the editor's local single-document fallback applier. |
| `OnCursorPositionChanged` | `Action<CodeEditorCursorPositionChangedEventArgs>?` | `null` | `set` | `callback` | Invoked after cursor position changes; inspect the delegate signature for the updated value or event payload. |
| `OnCursorSelectionChanged` | `Action<CodeEditorCursorSelectionChangedEventArgs>?` | `null` | `set` | `callback` | Invoked after cursor selection changes; inspect the delegate signature for the updated value or event payload. |
| `OnNavigateLocation` | `Func<CodeEditorLocationLink, Task<bool>>?` | `null` | `set` | `callback` | Optional host navigation handler invoked when Go to Definition / Declaration / Type Definition / Implementation or Peek jumps to a target location (enabling cross-file navigation, metadata decompilation, and Back/Forward history). Return when handled; return to fall back to local same-file navigation. |
| `OnPeekLocations` | `Func<string, TextPosition, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | `set` | `callback` | Optional host peek handler invoked when Peek Definition, Find References, or multi-target Go to Definition / Declaration / Type Definition / Implementation needs to present candidate locations. Return when handled by the host (suppressing the built-in Peek overlay); return to fall back to the built-in Peek overlay. |
| `OnReady` | `Action<CodeEditor>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnShowReferences` | `Func<string, IReadOnlyList<CodeEditorLocationLink>, Task<bool>>?` | `null` | `set` | `callback` | Optional host callback notified when Find References gathers symbol locations so the host workbench can populate its References panel alongside the inline Peek widget. |
| `OnTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked after text changes; inspect the delegate signature for the updated value or event payload. |
| `OnUndoRedoStateChanged` | `Action?` | `null` | `set` | `callback` | Invoked after undo redo state changes; inspect the delegate signature for the updated value or event payload. |
| `SuppressSuggestPredicate` | `Func<bool>?` | `null` | `set` | `callback` | Invoked when the suppress suggest predicate event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `BreakpointMarkers` | `IReadOnlyList<CodeEditorBreakpointMarker>` | `not extracted` | `get` | `read-only` | Read-only breakpoint markers state exposed by the component. |
| `CanRedo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can redo state exposed by the component. |
| `CanUndo` | `bool` | `not extracted` | `get` | `read-only` | Read-only can undo state exposed by the component. |
| `CodeLensCount` | `int` | `not extracted` | `get` | `read-only` | Read-only code lens count state exposed by the component. |
| `CursorCount` | `int` | `not extracted` | `get` | `read-only` | Read-only cursor count state exposed by the component. |
| `DebugFrameMarker` | `CodeEditorDebugFrameMarker?` | `not extracted` | `get` | `read-only` | Read-only debug frame marker state exposed by the component. |
| `Document` | `EditorDocument?` | `not extracted` | `get` | `read-only` | Read-only document state exposed by the component. |
| `HasSemanticTokens` | `bool` | `not extracted` | `get` | `read-only` | Read-only has semantic tokens state exposed by the component. |
| `HasTextFocus` | `bool` | `not extracted` | `get` | `read-only` | Read-only has text focus state exposed by the component. |
| `HoverContentMarkdown` | `string` | `not extracted` | `get` | `read-only` | Read-only hover content markdown state exposed by the component. |
| `InlayHintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only inlay hint count state exposed by the component. |
| `IsCodeActionOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is code action open state exposed by the component. |
| `IsHoverOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is hover open state exposed by the component. |
| `IsImeComposing` | `bool` | `not extracted` | `get` | `read-only` | Read-only is ime composing state exposed by the component. |
| `IsInSnippetMode` | `bool` | `not extracted` | `get` | `read-only` | Read-only is in snippet mode state exposed by the component. |
| `IsParameterHintsOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is parameter hints open state exposed by the component. |
| `IsRenameOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is rename open state exposed by the component. |
| `IsSuggestOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is suggest open state exposed by the component. |
| `SelectedSuggestion` | `CodeEditorCompletionItem?` | `not extracted` | `get` | `read-only` | Read-only selected suggestion state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `CodeEditorBreakpointMarker` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `State` | `CodeEditorBreakpointVisualState` | `` | Structured data supplied by the consuming application. |
| `Tooltip` | `string?` | `` | Text data supplied by the consuming application. |

### `CodeEditorBreakpointVisualState` (enum)

Visual state of a breakpoint marker displayed in CodeEditor's glyph margin.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Verified` | `` | `0` |  |
| `Unverified` | `` | `1` |  |
| `Disabled` | `` | `2` |  |
| `Conditional` | `` | `3` |  |
| `Logpoint` | `` | `4` |  |

### `CodeEditorCommand` (record)

Public reflection-free command passed to ExternalCommandHandler.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Arguments` | `IReadOnlyList<object>?` | `` | Collection data supplied by the consuming application. |

### `CodeEditorCompletionItem` (record)

Public completion item model used for registering providers and observing active suggestions without reflection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `InsertText` | `string?` | `` | Text data supplied by the consuming application. |
| `Kind` | `CodeEditorCompletionKind` | `` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Documentation` | `string?` | `` | Text data supplied by the consuming application. |
| `SortText` | `string?` | `` | Text data supplied by the consuming application. |
| `FilterText` | `string?` | `` | Text data supplied by the consuming application. |
| `Preselect` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `ReplaceRange` | `TextRange?` | `` | Structured data supplied by the consuming application. |
| `IsSnippet` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `SourceTag` | `string` | `` | Text data supplied by the consuming application. |

### `CodeEditorCompletionKind` (enum)

Public completion item kind mirroring Monaco's `CompletionItemKind`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Method` | `` | `0` |  |
| `Function` | `` | `1` |  |
| `Constructor` | `` | `2` |  |
| `Field` | `` | `3` |  |
| `Variable` | `` | `4` |  |
| `Class` | `` | `5` |  |
| `Struct` | `` | `6` |  |
| `Interface` | `` | `7` |  |
| `Module` | `` | `8` |  |
| `Property` | `` | `9` |  |
| `Event` | `` | `10` |  |
| `Operator` | `` | `11` |  |
| `Unit` | `` | `12` |  |
| `Value` | `` | `13` |  |
| `Constant` | `` | `14` |  |
| `Enum` | `` | `15` |  |
| `EnumMember` | `` | `16` |  |
| `Keyword` | `` | `17` |  |
| `Text` | `` | `18` |  |
| `Color` | `` | `19` |  |
| `File` | `` | `20` |  |
| `Reference` | `` | `21` |  |
| `Folder` | `` | `22` |  |
| `TypeParameter` | `` | `23` |  |
| `Snippet` | `` | `24` |  |

### `CodeEditorCursorChangeReason` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `NotSet` | `` | `0` |  |
| `ContentFlush` | `` | `1` |  |
| `RecoverFromMarkers` | `` | `2` |  |
| `Explicit` | `` | `3` |  |
| `Paste` | `` | `4` |  |
| `Undo` | `` | `5` |  |
| `Redo` | `` | `6` |  |

### `CodeEditorCursorPositionChangedEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Position` | `TextPosition` | `` | Structured data supplied by the consuming application. |
| `SecondaryPositions` | `IReadOnlyList<TextPosition>` | `` | Collection data supplied by the consuming application. |
| `Source` | `string` | `` | Text data supplied by the consuming application. |
| `Reason` | `CodeEditorCursorChangeReason` | `` | Structured data supplied by the consuming application. |

### `CodeEditorCursorSelectionChangedEventArgs` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Selection` | `TextSelection` | `` | Structured data supplied by the consuming application. |
| `SecondarySelections` | `IReadOnlyList<TextSelection>` | `` | Collection data supplied by the consuming application. |
| `OldSelections` | `IReadOnlyList<TextSelection>?` | `` | Collection data supplied by the consuming application. |
| `Source` | `string` | `` | Text data supplied by the consuming application. |
| `Reason` | `CodeEditorCursorChangeReason` | `` | Structured data supplied by the consuming application. |

### `CodeEditorDebugFrameMarker` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsTopFrame` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `CodeEditorDocumentTextEdits` (record)

Text edits targeting one document URI in a CodeEditorWorkspaceEdit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DocumentUri` | `Uri` | `` | Structured data supplied by the consuming application. |
| `Version` | `int?` | `` | Structured data supplied by the consuming application. |
| `Edits` | `IReadOnlyList<CodeEditorTextEdit>` | `` | Collection data supplied by the consuming application. |

### `CodeEditorLocationLink` (record)

Public reflection-free target location passed to OnNavigateLocation and OnShowReferences.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Uri` | `Uri` | `` | Structured data supplied by the consuming application. |
| `Range` | `TextRange` | `` | Structured data supplied by the consuming application. |
| `OriginSelectionRange` | `TextRange?` | `` | Structured data supplied by the consuming application. |
| `TargetSelectionRange` | `TextRange?` | `` | Structured data supplied by the consuming application. |

### `CodeEditorResourceOperation` (record)

A file create, rename, or delete operation in a CodeEditorWorkspaceEdit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `CodeEditorResourceOperationKind` | `` | Structured data supplied by the consuming application. |
| `Uri` | `Uri?` | `` | Structured data supplied by the consuming application. |
| `OldUri` | `Uri?` | `` | Structured data supplied by the consuming application. |
| `NewUri` | `Uri?` | `` | Structured data supplied by the consuming application. |

### `CodeEditorWorkspaceEdit` (record)

Public reflection-free workspace edit passed to ExternalWorkspaceEditHandler for multi-file code actions and symbol renames.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DocumentEdits` | `IReadOnlyList<CodeEditorDocumentTextEdits>` | `` | Collection data supplied by the consuming application. |
| `ResourceOperations` | `IReadOnlyList<CodeEditorResourceOperation>` | `` | Collection data supplied by the consuming application. |
| `HasResourceOperations` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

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

### `SelectionDirection` (enum)

The direction of a TextSelection.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LeftToRight` | `` | `0` | The selection starts above (or to the left of) where it ends. |
| `RightToLeft` | `` | `1` |  |

### `TextPosition` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `LineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `Column` | `int` | `` | Numeric value supplied by the consuming application. |

### `TextRange` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `StartLineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `StartColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndLineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `Start` | `TextPosition` | `` | Structured data supplied by the consuming application. |
| `End` | `TextPosition` | `` | Structured data supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsSingleLine` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TextSelection` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `SelectionStartLineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `SelectionStartColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `PositionLineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `PositionColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `SelectionStart` | `TextPosition` | `` | Structured data supplied by the consuming application. |
| `Position` | `TextPosition` | `` | Structured data supplied by the consuming application. |
| `Range` | `TextRange` | `` | Structured data supplied by the consuming application. |
| `StartLineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `StartColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndLineNumber` | `int` | `` | Numeric value supplied by the consuming application. |
| `EndColumn` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Direction` | `SelectionDirection` | `` | Structured data supplied by the consuming application. |

## Implementation notes

Full Monaco-architecture code editor control for AwAUI: piece tree buffer with undo/redo, 89 built-in Monarch languages, multi-cursor, auto-closing pairs &amp; auto-indent, word wrap, 5-layer self-drawn viewport with ASCII `GlyphRun` fast path, Wave 0 IME composition, minimap, overview ruler, sticky scroll, folding, find/replace, snippets, language feature overlays, and LSP integration.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Full Monaco-architecture code editor control for AwAUI: piece tree buffer with undo/redo, 89 built-in Monarch languages, multi-cursor, auto-closing pairs &amp; auto-indent, word wrap, 5-layer self-drawn viewport with ASCII `GlyphRun` fast path, Wave 0 IME composition, minimap, overview ruler, sticky scroll, folding, find/replace, snippets, language feature overlays, and LSP integration.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Preview

Full Monaco-architecture code editor with 5-layer self-drawn viewport, ASCII GlyphRun fast path, 89 Monarch languages, folding, minimap, multi-cursor, find/replace (Ctrl/Cmd+F), and snippets.

````csharp
using AwA.Arc;

new CodeEditor
{
    Text = sourceCode,
    LanguageId = "csharp",
    ShowLineNumbers = true,
    ShowMinimap = true,
    ShowIndentGuides = true,
};
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Token text editor](https://awaui.com/arc/components/token-text-editor.md): Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.
- [Attachment panel](https://awaui.com/arc/components/attachment-panel.md): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source and validation

- `src/AwA.Arc.Editor.Controls/CodeEditor/CodeEditor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
