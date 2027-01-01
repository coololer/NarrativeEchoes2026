# 正式场景与沙盒场景分离方案

> 状态：**方案（2026-12-29 起草），后续已按本方案落地**。§1 的现状盘点与 452 GO / 716 例等数据为方案时口径，不代表当前仓库状态。
> 进展（2027-01-01）：`DuskCourt.unity` 已创建（GUID `255402dab191b044383b2d328fb543b3`）并完成夹具清理，`TestPlayground.unity` 保留原 GUID 与测试夹具；`DuskCourtSceneBuilder` 拆为 `Build Formal Dusk Court` / `Build Sandbox Dusk Court` 双入口；`EditorBuildSettings.asset` 已设为 `DuskCourt.unity` index 0 启用、`TestPlayground.unity` index 1 禁用；Build Profiles 已建立 `Windows Release`（DuskCourt）与 `Dev Sandbox`（独立场景列表，仅 `TestPlayground.unity`）；正式命名第二轮（`Encounter_Enemy` / `Enemy_Lumina` / `Enemy_Lumina_Ult`、`Pickup_AncientKey_*`、`Pickup_EncryptedLog`）与「遭遇战敌人」文案已完成；Windows Release 已构建并实机验证。
> **仍未执行**：`TestPlayground.unity` 沙盒瘦身（移除正式演出对象）。最新测试口径为 793 例，详见 `docs/Week9_Retro.md`、`docs/Week10_Retro.md`。
> 目的：把当前一体化场景拆成「正式可玩/作品集演示场景」与「纯开发沙盒场景」，为后续正式关卡整理、构建发布与回归验收给出可执行计划。

## 1. 现状盘点

### 1.1 构建配置

`ProjectSettings/EditorBuildSettings.asset` 已配置为：

| 序号 | 场景 | enabled | GUID |
|---:|---|---:|---|
| 0 | `Assets/_Project/Scenes/DuskCourt.unity` | 1 | `255402dab191b044383b2d328fb543b3` |
| 1 | `Assets/_Project/Scenes/TestPlayground.unity` | 0 | `b7dd4287b1b1600489587c920e8e7a36` |

`m_configObjects` 中只挂载了 `com.unity.input.settings.actions`（Input System 配置），场景分离不影响它。下表「现状盘点」为方案时（仅 `TestPlayground` 一体化场景）的记录，仅作历史参考。


### 1.2 TestPlayground 的混合现状

`TestPlayground.unity` 约 1.22 MB、42,431 行、32 个根对象、452 个 GameObject，实际由两类内容叠加而成：

1. **DuskCourt 正式纵切片**：由 `Assets/_Project/Scripts/Editor/Presentation/DuskCourtSceneBuilder.cs`（菜单 `NarrativeEchoes/Presentation/Build Dusk Court Slice`）驱动 `Environment / Actor / Stage / Narrative / Pickup / Ui / ArchiveUi / Audio` 等构建器写入。
2. **P1–P8 验收测试夹具与调试组件**：`QuestTestStarter`、`TestItemHealthPotion`、`TestItemManaPotion`、`ManualTest_Enemy`，以及挂在 `Player`、`InventoryManager` 上的 `CharacterStatsTestInput`、`ConsumableTestInput`、`InventoryTestListener`。

还有一组**历史命名遗留**：部分带 `Test` 前缀的对象实际上已被正式剧情依赖，不能按名字直接删除：

| 对象 | 实际职责 | 证据 / 配置 |
|---|---|---|
| `NPC_Gatekeeper`（原 `TestNPC`） | 正式序幕「守门者·砚」 | `npc_ruins_guard`，`_narrativeId: ruins_guard_secret`，`DuskCourtNarrativeBuilder.GuardRootName = "NPC_Gatekeeper"`；见 `docs/Story_DuskCourt.md` §2。Day 60（2026-12-31）已在沙盒完成改名 |
| `TestItemKey`、`TestItemKey (1)`、`Pickup_AncientKey_01` | 三把正式钥匙（南庭 / 中庭 / 北庭） | 坐标 `(-5, 0.5, 5.37)`、`(-0.39, 0.5, 20.4)`、`(-3.3, 0.5, 33.7)`；`DuskCourtPickupBuilder.KeptKeyPickupNames` 明确保留这三个名字 |
| `TestItemEncryptedLog` | 正式「加密日志」拾取物 | 坐标 `(7.82, 0.5, 5.37)`，澜的证词与「共述」结局的前置条件 |

