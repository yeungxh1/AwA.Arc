# Install snippet

> Tabbed CLI / NuGet / SDK install snippet card.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.InstallSnippet`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/install-snippet
- Canonical markdown: https://awaui.com/arc/components/install-snippet.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need tabbed CLI / NuGet / SDK install snippet card.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new InstallSnippet
{
    Title = "Get started in 30 seconds",
    Description = "Three steps to your first event.",
    Version = "v2.4.0",
}
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ApiKey` | `string?` | `null` | `set` | `configuration` | Optional pre-supplied API key (hides Generate key button when non-empty). |
| `CompactWidth` | `double` | `380` | `set` | `configuration` | Below this width framework tabs drop marks and version pill hides (default 380 px). |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional container width override for responsive breakpoint testing. |
| `Description` | `string` | `"Three steps to your first event."` | `set` | `configuration` | Short subtitle under the title. |
| `KeyPlaceholder` | `string` | `"YOUR_API_KEY"` | `set` | `configuration` | Placeholder token shown before generating a key (default `"YOUR_API_KEY"`). |
| `Labels` | `InstallSnippetLabels` | `Default` | `set` | `configuration` | All visible UI strings and screen-reader announcements. |
| `MaskApiKey` | `bool` | `false` | `set` | `configuration` | Masks the active API key in displayed code while keeping clipboard copy unmasked. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance override. |
| `NarrowWidth` | `double` | `460` | `set` | `configuration` | Below this width padding tightens and package manager tabs show monograms only (default 460 px). |
| `PackageManager` | `InstallSnippetPackageManager` | `Npm` | `set` | `configuration` | JS package manager for step 1 (Npm, Pnpm, Yarn, Bun). |
| `SelectedFramework` | `string?` | `"node"` | `set` | `configuration` | Active framework tab id. |
| `Simulation` | `InstallSnippetSimulation?` | `null` | `set` | `configuration` | Demo SDK frameworks and invented key prefix when Frameworks is not set. |
| `Title` | `string` | `"Get started in 30 seconds"` | `set` | `configuration` | Card heading. |
| `Version` | `string?` | `"v2.4.0"` | `set` | `configuration` | SDK version pill text; null or empty hides the pill. |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>?` | `DefaultFrameworks` | `set` | `data` | SDK framework tabs (Node.js, Python, Go, cURL, .NET by default); supports 3-step InstallSnippetFile definitions. |
| `AsyncKeyGenerator` | `Func<CancellationToken, Task<string>>?` | `null` | `set` | `callback` | Optional asynchronous custom key factory supporting cancellation &amp; failure recovery (official TKCode.Arc API). |
| `KeyGenerator` | `Func<string>?` | `null` | `set` | `callback` | Optional synchronous custom key factory (existing API). |
| `OnCopied` | `Action<string, string>?` | `null` | `set` | `callback` | Invoked when the user copies a command or snippet (`"install"` / `"key"` / `"code"`, text). |
| `OnFrameworkChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user switches frameworks. |
| `OnKeyGenerated` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a new API key is generated. |
| `OnKeyGeneratedDetail` | `Action<string, bool>?` | `null` | `set` | `callback` | Invoked when a new API key is generated, including whether it was simulated. |
| `OnPackageManagerChanged` | `Action<InstallSnippetPackageManager>?` | `null` | `set` | `callback` | Invoked when the user switches JS package managers. |
| `OnReady` | `Action<InstallSnippet>?` | `null` | `set` | `callback` | Invoked once mounted (useful for imperative control and fidelity testing). |
| `OnStepCopied` | `Action<InstallSnippetStep, string>?` | `null` | `set` | `callback` | Invoked when a step's snippet is copied (official step enum + exact clipboard text). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentKey` | `string?` | `not extracted` | `get` | `read-only` | Read-only current key state exposed by the component. |
| `IsKeyMasked` | `bool` | `not extracted` | `get` | `read-only` | Read-only is key masked state exposed by the component. |
| `KeyState` | `InstallSnippetKeyState` | `not extracted` | `get` | `read-only` | Read-only key state state exposed by the component. |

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

### `InstallSnippetFile` (record)

