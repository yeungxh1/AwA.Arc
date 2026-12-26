---
title: "跑马灯页脚"
summary: "带有全宽动态大字词标跑马灯的编辑风格页脚，随滚动加速并倾斜，支持拖拽擦洗与惯性甩动，悬停时平滑减速。"
---

<Demo name="Footer marquee" />

## 何时使用

`FooterMarquee` 在清晰的多列网站导航下方铺开一条横贯全宽的动态词标带，适合作为营销网站或设计工作室页面的视觉收尾。超大词标基于零分配的 `DrawingSurface` 持续巡航，在接收垂直滚动增量时通过弹簧加速并倾斜，指针悬停时平缓减速，且支持 1:1 横向拖拽与惯性甩动；上方与中间则包含品牌导语、实时总部时钟、四列导航、版权法律链接以及“暂停/继续”和“回到顶部”控制按钮。

- **旗舰产品落地页或设计工作室官网**：需要具有辨识度的超大字标排版作为页面落款。
- **配备总部时区与徽标提示的产品官网**：将四列链接（支持 `New`、`Hiring` 等徽标）与实时城市时钟（如 `Zurich · HH:mm`）结合在一起。
- **处于滚动页面中的页脚**：通过 `ApplyScrollDelta(deltaY)` 或滚轮事件将页面滚动动量耦合到词标跑马灯的速度与倾角上。

## 何时不用

- **需要内联邮件订阅表单或极简两行页脚**：请使用 [站点页脚（Site footer）](/arc/site-footer)，它提供带订阅框的 `Columns`、极简 `Minimal` 与超大渐隐拱形 `Logo` 变体。
- **紧邻页脚上方的行动号召**：请在页脚上方放置 [行动号召区块（CTA section）](/arc/cta-section)，让页脚专注承担站点导航与品牌收尾。
- **仅需展示客户或合作伙伴标志墙**：请使用 [标志跑马灯（Logo marquee）](/arc/logo-marquee)。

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

<FooterMarquee Wordmark="Northwind"
               Tagline="Operations software for teams that move physical things."
               Company="Northwind Labs"
               Location="@(new FooterMarqueeLocation("Zurich", "Europe/Zurich"))"
               BaseSpeed="68"
               HoverSpeedFactor="0.18"
               OnNavigate="@HandleFooterNavigate"
               OnBackToTop="@ScrollPageToTop" />
