---
title: "站点页眉"
summary: "滚动时转为实心背景的粘性网站顶栏，配备平滑滑动的激活指示器、弹性 Mega 菜单面板与响应式折叠抽屉。"
---

<Demo name="Site header" />

## 何时使用

`SiteHeader` 是营销官网、产品主页与文档门户的顶部导航栏。它将品牌标志与主次操作按钮结合 `Mega`、`Simple`、`Centered` 三种桌面端变体、带迟滞阈值的滚动实心背景切换、弹簧滑动的悬停/激活指示器、带 `16:10` 特色卡片的弹性 Mega 面板，以及面向窄屏的折叠手风琴抽屉。

- **包含多产品线的官网**：使用 `SiteHeaderVariant.Mega`，带子链接 `Links` 的导航项悬停或点击即可展开双列网格与可选 `SiteHeaderFeature` 特色卡片，普通项则直接作为导航链接。
- **文档站或开发者门户**：使用 `SiteHeaderVariant.Simple`，呈现扁平的一级链接、滑动悬停胶囊与当前条目底部的强调色下划线。
- **链接精简的居中胶囊顶栏**：使用 `SiteHeaderVariant.Centered`，通过三栏网格在中央胶囊中以凸起药丸标示当前所在页面。
- **窄容器或移动端视图**：当容器宽度低于 `CollapseBelow`（默认 `760 px`）或显式设置 `CompactLayout = true` 时，桌面链接行与次要按钮折叠为 `40 × 40` 菜单切换按钮，点击展开浮于页面上方的可折叠菜单抽屉与半透明遮罩。

## 何时不用

- **应用工作区内部导航**：在工具视图间切换时请使用 [侧边栏（Sidebar）](/arc/sidebar) 或 [标签页（Tabs）](/arc/tabs)。
- **带面包屑与局部筛选器的页面标题栏**：请使用 [页头（Page header）](/arc/page-header)。
- **单个命令或账户弹出菜单**：请使用 [下拉菜单（Dropdown menu）](/arc/dropdown-menu)。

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

<SiteHeader Variant="SiteHeaderVariant.Mega"
            BrandName="Arc"
            InitialCurrent="product"
            PrimaryActionLabel="Get Arc"
            SecondaryActionLabel="Sign in"
            OnNavigate="@HandleHeaderNavigate"
            OnCurrentChange="@HandleSectionChanged" />
