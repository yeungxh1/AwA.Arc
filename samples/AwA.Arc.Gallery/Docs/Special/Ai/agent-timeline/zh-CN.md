---
title: "Agent timeline"
summary: "多智能体协同执行同步甘特时间轴：直观呈现每个智能体的思考、工具调用与等待区间、折线交接、实时流式模式、浮动详情卡片以及并行加速比统计。"
---

<Demo name="Multi-agent incident investigation" />

## 何时使用

`AgentTimeline` 在同一条时间轴上以紧凑甘特图呈现一次多智能体编排运行。顶行固定展示编排器，其下逐行排列各子智能体及其颜色圆点、名称与模型标志。时间跨度清晰区分思考（淡底色）、工具调用（实心）与等待（斜纹），细折线连接器则标出向下分派任务与向上回收结果的交接点。通过移动播放头、可拖拽时间滑块和浮动检查卡片，用户既可回放整次运行并固定追踪交接路径，也能实时跟随正在进行的编排任务。

- **运行历史与链路追踪**：直观定位多智能体运行的时间开销分布，识别哪些任务真正并行执行、哪些阶段处于等待阻塞。
- **故障与重试排查**：高亮展示失败的工具调用（`Status = Failed`）与后续重试（`IsRetry = true`），点击或按 `Enter` 即可固定跨度并暗化无关路径。
- **实时编排监控**：配合 `IsLive = true` 与 `AgentTimelineLiveDriver`（或实时后端事件流），让未闭合跨度随当前时钟平滑增长，坐标轴分步稳健扩展。
- **产品演示与更新日志**：以 `1x`、`2x`、`4x` 倍速回放真实执行轨迹，并同步滚动统计总时长、token 消耗与费用。

## 何时不用

- **查看单智能体完整调用入参与返回内容**：需要逐条阅读工具参数与结果正文时，请使用 [Chat thread](/arc/chat-thread) 中的 [Tool call](/arc/tool-call) 或 [Agent plan](/arc/agent-plan)。
- **紧凑的单智能体实时状态指示**：仅需在页眉展示单一智能体状态与耗时胶囊时，请使用 [Agent status](/arc/agent-status)。
- **通用分布式微服务链路追踪**：传统服务 RPC 调用树更适合普通追踪视图；`AgentTimeline` 专注于 `Thinking`、`Tool`、`Waiting`、交接与 token 成本等智能体语义。
- **智能体工作原理概念插图**：若旨在科普或引导单智能体循环机制而非展示真实运行数据，请使用 [Agent loop](/arc/agent-loop)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中挂载 `<AgentTimeline>`，配置标题、自动播放与倍速：

```xml
@using AwA.Arc.Special.Ai

<AgentTimeline
    Title="Incident investigation"
    AutoPlay="true"
    Speed="1.0"
    MotionLevelOverride="ArcMotionLevel.Full" />
```

在 C# 中传入 `AgentTimelineRun`（有序 `Agents`、`Spans` 与 `Handoffs`），并监听 `OnSpanSelected`、`OnPlaybackChanged` 与 `OnCompleted`：

```csharp
var timeline = new AgentTimeline
{
    Run = new AgentTimelineRun
    {
        Title = "Monthly refund summary",
        Agents =
        [
            new AgentTimelineAgent("planner", "Planner", "Claude Sonnet", Price: 8.0),
            new AgentTimelineAgent("clerk", "Data clerk", "Qwen Flash", Price: 0.2),
        ],
        Spans =
        [
            new AgentTimelineSpan("s1", "planner", "Outlined the summary", AgentTimelineSpanKind.Thinking, 0, 1.2, 1100),
            new AgentTimelineSpan("s2", "planner", "Waiting on the data clerk", AgentTimelineSpanKind.Waiting, 1.2, 5.8, 0),
            new AgentTimelineSpan("s3", "clerk", "Exported last month's refunds", AgentTimelineSpanKind.Tool, 1.5, 3.9, 2200, Tool: "Ledger", ToolMark: ArcIcons.Database),
        ],
        Handoffs =
        [
            new AgentTimelineHandoff("s1", "s3", 1.2, "Which refund reasons grew?"),
        ],
    },
    OnSpanSelected = span => InspectSpan(span),
    OnPlaybackChanged = ev => LogPlayback(ev.Action, ev.Time, ev.Speed),
};
```

未设置 `Run`、`Agents` 与 `Spans` 时，组件会展示内置事故排查模拟运行（`CreateIncidentRun()`）；显式设置 `Run = null` 则进入空状态（`IsEmpty == true`）。

### 结构