```

### 命令式 C# 用法

```csharp
var footer = new FooterMarquee
{
    Wordmark = "SOLSTICE",
    Tagline = "Design systems and runtime tools for calm desktop applications.",
    Company = "Solstice Systems",
    Location = new FooterMarqueeLocation("Tokyo", "Asia/Tokyo"),
    SeparatorText = " · ",
    BaseSpeed = 54,
    MaxSkewDegrees = 10,
    Columns =
    [
        new FooterMarqueeColumn("Platform",
        [
            new FooterMarqueeLink("Components", "/components"),
            new FooterMarqueeLink("Tokens", "/tokens", Badge: "New"),
        ]),
        new FooterMarqueeColumn("Studio",
        [
            new FooterMarqueeLink("Careers", "/careers", Badge: "Hiring"),
            new FooterMarqueeLink("Status", "https://status.solstice.example", IsExternal: true),
        ]),
    ],
    OnNavigate = e => Navigate(e.Link.Href, e.Section),
    OnBackToTop = () => ScrollToTop(),
};
```

## 示例

### 自定义品牌 · Solstice (Tokyo)

自定义 `Wordmark`、`Tagline`、`Company`、`Location`（`Asia/Tokyo` 实时时钟）、文本分隔符 `SeparatorText` 与巡航速度 `BaseSpeed`，并通过 `IsBackToTopVisible = false` 隐藏回到顶部按钮。

<Demo name="Custom brand · Solstice (Tokyo)" />

### 减弱动效

当 `MotionLevel`（或 `ArcThemeManager.MotionLevel`）设为 `Reduced` 或 `Off` 时，跑马灯带收敛为单一居中直立词标，停止所有空闲动画定时器并隐藏 `Pause` 按钮。

<Demo name="Reduced motion" />

### 窄容器布局

组件通过容器查询在窄容器内自动响应折叠（`860 px` / `560 px`），也可开启 `CompactLayout = true` 强制启用：品牌导语堆叠在双列链接网格上方，法律链接与工具按钮纵向排列，跑马灯带高度从 `172 px` 紧凑调整为 `108 px`。

<Demo name="Narrow container" />

## 结构与状态

### 结构组成

1. **品牌导语区**：凹边四角星标志、`Wordmark`、可选 `Tagline` 以及基于 `TimeZoneInfo` 刷新的实时城市时钟（`City · HH:mm`）与绿色状态圆点。
2. **多列导航区**：渲染 `Columns`（默认 `DefaultColumns` 提供 Product、Solutions、Resources、Company 四列），支持行内 `Badge` 徽标与外链斜向箭头。
3. **法律与工具栏**：显示 `© {Year} {Company}` 版权信息、`LegalLinks`（默认 Privacy、Terms、Security、Cookies）、`Pause` / `Resume` 开关（仅在 `Full` 动效下显示）以及 `Back to top` 按钮（受 `IsBackToTopVisible` 控制）。
4. **全宽动态词标带**：基于缓存 `TextLayout` 的零分配 `DrawingSurface`（60–120 Hz 绘制下零堆分配），支持随位移旋转的四角星分隔符（`0.008 rad/px`）或自定义 `SeparatorText`、1:1 拖拽与惯性甩动、滚轮联动与速度耦合倾斜。

### 动态参数与代码控制

- `BaseSpeed`（默认 `68.0` px/s）设定静止巡航速度；`HoverSpeedFactor`（默认 `0.18`）控制指针悬停时的减速倍率。
- `ScrollBoost`（默认 `1.8`）将鼠标滚轮和 `ApplyScrollDelta(deltaY)` 冲量转化为弹簧驱动的加速与水平倾斜（限制在 `±MaxSkewDegrees`，默认 `12°`）。
- `IsDraggable`（默认 `true`）启用 1:1 横向指针拖擦与动量甩动（最高 `3600 px/s`，以 `τ = 0.55 s` 指数衰减）。
- 调用 `TogglePause()` 可在播放与暂停之间切换 `IsPaused` 状态。

### 组合与外壳属性

`FooterMarquee` 支持 AwAUI 通用外壳属性：`Class` 将额外 Tailwind/Arc 工具类合并至根容器（`data-slot="arc-block-footer-marquee"`），`Rest` 透传其余未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **连续跑马灯带**：在 `Root.Clock` 帧循环上运行，自动关联祖先滚动容器并在离开视口时完全暂停帧循环；位移动画、速度耦合倾斜（`k = 220, c = 26`）、滚动加速度弹簧（`k = 180, c = 26`）、悬停减速（进入 `τ = 0.16s` / 离开 `0.22s`）与星标自转（`0.008 rad/px`）全部通过合成层执行，运动帧无重排与重绘。
- **减弱 / 关闭动效**：停止帧定时器（`IsAnimationLoopActive == false`），隐藏暂停开关，仅居中绘制一个静态直立词标。

## 无障碍与键盘

- **原生按钮交互**：导航链接、法律链接、暂停/继续开关与回到顶部按钮均渲染为 `<button type="button">`，具备完整聚焦与回车激活语义。
- **等宽时钟数字**：总部时钟使用 `tabular-nums`，避免分钟跳变引起文本抖动；在深浅色主题下保持清晰的 OKLCH 对比度。
- **地标扩展**：可通过 `Rest` 在根容器上补充 `role="contentinfo"` 或自定义 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 依次在导航链接、法律链接、暂停/继续按钮与回到顶部按钮之间移动焦点。 |
| `Enter` / `Space` | 触发当前聚焦链接、切换跑马灯巡航状态或触发 `OnBackToTop`。 |

## API 参考

`FooterMarquee` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Wordmark` | `string` | `"Northwind"` | 品牌导语与全宽动态跑马灯中重复展示的超大词标文本。 |
| `Tagline` | `string?` | `"Operations software for teams that move physical things."` | 显示在品牌名称下方的简短介绍文案。 |
| `Company` | `string` | `"Northwind Labs"` | 版权声明中展示的公司名称（`© {Year} {Company}`）。 |
| `Year` | `int?` | `null` | 可选版权年份；为 `null` 时使用 `DateTime.Now.Year`。 |
| `Location` | `FooterMarqueeLocation?` | `DefaultLocation` (`Zurich`, `Europe/Zurich`) | 总部城市与时区 ID，用于计算实时时钟；设为 `null` 可隐藏时钟。 |
| `Columns` | `IReadOnlyList<FooterMarqueeColumn>?` | `null` | 导航链接列集合；为 `null` 或空时回退为 `DefaultColumns`（4 列）。 |
| `LegalLinks` | `IReadOnlyList<FooterMarqueeLink>?` | `null` | 版权行旁边的法律链接集合；为 `null` 或空时使用 `DefaultLegalLinks`。 |
| `SeparatorText` | `string?` | `"✦"` | 重复词标之间的分隔符；`"✦"` 时渲染旋转四角星矢量路径。 |
| `BaseSpeed` | `double` | `68.0` | 静止状态下的基础巡航速度（px/s）。 |
| `HoverSpeedFactor` | `double` | `0.18` | 指针悬停在跑马灯带上方时的平滑减速倍率。 |
| `MaxSkewDegrees` | `double` | `12.0` | 速度耦合水平倾斜的最大角度（度）。 |
| `ScrollBoost` | `double` | `1.8` | 滚轮与 `ApplyScrollDelta(deltaY)` 冲量的加速增益（设为 `0` 禁用）。 |
| `IsDraggable` | `bool` | `true` | 是否启用 1:1 横向指针拖拽擦洗与惯性甩动。 |
| `IsBackToTopVisible` | `bool` | `true` | 控制是否显示 `Back to top` 工具按钮。 |
| `ShowTopBorder` | `bool` | `true` | 是否在页脚顶部显示分割边框。 |
| `CompactLayout` | `bool` | `false` | 启用窄容器布局：导语置于 2 列链接上方，跑马灯带高度降为 `108 px`。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的组件级动效强度覆盖，默认继承 `ArcThemeManager.MotionLevel`。 |
| `OnNavigate` | `Action<FooterMarqueeNavigateEventArgs>?` | `null` | 点击任意导航或法律链接时触发。 |
| `OnBackToTop` | `Action?` | `null` | 点击 `Back to top` 按钮时触发。 |
| `OnReady` | `Action<FooterMarquee>?` | `null` | 组件挂载完成时触发一次。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `IsPaused` | `bool` | `false` | 只读属性，表示跑马灯巡航当前是否处于暂停状态。 |

