---
title: "智能表单填充 Smart form fill"
summary: "粘贴即填 AI 表单卡片：用户粘贴邮件签名、账单或零散笔记后，AI 逐个字段填充并展示置信度圆点与原文高亮溯源，低置信度猜测需人工复核确认，支持一键撤销恢复。"
---

<Demo name="Paste-to-fill AI contact card" />

## 何时使用

`SmartFormFill` 将非结构化粘贴文本直接转化为结构化表单记录。用户在左侧粘贴区粘贴邮件签名、转发消息、账单摘要或通话记录后，AI 抽取结构化字段（`SmartFormFillResult`），并按 `140 ms` 间隔依次填入表单（伴随淡入与强调色底纹呼吸动画）。同时粘贴区切换为可交互的原文高亮视图，在填充、悬停或键盘聚焦某个字段时自动高亮对应的原文子串。置信度低于 `ReviewThreshold`（默认 `0.80`）的字段会显示警告描边、复核原因与一键核对按钮，并在核对前阻止保存；点击 `Undo` 可立即恢复填充前的表单值。

- **创建联系人、线索或 CRM 记录**：直接从邮件签名、名片文字或会议纪要中一键入库。
- **发票、账单与物流单据解析**：通过自定义 `Fields` 结构化抽取非标准邮件或采购单文本。
- **需要人工复核把关的 AI 录入场景**：通过可见置信度、原文溯源高亮与无损撤销保障数据准确。

## 何时不用

- **无非结构化来源的普通手工录入**：直接组合 [Input](/arc/input) 与 [Textarea](/arc/textarea) 即可。
- **跨多页的长表单流程**：请使用 [Multi-step form](/arc/multi-step-form)，仅在其中某一页嵌入本卡片。
- **多页 PDF 或附件文档的批量抽取**：请使用 [Document extraction](/arc/document-extraction)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与写作控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

通过 `ExtractAsync`（或同步 `Extractor`）把粘贴文本解析为按字段 `Id` 索引的 `SmartFormFillResult`——每个 `SmartFormFillValue(Value, Confidence, Note, Source)` 包含提取值、`[0, 1]` 置信度、可选复核说明与用于原文高亮的精确子串。结果中未包含的字段会保留原值。配置 `SubmitAsyncHandler`（或 `OnSubmitted`）以在所有复核项确认后保存记录。

```xml
@using AwA.Arc.Special.Ai

<SmartFormFill Title="New contact"
               Description="Paste a signature or notes. AI fills each field and shows where it found it."
               SubmitLabel="Save contact"
               ReviewThreshold="0.80"
               ExtractAsync="@ExtractContactAsync"
               SubmitAsyncHandler="@SaveContactAsync"
               OnFilled="@(values => TrackFill(values.Count))" />
```

```csharp
var form = new SmartFormFill
{
    Title = "New contact",
    ReviewThreshold = 0.80,
    ModelName = "Claude Sonnet 4",
    ExtractAsync = async (text, ct) =>
    {
        var extracted = await extractorClient.ExtractContactAsync(text, ct);
        var result = new SmartFormFillResult();
        foreach (var item in extracted.Fields)
        {
            result[item.Id] = new SmartFormFillValue(
                Value: item.Value,
                Confidence: item.Confidence,
                Note: item.Note,
                Source: item.Source);
        }
        return result;
    },
    SubmitAsyncHandler = values => crmApi.SaveContactAsync(values),
    OnFilledDetailed = (result, filled, review) => analytics.Track("smart_fill", filled, review),
    OnValuesChanged = values => draftStore.Save(values),
};
```

### 结构

1. 顶部显示 `Title` 及可选的 `Description`。
2. 粘贴消息或按 `Cmd/Ctrl + Enter` 即可开始提取。点击 `Try sample` 轮换两条联系人消息。填入字段时，原文会滚动到对应的高亮片段。悬停或聚焦字段可再次查看出处。点击 `Edit text` 可编辑原文。
3. 空间充足时表单分为两列，窄屏下改为单列。每个字段显示置信度或复核状态。保存前，请点击勾选按钮确认待复核的值，或直接修改它。
4. 底部显示提取进度和待复核数量。点击 `Undo` 可恢复原有字段并重新编辑原文。启用 `ShowAdditionalActions` 还会显示独立样本按钮、字段清空按钮和 `Reset`。

