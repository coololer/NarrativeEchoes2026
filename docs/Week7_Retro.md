# 叙事回响：第七周详细开发与教学计划（P7 存档系统 V1）

> 计划阶段：P7 存档系统 V1（Save System）—— 让游戏世界真正记住玩家的选择
> 周期：Day 43–49 · 预计 7 天 · 单人开发
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17
> 语言：C# 9 / .NET Standard 2.1
> 前置阶段：P6 可视化叙事编辑器 V1 已完成（2026-12-23，367 例 EditMode 测试通过）

注意：本文件先作为开发计划使用，每日完成后在 §十三 追加实际结果，周末再汇总复盘。本周延续第一、二周的教学节奏：为什么要做 → 原理与知识点 → 检查现有代码 → 编写代码 → Unity 点击级配置 → 测试验证 → Git 提交 → 当天复盘。不一开始就给出大量代码，每天拆成若干小步骤，每完成一步先编译或测试，确认通过再继续。

---

## 一、Week 7 的目标

### 1.1 本周最终要做出什么

本周结束后，玩家可以：

* 在游戏中创建存档。
* 保存当前角色属性和位置。
* 保存当前背包物品及数量。
* 保存任务进度和状态。
* 保存剧情变量和关键剧情进度。
* 在三个存档槽位之间独立保存。
* 查看存档时间和基本信息。
* 读取指定存档，恢复游戏状态。
* 删除存档。
* 遇到损坏或不兼容的存档时，能够安全提示，而不是直接让游戏崩溃。

**最终存档界面预期（示意）：**

```
选择存档

存档 01
已有存档
2026-12-23 21:30
等级 5 · 遗迹入口

存档 02
空槽位
暂无存档

存档 03
空槽位
暂无存档

读取 · 保存 · 删除
```

> 以上为目标界面示意，不是本周要求制作的最终美术稿。

### 1.2 本周技术目标

| 模块 | 本周交付 |
|---|---|
| 数据结构 | `SaveData` 存档 DTO |
| 存档管理 | `SaveManager` |
| 序列化 | Newtonsoft.Json |
| 文件操作 | 本地 JSON 文件读写 |
| 存档槽位 | 3 个独立槽位 |
| 角色 | 当前属性、玩家位置 |
| 背包 | 格位、物品 ID、数量 |
| 任务 | 任务状态、目标进度 |
| 叙事 | 剧情变量、关键剧情记录 |
| UI | 存档、读取、删除、槽位展示 |
| 测试 | 序列化、读写、覆盖、损坏、恢复等 |

**本周最重要的原则：存档的是运行时状态，不是 ScriptableObject 配置资产。**

## 二、先理解整个存档架构

这是 Week 7 最重要的知识点。

### 2.1 为什么不能直接保存整个场景？

假设现在玩家有：

* HP = 65
* MP = 30
* 背包里有生命药水 × 3
* 任务「帮助村庄」完成了一半
* 剧情变量 `guard_trust = 2`

如果直接保存整个 GameObject 或 Scene，会遇到很多问题：

* Unity 对象之间有引用关系。
* MonoBehaviour 不能简单地当普通数据保存。
* ScriptableObject 是配置资产，不应该被存档覆盖。
* 场景中的引用和运行时状态不是同一回事。
* 未来改动场景结构后，旧存档可能无法正确恢复。

因此我们采用 **DTO（Data Transfer Object，数据传输对象）**。它只保存需要持久化的数据，不承担游戏业务逻辑。

### 2.2 正确的存档数据流

```
当前游戏运行时状态
CharacterStats · Inventory · QuestManager · GameContext
      │  提取必要状态
      ▼
SaveData DTO
角色 / 背包 / 任务 / 剧情 / 版本 / 时间
      │  Newtonsoft.Json 序列化
      ▼
JSON 文件
Application.persistentDataPath / Saves / slot_01.json
```

读取时反向执行：`JSON → SaveData → 校验 → 恢复各系统运行时状态`。

这个结构有三个优点：

* 游戏逻辑不依赖文件系统。
* 文件格式不依赖 Unity 场景对象。
* 以后更换存储方式时，不需要重写角色、背包和任务系统。

### 2.3 本周的代码架构

遵守项目现有 `Runtime / Editor` 分层：

```
Assets/_Project/Scripts/Runtime/Save/
├── SaveData.cs
├── SaveManager.cs
├── SaveSlotInfo.cs
├── SaveResult.cs
├── PlayerSaveData.cs
├── InventorySaveData.cs
├── QuestSaveData.cs
└── NarrativeSaveData.cs
```

测试目录：

```
Assets/_Project/Tests/Editor/Save/
├── SaveDataTests.cs
├── SaveManagerTests.cs
├── SaveSerializationTests.cs
└── SaveRestoreTests.cs
```

说明：这是计划中的初始拆分，不要求为了凑文件数量而创建空类。实际实现时，每个类有明确职责再创建；如果现有数据结构适合复用，也不重复造轮子。

### 2.4 每个类负责什么？

| 类 | 职责 |
|---|---|
| `SaveData` | 存档总数据、版本和时间 |
| `PlayerSaveData` | 角色属性和位置 |
| `InventorySaveData` | 背包格位数据 |
| `QuestSaveData` | 任务状态和目标进度 |
| `NarrativeSaveData` | 剧情变量和关键剧情历史 |
| `SaveSlotInfo` | 存档槽位展示信息 |
| `SaveResult` | 保存、读取、删除操作结果 |
| `SaveManager` | 组织采集、序列化、读写和恢复 |

其中 `SaveManager` 是本周的核心协调类，但不应该把所有系统的业务规则都塞进去。

## 三、本周范围红线

我们这周只做 V1，不把存档系统变成大型框架。

**本周做：**

* 3 个本地存档槽位。
* JSON 文件。
* 保存和读取。
* 删除和覆盖。
* 存档时间。
* 存档格式版本号。
* 损坏文件的异常处理。
* 角色、背包、任务、剧情状态。
* 基本存档 UI。
* 自动化测试和 Play 测试。

**本周不做：**

* 云存档。
* Steam Cloud。
* 多人同步。
* 加密存档。
* 存档压缩。
* 复杂的跨版本自动迁移框架。
* 中途保存战斗回合、正在显示的对话或尚未完成的 Choice。
* 存档系统编辑器工具。

特别说明：战斗和叙事执行中的临时状态，本周不做完整恢复。我们先定义安全保存点，例如非战斗、非对话的探索状态。这能显著降低恢复流程的复杂度。

## 四、七天详细开发计划

本周总任务分配：

| 日期 | 主题 |
|---|---|
| Day 43 | 存档架构与 DTO |
| Day 44 | 角色与背包数据采集 |
| Day 45 | 任务与剧情数据采集 |
| Day 46 | JSON 序列化与文件读写 |
| Day 47 | 存档读取与状态恢复 |
| Day 48 | 三个槽位与存档 UI |
| Day 49 | 完整回归与验收 |

### Day 43：存档系统架构与 SaveData DTO

**目标：确定存档边界和数据结构。**

#### 今天要解决的问题

首先要明确：游戏中哪些数据是需要保存的？不要看到一个类就把它全部序列化。

