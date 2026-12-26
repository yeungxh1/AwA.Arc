# Tone tuner

> Interactive writing tone adjuster (Concise / Friendly / Formal).

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ToneTuner`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/tone-tuner
- Canonical markdown: https://awaui.com/arc/components/tone-tuner.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need interactive writing tone adjuster (Concise / Friendly / Formal).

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
new ToneTuner
{
    Simulation = ToneTunerSimulation.CreateDefault(),
    AutoPlay = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | `set` | `configuration` | Tours voice presets automatically while Simulation plays until first user interaction. |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional width override for responsive breakpoint testing (&lt; 520 px Stacked, &lt; 400 px Compact). |
| `Debounce` | `TimeSpan` | `220 ms` | `set` | `configuration` | Quiet period after the last dial change before starting a rewrite. |
| `Labels` | `ToneTunerLabels` | `ToneTunerLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Model` | `string?` | `null` | `set` | `configuration` | The model named in the status while a rewrite runs. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides ArcThemeManager.MotionLevel (Full / Reduced / Off). |
| `OriginalText` | `string` | `"We are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration. All API endpoints remain backwards compatible."` | `set` | `configuration` | Legacy original draft property; used when Text and Simulation are not set. |
| `RecipientName` | `string` | `"Alex Rivera"` | `set` | `configuration` | Who the message is for, shown in the header with an avatar. |
| `RecipientSubject` | `string?` | `null` | `set` | `configuration` | The subject under the recipient's name (official API; takes precedence over Subject). |
| `ShowChanges` | `bool` | `true` | `set` | `configuration` | Highlights words inserted relative to the original draft via WordDiff. |
| `SimulatedLatency` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Simulated model latency when no Rewrite or Simulation latency is supplied (default 650 ms). |
| `Simulation` | `ToneTunerSimulation?` | `null` | `set` | `configuration` | Offline demo session with recipient, model, crafted versions, and simulated latency. |
| `Subject` | `string` | `"Release timeline update"` | `set` | `configuration` | The subject line under the recipient's name (legacy alias for RecipientSubject). |
| `Text` | `string?` | `null` | `set` | `configuration` | Original draft to rewrite; takes precedence over Simulation and OriginalText. |
| `Value` | `ToneSettings` | `Default (1, 1, Neutral)` | `set` | `configuration` | Current Formality (0–2), Detail (0–2), and Voice settings. |
| `Presets` | `IReadOnlyList<TonePreset>?` | `Friendly / Confident / Empathetic` | `set` | `data` | Voice preset chips shown above the sliders. |
| `OnCopied` | `Action<string>?` | `null` | `set` | `callback` | Official callback alias invoked when the user copies the current text. |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Legacy callback invoked when the user copies the current text. |
| `OnReady` | `Action<ToneTuner>?` | `null` | `set` | `callback` | Lifecycle hook invoked after mount (useful for programmatic control and tests). |
| `OnRewritten` | `Action<string, ToneSettings, bool>?` | `null` | `set` | `callback` | Official callback invoked when a rewrite lands (text, settings, isSimulated). |
| `OnToneChanged` | `Action<ToneSettings, string>?` | `null` | `set` | `callback` | Legacy callback invoked when tone changes or a rewrite lands. |
| `OnValueChanged` | `Action<ToneSettings, ToneSettings>?` | `null` | `set` | `callback` | Official callback invoked on every tone change (old, new) before debounce. |
| `Rewrite` | `Func<ToneRewriteRequest, CancellationToken, Task<string>>?` | `null` | `set` | `callback` | Async model rewrite callback; automatically cancelled when superseded. |
| `Rewriter` | `Func<string, ToneSettings, string>?` | `null` | `set` | `callback` | Legacy synchronous rewrite callback. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `ChangedWords` | `int` | `not extracted` | `get` | `read-only` | Read-only changed words state exposed by the component. |
| `DisplayedText` | `string` | `not extracted` | `get` | `read-only` | Read-only displayed text state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsStacked` | `bool` | `not extracted` | `get` | `read-only` | Read-only is stacked state exposed by the component. |
| `IsTouring` | `bool` | `not extracted` | `get` | `read-only` | Read-only is touring state exposed by the component. |
| `IsWaitingForDebounce` | `bool` | `not extracted` | `get` | `read-only` | Read-only is waiting for debounce state exposed by the component. |
| `Status` | `ToneTunerStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |
| `TourStopped` | `bool` | `not extracted` | `get` | `read-only` | Read-only tour stopped state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `TonePreset` (record)

Quick-apply voice preset chip for ToneTuner: pressing it sets Voice and moves both sliders to Formality and Detail; pressing it again returns to the neutral voice.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Voice` | `ToneVoice` | `` | Structured data supplied by the consuming application. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Formality` | `int` | `` | Numeric value supplied by the consuming application. |
| `Detail` | `int` | `` | Numeric value supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Optional 24 × 24 stroked glyph for the chip; null falls back to the default voice glyph. |

### `ToneRewriteRequest` (class)

What a ToneTuner asks its Rewrite function for.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | The original draft, the source of every rewrite. |
| `Settings` | `ToneSettings` | `` | The tone asked for. |
| `Formality` | `int` | `` | Numeric value supplied by the consuming application. |
| `Detail` | `int` | `` | Numeric value supplied by the consuming application. |
| `Voice` | `ToneVoice` | `` | Structured data supplied by the consuming application. |
| `Instructions` | `string` | `` | A ready-made instruction for the model: the tone in words, keep every fact, number and name, keep the paragraph breaks, return plain text only. |

### `ToneSettings` (record)

Multi-axis tone configuration for ToneTuner: formality and detail on three levels each (0, 1, 2) and a voice. Values outside 0–2 are clamped where they are used.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Formality` | `int` | `` | Numeric value supplied by the consuming application. |
| `Detail` | `int` | `` | Numeric value supplied by the consuming application. |
| `Voice` | `ToneVoice` | `` | Structured data supplied by the consuming application. |