### 发票与账单抽取

通过自定义 `Fields` 与 `Samples`（或 `SmartFormFillSimulation`），同一套抽取、置信度复核与原文高亮溯源流水线可无缝适配发票与财务结算等业务模型。点击任意示例胶囊或粘贴文本后按下 `Fill`（或 `Cmd/Ctrl + Enter`）即可体验。

<Demo name="Invoice & billing extraction" />

### 堆叠与窄屏响应式布局

`SmartFormFill` 依据自身内容宽度自动重排（也可通过 `LayoutOverride` 强制指定）：内容宽度 `>= 720 px` 时采用 `SideBySide` 左右并排（左侧 `5*` 粘贴区，右侧 `7*` 表单网格）；低于 `720 px` 切换为 `Stacked`（粘贴区堆叠在两列表单上方）；低于 `440 px` 变为 `SingleColumn`（所有字段占满整行且页脚堆叠），低至 `360 px` 仍无横向滚动。

<Demo name="Stacked & narrow responsive layouts" />

### 模拟模式、本地化与设计 Token

未配置外部抽取器时，`SmartFormFill` 会使用 `Simulation` 示例（对其余任意粘贴文本回退到确定性内置规则解析器）并播报模拟状态。正式产品界面请将 `AutoPlay` 设为 `false`。替换 `Labels` 为自定义的 `SmartFormFillLabels` 即可本地化全部文案与无障碍描述。

`SmartFormFill` 支持 `Class` 与 `Rest`，其保留式绘制面消费 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

所有错峰字段填充、到达底纹、原文高亮、徽标变化与状态切换均由单个 `UIClock` 循环驱动，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 逐字段填充 | 按表单顺序每隔 140 ms 填入，200 ms 淡入 + 900 ms 强调色底纹呼吸 | 同时到位，无底纹 | 立即切换 |
| 填充 / 悬停 / 聚焦时的原文高亮 | 对应原文背景在 160 ms 内加深高亮 | 相同 160 ms 过渡 | 立即切换 |
| 徽标、公司标志与状态文案 | 100 ms 淡出 / 160 ms 淡入并上移 2 px | 短时交叉淡化 | 立即切换 |
| 读取中标签与复核描边 | 柔和微光与 160 ms 警告描边淡入 | 静止标签，描边立即显示 | 静止标签，描边立即显示 |
| 自动循环演示 | 在屏幕内循环播放粘贴 → 填充 → 复核 → 撤销 → 清空 | 不播放 | 不播放 |

## 无障碍与键盘

- **置信度与复核无障碍描述**：已填充输入框暴露 `aria-description`，精确播报置信度（如 `"Filled by AI, 94% confident"`）或复核原因；每个核对按钮都带有具体字段名称（如 `"Mark Phone as checked"`）；若仍有未复核字段时点击保存，焦点会自动跳至首个待复核输入框。
- **礼貌实时播报**：页脚状态栏暴露 `aria-live="polite"`，朗读读取进度、已填/待复核数量、字段确认、撤销与保存结果。
- **键盘聚焦同步高亮原文**：通过键盘聚焦任意已填充输入框与鼠标悬停一样会同步高亮对应原文子串，因果溯源不依赖鼠标悬停。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过粘贴框 / 原文视图、`Try sample`、`Fill`、各表单输入框、字段核对/清空按钮、`Undo`、`Reset` 与保存按钮。 |
| `Cmd/Ctrl + V` | 粘贴内容到粘贴区后立即启动抽取。 |
| `Cmd/Ctrl + Enter` | 在粘贴框内对已输入文本发起抽取。 |
| `Escape` | 取消正在进行的读取（`Stop`），且不改动任何现有字段值。 |
| `Enter` / `Space` | 激活当前聚焦按钮（`Fill`、`Stop`、`Check`、`Undo`、`Reset` 或保存）。 |

## API 参考