| 数据 | 是否保存 | 原因 |
|---|---|---|
| `CharacterStats` 当前 HP/MP | 是 | 玩家实际状态 |
| `CharacterStats` 基础属性配置 | 否 | 来自 ScriptableObject |
| `Inventory` 当前格位 | 是 | 玩家物品状态 |
| `ItemData` 配置 | 否 | 来自 ScriptableObject |
| `QuestRuntime` 进度 | 是 | 运行时变化 |
| `QuestData` 配置 | 否 | 任务定义 |
| `NarrativeGraphData` | 否 | 叙事图配置资产 |
| 剧情变量 | 是 | 影响后续剧情 |
| GraphView 节点位置 | 否 | 编辑器数据，与游戏无关 |

#### 知识点：DTO 与领域对象分离

```
CharacterStats
    │ 提取
    ▼
PlayerSaveData
    │ 保存到
    ▼
SaveData
```

`CharacterStats` 负责游戏运行时规则；`PlayerSaveData` 只负责描述存档中的属性数值。这样不会让角色属性系统依赖 Newtonsoft 或文件系统。

#### 先检查已有代码

今天先阅读：

* `CharacterStats.cs`
* `CharacterStatsData.cs`
* `CharacterStatsController.cs`
* `Inventory.cs`
* `InventorySlot.cs`
* `InventoryManager.cs`
* `QuestRuntime.cs`
* `QuestObjectiveRuntime.cs`
* `QuestManager.cs`
* `GameContext.cs`

需要确认：

* 哪些属性可以读取？
* 哪些属性可以恢复？
* 背包是否可以完整导出和重建？
* 任务运行时对象是否有足够的读取接口？
* 剧情变量保存的是哪些类型？

这些问题必须依据实际代码确定，不能猜字段名，也不能为了存档随意改核心类 API。

#### 今天计划新增

**文件 1：SaveData.cs**

职责：`SaveVersion`、`SaveTimeUtc`、`PlayerData`、`InventoryData`、`QuestData`、`NarrativeData`。

**文件 2：PlayerSaveData.cs**

计划包含：当前 HP、当前 MP、必要的运行时属性修正（如果现有属性系统确实存在需要持久化的修正）、玩家位置、玩家朝向。

注意：最大 HP、最大 MP、攻击力等配置属性优先由原有配置资产恢复，只有确实属于运行时变化的数据才进入存档。

**文件 3：SaveResult.cs**

用于表达：`Success`、`InvalidSlot`、`FileNotFound`、`CorruptedData`、`UnsupportedVersion`、`IoError`。具体枚举值在编码时再根据操作需求确定，不需要过度设计。

#### Unity 操作

1. 在 Project 窗口打开 `Assets/_Project/Scripts/Runtime/`。
2. 创建 `Save` 文件夹。
3. 在其中创建对应的 C# 脚本。
4. 等待 Unity 编译。
5. 确认没有编辑器专属 API 混入 Runtime。

#### Day 43 验收

* 存档数据与运行时对象分离。
* `SaveData` 能完整表达一个存档。
* 没有直接引用 ScriptableObject 配置资产。
* 数据结构可序列化。
* 编译无错误。

测试目标：本日主要测试 DTO 默认值、字段初始化和数据结构，不急着测试文件读写。

**Git：** `feat:建立存档数据结构（W7D43）`

### Day 44：角色属性与背包数据采集

**目标：保存玩家角色与物品数据。**

#### 今天要解决的问题

昨天定义了存档结构，今天需要解决：如何从现有运行时对象提取数据？这里要复用第二周完成的角色属性和背包系统。

#### 知识点：数据映射

数据映射就是把不同类型的数据转换为统一的存档格式。

```
CharacterStats
  CurrentHP = 65
  CurrentMP = 30
        │
        ▼
PlayerSaveData
  CurrentHP = 65
  CurrentMP = 30
```

背包：

```
Inventory
  Potion × 3
  OldKey × 1
        │
        ▼
InventorySaveData
  ItemId = potion, Amount = 3
  ItemId = old_key, Amount = 1
```

我们不保存 `ItemData` 的 Unity 对象引用，而是保存稳定的 `ItemId`。读取时通过 `InventoryManager` 已有的配置表找到对应物品配置。

#### 计划新增：InventorySaveData.cs

负责描述一个背包槽位的数据，计划字段：

* `ItemId`
* `Amount`

如果当前背包使用 `List<InventorySlot>`，则保存时按照实际格位遍历，不能只保存一个聚合数量字典，否则会丢失格位布局。

#### 采集逻辑

今天会逐步实现：

* 从 `CharacterStats` 读取当前值。
* 从玩家 Transform 读取位置和旋转。
* 从 `Inventory` 读取格位。
* 生成 `PlayerSaveData` 和 `InventorySaveData`。

#### 设计原则

不要让 `SaveManager` 自己知道背包的堆叠算法。例如：

* 背包有多少格。
* 一个格子最多能堆多少。
* 如何跨格移除物品。

这些都是 `Inventory` 的业务规则，存档只负责保存结果。

#### 测试

新增测试：

* 角色 HP/MP 能正确映射。
* 空背包保存为空列表。
* 单格物品保存正确。
* 多格堆叠保存正确。
* 不同物品 ID 不混淆。
* 保存后修改原始背包，已经生成的 DTO 不应跟着变化。

最后一条很重要，它能证明 DTO 是独立数据快照，而不是原始对象引用。

#### Unity 验收

在 `TestPlayground`：

1. 进入 Play。
2. 拾取生命药水。
3. 拾取任务物品。
4. 受到伤害。
5. 在调试测试入口采集数据。
6. 检查 Console 输出的 DTO 内容。

**Day 44 完成标准：角色和背包可以转换为独立存档数据。**

**Git：** `feat:完成角色与背包存档数据采集（W7D44）`

### Day 45：任务进度与剧情数据采集

**目标：保存 RPG 最核心的进度状态。** 这是本周比较重要的一天。

#### 为什么任务和剧情需要特殊处理？

角色属性和背包相对简单，但是任务和剧情有复杂的状态。例如：

```
任务：帮助村庄
状态：InProgress
目标：
  收集生命药水：2 / 3
  击败史莱姆：1 / 3
```

如果只保存任务 ID，那么读取时只能知道玩家接了任务，却不知道任务完成到哪一步。

剧情也类似。假设玩家已经：

* 选择相信守卫。
* 获得古旧徽章。
* 将 `guard_trust` 设置为 2。
* 开启隐藏剧情分支。

这些都可能影响后续结局。

#### 知识点：保存运行时状态，而不是配置

任务配置 `QuestData` 不需要保存。需要保存的是：

* `QuestId`
* `QuestState`
* 每个目标的当前进度
* 已领取奖励等确实存在的运行时状态

任务目标定义依然来自 `QuestData`。加载时通过 `QuestId` 找回配置，然后恢复运行时状态。

#### 计划新增：QuestSaveData.cs

负责：

* `QuestId`
* `QuestState`
* `ObjectiveProgress`

目标进度需要使用稳定的目标标识。如果当前 `QuestObjectiveData` 没有稳定 ID，本周先检查已有配置结构，决定使用现有唯一字段，还是新增字段并做好旧资产兼容，不能直接拿数组索引作为长期存档标识。

#### 计划新增：NarrativeSaveData.cs

负责：

* 整数剧情变量。
* 布尔剧情变量。
* 关键选择历史。
* 必须持久化的剧情标记。

这里要检查 `GameContext` 的实际数据类型与访问接口，不能擅自假设所有剧情变量都是同一种类型。

#### 重要设计：剧情恢复边界

本周只恢复已结束节点所产生的剧情结果。不保存：

