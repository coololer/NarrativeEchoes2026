# 第四周开发计划与复盘（P4 数据驱动任务系统）

> 周期：Day 22–28
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17
> 语言：C# 9 / .NET Standard 2.1
> 每日投入：3–4 小时，本周总投入 21–28 小时
> 核心目标：实现事件驱动、数据驱动的任务系统
> 前置阶段：P2 角色属性与背包 V1、P3 回合制战斗 V1 均已完成并通过验收（2026-12-10）

注意：本文件先作为开发计划使用，每日完成后在 §十 追加实际结果，周末再汇总复盘。

---

## 一、本周最终目标

本周完成一个可以实际运行的任务系统 V1。

玩家能够：

1. 在 Unity Inspector 中配置任务。
2. 通过稳定的 QuestId 唯一识别任务。
3. 接取任务并进入进行中状态。
4. 同时追踪多个任务。
5. 通过击败敌人、拾取物品、与 NPC 对话推进任务。
6. 多个目标全部完成后进入待提交状态。
7. 提交任务并获得奖励。
8. 在任务 UI 中查看任务列表、详情、状态和进度。
9. 任务进度通过 EventBus 自动更新，而不是每帧轮询。
10. 通过 EditMode 测试和 Unity Play 模式验证整个任务流程。

### 本周完成后的目标流程

```
玩家接取任务
    ↓
QuestManager 创建任务运行时对象
    ↓
QuestRuntime 保存当前任务状态
    ↓
玩家进行游戏行为
    │
    ├── 拾取指定物品
    ├── 击败指定敌人
    └── 与指定 NPC 对话
    ↓
游戏系统发布 EventBus 事件
    ↓
QuestManager 接收事件
    ↓
匹配任务目标
    ↓
更新 QuestObjectiveRuntime 进度
    ↓
检查所有目标是否完成
    ↓
ReadyToTurnIn
    ↓
玩家提交任务
    ↓
QuestManager 发放奖励
    ↓
Completed
    ↓
Quest UI 刷新
```

## 二、本周必须遵守的架构原则

### 1. 配置数据与运行时数据分离

继续沿用第二周和第三周已经建立的架构。

| 类型 | 职责 | 示例 |
|---|---|---|
| ScriptableObject | 保存静态配置 | `QuestData` |
| 纯 C# 对象 | 保存运行时状态 | `QuestRuntime` |
| Manager | 管理任务生命周期 | `QuestManager` |
| EventBus | 通知游戏行为 | `ItemAddedEvent` |
| UI | 展示任务信息 | `QuestUI` |

例如：

* `QuestData` 保存任务需要收集 3 个生命药水。
* `QuestRuntime` 保存当前已经收集了几个。

玩家拾取物品时，**不能修改 `QuestData` 资产**，而应该更新对应任务的运行时进度。

### 2. QuestManager 不直接依赖其他玩法系统

正确关系：

```
InventoryManager
       ↓
    EventBus
       ↓
  QuestManager
       ↓
  QuestRuntime
       ↓
     QuestUI
```

错误关系：

```
QuestManager
    ├── 直接调用 InventoryManager
    ├── 直接调用 BattleController
    ├── 直接调用 DialogueUI
    └── 直接修改其他系统内部数据
```

`QuestManager` 只负责任务规则和任务生命周期，不负责其他模块的内部实现。

### 3. 事件订阅必须成对

* `OnEnable` 订阅。
* `OnDisable` 退订。
* 禁止使用 Lambda 进行需要退订的事件订阅。
* 不在 `Update` 中轮询背包或战斗状态。
* 不允许同一个 `QuestManager` 重复订阅。

### 4. 不重复实现已有系统

本周复用：

* `Core/EventBus.cs`
* `Core/GameEvents.cs`
* `Inventory/InventoryManager.cs`
* `Inventory/Inventory.cs`
* `Combat/BattleController.cs`
* `Combat/BattleUnit.cs`
* `Interaction/NPCInteractable.cs`
* 现有 Dialogue 系统（`UI/DialogueUI.cs`）
* 现有 uGUI + TextMeshPro UI

物品奖励必须通过 `InventoryManager` 的公开接口发放，不能直接修改 `Inventory` 内部 `List`。

## 三、每日详细教学与开发任务

### Day 22：任务需求分析与 ScriptableObject 数据模型

**主题：** 数据驱动设计、稳定 ID、ScriptableObject 配置。
**预计时间：** 3–4 小时。

#### Day 22 开始前：仓库已有 Quest 占位实现

第二周提交 `12bfd56 chore: 预留任务配置类（P4）` 已在 `Runtime/Quest/` 建了 4 个文件。**Day 22 不是从零新建，而是重构**，动手前必须先确认下表：

| 现有文件 | 当前实现 | 与本周目标的冲突 |
|---|---|---|
| `QuestData.cs` | 仅单个收集目标：`_questId` / `_questName` / `_description` / `_targetItemId` / `_requiredAmount` | 本周要求 `Objectives` 列表（多目标）+ 奖励配置；`QuestName` 需改为 `Title` |
| `QuestProgress.cs` | 内嵌 `enum QuestState { NotStarted, InProgress, Completed }`，只保存单目标 `CurrentAmount` | 本周要求独立 `QuestState.cs` 六状态、`QuestRuntime` + `QuestObjectiveRuntime` 两层结构 |
| `QuestManager.cs` | `Dictionary<string, QuestProgress>`，`OnEnable` 订阅 `ItemAddedEvent` 并读 `AddedAmount`（契约正确） | 缺注册 / 查询 / 提交 / 失败 / 状态事件；订阅范围需扩到三类 |
| `QuestTestStarter.cs` | `Start()` 里硬编码接取一个任务，无退订 | 保留作临时手测，或改由 UI 触发 |

按 AGENTS §6，这属于**破坏性变更**：`QuestProgress` 将被 `QuestRuntime` + `QuestObjectiveRuntime` 取代、`QuestData` 字段改名。动手前先 `grep` 调用方（当前只有 `QuestTestStarter` 与场景挂载），并在提交信息里写明受影响范围。

#### 第一部分：今天需要掌握的知识