```

### 命令式 C# 用法

```csharp
var header = new SiteHeader
{
    Variant = SiteHeaderVariant.Mega,
    BrandName = "Studio",
    Items =
    [
        new SiteHeaderItem(
            "guides",
            "Guides",
            Links:
            [
                new SiteHeaderLink("Quick start", "Install and theme in five minutes", ArcIcons.BookOpen, "/guides/start"),
                new SiteHeaderLink("Motion", "Springs, curves, and reduced motion", ArcIcons.Sparkles, "/guides/motion"),
            ],
            Feature: new SiteHeaderFeature("What's new in 2.4", "Headers, footers, and hero sections.", "/changelog")),
        new SiteHeaderItem("pricing", "Pricing", "/pricing"),
    ],
    OnNavigate = e => Navigate(e.Href ?? e.Label, e.Kind),
};
```

## 示例

### Simple · 自定义品牌与链接

`SiteHeaderVariant.Simple` 渲染扁平的一级链接（不显示 Mega 下拉箭头），结合滑动悬停胶囊与位于 `InitialCurrent` 项下方的强调色指示线。

<Demo name="Simple · Custom brand & links" />

### 导航事件

监听 `OnNavigate` 即可接收 `SiteHeaderNavigateEventArgs`（含 `Label`、`Href`、`Section` 与 `SiteHeaderNavigationKind`），统一处理品牌点击、导航项、面板子链接、特色卡片及主次操作按钮。

<Demo name="Events" />

### 窄容器布局

当容器宽度低于 `CollapseBelow`（默认 `760 px`）时自动切换为窄容器布局，也可设置 `CompactLayout = true` 强制启用：顶部链接折叠为 `40 × 40` 菜单按钮（`aria-label` 在 `"Open menu"` 与 `"Close menu"` 间切换），展开包含手风琴分组与等宽操作按钮的移动抽屉。

<Demo name="Narrow container" />

## 结构与状态

### 变体形态（`SiteHeaderVariant`）

| `SiteHeaderVariant` | 顶栏与菜单形态 |
| --- | --- |
| `Mega` | 左侧品牌，带下拉箭头的导航项可展开浮于页面上方的弹簧高度 Mega 面板与可选特色卡片，右侧放置操作按钮。 |
| `Simple` | 左侧品牌，扁平导航链接搭配滑动悬停胶囊与 `2 px` 激活底线，右侧放置操作按钮。 |
| `Centered` | 三栏网格将链接置于居中药丸胶囊容器内，当前项以凸起白底药丸标示。 |

### 滚动迟滞切换（`IsSticky`、`Scroller` 与 `UpdateScrollOffset`）

当 `IsSticky = true` 时，顶栏会自动吸顶（`sticky top-0`）并监听最近的祖先滚动容器（或通过 `Scroller` 显式指定的 `ScrollController`），也可在自定义滚动宿主中手动调用 `UpdateScrollOffset(scrollY)` 控制透明态与实心态切换：

- 当 `scrollY > ScrollThreshold`（默认 `8.0`）时转为实心态（`IsScrolled == true`，呈现 `bg-background`、底边框及可选 `shadow-resting`）。
- 仅当 `scrollY <= ScrollThreshold * 0.5` 时才恢复透明态，避免临界位置闪烁；当 Mega 面板或移动端抽屉打开时顶栏同样保持实心。

### Mega 面板悬停意图与编程控制

- 鼠标悬停带 `Links` 的导航项时经过 `70 ms` 延迟打开浮层面板（不推开页面正文）；在相邻触发项间移动会以 `36 px` 方向性交叉淡入立即切换内容，来回抖动时从当前位置平滑折返而不闪烁。
- 指针离开顶栏与面板后延迟 `180 ms` 收起；点击触发按钮立即切换开合，点击面板外部或按 `Escape` 也会关闭。
- 支持通过 `OpenPanel(value)`、`ClosePanel()`、`ToggleMenu()`、`CloseMenu()` 与 `SetCurrent(value)` 从代码控制，并可读取 `Current`、`OpenItemValue`、`IsMenuOpen` 与 `IsScrolled`。

### 组合与外壳属性

`SiteHeader` 支持 AwAUI 通用钩子：`Class` 将额外 Tailwind/Arc 工具类合并到根容器（`data-slot="arc-block-site-header"`），`Rest` 透传未匹配属性。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **悬停与激活指示器**：悬停胶囊通过 `SiteMotion.Glide` 平滑跟随指针位置（`Snappy` 透明度淡入淡出），当前激活指示线或居中胶囊通过 `SiteMotion.Morph` 在选项之间滑动。
- **Mega 面板弹簧**：面板打开、切换高度和收起分别使用 `SiteMotion.Grow` 与 `SiteMotion.Shrink` 驱动高度，内容切换伴随 `36 px` 水平滑动（`SiteMotion.Slide`），特色卡片封面在悬停时轻微放大至 `scale(1.03)`。
- **减弱 / 关闭动效**：在 `Reduced` 或 `Off` 模式下，指示器、面板与移动端抽屉均直接完成状态切换，不运行弹簧插值。

## 无障碍与键盘

- **ARIA 属性**：Mega 面板触发按钮维护 `aria-expanded`（`"true"` / `"false"`），当前激活项带有 `aria-current="page"`，移动端菜单切换按钮同步更新 `aria-label`（`"Open menu"` / `"Close menu"`）与 `aria-expanded`。
- **原生按钮元素**：品牌入口、所有链接、面板子项、特色卡片与 CTA 按钮均渲染为 `<button type="button">`，保障键盘聚焦与激活语义。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在品牌按钮、导航触发器、操作按钮以及已展开的面板链接或抽屉行之间移动焦点。 |
| `ArrowLeft` / `ArrowRight` | 在顶级导航触发器之间循环移动焦点；若 Mega 面板已打开，同步切换至对应面板或收起。 |
| `ArrowDown` / `ArrowUp` / `Home` / `End` | 在导航项上按 `ArrowDown` 打开面板并聚焦首项；在面板内上下跳转，从首项按 `ArrowUp` 收起面板并归还焦点。 |
| `Enter` / `Space` | 激活聚焦链接或操作按钮，切换 Mega 面板，或在移动抽屉中展开/收起分组。 |
| `Escape` | 关闭当前打开的 Mega 面板或移动端菜单抽屉，并将焦点归还触发按钮。 |

## API 参考

`SiteHeader` 的公开属性、方法与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Variant` | `SiteHeaderVariant` | `Mega` | 桌面端导航变体：`Mega`、`Simple` 或 `Centered`。 |
| `BrandName` | `string` | `"Arc"` | 显示在 `22 × 22` Arc 拱形标志旁的品牌名称。 |
| `BrandHref` | `string?` | `null` | 点击品牌按钮时传入 `SiteHeaderNavigateEventArgs` 的可选链接地址。 |
| `Items` | `IReadOnlyList<SiteHeaderItem>?` | `null` | 一级导航项集合；为 `null` 时使用 `DefaultItems`（Product、Resources、Pricing、Customers）。 |
| `InitialCurrent` | `string?` | `null` | 挂载时应用的初始当前项 `Value`（为 `null` 时内部默认选中 `"product"`）。 |
| `PrimaryActionLabel` | `string` | `"Get Arc"` | 右侧主行动按钮文案。 |
| `PrimaryActionHref` | `string?` | `null` | 主行动按钮的可选目标地址。 |
| `IsPrimaryActionVisible` | `bool` | `true` | 控制是否显示右侧主行动按钮。 |
| `SecondaryActionLabel` | `string` | `"Sign in"` | 次要操作按钮文案（宽屏顶栏与移动抽屉均展示）。 |
| `SecondaryActionHref` | `string?` | `null` | 次要操作按钮的可选目标地址。 |
| `IsSecondaryActionVisible` | `bool` | `true` | 控制是否显示次要操作按钮。 |
| `IsSticky` | `bool` | `true` | 使顶栏粘性吸顶（`sticky top-0`）并自动跟随最近滚动容器切换实心背景。 |
| `Scroller` | `ScrollController?` | `null` | 当滚动容器不是顶栏祖先时，可显式指定要监听的 `ScrollController`。 |
| `ScrollThreshold` | `double` | `8.0` | 触发实心背景的滚动偏移阈值（px），带 `0.5×` 回落迟滞。 |
| `CompactLayout` | `bool` | `false` | 无视容器宽度，强制将导航栏折叠为菜单切换按钮及手风琴移动抽屉。 |
| `CollapseBelow` | `double` | `760.0` | 容器宽度低于该阈值时自动折叠为移动抽屉；设为 `0` 关闭自动折叠。 |
| `ShowShadowWhenSolid` | `bool` | `true` | 顶栏转为实心状态时是否附加 `shadow-resting` 阴影。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的组件级动效强度覆盖，默认继承 `ArcThemeManager.MotionLevel`。 |
| `PrimaryCta` | `string?` | `null` | 兼容旧版别名，非空时覆盖 `PrimaryActionLabel`。 |
| `OnNavigate` | `Action<SiteHeaderNavigateEventArgs>?` | `null` | 点击品牌、导航项、面板链接、特色卡片或操作按钮时触发。 |
| `OnCurrentChange` | `Action<string?>?` | `null` | 通过 `SetCurrent()` 或点击导航项更新 `Current` 时触发。 |
| `OnReady` | `Action<SiteHeader>?` | `null` | 组件挂载完成时触发，便于获取实例调用 `UpdateScrollOffset()`。 |
| `Class` | `string?` | `null` | 合并到组件根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `Current` | `string?` | `"product"` | 只读属性，返回当前激活导航项的 `Value`。 |
| `OpenItemValue` | `string?` | `null` | 只读属性，返回当前展开 Mega 面板对应的导航项 `Value`。 |
| `IsMenuOpen` | `bool` | `false` | 只读属性，指示 `CompactLayout` 移动端抽屉是否处于打开状态。 |
| `IsScrolled` | `bool` | `false` | 只读属性，反映顶栏当前是否处于滚动实心状态。 |

