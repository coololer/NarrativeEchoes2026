# Week 10 复盘：正式化收尾与作品集准备（Day 64–70）

> 日期：2027-01-01（§6 于 2027-01-02 补充 Day 70 后续增量）
> 状态：**Day 70 完成**。P1–P9 已全部完成并验收；本周不新增玩法系统、不引入新包，目标是把正式场景收口到可展示状态，并产出作品集素材。
> 说明：Day 64–69 的代码、测试与场景改动在本复盘写入时仍在工作区（尚未 Commit，见 §5）；Day 70 新增 `docs/media/` 与本轮文档更新。**Day 70 后续又新增 34 例测试与 4 个脚本，当前仓库口径为 Runtime 151 / Editor 35 / Tests 65 个 `.cs` / 827 例，详见 §6。**

## 1. 本周结果总览

| 方向 | 结果 |
|---|---|
| 正式化收尾 | 正式命名第二轮（敌人与拾取物）、玩家可见文案统一、正式场景战斗入口与背包使用入口补齐 |
| 结局体验 | 新增 `EndingSummaryPanel` / `EndingSummaryCatalog` / `DuskCourtEndingUiBuilder`；`DuskCourtEndingStager` 增加 `EndingStageCompletedEvent` 与 `RestoreFollowCamera`；`WindowManager` 增加结局流程锁 |
| AI 终局感知 | `PromptBuilder` 支持结局变量白名单，`GameContextFormatter` 输出结局中文语义，`AIInputPresenter.CreateDialoguePromptBuilder` 接入；默认构建器仍不暴露结局变量 |
| 自动化测试 | EditMode **793 例**（Day 70 结束时；较 P9 基线 731 例新增 / 扩充 **62 例**，61 个测试文件 + 1 个公共支撑文件）。Day 70 后续新增 34 例至 **827 例**（64 个测试文件 + 1 个公共支撑），实际验收状态见 §6 |
| 构建配置 | `EditorBuildSettings`：`DuskCourt.unity` index 0 启用、`TestPlayground.unity` index 1 禁用；Build Profiles：`Windows Release`（DuskCourt）与 `Dev Sandbox`（仅 `TestPlayground.unity`）；Windows Release 已构建并实机验证 |
| 作品集素材 | `docs/media/`：8 张精选截图 + 9 张补充截图 + 技术架构图 + 约 2 分 12 秒实机演示视频 `08_demo.mp4` |
| 文档 | 更新 `README.md`，新增本复盘与 `docs/media/README.md`，修正 `Story_DuskCourt.md` §8、`SceneSeparation_FormalAndSandbox.md`、`Week9_Retro.md` 与 `AGENTS.md` 中明显过时的口径 |

## 2. Day 64–66：正式化收尾

### 2.1 正式命名第二轮

P9 验收时，正式场景仍沿用部分带 `Test` / `Slime` 的历史对象名，玩家可见文案也仍为「测试敌人」。本周通过构建器完成可重复执行的原地迁移，未手工编辑场景 YAML。

| 旧对象 / 文案 | 正式命名 | 玩家可见名 |
|---|---|---|
| `ManualTest_Enemy` | `Encounter_Enemy` | 遭遇战敌人 |
| `Enemy_Slime (1)` | `Enemy_Lumina` | Lumina |
| `Enemy_Slime (2)` | `Enemy_Lumina_Ult` | Lumina · Ultimate |
| 战斗界面「测试敌人」「选择测试敌人」 | 遭遇战敌人 / 选择遭遇战敌人 | 遭遇战敌人 |
| `TestItemKey` / `TestItemKey (1)` / 原南庭钥匙 | `Pickup_AncientKey_South` / `Pickup_AncientKey_Middle` / `Pickup_AncientKey_North` | 古旧钥匙 |
| `TestItemEncryptedLog` | `Pickup_EncryptedLog` | 加密日志 |

