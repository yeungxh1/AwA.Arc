---
title: "Building blocks"
summary: "生成式 AI 应用拼装动画插图：六个圆角 UI 模块无回弹飞入迷你应用框架，逐步填充内容并染上品牌色调，同时底部状态行依次从 Laying out 步进至 Ready。"
---

<Demo name="Interactive build lifecycle & phase controls" />

## 何时使用

`BuildingBlocks` 为 AI 应用、页面或仪表板生成器提供专属加载与引导插图。六个圆角模块——导航栏、带商品图的主卡片、折线图表、带头像的行、带滑动开关的设置行以及胶囊 CTA 按钮——沿临界阻尼弹簧（`0.52 s`，间隔 `40 ms`）无回弹飞入虚线槽位，先以着色占位块落位，随后淡入中性内容并绘制柱形与折线，最后完成主题配色渲染；同时底部状态行依次显示 `Laying out`、`Adding components`、`Styling` 与 `Ready`。

- **生成式 UI 加载过程**：当模型正在流式生成代码或界面布局时，直观呈现页面正在拼装成型。
- **会返回界面的助手消息气泡**：在最终可交互界面挂载之前，提供结构清晰、节奏平稳的过渡视觉。
- **产品引导与空状态**：不设置 `Status` 即可通过模拟循环或单次播放（配合 `AllowsReplay`）向用户展示 AI 构建体验。

## 何时不用

- **纯文本回复生成**：当助手只输出文字内容时，请使用 [AiSpark](/arc/ai-spark) 或 [Text shimmer](/arc/text-shimmer)。
- **需要真实步骤与耗时日志**：需要展示具体工具名称、失败重试与真实计时时，请使用 [Agent status](/arc/agent-status) 或 [Agent plan](/arc/agent-plan)。
- **镜像已知页面真实排版的骨架屏**：需要按页面原有结构展示闪烁占位时，请使用 [Skeleton](/arc/skeleton)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中挂载 `<BuildingBlocks>` 并配置尺寸、色调与重放开关：

```xml
@using AwA.Arc.Special.Ai

<BuildingBlocks
    Size="BuildingBlocksSize.Medium"
    Tone="BuildingBlocksTone.Accent"
    DurationSeconds="4.8"
    AllowsReplay="true" />
```

在 C# 中将生成请求状态直接映射至 `Status`（`Idle` → `Building` → `Done`），并将 `Duration`（或 `DurationSeconds`）设得接近常规生成耗时；在构建中途将 `Status` 设为 `Done` 会顺滑快进剩余阶段并停在 `Ready`，绝不生硬跳变：

```csharp
var blocks = new BuildingBlocks
{
    Size = BuildingBlocksSize.Medium,
    Tone = BuildingBlocksTone.Accent,
    Duration = TimeSpan.FromSeconds(4.8),
    AllowsReplay = true,
    OnPhaseChanged = phase => LogPhase(phase),
    OnReplay = () => RestartGeneration(),
};

blocks.Status = BuildingBlocksStatus.Building;
var artifact = await GenerateUiAsync(prompt);
blocks.Status = BuildingBlocksStatus.Done;
```

将 `Status` 保留为 `null` 时会自动运行内置模拟构建（`IsLooping = true` 时在 `Ready` 停留 1.6 秒后循环；`IsLooping = false` 时停在 `Ready` 并显示 `Replay` 按钮）。

### 结构

1. **迷你应用外框**：柔和底色画布，内部标出六个模块的虚线槽位，随 `Small`（`280 px`）、`Medium`（`400 px`）、`Large`（`560 px`）或自定义 `StageWidth` 等比缩放且永不溢出容器。
2. **六个动态拼装模块**：导航栏、带商品图的主卡片、折线图表、带头像的行、带滑动开关的设置行与胶囊 CTA 按钮。
3. **状态栏（`IsLabelVisible`）**：位于画面下方固定高度的页脚，包含四格流光状态图标（完成后变为对勾）、交叉淡化的阶段文案（`Laying out` → `Adding components` → `Styling` → `Ready`）以及可选 `Replay` 按钮。

### 预设尺寸与等比缩放

<Demo name="Preset sizes & proportional scaling" />

支持 `Small`（`280 px`）、`Medium`（`400 px`，默认）与 `Large`（`560 px`）预设，或通过 `StageWidth` 指定任意正数像素宽度。外框圆角、模块圆角、描边粗细、图表与头像都会随宽度从 240 px 到 880 px 平滑等比缩放；低于 `320 px`（`IsNarrow == true`）时状态文案自动切换为 `12 px` 紧凑字号。

### 语义色调与自定义 OKLCH 品牌 Tint

<Demo name="Semantic tones & custom OKLCH brand Tint" />