One snippet of an InstallSnippetFramework: the file it goes in, its code, and one line saying what to do with it. Write `{{key}}` (or `{{KEY}}`) where the API key goes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `FileName` | `string?` | `` | Text data supplied by the consuming application. |
| `Code` | `string?` | `` | Optional explicit step 3 snippet (the code that sends the first request/event). |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Language` | `string?` | `` | Optional explicit highlighting language for step 3 (inferred from FileName when null). |

### `InstallSnippetFramework` (record)

One SDK framework tab inside InstallSnippet. Backward-compatible with the 7-argument constructor while also supporting full 3-step InstallSnippetFile definitions (Install, Key, Code) matching official `TKCode.Arc.InstallSnippetFramework`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `UsesJsPackageManager` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `PackageName` | `string` | `` | Text data supplied by the consuming application. |
| `InstallCommand` | `string` | `` | Text data supplied by the consuming application. |
| `FileName` | `string` | `` | Text data supplied by the consuming application. |
| `CodeTemplate` | `string` | `` | Text data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `` | Optional custom 24×24 stroked SVG mark; null uses the built-in mark for known ids. |
| `Install` | `InstallSnippetFile?` | `` | Optional explicit step 1 snippet when UsesJsPackageManager is false. |
| `Key` | `InstallSnippetFile?` | `` | Optional explicit step 2 snippet (where the API key goes, with `{{key}}`). |
| `Code` | `InstallSnippetFile?` | `` | Optional explicit step 3 snippet (the code that sends the first request/event). |
| `PackagesDescription` | `string?` | `` | Optional step 1 description when installing packages via npm/pnpm/yarn/bun. |
| `Language` | `string?` | `` | Optional explicit highlighting language for step 3 (inferred from FileName when null). |

### `InstallSnippetKeyState` (enum)

Key provisioning state in InstallSnippet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Placeholder` | `` | `0` | No key has been provisioned yet (alias for Idle). |
| `Idle` | `` | `0` | No key has been asked for yet (or the app passes its own key). |
| `Generating` | `` | `1` | The key generator is running. |
| `Ready` | `` | `2` | A key was generated and is in the snippets. |
| `Failed` | `` | `3` | The key generator failed; the button reads Try again. |

### `InstallSnippetLabels` (class)