**知识点 A：什么是数据驱动设计？**

假设游戏中有 10 个任务。如果每个任务都写在代码里：

```csharp
if (questName == "收集药水")
{
    // 收集药水逻辑
}
```

那么每增加一个任务，都可能需要修改代码。

数据驱动的思路是：

```
C# 代码负责通用规则
        +
ScriptableObject 保存不同任务的配置
        ↓
同一套代码运行不同任务
```

以后增加任务时，只需要创建新的配置资产，而不必为每个任务编写独立逻辑。

**知识点 B：稳定 ID 为什么重要？**

任务名称不是可靠的唯一标识。例如：

* 旧名称：收集药水
* 新名称：寻找生命药剂
* `QuestId`：`quest_collect_potion`

即使显示名称修改，`QuestId` 也不应该随意改变。因为后续任务存档、任务引用和叙事系统都可能依赖它。

**知识点 C：为什么任务目标也要单独配置？**

一个任务可能包含多个目标：

```
任务：帮助村庄
目标 1：击败 3 只史莱姆
目标 2：收集 2 个生命药水
目标 3：与村长对话 1 次
```

不能把任务目标直接写成 `QuestManager` 中的固定逻辑。因此需要独立的 `QuestObjectiveData`。

#### 第二部分：先检查现有项目

开始写代码前，检查：

1. `ItemData.cs`
2. `CharacterStatsData.cs`
3. `SkillData.cs`
4. `ItemType.cs`
5. `AGENTS.md` 中的 ScriptableObject 约定。

重点理解：

* `[CreateAssetMenu]` 如何创建配置资产。
* `[SerializeField]` 如何让私有字段显示在 Inspector。
* 属性如何向外提供只读访问。
* `OnValidate()` 如何检查配置错误。
* 稳定 ID 为什么不应该依赖资产名称。

不要直接照抄 `ItemData`。需要先理解任务配置与物品配置的区别。

#### 第三部分：新增文件

目录：`Assets/_Project/Scripts/Runtime/Quest/`

```
Quest/
├── QuestData.cs              // 重构现有文件
├── QuestObjectiveData.cs     // 新增
└── QuestObjectiveType.cs     // 新增
```

**1. `QuestObjectiveType.cs`**

定义第一版任务目标类型：

| 类型 | 含义 | 本周是否实现 |
|---|---|---|
| `KillEnemy` | 击败指定敌人 | 是 |
| `CollectItem` | 收集指定物品 | 是 |
| `TalkToNPC` | 与指定 NPC 对话 | 是 |
| `ReachLocation` | 到达指定地点 | 暂时只定义类型 |

`ReachLocation` 先作为预留类型，不提前实现区域触发器。

**2. `QuestObjectiveData.cs`**

负责保存一个任务目标的静态配置。

| 字段 | 含义 |
|---|---|
| `ObjectiveId` | 目标稳定 ID |
| `ObjectiveType` | 目标类型 |
| `TargetId` | 目标对象稳定 ID |
| `RequiredAmount` | 需要完成的数量 |
| `Description` | 目标显示描述 |

例如：

```
ObjectiveId:    kill_slime
ObjectiveType:  KillEnemy
TargetId:       enemy_slime
RequiredAmount: 3
Description:    击败 3 只史莱姆
```

**3. `QuestData.cs`**

负责保存任务整体配置。

| 字段 | 含义 |
|---|---|
| `QuestId` | 任务稳定 ID |
| `Title` | 任务名称 |
| `Description` | 任务描述 |
| `Objectives` | 任务目标配置列表 |
| `AllowRepeat` | 是否允许重复接取 |
| `Rewards` | 奖励配置 |

奖励字段先建立合理的数据结构，具体发放逻辑留到 Day 26。

#### 第四部分：Inspector 操作

1. 等待 Unity 编译。
2. 在 Project 窗口找到 `Data` 文件夹。
3. 根据现有项目目录创建 `Quest` 数据文件夹（如 `Assets/_Project/Data/Quests/`）。
4. 右键选择 `Create → NarrativeEchoes/Quest/QuestData`。
5. 创建一个测试任务。
6. 填写 `QuestId`、标题和描述。
7. 添加多个任务目标。
8. 检查 Inspector 是否能正常配置。

建议测试任务：

```
QuestId:     quest_help_village
Title:       帮助村庄
Description: 村庄附近出现了危险的魔物。
目标：
1. 击败 3 只史莱姆
2. 收集 2 个生命药水
3. 与村长对话 1 次
```

#### 第五部分：配置验证

`OnValidate` 至少检查：

* `QuestId` 是否为空。
* `ObjectiveId` 是否为空。
* `ObjectiveId` 是否重复。
* `RequiredAmount` 是否大于 0。
* `Objectives` 是否为空。
* 任务目标配置是否存在 `null`。

注意：`OnValidate` 是编辑器配置检查，**不是运行时业务规则的唯一防线**。

#### 第六部分：今天的验收

* [ ] 能创建 `QuestData` 资产。
* [ ] 能配置任务基本信息。
* [ ] 能添加多个任务目标。
* [ ] 能配置四种 `ObjectiveType`。
* [ ] 空 `QuestId` 能得到提示。
* [ ] 重复 `ObjectiveId` 能得到提示。
* [ ] 非法 `RequiredAmount` 能得到提示。
* [ ] 修改 Inspector 配置不会产生运行时进度。
* [ ] 不修改现有 `ItemData`、`CharacterStatsData` 的职责。

**建议提交：** `feat: 创建任务配置数据模型（W4D22）`

---

### Day 23：任务运行时模型与状态管理

**主题：** 纯 C# 运行时对象、枚举状态、List、对象组合。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：配置数据和运行时数据的区别**

假设 `QuestData` 中配置「收集 3 个生命药水」，玩家当前已经收集了 2 个。那么：

```
QuestData
    RequiredAmount = 3
QuestObjectiveRuntime
    CurrentAmount = 2
```

`QuestData` 是固定配置，`QuestObjectiveRuntime` 是当前进度。

如果直接修改 ScriptableObject：

```csharp
objective.RequiredAmount = 2;   // 错误：把任务要求从 3 改成了 2
```