`Tone` 支持在 `Accent` 与 `Neutral`（单色前景色，兼容别名 `Monochrome`）之间切换，也可向 `Tint` 传入任意自定义品牌色。CTA 按钮上的前景色会自动依据 WCAG 对比度在深浅墨色之间切换。

### 自定义文案与 Replay 操作

<Demo name="Custom wording & Replay action" />

传入 `BuildingBlocksLabels` 实例即可本地化所有阶段文本或准确描述当前生成产物（例如 `Ready = "Your dashboard is ready"`），搭配 `AllowsReplay="true"` 在完成态展示 `Replay` 按钮并响应 `OnReplay`。

### 动效级别（Full、Reduced、Off）

<Demo name="Motion levels (Full, Reduced, Off)" />

`Full` 下完整播放交错无回弹飞入、图表描边绘制、滑动开关以及 300 ms 状态图标流光；`Reduced` 下以 240 ms 平稳交叉淡化播放一轮且无空间位移；`Off` 下立即切换且无活动计时器。设置 `IsPaused = true` 可将构建时钟精准冻结在当前帧。

### 组合与外壳属性

`BuildingBlocks` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **无回弹模块飞入**：六个模块以 `40 ms` 间隔在临界阻尼 `0.52 s` 弹簧上飞入各自虚线槽位（全部在首块出发后 `200 ms` 内启动）。
- **内容填充与样式渲染**：占位块以 `60 ms` 间隔在 `320 ms` 内交叉淡化为中性内容，同时柱形从左缘长出、折线在 `600 ms` 内绘出；随后样式阶段在 `400 ms` 内淡入着色、照片、头像并滑动开关。
- **阶段标签与四格图标**：阶段文案在固定行高内交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px），四格状态图标每 `300 ms` 轮流点亮一格。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 `UIClock` 单循环驱动，零逐帧 DOM 重建与堆分配并在离屏时自动暂停。

## 无障碍与键盘

- **装饰舞台与口述阶段**：动画舞台框架标记为 `aria-hidden="true"`，同时由礼貌型实时区域（`aria-live="polite"`）播报阶段推进（`Laying out`、`Adding components`、`Styling`、`Ready`），并在运行内置循环模拟时附加 `Labels.Simulated`（`aria-description`），循环重放时不会重复打扰读屏器。
- **可聚焦 Replay 按钮**：当 `ShowsReplay` 为 `true` 时，`Replay` 渲染为带可见文本的标准可聚焦 Arc 按钮并响应 `OnReplay`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `Ready` 阶段出现 `Replay` 按钮时将焦点移至该按钮（装饰性舞台不接收焦点）。 |
| `Enter` / `Space` | 激活已聚焦的 `Replay` 按钮以重新播放构建动画。 |

## API 参考