### `ToneTunerLabels` (class)

Every word ToneTuner shows or says, in English by default. Replace the whole object to localize or reword; counts and announcements are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Voice` | `string` | `` | The name of the voice chip group. |
| `Formality` | `string` | `` | The formality slider's label. |
| `Detail` | `string` | `` | The detail slider's label. |
| `FormalityLevels` | `IReadOnlyList<string>` | `` | The three formality levels, spoken and shown instead of a number. |
| `DetailLevels` | `IReadOnlyList<string>` | `` | The three detail levels, spoken and shown instead of a number. |
| `VoiceName` | `Func<ToneVoice, string>` | `` | The name of each voice (the default chips' text and the status settings). |
| `Changes` | `string` | `` | The Changes switch. |
| `Reset` | `string` | `` | The Reset action button. |
| `Copy` | `string` | `` | The Copy button. |
| `Copied` | `string` | `` | The Copy button after it copied. |
| `OriginalDraft` | `string` | `` | The status while the original draft shows. |
| `Rewriting` | `Func<string, string>` | `` | The status while a rewrite runs, from the model's name. |
| `Rewritten` | `string` | `` | The status once a rewrite landed. |
| `Failed` | `string` | `` | The status when a rewrite failed. |
| `Retry` | `string` | `` | The Retry button next to a failed status. |
| `ChangedWords` | `Func<int, string>` | `` | The header's count of words that differ from the original. |
| `Settings` | `Func<ToneSettings, ToneTunerLabels, string>` | `` | The settings after the status ("Formal · Detailed · Friendly"); the voice is left out while neutral. |
| `Landed` | `Func<string, bool, string>` | `` | What the live region says when a rewrite lands: the settings, and whether it was simulated. |
| `BackToOriginal` | `string` | `` | What the live region says when the original draft comes back. |
| `FailedAnnouncement` | `Func<string, string>` | `` | What the live region says when a rewrite fails, from the error's message (may be empty). |

### `ToneTunerSimulation` (class)

A tuning session a ToneTuner plays without a model, from data you give it: a draft, who it is for, the model the status names and the rewritten versions per tone (1:1 port of official `TKCode.Arc.ToneTunerSimulation`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `` | The draft to tune, shown at the starting tone (Default). Blank lines split paragraphs. |
| `Versions` | `IReadOnlyList<ToneTunerVersion>?` | `` | The rewritten draft per tone. Keep the sentences a dial does not touch identical between versions, so only the changed ones crossfade. A tone that is missing is written by the simulation's plain rules. |
| `RecipientName` | `string?` | `` | Who the message is for, shown in the header when the card has no explicit RecipientName. |
| `RecipientSubject` | `string?` | `` | The subject under the recipient's name. |
| `Model` | `string?` | `` | The model the status names while a simulated rewrite runs, when the card has no Model. |
| `Latency` | `TimeSpan` | `` | How long a simulated rewrite pretends the model takes (650ms by default; zero answers at once). |

### `ToneTunerStatus` (enum)

Where a ToneTuner's message comes from right now.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Original` | `` | `0` | The original draft, untouched (the tone is at its starting point). |
| `Rewriting` | `` | `1` | A rewrite is waiting for the debounce or running. |
| `Rewritten` | `` | `2` | The latest rewrite has landed. |
| `Failed` | `` | `3` | The latest rewrite failed; Retry runs it again. |

