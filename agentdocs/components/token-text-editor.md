# Token text editor

> Multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

## Identity

- Kind: `component`
- Section / category: `Components` / `Editors`
- Class: `AwA.Arc.TokenTextEditor`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Primitives`
- Gallery: https://awaui.com/arc/core/token-text-editor
- Canonical markdown: https://awaui.com/arc/components/token-text-editor.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/token-text-editor (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need multi-line editor tracking structured TokenSpans with trigger query detection and atomic removal.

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
new TokenTextEditor
{
    Triggers = [new TokenTrigger('/', "Command"), new TokenTrigger('$', "Variable")],
    TriggerChanged = state => activeTrigger = state,
    OnSubmit = (text, tokens) => Execute(text, tokens),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `DefaultText` | `string` | `""` | `set` | `configuration` | Initial plain text when uncontrolled. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables editing. |
| `EditorRef` | `Ref<Element>?` | `null` | `set` | `configuration` | Optional external ref for the inner textarea element. |
| `MaxLines` | `int` | `6` | `set` | `configuration` | Maximum visible rows (default 6). |
| `MinLines` | `int` | `2` | `set` | `configuration` | Minimum visible rows (default 2). |
| `Placeholder` | `string?` | `"Type a message..."` | `set` | `configuration` | Placeholder hint shown when empty. |
| `ReadOnly` | `bool` | `false` | `set` | `configuration` | Read-only mode. |
| `ShowTokenBar` | `bool` | `true` | `set` | `configuration` | Shows removable token pills synchronized with spans. |
| `SubmitOnEnter` | `bool` | `true` | `set` | `configuration` | When true, pressing Enter without Shift invokes OnSubmit. |
| `Text` | `string?` | `null` | `set` | `configuration` | Controlled plain text (including token text). |
| `DefaultTokens` | `IReadOnlyList<TokenSpan>?` | `null` | `set` | `data` | Initial token spans when uncontrolled. |
| `Tokens` | `IReadOnlyList<TokenSpan>?` | `null` | `set` | `data` | Controlled token spans inside Text. |
| `Triggers` | `IReadOnlyList<TokenTrigger>` | `[]` | `set` | `data` | Trigger symbols that emit live TokenTriggerState queries. |
| `OnEditorKeyDown` | `Action<KeyEvent>?` | `null` | `set` | `callback` | Optional key-down interceptor called before editor handling (set `e.PreventDefault()` to consume). |
| `OnSubmit` | `Action<string, IReadOnlyList<TokenSpan>>?` | `null` | `set` | `callback` | Callback invoked on submit with current text and tokens. |
| `TextChanged` | `Action<string>?` | `null` | `set` | `callback` | Callback invoked when plain text changes. |
| `TokensChanged` | `Action<IReadOnlyList<TokenSpan>>?` | `null` | `set` | `callback` | Callback invoked when the token span list changes. |
| `TriggerChanged` | `Action<TokenTriggerState>?` | `null` | `set` | `callback` | Callback invoked whenever the active TokenTriggerState changes (null when no trigger is active). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `TokenSpan` (record)

A structured token inside Text spanning Start..End.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `` | Numeric value supplied by the consuming application. |

### `TokenTrigger` (record)

Descriptor for a trigger character (e.g. `@`, `#`, `/`) in TokenTextEditor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Symbol` | `Char` | `` | Numeric value supplied by the consuming application. |
| `Kind` | `string` | `` | Text data supplied by the consuming application. |
| `Position` | `TokenTriggerPosition` | `` | Structured data supplied by the consuming application. |
| `AllowSpacesInQuery` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `MaxQuerySpaces` | `int` | `` | Numeric value supplied by the consuming application. |
| `IsEnabled` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TokenTriggerPosition` (enum)

Where a TokenTrigger symbol may open an active query.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Anywhere` | `` | `0` |  |
| `AfterWhitespaceOrLineStart` | `` | `1` |  |
| `LineStart` | `` | `2` |  |

### `TokenTriggerState` (record)

Active trigger query state detected at the end of the text/caret.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Trigger` | `TokenTrigger` | `` | Structured data supplied by the consuming application. |
| `Start` | `int` | `` | Numeric value supplied by the consuming application. |
| `End` | `int` | `` | Numeric value supplied by the consuming application. |
| `Query` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Multi-line text editor that tracks structured Tokens (commands, variables, mentions) alongside plain Text, detects active trigger queries (Triggers), renders inline removable token pills, and supports atomic Backspace removal and Enter submission.

## Accessibility and interaction

- Multi-line text editor that tracks structured Tokens (commands, variables, mentions) alongside plain Text, detects active trigger queries (Triggers), renders inline removable token pills, and supports atomic Backspace removal and Enter submission.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Multi-line text editor that tracks structured Tokens (commands, variables, mentions) alongside plain Text, detects active trigger queries (Triggers), renders inline removable token pills, and supports atomic Backspace removal and Enter submission.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Command & variable token composer

Tracks structured TokenSpans with atomic deletion, trigger query detection ('/' commands and '$' variables), and quick-insert suggestions.

````csharp
new TokenTextEditor
{
    Triggers = [new TokenTrigger('/', "Command"), new TokenTrigger('$', "Variable")],
    TriggerChanged = state => activeTrigger = state,
    OnSubmit = (text, tokens) => Execute(text, tokens),
};
````

### Read-only & disabled states

Render captured templates in ReadOnly mode or lock the editor during execution.

````csharp
new TokenTextEditor { ReadOnly = true, DefaultText = text, DefaultTokens = tokens };
new TokenTextEditor { Disabled = true, DefaultText = text, DefaultTokens = tokens };
````

## Related

- [Markdown](https://awaui.com/arc/components/markdown.md): Streaming Markdown viewer backed by StreamMark with GFM, unified diff, Monarch syntax highlighting, Mermaid SVG diagrams and native RaTeX math.
- [Chat thread](https://awaui.com/arc/components/chat-thread.md): Conversational message feed with author grouping, day separators, live streaming Markdown replies, reactions and composer.
- [Code editor](https://awaui.com/arc/components/code-editor.md): Full Monaco-architecture code editor with 89 Monarch languages, 5-layer self-drawn surface, IME, multi-cursor, folding, minimap, find/replace, snippets and LSP.
- [Diff editor](https://awaui.com/arc/components/diff-editor.md): Monaco-architecture diff viewer supporting side-by-side aligned panes, inline removed-line zones, unchanged-region collapsing, moved blocks, F7 navigation and hunk revert.
- [Attachment panel](https://awaui.com/arc/components/attachment-panel.md): Multi-file attachment manager with upload progress, cancel/retry hooks, list/thumbnail toggle, category filters, rename and preview.

## Source and validation

- `src/AwA.Arc.Primitives/SpecialInputs/TokenTextEditor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