### 1.3 验收测试 NPC 清单（6 个根对象）

| 场景对象 | `_npcId` | 交互模式 | 人设资产 / 叙事 | 视觉子预制体 | 位置 | 剧情定位 |
|---|---|---|---|---|---|---|
| `NPC_Yan`（砚） | `yan` | AI | `NPCDialogueData_Yan`（GUID `a44f…`） | `mon_mossling.prefab` | `(-3, 1, 4.5)` | 正式 AI 守护者 |
| `NPC_Zhuo`（灼） | `zhuo` | AI | `NPCDialogueData_Zhuo`（GUID `8df6…`） | `mon_emberkit.prefab` | `(3, 1, 4.5)` | 正式 AI 守护者 |
| `NPC_Lan`（澜） | `lan` | AI | `NPCDialogueData_Lan`（GUID `a0cd…`） | `mon_dewfin.prefab` | `(-6, 1, 9)` | 正式 AI 守护者 |
| `NPC_Ya`（芽） | `ya` | AI | `NPCDialogueData_Ya`（GUID `df3a…`） | `mon_vespera_baby.prefab` | `(6, 1, 9)` | 正式 AI 守护者 |
| `NPC_Plain`（地方守卫） | `plain_guard` | 固定对话 | 世界观引导台词 | `mon_vespera.prefab` | `(5, 1, -1)` | 正式固定对话 NPC |
| `NPC_Gatekeeper`（守门者·砚，原 `TestNPC`） | `npc_ruins_guard` | 叙事图 | `NG_Ruins_Guard`；`ruins_guard_secret` | `mon_vespera_ult.prefab` | `(0.06, 1, 12.41)` | 正式序幕 / 任务入口（历史上是 P5 测试夹具） |

结论：6 个 NPC 既是 Day54–56 的验收夹具，也是 `Story_DuskCourt.md` 的正式角色。分离时**不应删除**，而是抽成共享 Prefab 供两个场景复用；正式场景里只清理命名与调试依赖。

> 进展（Day 60，2026-12-31）：6 个 NPC 已在 `TestPlayground.unity` 完成 Prefab 抽取（`Assets/_Project/Prefabs/Characters/NPC/` 下 6 个 Prefab，场景中已就地转为 Prefab 实例），`TestNPC` 已改名 `NPC_Gatekeeper`，构建器常量与 `NPCPrefabTests` 同步；见 `docs/Week9_Retro.md` Day 60 执行结果。

### 1.4 其余对象归类

- **正式内容（应保留在正式场景）**：`Main Camera`、`Directional Light`、`Ground`、`Ground (1)`、`Player`、`Canvas`（HUD / `NarrativeRoot` / `WindowRoot` / `CombatRoot`）、`EventSystem`、`InventoryManager`、`QuestManager`、`NarrativePresenter`、`SaveSystem`、`AI Dialogue Manager`、`DuskCourtAudioHost`、`EchoCourtVisuals`、`DuskCourtStage`、`DuskCourtNarrative`（`CoreInteractable` + 4 盏 `Testimony*` 留声灯）、`DuskCourtPickups`（2 瓶生命药水、2 瓶法力药水、北庭钥匙）、`Enemy_Slime (1)` / `Enemy_Slime (2)`。
- **战斗入口**：`ManualTest_Enemy` 是场景里唯一挂 `BattleTriggerInteractable` 的对象（`_enemyName: 测试敌人`），承担正式探索→战斗入口，但命名与提示文案仍是测试口径。
- **纯测试夹具（只留在沙盒）**：`QuestTestStarter`（`quest_help_village`）、`TestItemHealthPotion`（数量 2）、`TestItemManaPotion`，以及 3 个调试组件：`Player` 上的 `CharacterStatsTestInput`、`InventoryManager` 上的 `ConsumableTestInput` / `InventoryTestListener`。`TestItemHealthPotion` / `TestItemManaPotion` 不在 `DuskCourtPickups` 构建器产物内，正式药水补给已由 `Pickup_HealthPotion_01/02`、`Pickup_ManaPotion_01/02` 覆盖。
- **当前风险**：发布构建若直接打包 `TestPlayground`，会把验收 NPC、`QuestTestStarter`、测试物品、测试敌人文案一并带入；虽然调试脚本字段已由 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 保护，但组件壳与场景对象仍存在，且作品集演示时层级命名满是 `Test*`。