`SmartFormFill` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | 循环演示粘贴、填充、复核、撤销与清空直到用户交互（`null` 仅在无外部抽取器且播放 `Simulation` 时启用）。 |
| `Description` | `string` | `"Paste a signature or notes..."` | `Title` 下方的说明副标题；空字符串时隐藏。 |
| `Labels` | `SmartFormFillLabels` | `Default` | 界面文案、格式化函数与无障碍描述的本地化表。 |
| `LayoutOverride` | `SmartFormFillLayout?` | `null` | 覆盖自动响应式布局（`SideBySide`、`Stacked`、`SingleColumn`）。 |
| `ModelMark` | `SvgDocument?` | `null` | 显示在 `ModelName` 旁的可选 24 × 24 模型图标（默认为 `Sparkles`）。 |
| `ModelName` | `string?` | `"Claude Sonnet 4"` | 粘贴区旁署名的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `PastePlaceholder` | `string?` | `null` | 替换空白输入框的提示与示例文字。 |
| `ShowAdditionalActions` | `bool?` | `null` | 显示独立样本按钮、字段清空按钮与重置按钮。未设置时，仅在未指定模拟预设的情况下显示。 |
| `ReviewThreshold` | `double` | `0.80` | 触发复核标记并阻止保存的置信度阈值（低于该值需人工确认或修改）。 |
| `Simulation` | `SmartFormFillSimulation?` | `null` | 未配置外部抽取器时播放的内置模拟预设。 |
| `SubmitLabel` | `string` | `"Save contact"` | 主提交按钮文案。 |
| `Text` | `string?` | `null` | 填入粘贴区初始内容的可选源文本。 |
| `Title` | `string` | `"New contact"` | 卡片主标题（未显式设置时回退为 `Simulation.Title`）。 |
| `DefaultValues` | `IReadOnlyDictionary<string, string>?` | `null` | 按字段 `Id` 索引的可选初始字段值集合。 |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `ContactFields` | 表单字段架构，定义 `Id`、`Label`、`Kind`、`Placeholder` 与 `Span`。 |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `DefaultContactSamples` | 展示为示例胶囊并由 `Try sample` 轮换的文本片段集合。 |
| `ExtractAsync` | `Func<string, CancellationToken, Task<SmartFormFillResult>>?` | `null` | 支持 `CancellationToken` 的异步抽取回调（`Stop` / `Escape` 时自动取消）。 |
| `Extractor` | `Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>?` | `null` | 按字段 `Id` 返回提取结果的同步抽取回调。 |
| `OnFilled` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | 抽取填充完成后触发，传入最新字段值快照。 |
| `OnFilledDetailed` | `Action<SmartFormFillResult, int, int>?` | `null` | 详细填充回调，传入 `(result, filledCount, reviewCount)`。 |
| `OnReady` | `Action<SmartFormFill>?` | `null` | 组件挂载后回调，返回当前实例以便命令式控制。 |
| `OnSubmitted` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | 表单保存成功时触发。 |
| `OnUndone` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | 点击 `Undo` 恢复填充前数值后触发。 |
| `OnValuesChanged` | `Action<IReadOnlyDictionary<string, string>>?` | `null` | 任意字段值变化（手动输入、自动填充、撤销或清空）时触发。 |
| `SubmitAsyncHandler` | `Func<IReadOnlyDictionary<string, string>, Task>?` | `null` | 可选异步保存处理器，等待期间显示保存中状态。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `Announcement` | `string` | `""` | 只读属性，返回最近一次礼貌实时播报文案。 |
| `CanUndo` | `bool` | `false` | 只读属性，指示当前是否存在可撤销的快照。 |
| `CurrentText` | `string` | `""` | 只读属性，返回当前粘贴框或原文视图中的文本。 |
| `Phase` | `SmartFormFillPhase` | `Idle` | 只读属性，返回当前工作流阶段。 |
| `ReviewCount` | `int` | `0` | 只读属性，返回当前仍待复核的字段数量。 |
| `ShowingSource` | `bool` | `false` | 只读属性，指示当前是否处于高亮原文溯源视图。 |
| `StatusText` | `string` | `""` | 只读属性，返回当前页脚状态文本。 |
| `Values` | `IReadOnlyDictionary<string, string>` | `Empty` | 只读属性，返回按字段 `Id` 索引的所有当前字段值快照。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 140 ms 错峰填充、到达底纹呼吸、高亮渐亮与交叉淡化。 |
| `Reduced` | `1` | 减弱动效：字段同时落位并配短时淡入，无到达底纹。 |
| `Off` | `2` | 关闭动效：填充、徽标、高亮与状态变化立即到位。 |

