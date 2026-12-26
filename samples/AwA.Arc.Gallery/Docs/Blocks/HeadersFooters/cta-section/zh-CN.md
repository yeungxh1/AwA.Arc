---
title: "行动号召区块"
summary: "以居中收尾区块、与自动完成设置卡片并列的分栏，或可平滑收起的可关闭横幅呈现的行动号召。"
---

<Demo name="CTA section" />

## 何时使用

行动号召只向读者提出一个清晰请求：开始试用、预约演示或立即注册。`CtaSection` 为此提供了 `Centered`、`Split` 与 `Banner` 三种布局形态，让同一个组件既能收尾整张落地页，也能在页面中部与工作区进度卡片并列展示，或作为轻量横幅置于应用顶部。未覆盖文案时，它会按所选变体自动展示 Arc 默认文案与操作按钮。

- **落地页的收尾区块**：使用 `CtaVariant.Centered`，以带底色的卡片呈现居中标题、简短说明、主次按钮、重叠头像以及底部补充提示。
- **与产品成果并列的页内引导**：使用 `CtaVariant.Split`，左侧排列优势要点与操作按钮，右侧自动运行 `Northwind` 工作区初始化卡片，让访客直观看到点击之后的结果。
- **置于内容上方的单行促销横幅**：使用 `CtaVariant.Banner`，用紧凑的一行展示标题、说明、主操作和可选关闭按钮，并在关闭时平滑收起高度。

## 何时不用

- **落地页的首屏开场**：请使用 [首屏区块（Hero section）](/arc/hero-section) 或 [极光首屏（Aurora hero）](/arc/hero-aurora)。行动号召用于收尾或承接，而非开篇。
- **收集邮箱地址**：请使用 [邮件订阅（Newsletter signup）](/arc/newsletter-signup)，它内置邮箱校验、异步提交与原地确认反馈。
- **全局持久公告通知**：请使用 [公告栏（Announcement bar）](/arc/announcement-bar)，不要用可关闭的促销横幅替代长期系统公告。
- **需要二次确认的高风险决策**：请使用 [对话框（Dialog）](/arc/dialog) 或 [警告提示（Alert）](/arc/alert) 提供明确阻塞或状态提示。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册一次 Arc 主题令牌与营销区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<CtaSection Variant="CtaVariant.Split"
            SetupWorkspace="Northwind"
            Title="Your team, set up before lunch"
            Description="Import your projects, bring everyone in, and keep working the way you already do."
            PrimaryAction="@(new CtaAction("Create a workspace", ConfirmedLabel: "Workspace created"))"
            SecondaryAction="@(new CtaAction("Book a demo", "https://example.com/demo"))"
            OnActionInvoked="@HandleCtaAction" />