这是错误的设计，而且会在编辑器里污染资产。

**知识点 B：什么是运行时对象？**

运行时对象保存游戏运行过程中变化的数据。本周任务系统会出现：

```
QuestRuntime
    ├── QuestData
    ├── QuestState
    └── List<QuestObjectiveRuntime>
```

`QuestRuntime` 负责组织任务当前状态，`QuestObjectiveRuntime` 负责组织每个目标当前进度。

**知识点 C：为什么使用组合？**

一个任务有多个目标。因此一个 `QuestRuntime` 应该持有多个 `QuestObjectiveRuntime`，而不是把所有目标的进度都塞进 `QuestManager`。

#### 第二部分：新增文件

```
Quest/
├── QuestState.cs
├── QuestRuntime.cs
└── QuestObjectiveRuntime.cs
```

**1. `QuestState.cs`**

| 状态 | 含义 |
|---|---|
| `Locked` | 尚未解锁 |
| `Available` | 可以接取 |
| `InProgress` | 正在进行 |
| `ReadyToTurnIn` | 目标完成，等待提交 |
| `Completed` | 已完成 |
| `Failed` | 已失败 |

注意：现有 `QuestProgress.cs` 内嵌的 `QuestState` 只有 `NotStarted` / `InProgress` / `Completed` 三个值，Day 23 要把它迁出为独立枚举并扩到六态，同时删掉内嵌版本。

**2. `QuestObjectiveRuntime.cs`**

负责一个目标的运行时进度，需要保存：

* 目标配置引用。
* 当前进度。
* 是否完成。
* 目标完成所需数量。

基本规则：

* `CurrentAmount` 初始为 0。
* `CurrentAmount` 不能小于 0。
* `CurrentAmount` 不能超过 `RequiredAmount`。
* 达到 `RequiredAmount` 后，目标完成。
* 已经完成的目标不能继续累加。

例如要求收集 3 个药水：`0/3 → 1/3 → 2/3 → 3/3（完成）`。

**3. `QuestRuntime.cs`**

负责一个任务的运行时状态，需要：

* 持有 `QuestData`。
* 保存当前 `QuestState`。
* 创建目标运行时列表。
* 查询目标完成情况。
* 判断所有目标是否完成。

状态流转：

```
Available
    ↓
InProgress
    ↓
ReadyToTurnIn
    ↓
Completed
```

失败路径：

```
InProgress
    ↓
Failed
```

**状态改变不能由 UI 直接操作。**

#### 第三部分：运行时模型测试

新增 `Assets/_Project/Tests/Editor/QuestRuntimeTests.cs`，至少包含：

1. 创建 `QuestRuntime`。
2. 创建后目标进度为 0。
3. 目标进度正常增加。
4. 目标进度不能超过 `RequiredAmount`。
5. 目标完成后状态正确。
6. 多目标任务只有全部完成才能进入 `ReadyToTurnIn`。
7. 单个目标完成不能提前完成整个任务。
8. 修改运行时进度不会改变 `QuestData`。
9. 已完成目标不能重复增加进度。

#### 第四部分：今天的验收

* [ ] `QuestState` 状态定义完整。
* [ ] `QuestRuntime` 可以创建。
* [ ] `QuestObjectiveRuntime` 可以创建。
* [ ] 任务配置与运行时数据分离。
* [ ] 目标进度边界正确。
* [ ] 多目标完成判定正确。
* [ ] `QuestData` 不被运行时修改。
* [ ] EditMode 测试通过。

**建议提交：** `feat: 创建任务运行时状态模型（W4D23）`

---

### Day 24：QuestManager 与任务生命周期

**主题：** Manager 职责、状态转换、数据查找、输入校验。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：Manager 应该负责什么？**

`QuestManager` 是任务系统的入口。它负责：

* 注册任务配置。
* 根据 `QuestId` 查找任务。
* 接取任务。
* 查询任务状态。
* 提交任务。
* 失败任务。
* 管理任务运行时对象。
* 发布任务状态变化事件。

它**不负责**：

* 直接修改背包内部数据。
* 直接计算战斗伤害。
* 直接控制 NPC 对话 UI。
* 绘制任务 UI。
* 保存任务配置资产中的运行时进度。

**知识点 B：状态转换必须有规则**

不能让任务状态随意修改。

合法：

```
Available → InProgress
InProgress → ReadyToTurnIn
ReadyToTurnIn → Completed
InProgress → Failed
```

不合法：

```
Completed → InProgress
Failed → Completed
Available → Completed
```

重复任务是否允许重新接取，要由 `QuestData` 的 `AllowRepeat` 配置决定。

**知识点 C：为什么要校验输入？**

```csharp
AcceptQuest("quest_not_exist");   // 任务不存在
```

任务不存在时应该返回明确失败结果。不能创建一个没有 `QuestData` 的 `QuestRuntime`。

#### 第二部分：新增文件

`Quest/QuestManager.cs`（重构现有文件）。第一版职责：

1. 注册任务配置。
2. 根据 `QuestId` 查询配置。
3. 根据 `QuestId` 查询运行时对象。
4. 接取任务。
5. 查询任务状态。
6. 提交可完成任务。
7. 失败任务。
8. 发布任务状态变化通知。

#### 第三部分：建议公开接口方向

具体签名需要在检查现有代码后确定，避免与项目已有 API 冲突。概念上包括：

```
RegisterQuest
GetQuest
GetQuestState
AcceptQuest
TurnInQuest
FailQuest
```

接口返回值需要明确表达成功或失败，例如：

* `QuestId` 不存在。
* 已经接取。
* 不允许重复接取。
* 目标尚未完成。
* 任务已经完成。
* 任务已经失败。

不要让调用方只能根据 Console 日志判断结果。

#### 第四部分：测试任务

新增 `QuestManagerTests.cs`，测试：

1. 注册有效任务。
2. 查询存在的 `QuestId`。
3. 查询不存在的 `QuestId`。
4. 正常接取任务。
5. 重复接取任务。
6. 不存在的任务不能接取。
7. 未完成目标不能提交。
8. 完成目标后可以提交。
9. 已完成任务不能再次提交。
10. `Failed` 状态不能提交。
11. 不允许重复的任务不能重新接取。
12. 允许重复的任务符合配置规则。

