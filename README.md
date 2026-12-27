# AwA.Arc

English | [简体中文](README.zh-CN.md)

[![CI](https://github.com/AwAUI/AwA.Arc/actions/workflows/ci.yml/badge.svg)](https://github.com/AwAUI/AwA.Arc/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](global.json)

**The visual language and spring motion of [Arc](https://uiarc.dev), built as native [AwAUI](https://github.com/AwAUI/AwAUI) components on Tailwind v4 and CVA.**

Inspired by the architecture and design of [AtomUI.Arc (TKCode.Arc)](https://github.com/AIDotNet/TKCode.Arc), AwA.Arc brings Arc's complete design system to AwAUI across **61 modular packages** — from 120+ core components across 22+ categories and Pro/Special/AI controls to 153 page-level blocks and whole screens, mobile touch components, bundled OFL font families, a Monaco-derived code editor with LSP, StreamMark streaming Markdown (Mermaid, RaTeX math, Monarch highlighting), productivity workspaces (Dock, Ribbon, Workflow, RichTextEditor, DataGrid), and protocol/media/3D engines (A2UI 1.0, Terminal, PDF, Audio, Video, Graphics3D).

## Why AwA.Arc

- **Native AwAUI + Tailwind v4 + CVA.** Every control is a native AwAUI component styled with compiled Tailwind v4 utilities (`bg-surface`, `text-foreground`, `border-border`, `rounded-control`, `shadow-floating`) backed by `--arc-*` CSS custom properties and CVA variants.
- **Perceptual OKLCH color system.** Full OKLCH / OKLab gamut mapping (`Oklch`, `ArcColor`, `ArcPaletteGenerator`, `ArcPalette`) with 8 built-in accent presets (`Neutral`, `Violet`, `Blue`, `Green`, `Amber`, `Orange`, `Coral`, `Rose`) and dynamic 10-step derivation from any custom seed color.
- **Physics spring motion.** Built-in spring solver (`Springs`, `SpringSpec`, `MotionValue`) with CSS Easing 2 `linear(...)` baking, velocity-preserving `UIClock` animation, gesture physics (`RubberBand`, `MomentumProjector`), and app-wide `Full` / `Reduced` / `Off` motion levels.
- **Modular & NativeAOT ready.** All 61 library packages target `net10.0;net11.0` with `IsAotCompatible=true` and `IsTrimmable=true`, and zero runtime reflection.
- **Full-product breadth.** Go from individual buttons and inputs to entire AI chat surfaces, analytics dashboards, IDE docking workspaces, workflow canvases, spreadsheets, code editors, terminals, PDF/media viewers, and 3D viewports under one token system.

## Quick Start

Install the umbrella package from NuGet:

```sh
dotnet add package AwAUI.Arc
```

Register the Arc stylesheets and controls in your AwAUI `Application.Initialize()`, then attach `ArcTheme` to your `UIRoot`:

```csharp
using AwA.Arc;
using AwAUI;
using AwAUI.UI;

public sealed class MyApp : Application
{
    public override void Initialize()
    {
        ArcControls.Register();
        ArcTheme.Register();
    }
}
```

Compose declarative UI using flat `AwA.Arc` component types:

```csharp
using AwA.Arc;
using AwAUI.UI;

public sealed class WelcomeView : Component
{
    protected override Node Build() =>
        new Card(
            new CardHeader(
                new CardTitle("Deploy release"),
                new CardDescription("Ship build v0.1.0 with zero downtime.")),
            new CardContent(
                new Badge("NativeAOT Ready"),
                new Button("Publish") { Variant = ButtonVariant.Primary }));
}
```

Additional packages register their Tailwind stylesheets in `Initialize()` via their companion registrar (`ArcProControls.Register()`, `ArcAdvancedChartsControls.Register()`, `ArcSpecialControls.Register()`, `ArcSpecialAiControls.Register()`, `ArcBlocksControls.Register()`, `ArcMobileControls.Register()`, `ArcDockControls.Register()`, `ArcRibbonControls.Register()`, `ArcWorkflowControls.Register()`, `ArcRichTextEditorControls.Register()`, `ArcDataGridControls.Register()`, `ArcHighlighting.Enable()`, etc.).

> **Common Quickstart Notes**
> - **Dark theme CSS selector**: Arc applies `[data-arc-theme="dark"]` on the attached root element (not `.arc-dark` or `[data-theme="dark"]`).
> - **Numeric steppers**: Use `NumberField` (in `AwA.Arc.Primitives`) for desktop forms; `NumberStepper` is the touch-first control in `AwA.Arc.Mobile`.
> - **Audio / Video native backends**: `AwA.Arc.Audio` and `AwA.Arc.Video` currently ship native AVFoundation backends on macOS and fall back to simulated backends on Windows/Linux (inspect `AudioPlayer.IsSimulated` / `VideoPlayer.IsSimulated`, or plug in a custom `ArcAudio.Backend` / `ArcVideo.Backend` such as `AwAUI.Media`).

## Theme Switching

Attach `ArcTheme` to a `UIRoot` (or scoped `Element`) and update appearance, accent, density, corner style, pixel theme, or motion level live at runtime:

```csharp
using AwA.Arc;
using AwA.Arc.Themes.Corners;
using AwA.Arc.Themes.Pixel;
using AwAUI.UI;

// Bind the root element once after mount
ArcTheme.Attach(root);

// Switch Light/Dark, accent preset (or hex seed), density, corners, and motion
ArcTheme.Apply(t => t
    .Dark()
    .Accent(ArcAccentPreset.Violet)   // or .Accent("#6366F1")
    .Compact()
    .HalfCorners()                    // or .SquareCorners() / .Corners(ArcCornerStyle.Scale(0.75))
    .Motion(ArcMotionLevel.Full));    // Full | Reduced | Off

// Switch to the Sweetie-16 inspired Pixel theme (token overrides + crisp pixel rendering)
ArcTheme.Apply(t => t.Pixel(ArcAppearance.Dark));
ArcPixelRendering.Apply(root, on: true);

// Restore default Arc styling
ArcPixelRendering.Apply(root, on: false);
ArcTheme.Apply(t => t.ClearPixel().Light().Accent(ArcAccentPreset.Neutral));
```

## Runtime Localization

Arc integrates with `AwAUI.Localization`: UI component packages with built-in user-facing text (30 packages, including `Primitives`, `Mobile`, `Audio`, `Video`, `Tables`, `DataGrid`, `Extras`, `Charts`, `Dock`, `Pdf`, `Pro`, `Special.*`, etc.) embed `en`, `zh-Hans`, and `ru` catalogs (`AwA.Arc.Localization.{culture}.json`). Pure-engine, font, theme-token, and metapackage assemblies carry no catalog payload. Register the packages your app uses on the manager, wrap the root in `LocalizationProvider`, and switch culture through the manager:

```csharp
using AwA.Arc;
using AwAUI.Localization;
using AwAUI.UI;

var i18n = new LocalizationManager(ArcLocalization.GetCulture("zh-Hans"));
i18n.AddArcLocalization(typeof(WalletStack).Assembly); // register only the packages you use

// Optional: make the manager the process default for components without a provider.
LocalizationManager.Default = i18n;

root.Mount(new LocalizationProvider
{
    Manager = i18n,
    ApplyDirection = true,
    Child = new WalletStack(),
});

i18n.SetArcCulture("en"); // reactive: components that read labels rebuild
```

- Package catalogs are embedded per assembly (`AwA.Arc.Localization.{culture}.json` in each localized UI package: `en`, `zh-Hans`, and `ru`) and are not all loaded into `AwA.Arc.Core`; register only the packages you use (`typeof(Component).Assembly`), so unused packages add no catalog payload or source-registration cost. Registration must happen before components enter `Build()`.
- Catalog keys follow `arc.<Component>.<Property>`. English defaults stay in component code as the final fallback.
- `Labels` remains an optional override (`null` by default) and never exposes the shared runtime cache. Components resolve defaults internally from the active manager through a cached `EffectiveLabels`; assign a custom `XxxLabels` to override or `null` to restore automatic localization. Use `XxxLabels.FromLocalization(manager)` when an independent copy is needed: mutable label tables return a fresh instance, while immutable `{ get; init; }` tables may return a cached shared instance.
- Catalog sources registered after package catalogs take precedence and can override translations.
- `ArcLocalization.GetCulture` / `SetArcCulture` are safe under `InvariantGlobalization=true` (for example NetWasm). Use them instead of `CultureInfo.GetCultureInfo` / `SetCulture(string)`, which throw for named cultures in invariant mode.
- Number/date formatting remains opt-in through component `Culture` / `CultureName` properties; pass `ArcLocalization.GetCulture(...)` or the active manager culture explicitly when needed.

## Packages (61 Total)

All 61 library packages under `src/` share one version and target `net10.0;net11.0` with NativeAOT and trimming enabled. NuGet package IDs use the `AwAUI.Arc*` prefix; assembly names and C# namespaces remain `AwA.Arc*` for source compatibility.

### Core, Theming & Fonts (5)

| Package | Contents |
|---|---|
| `AwAUI.Arc.Core` | OKLCH / OKLab color math & 10-step palette generator, 8 accent presets, `ArcDesignTokens`, reactive `ArcThemeManager` / `ArcTheme`, physics spring engine (`Springs`, `MotionValue`), gesture physics (`RubberBand`, `MomentumProjector`), text/number primitives (`ArcFormatting`, `WordDiff`, `WordPacer`), `ArcMarkdownRenderer` bridge, and 223 built-in Lucide SVG icons (`ArcIcons`). |
| `AwAUI.Arc.Fonts` | Embedded SIL OFL 1.1 open-source typography (`Geist`, `Geist Mono`) with AwAUI font collection registration helpers (`ArcFontCollections`). |
| `AwAUI.Arc.Fonts.Pixel` | Optional embedded pixel fonts (`Silkscreen`, `VT323`, SIL OFL 1.1) for the Arc Pixel theme (`ArcPixelFonts`, `UseArcPixelFonts()`). |
| `AwAUI.Arc.Themes.Corners` | Global corner style overrides (`ArcCornerStyle.Default`, `Half`, `Square`, `Scale(factor)`) and fluent `ArcThemeBuilder` extensions (`HalfCorners()`, `SquareCorners()`, `Corners(...)`). |
| `AwAUI.Arc.Themes.Pixel` | Retro pixel-art theme via token overrides only: Sweetie-16 inspired Light/Dark 16-color palettes, square corners, hard zero-blur offset shadows, pixel font stacks, and `ArcPixelRendering` (`image-rendering: pixelated`). |

### Core Components, Pro, Charts & Visuals (9)

| Package | Contents |
|---|---|
| `AwAUI.Arc` | Umbrella package referencing `AwAUI.Arc.Primitives`, `AwAUI.Arc.Charts`, `AwAUI.Arc.Tables`, and `AwAUI.Arc.Extras` (all sharing `namespace AwA.Arc`). |
| `AwAUI.Arc.Primitives` | Core UI primitives used as the lightweight base across Arc packages: Buttons, Gestures, Menus, TextFields (`Input`, `PasswordField`, `InlineEdit`, `LazyValueField`), SpecialInputs (`NumberField`, `OnScreenKeyboard`, `OnScreenKeyboardHost`, `MoneyInput`, `PhoneInput`, `MentionInput`, `TagInput`), Selects (`Select`, `Combobox`, `TreeSelect`, `Cascader`), Toggles, Sliders, Pickers, Navigation, Expand, Overlays, Messages (`Toast`, `ToastStack`, `Alert`), Progress, Avatars, Cards, TextEffects, Forms, Window/Content (`ArcWindow`, `TitleBar`), Layout (`TilePanel`, `WaterfallPanel`, `CyclicPanel`, `VirtualizingUniformWrapPanel`), `AnimatedCounter`, and `CodeBlock`. |
| `AwAUI.Arc.Charts` | Core data visualization charts: `ActivityHeatmap`, `BarChart`, `BrushChart`, `DonutChart`, `Gauge`, `LineChart`, `Ridgeline`, `SlopeChart`, `Sparkline`, `Streamgraph`, `Treemap`, and `WaffleChart`. |
| `AwAUI.Arc.Tables` | Structured data views: `Table`, `TreeTable`, `TreeView`, `ReorderableList`, `JsonViewer`, `FilterToolbar`, `TextFilterBox`, and `NumberFilterBox`. |
| `AwAUI.Arc.Extras` | Composite UI kits: Activity (`Timeline`, `CommentThread`), Media (`Carousel`, `CardStack`, `ImageCompare`, `PageViewer`), Editors (`FileDropzone`, `PropertyGrid`, `SignaturePad`), and Illustrations (`DataFlow`, `MultiRegionFailover`, `PaymentFlow`, `VectorSearch`). |
| `AwAUI.Arc.Pro` | Extended interactive components: `PresenceStack`, `SplitBar`, `AvatarUpload` (with crop), `MegaMenuMorph`, `ShareAccess`, and `EmojiPicker`. |
| `AwAUI.Arc.AdvancedCharts` | **10 advanced data visualizations & grid**: `Beeswarm`, `ChordDiagram`, `DataGrid`, `FunnelChart`, `RaceBarChart`, `RadarChart`, `RealtimeStream`, `SankeyFlow`, `SunburstChart`, and `WindRoseChart`. |
| `AwAUI.Arc.QrCode` | Zero-dependency ISO/IEC 18004 QR encoder (`QrEncoder`, versions 1–40, payload helpers, SVG export) and `QrCode` component with styled modules, center logo safe cutout, and status overlays. |
| `AwAUI.Arc.GradientMesh` | Interactive multi-point `GradientMesh` canvas, mesh interpolation math, swatch presets, and CSS/SVG exporter. |

### Markdown, Chat & StreamMark Engine (6)

| Package | Contents |
|---|---|
| `AwAUI.Arc.Markdown` | Streaming `Markdown` component built on StreamMark with Arc typography tokens and pluggable code syntax highlighting. |
| `AwAUI.Arc.Chat` | Conversational UI kit: `ChatThread`, `ChatComposer`, file attachments, drafts, participants, and message reactions. |
| `AwAUI.Arc.StreamMark` | Standalone incremental streaming Markdown engine (`MarkdownView`, `MarkdownStream`, virtualized `TranscriptView`) with C# port of `remend` incomplete-token repair and zero Markdig dependency. |
| `AwAUI.Arc.StreamMark.Mermaid` | Zero-dependency pure-managed Mermaid diagram engine (24 diagram types + Sugiyama layout) → native AwAUI `SvgDocument` vector rendering (zero Skia, zero browser, NativeAOT & NetWasm safe). |
| `AwAUI.Arc.StreamMark.RaTeX` | Managed LaTeX math plugin over `libratex_ffi` (RaTeX) with embedded KaTeX OpenType math fonts rendered directly via AwAUI glyph runs and vector paths. Pair with a platform native package. |
| `AwAUI.Arc.StreamMark.RaTeX.Native.osx-arm64` | Native macOS arm64 RaTeX FFI binary (`libratex_ffi.dylib`) for `AwAUI.Arc.StreamMark.RaTeX`. |

### Code Editor, LSP & Syntax Highlighting (7)

| Package | Contents |
|---|---|
| `AwAUI.Arc.Editor` | Pure .NET code editor engine modeled on Monaco / VS Code: piece-tree text buffer, undo/redo stack, multi-cursor, folding, bracket pair colorization, decorations, diff algorithms, fuzzy filters, find/replace, and language feature registries. |
| `AwAUI.Arc.Editor.Controls` | Native AwAUI code editor UI controls (decoupled from LSP and Markdown): viewport rendering, minimap, gutter, inline widgets, hover/suggest popups, peek view, and diff view. |
| `AwAUI.Arc.Editor.Controls.Lsp` | Optional bridge package connecting `CodeEditor` to `LanguageClient` (`AttachLanguageClient`). |
| `AwAUI.Arc.Editor.Lsp` | Language Server Protocol (LSP) client integration bridging diagnostics, completion, hover, signature help, definitions, references, code actions, rename, formatting, and semantic tokens to `AwAUI.Arc.Editor`. |
| `AwAUI.Arc.Monarch` | Pure .NET Monarch tokenizer engine plus 21 mainstream core language grammars (C#, JS, TS, HTML, CSS, SCSS, XML, YAML, Markdown, Python, SQL, Shell, Rust, Go, C/C++, Java, Dockerfile, GraphQL, Razor, INI). |
| `AwAUI.Arc.Monarch.Languages.Extra` | Optional extended grammar pack adding 68 additional Monaco Monarch languages (`MonarchExtraLanguages.Register()`). |
| `AwAUI.Arc.Highlighting` | Pure .NET syntax highlighting integration (`ArcHighlighting.Enable()`) wiring `AwAUI.Arc.Monarch` tokenizers into `CodeBlock`, `RichTextEditor`, and `Markdown` without native dependencies. |

### Special Effects & AI Components (12)

| Package | Contents |
|---|---|
| `AwAUI.Arc.Special.Core` | Shared styling, color, spring, and canvas drawing helpers for `AwAUI.Arc.Special.*` and `AwAUI.Arc.Special.Ai.*`. |
| `AwAUI.Arc.Special` | Umbrella package referencing `AwAUI.Arc.Special.Motion`, `AwAUI.Arc.Special.Surfaces`, and `AwAUI.Arc.Special.Visuals` (**70 rich interactive & motion components**). |
| `AwAUI.Arc.Special.Motion` | Loaders, cursor effects (`DotGrid`, `GravityWell`, `InkFluid`), kinetic typography, and playful physics components. |
| `AwAUI.Arc.Special.Surfaces` | Docks & tabs (`ToolDock`, `LiquidTabBar`, `MorphNav`, `OrbitMenu`, `ShareSheet`), surfaces (`ControlCenter`, `SheetStack`, `WalletStack`), glass cards, navigation, overlays, and messages. |
| `AwAUI.Arc.Special.Visuals` | Interactive illustrations, galleries (`CoverFlow`, `LightboxGallery`), audio/video widgets (`NowPlaying`, `VoiceOrb`, `VoiceRecorder`), data visualizers, and specialty sliders. |
| `AwAUI.Arc.Special.Growth` | 7 SaaS growth & conversion widgets (`LiveVisitors`, `ReferralCard`, `TeamSwitcher`, `UpgradePrompt`, `TrialBanner`, `SocialProofToast`, `InstallSnippet`). |
| `AwAUI.Arc.Special.Ai` | Umbrella package referencing all `AwAUI.Arc.Special.Ai.*` AI interactive packages (plus `AwAUI.Arc.Special.Growth`). |
| `AwAUI.Arc.Special.Ai.Agents` | Agent orchestration & execution explainers (`ToolCall`, `AgentPlan`, `AgentTimeline`, `AiWorkflow`, `AgentStatus`, `AgentHandoff`, `AgentCursor`, `ReasoningBlock`). |
| `AwAUI.Arc.Special.Ai.Writing` | Prompt, writing, and inline assistance widgets (`GhostText`, `CodeSuggestion`, `AiCommandPalette`, `StarterPrompts`, `ToneTuner`, `AiTranslate`, `TldrToggle`, `ReplyDraft`, `MeetingSummary`, `SmartFormFill`, `ResponseFeedback`, `SourceCards`). |
| `AwAUI.Arc.Special.Ai.Ops` | Model ops, telemetry, and data workflows (`ProviderStatus`, `ProviderKeys`, `TrainingRun`, `ContextWindow`, `GenerationStats`, `ModelCard`, `LlmCostCalculator`, `ConnectorSetup`, `AskYourData`, `EnrichColumn`, `PiiRedaction`, `TicketRouter`). |
| `AwAUI.Arc.Special.Ai.Multimodal` | Voice, vision, and multimodal widgets (`DictationButton`, `SpeechPlayer`, `ImageGeneration`, `ImageReveal`, `SketchToImage`, `DesignToCode`). |
| `AwAUI.Arc.Special.Ai.Mascots` | Animated AI mascots & ambient spark widgets (`AiMascot`, `CubeMascot`, `GhostMascot`, `PixelMascot`, `AiSpark`, `BuildingBlocks`). |

### Blocks, Whole Screens & Mobile (11)

| Package | Contents |
|---|---|
| `AwAUI.Arc.Blocks` | Umbrella package registering all `AwAUI.Arc.Blocks.*` stylesheets and providing the AOT-safe `BlockRegistry` factory across all **153 blocks and whole screens** (145 primary + 8 companions). |
| `AwAUI.Arc.Blocks.Core` | Shared block catalog metadata (`BlockCatalog`, `BlockGroup`, `BlockInfo`), accessibility announcers, and shared models/styles. |
| `AwAUI.Arc.Blocks.Ai` | 31 AI & Agent blocks: `AiChat`, `AiComposer`, `AiAnswer`, `ModelPicker` (+ companions), `ModelArena`, `PromptStudio`, `DocumentExtraction`, `AgentRun`, `AgentOrchestrator`, `McpServers`, `KnowledgeBase`, `EvalSuite`, `AgentBuilder`, `AgentGallery`, and more. |
| `AwAUI.Arc.Blocks.Analytics` | 22 analytics, finance, line-chart & showpiece blocks: `KpiDrilldown`, `MetricExplorer`, `RevenueExplorer`, `MrrWaterfall`, `CohortRetention`, `PivotBuilder`, `ChoroplethExplorer`, `HorizonChart`, `BudgetVariance`, `ActivityTerrain`, `RevenueGlobe`, `CustomerGalaxy`, `ExplodedView`, and more. |
| `AwAUI.Arc.Blocks.App` | App shell, authentication, settings, billing/pricing, onboarding, notifications, command palette, search, and workspace blocks (`Sidebar`, `CommandPalette`, `InboxSidebar`, `DocsSidebar`, `EmptyStates`, and more). |
| `AwAUI.Arc.Blocks.Marketing` | Marketing, landing, commerce & content blocks: heroes (`HeroSignup`, `AuroraHero`), feature bento/comparison/scroll story, social proof (`LogoMarquee`, `StatsBand`), pricing, checkout/wallet/seat map/delivery tracker, FAQ, changelog, blog grid, headers, and footers. |
| `AwAUI.Arc.Blocks.Screens` | Umbrella package referencing `AwAUI.Arc.Blocks.Screens.Commerce`, `AwAUI.Arc.Blocks.Screens.Support`, and `AwAUI.Arc.Blocks.Screens.Workspace` (14 whole-screen compositions). |
| `AwAUI.Arc.Blocks.Screens.Commerce` | Commerce & People whole-screen compositions: `ProductListing`, `ProductDetail`, `InvoiceStudio`, and `TeamDirectory`. |
| `AwAUI.Arc.Blocks.Screens.Support` | Support & Calendar whole-screen compositions: `InboxTriage`, `SupportConversation`, `HelpCenter`, `MonthCalendar`, and `WeekCalendar`. |
| `AwAUI.Arc.Blocks.Screens.Workspace` | Projects & Dashboards whole-screen compositions: `MetricsDashboard`, `MarketTerminal`, `KanbanBoard`, `ProjectBoard`, and `GanttTimeline`. |
| `AwAUI.Arc.Mobile` | **36 touch-first mobile components** with 44px touch targets: mobile buttons, sheets, tab bars, navigation bars, `PullToRefresh`, `InfiniteScroll`, `CarouselPager`, `ListGroup` / `ListCell` / `ListItem`, swipeable rows, and mobile pickers. |

### Productivity & Workspace Controls (5)

| Package | Contents |
|---|---|
| `AwAUI.Arc.Dock` | IDE-style docking system: tab groups, resizable splits, auto-hide strips/flyouts, floating windows/cards, keyboard pane switcher, and JSON layout serialization. |
| `AwAUI.Arc.Ribbon` | Office-style responsive Ribbon with tabs, adaptive command groups that collapse gracefully as width shrinks, and a Quick Access Toolbar. |
| `AwAUI.Arc.Workflow` | Visual node-graph & workflow canvas with ports, edges, pan/zoom, auto-layout (`WorkflowAutoLayout`), undo/redo, and JSON DTO serialization. |
| `AwAUI.Arc.RichTextEditor` | Block-based rich text editor with document engine, formatting toolbar, clipboard fragment support, and syntax-highlighted code blocks. |
| `AwAUI.Arc.DataGrid` | Spreadsheet-grade `DataGrid` with range selection, inline edit sessions, fill series handle, find controller, undo/redo command stack, and TSV/CSV clipboard integration. |

### Protocols, Media & 3D (6)

| Package | Contents |
|---|---|
| `AwAUI.Arc.A2UI` | Full **A2UI 1.0** agent-driven UI protocol renderer: JSON Pointer (`RFC 6901`) data model, message validator, basic & Arc component catalogs, reactive data bindings, and accessibility mapping. |
| `AwAUI.Arc.Terminal` | `TerminalView` with pluggable `ITerminalBackend` contract (supporting native backends such as `libghostty-vt` / PTY hosts) plus a built-in pure-managed VT100/ANSI emulator (`ManagedVtBackend`), search highlights, and input encoder. |
| `AwAUI.Arc.Pdf` | `PdfViewer` with thumbnails, outline, search, links, and pluggable `IPdfBackend` abstraction (PDFium / pdf.js / simulated backend for headless testing). |
| `AwAUI.Arc.Audio` | `IAudioPlayer` / `AudioPlayer` playback controls and pluggable audio backend contract (miniaudio / platform / deterministic `SimulatedAudioBackend`). |
| `AwAUI.Arc.Video` | `VideoPlayer`, `VideoSurface`, chapter markers (`VideoChapters`), and WebVTT/SRT caption parser & overlay layer (`VideoCaptionLayer`) with pluggable playback backends. |
| `AwAUI.Arc.Graphics3D` | Standalone .NET 3D engine & AwAUI viewport controls: scene graph, PBR materials, lights, shadows, animations, raycasting, `OrbitControls`, glTF loader with pure-managed `DracoDecoder`, `MeshoptDecoder`, `Ktx2Decoder` (Basis Universal ETC1S/UASTC + Zstandard), and earcut polygon triangulation. |

## Migrating from TKCode.Arc (Avalonia)

Teams migrating from **TKCode.Arc** can reference the dedicated [**TKCode.Arc → AwA.Arc Migration & Control Mapping Guide**](docs/migration-from-tkcode-arc.md), which covers:

- **Control mapping**: `ArcWindow`, `Table`/`TreeTable` vs `AwA.Arc.DataGrid`, `Select`, `TreeSelect`, `ToastStack`, `InlineEdit`, `LazyValueField`, `OnScreenKeyboard` & `OnScreenKeyboardHost`, `VirtualizingUniformWrapPanel`, `SignaturePad`, and more.
- **Package ID vs namespace**: NuGet packages use `AwAUI.Arc*`, while assemblies and C# namespaces stay `AwA.Arc*`.
- **Design tokens**: Mapping `ArcDesignTokenKind` / `DynamicResource` keys to `--arc-*` CSS custom properties and Tailwind v4 utilities (`bg-surface`, `text-foreground`, `border-border-strong`, `rounded-control`, `shadow-floating`).

## Test Suites (7 Projects, 557+ Tests)

| Test Project | Coverage |
|---|---|
| `tests/AwA.Arc.Core.Tests` | Core algorithms: OKLCH/OKLab gamut math, 8 accent presets & 10-step palette derivation, spring solver & `MotionValue`, corner styles, pixel presets, gesture physics, formatting, `WordDiff`/`WordPacer`, and `ArcIcons`. |
| `tests/AwA.Arc.Tests` | Headless UI component tests, interaction flows, and `SoftwareRenderBackend` pixel-rendering verification across `AwA.Arc`, `AwA.Arc.Pro`, and `AwA.Arc.AdvancedCharts`. |
| `tests/AwA.Arc.Track3.Tests` | `AwA.Arc.QrCode`, `AwA.Arc.GradientMesh`, `AwA.Arc.Monarch`, `AwA.Arc.Highlighting`, `AwA.Arc.StreamMark` (+ Mermaid/RaTeX), `AwA.Arc.Markdown`, `AwA.Arc.Chat`, and `AwA.Arc.Editor` (+ Controls/Lsp). |
| `tests/AwA.Arc.Productivity.Tests` | `AwA.Arc.Dock`, `AwA.Arc.Ribbon`, `AwA.Arc.Workflow`, `AwA.Arc.RichTextEditor`, and `AwA.Arc.DataGrid`. |
| `tests/AwA.Arc.Special.Tests` | All 70 `AwA.Arc.Special` and 51 `AwA.Arc.Special.Ai` interactive components & AI explainers. |
| `tests/AwA.Arc.BlocksAndMobile.Tests` | `BlockRegistry` instantiation & rendering across all 153 `AwA.Arc.Blocks.*` blocks/screens and all 36 `AwA.Arc.Mobile` components. |
| `tests/AwA.Arc.MediaAndProtocol.Tests` | `AwA.Arc.A2UI` 1.0 conformance, `AwA.Arc.Terminal`, `AwA.Arc.Pdf`, `AwA.Arc.Audio`, `AwA.Arc.Video`, and `AwA.Arc.Graphics3D` (scene, raycasting, Draco/Meshopt/KTX2/Zstd decoders). |

## Build, Test & Run the Gallery

Building requires the **.NET 11 SDK** (pinned in [`global.json`](global.json)); all `AwAUI.*` dependencies are restored from NuGet (versions pinned in [`Directory.Packages.props`](Directory.Packages.props)):

```bash
# Build the entire solution (61 libraries + 1 tool + 2 gallery projects + 7 test suites)
dotnet build AwA.Arc.slnx

# Run all 7 test suites (557+ tests)
dotnet test AwA.Arc.slnx

# Run a single test suite
dotnet test tests/AwA.Arc.Core.Tests
```

### Interactive Desktop Gallery

Launch `samples/AwA.Arc.Gallery.Desktop` (macOS / Windows / Linux) with the live top bar for toggling Light/Dark appearance, accent presets, density, corner presets, and motion levels:

```bash
# Default GPU renderer
dotnet run --project samples/AwA.Arc.Gallery.Desktop

# Start in Dark mode with DevTools panel open (also toggleable via F12)
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --dark --devtools

# Force software renderer or jump directly to a specific page
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --software --page buttons
```

## Repository Layout

| Path | Description |
|---|---|
| `src/` | All 61 modular `AwA.Arc.*` library projects (`net10.0;net11.0`, NativeAOT & trimming ready; published as `AwAUI.Arc.*` packages). |
| `samples/AwA.Arc.Gallery` | Cross-platform interactive component gallery application. |
| `samples/AwA.Arc.Gallery.Desktop` | Desktop host for macOS, Windows, and Linux (`--dark`, `--devtools`, `--software`, `--page`). |
| `tests/` | 7 xUnit test suites covering core math, headless UI rendering, productivity, special/AI, blocks/mobile, and media/protocol packages. |
| `.github/workflows/ci.yml` | Cross-platform GitHub Actions CI (`ubuntu-latest`, `windows-latest` & a self-hosted macOS ARM64 runner). |

## License

MIT License — see [LICENSE](LICENSE).

For open-source attributions, font licenses, and third-party notices (Arc, TKCode.Arc, Lucide, `@ant-design/colors`, AwAUI, StreamMark, `remend`, RaTeX & KaTeX fonts, Visual Studio Code / Monaco / Monarch, Sweetie-16 palette, A2UI 1.0, three.js, earcut, meshoptimizer, Draco, Basis Universal, and Zstandard), see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