## 2. 目标结构

| 场景 | 路径 | 职责 | 是否进发布包 |
|---|---|---|---:|
| 正式场景 | `Assets/_Project/Scenes/DuskCourt.unity`（**新建**，新 GUID） | 作品集演示 / 可玩主线：暮色回声庭五幕、三结局、6 个正式 NPC、4 盏留声灯、回响核心、正式拾取物、探索战斗、存档 | 是（index 0） |
| 沙盒场景 | `Assets/_Project/Scenes/TestPlayground.unity`（保留路径与 GUID） | 开发自测：灰盒地形 + 核心系统 + 全部调试输入 + 6 个 NPC 验收夹具 + 测试物品 / 任务入口 / 手动战斗入口 | 否（Build 列表保留但 `enabled: 0`） |

约束：
- 两场景都只通过 **共享 Prefab / ScriptableObject / 稳定字符串 ID** 复用内容，**禁止跨场景序列化引用**。
- `TestPlayground.unity` 保留原 GUID，避免历史文档、构建脚本、截图记录中的路径引用失效。
- 所有场景创建 / 清理在 Unity 编辑器内完成（或扩展构建器脚本），**不手改 `.unity` YAML**。

## 3. Prefab 复用方案

### 3.1 已有可复用 Prefab（继续使用）

`Prefabs/Characters/Guardians/*.prefab`（9 个）、`Prefabs/Characters/LiyinRodin.prefab`、`Prefabs/Environment/DuskCourt/prop_sacred_tree.prefab`、`Prefabs/ChoiceButtonPrefab.prefab`、`Prefabs/SaveSlot.prefab`。当前 `TestPlayground` 已实例化 14 个 Prefab 实例（角色 11、树 1、存档槽 3），分离后两场景继续引用同一批资产。

### 3.2 新增 NPC Prefab（本次分离的核心复用单元）

在 `Assets/_Project/Prefabs/Characters/NPC/` 下为 6 个 NPC 各建一个 Prefab（保留原 `.asset` 人设与 `NPCInteractable` 序列化字段）：

| Prefab | 根组件配置 | 视觉子对象 |
|---|---|---|
| `NPC_Yan.prefab` | `NPCInteractable`：`_npcId=yan`、`_useAIDialogue=1`、`_aiDialogueData=NPCDialogueData_Yan` | `mon_mossling.prefab` |
| `NPC_Zhuo.prefab` | `zhuo` / AI / `NPCDialogueData_Zhuo` | `mon_emberkit.prefab` |
| `NPC_Lan.prefab` | `lan` / AI / `NPCDialogueData_Lan` | `mon_dewfin.prefab` |
| `NPC_Ya.prefab` | `ya` / AI / `NPCDialogueData_Ya` | `mon_vespera_baby.prefab` |
| `NPC_Plain.prefab` | `plain_guard` / 固定台词 | `mon_vespera.prefab` |
| `NPC_Gatekeeper.prefab` | `npc_ruins_guard` / 叙事图 `ruins_guard_secret` | `mon_vespera_ult.prefab` |