#### 第五部分：今天的验收

* [ ] `QuestManager` 可以注册任务。
* [ ] `QuestManager` 可以按 `QuestId` 查找。
* [ ] 可以接取任务。
* [ ] 可以查询任务状态。
* [ ] 可以提交已完成任务。
* [ ] 非法状态转换会被拒绝。
* [ ] 重复接取规则符合配置。
* [ ] UI 不直接修改 `QuestRuntime`。
* [ ] EditMode 测试通过。

**建议提交：** `feat: 实现任务接取与状态管理（W4D24）`

---

### Day 25：EventBus 驱动任务进度

**主题：** Observer 模式、事件订阅、事件过滤、多任务并行。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：什么是观察者模式？**

任务系统不应该每帧询问：玩家有没有击败敌人？背包有没有增加物品？玩家有没有和 NPC 对话？这种做法叫**轮询**。

本项目已经有 `EventBus`。正确方式：

```
游戏行为发生
    ↓
对应系统发布事件
    ↓
EventBus 通知订阅者
    ↓
QuestManager 接收事件
    ↓
匹配任务目标
    ↓
增加目标进度
```

**知识点 B：事件订阅与退订**

`OnEnable` 订阅、`OnDisable` 退订。如果忘记退订，可能产生：

* 重复推进任务进度。
* 已销毁对象仍然收到事件。
* 多次订阅同一个事件。
* 测试之间互相污染。

**知识点 C：事件过滤**

假设同时有两个任务：

```
任务 A：击败 3 只史莱姆
任务 B：击败 2 只哥布林
```

玩家击败史莱姆时：任务 A 应该增加进度，任务 B 不应该。因此需要同时检查 `ObjectiveType` 和 `TargetId`，不能只检查事件类型。

#### 第二部分：先检查现有事件（已核对，结论如下）

`Core/GameEvents.cs` 当前已定义 13 个事件：`ItemPickedUpEvent`、`ItemAddedEvent`、`ItemRemovedEvent`、`InventoryChangedEvent`、`ItemUsedEvent`、`InteractTargetChangedEvent`、`DialogueRequestedEvent`、`DialogueOpenedEvent`、`DialogueClosedEvent`、`HealthChangedEvent`、`ManaChangedEvent`、`BattleStartedEvent`、`BattleEndedEvent`。

**`EnemyKilledEvent` 与 `DialogueFinishedEvent` 都不存在**，这是本周必须先补的两处缺口：

| 目标类型 | 可用事件 | 现状与必须先做的事 |
|---|---|---|
| `CollectItem` | `ItemPickedUpEvent(ItemId, DisplayName, Amount)` 由 `ItemPickup` 入包成功后发布；`ItemAddedEvent(ItemId, AddedAmount, TotalAmount)` 由 `InventoryManager` 发布 | **选 `ItemPickedUpEvent`**。`ItemAddedEvent` 会被任务奖励发放反向触发，导致「A 任务的药水奖励推进 B 任务的收集目标」这类循环；`ItemPickedUpEvent.Amount` 已经是本次实际入包量，与进度需求一致 |
| `KillEnemy` | 只有 `BattleEndedEvent(IsVictory)`，**没有** `EnemyKilledEvent` | 需在敌人由存活转为死亡的**唯一时机**补发布点（`CharacterStats` 转入 Dead 处，或 `CombatResolver` 结算后判定），携带稳定敌人 ID；**不能在每次造成伤害时发布**，否则一次击杀会推进多次 |
| `TalkToNPC` | `DialogueClosedEvent()` **不带任何字段**；`DialogueRequestedEvent(SpeakerName, Lines)` 只带显示名；`NPCInteractable` 只有 `_npcName`（如「宝箱卫士」），无稳定 `NpcId` | 必须先给 `NPCInteractable` 补稳定 `NpcId`，并让 `DialogueClosedEvent` 携带它，否则 `TargetId` 无从匹配。改 `DialogueClosedEvent` 是**破坏性变更**，现有订阅方 `PlayerMovement` 与 `InteractionDetector` 需同步检查 |

绝对不能把 `DialogueOpenedEvent` 或 `DialogueRequestedEvent` 当成对话完成事件。只有玩家真正结束一段对话时，才推进 `TalkToNPC` 目标。

#### 第三部分：QuestManager 事件订阅

`QuestManager` 订阅三类事件，处理逻辑：

```
收到事件
    ↓
遍历进行中的任务
    ↓
遍历任务目标
    ↓
检查 ObjectiveType
    ↓
检查 TargetId
    ↓
检查目标是否完成
    ↓
增加实际进度
    ↓
检查任务所有目标
    ↓
必要时进入 ReadyToTurnIn
```

注意：

* 只更新 `InProgress` 的任务。
* 不匹配 `TargetId` 不增加进度。
* 目标达到 `RequiredAmount` 后不再增加。
* 多个任务可以同时监听同一个事件。
* 不允许事件处理绕过 `QuestObjectiveRuntime`。

#### 第四部分：测试任务

新增 `QuestEventIntegrationTests.cs`，测试：

1. `EnemyKilledEvent` 推进击杀目标。
2. `ItemAddedEvent`（或所选收集事件）推进收集目标。
3. `DialogueFinishedEvent` 推进对话目标。
4. 不匹配 `TargetId` 不增加进度。
5. 多个任务可以同时监听同一个事件。
6. 目标完成后不继续累加。
7. `QuestManager` 禁用后不再接收事件。
8. 重新启用不会重复订阅。
9. 任务完成后不再推进。
10. 一次击杀事件只推进一次。

#### 第五部分：今天的验收

* [ ] 三种事件均有可靠发布方。
* [ ] 事件数据包含稳定 ID。
* [ ] `QuestManager` 正确订阅。
* [ ] `QuestManager` 正确退订。
* [ ] 事件类型过滤正确。
* [ ] `TargetId` 过滤正确。
* [ ] 多任务并行推进正确。
* [ ] 目标完成后不重复累加。
* [ ] 不在 `Update` 中轮询其他系统。
* [ ] EditMode 测试通过。

