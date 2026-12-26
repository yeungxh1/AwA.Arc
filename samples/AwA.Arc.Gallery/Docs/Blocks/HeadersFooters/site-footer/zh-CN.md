---
title: "站点页脚"
summary: "配备多列链接与内联邮箱订阅、极简两行布局，以及大型渐隐 Arc 品牌拱形标志的网站页脚。"
---

<Demo name="Site footer" />

## 何时使用

`SiteFooter` 用于收尾营销网站、产品官网或文档站点，在同一个区块中整合多列导航、法律链接、带光环的系统状态徽章、社交链接以及可选的内联邮箱订阅表单，并提供 `Columns`、`Minimal` 与 `Logo` 三种布局。

- **带发布说明订阅的产品网站**：`SiteFooterVariant.Columns` 将品牌标志、标语与实时校验的订阅表单放置在三列导航与底部法律/状态栏旁。
- **文档站或帮助中心**：`SiteFooterVariant.Minimal` 将导航浓缩为一行轻量链接，下方紧接版权、标语、状态与社交链接。
- **以品牌标志收尾的旗舰落地页**：`SiteFooterVariant.Logo` 省略订阅区，并在底部以 `DrawingSurface` 绘制一个按 `64/30` 比例裁切、垂直渐隐并在进入视口时缓缓升起的超大 Arc 品牌拱形。

## 何时不用

- **页脚上方的转化行动号召**：请在页脚上方放置 [行动号召区块（CTA section）](/arc/cta-section)，让页脚专注承担站点导航与声明。
- **以期刊堆叠为主视觉的邮件订阅**：请使用 [邮件订阅（Newsletter signup）](/arc/newsletter-signup) 呈现完整的过往期刊卡片与订阅动效。
- **带有全宽动态词标跑马灯的编辑风页脚**：请使用 [跑马灯页脚（Footer marquee）](/arc/footer-marquee)。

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

<SiteFooter Variant="SiteFooterVariant.Columns"
            BrandName="Northwind"
            BrandHref="https://northwind.example"
            Tagline="Dispatch and routing infrastructure built for real-world fleets."
            StatusLabel="All systems normal"
            StatusTone="SiteStatusTone.Success"
            OnNavigate="@HandleFooterNavigate"
            OnSubscribed="@HandleSubscribed" />