* 当前等待用户点击的 Dialogue。
* 当前等待玩家选择的 Choice。
* 正在执行中的 Event。
* 当前执行器内部的临时调用栈。

原因：这些属于叙事执行过程状态，不是稳定的剧情世界状态。

#### 测试

任务：

* 未接取任务的处理。
* `InProgress` 任务保存。
* `ReadyToTurnIn` 任务保存。
* `Completed` 任务保存。
* 多目标进度正确。

剧情：

* 空剧情变量。
* 整数变量。
* 布尔变量。
* 多次选择历史。
* 读取后剧情变量保持一致。

#### Day 45 验收

在 `TestPlayground` 中：

1. 接取一项任务。
2. 推进一个目标。
3. 设置剧情变量。
4. 生成 `QuestSaveData` 和 `NarrativeSaveData`。
5. 对比游戏中的实际状态。

**当天完成标准：任务和剧情状态可以转换为独立 DTO。**

**Git：** `feat:完成任务与剧情存档数据采集（W7D45）`

### Day 46：Newtonsoft JSON 序列化与本地文件读写

**目标：第一次真正写入 JSON 文件。**

#### 今天要解决的问题

前面三天已经能够生成 `SaveData`。今天让它真正变成磁盘上的文件。例如：

```json
{
  "SaveVersion": 1,
  "SaveTimeUtc": "2026-12-23T20:30:00Z",
  "PlayerData": {
    "CurrentHP": 65,
    "CurrentMP": 30
  },
  "InventoryData": [],
  "QuestData": [],
  "NarrativeData": {}
}
```

> 这是结构示意，最终 JSON 字段以实际 DTO 为准。

#### 知识点 1：序列化与反序列化

序列化：`C# 对象 → JSON 字符串`；反序列化：`JSON 字符串 → C# 对象`。

本项目已经确定使用 Newtonsoft.Json，而不是 Unity 的 `JsonUtility`。原因：

* 支持 Dictionary。
* 支持复杂对象结构。
* 支持多态类型信息。
* 可以配置字段和属性的序列化行为。

#### 知识点 2：为什么使用 Application.persistentDataPath？

游戏存档不应该写入：

* `Assets/`
* `ProjectSettings/`
* `Library/`

这些位置属于 Unity 项目数据，不是游戏运行时存储位置。我们使用 `Application.persistentDataPath`，它是 Unity 为应用程序提供的持久化数据目录。计划的目录：

```
persistentDataPath/
└── Saves/
    ├── slot_01.json
    ├── slot_02.json
    └── slot_03.json
```

#### 计划新增：SaveManager.cs

今天先实现最基础的文件管理能力：

* 获取存档目录。
* 根据槽位生成文件路径。
* 创建存档目录。
* 保存 JSON。
* 读取 JSON。
* 删除 JSON。
* 捕获文件读写异常。

今天不急着接入全部游戏系统，先使用简单的测试 DTO 验证文件操作。

#### 文件安全设计

不能直接在目标文件上进行不受保护的写入。建议使用：

```
SaveData
   │
   ▼
JSON
   │
   ▼
slot_01.tmp
   │ 写入完成
   ▼
slot_01.json
```

这样可以减少写入中断造成存档文件不完整的风险。实现时根据 Unity 当前运行平台，使用安全的文件替换策略；如果平台不支持原子替换，则采用明确的临时文件与备份回退流程。

#### Newtonsoft 多态序列化注意事项

项目架构已经规定使用 `TypeNameHandling.Auto`，这主要是为了支持叙事系统中的 `[SerializeReference]` 多态数据。不过，Newtonsoft.Json 官方文档明确提醒：反序列化时启用类型信息需要验证允许的类型，不能无条件信任 JSON 中的 `$type`。因此本周必须增加类型白名单或自定义 `ISerializationBinder`，并且只读取本地游戏存档。这也是存档系统的安全边界。

#### 测试：SaveManagerTests.cs

| 测试 | 预期 |
|---|---|
| 保存一个对象 | 文件存在 |
| 读取一个对象 | 数据一致 |
| 保存后覆盖 | 新数据生效 |
| 删除存档 | 文件不存在 |
| 读取不存在的文件 | 返回明确失败结果 |
| JSON 格式损坏 | 返回损坏结果 |
| 文件夹不存在 | 自动创建 |
| 非法槽位 | 拒绝操作 |

测试文件要使用独立临时目录，不能碰玩家真实存档，也不能把临时文件留在仓库里。

#### Unity 操作

1. 等待 Unity 编译。
2. 在 `TestPlayground` 中运行测试入口。
3. 触发一次保存。
4. 在 Console 打印实际文件路径。
5. 使用文件管理器打开该路径。
6. 用文本编辑器查看 JSON。
7. 再次运行读取测试。

**Day 46 完成标准：能够安全地将一个 DTO 写入 JSON，并从 JSON 恢复 DTO。**

**Git：** `feat:实现 Newtonsoft JSON 存档文件读写（W7D46）`

### Day 47：读取存档与恢复游戏状态

**目标：从 JSON 恢复真实游戏状态。** 这是本周技术难度最高的一天。

#### 今天要解决的问题

昨天已经能够保存 JSON，但这还不是真正的存档系统。真正的存档系统必须做到：保存前后的游戏状态一致。例如：

```
保存之前                    读取之后
65 / 100 HP                 65 / 100 HP
生命药水 ×3                 生命药水 ×3
任务进度 2/3                 任务进度 2/3
guard_trust = 2             guard_trust = 2
```

#### 知识点：恢复顺序

恢复游戏状态不能随意执行。例如背包需要物品配置表，任务需要任务配置表。因此建议按依赖关系恢复：

```
1. 读取 JSON
2. 校验 SaveVersion 和数据完整性
3. 恢复角色基础状态
4. 恢复背包
5. 恢复任务
6. 恢复剧情变量
7. 恢复玩家位置
8. 通知 UI 刷新
```

注意：这个顺序是初步设计，实际要依据现有系统的依赖关系调整。例如任务恢复时，不能再次执行任务奖励，否则读取一次存档就重复发放一次奖励。

#### 最重要的设计：不要重复触发业务事件

举个例子：玩家有生命药水 ×3。读取存档时，我们要恢复背包数量为 3。不能通过调用普通拾取逻辑来恢复：

```
读取存档
  ↓
调用 AddItem
  ↓
发布 ItemAddedEvent
  ↓
任务系统认为玩家又拾取了药水
  ↓
任务进度错误
```

所以必须区分：

* 正常游戏操作。
* 存档状态恢复。

恢复操作应该提供明确的 `Restore` / `Import` 入口，并且不能误触发拾取、奖励、剧情动作等业务逻辑。这是本周最值得掌握的架构知识点之一。

#### 计划新增或调整

`SaveManager`：

* `CaptureCurrentState()`
* `RestoreFromSaveData()`
* `LoadGame(int slotIndex)`

具体 API 以现有代码和各系统实际接口为准。如果需要给 `Inventory`、`QuestManager` 等增加恢复接口，优先新增职责清晰的方法，不随意改动旧方法语义。

#### 异常处理

以下情况必须处理：

* 存档为空。
* 存档格式损坏。
* 版本不支持。
* 角色数据不完整。
* 背包包含已经不存在的 `ItemId`。
* 任务配置已经不存在。
* 剧情数据字段缺失。

处理原则：