### `SmartFormFillField` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 与 `SmartFormFillResult` 和 `Values` 键匹配的唯一字段标识符。 |
| `Label` | `string` | `—` | 输入框上方显示的表单字段标签。 |
| `Kind` | `SmartFormFillFieldKind` | `—` | 字段语义类型（`Text`、`Email`、`Phone`、`Url`、`Company`）。 |
| `Placeholder` | `string?` | `—` | 字段为空时显示的可选占位提示文本。 |
| `FullSpan` | `bool` | `—` | 兼容布尔快捷属性，指示该字段占满整行（`Span.Full`）。 |
| `Span` | `SmartFormFillSpan` | `—` | 网格列跨度（`Half` 或 `Full`）。 |

### `SmartFormFillFieldKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Text` | `0` | 通用纯文本字段（姓名、职位、地址、发票号等）。 |
| `Email` | `1` | 电子邮箱地址字段。 |
| `Phone` | `2` | 电话号码字段。 |
| `Url` | `3` | 网址 URL 字段。 |
| `Company` | `4` | 公司或供应商名称，在输入框前置显示首字母或品牌标志槽位。 |

### `SmartFormFillLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PasteHeading` | `string` | `—` | 粘贴区顶部标题文案。 |
| `PastePlaceholder` | `string` | `—` | 空粘贴区内的引导占位提示。 |
| `PastedText` | `string` | `—` | 粘贴框与高亮原文视图的无障碍名称。 |
| `ReadBy` | `Func<string, string>` | `—` | 粘贴区旁模型徽标格式化函数（`"Read by Claude Sonnet 4"`）。 |
| `TrySample` | `string` | `—` | 轮换预设示例文本的按钮文案。 |
| `TrySampleNamed` | `Func<string, string>` | `—` | `Try sample` 按钮的无障碍名称格式化函数（`"Try sample: Email signature"`）。 |
| `Fill` | `string` | `—` | 发起 AI 抽取的主按钮文案。 |
| `Stop` | `string` | `—` | 取消进行中抽取任务的按钮文案。 |
| `EditText` | `string` | `—` | 从高亮原文视图切回可编辑粘贴区的按钮文案。 |
| `Undo` | `string` | `—` | 恢复填充前数值的撤销按钮文案。 |
| `Reset` | `string` | `—` | 清空粘贴文本与表单的重置按钮文案。 |
| `Review` | `string` | `—` | 置信度低于 `ReviewThreshold` 时显示的待复核徽标文案。 |
| `Checked` | `string` | `—` | 用户确认待复核字段后显示的徽标文案。 |
| `Edited` | `string` | `—` | 用户手动修改 AI 填充值后显示的徽标文案。 |
| `Confidence` | `Func<double, string>` | `—` | 高置信度字段徽标格式化函数（如 `"94%"`）。 |
| `CheckField` | `Func<string, string>` | `—` | 字段核对按钮的无障碍名称格式化函数（`"Mark Phone as checked"`）。 |
| `ClearField` | `Func<string, string>` | `—` | 字段清空按钮的无障碍名称格式化函数（`"Clear Phone"`）。 |
| `ConfidenceDescription` | `Func<double, string>` | `—` | 高置信度字段的 `aria-description` 格式化函数（`"Filled by AI, 94% confident"`）。 |
| `ReviewDescription` | `Func<double, string, string>` | `—` | 需复核字段的 `aria-description` 格式化函数。 |
| `ReviewNote` | `string` | `—` | 当 `SmartFormFillValue.Note` 为 `null` 时显示的默认复核提示。 |