```

### 命令式 C# 用法

```csharp
var cta = new CtaSection
{
    Variant = CtaVariant.Banner,
    Title = "Workflows are here",
    Description = "Automate handoffs between teams with no code.",
    PrimaryAction = new CtaAction("See how it works", ConfirmedLabel: "Opened"),
    IsDismissible = true,
    OnDismiss = () => SaveBannerDismissed(),
    OnActionInvoked = e => TrackCta(e.Action.Label, e.IsPrimary, e.IsConfirmed),
};
```

## 示例

### Split · 自动完成的设置卡片

在 `CtaVariant.Split` 模式下，右侧舞台会自动为 `SetupWorkspace`（默认 `"Northwind"`）播放三步初始化时间线：分别在 `520 ms`、`1140 ms` 与 `1760 ms` 勾选步骤，推进 2 px 进度条，并将顶部状态从 `Setting up` 切换为 `Ready`。调用 `ReplaySetup()` 可随时重播流程。

<Demo name="Split · Self-completing setup card" />

### 自定义视觉内容

向 `Visual` 传入任意自定义 `Node`，即可替换 `Split` 模式右侧的默认设置卡片，同时保留双栏结构、左侧要点列表与右侧舞台外框。

<Demo name="Custom visual" />

### 窄容器布局

组件通过容器查询在窄容器内自动响应折叠（`860 px` / `560 px`），也可将 `CompactLayout` 设为 `true` 强制启用：按钮占满整行并纵向堆叠，`Split` 模式转为单栏，`Banner` 将文本堆叠在按钮上方，同时收紧内边距与标题字号。

<Demo name="Narrow container" />

## 结构与状态

### 变体形态

| `CtaVariant` | 展示内容 | 操作按钮 |
| --- | --- | --- |
| `Centered` | 带底色卡片，包含居中标题（`max-w-[18ch]`）、说明、按钮、重叠头像与 `Note` 提示 | 主按钮与可选次按钮 |
| `Split` | 左侧为标题、说明、带绿色对勾的 `Points` 列表与按钮，右侧为设置卡片或自定义 `Visual` 舞台 | 主按钮与可选次按钮 |
| `Banner` | 单行圆角横幅，包含标题、说明、紧凑主按钮与可选关闭按钮 | 仅主按钮 |

### 操作确认与回调

每个 `CtaAction` 包含 `Label`、可选 `Href` 与可选 `ConfirmedLabel`：

- 当 `Href` 为 `null` 或空字符串时，点击按钮会切换原地确认状态（显示勾选图标和 `ConfirmedLabel ?? Label`），并携带 `IsConfirmed` 触发 `OnActionInvoked`。
- 当设置了 `Href` 时，点击仅触发 `OnActionInvoked` 而不会切换原地确认文本，便于宿主路由或链接处理逻辑直接接管跳转。

### 横幅生命周期与设置时间线

- **横幅显隐（`IsOpen`）**：`Banner` 默认处于打开状态（`IsOpen == true`）。当 `IsDismissible` 为 `true` 时点击关闭按钮或调用 `Dismiss()`，会以弹簧动画将高度与透明度收拢至零，随后把 `IsOpen` 设为 `false` 并触发 `OnDismiss`；调用 `Show()` 可立即恢复显示。
- **重播初始化（`CompletedSteps` / `ReplaySetup()`）**：`CompletedSteps` 只读暴露当前已完成步骤数。在 `Split` 模式下（且 `Visual` 为 `null`）组件挂载后自动启动步骤计时器；调用 `ReplaySetup()` 可重置进度并重新播放。

### 组合与外壳属性

`CtaSection` 遵循 AwAUI 标准组合契约：`Class` 将 Tailwind/Arc 工具类合并至根容器，`Rest` 将未匹配属性透传到根元素（`data-slot="arc-block-cta-section"`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 内容指南

- 居中标题尽量控制在 `18ch` 行宽以内，保持两行平衡换行。
- 按钮文案使用简短动词短语（如 `"Start free trial"`），`ConfirmedLabel` 建议使用明确结果（如 `"Workspace created"` 而非笼统的 `"Done"`）。
- `Split` 模式下的 `Points` 建议保持三条以内、每条单行可读。

## 动效

- **分栏设置卡片**：右侧舞台在 `35%` 可见时浮入，默认设置卡片在 `50%` 进入视口后按 `520 + i × 620 ms`（三步分别为 `520 ms`、`1140 ms`、`1760 ms`）调度完成节点，全部图层在合成层上完成过渡：圆环由虚线过渡为实线并转为绿色对勾，2 px 进度条按 `scaleX` 平滑推进，最后一行随之展示成员头像堆叠。
- **横幅关闭**：使用 `SiteMotion.Smooth` 将容器高度弹簧收起至 `0`，同时在 `160 ms` 内淡出透明度，动效完成后卸载内容并触发 `OnDismiss`。
- **动效等级**：遵循 `MotionLevel` 或全局 `ArcThemeManager.MotionLevel`。在 `Reduced` 或 `Off` 模式下，`Split` 步骤在挂载时直接完成，`Banner` 关闭立即生效而不执行弹簧折叠。

## 无障碍与键盘

- **关闭按钮标签**：当 `Banner` 开启 `IsDismissible` 时，关闭图标按钮带有 `type="button"` 与 `aria-label="Dismiss"`。
- **原生按钮语义**：主按钮、次按钮与关闭按钮均渲染为原生 `<button type="button">`，确保屏幕阅读器与键盘交互一致。
- **装饰性元素**：`Centered` 底部头像堆叠与 `Split` 右侧设置卡片用于视觉呼应，核心信息由左侧或居中标题、说明和要点承载。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在主按钮、次按钮（可见时）与横幅关闭按钮之间顺序移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的行动按钮或关闭横幅。 |

## API 参考

`CtaSection` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `CtaVariant` | `Centered` | 呈现形态：`Centered`、`Split`（含自动完成设置卡片）或 `Banner`（可关闭横幅）。 |
| `Title` | `string?` | `null` | 主标题文本；为 `null` 时按变体使用 Arc 默认文案。 |
| `Description` | `string?` | `null` | 标题下方的补充说明文本；为 `null` 时按变体使用 Arc 默认文案。 |
| `PrimaryAction` | `CtaAction?` | `null` | 主行动按钮配置；为 `null` 时使用各变体默认按钮。 |
| `SecondaryAction` | `CtaAction?` | `null` | `Centered` 与 `Split` 形态中显示的次行动按钮配置。 |
| `IsSecondaryActionVisible` | `bool` | `true` | 控制是否在 `Centered` 与 `Split` 中显示次行动按钮。 |
| `Note` | `string?` | `"No credit card required"` | `Centered` 底部头像旁显示的轻量补充说明。 |
| `ShowFaces` | `bool` | `true` | 是否显示 `Centered` 底部头像堆叠以及 `Split` 最后一步的成员头像。 |
| `Points` | `IReadOnlyList<string>?` | `null` | `Split` 形态左侧优势要点列表；为 `null` 时使用 3 条默认要点。 |
| `Visual` | `Node?` | `null` | 替换 `Split` 形态右侧默认设置卡片的自定义 `Node`。 |
| `SetupWorkspace` | `string` | `"Northwind"` | `Split` 设置卡片顶部显示的工作区名称及首字母徽标。 |
| `SetupSteps` | `IReadOnlyList<string>?` | `null` | `Split` 设置卡片的步骤标签；为 `null` 或空集合时使用 3 条默认步骤。 |
| `IsDismissible` | `bool` | `false` | 是否在 `Banner` 右侧显示关闭按钮以支持弹簧收起。 |
| `CompactLayout` | `bool` | `false` | 启用窄容器自适应布局：全宽按钮堆叠与紧凑内边距。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的组件级动效强度覆盖，默认继承 `ArcThemeManager.MotionLevel`。 |
| `Heading` | `string?` | `null` | `Title` 的兼容别名，当 `Title` 为 `null` 时生效。 |
| `Subheading` | `string?` | `null` | `Description` 的兼容别名，当 `Description` 为 `null` 时生效。 |
| `OnActionInvoked` | `Action<CtaActionEventArgs>?` | `null` | 点击主按钮或次按钮时触发。 |
| `OnDismiss` | `Action?` | `null` | 可关闭 `Banner` 完成收起后触发。 |
| `OnReady` | `Action<CtaSection>?` | `null` | 组件挂载完成、可调用 `ReplaySetup()` 等实例方法时触发一次。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `IsOpen` | `bool` | `true` | 只读属性，反映 `Banner` 当前是否处于展开可见状态。 |
| `CompletedSteps` | `int` | `0` | 只读属性，返回 `Split` 设置卡片当前已完成的步骤数。 |

`CtaSection` 实例方法：`Show()`、`Dismiss()`、`ReplaySetup()`。

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、步骤定时器与高度折叠动画。 |
| `Reduced` | `1` | 减弱动效：跳过弹性高度折叠并在挂载时直接完成设置步骤。 |
| `Off` | `2` | 关闭动效：所有状态切换立即完成，无定时器与动画。 |

### `CtaAction` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 按钮默认状态显示的文本。 |
| `Href` | `string?` | `null` | 可选目标链接；为 `null` 时点击触发原地确认状态切换。 |
| `ConfirmedLabel` | `string?` | `null` | 原地确认后与对勾图标一同显示的文案。 |

### `CtaActionEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Action` | `CtaAction` | `—` | 被触发按钮对应的 `CtaAction` 实例。 |
| `IsPrimary` | `bool` | `—` | 点击主按钮时为 `true`，次按钮为 `false`。 |
| `IsConfirmed` | `bool` | `—` | 本次点击是否进入原地确认状态。 |

### `CtaVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Centered` | `0` | 居中收尾卡片，含标题、说明、双按钮、重叠头像与提示文字。 |
| `Split` | `1` | 双栏布局，左侧展示优势列表与按钮，右侧展示自动完成的设置卡片。 |
| `Banner` | `2` | 紧凑单行可关闭横幅，关闭时执行平滑弹簧高度折叠。 |

## 相关组件

- [站点页眉（Site header）](/arc/site-header)：支持滚动变实心、滑动高亮指示、Mega 面板与窄屏抽屉的粘性顶部导航。
- [站点页脚（Site footer）](/arc/site-footer)：提供分栏订阅、极简两行及超大渐隐品牌拱形标志的营销页脚。
- [邮件订阅（Newsletter signup）](/arc/newsletter-signup)：与期刊堆叠卡片联动的邮箱订阅区块，订阅后新期刊从下方落入顶部。
- [跑马灯页脚（Footer marquee）](/arc/footer-marquee)：带有全宽动态词标跑马灯的编辑风格页脚，支持滚动加速、悬停减速与拖拽甩动。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/CtaSection.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