- `DuskCourtActorBuilder` 新增 `ApplyFormalEnemyNaming`（场景内迁移对象名、战斗入口显示名、`BattleInputPresenter` 默认敌人名与旧战斗文案替换）及 `EnsureEnemyBattleEntry`。
- `DuskCourtPickupBuilder` 新增 `ApplyFormalPickupNaming`，同步更新 `KeptKeyPickupNames` 等常量，并保留三把钥匙与加密日志的唯一性。
- `DuskCourtSceneBuilder` 增加叙事拾取物与根对象 `ItemId` 校验，防止重命名后漏配。
- 默认文案同步：`BattleInputPresenter._enemyDisplayName` 与 `BattleTriggerInteractable._enemyName` 改为「遭遇战敌人」。

### 2.2 正式场景入口补齐

- 修正正式场景的战斗入口（`Encounter_Enemy` 可交互并正确打开战斗面板）与背包消耗品使用入口（`InventoryUI` / 使用链路）。
- 正式场景保留的 `Enemy_Lumina` / `Enemy_Lumina_Ult` 为纯展示与阻挡对象，不挂交互；唯一战斗入口为 `Encounter_Enemy`。

## 3. Day 67–69：结局摘要与 AI 终局感知

### 3.1 结局摘要面板

| 新增 / 修改 | 职责 |
|---|---|
| `GameEvents.cs` 的 `EndingStageCompletedEvent` | `DuskCourtEndingStager` 在结局演出自然结束时发布一次，携带 `EndingId`；场景卸载或组件停用不发布 |
| `Runtime/UI/EndingSummaryCatalog.cs` | 只读目录：三个结局的中文标题与结语、当前 `GameContext` 已达成数量（0–3）与固定顺序名称列表；空上下文安全返回，不修改上下文 |
| `Runtime/UI/EndingSummaryPanel.cs` | 收到 `EndingReachedEvent` 立即经 `WindowManager` 锁定输入；等待匹配的 `EndingStageCompletedEvent` 后显示标题、结语、达成数量与名称；点击「继续探索」隐藏面板、恢复相机状态并解除流程锁；忽略不匹配 / 过期的完成事件 |
| `Runtime/UI/WindowManager.cs` | 新增 `_endingSummaryPanel`、`IsEndingSequenceActive`、`SetEndingSequenceActive`、`ShowEndingSummaryPanel`、`HideEndingSummaryPanel`；结局流程与摘要显示期间复用输入锁、拒绝背包 / 任务 / 存档快捷键与打开请求，ESC 不绕过 |
| `Runtime/UI/DuskCourtEndingStager.cs` | 演出结束时发布完成事件；记录并恢复 `CameraFollow` 的原始启用状态（`RestoreFollowCamera`），仅在首次停用前采样，避免覆盖玩家 / 场景状态 |
| `Editor/Presentation/DuskCourtEndingUiBuilder.cs` | 在 `WindowRoot` 最上层创建 / 复用默认隐藏的摘要面板，自动完成常驻组件与序列化引用接线 |

设计边界：摘要面板只读取**当前存档**的 `ending_*_reached`（x/3），不做跨存档图鉴或永久解锁统计，也不写入任何剧情变量。

### 3.2 AI 对话只读感知结局

- `PromptBuilder` 新增三个结局变量键常量与 `EndingStoryVariableKeys` 只读白名单（`ending_seal_reached` / `ending_restart_reached` / `ending_retell_reached`）。
- `GameContextFormatter` 对白名单内变量不再输出内部键名，而是输出「玩家已经达成的结局：封存核心 / 重启回声 / 共述回声」；未达成或值为 0 不输出。
- `AIInputPresenter.CreateDialoguePromptBuilder()` 使用结局白名单构造 `PromptBuilder` 并注入 `LLMDialogueService`；默认 `new PromptBuilder()` 仍不暴露结局变量（避免扩大只读上下文面）。
- 其余隔离边界不变：不发布 `DialogueClosedEvent`、不写任务 / 背包 / 属性 / 剧情变量。

### 3.3 测试增量（731 → 793，+62）

