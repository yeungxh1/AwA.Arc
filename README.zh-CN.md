# AwA.Arc

[English](README.md) | 简体中文

[![CI](https://github.com/AwAUI/AwA.Arc/actions/workflows/ci.yml/badge.svg)](https://github.com/AwAUI/AwA.Arc/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](global.json)

**将 [Arc](https://uiarc.dev) 的视觉语言与物理弹簧动效，基于 Tailwind v4 与 CVA 实现为原生 [AwAUI](https://github.com/AwAUI/AwAUI) 组件库。**

AwA.Arc 借鉴 [AtomUI.Arc (TKCode.Arc)](https://github.com/AIDotNet/TKCode.Arc) 的架构与设计理念，将完整的 Arc 设计系统带入 AwAUI，涵盖 **61 个模块化 NuGet 包**——从 22+ 分类 120+ 主库组件、Pro/Special/AI 特色组件、内置 OFL 开源字体包，到 153 个页面级区块与整页界面、36 个移动端触控组件、Monaco 架构代码编辑器与 LSP、StreamMark 流式 Markdown（Mermaid / RaTeX 公式 / Monarch 高亮）、生产力工作台控件（Dock、Ribbon、Workflow、RichTextEditor、DataGrid），以及协议、媒体与 3D 引擎（A2UI 1.0、Terminal、PDF、Audio、Video、Graphics3D）。

## 核心亮点

- **原生 AwAUI + Tailwind v4 + CVA。** 每个组件均为原生 AwAUI 控件，通过预编译 Tailwind v4 语义工具类（`bg-surface`、`text-foreground`、`border-border`、`rounded-control`、`shadow-floating` 等）、`--arc-*` CSS 变量与 CVA 变体驱动，无运行时反射开销。
- **OKLCH 感知色域体系。** 完整实现 OKLCH / OKLab 色域映射（`Oklch`、`ArcColor`、`ArcPaletteGenerator`、`ArcPalette`），内置 8 套强调色预设（`Neutral`、`Violet`、`Blue`、`Green`、`Amber`、`Orange`、`Coral`、`Rose`），并支持从任意十六进制种子色实时推导 10 级明暗色板。
- **物理弹簧动效引擎。** 内置物理弹簧求解器（`Springs`、`SpringSpec`、`MotionValue`），支持 CSS Easing 2 `linear(...)` 曲线烘焙、`UIClock` 保速弹簧驱动与手势物理（`RubberBand`、`MomentumProjector`），提供全局 `Full` / `Reduced` / `Off` 三级动效控制。
- **模块化且支持 NativeAOT。** 全部 61 个库包均面向 `net10.0;net11.0` 双目标构建，默认启用 `IsAotCompatible=true` 与 `IsTrimmable=true`。
- **覆盖完整产品形态。** 在同一套设计令牌下，既可按需引入基础按钮与表单，也可直接装配 AI 对话界面、数据分析看板、IDE 停靠工作区、工作流画布、电子表格、代码编辑器、终端、PDF/音视频播放器与 3D 视口。

## 快速开始

先从 NuGet 安装聚合包：

```sh
dotnet add package AwAUI.Arc
```

在 AwAUI 的 `Application.Initialize()` 中注册 Arc 控件与主题样式表：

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

使用扁平 `AwA.Arc` 命名空间声明式构建界面：

```csharp
using AwA.Arc;
using AwAUI.UI;

public sealed class WelcomeView : Component
{
    protected override Node Build() =>
        new Card(
            new CardHeader(
                new CardTitle("发布版本"),
                new CardDescription("以零停机方式部署 v0.1.0 构建产物。")),
            new CardContent(
                new Badge("NativeAOT Ready"),
                new Button("立即发布") { Variant = ButtonVariant.Primary }));
}
```

引入其他扩展包时，在 `Initialize()` 中一并调用对应注册入口即可（如 `ArcProControls.Register()`、`ArcAdvancedChartsControls.Register()`、`ArcSpecialControls.Register()`、`ArcSpecialAiControls.Register()`、`ArcBlocksControls.Register()`、`ArcMobileControls.Register()`、`ArcDockControls.Register()`、`ArcRibbonControls.Register()`、`ArcWorkflowControls.Register()`、`ArcRichTextEditorControls.Register()`、`ArcDataGridControls.Register()`、`ArcHighlighting.Enable()` 等）。

> **快速上手注意事项**
> - **深色主题根选择器**：Arc 在绑定的根节点上使用 `[data-arc-theme="dark"]`（而非 `.arc-dark` 或 `[data-theme="dark"]`）。
> - **数值步进控件**：桌面端表单请使用 `AwA.Arc.Primitives` 中的 `NumberField`；`NumberStepper` 为 `AwA.Arc.Mobile` 触控专用控件。
> - **音视频原生后端平台说明**：`AwA.Arc.Audio` 与 `AwA.Arc.Video` 目前内置 macOS 原生 AVFoundation 后端，在 Windows / Linux 默认回落至模拟后端（可通过 `AudioPlayer.IsSimulated` / `VideoPlayer.IsSimulated` 判断，或通过 `ArcAudio.Backend` / `ArcVideo.Backend` 注入自定义/跨平台 `AwAUI.Media` 后端）。

## 运行时主题切换

将 `ArcTheme` 绑定到 `UIRoot`（或局部 `Element`）后，可在运行时实时切换明暗外观、强调色预设或自定义种子色、布局密度、圆角风格、像素风主题与动效档位：

```csharp
using AwA.Arc;
using AwA.Arc.Themes.Corners;
using AwA.Arc.Themes.Pixel;
using AwAUI.UI;

// 挂载后绑定根节点
ArcTheme.Attach(root);

// 动态切换暗色模式、强调色（预设或自定义 Hex）、紧凑密度、圆角与动效等级
ArcTheme.Apply(t => t
    .Dark()
    .Accent(ArcAccentPreset.Violet)   // 或 .Accent("#6366F1")
    .Compact()
    .HalfCorners()                    // 或 .SquareCorners() / .Corners(ArcCornerStyle.Scale(0.75))
    .Motion(ArcMotionLevel.Full));    // Full | Reduced | Off

// 切换至 Sweetie-16 灵感像素风主题（纯令牌覆盖 + 锐利像素渲染）
ArcTheme.Apply(t => t.Pixel(ArcAppearance.Dark));
ArcPixelRendering.Apply(root, on: true);

// 恢复默认 Arc 风格
ArcPixelRendering.Apply(root, on: false);
ArcTheme.Apply(t => t.ClearPixel().Light().Accent(ArcAccentPreset.Neutral));
```

## 运行时本地化

Arc 已接入 `AwAUI.Localization`：包含面向用户文案的 UI 组件包（共 30 个包，涵盖 `Primitives`、`Mobile`、`Audio`、`Video`、`Tables`、`DataGrid`、`Extras`、`Charts`、`Dock`、`Pdf`、`Pro`、`Special.*` 等）各自内嵌 `en`、`zh-Hans` 与 `ru` 目录（`AwA.Arc.Localization.{culture}.json`）；纯数学引擎、字体、主题令牌与元包不携带多余词典体积。按需在管理器上注册应用用到的包，再用 `LocalizationProvider` 包裹根节点并通过管理器切换文化：

```csharp
using AwA.Arc;
using AwAUI.Localization;
using AwAUI.UI;

var i18n = new LocalizationManager(ArcLocalization.GetCulture("zh-Hans"));
i18n.AddArcLocalization(typeof(WalletStack).Assembly); // 只注册用到的包

// 可选：让没有 LocalizationProvider 的组件也使用这个管理器
LocalizationManager.Default = i18n;

root.Mount(new LocalizationProvider
{
    Manager = i18n,
    ApplyDirection = true,
    Child = new WalletStack(),
});

i18n.SetArcCulture("en"); // 响应式：读取标签的组件自动重建
```

- 目录按包分别嵌入各自程序集（各本地化 UI 包内含 `AwA.Arc.Localization.{culture}.json`，内置 `en`、`zh-Hans`、`ru`），不再全部堆入 `AwA.Arc.Core`；按需注册用到的包（`typeof(Component).Assembly`），未使用的包不增加目录体积或注册开销。注册需在组件进入 `Build()` 前完成。
- 键名格式为 `arc.<Component>.<Property>`，英文默认文案仍保留在组件代码中作为最终回退。
- `Labels` 仍为可选覆盖属性（默认 `null`），不会暴露共享的运行时缓存对象。组件内部通过缓存的 `EffectiveLabels` 从当前管理器解析默认标签；赋自定义 `XxxLabels` 即覆盖，赋 `null` 恢复自动本地化。需要独立副本时可使用 `XxxLabels.FromLocalization(manager)`：可变标签表返回新实例，仅 `{ get; init; }` 的不可变标签表可能返回共享缓存实例。
- 之后注册的自定义目录源会覆盖包内目录译文。
- `ArcLocalization.GetCulture` / `SetArcCulture` 在 `InvariantGlobalization=true`（如 NetWasm）下安全可用；请避免直接使用在不变全球化模式下对命名文化抛异常的 `CultureInfo.GetCultureInfo` / `SetCulture(string)`。
- 数字 / 日期格式化仍由组件显式的 `Culture` / `CultureName` 属性控制，需要时请显式传入 `ArcLocalization.GetCulture(...)` 或当前管理器文化。

## 全部 61 个包一览

`src/` 下的全部 61 个库项目共享统一版本号，面向 `net10.0;net11.0`，且均启用 NativeAOT 与裁剪兼容。NuGet 包 ID 使用 `AwAUI.Arc*` 前缀；程序集名与 C# 命名空间仍保持 `AwA.Arc*`，以保证源码兼容。

### 核心、主题与字体（5）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.Core` | OKLCH / OKLab 色彩空间与 10 级调色板生成、8 套强调色预设、`ArcDesignTokens`、响应式 `ArcThemeManager` / `ArcTheme`、物理弹簧引擎（`Springs`、`MotionValue`）、手势物理（`RubberBand`、`MomentumProjector`）、文本/数字基元（`ArcFormatting`、`WordDiff`、`WordPacer`）、`ArcMarkdownRenderer` 桥接，以及 223 枚内置 Lucide SVG 图标（`ArcIcons`）。 |
| `AwAUI.Arc.Fonts` | 内嵌 SIL OFL 1.1 开源字体包（`Geist`、`Geist Mono`）及 AwAUI 字体集合注册扩展（`ArcFontCollections`）。 |
| `AwAUI.Arc.Fonts.Pixel` | 可选像素字体包（`Silkscreen`、`VT323`，SIL OFL 1.1），专供像素风主题使用（`ArcPixelFonts`、`UseArcPixelFonts()`）。 |
| `AwAUI.Arc.Themes.Corners` | 全局圆角风格主题包（`ArcCornerStyle.Default` / `Half` / `Square` / `Scale(factor)`）及流式扩展（`HalfCorners()`、`SquareCorners()`、`Corners(...)`）。 |
| `AwAUI.Arc.Themes.Pixel` | 复古像素风主题包（纯令牌覆盖）：Sweetie-16 灵感明/暗 16 色调色板、直角圆角、零模糊硬投影、像素字体栈与 `ArcPixelRendering`（`image-rendering: pixelated`）。 |

### 主组件库、Pro、图表与视觉（9）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc` | 聚合元包，引用 `AwAUI.Arc.Primitives`、`AwAUI.Arc.Charts`、`AwAUI.Arc.Tables` 与 `AwAUI.Arc.Extras`（统一 `namespace AwA.Arc`）。 |
| `AwAUI.Arc.Primitives` | 轻量基础原语组件底座（供各扩展包直接依赖）：Buttons、Gestures、Menus、TextFields（`Input`、`PasswordField`、`InlineEdit`、`LazyValueField`）、SpecialInputs（`NumberField`、`OnScreenKeyboard`、`OnScreenKeyboardHost`、`MoneyInput`、`PhoneInput`、`MentionInput`、`TagInput`）、Selects（`Select`、`Combobox`、`TreeSelect`、`Cascader`）、Toggles、Sliders、Pickers、Navigation、Expand、Overlays、Messages（`Toast`、`ToastStack`、`Alert`）、Progress、Avatars、Cards、TextEffects、Forms、Window/Content（`ArcWindow`、`TitleBar`）、Layout（`TilePanel`、`WaterfallPanel`、`CyclicPanel`、`VirtualizingUniformWrapPanel`）、`AnimatedCounter` 与 `CodeBlock`。 |
| `AwAUI.Arc.Charts` | 核心数据可视化图表：`ActivityHeatmap`、`BarChart`、`BrushChart`、`DonutChart`、`Gauge`、`LineChart`、`Ridgeline`、`SlopeChart`、`Sparkline`、`Streamgraph`、`Treemap`、`WaffleChart`。 |
| `AwAUI.Arc.Tables` | 结构化数据视图：`Table`、`TreeTable`、`TreeView`、`ReorderableList`、`JsonViewer`、`FilterToolbar`、`TextFilterBox`、`NumberFilterBox`。 |
| `AwAUI.Arc.Extras` | 复合组件套件：Activity（`Timeline`、`CommentThread`）、Media（`Carousel`、`CardStack`、`ImageCompare`、`PageViewer`）、Editors（`FileDropzone`、`PropertyGrid`、`SignaturePad`）与 Illustrations（`DataFlow`、`MultiRegionFailover`、`PaymentFlow`、`VectorSearch`）。 |
| `AwAUI.Arc.Pro` | 高级交互组件：`PresenceStack`、`SplitBar`、`AvatarUpload`（含裁剪）、`MegaMenuMorph`、`ShareAccess` 与 `EmojiPicker`。 |
| `AwAUI.Arc.AdvancedCharts` | **10 个高级图表与数据网格**：`Beeswarm`、`ChordDiagram`、`DataGrid`、`FunnelChart`、`RaceBarChart`、`RadarChart`、`RealtimeStream`、`SankeyFlow`、`SunburstChart`、`WindRoseChart`。 |
| `AwAUI.Arc.QrCode` | 零依赖 ISO/IEC 18004 二维码编码器（`QrEncoder`，Version 1–40、常用 Payload 构造与 SVG 导出）及 `QrCode` 控件（自定义模块样式、中心图标安全挖空与状态遮罩）。 |
| `AwAUI.Arc.GradientMesh` | 交互式多控制点 `GradientMesh` 网格渐变画布、插值算法、色板预设与 CSS/SVG 导出器。 |

### Markdown、对话与 StreamMark 流式引擎（6）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.Markdown` | 基于 StreamMark 的流式 `Markdown` 组件，集成 Arc 排版令牌与可插拔代码高亮。 |
| `AwAUI.Arc.Chat` | 对话式界面套件：`ChatThread`、`ChatComposer`、文件附件、草稿、参与者与消息表态。 |
| `AwAUI.Arc.StreamMark` | 独立增量流式 Markdown 引擎（`MarkdownView`、`MarkdownStream`、虚拟化 `TranscriptView`），内置 `remend` 残缺语法自动补全 C# 移植版，无 Markdig 依赖。 |
| `AwAUI.Arc.StreamMark.Mermaid` | 零第三方依赖的纯托管 Mermaid 图表引擎（内置 24 种图表解析与 Sugiyama 分层布局）→ 原生 AwAUI `SvgDocument` 矢量绘制（零 Skia、零浏览器，NativeAOT & NetWasm 安全）。 |
| `AwAUI.Arc.StreamMark.RaTeX` | 托管层 LaTeX 公式渲染插件：基于 `libratex_ffi`（RaTeX）与内嵌 KaTeX OpenType 数学字体，需配合平台原生包使用。 |
| `AwAUI.Arc.StreamMark.RaTeX.Native.osx-arm64` | macOS arm64 平台 RaTeX 原生动态库（`libratex_ffi.dylib`）。 |

### 代码编辑器、LSP 与语法高亮（7）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.Editor` | 借鉴 Monaco / VS Code 架构的纯 .NET 代码编辑器核心引擎：Piece Tree 文本缓冲区、撤销/重做栈、多光标、代码折叠、括号对着色、装饰器区间树、Diff 算法、模糊过滤、查找替换与语言服务注册表。 |
| `AwAUI.Arc.Editor.Controls` | 原生 AwAUI 代码编辑器界面控件（已解耦 LSP 与 Markdown 硬依赖）：视口绘制、缩略图、行号槽、悬停/补全浮层、Peek 视图与 Diff 视图。 |
| `AwAUI.Arc.Editor.Controls.Lsp` | 可选桥接包，提供 `CodeEditor.AttachLanguageClient(...)` 连接 `LanguageClient`。 |
| `AwAUI.Arc.Editor.Lsp` | 语言服务器协议（LSP）客户端桥接层，为 `AwAUI.Arc.Editor` 提供诊断、补全、悬停提示、签名帮助、跳转定义/引用、代码操作、重命名、格式化与语义着色。 |
| `AwAUI.Arc.Monarch` | 纯 .NET Monarch 词法分词器及 21 种核心主流语言语法定义（C#、JS/TS、HTML/CSS/SCSS、XML/YAML、Markdown、Python、SQL、Shell、Rust、Go、C/C++、Java、Dockerfile、GraphQL、Razor、INI）。 |
| `AwAUI.Arc.Monarch.Languages.Extra` | 可选扩展语言包，补充 68 种额外 Monaco Monarch 语法（`MonarchExtraLanguages.Register()`）。 |
| `AwAUI.Arc.Highlighting` | 纯 .NET 语法高亮集成层（`ArcHighlighting.Enable()`），使用 `AwAUI.Arc.Monarch` 为 `CodeBlock`、`RichTextEditor` 和 `Markdown` 提供零原生依赖高亮。 |

### 特效与 AI 专属组件（12）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.Special.Core` | `AwAUI.Arc.Special.*` 与 `AwAUI.Arc.Special.Ai.*` 共享样式、色彩、弹簧与绘制辅助底座。 |
| `AwAUI.Arc.Special` | 聚合元包，引用 `Motion`、`Surfaces`、`Visuals`（共 **70 个高表现力动效与交互组件**）。 |
| `AwAUI.Arc.Special.Motion` | 加载器、指针特效（`DotGrid`、`GravityWell`、`InkFluid`）、动态排版与趣味物理控件。 |
| `AwAUI.Arc.Special.Surfaces` | Dock 与标签栏（`ToolDock`、`LiquidTabBar`、`MorphNav`、`OrbitMenu`、`ShareSheet`）、表面（`ControlCenter`、`SheetStack`、`WalletStack`）、玻璃卡片、导航、浮层与消息。 |
| `AwAUI.Arc.Special.Visuals` | 交互插画、画廊（`CoverFlow`、`LightboxGallery`）、音视频微件（`NowPlaying`、`VoiceOrb`、`VoiceRecorder`）、数据微件与特色滑块。 |
| `AwAUI.Arc.Special.Growth` | 7 个 SaaS 增长与转化微件（`LiveVisitors`、`ReferralCard`、`TeamSwitcher`、`UpgradePrompt`、`TrialBanner`、`SocialProofToast`、`InstallSnippet`）。 |
| `AwAUI.Arc.Special.Ai` | 聚合元包，引用全部 `AwAUI.Arc.Special.Ai.*` 与 `AwAUI.Arc.Special.Growth`。 |
| `AwAUI.Arc.Special.Ai.Agents` | Agent 编排与执行演示（`ToolCall`、`AgentPlan`、`AgentTimeline`、`AiWorkflow`、`AgentStatus`、`AgentHandoff`、`AgentCursor`、`ReasoningBlock`）。 |
| `AwAUI.Arc.Special.Ai.Writing` | 提示词、写作与行内辅助微件（`GhostText`、`CodeSuggestion`、`AiCommandPalette`、`StarterPrompts`、`ToneTuner`、`AiTranslate`、`TldrToggle`、`ReplyDraft`、`MeetingSummary`、`SmartFormFill`、`ResponseFeedback`、`SourceCards`）。 |
| `AwAUI.Arc.Special.Ai.Ops` | 模型运维、遥测与数据工作流（`ProviderStatus`、`ProviderKeys`、`TrainingRun`、`ContextWindow`、`GenerationStats`、`ModelCard`、`LlmCostCalculator`、`ConnectorSetup`、`AskYourData`、`EnrichColumn`、`PiiRedaction`、`TicketRouter`）。 |
| `AwAUI.Arc.Special.Ai.Multimodal` | 语音、图像与多模态微件（`DictationButton`、`SpeechPlayer`、`ImageGeneration`、`ImageReveal`、`SketchToImage`、`DesignToCode`）。 |
| `AwAUI.Arc.Special.Ai.Mascots` | AI 动画吉祥物与氛围微件（`AiMascot`、`CubeMascot`、`GhostMascot`、`PixelMascot`、`AiSpark`、`BuildingBlocks`）。 |

### 页面级区块、整页界面与移动端（11）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.Blocks` | 聚合包，统一注册全部 `AwAUI.Arc.Blocks.*` 样式表，并提供覆盖全部 **153 个区块与整页界面**（145 主组件 + 8 配套组件）的 AOT 安全 `BlockRegistry` 工厂。 |
| `AwAUI.Arc.Blocks.Core` | 区块目录元数据（`BlockCatalog`、`BlockGroup`、`BlockInfo`）、无障碍播报器与共享模型/样式。 |
| `AwAUI.Arc.Blocks.Ai` | 31 个 AI 与 Agent 区块：`AiChat`、`AiComposer`、`AiAnswer`、`ModelPicker`（及配套组件）、`ModelArena`、`PromptStudio`、`DocumentExtraction`、`AgentRun`、`AgentOrchestrator`、`McpServers`、`KnowledgeBase`、`EvalSuite`、`AgentBuilder`、`AgentGallery` 等。 |
| `AwAUI.Arc.Blocks.Analytics` | 22 个数据分析、财务、折线图与展品区块：`KpiDrilldown`、`MetricExplorer`、`RevenueExplorer`、`MrrWaterfall`、`CohortRetention`、`PivotBuilder`、`ChoroplethExplorer`、`HorizonChart`、`BudgetVariance`、`ActivityTerrain`、`RevenueGlobe`、`CustomerGalaxy`、`ExplodedView` 等。 |
| `AwAUI.Arc.Blocks.App` | 应用壳、登录认证、设置中心、计费/定价、引导页、通知中心、命令面板、搜索结果与工作区区块（`Sidebar`、`CommandPalette`、`InboxSidebar`、`DocsSidebar`、`EmptyStates` 等）。 |
| `AwAUI.Arc.Blocks.Marketing` | 营销落地页、电商与内容区块：首屏（`HeroSignup`、`AuroraHero`）、特性 Bento/对比表/滚动叙事、客户背书（`LogoMarquee`、`StatsBand`）、定价、结账/钱包/选座图/物流追踪、FAQ、更新日志、博客网格、页头与页脚。 |
| `AwAUI.Arc.Blocks.Screens` | 聚合元包，引用 `Commerce`、`Support`、`Workspace` 全部 14 套整页应用界面。 |
| `AwAUI.Arc.Blocks.Screens.Commerce` | 电商与客户整页界面：`ProductListing`、`ProductDetail`、`InvoiceStudio`、`TeamDirectory`。 |
| `AwAUI.Arc.Blocks.Screens.Support` | 客服收件箱与日历整页界面：`InboxTriage`、`SupportConversation`、`HelpCenter`、`MonthCalendar`、`WeekCalendar`。 |
| `AwAUI.Arc.Blocks.Screens.Workspace` | 项目管理与看板整页界面：`MetricsDashboard`、`MarketTerminal`、`KanbanBoard`、`ProjectBoard`、`GanttTimeline`。 |
| `AwAUI.Arc.Mobile` | **36 个触控优先的移动端组件**（44px 触控目标）：移动端按钮、底部抽屉、标签栏、导航栏、`PullToRefresh`、`InfiniteScroll`、`CarouselPager`、`ListGroup` / `ListCell` / `ListItem`、左滑操作与移动端选择器。 |

### 生产力与工作台控件（5）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.Dock` | IDE 式停靠布局系统：标签页分组、可拖拽分栏、自动隐藏边栏/浮窗、浮动窗口/卡片、键盘面板切换器与 JSON 布局持久化。 |
| `AwAUI.Arc.Ribbon` | Office 式响应式功能区：多选项卡、随窗口宽度自适应折叠的命令分组，以及快速访问工具栏。 |
| `AwAUI.Arc.Workflow` | 可视化节点图与工作流画布：端口、连线、平移/缩放、自动布局（`WorkflowAutoLayout`）、撤销/重做与 JSON 序列化。 |
| `AwAUI.Arc.RichTextEditor` | 块级富文本编辑器：文档引擎、格式化工具栏、剪贴板片段处理与语法高亮代码块。 |
| `AwAUI.Arc.DataGrid` | 电子表格式 `DataGrid`：区域选区、行内编辑会话、序列填充柄、查找控制器、撤销/重做命令栈与 TSV/CSV 剪贴板交互。 |

### 协议、媒体与 3D 引擎（6）

| 包名 | 说明 |
|---|---|
| `AwAUI.Arc.A2UI` | 完整的 **A2UI 1.0** Agent 驱动 UI 协议渲染器：JSON Pointer（RFC 6901）数据模型、消息校验器、Basic 与 Arc 组件目录、响应式数据绑定与无障碍映射。 |
| `AwAUI.Arc.Terminal` | `TerminalView` 终端控件与可插拔 `ITerminalBackend` 契约（支持接入 `libghostty-vt` 或 PTY 宿主），内置纯托管 VT100/ANSI 仿真器（`ManagedVtBackend`）、搜索高亮与输入编码器。 |
| `AwAUI.Arc.Pdf` | `PdfViewer` 文档查看器，支持缩略图、大纲、搜索、链接与可插拔 `IPdfBackend` 抽象（支持 PDFium / pdf.js / 无头测试模拟后端）。 |
| `AwAUI.Arc.Audio` | `IAudioPlayer` / `AudioPlayer` 音频播放控件与可插拔音频后端契约（miniaudio / 平台后端 / 确定性 `SimulatedAudioBackend`）。 |
| `AwAUI.Arc.Video` | `VideoPlayer`、`VideoSurface`、章节标记（`VideoChapters`）以及 WebVTT/SRT 字幕解析与渲染层（`VideoCaptionLayer`），支持可插拔视频后端。 |
| `AwAUI.Arc.Graphics3D` | 独立 .NET 3D 引擎与 AwAUI 视口控件：场景图、PBR 材质、光照阴影、动画系统、射线拾取、`OrbitControls`、glTF 加载器，内置纯托管 `DracoDecoder`、`MeshoptDecoder`、`Ktx2Decoder`（Basis Universal ETC1S/UASTC + Zstandard）与 earcut 多边形三角剖分。 |

## 从 TKCode.Arc（Avalonia）迁移

从 **TKCode.Arc** 迁移的团队可参考 [**TKCode.Arc → AwA.Arc 控件与设计令牌迁移对照指南**](docs/migration-from-tkcode-arc.md)，内容涵盖：

- **控件对照表**：`ArcWindow`、`Table`/`TreeTable` vs `AwA.Arc.DataGrid`、`Select`、`TreeSelect`、`ToastStack`、`InlineEdit`、`LazyValueField`、`OnScreenKeyboard` / `OnScreenKeyboardHost`、`VirtualizingUniformWrapPanel`、`SignaturePad` 等。
- **包名与命名空间说明**：NuGet 包 ID 使用 `AwAUI.Arc*`，程序集与 C# 命名空间保持 `AwA.Arc*`。
- **设计令牌映射**：`ArcDesignTokenKind` / `DynamicResource` 与 `--arc-*` CSS 自定义属性及 Tailwind v4 工具类（`bg-surface`、`text-foreground`、`border-border-strong`、`rounded-control`、`shadow-floating`）的完整对照。

## 测试套件（7 个项目，557+ 项测试）

| 测试项目 | 覆盖范围 |
|---|---|
| `tests/AwA.Arc.Core.Tests` | 核心算法：OKLCH/OKLab 色域映射、8 套强调色预设与 10 级调色板推导、弹簧求解与 `MotionValue`、圆角与像素主题、手势物理、格式化、`WordDiff`/`WordPacer` 与 `ArcIcons`。 |
| `tests/AwA.Arc.Tests` | 无头 UI 组件端到端测试、交互状态流转及 `SoftwareRenderBackend` 像素渲染验证（覆盖 `AwA.Arc`、`AwA.Arc.Pro`、`AwA.Arc.AdvancedCharts`）。 |
| `tests/AwA.Arc.Track3.Tests` | `QrCode`、`GradientMesh`、`Monarch`、`Highlighting`、`StreamMark`（含 Mermaid / RaTeX）、`Markdown`、`Chat` 与 `Editor`（含 Controls / Lsp）。 |
| `tests/AwA.Arc.Productivity.Tests` | `Dock`、`Ribbon`、`Workflow`、`RichTextEditor` 与 `DataGrid`。 |
| `tests/AwA.Arc.Special.Tests` | 全部 70 个 `AwA.Arc.Special` 与 51 个 `AwA.Arc.Special.Ai` 交互组件和 AI 原理动画。 |
| `tests/AwA.Arc.BlocksAndMobile.Tests` | 覆盖全部 153 个 `AwA.Arc.Blocks.*` 区块/整页的 `BlockRegistry` 实例化与渲染测试，以及全部 36 个 `AwA.Arc.Mobile` 组件测试。 |
| `tests/AwA.Arc.MediaAndProtocol.Tests` | `A2UI` 1.0 协议一致性、`Terminal`、`Pdf`、`Audio`、`Video` 与 `Graphics3D`（场景图、射线拾取、Draco/Meshopt/KTX2/Zstd 解码器）。 |

## 构建、测试与运行桌面画廊

构建需要 **.NET 11 SDK**（版本见 [`global.json`](global.json)），全部 `AwAUI.*` 依赖通过 NuGet 自动还原（版本集中管理在 [`Directory.Packages.props`](Directory.Packages.props)）：

```bash
# 构建完整解决方案（61 个库 + 1 个工具 + 2 个画廊项目 + 7 个测试套件）
dotnet build AwA.Arc.slnx

# 运行全部 7 个测试套件（557+ 测试）
dotnet test AwA.Arc.slnx

# 单独运行指定测试套件
dotnet test tests/AwA.Arc.Core.Tests
```

### 运行交互式桌面画廊

启动 `samples/AwA.Arc.Gallery.Desktop`（支持 macOS / Windows / Linux），顶部工具栏支持实时切换明暗模式、强调色预设、密度、圆角风格与动效档位：

```bash
# 默认 GPU 渲染启动
dotnet run --project samples/AwA.Arc.Gallery.Desktop

# 以暗色模式启动并自动打开 DevTools 面板（运行中也可按 F12 切换）
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --dark --devtools

# 强制软件渲染或直接跳转至指定组件页面
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --software --page buttons
```

## 仓库结构

| 路径 | 说明 |
|---|---|
| `src/` | 全部 61 个 `AwA.Arc.*` 模块化库项目（`net10.0;net11.0`，支持 NativeAOT 与裁剪；以 `AwAUI.Arc.*` 包 ID 发布）。 |
| `samples/AwA.Arc.Gallery` | 跨平台交互式组件画廊核心应用。 |
| `samples/AwA.Arc.Gallery.Desktop` | macOS / Windows / Linux 桌面宿主（支持 `--dark`、`--devtools`、`--software`、`--page`）。 |
| `tests/` | 7 个 xUnit 测试项目，覆盖核心算法、无头 UI 渲染、生产力、特效/AI、区块/移动端及媒体/协议包。 |
| `.github/workflows/ci.yml` | GitHub Actions 跨平台持续集成配置（`ubuntu-latest`、`windows-latest` 与自有的 macOS ARM64 runner）。 |

## 许可证

MIT License，详见 [LICENSE](LICENSE)。

关于开源项目致谢、字体许可与第三方声明（Arc、TKCode.Arc、Lucide、`@ant-design/colors`、AwAUI、StreamMark、`remend`、RaTeX 与 KaTeX 字体、Visual Studio Code / Monaco / Monarch、Sweetie-16 调色板、A2UI 1.0、three.js、earcut、meshoptimizer、Draco、Basis Universal 与 Zstandard），请参阅 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