### `SmartFormFillLayout` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `SideBySide` | `0` | 内容宽度 `>= 720 px`：左侧粘贴区（`5*`），右侧两列表单网格（`7*`）。 |
| `Stacked` | `1` | `440 px <=` 内容宽度 `< 720 px`：粘贴区堆叠在两列表单网格上方。 |
| `SingleColumn` | `2` | 内容宽度 `< 440 px`：粘贴区上方、单列表单网格下方且页脚堆叠。 |

### `SmartFormFillPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 等待粘贴文本；所有表单字段可手动编辑。 |
| `Reading` | `1` | 正在读取抽取粘贴文本；按 `Stop` 或 `Escape` 可无损取消。 |
| `Filling` | `2` | 抽取结果正逐一填入表单字段。 |
| `Filled` | `3` | 抽取填充完成；低置信度字段可能提示复核，且可点击 `Undo`。 |
| `Saving` | `4` | `SubmitAsyncHandler` 正在异步保存表单。 |
| `Saved` | `5` | 表单保存成功完成。 |
| `Failed` | `6` | 抽取或保存失败；页脚状态显示错误详情。 |

### `SmartFormFillResult` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Keys` | `ICollection<string>` | `—` | 本次抽取结果覆盖的字段 `Id` 集合（继承自 `Dictionary<string, SmartFormFillValue>`）。 |
| `Values` | `ICollection<SmartFormFillValue>` | `—` | 包含提取值、置信度、复核说明与原文子串的字段值集合。 |
| `Count` | `int` | `—` | 本次结果字典中包含的已抽取字段总数。 |

### `SmartFormFillSample` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 示例片段的稳定短标识。 |
| `Label` | `string` | `—` | 显示在粘贴区胶囊上的示例名称。 |
| `Text` | `string` | `—` | 选中后粘贴入粘贴区的非结构化示例文本。 |
| `Extracted` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `—` | 模拟读取时返回的可选预置抽取结果。 |
| `Result` | `IReadOnlyDictionary<string, SmartFormFillValue>?` | `—` | 供 `SmartFormFillSimulation` 使用的 `Extracted` 别名属性。 |

### `SmartFormFillSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Samples` | `IReadOnlyList<SmartFormFillSample>?` | `—` | 示例胶囊与 `Try sample` 轮换播放的样本列表。 |
| `Example` | `string?` | `null` | 输入框为空时显示在提示下方的示例文字。 |
| `ModelName` | `string?` | `—` | 未显式设置 `SmartFormFill.ModelName` 时展示的模拟模型名称。 |
| `Fields` | `IReadOnlyList<SmartFormFillField>?` | `—` | 该模拟预设可选覆盖的表单字段架构。 |
| `Title` | `string?` | `—` | 该模拟预设可选覆盖的卡片主标题。 |
| `Description` | `string?` | `—` | 该模拟预设可选覆盖的卡片副标题。 |
| `SubmitLabel` | `string?` | `—` | 该模拟预设可选覆盖的提交按钮文案。 |

### `SmartFormFillSpan` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Half` | `0` | 占据两列表单网格中的半行（宽度低于 `440 px` 时自动占满整行）。 |
| `Full` | `1` | 在所有断点下均横跨整行宽度。 |

### `SmartFormFillValue` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 填入目标表单字段的提取字符串值。 |
| `Confidence` | `double` | `—` | `[0, 1]` 范围的抽取置信度；低于 `ReviewThreshold` 时触发复核标记。 |
| `Note` | `string?` | `—` | 低置信度字段下方展示的可选解释说明。 |
| `Source` | `string?` | `—` | 来自粘贴文本的精确原文子串，在填充、悬停或聚焦该字段时高亮显示。 |
| `ClampedConfidence` | `double` | `—` | 只读属性，返回安全钳制在 `[0, 1]` 范围内的置信度数值。 |

## 相关组件

- [Document extraction](/arc/document-extraction)：面向上传文件与多页文档的结构化字段抽取界面。
- [Multi-step form](/arc/multi-step-form)：跨多步骤引导填报的分步表单流程。
- [Input](/arc/input)：适用于普通手工录入的单行文本输入框。
- [Textarea](/arc/textarea)：适用于自由格式备注的多行文本域。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与输出卡片。

## 源码

- `src/AwA.Arc.Special.Ai.Writing/Ai/SmartFormFill.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