`BuildingBlocks` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowsReplay` | `bool` | `false` | 宿主驱动构建完成处于 `Ready` 时是否显示 `Replay` 按钮（非循环模拟始终显示）。 |
| `Duration` | `TimeSpan?` | `null` | 可选 `TimeSpan` 单轮构建总时长覆盖（设置后优先于 `DurationSeconds`）。 |
| `DurationSeconds` | `double` | `4.8` | 单轮构建总秒数，平均分配给三个构建阶段（最小限制为 `2.4 s`）。 |
| `IsLabelVisible` | `bool` | `true` | 是否显示画面下方的状态页脚（状态图标、交叉淡化阶段标签与 `Replay` 按钮）。 |
| `IsLooping` | `bool` | `true` | 模拟构建在 `Ready` 停留 1.6 秒后是否循环，或 `Building` 进行中是否重新拼装（`Reduced`/`Off` 仅播放一次）。 |
| `IsPaused` | `bool` | `false` | 精准冻结构建时钟与过渡动画，关闭所有活动计时器。 |
| `Labels` | `BuildingBlocksLabels` | `Default` | `Idle`、`Layout`、`Components`、`Styling`、`Ready`、`Replay` 与模拟无障碍描述的本地化文案表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效级别覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `Size` | `BuildingBlocksSize` | `Medium` | 预设宽度（`Small` 280 px、`Medium` 400 px、`Large` 560 px），绝不超出父容器。 |
| `StageWidth` | `float?` | `null` | 显式逻辑像素舞台宽度；正有限值时覆盖 `Size`。 |
| `Status` | `BuildingBlocksStatus?` | `null` | 生命周期状态（`Idle`、`Building`、`Done`），为 `null` 时播放内置模拟循环。 |
| `ProductImage` | `Bitmap?` | `null` | 样式阶段显示的商品照片，由调用方管理位图生命周期。 |
| `Portraits` | `IReadOnlyList<Bitmap>?` | `null` | 头像行和导航栏最多使用三张照片，由调用方管理位图生命周期。 |
| `Tint` | `Color?` | `null` | 显式品牌/产品着色，优先级高于 `Tone`。 |
| `Tone` | `BuildingBlocksTone` | `Accent` | 未设置 `Tint` 时的色彩来源（`Accent`、`Neutral` 或 `Monochrome`）。 |
| `OnPhaseChanged` | `Action<BuildingBlocksPhase>?` | `null` | 当前可见 `Phase` 每次切换时触发。 |
| `OnReady` | `Action<BuildingBlocks>?` | `null` | 组件挂载完成后触发一次，传入当前实例引用。 |
| `OnReplay` | `Action?` | `null` | 用户点击或激活 `Replay` 时触发。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读结构构建计数。 |
| `DisplayedLabel` | `string` | `""` | 状态行当前渲染的只读文本。 |
| `EffectiveDurationSeconds` | `double` | `4.8` | 经过下限钳位后实际生效的构建秒数。 |
| `EffectiveLabels` | `BuildingBlocksLabels` | `Default` | 当前生效的 `BuildingBlocksLabels` 本地化表。 |
| `IsLoopActive` | `bool` | `false` | `UIClock` 动画循环是否正在运行的只读标志。 |
| `IsNarrow` | `bool` | `false` | 舞台宽度低于 320 px 时的只读窄屏标志。 |
| `Phase` | `BuildingBlocksPhase` | `Idle` | 当前所处构建阶段（`Idle`、`Layout`、`Components`、`Styling`、`Ready`）。 |
| `ShowsReplay` | `bool` | `false` | `Replay` 按钮当前是否可见的只读标志。 |
| `TargetWidth` | `float` | `400` | 容器钳位前的目标逻辑像素宽度（`280`、`400`、`560` 或 `StageWidth`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整交错弹簧模块飞入、图表描边绘制、滑动开关与四格状态微光。 |
| `Reduced` | `1` | 减弱动效：以 240 ms 平稳交叉淡化播放单轮构建，无空间位移。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

### `BuildingBlocksLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Idle` | `string` | `"Waiting"` | 开始构建前空虚线框对应的状态标签。 |
| `Layout` | `string` | `"Laying out"` | 模块飞入各自槽位期间的状态标签。 |
| `Components` | `string` | `"Adding components"` | 占位块淡入中性内容期间的状态标签。 |
| `Styling` | `string` | `"Styling"` | 应用品牌着色、照片与滑动开关期间的状态标签。 |
| `Ready` | `string` | `"Ready"` | 构建到达完成态时显示的状态标签。 |
| `Replay` | `string` | `"Replay"` | `Ready` 状态显示的 `Replay` 按钮文本。 |
| `Simulated` | `string` | `"Simulated build, nothing was generated"` | 说明内置循环预览未真实生成内容的无障碍描述。 |

### `BuildingBlocksPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空框架显示虚线槽位与 `Labels.Idle`。 |
| `Layout` | `1` | 模块沿 0.52 秒弹簧飞入并以着色占位块落位。 |
| `Components` | `2` | 占位块填充中性界面内容，同时绘制柱形与折线。 |
| `Styling` | `3` | 品牌着色、渐变照片、人物头像与滑动开关依次显现。 |
| `Ready` | `4` | 构建完成，显示对勾与可选 `Replay` 按钮。 |

### `BuildingBlocksSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 预设 `280 px` 目标宽度（状态行采用紧凑 `12 px` 字号）。 |
| `Medium` | `1` | 预设 `400 px` 目标宽度（默认值）。 |
| `Large` | `2` | 预设 `560 px` 目标宽度。 |

### `BuildingBlocksStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 等待发起生成请求的空框架状态。 |
| `Building` | `1` | 正在推进 `Layout` → `Components` → `Styling`（`IsLooping` 为 true 时重新拼装）。 |
| `Done` | `2` | 生成完成，平滑快进剩余阶段并停留在 `Ready`。 |

### `BuildingBlocksTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Accent` | `0` | 使用当前主题强调色作为占位块、图表、开关与按钮着色。 |
| `Neutral` | `1` | 使用单色前景色呈现整组构建模块。 |
| `Monochrome` | `1` | `Neutral` 的兼容别名。 |

## 相关组件

- [Agent status](/arc/agent-status)：展示包含真实步骤与耗时的智能体实时状态胶囊。
- [Agent plan](/arc/agent-plan)：可编辑的分步智能体执行计划清单。
- [Skeleton](/arc/skeleton)：镜像现有页面布局的静态闪烁骨架占位。
- [AiSpark](/arc/ai-spark)：动态 AI 星芒徽标与交互触发按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Mascots/Ai/BuildingBlocks.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