* 不允许读取失败后直接把游戏状态恢复成半成品。
* 在真正修改游戏状态之前，先完成数据解析与校验。
* 对缺失的非关键配置项，可以按明确规则跳过并记录警告。
* 对核心数据错误，应返回失败，并保留当前游戏状态。

建议采用两阶段恢复：先构建并验证恢复计划，再执行状态应用。

#### 测试：SaveRestoreTests.cs

至少覆盖：

* 角色属性恢复。
* 背包数量恢复。
* 任务状态恢复。
* 任务目标进度恢复。
* 剧情变量恢复。
* 多个系统组合恢复。
* 恢复过程不重复发放奖励。
* 读取失败时不修改现有状态。

#### Unity 手动验证

1. 打开 `TestPlayground`。
2. 进入 Play。
3. 受到伤害，记录当前 HP。
4. 拾取物品。
5. 接取任务并推进目标。
6. 修改剧情变量。
7. 保存到槽位 1。
8. 继续游戏，故意改变以上数据。
9. 读取槽位 1。
10. 对比所有数据是否恢复。

**Day 47 完成标准：真正跑通一次跨运行时状态变化的保存与恢复。**

**Git：** `feat:实现游戏运行时状态恢复（W7D47）`

### Day 48：三个存档槽位与 uGUI 存档界面

**目标：玩家可以在游戏中使用存档系统。**

#### 为什么 UI 放到第六天？

因为 UI 应该展示稳定的存档接口。如果在存档系统还没有实现时先做 UI，就会出现：

* 按钮没有明确的业务入口。
* UI 自己拼文件路径。
* UI 自己操作 JSON。
* UI 直接修改角色和背包。

这些都违反项目现有架构。今天我们只让 UI 调用 `SaveManager` 的公开接口。

#### 知识点：表现层与业务层分离

```
Save UI
   ├── 保存按钮
   ├── 读取按钮
   └── 删除按钮
         │
         ▼
     SaveManager
         │
         ▼
       SaveData
         │
         ▼
      JSON 文件
```

UI 不应该知道：

* JSON 怎么序列化。
* 文件在哪个目录。
* 怎么恢复角色。
* 怎么恢复任务。

#### 计划新增：SaveSlotInfo.cs

用于 UI 展示：

* `SlotIndex`
* 是否存在存档
* 存档时间
* 角色等级或名称（现有数据支持时）
* 当前场景或安全保存点名称

这里不保存整个 `SaveData`，只返回界面需要展示的摘要信息。

#### 三个槽位设计

| 槽位 | 文件 |
|---|---|
| 1 | `slot_01.json` |
| 2 | `slot_02.json` |
| 3 | `slot_03.json` |

槽位操作：

| 当前状态 | 可执行操作 |
|---|---|
| 空槽位 | 保存 |
| 已有存档 | 保存覆盖、读取、删除 |

删除前要有确认；覆盖前也应提示玩家。

#### Unity UI 创建

本项目运行时 UI 使用 uGUI + TextMeshPro，不使用 UI Toolkit。计划结构：

```
Canvas
└── SavePanel
    ├── TitleText
    ├── SlotList
    │   ├── SaveSlot_01
    │   ├── SaveSlot_02
    │   └── SaveSlot_03
    ├── SaveButton
    ├── LoadButton
    ├── DeleteButton
    └── BackButton
```

每个 Slot 至少显示：

* 槽位编号。
* 空槽位或存档信息。
* 存档时间。
* 当前选中状态。

#### 交互流程

```
选择存档槽位
      ↓
判断是否为空
      ↓
根据状态更新按钮
      ↓
玩家点击保存 / 读取 / 删除
      ↓
调用 SaveManager
      ↓
根据 SaveResult 显示成功或失败
      ↓
刷新三个槽位
```

#### 测试

* 三个槽位可以分别保存。
* 保存槽位 1 不覆盖槽位 2。
* 保存槽位 3 不覆盖槽位 1。
* 空槽位不能读取。
* 已有存档可以覆盖。
* 删除后显示空槽位。
* 删除一个槽位不影响其他槽位。
* UI 与文件实际状态保持一致。

#### Day 48 验收

在 Unity Play 模式：

1. 打开存档界面。
2. 保存到槽位 1。
3. 再保存到槽位 2。
4. 修改玩家状态。
5. 覆盖槽位 1。
6. 读取槽位 2。
7. 删除槽位 1。
8. 检查槽位 2 和槽位 3。

**Day 48 完成标准：三个存档槽位可以通过 UI 独立操作。**

**Git：** `feat:完成三槽位存档界面（W7D48）`

### Day 49：完整回归、异常测试与最终验收

**目标：P7 存档系统 V1 收官。**

#### 今天不是继续堆功能

今天重点是证明整个存档系统可靠。存档系统有一个特点：正常情况下能保存，不代表异常情况下不会丢数据。因此今天要重点测试边界情况。

#### 知识点：存档版本管理

假设今天的存档结构是 `SaveVersion = 1`。未来我们给角色增加新的持久化字段，存档结构可能变成 `SaveVersion = 2`。那么旧版本存档怎么办？我们必须明确版本策略。

本周 V1 只要求：

* 保存当前版本号。
* 读取时检查版本号。
* 版本不兼容时拒绝读取并给出提示。
* 保留原始文件，不要自动覆盖旧档。

未来版本再增加迁移方法，例如：

```
SaveVersion 1
      ↓
MigrateToVersion2()
      ↓
SaveVersion 2
```

不要本周就做一个复杂的通用迁移框架。

#### 完整测试清单

| # | 测试内容 | 预期结果 |
|---|---|---|
| 1 | 新建空存档 | 成功 |
| 2 | 保存角色状态 | 数据一致 |
| 3 | 保存背包 | 格位和数量一致 |
| 4 | 保存任务 | 状态和进度一致 |
| 5 | 保存剧情变量 | 数值一致 |
| 6 | 保存三个槽位 | 互不覆盖 |
| 7 | 覆盖存档 | 新数据生效 |
| 8 | 删除存档 | 指定文件删除 |
| 9 | 读取不存在的存档 | 明确失败 |
| 10 | 读取损坏 JSON | 不崩溃 |
| 11 | 读取未知版本 | 拒绝加载 |
| 12 | 恢复背包 | 不重复发布拾取事件 |
| 13 | 恢复任务 | 不重复发放奖励 |
| 14 | 恢复失败 | 当前游戏状态不被部分覆盖 |
| 15 | 重启游戏再读取 | 状态保持 |

#### 真实 Play 测试流程

这一步非常重要。我们需要从一个完整的游戏流程验证存档：

1. 运行 `TestPlayground`。
2. 让玩家受到伤害。
3. 拾取生命药水。
4. 获取一个任务物品。
5. 接取任务。
6. 推进任务目标。
7. 和遗迹守卫对话。
8. 做出一次关键剧情选择。
9. 保存到槽位 1。
10. 继续游戏，改变 HP、背包、任务和剧情变量。
11. 退出 Play。
12. 重新进入 Play。
13. 读取槽位 1。
14. 检查所有状态是否恢复。

注意：存档必须在明确的安全点创建；不要为了测试而在 Choice 等待输入时强行恢复执行器内部状态。

#### 完整测试数量目标

Week 6 的历史测试基线是 **367 项** EditMode 测试。本周计划新增约 30–45 项测试，覆盖：

* DTO。
* JSON 序列化。
* 文件操作。
* 槽位。
* 状态恢复。
* 失败回滚。
* 版本兼容。

