# Design to code

> Visual wireframe-to-code generation preview panel.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.DesignToCode`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Multimodal`
- Gallery: https://awaui.com/arc/ai/design-to-code
- Canonical markdown: https://awaui.com/arc/components/design-to-code.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need visual wireframe-to-code generation preview panel.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMultimodalControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new DesignToCode
{
    ShowTargetTabs = true,
    AutoPlay = true,
    OnCompleted = code => Console.WriteLine($"Generated {code.Length} chars"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AcceptedFileTypes` | `string` | `"image/png,image/jpeg,image/webp"` | `set` | `configuration` | Accepted image file types (MIME types, `image/*`, or extensions). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Loops the built-in simulation under Full motion (plays once under Reduced/Off) and stops on first interaction. |
| `FileName` | `string` | `"PricingCard.tsx"` | `set` | `configuration` | The generated file name shown in the code header, status line, and copy button label. |
| `Labels` | `DesignToCodeLabels` | `Default` | `set` | `configuration` | All localizable UI strings, status formatters, and screen-reader announcements. |
| `Language` | `string` | `"tsx"` | `set` | `configuration` | Syntax highlighting language (e.g. `tsx`, `cs`, `html`, `vue`). |
| `MaxFileSize` | `long` | `10485760` | `set` | `configuration` | Maximum accepted file size in bytes (10 MB by default). |
| `Model` | `DesignToCodeModel?` | `null` | `set` | `configuration` | Model credited in the output header (display name, SVG mark, optional tint). |
| `ModelName` | `string` | `"Claude Sonnet · Vision"` | `set` | `configuration` | Legacy/convenience model display name. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `SelectedTargetId` | `string?` | `"tsx"` | `set` | `configuration` | Active output framework target id. |
| `ShowTargetTabs` | `bool` | `false` | `set` | `configuration` | Shows framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS) in the output pane. |
| `Simulation` | `DesignToCodeSimulation?` | `Default Pricing Card` | `set` | `configuration` | Built-in simulation played when no Generator is wired (sketch, 5 regions, TSX/AwAUI/HTML targets, interactive preview). |
| `Source` | `DesignToCodeSource?` | `Sample pricing card` | `set` | `configuration` | Design image bitmap or theme-aware sketch; set null explicitly to open on the drop zone. |
| `SourceName` | `string` | `"pricing-card.png"` | `set` | `configuration` | Legacy/convenience design display name (overrides sample source name when set explicitly). |
| `View` | `DesignToCodeView` | `Code` | `set` | `configuration` | Active output layer (Code or Preview) with 100 ms / 160 ms crossfade. |
| `CodeLines` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Legacy/convenience custom code lines list used during built-in simulation runs. |
| `Regions` | `IReadOnlyList<DesignToCodeRegion>?` | `null` | `set` | `data` | Legacy/convenience custom regions list used during built-in simulation runs. |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `null` | `set` | `data` | Optional output framework target tabs (defaults to simulation targets when ShowTargetTabs is true). |
| `DesignFileImporter` | `Func<CancellationToken, Task<DesignToCodeSource>>?` | `null` | `set` | `callback` | Custom async design-file importer for the footer Import button. |
| `Generator` | `Func<DesignToCodeSource, DesignToCodeContext, Task>?` | `null` | `set` | `callback` | Custom async generator calling AddRegion and Write with CancellationToken support. |
| `OnChooseFileRequested` | `Func<bool>?` | `null` | `set` | `callback` | Invoked when the choose file requested event occurs; inspect the delegate signature for its event payload. |
| `OnCompleted` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the completed event occurs; inspect the delegate signature for its event payload. |
| `OnCompletedArgs` | `Action<DesignToCodeCompletedEventArgs>?` | `null` | `set` | `callback` | Invoked when the completed args event occurs; inspect the delegate signature for its event payload. |
| `OnCopied` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the copied event occurs; inspect the delegate signature for its event payload. |
| `OnPhaseChanged` | `Action<DesignToCodePhase>?` | `null` | `set` | `callback` | Invoked after phase changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<DesignToCode>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnTargetChanged` | `Action<DesignToCodeTarget>?` | `null` | `set` | `callback` | Invoked after target changes; inspect the delegate signature for the updated value or event payload. |
| `OnViewChanged` | `Action<DesignToCodeView>?` | `null` | `set` | `callback` | Invoked after view changes; inspect the delegate signature for the updated value or event payload. |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node>?` | `null` | `set` | `callback` | Custom live preview renderer invoked when the Preview tab opens after a finished run. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Code` | `string` | `not extracted` | `get` | `read-only` | Read-only code state exposed by the component. |
| `DetectedRegions` | `IReadOnlyList<DesignToCodeRegion>` | `not extracted` | `get` | `read-only` | Read-only detected regions state exposed by the component. |
| `ErrorMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only error message state exposed by the component. |
| `Phase` | `DesignToCodePhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |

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

### `DesignToCodeCompletedEventArgs` (record)

Completion payload for OnCompletedArgs.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `` | The generated code. |
| `Design` | `DesignToCodeSource` | `` | Structured data supplied by the consuming application. |
| `LineCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `` | Structured data supplied by the consuming application. |

### `DesignToCodeContext` (class)

Context passed to Generator: a cancellation token, AddRegion for each detected layout region, and Write for each streamed code chunk. Calls after the run ends are ignored.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the run is stopped or replaced. |

### `DesignToCodeLabels` (class)

Every word DesignToCode shows or announces, in English by default (1:1 port of official `TKCode.Arc.DesignToCodeLabels`). Replace the whole object to localize or reword; sentences with values are format functions so the word order can change.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | The card's accessible name. |
| `Design` | `string` | `` | The design side's heading and group name. |
| `Output` | `string` | `` | The output side's group name. |
| `Sample` | `string` | `` | The tag after the sample design's name. |
| `DesignFile` | `string` | `` | The tag after an imported frame's name. |
| `DropTitle` | `string` | `` | The drop zone's heading. |
| `DropHint` | `Func<string, string, string>` | `` | The drop zone's hint, from the accepted types ("PNG, JPEG or WebP") and the size limit ("10 MB"). |
| `ChooseFile` | `string` | `` | The drop zone's file picker button. |
| `UseSample` | `string` | `` | The drop zone's sample button. |
| `DropCover` | `string` | `` | The cover shown while a file is dragged over the design side. |
| `Remove` | `string` | `` | The name of the button that removes the design. |
| `Import` | `string` | `` | The footer's import button (also its accessible name when it shows only its icon). |
| `Generate` | `string` | `` | The main action before a run. |
| `Stop` | `string` | `` | The main action while a run analyzes or writes. |
| `Regenerate` | `string` | `` | The main action after a finished or stopped run. |
| `TryAgain` | `string` | `` | The main action after a failed run. |
| `Code` | `string` | `` | The Code segment of the view toggle. |
| `Preview` | `string` | `` | The Preview segment of the view toggle. |
| `ViewToggle` | `string` | `` | The view toggle's accessible name. |
| `Copy` | `Func<string, string>` | `` | The copy button's accessible name, from the file name. |
| `CodeArea` | `Func<string, string>` | `` | The code area's accessible name, from the file name. |
| `Busy` | `string` | `` | The code area's status while code streams in (its busy state). |
| `Screenshot` | `Func<string, string>` | `` | The screenshot's accessible name, from the design's name. |
| `RegionTag` | `Func<string, string>` | `` | A region tag's accessible name, from the region's label ("Price: show its code"). |
| `StatusEmpty` | `string` | `` | The status with no design. |
| `StatusReady` | `string` | `` | The status with a design and no run yet. |
| `StatusAnalyzing` | `string` | `` | The status while the design is analyzed. |
| `StatusWriting` | `string` | `` | The status while code is written. |
| `StatusDone` | `string` | `` | The status of a finished run. |
| `StatusStopped` | `string` | `` | The status of a stopped run. |
| `Regions` | `Func<int, string>` | `` | The meta text while analyzing or writing, from the regions found so far ("5 regions"). |
| `DoneMeta` | `Func<int, TimeSpan, string>` | `` | The meta text of a finished run, from its lines and time ("52 lines in 3.4s"). |
| `StoppedMeta` | `string` | `` | The meta text of a stopped run. |
| `PlaceholderEmpty` | `string` | `` | The code side before a design is added. |
| `PlaceholderReady` | `Func<string, string>` | `` | The code side with a design and no run yet, from the file name. |
| `PlaceholderAnalyzing` | `string` | `` | The code side while the design is analyzed and no code has arrived. |
| `PreviewPending` | `string` | `` | The preview side before the code is finished. |
| `PreviewUnavailable` | `string` | `` | The preview side when there is code but nothing renders it. |
| `WrongType` | `Func<string, string>` | `` | The error for a file of another type, from the accepted types ("PNG, JPEG or WebP"). |
| `TooLarge` | `Func<string, string>` | `` | The error for a file over the limit, from the limit ("10 MB"). |
| `Unreadable` | `string` | `` | The error for a file that cannot be read. |
| `Failed` | `Func<string, string>` | `` | The error of a failed run, from the reason ("Generation failed: timeout. Try again."). |
| `ImportFailed` | `Func<string, string>` | `` | The error of a design file import that failed, from the reason. |
| `AnnounceAnalyzing` | `string` | `` | Announced when a run starts. |
| `AnnounceRegions` | `Func<IReadOnlyList<string>, string>` | `` | Announced when writing starts, from the labels of the regions found. |
| `AnnounceDone` | `Func<int, TimeSpan, string>` | `` | Announced when a run finishes, from its lines and time. |
| `AnnounceStopped` | `string` | `` | Announced when a run is stopped. |
| `AnnounceSource` | `Func<string, string>` | `` | Announced when a design is added, from its name. |
| `SimulationNote` | `string` | `` | Added to announcements of a simulated run or import. |
| `Copied` | `string` | `` | Announced when code is copied. |

### `DesignToCodeModel` (record)

Model or agent identity credited in the output header of DesignToCode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The file or frame name shown on the design side ("pricing-card.png"). |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `DesignToCodePhase` (enum)

Pipeline phase of a DesignToCode conversion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Empty` | `` | `0` | No design yet: the design side shows the drop zone. |
| `Ready` | `` | `1` | A design is in place and nothing has been generated for it yet. |
| `Analyzing` | `` | `2` | The scan line crosses the design and its layout regions appear. |
| `Writing` | `` | `3` | Code streams in beside the design, region by region. |
| `Done` | `` | `4` | The code is finished. |
| `Stopped` | `` | `5` | The person stopped the run; the partial code is kept. |
| `Error` | `` | `6` | The run failed; the status names the problem and the fix. |

### `DesignToCodePricingPreview` (class)

Interactive live preview of the official Arc Pricing Card (Monthly $24 ↔ Yearly $19 billing toggle, Pro badge, features list, and Start free trial CTA). Controlled both by user clicks and by PreviewAction during the autoplay loop.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsYearly` | `bool` | `` | Whether the Yearly billing option ($19/month) is active. |
| `ShownPrice` | `int` | `` | Numeric value supplied by the consuming application. |
| `OnReady` | `Action<DesignToCodePricingPreview>?` | `` | Optional callback fired when the preview mounts so the host can invoke `PreviewAction`. |

### `DesignToCodeRegion` (record)

Detected UI region on the design canvas of DesignToCode. Accepts either normalized `0..1` coordinates (legacy AwA.Arc API) or `0..100` percent coordinates (official `TKCode.Arc` API via FromPercent or values &gt; 1).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `X` | `float` | `` | Numeric value supplied by the consuming application. |
| `Y` | `float` | `` | Numeric value supplied by the consuming application. |
| `W` | `float` | `` | Numeric value supplied by the consuming application. |
| `H` | `float` | `` | Numeric value supplied by the consuming application. |
| `IsPercent` | `bool?` | `` | Optional explicit coordinate mode; null auto-detects (`&lt;= 1` as normalized fraction, otherwise percent). |
| `Width` | `float` | `` | Numeric value supplied by the consuming application. |
| `Height` | `float` | `` | Numeric value supplied by the consuming application. |

### `DesignToCodeSimulation` (class)

A design and the code a model could write for it, played by DesignToCode when no Generator is set. Includes CreateDefault for the official 1:1 Arc Pricing Card simulation (sketch, 5 regions, React/Tailwind TSX + AwAUI C# + HTML/CSS targets, and live interactive preview).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Source` | `DesignToCodeSource?` | `` | Structured data supplied by the consuming application. |
| `Regions` | `IList<DesignToCodeRegion>?` | `` | Collection data supplied by the consuming application. |
| `Parts` | `IList<DesignToCodeSimulationPart>?` | `` | Collection data supplied by the consuming application. |
| `Model` | `DesignToCodeModel?` | `` | Structured data supplied by the consuming application. |
| `FileName` | `string?` | `` | Text data supplied by the consuming application. |
| `Language` | `string?` | `` | Text data supplied by the consuming application. |
| `FrameName` | `string?` | `` | Text data supplied by the consuming application. |
| `Targets` | `IReadOnlyList<DesignToCodeTarget>?` | `` | Collection data supplied by the consuming application. |
| `PreviewFactory` | `Func<string, DesignToCodeSource, Node>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `PreviewAction` | `Action<DesignToCodePricingPreview>?` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `DesignToCodeSimulationPart` (class)

One part of the code of a DesignToCodeSimulation: its text and the region it implements.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `RegionId` | `string?` | `` | Text data supplied by the consuming application. |

### `DesignToCodeSource` (class)

The design a DesignToCode card turns into code: a name, where it came from, and either a rendered Image bitmap or a Sketch drawn in the card's theme colors.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The file or frame name shown on the design side ("pricing-card.png"). |
| `Kind` | `DesignToCodeSourceKind` | `` | Where the design came from. |
| `Image` | `Bitmap?` | `` | The rendered design bitmap; null draws Sketch when provided. |
| `Sketch` | `DesignToCodeSketch?` | `` | Draws the design in code in the card's theme colors when Image is null. |
| `SketchSize` | `Size` | `` | The sketch's natural size: the design preserves its aspect ratio (240 × 300 by default). |
| `FilePath` | `string?` | `` | Optional source file path. |
| `Size` | `long?` | `` | The file's size in bytes, when known. |

### `DesignToCodeSourceKind` (enum)

Where a DesignToCodeSource came from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Sample` | `` | `0` | A sample design, such as a simulation's. |
| `File` | `` | `1` | A screenshot dropped on the card or chosen with a file picker. |
| `DesignFile` | `` | `2` | A frame imported from a design file. |

### `DesignToCodeTarget` (record)

Output framework/target preset shown in the optional target tabs bar (e.g. React/Tailwind, AwAUI C#, HTML/CSS).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `FileName` | `string` | `` | Text data supplied by the consuming application. |
| `Language` | `string` | `` | Text data supplied by the consuming application. |
| `Parts` | `IReadOnlyList<DesignToCodeSimulationPart>?` | `` | Collection data supplied by the consuming application. |

### `DesignToCodeView` (enum)

Output tab shown on the right side of DesignToCode.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code` | `` | `0` | The generated code. |
| `Preview` | `` | `1` | The live preview of the generated code. |

## Implementation notes

Split Design-to-Code generator (1:1 fidelity rebuild of official `TKCode.Arc.DesignToCode`) built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Design pane: theme-aware 240 × 300 Pricing Card sketch or dropped bitmap fitted with aspect ratio preserved, 1 px Accent scan line + 28 px trailing band, detected region callout boxes + positioned tags with 160 ms fade-in, drop zone with file validation, drag cover, Remove, Choose file, and Use sample. Output pane: file header with model mark &amp; name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview. Footer: retained crossfading status bar, Import design file action, and Quick-spring Generate / Stop / Regenerate / Try again action. Responsive `640 / 520 / 440 px` breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with existing AwA.Arc properties, callbacks, and `data-slot` attributes.

Use DesignToCode to visualize screenshot- or frame-to-code pipelines with linked layout regions, OKLCH syntax-highlighted streaming code, and an interactive preview tab.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Split Design-to-Code generator (1:1 fidelity rebuild of official `TKCode.Arc.DesignToCode`) built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Design pane: theme-aware 240 × 300 Pricing Card sketch or dropped bitmap fitted with aspect ratio preserved, 1 px Accent scan line + 28 px trailing band, detected region callout boxes + positioned tags with 160 ms fade-in, drop zone with file validation, drag cover, Remove, Choose file, and Use sample.
- Output pane: file header with model mark &amp; name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.
- Footer: retained crossfading status bar, Import design file action, and Quick-spring Generate / Stop / Regenerate / Try again action.
- Responsive `640 / 520 / 440 px` breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with existing AwA.Arc properties, callbacks, and `data-slot` attributes.

## Responsive and platform behavior

- Output pane: file header with model mark &amp; name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.
- Responsive `640 / 520 / 440 px` breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with existing AwA.Arc properties, callbacks, and `data-slot` attributes.
- Use DesignToCode to visualize screenshot- or frame-to-code pipelines with linked layout regions, OKLCH syntax-highlighted streaming code, and an interactive preview tab.

## Performance

- Output pane: file header with model mark &amp; name, Code / Preview segmented toggle, optional framework target tabs (React / Tailwind, AwAUI C#, HTML / CSS), morphing Copy → Check button (1.9 s hold), retained syntax-highlighted streaming code view (OKLCH Light/Dark palette, cached per-line `TextLayout`s, hanging indent, line-number gutter, region row tinting, 140 ms per-chunk fades, bidirectional hover/click region linking), and crossfading live interactive Preview.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Design-to-Code pipeline

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: aspect-fitted 240 × 300 Pricing Card canvas with 1 px Accent scanline + 28 px trailing band, 5 detected regions with 160 ms fade-in boxes and left-margin tags, word-paced OKLCH syntax-highlighted streaming code (140 ms per-chunk fades, hanging indent, bidirectional hover/click region linking), framework target tabs, Copy → Check spring morph, and interactive Monthly/Yearly live preview.

````csharp
new DesignToCode
{
    ShowTargetTabs = true,
    AutoPlay = true,
    OnCompleted = code => Console.WriteLine($"Generated {code.Length} chars"),
};
````

### Empty drop zone & file import workflow

Setting Source = null opens on the dashed drop zone showing accepted image formats (PNG, JPEG or WebP, up to 10 MB), Choose file, Use sample, and the footer Import design file action.

````csharp
new DesignToCode
{
    Source = null,
    AutoPlay = false,
    AcceptedFileTypes = "image/png,image/jpeg,image/webp",
    MaxFileSize = 10 * 1024 * 1024,
};
````

### Responsive stacked & compact layouts

Follows the card's own width automatically: side-by-side at ≥ 640 px, stacked below 640 px, icon-only Import & omitted status filename below 520 px, and hidden model/meta captions below 440 px.

````csharp
new Div
{
    Class = "max-w-[540px]",
    Children = [new DesignToCode { AutoPlay = false }],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Multimodal/Ai/DesignToCode.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