| 测试类 | 增量 | 覆盖重点 |
|---|---:|---|
| `EndingSummaryCatalogTests` | +20（新） | 三结局标题 / 结语、未知 ID 与空输入、达成数量与固定顺序名称、只读集合、不修改上下文 |
| `EndingSummaryPanelTests` | +17（新） | 结局事件即锁输入、等待演出完成后再显示、错误 / 过期完成事件隔离、摘要内容、继续探索与镜头恢复、停用解绑 |
| `WindowManagerEndingSummaryTests` | +6（新） | 结局流程锁、快捷键拦截、打开摘要前收起其他窗口、解锁恢复、空面板兼容沙盒 |
| `DuskCourtEndingStagerTests` | +8 | 完成事件只发一次且携带 ID、未知结局 / 提前推进不发布、停用不发布、`RestoreFollowCamera` 状态恢复与空安全 |
| `PromptBuilderTests` | +10 | 结局白名单恰好三键、三个结局中文输出、全达成 / 缺失 / 零值、隐藏未列入变量、默认不暴露、AI 服务接线 |
| `LLMDialogueServiceTests` | +1 | AI 对话构建器接入结局白名单后的服务层请求 |

P9 基线 731 → 793 例，61 个测试文件 + 1 个公共支撑 `LLMClientTestSupport.cs`，Day 69 结束时全绿。

## 4. Day 70：作品集素材与收尾

### 4.1 Step 1 · Dev Sandbox Build Profile 快速修复

- 问题：`Assets/Settings/Build Profiles/Dev Sandbox.asset` 的 `m_OverrideGlobalSceneList` 为 0 且 `m_Scenes` 为空，无法独立选择 `TestPlayground.unity`。
- 修复：通过 Unity `BuildProfile` API 设置 `overrideGlobalScenes = true`、`scenes = [TestPlayground.unity]` 并仅保存该资产；结果写入 `m_OverrideGlobalSceneList: 1` 与单条 `m_Scenes`（`m_enabled: 1` / `m_path: Assets/_Project/Scenes/TestPlayground.unity`）。
- `Windows Release.asset` 未改动，不触发重复构建；`EditorBuildSettings.asset` 维持 P9 的 `DuskCourt` index 0 启用、`TestPlayground` index 1 禁用。

### 4.2 Step 2 · 文档与遗留信息收尾

- `README.md`：更新当前进度、793 例测试与 62 例增量、目录计数（Runtime 149 / Editor 34 / Tests 62；以上为 Day 70 结束时口径，后续增量见 §6）、正式场景入口与构建 Profiles、作品集素材章节、已知限制与后续路线；移除旧的「演示截图 / GIF（预留）」占位。
- 新增本文件与 `docs/media/README.md`；修正 `Story_DuskCourt.md` §8「结局尾声面板未做」、`SceneSeparation_FormalAndSandbox.md` 的构建配置状态、`Week9_Retro.md` 的尾项说明，并在 `AGENTS.md` 记录 Week 10 阶段。

### 4.3 Step 3 · 真实素材采集

全部游戏画面来自 **Windows Release** 构建（1920×1080 全屏，Mono + D3D12），通过 Windows 原生键鼠输入实际游玩采集，不使用编辑器模拟或后期拼装 UI。

**素材清单（`docs/media/`）**

| 文件 | 类别 | 内容 |
|---|---|---|
| `01_cover.png` | 01 封面 | 启动画面 + 标题、定位与「793 项 EditMode 自动化测试全绿」 |
| `02_scene_courtyard.png` | 02 场景 | 正式场景庭院开场 |
| `03_narrative_editor.png` | 03 叙事 | Unity 编辑器 GraphView：`NG_DuskCourt_Endings` 全景 |
| `04_ai_dialogue.png` | 04 AI | 本地 Ollama `qwen2.5:7b` 真实回复 |
| `05_battle.png` | 05 Gameplay | 遭遇战玩家回合（玩家 HP 64/100、敌方 26/80） |
| `05_inventory.png` | 05 Gameplay | 背包 5 件物品与古旧钥匙详情 |
| `06_ending_choice.png` | 06 剧情 | 回响核心四选项（封存 / 重启 / 共述 / 暂且离开） |
| `06_ending_summary.png` | 06 剧情 | 共述回声摘要面板，当前存档结局 3/3 |
| `07_architecture.png` | 07 架构 | Runtime / Editor / Tests 分层架构图（程序化绘制） |
| `08_demo.mp4` | 08 演示 | 约 132 秒，1920×1080 / 15 fps / H.264 / yuv420p / faststart |
| `extra/`（9 张） | 补充 | 角色近景、回响核心、`NG_Ruins_Guard`、AI 降级、任务、存档、证词对话、封存 1/3、重启 2/3 |