1. **页眉栏**：显示 `Title`（回退至 `Run.Title` 或 `"Agent run"`）以及状态行（`Running`、`Paused`、`Ready`、`Live`、已用秒数、累计 token 与估算费用）；结束后交叉淡化为对勾与并行加速比摘要。
2. **智能体标签列**：每行高 44 px（编排器置顶），含颜色圆点、智能体名称与模型标志/名称（宽屏 176 px，低于 520 px 收窄为 132 px）。
3. **绘图区与跨度条**：共享时间轴与刻度网格线；已结束跨度呈圆角，运行中跨度保持方形前缘并带有扫光效果，配合折线交接连接器。
4. **播放头与时间滑块**：贯穿各行的细竖线播放头以及底部可拖拽时间轴滑块。
5. **页脚栏**：左侧提供 Play/Pause/Replay、Restart 与倍速分段选择器（`Speeds`，默认 `[1, 2, 4]`）；右侧（窄屏时折行至下方）展示图例（`Thinking`、`Tool call`、`Waiting`、`Handoff`、`Failed`）。
6. **浮动检查卡片**：280 px 宽的 `AgentTimelineCardEngine` 浮动卡片，在悬停、聚焦或固定跨度时展示智能体、模型、工具图标、耗时、token 数以及交接、失败或重试注释。

### 搭配 AgentTimelineLiveDriver 的实时流式模式

<Demo name="Live streaming mode with AgentTimelineLiveDriver" />

开启 `IsLive = true` 后，时间轴会根据 `Run.StartedAt`（或自定义 `Clock`）实时推进。未设置 `End`（`double.NaN`）或 `IsOpen = true` 的跨度会同步延伸至当前时间，回放控件自动隐藏，并在当前时间超过轴长 90% 时以平缓的阶梯步长（`5 s -> 8 s -> 12 s -> ...`）自动扩展时间轴。可借助 `AgentTimelineLiveDriver` 将已录制运行按真实流式节奏推送到组件中；运行结束后将 `IsLive` 设为 `false` 即可结算摘要并触发 `OnCompleted`。

### 固定交接路径与失败排查

<Demo name="Pinned handoff path & failure inspection" />

点击任意跨度（或在聚焦跨度时按 `Enter` / `Space`）即可将其固定（`PinnedSpan`）。此时检查卡片保持可见，所有不在该跨度交接链路上的跨度会平滑暗化至 28% 不透明度（连接器暗化至 16%），让多智能体因果链路、失败的工具调用和重试跨度一目了然。宿主代码也可随时调用 `Play()`、`Pause()`、`Restart()`、`Seek(seconds)`、`Pin(span)` 与 `Unpin()`。

### 窄屏响应式容器 (< 520 px)

<Demo name="Narrow responsive container (< 520 px)" />

当容器宽度低于 520 px（或通过 `ContainerWidthOverride` 模拟）时，左侧智能体标签列自动从 176 px 收窄至 132 px 并隐藏次级模型名称（完整模型信息仍保留在浮动检查卡片中）；绘图区保持 300 px 最小宽度并在固定标签列右侧支持横向滚动。

### 组合与外壳属性

`AgentTimeline` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **播放头与跨度实时增长**：播放头、时间滑块与开放跨度由 `UIClock` 按帧平滑步进，零 DOM 重建与布局重排。
- **跨度扫光与连接器绘制**：活动中的思考/工具跨度每 1.5 秒扫过一道 28 px 光泽；跨度结束时右侧圆角平滑闭合、失败状态在 160 ms 内过渡，折线交接连接器以 360 ms 绘出并配合 160 ms 端点圆点弹出。
- **浮动检查卡片弹簧**：280 px 检查卡片以临界阻尼弹簧在跨度之间滑动、平滑调整高度，并交叉淡化内容（100 ms 淡出 / 160 ms 淡入）。
- **动效规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`；在 `Reduced` 或 `Off` 模式下挂载时直接以完成态呈现，不自动播放。

## 无障碍与键盘

- **可访问的跨度导航**：每个跨度均暴露组合无障碍描述（含智能体名称、类型、工具名、失败/重试状态、描述、起止时间与 token 数），固定时报告 `aria-pressed`。
- **滑块语义**：时间滑块暴露 `aria-valuemin`、`aria-valuemax`、`aria-valuenow` 与 `aria-valuetext`（例如 `"12.4s of 26.8s"`）。
- **礼貌型实时播报**：用户触发的播放状态变化（如 `Playing at 1x`、`Paused at 11.1s` 与最终摘要）通过 `aria-live="polite"` 播报；装饰性浮动检查卡片标记 `aria-hidden="true"` 避免重复朗读。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在跨度集合、时间滑块、`Play`/`Pause`/`Replay`、`Restart` 与倍速按钮之间移动焦点。 |
| `ArrowLeft` / `ArrowRight`（跨度上） | 移动到同一智能体行的上一个或下一个跨度。 |
| `ArrowUp` / `ArrowDown`（跨度上） | 移动到上一行或下一行中时间中点最接近的跨度。 |
| `Home` / `End`（跨度上） | 跳至当前智能体行的第一个或最后一个跨度。 |
| `Enter` / `Space`（跨度上） | 固定或取消固定当前跨度以高亮其交接路径。 |
| `Escape`（跨度上） | 取消当前固定的跨度。 |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown`（滑块上） | 前进或后退 0.5 秒并暂停回放（配合 `Shift` 或 `PageUp`/`PageDown` 步进 5 秒；`Home`/`End` 跳至起点或终点）。 |