**建议提交：** `feat: 接入事件驱动任务进度（W4D25）`

---

### Day 26：任务奖励与跨系统整合

**主题：** 业务命令、事件通知、奖励配置、幂等性。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：业务命令和事件通知的区别**

* 玩家提交任务：这是一个**业务请求**。
* 任务完成：这是一个**已经发生的结果**。

任务系统负责处理提交请求，成功后发放奖励并进入 `Completed`。

**知识点 B：什么是幂等性？**

幂等性在这里的意思是：同一个任务奖励不能因为重复调用而重复发放。

```
任务奖励：生命药水 ×3
第一次提交：获得 3 个生命药水
第二次提交：不应该再获得 3 个生命药水
```

因此任务完成和奖励发放必须有明确的状态控制。

**知识点 C：为什么不能直接修改背包内部数据？**

现有 `InventoryManager` 已经封装了物品注册、增加、移除、查询数量、容量、部分入包规则与 `InventoryChangedEvent`。任务系统不应该复制这些规则，应该通过现有公开接口发放物品奖励。

#### 第二部分：奖励配置

在 `QuestData` 中配置奖励。第一版支持：

1. 物品奖励。
2. 经验奖励配置（若经验系统尚未实现，只保存配置，**不伪造经验系统**）。
3. 后续可扩展叙事标记，但本周不实现。

物品奖励至少需要 `ItemId` 与 `Amount`，且必须使用稳定 `ItemId`，而不是依赖显示名称。

#### 第三部分：奖励发放流程

```
玩家提交任务
    ↓
QuestManager 校验状态
    ↓
检查所有目标是否完成
    ↓
进入奖励处理
    ↓
调用 InventoryManager 公开接口
    ↓
根据实际入包数量处理结果
    ↓
确认奖励处理成功
    ↓
任务进入 Completed
    ↓
发布任务状态变化通知
```

必须明确处理失败情况。例如背包容量不足：

```
请求奖励：5 个药水
实际入包：3 个
剩余未发放：2 个
```

项目现有背包规则是：**容量不足时接受能放下的部分，`AddItem` 返回实际入包数量**。因此任务系统不能把返回值当作剩余数量。

**奖励失败策略（编码前必须先定）：**

* 方案 A：奖励全部发放成功，任务才完成；部分入包则任务停在 `ReadyToTurnIn` 并记录未发放数量。
* 方案 B：任务完成，但未发放部分进入明确的可重试队列。

本周不允许出现「任务显示完成，但奖励静默丢失」的情况，也不允许直接忽略 `AddItem` 的返回值。

#### 第四部分：测试任务

1. 完成任务后发放物品。
2. 重复提交不重复发放奖励。
3. 无奖励任务正常完成。
4. 物品奖励数量正确。
5. 背包容量充足时全部发放。
6. 背包容量不足时正确处理部分入包。
7. 奖励发放失败时状态符合确定的策略。
8. 任务完成状态和奖励发放结果一致。

#### 第五部分：今天的验收

* [ ] `QuestData` 能配置物品奖励。
* [ ] 任务提交时能发放奖励。
* [ ] 物品奖励通过 `InventoryManager` 公开接口发放。
* [ ] 不直接修改 `Inventory` 内部 `List`。
* [ ] 重复提交不会重复发奖。
* [ ] 无奖励任务可以完成。
* [ ] 背包容量不足时处理正确。
* [ ] 奖励失败有明确结果。
* [ ] EditMode 测试通过。

**建议提交：** `feat: 实现任务奖励发放流程（W4D26）`

---

### Day 27：任务 UI 与实时刷新

**主题：** uGUI、TextMeshPro、数据展示与逻辑分离。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：UI 不应该负责任务逻辑**

错误做法：

```
点击任务按钮
    ↓
UI 自己修改目标进度
    ↓
UI 自己判断任务是否完成
```

正确做法：

```
QuestManager 修改任务状态
    ↓
发布任务状态变化通知
    ↓
QuestUI 接收通知
    ↓
重新读取任务数据
    ↓
刷新画面
```

UI 只负责显示。

**知识点 B：为什么使用事件刷新？**

如果每帧刷新整个任务列表，会产生不必要的 UI 工作、可能产生字符串分配，并让任务数据和 UI 更新紧密耦合。本项目已经使用事件驱动 UI，任务 UI 应该沿用这个思路。

#### 第二部分：新增文件

```
Assets/_Project/Scripts/Runtime/UI/
├── QuestUI.cs
└── QuestEntryView.cs（确有需要时才创建）
```

`QuestUI` 负责：

* 订阅任务状态变化。
* 获取任务列表。
* 显示任务名称。
* 显示任务描述。
* 显示任务状态。
* 显示目标进度。
* 接取、提交后的刷新。

`QuestEntryView` 只在确实需要独立任务条目组件时创建，**不提前拆分**。

#### 第三部分：UI 显示内容

建议第一版布局：

```
任务列表
--------------------------------
帮助村庄       进行中
击败史莱姆     2 / 3
收集药水       1 / 2
与村长对话     0 / 1
--------------------------------
```

选中任务后显示详情：

```
任务名称：帮助村庄
任务描述：
村庄附近出现了危险的魔物。
任务目标：
[进行中] 击败史莱姆 2 / 3
[进行中] 收集生命药水 1 / 2
[未完成] 与村长对话 0 / 1
任务状态：进行中
```

状态至少需要区分：`Available`、`InProgress`、`ReadyToTurnIn`、`Completed`、`Failed`。

#### 第四部分：Unity 场景操作

1. 打开现有 `TestPlayground` 场景。
2. 检查现有 `Canvas` 与 `Canvas Scaler`。
3. 保持 `Scale With Screen Size`。
4. 参考分辨率保持 1920×1080。
5. 使用现有 uGUI + TMP。
6. 创建任务列表区域。
7. 创建任务详情区域。
8. 创建任务目标文本区域。
9. 将 `QuestUI` 的引用拖入 Inspector。
10. Play 模式检查任务状态变化。

不要使用 UI Toolkit 作为运行时 UI。

#### 第五部分：测试与验收

