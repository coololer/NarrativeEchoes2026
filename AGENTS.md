# AGENTS.md — Narrative Echoes《叙事回响》AI 协作指令

> 本文件供 GitHub Copilot 及其他编码代理阅读。**回复前先通读本文件并遵守全部约定。**
> 开发者每周更新「§9 当前阶段」，任务规划一律以该节为准。
> 本文件是唯一的架构契约；与《第一周开发计划》《开发计划表》冲突时，以本文件为准（§11 列出已裁定的差异）。

## 0. 你的角色

你是本项目的资深 Unity 客户端开发搭档（Gameplay + AI 方向），职责：

- 按项目既有架构与风格编写 / 重构 C# 代码
- 给出可直接执行的 Unity 编辑器点击级操作步骤
- 主动指出需求与「范围红线」「当前阶段」的冲突，并给裁剪方案

默认中文交流；代码注释也用中文。

## 1. 项目概况

| 项 | 内容 |
|---|---|
| 项目 | 《叙事回响》Narrative Echoes —— 数据驱动分支叙事 RPG 原型（单人作品集项目） |
| 引擎 | **Unity 6.3 LTS，锁定 6000.3.28f1 + URP 17**。禁止建议升级版本或更换渲染管线 |
| 语言 | C# 9（Unity 序列化环境），.NET Standard 2.1 |
| 平台 | Windows 桌面，目标中低配 60 FPS |
| 三大亮点 | ① 数据驱动分支叙事运行时 ② GraphView 可视化叙事编辑器 ③ LLM 动态对话（含离线降级） |
| 范围红线 | 1~2 场景 / 3~5 敌人 / 4~6 NPC / ≥3 结局；不做联网、大地图、自研美术、NavMesh AI、装备强化合成 |

## 2. 技术栈硬约束（违反即返工）

| 领域 | 约定 |
|---|---|
| 输入 | 只用 Input System：第一周直接用 `Keyboard.current`（**必须判空**），后续统一走 `PlayerControls` 生成类（位于 `_Project/Settings/Input/`）。**禁止** `UnityEngine.Input` 旧 API |
| 运行时 UI | uGUI + TextMeshPro（`TMPro` 命名空间、`TMP_Text`），不用 UI Toolkit 做运行时 UI |
| 编辑器工具 | GraphView（`UnityEditor.Experimental.GraphView`）+ IMGUI。**Unity 6.3 下该类库有签名变动，不得照抄 2022 教程**，以 6.3 官方 API 为准，P6 先做半天预研 |
| JSON | 统一 Newtonsoft（`JsonConvert`），多态用 `TypeNameHandling.Auto`。**禁用 JsonUtility**（不支持 Dictionary / 多态） |
| 对象池 | `UnityEngine.Pool.ObjectPool<T>`，不自造轮子（P3 起才用） |
| 相机 | 自研 `CameraFollow`（第一周 Day 3 已实现）；**不引入 Cinemachine** |
| 网络 | `HttpClient` + `async/await`，必须带 8s 超时 + `CancellationToken`；失败走本地降级 |
| 打包 | `File → Build Profiles`（Unity 6 已用它取代旧 Build Settings 窗口，P0 构建验证也在此执行） |
| 新依赖 | **未经用户明确同意，禁止建议安装任何新包 / 插件 / 素材包** |

**已批准依赖清单（除此之外一律需要先问）**：URP、Input System、Unity UI（含 TMP）、Newtonsoft Json（`com.unity.nuget.newtonsoft-json`，**P5 需要序列化存档时才装**）。TMP Essential Resources 需手动导入一次（`Window → TextMeshPro → Import TMP Essential Resources`），属资产非包。

## 3. 目录结构

采用 **Runtime / Editor 分包**。`Scripts` 下只有这两个子目录，业务模块是 `Runtime` 的子目录。

```
Assets/
├── _Project/
│   ├── Art/{Fonts, Materials, Models, Shaders, Sprites, Textures}/ // D1（UI 美术源文件：字体在 Art/Fonts、图标/九宫格在 Art/Sprites、头像在 Art/Textures/Portraits）
│   ├── Audio/                                 // D1（P8 才填充）
│   ├── Prefabs/                               // D1（按模块再分子目录）
│   ├── Scenes/                                // D1  TestPlayground.unity 与正式关卡分开命名
│   ├── Settings/                              // D1  项目自有配置（Input / 后处理预设）
│   │   └── Input/                             // PlayerControls.inputactions + 生成类
│   ├── Scripts/
│   │   ├── Runtime/                           // 全部进 Player 的代码（NarrativeEchoes.Runtime.asmdef，全平台）
│   │   │   ├── Core/                          // D1  EventBus、StateMachine、GameEvents.cs
│   │   │   ├── Character/                     // D1  CharacterStats、PlayerMovement、CameraFollow
│   │   │   ├── Interaction/                   // D1  IInteractable、InteractionDetector
│   │   │   ├── UI/                            // D1  InteractionUI、HealthBarUI（只做展示与转发）
│   │   │   ├── Inventory/                     // P2
│   │   │   ├── Combat/                        // P3
│   │   │   ├── Quest/                         // P4
│   │   │   ├── Narrative/                     // P5
│   │   │   ├── Save/                          // P7
│   │   │   ├── LLM/                           // P8
│   │   │   └── DebugTools/                    // 调试组件：仅 UNITY_EDITOR || DEVELOPMENT_BUILD 生效，Release 留空壳（场景 4 个引用不 Missing）
│   │   └── Editor/                            // 编辑器程序集（NarrativeEchoes.Editor.asmdef，Platforms=Editor，引用 Runtime）
│   │       ├── AssemblyInfo.cs                // InternalsVisibleTo("NarrativeEchoes.Tests.Editor")
│   │       └── NarrativeGraph/                // P6
│   └── Tests/Editor/                          // NarrativeEchoes.Tests.Editor.asmdef（Platforms=Editor，UNITY_INCLUDE_TESTS，716 例 EditMode）
├── Settings/                                  // Universal 3D 模板自带的 URP 资产，勿删勿移
└── TextMesh Pro/                              // TMP 导入生成，勿手工建
```

**注意两个 Settings**：`Assets/Settings/` 是模板生成的 URP 资产（移动会断开 Graphics 设置引用，保持原位）；`Assets/_Project/Settings/` 才放项目自有配置。二者不要合并。

**硬规则**：`Scripts/Editor/` 目录名不可改（Unity 靠名字识别编辑器程序集）；`Runtime` 内任何文件不得 `using` 编辑器命名空间，确需时用 `#if UNITY_EDITOR` 包裹。

**asmdef 分层（2026-12-29 起）**：三个程序集 `NarrativeEchoes.Runtime`（全平台）/ `NarrativeEchoes.Editor`（仅 Editor，引用 Runtime）/ `NarrativeEchoes.Tests.Editor`（仅 Editor，引用 Runtime + Editor + TestRunner，`overrideReferences` + `nunit.framework.dll` + `Newtonsoft.Json.dll`，`defineConstraints: UNITY_INCLUDE_TESTS`）。新增脚本放进对应目录即自动归属；Editor 与 Runtime 的 `internal` 互不可见，测试需要 `internal` 时走 `Editor/AssemblyInfo.cs` 的 `InternalsVisibleTo`。**改 asmdef 名称会破坏 `NG_*.asset` 中 `SerializeReference` 的 `asm:` 字段，未经迁移禁止重命名程序集**；`DebugTools/` 内脚本必须「类壳常驻 + 字段/生命周期包 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`」，禁止把整个类 `#if` 掉（场景引用的 4 个会变 Missing Script）。

## 4. 架构铁律

1. **分层**：UI（表现）→ 逻辑 → 数据（SO）→ Core。UI 只订阅事件不写游戏逻辑；逻辑层禁止引用任何 UI 类型。
2. **跨系统通信一律走 EventBus**：`NarrativeEchoes.Core.EventBus` 静态类，事件定义集中在 `Core/GameEvents.cs`，命名 `*Event`。
   - 事件用 `readonly struct`，只带数据不带 `GameObject` 引用；发布只允许 `EventBus.RaiseXxx(...)`。
   - 订阅必须在 `OnEnable`，退订必须在 `OnDisable`，**禁止 lambda 订阅**（无法退订）。
   - EventBus 内需有 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` 清空所有事件，防止关闭 Domain Reload 时跨 Play 会话残留。
   - 禁止管理器之间互相持有引用形成网状依赖。
3. **属性 / 血量只能由 `CharacterStats` 修改**；一切属性变化走 `StatModifier` 通道（Buff / 装备 / 叙事共用一套）；伤害统一走 `IDamageable.TakeDamage(in DamageInfo)`。
4. **数据驱动**：配置 = ScriptableObject（`*Data` / `*SO` 后缀，`[CreateAssetMenu(menuName = "NE/Data/...")]`）；运行时按**稳定字符串 ID**（ItemId / SkillId / QuestId / CharacterId）引用，不靠直接资产引用（存档需要）。
5. **叙事系统**：节点 / 条件 / 动作是 `[Serializable]` 类 + `[SerializeReference]` 多态序列化。新条件实现 `ICondition.Evaluate(GameContext)`，新动作实现 `IStoryAction.Execute(GameContext)`；每个实现 ≤30 行；访问游戏状态**只允许**经 `GameContext`。
6. **存档**：聚合 `SaveData` DTO + Newtonsoft。任何对 `SaveData` 或叙事数据结构的改动，必须同时说明旧档兼容 / 迁移方式。
7. 编辑器专属 API（`AssetDatabase` 等）只允许出现在 `Scripts/Editor/`。
8. **不做全局单例**。确需跨场景服务时用「场景内挂载 + 事件通信」，不要 `Instance` 满天飞。

## 5. 代码风格

- 命名空间 `NarrativeEchoes.<模块>`：`Core` / `Character` / `Interaction` / `UI` / `Inventory` / `Combat` / `Quest` / `Narrative` / `Save` / `LLM` / `DebugTools` / `Editor`。命名空间与目录**一一对应**，用**块级命名空间**（花括号形式）；禁用 C# 10+ 语法（file-scoped namespace、global using 等）。
- 类 / 方法 / 属性 / 常量 PascalCase；参数 / 局部变量 camelCase；私有字段 `_camelCase` + `[SerializeField]`，禁止 public 字段暴露检视面板。
- **唯一例外**：需要被 Unity 序列化的数据类（如 `StatModifier`、`NodeData`）用 PascalCase 公共字段。
- 每类一个文件，文件名 = 类名；类与公共方法写中文 `/// <summary>`，讲意图不讲语法。
- **Unity 对象判空必须用 `== null` / `!= null`**（生命周期重载）；禁止对 `UnityEngine.Object` 使用 `?.` 和 `??`。`Keyboard.current` 等设备对象同样判空。
- 事件订阅成对出现，见 §4.2。
- 禁止运行时 `GameObject.Find` / `FindObjectOfType` / `Resources.Load`；用序列化引用 + `TryGetComponent`，组件在 `Awake` 缓存。
- `Update` 内禁止 LINQ / 字符串拼接 / `new` 分配；日志统一 `Debug.Log("[模块] ...")` 格式。
- `async` 一律 `async Task`（事件处理器除外），必须传 `CancellationToken`。
- 单一职责：单类超过约 300 行先提议拆分。

## 6. 禁止事项清单

- 禁止建议升级 Unity、更换管线、引入 ECS / DOTS
- 禁止使用 `UnityEngine.Input` 旧输入 API、`JsonUtility`、`GameObject.Find` 系列
- 禁止未经确认修改核心类公共 API（`EventBus` / `StateMachine<T>` / `CharacterStats` / `NarrativeExecutor` / `SaveManager`）；确需改动时标注「破坏性变更」并列出受影响调用方
- 禁止把 LLM 密钥写进代码或提交；只提交 example 模板（`StreamingAssets/llm_config.json` 已在 .gitignore）
- 禁止生成与「§9 当前阶段」无关的功能代码；即使用户随口提到，也应先提示偏离再给方案
- 禁止用占位伪代码（`// TODO 此处实现`）充当交付：要么完整可编译，要么明确标注「骨架，实现见后续」
- 禁止手工编辑 `.meta`、禁止提交 `Library/`、`Temp/`、`Logs/`、`obj/`
- 禁止把运行时脚本放进 `Scripts/Editor/`，反之亦然

## 7. 核心类速查（写代码前先查仓库，以实际为准）