## API 参考

`AgentTimeline` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | 在 `Full` 动效下挂载后是否从零自动回放；`Reduced`/`Off` 直接以完成态打开。 |
| `FitPlot` | `bool` | `false` | 启用结账转化示例的自适应时间轴。小屏下标签列宽 112 px，绘图区最小宽度为 180 px。 |
| `ContainerWidthOverride` | `double?` | `null` | 可选逻辑像素宽度覆盖值，用于预览宽屏与窄屏（`< 520 px`）布局。 |
| `IsLive` | `bool` | `false` | 开启实时流式模式，开放跨度持续增长、坐标轴分步扩展并隐藏回放控件。 |
| `IsPaused` | `bool` | `false` | 设为 `true` 时彻底冻结动画循环并停止计时器。 |
| `IsPlaying` | `bool` | `false` | 是否正在回放；可命令式设置以启动或暂停播放。 |
| `Labels` | `AgentTimelineLabels` | `Default` | 状态文案、摘要、卡片注释与无障碍文本的本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `PinnedSpan` | `AgentTimelineSpan?` | `null` | 当前固定的跨度；其交接路径保持高亮，路径外跨度暗化至 28%。 |
| `Run` | `AgentTimelineRun?` | `CreateIncidentRun()` | 编排运行数据（`Agents`、`Spans`、`Handoffs`、`Duration`、`StartedAt`）；设为 `null` 显示空状态。 |
| `Speed` | `double` | `1.0` | 回放倍速系数，限制在 `(0, 16]` 范围内。 |
| `Title` | `string?` | `null` | 可选自定义标题，优先级高于 `Run.Title` 与 `Labels.DefaultTitle`。 |
| `Agents` | `IReadOnlyList<AgentTimelineAgent>?` | `null` | 覆盖 `Run.Agents`（每项渲染 44 px 行，含圆点、名称、模型图标与名称）。 |
| `Handoffs` | `IReadOnlyList<AgentTimelineHandoff>?` | `null` | 覆盖 `Run.Handoffs`（同时支持按智能体 ID 或按跨度 ID 指定交接）。 |
| `Spans` | `IReadOnlyList<AgentTimelineSpan>?` | `null` | 覆盖 `Run.Spans`（`Thinking`、`Tool`、`Waiting`；开放跨度设 `End = double.NaN`）。 |
| `Speeds` | `IReadOnlyList<double>?` | `[1, 2, 4]` | 页脚分段控件中可选的倍速预设（仅剩 1 项或更少时自动隐藏）。 |
| `Clock` | `Func<DateTimeOffset>?` | `null` | 可选自定义 UTC 时钟委托，用于实时模式与确定性测试。 |
| `OnCompleted` | `Action?` | `null` | 回放抵达终点或退出实时模式时触发。 |
| `OnPlaybackChanged` | `Action<AgentTimelinePlaybackEvent>?` | `null` | 执行 `Play`、`Pause`、`Restart`、`Seek` 或切换 `Speed` 时触发。 |
| `OnReady` | `Action<AgentTimeline>?` | `null` | 组件挂载完成后触发一次，传入当前实例引用。 |
| `OnSpanSelected` | `Action<AgentTimelineSpan>?` | `null` | 固定或取消固定跨度时触发。 |
| `Class` | `string?` | `null` | 合并到根卡片元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActualTitle` | `string` | `computed` | 页眉实际渲染的只读解析标题。 |
| `CurrentTime` | `double` | `0` | 当前播放头所在秒数。 |
| `Duration` | `double` | `computed` | 时间轴总时长（秒）。 |
| `IsEmpty` | `bool` | `false` | 当前时间轴是否为空（无智能体行且无跨度）的只读标志。 |
| `Phase` | `AgentTimelinePhase` | `Ready` | 当前播放或实时生命周期阶段。 |
| `Summary` | `AgentTimelineSummary` | `computed` | 只读汇总指标（`AgentCount`、`Duration`、`Speedup`、`Tokens`、`Cost`）。 |

## 配套类型

### `AgentTimelineAgent` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供跨度与交接引用的唯一智能体标识符。 |
| `Name` | `string` | `—` | 显示在左侧标签列的智能体名称。 |
| `Model` | `string` | `—` | 显示在智能体名称下方与检查卡片中的模型名称。 |
| `Color` | `Color?` | `null` | 可选行主题色；编排器默认为中性色，子智能体依次取系列色。 |
| `Role` | `string?` | `null` | 可选简短职责描述，由屏幕阅读器随该行跨度一并朗读。 |
| `Price` | `double?` | `null` | 可选混合单价（美元 / 百万 token），用于估算运行成本。 |
| `ModelMark` | `SvgDocument?` | `null` | 可选 24×24 描边 SVG 模型图标（默认 `ArcIcons.Sparkles`）。 |
| `ModelMarkColor` | `Color?` | `null` | 可选 `ModelMark` 着色；默认使用主题次要墨色。 |

### `AgentTimelineHandoff` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FromSpanId` | `string` | `—` | 按跨度锚定交接时的源跨度 ID。 |
| `ToSpanId` | `string` | `—` | 按跨度锚定交接时的目标跨度 ID。 |
| `At` | `double` | `—` | 折线连接器在行间垂直过渡的时间点（秒）。 |
| `Label` | `string?` | `null` | 显示在检查卡片中的简短交接提示或说明。 |
| `From` | `string` | `""` | 按智能体锚定交接时的源智能体 ID。 |
| `To` | `string` | `""` | 按智能体锚定交接时的目标智能体 ID。 |

