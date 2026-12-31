# 版本日志

本文件记录 AwA.Arc 的已发布版本变更。版本号遵循语义化版本。

## [Unreleased]

## [0.4.0] - 2026-12-31

**AwA.Arc 0.4.0 正式版**，全面升级至 **`AwAUI 0.4.0`**；新增独立组件包 **`AwA.Arc.EclipseToggle`**；完成全部 51 个 AI 与 Growth 特殊组件的对标打磨与可见性运动控制；落地基于 `DemoViewport` 的视口外演示时钟挂起及 NetWasm Gallery 裁剪、分包、双语路由索引与离线文档能力；整合大量生产力套件、表格、终端、Markdown 拖选自动滚动与基础控件修复；同步重新生成全量 547 份 `agentdocs/` 至 `0.4.0`。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.25` 升级至 **`0.4.0`**，`.github/workflows/ci.yml` 的 NetWasm 检出标签同步更新至 `v0.4.0`。
- 为 `samples/AwA.Arc.Gallery.NetWasm` 补齐 `AwAUI 0.4.0` 新增的 `BrowserInterop.StorageFolderChildren` 桥接声明。
- 同步更新 `Directory.Build.props` 版本号及全量 **547** 份 `agentdocs/`（383 组件、143 区块、16 页面、5 指南）至 **`0.4.0`**。

### 新特性

- **全新日蚀主题切换组件包（`AwA.Arc.EclipseToggle` / NuGet `AwAUI.Arc.EclipseToggle`）**：新增日蚀光晕与月面渲染主题切换控件、Gallery 演示页面与独立测试套件，支持月面图集坐标预计算、粒子路径复用与视口外星空暂停。
- **全量 51 个 AI 与 Growth 组件对标刷新（`AwA.Arc.Special.Ai.*`、`AwA.Arc.Special.Growth`）**：系统性完善全部 51 个 AI 与 Growth 组件的布局、视觉令牌、动效节奏与交互剧本；引入 `AiVisibleTimer` 按可见时间计量演示定时器，新增 `AiAvatar` 与 `ImageRevealSampler`；更新 Gallery AI 预览（附 Inter 4.1 示例字体及许可声明）、[docs/ai-gallery-parity.md](docs/ai-gallery-parity.md) 对照记录与大规模保真度及可见性测试。
- **NetWasm Gallery 路由与离线文档能力（#122）**：生成双语直链路由索引，支持在浏览器缺乏 Wasm 特性时直接提供文档阅读并保持离线导航，支持带版本修订的按需分包暂存与跨包跳转恢复。

### 性能

- **离屏演示时钟挂起（`DemoViewport` / `AwA.Arc.PauseOffscreenDemos`）**：支持在 NetWasm Gallery 等场景下于视口外自动挂起自主演示时钟并在滚回时无缝续播（真实音频、外部输入与用户显式操作不受阻塞），覆盖 Special AI/Growth、动效、图表、3D、`EclipseToggle` 等组件，同时缓存稳态文件夹绘制。
- **组件与浏览器端加载优化**：`Spreadsheet` 复用可见行并在 overscan 范围内延迟视口平移；`Graphics3D` 复用索引投影并精简纹理采样；Gallery 在滚动与文档切换期间保留已挂载预览；NetWasm Gallery 裁剪各分包体积并仅加载一次共享字体。

### 修复与改进

- **Markdown 与会话面板拖选边缘自动滚动（#79）**：`MarkdownView` 与 `TranscriptView` 在按住指针拖选到滚动容器边缘或容器外时按帧平稳自动滚动并继续扩展选区，保持单一拖动所有者并在抬起或取消时可靠停止。
- **终端与电子表格**：`Terminal` 在视口宽度变更时支持回滚区文本重排（reflow）与图形重映射，并按顺序导航搜索匹配；`Spreadsheet` 保护合并与重做期间的只读单元格内容、正确处理重置尺寸失效与合并/跨表区域导航，并修复 XLSX 尺寸往返。
- **编辑器与富文本**：`RichTextEditor` 将剪贴板编辑限定在当前活动表格单元格内；修复编辑器空格键误触发外层页面滚动；保持 Markdown 字面量往返一致。
- **基础控件、表格与生产力套件（#119 等）**：
  - `SegmentedControl` 支持双轴滑块定位以适配换行选项轨道；`ResizablePanels` 保持分隔柄居中并在受控释放时清理 `data-dragging`；受控选择控件与数值输入支持显式 `null` 清空，选择器遵循边界约束并在禁用时重置浮层，加载器取消后可正常恢复并正确聚焦字段编辑器。
  - `DataGrid` 与 `TreeTable` 在列拖拽时保持表头稳定、对齐固定列、尊重筛选值并刷新懒加载与已编辑树行。
  - `DockLayout` 恢复移动后的停靠分组并加强挂载态拖拽交互测试；`Ribbon` 共享切换状态；`Planning` 在甘特图排程与关键路径中遵守日班次，日历循环事件按窗口定位并支持移动系列覆盖；`Reporting` 修正交叉表汇总与多页布局；`Workflow` 修复历史记录与导入校验；`A2UI` 保持写入、模板索引与数值校验一致。
  - `Audio` / `Video` / `Pdf`：清理空字幕轨、校验 WAV 块并支持 PDF 视图旋转；`Blocks` 在 `InvariantGlobalization` 模式下正确格式化展示块与 CRM 数值。
- **测试与 CI（#68、#121）**：CI 全量测试改为在 Release 优化构建下运行并在 Linux 环境中安装 Noto CJK 字体以覆盖中日韩文本塑形测试；串行化会重置主题的 `GalleryDocMarkdownTests` 避免并发主题污染。

### 验证范围

- 在 macOS（Apple Silicon）上完成 `AwA.Arc.slnx` 双目标（`net10.0` + `net11.0`）Release 构建（0 警告、0 错误）、`AwA.Arc.Gallery.NetWasm` Release 构建（0 错误），全部 12 组单元测试 **4,251 / 4,251 通过**，并完成全量 547 份 `agentdocs/` 生成与校验。Windows / Linux 构建与 NuGet 打包发布由 CI 与发布流水线验证。

## [0.3.11] - 2026-12-27

**AwA.Arc 0.3.11 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.25`**、NetWasm 示例升级至 **`NetWasm.Sdk 0.18.1`**；一次性解决 16 个社区议题（`#42`、`#50`、`#54`、`#57`–`#60`、`#66`–`#67`、`#69`–`#75`），涵盖 ERP 核心扩展能力（可编辑 `TreeTable`、独立 `QueryBuilder`、可视化 `FormDesigner` / `FormSchemaRenderer`、`PivotGrid` 自定义聚合、`Reporting` 图表与自定义元素、`WorkflowCanvas` 自定义边渲染）、原生 OS 浮动停靠窗口宿主、主题化滚动条与变高虚拟列表、PDF 框选标注、全 30 个本地化包的俄语（`ru`）词典，以及终端 VT/Unicode 与多项基础控件缺陷修复；同步更新 `agentdocs/` 至 `0.3.11`。没有破坏性公开 API 变更。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.23` 升级至 **`0.3.25`**，`.github/workflows/ci.yml` 的 NetWasm 检出标签同步更新至 `v0.3.25`。
- `samples/AwA.Arc.Gallery.NetWasm` 的 `NetWasm.Sdk` 由 `0.18.0-preview.1` 升级至 **`0.18.1`**。

### 新特性

- **ERP 控件覆盖与扩展能力（#42）**：
  - **可编辑 `TreeTable` 与自定义树形单元格（`AwA.Arc.Tables`）**：`TreeTableColumn` 新增 `Editable`、`CellTemplate`、`CellEditorTemplate`、`Validator`；`TreeTable` 新增内联草稿编辑、校验、提交/取消、Undo/Redo（`F2` / 双击 / `Ctrl+Z` / `Ctrl+Y`）与焦点恢复契约，现有只读行为不变。
  - **独立高级查询构建器 `QueryBuilder`（`AwA.Arc.Tables`）**：不依赖 `DataGrid` 实例，支持条件行增删复制、嵌套 AND/OR 分组、Text/Number/Date/Boolean/Enum/Lookup 与自定义 `ValueEditor`、`Evaluate` 求值及 NativeAOT JSON 序列化/回显。
  - **可视化 `FormDesigner` 与 `FormSchemaRenderer`（`AwA.Arc.Pro`）**：提供 12 列网格对齐画布、9 种字段 Palette（Text/Number/Date/Select/Checkbox/Switch/TextArea/Lookup/SectionHeader）、拖拽移动与列宽缩放、属性与校验面板、NativeAOT JSON 快照 Undo/Redo、JSON 保存/加载、实时交互预览，以及 `FormSchema.ToRecordFieldDefinitions()` 直接桥接 `RecordEditor`。
  - **`PivotGrid` 自定义聚合（`AwA.Arc.Planning`）**：新增 `PivotAggregate.Custom`、`PivotField.CustomAggregate` 委托与无反射 `PivotField.CustomMeasure<TRow>`，统一作用于 body、subtotal、grand total、Top N 并保留完整 `DrillDown` 匹配行。
  - **`Reporting` 图表与自定义元素（`AwA.Arc.Reporting`）**：新增一等公民矢量图表 `ReportElementKind.Chart`（Bar/Line/Pie，支持报表数据绑定）与 `ReportElementKind.Custom` + `IReportCustomElementRenderer` / `ReportCustomElementRegistry`，在设计器、Viewer、HTML、PDF、XLSX 中输出一致，未注册自定义元素优雅降级并输出告警。
  - **`WorkflowCanvas` 自定义边渲染（`AwA.Arc.Workflow`）**：新增 `WorkflowEdgeRenderContext` 及 `EdgeRenderer` / `EdgeLabelRenderer` 钩子，支持自定义端帽、crow's-foot 装饰与徽章标签，保持内置样式、命中测试、选中、Undo/Redo 与 JSON 序列化不变。
- **Dock 原生 OS 独立浮动窗口宿主（#54，`AwA.Arc.Dock`）**：新增内置 `AwAUIDockFloatingWindowHost`（基于 AwAUI `WindowManager` / `Window`），支持主题实时同步、屏幕坐标拖出撕裂、激活层级同步、OS 关闭拦截与一键/双击回靠；`DockLayout` 在 `Window` / `Auto` 模式下自动发现多窗口宿主并在单视图宿主下优雅回退浮层。
- **主题化滚动条与变高虚拟列表（#72、#73，`AwA.Arc.Primitives` / `AwA.Arc.Core`）**：
  - 新增 `--arc-scrollbar-*` Light/Dark/High-Contrast 设计令牌与可复用 `Scrollbar` / `ScrollAreaCorner` 控件（支持触控尺寸与 RTL），并集成至 `ScrollArea`。
  - 新增 `VirtualizingList` 与 `VirtualizingListController`，支持按需实测可变行高、按项预估高度、动态重测、滚动锚定、键盘导航与主题化滚动条。
- **PDF 框选标注与 OCR 区域高亮（#50，`AwA.Arc.Pdf`）**：新增 `PdfBoxAnnotation`（含 `FromEdges` 辅助）、Single/Continuous 视图模式下的框选叠层与标签渲染、点击选中回调以及交互式手动绘制与删除标注。
- **浮层、侧栏、AI 表面与 DX 增强（#60、#66、#69、#75）**：
  - `DialogContent` / `DrawerContent` 新增惰性 `RenderBody` 委托；`CopyButton` 新增 `IconOnly` 与本地化支持（#60）。
  - `Sidebar` 折叠为图标栏时新增悬停/点击子菜单浮层，新增 `Header` / `Footer` / `RenderHeader` / `RenderFooter` / `ShowCollapseToggle` / `ActiveId` 插槽（#66）。
  - `ToolCall`、`ToolCallGroup`、`ReasoningBlock` 遵循外部 CSS 自定义属性与字号/图标尺寸；`ToolCallGroup` 新增 `HeaderMarkMode`、`ToolMark` 视觉去重与 `ShowRetry`（#69）。
  - `ArcThemeManager` 立即执行晚注册的 `ModuleInitializer` 样式注册器；`StatusDot` 默认标签接入本地化；`Audio` / `Video` 暴露 `IsSimulated` 与模拟后端告警，并补充暗色主题与媒体后端配置说明（#75）。
- **全量俄语（`ru`）本地化与文档对齐（#74）**：为全部 30 个本地化 UI 包补齐地道俄语 `Localization/ru.json`（每语种 4,032 条键），新增 `AwA.Arc.Mobile`、`AwA.Arc.Audio`、`AwA.Arc.Video` 的 `en` / `zh-Hans` / `ru` 词典与运行时接入；修正 `README.md` / `README.zh-CN.md` 的本地化包数（30 个）与内置 Lucide SVG 图标数（223 个）。

### 修复

- **图表与 AI 组件渲染（#67、#70、#71）**：修复 `DonutChartMath`、`DonutChartRenderer`、`WaffleChartMath` 中浮点与字节色道换算错误；新增 `ArcSpecialAiParts.ScaleAlpha` 保留 `StarterPrompts` 应用徽章透明度；为 `SourceCards` 预览/卡片/堆叠画布声明 `DrawingSurface.PaintOverflow`。
- **日期时间选择器与表格（#57、#58、#59）**：修复 `DatePicker`、`Calendar`、`TimePicker` 受控 `null` 状态被覆盖的问题并将 `TimePicker.DefaultTime` 默认为 `null`；锁定 `Table` 滚动容器与表体正交溢出轴、新增 `FillHeight` 模式并同步列宽调整后的最小宽度；改用半透明排序列底色、通过 `OnDoubleClick` 触发 `OnRowActivated`、新增 `ExternalSort` 并让自定义 `Comparer` 控制空值排序。
- **终端 VT / Unicode 与行缓存（`AwA.Arc.Terminal`）**：加固 `ManagedVtBackend` 宽字符覆盖/擦除/换行完整性、样式表压缩、BCE 样式归一化、滚动区越界保护及 `ICH`/`DCH`/`REP`/`HPA`/`HPR`/`VPR`/`CHT`/`CBT` CSI 序列处理；完善 `TerminalUnicode` 对 BMP Emoji、零宽格式符、VS16 与组合附加符的处理；在 `TerminalPalette` 变更时自动失效 `TerminalRowCache`。

### 验证范围

- 在 macOS（Apple Silicon）上完成 `AwA.Arc.slnx` 双目标（`net10.0` + `net11.0`）Release 构建与 NativeAOT/Trim 分析器校验（0 警告、0 错误），全部 11 组单元测试 **3,674 / 3,674 通过**，并重新生成全量 546 份 `agentdocs/` 文档。Windows / Linux 构建与 NuGet 打包发布由 CI 与发布流水线验证。

## [0.3.10] - 2026-12-26

**AwA.Arc 0.3.10 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.23`**；完成全库 505 个组件的系统性性能优化与多处定时器/重建状态缺陷修复；改进代码编辑器的行内提示布局并新增 NativeAOT 安全的 TextMate 语法与语义高亮 API；重写营销页眉与页脚区块动画；同步更新 `agentdocs/` 至 `0.3.10`。没有破坏性公开 API 变更。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.20` 升级至 **`0.3.23`**，随之而来的变化：
  - 修复 Windows 10 上无边框窗口点击任务栏图标无法最小化，以及扩展标题栏窗口上方多出原生标题栏的问题。
  - 修复 Windows 上韩文输入法组合期间吞 ASCII 字符、混合 BiDi 文本行尾按右键死循环、DirectWrite 下裸 Emoji 单色回退，以及 `State<T>(null)` 构造歧义。
  - 带来 GPU 胶囊线段实例流、软件光栅 SIMD 与 macOS / Win32 局部呈现性能优化，以及 `AutoStartService`、`Window.Icon`、扩展 Lucide 图标等框架新能力。

### 新特性

- **代码编辑器 TextMate 语法与语义高亮（`AwA.Arc.Editor` / `AwA.Arc.Editor.Controls`）**：新增 NativeAOT 安全的 TextMate 语法解析与分词器（支持 JSON 与 Plist XML、`injectTo` 与 Oniguruma 正则转译），新增 `CodeEditorLanguages.RegisterLanguage` / `RegisterTextMateGrammar` 与 `EditorDocument.RegisterSemanticTokensProvider`。
- **营销页眉与页脚区块（`AwA.Arc.Blocks.Marketing`）**：重写 `SiteHeader` 并完善 `CtaSection`、`FooterMarquee`、`NewsletterSignup`、`SiteFooter` 与文档示例，悬停滑块、当前项指示条、双半片拆分 Mega 面板与移动端抽屉均由合成器槽位驱动，交互与滚动零组件重建。

### 修复

- **代码编辑器行内提示与 CJK 宽度**：`InlayHintsController` 迁移至装饰器注入文本，使行内提示占据真实水平空间、不再遮挡源码；按实际字形前进宽度度量，修复中文等宽字符在行内提示与 Git Inline Blame 胶囊中被截断的问题。
- **重入定时器风暴**：修复 `RealtimeStream`、`PiiRedaction`、`SocialProofToast`、`ProviderStatus`、`CodeSuggestion`、`GhostText` 等组件在帧回调中清空定时器句柄后重入调度导致的定时器指数级倍增问题。
- **父级重建状态丢失与死循环**：为受影响的 AI、分析展示与基础组件补齐字段级 `PropsEqual` / `AdoptProps`，修复父级重建时重置或清空活状态（如 `ContextWindow`、`ProviderKeys`、`TrainingRun`、`AgentTimeline`、`AgentPlan`、`ToneTuner`）的问题；修复 `PromptCache` 估算高度与实测高度振荡死循环、以及 `ToneTuner` 高度缓存被启发式值污染导致末行被裁切的问题。
- **测试稳定性**：修复 `DateRangePicker` 测试在每月 26–31 日因预设区间撞上月初关闭期而误报失败的问题。

### 性能

- 全库 956 个 Gallery 示例基准汇总（对比 0.3.9 基线）：父级重建总分配 **-64.6%**（总 CPU **-53.5%**），空闲/指针触发组件重建次数 **-75.1% / -80.5%**，空闲帧总分配/CPU **-27.0% / -30.4%**，指针帧总分配/CPU **-22.4% / -27.4%**，热挂载总内存 **-7.1%（省 57 MB）**。
- **合成器槽位零分配动画**：`GravityWell`、`LightboxGallery`、`WalletStack`、`LogoMarquee`、`WorkflowCanvas`、`RichTextEditor` 手柄、`MegaMenuMorph`、`PresenceStack`、`CursorTrailDraw` 等迁移至 `Element.SetVisualOverride`，其中 `WorkflowCanvas` 与 `LogoMarquee` 空闲帧分配降 **-99% ~ -100%** 并转为纯合成零重绘，`GravityWell` 指针帧分配降 **-67%**。
- **消除悬停与空闲整树重建**：`JsonViewer`、`TreeTable`、`BarChart`、`SplitBar`、`EmojiPicker`、`MrrWaterfall`、`MetricExplorer`、`ChoroplethExplorer`、`SpotlightGrid`、`CodeEditor`、`ExpandingButtonGroup`、`WindowRange`、`SourceCards` 等将状态局部化或改为命令式更新，悬停/指针期重建次数降 **-98% ~ -100%**。
- **惰性载体初始化与结构化 Props 判等**：`AwA.Arc.Special.Ai.*`、`AwA.Arc.Special.Growth`、`AwA.Arc.Blocks.Analytics` 展示块、`AwA.Arc.Graphics3D`、`AwA.Arc.A2UI`、`AwA.Arc.DataGrid` 等延迟初始化丢弃载体未使用的引擎与缓存，父级重建分配普遍降 **-90% ~ -100%**。
- **CPU 像素模拟 SIMD 与 3D 资产流式解码**：`InkFluid`、`VoiceOrb`、`GradientMesh` 引入 NativeAOT 安全的 `Vector128<float>` 向量化与直写 `Bitmap`（保留完整标量回退），空闲/指针 CPU 降 **-56% ~ -69%**；`AwA.Arc.Graphics3D` 改为流式基线 JPEG 解码、glTF 非稀疏 accessor 零拷贝切片与复用 GL 回读缓冲，模型热挂载内存降 **-73%**、耗时降 **-64%**。
- **高频绘制批处理与分层缓存**：`ActivityHeatmap` 拆分静态底图与悬浮叠层（指针分配 **-53% ~ -79%**），`FunnelChart`、`WindRoseChart`、`SankeyFlow`、`KeycapKeyboard`、`PhotoGrid`、`ChargeSession`、`SpoilerDust`、`MultiRegionFailover` 等增加静态 `DisplayList` / 路径 / `TextLayout` / `Stroke` 缓存与批量图元绘制。

### 验证范围

- 在 macOS（Apple Silicon）上完成 `AwA.Arc.slnx` 双目标（`net10.0` + `net11.0`）Release 构建（0 警告、0 错误）、全部 11 组单元测试（**3,642 / 3,642 通过**）、全部 505 组件 / 956 示例基线对比与像素快照校验。x86-64 SIMD 与 Windows/Linux 真机构建将由 CI 与发布流水线验证。

## [0.3.9] - 2026-12-25

**AwA.Arc 0.3.9 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.20`**；同步更新 `agentdocs/` 至 `0.3.9`。组件代码与 0.3.8 相同，没有公开 API 变化。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.19` 升级至 **`0.3.20`**，随之而来的变化：
  - Windows 上第一次出现模糊效果时不再卡顿。所需的着色器改为在窗口显示首帧之后于后台创建。
  - 切换页面时的内存分配减少：从未打开的 `Popover`、`Dialog` 等浮层不再生成内容、标题与描述的 id。

### 验证范围

- 在 macOS 上运行了全部测试，并对比过 `MagnifyDock` 的局部重绘：软件渲染与 Metal 均与整帧重画一致。Windows 上模糊效果的改进来自 AwAUI，未在 Windows 真机上单独验证。

## [0.3.8] - 2026-12-25

**AwA.Arc 0.3.8 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.19`**，修复用到 `StreamMark` 的 NetWasm 页面应用无法启动的问题；降低 `MagnifyDock`、`TextShimmer`、浮层与终端的运行开销；同步更新 `agentdocs/` 至 `0.3.8`。没有公开 API 变化。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.16` 升级至 **`0.3.19`**。同时引用 `AwAUI.Shadcn` 的应用请注意，其中的 `ChartSeries` 已改名为 `ChartDataSeries`。
- 随引擎升级而来的变化：Windows 与 macOS 的 GPU 窗口只重画变化的部分，每个窗口多占一份画面大小的显存；`visibility` 不为 `visible` 的控件不再被读屏访问；修复 Linux 上 GPU 渲染的内容错位，以及 macOS 上偶尔缺一小块图形。

### 修复

- **StreamMark（NetWasm 页面应用）**：图片下载用到的 `SocketsHttpHandler` 会让编译结果依赖浏览器没有的 `wasi:sockets`，整个应用因此无法启动。现在可以在编译时移除它，改用平台自带的 HTTP 实现。直接或通过 `Markdown`、`Chat`、`A2UI` 间接用到 StreamMark 的 NetWasm 页面应用，需要在项目文件中加入：

  ```xml
  <ItemGroup>
    <RuntimeHostConfigurationOption Include="AwA.Arc.StreamMark.UseSocketsHttpHandler" Value="false" Trim="true" />
  </ItemGroup>
  ```

  桌面应用不需要改动，行为不变。

### 性能

- **MagnifyDock**：图标与提示标签改由 visual slot 移动，不再每帧生成 CSS 字符串；底座只在位置或高光变化时重绘。
- **菜单、提示与悬停卡片**：`DropdownMenu`、`ContextMenu`、`UserMenu`、`Tooltip` 与 `HoverCard` 的内容在首次打开时才构建，从未打开过的不再随页面一起构建。
- **TextShimmer**：循环扫光改用共享时钟，不再让窗口一直按显示器刷新率出帧；所在标签页隐藏时停止，重新显示后继续。
- **终端**：回滚缓冲改为环形缓冲并复用丢弃的行，写满后每输出一行不再搬移整个缓冲。

### Gallery

- 文档正文的行内代码、加粗与链接随文字换行，不再各占一行。
- 语言选择在不同网页包之间保留，刷新后仍然有效；切换到中文后，字体下载完成前已显示的文字不再是方块。
- `/arc/sidebar` 这类不带网页包名的短地址会打开正确的页面。

### 验证范围

- 合成层动画的局部重绘在 macOS 上对比过 `MagnifyDock`：软件渲染与 Metal 均与整帧重画一致。Windows 的 Direct3D 11 渲染未做同样的对比。

## [0.3.7] - 2026-12-24

**AwA.Arc 0.3.7 补丁版**，修复 TreeView、JsonViewer、TreeTable 展开后内容消失，以及另外 9 个组件动画结束后没有停在最终状态的问题；侧栏补齐折叠与展开动画；修复约 55 个组件和页面块的功能缺陷；同步更新 `agentdocs/` 至 `0.3.7`。

### 行为变化

- `SpendAlert`：提醒阈值的上限由 200% 改为 100%，与 Arc 官方一致。花费比例本身封顶 100%，更高的阈值原本就不会触发。
- `PricingCalculator`：座位数超出上限的方案不可再选。
- `Sidebar`、`InboxSidebar`：窗口内按 `[` 键会折叠或展开侧栏；焦点在输入框、菜单或对话框内时不触发。应用自己要用这个键时，设 `IsShortcutEnabled = false` 关闭。

### 新特性

- **侧栏动画**：`Sidebar`、`InboxSidebar` 以弹簧折叠为 64px 图标栏，图标位置不变，计数变为圆点，行显示悬停提示；`Sidebar` 分组与 `DocsSidebar` 章节按高度展开收起。补充 `aria-label`、`aria-expanded` 与焦点环，并遵守减少动态效果的设置。
- 新增可选 API：`TwoFactorSetup.OnDone`、`SignIn.OnSignedOut`、`AiComposer.OnSendWithTools`、`Sidebar.IsShortcutEnabled` 与 `InboxSidebar.IsShortcutEnabled`、`SeatMap.Tiers` 与 `SeatMap.Seats`。

### 修复

- **TreeView、JsonViewer、TreeTable**：展开动画结束后，新展开的行不再变为空白（[AwAUI#218](https://github.com/AwAUI/AwAUI/issues/218)）。
- **动画结束后的状态**：`VoiceTranscript` 的新文字、`NowPlaying` 切歌后的曲名、`MorphNav` 的品牌名、`TicketTear` 重置后的票根、`UndoToast` 的重新打开按钮、`PageCurl` 的书页不再停留在不可见状态；`BottomSheet`、`StretchRefresh` 与 `NowPlaying` 下拉后会回到原位；`SourceCards` 展开后显示全部卡片。
- **CodeBlock**：复制按钮现在会写入剪贴板，此前只显示“已复制”。
- **OtpInput**：六个格子完整显示在卡片内；在已填的格子里输入只替换该位；支持退格、方向键、Home / End、回车与粘贴。
- **CommandPalette**：命令分组不连续时，回车执行的是高亮的命令，且只执行一次。
- **表单与流程**：`LiveCheckout` 校验公司与邮箱后才能付款；`RolesPermissions` 放弃修改时回到上次保存的状态；`SmartScheduler` 的自然语言输入会影响时长、时段与排序；`TwoFactorSetup` 只接受数字验证码；多个表单的错误改为在界面上可见。
- **展示块**：`RevenueGlobe` 回放速度、`LayoutMorph` 关闭卡片后的位置、`ActivityTerrain` 在减少动态效果时的悬停卡片、`ExplodedView` 的图层高亮。
- **AI 与 Agent 块**：播放、暂停与流式状态由时钟驱动；提示词、变量与筛选会影响结果；`AiInlineEdit` 全部接受时保留已拒绝的修改。
- 以 `Div` 实现的可点击卡片改为按钮，可用键盘操作。

### Gallery

- 新增 510 个目录条目的中英文文档，支持 NativeAOT 与 NetWasm；中文字体按需加载。
- 安装命令改为实际发布的包名 `AwAUI.Arc.*`。

### 测试与验证

- main（含 PR #46 – #48）与 PR #49 的 CI 在 Ubuntu、macOS 与 Windows 上全部通过，包含全解决方案构建、全部测试项目、AOT 与裁剪分析、`AwA.Arc.AgentDocs` 校验和 Gallery 的 NetWasm 构建。
- 新增七组回归测试，通过真实点击、按键、时钟推进与画面比对断言界面上可见的结果，而不只检查文本是否存在。

## [0.3.6] - 2026-12-24

**AwA.Arc 0.3.6 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.16`**，并修复 StreamMark 的脚注解析与自定义行内规则递归解析问题；同步更新 `agentdocs/` 至 `0.3.6`。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.13` 升级至 **`0.3.16`**。
- 随框架升级带来的行为变化：系统字体与字符回退改由平台原生接口解析（macOS 界面字体变为 San Francisco，Windows 使用 DirectWrite，Linux 使用 fontconfig），文字度量与换行位置可能与此前略有差异；触摸滚动现在遵守 `touch-action`。

### 修复

- StreamMark：相邻脚注定义之间没有空行时，后一条不再被并入前一条（[#44](https://github.com/AwAUI/AwA.Arc/issues/44)）。
- StreamMark：自定义行内规则调用 `InlineSyntaxContext.ParseInlines` 时，子区间内未匹配的 `]` 不再弹出外层 `[` 并抛出 `ArgumentOutOfRangeException`；未匹配的反引号与公式定界符也不再影响外层文本的解析。

### 测试与验证

- 全解决方案 `AwA.Arc.slnx` Release 与 Debug 构建：**0 警告、0 错误**；`AwA.Arc.AgentDocs` 生成与校验通过（546 个文件、9,777 条 API）。
- 11 组测试共 3,516 项：首轮 3,510 项通过，6 项按耗时判定的用例在本机高负载下超时；单独重跑 `AwA.Arc.StreamMark.Mermaid.Tests`（242 项）与主测试项目中涉及的测试类（147 项）全部通过。

## [0.3.5] - 2026-12-23

**AwA.Arc 0.3.5 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.13`**，以自研托管 Mermaid 引擎替换 `Mermaider`，降低基础组件的逐帧开销与内存占用，并修复 DataGrid、Terminal、StreamMark 等问题；同步更新 `agentdocs/` 至 `0.3.5`。

### 破坏性变更

- `MermaidDiagramRenderer.ConfigureOptions` 的参数与返回类型由 `Mermaider.Models.RenderOptions` 改为 `MermaidRenderOptions`，使用过该回调的代码需要相应修改。`AwA.Arc.StreamMark.Mermaid` 不再依赖 `Mermaider`。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.8` 升级至 **`0.3.13`**。
- `NetWasm.Sdk` 升级至 `0.18.0-preview.1`，.NET SDK 升级至 `11.0.101`。

### 新特性

- **自研 Mermaid 引擎**：进程内将 24 种图表渲染为 SVG，支持 NativeAOT 与裁剪，并限制输入规模，超大或格式错误的源码不会抛异常或卡死。
- **DataGrid**：新增公开的自定义单元格渲染 / 编辑钩子，以及富编辑器焦点与 IME 保护。
- **Gallery**：`studio` Bundle 拆分为 `editor`、`markdown`、`studio`、`office`。

### 性能

- transform / opacity 动画改由合成器视觉覆盖驱动；加载类动画统一由每窗口一个帧回调推进（新增 `ArcSpinner`）。
- 基础组件按需分配状态、减少渲染元素；`UsageMeter` 的元素数从 55 降至 15。
- `GlassTabBar` 动画按显示帧推进；大型 Venn 图布局提速数倍。

### 修复

- DataGrid：内联文本编辑器聚焦与草稿保留、表头筛选复选框的点击冒泡与弹层裁剪。
- Terminal：Windows ConPTY 在父进程重定向时的句柄设置与退出时的输出排空。
- StreamMark：在超出视口的长文档内按下时不再跳回开头。
- Primitives：`HoldToConfirm` 要求不间断按住、`ArcListHighlight` 高亮状态残留、`CartFly` 购物袋停在倾斜状态、`Button` 加载结束后仍挂载旋转图标。
- Editor：悬停快速修复按钮文案本地化。

### 测试与验证

- 全解决方案 `AwA.Arc.slnx` Release 与 Debug 构建：**0 警告、0 错误**；`AwA.Arc.AgentDocs` 生成与校验通过（546 个文件、9,777 条 API）。
- 11 组测试共 3,498 项：首轮 3,497 项通过，1 项按耗时判定的 Mermaid 用例在高负载下超时（5.2s / 5s），单独重跑该测试项目（242 项）全部通过。

## [0.3.4] - 2026-12-22

**AwA.Arc 0.3.4 补丁版**，将全部 `AwAUI` 依赖升级至 **`0.3.8`**，同步引入 `AwAUI 0.3.6`–`0.3.8` 的全链路底层引擎性能与常驻内存优化及稳定性修复（含 `0.3.8` 对 `Reconciler.MatchHashed` 单子节点内联扩展 NRE 的修复），并同步更新 `agentdocs/` 至 `0.3.4`。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.5` 升级至 **`0.3.8`**（涵盖 CSS/布局/文本/OpenType/Unicode/UI 协调/命中测试/图形录制/光栅化与 Metal RHI 全链路性能与内存优化、Windows 鼠标移动动画掉帧与 macOS 调度器恢复修复、桌面发布渲染后端保留以及 `Reconciler.MatchHashed` 修复）。

### 测试与验证

- 全解决方案 `AwA.Arc.slnx`（77 个项目，`net10.0;net11.0`）Release 与 Debug 构建：**0 警告、0 错误**；`AwA.Arc.AgentDocs` 生成与校验 0 错误（546 个文件、9,777 条 API）。
- 全量 10 个测试项目 **2,960 / 2,960** 一次全部通过（总耗时 59s，较 `0.3.5` 提速超一倍）。

## [0.3.3] - 2026-12-22

**AwA.Arc 0.3.3 补丁版**，将 `AwAUI` 依赖升级至 **`0.3.5`**，完成 **12 个扩展与 AI 包的本地化目录与标签迁移**（新增 2,609 条中英对称 key），为 `AwA.Arc.StreamMark` 新增分级标题排版规则、引用块背景与段落首行缩进，并修复 `NotificationPreferences` 样式层叠、导航/切换控件与 Gallery Shell 圆角设计令牌以及 Gallery 非 `Blocks` Bundle 裁剪问题；同步更新 `agentdocs/` 至 `0.3.3`（546 个文件、9,777 条 API）。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.3` 升级至 **`0.3.5`**。

### 新特性

- **12 个包本地化目录与组件标签迁移（[#31](https://github.com/AwAUI/AwA.Arc/pull/31)、[#32](https://github.com/AwAUI/AwA.Arc/pull/32)、[#33](https://github.com/AwAUI/AwA.Arc/pull/33)）**：
  - 覆盖 `AwA.Arc.Chat`、`AwA.Arc.Extras`、`AwA.Arc.Pro`、`AwA.Arc.Special.Growth`、`AwA.Arc.Special.Motion`、`AwA.Arc.Special.Surfaces`、`AwA.Arc.Special.Visuals` 及 `AwA.Arc.Special.Ai.{Agents,Mascots,Multimodal,Ops,Writing}`，新增 **2,609 条** `en` / `zh-Hans` 对称本地化资源。
  - 各组件 `Labels` 属性接入 `ArcLocalization` 响应式解析与缓存，同时保留可空覆写契约与 NativeAOT 兼容；并修复 `SheetStack`、`VoiceControls`、`AgentLoop`、`DnsResolution`、`PromptCache`、`ReasoningTree`、`ResponseFeedback` 7 处 `ResolveCached` 缓存分支判断后备字段。
- **`AwA.Arc.StreamMark` 分级标题排版、引用背景与段落首行缩进（[#30](https://github.com/AwAUI/AwA.Arc/pull/30)）**：
  - `MarkdownStyle` 新增不可变 `HeadingRule` 记录（按标题级别控制 `FontSizeScale`、`FontWeight`、`Alignment`、`Foreground`、`BorderColor`、`BorderThickness`、`BorderBottomPadding`、`TopMargin`、`BackgroundColor`、`BackgroundPaddingX/Y`、`BackgroundCornerRadius`），以及 `QuoteBackgroundColor`、`QuoteCornerRadius` 与 `ParagraphTextIndent`。
  - `StreamMarkTheme.ToMarkdownStyle(...)` 支持可选排版覆写并保持无参共享缓存隔离；`TextSegmentView.SetTracked` 将 `textIndent` 纳入脏检查并在复用切换为标题/HTML 块时清零；`BlockView` 与 `QuoteBlockView` 统一使用 `FormattableString.Invariant` 格式化并保留无边框背景芯片底边距。

### 修复与改进

- **修复 `NotificationPreferences` 布局受样式注册顺序影响（[#29](https://github.com/AwAUI/AwA.Arc/pull/29)）**：为 4 个容器查询变体补充 Tailwind v4 `!` 修饰符（`@max-[560px]:p-3!`、`@[880px]:flex-row!`、`@max-[560px]:gap-y-0!`、`@[880px]:w-[320px]!`），确保在 `Reporting` / `Spreadsheet` 等包晚于 `Blocks.App` 注册时 560px / 880px 布局与预览区宽度保持稳定。
- **统一导航/切换控件与 Gallery Shell 圆角设计令牌**：`FluidTabControl`、`Pagination`、`Tabs`、`BillingToggle`、`SegmentedControl`、`ToggleGroup` 及 Gallery Shell（8 个视图）全面改用圆角设计令牌（`rounded-panel`、`rounded-control`、`calc(var(--arc-radius-control)-2px)`），随 `ArcCorners`（`Default` / `Half` / `Square`）一致缩放，并补充 `SegmentedControlReopenTests` 回归测试。
- **修复 Gallery 非 `Blocks` Bundle 编译**：`GalleryBundles.props` 在 `Core` / `Ai` / `Studio` bundle 中排除 `Demos/DemosHeadersFooters.cs`。

### 测试与验证

- 全解决方案 `AwA.Arc.slnx`（`net10.0;net11.0`）Release 构建：**0 警告、0 错误**；`AwA.Arc.AgentDocs` 生成与校验 0 错误（546 个文件、9,777 条 API）。
- 本地化迁移测试（26/26）、`StreamMark` 测试（28/28）、`NotificationPreferencesLayoutTests`（5/5）与 `SegmentedControlReopenTests` 均全部通过。

## [0.3.2] - 2026-12-22

**AwA.Arc 0.3.2 补丁版**，1:1 补齐上游 Arc UI（`uiarc.dev`，2026-12-15 至 2026-12-21）全部 **7 个最新组件、Block 与整页 Screen**，并对渲染热路径、离屏图层与检索分配进行深度性能优化；同步更新 `BlockCatalog` / `BlockRegistry`（159 项）、`AwA.Arc.Gallery` 示例与 `agentdocs/`（546 个文件、9,777 条 API）。

### 新特性

- **`AwA.Arc.Primitives` 新增 2 个独立组件**：
  - **`StatusDot`**（`status-dot`）：支持 `online` / `busy` / `away` / `degraded` / `offline` 及自定义状态；五种差异化几何形态（`Dot` / `Bar` / `Moon` / `Diamond` / `Ring`）在单 `DrawingSurface` 上弹簧连续形变，支持 2.8 s 全局同步呼吸光晕、`ArcSpringWidth` + `ArcBlurSwap` 无宽度跳变标签切换、完整 `sr-only` / `role="status"` 无障碍及 `Reduced`/`Off` 动效兼容。
  - **`CartFly` / `CartFlyCart` / `CartFlyButton`**（`cart-fly`）：点击加购后商品图副本沿抛物线飞入购物车，93% 落地触发速度可叠加的购物袋挤压/摇摆冲量与按位滚动计数徽章（9→10 弹簧扩宽），按钮原地等宽切换自绘勾选确认态，支持多副本并发飞行与自定义图片/程序化卡片渲染。
- **`AwA.Arc.Blocks.App` & `AwA.Arc.Blocks.Marketing` 新增 3 个页面块**：
  - **`OnboardingTour`**（`onboarding-tour`）：内置真实可交互工作区（`data-tour` 目标控件），单一壳体在角落清单卡、最小化胶囊与目标锚定引导 Tooltip 间以统一弹簧飞行变形，配合可穿透点击的虹膜聚光灯遮罩，操作目标即完成步骤并支持 `Skip`/`Escape`/`Resume`。
  - **`GlassSplitSignIn`**（`glass-split-signin`）：右上角扇形折射透明玻璃与蓝紫/珊瑚/琥珀柔光色域的程序化 `DrawingSurface` 视觉（支持自定义亮/暗图覆写与左下角推荐语），完整 Halden 表单（Google/GitHub 登录、密码显隐动画切换、弹簧行内校验、0.9 s 模拟登录、登录成功自绘勾选环）及 `<760px` 顶部 112px 玻璃条响应式折叠。
  - **`TurntableViewer`**（`turntable-viewer`）：Halden One 玻璃音箱 48 帧（7.5°/帧）360° 交互转台（支持外部帧序列与默认高精细 3D 投影渲染），支持拖拽惯性滑行（~340 ms）、键盘滑块控制、首次交互原地切换方位/角度读数、Frosted/Clear/Smoked 同角度残影交叉淡入与玻璃质感色块、2.4 s 入场旋转。
- **`AwA.Arc.Blocks.Screens.Support` & `AwA.Arc.Blocks.Screens.Commerce` 新增 2 个整页 Screen**：
  - **`DocsSite`**（`docs-site`）：完整 Ferry Payments API 开发者文档站整页（嵌套折叠导航树、HTTP Method 标签、多版本切换与 `AddedIn` 隐藏、`{{version}}` 模板替换、`⌘K`/`/` 全站页面与标题搜索、cURL/TypeScript/Python 同步代码标签与行高亮、参数表、Callout、页面反馈及右侧滚动联动大纲）。
  - **`CrmContacts`**（`crm-contacts`）：完整 Vela CRM 整页（保存视图与滑动下划线、状态/负责人筛选、可排序可调宽联系人表、原地交叉淡入批量操作栏与可撤销删除、右侧可调宽联系人详情面板含按天分组时间线/商机阶段条/笔记录入，以及同源联动的 People / Companies / Deals / Tasks 四页切换与完整键盘快捷键）。
- **Gallery、目录与文档**：
  - `BlockCatalog` 与 `BlockRegistry` 扩展至 **159 项**；`AwA.Arc.Gallery` 新增 `StatusDotDemo`、`CartFlyDemo` 与全部 5 个新 Block/Screen 页面；`AwA.Arc.Gallery.NetWasm` 升级 `NetWasm.Sdk` 至 `0.17.1`；`agentdocs/` 同步至 `0.3.2`（546 个文件、9,777 条 API）。

### 性能优化

- **`TurntableViewerRenderer` 60fps 旋转渲染优化**：程序化 3D 渲染直接按连续精确角度绘制，消除旋转期间双倍全音箱重绘与全屏离屏 `PushLayer`；透明玻璃（`Clear`）跳过内部声学结构离屏层；9 条视角无关几何路径按 `bounds` 做 `[ThreadStatic]` 缓存，4 条随视角变化路径复用 `[ThreadStatic] PathBuilder` + `.ToPathShared()`，并静态化金属与玻璃 `GradientStop[]` 数组。
- **GPU 解析 SDF 快路径与零分配热路径**：`CartFlyFlightRenderer`、`OnboardingTourVisuals` 与 `GlassSplitArtworkPainter` 的圆形轨道/回退图元改为 GPU SDF `FillRoundRect`/`StrokeRoundRect` 与静态 `Stroke`；`StatusDot.Build()` 消除每次重建的 `ToLowerInvariant` 与 `string.Format` 分配；`DocsSiteHelpers.Search` 改为 `StringComparison.OrdinalIgnoreCase` 零小写副本检索；`GlassSplitSignIn` 回退模拟延时接入组件卸载 `CancellationTokenSource`。

### 测试与验证

- `AwA.Arc.Primitives`、`AwA.Arc.Blocks`（全子包）与 `AwA.Arc.Gallery` 的 Release AOT/Trim 分析器构建（`net10.0;net11.0`）：**0 警告、0 错误**。
- `AwA.Arc.BlocksAndMobile.Tests` **322 / 322 通过**，`AwA.Arc.Tests`（`StatusDotTests`、`CartFlyTests`、`GallerySmokeTests`）**29 / 29 通过**，`AwA.Arc.AgentDocs` 生成与校验 0 错误。

## [0.3.1] - 2026-12-21

**AwA.Arc 0.3.1 补丁版**，升级依赖至 **`AwAUI 0.3.3`**，并修复 `AwA.Arc.Mobile` 移动端拖拽容器吞掉子控件点击及 `PullToRefresh` 折叠页面滚动区的问题。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.0` 升级至 **`0.3.3`**（包含 Android 帧时钟与 `UIRoot` 跨线程调度防锁死修复）。

### 修复与改进

- **修复 `AwA.Arc.Mobile` 拖拽容器在 `OnPointerDown` 立即 `SetPointerCapture` 吞掉子控件点击**：`PullToRefresh`、`SwipeableRow`、`CarouselPager`、`SideDrawer`、`BannerNotification` 与 `Toast` 统一改为超过 `8px` 主轴位移 slop 后再捕获指针，确保列表项、按钮与操作项可正常点击响应。
- **修复 `PullToRefresh` 在 `Page` 滚动容器内压扁并裁切内容**：为 `PullToRefresh` 根容器补齐 `shrink-0` 并移除外层 `overflow-hidden`，同时仅在祖先滚动容器位于顶部（`OffsetY <= 0.5`）时触发下拉刷新，恢复移动端页面正常上下滚动。

## [0.3.0] - 2026-12-21

**AwA.Arc 0.3.0 正式版**，全面升级依赖至 **`AwAUI 0.3.0` 正式版**，并汇总 `0.3.0-preview.1`–`0.3.0-preview.6` 全部重要特性与修复：原生适配 AwAUI 0.3 `UseArcTheme()` / `Platform` 服务、落地按包自持的 `ArcLocalization` 与 19 个包的双语目录、完成 [Issue #24](https://github.com/AwAUI/AwA.Arc/issues/24) 企业级控件体系补齐（含 `Spreadsheet` / `Reporting` / `Planning` 三个全新 NativeAOT 安全独立包）、升级 `AwA.Arc.Terminal` 现代终端与图形协议及内置跨平台 PTY，并完成多轮高并发渲染性能优化与 `AW1005` 清零。

### 依赖

- 全部 20 个 `AwAUI.*` 依赖由 `0.3.0-preview.1` 升级至 **`0.3.0` 正式版**（`AwAUI.Controls`、`AwAUI.Desktop.*`、`AwAUI.DevTools`、`AwAUI.Foundation`、`AwAUI.Generators`、`AwAUI.Graphics`、`AwAUI.Hosting`、`AwAUI.Imaging`、`AwAUI.Localization`、`AwAUI.Localization.Json`、`AwAUI.Markup`、`AwAUI.Platform`、`AwAUI.Render`、`AwAUI.Svg`、`AwAUI.Tailwind`、`AwAUI.Text`、`AwAUI.UI`）。

### 0.3.0 核心变更汇总

- **AwAUI 0.3 适配与本地化（`preview.1`–`preview.2`）**：新增 `ArcAppBuilderExtensions.UseArcTheme()` 与 `AppTheme.Use("arc")`，全面迁移至 `Platform.Launcher` / `Platform.Files`；新增 `ArcLocalization`（含 `InvariantGlobalization=true` 回退链）并在 19 个包中内置 `en` / `zh-Hans` 资源目录。
- **质量与性能优化（`preview.3`–`preview.5`）**：消除 21 个组件及示例的 `Build()` 状态写入（`AW1005`）与首帧闪烁；新增 `ArcCoalescedClock` 合并帧时钟、零 `StrokePath` 的 `ProgressRing` 背景环、`StreamRevealPainter` 直绘淡入快路径、`CodeBlockState.CleanPrefixLines` 增量跳过、`TerminalRowRenderCache` 行级 `GlyphRun` 缓存，以及 C# 15 `closed record` / `[with(capacity: ...)]` 优化。
- **Issue #24 全系列控件与 3 个新独立包（`preview.6`）**：
  - 新增 **`AwA.Arc.Spreadsheet`**（可计算电子表格、公式与依赖重算、循环检测、冻结/合并、`.xlsx` 导入导出）、**`AwA.Arc.Reporting`**（带区报表设计器/运行时、套打偏移校准、PDF/HTML/CSV/XLSX 导出）、**`AwA.Arc.Planning`**（`GanttChart`、`Scheduler`、`KanbanView`、`PivotGrid`、`DashboardHost`、`OrgChart`、`MindMap`、`GeoMap`）。
  - 全面增强 `DataGrid`、`TreeTable`/`TreeView`、`Primitives`（`Lookup`、`RecordEditor`、`DatePeriodPicker`、`Wizard`、`MoneyInput`、`ChineseCurrencyFormatter`、`CalculatedFields`）、`Extras`（`AttachmentPanel`、`NotificationCenter`、`SignaturePad`、`PropertyGrid`、`PageViewer`、`StampWatermarkLayer`、`ImageAnnotator`）、`QrCode`（一维码/DataMatrix/PNG 导出/`BarcodeScannerInput`）、`Charts`/`AdvancedCharts`（`Heatmap`/导出/提示图例对齐）、`Ribbon`、`Dock`（MDI/原生浮动宿主）、`RichTextEditor`（`RichTextViewer`/AOT JSON）、`Workflow`、`Editor.Controls`（非 LSP 诊断/`FormulaEditor`）。
  - 全局高对比/`prefers-color-scheme`/RTL、修复 8 个缺失 `FocusScope` 的 `aria-modal` 弹层、统一 `ArcPlatformShortcuts.HasPrimaryModifier`、`GenerateDocumentationFile`、`GoldenImageAssert`、24 个 Gallery 新示例页、`agentdocs/`（539 个文件、9,643 条 API）、CI 20 包 AOT/Trim 校验与 `netwasm-build` 任务。
- **`AwA.Arc.Terminal` 协议与 PTY（`preview.6`）**：Kitty Keyboard、`modifyOtherKeys`、`win32-input-mode`、DA/`DECRQM`/OSC 10/11、`DECSET 2026`、鼠标/焦点/备屏滚动、OSC 133/52、Bracketed Paste、Sixel/Kitty 图形协议、跨平台内置 `UnixTerminalPty`/`WindowsConPty`、IME 同步与防双输入修复，以及零分配 VT CSI/SGR 热路径。

### 测试与验证

- 全解决方案 `AwA.Arc.slnx`（77 个项目，`net10.0;net11.0`）基于 `AwAUI 0.3.0` 正式版还原（`--no-http-cache --force-evaluate`）与 Release 构建：**0 警告、0 错误**。
- 全量 10 个测试项目 **2,860 / 2,860 项**通过；`tools/AwA.Arc.AgentDocs` 生成与校验 0 错误。

## [0.3.0-preview.6] - 2026-12-21

`0.3.0-preview` 系列的第 6 个预览版，集中交付 [Issue #24](https://github.com/AwAUI/AwA.Arc/issues/24) 全部 3 波企业级控件能力补齐（新增 `AwA.Arc.Spreadsheet`、`AwA.Arc.Reporting`、`AwA.Arc.Planning` 三个独立 NativeAOT 安全包，全面深化 `DataGrid`、`Primitives`、`Extras`、`Tables`、`QrCode`、`Charts`、`Ribbon`、`Dock`、`RichTextEditor`、`Workflow`、`Editor.Controls` 与通用质量体系），并完成 `AwA.Arc.Terminal` 现代终端协议、图像协议、IME 联动修复与内置跨平台 PTY 能力升级。

### 新特性

- **新增 3 个独立 NativeAOT 安全包（已接入 `AwA.Arc.slnx` 与 `AwA.Arc.Gallery`）**：
  - **`AwA.Arc.Spreadsheet`**：多工作表可计算电子表格，支持冻结窗格、合并单元格、Excel 兼容公式引擎与跨表区域引用、依赖图增量重算、循环引用检测、公式栏、带相对引用偏移的复制粘贴与填充、撤销/重做、零依赖 OOXML `.xlsx` 导入与导出、CSV/TSV 编解码及 AOT 安全 JSON 快照。
  - **`AwA.Arc.Reporting`**：带区报表引擎与设计器，支持 `ReportHeader`/`PageHeader`/`GroupHeader`（多级嵌套）/`Detail`/`GroupFooter`/`PageFooter`/`ReportFooter`/`Subreport`/`CrossTab`、无反射表达式引擎、两遍分页与 `TotalPages` 替换、打印模板/**套打**（底图覆盖与 X/Y 偏移缩放校准）、纯 C# 多格式导出（PDF/HTML/CSV/XLSX）、`ReportViewer` 与 `ReportDesigner`。
  - **`AwA.Arc.Planning`**：8 个受控可复用排程与数据可视化通用控件——`GanttChart`（多级 WBS、关键路径、基线、自定义工作日历/节假日、视口虚拟化）、`Scheduler`（统一日/周/工作日/月/议程/资源时间轴视图、RRULE 重复展开、重叠布局与实时冲突检测）、`KanbanView`（自定义卡片模板、泳道、软/硬 WIP 限制、直接键盘移动排序、JSON 持久化）、`PivotGrid`（多维嵌套、Top N、钻取明细、异步远程模式）、`DashboardHost`（拖拽/缩放栅格、全局筛选联动、单组件错误隔离、JSON 布局保存）、`OrgChart`（模板、缩放平移、防环拖改父级、SVG 导出）、`MindMap`（编辑、撤销重做、JSON 与 SVG 导出）与 `GeoMap`（Web Mercator、瓦片提供器、距离聚类、AOT 安全 GeoJSON 解析）。
- **`AwA.Arc.DataGrid` & `AwA.Arc.Tables` 表格与树形能力补齐**：
  - `DataGrid`：表头多选值筛选弹窗（`StartsWith`/`EndsWith`、类型化操作符、AND/OR 组合）、底部自动隐藏筛选面板、类型化首行筛选编辑器、条件编辑器与筛选历史、单元格内子串高亮与正则查找、拖拽分组面板与全部展开/折叠、自定义聚合委托/多汇总/组尾汇总、主从行详情（子表/多标签/懒加载）、多层带状列头与拖拽列序、自动行高/换行/单元格合并、条件格式（规则/数据条/色阶/图标集/Sparkline）、更多内联编辑器（`DateTime`/步进/Lookup/多行文本/掩码/图片）与新建行/批量编辑、声明式与跨字段校验/错误摘要、表头半选态并解除 500 行上限、CSV/HTML 剪贴板接线与单格平铺粘贴、HTML/纯 C# PDF 导出与范围选择/打印预览、服务端远程模式（`IDataGridRemoteSource`）、`Card`/`Tile`/`Layout` 可插拔视图、开启横向列虚拟化与 Loading/Empty/Error 三态。
  - `TreeTable` / `TreeView`：异步子节点懒加载（Loading/Error/Retry + 展开状态保持）、子树汇总、控件级 `ReadOnly`、`TreeView` 内置搜索/文件状态（同步/冲突/只读等）/拖拽移动/右键菜单。
- **`AwA.Arc.Primitives` 输入、记录编辑与向导**：
  - 新增多列 `Lookup`（下拉/弹窗表格、编码/名称/简码搜索、防抖取消、本地/远程分页、单多选、最近/收藏、快速新建）、增强 `TreeSelect`（懒加载、匹配高亮定位、树形键盘导航、`aria-checked`）。
  - 新增主从记录编辑表单 `RecordEditor`（增/改/查模式、脏跟踪与离开确认、明细 CRUD/汇总、校验汇总、异步保存、无反射对象/字典绑定）、`CalculatedFields` 联动重算引擎与 `ChineseCurrencyFormatter` 中文大写金额。
  - 增强 `MoneyInput`（负值与负值样式、可配舍入规则、显示/保存精度分离）、`NumberField`/`ScrubInput`（单位后缀、百分比/比率模式与快捷值、零/负策略）、`DateRangePicker`（最大跨度、禁用日期、已关闭期间），新增 `DatePeriodPicker`（月/季/财年）；增强 `Stepper`（`Warning`/`Skipped`/自定义图标）并新增通用 `Wizard`（同步/异步校验与最终提交）。
- **`AwA.Arc.Extras` 内容协作、印章水印与影像标注**：
  - 新增通用 `AttachmentPanel` 与通用 `NotificationCenter`（与瞬时 `Toast` 分离，支持分类/未读徽标/铃铛浮层/分页/批量与清空已读/点击跳转/受控 `ReadIds`）。
  - 增强 `SignaturePad`（重做、禁用、压感线宽、只读回显、纯 C# SVG/PNG 导出）、`PropertyGrid`（无反射适配器/`INotifyPropertyChanged`/嵌套子属性/校验汇总/工具栏全部重置/枚举下拉/日期时间/Flags/文件路径/列表编辑器）与 `PageViewer`（错误重试、渐进缩略图缓存）。
  - 新增 `StampWatermarkLayer`（印章/水印拖动/缩放/旋转/透明度/多页规则/锁定）与 `ImageAnnotator` / `ImageAnnotationLayer`（矩形/多边形/点标注、编号、双向联动、撤销重做、AOT JSON、OCR 对照槽位）。
- **工作台编辑器、条码扫码与图表补齐**：
  - `Ribbon`：可交互 `Alt` KeyTips 激活与序列分发、列内上下方向键漫游、标签页溢出下拉菜单。
  - `Dock`：`DockDocumentArea` 经典 MDI 模式（重叠/拖拽缩放/层叠/平铺）与 `IDockFloatingWindowHost` 原生浮动窗口宿主扩展接口。
  - `RichTextEditor`：新增独立只读 `RichTextViewer` 与 AOT 安全 JSON 序列化，修复内部剪贴板遮蔽外部系统剪贴板问题。
  - `Workflow`：历史快照补齐标题/副标题/元数据/端口变更，新增图标注册表恢复钩子。
  - `Editor.Controls`：公开非 LSP 诊断 API（`SetDiagnostics`/`ClearDiagnostics`/`GetDiagnostics`），新增 `FormulaEditor` 公式/表达式编辑器与实时求值预览。
  - `AwA.Arc.QrCode`：新增零依赖一维码 `Barcode`（Code128/Code39/EAN-13/EAN-8/UPC-A/ITF/Codabar）、`DataMatrix`（ECC 200）、下方可视文本、零依赖 PNG 导出，以及 `BarcodeScannerInput`（连输入识别、前后缀、校验、去重、摄像头扩展接口与权限超时、扫描历史）。
  - `AwA.Arc.Charts` / `AwA.Arc.AdvancedCharts`：新增通用 2D 矩阵 `Heatmap`、统一 `ExportSvg`/`ExportPng`（零依赖 PNG）、对齐 `ShowTooltip`/`ShowLegend` API，修复 `AdvancedCharts.DataGrid` TSV 导出文案并补充主线 `AwA.Arc.DataGrid` 引导说明。
- **`AwA.Arc.Terminal` 现代终端协议、图形协议与内置 PTY**：
  - 新增 `TerminalProtocols`、`TerminalProtocolEncoder`、`TerminalGraphicsDecoder`，完整支持 Kitty Keyboard Protocol（含主/备屏独立栈与查询）、`modifyOtherKeys` 与 `win32-input-mode`、Device Attributes/`DECRQM`/OSC 10/11 颜色查询、`DECSET 2026` 同步输出合并、鼠标上报/焦点上报/备屏滚动、OSC 133 退出码、OSC 52 剪贴板、Bracketed Paste，以及 Sixel 与 Kitty Graphics（含分块 zlib PNG 解码、放置、渲染与删除）。
  - 新增内置跨平台 PTY 抽象与实现（`TerminalPty`、`TerminalPtySession`、`UnixTerminalPty`、`WindowsConPty`）。
  - 完善 `TerminalView` 原生 IME `ITextInputClient` 状态/光标位置同步、失焦清理，并避免绑定平台 `TextInputMethod` 时的普通按键双重输入。
  - 优化 `ManagedVtBackend` 等热路径零分配（`char[256]` 缓冲与 `ReadOnlySpan<char>` 解析参数与 SGR）。
- **质量、无障碍、媒体查看器、本地化、Gallery 与 CI**：
  - 全局高对比模式（`ArcContrastMode`、`prefers-contrast`、`forced-colors`）、`prefers-color-scheme` 与 RTL 方向支持；修复 8 个缺失 `FocusScope` 焦点锁定的 `aria-modal="true"` 弹层；`PdfViewer` 新增连续滚动与适应宽/整页，`StreamMark.ImageViewer` 与 `LightboxGallery` 新增 90° 顺/逆时针旋转。
  - 新增 `ArcPlatformShortcuts` 并统一收敛 21 处跨平台主修饰键判断与 19 处快捷键提示文案；为 16 个核心与新包补齐 `Localization/{en,zh-Hans}.json`（每语种 1,335 条 key）及一致性/回退校验测试。
  - `Directory.Build.props` 为所有 `src/` 库启用 `GenerateDocumentationFile`（静默 `CS1591` 等存量文档警告）；新增 `GoldenImageAssert` 像素基线测试框架与初始基线图；`AwA.Arc.Gallery` 接入 3 个新包并新增 24 个示例页与 `ArcLocalization` 指南；`agentdocs/` 同步至 `0.3.0-preview.6`（539 个文件、9,643 条 API）。
  - `.github/workflows/ci.yml` 的 Release AOT/Trim 分析器校验扩展至 20 个包，修复 `Gallery.NetWasm` 默认 `ArcGalleryBundle` 与 `AwAUIRoot` JS 拷贝并新增 `netwasm-build` 任务。

### 测试与验证

- 全解决方案 `AwA.Arc.slnx`（77 个项目，`net10.0;net11.0`）Release 构建与 20 个核心/新增包 AOT + Trim 分析器校验：**0 警告、0 错误**。
- `AwA.Arc.Terminal`（`net10.0;net11.0`）AOT/Trim Release 构建 0 警告 0 错误，`Terminal` 单测 18/18 通过；`Gallery.NetWasm`（`Blocks/O0`）0 错误。
- 全量 10 个测试项目共 **2,860 / 2,860 项**无头回归与新增测试全部通过（含 `MediaAndProtocol.Tests` 45/45、`Core.Tests` 33/33、`Reporting.Tests` 25/25、`Spreadsheet.Tests` 20/20、`Planning.Tests` 20/20、`Track3.Tests` 51/51、`Productivity.Tests` 72/72、`BlocksAndMobile.Tests` 260/260、`Tests` 797/797、`Special.Tests` 1,537/1,537），`tools/AwA.Arc.AgentDocs` 生成与校验 0 错误。

## [0.3.0-preview.5] - 2026-12-21

`0.3.0-preview` 系列的第 5 个预览补丁版，基于 Apple M4 实机符号化火焰图对多 Agent 并发渲染管线做深度压榨：引入按 `UIRoot` 合并调度的 `ArcCoalescedClock`、消除 `ProgressRing` 背景环 CPU 路径细分与多路定时器抖动、隐藏未悬停表格操作栏、增量跳过已稳定代码行重哈希，并运用 C# 15 `closed record` 与集合表达式容量参数 `[with(capacity: ...)]` 提升 AOT 去虚化与内存局部性。

### 性能优化

- **`AwA.Arc.Core` 合并帧时钟 `ArcCoalescedClock`**：
  - 按 `UIRoot` 维护单一共享 `UIClock` 帧调度器，将多路并发的 `ProgressRing`、`MarkdownStream`、`TextSegmentView` 与外部指示器合并到同一帧边界同步触发，消除 N 路交错定时器唤醒导致的 60fps 全窗重绘风暴。
  - 根据同窗口并发流数量自适应调整步进频率（1–2 路 33 ms / ~30 Hz，3–5 路 40 ms / ~25 Hz，6+ 路 50 ms / ~20 Hz），高并发（≥4 路）下自动跳过逐帧淡入中间帧直绘最终透明度。
- **`AwA.Arc.Primitives` `ProgressRing` 零 `StrokePath` 背景环与合并驱动**：
  - 背景轨道圆环及 100% 满环改用 `DrawingContext.StrokeRoundRect`（GPU 解析 SDF 路径），彻底消除每帧 `FrameRecorder.StrokePath` / `TryEmitCapsuleStroke` 的 CPU 胶囊细分开销。
  - 不确定态（`Indeterminate`）旋转动画改由 `ArcCoalescedClock.Subscribe` 统一驱动，多路并发微调指示器共享单一定时器。
- **`AwA.Arc.StreamMark` 增量渲染与 C# 15 特性落地**：
  - `TableBlockView.TableActionBar` 在未悬停/未复制态直接返回空占位 `Div`，不再绘制隐藏的 SVG 按钮与 `opacity: 0` 图层。
  - `CodeBlockState` 追踪 `CleanPrefixLines`，`CodeBlockView.EnsureLines` 直接复用未变更的冻结前缀行布局，跳过每帧全量 `ComputeTokenSignature` 与字符串比对。
  - `MarkdownBlock` 升级为 C# 15 `public closed record MarkdownBlock`，配合全部 `sealed record` 叶子块增强编译期穷尽检查与 NativeAOT 静态去虚化；`SnapshotDiff.Compute` 采用 C# 15 `[with(capacity: ...)]` 集合表达式预分配容量。

### 测试与验证

- 新增 `ArcCoalescedClock_CoalescesMultipleStreamsAndAdaptsCadence` 回归测试。
- `AwA.Arc.Core`、`AwA.Arc.Primitives`、`AwA.Arc.StreamMark`、`AwA.Arc.Markdown` Release（`net10.0`/`net11.0`）零警告通过，`ProgressRing`/`StreamMark`/`Markdown`（46/46）与 `AwA.Arc.MediaAndProtocol.Tests`（36/36）全部通过。

## [0.3.0-preview.4] - 2026-12-21

`0.3.0-preview` 系列的第 4 个预览补丁版，针对高并发多 Agent 终端与流式 Markdown 渲染场景的 CPU 热点进行深度优化：新增按行哈希缓存预构建 `GlyphRun` 的公开终端渲染管线，消除流式淡入动效的离屏图层（`PushLayer`）风暴，并优化流式步进与重复派发开销。

### 性能优化

- **`AwA.Arc.Terminal` 行级 `GlyphRun` 缓存与公开高性能渲染 API**：
  - 公开 `TerminalTextMetrics`（含 `ParseFontFamilies`）与 `TerminalGlyphLayoutCache`（容量上限提升至 1024），供自定义终端宿主直接复用等宽字体度量与 ASCII `GlyphRun` 快路径，避免每帧重复调用 `TextEngine.CreateLayout`。
  - 新增 `TerminalRowRenderCache`（按 `RowId` 与 `ContentHash` 缓存预编译的 `GlyphRun` 批次、背景色块、修饰线与非 ASCII 整形单元格）与 `TerminalRowRenderer.DrawRows`（支持外部自定义字形拦截回调），滚动和未变更行实现零扫描、零数组分配绘制，并接入 `TerminalView`。
- **`AwA.Arc.StreamMark` & `AwA.Arc.Markdown` 高并发流式渲染降耗**：
  - `StreamRevealPainter.PaintFade` 为无多色跨度的流式尾部启用直接颜色透明通道快路径（`canUseDirectColorAlpha`），省去每次 `dc.PushLayer` 引发的离屏位图清零（`RentLayerBitmap`/`memset`）与 GPU 额外 RenderPass 切换，并将淡入分桶从 8 桶收敛至 4 桶；多色 span/内嵌对象场景仍保留 `PushLayer` 回退。
  - `MarkdownStream` 与 `TextSegmentView` 流式帧步进周期由 16 ms 调整为 33 ms（~30 Hz），在保持平滑视觉节奏的同时显著降低多路并发流式输出时的全树布局与光栅化频率。
  - 消除 `Markdown` 组件在已挂载 `MarkdownView` 期间对同一 `StreamingDocument.SnapshotReady` 的重复 UI 派发及每快照闭包分配。

### 测试与验证

- 新增 `TerminalRowRenderer_CachesCompiledGlyphRuns_AndSupportsExternalCustomGlyphs` 与 `StreamRevealPainter_FadeDirectColorAlpha_AvoidsPushLayerOverhead` 回归测试。
- `AwA.Arc.Terminal`、`AwA.Arc.StreamMark`、`AwA.Arc.Markdown` 的 Release（`net10.0`/`net11.0`）零警告通过，`AwA.Arc.MediaAndProtocol.Tests`（36/36）与 `AwA.Arc.Tests` StreamMark/Markdown（36/36）全部通过。

## [0.3.0-preview.3] - 2026-12-21

`0.3.0-preview` 系列的第 3 个预览补丁版，彻底修复 21 个组件及 Gallery 示例在 `Build()` 期间写入响应式状态触发的 `AW1005` 诊断，并消除业务页面与受控图表组件的首帧默认值闪烁与 Canvas/DOM 失步问题。

### 问题修复

- **消除 21 个组件及 Gallery 示例的 `Build()` 期间状态写入（`AW1005`）与首帧闪烁（#18）**：
  - **首次渲染前安全初始化（11 个组件/示例）**：`DataGrid`、`NumberFilterBox`、`DeliveryTracker`、`ChordDiagram`、`SankeyFlow`、`SunburstChart`、`LayoutMorph`、`GradientMesh`、`RichTextEditor` 以及 Gallery 示例（`GradientMeshDemo`、`DemosApplications`，含 `VideoPlayer` 订阅移至 `OnMount`）改为在首次绑定前安全初始化 `State<T>` 或跳过外部同步期的冗余版本递增。
  - **8 个 Screen 组件与 `GhostMascot` 首帧种子化**：`WeekCalendar`、`MonthCalendar`、`InboxTriage`、`SupportConversation`、`InvoiceStudio`、`ProductListing`、`KanbanBoard`、`ProjectBoard` 与 `GhostMascot` 不再将初始状态写入推迟到 `OnMount()`，改为在首次 `Build()` 绑定前直接按真实 props 种子化初始 `State<T>`，确保第 1 帧即输出真实内容、零旧默认值闪烁且零 `AW1005`。
  - **受控图表与插画组件渲染期同步**：`RaceBarChart`、`RealtimeStream` 与 `BranchGraph` 改为在渲染期直接同步受控属性并种子化初始状态（仅将外部事件回调延迟到 `UseEffect`），消除首帧 Canvas/DOM 失步、冗余第 2 帧重建以及不必要的重复循环启动。

### 测试与验证

- 补充覆盖 21 个组件及 Gallery 示例的零 `AW1005` 诊断与单帧首绘断言回归测试。
- `AwA.Arc.Productivity.Tests`（16/16）、`AwA.Arc.Special.Tests`（25/25）、`AwA.Arc.BlocksAndMobile.Tests`（177/177）、`AwA.Arc.Tests`（25/25）及桌面 Gallery Release 构建（`TreatWarningsAsErrors=true`）全部通过，0 警告 0 错误。

## [0.3.0-preview.2] - 2026-12-20

`0.3.0-preview` 系列的第 2 个预览补丁版，引入按包自持的 `ArcLocalization` 运行时本地化基础设施，并修复 `WorkflowCanvas` 节点拖动松手视觉回弹与 `CodeEditor` / `LSP` Windows 路径导航问题。

### 新特性

- **`ArcLocalization` 运行时本地化核心与范本组件接入（#26）**：
  - `AwA.Arc.Core` 新增 `ArcLocalization`（`AddArcLocalization`、`CreateManager`、`GetCulture`、`SetArcCulture`、`ResolveManager`、`GetLabels<T>`、`Text`、`Plural`），通过 `Directory.Build.targets` 支持各包自持 `Localization/{culture}.json` 嵌入资源，按需注册、避免核心包膨胀。
  - 新增 `InvariantGlobalization=true`（如 NetWasm）兼容层：保留规范化文化名并构建父文化回退链（`zh-CN -> zh-Hans -> zh`、`zh-TW/HK/MO -> zh-Hant -> zh`、`ja-JP -> ja` 等），通过 `InvariantFallbackSource` 桥接来源热更新失效与 `manager.FallbackCulture` 回退。
  - 确立组件本地化契约：`Labels` 保持可空覆盖（不暴露共享缓存实例），组件内部通过缓存的 `EffectiveLabels` 零分配解析，可变 `*Labels.FromLocalization(manager)` 返回独立副本，不可变 `{ get; init; }` 标签表复用缓存。
  - 首批示范组件 `WalletStack`、`AvatarUpload` 与 `MorphLoader` 完成接入并内置 `en` / `zh-Hans` 目录，支持运行期切换语言及命令式属性同步刷新；同步补充中英文 `README` 文档。

### 问题修复

- **`AwA.Arc.Workflow` 拖动节点松手后卡片视觉回弹修复（#28）**：
  - `WorkflowNodeCard` 新增 `GraphVersion` 属性并由 `WorkflowCanvas.Build()` 传入 `graph.Version`，在保持拖动期间 **0 重建** 的同时，确保 `PointerUp` 清除临时样式覆盖、`Undo`/`Redo`、`AutoLayout` 以及程序化就地修改节点属性后调用 `Graph.NotifyChanged()` 时卡片均能准确重建更新。
- **`CodeEditor` / `LSP` Windows 盘符 URI 归一化与导航目标去重**：
  - `LspMetadataUriHelper` 规范化 `file:///C%3A/...` 与 `file://localhost/C%3A/...` 等百分号编码盘符冒号，修复 Windows 下 LSP 定义/引用跳转路径解析失败问题。
  - `NavigationAndPeekController` 对多导航目标按 `(Uri, StartLine, StartCol)` 去重，避免单一目标被重复结果误弹出 Peek 视图。

### 依赖

- `AwA.Arc.Core` 新增 `AwAUI.Localization` 与 `AwAUI.Localization.Json`（`0.3.0-preview.1`）。

### 测试与验证

- 新增 `ArcLocalizationTests`（14 项）：覆盖目录键与占位符双语一致性守卫、按包注册与缓存隔离、运行期语言切换、RTL 方向联动及 `InvariantGlobalization=true` 动态来源热更新与回退链，普通模式与 `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` 均 14/14 通过。
- `WorkflowTests` 补充拖动松手、`Undo()` 及程序化修改节点坐标/标题/状态后的 `GetBoundingClientRect()` 与内容断言（6/6 通过）。
- `AwA.Arc.slnx` Release 全量构建 0 警告 0 错误（`TreatWarningsAsErrors=true`）。

## [0.3.0-preview.1] - 2026-12-19

适配 **AwAUI `0.3.0-preview.1`** 的首个 0.3 预览版。主线围绕 AwAUI 0.3 的零配置应用构建器、统一平台服务入口 `Platform` 与自动主题接管机制完成全面适配。预览期间 API 仍可能调整。

### 新特性

- **主题接管声明与 `UseArcTheme()` 构建器扩展**：
  - `ArcTheme` 新增 `ThemeName`（`"arc"`），`ArcThemeManager.RegisterStyles()` / `ArcTheme.Register()` 自动调用 `AppTheme.Use(ArcTheme.ThemeName)`，防止 AwAUI 0.3 默认在无主题声明时自动注入 Fluent 主题样式。
  - `AwA.Arc.Core` 新增 `ArcAppBuilderExtensions.UseArcTheme()` 及 `UseArcTheme(Action<ArcThemeBuilder>)`（扩展自 `AwAUI.Hosting` 的 `AppBuilder<TSelf>`，桌面、浏览器与移动端通用），支持一行 `AwAppBuilder.Create().UseArcTheme().Run<MainPage>(args)` 并自动将 `ArcTheme` 挂载至每个 `UIHost.Root`。

### 兼容性与 API 迁移

- **统一迁移至 AwAUI 0.3 `Platform` 平台服务入口**：
  - `Markdown`、`ChatThread`、`EditingContributions` 与 `GalleryToc` 由已过时的 `UIRoot.Launcher` / `Window.Launcher` 迁移至 `Platform.Launcher`（带 `IsSupported` 检查）。
  - `ChatComposer` 与 `StreamMark` `CodeBlockView` 由已过时的 `UIRoot.StorageProvider` 迁移至 `Platform.Files`（带 `IsSupported` 检查），并同步更新 `CodeBlockOptions` 文档注释。
- **`Component.Platform` 属性命名隐藏处理（`CS0108`）**：为保留现有公开 API 兼容性，`Kbd.Platform`、`ShortcutRecorder.Platform`、`KeycapKeyboard.Platform` 及 Gallery `ShortcutRecorderDemo.PlaygroundHost.Platform` 显式添加 `new` 修饰符。
- **Gallery 示例现代化与 NetWasm 桥接同步**：
  - `AwA.Arc.Gallery.Desktop` 切换至单包入口 `AwAUI.Desktop.App`，移除过时的 `UsePlatformDetect()` / `UseDefaultTextEngine()` 与手写 `--software` / `--devtools` 解析，改用 `.UseDevToolsPanel()`。
  - `ArcGalleryApp` 迁移至 `CreateMainView()` / `ConfigureMainWindow(WindowOptions)`，移除手动 `switch (Lifetime)` 分支。
  - `AwA.Arc.Gallery.NetWasm` 补齐 `AwAUI.Browser` 0.3 新增的 7 个 `BrowserInterop` 方法（`SetColorScheme`、`SetThemeColor`、`WindowControlsOverlay`、`ShowAlert`、`ShowConfirm`、`CanShare`、`Share`）。

### 依赖

- 全部 `AwAUI.*` 框架包由 `0.2.26` 升级至 `0.3.0-preview.1`，并新增 `AwAUI.Hosting`（`AwA.Arc.Core` 引用）与 `AwAUI.Desktop.App`（`AwA.Arc.Gallery.Desktop` 引用）。

### 测试与验证

- 新增 `CoreTests.ArcTheme_Register_DeclaresAppTheme` 回归测试。
- `AwA.Arc.slnx` Release 全量构建 0 警告 0 错误（`TreatWarningsAsErrors=true`）；`AwA.Arc.AgentDocs` 生成与校验通过；`AwA.Arc.Core.Tests`（20 项）、`AwA.Arc.MediaAndProtocol.Tests`（35 项）、`AwA.Arc.Track3.Tests`（31 项）、`AwA.Arc.Productivity.Tests`（34 项）、`AwA.Arc.Special.Tests`（`KeycapKeyboard` 6 项）及 `AwA.Arc.Tests` 相关回归测试（160 项）全部通过。

## [0.1.17] - 2026-12-18

### 问题修复与体验优化

- **`NumberField` 紧凑布局与 `ShowSteppers` 开关（#22）**：收紧 `NumberField` 默认紧凑内边距与步进按钮尺寸，新增 `ShowSteppers` 属性支持按需隐藏步进按钮，并补充回归测试。
- **`Toast` 堆栈清空后重置暂停状态（#17）**：在 Toast 队列清空时重置悬停/交互暂停标记，避免后续新弹出的提示消息因残留暂停状态而无法自动关闭。
- **`ActivityTerrain` 初始化状态合规性修复（#16）**：在组件初始化而非 `Build` 阶段设置默认指标，避免在渲染构建过程中写入响应式状态。

### 测试与稳定性

- **消除异步与并发保真度测试竞态（#19、#20）**：修复 `MeetingSummary` 异步错误通告断言及 `WindRoseChart` 全局主题并发测试竞态；稳定 `ReplyDraft`、`FeedbackMorph`、`ReferralCard`、`ShareSheet` 异步时序与 `GalleryScrollFidelityTests` 滚动验证。

## [0.1.16] - 2026-12-18

### 问题修复与体验优化

- **`CodeEditor` 代码折叠渲染缓存与槽区光标修复（AwA.Code #33）**：
  - 在 `HiddenAreasChangedEvent`、`ViewFlushed` 与 `ViewLineMappingChanged` 时同步清理 `_viewLineCache`、`_indentGuidesCache` 与 `_activeGuideCache`，并更新最大行宽，彻底消除折叠/展开后文本与缩进参考线错乱的问题。
  - 修复 `FoldingController.OnGutterClick` 点击前未刷新脏范围及 `_hasHiddenAreas` 状态同步问题；悬停折叠箭头及其他可交互 gutter 列时切换为 `cursor-pointer`，悬停普通 gutter 区域切换为 `cursor-default` 而非文本输入光标。
- **`CodeEditor` 非等宽字体纯 ASCII 行文字重叠修复（AwA.Code #22）**：
  - `CodeEditorTextMetrics` 启用 ASCII 等宽快路径前增加全部可打印 ASCII 字形（32..126）步长一致性校验，比例字体（如微软雅黑 / Segoe UI / Helvetica）自动回退至真实 `TextLayout` 排版，避免宽字符与后续字符重叠。
- **`CodeEditor` 查找面板对比度与窄屏适配修复（AwA.Code #28 / #29）**：
  - 增强暗色与亮色主题下当前查找匹配（`FindMatch`）与普通匹配（`FindMatchHighlight`）的填充与描边对比度，并在焦点位于查找输入框时不再用 `InactiveSelectionBackground` 覆盖冲淡当前匹配高亮。
  - 查找面板增加 `max-width: calc(100% - 28px)` 边界约束、容器折行与输入框弹性缩放，避免编辑器较窄或分屏时查找框左侧被裁切。
- **`DiffEditor` 概览尺 / 滚动条差异标记点击跳转（AwA.Code #26）**：
  - 支持在 `DiffEditor` 概览尺与滚动条差异标记上点击或拖动，直接跳转到对应变更 hunk（并自动展开已折叠的未变更区域、同步两侧视图），同时扩展垂直滚动条/概览尺命中区域。

### 测试与验证

- 新增 `EditorIssueFixesTests`（14 项回归用例），`AwA.Arc.Editor.Controls` Release（`net10.0` / `net11.0`）0 警告 0 错误，编辑器测试集 127 项全部通过。

## [0.1.15] - 2026-12-18

### 性能优化

- **Showpieces 渲染管线与 3D 离屏层深度优化**：
  - **`ShowpieceCanvasText` 保留 `DisplayList` 零拷贝录制与文本布局命中优化**：新增 `BeginRetained` / `EndRetained`（复用 `DrawingContext.ResetForRetained` 与 `FinishKeepingBuffer`），并先查询无约束自然宽度缓存以在连续缩放期间保持 O(1) 命中。
  - **`ActivityTerrain` 顶视图快速投影与免描边拼缝**：轴对齐顶视图仅投影每柱顶部 4 个角点（投影量减半）并跳过深度排序；跳过零高度退化侧面，非零侧面微扩 `0.28px` 消除接缝而无需额外 `StrokePath`。
  - **`ExplodedView` & `LayoutMorph` 自适应 HiDPI 透视离屏密度**：按实际屏幕投影比例量化至 `1/4` 步长（`0.50` / `0.75`）预缩放离屏层，提升 AwAUI `PushPerspectiveLayer` 精确尺寸 RT 池跨帧命中率并减少 2–3.5× 过采样像素；`LayoutMorph` 在近似平面投影时直接走 2D 仿射快路径。
  - **`CustomerGalaxy`、`RevenueGlobe` & `SemanticZoom` 热点计算与批处理**：`CustomerGalaxyEngine` 漂移与形变热点改用单精度 `MathF.SinCos` 与局部数组提升；`RevenueGlobeEngine` 预计算每帧共享正交球面基底 `SphereBasis`；`SemanticZoom` 针对不透明项目卡片执行背景点阵遮挡剔除并将任务卡片合批至单次 `FillRoundRects`。
- **Screens（Commerce / Support / Workspace）保留 `DisplayList` 缓存与合批绘制**：
  - **Commerce**：`InvoiceStudio` 缓存 3 个月趋势折线 `DisplayList` 并将状态圆点合批至单次 `FillCircles`；`ProductDetail` 为商品预览与分析图表底图引入保留 `DisplayList` 缓存并合批横向网格线；`ProductListing` 缓存商品矢量插画 `DisplayList` 消除每帧 `PathBuilder` 重建。
  - **Support / Calendars**：`MonthCalendar` 与 `WeekCalendar` 缓存静态网格/拖拽背景 `DisplayList` 并合批事件色点与网格线；`HelpCenter` 将柱状图底柱合批为单次 `FillRoundRects`；`InboxTriage` 在 60Hz 弹簧动画期间直接重放行列表 `DisplayList` 并结合视口裁剪；`SupportConversation` 缓存内嵌周视图截图卡片 `DisplayList`。
  - **Workspace**：`MarketTerminal` 将静态网格、坐标轴、成交量、均线与 K 线拆分为保留 `DisplayList`，十字准线悬停交互以 O(1) `DrawDisplayList` 零循环重绘；`KanbanBoard` 与 `ProjectBoard` 引入静态零分配状态图标路径及拖拽期背景板保留 `DisplayList` 缓存，浮层阴影不再触发离屏 `PushLayer`。
- **`WalletStack` 去除离屏层与描边分配**：`WalletStackDetailPainter` 与 `WalletStackCardPainter` 将交易徽标淡入淡出改为直接传递 `alpha`（避免每行 `PushLayer`/`PopLayer` 离屏合成），并缓存复用 `Stroke` 实例。

### 依赖

- 全部 16 个 `AwAUI.*` 框架包由 `0.2.25` 升级至 `0.2.26`（新增 GPU 双源混合 LCD 子像素文字渲染 `#42`，以及 DirectWrite 灰度网格对齐按字体 `gasp` 表决定 `#56`）。
- `Mermaider` 由 `0.20.0` 升级至 `0.20.2`。

### 测试与验证

- `AwA.Arc.slnx` Release 全量构建 0 警告 0 错误；`AwA.Arc.AgentDocs` 生成与校验通过。
- `AwA.Arc.BlocksAndMobile.Tests`（246 项）、`AwA.Arc.Special.Tests`（`WalletStack` 及复测项 20 项，全量 1535 项）、`AwA.Arc.MediaAndProtocol.Tests`（35 项）、`AwA.Arc.Core.Tests`（19 项）、`AwA.Arc.Track3.Tests`（31 项）、`AwA.Arc.Productivity.Tests`（34 项）及 `AwA.Arc.Tests` 相关回归测试（22 项）全部通过。

## [0.1.14] - 2026-12-18

### 性能优化

- **`CodeEditor` 滚动手感与渲染管线深度优化**：
  - **触控板 / 滚轮输入响应重构**：`CodeEditorSurface.HandleWheel` 区分精确触控板/手势相位（`IsPrecise` / `ScrollPhase` / `MomentumPhase`）与离散鼠标滚轮，精确输入改用 `ScrollType.Immediate` 1:1 跟手响应并处理 `ScrollPhase.MayBegin` 立即刹停动画；离散滚轮平滑滚动改为基于 `GetFutureViewport()` 累加，不再吞掉连续滚轮位移。
  - **Retina 物理像素级亚像素视觉滚动**：累积亚像素残余并按 `paint.Scale` 对齐至物理设备像素（2x Retina 下 0.5pt = 1 物理像素），同步渲染、命中测试与滚动条坐标，并在跨边界时扩展首尾 1 行防止裁切。
  - **原生刷新率动画同步**：`CodeEditor.ScheduleAnimationFrame` 对齐 `UIHost.FrameCompleted` + `RequestFrame()`（随显示器 60Hz / 120Hz ProMotion 同步），消除硬编码 16ms 定时器引起的异步拍频抖动。
  - **Minimap `DisplayList` 缓存与滚动图层裁剪**：`RenderMinimap` 将语法色条与诊断标记带缓存至 `_minimapContentDisplayList`，纵向滚动跳过 `OverviewRuler` 重绘，并仅在可见行范围变化时重算 `UpdateMaxLineWidth`。

### 新增与完善

- **`AwA.Arc.Editor.Controls` 内嵌样式表与查找面板修复（`940b328`）**：内嵌 `arc-editor.css` Tailwind 样式表并修复查找输入框折叠问题。
- **Showpieces、Headers/Footers、Screens 与 WalletStack 视觉与交互打磨**：重构 `ActivityTerrain`、`CustomerGalaxy`、`ExplodedView`、`LayoutMorph`、`RevenueGlobe`、`SemanticZoom` 共享相机/弹簧/投影与惯性引擎；完善 `SiteHeader` / `SiteFooter` / `CtaSection` / `FooterMarquee` / `NewsletterSignup`、电商/支持/工作区页面模板及 `WalletStack` 离线烘焙材质效果，同步更新 Gallery 示例与 `HeadersFootersFidelityTests`。

### 依赖

- 全部 `AwAUI.*` 框架包由 `0.2.22` 升级至 `0.2.25`（包含字形缓存快速桶扩容、延后交换链获取、Metal 默认三缓冲、胶囊描边展平缓存及 DirectWrite `gasp` 表修复）。

### 测试与验证

- `AwA.Arc.slnx` Release 全量构建 0 警告 0 错误；`AwA.Arc.Tests`（`CodeEditor*` 24 项，含新增的精确触控板、Retina 亚像素与 Minimap 缓存像素一致性回归测试）及 `AwA.Arc.BlocksAndMobile.Tests`（`HeadersFootersFidelityTests` 5 项）全部通过。

## [0.1.13] - 2026-12-17

### 性能优化

- **Illustrations 批量绘制与矢量管线重构（`67d4cd5`）**：新增 `IllustrationArcDrawing`（含 `IllustrationBrandMark` 内置矢量品牌图标与 `CubicCurveLut` 弧长参数化查找表），将 `DataFlow`、`Illustration`、`MultiRegionFailover`、`PaymentFlow` 与 `VectorSearch` 迁移至 AwAUI `0.2.22` 批量绘制管线，并同步更新 `IllustrationGlyphs`、`IllustrationRendererPalette` 与 Gallery `IllustrationsDemo`；`VectorSearchDocument` 新增 `SourceMark`、`PlaneX`、`PlaneY` 字段，`VectorSearchIndex` 新增 `Project16` 16 维确定性随机投影。

### 修复与完善

- **`CodeEditor` 查找匹配高亮与面板控件**：`FindController` 为当前匹配与其余匹配添加边框/圆角样式以及 Overview Ruler / Minimap 标记，并将查找与替换输入框统一切换为 `ControlSize.Small`；`CodeEditorSurface` 在选区与文本之上单独绘制 `arc-find-match-current` 边框，避免活动匹配被选区遮挡。

### 依赖

- 发布包按 AwAUI `v0.2.22` 构建，nupkg 中直接引用的 `AwAUI.*` 框架包版本为 `0.2.22`。

### 测试与验证

- 新增 `BracketPairTokenizerSourceTests`，刷新 `IllustrationsFidelityTests` 与 `ParityTrack2Tests`。
- `AwA.Arc.slnx` Release 全量构建 0 警告 0 错误；`AwA.Arc.Core.Tests`（19 项）与 `AwA.Arc.Tests` 变更相关测试（33 项）全部通过。

## [0.1.12] - 2026-12-17

### 依赖与构建

- **全面切换至 AwAUI `0.2.22` NuGet 引用**：移除 `Directory.Build.props` 中的本地 `$(AwAUIRoot)` 源码项目引用，将全仓库库、示例与测试项目统一迁至 `Directory.Packages.props` 集中管理的 `AwAUI.*` `0.2.22` NuGet 包（含 `AwAUI.Generators` 分析器包）；同步移除 `.github/awaui-ref` 并更新 CI/发布工作流与 README 文档（仅 `Gallery.NetWasm` 保留 NetWasm SDK 源码链接的本地兜底）。
- 发布包按 AwAUI `v0.2.22` 构建，nupkg 中直接引用的 `AwAUI.*` 框架包版本为 `0.2.22`。

### 性能优化

- **全面接入 AwAUI `0.2.22` 批量渲染与折线 API**：使用 `DrawingContext.FillCircles`、`FillRects`、`FillRoundRects`、`DrawLines`、`DrawPolyline` 与 `PathBuilder.AddPolyline` 重构高频自绘组件管线，19 组同引擎 A/B 实测整体 DisplayList 图元指令减少 **86.9%**（单帧托管分配最高降低 **76.9%**）：
  - **代码与富文本编辑器**：`CodeEditorSurface` 批处理诊断波浪线、虚线/点线装饰、缩进参考线、选区矩形、空白符点/制表线、缩略图分桶色条与 Overview Ruler 标记（实测图元指令 **-86.0%**、单帧分配 **-55.9%**）；`RichTextEditorSurface` 批处理行内代码背景、查找高亮与跨块选区。
  - **终端**：`TerminalView` 与 `TerminalBuiltInGlyphs` 批处理非重叠背景色段、查找匹配与选区、悬停链接/双线/虚线/点线/波浪下划线，以及 `U+2500..U+2590` 制表符框线与块元素（TUI 表格实测端到端提速 **1.90×**、指令 **-95.7%**、分配 **-76.9%**）。
  - **二维码**：`QrCode` 将深色模块按 `Dots` / `Rounded` / `Square` 分别合批提交（指令 **-99.5%**，软光栅端到端提速 **1.54×~1.58×**）。
  - **图表与高级图表**：`LineChartRenderer`（网格、顶点与折线路径）、`SparklineRenderer`、`BarChartRenderer`、`WaffleChartRenderer`、`ActivityHeatmapRenderer`（跨格同色分桶合批，UI 录制 **1.95×**）、`SlopeChartRenderer`（期轴与折肘引导线，分配 **-40.9%**）、`BeeswarmRenderer`、`RadarChartRenderer` 与 `RealtimeStreamRenderer`（网格、刻度、`AddPolyline` 与多系列 `DrawPolyline`）。
  - **工作流**：`WorkflowCanvas` 背景网格点/线及 `WorkflowMinimap` 连线与同色连续节点批处理。
- **编辑器分词与括号树零拷贝视图**：新增 `RawLineTokens` 值视图及 `TokenizationTextModelPart`、`ContiguousTokensStore`、`BracketPairs` 只读视图路径，减少后台分词与括号解析期间的内存分配。

### 修复

- **`CodeEditor` IME 组合光标与高亮快照保持**：修正中文/日文等输入法 preedit 组合状态下的光标渲染，并在增量编辑期间保留语法高亮快照（`2d26392`）。

### 验证

- `AwA.Arc.slnx` Release 全量构建 0 警告 0 错误；`AwA.Arc.Core.Tests`、`AwA.Arc.Track3.Tests`、`AwA.Arc.Productivity.Tests`、`AwA.Arc.MediaAndProtocol.Tests`、`AwA.Arc.BlocksAndMobile.Tests` 及修改组件对应的 `AwA.Arc.Tests` 回归验证通过。

## [0.1.11] - 2026-12-17

### 修复

- **`CodeEditor` 首屏视口外行着色延迟修复（AwAUI/AwA.Code#14）**：`CodeEditorSurface` 在绘制期间触发的图层失效此前会被静默丢弃，导致首次打开文件时初始 400px 视口以下的代码行未被调度分词着色，需滚动后才恢复；改为通过绘制作用域延迟提交失效通知。
- **`SegmentedControl` 滑块闪烁与回弹修复（#5）**：修复 Pixel 主题下重新打开/重新挂载时滑块位置闪烁与回弹的问题。

### 变更与移除

- **移除 `AwAUI.Arc.StreamMark.TextMate` 并统一至 Monarch 语法高亮**：移除 `AwA.Arc.StreamMark.TextMate` 包及 `TextMateSharp` / `TextMateSharp.Grammars`（及其原生 `Onigwrap` / `Oniguruma` 依赖），Markdown 与代码块高亮全面统一复用 `CodeEditor` 底层的纯 .NET Monarch 引擎（`AwAUI.Arc.Monarch` + `AwAUI.Arc.Highlighting` + `MarkdownHighlightPlugin` / `MarkdownCodeHighlighter`）；同步更新 README、第三方声明与 Agent 文档元数据，库包总数调整为 61。

### 依赖

- `Mermaider` 0.19.0 → 0.20.0。
- 移除 `TextMateSharp`、`TextMateSharp.Grammars`（3.0.1）。
- 发布包按 AwAUI `v0.2.20` 构建，nupkg 中直接引用的 `AwAUI.*` 框架包版本为 `0.2.20`。

### 测试

- 新增 `CodeEditorPaintInvalidationTests`（覆盖 XML/C# × LF/CRLF 首屏分词着色回归）。
- 新增 `SegmentedControlReopenTests`（覆盖 Pixel 主题重新打开时滑块稳定性回归）。
- 更新 `MarkdownPluginsAndChatTests`：以 `MarkdownCodeHighlighter.Shared`（Monarch 桥接）替换原 TextMate 跨行增量高亮测试。

## [0.1.10] - 2026-12-16

### 修复

- **通知偏好矩阵塌陷与点击无响应修复（#14）**：
  - `NotificationPreferences` 矩阵的 `flex-1` 限定到 `@[880px]` 横向布局，修复纵向 flex 容器中矩阵塌陷至约 2px、单元格点击不翻转 `aria-checked`、不触发 `OnChange` 的问题（在 AwAUI 0.2.18 上即可生效）。
  - 所有 `AwA.Arc.Blocks.*` 包注册入口改为链式注册：先基元与基础包（Primitives/Charts/Tables/Extras 及按依赖的 QrCode/GradientMesh/AdvancedCharts），再 Blocks.Core，最后自身样式表。修复注册顺序使 `arc.css` 同层 `.flex-col` 按文档顺序压过 `@[880px]:flex-row` 容器查询变体、宽屏布局永不生效的级联问题；`ArcControls.RegisterPrimitives()` 公开以便依赖包固定基元注册顺序。
- **Showpieces 布局打磨**：GPU 视觉审查后修复 `SemanticZoom` 紧凑宽度舞台塌陷为 0px、`ExplodedView` 3D 投影与标注碰撞等问题。

### 新增与完善

- **Agent 文档生成系统**：新增可复现的 llms.txt、逐项 Markdown 目录、机器可读 API 元数据、组合部件文档与静态 NetWasm 打包，让编码代理获取准确的 AwA.Arc 指引。

### 依赖

- 发布包按 AwAUI `v0.2.20` 构建（含 flex 简写 `flex-basis: 0%` 引擎修复），nupkg 中直接引用的 `AwAUI.*` 框架包版本为 `0.2.20`。
- TextMateSharp/TextMateSharp.Grammars 2.0.5 → 3.0.1；Microsoft.NET.Test.Sdk 18.0.1 → 18.13.0；xunit.runner.visualstudio 3.1.5 → 4.0.2。

### 测试

- 新增 `NotificationPreferencesLayoutTests` 宽窄双布局回归：820px 预览堆叠于矩阵下方、1440px 容器查询切换为行布局、真实点击翻转 `aria-checked` 且恰好一次 `OnChange`。
- Gallery 区块计数、Showpieces 交互与 bundle 排除项同步。

## [0.1.9] - 2026-12-15

### 依赖

- 发布包按 AwAUI `v0.2.18` 构建，直接引用的 `AwAUI.*` 框架包版本为 `0.2.18`。

### 新增与完善

- **基础组件**：新增 `Kbd`、`FormField` 和 `QuantityMorph`，支持按平台显示快捷键与按压反馈、表单提示和校验信息切换、实时字数统计，以及数量增减、移除和上下限反馈。
- **动效与可视化组件**：新增 `ShatterButton` 与 `Shatter`，支持二次确认、碎片散落与撤销复原；新增 `CardMirrorForm`，支持卡面实时预览、卡组织识别和安全码翻面；新增 `ObservabilityTrace`，联动展示请求瀑布图、服务拓扑、慢请求和错误信息。
- **通知偏好**：新增 `NotificationPreferences` 设置区块，支持按事件与渠道配置通知、整列切换、单行静音、自动保存与撤销、项目级覆盖和通知预览。
- **Showpieces**：更新 `ActivityTerrain`、`RevenueGlobe`、`CustomerGalaxy`、`SemanticZoom`、`LayoutMorph` 和 `ExplodedView` 六个分析区块，并提供独立的 Gallery 示例页。

### 画廊与修复

- 为新增组件和通知偏好区块提供交互示例，移除 Gallery 中的 Pro 徽章和 Free/Pro 筛选器。
- 修复数量步进器与通知偏好在首次渲染时写入响应式状态引发的重复构建问题。

### 测试

- 新增 Gallery 路由、表单无障碍关联、数量边界、删除确认与撤销、卡号分组和追踪图无障碍描述的回归测试。

## [0.1.8] - 2026-12-15

### 新增与完善

- **响应式虚拟化网格 `VirtualizingUniformWrapPanel`（#10）**：
  - 在 `AwA.Arc.Primitives` 新增 `VirtualizingUniformWrapPanel` 与 `VirtualizingUniformWrapPanelController`，基于 AwAUI `Virtualizer`（`Lanes` 网格）与 `VirtualizerRecyclingPool`（O(1) 槽位复用），按视口宽度与 `MinItemWidth` / `MinColumns` / `MaxColumns` / 行列间距自动重算列数与等宽卡片尺寸，支持 `ScrollToIndex` 与活跃项槽位钉住（`PinIndex` / `PinnedIndex`）。
- **高频只读快路径参数字段 `LazyValueField`（#11）**：
  - 在 `AwA.Arc.Primitives` 新增 `LazyValueField` 与 `LazyValueFieldController`：空闲与 `IsReadOnly` 态采用零输入树轻量文本路径，适合数百点位高频轮询；点击/激活时懒挂载内置编辑器（`Text` / `Numeric` / `SignedNumeric` / `Digits`）或自定义 `EditorBuilder`，支持受控 `IsEditing`、`CommitOnBlur`、脏值指示、`Min`/`Max` 范围与自定义校验及 `EditStarted` / `Committed` / `Canceled` 生命周期回调。
- **屏幕键盘触摸浮层宿主 `OnScreenKeyboardHost`（#12）**：
  - 在 `AwA.Arc.Primitives` 新增 `OnScreenKeyboardHost`、`OnScreenKeyboardHostController` 与 `OnScreenKeyboardInput` 附着辅助，并在 `OnScreenKeyboard` 补充 `TargetElement` 与 `OnKeyDispatched`。
  - 支持 `TouchOnly` / `Always` / `Manual` 触摸条件唤起（忽略鼠标点击，自动兼容 `LazyValueField`）、底部 `Portal` 不抢焦点派发（避免误触发 `Blur` 提交）、数字范围提示与实时越界校验栏，以及键盘遮挡时的自动滚动与视口避让。
- **StreamMark 流式文本显现与定速节流**：
  - 新增按词/短语显现单位、固定速率节流（`StreamPacer`）与流式渐显特效（`StreamRevealEffect` / `StreamRevealPainter`），集成至 `Markdown` 与 `ChatThread`，并在画廊新增 `StreamRevealPlaygroundDemo`。

### 文档

- **TKCode.Arc → AwA.Arc 迁移对照指南（#13）**：
  - 新增 `docs/migration-from-tkcode-arc.md`，提供 NuGet 包 ID（`AwAUI.Arc*`）与命名空间（`AwA.Arc*`）对照、完整控件映射表、`ArcDesignTokens` / `--arc-*` / Tailwind v4 设计令牌映射与工业 HMI 联合示例；同步更新 `README.md` / `README.zh-CN.md` 并修正包数描述为 62。

### 依赖

- 发布包按 AwAUI `v0.2.17` 构建，nupkg 中的 `AwAUI.*` 依赖版本同步为 `0.2.17`。

### 测试

- 新增 `IndustrialControlsTests`（9 项测试），覆盖响应式虚拟化与槽位复用、`LazyValueField` 空闲快路径与校验生命周期、`OnScreenKeyboardHost` 仅触摸唤起/防抢焦点/范围校验/视口避让及三组件端到端联动；新增 `StreamMarkTests` 流式显现回归测试。

## [0.1.7] - 2026-12-15

### 修复

- **DataGrid 行选择复选框事件冒泡修复（#7）**：
  - 阻止 `AwA.Arc.DataGrid` 行内复选框点击冒泡到行号槽（gutter）的选择处理器，修复勾选/取消复选框时触发整行重选导致状态异常的问题，补充单测覆盖。
- **Pixel 主题切换与 `SegmentedControl` 滑块闪烁修复（#5）**：
  - 在 `ArcAppearance` 主题/外观切换期间批量提交状态更新，避免多属性逐次刷新导致页面抖动；同时确保 `SegmentedControl` 在首次布局完成前不触发错误位置动画，消除切至 Pixel 等主题时的滑块闪烁。
- **Visual Studio 调试体验修复（#4）**：
  - `AwA.Arc.Gallery.Desktop` 改用 `AwAUI.Desktop` 平台元包，修复在 Visual Studio 中直接打开并调试桌面画廊时的构建与运行时依赖问题。
- **代码编辑器导航与交互完善**：
  - 优化 `CodeEditor` 悬停提示（hover）、粘性滚动（sticky scroll）与 Peek 导航行为。
- **NetWasm 画廊浏览器历史桥接补齐**：
  - 在 `AwA.Arc.Gallery.NetWasm` 的 `BrowserInterop` 中补齐 `AwAUI.Browser` 所需的 5 个 `History*` JSImport 声明，恢复 NetWasm 分包正常发布。

### 依赖

- 发布包按 AwAUI `v0.2.16` 构建，nupkg 中的 `AwAUI.*` 依赖版本同步为 `0.2.16`。

## [0.1.6] - 2026-12-14

### 新增与完善

- **编辑器专业导航与可视化工作流**：补齐多光标、折叠、缩略图、粘性滚动、Git gutter、查找替换、悬停、Peek/导航及暗色现代语法高亮等 Monaco 风格编辑能力。
- **文档级悬停与导航提供程序**：开放按文档注册和过滤的 hover、definition、declaration、type definition、implementation 与 references 提供程序，宿主可以为不同文档或语言精确接入双引擎导航。
- **内联提示、参数帮助与代码片段会话**：新增 inlay hints、signature help/parameter hints 交互完善，以及 snippet session 的嵌套占位符、选择项和退出行为。
- **终端文本度量与渲染**：终端视图增加更精确的文本度量、选择渲染和高性能绘制路径，改善不等宽字符、连字与终端滚动区域的视觉一致性。

### 性能

- **DataGrid 虚拟化行回收**：大数据网格滚动时复用虚拟化行并通过视觉槽位更新选区、焦点与填充框，避免高频滚动引发整行重建。

### 依赖

- 发布包按 AwAUI `v0.2.15` 构建，nupkg 中的 `AwAUI.*` 依赖版本同步为 `0.2.15`。

### 测试

- 新增编辑器导航/可视化、悬停与导航提供程序、inlay hints/signature help/snippet session、终端渲染与 DataGrid 行回收回归测试。

## [0.1.5] - 2026-12-14

### 变更

- **NuGet 包 ID 迁移**：全部发布包从 `AwA.Arc*` 前缀迁移到 `AwAUI.Arc*` 前缀（例如 `AwAUI.Arc`、`AwAUI.Arc.Core`、`AwAUI.Arc.Editor.Controls`），以归入已验证的 `AwAUI` NuGet 包命名空间。
- **源码兼容性保持不变**：程序集名、项目名与 C# 命名空间仍为 `AwA.Arc*`；迁移只需要更新 NuGet 包引用 ID，不需要修改 `using AwA.Arc` 或组件代码。
- **安装入口**：聚合包安装命令为 `dotnet add package AwAUI.Arc`。

### 发布

- 打包流程统一通过 `Directory.Build.targets` 将 `AwA.Arc*` 程序集映射到 `AwAUI.Arc*` 包 ID；内部 `ProjectReference` 生成的 nupkg 依赖也会同步使用新包 ID。
- NuGet 发布流水线新增推送后索引验证，轮询 nuget.org flatcontainer 确认全部包版本真实可查询，避免 `--skip-duplicate` 掩盖包 ID 所有权或前缀冲突。

## [0.1.4] - 2026-12-14

### 新增与完善

- **共享编辑器文档与视图状态**：新增 `EditorDocument` 共享文档模型、编辑与不可变快照能力，可在多个拆分视图之间共享同一份文本模型、语言服务与诊断标记；`CodeEditor` 新增视图状态捕获/恢复，覆盖多重选择、首个可见模型位置与像素级滚动偏移、水平滚动位置以及折叠范围。
- **公开语言功能模型**：新增公开补全提供程序、补全项/触发上下文、语法/语义Token范围与语言功能查询模型，宿主无需反射即可接入本地或外部补全来源，并读取编辑器实际解析后的 token 前景色与样式。
- **LSP 共享绑定与多语言能力**：`EditorDocument` 可跨拆分视图只绑定一次语言服务，关闭单个编辑器视图不会误发 `didClose`；补齐 `textDocument/codeAction` 与 `codeAction/resolve`、`prepareRename`/`rename`、`references`、`documentSymbol`、格式化、工作区配置/监听文件通知、服务器命令执行与 LSP 3.17 pull diagnostics 等能力。
- **编辑器语言功能集成**：代码操作、重命名、悬停与补全控制器接入更完整的 LSP 结果；补全在输入法组合期间可自动隐藏，并支持按文档、语言与触发上下文过滤外部补全。
- **调试 Glyph Margin 与断点标记**：`CodeEditor` 新增 18px glyph margin（`ShowGlyphMargin`）、五种断点视觉状态（已验证/未验证/禁用/条件/日志点）、悬停断点预览、顶层与次级调试执行帧箭头及整行高亮；`GutterLineClicked` 可接管有效代码行点击，标记为空时 glyph margin 自动恢复 0 宽度且不影响默认编辑器像素布局。

### 性能

- **长行与 Unicode 编辑热路径**：令牌化、缩进、括号扫描与 IME 读取改为按段读取不可变文档快照，避免长行输入时反复分配整行字符串。
- **视口内塑形与渲染裁剪**：文本塑形和 Unicode 警告渲染限制在可视范围内，缓存增加容量约束，小地图改为增量更新，降低超长行、复杂 Unicode 与大规模编辑场景的布局和绘制分配。

### 测试

- 新增共享文档编辑、快照分段读取、grapheme 边界、token 偏移、视图状态恢复、拆分视图 LSP 绑定与调试 gutter 渲染/交互回归测试。
- 新增内存态多语言 LSP 测试服务器，覆盖初始化能力协商、文档同步、代码操作/解析、重命名、引用、符号、格式化、工作区通知与 pull diagnostics。

## [0.1.3] - 2026-12-13

### 新增与完善

- **共享滑动高亮 (`ArcListHighlight`)**：为全系下拉菜单与选择器补齐平滑滑动高亮胶囊（支持 `Snappy` 弹簧过渡、危险操作高亮色及减少动态效果策略），覆盖 `DropdownMenu` / `ContextMenu` / `UserMenu`、`Select`、`Combobox`、`MorphSelect`、`ExpandingSearch`、`MultiSelect`、`TreeSelect`、`TimePicker`、`Cascader`、`MentionInput` 与 `CommentThreadComposer`。
- **交互与动效保真**：
  - `ExpandingSearch` 升级为单一持久化外框，展开/收起采用 `MotionValue` + `ArcSpring.Morph` 弹簧宽度过渡。
  - `ScrollArea` 新增可选渐隐边缘遮罩（`ShowFadeMask` / `FadeSizePx`），随滚动进度命令式渐显/渐隐。
  - `MetricTicker` 接入 `LayoutFlipAnimator`，自动轮播时平滑 FLIP 滑动。
  - `ToastStack` 支持动态测量高度展开防重叠及水平滑动关闭；`WorkflowCanvas` 支持平滑平移、节点拖拽、框选与撤销同步；`AwA.Arc.Mobile` 全系手势控件（`PullToRefresh`、`WheelPicker`、`TouchSlider`、`NavigationStack`、`SideDrawer`、`ModalPage`、`BannerNotification`、`Toast`）补齐连续物理手势与边界反馈。

### 性能

- **表格与数据网格零重建**：`AwA.Arc.AdvancedCharts.DataGrid` 移除 60Hz `_animTick` 状态刷新，选区/焦点/填充框弹簧滑动与横向滚动固定列同步全程 0 VDOM 重建；`AwA.Arc.DataGrid` 与 `AwA.Arc.Tables` 列宽拖拽改由命令式样式覆盖驱动，选区/填充拖拽增加同单元格去重；`ScrubInput` 亚步长移动去重。
- **多媒体 / PDF / 终端 / 二维码全面升级保留式 `DrawingSurface`**：`AudioPlayer`、`VideoPlayer`、`PdfViewer`、`TerminalView`、`QrCode` 全部移除活跃 `PaintSurface` 分配，改为保留式 `DrawingSurface` + 缓存委托；音频/视频亚秒级进度与音量拖拽、PDF/终端文字拖选及终端流式输出全程 **0 VDOM 重建**；`QrCode` 新增编码矩阵与绘制签名缓存；`GalleryComponentsView` Atlas 画布接入真实 Y 轴视口剔除与 overscan 缓冲。
- **高频悬停/指示器零重建**：`FloatingButtonGroup` 滑动与按压深化、`DateRangePicker` 双月 84 天范围悬停预览、`Rating` 星级悬停预览、`PhoneInput` / `MoneyInput` 下拉悬停与方向键导航、`BillingToggle` / `Ribbon` 指示器与 `Slider`（含 `ShowValue = true`）拖拽均改为零外层 VDOM 重建路径。

### 修复

- **Toast 动画填充模式**：将 `arc-toast-in` 由 `both` 调整为 `backwards` 并在拖拽时暂停入场动画，修复展开卡片与手势平移冲突导致重叠的问题。
- **Gallery 演示修复**：修复 `.gallery-toc-rail` 被卫星包扫描出的 `.hidden` 类覆盖、侧边栏活动分组展开时机、`GalleryComponentsView` 命中测试坐标及目录元数据残留条目。

### 测试

- 新增 20+ 项零重建与动效保真回归测试，覆盖 `AdvancedCharts.DataGrid`、`AwA.Arc.DataGrid`、`WorkflowCanvas`、`ToastStack`、`ScrubInput`、`AudioPlayer`、`VideoPlayer`、`PdfViewer`、`TerminalView`、`FloatingButtonGroup`、`ExpandingSearch`、全系菜单与选择器、`ScrollArea`、`MetricTicker`、`DateRangePicker`、`Rating`、`PhoneInput`、`MoneyInput`、`MentionInput`、`Slider`、`BillingToggle` 与移动端手势控件。
- 全方案 Release（`net10.0` + `net11.0`）0 警告 0 错误，全部 7 个测试集共 2,444 项测试 100% 通过。

## [0.1.2] - 2026-12-13

### 新增

- **AwA.Arc.Core**：新增 `LayoutFlipAnimator` FLIP 布局动画器，支持弹簧位移、进入动画、取消与卸载清理，并通过视觉变换通道避免动画帧触发组件重建。
- **布局组件**：`WaterfallPanel` 新增响应式 `MinColumnWidth` 与 FLIP 重排动画；`TilePanel` 新增 `Dense` 紧凑排列与布局动画；两者均提供 `AnimateLayout` 开关并遵循减少动态效果设置。
- **滚动与循环组件**：`BackToTop` 支持外部 `ScrollController`、进度环与平滑返回；`Sticky` 支持自动观察滚动及 `StuckChanged` 回调；`CyclicPanel` 支持弹簧滑动、指针滑动、滚轮与过渡动画开关。
- **交互组件**：全屏面板 morph 展开、可调整面板拖拽/双击弹簧复位、流体选项卡 glide、展开/收起、反应按钮、图片对比、滑杆、移动端列表/Sheet 与 Dock 拖拽路径补齐连续动画和交互行为。

### 性能

- 高频布局、拖拽、悬停与 impulse 动画改由视觉状态/槽位驱动，避免 pointermove 或动画帧触发父组件重建。
- `SwipeableRow` 暴露实时 `SwipeOffset`，移动端手势与 Dock sash/浮动/自动隐藏拖拽在指针移动期间保持零重建。

### 测试

- 新增布局动画性能保真测试，覆盖瀑布流/磁贴 FLIP 重排、循环面板、Sticky、BackToTop、全屏 morph、ResizablePanels、FluidTabControl、展开组件、Reactions/ButtonGroup/ImageCompare/Slider 的零逐帧重建要求。
- 新增移动端手势与 Dock 拖拽回归测试，并更新 Gallery 演示以展示新动画与交互能力。

## [0.1.1] - 2026-12-13

### 修复

- **AwA.Arc.Dock**：修复点击面板标题栏自动隐藏（以及浮动、最大化/还原、关闭）操作按钮无响应的问题（#3）。按钮与操作栏容器现在会在 `pointerdown` 时阻止事件冒泡，避免触发标题栏分组拖拽并捕获指针而吞掉 `click` 事件。
- **AwA.Arc.Dock**：修复左键按下单个标签页拖拽时 `pointerdown` 冒泡到分组标题栏导致单标签拖拽被覆盖为整组拖拽的问题。
- **AwA.Arc.Dock**：自动隐藏或浮动已最大化的面板时同步清理最大化状态，避免 `IsMaximized` 残留。
- **AwA.Arc.Gallery**：`DockLayoutGalleryDemo` 接入 `OnLayoutChanged` 回调，使面板内操作与示例顶部工具栏状态保持同步。

### 测试

- 新增 `DockLayout` 标题栏操作按钮（自动隐藏 / 侧边条展开与钉回 / 浮动 / 最大化与还原 / 关闭）、最大化面板自动隐藏及单标签拖拽的无头指针交互回归测试。

## [0.1.0] - 2026-12-12

### 新增

- **首个 NuGet 正式版本**（支持 `net10.0` 与 `net11.0`，兼容 NativeAOT 与裁剪）：发布 62 个模块化组件包，覆盖核心原语（`AwA.Arc.Primitives`）、图表（`AwA.Arc.Charts` / `AwA.Arc.AdvancedCharts`）、数据表格（`AwA.Arc.Tables` / `AwA.Arc.DataGrid`）、生产力套件（`AwA.Arc.Dock` / `AwA.Arc.Ribbon` / `AwA.Arc.Workflow` / `AwA.Arc.RichTextEditor` / `AwA.Arc.Editor.*`）、Markdown 与 StreamMark/RaTeX、Monarch 语法高亮、特效与 AI 组件（`AwA.Arc.Special.*`）、页面区块（`AwA.Arc.Blocks.*`）、主题与字体包。
- 提供聚合元包（`AwA.Arc`、`AwA.Arc.Special`、`AwA.Arc.Special.Ai`、`AwA.Arc.Blocks`、`AwA.Arc.Blocks.Screens`）及细粒度按需拆分包，并配置 NuGet Trusted Publishing 发布流水线。
