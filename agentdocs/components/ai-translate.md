# AI translate

> Side-by-side live AI language translation widget.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AiTranslate`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/ai-translate
- Canonical markdown: https://awaui.com/arc/components/ai-translate.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need side-by-side live AI language translation widget.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new AiTranslate
{
    Simulation = AiTranslateSimulation.CreateDefault(),
    AutoPlay = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Author` | `AiTranslateAuthor?` | `null` | `set` | `configuration` | Author name, role, and optional avatar shown in the byline. |
| `AuthorName` | `string` | `"Kenji Sato"` | `set` | `configuration` | Legacy author name used when Author and Simulation are not set. |
| `AuthorRole` | `string` | `"Release Lead"` | `set` | `configuration` | Legacy author role used when Author and Simulation are not set. |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Tours languages automatically until first user pointer/key interaction. |
| `CompactWidth` | `double` | `380` | `set` | `configuration` | Below this width the language chip shows only the language name (default 380 px). |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional width override for deterministic responsive testing. |
| `HideAuthor` | `bool` | `false` | `set` | `configuration` | When true, hides the author byline even when legacy AuthorName has a default value. |
| `IsSimulated` | `bool?` | `null` | `set` | `configuration` | Appends "Simulated, nothing was sent" to polite announcements. Null defaults to true without a live translator. |
| `Labels` | `AiTranslateLabels` | `AiTranslateLabels.Default` | `set` | `configuration` | Localization and screen-reader wording for all labels. |
| `ModelName` | `string?` | `"Arc Translate · Sonnet"` | `set` | `configuration` | Model credited in the idle status line. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides theme motion level (Full, Reduced, Off). |
| `NarrowWidth` | `double` | `470` | `set` | `configuration` | Below this width the status line drops under the actions and padding tightens (default 470 px). |
| `Simulation` | `AiTranslateSimulation?` | `null` | `set` | `configuration` | Self-playing message, byline, translations, and autoplay tour. |
| `SourceLanguage` | `AiTranslateLanguage?` | `null` | `set` | `configuration` | Explicit source language (Written in), or null to auto-detect (Detected). |
| `Text` | `string?` | `null` | `set` | `configuration` | Original message text; changing it clears cached translations. |
| `Timestamp` | `string?` | `"14:22"` | `set` | `configuration` | Timestamp shown after the author's role in the byline. |
| `Value` | `AiTranslateLanguage?` | `null` | `set` | `configuration` | Controlled target language; null or source shows the original. |
| `Languages` | `IReadOnlyList<AiTranslateLanguage>?` | `null` | `set` | `data` | Offered languages in order; defaults to all 6 with source included. |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `null` | `set` | `data` | Pre-computed translations streamed by the built-in simulation. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Fired when the Copy button is clicked with the visible text. |
| `OnLanguageChanged` | `Action<AiTranslateLanguage, bool>?` | `null` | `set` | `callback` | Fired when the reader picks a language or toggles original. |
| `OnReady` | `Action<AiTranslate>?` | `null` | `set` | `callback` | Callback invoked once the component mounts (useful for imperative control and tests). |
| `OnTranslated` | `Action<AiTranslateLanguage, string>?` | `null` | `set` | `callback` | Fired when a translation finishes streaming and is cached. |
| `OnTranslationFailed` | `Action<AiTranslateFailedEvent>?` | `null` | `set` | `callback` | Fired when a translation fails (never for cancelled requests). |
| `Translator` | `Func<AiTranslateRequest, IAsyncEnumerable<string>>?` | `null` | `set` | `callback` | Async streaming translator receiving text, source, target, and CancellationToken. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `DisplayedText` | `string` | `not extracted` | `get` | `read-only` | Read-only displayed text state exposed by the component. |
| `EffectiveSourceLanguage` | `AiTranslateLanguage` | `not extracted` | `get` | `read-only` | Read-only effective source language state exposed by the component. |
| `FailureMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only failure message state exposed by the component. |
| `HasActiveTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active timer state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsCopied` | `bool` | `not extracted` | `get` | `read-only` | Read-only is copied state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `LastTranslated` | `AiTranslateLanguage?` | `not extracted` | `get` | `read-only` | Read-only last translated state exposed by the component. |
| `ShownLanguage` | `AiTranslateLanguage` | `not extracted` | `get` | `read-only` | Read-only shown language state exposed by the component. |
| `ShownText` | `string` | `not extracted` | `get` | `read-only` | Read-only shown text state exposed by the component. |
| `State` | `AiTranslateState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |
| `StreamedText` | `string` | `not extracted` | `get` | `read-only` | Read-only streamed text state exposed by the component. |
| `TranslatingTo` | `AiTranslateLanguage?` | `not extracted` | `get` | `read-only` | Read-only translating to state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AiTranslateAuthor` (class)

Who wrote the text of an AiTranslate card, shown in its byline.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The person's name; the avatar shows its initials. |
| `Role` | `string?` | `` | A role or title shown after the name, for example "Release Lead". |
| `AvatarUrl` | `string?` | `` | Optional avatar image source URI; initials are shown without one. |

### `AiTranslateFailedEvent` (record)

Payload when a translation fails (cancelled requests never raise this).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `From` | `AiTranslateLanguage` | `` | Structured data supplied by the consuming application. |
| `To` | `AiTranslateLanguage` | `` | Structured data supplied by the consuming application. |
| `Message` | `string` | `` | Text data supplied by the consuming application. |
| `Exception` | `Exception?` | `` | Structured data supplied by the consuming application. |

### `AiTranslateLabels` (class)

Every word AiTranslate shows or announces, in English by default. 1:1 port of official `TKCode.Arc.AiTranslateLabels` plus Copy / Copied labels.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Translate` | `string` | `` | The picker's label while the original is on screen. |
| `TranslateTo` | `string` | `` | The accessible name of the language selector. |
| `Original` | `string` | `` | The note for the source language. |
| `ShowOriginal` | `string` | `` | The toggle while a translation is on screen. |
| `ShowTranslation` | `string` | `` | The toggle while the original is on screen and a translation is remembered. |
| `Retry` | `string` | `` | The button after a failure. |
| `Failed` | `string` | `` | The status after a failure. |
| `ShowingOriginal` | `string` | `` | The status while the original is on screen after a translation. |
| `Copy` | `string` | `` | Copy button accessible label. |
| `Copied` | `string` | `` | Copy button accessible label while showing confirmation. |
| `TranslatingTo` | `Func<string, string>` | `` | The status while a translation streams, from the language's English name: "Translating to German". |
| `TranslatedFrom` | `Func<string, string>` | `` | The status of a finished translation, from the source language's English name: "Translated from French". |
| `Simulated` | `string` | `` | Added to every announcement while the translations are simulated. |
| `Detected` | `Func<string, string>` | `` | The chip when the language was detected from the text: "Detected · French". |
| `WrittenIn` | `Func<string, string>` | `` | The chip when the app passed the language: "Written in French". |
| `Missing` | `Func<string, string>` | `` | The failure when no ready translation exists for a language and no translator is set. |
| `Region` | `Func<string, string>` | `` | The card's accessible name, from the author's name (null without a byline). |
| `LanguageName` | `Func<AiTranslateLanguage, string>` | `` | A language's English name for statuses and the chip: "German". |
| `NativeName` | `Func<AiTranslateLanguage, string>` | `` | A language's own name for the language pills: "Deutsch". |