`FooterMarquee` 实例方法：`TogglePause()`、`ApplyScrollDelta(double deltaY)`。

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用持续词标漂移、滚动加速、倾斜弹簧、悬停减速与拖拽甩动。 |
| `Reduced` | `1` | 渲染静态居中的单个直立词标，零空闲定时器并隐藏暂停按钮。 |
| `Off` | `2` | 与 `Reduced` 相同的静态居中呈现，禁用全部动画定时器。 |

### `FooterMarqueeColumn` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 链接列顶部显示的分组标题。 |
| `Links` | `IReadOnlyList<FooterMarqueeLink>` | `—` | 该列中包含的导航链接列表。 |

### `FooterMarqueeLink` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 链接按钮显示的文本。 |
| `Href` | `string?` | `null` | 可选目标地址，将在 `FooterMarqueeNavigateEventArgs` 中透传。 |
| `Badge` | `string?` | `null` | 可选行内徽标文本（如 `"New"` 或 `"Hiring"`）。 |
| `IsExternal` | `bool` | `false` | 为 `true` 时在文本右侧追加外链斜向箭头图标。 |

### `FooterMarqueeLocation` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `City` | `string` | `—` | 实时时钟前缀城市名（如 `"Zurich"`）。 |
| `TimeZoneId` | `string` | `—` | 传入 `TimeZoneInfo.FindSystemTimeZoneById` 的系统或 IANA 时区标识。 |

### `FooterMarqueeNavigateEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Link` | `FooterMarqueeLink` | `—` | 被点击的 `FooterMarqueeLink` 实例。 |
| `Section` | `string` | `—` | 所属列标题，若来自底部法律栏则为 `"Legal"`。 |

## 相关组件

- [站点页眉（Site header）](/arc/site-header)：支持滚动变实心、滑动高亮指示、Mega 面板与窄屏抽屉的粘性顶部导航。
- [站点页脚（Site footer）](/arc/site-footer)：提供分栏订阅、极简两行及超大渐隐品牌拱形标志的营销页脚。
- [行动号召区块（CTA section）](/arc/cta-section)：以居中收尾、自动设置分栏或可折叠横幅呈现的行动号召。
- [邮件订阅（Newsletter signup）](/arc/newsletter-signup)：与期刊堆叠卡片联动的邮箱订阅区块，订阅后新期刊从下方落入顶部。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/FooterMarquee.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