`SiteHeader` 实例与静态方法：`UpdateScrollOffset(double scrollY)`、`SetCurrent(string? value)`、`OpenPanel(string value)`、`ClosePanel()`、`ToggleMenu()`、`CloseMenu()`、`CreateExampleItems(bool includeFacade = true)`。

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用悬停/激活指示器滑动、面板高度弹簧及横向面切换动画。 |
| `Reduced` | `1` | 立即切换指示器、面板与移动抽屉状态，不运行弹簧插值。 |
| `Off` | `2` | 禁用全部动效定时器，所有布局变化瞬时完成。 |

### `SiteHeaderFeature` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Mega 面板右侧特色卡片中展示的标题。 |
| `Description` | `string` | `—` | 特色卡片标题下方的简短介绍文字。 |
| `Href` | `string?` | `null` | 点击特色卡片时传入 `OnNavigate` 的可选链接地址。 |
| `ShowFacadeArtwork` | `bool` | `true` | 是否在特色卡片顶部绘制 `16:10` 比例的 `SiteArtwork.PaintFacade` 预览图。 |

### `SiteHeaderItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 导航项稳定标识，用于 `Current`、`OpenItemValue` 与 `Section`。 |
| `Label` | `string` | `—` | 一级导航按钮显示的文本。 |
| `Href` | `string?` | `null` | 无子面板时点击导航项附带的可选目标 URL。 |
| `Links` | `IReadOnlyList<SiteHeaderLink>?` | `null` | `Mega` 面板及移动端抽屉分组内展示的子链接列表。 |
| `Feature` | `SiteHeaderFeature?` | `null` | `Mega` 面板右侧可选展示的特色突出卡片。 |