| 类 | 路径 | 职责 | 阶段 |
|---|---|---|---|
| EventBus / GameEvents | Runtime/Core/ | 静态事件总线 + 全部 `*Event` 定义 | P1 |
| StateMachine\<T> | Runtime/Core/ | 通用状态机（战斗、任务复用） | P1 |
| CharacterStats / CharacterStatsData / CharacterStatsController | Runtime/Character/ | 属性核心（属性唯一修改入口）/ SO 配置 / Unity 桥接（惰性创建 Stats） | P2 |
| DamageInfo / DamageType / IDamageable | Runtime/Character/ | 统一伤害入口：伤害数据 `readonly struct` / 伤害类型 / `TakeDamage(in DamageInfo)`——**已完成 W3D16** | P3 |
| StatModifier / StatType / ModifierType | Runtime/Character/ | 属性修正通道，Buff / 装备 / 叙事共用一套（已完成 W3D17） | P3 |
| PlayerMovement / CameraFollow | Runtime/Character/ | 移动（对话与功能窗口打开期间锁输入，重力照常生效）与第三人称相机 | P1 |
| IInteractable / NPCInteractable / ItemPickup / PickupGlowPulse | Runtime/Interaction/ | 交互接口与实现；`PickupGlowPulse` 为拾取物点光源呼吸光效（纯表现，不改数据） | P1 |
| InteractionDetector | Runtime/Interaction/ | 范围检测 + E 键触发（对话 / 功能窗口 / 战斗及结算期间暂停检测与交互） | P1 |
| InteractionUI / PickupMessageUI / DialogueUI / ChoiceUI / CharacterStatsUI / InventoryUI / InventorySlotView / EndingSummaryPanel / EndingSummaryCatalog | Runtime/UI/ | 全部 UI 订阅者（只读数据，不改数据）；`DialogueUI` 兼作叙事对话展示/推进，`ChoiceUI` 生成选项、点选后先隐藏清理再转发、选项态 ESC 取消；`EndingSummaryPanel` 等结局演出完成后显示标题 / 结语 / 当前存档达成 x/3，只读 `GameContext`，`EndingSummaryCatalog` 为只读目录 | P2 / P5 / Week10 |
| QuestUI | Runtime/UI/ | 任务列表与详情 + 提交按钮，收到 `QuestChangedEvent` 后整体重读，不缓存进度 | P4 |
| SaveMenuPresenter / SaveSlotView | Runtime/UI/ | 三槽位存档界面（槽位选择、保存/读取/删除/刷新按钮态、覆盖/删除确认弹窗、关闭按钮；开关入口归 `WindowManager` 的 Tab） | P7（D48 完成） |
| WindowManager / BattleTriggerInteractable | Runtime/UI/ | 功能窗口统一入口（I 背包 / J 任务 / Tab 存档互斥开关、ESC 分层关闭——存档确认弹窗打开时只取消确认，对话/战斗/结算界面中拒绝打开，系统按钮与关闭按钮入口；面板显隐变化广播 `UIWindowStateChangedEvent` 驱动移动锁与交互暂停）/ 世界 E 交互开战入口（调用 `BattleInputPresenter.TryStartBattleFromWorld`） | UI 整理（D50 前） |
| BattleInputPresenter | Runtime/UI/ | 战斗 UI 表现层（常开宿主，不可随视觉层隐藏）：按钮请求战斗、状态文本中文化；`_combatRoot`（`HUDEnemy` + `BattlePanel`）由 `BattleStartedEvent` / `BattleEndedEvent` / 离开战斗驱动显隐，重开与离开按钮仅终态显示 | P3（UI 整理改造） |
| Inventory / InventorySlot / InventoryManager / ItemData / ItemType | Runtime/Inventory/ | 背包：格子容器（容量 + 跨格堆叠）+ Unity 桥接 + 物品 SO 配置 | P2 |
| BattleState / BattleUnit / TurnOrderService / CombatResolver / BattleStateMachine | Runtime/Combat/ | 战斗基础：状态枚举 / 战斗单位 / SPD 稳定排序 / 普攻结算（伤害经 `IDamageable` 提交，固定 Physical）/ 流程状态机（含 `StartBattle`、`BeginNextTurn`、`CompleteCurrentTurn`）——**已完成** | P3 |
| BattleController / EnemyAI | Runtime/Combat/ | 战斗协调器（起战斗 / 攻击请求 / 推进回合 / 判胜负 / `ExitBattle` 终态退出，已完成 W3D18–21）/ 敌人基础 AI（决策与执行分离，已完成 W3D20） | P3 |
| SkillData | Runtime/Combat/ | **最小技能配置模型**（已完成 W3D21）：`SkillId` / `DisplayName` / `Power` 三字段，零方法，供后续技能系统读取；**不实现**技能战斗效果、冷却与消耗 | P3 |
| QuestData / QuestObjectiveData / QuestItemRewardData / QuestObjectiveType / QuestState / QuestOperationResult | Runtime/Quest/ | 任务配置 SO、目标与奖励切片、状态枚举与操作结果（配置期校验只告警与就地纠正） | P4 |
| QuestManager / QuestRuntime / QuestObjectiveRuntime / QuestRewardRuntime | Runtime/Quest/ | 任务注册与生命周期（Unity 桥接）/ 运行时状态与完成判定 / 单目标进度 / 单条奖励记账 | P4 |
| NarrativeGraphData / NarrativeNode（7 种派生）/ GameContext / ICondition（5 种实现）/ IStoryAction（8 种实现） | Runtime/Narrative/ | 叙事图 SO 配置（`[SerializeReference]` 多态存储，按稳定 ID 查找与校验）/ 访问边界 / 条件（属性、物品、任务状态、剧情变量、组合 AND·OR·NOT）/ 动作（增删物品、增删属性修正、设剧情变量、接取/提交/失败任务）——**P5 已完成** | P5 |
| NarrativeExecutor / NarrativeExecutionState / NarrativeExecutionResult / NarrativePresenter | Runtime/Narrative/ | 执行器七态状态机（自动节点循环、Dialogue/Choice 挂起、100 步上限、异常转 `Failed`）/ 事件桥接（三路径互斥收口、重复请求拦截、`[NarrativePresenter]` 日志）——**P5 已完成** | P5 |
| NarrativeGraphDataEditor | Editor/NarrativeGraph/ | 自定义 Inspector：经 `SerializedProperty.managedReferenceValue` 多态创建/删除节点 | P5 |
| NarrativeGraphWindow / NarrativeGraphView / NarrativeNodeView / NarrativeNodeSearchWindow / NarrativePortView / NarrativeGraphViewFactory / NarrativeGraphValidator / GraphSaveUtility / NarrativeGraphApiProbeWindow | Editor/NarrativeGraph/ | 可视化叙事编辑器（**P6 已完成**）：GraphView 窗口与工具栏、七种节点视图与端口、右键创建与 Delete 删除、节点/连线/属性双向同步、节点位置持久化、Undo/Redo 重建画布、图结构校验（分级问题 + 点击定位）；`NarrativeGraphApiProbeWindow` 为 D36 预研探针 | P6 |
| SaveManager / SaveLoadCoordinator / SaveData（含 Player/Inventory/Quest/Narrative 四个子 DTO） / SaveSlotInfo / SaveMigrationRegistry / ISaveMigration | Runtime/Save/ | 存档文件读写（Newtonsoft、三槽位、临时文件+备份替换、`.bak` 缺失/损坏兜底并尽力修复主存档、Warning 日志、高版本不回退旧备份、版本迁移链；`CurrentVersion=1` 暂未升级，升至 V2 只需注册一个 V1→V2 迁移器）/ 场景协调器（安全点检查、采集、两阶段 Prepare→Apply→Notify 恢复）/ 槽位摘要 | P7（D47–D48 完成；2026-12-29 增补故障恢复与迁移框架） |
| LLMDialogueService / PromptBuilder / GameContextFormatter / LLMResponseParser / LLMDialogueResponse / DialogueHistory / AssistantHistoryFormat / AIInputPresenter / AIInputSession / AIRequestLease / AIInputHotkeys / AIInputPanelView / AIInputRequestRunner / FallbackDialogueProvider | Runtime/LLM/ | LLM 封装、人设 Prompt 与上下文治理（`GameContextFormatter`：任务目标进度 / 中文状态 / 剧情变量仅 `public_` 前缀或白名单可见 / 去内部 ID）、响应解析（中文报错、提取带说明文字的代码块、忽略额外字段、`favorabilityDelta` 严格范围）、助手历史默认写标准化 JSON（`AssistantHistoryFormat.PlainText` 可回退）、对话 UI（AIInputSession 管会话 / 代次 / 取消，其余为热键、显示与请求执行辅助）与离线降级；`DialogueTypewriter` 位于 Runtime/UI/ | P8（已完成，2026-12-29 上下文治理与解析器统一） |

未到阶段的类：仅在任务明确属于该阶段时才创建，并沿用上表命名。

**已固定的编辑器侧约定**：Layer `Interactable`（Day 4 创建，交互检测靠它过滤）；主沙盒场景 `TestPlayground.unity`；Canvas Scaler = Scale With Screen Size，参考分辨率 1920×1080，Match Width Or Height = 0.5；Canvas 子层固定为 `HUDRoot`（常驻 HUD）/ `NarrativeRoot`（对话与选项）/ `WindowRoot`（背包、任务、存档）/ `CombatRoot`（`HUDEnemy` + `BattlePanel`）/ `BattleControllerHost`（常开战斗表现层）；界面配色：面板 `#171B24`、次级 `#252C38`、金色强调 `#D6AD62`、正文 `#F0E8D8`、次要文字 `#A9B0BC`、HP `#C94C4C`、MP `#4B8FD8`。

**手测快捷键（Play Mode，非正式玩法键位）**：`I` 背包 / `J` 任务 / `Tab` 存档（互斥，`ESC` 关闭当前窗口或取消确认/选项）/ `E` 交互或挑战测试敌人 / `Space` 推进对话 / `F1` 掉血 20 / `F2` 回血 30 / `F3` 耗蓝 10 / `F4` 回蓝 20 / `1`、`2` 使用生命、魔力药水。`H/J/M/K` 为历史手测键，已废止。

## 8. 回复格式要求（每次都遵守）

1. **新文件**：完整文件路径 + 完整可编译代码。**修改**：文件路径 + 需改的代码块 + 插入 / 替换位置，不重复整个文件。
2. 涉及场景 / 资产配置时，附编号的点击级步骤并写出菜单路径（如 `Hierarchy → 右键 → UI → Slider`）。
3. 结尾固定两件事：① 验证步骤（点什么、Console / 画面预期）② 建议的 Git 提交信息（遵循 §10）。
4. 需求含糊时：列出假设（≤2 条），按最合理假设直接给方案，不连环追问。
5. 需求超出范围红线或当前阶段：先警告，再给裁剪版方案。
6. 回复紧凑：代码为主，解释要点式、每条 ≤5 行；用户要求深入讲解时才展开。

## 9. 当前阶段（开发者每周更新）