**本周目标测试量：397–412**（367 项历史基线 + 预计新增 30–45 项；最终以实际测试结果为准）。不为了凑数量增加没有价值的测试。

#### Day 49 最终交付

* `SaveData` 数据结构完整。
* 角色状态可以保存和读取。
* 背包可以保存和读取。
* 任务可以保存和读取。
* 剧情变量可以保存和读取。
* 三个槽位互相独立。
* 可以覆盖存档。
* 可以删除存档。
* 可以处理损坏文件。
* 可以检查版本号。
* 读取失败不会破坏当前游戏状态。
* Play 模式完整流程通过。
* EditMode 测试全部通过。
* GitHub 提交推送成功。

**Git：** `feat:完成 P7 存档系统 V1`

## 五、Week 7 的关键技术决策

这部分建议认真看，因为它决定存档系统以后会不会变成难以维护的代码。

### 5.1 存档 DTO 不直接引用 Unity 对象

不保存：

```csharp
public GameObject Player;
public Transform PlayerTransform;
public ItemData Item;
public QuestData Quest;
```

保存：

```csharp
public string ItemId;
public string QuestId;
public float PositionX;
public float PositionY;
public float PositionZ;
```

这样即使场景重建，存档也不依赖原来的对象实例。

### 5.2 配置资产与运行时数据分离

| 类型 | 处理方式 |
|---|---|
| `CharacterStatsData` | 不保存 |
| `ItemData` | 不保存 |
| `QuestData` | 不保存 |
| `NarrativeGraphData` | 不保存 |
| `CharacterStats` 当前状态 | 保存 |
| `Inventory` 当前格位 | 保存 |
| `QuestRuntime` 进度 | 保存 |
| `GameContext` 剧情变量 | 保存 |

这与我们 P2–P6 一直坚持的数据驱动架构一致。

### 5.3 不让 SaveManager 变成上帝对象

不要让 `SaveManager` 自己处理：

* 物品堆叠。
* 任务奖励。
* 角色属性计算。
* 剧情节点执行。

它只负责协调：

```
采集数据
  ↓
组成 DTO
  ↓
保存文件
  ↓
读取文件
  ↓
协调恢复
```

每个业务系统仍然负责自己的状态。

### 5.4 不直接保存正在执行的 NarrativeExecutor

这是一个非常重要的边界。P5 已经完成了七种节点、执行器、Presenter、条件和动作系统。但正在运行的叙事流程可能处于：

* Dialogue 等待输入。
* Choice 等待选择。
* Event 执行中。
* Jump 跳转中。

如果直接保存执行器内部状态，未来还必须恢复节点指针、执行栈、等待状态和事件生命周期。这已经是另一个复杂功能。因此 P7 V1 只保存剧情结果，不保存执行器内部过程。

### 5.5 旧档兼容原则

任何对 `SaveData` 或叙事存档字段的修改，都必须同步说明旧档兼容策略。这是项目 `AGENTS.md` 已经规定的架构契约。本周先采用**明确版本号 + 不兼容时拒绝读取**的策略。

### 5.6 存档写入与安全性

本地 JSON 不是可信数据。玩家可能手动修改文件，也可能因为异常退出造成文件损坏。因此：

* 读取时必须验证关键字段。
* 不接受未知的多态类型。
* 不允许无限制反序列化任意 `$type`。
* 写入失败不能删除原存档。
* 不允许在失败后悄悄生成一个空存档覆盖旧存档。

Newtonsoft.Json 官方文档也明确指出，启用 `TypeNameHandling` 时应使用类型验证机制。

## 六、Week 7 文件交付清单

以下是预计交付的文件结构。

| 目录 | 文件 | 说明 |
|---|---|---|
| `Runtime/Save` | `SaveData.cs` | 存档根 DTO |
| `Runtime/Save` | `PlayerSaveData.cs` | 玩家数据 |
| `Runtime/Save` | `InventorySaveData.cs` | 背包数据 |
| `Runtime/Save` | `QuestSaveData.cs` | 任务数据 |
| `Runtime/Save` | `NarrativeSaveData.cs` | 剧情数据 |
| `Runtime/Save` | `SaveSlotInfo.cs` | 槽位摘要 |
| `Runtime/Save` | `SaveResult.cs` | 操作结果 |
| `Runtime/Save` | `SaveManager.cs` | 存档协调器 |
| `Tests/Editor/Save` | `SaveDataTests.cs` | DTO 测试 |
| `Tests/Editor/Save` | `SaveManagerTests.cs` | 文件操作测试 |
| `Tests/Editor/Save` | `SaveSerializationTests.cs` | 序列化测试 |
| `Tests/Editor/Save` | `SaveRestoreTests.cs` | 恢复测试 |

实际新增数量以最终实现为准。预计新增：8 个左右运行时代码文件、4 个测试文件。

## 七、Week 7 风险与应对方案

| 风险 | 解决方案 |
|---|---|
| 角色属性不能直接设置 | 检查现有 API，提供明确的恢复入口 |
| 背包恢复触发任务事件 | 使用独立恢复接口，不走普通拾取流程 |
| 任务恢复重复发放奖励 | 恢复状态不执行任务奖励 |
| 剧情变量类型不统一 | 按 `GameContext` 实际结构设计 DTO |
| `ItemId` 已失效 | 跳过并记录明确警告，按规则校验 |
| JSON 损坏 | 返回错误，不覆盖旧存档 |
| 多态反序列化风险 | 类型白名单 |
| 加载中途失败 | 先校验、后应用，避免半恢复 |
| 存档 UI 与业务耦合 | UI 只调用 `SaveManager` |
| 未来版本字段改变 | `SaveVersion` 版本控制 |

## 八、本周每天的教学和 Git 节奏

为了延续第一、二周的教学质量，我们不采用一次性大改。每一天都遵守：

* **先检查已有代码**：确认已有类、字段、方法和历史决策，不重复实现。
* **讲清楚原理**：先解释今天为什么要做，以及它与已有系统的关系。
* **小步提供代码**：一个文件或一组紧密相关的修改，完成后立即编译。
* **Unity 点击级操作**：说明创建对象、配置 Inspector、运行场景的具体步骤。
* **自动化和手动验证**：每天都有明确的测试用例和预期结果。
* **当天收尾与 Git**：达到里程碑后再提交，不在功能还未验证时提前提交。

建议每日提交信息统一使用：`feat:中文描述（W7Dxx）`。Day 49 完成后再做一次本周最终提交和远程核对。

## 九、我对 Week 7 的额外建议

这周有三个地方值得特别重视。

**第一，先做纯数据存档，再做 UI。** 这样可以独立测试存档系统，不会让 UI 干扰数据逻辑。

**第二，读取失败必须保护当前游戏状态。** 这是存档系统与普通 JSON 读写最大的区别。读取一半失败，不能让角色有 HP、背包却为空、任务却被重置。

**第三，所有恢复操作必须避免重复触发游戏事件。** 特别是背包拾取事件、任务进度事件和奖励事件。这些都是 P2、P4 已经花费大量时间建立的系统，不能让 P7 把它们破坏掉。

## 十、Week 7 完成后，项目会达到什么程度？

**Narrative Echoes · 项目路线**

* **P1–P5：游戏运行时系统** —— 已完成。角色、背包、战斗、任务、数据驱动叙事。
* **P6：可视化叙事编辑器** —— 已完成。GraphView 节点编辑、数据同步、持久化和校验。
* **P7：存档系统** —— 本周计划。JSON 多槽位存档、状态恢复和异常保护。
* **P8：LLM 动态对话** —— 后续阶段。OpenAI 兼容接口、本地降级、NPC 动态对话。