```

### 命令式 C# 用法

```csharp
var footer = new SiteFooter
{
    Variant = SiteFooterVariant.Logo,
    BrandName = "Arc",
    Tagline = "Interface components that move with intent.",
    Columns =
    [
        new SiteFooterColumn("Platform", [new("Components"), new("Blocks"), new("Pricing")]),
        new SiteFooterColumn("Resources", [new("Docs"), new("Changelog"), new("Status", IsExternal: true)]),
    ],
    OnNavigate = e => Router.Open(e.Link.Href ?? e.Link.Label, e.Kind),
};
```

## 示例

### 自定义品牌与状态

自定义 `BrandName`、`Tagline`、`Columns`、`LegalLinks`、`SocialLinks` 与 `StatusTone`（`Success`、`Warning`、`Danger`），也可通过 `IsNewsletterVisible = false` 隐藏内联订阅表单。

<Demo name="Custom brand & status" />

### 订阅处理函数（先失败后成功）

传入 `SubscribeAsync` 即可接入真实订阅接口：抛出异常时表单会回到空闲态并展示错误提示，同时保留用户输入；正常返回时切换为已订阅状态并触发 `OnSubscribed`。

<Demo name="Subscribe handler (fail then succeed)" />

### 窄容器布局

组件通过容器查询在窄容器内自动响应折叠（`760 px` / `520 px`），也可开启 `CompactLayout = true` 强制启用：品牌导语堆叠在双列链接网格上方，订阅输入胶囊扩展为全宽，版权、法律、状态与社交栏转为纵向排列。

<Demo name="Narrow container" />

## 结构与状态

### 变体布局（`SiteFooterVariant`）

| `SiteFooterVariant` | 页面结构 |
| --- | --- |
| `Columns` | 左侧品牌导语（`ArcMarkSvg` + `BrandName` + `Tagline` + 内联订阅），右侧 3 列链接，底部为法律/状态/社交栏。 |
| `Minimal` | 安静的两行布局：首行显示品牌与单行链接（使用 `Links`，为 `null` 时自动抽取各列首项与前两项法律链接），次行显示版权、标语、状态与社交链接。 |
| `Logo` | 与 `Columns` 共享顶部导航与底部法律栏（不含订阅框），结尾追加 `64/30` 比例的渐隐 Arc 品牌拱形。 |

### 导航事件（`OnNavigate`）

点击品牌标志、列链接、法律链接、社交链接或系统状态徽章都会触发 `OnNavigate`，携带 `SiteFooterNavigateEventArgs`（含 `SiteFooterLink` 与来源分类 `SiteFooterNavigationKind`：`Brand`、`Column`、`Legal`、`Social`、`Status`）。当 `IsExternal` 为 `true` 时，按钮右侧自动追加外链斜向箭头（`ArrowUpRightSvg`）。

### 内联订阅校验

- 空值提交提示 `"Enter your email address"`，格式有误时提示 `"That email doesn't look right"`。
- 首次提交尝试后（`_touched`），每次输入都会实时重新校验；首次提交前输入会自动清除旧错误。
- 当 `SubscribeAsync` 为 `null` 时，默认执行 `900 ms` 模拟延迟并显示 `"Check {email} to confirm"`。

### 状态指示器（`StatusTone`）

在 `StatusLabel` 左侧渲染 `7 px` 语义圆点及 `13 px` 半透明光环（`bg-success`、`bg-warning` 或 `bg-danger`）；将 `IsStatusVisible` 设为 `false` 可隐藏。

### 组合与外壳属性

`SiteFooter` 支持标准 AwAUI 外壳属性：`Class` 将额外工具类合并到根容器（`data-slot="arc-block-site-footer"`），`Rest` 将未匹配属性透传至根元素。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **Logo 拱形浮现**：在 `SiteFooterVariant.Logo` 模式下，当拱形至少 `30%` 进入视口时，在 `900 ms` 内按 `SiteEase.Enter` 缓动在合成层上将透明度从 `0` 升至 `1` 并向上浮入 `40 px`。
- **状态颜色过渡**：链接文本、按钮背景与输入框边框在悬停、聚焦和校验错误时具备平滑颜色过渡。
- **减弱 / 关闭动效**：当 `MotionLevel` 或 `ArcThemeManager.MotionLevel` 低于 `Full` 时，`Logo` 拱形直接以完整透明度与静止位置绘制，不启动帧循环。

## 无障碍与键盘

- **原生按钮语义**：品牌入口、所有链接、状态徽章及订阅提交按钮均使用 `<button type="button">`，确保一致的键盘导航与触发体验。
- **输入框状态**：内联邮箱 `Input` 使用 `InputType = "email"`，支持按回车提交，并在 `Sending` 与 `Done` 阶段设为只读（`ReadOnly = true`）防止重复提交。
- **地标扩展**：可通过 `Rest` 为根容器补充 `role="contentinfo"` 或自定义 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在品牌按钮、订阅输入框、提交按钮、各列链接、法律链接、状态徽章和社交链接之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的链接、品牌按钮、状态徽章或订阅按钮。 |

## API 参考

`SiteFooter` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `SiteFooterVariant` | `Columns` | 布局变体：`Columns`（含内联订阅）、`Minimal`（两行极简）或 `Logo`（超大渐隐拱形）。 |
| `BrandName` | `string` | `"Arc"` | 品牌标志旁与版权行中展示的品牌名称。 |
| `BrandHref` | `string?` | `null` | 点击品牌按钮时随 `SiteFooterNavigateEventArgs` 传出的可选链接地址。 |
| `Tagline` | `string?` | `"Interface components that move with intent."` | 品牌标志下方（或 `Minimal` 版权旁）展示的简短标语。 |
| `Columns` | `IReadOnlyList<SiteFooterColumn>?` | `null` | 带标题的链接列集合；为 `null` 时使用 `DefaultColumns`（Product、Resources、Company）。 |
| `Links` | `IReadOnlyList<SiteFooterLink>?` | `null` | `Minimal` 模式下的单行链接集合；为 `null` 时自动从列与法律链接抽取。 |
| `LegalLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | 版权行旁边的法律链接；为 `null` 时使用 `DefaultLegalLinks`。 |
| `SocialLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | 底部右侧的社交链接；为 `null` 时使用 `DefaultSocialLinks`（X、GitHub、LinkedIn）。 |
| `IsNewsletterVisible` | `bool` | `true` | 控制是否在 `Columns` 变体中显示内联邮箱订阅表单。 |
| `NewsletterTitle` | `string` | `"Get the monthly release notes"` | 订阅表单上方显示的标题。 |
| `NewsletterDescription` | `string` | `"One email a month. Unsubscribe anytime."` | 确认前显示在订阅框下方的说明文字。 |
| `NewsletterPlaceholder` | `string` | `"you@example.com"` | 订阅邮箱输入框的占位提示文本。 |
| `NewsletterSubscribeLabel` | `string` | `"Subscribe"` | 空闲状态下提交按钮的文字。 |
| `NewsletterSubscribedLabel` | `string` | `"Subscribed"` | 订阅成功后提交按钮与对勾一同显示的文字。 |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | 可选异步订阅委托；为 `null` 时执行 `900 ms` 模拟订阅。 |
| `IsStatusVisible` | `bool` | `true` | 控制是否在底部栏显示系统状态指示器。 |
| `StatusLabel` | `string` | `"All systems normal"` | 状态圆点右侧展示的文案。 |
| `StatusTone` | `SiteStatusTone` | `Success` | 状态圆点及光环的语义色（`Success`、`Warning` 或 `Danger`）。 |
| `StatusHref` | `string?` | `null` | 点击状态指示器时携带的可选目标地址。 |
| `Year` | `int?` | `null` | 可选版权年份；为 `null` 时使用当前系统年份 `DateTime.Now.Year`。 |
| `ShowTopBorder` | `bool` | `true` | 是否在页脚根容器顶部渲染边框。 |
| `CompactLayout` | `bool` | `false` | 启用窄容器布局：导语堆叠在 2 列链接上方并纵向排列法律栏。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的组件级动效强度覆盖，默认继承 `ArcThemeManager.MotionLevel`。 |
| `OnNavigate` | `Action<SiteFooterNavigateEventArgs>?` | `null` | 点击品牌、链接或状态指示器时触发。 |
| `OnSubscribed` | `Action<string>?` | `null` | 邮件订阅成功后携带邮箱地址触发。 |
| `OnReady` | `Action<SiteFooter>?` | `null` | 组件挂载完成时触发一次。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 在 `Logo` 变体上播放 `900 ms` 拱形上浮淡入动画。 |
| `Reduced` | `1` | 跳过拱形入场动画，直接绘制渐隐品牌拱形。 |
| `Off` | `2` | 关闭动画定时器，所有状态变更立即完成。 |

### `SiteFooterColumn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 链接列顶部显示的分组标题。 |
| `Links` | `IReadOnlyList<SiteFooterLink>` | `—` | 该列中垂直排列的页脚链接列表。 |