- 建法：在场景中选中现成根对象 → 拖入 Project 窗口生成 Prefab（保留 GUID 引用）→ 两个场景都改为实例化同一 Prefab，再删除场景里的散件根对象。
- 正式场景中 `TestNPC` 实例命名为 `NPC_Gatekeeper`（同步修改 `DuskCourtActorBuilder` / `DuskCourtNarrativeBuilder.GuardRootName`）；沙盒中可继续叫 `TestNPC` 或同样改名，只要构建器常量一致。**（已完成：Day 60 沙盒与构建器均已改用 `NPC_Gatekeeper`）**
- 可选：把 4 盏留声灯 + `CoreInteractable` 抽成 `TestimonyLamp.prefab` / `DuskCourtCore.prefab`，把 3 把钥匙 + 加密日志抽成拾取物 Prefab；第一轮先抽 NPC，降低风险。

### 3.3 数据资产引用原则

- NPC 的 AI 人设通过 `NPCDialogueData` 资产引用，不复制人设资产。
- 叙事图通过 `NarrativePresenter._narrativeGraphs` 引用 `Data/Narrative/NG_*.asset`；沙盒若保留 `TestNPC` 的 `ruins_guard_secret` 回归，必须至少保留 `NG_Ruins_Guard`（以及 `NG_Ruins_test`，如仍被使用）。
- 物品通过 `ItemData` 资产引用；Spawn / 位置差异属于场景实例覆盖，不复制数据资产。

## 4. 两场景内容规划

### 4.1 正式场景 `DuskCourt.unity`

保留 1.2 节/1.4 节列出的正式系统与美术内容：
- 环境与表现：`EchoCourtVisuals`、`DuskCourtStage`、`DuskCourtAudioHost`、灯光、Ground。
- 玩法与 UI：`Player`、`Canvas`（全部正式面板）、`EventSystem`、`InventoryManager`、`QuestManager`、`NarrativePresenter`、`SaveSystem`、`AI Dialogue Manager`（含 `AIInputPresenter`、`DialoguePortraitPresenter`、`ReplyText` 上的 `DialogueTypewriter`）。
- 正式 NPC：6 个 NPC Prefab 实例（`NPC_Yan`、`NPC_Zhuo`、`NPC_Lan`、`NPC_Ya`、`NPC_Plain`、`NPC_Gatekeeper`）。
- 正式叙事 / 拾取物：`DuskCourtNarrative`（`CoreInteractable` + `TestimonyYan/Zhuo/Lan/Ya`）、`DuskCourtPickups` + 三把钥匙 + 加密日志。
- 战斗：`Enemy_Slime (1)`、`Enemy_Slime (2)` 与探索战斗入口（由 `ManualTest_Enemy` 重命名）。

正式场景必须移除 / 清理的项：

| 当前对象 / 组件 | 处理 |
|---|---|
| `QuestTestStarter` | 删除（任务改为 `NG_Ruins_Guard` 开场 `event_accept` 接取，剧情已覆盖） |
| `TestItemHealthPotion`、`TestItemManaPotion` | 删除（正式药水在 `DuskCourtPickups`） |
| `Player` 上的 `CharacterStatsTestInput` | 移除组件 |
| `InventoryManager` 上的 `ConsumableTestInput`、`InventoryTestListener` | 移除组件 |
| `TestNPC` / `TestItemKey` / `TestItemKey (1)` / `TestItemEncryptedLog` / `ManualTest_Enemy` | 保留功能，重命名并更新构建器常量；`BattleTriggerInteractable._enemyName` 从「测试敌人」改为正式名称 |

建议的清理后命名（需同步 `DuskCourtActorBuilder`、`DuskCourtPickupBuilder.KeptKeyPickupNames`、`DuskCourtNarrativeBuilder.GuardRootName`）：

