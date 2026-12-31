# Gallery 浏览器版

在同一个目录下放置 `AwA.Arc` 和 `AwAUI`，命令从 `AwA.Arc` 根目录执行。浏览器和 WebGL 桥接代码直接取自旁边的 AwAUI 源码。目录布局不同时可给 `dotnet publish` 加上 `-p:AwAUIRoot=/path/to/AwAUI/`，请保留结尾的目录分隔符。其他 AwAUI 包沿用仓库的版本管理。

## 构建和组装

Release 使用 NetWasm.Sdk 0.18.1 的 `Oz`。发布时关闭已知实参特化和分支前缀复制，忽略强制内联提示，合并相似函数，以减少大型分包里同一段逻辑的副本。保留循环内部的常规内联、向量化和数组批量操作。各项均可用 MSBuild 属性单独覆盖，例如 `-p:NetWasmManagedKnownArgumentSpecialization=Enabled`。

仅 Office 分包的 Release 构建选用 SDK 内置的 `NetWasm` 垃圾回收器，以缩短 Spreadsheet 连续滚动时的停顿。测试中 Wasm 线性内存峰值从约 35 MiB 增至 56 MiB。若更看重内存占用，可在发布时传入 `-p:NetWasmGarbageCollector=Compact`。其他分包沿用 SDK 默认设置。

### 联调同级 AwAUI 仓库

如果也修改了 AwAUI.UI 或 AwAUI.Render，普通发布会继续用仓库锁定的 NuGet 版本。下面的命令把这两个库及 UI 依赖的 AwAUI.Css、AwAUI.Diagnostics 一起打进独立的本地包目录，再用它们编译 Gallery。这样即使两个发布版本之间更改了内部选择器接口或诊断协议，联调时也使用同一份源码。传入尚不存在的输出目录。省略分包名时生成全部七个分包。

```bash
bash tools/gallery-web/build-local.sh artifacts/gallery-local
# 只构建录屏对应的 Blocks 分包
bash tools/gallery-web/build-local.sh artifacts/gallery-blocks Blocks
```

可用环境变量 `AWAUI_ROOT` 指定 AwAUI 源码位置。其余 AwAUI 依赖使用该仓库声明的基础版本，需能从本机缓存或已配置的包源还原。命令只对本次构建传入版本和包源，不修改仓库默认依赖，也不会上传包。站点位于输出目录的 `site/`，只需在本机挂载此子目录。

### 沿用仓库锁定版本

先按需更新路由索引。它来自 `GalleryCatalog` 及两种语言的文档，包含页面标识、所属分包和 Markdown 相对路径。组装站点已内嵌已知路径和短链接的分包信息。未匹配的短链接别名和阅读模式会请求完整索引。阅读模式并行请求索引、脚本和样式，同一页已经请求过的索引可以复用。新增组件、调整分包、目录或标题后请重新生成，并提交 `agentdocs/gallery-index.json`。

```bash
dotnet run --project tools/AwA.Arc.AgentDocs -- --gallery-index-only
dotnet test tests/AwA.Arc.Tests --filter FullyQualifiedName~GalleryIndexTests
```

同一工作目录中的各个分包使用相同的中间目录，请依次发布。若只调试 Agent Run 及跨包导航，可以只生成 Core 和 Blocks。

```bash
set -e
out="$(mktemp -d)"
for bundle in Core Ai Blocks Editor Markdown Studio Office; do
    dotnet publish samples/AwA.Arc.Gallery.NetWasm -c Release \
        -p:ArcGalleryBundle="$bundle" -p:NetWasmPublishTarget=browser \
        -o "$out/$bundle"
done
node tools/gallery-web/stage.mjs "$out" artifacts/gallery-site --brotli
```

组装工具要求目标目录为空，并可生成 Brotli 副本。省略 `--brotli` 可加快本地构建。启用后，仅 Wasm 使用 16 MiB 的 Brotli 窗口（`lgwin=24`），以少量额外的解压内存换取更小的传输体积。站点只保存一份文档和共享资源，SDK 的入口、Wasm、清单和适配器分别放入 `bundles/<name>/`。

浏览器版把 Geist、Geist Mono、Silkscreen、VT323 和 Noto Sans 放在共享目录中，桌面和 NuGet 项目仍然内嵌字体。组装时把 8 个原始 TTF 文件合并成一个带内容哈希的静态文件，在入口 HTML 中记录每个字体的起止位置。交互页面在加载运行时的同时请求这份文件，只读文档无需下载。中文字体仍按需单独加载，许可文件保存在 `Assets/Fonts/`。

Markdown 演示中的数学公式依赖原生 RaTeX 排版库。浏览器沿用 LaTeX 源文显示，跳过原生插件和它专用的 KaTeX 字体。桌面构建和普通 NuGet 包保留插件和字体。

## 站点配置

- 将站点目录挂在 `/arc/` 下。将 `/arc` 和类似 `/arc/blocks/agent-run` 的页面路径回退到 `index.html`。缺失的静态文件应返回 404，避免把 HTML 当成 Wasm、JS 或 Markdown。
- 为 `.wasm` 返回 `application/wasm`，为 `.mjs` 返回 `text/javascript`。客户端接受 Brotli 时可返回对应的 `.br` 文件，保留原始 MIME 类型，并发送 `Content-Encoding: br` 和 `Vary: Accept-Encoding`。
- 一次发布完整站点。对名称固定的入口、清单、索引、Wasm 和适配器使用带 ETag 的重新验证，防止新旧文件混用。带内容哈希的静态资源可以长期缓存。例如可为 `Assets/Fonts/gallery-*.bin` 设置 `Content-Type: application/octet-stream` 和 `Cache-Control: public, max-age=31536000, immutable`，并像 Wasm 一样启用 Brotli。
- 同一分包内的历史导航复用已打开的应用。跨分包走普通页面导航，使旧适配器与页面的模块缓存具有相同生命周期。