**演示视频结构**：封面卡（约 2.6s）→ 守门者对话（12.9s）→ 拾取钥匙与证词（11.8s）→ AI 提问（8.2s）→ 真实 AI 回复（3.3s，截取回复到达后画面）→ 回合制战斗（18.6s）→ 背包与任务（9.5s）→ 读档（8.5s）→ 三结局与摘要（53.7s）→ 片尾卡（3.2s），带章节字幕与淡入淡出。

**真实 AI 说明**：本机 Ollama `qwen2.5:7b` 生成速度约 1 token/s。默认 `timeoutSeconds: 30` 下演示会走超时降级；为采集真实回复，临时将构建目录 `llm_config.json` 调整为 `timeoutSeconds: 120`、`maxTokens: 80`，回复约 85 秒返回。采集结束后已按 md5 还原配置与存档（仅保留原 `slot_01.json`，探针槽位已删除），构建目录未做其他改动。

### 4.4 实机验证记录（Day 70 采集过程观察）

- 读档 `slot_01` → 与守门者对话并选择选项 → 拾取钥匙 / 加密日志 → 听四份证词 → 与 `NPC_Zhuo` 进行真实 AI 对话 → 触发并完成遭遇战 → 打开背包 / 任务 → 读取存档 → 与核心交互完成封存、重启、共述三种结局。
- 三种结局均触发对应结局演出并弹出摘要面板，面板计数依次显示 1/3、2/3、3/3；点击「继续探索」后恢复移动与镜头跟随（日志出现 `[DuskCourtEndingStager] 完成结局演出` 与 `RestoreFollowCamera` 路径）。
- 真实 Ollama 回复可读且包含情绪 / 好感变化展示；30 秒超时配置下确认走本地降级回复。
- 本轮不重复执行完整回归测试或重新构建：Step 1 仅影响 `Dev Sandbox`，`Windows Release` 未改动。

## 5. 遗留与技术债

1. **工作区待提交**：Day 64–69 的代码、测试、场景与构建配置改动，以及 Day 70 文档与 `docs/media/` 尚未 Commit；Codely 本地依赖 4 项（`Packages/manifest.json`、`Packages/packages-lock.json`、`ProjectSettings/PackageManagerSettings.asset`、`.codelyignore`）与 14 个音频导入覆盖 `.meta` 按原约定不纳入提交。
2. **沙盒瘦身**：`TestPlayground.unity` 仍保留 `EchoCourtVisuals` / `DuskCourtStage` 等正式演出对象。
3. **小遗留**：`Player.prefab` 的 `CameraTarget/eye` 仍有启用的非触发 `BoxCollider`；`DuskCourtEndingStager._roseCrowns/_sageCrowns` 为空数组；`DuskCourtAssetFactory` 仍有 1 处 `JsonUtility` 读取图集数据待改 Newtonsoft；`DuskCourtSceneBuilder.cs` 行数偏高可拆前置检查类。
4. **LLM 体验**：本机 `qwen2.5:7b` 在 CPU 推理下较慢，默认 30 秒超时适合作降级演示，真实回复演示建议临时提高超时；AI 对话仍仅感知结局变量，没有按结局定制的专属台词 / 后续任务。
5. **测试与平台**：Play Mode 仍无自动化；多轮真实模型回归无自动化；`StreamingAssets` 跨平台读取仍是设计草案；`Core` / `LLM` 子程序集拆分暂缓。

## 6. Day 70 后续增量（2027-01-02 补充，当前口径 827 例）

> 本节记录 Day 70 首轮复盘（793 例口径）之后的增量改动；README 与 `docs/media/README.md` 中的当前计数以本节为准。

### 6.1 计数变化