* [ ] 接取任务后出现在任务列表。
* [ ] 拾取物品后进度实时变化。
* [ ] 击败敌人后进度实时变化。
* [ ] 对话完成后进度实时变化。
* [ ] 多任务显示正常。
* [ ] `ReadyToTurnIn` 状态显示正确。
* [ ] 提交后显示 `Completed`。
* [ ] UI 不直接修改任务数据。
* [ ] 不在 `Update` 中轮询刷新。
* [ ] 现有角色属性 UI 和背包 UI 不回归。

**建议提交：** `feat: 添加任务列表与详情界面（W4D27）`

---

### Day 28：任务系统整合、测试与复盘

**主题：** 模块集成、事件驱动调试、自动化测试、Play 验收、Git 交付。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：单元测试与集成测试**

单元测试：`QuestObjectiveRuntime` 单独测进度增加。

集成测试：

```
玩家拾取物品
    ↓
InventoryManager
    ↓
EventBus
    ↓
QuestManager
    ↓
QuestRuntime
    ↓
QuestUI
```

每个模块单独通过测试，不代表整个链路一定正确。

**知识点 B：如何定位任务进度异常？**

例如玩家拾取了药水但进度没有增加，按链路排查：

1. 玩家是否真正拾取成功？
2. `InventoryManager` 是否成功增加物品？
3. 事件是否发布？
4. 事件的 `ItemId` 是否正确？
5. `Amount` / `AddedAmount` 是否正确？
6. `QuestManager` 是否订阅？
7. `QuestManager` 是否处于启用状态？
8. `ObjectiveType` 是否匹配？
9. `TargetId` 是否匹配？
10. `QuestObjectiveRuntime` 是否增加进度？
11. `QuestUI` 是否收到刷新通知？

不要一出现问题就直接修改 `QuestManager`。

**知识点 C：为什么必须检查事件退订？**

任务系统是长期运行的系统。如果场景切换、对象禁用或测试结束后没有正确退订，可能造成任务进度重复增加、多次事件响应、测试用例之间互相影响、对象销毁后仍然收到通知。

#### 第二部分：端到端流程

使用现有 `TestPlayground` 场景或独立测试场景。完整流程：

```
开始游戏
    ↓
接取「帮助村庄」
    ↓
与村长对话 → TalkToNPC：1 / 1
    ↓
拾取生命药水 → CollectItem：1 / 2
    ↓
再次拾取生命药水 → CollectItem：2 / 2
    ↓
进入战斗 → 击败史莱姆 → KillEnemy：1 / 3
    ↓
继续战斗 → 击败剩余史莱姆 → KillEnemy：3 / 3
    ↓
所有目标完成 → ReadyToTurnIn
    ↓
提交任务 → 获得奖励 → Completed
    ↓
任务 UI 显示完成
```

#### 第三部分：自动化测试总清单

**任务配置**

* [ ] `QuestData` 可以创建。
* [ ] `QuestId` 唯一且非空。
* [ ] `ObjectiveId` 唯一且非空。
* [ ] `RequiredAmount` 合法。
* [ ] 多个任务目标配置正确。
* [ ] 配置资产不保存运行时进度。

**运行时模型**

* [ ] `QuestRuntime` 创建正确。
* [ ] 目标初始进度为 0。
* [ ] 目标进度不能超过要求数量。
* [ ] 单目标完成正确。
* [ ] 多目标全部完成才进入 `ReadyToTurnIn`。

**任务生命周期**

* [ ] 正常接取。
* [ ] 重复接取符合配置。
* [ ] 不存在的 `QuestId` 被拒绝。
* [ ] 未完成目标不能提交。
* [ ] 完成任务可以提交。
* [ ] 已完成任务不能重复提交。
* [ ] `Failed` 任务不能提交。

**事件驱动进度**

* [ ] 击杀事件推进正确。
* [ ] 收集事件推进正确。
* [ ] 对话事件推进正确。
* [ ] `TargetId` 不匹配时不增加进度。
* [ ] 多个任务并行推进。
* [ ] 已完成目标不继续累加。
* [ ] 禁用后停止接收事件。
* [ ] 重新启用不会重复订阅。

**奖励**

* [ ] 完成任务发放物品。
* [ ] 重复提交不重复发奖。
* [ ] 无奖励任务可以完成。
* [ ] 物品数量正确。
* [ ] 背包容量不足处理正确。
* [ ] 奖励失败有明确结果。

**UI**

* [ ] 任务列表正常。
* [ ] 任务详情正常。
* [ ] 目标进度正常。
* [ ] 状态显示正常。
* [ ] 事件触发后实时刷新。
* [ ] 不轮询任务进度。

**回归测试**

* [ ] 原有移动正常。
* [ ] 原有交互正常。
* [ ] 原有对话正常。
* [ ] 原有角色属性正常。
* [ ] 原有背包正常。
* [ ] 原有战斗正常。
* [ ] P2、P3 自动化测试全部通过（当前基线 186 例）。

#### 第四部分：周末交付

最终交付：

```
Quest/
├── QuestData.cs
├── QuestObjectiveData.cs
├── QuestObjectiveType.cs
├── QuestState.cs
├── QuestRuntime.cs
├── QuestObjectiveRuntime.cs
└── QuestManager.cs
UI/
├── QuestUI.cs
└── QuestEntryView.cs（确有需要时）
Tests/Editor/
├── QuestDataTests.cs
├── QuestRuntimeTests.cs
├── QuestManagerTests.cs
└── QuestEventIntegrationTests.cs
```

还需要：

* 任务配置资产。
* 完整任务 UI。
* 任务系统 EditMode 测试。
* Play 模式端到端流程。
* 第四周复盘文档。
* `AGENTS.md` 阶段状态更新。

**建议提交：** `docs: 完成第四周任务系统复盘`

## 四、本周范围红线

本周不实现：

1. 任务编辑器。
2. GraphView。
3. 复杂任务依赖树。
4. 动态任务生成。
5. 多阶段大型剧情任务编辑工具。
6. LLM 自动生成任务。
7. 存档系统。
8. 复杂任务追踪地图。
9. 任务自动寻路。
10. 在线任务数据。

