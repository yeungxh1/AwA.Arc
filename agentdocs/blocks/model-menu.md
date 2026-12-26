# Model menu

> Structured model and reasoning effort menu used standalone or inside ModelPicker.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `AI`
- Class: `AwA.Arc.Blocks.ModelMenu`
- Install package: `AwAUI.Arc.Blocks.Ai`
- Gallery: https://awaui.com/arc/blocks/model-menu
- Canonical markdown: https://awaui.com/arc/blocks/model-menu.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need structured model and reasoning effort menu used standalone or inside ModelPicker.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ModelMenu();
var byName = BlockRegistry.Create("ModelMenu");
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Effort` | `AiModelEffort?` | `null` | `set` | `configuration` | Controls the effort setting. |
| `SelectedModelId` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's selected model id content. |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | `set` | `data` | Model descriptors rendered or managed by the component. |
| `OnEffortChanged` | `Action<AiModelEffort>?` | `null` | `set` | `callback` | Invoked after effort changes; inspect the delegate signature for the updated value or event payload. |
| `OnSelectModel` | `Action<AiModelDescriptor>?` | `null` | `set` | `callback` | Invoked when the select model event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AiModelDescriptor` (record)

Model metadata record shared across AI &amp; Agent blocks.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `ShortName` | `string` | `` | Text data supplied by the consuming application. |
| `Provider` | `string` | `` | Text data supplied by the consuming application. |
| `ProviderDotClass` | `string` | `` | Text data supplied by the consuming application. |
| `Blurb` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string` | `` | Human-readable descriptive text. |
| `ContextTokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `MaxOutputTokens` | `long` | `` | Numeric value supplied by the consuming application. |
| `InputPricePerMillion` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `OutputPricePerMillion` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `LatencyMs` | `int` | `` | Numeric value supplied by the consuming application. |
| `Featured` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Tag` | `string?` | `` | Text data supplied by the consuming application. |
| `SupportsEffort` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultEffort` | `AiModelEffort` | `` | Structured data supplied by the consuming application. |

### `AiModelEffort` (enum)

Reasoning effort level supported by AI models in pickers, composers, and chat headers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Low` | `` | `0` |  |
| `Medium` | `` | `1` |  |
| `High` | `` | `2` |  |

## Implementation notes

Structured model and reasoning effort picker menu with featured models, effort tiers, and provider-grouped catalog.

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
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Model menu

Structured model and reasoning effort menu used standalone or inside ModelPicker.

````csharp
using AwA.Arc.Blocks;

// Direct instantiation or AOT-safe BlockRegistry lookup:
var block = new ModelMenu();
var byName = BlockRegistry.Create("ModelMenu");
````

## Related

- [AI chat](https://awaui.com/arc/blocks/ai-chat.md): A chat with an assistant that fills its container: a title menu, a model button and a new chat button on top, a thread with streamed Markdown replies, collapsible reasoning, tool chips, numbered citations and message actions, and a message box at the bottom.
- [AI composer](https://awaui.com/arc/blocks/ai-composer.md): The prompt box of an AI app: a text area that grows, slash commands and @ mentions that become tokens, attachments that upload in place, tool toggles, a model and effort menu, a character counter and a send button that becomes a stop button.
- [AI answer](https://awaui.com/arc/blocks/ai-answer.md): A page that answers one question like an article: reasoning, source cards, a streamed answer with headings, lists, a table, code and numbered citations that light the sentence they support, then actions, related questions and a follow-up box.
- [Model picker](https://awaui.com/arc/blocks/model-picker.md): Choose a model and its reasoning effort from one compact pill: featured models with a note each, an effort setting, every other model by provider, and a summary of what the choice costs.
- [Model arena](https://awaui.com/arc/blocks/model-arena.md): A blind test of two models: one prompt goes to two anonymous models, both answers stream in at the same pace, and the models are revealed after the vote, with time to first token, speed and cost per answer and a standings list.

## Source and validation

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelMenu.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
