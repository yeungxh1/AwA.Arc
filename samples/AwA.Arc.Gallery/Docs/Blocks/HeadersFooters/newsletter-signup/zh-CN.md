---
title: "邮件订阅"
summary: "由一叠过往期刊衬托的邮箱订阅表单；订阅成功后，专为你寄出的下一期会从下方落到最前面。"
---

<Demo name="Newsletter signup" />

## 何时使用

当刊物本身就是最具说服力的订阅理由时，可以使用 `NewsletterSignup`。表单旁展示由三期近期刊物组成的卡片堆叠（带有程序化绘制的文章缩略图）；当邮箱通过提交后，署名寄给该订阅者（`To {email}`）的下一期会立即落入堆叠最前方，同时读者人数加一。

- **落地页中的通讯或更新日志订阅板块**：`NewsletterVariant.Inline` 将标题文案与胶囊表单置于左侧，右侧放置 `"Margins"` 期刊堆叠与读者头像行。
- **独立的订阅卡片**：`NewsletterVariant.Card` 将表单封装在 `460 px` 宽卡片中，顶部带有一块裁剪预览托盘展示期刊卡片。
- **极简候补名单表单**：关闭 `IsPublicationVisible` 与 `IsReadersVisible`，即可收敛为单栏居中的纯订阅表单。

## 何时不用

- **账号注册或登录**：需要密码、OAuth 或多字段注册流程时，请使用 [登录（Sign in）](/arc/sign-in) 或 [注册表单（Signup form）](/arc/signup-form)。
- **置于页脚内的轻量订阅框**：请使用 [站点页脚（Site footer）](/arc/site-footer)，它内置紧凑的单行月度发行说明订阅表单。
- **置于页面最顶部的点阵候补首屏**：请使用 [首屏注册（Hero signup）](/arc/hero-signup)。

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

<NewsletterSignup Variant="NewsletterVariant.Inline"
                  Title="Five minutes on interface craft, every Friday"
                  Placeholder="you@company.com"
                  ReaderCount="12480"
                  SubscribeAsync="@SubscribeToMarginsAsync"
                  OnSubscribed="@HandleSubscribed" />