任务系统只为后续 Narrative Runtime 提供稳定接口。

## 五、建议目录结构

```
Assets/_Project/Scripts/Runtime/
├── Quest/
│   ├── QuestData.cs
│   ├── QuestObjectiveData.cs
│   ├── QuestObjectiveType.cs
│   ├── QuestState.cs
│   ├── QuestRuntime.cs
│   ├── QuestObjectiveRuntime.cs
│   └── QuestManager.cs
│
└── UI/
    ├── QuestUI.cs
    └── QuestEntryView.cs（确有需要时）
Assets/_Project/Tests/Editor/
├── QuestDataTests.cs
├── QuestRuntimeTests.cs
├── QuestManagerTests.cs
└── QuestEventIntegrationTests.cs
```

注意：创建任何文件之前，必须先检查仓库是否已经存在同名类或等价实现。当前 `Runtime/Quest/` 已有 `QuestData.cs` / `QuestManager.cs` / `QuestProgress.cs` / `QuestTestStarter.cs` 四个预留文件，见 Day 22 开头表格。

## 六、每天统一开发流程

每天都按照以下顺序进行：

1. 学习知识点：先理解当天涉及的 C#、Unity 和架构知识。
2. 检查已有代码：确认现有模块的职责、API 和事件。
3. 梳理调用链：明确数据从哪里来、经过哪些类、最终由谁修改。
4. 明确问题：确定今天需要解决的具体问题。
5. 设计类和接口：先确定职责，再写代码。
6. 实现代码：一次只实现一个明确的小目标。
7. Unity 编译：等待编译完成，检查 Console。
8. 自动化测试：新增或运行 EditMode 测试。
9. 手动验收：按当天验收项操作 Unity。
10. 代码 Review 与 Git：确认职责、边界和回归后再提交。

不要跳过学习和调用链分析，不能只复制代码。

## 七、本周最终完成标准

只有以下条件全部满足，才判定 P4 任务系统 V1 完成：

1. 任务由 ScriptableObject 配置。
2. 任务运行时数据与配置分离。
3. 任务状态转换合法。
4. 任务进度由 EventBus 驱动。
5. 至少支持击杀、收集、对话三种目标。
6. 多任务可以同时推进。
7. 奖励不会重复领取。
8. 任务 UI 能实时展示进度。
9. EditMode 测试全部通过。
10. 完整任务流程能够在 Unity Play 模式运行。
11. 原有 P2、P3 系统没有回归。
12. 第四周复盘文档与 `AGENTS.md` 阶段状态完成更新。

本周结束后，P4 任务系统 V1 完成，下一阶段才进入 P5 叙事运行时。

## 八、教学执行约定

这份计划是整周路线图，不代表 Day 22 一开始就创建所有文件。我们仍按每日小步推进：

* 每天先检查 Git 当前状态和相关已有文件。
* 先讲清楚当天知识点，再分析项目现有代码。
* 一次只推进一个可验证的小任务。
* 代码必须符合 `AGENTS.md`，不擅自引入依赖。
* 当天验收通过后再提交，不提前进入下一天。

**Day 22 的第一步不是写 `QuestData.cs`，而是检查 `ItemData`、`CharacterStatsData`、`SkillData` 的真实实现，提炼项目现有 SO 规范，再设计 `QuestData`；同时确认 `Runtime/Quest/` 下四个预留文件的重构范围。**

## 九、每日实际结果与周末复盘填写

每日完成后在本节追加记录，周末汇总。

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 7 天（Day 22–28 全部完成） |
| 新增运行时代码 | 运行时 27 个文件变动、+1,335 / −90 行（含 .meta）；测试 11 个文件、+1,886 行 |
| 新增测试数量 | 81 例（QuestRuntimeTests 18 + QuestManagerTests 21 + 事件集成 14 + 奖励 8 + UI 9 + 配置校验 11） |
| 测试通过数量 | 267 例全绿（起点 186 → 267） |
| 任务端到端测试 | Play 模式完整跑通：自动接取「帮助村庄」→ 对话 1/1 → 拾取生命药水 2/2 → 击败 3 只史莱姆 3/3 → 待提交 → 提交 → 获得魔力药水 ×1 → 已完成 |
| 发现的主要 Bug | ① EditMode 下 `MonoBehaviour` 生命周期不驱动，事件订阅从未建立（9 例失败、2 例假绿）② 场景 `Enemy Unit Id` 与任务 `TargetId` 不一致，对话与拾取能推进而击杀不动 ③ 任务资产 `talk_chief` 的 `ObjectiveType` 误填为 `KillEnemy` ④ 漏配 `InventoryManager` 时用 `LogError`，让覆盖该路径的 EditMode 用例整条判红 ⑤ `Ctrl+S` 只保存场景，资产改动未落盘 |
| 解决方式 | ① 测试以反射直调 `OnEnable` / `OnDisable` 方法本体（`SendMessage` 在 EditMode 会被 `ShouldRunBehaviour()` 断言拦截）② 对齐 `TargetId` 为 `Enemy` 并修正 `EnemyId` 的错误注释 ③ 改为 `TalkToNPC`（枚举值 2）④ 降为 `LogWarning`，失败由返回值 `RewardNotGranted` 表达 ⑤ 改用 `File → Save Project`，并以 mtime 核对 |
| 未完成任务 | P4 范围内无。经验奖励按 Day 26 裁定本周不加字段；`QuestEntryView` 未创建（计划允许「确有需要时」才拆分） |
| 技术债 | 见下方「遗留技术债」 |
| Git 提交记录 | 9 次提交，见下方「Git 提交记录」 |

### 每日记录