### `ToneTunerVersion` (record)

One rewritten version of a ToneTunerSimulation's draft: the tone it is written in and its text.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Settings` | `ToneSettings` | `` | The tone asked for. |
| `Text` | `string` | `` | The original draft, the source of every rewrite. |

### `ToneVoice` (enum)

The voice a ToneTuner writes in.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Neutral` | `` | `0` | No particular voice: the draft's own. |
| `Friendly` | `` | `1` | Warm and approachable. |
| `Confident` | `` | `2` | Direct and sure, without hedging. |
| `Empathetic` | `` | `3` | Acknowledges how the reader feels before the facts. |

## Implementation notes

Interactive AI brand-voice &amp; writing tone tuner (1:1 fidelity rebuild of official `TKCode.Arc.ToneTuner`) engineered on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds and zero idle timers: Recipient header with avatar initials, name, subject, and retained changed-word pill badge. Voice preset chips (Friendly, Confident, Empathetic) with toggle-back-to-neutral semantics and imperative active styling (0 DOM rebuilds). Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation. Retained multi-paragraph message surface (ToneTunerMessageEngine): per-sentence crossfade (`100 ms` fade-out → atomic swap → `160 ms` fade-in) leaving unchanged sentences untouched, word-level diff highlights (`WordDiff`) fading over `160 ms`, reserved height across voices, and bounce-free `0.26 s` critically damped height spring. Footer with polite live status region (glyph + shimmering Rewriting label + settings suffix), Retry on failure, Changes switch, Reset, and Copy → Check spring morph (`1.6 s` hold). Responsive Stacked (&lt; 520 px) &amp; Compact (&lt; 400 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.

Interactive AI writing tone & brand-voice tuner with voice preset chips, Formality/Detail spring sliders, per-sentence crossfade preview, WordDiff highlights, and Copy → Check morph.

## Accessibility and interaction

- Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.

## Motion

- Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.
- Retained multi-paragraph message surface (ToneTunerMessageEngine): per-sentence crossfade (`100 ms` fade-out → atomic swap → `160 ms` fade-in) leaving unchanged sentences untouched, word-level diff highlights (`WordDiff`) fading over `160 ms`, reserved height across voices, and bounce-free `0.26 s` critically damped height spring.
- Footer with polite live status region (glyph + shimmering Rewriting label + settings suffix), Retry on failure, Changes switch, Reset, and Copy → Check spring morph (`1.6 s` hold).
- Responsive Stacked (&lt; 520 px) &amp; Compact (&lt; 400 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.

## Responsive and platform behavior

- Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.
- Retained multi-paragraph message surface (ToneTunerMessageEngine): per-sentence crossfade (`100 ms` fade-out → atomic swap → `160 ms` fade-in) leaving unchanged sentences untouched, word-level diff highlights (`WordDiff`) fading over `160 ms`, reserved height across voices, and bounce-free `0.26 s` critically damped height spring.
- Responsive Stacked (&lt; 520 px) &amp; Compact (&lt; 400 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.

## Performance

- Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive brand-voice & tone tuner

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with strictly 0 per-frame DOM rebuilds: Friendly / Confident / Empathetic voice chips, 3-stop Formality & Detail spring sliders, per-sentence crossfade message surface with WordDiff highlights & height reservation, shimmering status line, Changes switch, Reset, and Copy → Check spring morph.

````csharp
new ToneTuner
{
    Simulation = ToneTunerSimulation.CreateDefault(),
    AutoPlay = true,
};
````

### Customer support apology (multi-paragraph crossfade)

Crafted multi-paragraph versions where unchanged sentences stay completely still while changed sentences crossfade in place (100 ms out → atomic swap → 160 ms in) with rounded WordDiff highlights.

````csharp
new ToneTuner
{
    Simulation = ToneTunerSimulation.CreateSupportReply(),
    AutoPlay = false,
    Value = new ToneSettings(1, 2, ToneVoice.Empathetic),
};
````

### Compact & stacked narrow card

Below 520 px the Formality and Detail sliders stack vertically and voice chips fill one uniform row; below 400 px chip icons, the header word count, and Copy's text label drop cleanly.

````csharp
new ToneTuner
{
    Simulation = ToneTunerSimulation.CreateDefault(),
    AutoPlay = false,
    ContainerWidthOverride = 380,
    Class = "max-w-[380px]",
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/ToneTuner.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