### `AgentTimelineLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultTitle` | `string` | `"Agent run"` | `Title` 与 `Run.Title` 均未设置时的默认标题。 |
| `Running` | `string` | `"Running"` | 回放中闪烁显示的状态词。 |
| `Paused` | `string` | `"Paused"` | 中途暂停时的状态词。 |
| `Ready` | `string` | `"Ready"` | 位于起点等待播放时的状态词。 |
| `Live` | `string` | `"Live"` | `IsLive` 实时追踪中的状态词。 |
| `Thinking` | `string` | `"Thinking"` | 图例、检查卡片及无障碍名称中的思考类型文案。 |
| `ToolCall` | `string` | `"Tool call"` | 图例及无障碍名称中的工具调用类型文案。 |
| `Waiting` | `string` | `"Waiting"` | 图例、检查卡片及无障碍名称中的等待类型文案。 |
| `Handoff` | `string` | `"Handoff"` | 图例中的交接条目文案。 |
| `Failed` | `string` | `"Failed"` | 图例中的失败条目及失败跨度无障碍文案。 |
| `TokensUnit` | `string` | `"tokens"` | 页眉状态行 token 计数后缀单位。 |
| `FinishedPrefix` | `string` | `"Finished"` | 读屏器朗读完成摘要前的前缀文案。 |
| `Play` | `string` | `"Play"` | 暂停时播放按钮的无障碍标签。 |
| `Pause` | `string` | `"Pause"` | 播放中暂停按钮的无障碍标签。 |
| `Replay` | `string` | `"Replay"` | 结束后重播按钮的无障碍标签。 |
| `Restart` | `string` | `"Restart"` | 重新开始按钮的无障碍标签。 |
| `PlaybackSpeed` | `string` | `"Playback speed"` | 倍速分段控件的无障碍名称。 |
| `Legend` | `string` | `"Legend"` | 页脚图例的无障碍名称。 |
| `RunTime` | `string` | `"Run time"` | 时间轴滑块的无障碍名称。 |
| `Spans` | `string` | `"Timeline spans"` | 跨度分组的无障碍名称。 |

### `AgentTimelinePhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 停留在 `0.0s` 起点等待播放。 |
| `Running` | `1` | 回放时钟正在向前推进。 |
| `Paused` | `2` | 回放中途暂停。 |
| `Finished` | `3` | 播放头到达终点，页眉显示汇总 `Summary`。 |
| `Live` | `4` | 正在实时追踪进行中的运行（`IsLive == true`）。 |

### `AgentTimelinePlaybackAction` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Play` | `0` | 开始、恢复或从终点重播。 |
| `Pause` | `1` | 暂停回放。 |
| `Restart` | `2` | 回到零点并开始播放。 |
| `Seek` | `3` | 通过拖拽、点击或键盘操作时间轴跳转位置（会自动暂停）。 |
| `Speed` | `4` | 切换了回放倍速。 |