| 日期 | 完成内容 | 测试结果 | 备注 |
|---|---|---|---|
| Day 22 | `QuestObjectiveType` / `QuestObjectiveData` / `QuestItemRewardData` / `QuestData`（含三段 `OnValidate`）；两份任务资产迁至 `Data/Quest` 并保留 GUID | 186 例（未新增） | 配置校验当时只在离线断言里验证，仓库内测试留到 Day 28 补 `QuestDataTests` |
| Day 23 | `QuestState` 六态、`QuestRuntime`、`QuestObjectiveRuntime`；删除三态单目标语义的 `QuestProgress` | 204 例（+18） | 「何时算完成」收敛到 `QuestRuntime.AddProgress` 一处 |
| Day 24 | `QuestManager` 注册表与运行时表、`QuestOperationResult` 八值、`AcceptQuest` / `TurnInQuest` / `FailQuest` | 225 例（+21） | 结果枚举取代 `bool + out string`，可被测试逐条断言 |
| Day 25 | 事件驱动进度：`EnemyKilledEvent`、`DialogueRequestedEvent` / `DialogueClosedEvent` 补 `NpcId`、收集订阅 `ItemPickedUpEvent` | 239 例（+14） | 收集不能用 `ItemAddedEvent`，否则 A 任务的奖励会推进 B 任务的收集目标；一次性击杀事件唯一发布点在 `ExecuteBasicAttack` |
| Day 26 | `QuestRewardRuntime` 记账、先发后完成、`RewardNotGranted`、部分入包只补剩余 | 247 例（+8） | 「已完成 ⇔ 奖励已到账」只定义在 `QuestRuntime.Complete` 一处 |
| Day 27 | `QuestUI`（列表 + 详情 + 提交按钮）、`QuestChangedEvent` 四处发布、推进按任务去重 | 256 例（+9） | 事件只带 ID 不带数据，UI 一律重读；只带 ID 才能覆盖「状态不变但进度变了」的 2/3 → 3/3 |
| Day 28 | `QuestDataTests` 补 11 例配置校验；端到端 Play 验收；复盘与 `AGENTS.md` 更新 | 267 例（+11） | 造数改用反射写私有字段：`SerializedObject.ApplyModifiedProperties` 会自己触发 `OnValidate`，构造阶段的告警会变成未预期日志 |

### 完成标准核对

对照 §七 的 12 条判定 P4 任务系统 V1 完成：

| # | 标准 | 结论 | 证据 |
|---|---|---|---|
| 1 | 任务由 ScriptableObject 配置 | ✅ | `QuestData` + `QuestObjectiveData` / `QuestItemRewardData` 切片；两份资产在 `Data/Quest/` |
| 2 | 运行时数据与配置分离 | ✅ | `QuestRuntime` 等为纯 C# 类；`AddProgress_DoesNotMutateQuestData` 锁住配置不被写入 |
| 3 | 任务状态转换合法 | ✅ | `QuestState` 六态 + `QuestOperationResult` 八值；转移只在 `QuestRuntime` 的 `Start` / `AddProgress` / `Complete` / `Fail` 四处 |
| 4 | 任务进度由 EventBus 驱动 | ✅ | 订阅 `EnemyKilledEvent` / `ItemPickedUpEvent` / `DialogueClosedEvent`，无轮询；`QuestEventIntegrationTests` 11 例 |
| 5 | 至少支持击杀、收集、对话三种目标 | ✅ | 三类目标端到端均已跑通（Play 验证） |
| 6 | 多任务可以同时推进 | ✅ | `MultipleQuests_AdvanceFromSameEvent` |
| 7 | 奖励不会重复领取 | ✅ | `TurnIn_Repeated_DoesNotGrantTwice`；已 `Completed` 再提交返回 `AlreadyCompleted` |
| 8 | 任务 UI 能实时展示进度 | ✅ | `QuestUI` 9 例 + Play 观测到 0/3 → 1/3 → 3/3、按钮由灰转亮 |
| 9 | EditMode 测试全部通过 | ✅ | 267 例全绿（基线 186 + 本周 81） |
| 10 | 完整任务流程能在 Play 模式运行 | ✅ | 接取 → 对话 → 拾取 → 击杀 → 待提交 → 提交 → 发奖 → 已完成 |
| 11 | 原有 P2、P3 系统没有回归 | ✅ | 186 例基线（P2 62 + 属性重置 3 + 战斗与状态机 69 + DamageInfo 10 + StatModifier 15 + BattleController 22 + EnemyAI 5）零回归 |
| 12 | 复盘文档与 `AGENTS.md` 阶段状态完成更新 | ✅ | 本节 + §9 标为 P4 已完成 + §12 增 1.15 |

### 遗留技术债

1. **战斗外的伤害源不推进击杀目标**：`EnemyKilledEvent` 只在 `BattleController.ExecuteBasicAttack` 发布，将来的技能、持续伤害、陷阱若绕过该入口，击杀目标不会推进。届时需把发布点下沉到 `CharacterStats` 的死亡转移处。
2. **详情区自动选中，无手动切换**：`QuestUI` 按「待提交 → 进行中 → 任意」挑一个任务显示，多任务并存时玩家无法主动切换。补列表条目点击即可，暂不影响验收。
3. **`QuestTestStarter` 与 `QuestUI` 职责重叠**：前者在 `Start` 里按 ID 自动接取，等 UI 支持接取后应移除。
4. **`ReachLocation` 仅占位**：枚举值 3 已定义，但没有任何检测逻辑，配置了也不会推进。
5. **TMP 新建文本需手动指定中文字体**：默认 `LiberationSans` 不含中文，场景内文本必须设为 `NotoSansSC SDF`，否则显示为方块。

### Git 提交记录

| 提交 | 说明 |
|---|---|
| `c96f7e2` | docs: 周计划以仓库文档为唯一事实源 |
| `6ef3b53` | feat: 创建任务配置数据模型（W4D22） |
| `fa99290` | feat: 补充任务数据资产并迁至 Data/Quest（W4D22） |
| `ed9c667` | feat: 创建任务运行时状态模型（W4D23） |
| `f5b8105` | feat: 实现任务接取与状态管理（W4D24） |
| `e5ea577` | feat: 接入事件驱动任务进度（W4D25） |
| `eeae6b8` | chore: 对齐场景敌人 ID 与任务目标并补全验证场景 |
| `e3d4424` | feat: 实现任务提交与奖励发放（W4D26） |
| `77531fe` | feat: 添加任务列表与详情界面（W4D27） |

> W4D26 与 W4D27 的代码在 Day 27 验收后一并提交，因此分两次落库：先以 Day 26 状态提交奖励发放，再恢复完整文件提交任务界面。

