# Narrative Echoes《叙事回响》

一款数据驱动分支叙事 + LLM 动态对话的单人 RPG 原型，定位为 **Unity 客户端开发（Gameplay + AI 方向）作品集项目**。玩家作为提灯人进入「暮色回声庭」，收集三把钥匙、聆听四段证词，并在北端回响核心前回答：**封存**、**重启**，还是**共述**。

- 引擎：Unity 6.3 LTS（**6000.3.28f1**）+ URP 17.3.0
- 当前进度：**P1–P9 全部完成并验收（2027-01-01）**，Day 64–70 完成作品集收尾：正式命名第二轮、结局摘要面板与 AI 对话对结局变量的只读感知，Windows Release 已实机走通三结局与真实 Ollama 对话；**Day 70 完成作品集素材整理**（8 张精选截图、9 张补充截图、技术架构图与约 2 分 12 秒实机演示视频，收录于 [docs/media/](docs/media/)，记录见 [docs/Week10_Retro.md](docs/Week10_Retro.md)）
- 自动化测试：**827 例 EditMode 测试**（64 个测试文件 + 1 个公共支撑文件；793 例基线已在 Test Runner 复跑全绿，Day 70 后续新增 34 例）
- Day 70 后续增量：4 处 UI 细节修复（AI 情绪枚举中文化、任务奖励显示中文物品名、背包详情标签中文化、存档槽位选中态金底深字对比度 ≥ 4.5:1）；GraphView 节点卡片定宽 240–320（默认 280）+ 长文本换行与 Tooltip，新增「适应视图」与「自动排布」（可 Ctrl+Z 撤销、不自动保存）；架构图与三结局横拼图由 `scripts/media/generate_portfolio_images.py` 自动生成（运行时从仓库实测统计并做文字边界断言）。详见下方「P1–P8 阶段进度」

<a href="docs/media/01_cover.png"><img src="docs/media/webp/01_cover.webp" width="100%" alt="《叙事回响》项目封面"></a>

## 作品集实机展示

全部截图与演示视频均来自 **Windows Release 构建**的真实运行画面（1920×1080，Mono + D3D12）；叙事编辑器截图来自 Unity 6.3 编辑器真实窗口。页面内联展示使用 [docs/media/webp/](docs/media/webp/) 压缩版（最大宽 1600px，19 张图合计约 1.66 MB）；**点击任意图片可打开 `docs/media/` 下的 PNG 原图**，完整清单与拍摄说明见 [docs/media/README.md](docs/media/README.md)。

**▶ 演示视频：[08_demo.mp4](docs/media/08_demo.mp4)**（约 2 分 12 秒 · 1920×1080 · 15 fps · 约 25.8 MB）

> 视频章节：封面卡 → 守门者对话与选项 → 探索拾取与证词 → AI 动态对话 → 回合制遭遇战 → 背包 / 任务 → 读档与恢复 → 封存 / 重启 / 共述三结局与结局摘要 → 片尾。当前仓库内视频为 **15 fps / 约 25.8 MB**，GitHub 不能直接内联播放仓库内的视频文件（点击链接为下载，体验一般）；推荐后续上传 B 站 / YouTube，或在 GitHub Issue / PR 评论区拖入视频取得 `user-attachments` 直链后，替换为下方注释预留的内联播放器。