在交互环境下，形如 `/arc/blocks/agent-run` 的完整路径可以确定所属分包。入口 HTML 先检查当前环境是否支持异常处理和 SIMD，通过后立即导入对应的 SDK 入口，与 `main.mjs` 并行加载。两处导入会复用同一个模块。组装时把短链接和目录的对应关系写入 HTML，只有未匹配的别名才需查询完整索引。阅读模式和不支持所需特性的会话跳过预加载。阅读模式获取正文的同时构建目录，搜索时只更新可见性发生变化的条目。

组装工具会检查 SDK 公开入口的请求列表。识别成功时，页面尽早并行请求目标分包、所需字体和当前文档，SDK 从同一批请求读取结果。入口结构不匹配时保留 SDK 默认行为。运行时、适配器和部署清单列出的文件保持原样。

Studio 分包的首次滚动会集中分配绘图缓冲区，延后回收可能让分配触发的同步回收落在绘制帧内，因此保留 SDK 的原有调度。其余分包检测到已验证的 NetWasm 0.18.1 模块时，组装工具会为页面会话添加限定范围的 import map。宿主的空闲回收在滚动、拖拽或按键结束后等待 125 ms，再重新请求空闲时段。连续输入时每个请求最多主动延后 850 ms。浏览器本身仍决定空闲回调何时执行。这样能减少短手势中途的长帧，长时间操作时线性内存峰值可能略高。按分配量触发的回收和静默回收仍由 NetWasm 负责。

映射只作用于已校验文件摘要的页面工厂。浏览器不支持 import map、SDK 模块变化或直接使用未组装的发布目录时，保留原调度方式。运行 `node tools/gallery-web/idle-scheduler.test.mjs` 可检查连续输入、拖动、悬停和计时器边界。

Wasm 和中文字体的预加载地址携带基于内容摘要的 `?v=` 参数。请保留查询参数作为缓存键，并按原有文件路径返回静态文件。浏览器可在同一构建的跨分包回访中复用响应。文件内容变化时摘要随之改变。未启用缓存或服务器要求重新验证时，仍可正常加载。

复测回访时，在同一浏览器配置和站点下按 Agent Run → Spreadsheet → Agent Run → Spreadsheet 的顺序访问。保持浏览器缓存开启，检查后两次请求实际传输的字节数。无痕窗口、临时测试上下文和缓存容量限制可能使较大的 Wasm 再次下载。

同一分包内选择组件或使用前进后退时，浏览器会提前请求当前文档。初次打开页面时读取文档和初始化渲染器可以并行。正文到达前显示标题和加载状态，避免挂载两次示例。文档缺失或等待超过 1.2 秒时先显示内置示例。超过这个时间才到达的正文仍会更新页面，可能改变示例位置。

## 预览动画

浏览器版通过 `AwA.Arc.PauseOffscreenDemos` 暂停已接入的屏外演示。示例全部离开视口后停止自身的动画计时器，滚回时从当前状态继续。只要还有一部分可见，就会继续播放。真实音频、外部输入和多实例共用的状态时钟各自维持同步。桌面应用和普通组件库默认关闭此开关。

验证时可在 Training Run 页面滚到参数表，等待滚动结束，再滚回预览。手动暂停的播放控件应保持暂停。部分页面在文档末尾也有动画，需要确认视口里的内容再核对空闲帧数。

## 浏览器验证

`/arc/agent-run` 应直接打开 Blocks。打开开发者工具的网络面板，首次访问只应看到一份 Wasm。使用 `?reader=1&lang=zh-CN` 可直接阅读中文文档，无需启动交互示例。当前环境无法运行 Wasm 异常处理或 SIMD 时自动进入阅读模式。若 WebGL 上下文创建失败，宿主会尝试软件渲染。支持 `failIfMajorPerformanceCaveat` 的 AwAUI.Rhi.WebGL 实现还能在绑定画布前拒绝性能严重受限的上下文。排查时可用 `?renderer=webgl` 或 `?renderer=software` 指定后端。

浏览器测试依赖可选的 Playwright。在已安装 Playwright 及 Chromium 的目录中运行以下命令，或将 `smoke.mjs` 复制到该目录。用 `ARC_GALLERY_BROWSER` 指定 Edge 可执行文件也可以。测试覆盖短链接、前进后退、分包切换、受限环境、移动端、语言切换和普通网络错误。还会直接打开四个数据展示页和 CRM 联系人页，检查数字格式化是否影响启动。

在没有区域数据库的运行时中复测图表、金额和单元格格式时，可在仓库根目录运行以下命令。

```bash
DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 dotnet test tests/AwA.Arc.BlocksAndMobile.Tests
DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 dotnet test tests/AwA.Arc.Spreadsheet.Tests
```

用以下命令检查已组装的站点。

```bash
ARC_GALLERY_URL=http://127.0.0.1:5080/arc/ node tools/gallery-web/smoke.mjs
```