| 旧名 | 正式场景新名 |
|---|---|
| `TestNPC` | `NPC_Gatekeeper` |
| `TestItemKey` | `Pickup_AncientKey_South`（`-5, 0.5, 5.37`） |
| `TestItemKey (1)` | `Pickup_AncientKey_Middle`（`-0.39, 0.5, 20.4`） |
| `Pickup_AncientKey_01` | `Pickup_AncientKey_North`（`-3.3, 0.5, 33.7`） |
| `TestItemEncryptedLog` | `Pickup_EncryptedLog`（`7.82, 0.5, 5.37`） |
| `ManualTest_Enemy` | `Encounter_Enemy`（`BattleTriggerInteractable._enemyName` 改正式名） |

### 4.2 沙盒场景 `TestPlayground.unity`

恢复为轻量灰盒测试场，只保留开发自测所需：
- 基础：`Ground` / `Ground (1)`、`Main Camera`、`Directional Light`、`EventSystem`、`Player`（含 `CharacterStatsTestInput`）、`Canvas`、`InventoryManager`（含 `ConsumableTestInput` / `InventoryTestListener`）、`QuestManager`、`NarrativePresenter`（保留所需 `NG_*` 引用）、`SaveSystem`、`AI Dialogue Manager`。
- 夹具：`QuestTestStarter`、`TestItemHealthPotion`、`TestItemManaPotion`、`TestItemKey` / `TestItemKey (1)` / `TestItemEncryptedLog`（用于背包 / 叙事联调）、`ManualTest_Enemy`（测试敌人文案）、`Enemy_Slime (1)` / `Enemy_Slime (2)`、6 个 NPC Prefab 实例（继续支持 Day54–56 六项验收脚本）。
- 移除：`EchoCourtVisuals`、`DuskCourtStage`、`DuskCourtAudioHost`、`DuskCourtPickups`、`DuskCourtNarrative`（4 灯 + 核心）以及仅服务氛围的正式美术 / 灯光体积；若后续仍想在沙盒调结局演出，可改用单独的演出测试 Prefab 临时挂载。
- 注意：`SaveSystem`（`SaveLoadCoordinator`）按序列化引用绑定 `_statsController/_playerMovement/_inventoryManager/_questManager/_narrativePresenter/_battleInputPresenter`，删对象时保留这些宿主；`Canvas` 关闭测试不需要的面板后需确认 `AI Dialogue Manager` 引用仍完整。

## 5. 构建器与工程配套改造

1. **拆分 `DuskCourtSceneBuilder`**：目前 `ScenePath` 写死 `TestPlayground.unity` 且 `OpenScene` 后原地重建。建议：
   - 新增 `FormalScenePath = "Assets/_Project/Scenes/DuskCourt.unity"` 与 `SandboxScenePath`；
   - 提供 `BuildFormalScene()`（`NewScene` 或打开正式场景后执行 DuskCourt 系列构建器）与 `BuildSandboxScene()` 两个菜单项（如 `NarrativeEchoes/Presentation/Build Formal Scene` / `Build Sandbox Scene`）；
   - 所有 `Find("TestNPC")`、`Find("ManualTest_Enemy")`、`KeptKeyPickupNames` 等名称常量随重命名同步更新；如第一轮不改名，则先只做场景复制与清理，把重命名放到第二轮提交。
2. **避免构建器误伤**：`DuskCourtPickupBuilder.PruneExtraKeyPickups()` 会删除不在 `KeptKeyPickupNames` 中的钥匙根对象；重命名三把钥匙后必须同步该数组，否则重建会误删正式钥匙。
3. **Prefab 生成/引用**：`DuskCourtActorBuilder` 的 `Find(...)` 与 `DestroyGeneratedChild` 假设这些根对象直接存在于场景；抽 Prefab 后需改为实例化 Prefab 或在场景中保留实例并只替换视觉子对象，避免重复添加组件。
4. **文档同步**：README「主场景」、AGENTS §3/§7 已固定的主沙盒场景说明、`docs/Story_DuskCourt.md` 中的场景对象名，以及历史验收文档中的 `TestPlayground` 路径需区分「沙盒回归」与「正式演示」。

## 6. `EditorBuildSettings` 顺序规划