### `AiTranslateLanguage` (enum)

Language supported by AiTranslate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `English` | `` | `0` | English (en). |
| `German` | `` | `1` | German, Deutsch (de). |
| `French` | `` | `2` | French, Français (fr). |
| `Spanish` | `` | `3` | Spanish, Español (es). |
| `Japanese` | `` | `4` | Japanese, 日本語 (ja). |
| `Portuguese` | `` | `5` | Portuguese, Português (pt). |

### `AiTranslateRequest` (record)

One translation the card asks your Translator for.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `From` | `AiTranslateLanguage` | `` | Structured data supplied by the consuming application. |
| `To` | `AiTranslateLanguage` | `` | Structured data supplied by the consuming application. |
| `CancellationToken` | `CancellationToken` | `` | Structured data supplied by the consuming application. |

### `AiTranslateSimulation` (class)

A message an AiTranslate plays without a translator, from data you give it: the text, its byline, the model credited, and translations made ahead of time. 1:1 port of official `TKCode.Arc.AiTranslateSimulation`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `` | The message, in its original language. |
| `SourceLanguage` | `AiTranslateLanguage?` | `` | The language of Text; null detects it from the text and the chip reads Detected. |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `` | The translations streamed when a language is picked. A language that is missing shows the failure. |
| `Author` | `AiTranslateAuthor?` | `` | Who wrote the message, shown in the byline; null shows no byline. |
| `Timestamp` | `string?` | `` | Shown after the author's role, for example "14:22" or "Oct 27, 09:14". |
| `ModelName` | `string?` | `` | The model credited in the status line (its idle label), when the card has no ModelName. |
| `Tour` | `IReadOnlyList<AiTranslateLanguage>?` | `` | The languages the self-playing tour picks in turn before it shows the original again, and loops. Null tours every language that has a translation, in the picker's order. |