P7 完成后，项目就具备了比较完整的 RPG 基础闭环：

```
探索 → 交互 → 战斗 → 任务 → 剧情分支 → 保存进度 → 重新读取
```

这会让作品集从一组独立的系统演示，逐渐变成一个能够持续游玩的游戏原型。

## 十一、正式开始之前

建议把这份计划作为 Week 7 的正式开发基线。

第一天我们先不写 `SaveManager`。先做 **Day 43 Step 1**：检查现有 `CharacterStats`、`Inventory`、`QuestManager` 和 `GameContext` 的真实数据接口，绘制一张「运行时数据 → SaveData」映射表。

这样能准确知道哪些数据已经有读取接口、哪些需要增加恢复接口，避免一上来就修改核心系统。

## 十二、参考资料与项目基线

* 项目架构约定：`AGENTS.md`
* 第一周复盘：`docs/Week1_Retro.md`
* 第二周复盘：`docs/Week2_Retro.md`
* 第六周复盘：`docs/Week6_Retro.md`
* Newtonsoft.Json 序列化配置与 `TypeNameHandling` 安全说明（官方文档）

## 十三、每日实际结果与周末复盘

> 每日完成后在本节追加记录，周末汇总。Day 43–49 记录见下。

### 13.1 每周汇总

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 7 天（Day 43–49） |
| 新增运行时代码 | Runtime 36 个文件改动，+2,854 / −111（净增 2,743 行）；其中新增 12 个 `.cs` 与配套 `.meta`，`Save/` 下 9 个归档类、`SaveMenuPresenter` / `SaveSlotView` / `SaveMenuToggle` 共 1,653 行新文件；另改动 `CharacterStats`、`PlayerMovement`、`Inventory`、`InventoryManager`、`QuestManager`、`QuestRuntime` / `QuestObjectiveRuntime` / `QuestRewardRuntime`、`GameContext`、`NarrativePresenter`、`BattleInputPresenter` 的恢复接口与守卫（+1,201 / −111） |
| 新增测试数量 | **125 例**（Week 6 基线 367 → 492；14 个新测试文件，按 `TestResults.xml` 实际展开：`SaveDataTests` 7、`SaveDataCollectorTests` 6、`SaveDataQuestNarrativeTests` 8、`SaveManagerTests` 16、`CharacterStatsRestoreTests` 19、`InventoryRestoreTests` 19、`GameContextRestoreTests` 9、`QuestManagerRestoreTests` 6、`SaveLoadCoordinatorSlotInfoTests` 11、`SaveSlotViewTests` 6、`SaveMenuPresenterTests` 8、`SaveLoadCoordinatorOverwriteTests` 3、`SaveLoadCoordinatorSlotIsolationTests` 3、`SaveLoadCoordinatorRestoreIntegrationTests` 4；D49 共新增 20 例）。超出计划预估 30–45 例（原目标 397–412），原因是 D47 恢复接口/两端校验、D48 槽位摘要与 UI、D49 异常与集成用例细分覆盖真实分支，未为凑数添加空壳测试 |
| 测试通过数量 | **492 / 492**（EditMode，0 失败；`TestResults.xml` 2026-12-27 02:18，Unity 6.3 6000.3.28f1） |
| 存档端到端测试 | Play Mode 完整流程通过（2026-12-27，`TestPlayground`）：UI 删除旧档 → H/M 掉血掉蓝 → 拾取生命药水×2 / 古老钥匙 → 遗迹守卫对话选「调查遗迹」→ 槽位 1 保存 → 继续改 HP/背包/分支 → 退出 Play 重进 → 读取槽位 1；HP/MP/位置/朝向/背包/任务进度恢复一致，无重复拾取/奖励事件，Console 无报错。D48 Play 手测覆盖三槽位独立保存/读取/删除/确认与战斗中拒绝保存/读取 |
| 发现的主要 Bug | ① `GetSlotInfo` 只判断 JSON 可解析，缺失子 DTO 的存档会被当成有效档展示并可被覆盖；② `TrySave` 可覆盖损坏/未知版本槽位，违背「保留原始文件」；③ `InventoryRestoreTests.Restore_DoesNotRaiseInventoryEvents` 断言与 Notify 需通知 UI 的设计冲突；④ `SaveMenuPresenter.BeginConfirmation` 在确认面板缺失时未清 `_pendingAction`，后续点确认可能误执行旧操作；⑤ D48 UI 首版无打开入口、含占位英文、布局溢出/选中指示器压按钮；⑥ `.codely-cli/` 869 个文件 121 MB 与临时手测脚本 `SaveLoadTestInput.cs` 被误提交；⑦ 计划中的 `SaveResult` 枚举未落地（D43 起统一用 `bool + out string error`）；⑧ 部分槽位边界（越界槽位）提示不明确 |
| 解决方式 | ① `GetSlotInfo` 在解析后复用 `ValidateSaveData`，越界槽位返回「存档槽位无效。」；② `TrySave` 入口发现槽位已有不可读存档直接拒绝并返回原因，原文件逐字保留（`SaveLoadCoordinatorOverwriteTests` 3 例）；③ 测试改名 `Restore_RaisesOnlyInventoryChangedEvent`（新增 0 / 移除 0 / 变化 1）并补 Notify 重复调用幂等；④ 空确认面板重置待执行操作；⑤ 补 `SaveMenuToggle`（Tab 开关）与关闭按钮、重排 `SaveMenuPanel` 与 `SaveSlot.prefab`、全中文文案；⑥ `.gitignore` 加 `/.codely-cli/`、`git rm --cached` 并删除手测脚本（`bdb2a58`）；⑦ 明确记入偏差与后续版本再议；⑧ 统一校验与提示文案 |
| 未完成任务 | ① `SaveResult` 枚举未实现（统一 `bool + out string error`，与计划文档存在偏差）；② `.codely-cli/` 121 MB 仍留在远端历史，是否 force push 改写待用户决定；③ Play 流程内剧情变量无写入入口（`NG_Ruins_Guard.asset` 无 Event 节点、场景无其他玩法入口），经确认本期不补 Event 节点，变量持久化由 EditMode 测试覆盖；④ 旧技术债未清：`NG_Ruins_test.asset` 夹带 3 个 D40 手测节点、`Assets/_Recovery/0.unity` 仍在库中 |
| 技术债 | ① `SaveLoadCoordinator` 497 行、`SaveMenuPresenter` 463 行，均超 300 行拆分建议（待后续提交 extraction，不阻塞 V1）；② `SaveManager` 失败以 ``bool + out string error`` 表达而非枚举；③ 仓库 `.git` 约 125 MB 主要为 `.codely-cli/` 历史包体；④ 运行时测试程序集尚未拆分，Play Mode 自动化测试需先建 asmdef，本周仍为 EditMode 全量 + Play 手测；⑤ 存档不保存世界拾取物/敌人存活状态与 `NarrativeExecutor` 挂起执行态（设计边界） |
| Git 提交记录 | 本周共 19 次提交（含计划与收官）：`1486e3b` 计划 → `6c603f4` D43 DTO → `b893ba4` D44 玩家/背包采集 → `2caaf1c` D45 任务/剧情采集 → `5f4102f` D46 `SaveManager` JSON → `53abe9c` D47 属性/背包恢复接口 → `50c28cc` D47 任务/剧情恢复接口 → `2d4dd76` D47 协调器与两阶段接线 → `3c16a4a` D47 运行时状态恢复 → `6f58729` D48 三槽位界面 → `bdb2a58` 清理误入库文件 → `065e266` D48 交互校验与测试 → `499e9af` D49 槽位摘要复用完整性校验 → `e998aab` D49 阻止覆盖损坏/不兼容存档 → `f5e9578` D49 三槽位隔离/覆盖/删除测试 → `9568954` D49 恢复失败保护与不重放集成测试 → 本次 `feat:完成 P7 存档系统 V1`（文档收官）；另含两次中间进度文档提交 `d0d6389`、`d6bc913`。全部推送至 `origin/main` |