改造后的目标配置（GUID 由 Unity 为新场景 `.meta` 生成，**不要手写**）：

```yaml
  m_Scenes:
  - enabled: 1
    path: Assets/_Project/Scenes/DuskCourt.unity
    guid: <DuskCourt.unity.meta 的 32 位 GUID>
  - enabled: 0
    path: Assets/_Project/Scenes/TestPlayground.unity
    guid: b7dd4287b1b1600489587c920e8e7a36
```

- **index 0 = 正式场景且 `enabled: 1`**：`SceneManager.LoadScene(0)` / 启动默认场景 / Windows 发布包只包含正式内容。
- **index 1 = 沙盒且 `enabled: 0`**：保留在 Build Settings 列表中方便切换与开发，但不会进入发布包；需要出 Development 测试包时在对应 Build Profile 临时勾选，或在编辑器 Play 时直接打开 `TestPlayground.unity`。
- 同步在 Unity 6.3 `File → Build Profiles` 中建立/确认两个 Profile：`Windows Release` 只勾选 `DuskCourt.unity`；`Dev Sandbox` 可包含 `TestPlayground.unity`。`m_configObjects` 的 Input Actions 配置保持不变。

## 7. 实施步骤（建议拆成 3 次提交）

1. **提交 A · 抽出 NPC Prefab**：建 `Prefabs/Characters/NPC/` 六个 Prefab；两个场景（此时仍只有 TestPlayground）用 Prefab 实例替换散件，确认六项 AI / 对话验收无变化。
2. **提交 B · 新建正式场景**：在 Unity Project 窗口复制 `TestPlayground.unity` 为 `DuskCourt.unity`（新 GUID），按 4.1 清理测试对象与调试组件、完成 4.1 的命名清理（同步构建器常量），把 `DuskCourt.unity` 设为 index 0、`TestPlayground.enabled = 0`；`DuskCourtSceneBuilder` 参数化。
3. **提交 C · 精简沙盒**：按 4.2 删除沙盒中的正式舞台 / 视觉 / 音频 / 拾取物，保留灰盒与夹具，更新 README / AGENTS / 场景说明；`git diff` 只含预期场景 YAML 与文档。

## 8. 回归验收步骤

### 8.1 静态与自动化

1. 运行 `python scripts/ci/static_checks.py`（或等待 GitHub Actions `Static Checks`）确认 `.meta` 配对、密钥、Runtime 规则通过。
2. `Window → General → Test Runner → EditMode → Run All`，预期当前全仓测试（716 例 + 本轮无新增测试）全部通过；场景拆分不改 C#，若有失败先判断是否误改脚本 / 资源 GUID。
3. 用编辑器搜索（`Edit → Find in Scene` 或 Hierarchy 搜索）核对：
   - `DuskCourt.unity` 中不存在 `QuestTestStarter`、`TestItemHealthPotion`、`TestItemManaPotion`、`CharacterStatsTestInput`、`ConsumableTestInput`、`InventoryTestListener`，也不存在未替换的 `TestNPC` / `ManualTest_Enemy` 旧名。
   - `TestPlayground.unity` 中不存在 `EchoCourtVisuals`、`DuskCourtStage`、`DuskCourtAudioHost`、`DuskCourtNarrative` 的正式演出对象。

### 8.2 正式场景手动验收（`DuskCourt.unity` → Play）