<!--
视频内联播放器预留位：推荐将 08_demo.mp4 上传 B 站 / YouTube，或拖入 GitHub Issue / PR 评论区取得 user-attachments 直链后，把下面一行取消注释并替换 https://example.com/replace-with-video-url 为真实外链。
当前仓库内 docs/media/08_demo.mp4：约 132 秒 / 15 fps / 约 25.8 MB / 1920×1080 / H.264 + faststart（直接点击为下载，避免面试官直接点下载体验不佳）。
[![《叙事回响》实机演示视频封面](docs/media/webp/01_cover.webp)](https://example.com/replace-with-video-url)
-->

<table>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/media/02_scene_courtyard.png"><img src="docs/media/webp/02_scene_courtyard.webp" width="100%" alt="正式场景《暮色回声庭》"></a><br/>
      <b>正式场景《暮色回声庭》</b><br/>
      URP 17 灯光与呼吸光效 · Windows Release 实机画面
    </td>
    <td width="50%" valign="top">
      <a href="docs/media/03_narrative_editor.png"><img src="docs/media/webp/03_narrative_editor.webp" width="100%" alt="GraphView 可视化叙事编辑器"></a><br/>
      <b>GraphView 可视化叙事编辑器</b><br/>
      多态 Condition / Action · 自动排布与适应视图
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/media/04_ai_dialogue.png"><img src="docs/media/webp/04_ai_dialogue.webp" width="100%" alt="LLM 动态对话"></a><br/>
      <b>LLM 动态对话</b><br/>
      Ollama <code>qwen2.5:7b</code> 实时回复 · 旁路只读不写状态
    </td>
    <td width="50%" valign="top">
      <a href="docs/media/05_battle.png"><img src="docs/media/webp/05_battle.webp" width="100%" alt="回合制遭遇战"></a><br/>
      <b>回合制遭遇战</b><br/>
      完整 RPG 闭环 · 背包 / 任务 / 存档 / 三结局
    </td>
  </tr>
</table>

**三结局色温对比**（左 → 右：封存核心 1/3 → 重启回声 2/3 → 共述回声 3/3，1920×720）

<a href="docs/media/06_endings_triptych.png"><img src="docs/media/webp/06_endings_triptych.webp" width="100%" alt="三结局色温对比：封存核心 1/3、重启回声 2/3、共述回声 3/3"></a>

<table>
  <tr>
    <td width="50%" valign="top">
      <a href="docs/media/05_inventory.png"><img src="docs/media/webp/05_inventory.webp" width="100%" alt="20 格跨格堆叠背包"></a><br/>
      <b>20 格跨格堆叠背包</b><br/>
      物品详情、消耗品与任务道具 · 统一深色 + 金色 UI
    </td>
    <td width="50%" valign="top">
      <a href="docs/media/extra/05_save.png"><img src="docs/media/webp/extra/05_save.webp" width="100%" alt="三槽位两阶段读档"></a><br/>
      <b>三槽位两阶段读档</b><br/>
      JSON 存档 + .bak 兜底 · 选中态金底深字对比度 ≥ 4.5:1
    </td>
  </tr>
</table>

**技术架构**（1920×1080：表现层 / UI → Core → 逻辑层 → 数据层 + 工具链，右列 LLM 旁路与安全边界）

<a href="docs/media/07_architecture.png"><img src="docs/media/webp/07_architecture.webp" width="100%" alt="《叙事回响》技术架构图"></a>

<details>
<summary><b>完整素材清单（docs/media/ 10 张图 + extra/ 9 张补充截图 + 演示视频）</b></summary>

以下链接均指向 PNG 原图（页面内联展示使用 `docs/media/webp/` 压缩版，原图全部保留）。

| 类别 | 素材 | 展示内容 |
|---|---|---|
| 01 项目封面 | [01_cover.png](docs/media/01_cover.png) | `DuskCourt` 主视觉 + 项目定位与测试规模 |
| 02 场景展示 | [02_scene_courtyard.png](docs/media/02_scene_courtyard.png) | 正式场景暮色回声庭庭院开场、环境与角色 |
| 03 叙事系统 | [03_narrative_editor.png](docs/media/03_narrative_editor.png) | GraphView 叙事编辑器 `NG_DuskCourt_Endings` 自动排布 + 适应视图全景 |
| 04 AI 系统 | [04_ai_dialogue.png](docs/media/04_ai_dialogue.png) | 本地 Ollama `qwen2.5:7b` 实时生成的中文对话回复 |
| 05 Gameplay | [05_battle.png](docs/media/05_battle.png) | 回合制遭遇战（玩家回合、双方 HP 与战斗操作区） |
| 05 Gameplay | [05_inventory.png](docs/media/05_inventory.png) | 背包 5 件物品与古旧钥匙详情 |
| 06 剧情表现 | [06_endings_triptych.png](docs/media/06_endings_triptych.png) | 三结局横拼图：封存核心 1/3 · 重启回声 2/3 · 共述回声 3/3（1920×720） |
| 06 剧情表现 | [06_ending_choice.png](docs/media/06_ending_choice.png) | 回响核心的四项选择（封存 / 重启 / 共述 / 暂且离开） |
| 06 剧情表现 | [06_ending_summary.png](docs/media/06_ending_summary.png) | 共述回声结局摘要面板（标题、结语、当前存档结局 3/3） |
| 07 技术架构 | [07_architecture.png](docs/media/07_architecture.png) | 表现层 / UI → Core → 逻辑层（Runtime 151 脚本）→ 数据层 + 工具链（Editor 35 / Tests 65 文件 827 例），右列 LLM 旁路与安全边界；1920×1080 |
| 08 项目演示 | [08_demo.mp4](docs/media/08_demo.mp4) | 约 2 分 12 秒实机演示：守门者对话 → 探索拾取与证词 → AI 动态对话 → 战斗 → 背包 / 任务 → 读档与三结局 |

补充截图（9 张，位于 [docs/media/extra/](docs/media/extra/)）：

- [02_scene_characters.png](docs/media/extra/02_scene_characters.png)：正式场景角色近景（中庭 NPC 与庭院环境）
- [02_scene_core.png](docs/media/extra/02_scene_core.png)：北端回响核心外观
- [03_narrative_overview.png](docs/media/extra/03_narrative_overview.png)：`NG_Ruins_Guard` 叙事图（自动排布 + 适应视图）
- [04_ai_fallback.png](docs/media/extra/04_ai_fallback.png)：AI 超时 / 不可用时的本地降级回复
- [05_quest.png](docs/media/extra/05_quest.png)：任务面板（「回声失声」详情与进度）
- [05_save.png](docs/media/extra/05_save.png)：三槽位存档界面
- [06_testimony_dialogue.png](docs/media/extra/06_testimony_dialogue.png)：留声灯证词对话画面
- [06_ending_seal_1of3.png](docs/media/extra/06_ending_seal_1of3.png)：封存核心结局摘要（当前存档 1/3）
- [06_ending_restart_2of3.png](docs/media/extra/06_ending_restart_2of3.png)：重启回声结局摘要（当前存档 2/3）

</details>

> **非商业作品集声明**：本项目仅用于个人非商业作品集展示。代码与文档采用 [MIT License](LICENSE)；第三方美术、音频、模型与字体资源不属于 MIT 许可范围，来源、授权状态与再分发边界见 [docs/THIRD_PARTY_ASSETS.md](docs/THIRD_PARTY_ASSETS.md)。

## 核心亮点

| 亮点 | 说明 |
|---|---|
| **数据驱动分支叙事运行时** | `Runtime/Narrative/`（34 个脚本、9 个动作）。节点为 `Start / Dialogue / Choice / Condition / Event / Jump / End`，条件与动作通过 `[SerializeReference]` 多态序列化；状态访问统一经 `GameContext`。当前 6 份 `NG_*.asset` 跑通五幕主线与三结局（`ending_seal` / `ending_restart` / `ending_retell`），设定见 [docs/Story_DuskCourt.md](docs/Story_DuskCourt.md)。 |
| **GraphView 可视化叙事编辑器** | `Editor/NarrativeGraph/`（11 个脚本）。在 Unity 中可视化编辑叙事图：创建节点、拖动、连线、属性编辑、搜索、校验与保存；节点卡片定宽换行与 Tooltip 全文、工具栏「适应视图」与「自动排布」（拓扑分层、可 Undo、不自动保存）；Unity 6.3 的 GraphView API 已完成预研与落地（P6 验收 12 项达成）。 |
| **LLM 动态对话与安全边界** | `Runtime/LLM/`（29 个脚本）：`HttpClient` + 超时 + `CancellationToken` + 请求代次取消、`response_format: json_object` 结构化输出（`useJsonMode` 可关闭以兼容旧服务）、只读上下文注入（属性 / 背包 / 任务目标进度 / 剧情变量白名单过滤与中文状态 / 历史）、每 NPC 6 轮记忆（助手历史默认写标准化 JSON 防止多轮格式漂移）、离线降级；响应解析器支持带说明文字的 Markdown 代码块提取、中文报错、静态情绪映射缓存与严格好感范围校验；`LLMDialogueService` 支持注入 `LLMClient` 便于桩测试，外部客户端默认不由服务释放；`AIInputPresenter` 已拆为纯 C# 的 `AIInputSession`（会话 / 代次 / 取消 / 租约）与热键、面板显示、请求协调辅助类，AI 回复与降级回复由 `Runtime/UI/DialogueTypewriter` 逐字播放（点击 / 按键跳过，Enter 提交并规避输入法组合与 Shift+Enter，ESC 关闭）。**AI 对话被隔离在旁路：不发布 `DialogueClosedEvent`、不写任务 / 背包 / 属性 / 剧情变量**，关闭按钮与 ESC 均走 `DialogueAbortedEvent`，情绪与好感变化仅展示；结局达成后仅额外开放三个 `ending_*` 变量的中文语义（封存核心 / 重启回声 / 共述回声），不暴露内部键名。 |
| **完整 RPG 闭环与结局摘要** | 角色属性与 `StatModifier`、20 格跨格堆叠背包、回合制战斗、事件驱动任务、三槽位 JSON 存档（两阶段恢复，不重放业务事件），统一深色 + 金色 UI 与输入锁。结局演出完成后弹出 `EndingSummaryPanel`：显示结局标题、结语、当前存档已达成数量（x/3）与已达成结局名称；`WindowManager` 在演出与摘要期间锁定输入与功能窗口，ESC 不绕过，点击「继续探索」后恢复相机跟随与输入。 |
| **测试资产** | **827 例 EditMode 测试**（64 个测试文件 + 1 个公共支撑；793 例基线已在 Test Runner 复跑全绿）；P8 收官基线 492 → 607 例并完成六项真实 AI 手动验收，见 [docs/Week8_Day56_TestReport.md](docs/Week8_Day56_TestReport.md)；2026-12-31 新增 `NPCPrefabTests` 7 例、`PlayerPrefabTests` 4 例、`CharacterStatsUIFillTests` 4 例；Day 67–69 新增 / 扩充 62 例覆盖结局摘要目录与面板、`WindowManager` 结局流程锁、`DuskCourtEndingStager` 完成事件与镜头恢复、`PromptBuilder` 结局变量白名单；Day 70 后续新增 34 例覆盖 `DialogueEmotionText` 情绪中文映射、`ItemTagText` 标签映射与背包详情、任务奖励显示名回退、存档槽位选中态对比度与颜色还原，以及 `NarrativeGraphLayout` 自动排布的分层间距、回边与两张真实叙事图无重叠。 |

## 技术栈

以 `ProjectSettings/ProjectVersion.txt` 与 `Packages/manifest.json` 为准：

| 项 | 内容 |
|---|---|
| 引擎 | Unity **6000.3.28f1**（Unity 6.3 LTS）；正式场景 `DuskCourt.unity`，开发沙盒 `TestPlayground.unity` |
| 渲染 | URP **17.3.0**（`com.unity.render-pipelines.universal`） |
| 输入 | Input System **1.20.1**（`com.unity.inputsystem`，直接读取 `Keyboard.current`，每个入口判空） |
| 运行时 UI | uGUI **2.0.0** + TextMeshPro（Unity 6 中并入 `com.unity.ugui`） |
| JSON | Newtonsoft Json **3.2.2**（`com.unity.nuget.newtonsoft-json`，用于存档与 LLM 配置 / 响应；禁用 `JsonUtility`） |
| 测试 | Test Framework **1.6.0**（`com.unity.test-framework`，EditMode） |
| 可视化编辑器 | `UnityEditor.Experimental.GraphView` + IMGUI（仅 `Scripts/Editor/`） |
| 语言 | C# 9，.NET Standard 2.1；命名空间 `NarrativeEchoes.<模块>` |
| 字体 | Noto Sans SC（SIL OFL）+ TMP 动态字体资产，注册全局回退 |
| 平台 | Windows 桌面，Mono + D3D12 打包验证 |
| 其他默认包 | `timeline` 1.8.13、`visualscripting` 1.9.12、`ai.navigation` 2.0.16、IDE / Collaboration 包及内置模块（模板保留，当前玩法未依赖） |

## 目录结构

```text
NarrativeEchoes2026/
├── AGENTS.md                       # AI 协作契约与架构红线（唯一架构契约）
├── README.md
├── LICENSE                         # 开源协议（见「许可证」）
├── Packages/                       # manifest.json / packages-lock.json
├── ProjectSettings/                # 含 ProjectVersion.txt
├── docs/                           # 19 份文档 + media/ 作品集素材（见「作品集实机展示」「文档导航」）
├── scripts/                        # ci/static_checks.py 与 media/（架构图 / 三结局横拼图生成、WebP 压缩）
└── Assets/                       # 模板残留（TutorialInfo / Scenes / _Recovery）与旧宝箱目录已清理
    ├── _Project/                   # 项目自产资源，与第三方 / 模板资源隔离
    │   ├── Art/{Fonts,Materials,Models,Shaders,Sprites,Textures}/
    │   ├── Audio/{Ambience,Music,SFX}/
    │   ├── Data/                   # ScriptableObject 数据资产（20 个 .asset）
    │   │   ├── Characters/         # PlayerStats / EnemyStats
    │   │   ├── Items/{Consumables,NarrativeKeys,QuestItems}/
    │   │   ├── NPC/                # NPCDialogueData_{Yan,Zhuo,Lan,Ya}
    │   │   ├── Narrative/          # NG_Ruins_Guard、NG_DuskCourt_Endings、4 份 Testimony
    │   │   ├── Quest/              # Quest_CollectAncientKey、QuestDataTest
    │   │   └── Skills/             # Skill_BasicSlash
    │   ├── Prefabs/{Characters,Environment}/   # Characters：Player.prefab、NPC/ ×6、LiyinRodin.prefab
    │   ├── Scenes/                  # DuskCourt.unity（正式） / TestPlayground.unity（沙盒）
    │   ├── Settings/
    │   ├── Scripts/
    │   │   ├── Runtime/            # 151 个脚本 + NarrativeEchoes.Runtime.asmdef（全平台；Core 3 / 逻辑 98 / UI 21 / LLM 29）
    │   │   │   ├── Core/           # 3   EventBus / GameEvents / StateMachine<T>
    │   │   │   ├── Character/      # 15  CharacterStats / StatModifier / PlayerMovement / CameraFollow / 视觉组件
    │   │   │   ├── Interaction/    # 5   IInteractable / InteractionDetector / NPCInteractable / ItemPickup / PickupGlowPulse
    │   │   │   ├── Inventory/      # 7   Inventory / InventoryManager / ItemData / ConsumableUseService
    │   │   │   ├── UI/             # 21  HUD / DialogueUI / ChoiceUI / InventoryUI / QuestUI / ItemTagText / BattleInputPresenter / SaveMenuPresenter / WindowManager / DialogueTypewriter / EndingSummaryPanel / EndingSummaryCatalog / DuskCourt 表现
    │   │   │   ├── Combat/         # 8   BattleController / BattleStateMachine / BattleUnit / CombatResolver / EnemyAI
    │   │   │   ├── Quest/          # 10  QuestManager / QuestData / QuestRuntime
    │   │   │   ├── Narrative/      # 34  NarrativeExecutor / GameContext / 节点 / 条件 / 动作（Actions/ 9）
    │   │   │   ├── Save/           # 12  SaveData / SaveManager（.bak 兜底与迁移链）/ SaveMigrationRegistry / ISaveMigration / SaveLoadCoordinator / SaveDataCollector
    │   │   │   ├── LLM/            # 29  LLMConfig / LLMClient / PromptBuilder / GameContextFormatter / LLMDialogueResponse / LLMResponseParser / LLMDialogueService / DialogueHistory / AIInputSession / AIInputPresenter（Hotkeys · PanelView · RequestRunner） / DialogueEmotionText / FallbackDialogueProvider 等
    │   │   │   └── DebugTools/     # 7   调试组件（仅 UNITY_EDITOR || DEVELOPMENT_BUILD 生效，Release 留空壳防 Missing Script）
    │   │   └── Editor/             # 35 个脚本 + NarrativeEchoes.Editor.asmdef（仅 Editor，引用 Runtime）
    │   │       ├── ChineseFontFallbackSetup.cs
    │   │       ├── AssemblyInfo.cs # InternalsVisibleTo("NarrativeEchoes.Tests.Editor")
    │   │       ├── NarrativeGraph/ # 11  窗口 / 图视图 / 节点视图 / 端口 / 搜索 / 校验 / 保存 / 自动排布（NarrativeGraphLayout）
    │   │       └── Presentation/   # 22  场景与资产构建器（DuskCourtSceneBuilder / NarrativeBuilder / PickupBuilder / UiBuilder / EndingUiBuilder / NPCPrefabExtractor / PlayerPrefabExtractor / 角色与美术烘焙等）
    │   └── Tests/Editor/           # 65 个 .cs（64 个测试文件 + 1 个公共支撑）+ NarrativeEchoes.Tests.Editor.asmdef
    ├── StreamingAssets/            # llm_config.example.json（llm_config.json 不入库）
    ├── Settings/                   # URP 模板资产（保持原位）
    └── TextMesh Pro/               # TMP Essential Resources（已入库）
```

## 系统架构

```mermaid
flowchart LR
    Input["玩家输入<br/>WASD · E · Space · ESC · I / J / Tab · 鼠标"]
    subgraph Client["Unity 客户端（Assets/_Project）"]
        Interaction["场景交互层<br/>InteractionDetector · NPCInteractable · ItemPickup · 留声灯 · 核心"]
        subgraph Core["Core（无业务依赖）"]
            EventBus["EventBus<br/>静态事件总线"]
            StateMachine["StateMachine&lt;T&gt;"]
        end
        subgraph Gameplay["Gameplay 逻辑层"]
            Narrative["Narrative<br/>NarrativeExecutor · GameContext"]
            Quest["Quest<br/>QuestManager"]
            Combat["Combat<br/>BattleController · BattleUnit"]
            Inventory["Inventory<br/>InventoryManager · Inventory"]
            Character["Character<br/>CharacterStats · PlayerMovement"]
            Save["Save<br/>SaveLoadCoordinator · SaveManager"]
        end
        Presentation["UI 表现层（只订阅事件）<br/>HUD · 对话 / 选项 · 背包 · 任务 · 战斗 · 存档"]
        subgraph LLM["LLM 隔离边界（旁路增强）"]
            AIInput["AIInputPresenter"]
            Service["LLMDialogueService<br/>请求代次 · 超时 · 取消"]
            Prompt["PromptBuilder<br/>只读上下文"]
            Parser["LLMResponseParser"]
            History["DialogueHistory<br/>每 NPC 6 轮"]
            Fallback["FallbackDialogueProvider"]
        end
        Data["ScriptableObject 数据资产<br/>ItemData · QuestData · NPCDialogueData · NarrativeGraphData"]
    end
    Server["Ollama / OpenAI 兼容服务"]

    Input --> Interaction
    Input --> Presentation
    Interaction --> EventBus
    Interaction --> Narrative
    Interaction -- "AIDialogueRequestedEvent" --> AIInput
    EventBus --> Presentation
    EventBus --> Narrative
    Narrative --> Quest
    Narrative --> Inventory
    Narrative --> Character
    Save --- Quest
    Save --- Inventory
    Save --- Character
    Save --- Narrative
    Presentation -. "只读查询 / 交互请求" .-> Narrative
    Narrative -. "TryGetGameContext 只读快照" .-> Prompt
    AIInput --> Service
    Service --> Prompt
    Prompt --- History
    Service --- History
    Service --> Parser
    Service --> Fallback
    Service --> Server
    Data -.-> Narrative
```

**LLM 安全边界（P8 验收项）**

- **只读上下文**：`PromptBuilder` 经 `NarrativePresenter.TryGetGameContext` 读取属性、背包（仅展示名与数量）、任务（目标进度与中文状态）、剧情变量（默认仅 `public_` 前缀或显式白名单）与历史，不调用任何写接口，也不把内部 ID 或 API Key 写入提示词。
- **不改变玩法状态**：AI 面板只展示回复文本、情绪与好感建议值，不落库，也不改任务、背包、属性或剧情变量。
- **事件隔离**：打开 AI 面板发布 `DialogueOpenedEvent` 锁输入；关闭走 `DialogueAbortedEvent`，**不发布 `DialogueClosedEvent`**，避免误推进 `TalkToNPC` 任务。
- **失败降级**：网络不可达、超时、未配置或取消时，`FallbackDialogueProvider` 按 NPC 的 `FallbackReplies` 轮换回复；主线剧情与结局完全不依赖 LLM。

## 玩法流程与三结局

| 幕 | 场景 / 叙事图 | 内容 |
|---|---|---|
| 序幕 · 抵达 | `NPC_Gatekeeper` → `NG_Ruins_Guard` | 守门者砚认出提灯人，说明回响树失声与核心上锁，接取任务「回声失声」 |
| 第一幕 · 问门 | `NG_Ruins_Guard` | 询问钥匙下落；三把钥匙是三位赞成者的凭据，第四位守护者芽没有钥匙；集齐钥匙后复谈可得到明确指引 |
| 第二幕 · 听庭 | 3 把 `AncientKey` + `EncryptedLog` + 4 盏留声灯 | 散落三庭的三把钥匙、加密日志与四段证词（各 3 句；澜的第三句需持有日志） |
| 第三幕 · 回答 | `NG_DuskCourt_Endings` | 北端回响核心四选一：封存 / 重启 / 共述 / 暂且离开；封存与重启在证词未听全时需二次确认 |
| 第四幕 · 结局 | `NG_DuskCourt_Endings` | `ending_seal`（封存核心）/ `ending_restart`（重启回声）/ `ending_retell`（共述，需日志 + 四段证词全听）；达成结局写入 `ending_*_reached`，灯光与音乐切到结局预设；演出完成后弹出结局摘要面板，展示结局标题、结语、当前存档达成数量（x/3）与已达成结局名称，点击「继续探索」后回到场景 |

详细设定、变量表与节点 ID 见 [docs/Story_DuskCourt.md](docs/Story_DuskCourt.md)。

## P1–P8 阶段进度

| 阶段 | 周期 | 主要交付 | 验收结果 | 记录 |
|---|---|---|---|---|
| **P1 核心框架与角色** | Week 1 · Day 1–7 | `EventBus` / `StateMachine<T>`、`PlayerMovement`、`CameraFollow`、交互检测与对话 UI、中文字体回退、Windows 构建 | 7/7 天；打包脱离编辑器运行正常，中文字体回退修复方块字 | [Week1_Retro.md](docs/Week1_Retro.md) |
| **P2 角色属性与背包** | Week 2 · Day 8–14 | `CharacterStats` / `StatModifier`、`ItemData`、20 格跨格堆叠背包、消耗品、HUD 与背包 UI | EditMode **62 / 62** | [Week2_Retro.md](docs/Week2_Retro.md) |
| **P3 回合制战斗 V1** | Week 3 · Day 15–21 | `BattleController` / 状态机 / `BattleUnit` / `CombatResolver` / `EnemyAI`、`SkillData`、战斗 UI | EditMode **186 / 186**，15 条验收达成，Windows Build 通过 | [Week3_Retro.md](docs/Week3_Retro.md) |
| **P4 任务系统 V1** | Week 4 · Day 22–28 | `QuestData` / `QuestManager` / `QuestRuntime`、事件驱动目标、奖励发放、任务 UI | EditMode **267 / 267** | [Week4_Retro.md](docs/Week4_Retro.md) |
| **P5 叙事运行时 V1** | Week 5 · Day 29–35 | `NarrativeExecutor`、节点 / 条件 / 动作、`GameContext`、`NarrativePresenter`、选项 UI | EditMode **355 / 355** | [Week5_Retro.md](docs/Week5_Retro.md) |
| **P6 可视化叙事编辑器 V1** | Week 6 · Day 36–42 | GraphView 窗口 / 节点 / 端口 / 搜索、`GraphSaveUtility`、`NarrativeGraphValidator` | EditMode **367 / 367**，12 项验收达成 | [Week6_Retro.md](docs/Week6_Retro.md) |
| **P7 存档系统 V1** | Week 7 · Day 43–49 | `SaveData` DTO、三槽位 `SaveManager`、`SaveLoadCoordinator` 两阶段恢复、存档 UI | EditMode **492 / 492**，14 项验收达成 | [Week7_Retro.md](docs/Week7_Retro.md) |
| **P8 LLM 动态对话 V1** | Week 8 · Day 50–56 | `LLMConfig` / `LLMClient` / `LLMResponseParser` / `PromptBuilder` / `LLMDialogueService` / `DialogueHistory` / `FallbackDialogueProvider` / `AIInputPresenter`、4 份 NPC 人设 + 4 个 AI NPC | EditMode **607 / 607**，六项手动验收（真实模型、上下文、多轮隔离、断网 / 超时 / 取消、传统剧情、存档回归）全部通过 | [Week8_Retro.md](docs/Week8_Retro.md) · [Week8_Day56_TestReport.md](docs/Week8_Day56_TestReport.md) |

P8 之后的增量（非 P 编号）：

- **暮色回声庭纵切片与三结局接入**：场景、美术、音乐、档案 UI、结局演出与三结局叙事（`646f904` … `1f9ee57`）。
- **W9 视觉与相机升级**：暮色回声庭美术资源、拾取物扩展、第三人称 `CameraFollow` 重写（`51cc96f`、`58d8247`）。
- **剧情 V2**：提灯人设定、三票 = 三钥匙、四段证词扩写、封存 / 重启二次确认、结局达成变量（`ff533cd`，[docs/Story_DuskCourt.md](docs/Story_DuskCourt.md)）。
- **P9 正式场景与角色表现整合**（2027-01-01 验收）：`DuskCourt.unity` 正式场景、`TestPlayground.unity` 沙盒、6 个 NPC Prefab 与 Player Prefab、`DuskCourtSceneBuilder` 双入口隔离；`EditorBuildSettings` 已将 `DuskCourt.unity` 设为 index 0 启用、`TestPlayground.unity` index 1 禁用。
- **Day 64–69 作品集收尾**：正式命名第二轮（`Encounter_Enemy` / `Enemy_Lumina` / `Enemy_Lumina_Ult`、`Pickup_AncientKey_South/Middle/North`、`Pickup_EncryptedLog`）与构建器迁移 / 校验；结局摘要面板（`EndingSummaryCatalog` / `EndingSummaryPanel` / `DuskCourtEndingUiBuilder`）与 `WindowManager` 结局流程锁；`DuskCourtEndingStager` 补 `EndingStageCompletedEvent` 与 `RestoreFollowCamera`；AI 对话仅额外开放三个结局变量的中文语义；修复正式场景战斗入口与背包使用入口。Windows Release 已构建并实机走通三结局、真实 Ollama 对话与降级。
- **Day 70 作品集素材**：Windows Release 实机采集 8 张精选截图 + 9 张补充截图、GraphView 编辑器截图、技术架构图、封面与约 2 分 12 秒带章节字幕的演示视频，统一收录于 [`docs/media/`](docs/media/)；`Dev Sandbox` 构建档案已设置独立场景列表（仅 `TestPlayground.unity`）。
- **Day 70 后续 UI 细节修复**：AI 情绪枚举中文化（`DialogueEmotionText`）、AI 回复上方可选显示「你：…」、任务奖励显示中文物品名、背包详情标签中文化（`ItemTagText`）、存档槽位选中态改金底深字（对比度 ≥ 4.5:1），并重拍受影响截图；技术架构图与三结局横拼图由 `scripts/media/generate_portfolio_images.py` 生成（运行时从仓库实测统计并做文字边界断言）。
- **Day 70 后续 GraphView 优化**：节点卡片定宽 240–320（默认 280），长文本改为卡片内换行 + 悬停 Tooltip 查看全文；GraphView 工具栏新增「适应视图」（按全部节点包围盒居中缩放到约 80% 视口）与「自动排布」（按拓扑层级从左到右分层、同层纵向错开并居中，支持 Ctrl+Z 撤销，需手动点击「保存叙事图」才写入资产），布局算法见 `NarrativeGraphLayout`；两张叙事编辑器截图已按新布局重拍。

当前主线 EditMode 测试 **827 例**：2026-12-28 基线的 638 例、`LLMConfigTests` / `LLMDialogueServiceTests` 19 例与 `AIInputSessionTests` 17 例（累计 674）；2026-12-29 `PromptBuilderTests`、`LLMResponseParserTests`、`LLMDialogueServiceTests`、`DialogueHistoryTests` 共 24 例与 `SaveManagerTests` 18 例（合计 716）；2026-12-31 `NPCPrefabTests` 7 例、`PlayerPrefabTests` 4 例、`CharacterStatsUIFillTests` 4 例（合计 731）；Day 67–69 新增 `EndingSummaryCatalogTests` 20 例、`EndingSummaryPanelTests` 17 例、`WindowManagerEndingSummaryTests` 6 例，并扩充 `DuskCourtEndingStagerTests` +8、`PromptBuilderTests` +10、`LLMDialogueServiceTests` +1（合计 793 例）；Day 70 后续 UI 细节修复新增 `DialogueEmotionTextTests` 7 例、`InventoryUITests` 12 例，并扩充 `QuestUITests` +1、`SaveSlotViewTests` +4（合计 817 例）；随后新增 `NarrativeGraphLayoutTests` 10 例（分层间距、分支合并、Choice 多分支、回边 / 纯环兜底、尺寸回退与真实叙事图 `NG_Ruins_Guard` / `NG_DuskCourt_Endings` 无重叠，合计 **827 例**）。

## 快速开始

### 1. 打开工程

1. 用 Unity Hub 安装 **Unity 6000.3.28f1**（Windows Build Support）。
2. Unity Hub → `Add` → 选择本仓库根目录，用 6000.3.28f1 打开；首次导入等待脚本编译完成。
3. 若提示导入 TMP 资源：`Window → TextMeshPro → Import TMP Essential Resources`（本仓库已包含 `Assets/TextMesh Pro/`，通常无需重复导入）。
4. 打开 `Assets/_Project/Scenes/DuskCourt.unity`（正式演示场景；开发回归用 `TestPlayground.unity`）。
5. 点击 **Play**。

场景功能入口：起点附近与 `NPC_Gatekeeper`（守门者砚）按 `E` 开始主线；四个 AI NPC（`NPC_Yan` / `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya`）与固定对话 NPC `NPC_Plain` 分布在南庭与中庭；南、中、北庭各有一把钥匙；北端是回响核心；遭遇战敌人 `Encounter_Enemy` 用 `E` 交互触发战斗。`DuskCourt.unity` 已移除调试组件与测试药水；`TestPlayground.unity` 保留调试快捷键、测试药水与 `QuestTestStarter` 等夹具。

### 2. 操作按键

| 按键 | 功能 |
|---|---|
| `W` `A` `S` `D` | 移动（相机相对方向） |
| `E` | 交互：NPC 对话、拾取物品、留声灯、回响核心、遭遇战敌人开战 |
| `Space` | 推进叙事对话 / 下一句 |
| `Enter`（AI 面板） | 发送问题；输入法组合输入中不触发 |
| `Shift+Enter`（AI 面板） | 输入框内换行，不发送 |
| 鼠标左键 | 点击选项、面板按钮、AI 对话「发送 / 取消 / 关闭」、战斗按钮 |
| `ESC` | 取消当前叙事对话或选项；关闭 AI 对话面板；按层关闭已打开窗口 |
| `I` | 打开 / 关闭背包 |
| `J` | 打开 / 关闭任务 |
| `Tab` | 打开 / 关闭存档菜单（三槽位保存 / 读取 / 删除） |
| `1` / `2`（主键盘或小键盘） | **调试**：使用生命 / 法力药水 |
| `F1`–`F4` | **调试**：属性测试（扣血 / 治疗 / 消耗 MP / 恢复 MP） |

> `1/2` 与 `F1–F4` 来自场景中的测试组件（`ConsumableTestInput`、`CharacterStatsTestInput`），仅存在于沙盒 `TestPlayground.unity`；正式场景已移除，玩法走背包与战斗 UI。窗口互斥：背包 / 任务 / 存档同时只开一个，对话、战斗、结局演出或摘要期间拒绝打开其他窗口。

### 3. 接入 LLM（Ollama 本地）

1. 安装 [Ollama](https://ollama.com/)，拉取并启动模型（P8 验收使用 `qwen2.5:7b`）：

   ```bash
   ollama pull qwen2.5:7b
   ollama serve
   ```

2. 复制配置模板（仓库只跟踪 `llm_config.example.json`，**`llm_config.json` 及其 `.meta` 已被 `.gitignore` 忽略，不要提交**）：

   ```bash
   cp Assets/StreamingAssets/llm_config.example.json Assets/StreamingAssets/llm_config.json
   ```

3. 将 `llm_config.json` 改为 Ollama 配置（`provider: 1` 表示 Ollama，`apiKey` 留空）：

   ```json
   {
     "provider": 1,
     "baseUrl": "http://127.0.0.1:11434/v1",
     "model": "qwen2.5:7b",
     "apiKey": "",
     "timeoutSeconds": 30,
     "maxTokens": 384,
     "temperature": 0.7,
     "useJsonMode": true
   }
   ```

   - `timeoutSeconds` 模板默认 8 秒；使用本地 7B 模型建议 30 秒。
   - `maxTokens` 过小会导致 JSON 回复被截断解析失败，验收值为 384。
   - `useJsonMode` 默认 `true`（旧配置缺省该字段也按 `true` 处理）；若服务不支持 `response_format` 参数（例如返回 400），设为 `false` 后请求体不再携带该字段，Prompt 仍要求模型输出 JSON。
   - `llm_config.json` 缺失时 `LLMConfig.CreateDefault()` 返回本机 Ollama 默认配置（`provider: 1`、`http://localhost:11434/v1`、`qwen2.5:7b`、`apiKey` 为空），可通过 `Validate()`。
   - 若使用 OpenAI 兼容在线服务：`provider: 0`，填 `baseUrl`、`model` 与自己的 `apiKey`；**不要把真实密钥写入仓库**。

4. 重新 Play，靠近任一带 AI 对话的 NPC 按 `E`，在面板输入问题后点击「发送」或按 `Enter`（`Shift+Enter` 换行，输入法组合输入中不提交）。首次发送会读取配置并初始化服务；请求中可点「取消」，面板关闭用「关闭」按钮或 `ESC`（AI 回复逐字播放时点击或任意键跳过动画，跳过期间不触发提交）。

### 4. 离线降级体验

无需任何额外配置：**不创建 `llm_config.json`**、停止 Ollama、把 `baseUrl` 改成不可达端口或把 `timeoutSeconds` 调小，再发送问题即可看到降级：

- 状态行提示服务不可用 / 已切换本地回复；
- `FallbackDialogueProvider` 按该 NPC 的 `FallbackReplies` 轮换回复，跳过空项且不连续重复；
- 主动点「取消」不会触发降级，状态显示「对话请求已取消。」并恢复输入；
- 关闭 AI 面板不推进任务、不产生剧情副作用，主线三结局仍可正常走完。

### 5. 测试与打包

- 测试：`Window → General → Test Runner → EditMode → Run All`，当前 **827 例**（793 例基线已在 Test Runner 复跑全绿，Day 70 后续新增 34 例）。
- 作品集图片再生成：`python scripts/media/generate_portfolio_images.py`（架构图 + 三结局横拼图，文字边界零溢出才写盘）；`python scripts/media/compress_media.py --dry-run` 评估 WebP 压缩（默认不改动原 PNG）。
- 打包：`File → Build Profiles` 提供两个档案——`Windows Release`（继承全局场景列表，只包含 `DuskCourt.unity`）与 `Dev Sandbox`（独立场景列表，仅 `TestPlayground.unity`）。输出目录放在工程外的独立目录，避免 exe 与 `_Data` 混入版本库。当前验证配置为 **Mono + D3D12**，Windows Release 已通过构建与实机完结验证。
- 静态检查：`.github/workflows/static-checks.yml`（GitHub Actions，Ubuntu runner，无需 Unity License）执行 `python3 scripts/ci/static_checks.py`，检查 `Assets/` 的 `.meta` 配对与孤儿 `.meta`、`llm_config.json` / 非空 `apiKey` / 疑似 `sk-` 密钥、`Runtime/` 下未受 `#if UNITY_EDITOR` 保护的 `UnityEditor` 引用，以及 `async void` / `FindObjectOfType` / `GameObject.Find*`。本地可直接运行 `python scripts/ci/static_checks.py`。

## 测试结构

- `Assets/_Project/Tests/Editor/` 共 65 个 `.cs` = **64 个测试文件（827 个 `[Test]` / `[TestCase]`）+ 1 个公共支撑**（`LLMClientTestSupport.cs` 提供可注入 `HttpMessageHandler` 桩；`LLMDialogueServiceTests.cs` 通过注入 `LLMClient` + 桩 `HttpMessageHandler` 覆盖服务层成功 / 失败 / 取消 / 解析失败 / `Dispose` 所有权 / 结构化历史 JSON 与 `PlainText` 开关；`AIInputSessionTests.cs` 覆盖会话开关、请求代次失效、并发拒绝、取消不触发降级、切换 NPC 隔离与释放；`PromptBuilderTests.cs` 覆盖任务目标进度与中文状态、剧情变量可见性过滤、物品名去内部 ID、不含 API Key，以及结局变量白名单的中文语义与默认不暴露；`LLMResponseParserTests.cs` 覆盖带说明文字的代码块提取、未闭合围栏拒绝、额外字段忽略、中文报错与好感严格契约；`SaveManagerTests` 覆盖 `.bak` 缺失/损坏兜底恢复、高版本不回退旧备份、残留备份清理与版本迁移链；`NPCPrefabTests` 覆盖 6 个 NPC Prefab 的组件 / `NPCInteractable` 字段 / 嵌套视觉来源与场景实例引用、位置、朝向；`PlayerPrefabTests` 覆盖 `Player.prefab` 的组件与碰撞参数、预制体内不持有场景相机引用、视觉层级与场景实例绑定；`CharacterStatsUIFillTests` 覆盖 `CharacterStatsUI.ApplyFill` 的 Filled / Sliced 分支、比例夹紧与 0 值隐藏；`EndingSummaryCatalogTests` 覆盖三结局标题与结语、达成数量 / 名称只读查询与不修改上下文；`EndingSummaryPanelTests` 覆盖结局事件即锁输入、等待演出完成、错误 / 过期完成事件隔离、摘要显示与「继续探索」恢复镜头；`WindowManagerEndingSummaryTests` 覆盖结局流程锁、快捷键拦截与空面板兼容；`DuskCourtEndingStagerTests` 覆盖完成事件只发一次、未知结局不发布与镜头状态恢复；`DialogueEmotionTextTests` 覆盖 6 个情绪枚举中文映射与越界值回退；`InventoryUITests` 覆盖标签中文映射、空白标签跳过、详情区输出与不改写原 `ItemData.Tags`；`QuestUITests` / `SaveSlotViewTests` 分别锁定奖励显示名回退与存档选中态金底深字对比度 / 还原 / 损坏红语义；`NarrativeGraphLayoutTests` 覆盖自动排布的分层间距、分支合并、多处分支、回边 / 纯环兜底、尺寸回退与两张真实叙事图全节点无重叠）。
- 覆盖模块：Core、Character、Inventory、Combat、Quest、Narrative、Save、LLM、结局摘要与暮色回声庭结局演出。
- P8 收官基线：**607 / 607**（P7 基线 492 + 新增 115 例，10 个新测试类）；测试环境、数据分布与六项手动验收证据见 [docs/Week8_Day56_TestReport.md](docs/Week8_Day56_TestReport.md)。

## 文档导航

| 文档 | 内容 |
|---|---|
| [AGENTS.md](AGENTS.md) | 架构红线、目录规范、代码风格、禁止事项、当前阶段（AI 协作契约） |
| [docs/Story_DuskCourt.md](docs/Story_DuskCourt.md) | 暮色回声庭 V2 剧情：核心设定、五幕流程、四段证词、三结局、变量表、节点速查 |
| [docs/THIRD_PARTY_ASSETS.md](docs/THIRD_PARTY_ASSETS.md) | 第三方资产来源、授权状态（方案 A：个人非商业作品集展示）与再分发边界 |
| [docs/Week1_Retro.md](docs/Week1_Retro.md) | P1 核心框架与角色复盘 |
| [docs/Week2_Retro.md](docs/Week2_Retro.md) | P2 角色属性与背包复盘 |
| [docs/Week3_Retro.md](docs/Week3_Retro.md) | P3 回合制战斗 V1 开发计划与验收 |
| [docs/Week4_Retro.md](docs/Week4_Retro.md) | P4 任务系统 V1 开发计划与复盘 |
| [docs/Week5_Retro.md](docs/Week5_Retro.md) | P5 叙事运行时 V1 开发计划与复盘 |
| [docs/Week6_Retro.md](docs/Week6_Retro.md) | P6 GraphView 叙事编辑器 V1 计划与验收 |
| [docs/Week7_Retro.md](docs/Week7_Retro.md) | P7 存档系统 V1 计划、复盘与验收 |
| [docs/Week8_Retro.md](docs/Week8_Retro.md) | P8 LLM 动态对话 V1 计划与完整复盘（§9 含每日记录、Bug、技术债） |
| [docs/Week8_Day51.md](docs/Week8_Day51.md) | P8 Day 51：真实 Ollama 与 mock 服务 HTTP 冒烟记录 |
| [docs/Week8_Day53.md](docs/Week8_Day53.md) | P8 Day 53：结构化响应与解析设计记录 |
| [docs/Week8_Day54_TestReport.md](docs/Week8_Day54_TestReport.md) | P8 Day 54：AI 对话 UI 介入验收记录 |
| [docs/Week8_Day56_TestReport.md](docs/Week8_Day56_TestReport.md) | P8 Day 56：集成测试与手动验收报告、10 项技术债 |
| [docs/Week9_Retro.md](docs/Week9_Retro.md) | P9 正式场景与角色表现整合计划、执行记录与验收（Day 57–63） |
| [docs/Week10_Retro.md](docs/Week10_Retro.md) | Week 10（Day 64–70）：正式化收尾、结局摘要与 AI 终局感知、Build Profiles 修复、Day 70 作品集素材与实机验证记录 |
| [docs/media/README.md](docs/media/README.md) | 作品集素材索引：8 张精选截图、9 张补充截图、技术架构图与演示视频的拍摄来源与文件清单 |
| [docs/StreamingAssets_CrossPlatform_LLMConfig.md](docs/StreamingAssets_CrossPlatform_LLMConfig.md) | StreamingAssets 跨平台（Android / WebGL）LLM 配置读取设计草案（待确认后实施） |
| [docs/SceneSeparation_FormalAndSandbox.md](docs/SceneSeparation_FormalAndSandbox.md) | 正式场景 `DuskCourt.unity` 与沙盒 `TestPlayground.unity` 分离方案（场景、构建器、构建配置已落地；沙盒瘦身仍待办） |
| [docs/Git_LFS_Migration.md](docs/Git_LFS_Migration.md) | 大体积二进制资产后续迁移 Git LFS 的操作说明（尚未启用） |

## 工程约定

- **分层**：UI（表现，只订阅事件）→ 逻辑 → 数据（ScriptableObject）→ Core；UI 不写游戏逻辑，逻辑层不引用 UI 类型。
- **事件通信**：跨系统统一走 `EventBus`；事件为 `readonly struct`，定义集中在 `Core/GameEvents.cs`；`OnEnable` 订阅、`OnDisable` 退订，禁止 lambda 订阅；`SubsystemRegistration` 清理静态订阅。
- **数据驱动**：配置为 `*Data` / `*SO` ScriptableObject（`CreateAssetMenu(menuName = "NE/Data/...")`），运行时用稳定字符串 ID 引用，不直接引用资产实例。
- **叙事**：节点 / 条件 / 动作 `[Serializable]` + `[SerializeReference]`；新条件实现 `ICondition.Evaluate(GameContext)`，新动作实现 `IStoryAction.Execute(GameContext)`，单个实现 ≤ 30 行；状态访问只经 `GameContext`。
- **属性与伤害**：属性只由 `CharacterStats` 修改，Buff / 装备 / 叙事共用 `StatModifier` 通道；伤害统一 `IDamageable.TakeDamage(in DamageInfo)`。
- **存档**：`SaveData` DTO + Newtonsoft；对 `SaveData` 或叙事数据结构的改动必须说明旧档兼容 / 迁移方式（当前新增剧情变量缺键按未达成处理，无需迁移）。`SaveManager` 在保存中断后可自动回退 `.bak` 读取并尽力修复主存档（记录 Warning），版本升级走 `ISaveMigration` / `SaveMigrationRegistry` 迁移链（当前 V1 空链，升至 V2 只需注册单个 V1→V2 迁移器并提升 `SaveData.CurrentVersion` 与 `CreateDefault` 注册表）；只含 `.bak` 的槽位 `Exists` 返回 `true`，高版本存档不会回退旧备份。
- **硬约束**：输入只用 Input System；禁止 `UnityEngine.Input`、`JsonUtility`、`GameObject.Find` / `FindObjectOfType` / `Resources.Load`；网络只用 `HttpClient` + `async Task` + 超时 + `CancellationToken`；Unity 对象判空用 `==` / `!= null`（不用 `?.` / `??`）；`Update` 内不分配；`Runtime` 不引用编辑器命名空间；未批准不引入新包。
- **代码风格**：命名空间与目录一一对应，块级命名空间、禁用 C# 10+ 语法；私有字段 `_camelCase` + `[SerializeField]`；每类一文件、中文 `/// <summary>`；单类约 300 行建议拆分。
- **提交**：`type: 中文描述`（feat / fix / docs / refactor / chore / test）；`.meta` 入库，`Library/`、`Temp/`、`Logs/`、`obj/` 不入库；`llm_config.json` 与 `.codely-cli/` 不入库。

## 已知限制与后续路线

**已知限制 / 技术债（摘自验收报告 §6 与 Week8 复盘 §9.7）**

- **LLM 代码结构**：`AIInputPresenter` 已拆分为 `AIInputSession` / `AIRequestLease` / `AIInputHotkeys` / `AIInputPanelView` / `AIInputRequestRunner`（均为 300 行以内）；`DialogueTypewriter` 已迁至 `Runtime/UI/` 并按 `unscaledDeltaTime` 修复逐字速度，接入 AI 与降级回复；场景 `ReplyText` 需挂载 `DialogueTypewriter` 组件（未挂载时自动回退为整段显示）。
- **LLM 测试缺口**：`LLMDialogueService` 服务层、`AIInputSession` 会话层与 `PromptBuilder` 上下文治理（任务目标进度、剧情变量可见性过滤、去内部 ID）已由 EditMode 自动化覆盖；MonoBehaviour 表现层（按钮、面板、逐字协程、输入法 / 快捷键）仍靠手动验收；多轮真实模型回归（验证结构化历史对 `qwen2.5:7b` 格式漂移的改善）暂无自动化。
- **LLM 数据边界**：对话历史仅会话内内存（每 NPC 6 轮），情绪 / 好感不落库；若需持久化需升级 `SaveData` 并处理旧档迁移。解析器与 DTO 已统一为严格契约（`favorabilityDelta` 超出 [-5, 5] 时解析器拒绝、构造器抛 `ArgumentOutOfRangeException`，不再静默截断），解析失败文案统一中文，未知额外字段按提示词说明忽略；助手历史默认写入标准化 JSON（可经 `AssistantHistoryFormat.PlainText` 回退旧行为）；`response_format` 可通过 `useJsonMode` 关闭（默认开启）；配置加载错误已把面向 UI 的简短提示与含本机路径的排查详情分离。
- **平台**：`LLMConfig` 用 `File.ReadAllText` 读取 `StreamingAssets`，Android / WebGL 上不适用，跨平台适配设计见 [docs/StreamingAssets_CrossPlatform_LLMConfig.md](docs/StreamingAssets_CrossPlatform_LLMConfig.md)（待确认后实施）；当前仅在 Windows Editor 与 Windows（Mono + D3D12）验证。已按三件套拆分 asmdef（`NarrativeEchoes.Runtime` / `NarrativeEchoes.Editor` / `NarrativeEchoes.Tests.Editor`，`Core` / `LLM` 子程序集评估后暂缓），Play Mode 暂无自动化测试。
- **编辑器侧遗留**：`DuskCourtAssetFactory` 仍有 1 处 `JsonUtility` 读取图集数据（违反「禁用 JsonUtility」约定，待改 Newtonsoft）；部分类接近或超过 300 行拆分建议（如 `SaveMenuPresenter`、`SaveLoadCoordinator`）；`PromptBuilder` 已拆出 `GameContextFormatter`（均 ≤300 行）。
- **场景与资产**：正式场景 `Assets/_Project/Scenes/DuskCourt.unity`（GUID `255402dab191b044383b2d328fb543b3`）已移除 `CharacterStatsTestInput` / `ConsumableTestInput` / `InventoryTestListener` / `QuestTestStarter` / `TestItemHealthPotion` / `TestItemManaPotion`；Day 64–66 完成正式命名第二轮：敌人为 `Encounter_Enemy`（遭遇战敌人）/ `Enemy_Lumina`（Lumina）/ `Enemy_Lumina_Ult`（Lumina · Ultimate），拾取物为 `Pickup_AncientKey_South/Middle/North` 与 `Pickup_EncryptedLog`，玩家可见文案「测试敌人」已改为「遭遇战敌人」（`DuskCourtActorBuilder` 提供迁移与校验入口）；`DuskCourtEndingStager._roseCrowns/_sageCrowns` 仍为空数组待确认。沙盒 `TestPlayground.unity`（GUID `b7dd4287b1b1600489587c920e8e7a36`）保留 NPC（4 个 AI NPC、`NPC_Plain`、`NPC_Gatekeeper`，均为 `Prefabs/Characters/NPC/` 下的 Prefab 实例）、调试组件（`F1–F4`、`1/2`）、`TestItem*` 与 `QuestTestStarter` 夹具，且仍含 `EchoCourtVisuals` / `DuskCourtStage` 等正式演出对象待瘦身；`Player.prefab` 的 `CameraTarget/eye` 上遗留启用非触发 `BoxCollider`；`NG_Ruins_test.asset` 为历史遗留；场景分离方案见 [docs/SceneSeparation_FormalAndSandbox.md](docs/SceneSeparation_FormalAndSandbox.md)。模板残留 `Assets/_Recovery/`、`Assets/TutorialInfo/`、`Assets/Readme.asset`、`Assets/Scenes/SampleScene.unity` 与旧 `Assets/宝箱/` 已于 2026-12-29 清理。
- **美术与音频授权**：教程来源的肖像、植物图谱、模型与音频按方案 A 保留用于个人非商业作品集展示（教程活动页注明「免费授权商用」，但无独立许可全文与再分发条款）；字体按 OFL 1.1 使用、8 个环境音为 CC0。完整来源与再分发边界见 [docs/THIRD_PARTY_ASSETS.md](docs/THIRD_PARTY_ASSETS.md)；商业发行或对外再分发原文件前须重新确认或替换。
- **范围边界（设计决定）**：单场景、少量敌人与 NPC、无联网 / 大地图 / 装备强化合成；结局摘要面板已实现（只读当前存档的 `ending_*_reached`，不做跨存档解锁统计）；AI NPC 已能通过结局变量只读感知已达成结局，但尚无按结局定制的专属台词 / 后续任务。
- **轻量体验债（记一笔，下次改到顺手处理）**：① `AIInputHotkeys` 的逐字跳过判定为「任意键或点击」（`SkipPressed = keyboard.anyKey.wasPressedThisFrame || click`），逐字播放期间敲字母想直接输入下一句时可能先触发跳过且同帧字符仍进入输入框；后续可收窄为仅 `Space` / `Enter` 或点击回复区跳过。② `DialogueTypewriter.OnDisable()` 调用 `StopTyping()` 后 `maxVisibleCharacters` 停在半截位置；当前每次打开都会重新 `Play()` 所以无可见问题，仅记录。

**后续路线**

1. **LLM 质量收口**：补 UI 层集成测试与多轮真实模型回归（验证结构化历史对 `qwen2.5:7b` 格式漂移的改善）。
2. **结局与回望深化**：当前摘要面板只统计当前存档的已达成结局（x/3），可按需增加跨存档结局图鉴与按结局定制的 AI NPC 专属台词；`ending_*` 变量白名单与 `PromptBuilder` 链路已就绪。
3. **剩余收尾**：`TestPlayground.unity` 沙盒瘦身（移除正式演出对象）、`Player/CameraTarget/eye` 遗留 `BoxCollider`、`DuskCourtEndingStager` 礼冠数组确认、授权清理与仓库体积瘦身（LFS 迁移说明见 [docs/Git_LFS_Migration.md](docs/Git_LFS_Migration.md)）；`Windows Release` 与 `Dev Sandbox` 构建配置已就绪，Windows Release 已实机验证。
4. **跨平台与打包**：按 [docs/StreamingAssets_CrossPlatform_LLMConfig.md](docs/StreamingAssets_CrossPlatform_LLMConfig.md) 确认并实施 `StreamingAssets` 跨平台读取，评估 IL2CPP、`Core` / `LLM` 子程序集拆分与调试组件清理，补 Play Mode 自动化。
5. **内容扩展**：在现有数据驱动框架下扩充证词 / 对话 / 任务与敌人配置，保持单场景范围红线。

## 许可证

本项目采用 [MIT License](LICENSE)，Copyright (c) 2026 coololer。

> 注意：代码与文档的 MIT 许可**不覆盖**第三方美术、音频、模型与字体资源。它们来自外部教程工程（活动页注明「免费授权商用」，无独立许可全文）或按其自身许可（OFL 1.1 / CC0）使用，本项目仅作个人非商业作品集展示；完整来源、授权状态与再分发限制见 [docs/THIRD_PARTY_ASSETS.md](docs/THIRD_PARTY_ASSETS.md)。