### `AiTranslateState` (enum)

Translation display state of AiTranslate.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Original` | `` | `0` | The text in its own language. |
| `Translating` | `` | `1` | A translation is streaming in over the dimmed text. |
| `Translated` | `` | `2` | A finished translation. |
| `Failed` | `` | `3` | The last translation failed: the previous text is back, with Couldn't translate and Retry. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Inline AI message translator (1:1 fidelity rebuild of official `TKCode.Arc.AiTranslate`) engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds and zero idle timers: Author byline with avatar initials, role &amp; timestamp, and auto-detected (`Detected · Lang`) or explicit (`Written in Lang`) source language badge (hides cleanly when no text; condenses below 380 px). In-place streaming paragraph (AiTranslateParagraphEngine): dims old text to 45% over 200 ms, streams chunks every 34 ms with 140 ms per-chunk fade-in, retires one old sentence per new sentence, crossfades cached/original swaps (100 ms out / 160 ms in + 2 px rise), and springs height on a critically damped 0.24 s spring. Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction. Responsive Narrow (&lt; 470 px) &amp; Compact (&lt; 380 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- In-place streaming paragraph (AiTranslateParagraphEngine): dims old text to 45% over 200 ms, streams chunks every 34 ms with 140 ms per-chunk fade-in, retires one old sentence per new sentence, crossfades cached/original swaps (100 ms out / 160 ms in + 2 px rise), and springs height on a critically damped 0.24 s spring.
- Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction.
- Responsive Narrow (&lt; 470 px) &amp; Compact (&lt; 380 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.

## Responsive and platform behavior

- Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction.
- Responsive Narrow (&lt; 470 px) &amp; Compact (&lt; 380 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.

## Performance

- In-place streaming paragraph (AiTranslateParagraphEngine): dims old text to 45% over 200 ms, streams chunks every 34 ms with 140 ms per-chunk fade-in, retires one old sentence per new sentence, crossfades cached/original swaps (100 ms out / 160 ms in + 2 px rise), and springs height on a critically damped 0.24 s spring.
- Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Inline AI translator with gliding language pills

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with strictly 0 per-frame DOM rebuilds: auto-detected source badge, 0.24 s gliding language pill highlight, 34 ms chunked streaming with 140 ms per-chunk fade-in & sentence retirement, 0.24 s critically damped height spring, cached Original ↔ Translated crossfade, and Copy → Check spring morph.

````csharp
new AiTranslate
{
    Simulation = AiTranslateSimulation.CreateDefault(),
    AutoPlay = true,
};
````

### Multi-sentence French auto-detection & height spring

When SourceLanguage is null, AiTranslate detects the language automatically (Detected · French). Switching between French, English, and Japanese demonstrates sentence-by-sentence old-text retirement and the critically damped height spring.

````csharp
new AiTranslate
{
    Simulation = AiTranslateSimulation.CreateFrenchMultiSentence(),
    AutoPlay = false,
};
````

### Compact width & Reduced motion

Below 470 px the status line drops under the action controls and padding tightens; below 380 px the source chip condenses to just the language name. Under Reduced motion, springs and crossfades settle immediately.

````csharp
new AiTranslate
{
    Simulation = AiTranslateSimulation.CreateDefault(),
    AutoPlay = false,
    ContainerWidthOverride = 360,
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiTranslate.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