### `AgentTimelinePlaybackEvent` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Action` | `AgentTimelinePlaybackAction` | `—` | 触发的播放控制动作类型。 |
| `Time` | `double` | `—` | 事件发生时播放头所在的秒数。 |
| `Speed` | `double` | `—` | 当前生效的回放倍速。 |

### `AgentTimelineRun` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 运行标题；未设置 `AgentTimeline.Title` 时显示在页眉。 |
| `Agents` | `List<AgentTimelineAgent>` | `—` | 有序智能体行列表（编排器在最前）。 |
| `Spans` | `List<AgentTimelineSpan>` | `—` | 各智能体的执行跨度列表，顺序不限。 |
| `Handoffs` | `List<AgentTimelineHandoff>` | `—` | 智能体或跨度之间的交接连线列表。 |
| `Duration` | `double?` | `null` | 显式运行总时长（秒）；为 `null` 时按最晚结束点推导。 |
| `StartedAt` | `DateTimeOffset?` | `null` | 实时模式计算墙钟起点的起始时间戳。 |

### `AgentTimelineSpan` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供交接与固定选择引用的唯一跨度 ID。 |
| `AgentId` | `string` | `—` | 所属 `AgentTimelineAgent` 的 ID。 |
| `Label` | `string` | `—` | 描述该跨度所执行工作的过去时短标签。 |
| `Kind` | `AgentTimelineSpanKind` | `—` | 跨度类型（`Thinking`、`Tool` 或 `Waiting`）。 |
| `Start` | `double` | `—` | 相对运行起点的开始时间（秒）。 |
| `End` | `double` | `—` | 结束时间（秒）；开放中的实时跨度请设 `double.NaN`。 |
| `Tokens` | `int` | `—` | 在跨度时长内均匀累计的总 token 数。 |
| `Status` | `AgentTimelineSpanStatus` | `Ok` | 执行结果状态（`Ok` 或 `Failed`）。 |
| `Detail` | `string?` | `null` | 可选失败或重试说明，显示在检查卡片中。 |
| `Tool` | `string?` | `null` | `Tool` 跨度使用的工具名称，在检查卡片中与 `ToolMark` 并排展示。 |
| `ToolMark` | `SvgDocument?` | `null` | 可选 24×24 描边工具 SVG 图标（默认 `Wrench`）。 |
| `Cost` | `double?` | `null` | 显式美元成本；为 `null` 时根据 `Tokens` 与智能体 `Price` 计算。 |
| `IsRetry` | `bool` | `false` | 标记为失败后的重试跨度，结束后显示重试徽标。 |
| `IsOpen` | `bool` | `false` | 标记跨度在实时模式下是否仍处于开放增长状态。 |

### `AgentTimelineSpanKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Thinking` | `0` | 模型推理或撰写阶段（智能体淡色填充）。 |
| `Tool` | `1` | 外部工具调用阶段（实心填充并展示 `Tool` 与 `ToolMark`）。 |
| `Waiting` | `2` | 等待其他智能体返回的阻塞阶段（斜纹填充，不计入并行加速比）。 |

### `AgentTimelineSpanStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ok` | `0` | 跨度正常结束。 |
| `Failed` | `1` | 跨度出错或超时；结束后显示叉号与 `Failed` 注释。 |

### `AgentTimelineSummary` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AgentCount` | `int` | `—` | 参与本次运行的智能体总数。 |
| `Duration` | `double` | `—` | 运行总时长（秒）。 |
| `Speedup` | `double` | `—` | 并行加速比（所有智能体有效工作时长之和除以总墙钟时长）。 |
| `Tokens` | `long` | `—` | 全部跨度的总 token 消耗量。 |
| `Cost` | `double` | `—` | 全部跨度的累计估算费用（美元）。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整检查卡片弹簧滑动、活动跨度扫光、连接器绘制与自动回放。 |
| `Reduced` | `1` | 减弱动效：挂载直接以完成态打开，瞬间切换配合短卡片淡入。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

## 相关组件

- [Agent status](/arc/agent-status)：单一运行中智能体的紧凑实时状态胶囊。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent plan](/arc/agent-plan)：可编辑、可分步执行的智能体计划清单。
- [Context window](/arc/context-window)：可视化系统提示、用户输入与历史上下文占用配额的仪表。
- [Agent loop](/arc/agent-loop)：展示单智能体循环工作原理的概念插图。

## 源码

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentTimeline.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