```

### 命令式 C# 用法

```csharp
var signup = new NewsletterSignup
{
    Variant = NewsletterVariant.Card,
    Publication = NewsletterSignup.DefaultPublication,
    SubscribeAsync = async (email, ct) =>
    {
        await apiClient.SubscribeAsync(email, ct); // 抛出异常将触发 360ms 抖动并保留邮箱重试
    },
    OnSubscribed = email => analytics.Track("newsletter_subscribed", email),
};
```

## 示例

### 卡片变体

`NewsletterVariant.Card` 渲染一个 `460 px` 宽的独立卡片，顶部配有 `248 px` 高的裁剪预览托盘展示期刊堆叠，下方依次为标题、说明、胶囊表单和读者数量栏。

<Demo name="Card variant" />

### 仅表单模式

同时将 `IsPublicationVisible` 与 `IsReadersVisible` 设为 `false`，隐藏右侧期刊堆叠与读者头像行，区块自动收拢为最大宽度 `720 px` 的居中单栏表单。

<Demo name="Form only" />

### 窄容器布局

组件通过容器查询在窄容器内自动将 `Inline` 双栏收拢为单栏（`860 px` / `560 px`）；开启 `CompactLayout = true` 时还会将胶囊表单拆分为全宽 `52 px` 输入框与 `48 px` 提交按钮，并隐藏期刊卡片上的阅读分钟数以保持整洁。

<Demo name="Narrow container" />

## 结构与状态

### 订阅阶段（`NewsletterPhase`）

| 阶段 | 表单与堆叠状态 |
| --- | --- |
| `Idle` | 邮箱 `Input` 可编辑，按钮显示 `"Subscribe"`（若上次 `SubscribeAsync` 失败则显示 `"Try again"`），下方展示 `PrivacyNote` 与可选隐私链接。 |
| `Sending` | 输入框变为只读态（`ReadOnly`），按钮进入 `IsLoading` 加载指示状态，期间忽略重复提交。 |
| `Done` | 按钮变为绿色并显示 `"Subscribed"` 与对勾，提示行切换为 `"Check your inbox to confirm."` 与 `"Use a different email"`（调用 `Reset()`），`Upcoming` 期刊以 `To {email}` 落入堆叠第 0 层，读者数递增为 `"12,481 readers, including you"`。 |

### 校验与异步提交

- 空提交时显示 `"Enter your email address"`，格式不合法时显示 `"Enter an email like name@company.com"`。
- 首次提交尝试前，继续输入会自动清除旧错误；提交过一次后，每次输入都会实时重新校验。
- 若未提供 `SubscribeAsync`，组件会模拟 `1100 ms` 延迟并成功完成订阅；若提供自定义 `SubscribeAsync` 且抛出非取消异常，组件会保留已输入的邮箱地址，提示 `"That didn't go through. Your email is kept, so try again."`，播放 `360 ms` 胶囊抖动并将按钮切换为 `"Try again"`。

### 刊物堆叠数据（`Publication`）

`Publication` 包含刊物名称 `Name`、订阅后落入最前方的 `Upcoming` 期刊，以及最多 3 张组成初始堆叠的 `Recent` 期刊。每条 `NewsletterStory` 通过 `TileKey` 调用 `SiteArtwork.PaintStoryTile` 绘制 `44 × 44` 程序化插画缩略图，并附带标题与阅读时长。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 `Class` 与 `Rest`：前者将额外工具类合并到根容器（`data-slot="arc-block-newsletter-signup"`），后者将未匹配属性透传至根元素。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **期刊堆叠弹簧**：三张卡片静止位置分别为 `Y = 0, -12, -24 px`、`scale = 1, 0.955, 0.91`。订阅成功时，下一期从 `Y = +56 px`、透明度 `0` 处经 `SiteMotion.Smooth` 与 `SiteMotion.Snappy` 弹簧升落至最前，原有卡片依次向后退缩；调用 `Reset()` 时原堆叠平滑回位。
- **胶囊抖动**：校验不通过或 `SubscribeAsync` 抛出异常时，在表单胶囊上播放 `SiteMotion.EvalShakePx`（`360 ms` 阻尼水平抖动）。
- **减弱 / 关闭动效**：在 `Reduced` 或 `Off` 模式下跳过水平抖动，并直接完成卡片堆叠切换。

## 无障碍与键盘

- **提交期间防误触**：当 `Phase` 为 `Sending` 或 `Done` 时，邮箱 `Input` 自动设置 `ReadOnly = true`，并支持在输入框内直接按 `Enter` 提交。
- **原生控件语义**：表单使用 Arc 的 `Input`（`InputType = "email"`）与原生 `<button type="button">` 处理提交、隐私链接以及 `"Use a different email"` 重置操作。
- **清晰的状态反馈**：校验或提交错误以 `--arc-danger` 直接展示在输入框下方，成功确认与重置按钮位于同一提示行。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在邮箱输入框、提交按钮、隐私链接或重置按钮之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的提交、隐私或重置按钮。 |

## API 参考

`NewsletterSignup` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `NewsletterVariant` | `Inline` | 布局变体：`Inline`（双栏编辑版式）或 `Card`（`460 px` 顶部预览托盘卡片）。 |
| `Title` | `string?` | `null` | 主标题文本；为 `null` 时按变体使用默认文案。 |
| `Description` | `string?` | `null` | 标题下方的说明文案；为 `null` 时按变体使用默认文案。 |
| `Placeholder` | `string` | `"you@company.com"` | 邮箱 `Input` 为空时显示的占位文本。 |
| `ButtonLabel` | `string` | `"Subscribe"` | 初始 `Idle` 状态下的提交按钮文案。 |
| `PrivacyNote` | `string` | `"No tracking pixels. Unsubscribe with one click."` | 确认前显示在胶囊下方的隐私提示文案。 |
| `PrivacyLinkLabel` | `string` | `"Privacy policy"` | `PrivacyNote` 旁可选隐私链接的显示文本。 |
| `IsPrivacyLinkVisible` | `bool` | `true` | 控制是否显示隐私政策链接按钮。 |
| `ReaderCount` | `int` | `12480` | 头像行显示的基础读者人数；订阅成功后自动 `+1` 并附带 `", including you"`。 |
| `IsReadersVisible` | `bool` | `true` | 控制是否显示读者头像堆叠与数量行。 |
| `IsPublicationVisible` | `bool` | `true` | 控制是否显示 3 层期刊堆叠卡片。 |
| `Publication` | `NewsletterPublication?` | `null` | 自定义刊物与期刊数据；为 `null` 时使用官方示例 `DefaultPublication`（`"Margins"`）。 |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | 可选异步订阅处理委托；抛出异常时触发 `360 ms` 抖动并切换为 `"Try again"`。 |
| `CompactLayout` | `bool` | `false` | 启用窄容器布局，改为单栏堆叠并拆分竖向表单按钮。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的组件级动效强度覆盖，默认继承 `ArcThemeManager.MotionLevel`。 |
| `Heading` | `string?` | `null` | `Title` 的兼容别名，当 `Title` 为 `null` 时生效。 |
| `Subheading` | `string?` | `null` | `Description` 的兼容别名，当 `Description` 为 `null` 时生效。 |
| `OnSubscribed` | `Action<string>?` | `null` | 订阅完成时携带已校验的邮箱地址触发。 |
| `OnReady` | `Action<NewsletterSignup>?` | `null` | 组件挂载完成时触发一次。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `Phase` | `NewsletterPhase` | `Idle` | 只读属性，返回当前订阅阶段（`Idle`、`Sending` 或 `Done`）。 |
| `SubscribedEmail` | `string?` | `null` | 只读属性，返回当前 `Done` 状态下确认订阅的邮箱地址。 |

`NewsletterSignup` 实例方法：`Submit()`、`Submit(string email)`、`Reset()`。

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用胶囊错误抖动与期刊卡片弹簧落入动画。 |
| `Reduced` | `1` | 跳过胶囊抖动并直接切换期刊堆叠位置。 |
| `Off` | `2` | 关闭全部动画定时器，所有状态切换立即生效。 |

### `NewsletterIssueData` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Number` | `int` | `—` | 刊头右侧显示的期号（例如 `Issue 149`）。 |
| `Date` | `string` | `—` | 刊头下方显示的期号发布日期文本。 |
| `Subject` | `string` | `—` | 期刊主题大标题，位于文章列表上方。 |
| `Stories` | `IReadOnlyList<NewsletterStory>` | `—` | 期刊卡片中展示的文章列表（最多显示前 3 条）。 |