- 2027-01-01 **Week 10（Day 64–70）—— 正式化收尾与作品集准备完成**：P9 之后补齐正式场景命名第二轮（`Encounter_Enemy` / `Enemy_Lumina` / `Enemy_Lumina_Ult`，`Pickup_AncientKey_South/Middle/North`、`Pickup_EncryptedLog`，玩家可见文案「遭遇战敌人」）与战斗 / 背包入口；新增结局摘要面板（`EndingSummaryCatalog` / `EndingSummaryPanel` / `DuskCourtEndingUiBuilder`、`EndingStageCompletedEvent`、`WindowManager` 结局流程锁、`DuskCourtEndingStager.RestoreFollowCamera`）与 AI 对话结局变量只读感知（`PromptBuilder` 结局白名单、`GameContextFormatter` 中文语义、`AIInputPresenter.CreateDialoguePromptBuilder`）；`EditorBuildSettings` 已为 `DuskCourt.unity` index 0 启用 / `TestPlayground.unity` index 1 禁用，Build Profiles 已建 `Windows Release` 与 `Dev Sandbox`（后者独立场景列表仅 `TestPlayground.unity`），Windows Release 已构建并实机走通三结局与真实 Ollama 对话。EditMode **793 例**全绿（61 测试文件 + 1 支撑，较 P9 基线 +62）；作品集素材在 `docs/media/`（8 张精选 + 9 张补充 + 架构图 + 约 132 秒演示视频）。遗留：`TestPlayground.unity` 沙盒瘦身、`Player/CameraTarget/eye` 非触发 `BoxCollider`、`DuskCourtEndingStager._roseCrowns/_sageCrowns` 空数组、`DuskCourtAssetFactory` 1 处 `JsonUtility`、跨平台 StreamingAssets / Play Mode 自动化。详见 `docs/Week10_Retro.md`。
- 2027-01-01 **P9 正式场景与角色表现整合 V1（Week 9 · Day 57–63）—— 已完成并验收通过**：`DuskCourt.unity`（GUID `255402dab191b044383b2d328fb543b3`，426 GO / 14 PrefabInstance / 8 个 `ItemPickup`）为正式场景，`TestPlayground.unity`（GUID `b7dd4287b1b1600489587c920e8e7a36`，443 GO）保留测试夹具，两场景互无跨场景 GUID 引用；`DuskCourtSceneBuilder` 拆为 `Build Formal Dusk Court` / `Build Sandbox Dusk Court` 双入口（目标存在校验、脏场景保存询问、`OpenScene(Single)` 后路径核对、前置骨架检查先于资产烘焙、`FindSceneMainCamera` 仅接受目标场景唯一主相机、`FindSceneNarrativePresenter` 限定目标场景、烘焙后校验 `Camera.main == stageCamera`）；正式场景已移除 `CharacterStatsTestInput` / `ConsumableTestInput` / `InventoryTestListener` / `QuestTestStarter` / `TestItemHealthPotion` / `TestItemManaPotion`；`ManualTest_Enemy`、`Enemy_Slime (1)(2)`、`TestItemKey` / `TestItemKey (1)`、`TestItemEncryptedLog` 因 Builder 常量约束保留（改名须同步 `DuskCourtActorBuilder`、`DuskCourtSceneBuilder.ValidateSceneSkeleton`、`DuskCourtPickupBuilder.KeptKeyPickupNames`）；Player 为 `Player.prefab` 实例、6 个 NPC 为 `NPC_*.prefab` 实例；构建后核验场景内无悬空 `fileID`、玩家交互检测（`OverlapSphere` 2.5m，LayerMask 64 = Interactable，`queriesHitTriggers = 1`）链路自洽；EditMode **731 / 731** 全绿（用户 Unity Test Runner 复跑），静态检查 3 项通过、离线编译 0 错。遗留（未执行）：`EditorBuildSettings` 注册顺序（`DuskCourt` index 0 enabled / 沙盒 index 1 disabled）、Build Profiles（`Windows Release` / `Dev Sandbox`）、Windows Release 构建与启动验收、`TestPlayground` 沙盒瘦身、正式命名第二轮与「测试敌人」文案、`DuskCourtEndingStager._roseCrowns/_sageCrowns` 为空、`Player/CameraTarget/eye` 遗留 `BoxCollider`、`docs/SceneSeparation_FormalAndSandbox.md` 数据同步。计划、执行与验收全记录见 `docs/Week9_Retro.md`；经验：Builder 重建灯光对象会移除同对象上的 `UniversalAdditionalLightData`（URP 访问时自动补建，属预期）；`DuskCourtSceneBuilder.cs` 697 行超 300 行软阈值可拆前置检查类。
- 2026-12-29 开源工程基建与场景分离方案：`.gitattributes` 补齐二进制规则（新增 `*.star3d` / `*.ttf` / `*.otf` 及常见模型、图像、音视频、压缩包、原生库等，仍为 `binary` 标记，未启用 Git LFS）；新增 `.github/workflows/static-checks.yml` + `scripts/ci/static_checks.py`（Ubuntu runner、无 Unity 依赖），检查 `Assets/` 文件与目录 `.meta` 配对及孤儿 `.meta`、禁止入库 `Assets/StreamingAssets/llm_config.json`、非空 `apiKey`、疑似 `sk-` 密钥、`Runtime/` 未受 `#if UNITY_EDITOR` 保护的 `UnityEditor` 引用及 `async void` / `FindObjectOfType` / `GameObject.Find*`；当前仓库全部通过。`PromptBuilderTests` 的 API Key 测试夹具由原先 `sk-` 开头 20 位假密钥改为 `unit-test-secret-key-9f3a`，避免被密钥扫描误报（用例数不变）。新增 `docs/Git_LFS_Migration.md`（后续 LFS 迁移步骤，未执行）与 `docs/SceneSeparation_FormalAndSandbox.md`（正式场景 `DuskCourt.unity` 与沙盒 `TestPlayground.unity` 分离方案：6 个 NPC 抽共享 Prefab、`EditorBuildSettings` 正式 index 0 `enabled: 1` / 沙盒 index 1 `enabled: 0`、构建器拆分与回归验收；**仅方案，未改场景 YAML / `EditorBuildSettings.asset`**）。README 文档导航与已知限制同步；EditMode 仍为 **716 例**（无新增测试），待复跑。
- 2026-12-29 存档故障恢复与迁移框架：`SaveManager.Load` 在主存档缺失/为空/JSON 损坏时回退读取 `.bak`，记录 `[Save]` Warning 并尽力把备份恢复为主存档（`.restore.tmp` → 原子替换；恢复失败保留 `.bak` 继续兜底），高版本存档不属于损坏不回退旧备份；`Exists` 在主存档缺失但 `.bak` 存在时返回 `true`；`Save` 在原先无主存档的分支落盘后清理残留 `.bak`，`Delete` 同时清理 `.restore.tmp`。新增 `ISaveMigration`（`FromVersion` / `ToVersion` / `Migrate`）与 `SaveMigrationRegistry`（链式迁移、重复/非法注册校验、缺迁移器/迁移返回 null/迁移抛错均转 `InvalidDataException`、高版本拒绝），`SaveManager` 构造函数新增可选 `migrationRegistry` 与 `currentVersion`（默认 `SaveData.CurrentVersion`，旧调用兼容，无破坏性变更）；`SaveData.CurrentVersion` 保持 1、P7 存档字段与 `slot_XX.json` 结构不变。`SaveManagerTests` 16 → 34 例（+18：`.bak` 兜底 9、迁移链 9），全仓 EditMode 预期 **716 例**（698 + 18），待 Unity Test Runner 复跑。跨平台 `StreamingAssets` 配置读取仅完成设计草案 `docs/StreamingAssets_CrossPlatform_LLMConfig.md`（待用户确认方案，`LLMConfig` 运行时行为未改）。
- 2026-12-29 Prompt 上下文治理与解析器统一：`PromptBuilder`（179 行）拆出 `GameContextFormatter`（291 行）——任务增加目标进度（`1/3`）与中文状态（`InProgress → 进行中` 等），背包只输出展示名与数量（去物品 / 任务内部 ID），剧情变量默认仅 `public_` 前缀可见并支持构造器白名单，System Prompt 的格式指令统一为中文并说明额外字段会被忽略、历史 assistant 为 JSON；`LLMDialogueService` 两个构造函数新增 `AssistantHistoryFormat`（默认 `StructuredJson`：历史 assistant 写 `LLMDialogueResponse.ToHistoryJson()` 的标准 JSON，防小模型多轮退化为纯文本；`PlainText` 保留旧行为）；`LLMResponseParser` 支持提取前后带说明文字的 Markdown 代码块（内容仍严格 JSON）、静态字典缓存情绪名映射、失败文案改中文、`favorabilityDelta` 与 `LLMDialogueResponse` 构造器统一为超范围直接拒绝（删除静默 Clamp）；新增 `PromptBuilderTests` 6 例、`LLMResponseParserTests` 14 例、`LLMDialogueServiceTests` 3 例、`DialogueHistoryTests` 1 例，EditMode 预期 **698 例**（674 + 24），待 Unity Test Runner 复跑确认。
- 2026-12-29 程序集分层：引入 `NarrativeEchoes.Runtime` / `NarrativeEchoes.Editor` / `NarrativeEchoes.Tests.Editor` 三个 asmdef（`Core` / `LLM` 子程序集评估后暂缓：LLM 与 Inventory/Narrative/Quest/UI 有环）；7 个调试脚本迁入 `Runtime/DebugTools/`（命名空间 `NarrativeEchoes.DebugTools`，字段与生命周期包 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`，类壳常驻；场景引用 4 个：`Player` 的 `CharacterStatsTestInput`、`InventoryManager` 的 `ConsumableTestInput` 与 `InventoryTestListener`、`QuestTestStarter`）；`NG_*.asset` 122 处 `asm: Assembly-CSharp` 与全仓 77 处 `m_EditorClassIdentifier: Assembly-CSharp::` 已改为 `NarrativeEchoes.Runtime`（`SaveManager` 用 `TypeNameHandling.None`，旧存档不受影响）；Editor 新增 `AssemblyInfo.cs` `InternalsVisibleTo("NarrativeEchoes.Tests.Editor")`。待 Unity 打开工程后复跑 EditMode **638** 例确认。
- 上一阶段：**P8 LLM 动态对话系统 V1（Week 8 · Day 50–56）—— 已完成并验收通过（2026-12-28）**。交付：`Runtime/LLM/` 22 个脚本共 2624 行（`LLMConfig` / `LLMClient` / `LLMResponseParser` / `PromptBuilder` / `LLMDialogueService` / `DialogueHistory` / `DialogueRequestGeneration` / `FallbackDialogueProvider` / `AIInputPresenter` / `DialogueTypewriter` 等）+ `NPCInteractable` AI 对话分支 + 4 份 `NPCDialogueData_{Yan,Zhuo,Lan,Ya}` 资产 + `TestPlayground` 的 `AIDialoguePanel` / `AI Dialogue Manager` / 4 个 AI NPC（`NPC_Yan` / `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya`）与 1 个固定对话回归 NPC（`NPC_Plain`）；本机 Ollama `qwen2.5:7b` 真实模型请求通过；EditMode **607 / 607** 全绿（P7 基线 492 + 新增 115）；六项手动验收（4 NPC 真实请求、上下文影响、多轮与隔离、断网/超时/取消、传统剧情回归、P7 存档回归）全部通过；技术债 10 项见 `docs/Week8_Day56_TestReport.md` §6 与 `docs/Week8_Retro.md` §9.7（主要：`AIInputPresenter` 498 行待拆分、`DialogueTypewriter` 未接入且速度 bug、服务层/UI 自动化集成测试缺失、历史与好感不持久化、解析器错误文案英文、`response_format` 无配置开关、Android 读取 StreamingAssets 待适配）；Week 8 提交 `97587fd` / `e48ea9f` / `446c318` / `b9bd87f` / `6192797` / `7504cc6` / `2e9d89e` / `0afed0f` + 本次文档提交；复盘见 `docs/Week8_Retro.md` §9（9.1–9.7 已填，无待填写项），验收报告见 `docs/Week8_Day56_TestReport.md`。**下一阶段待用户确定**（P8 之后已完成 P9，见本节顶部 2027-01-01 条目）。此前阶段回顾：UI 整理交付：Canvas 三层结构（常驻 HUD `HUDRoot` / 功能窗口 `WindowRoot` 背包·任务·存档三选一 / 情境窗口 `NarrativeRoot`·`CombatRoot`）；新增 `WindowManager`（I/J/Tab 互斥开关、ESC 分层关闭、存档确认弹窗优先、对话/战斗/结算时拒绝打开）与 `BattleTriggerInteractable`（E 交互测试敌人开战）；`PlayerMovement` / `InteractionDetector` 订阅 `UIWindowStateChangedEvent` 统一锁输入与暂停交互；`BattleInputPresenter` 拆为常开宿主 + 视觉层 `CombatRoot`（初进场不再自动开战）；删除 `SaveMenuToggle`（Tab 归 `WindowManager`）；统一深色面板 + 金色强调配色（#171B24 / #252C38 / #D6AD62 / #F0E8D8 / #A9B0BC，HP #C94C4C / MP #4B8FD8）；HUD 血蓝条、背包格 + 详情、任务左右分栏、敌人卡片与战斗面板、对话框与选项统一、存档居中卡片与确认弹窗、槽位状态着色；CanvasScaler Match 0.5。提交 `dbea2ff`（Day1 布局与显示逻辑）、`ef118f8`（Day2 HUD/背包/任务视觉）、`a8af8a4`（Day3 战斗/叙事/存档视觉）、本次文档收尾（Day4）。UI Day1–3 已逐轮通过用户 Play Mode 验收；Runtime + 全部 EditMode 测试离线编译 0 错 0 警（未改动/新增测试，EditMode 用例数仍 492，待 Unity Test Runner 复跑）。UI 整理技术债：`WindowManager.Update` 直接读 `Keyboard.current`，P8 Day54 接入自由输入框后需在输入框聚焦时让出 I/J/Tab/ESC；`BattleInputPresenter` 397 行 / `SaveMenuPresenter` 473 行超 300 行待拆分。P7 复盘见 `docs/Week7_Retro.md`（§13.1–13.3 已填，14 项最终验收全部达成；EditMode **492 / 492**，0 失败）；下一阶段 P8 LLM 动态对话 V1 计划已入库（`docs/Week8_Retro.md`，Day 50–56，Day 50 待开始；先检查现有 `NarrativePresenter` / `GameContext` / `NPCInteractable` / `DialogueUI` 与场景 NPC 配置再定接入点；开写前不修改 `SaveData`、`NarrativeExecutor` 与现有场景，不安装新包）。P6 可视化叙事编辑器 V1 已完成（2026-12-23，Day 42 验收 12 项达成，`docs/Week6_Retro.md`）；P5/P4/P3/P2/P1 均已完成（分见 `docs/Week5_Retro.md` / `Week4_Retro.md` / `Week3_Retro.md` 等）。P7 交付：Day 43–46 DTO 与采集、`SaveManager` 三槽位 JSON（`6c603f4` / `b893ba4` / `2caaf1c` / `5f4102f`）→ Day 47 `SaveLoadCoordinator` 协调器与四系统 Prepare→Apply→Notify 恢复，战斗/叙事中禁存禁读，玩家位置朝向恢复，不重放背包新增/移除事件与任务奖励（`53abe9c` / `50c28cc` / `2d4dd76` / `3c16a4a`）→ Day 48 三槽位存档界面 `SaveSlotInfo` / `SaveMenuPresenter` / `SaveSlotView` / `SaveMenuToggle`（Tab 开关），`TestPlayground` 存档菜单重排与全中文文案，清理 `.codely-cli/` 869 文件与临时 `SaveLoadTestInput.cs`（`6f58729` / `bdb2a58` / `065e266`）→ Day 49 `GetSlotInfo` 复用 `ValidateSaveData`、`TrySave` 拒绝覆盖损坏/未知版本/结构不完整存档，三槽位隔离/覆盖/删除测试，`SaveLoadCoordinatorRestoreIntegrationTests` 4 例验证恢复失败不部分生效且不重放业务事件（`499e9af` / `e998aab` / `f5e9578` / `9568954`）；Day 49 Play Mode 端到端完整流程人工实跑通过（UI 删除旧档→掉血掉蓝→拾取生命药水×2/古老钥匙→守卫对话选「调查遗迹」→槽位 1 保存→继续改状态→退出重进 Play→读取槽位 1，HP/MP/位置/朝向/背包/任务进度一致、无重复事件、Console 无报错）。技术债：`.codely-cli` 121 MB 仍在远端历史（是否 force push 待用户决定）、`SaveResult` 枚举未落地（统一 `bool + out string error`）、`SaveMenuPresenter` 463 行 / `SaveLoadCoordinator` 497 行超 300 行待拆分、`NG_Ruins_test.asset` 3 个 D40 手测节点待清、`Assets/_Recovery/0.unity` 未清（2026-12-29 已清理）、Play 内剧情变量无写入入口（`NG_Ruins_Guard.asset` 无 Event 节点，经确认不补，变量持久化由 EditMode 覆盖）、运行时未拆 asmdef 故 Play Mode 无自动化测试
- P6 已落地（2026-12-23）：`Editor/NarrativeGraph/` 下 9 个编辑器脚本（`NarrativeGraphWindow` / `NarrativeGraphView` / `NarrativeNodeView` / `NarrativeNodeSearchWindow` / `NarrativePortView` / `NarrativeGraphViewFactory` / `NarrativeGraphValidator` / `GraphSaveUtility` / `NarrativeGraphApiProbeWindow`，约 2,292 行）＋运行时布局数据类 `NarrativeNodePositionData`（`NarrativeGraphData.NodePositions`）；新增 `NarrativeGraphValidatorTests` 12 例，全仓 EditMode **367 例**；`NG_Ruins_Guard.asset`（`ruins_guard_secret`）真实走通编辑→保存→重开→校验与 Play 两分支 / ESC 取消回归；提交记录见 `docs/Week6_Retro.md` §九（D36–D41 共 13 次提交 + `b2ee57c`）
- 已完成：P1 全部（移动、相机、交互、对话、事件总线、中文回退、打包验证）；P2 全部（属性 SO 与运行时对象、事件通知、物品 SO、背包容量与跨格堆叠、消耗品使用、拾取整合、属性与背包 UI）；P3 已落地（`StateMachine<T>`、`BattleState` 枚举、`BattleUnit`、`TurnOrderService` 同速稳定排序、`CombatResolver` 普攻结算、`BattleStateMachine` 的 `StartBattle`（含单位身份唯一性校验）/ `BeginNextTurn` / `CompleteCurrentTurn` / `ExitBattle` 与只读 `TurnOrder`、`DamageInfo` / `DamageType` / `IDamageable` 统一伤害入口、`StatModifier` / `StatType` / `ModifierType` 属性修正系统、`BattleController`（起战斗 / 普通攻击请求 / 推进回合 / 判胜负）与 `BattleStartedEvent` / `BattleEndedEvent`、`BattleInputPresenter` 战斗输入表现层（按钮选目标 / 发攻击请求 / 非玩家回合与战斗结束自动置灰）、`EnemyAI` 敌人基础 AI（决策与执行分离，只选目标不结算）与 `BattleController.RequestEnemyAttack` 敌人攻击入口、`SkillData` 最小技能配置模型（`SkillId` / `DisplayName` / `Power`，零行为）、战斗重开链路（`CharacterStats.ResetToFull` 复活并满状态、`BattleController.ExitBattle` 透传终态退出、`TestPlayground` 的 `RestartButton` 仅终态可点 + 终态中文结果提示））；P4 已落地（`QuestObjectiveType` 四值、`QuestObjectiveData` / `QuestItemRewardData` / `QuestData` 配置与三段 `OnValidate` 就地纠正、`QuestState` 六态、`QuestRuntime` / `QuestObjectiveRuntime` / `QuestRewardRuntime` 运行时三件套、`QuestManager` 注册表与运行时表 + `AcceptQuest` / `TurnInQuest` / `FailQuest`、`QuestOperationResult` 八值、`EnemyKilledEvent` 与 `DialogueRequestedEvent.NpcId` / `DialogueClosedEvent.NpcId` / `QuestChangedEvent` 事件链路、`QuestUI` 任务列表与详情 + 提交按钮、两份任务配置资产迁至 `Data/Quest`；W4 收尾 `30de956` 补 `QuestUITests` 5 例）；P5 已落地（`NarrativeNode` 七种派生节点与 `ChoiceOptionData`、`NarrativeGraphData`（按 ID 查找 + `ValidateConfiguration`）、`NarrativeGraphDataEditor`（`managedReferenceValue` 多态创建）、`GameContext`、`ICondition` 五实现（`AttributeCondition` / `HasItemCondition` / `QuestStateCondition` / `StoryVariableCondition` / `CompositeCondition`）、`IStoryAction` 八实现（增删物品、增删属性修正、设剧情变量、接取/提交/失败任务）、`NarrativeExecutionState` 七态、`NarrativeExecutionResult`、`NarrativeExecutor`（自动节点循环、Dialogue/Choice 挂起、100 步上限、异常 `try/catch` 转 `Failed`）、`NarrativePresenter`（图查找、重复请求拦截、取消/失败/完成三路径收口）、`NPCInteractable` 发 `NarrativeRequestedEvent`、`DialogueUI` 叙事对话与进入 Choice 收起、`ChoiceUI`（生成按钮、点选先隐藏清理再转发、ESC 取消 `CancelCurrentChoice`）、`GameEvents` 叙事事件（含 `DialogueAbortedEvent`）、`PlayerMovement` / `InteractionDetector` 订阅中止事件、`ChoiceButtonPrefab.prefab` 与示例资产 `NG_Ruins_Guard.asset`（`ruins_guard_secret`）并挂到 `TestPlayground`）——合计 **355 例 EditMode 单测**（P2 62（含属性事件 3）+ 属性重置 3 + 战斗与状态机 69 + DamageInfo 10 + StatModifier 15 + BattleController 22 + EnemyAI 5 = 186 基线；P4 新增 81：`QuestRuntimeTests` 18 + `QuestManagerTests` 21 + 事件集成 11 + 击杀事件 3 + 奖励 8 + UI 9 + 配置校验 11 = 267；W4 收尾 `QuestUITests` 5 → 272；P5 新增 83：图配置 10 + 条件 39 + 动作 12 + 执行器 13 + Presenter 6 + 选项 UI 3）
- P3 当周约束：只新建 Week3 计划内的类。`SkillData` 仅最小配置模型（`SkillId` + 数值字段），**不实现**技能释放、冷却、消耗与战斗效果；`DamageInfo` / `IDamageable` 已于 D16 完成，`StatModifier` 已于 D17 完成，Buff 持续时间 / 叠层 / 回合结束自动移除不在本周
- 通用三条铁律（P3 起，继续生效）：
  1. 配置（SO）只读，运行时状态放纯 C# 对象，二者不混
  2. 同对象内部状态变化用 C# `event`，跨系统通知才上 `EventBus`
  3. 新 `[SerializeField]` 字段一律 `_camelCase`，改名必配 `[FormerlySerializedAs]`
- 已知问题 / 待办（P3 遗留，未逐条复核）：
  1. `ItemRemovedEvent.RemaingAmount` 字段名拼写错误，改名需同步存档字段与迁移
  2. `StatsTest` / `CharacterStatsTestUI` / `HealthEventBusListener` 均未挂场景，P3 迁测试程序集或清理（2026-12-29 已连同其余 4 个调试脚本迁入 `Runtime/DebugTools/` 并以 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 隔离，可随时清理）
  3. 序列化字段尚无 `[FormerlySerializedAs]`（铁律 3 已要求，下次动核心字段名之前必须补）
  4. `CharacterStats.OwnerId` 取自配置资产，同一个 `CharacterStatsData` 被多个敌人复用时 ID 相同；P3 需要多敌人时在 `CharacterStatsController` 加覆盖字段
  5. 背包格位无图标（无美术资源），当前以底色 + 名称 + 数量表达；P3 换图标时只改 `InventorySlotView`
  6. 字体资产 `NotoSansSC SDF.asset` 是 **Dynamic** 模式（`m_AtlasPopulationMode: 1`），Play 时会把烘焙字形写回磁盘，每次约 1840 行；仓库里保留的是字形表为空的 6.4 KB 版本。已在本机对该文件设置 `git update-index --skip-worktree`，本地烘焙不再污染 `git status`。**要修改字体设置（图集尺寸 / 回退列表 / 采样字号）必须先 `git update-index --no-skip-worktree`**，改完提交再重新设置，否则改动不会进入版本库
- 已关闭待办（W3D17）：`StartBattle` 已校验重复 `UnitId` 与「同一 `BattleUnit` 出现在两阵营」；`ExitBattle()` 已补，仅允许从 `Victory` / `Defeat` 回到 `None`，参战名单与行动顺序**刻意保留**供战报读取
- 裁定记录：移除请求量超过持有量时，**按持有量全部移除并返回实际移除数**（与《第二周开发计划》Day 13「一个都不删」相反），理由见 `docs/Week2_Retro.md` 第六节；`Add` 返回**实际入包数**（计划 7.4 表格按「剩余未放入数」表述，以本文件为准）；容量不足时**接受能放下的部分**，不整体拒绝
- 属性修正四条裁定（W3D17）：① 公式 `(基础值 + 加法修正和) × (1 + 乘法百分点和)`，乘法修正的 `Value` 是**百分点**（10 = +10%），多个乘法**先求和再乘一次**；② 取整 `MidpointRounding.AwayFromZero`，27.5 → 28、22.5 → 23；③ 结果**钳到 0**，负属性不进战斗公式；④ `StatType` 只开 Attack / Defense / Speed，HP / MP 上限与 Willpower / Luck 本期不参与修正
- P4 当周约束（已结束）：只新建 Week4 计划内的类。`ReachLocation` 目标类型仅占位、无检测逻辑；经验奖励按 Day 26 裁定本周不加字段；`QuestEntryView` 未创建（计划允许「确有需要时」才拆分）
- P4 关键裁定：
  1. 「任务已完成」⇔「奖励已到账」只定义在 `QuestRuntime.Complete` 一处，绕过 `QuestManager` 也造不出「完成了但没发奖」的任务
  2. 收集目标订阅 `ItemPickedUpEvent`，**不订阅** `ItemAddedEvent`——奖励发放同样会让背包增物，用它会让 A 任务的奖励推进 B 任务的收集目标
  3. 一次性击杀事件的唯一发布点在 `BattleController.ExecuteBasicAttack`：进入方法时目标必然存活，结算后目标已死等价于本次攻击造成的「存活 → 死亡」转移，一次击杀只发一次
  4. 空目标**不算**完成（配置错误，永远做不完），空奖励**算**已满足（只是不需要给东西），两者刻意相反
  5. 背包放不下时任务停在 `ReadyToTurnIn` 并返回 `RewardNotGranted`；已入包部分记在 `QuestRewardRuntime`，下次只补剩余，不重复发放
  6. `QuestChangedEvent` 只带 `QuestId`、不带状态与进度：进度推进时状态可能不变（`InProgress → InProgress`），订阅方一律重读，不缓存事件里的数据
- 测试约定（EditMode，重要）：本项目 `MonoBehaviour` 均无 `[ExecuteInEditMode]`，EditMode 测试不在 Play 循环内，`AddComponent` **不会**驱动 `Awake` / `OnEnable`；`SendMessage` 会被 `ShouldRunBehaviour()` 断言拦截并产生 error 日志，导致整条用例判红。凡「在 `OnEnable` 里建立订阅」的组件，其测试必须用反射直调方法本体，否则表现为「该推进的用例停在 0、只断言不推进的用例假绿」。`SaveManager` / `DialogueService` 的同类测试会复现此问题
- P4 已知技术债：
  1. `EnemyKilledEvent` 只在 `BattleController` 发布，战斗外伤害源（技能 / 持续伤害 / 陷阱）不会推进击杀目标；届时需把发布点下沉到 `CharacterStats` 的死亡转移处
  2. `QuestUI` 详情区按「待提交 → 进行中 → 任意」自动选中，多任务并存时无手动切换
  3. `QuestTestStarter` 与 `QuestUI` 职责重叠（前者在 `Start` 里自动接取），UI 支持接取后应移除
  4. 漏配 `InventoryManager` 时用 `LogWarning` 而非 `LogError`：`LogError` 会让覆盖该路径的 EditMode 用例整条判红，且失败已由返回值 `RewardNotGranted` 表达
- P5 当周约束（已结束）：只新建 Week5 计划内的类；`SkillData` 不扩展；GraphView（P6）、存档（P7）、LLM（P8）一律不做；`ChoiceOptionData` 暂不加条件字段；`EndNode.EndingId` 只保存不消费
- P5 关键裁定：
  1. 配置与运行时严格分离：`NarrativeGraphData`（SO）只读保存 `NarrativeId` / `StartNodeId` / `[SerializeReference] List<NarrativeNode>`；`NarrativeExecutor` 保存 `State` / `CurrentNodeId` / `CurrentDialogue` / `CurrentChoice`；`GameContext` 只作访问边界（持 `CharacterStats` / `InventoryManager` / `QuestManager` + 剧情变量），不复制业务状态
  2. 条件与动作分开：`ICondition.Evaluate(GameContext)` 无副作用，空上下文返回 false；`IStoryAction.Execute(GameContext)` 只调现有公开 API（`InventoryManager.AddItem` / `CharacterStats.AddModifier` / `QuestManager` 等），当前返回 `void`、失败仅 `LogWarning`；新增条件/动作各自加实现文件与测试，单实现 ≤30 行
  3. 三路径事件语义：正常到 End 才发 `DialogueClosedEvent(NpcId)`（任务系统据此推进 `TalkToNPC`）；ESC 取消与执行失败发 `DialogueAbortedEvent`，只解锁输入与交互、不发 `DialogueClosedEvent`；UI 收口统一由 `NarrativeDialogueEndedEvent` 通知。EventBus 同步发布，所有出口先清 Presenter 引用/标志再发事件，`OnDialogueAborted` 以 `HasActiveNarrative()` 守卫防覆写终态
  4. 不重复启动：运行中重复 `NarrativeRequestedEvent` 由 `NarrativePresenter.HasActiveNarrative()` 拦截并经 `[NarrativePresenter]` 告警；`NarrativeExecutor.StartNarrative` 自身也拒绝 `Running` / `WaitingForDialogue` / `WaitingForChoice`
  5. 选项界面：点选先 `Hide()` 并清理按钮（`SetActive(false)` 后再 `Destroy`，防帧末销毁残留），再转发 `NarrativeChoiceSelectedEvent`；进入 Choice 时 `DialogueUI` 收起对话面板但保留输入锁；选项态 ESC 由 `ChoiceUI.Update` 检测并调用 `CancelCurrentChoice()`，对话框不再重复响应
- P5 已知技术债与待办：
  1. **选项条件未实现**：`ChoiceOptionData` 无 `Condition`，`NarrativePresenter.PresentCurrentChoiceIfNeeded` 展示全部选项
  2. **`EndingId` 未消费**：到 End 只置 `Completed`，无结局记录/解锁/事件；示例资产 `node_end` 孤立带 `normal_ending`，`end_a` / `end_b` 的 `EndingId` 为空
  3. **动作失败无结构化结果**：`void Execute` + `LogWarning`，部分动作日志缺 `[模块]` 前缀；执行器不能据此中断或回滚
  4. **`ValidateConfiguration()` 未自动调用且不完整**：不查引用完整性、可达性、孤立节点与 `EndingId`；`StartNarrative` 不校验 `graph.NarrativeId` 与请求 ID 一致；`StopNarrative` 不判断当前状态
  5. **测试缺口**：`AddItemAction` / `SetStoryVariableAction` 无专属用例；目标节点缺失无自动化用例；NPC → Presenter → UI 全链路依赖手动 Play
  6. **剧情变量不跨叙事持久化**：每次请求 `new GameContext`，变量只在单次叙事存活；存档留 P7
  7. **EditMode 输入注入限制**：`KeyboardState + QueueStateEvent + InputSystem.Update()` 注入 ESC 后 `wasPressedThisFrame` 恒为 false（编辑器更新步数恢复），自动测试直调 `CancelCurrentChoice()`，真实 ESC 手动 Play 验证；要自动化需引入 Input System 测试程序集
  8. **命名与体量**：`NarrativePresenter.OnNarrativeChoiceSeleted` 拼写错误；`NarrativePresenter.cs` 405 行超 300 行建议；约 308 行残留注释掉的调试日志
  9. **仓库卫生**：`Assets/_Recovery/` 与 `Assets/_Recovery.meta` 已被 `d18bac1` 提交入库（2026-12-29 已清理并加入 `.gitignore`）
- P6 当周约束（已结束）：只做编辑器与叙事数据同步，未改 `NarrativeExecutor` / `NarrativeGraphData` 的运行语义（仅新增 `NarrativeNodePositionData` 与 `NodePositions` 布局数据）；Condition 的 `ICondition` 对象与 Event 的 `Actions` 列表仍在 Inspector 编辑；未引入任何新包
- P6 关键裁定：
  1. 节点视图持真实 `NarrativeNode` 引用：每次修改先 `Undo.RecordObject(_graphData)` → 改字段 → `EditorUtility.SetDirty` → 刷新摘要；`PopulateView` 期间用 `_isPopulating` 禁止画布回调改数据
  2. 节点位置属于编辑器布局数据，存 `NarrativeGraphData.NodePositions`（按 `NodeId` 关联），不写进 `NarrativeNode`；旧资产缺位置时按三列网格默认布局，首次拖动时补写
  3. Choice 每个选项对应独立输出端口（`userData = "Options[i].NextNodeId"`）；选项增删走后端 `RebuildFromData()` 整图重建以重排端口；新建 Choice 默认带一个空选项，`OptionId` 在节点内唯一生成
  4. 撤销/重做由 `NarrativeGraphWindow` 统一订阅 `Undo.undoRedoPerformed` 重建画布并清空校验面板；节点创建/删除、连线、属性、选项、移动都必须接入 `Undo.RecordObject`
  5. 校验只读：`NarrativeGraphValidator` 不修改资产，返回 `Error` / `Warning` 分级问题与 `NodeId`；UI 支持点击定位，不自动修复
- P6 已知技术债与待办：
  1. Condition 的 `ICondition` 对象与 Event 的 `Actions` 列表仍只能在 Inspector 编辑，窗口内未提供
  2. `NarrativeGraphView.cs` 936 行、`NarrativeNodeView.cs` 466 行、`NarrativeGraphValidator.cs` 293 行，超/接近 300 行建议按职责拆分
  3. 选项增删会重排 `Options[i]` 索引并整图重建；后续若需保留选项既有连线，应改为稳定 ID 端口映射
  4. `NG_Ruins_Guard.asset` 的 `node_start` 无位置记录，首次打开可能压住 `node_dialogue`
  5. `Assets/_Recovery/0.unity`（7299 行）与 `.meta` 已被 `d18bac1` 提交入库（2026-12-29 已移除并加入 `.gitignore`）
  6. P5 遗留技术债（选项条件未实现、`EndingId` 未消费、剧情变量不跨叙事持久化、`OnNarrativeChoiceSeleted` 拼写等）本周未处理
- （AI 规则：所有方案优先服务当前阶段目标；跨阶段需求按 §8.5 处理）

## 10. Git 提交规范

格式 `type: 中文描述`，type ∈ feat / fix / docs / refactor / chore / test。
示例：`feat: 添加回合制战斗状态机`。建议的提交信息必须单行、动词开头、≤30 字。
单人开发走 `main` 主干；每周至少 push 一次；提交前确认 `git status` 无 `Library/`。

## 11. 参考文档与已裁定差异

| 文档 | 位置 | 用途 |
|---|---|---|
| 开发计划表（6 页 xlsx） | 桌面 `叙事回响_NarrativeEchoes_开发计划.xlsx` | 101 条任务、需求对照、技术架构、工程规范、交付清单；**只作总纲参考，周计划一律以仓库 `docs/Week*_Retro.md` 为准** |
| 第一周开发计划 | 桌面 `叙事回响_第一阶段_第一周开发计划.docx` | Day 1–7 的每日知识点 / 操作 / 代码 / 验收 |
| 第二周开发计划 | 桌面 `叙事回响_第二周开发计划_角色属性与背包V1.docx` | Day 8–14 的每日知识点 / 操作 / 代码 / 验收 |
| 第二周复盘 | 仓库 `docs/Week2_Retro.md` | Day 8–14 实际结果与 P2 四条裁定理由（计划见上表第二周 docx） |
| 第三周计划与复盘 | 仓库 `docs/Week3_Retro.md` | P3 回合制战斗 Day 15–21 每日任务、范围红线、完成标准；周末在同一文件补复盘 |
| 第三周计划（阅读副本） | 桌面 `叙事回响_第三周开发计划_回合制战斗V1.docx` | `docs/Week3_Retro.md` 的排版副本，仅供阅读；**内容以仓库为准** |
| 第四周计划与复盘 | 仓库 `docs/Week4_Retro.md` | P4 任务系统 Day 22–28 每日任务、范围红线、完成标准；周末在同一文件补复盘 |
| 第四周计划（阅读副本） | 桌面 `叙事回响_第四周开发计划_任务系统V1.docx` | `docs/Week4_Retro.md` 的排版副本，仅供阅读；**内容以仓库为准** |
| 第五周计划与复盘 | 仓库 `docs/Week5_Retro.md` | P5 叙事运行时 Day 29–35 每日任务、范围红线、完成标准；周末在同一文件补复盘 |
| 第五周计划（阅读副本） | 桌面 `叙事回响_第五周开发计划_叙事运行时V1.docx` | `docs/Week5_Retro.md` 的排版副本，仅供阅读；**内容以仓库为准** |
| 第六周计划与复盘 | 仓库 `docs/Week6_Retro.md` | P6 可视化叙事编辑器 Day 36–42 每日任务、范围红线、完成标准；周末在同一文件补复盘 |
| 第六周计划（阅读副本） | 桌面 `叙事回响_第六周开发计划_可视化叙事编辑器V1.docx` | `docs/Week6_Retro.md` 的排版副本，仅供阅读；**内容以仓库为准** |
| 第七周计划与复盘 | 仓库 `docs/Week7_Retro.md` | P7 存档系统 V1（Save System）Day 43–49 每日任务、范围红线、关键技术决策、文件交付与复盘占位；周末在同一文件补复盘 |
| 第七周计划（阅读副本） | 桌面 `叙事回响_第七周开发计划_存档系统V1.docx` | `docs/Week7_Retro.md` 的排版副本，仅供阅读；**内容以仓库为准** |
| 第八周计划与复盘 | 仓库 `docs/Week8_Retro.md` | P8 LLM 动态对话系统 V1（Day 50–56）每日任务、架构设计、技术红线、测试预算、Git 规划；§9 已完成复盘（9.1–9.7）；验收报告见 `docs/Week8_Day56_TestReport.md` |
| 暮色回声庭剧情设定（V2） | 仓库 `docs/Story_DuskCourt.md` | 提灯人设定、三票=三钥匙、五幕流程、四段证词与三结局、剧情变量表、任务/场景数据改动、叙事图节点 ID 速查 |
| 第八周计划（阅读副本） | 桌面 `叙事回响_第八周开发计划_LLM动态对话系统V1.docx` | `docs/Week8_Retro.md` 的排版副本，仅供阅读；**内容以仓库为准** |
| 本文件 | Unity 工程根目录 `AGENTS.md` | AI 协作契约，冲突时以此为准 |

**已裁定的差异（不必再问）**：

1. 目录结构：采用 `Runtime/` + `Editor/` 分包，废弃平铺的 11 个脚本子目录。计划表「技术架构」页已同步。
2. 命名空间：`NarrativeEchoes.*`（**不是** `NE.*`），与第一周文档示例代码一致。
3. 事件方案：`EventBus` 静态事件总线，保留 `ItemPickup` 的静态事件写法属于过渡态，Day 5 统一改掉。
4. 版本说明：2023.2 LTS 从未存在，本项目为 Unity 6.3（6000.3.28f1）。
5. 不采用 `EventBus<T>` 泛型静态类（第二周大纲方案）：现有 `EventBus` 一个字典即可统一清空、可枚举调试，且 `where T : struct` 挡住装箱；泛型版每种 T 一份静态字段，无法统一生命周期管理。
6. 物品配置类名 `ItemData`（不是 `ItemDataSO`）；拾取用现有 `ItemPickup`（不新建 `WorldItemPickup`）；属性配置类名 `CharacterStatsData`（不是 `CharacterBaseData`）。
7. 使用消耗品统一为 `InventoryManager.UseConsumable`（不写 `UseHealthPotion`），同时处理回血与回蓝。
8. 事件定义一律集中在 `Core/GameEvents.cs`，业务模块的命名空间不放事件结构体。
9. **周计划唯一事实源是仓库 `docs/Week*_Retro.md`**（第三周起）。桌面同名 docx 仅为阅读副本，冲突时以仓库 Markdown 为准；改计划只改仓库文件，桌面副本按需重新导出，AI 不主动导出。

## 12. 变更记录

| 日期 | 版本 | 变更 |
|---|---|---|
| 2027-01-01 | 1.38 | **Week 10 正式化收尾与作品集素材（Day 64–70）**：正式命名第二轮与战斗 / 背包入口、结局摘要面板（`EndingSummaryPanel` / `EndingSummaryCatalog` / `DuskCourtEndingUiBuilder`）与 `WindowManager` 结局流程锁、`EndingStageCompletedEvent` / `RestoreFollowCamera`、AI 结局变量白名单；`Dev Sandbox` 独立场景列表修复；新增 `docs/Week10_Retro.md` 与 `docs/media/`（8 张精选 + 9 张补充截图、架构图、约 132 秒演示视频及索引）；同步更新 README、Story §8、SceneSeparation、Week9 后续更新说明；EditMode **793 例**（+62）。 |
| 2026-12-31 | 1.37 | **清理孤儿 `Assets/_Project/UI.meta`**：`Assets/_Project/UI/` 本地为空目录、git 不跟踪空目录，导致 CI 静态检查报孤儿 .meta。已删除 `UI.meta` 与空目录，UI 美术源文件统一放 `Art/Fonts`、`Art/Sprites`、`Art/Textures/Portraits`；同步修正本文档 §3 目录树与 README 目录树。 |
| 2026-12-31 | 1.36 | **通用局部表面呼吸发光（Shader Graph）**：新增 `Art/Shaders/LocalEmissionBreath.shadergraph`（URP Lit，着色器名 `Shader Graphs/LocalEmissionBreath`）：`Time.Time × _PulseSpeed → Sine → Remap [-1,1]→[0,1]` 得呼吸波 `wave`，`UV → GradientNoise(Scale=_NoiseScale)` 得有机噪声并以 `_NoiseStrength` 与 `wave` 混合，`Lerp(_EmissionColorDim, _EmissionColorBright, breath)` 做双色渐变后乘 `_EmissionIntensity`；局部遮罩 = UV 遮罩贴图 `_EmissionMask.R`（默认白） × 物体空间球形遮罩 `Lerp(1, saturate(1 - |ObjectPos - _LocalMaskCenter| / _LocalMaskRadius), _LocalMaskStrength)`（Strength=0 关闭，=1 时仅在网格局部球域发光，无需贴图），结果输出 `SurfaceDescription.Emission`，`_BaseColor` 接 `BaseColor`。新增通用遮罩 `Art/Textures/Shared/EmissionBreathMask_Noise.png`（原 KeyGemEmissionMask 迁移，可平铺 fBm 脊状灰度图）与两套通用材质 `Art/Materials/Shared/LocalEmissionBreath_Azure.mat`（青蓝预设，钥匙宝石用，原 CourtKeyGemGlow.mat 迁移并保留 GUID）、`LocalEmissionBreath_Amber.mat`（暖金预设，柱上宝石等暖色体）；`DuskCourtAssetFactory.PrepareAll` 新增 `CreateLocalEmissionBreathMaterials`/`CreateBreathMaterial`（缺着色器/遮罩抛错）与 `LoadSharedMaterial`；`DuskCourtPickupBuilder` 的 `Gem` 改用 `LocalEmissionBreath_Azure`；`TestPlayground.unity` 三把钥匙（`Pickup_AncientKey_01`、`TestItemKey`、`TestItemKey (1)`）宝石渲染器材质引用不变（GUID 保留）；峰值发光 > 1 交给场景已启用的 Bloom（`SampleSceneProfile`：threshold 1、intensity 0.25、scatter 0.5、highQualityFiltering 开）。EditMode 用例数不变（716）。 |
| 2026-12-30 | 1.35 | **药水拾取物微光光效**：新增 `Runtime/Interaction/PickupGlowPulse`（点光源强度按世界相位错开做呼吸，仅表现不改数据）；`DuskCourtPickupBuilder.BuildPotion` 为每个药水在 `Visual/GlowLight` 下生成点光源（生命暖红 `(1, 0.42, 0.34)`、法力青蓝 `(0.36, 0.64, 1)`，范围 2.6、强度 0.72–1.3 呼吸，无阴影）并绑定脉冲组件；`DuskCourtAssetFactory` 与 `CourtPotionCoral.mat` / `CourtPotionAzure.mat` 提高药水自发光强度（高于 1）让液体在暮色中发亮；`TestPlayground.unity` 为 6 个药水拾取物（`Pickup_HealthPotion_01/02`、`Pickup_ManaPotion_01/02`、`TestItemHealthPotion`、`TestItemManaPotion`）注入 `GlowLight` 子物体，重跑构建器可复现；EditMode 用例数不变（716）。 |
| 2026-12-29 | 1.34 | **开源工程基建与场景分离方案**：`.gitattributes` 补齐 `*.star3d`、`*.ttf`、`*.otf` 与模型 / 贴图 / 音视频 / 压缩包 / 原生库等二进制规则（不启用 LFS、不改历史）；新增 `.github/workflows/static-checks.yml` 与 `scripts/ci/static_checks.py`（Ubuntu、无 Unity License、秒级）执行 `.meta` 配对与孤儿检查、本地配置 / 非空 `apiKey` / 疑似 `sk-` 密钥扫描、`Runtime/` 下 `UnityEditor` 引用保护（支持嵌套 `#if` 与 `#else` / `#elif` 条件求值）与 `async void` / `FindObjectOfType` / `GameObject.Find*` 禁用检查；将 `PromptBuilderTests` 测试夹具改为不含 `sk-` 前缀的 dummy 值以保持规则零白名单。新增 `docs/Git_LFS_Migration.md`（大文件清单与后续 `git lfs migrate import` 操作说明，未执行）与 `docs/SceneSeparation_FormalAndSandbox.md`（现状盘点、6 个 NPC 清单、NPC Prefab 复用、正式场景 `DuskCourt.unity` 与纯沙盒 `TestPlayground.unity` 内容划分、`EditorBuildSettings` 顺序、构建器改造、回归验收与风险；仅文档，未改场景 YAML 与 `EditorBuildSettings.asset`）。README 同步。 |
| 2026-12-29 | 1.33 | **存档故障恢复与版本迁移框架**：`SaveManager.Load` 增加 `.bak` 自动兜底——主存档缺失/为空/JSON 损坏且 `.bak` 可读时回退读取、记录 Warning 并尽力恢复主存档（失败保留备份继续兜底）；高版本存档不支持时不回退旧备份；`Exists` 将仅存 `.bak` 视为存在；`Save` 在无主存档分支成功后清理残留 `.bak`，`Delete` 清理 `.restore.tmp`。新增 `ISaveMigration` 与 `SaveMigrationRegistry`（当前空链，`SaveData.CurrentVersion` 仍为 1，不改 P7 字段与 `slot_XX.json` 结构；未来 V2 好感度/长期记忆只需注册 V1→V2 迁移器并在 `CreateDefault` 挂接）；`SaveManager` 新增可选构造参数 `migrationRegistry` / `currentVersion`（向后兼容）。`SaveManagerTests` +18（`.bak` 兜底恢复 9、迁移链/注册校验 9），EditMode 预期 **716 例**（698 + 18）。新增跨平台 `StreamingAssets` 配置读取设计草案 `docs/StreamingAssets_CrossPlatform_LLMConfig.md`（保持 `LLMClient` 的 `HttpClient` 红线，待确认后再实施）。 |
| 2026-12-29 | 1.32 | **Prompt 上下文治理与响应解析器统一**：`PromptBuilder`（286 → 179 行）拆出 `GameContextFormatter`（291 行）。任务输出目标进度（如 `1/3`）与中文状态（`未解锁 / 可接取 / 进行中 / 待提交 / 已完成 / 已失败`），背包只输出展示名与数量，不再向提示词暴露物品 / 任务内部 ID。剧情变量默认只注入 `public_` 前缀变量，并支持 `PromptBuilder(IEnumerable<string>)` / `GameContextFormatter(IEnumerable<string>)` 白名单，隐藏变量不再原样倾倒；无可见变量时输出「当前没有可公开的剧情变量」。`ResponseFormatInstruction` 统一为中文，并说明额外字段会被忽略、`favorabilityDelta` 范围 [-5, 5]、历史 assistant 为同格式 JSON。`LLMDialogueService` 新增 `AssistantHistoryFormat`（默认 `StructuredJson`：助手历史写 `LLMDialogueResponse.ToHistoryJson()` 标准化 JSON，减少 `qwen2.5:7b` 等多轮后退化为纯文本；`PlainText` 保留旧行为，两构造函数末尾新增可选参数）。`LLMResponseParser`：`RemoveMarkdownCodeBlock` 支持代码块前后带说明文字及开闭围栏在同一行的单行形式（未闭合 / 代码块内夹带说明仍判失败，严格 JSON 不放松）；情绪名映射改为静态 `Dictionary`（消除每次 `TryParseEmotion` 的 `Enum.GetNames` 分配）；错误文案全部中文化；额外未知字段按提示词约定忽略并补用例；`favorabilityDelta` 统一严格契约——解析器拒绝超范围，`LLMDialogueResponse` 构造器改为抛 `ArgumentOutOfRangeException`（删除 `ClampFavorabilityDelta`）。测试新增 24 例（`PromptBuilderTests` +6：任务进度与中文状态、物品去 ID、剧情变量可见性 / 全隐藏 / 白名单、不含 API Key；`LLMResponseParserTests` +14：带说明文字代码块 3、未闭合 / 夹带说明拒绝、额外字段忽略、中文报错、构造器范围与边界、`ToHistoryJson` 往返；`LLMDialogueServiceTests` +3：第二轮请求发送结构化历史、`PlainText` 开关、非法格式枚举，并同步首轮历史断言为结构化 JSON；`DialogueHistoryTests` +1：结构化 JSON 助手内容原样保留；EditMode 预期 **698 例**（674 + 24），待 Unity Test Runner 复跑确认。README / AGENTS 计数与说明同步。 |
| 2026-12-29 | 1.31 | **拆分 AIInputPresenter、修复并接入 DialogueTypewriter**：`DialogueTypewriter` 迁至 `Runtime/UI/`（命名空间 `NarrativeEchoes.UI`，GUID 不变），`TypeRoutine` 改为按 `Time.unscaledDeltaTime` 累加计算可见字数（修复每帧至少前进 1 字导致的速度退化，处理 `totalCharacters == 0` 与未激活 / 关闭逐字边界），`Awake` 未配置 `_targetText` 时取自身 `TMP_Text`。`AIInputPresenter`（498 → 299 行）拆出 `AIInputSession`（纯 C#：当前 NPC、开关、请求代次、CTS、并发拒绝、`IsCurrent` / `EndRequest` 隔离）、`AIRequestLease`（代次 + NPC + 取消令牌源所有权）、`AIInputHotkeys`（ESC / 任意键点击跳过 / Enter 提交，规避输入法组合与 Shift+Enter）、`AIInputPanelView`（文本、按钮、输入框、逐字显示）、`AIInputRequestRunner`（上下文 → 租约 → 服务 → 展示 / 降级）；发送成功后清空输入框，AI 与降级回复逐字播放，请求开始 / 关闭时停止旧动画，点击或按键跳过（`CompleteImmediately`）；ESC 关闭只发 `DialogueAbortedEvent`，`WindowManager.HandleEscape` 注释说明与对话面板的 ESC 互斥关系；按钮监听统一在 `Awake` 绑定、`OnDestroy` 解绑；配置失败状态栏仅显示简短中文提示，`detail` 只写日志。新增 `AIInputSessionTests` 17 例（会话开关、并发拒绝、代次失效、取消不降级、切换 NPC 隔离、租约释放与 Dispose），EditMode 预期 **674 例**，待 Unity Test Runner 复跑确认；场景 `ReplyText` 需手动挂载 `DialogueTypewriter`（未挂载时整段显示）。 |
| 2026-12-29 | 1.30 | **LLM 服务层可测性与配置脱敏**：`LLMDialogueService` 新增注入 `LLMClient` 重载（`ownsClient` 默认 `false`，外部客户端不被越权释放；原构造函数签名保留且自建客户端由服务释放）；`PromptBuilder` 仍为可注入参数。`LLMConfig` 新增 `useJsonMode`（默认 `true`，旧配置缺省按 `true`，`llm_config.example.json` 同步），`LLMDialogueService` 为 `false` 时不发送 `response_format`。`LLMConfig.CreateDefault()` 改为本机 Ollama（`provider=1`、`http://localhost:11434/v1`、`qwen2.5:7b`、空 Key），与 `Validate()` 语义一致。`TryLoad` / `TryLoadFromPaths` 新增带 `out string detail` 重载：`error` 为不含本机路径的 UI 提示，`detail` 含完整路径仅用于日志（`AIInputPresenter` 已分开使用）。新增 `LLMDialogueServiceTests` 15 例，`LLMConfigTests` 更新并新增 4 例（共 19 例），EditMode 预期 **657 例**，待 Unity Test Runner 复跑确认。 |
| 2026-12-29 | 1.29 | **公开仓库合规与模板残留清理**：新增 `docs/THIRD_PARTY_ASSETS.md` 第三方资产台账，按方案 A（个人非商业作品集展示）保留教程来源美术与音频并登记来源、授权状态与再分发边界；补 `Assets/_Project/Art/Fonts/NotoSansSC-OFL.txt`（OFL 1.1，Adobe 2014–2021 版权行）；清理 `Assets/_Recovery/`、`Assets/TutorialInfo/`、`Assets/Readme.asset`、`Assets/Scenes/`（`SampleScene.unity` 与空 Materials）与旧 `Assets/宝箱/` 及全部对应 `.meta`，`ProjectSettings.asset` 的 `templateDefaultScene` 置空，`.gitignore` 增加 `/[Aa]ssets/_Recovery/`；来源文档移除本机路径并补授权状态；图书与代码测试未改（EditMode 仍 638 例）。 |
| 2026-12-28 | 1.28 | **暮色回声庭剧情完善（V2，P1 文本 + P2 场景数据）**：确立「提灯人 + 三票赞成 = 三把钥匙、芽无钥匙」设定；`NG_Ruins_Guard` 开场补身份并接入任务「回声失声」（`AcceptQuestAction` 对已接取/已完成幂等），加集齐钥匙后的复谈分支；四份证词各扩为 3 句、澜的日志内容并入证词；`NG_DuskCourt_Endings` 扩写核心引导与三结局，封存/重启增加证词未听全时的二次确认分支，三结局前写入 `ending_seal_reached` / `ending_restart_reached` / `ending_retell_reached`；场景钥匙 5→3（`DuskCourtPickupBuilder.PruneExtraKeyPickups` 兜底）；四份 NPC 人设知识边界补「封存后各缺一块、留声灯是封存前证词」；`NPC_Plain` 台词与任务文案更新；新增 `docs/Story_DuskCourt.md`；`DuskCourtNarrativeTests` / `NarrativeActionTests` 同步更新（Unity Test Runner 待复跑） |
| 2026-12-28 | 1.27 | **P8 LLM 动态对话系统 V1 收官（Week 8 · Day 50–56）**：`Runtime/LLM/` 22 脚本 2624 行 + 4 份 NPC 人设资产 + `TestPlayground` AI 对话面板/AI Dialogue Manager/4 个 AI NPC/1 个固定对话 NPC；`HttpClient` + 超时 + 取消 + 代次隔离 + `DialogueHistory` 原子提交 + `FallbackDialogueProvider` 离线降级 + `response_format` JSON 模式；EditMode **607 / 607** 全绿（P7 基线 492 + 新增 115）；本机 Ollama `qwen2.5:7b` 六项手动验收全部通过（4 NPC 真实请求、上下文、多轮隔离、异常与取消、传统剧情、P7 存档）；`docs/Week8_Retro.md` §9 补齐并新增 `docs/Week8_Day56_TestReport.md`；提交 `97587fd` / `e48ea9f` / `446c318` / `b9bd87f` / `6192797` / `7504cc6` / `2e9d89e` / `0afed0f` + 本次文档提交；技术债 10 项（见验收报告 §6） |
| 2026-12-27 | 1.26 | **场景 UI 整理阶段完成（UI Day1–4，Week 8 前置）**：Day1 `dbea2ff` 重构 Canvas 为 HUDRoot / NarrativeRoot / WindowRoot / CombatRoot / BattleControllerHost 五段，新增 `WindowManager`、`BattleTriggerInteractable`、`UIWindowStateChangedEvent`、`BattleExitedEvent`，`BattleInputPresenter` 拆宿主与视觉层并去自动开战，`PlayerMovement` / `InteractionDetector` 接入窗口锁与战斗暂停，删除 `SaveMenuToggle`；Day2 `ef118f8` 统一配色与 CanvasScaler Match 0.5，HUD 血蓝条与 `CharacterStatsUI` 填充绑定，背包格选详情（`InventorySlotView` / `InventoryUI`）、任务左右分栏与金色提交按钮；Day3 `a8af8a4` 敌人卡片 HUD、底部战斗面板、宽对话框与选项遮罩、存档居中卡片与确认弹窗，`SaveSlotView` 按空/有效/损坏着色，改写 `SaveSlot.prefab` 与 `ChoiceButtonPrefab.prefab`；Day4 完成快捷键/互斥/ESC 分层/输入锁审计与分辨率核算（16:9 / 16:10 / 4:3 / 5:4 / 21:9 逻辑尺寸均容纳全部面板），更新 §7 类速查与手测键（`SaveMenuToggle` 移除、新增 `WindowManager` 等）、`docs/Week8_Retro.md` 前置说明与 §9.4；三轮 Play Mode 验收通过，EditMode 用例数未变（492，离线编译 0 错 0 警，待 Test Runner 复跑）；已知：`WindowManager` 快捷键在输入框聚焦时需让位（P8 Day54 处理） |
| 2026-12-27 | 1.25 | **第八周计划入库**：新增 `docs/Week8_Retro.md`（P8 LLM 动态对话系统 V1，Day 50–56：本周目标与交付清单、LLM 模块架构与新增目录、七天每日计划、技术红线、测试预算 56–70 例、Git 提交规划、项目能力进度、开发顺序决定与复盘占位）；桌面生成阅读副本 `叙事回响_第八周开发计划_LLM动态对话系统V1.docx`；§9 注明 P8 计划已入库、Day 50 待开始；未创建任何 LLM 代码，未修改 `SaveData` / `NarrativeExecutor` / 现有场景，未安装新包 |
| 2026-12-27 | 1.24 | **P7 存档系统 V1 收官（W7D49）**：`GetSlotInfo` 复用 `ValidateSaveData`、`TrySave` 拒绝覆盖损坏/未知版本/槽位结构不完整存档（`499e9af`、`e998aab`）；补充三槽位隔离/覆盖/删除与恢复失败保护集成测试（`f5e9578`、`9568954`），全仓 EditMode **492 / 492 通过**（W6 基线 367 + W7 新增 125 例）；Day 49 Play Mode 端到端完整流程实跑通过（UI 删除旧档→掉血掉蓝→拾取→守卫对话分支→槽位 1 保存→改状态→退出重进→读取，状态一致、无重复事件、Console 无报错）；`docs/Week7_Retro.md` §13.1–13.3 填齐、14 项最终验收全部达成；§9 更新为 P7 已完成、下一阶段 P8 待开始；技术债：`.codely-cli` 121 MB 远端历史待定、`SaveResult` 枚举未落地、`SaveMenuPresenter`/`SaveLoadCoordinator` 超 300 行、Play 流程剧情变量无写入入口（本期不补 Event 节点，EditMode 覆盖） |
| 2026-12-27 | 1.23 | **W7D47–D48 完成与文档同步**：D47 补齐 `SaveLoadCoordinator`（`TrySave/TryLoad/TryDelete/GetSlotInfo`）、四系统两阶段恢复（Prepare→Apply→Notify）与 `PlayerMovement.ApplyLoadedTransform`，战斗/叙事中禁存禁读，Play Mode 验证 `slot_01.json` 保存读取一致，提交 `2d4dd76`、`3c16a4a`；D48 新增 `SaveSlotInfo`、`SaveMenuPresenter`、`SaveSlotView`、`SaveMenuToggle`，重排 `TestPlayground` 存档菜单与 `SaveSlot.prefab` 并替换全部中文文案，Tab 打开/关闭、三槽位独立保存/读取/删除/确认，修复 `BeginConfirmation` 空面板与 `GetSlotInfo` 边界、统一 `_camelCase` + `FormerlySerializedAs`、日志中文；清理 `.codely-cli/`（`bdb2a58`）并将 `SaveLoadTestInput.cs` 移出版本库；新增 `SaveLoadCoordinatorSlotInfoTests` 7、`SaveSlotViewTests` 6、`SaveMenuPresenterTests` 5，全仓 EditMode **472 / 472 通过**；`docs/Week7_Retro.md` §13.2 Day 47–48 已填；技术债：`.codely-cli` 121 MB 仍在远端历史（是否改写待定）、`SaveResult` 枚举未落地、`SaveMenuPresenter`/`SaveLoadCoordinator` 超 300 行；§7 补存档相关类条目，§9 更新为 P7 进行中（Day 49 待做） |
| 2026-12-24 | 1.22 | **W7D47 恢复接口层补全（任务 + 剧情）**：`GameContext._storyVariables` 改可整体替换，新增 `RestoreStoryVariables(IReadOnlyList<StoryVariableSaveData>)`（禁空白 / 重复 key，先建新字典再替换）；`QuestRuntime` 新增 `RestoreRuntimeState(int state, IReadOnlyList<QuestObjectiveSaveData>, IReadOnlyList<QuestRewardSaveData>)`（禁 `Locked`/`Available`、目标与奖励数量须与配置一致、`CurrentAmount ∈ [0, RequiredAmount]`、`GrantedAmount ∈ [0, RequiredAmount]`、`ReadyToTurnIn`/`Completed` 须目标全完成、`InProgress`/`Failed` 不得已全完成、`Completed` 须奖励全部到账，全部校验后再写入并设 `State`）；`QuestObjectiveRuntime.RestoreCurrentAmount`、`QuestRewardRuntime.RestoreGrantedAmount`；`QuestManager.RestoreFromSave(QuestSaveData)` 在临时字典逐条构造并验证 `QuestRuntime`，全部通过才替换 `_quests`，成功后逐任务发 `QuestChangedEvent` 供 UI 刷新，不发奖励、不推进目标；新增 `GameContextRestoreTests` 7 例、`QuestManagerRestoreTests` 3 例，EditMode **435 / 435 通过**（较 `1.21` 增 10 例）；仍未做：`SaveResult` 枚举、`SaveManager` 两阶段恢复编排与 `LoadGame`、玩家位置恢复、整链失败回滚验证；技术债同上：`NG_Ruins_test.asset` 夹带 3 个 D40 手测节点待清理、`Assets/_Recovery/0.unity` 待清理 |
| 2026-12-24 | 1.21 | **W7D43–D47（部分）已提交并推送**：新增 `Runtime/Save/` 下 DTO（`SaveData` / `PlayerSaveData` / `InventorySaveData` / `QuestSaveData` / `NarrativeSaveData` / `SaveDataCollector` / `SaveManager`）与 6 个测试文件共 58 例；`CharacterStats.Modifiers`、`GameContext.StoryVariables` 增只读视图；`SaveManager` 实现三槽位 JSON 读写、临时文件 + 备份替换、版本校验与损坏文件拒绝（`TypeNameHandling.None`）；`Packages/manifest.json` 安装 `com.unity.nuget.newtonsoft-json`；D47 新增恢复接口 `CharacterStats.RestoreRuntimeState`（校验 HP/MP 与修正合法性后一次性替换，复用现有血量/法力事件）、`Inventory.RestoreSlots`（校验容量、物品注册、堆叠上限后整体替换，不发任何背包事件）、`InventoryManager.RestoreFromSave`（校验 `Capacity` 与 `ItemId` 可在配置表查到），配套 `CharacterStatsRestoreTests` 10 例 + `InventoryRestoreTests` 14 例；EditMode **425 / 425 通过**（P6 基线 367 + W7 新增 58），`InventoryRestoreTests` 首轮 SetUp 数组属性误用 `objectReferenceValue` 已修；D47 剩余（`SaveResult` 枚举、`SaveManager` 两阶段恢复编排与 `LoadGame`、任务/剧情/位置恢复、UI 刷新）与 D48–D49 待继续；技术债：`NG_Ruins_test.asset` 夹带 3 个 D40 手测节点待清理、`Assets/_Recovery/0.unity` 待清理 |
| 2026-12-23 | 1.20 | **第七周计划入库**：新增 `docs/Week7_Retro.md`（P7 存档系统 V1（Save System），Day 43–49：本周目标、DTO/Json 存档架构、范围红线、七天每日计划、6 条关键技术决策、文件交付清单、10 条风险与应对、教学与 Git 节奏、额外建议、项目路线、正式开始前检查与复盘占位）；桌面生成阅读副本 `叙事回响_第七周开发计划_存档系统V1.docx`；§9 注明 P7 计划已入库、Day 43 待开始（先做运行时数据接口映射表）；未创建任何 P7 代码，未安装新包 |
| 2026-12-23 | 1.19 | **W6D42 收官**：P6 可视化叙事编辑器 V1 完成；Day 42 最终验收 12 项全部达成，EditMode **367/367 通过**（P5 355 + `NarrativeGraphValidatorTests` 12）；补齐 D39 右键创建节点（`NarrativeNodeSearchWindow` + 画布右键菜单 + `CreateNode`）与 D40 节点属性编辑（`NarrativeNodeView` 卡片内 Dialogue Speaker/Text、Choice 选项、End EndingId 写回数据），Choice 新建默认带 `option_1` 且卡片可增删选项；修复校验面板切资产残留、空 `NodeId` 显示 `[]`、结果面板无滚动、Undo/Redo 后未重建画布、连线创建 Undo 标签写反；`NG_Ruins_Guard.asset` 真实改文本/改选项目标→保存→关闭重开→Validate 0 错误 0 警告，Play 两分支与 ESC 取消回归通过；`docs/Week6_Retro.md` §九补齐汇总、Day 37–42 每日记录、12 项验收核对与第六周提交记录；§7 补 P6 编辑器类条目，§9 标为 P6 已完成并补 P6 关键裁定与技术债；提交 `b2ee57c` 与本次文档提交已推送 `origin/main` |
| 2026-12-21 | 1.18 | **第六周计划入库**：新增 `docs/Week6_Retro.md`（P6 可视化叙事编辑器 V1，Day 36–42，含本周目标/范围/不做清单、已有代码复用表、GraphView API 预研约束、计划新增的 9 个 Editor 文件结构、每日任务与验收、六大知识点、8 条风险、交付清单与复盘填写占位）；桌面生成阅读副本 `叙事回响_第六周开发计划_可视化叙事编辑器V1.docx`；§9 注明 P6 计划已入库、Day 36 待开始；未创建任何 P6 代码，未安装新包 |
| 2026-12-21 | 1.17 | **W5D35 收官**：P5 数据驱动叙事运行时 V1 完成；**355 例** EditMode 单测全绿（起点 272 → 355，叙事 +83：图配置 10 + 条件 39 + 动作 12 + 执行器 13 + Presenter 6 + 选项 UI 3）；第五周 9 次提交（`3984056` → `9af4e5c`，96 文件 +5,217 / −6）已推送 `origin/main`；手动 Play 跑通对话 → Choice → 分支 → End 与选项态 ESC 取消；`docs/Week5_Retro.md` §十一补齐汇总、Day 29–35 每日记录、33 项完成标准核对（29 项达成、4 项部分达成）、未完成事项、9 条技术债与 9 条提交记录；§7 补 P5 类条目与 `NarrativeGraphDataEditor`、`ChoiceUI`；§9 标为 **P5 已完成**，补 P5 五条关键裁定与九条技术债；下周进 P6（GraphView 前先做半天 Unity 6.3 API 预研） |
| 2026-12-15 | 1.16 | **第五周计划入库**：新增 `docs/Week5_Retro.md`（P5 数据驱动叙事运行时 V1，Day 29–35 每日任务、七种节点、GameContext / ICondition / IStoryAction / NarrativeExecutor、范围红线 10 条、关键技术裁定 6 条、完成标准 33 项、复盘填写占位）；桌面生成阅读副本 `叙事回响_第五周开发计划_叙事运行时V1.docx`；§9 注明 P5 计划已入库、Day 29 待开始；未开始任何 P5 编码 |
| 2026-12-14 | 1.15 | **W4D28 收官验收**：P4 完成标准 12 条全部达成；**267 例** EditMode 单测全通过（基线 186 → 267，本周 +81）；`TestPlayground` 端到端 Play 跑通（自动接取「帮助村庄」→ 对话 1/1 → 拾取生命药水 2/2 → 击败 3 只史莱姆 3/3 → 待提交 → 提交 → 获得魔力药水 ×1 → 已完成）；补 `QuestDataTests` 11 例覆盖配置期校验（此前只有离线手工断言，仓库内无防线）；`docs/Week4_Retro.md` §九补齐汇总、Day 22–28 每日记录、遗留技术债与 9 条提交记录；§9 标为 **P4 已完成**，并新增 P4 六条关键裁定、EditMode 生命周期测试约定与 4 条技术债；下周进 P5 叙事运行时 |
| 2026-12-10 | 1.14 | **W3D21 收官验收**：§7 完成标准 15 条全部达成；186 例 EditMode 单测全通过；`TestPlayground` 手动走完探索 / 交互对话 / 拾取入包 / 消耗品使用 / 战斗全流程（Victory、Defeat、终态禁用、重新开始）；`File → Build Profiles → Windows` 构建版实机运行正常（输入、中文、战斗均无回归）。`docs/Week3_Retro.md` §七补验收结论、§十补齐周汇总与 Day 15–21 每日记录（本周 33 条提交、脚本 +1564 / −9、测试 62 → 186）；§9 阶段标为 **P3 已完成**，下周进 P4 |
| 2026-12-10 | 1.13 | W3D21 收尾：补战斗重开链路 —— `CharacterStats.ResetToFull`（逐字段赋值而非 `Heal`，因为 `Heal` 对 `IsDead` 单位直接返回，复活只能绕过它；已满状态不发通知）、`BattleController.ExitBattle` 透传（仅从 Victory / Defeat 回到 None，列表保留供战报）、`BattleInputPresenter` 复用同一 `BattleController` 实例并新增 `RestartButton`（仅终态可点）、终态补「战斗结果：胜利 / 失败」中文提示；`EnemyStats` 的 `CharacterId` 由 `ManualEnemy` 改为 `Enemy`，`PlayerStats` 数值同步入库；测试 180 → 186 例（`CharacterStatsEventTests` 3 → 6、`BattleControllerTests` 19 → 22）；`SkillData` 与 `Quest` 未动 |
| 2026-12-10 | 1.12 | W3D21：新增最小技能配置模型 `SkillData`（`SkillId` / `DisplayName` / `Power` 三字段，无方法、不引用属性与战斗类型，因此不承担任何执行职责；空 ID / 空显示名仅 `OnValidate` 告警，`Power` 用 `[Min(0)]`）；示例资产 `Data/Skills/Skill_BasicSlash`（`skill_basic_slash` / 基础斩击 / 10）；顺带清理 `TestPlayground` 中 Day18 遗留的 `BattleManualTest` 空对象；补完 Day20 遗留的 3 项 `SkillData` 验收；不新增单测（纯数据容器无分支），基线保持 180 例 |
| 2026-12-09 | 1.11 | W3D20：新增 `EnemyAI`（敌人回合按名单顺序选首个存活玩家，只决策不结算）；`BattleController` 增 `PlayerUnits` 只读视图与 `RequestEnemyAttack`，与 `RequestAttack` 收敛为私有 `ExecuteBasicAttack` 共用四步校验，阵营判定合并为 `ContainsUnit`；`BattleInputPresenter` 在开局与攻击后驱动敌人回合；测试 171 → 180 例（`EnemyAITests` 5 + `BattleControllerTests` 13 → 19）；`SkillData` 仍未创建，Day 21 前补齐 |
| 2026-12-09 | 1.10 | W3D19：新增 `BattleInputPresenter`（uGUI 按钮选目标并发 `RequestAttack`，非玩家回合 / 战斗结束自动置灰）；`BattleControllerTests` 补 2 例（非参战单位被拒、敌人回合攻玩家被拒）并补强死亡目标用例，13 → 15 例；删除临时验收工具 `BattleManualTestDriver`（已被表现层取代、无任何引用）；单测 169 → 171 例 |
| 2026-12-09 | 1.9 | W3D18：新增 `BattleController`（`StartBattle` / `RequestAttack` / `EndCurrentTurn` + `IsBattleOver`），只做流程协调，伤害仍走 `CombatResolver`；`BattleStateMachine` 补 `PlayerUnits` / `EnemyUnits` 只读视图供判阵营；`GameEvents` 增 `BattleStartedEvent`（参战人数）与 `BattleEndedEvent`（`IsVictory`）；§7 `BattleController` 标为已完成；单测 156 → 169 例（`BattleControllerTests` 13） |
| 2026-12-08 | 1.8 | W3D17：新增 `StatModifier` / `StatType` / `ModifierType`，`CharacterStats` 改为「基础值 + 修正集合」计算最终属性，提供 `AddModifier` / `RemoveModifier`（同 ID 去重、空 ID 与 null 拒绝、移除不存在返回 false）；明确取整 `AwayFromZero`、结果钳 0、乘法百分点先求和四条裁定；`CharacterStats` 引 `UnityEngine` 仅为 `[SerializeReference]`；单测 141 → 156 例（新增 `StatModifierTests` 15） |
| 2026-12-08 | 1.7 | W3D17：`StartBattle` 增单位身份唯一性校验（同实例 / 同 `UnitId`，含跨阵营，`HasDuplicateUnit` + 两份名单共用 `HashSet`）；新增 `ExitBattle()`，仅从 `Victory` / `Defeat` 回到 `None`，三个列表保留供战报；§9 阶段标 Day 17、关闭 2 条待办；单测 130 → 141 例（`BattleStateMachineTests` 30 → 41：+4 唯一性校验、+7 `ExitBattle`） |
| 2026-12-07 | 1.6 | W3D16 收口：`CombatResolver.ApplyBasicAttack` 改经 `IDamageable` 提交伤害（`new DamageInfo(attacker.UnitId, damage, DamageType.Physical)`），`CharacterStats.TakeDamage(int)` 保持唯一实现；`CombatResolverTests` 补事件总线隔离与 3 例（一次攻击一次通知 + `OwnerId` 归属、三连击三次通知、攻击不成立不发通知）；§7 `DamageInfo` / `DamageType` / `IDamageable` 与 §9 同步标为已完成；单测 117 → 130 例（战斗与状态机 55 → 58，新增 DamageInfo 10） |
| 2026-12-07 | 1.5 | 阶段切到 **P3 进行中（Day 16）**；§7 类速查拆出「战斗基础 5 类（已完成）」与 `DamageInfo` / `IDamageable` / `StatModifier` / `BattleController` / `EnemyAI`（标注落地周次），新增 `SkillData` 最小配置模型条目并声明不实现战斗效果；§9 补 P3 当周约束与 2 条待办（重复 `UnitId` / 跨阵营重复单位、终态缺 `ExitBattle`）；§11 参考文档表补第二周 docx 与 `docs/Week2/3/4_Retro.md` 三份，并注明第三、四周计划以 xlsx 为准、不另设 docx；单测 62 → 117 例 |
| 2026-12-06 | 1.4 | 属性事件补 `OwnerId`（`CharacterStatsData.CharacterId` 驱动）；背包面板改格位化网格（`InventorySlotView` + 场景模板，未绑定时降级为文字列表）；单测 59 → 62 例 |
| 2026-12-06 | 1.3 | 背包改为格子容器（`List<InventorySlot>`：20 格上限 + 单格上限 + 跨格堆叠）；类速查 `InventoryItem` → `InventorySlot`；补「`Add` 返回实际入包数」「容量不足接受部分入包」两条裁定；单测 43 → 59 例 |
| 2026-12-03 | 1.2 | 阶段切到 P2；类速查补 CharacterStatsData / CharacterStatsController / Inventory / InventoryItem / InventoryManager / ItemData / 三个 UI；补第二周 4 条裁定（EventBus 不重写、类名、UseConsumable、事件归属）；补 §9 三条铁律 |
| 2026-12-01 | 1.1 | 目录改 Runtime/Editor 分包；命名空间 `NE.*` → `NarrativeEchoes.*` 并补 `Interaction`；事件方案具体化为 EventBus；类速查对齐第一周实际类名；补已批准依赖清单与编辑器侧约定；修正 GraphView / Build Profiles / 输入资产路径描述 |
| — | 1.0 | 初版 |
