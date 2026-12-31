# Gallery 的 AI 组件对照记录

2026 年 12 月 30 日，范围为 Explorer → Special → AI 的 51 个组件。基准是 [Arc 组件目录](https://uiarc.dev/components)中可操作的公开示例。涉及模拟数据、默认选项、容器断点和动效节奏时，以页面实际呈现为准。遇到不同版本并存的组件，保留各自的预览布局。

## 怎么看

在仓库根目录运行以下命令，打开图中对应的智能表单。已在运行的 Gallery 如果提示布局常量无法热重载，请退出后重新运行。

```sh
dotnet run --project samples/AwA.Arc.Gallery.Desktop -- --page smart-form-fill
```

- 在主预览里先看自动演示，再用 **Try sample** 换样本。点高亮文本或对应字段，核对电话和地址。试一下编辑、确认、撤销和保存。文本、控件宽度和表单列数随可用空间调整。
- 切到 **Code** 查看当前示例的 `.awaui` 或 C#。在 Playground 试各个选项，再切到窄屏、全屏和深色检查。动画在 Full、Reduced、Off 下分别检查，注意自动播放、手动操作及组件移出可视区时的行为。
- 本地对照页：`artifacts/ai-audit/review/index.html`，默认打开智能表单。在 macOS 上可以运行 `open artifacts/ai-audit/review/index.html`。页面支持搜索组件、并排对照、拖动分界线和查看原尺寸图片。选择「交互后」可检查确认电话、展开菜单、失败重试等场景，左右方向键可切换组件。
- 「动画回放」提供 51 段本地原生渲染的无声视频，使用手动时钟和每秒 24 帧。可以调速，按 `,` 或 `.` 逐帧查看。不是官网录像，也不代表实际设备的帧率。对照页及其截图和回放仅存放在本机 `artifacts/`，不随源码分发。

## 覆盖与限制

- 表中 **v2** 的 33 项和 **v1** 的 15 项可直接对照。分别检查 390、1380、1670 像素宽的浅色窗口，以及 1380 像素宽的深色窗口。192 对主预览在采样状态下的外框布局宽高相同。另取 48 对操作或状态切换后的画面，按各自记录的尺寸，外框宽高差均不超过 1 像素。浏览器截图会把小数像素向上取整；使用完整内嵌页时，另计两侧各 1 像素边框。外框一致不表示内部像素一致。
- **文档** 的 3 项仅能依据已公开的说明和本机的 .NET 参考示例检查。页面与内嵌预览在核对时均返回 404，表中保留原地址以便将来复验。这三项没有官网实测截图。
- 逐项审查主预览，另对 181 个示例、51 份默认 Playground 及 548 种单项设置做渲染检查。三组采样的内容宽度为浅色 304、655 像素和深色 599 像素，每组 780 项。Full、Reduced 和 Off 分别对 51 个主预览做时钟巡检。每次只改变一个选项。未穷举多个选项的全部组合。动画抽样区分初态、中间态和结束状态，不保证任意时刻逐像素或逐帧重合。
- 图像生成、图片揭示、草图与积木中的图片使用独立制作的 9 个 WebP 文件。见[素材和生成提示](../samples/AwA.Arc.Gallery/Assets/Ai/README.md)。默认预览用 [Inter 4.1](https://github.com/rsms/inter/releases/tag/v4.1) 的 Regular 和 Medium 字体，见[字体许可](../samples/AwA.Arc.Gallery/Assets/Fonts/Inter/LICENSE.txt)。原生文本栅格、部分图标和插图与浏览器不同。Tone tuner、Reply draft 和 TL;DR 的示例文案有差异，Live visitors 的访客数、位置及时间也可能不同。
- 默认示例在本地模拟服务响应、错误与恢复，听写和朗读只演示视觉及交互状态。测试不使用麦克风、真实服务密钥、付费接口或生产账户。

## 可重复的操作检查

| 操作 | 预期结果 |
| --- | --- |
| Smart form fill：在 Maya 样本中确认电话，移入地址再移出 | 地址提示消失后恢复 `Phone checked. 1 left to review.`。用键盘确认地址，焦点回到地址输入框；撤销时恢复原先的值。 |
| Tool call：展开 GitHub、重试 PostgreSQL，等待 Slack 授权 | 内容宽 599 像素时，GitHub 展开区高 276 像素，组高 520 像素。失败标签更新为成功，授权与拒绝均可结束本轮。 |
| Enrich column：首次运行后重试 Retool，再打开编辑器 | 五行完成。焦点落在提示词，Esc 取消并回焦；Ctrl 或 ⌘ 加 Enter 保存并重新运行。 |
| Agent handoff：选 Unavailable，要求转人工后展开或收起摘要 | 桌面样本摘要从 200 像素收起到 96 像素，重试后连接人工客服。 |
| Image reveal：检查自动演示的生成、解码、失败和重试 | 先按步消除彩色噪点，再分块显示清晰图像。Reduced 保持同一噪点图案并整图淡入。失败预览降饱和，重试仍用彩色原图。 |

## 逐项复查

组件名指向 Gallery 示例代码。版本列链接到对应的 Arc 页面。

| 组件 | 对照 | 重点复查 |
| --- | --- | --- |
| [任务状态 · AgentStatus](../samples/AwA.Arc.Gallery/Demos/Components/AgentStatusDemo.cs) | [v2](https://uiarc.dev/components/agent-status) | 状态胶囊展开为步骤面板，查看运行时间、暂停、审批和失败重试。 |
| [工具调用 · ToolCall](../samples/AwA.Arc.Gallery/Demos/Components/ToolCallDemo.cs) | [v2](https://uiarc.dev/components/tool-call) | 展开输入与结构化输出，失败后重试并确认授权，观察分组折叠。 |
| [执行计划 · AgentPlan](../samples/AwA.Arc.Gallery/Demos/Components/AgentPlanDemo.cs) | [v2](https://uiarc.dev/components/agent-plan) | 新增和调整步骤，批准后进入执行，处理暂停、失败与完成。 |
| [运行时间线 · AgentTimeline](../samples/AwA.Arc.Gallery/Demos/Components/AgentTimelineDemo.cs) | [v2](https://uiarc.dev/components/agent-timeline) | 查看并行任务、交接标记和时间游标，切换倍速并定位跨度。 |
| [上下文窗口 · ContextWindow](../samples/AwA.Arc.Gallery/Demos/Components/ContextWindowDemo.cs) | [v2](https://uiarc.dev/components/context-window) | 添加对话和附件，检查分区、用量滚动和压缩后的格子重排。 |
| [推理过程 · ReasoningBlock](../samples/AwA.Arc.Gallery/Demos/Components/ReasoningBlockDemo.cs) | [v1](https://uiarc.dev/components/reasoning-block?version=1) | 切换流式输出、中断和已完成的样例，展开或收起分段内容。 |
| [引用来源 · SourceCards](../samples/AwA.Arc.Gallery/Demos/Components/SourceCardsDemo.cs) | [v2](https://uiarc.dev/components/source-cards) | 搜索占位、卡片到达和逐词回答，点击引用定位对应来源。 |
| [模型卡片 · ModelCard](../samples/AwA.Arc.Gallery/Demos/Components/ModelCardDemo.cs) | [v2](https://uiarc.dev/components/model-card) | 切换模型和对比视图，检查价格、指标和基准条形图。 |
| [工作流 · AiWorkflow](../samples/AwA.Arc.Gallery/Demos/Components/AiWorkflowDemo.cs) | [v2](https://uiarc.dev/components/ai-workflow) | 观察各步骤依次执行与分支流动，检查演示的失败和重试路径。 |
| [代码建议 · CodeSuggestion](../samples/AwA.Arc.Gallery/Demos/Components/CodeSuggestionDemo.cs) | [v2](https://uiarc.dev/components/code-suggestion) | 查看行内修改与差异的逐步出现，接受或拒绝建议。 |
| [行内补全 · GhostText](../samples/AwA.Arc.Gallery/Demos/Components/GhostTextDemo.cs) | [v1](https://uiarc.dev/components/ghost-text?version=1) | 输入后显示补全文字，切换候选并用键盘接受或关闭。 |
| [图像生成 · ImageGeneration](../samples/AwA.Arc.Gallery/Demos/Components/ImageGenerationDemo.cs) | [v2](https://uiarc.dev/components/image-generation) | 检查进度、画幅、逐张揭示，以及停止后单独重试。图片为本地生成素材。 |
| [听写输入 · DictationButton](../samples/AwA.Arc.Gallery/Demos/Components/DictationButtonDemo.cs) | [v2](https://uiarc.dev/components/dictation-button) | 模拟允许或阻止麦克风，观察波形、临时词纠错、确认和取消。 |
| [语音朗读 · SpeechPlayer](../samples/AwA.Arc.Gallery/Demos/Components/SpeechPlayerDemo.cs) | [v1](https://uiarc.dev/components/speech-player?version=1) | 逐词跟随航班通知，拖动进度、切换声音和速度。只有视觉模拟。 |
| [会议摘要 · MeetingSummary](../samples/AwA.Arc.Gallery/Demos/Components/MeetingSummaryDemo.cs) | [v1](https://uiarc.dev/components/meeting-summary?version=1) | 时间戳展开单条引用，勾选行动项，模拟发送并重新生成。 |
| [回复草稿 · ReplyDraft](../samples/AwA.Arc.Gallery/Demos/Components/ReplyDraftDemo.cs) | [v1](https://uiarc.dev/components/reply-draft?version=1) | 切换意图、语气和长度，观察文字重写，尝试重新生成和插入。 |
| [转人工 · AgentHandoff](../samples/AwA.Arc.Gallery/Demos/Components/AgentHandoffDemo.cs) | [v1](https://uiarc.dev/components/agent-handoff?version=1) | 在助手与人工之间切换，检查转接摘要的展开、收起、取消与失败重试。 |
| [隐私遮盖 · PiiRedaction](../samples/AwA.Arc.Gallery/Demos/Components/PiiRedactionDemo.cs) | [v2](https://uiarc.dev/components/pii-redaction) | 识别敏感字段并显示遮盖范围，复查选区、切换原文和处理结果。 |
| [回答反馈 · ResponseFeedback](../samples/AwA.Arc.Gallery/Demos/Components/ResponseFeedbackDemo.cs) | [v2](https://uiarc.dev/components/response-feedback) | 点踩展开原因，选择后提交，再试点赞和状态切换。 |
| [模型费用 · LlmCostCalculator](../samples/AwA.Arc.Gallery/Demos/Components/LlmCostCalculatorDemo.cs) | [v2](https://uiarc.dev/components/llm-cost-calculator) | 切换工作负载和缓存设置，检查滑块、数字、排序及横向滚动。 |
| [服务密钥 · ProviderKeys](../samples/AwA.Arc.Gallery/Demos/Components/ProviderKeysDemo.cs) | [v2](https://uiarc.dev/components/provider-keys) | 展开输入、取消、显示和隐藏示例值，检查测试与移除状态。使用模拟数据。 |
| [生成统计 · GenerationStats](../samples/AwA.Arc.Gallery/Demos/Components/GenerationStatsDemo.cs) | [v2](https://uiarc.dev/components/generation-stats) | 观察流式计数、采样速度图和费用，展开详情，缩窄卡片检查读数和按钮布局。 |
| [消息翻译 · AiTranslate](../samples/AwA.Arc.Gallery/Demos/Components/AiTranslateDemo.cs) | [v2](https://uiarc.dev/components/ai-translate) | 选取语言，切换原文和译文，查看加载、逐段替换与重试。 |
| [摘要切换 · TldrToggle](../samples/AwA.Arc.Gallery/Demos/Components/TldrToggleDemo.cs) | [v1](https://uiarc.dev/components/tldr-toggle?version=1) | 切换全文、摘要、要点，调整长度并重新生成，观察内容区变高或变矮。 |
| [连接应用 · ConnectorSetup](../samples/AwA.Arc.Gallery/Demos/Components/ConnectorSetupDemo.cs) | [v2](https://uiarc.dev/components/connector-setup) | 模拟连接步骤和进度，搜索应用，用 Esc 清除或关闭。 |
| [智能表单 · SmartFormFill](../samples/AwA.Arc.Gallery/Demos/Components/SmartFormFillDemo.cs) | [v1](https://uiarc.dev/components/smart-form-fill?version=1) | 轮换联系人样本，观察文本高亮和逐项填入，确认电话与地址，再撤销或保存。 |
| [补全数据列 · EnrichColumn](../samples/AwA.Arc.Gallery/Demos/Components/EnrichColumnDemo.cs) | [v2](https://uiarc.dev/components/enrich-column) | 运行补全并重试失败行，检查编辑器焦点、Esc 取消、Ctrl 或 ⌘ 加 Enter 保存重跑。 |
| [工单分流 · TicketRouter](../samples/AwA.Arc.Gallery/Demos/Components/TicketRouterDemo.cs) | [v2](https://uiarc.dev/components/ticket-router) | 逐步展示分类、置信度和去向，检查路由结果与人工复核。 |
| [数据问答 · AskYourData](../samples/AwA.Arc.Gallery/Demos/Components/AskYourDataDemo.cs) | [v2](https://uiarc.dev/components/ask-your-data) | 查看模拟查询，切换柱图、折线与表格，展开 SQL 和复制操作。 |
| [协作光标 · AgentCursor](../samples/AwA.Arc.Gallery/Demos/Components/AgentCursorDemo.cs) | [v2](https://uiarc.dev/components/agent-cursor) | 跟踪光标移动、选择、改写、插入和纠错，检查接管、接受与撤销。 |
| [服务状态 · ProviderStatus](../samples/AwA.Arc.Gallery/Demos/Components/ProviderStatusDemo.cs) | [v2](https://uiarc.dev/components/provider-status) | 刷新数据，展开服务行，移到历史记录查看各时段状态。 |
| [训练进度 · TrainingRun](../samples/AwA.Arc.Gallery/Demos/Components/TrainingRunDemo.cs) | [v2](https://uiarc.dev/components/training-run) | 观察实时曲线和事件，暂停后继续，再切换到显存不足的失败样例。 |
| [设计转代码 · DesignToCode](../samples/AwA.Arc.Gallery/Demos/Components/DesignToCodeDemo.cs) | [文档](https://uiarc.dev/components/design-to-code) | 按区域定位代码，检查键盘导航、逐行输出和交互预览的月付年付切换。 |
| [命令面板 · AiCommandPalette](../samples/AwA.Arc.Gallery/Demos/Components/AiCommandPaletteDemo.cs) | [v2](https://uiarc.dev/components/ai-command) | 检索和选择命令，观察建议、结果与返回路径，检查键盘操作。 |
| [起始提示 · StarterPrompts](../samples/AwA.Arc.Gallery/Demos/Components/StarterPromptsDemo.cs) | [v1](https://uiarc.dev/components/starter-prompts?version=1) | 按类别筛选、换一组，再选取示例填入输入区。 |
| [AI 吉祥物 · AiMascot](../samples/AwA.Arc.Gallery/Demos/Components/AiMascotDemo.cs) | [v2](https://uiarc.dev/components/ai-mascot) | 观察自动轮换、眼神跟随、点按响应和状态过渡，窄屏用两行切换。 |
| [图片揭示 · ImageReveal](../samples/AwA.Arc.Gallery/Demos/Components/ImageRevealDemo.cs) | [v1](https://uiarc.dev/components/image-reveal?version=1) | 观察排队、逐步去噪、分块解码、完成扫光和失败重试。图片为本地生成素材。 |
| [AI 星光 · AiSpark](../samples/AwA.Arc.Gallery/Demos/Components/AiSparkDemo.cs) | [v1](https://uiarc.dev/components/ai-spark?version=1) | 切换五种状态，检查光点和轮廓变化、播放控制及窄屏排列。 |
| [草图转图 · SketchToImage](../samples/AwA.Arc.Gallery/Demos/Components/SketchToImageDemo.cs) | [文档](https://uiarc.dev/components/sketch-to-image) | 观察绘制、铺色、细化和完成，拖动对比线，试自由绘制。 |
| [积木动画 · BuildingBlocks](../samples/AwA.Arc.Gallery/Demos/Components/BuildingBlocksDemo.cs) | [文档](https://uiarc.dev/components/building-blocks) | 检查积木逐个运动、组合、循环和重播，切换尺寸及动效模式。 |
| [像素吉祥物 · PixelMascot](../samples/AwA.Arc.Gallery/Demos/Components/PixelMascotDemo.cs) | [v1](https://uiarc.dev/components/pixel-mascot?version=1) | 观察像素姿态的帧变化，切换自动和固定状态，检查双排指示器。 |
| [幽灵吉祥物 · GhostMascot](../samples/AwA.Arc.Gallery/Demos/Components/GhostMascotDemo.cs) | [v1](https://uiarc.dev/components/ghost-mascot?version=1) | 观察漂浮和状态切换，检查指针响应以及双排状态栏。 |
| [立方体吉祥物 · CubeMascot](../samples/AwA.Arc.Gallery/Demos/Components/CubeMascotDemo.cs) | [v1](https://uiarc.dev/components/cube-mascot?version=1) | 观察旋转和面部投影、视线跟随、点击反馈与状态混合。 |
| [语气调整 · ToneTuner](../samples/AwA.Arc.Gallery/Demos/Components/ToneTunerDemo.cs) | [v1](https://uiarc.dev/components/tone-tuner?version=1) | 拖动正式度和详略，切换语气，检查改写过渡、总词数和改动词数。 |
| [升级提示 · UpgradePrompt](../samples/AwA.Arc.Gallery/Demos/Components/UpgradePromptDemo.cs) | [v2](https://uiarc.dev/components/upgrade-prompt) | 切换月付与年付，查看金额和额度，模拟升级、失败与完成。 |
| [邀请卡 · ReferralCard](../samples/AwA.Arc.Gallery/Demos/Components/ReferralCardDemo.cs) | [v2](https://uiarc.dev/components/referral-card) | 查看进度和奖励，复制邀请链接或模拟邀请，检查反馈和重试。 |
| [试用横幅 · TrialBanner](../samples/AwA.Arc.Gallery/Demos/Components/TrialBannerDemo.cs) | [v2](https://uiarc.dev/components/trial-banner) | 切换剩余天数与过期状态，查看横幅、卡片和胶囊之间的切换。 |
| [工作区切换 · TeamSwitcher](../samples/AwA.Arc.Gallery/Demos/Components/TeamSwitcherDemo.cs) | [v2](https://uiarc.dev/components/team-switcher) | 搜索工作区并用方向键选择，查看切换进度、选中反馈及菜单。 |
| [实时访客 · LiveVisitors](../samples/AwA.Arc.Gallery/Demos/Components/LiveVisitorsDemo.cs) | [v2](https://uiarc.dev/components/live-visitors) | 观察地图访客脉冲、转化标记、地区标签和实时计数。 |
| [动态通知 · SocialProofToast](../samples/AwA.Arc.Gallery/Demos/Components/SocialProofToastDemo.cs) | [v2](https://uiarc.dev/components/social-proof-toast) | 查看通知入场、堆叠和退出，移入或移出时检查暂停与继续。 |
| [安装示例 · InstallSnippet](../samples/AwA.Arc.Gallery/Demos/Components/InstallSnippetDemo.cs) | [v2](https://uiarc.dev/components/install-snippet) | 切换框架和包管理器，生成模拟密钥，检查代码更新及横向滚动。 |

## 回归测试

```sh
dotnet test tests/AwA.Arc.Tests -f net11.0 --filter 'FullyQualifiedName~GalleryAiPreviewTests'
dotnet test tests/AwA.Arc.Special.Tests -f net11.0
```

测试覆盖目录映射、中英文文档链接、代码示例、布局边界、指针与键盘交互、动画时钟及卸载后的清理。做视觉修改时仍需在相同窗口宽度下核对官网对应的状态。