### `NewsletterPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空闲等待输入，或在校验/提交失败后等待重试。 |
| `Sending` | `1` | 正在异步提交中，输入框只读且按钮进入 `IsLoading` 状态。 |
| `Done` | `2` | 订阅成功，下一期已落入堆叠最前方且读者数递增。 |

### `NewsletterPublication` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 显示在每张期刊卡片刊头的出版物名称。 |
| `Upcoming` | `NewsletterIssueData` | `—` | 订阅成功后署名寄给用户并落入堆叠最前方的下一期期刊。 |
| `Recent` | `IReadOnlyList<NewsletterIssueData>` | `—` | 近期已发布的期刊列表（最新在前），构成初始堆叠。 |

### `NewsletterStory` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 文章缩略图右侧显示的标题。 |
| `Minutes` | `int` | `—` | 预估阅读时长（分钟），在 `CompactLayout` 下隐藏。 |
| `TileKey` | `string` | `"table-lamp"` | 传给 `SiteArtwork.PaintStoryTile` 的 `44 × 44` 程序化插画键名。 |

### `NewsletterVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Inline` | `0` | 双栏编辑版式，左侧为表单，右侧为 Margins 期刊堆叠与读者行。 |
| `Card` | `1` | 独立 `460 px` 卡片，顶部带有裁剪期刊堆叠托盘，下方为表单。 |

## 相关组件

- [站点页眉（Site header）](/arc/site-header)：支持滚动变实心、滑动高亮指示、Mega 面板与窄屏抽屉的粘性顶部导航。
- [站点页脚（Site footer）](/arc/site-footer)：提供分栏订阅、极简两行及超大渐隐品牌拱形标志的营销页脚。
- [行动号召区块（CTA section）](/arc/cta-section)：以居中收尾、自动设置分栏或可折叠横幅呈现的行动号召。
- [跑马灯页脚（Footer marquee）](/arc/footer-marquee)：带有全宽动态词标跑马灯的编辑风格页脚，支持滚动加速、悬停减速与拖拽甩动。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/NewsletterSignup.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