1. 进入场景：Console 无报错 / 无 Missing Script；镜头、灯光、环境、探索音乐与氛围音正常。
2. 序幕：与 `NPC_Gatekeeper` 交互 → `NG_Ruins_Guard` 对话 → 接取「回声失声」（`CollectAncientKey`）→ 任务 UI 出现。
3. 三把钥匙：南 / 中 / 北庭各拾取一把（位置见 1.2），集齐后再次与守门者对话进入催促分支。
4. 证词：拾取加密日志；依次触发 4 盏留声灯（`TestimonyYan/Zhuo/Lan/Ya`），确认澜的第三句需日志；变量 `testimony_*` 写入且存档可恢复。
5. 结局：与 `CoreInteractable` 交互 → 「封存 / 重启 / 共述 / 暂且离开」；验证未听全证词时的二次确认、三结局文案、`ending_*_reached` 变量与舞台灯光 / 音乐切换。
6. AI 对话：`NPC_Yan`、`NPC_Zhuo`、`NPC_Lan`、`NPC_Ya` 各完成 1 次真实模型（或按现有本机 Ollama 配置）请求，`NPC_Plain` 固定对话正常；逐字显示、Enter 发送、Esc 关闭、取消不降级、离线降级均正常。
7. 系统回归：背包 / 消耗品、任务面板、探索战斗（`Encounter_Enemy` 入口 + 两敌人）、存档 / 读档（`SaveSystem` 三槽位）、`Tab` 打开窗口等保持既有行为。
8. 确认无调试快捷键 / 测试 UI 残留。

### 8.3 沙盒场景验收（`TestPlayground.unity` → Play）

1. 灰盒场景可正常启动，Console 无报错。
2. `CharacterStatsTestInput`、`ConsumableTestInput`、`InventoryTestListener`、`QuestTestStarter` 调试链路可用（H/M 掉血、回蓝、消耗品、任务接取 / 提交测试）。
3. `TestNPC` 的 `ruins_guard_secret` 选项剧情、`NPC_Plain` 固定对话、4 个 AI NPC 面板与历史隔离通过（复跑 Day54–56 验收脚本）。
4. `ManualTest_Enemy` 触发战斗正常；测试物品拾取、背包 / 任务 / 存档回归通过。
5. 确认场景不包含正式演出用的重型美术 / 音频对象，加载速度与编辑体验明显轻于正式场景。

### 8.4 构建验收

1. `File → Build Profiles → Windows` 仅包含 `DuskCourt.unity`（index 0，`enabled: 1`），构建 Windows 包。
2. 运行构建包：默认进入正式场景，不是沙盒；确认包内无 `TestPlayground.unity` 的场景数据与调试对象（可通过构建日志 / 运行时场景名校验）。
3. 确认 `Assets/StreamingAssets/llm_config.json` 仍未提交（CI 检查），构建包在无本机配置时按现有逻辑走默认 / 离线降级。
4. 若开启 Development Build 做过沙盒验证，发布前关闭并重新出正式包。

## 9. 风险与回滚

| 风险 | 缓解 |
|---|---|
| 场景 YAML 手工编辑产生悬挂引用 / 重复 fileID | 全部在 Unity 编辑器操作；改动前后用 Editor 校验或 YAML 引用检查；一次提交只做一类改动 |
| 重命名钥匙导致 `PruneExtraKeyPickups` 误删 | 改名与 `KeptKeyPickupNames` 同步改；提交前在正式场景重跑一次 Pickup 构建器并核对三把钥匙 |
| 抽 Prefab 后 `DuskCourtActorBuilder.Find` 找不到根对象 | 先抽 Prefab 再改构建器；或保留场景实例作为 Prefab 实例，`Find` 仍可命中 |
| 沙盒删对象导致 `SaveLoadCoordinator` / `NarrativePresenter` 引用失效 | 删除前核对场景引用；保留 `SaveSystem` 依赖的 6 个序列化引用与 `NarrativePresenter._narrativeGraphs` |
| 历史文档 / 脚本仍指向 `TestPlayground` | 保留其路径与 GUID；文档标注「沙盒回归」与「正式演示」的区别 |
| 回滚 | 场景拆分独立提交，可整笔 `git revert`；改动前先用临时分支验证 |

## 10. 本轮已执行 / 未执行

- **已执行**：仅完成本方案文档；`TestPlayground.unity`、`EditorBuildSettings.asset`、场景构建器脚本均未修改。
- **待确认后执行**：先确认正式场景名称 `DuskCourt.unity` 与「沙盒保留全部 6 个 NPC 验收夹具」是否符合预期，再按第 7 节三步实施。