### `SiteHeaderLink` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 子菜单项的主标题文本。 |
| `Description` | `string` | `—` | Mega 面板中主标题下方的单行功能说明。 |
| `Icon` | `SvgDocument?` | `null` | 可选 SVG 图标；为 `null` 时默认显示 `ArcIcons.Sparkles`。 |
| `Href` | `string?` | `null` | 点击子菜单项时随 `SiteHeaderNavigateEventArgs` 传出的链接地址。 |

### `SiteHeaderNavigateEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 被点击的品牌、链接、特色卡片或行动按钮文本。 |
| `Href` | `string?` | `null` | 关联的目标链接地址（如有）。 |
| `Section` | `string?` | `null` | 导航项、面板链接与特色卡片所属的一级 `Value`，品牌与行动按钮为 `null`。 |
| `Kind` | `SiteHeaderNavigationKind` | `—` | 触发导航的目标类型（`Item`、`PanelLink`、`Feature`、`Brand`、`PrimaryAction` 或 `SecondaryAction`）。 |

### `SiteHeaderNavigationKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Item` | `0` | 点击了无子面板的一级扁平导航项。 |
| `PanelLink` | `1` | 点击了 Mega 面板或移动端抽屉中的子链接。 |
| `Feature` | `2` | 点击了 Mega 面板右侧的特色卡片。 |
| `Brand` | `3` | 点击了左侧品牌标志与名称按钮。 |
| `PrimaryAction` | `4` | 点击了右侧主行动按钮。 |
| `SecondaryAction` | `5` | 点击了次要操作按钮（如 `"Sign in"`）。 |

### `SiteHeaderVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Mega` | `0` | 左侧品牌、带弹性 Mega 面板与滑动指示器的导航项，右侧为操作按钮。 |
| `Simple` | `1` | 左侧品牌、扁平导航链接搭配滑动悬停胶囊与激活下划线，右侧为操作按钮。 |
| `Centered` | `2` | 三栏居中网格，导航置于中央胶囊容器内并使用变形高亮药丸。 |

## 相关组件

- [站点页脚（Site footer）](/arc/site-footer)：提供分栏订阅、极简两行及超大渐隐品牌拱形标志的营销页脚。
- [行动号召区块（CTA section）](/arc/cta-section)：以居中收尾、自动设置分栏或可折叠横幅呈现的行动号召。
- [邮件订阅（Newsletter signup）](/arc/newsletter-signup)：与期刊堆叠卡片联动的邮箱订阅区块，订阅后新期刊从下方落入顶部。
- [跑马灯页脚（Footer marquee）](/arc/footer-marquee)：带有全宽动态词标跑马灯的编辑风格页脚，支持滚动加速、悬停减速与拖拽甩动。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteHeader.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`