### `SiteFooterLink` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 链接按钮显示的文本。 |
| `Href` | `string?` | `null` | 可选目标 URL，将在 `SiteFooterNavigateEventArgs` 中传出。 |
| `IsExternal` | `bool` | `false` | 为 `true` 时在链接文本右侧显示外链斜向箭头图标。 |

### `SiteFooterNavigateEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Link` | `SiteFooterLink` | `—` | 被点击的链接记录（品牌与状态点击会基于各自文本构造对应记录）。 |
| `Kind` | `SiteFooterNavigationKind` | `—` | 导航事件的来源区域（`Brand`、`Column`、`Legal`、`Social` 或 `Status`）。 |

### `SiteFooterNavigationKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Brand` | `0` | 点击来自顶部品牌标志与名称按钮。 |
| `Column` | `1` | 点击来自多列链接区或 `Minimal` 布局中的导航链接。 |
| `Legal` | `2` | 点击来自版权信息旁的法律声明链接。 |
| `Social` | `3` | 点击来自底部右侧的社交平台链接。 |
| `Status` | `4` | 点击来自系统状态指示器按钮。 |

### `SiteFooterVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Columns` | `0` | 品牌导语与内联订阅表单位于多列链接旁，底部附带法律/状态/社交栏。 |
| `Minimal` | `1` | 紧凑两行布局：首行品牌加单行链接，次行版权、标语、状态与社交链接。 |
| `Logo` | `2` | 分栏布局基础上移除订阅框，底部收尾为渐隐上升的超大 Arc 品牌拱形。 |

### `SiteStatusTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Success` | `0` | 绿色圆点与光环，表示系统运行正常。 |
| `Warning` | `1` | 琥珀色圆点与光环，表示服务性能下降或部分异常。 |
| `Danger` | `2` | 红色圆点与光环，表示服务中断或严重故障。 |

## 相关组件

- [站点页眉（Site header）](/arc/site-header)：支持滚动变实心、滑动高亮指示、Mega 面板与窄屏抽屉的粘性顶部导航。
- [行动号召区块（CTA section）](/arc/cta-section)：以居中收尾、自动设置分栏或可折叠横幅呈现的行动号召。
- [邮件订阅（Newsletter signup）](/arc/newsletter-signup)：与期刊堆叠卡片联动的邮箱订阅区块，订阅后新期刊从下方落入顶部。
- [跑马灯页脚（Footer marquee）](/arc/footer-marquee)：带有全宽动态词标跑马灯的编辑风格页脚，支持滚动加速、悬停减速与拖拽甩动。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteFooter.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