### 13.2 每日记录

| 日期 | 完成内容 | 测试结果 | 备注 |
|---|---|---|---|
| Day 43 | 建立存档 DTO：`SaveData` / `PlayerSaveData`（含 `StatModifierSaveData`）/ `InventorySaveData` / `QuestSaveData` / `NarrativeSaveData` | 新增 `SaveDataTests` 7 例，离线编译通过（提交 `6c603f4`） | 偏差：未建 `SaveResult` 枚举，失败以异常表达；提交夹带了 `NG_Ruins_test.asset` 的 3 个 D40 手测节点（`dialogue_1` / `end_1` / `choice_1`），待清理 |
| Day 44 | `SaveDataCollector.CapturePlayer` / `CaptureInventory`；`CharacterStats.Modifiers` 只读视图；背包按格位顺序导出 `InventorySlotSaveData` | 新增 `SaveDataCollectorTest` 6 例（提交 `b893ba4`） | 采集为纯读快照，DTO 不引用 SO；`ItemId` 失效校验留到恢复阶段 |
| Day 45 | `SaveDataCollector.CaptureQuests` / `CaptureNarrative`；`GameContext.StoryVariables` 只读视图；任务目标按稳定 `ObjectiveId`、奖励按 `ItemId + GrantedAmount` 采集 | 新增 `SaveDataQuestNarrativeTests` 8 例（提交 `2caaf1c`） | 剧情只存整数变量，不保存 `NarrativeExecutor` 执行中状态；累计已提交测试 367 + 34 = **401 例** |
| Day 46 | `SaveManager`：`slot_01..03.json`、`persistentDataPath/Saves`、临时文件 + 备份替换写入、版本号校验、空文件 / 损坏 JSON 拒绝；`Packages/manifest.json` 安装 `com.unity.nuget.newtonsoft-json` | 新增 `SaveManagerTests` 13 例，共 47 例（提交 `5f4102f`） | `TypeNameHandling.None`（存档 DTO 无多态字段，天然规避 `$type` 风险）；`Save` 会回写入参 `SaveVersion` / `SaveTimeUtc`；`Load` 未校验嵌套数据完整性，留 Day 47 两阶段校验 |
| Day 47 | 完成（恢复编排 + 场景接线）：新增场景协调器 `SaveLoadCoordinator`（`TrySave` / `TryLoad` / `TryDelete` / `GetSlotInfo`，挂在 `TestPlayground` 的 `SaveSystem`），战斗中与叙事执行中禁止保存/读取（`BattleInputPresenter` 为可选依赖）；四系统统一两阶段恢复：`TryPrepareRestore` 只校验并构建临时状态 → `ApplyPreparedRestore` 一次性替换 → `NotifyPreparedRestore` 通知刷新（背包仅发 `InventoryChangedEvent`，不发新增/移除事件；任务只发 `QuestChangedEvent`，不重复发奖励）；玩家位置与朝向由 `PlayerMovement.ApplyLoadedTransform` 恢复；Apply 前校验版本、四个子 DTO、位置数值有限、属性修正与枚举等整链数据 | 恢复测试 4 份共 53 例（参数化展开后）；全仓 EditMode **454 / 454** 通过；Play Mode 验收：战斗中保存/读取被拒，非战斗保存生成 `slot_01.json`，读取后 HP/MP/位置/朝向/背包/任务/剧情变量与保存前一致且无重复事件 | 提交 `2d4dd76`、`3c16a4a`。`InventoryRestoreTests` 首轮 SetUp 数组属性误用 `objectReferenceValue` 已修为 `arraySize + 逐元素赋值`；`Restore_DoesNotRaiseInventoryEvents` 因 Notify 需通知 UI 改为 `Restore_RaisesOnlyInventoryChangedEvent`（新增 0 / 移除 0 / 变化 1），另补 Notify 重复调用只广播一次。未做：`SaveResult` 枚举（统一用 `bool + out string error`），三槽位 UI 留 D48 |
| Day 48 | 三槽位存档界面：`SaveSlotInfo` + `SaveLoadCoordinator.GetSlotInfo`（空槽 / 有效存档显示本地时间 `yyyy-MM-dd HH:mm` / 损坏 / 空文件 / 版本不兼容 / 缺时间 / 越界槽位）；`SaveMenuPresenter`（槽位选择、保存/读取/删除/刷新按钮态、覆盖与删除确认弹窗、消息区、关闭按钮、默认选中槽位 1、空确认面板重置待执行操作）、`SaveSlotView`（摘要与选中事件、损坏槽位短提示）、`SaveMenuToggle`（Tab 开关，挂 `SaveSystem`）；`TestPlayground` 重排 `SaveMenuPanel`（黑色 72% 遮罩、标题、提示、三槽位横排、按钮行、关闭按钮），`SaveSlot.prefab` 重排并调字号/关闭换行/选中指示器置底，全部占位文案换中文；`.gitignore` 加 `.codely-cli/`，`git rm --cached` 869 个插件文件并删除临时手测脚本 `SaveLoadTestInput.cs` | 新增 `SaveLoadCoordinatorSlotInfoTests` 7 例、`SaveSlotViewTests` 6 例、`SaveMenuPresenterTests` 5 例，全仓 EditMode **472 / 472** 通过（`TestResults.xml`）；Play Mode 手测 Tab 打开/关闭、三槽位独立保存/读取/删除/确认、槽位选中与按钮态、战斗中拒存拒读均正常 | 提交 `6f58729`（首版 UI）+ 本轮 UI 修复（随文档提交）；注意 `.codely-cli/` 的 121 MB 仍在远端历史中，是否 force push 改写待确认；`SaveMenuPresenter` 463 行 / `SaveLoadCoordinator` 480 行超 300 行建议后续拆分；`SaveResult` 枚举仍未落地，与计划文档不一致 |
| Day 49 | 完整回归、异常场景补测与最终验收：① `GetSlotInfo` 在解析成功后复用 `ValidateSaveData`（补齐缺失 Player/Inventory/Quest/Narrative 四子 DTO 用例），越界槽位返回「存档槽位无效。」；② `TrySave` 入口拒绝覆盖损坏/未知版本/结构不完整槽位（`SaveLoadCoordinatorOverwriteTests` 3 例，断言原文件逐字保留）；③ 三槽位隔离/覆盖/删除（`SaveManagerTests` +3、`SaveLoadCoordinatorSlotIsolationTests` 3、`SaveMenuPresenterTests` +2）；④ 新增 `SaveLoadCoordinatorRestoreIntegrationTests` 4 例，以真实 `CharacterStatsController` / `PlayerMovement` / `InventoryManager` / `QuestManager` / `NarrativePresenter` / `GameContext` + `SaveLoadCoordinator` 验证：有效档全恢复且仅 1 次 `InventoryChangedEvent` / 1 次 `QuestChangedEvent`、0 次 `ItemAdded/Removed/PickedUp/EnemyKilled/DialogueClosed` 且奖励不重发；重复 `ModifierId` 在 Prepare 被拒；背包容量失败不提前 Apply 已 Prepare 的属性；剧情变量重复 Key 时全部状态/文件/事件不变 | 全仓 EditMode **492 / 492**（0 失败，`TestResults.xml` 2026-12-27 02:18，Unity 6.3）；Play Mode 端到端完整流程通过（2026-12-27 用户实跑） | 提交 `499e9af`、`e998aab`、`f5e9578`、`9568954` + 本次收官文档提交。Play 流程：UI 删除旧 `slot_01` → H/M 掉血掉蓝 → 拾取生命药水×2 / 古老钥匙 → 守卫对话选「调查遗迹」→ 槽位 1 保存 → 继续改 HP/背包/分支 → 退出重进 Play → 读取槽位 1；HP/MP/位置/朝向/背包/任务进度一致，无重复拾取/奖励事件，Console 无报错。剧情变量 Play 中为空（`NG_Ruins_Guard.asset` 无 Event 节点、场景无写入入口），用户确认本期不补 Event 节点，变量持久化由 EditMode 覆盖；运行时未拆 asmdef，Play Mode 仍为人工验收 |