| 项 | Day 70 结束时 | 当前（Day 70 后续） | 变化 |
|---|---:|---:|---|
| Runtime 脚本 | 149 | **151** | +2（`DialogueEmotionText.cs`、`ItemTagText.cs`） |
| Editor 脚本 | 34 | **35** | +1（`NarrativeGraphLayout.cs`，`NarrativeGraph` 10 → 11） |
| Tests `.cs` | 62（61 个测试文件 + 1 个支撑） | **65**（64 个测试文件 + 1 个支撑） | +3 个测试文件 |
| EditMode 测试 | 793 | **827** | +34 例 |
| ScriptableObject 资产 | 20 | 20 | 不变 |

### 6.2 改动摘要

1. **UI 细节修复（+24 例）**：AI 情绪枚举中文化（`DialogueEmotionText`，AI 回复上方可选显示玩家上一句提问）、任务奖励显示中文物品名（`QuestManager.GetRewardDisplayName` 复用 `ItemData.DisplayName`，未登记回退 `ItemId`）、背包详情标签中文化（`ItemTagText`）、存档槽位选中态改金底深字（对比度 ≥ 4.5:1，未选中 / 损坏语义不变）。对应 `DialogueEmotionTextTests` 7 例、`InventoryUITests` 12 例、`QuestUITests` +1、`SaveSlotViewTests` +4，并重拍受影响的 4 张截图。
2. **GraphView 优化（+10 例）**：`NarrativeNodeView` 节点卡片定宽 240–320（默认 280），长文本换行 + 截断摘要 + Tooltip 全文；新增 `NarrativeGraphLayout` 拓扑分层自动排布（回边忽略、纯环兜底、同层纵向错开并居中）；`NarrativeGraphView` / `NarrativeGraphWindow` 新增「适应视图」（约 80% 视口）与「自动排布」（确认提示、支持 Ctrl+Z、不自动保存，需手动点「保存叙事图」）；`NarrativeGraphLayoutTests` 10 例覆盖分层间距、分支 / 合并 / Choice、回边 / 纯环、尺寸回退与两张真实叙事图（11 / 46 节点）无重叠。未改变 `NarrativeGraphData` / `NG_*.asset` 序列化格式与运行时行为；两份 `NG_*.asset` 仅写入自动排布后的 `NodePositions`。按新布局重拍 `03_narrative_editor.png`（1824×908）与 `extra/03_narrative_overview.png`（1704×851），均为窗口客户区截图、不含任务栏。
3. **作品集素材与脚本**：新增 `scripts/media/generate_portfolio_images.py` 重绘 `07_architecture.png`（按 Runtime 151 / Editor 35 / Tests 65 文件 827 例口径）并生成三结局横拼图 `06_endings_triptych.png`（1920×720，含自动测宽换行、缺字检查与 ink bbox 边界断言）；新增 `scripts/media/compress_media.py` 将 19 张 PNG 压为 WebP（最大宽 1600px / quality 84，28.10 MB → 1.66 MB，-94.1%，原 PNG 保留）。README 首屏改为内联图文展示：内联展示图使用 `docs/media/webp/` 压缩版，点击图片打开 PNG 原图；并预留演示视频内联播放器注释位。
4. **文档同步**：README 与 `docs/media/README.md` 更新为 827 例 / Runtime 151 / Editor 35 / Tests 65；移除两张叙事编辑器截图的「待重拍 / 拍重」标记；修正目录树中 `LLM/ # 28 → 29` 与 `NarrativeGraph/ # 10 → 11`。

### 6.3 827 例的实际验收状态

- **793 例基线**：已在 Unity Test Runner（EditMode）复跑全绿。
- **新增 34 例**（UI 细节 24 例 + `NarrativeGraphLayoutTests` 10 例）：已通过 Unity 6.3 编辑器脚本编译（刷新后无 `error CS`）与 `python scripts/ci/static_checks.py`（3 项通过）；截至本节写入时**尚未在 Test Runner 中完成全量复跑**，因此 README 只记录「827 例（793 例基线已在 Test Runner 复跑全绿，Day 70 后续新增 34 例）」，不宣称 827 例已全绿。全量复跑后请以 Test Runner 实际结果更新本节与 README。