Every word InstallSnippet shows or says, in English by default (the card's title, description, and version are properties of the card). Replace the whole object to localize or reword. 1:1 port of official `TKCode.Arc.InstallSnippetLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `InstallTitle` | `string` | `` | The title of step 1. |
| `KeyTitle` | `string` | `` | The title of step 2. |
| `CodeTitle` | `string` | `` | The title of step 3. |
| `InstallDescription` | `string` | `` | Step 1's line when the snippet has no description of its own. |
| `KeyDescription` | `string` | `` | Step 2's line when the snippet has no description of its own. |
| `CodeDescription` | `string` | `` | Step 3's line when the snippet has no description of its own. |
| `Terminal` | `string` | `` | The file name of a package install command. |
| `GenerateKey` | `string` | `` | The Generate key button before a key exists. |
| `NewKey` | `string` | `` | The button once a key was generated (it asks for another). |
| `TryAgain` | `string` | `` | The button after the key generator failed. |
| `MaskKey` | `string` | `` | Label for the mask/reveal button when the key is currently visible. |
| `RevealKey` | `string` | `` | Label for the mask/reveal button when the key is currently masked. |
| `KeyHint` | `string` | `` | The line under the key snippet before a key exists, when the app creates real keys. |
| `SimulatedHint` | `string` | `` | The line under the key snippet when no key generator is set: keys are invented on the spot. |
| `Creating` | `string` | `` | The line while the key generator runs. |
| `Created` | `string` | `` | The line once a real key is in the snippets. |
| `CreatedSimulated` | `string` | `` | The line once an invented key is in the snippets. |
| `KeyError` | `string` | `` | The line when the key generator failed without a message of its own. |
| `Frameworks` | `string` | `` | The name of the framework tab list. |
| `PackageManagers` | `string` | `` | The name of the package manager tab list. |
| `Steps` | `string` | `` | The name of the steps list (the framework tab panel). |
| `StepName` | `Func<int, int, string>` | `` | The name of a step: its number and the count ("Step 1 of 3"). |
| `DoneTitle` | `Func<string, string>` | `` | The spoken title of a finished step ("Install, done"). |
| `CopyInstall` | `string` | `` | The copy button of step 1. |
| `CopyKey` | `string` | `` | The copy button of step 2. |
| `CopyCode` | `string` | `` | The copy button of step 3. |
| `FrameworkShown` | `Func<string, string>` | `` | Announced when the reader picks a framework ("Showing Python"). |
| `PackageManagerShown` | `Func<string, string>` | `` | Announced when the reader picks a package manager ("Using pnpm"). |
| `KeyAnnouncement` | `string` | `` | Announced when a real key is in the snippets. |
| `SimulatedKeyAnnouncement` | `string` | `` | Announced when an invented key is in the snippets. |
| `PackageManagerNames` | `IReadOnlyList<string>` | `` | The names of the package managers, in the order of InstallSnippetPackageManager. |

### `InstallSnippetPackageManager` (enum)

JavaScript package manager selector for step 1 of InstallSnippet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Npm` | `` | `0` | `npm install`. |
| `Pnpm` | `` | `1` | `pnpm add`. |
| `Yarn` | `` | `2` | `yarn add`. |
| `Bun` | `` | `3` | `bun add`. |

### `InstallSnippetSimulation` (class)

A simulated SDK for an InstallSnippet that has no explicit Frameworks, for demos and prototypes: the framework tabs it shows and the prefix of the keys its simulated Generate key invents (nothing is created or sent, and step 2 says so).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>` | `` | The framework tabs, in order (write `{{key}}` where the key goes). |
| `KeyPrefix` | `string` | `` | The prefix of an invented key, such as `"demo_"`: make it obvious that the key is not real. |

### `InstallSnippetStep` (enum)

One of the three numbered steps of an InstallSnippet.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Install` | `` | `0` | Optional explicit step 1 snippet when UsesJsPackageManager is false. |
| `Key` | `` | `1` | Optional explicit step 2 snippet (where the API key goes, with `{{key}}`). |
| `Code` | `` | `2` | Optional explicit step 3 snippet (the code that sends the first request/event). |

## Implementation notes

Interactive SDK quickstart &amp; API-key onboarding card (1:1 port of official `TKCode.Arc.InstallSnippet`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Gliding framework tabs (Node.js, Python, Go, cURL, .NET, or custom) and JS package-manager tabs (npm, pnpm, yarn, bun) with a critically damped 0.24 s spring highlight pill and roving keyboard focus. Three numbered steps on a vertical rail (Install, Add your key, Ship) whose markers smoothly morph into accented checkmarks as each step is copied. Syntax-highlighted monospace code blocks (Arc Light/Dark OKLCH palette) reserving the tallest snippet's line count so switching frameworks never shifts layout, with live inline `{{key}}` wipe-in (340 ms) + tint fade (240 ms) and live API key Mask/Reveal toggle. One-click Copy → Check spring-morphing buttons on every step, Generate / New / Try again key workflow with sync or async AsyncKeyGenerator + simulated demo fallback, crossfading key status line, responsive Narrow (&lt; 460 px) and Compact (&lt; 380 px) breakpoints, and `Full`/`Reduced`/`Off` motion compliance.

1:1 fidelity Arc InstallSnippet built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

## Accessibility and interaction

- Interactive SDK quickstart &amp; API-key onboarding card (1:1 port of official `TKCode.Arc.InstallSnippet`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Gliding framework tabs (Node.js, Python, Go, cURL, .NET, or custom) and JS package-manager tabs (npm, pnpm, yarn, bun) with a critically damped 0.24 s spring highlight pill and roving keyboard focus.

## Motion

- Interactive SDK quickstart &amp; API-key onboarding card (1:1 port of official `TKCode.Arc.InstallSnippet`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Gliding framework tabs (Node.js, Python, Go, cURL, .NET, or custom) and JS package-manager tabs (npm, pnpm, yarn, bun) with a critically damped 0.24 s spring highlight pill and roving keyboard focus.
- Three numbered steps on a vertical rail (Install, Add your key, Ship) whose markers smoothly morph into accented checkmarks as each step is copied.
- Syntax-highlighted monospace code blocks (Arc Light/Dark OKLCH palette) reserving the tallest snippet's line count so switching frameworks never shifts layout, with live inline `{{key}}` wipe-in (340 ms) + tint fade (240 ms) and live API key Mask/Reveal toggle.
- One-click Copy → Check spring-morphing buttons on every step, Generate / New / Try again key workflow with sync or async AsyncKeyGenerator + simulated demo fallback, crossfading key status line, responsive Narrow (&lt; 460 px) and Compact (&lt; 380 px) breakpoints, and `Full`/`Reduced`/`Off` motion compliance.

## Responsive and platform behavior

- Syntax-highlighted monospace code blocks (Arc Light/Dark OKLCH palette) reserving the tallest snippet's line count so switching frameworks never shifts layout, with live inline `{{key}}` wipe-in (340 ms) + tint fade (240 ms) and live API key Mask/Reveal toggle.
- One-click Copy → Check spring-morphing buttons on every step, Generate / New / Try again key workflow with sync or async AsyncKeyGenerator + simulated demo fallback, crossfading key status line, responsive Narrow (&lt; 460 px) and Compact (&lt; 380 px) breakpoints, and `Full`/`Reduced`/`Off` motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive 3-step SDK quickstart

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: gliding framework & package-manager tabs, syntax-highlighted snippets reserving max line height, live {{key}} wipe-in + Mask/Reveal toggle, and Copy → Check spring morph.

````csharp
new InstallSnippet
{
    Title = "Get started in 30 seconds",
    Description = "Three steps to your first event.",
    Version = "v2.4.0",
}
````

### Signed-in reader with pre-supplied & masked API key

When ApiKey is supplied, the Generate key button and status hint hide automatically while the Mask/Reveal button lets users inspect or mask their live key in place without affecting clipboard copy.

````csharp
new InstallSnippet
{
    SelectedFramework = "python",
    ApiKey = "arc_live_8c4e2a1f9b7d6e5c3a2b",
    MaskApiKey = true,
}
````

### Compact & Narrow responsive cards

Below 460 px (Narrow) card padding tightens and package-manager tabs switch to monograms; below 380 px (Compact) framework marks and the version pill hide cleanly.

````csharp
new InstallSnippet { ContainerWidthOverride = 350 }
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Growth/Ai/InstallSnippet.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