### 13.3 最终验收核对

| # | 验收标准 | 结果 | 证据 |
|---|---|---|---|
| 1 | `SaveData` 数据结构完整 | ✅ 达成 | `SaveData` 含 `SaveVersion` / `SaveTimeUtc` / `PlayerData`（HP/MP/Modifiers/位置/朝向）/ `InventoryData`（Capacity + 格位列表）/ `QuestData`（任务状态 + 目标进度 + 奖励发放量）/ `NarrativeData`（剧情变量）；`SaveDataTests` 7 例、`SaveDataCollectorTests` 6 例、`SaveDataQuestNarrativeTests` 8 例 |
| 2 | 角色状态可以保存和读取 | ✅ 达成 | `SaveDataCollector.CapturePlayer` + `CharacterStats.RestoreRuntimeState`（校验 HP/MP/修正后整体替换）+ `PlayerMovement.ApplyLoadedTransform`；`CharacterStatsRestoreTests` 19 例；Play Mode 端到端读取后 HP 80/100、MP 40/50、位置与朝向恢复一致 |
| 3 | 背包可以保存和读取 | ✅ 达成 | 按格位顺序导出/恢复，校验容量、物品注册表与堆叠上限；`InventoryRestoreTests` 19 例；恢复集成测试确认读档后背包为 `HealthPotion×2 + AncientKey×1` 等价快照，仅 1 次 `InventoryChangedEvent`，`ItemAdded/Removed/PickedUp` 均为 0；Play Mode 读档后背包一致且无新拾取提示 |
| 4 | 任务可以保存和读取 | ✅ 达成 | `QuestManager.RestoreFromSave` 逐条校验 `QuestRuntime` 状态/目标进度/奖励发放量后整体替换，只发 `QuestChangedEvent`；`QuestManagerRestoreTests` 6 例、集成测试 4 例（奖励不重发）；Play Mode 读档后任务 `quest_help_village` 进行中且 `collect_potion 2/2` 与保存前一致 |
| 5 | 剧情变量可以保存和读取 | ✅ 达成（EditMode 覆盖） | `GameContext.RestoreStoryVariables` 拒绝空白/重复 Key 后整体替换；`GameContextRestoreTests` 9 例、`SaveDataQuestNarrativeTests` 8 例、恢复集成测试 4 例（含重复 Key 被 Prepare 拒绝且状态/文件不变）。说明：Play 流程内变量无写入入口（`NG_Ruins_Guard.asset` 无 Event 节点），实跑仅验证空变量一致，已确认本期不补 Event 节点 |
| 6 | 三个槽位互相独立 | ✅ 达成 | 文件按 `slot_01..03.json` 分开写入；`SaveManagerTests` 16 例、`SaveLoadCoordinatorSlotIsolationTests` 3 例、`SaveLoadCoordinatorSlotInfoTests` 11 例；D48 Play Mode 手测三槽位独立保存/读取/删除成功 |
| 7 | 可以覆盖存档 | ✅ 达成 | 有效存档覆盖需确认弹窗，覆盖后新数据生效；损坏/未知版本/结构不完整槽位拒绝覆盖并保留原文件；`SaveLoadCoordinatorOverwriteTests` 3 例、`SaveMenuPresenterTests` 8 例、`SaveManagerTests` 覆盖写入用例；D48 Play 手测确认覆盖流程正常 |
| 8 | 可以删除存档 | ✅ 达成 | `TryDelete` 只删目标槽位，损坏槽位可删除，越界槽位返回「删除存档失败」且文件不变；删除确认/取消有单测；Day 49 Play Mode 端到端通过 UI 删除旧槽位 1 成功 |
| 9 | 可以处理损坏文件 | ✅ 达成 | 空文件/损坏 JSON/缺子 DTO 由 `SaveManager.Load` 与 `ValidateSaveData` 拒绝；`GetSlotInfo` 返回不可读并在 UI 显示「存档损坏或无法读取 / 请删除该槽位」；`SlotInfoTests`、`OverwriteTests`、`SaveMenuPresenterTests` 覆盖，读取/保存均不会破坏当前状态或原文件 |
| 10 | 可以检查版本号 | ✅ 达成 | 保存写入 `SaveVersion = 1`，读取校验版本，未知版本拒绝读取并提示，且 `TrySave` 不覆盖未知版本槽位、原文件保留；`SaveManagerTests`、`SaveLoadCoordinatorSlotInfoTests`、`SaveLoadCoordinatorOverwriteTests`、`SaveMenuPresenterTests` 均有用例 |
| 11 | 读取失败不破坏当前游戏状态 | ✅ 达成 | 恢复统一走 Prepare（全部系统只校验并构建临时状态）→ 全部通过才 Apply → Notify；`SaveLoadCoordinatorRestoreIntegrationTests` 4 例验证重复 `ModifierId`、背包容量不匹配（属性已 Prepare 成功也不提前 Apply）、剧情变量重复 Key 时当前状态/运行时引用/事件/存档文件全部不变 |
| 12 | Play 模式完整流程通过 | ✅ 达成 | 2026-12-27 用户在 Unity Play Mode 实跑通过：UI 删除旧档 → 掉血掉蓝 → 拾取生命药水×2 / 古老钥匙 → 守卫对话选择「调查遗迹」→ 槽位 1 保存 → 继续改变 HP/背包/分支 → 退出 Play 重进 → 读取槽位 1；HP/MP/位置/朝向/背包/任务进度恢复一致，无重复拾取/奖励事件，Console 无报错（按钮与对话选择用鼠标，对话推进 Space，交互 E，存档面板 Tab） |
| 13 | EditMode 测试全部通过 | ✅ 达成 | **492 / 492**，0 失败（`TestResults.xml` 2026-12-27 02:18；Week 6 基线 367 + Week 7 新增 125） |
| 14 | GitHub 提交推送成功 | ✅ 达成 | `origin/main` 已同步至 `9568954`（`f5e9578`、`9568954`）及本次收官提交 `feat:完成 P7 存档系统 V1`；本地与 `origin/main` 一致 |
