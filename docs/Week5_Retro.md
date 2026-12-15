# 第五周开发计划与复盘（P5 数据驱动叙事运行时）

> 周期：Day 29–35
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17
> 语言：C# 9 / .NET Standard 2.1
> 每日投入：3–4 小时，本周总投入 21–28 小时
> 核心目标：实现数据驱动叙事运行时 V1 —— 节点执行、条件判断、动作执行、分支对话
> 前置阶段：P4 数据驱动任务系统 V1 已完成并验收（2026-12-14）

注意：本文件先作为开发计划使用，每日完成后在 §十一 追加实际结果，周末再汇总复盘。

---

## 一、本周最终目标

本周结束时，玩家应当能够体验下面这条完整流程：

```
玩家接近 NPC
    ↓
按 E 触发交互
    ↓
NPC 请求启动一段叙事
    ↓
NarrativeExecutor 接收叙事数据
    ↓
从 Start 节点开始执行
    ↓
显示 NPC 对话
    ↓
玩家阅读对话
    ↓
进入 Choice 选择节点
    ↓
根据 GameContext 判断选项条件
    ├── 条件满足：显示可选项
    └── 条件不满足：隐藏或禁用选项
    ↓
玩家选择一个选项
    ↓
进入 Condition / Event 节点
    ↓
读取属性、物品、任务或剧情变量
    ↓
执行对应游戏行为
    ↓
跳转到后续 Dialogue / Choice
    ↓
进入 End 节点
    ↓
结束本段叙事
```

**本周要掌握的核心能力**

* 数据驱动设计：把剧情流程从硬编码中分离出来。
* 多态序列化：理解 `[Serializable]`、`[SerializeReference]` 的用途和边界。
* 解释器设计：理解节点、执行器、上下文和执行状态之间的关系。
* 条件系统：把属性、物品、任务状态、剧情变量统一成条件判断。
* 动作系统：把加属性、增加物品、修改剧情变量、任务操作等行为统一封装。
* 控制流设计：理解节点跳转、分支、终止和错误处理。
* UI 与逻辑分离：执行器负责决定下一步，DialogueUI 负责显示和转发玩家选择。
* 自动化测试：用纯 C# 测试叙事流程，而不是依赖场景手工点击验证全部逻辑。

本周重点不是做一个漂亮的剧情编辑器，而是先建立一个可靠的叙事运行时。编辑器放在 P6。

## 二、本周已有代码与复用原则

第五周不能从零开始搭建一套与现有系统平行的架构。

### 2.1 必须复用的已有代码

| 已有文件 | 当前职责 | 本周处理方式 |
|---|---|---|
| `Core/EventBus.cs` | 跨系统事件通信 | 直接复用 |
| `Core/GameEvents.cs` | 全局事件定义 | 增量扩展 |
| `Character/CharacterStats.cs` | HP、MP、基础属性及属性修正 | 通过现有公开接口读取或修改 |
| `Character/CharacterStatsController.cs` | 场景角色属性持有者 | 作为 GameContext 数据来源 |
| `Inventory/InventoryManager.cs` | 物品查询、增加、移除 | 通过公开接口访问 |
| `Quest/QuestManager.cs` | 任务接取、查询、提交、失败 | 通过公开接口访问 |
| `Quest/QuestRuntime.cs` | 任务状态和目标进度 | 只读查询 |
| `UI/DialogueUI.cs` | 对话显示、逐行推进、关闭 | 在本周扩展为叙事对话表现层 |
| `Interaction/NPCInteractable.cs` | NPC 交互与对话请求 | 改为启动叙事的入口，保留 NPC 稳定 ID |
| `UI/QuestUI.cs` | 任务展示 | 不重写、不承担剧情逻辑 |

### 2.2 本周必须遵守的架构约定

根据当前仓库 `AGENTS.md`：

* Runtime 不得引用 UnityEditor。
* 运行时 UI 继续使用 uGUI + TMP。
* 节点、条件、动作采用 `[Serializable]` 类与 `[SerializeReference]` 多态序列化。
* 新条件实现 `ICondition.Evaluate(GameContext)`。
* 新动作实现 `IStoryAction.Execute(GameContext)`。
* 每个条件和动作实现尽量不超过 30 行。
* 游戏状态访问只允许经由 `GameContext`。
* 所有跨系统通信继续使用 `EventBus`。
* 不新增未经批准的依赖。
* 不创建全局单例。
* 不重复创建已有的角色、背包和任务系统。

特别重要：本周不把所有逻辑都塞进 `NarrativeExecutor`。

Executor 负责流程推进，GameContext 负责提供状态访问，Condition 负责判断，Action 负责执行行为，DialogueUI 负责显示和输入。

### 2.3 目标架构

```
NPCInteractable / 其他叙事入口

请求启动指定 NarrativeId

NarrativeExecutor

节点查找、执行、跳转、终止

GameContext

统一访问游戏状态

NarrativeGraphData

静态剧情配置

Condition

条件判断

StoryAction

行为执行

DialogueUI

显示与输入
```

图示为职责关系，不代表具体类之间必须全部互相持有引用。

## 三、本周节点与功能范围

本周以项目原定的七种基础节点为基础：

| 节点 | 职责 | 本周要求 |
|---|---|---|
| Start | 叙事入口 | 必须有且只能有一个有效入口 |
| Dialogue | 显示一段对话 | 支持说话人、文本、后续节点 |
| Choice | 提供玩家选择 | 支持多个选项及条件 |
| Condition | 根据条件分支 | 满足与不满足走不同出口 |
| Event | 执行游戏行为 | 执行一个或多个 StoryAction |
| Jump | 跳转到指定节点 | 通过稳定节点 ID 跳转 |
| End | 结束叙事 | 释放当前执行状态并通知外部 |

本周重点是把这七种节点的运行时行为跑通。

不要求七种节点都立即拥有完整编辑器 UI，也不要求一次实现复杂剧情编辑功能。

## 四、每日详细开发计划

### Day 29：叙事运行时架构检查与设计

**主题：** 解释器模式、节点驱动、数据与执行状态分离。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：什么是数据驱动叙事？**

先看传统硬编码对话：

```csharp
if (npcId == "village_chief")
{
    ShowDialogue("村庄最近不太安全。");
}
```

这种方式的问题是：

* 每新增一段剧情都需要修改代码。
* 对话和分支逻辑混在 NPC 脚本里。
* 剧情修改需要重新编译和验证。
* 多个 NPC 的复杂分支会产生大量条件判断。

数据驱动的方式是：

```
NPC
  ↓
NarrativeId
  ↓
NarrativeGraphData
  ↓
NarrativeExecutor
  ↓
执行节点
```

NPC 只告诉系统要启动哪段叙事，不再负责具体剧情内容。

**知识点 B：什么是解释器模式？**

可以把叙事数据理解成一份小型程序。

例如：

```
Start
  ↓
Dialogue
  ↓
Choice
  ├── 选项 A → Event → End
  └── 选项 B → Dialogue → End
```

`NarrativeExecutor` 就像一个解释器，负责读取当前节点并执行它。

节点数据描述「要做什么」，Executor 负责「如何执行」。

**知识点 C：静态配置和运行时状态分离**

与第四周的任务系统保持一致：

```
NarrativeGraphData
    静态剧情配置
          ↓
NarrativeExecutor
    当前执行状态
          ↓
GameContext
    当前游戏状态
```

不能把当前节点、玩家选择、执行进度直接写回 ScriptableObject，否则多个执行者可能污染同一份资产。

**知识点 D：为什么要有 GameContext？**

假设条件判断需要读取：

* 玩家 Willpower 是否大于 15。
* 是否拥有加密日志。
* 某个任务是否已经完成。
* 剧情变量 `knows_secret` 是否为 true。

如果每个 Condition 都直接持有 `CharacterStatsController`、`InventoryManager`、`QuestManager`，条件系统就会和整个游戏结构耦合。

`GameContext` 提供统一入口，让条件和动作只认识上下文。

#### 第二部分：今天检查哪些代码？

重新检查：

* `CharacterStats.cs`
* `CharacterStatsController.cs`
* `InventoryManager.cs`
* `QuestManager.cs`
* `QuestRuntime.cs`
* `DialogueUI.cs`
* `NPCInteractable.cs`
* `GameEvents.cs`

逐个回答：

* 这个模块可以通过什么公开 API 访问？
* 哪些数据可以只读查询？
* 哪些操作会改变游戏状态？
* 是否有事件可以通知其他模块？
* 哪些 API 不能被叙事层直接调用？

特别注意：不能因为需要读取背包，就给 `InventoryManager` 随意增加第二套背包数据。

#### 第三部分：今天的架构设计任务

画出本周的类职责关系：

```
NarrativeGraphData
    ├── NarrativeId
    ├── StartNodeId
    └── Nodes
NarrativeNode
    ├── StartNode
    ├── DialogueNode
    ├── ChoiceNode
    ├── ConditionNode
    ├── EventNode
    ├── JumpNode
    └── EndNode
NarrativeExecutor
    ├── StartNarrative
    ├── ExecuteCurrentNode
    ├── Continue
    ├── SelectChoice
    └── StopNarrative
GameContext
    ├── CharacterStats
    ├── InventoryManager
    ├── QuestManager
    └── StoryVariables
```

这是职责草图，具体字段和方法签名必须根据当前代码及后续实现确定，不能直接照抄当作最终代码。

#### 第四部分：今天的代码练习

先不写复杂功能。

完成以下设计：

* 定义什么是 `NarrativeId`。
* 定义什么是 `NodeId`。
* 明确一个 `NarrativeGraphData` 如何找到 Start 节点。
* 明确节点如何找到下一个节点。
* 明确执行器如何保存当前节点。
* 明确执行完成与执行失败的区别。
* 明确对话节点如何把显示任务交给 UI。

输出一份类职责图和节点流转图。

#### 第五部分：今天的验收

* 已阅读现有对话、任务、背包和属性接口。
* 能解释数据驱动叙事与硬编码对话的区别。
* 能解释解释器模式。
* 明确 `NarrativeGraphData` 与运行时状态分离。
* 明确 `GameContext` 的职责。
* 明确七种节点的基础职责。
* 没有创建重复的现有系统。

**建议提交：** `docs: 完成叙事运行时架构设计（W5D29）`

### Day 30：叙事数据模型与节点结构

**主题：** ScriptableObject、Serializable、多态序列化、稳定 ID。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：ScriptableObject 为什么适合保存剧情配置？**

与第四周的 `QuestData` 一样，剧情图属于静态配置。

例如：

```
NarrativeGraphData
    NarrativeId = village_intro
    StartNodeId = node_start
    Nodes:
        node_start
        node_001
        node_choice
        node_end
```

它应该能够被 Unity 资产系统保存和复用。

**知识点 B：什么是多态序列化？**

不同节点有不同字段：

* `DialogueNode` 有 Speaker 和 Text。
* `ChoiceNode` 有 Options。
* `ConditionNode` 有 Condition 和两个出口。
* `EventNode` 有 Actions。
* `JumpNode` 有 TargetNodeId。

如果所有节点都写在一个大类里，就会产生大量无效字段。

因此使用抽象基类：

```csharp
[Serializable]
public abstract class NarrativeNode
{
    public string NodeId;
}
```

不同节点继承它。

在节点列表中通过 `[SerializeReference]` 保存不同派生类型。

**知识点 C：SerializeField 和 SerializeReference 的区别**

`[SerializeField]` 主要解决 Unity 序列化字段的问题。

`[SerializeReference]` 用于支持普通 C# 类的托管引用和多态实例。

例如：

```csharp
[SerializeReference]
private List<NarrativeNode> _nodes;
```

这样列表中可以存放不同的节点派生类型。

但它也有约束：类型重命名、类移动、程序集变更可能影响已有资产的反序列化，因此本周需要保持类型和命名稳定。

**知识点 D：为什么节点需要 NodeId？**

不能使用数组下标作为节点身份。

例如：

```
节点列表：
0 Start
1 Dialogue
2 Choice
3 End
```

如果插入一个节点，后面的下标全部变化。

稳定 ID：

```
node_start
node_intro
node_choice
node_end
```

即使调整节点排列顺序，连接关系也不变。

#### 第二部分：计划新增文件

路径：

`Assets/_Project/Scripts/Runtime/Narrative/`

计划文件：

| 文件 | 职责 |
|---|---|
| `NarrativeGraphData.cs` | 叙事图 ScriptableObject |
| `NarrativeNode.cs` | 节点抽象基类 |
| `NarrativeNodeType.cs` | 节点类型枚举（若实际设计需要） |
| `StartNode.cs` | 起始节点 |
| `DialogueNode.cs` | 对话节点 |
| `ChoiceNode.cs` | 选择节点 |
| `ConditionNode.cs` | 条件节点 |
| `EventNode.cs` | 行为节点 |
| `JumpNode.cs` | 跳转节点 |
| `EndNode.cs` | 结束节点 |

如果节点类数量较多，可以按职责分文件，不要为了减少文件数量把所有节点挤进一个超大文件。

#### 第三部分：实现步骤

* 创建 `Narrative` 文件夹。
* 创建 `NarrativeGraphData`。
* 创建节点抽象基类。
* 实现 `StartNode` 和 `EndNode`。
* 实现 `DialogueNode`。
* 实现 `ChoiceNode`。
* 实现 `ConditionNode`。
* 实现 `EventNode`。
* 实现 `JumpNode`。
* 在 `NarrativeGraphData` 中保存节点列表。
* 实现按 `NodeId` 查找节点。
* 对空 ID 和重复 ID 增加配置检查。

注意：本日只完成数据模型，不实现复杂执行流程。

#### 第四部分：测试任务

新增：

`NarrativeGraphDataTests.cs`

测试：

* `NarrativeId` 为空时检查失败。
* `NarrativeId` 合法时可用。
* `StartNodeId` 能找到对应节点。
* `NodeId` 重复时能够检测。
* `NodeId` 为空时能够检测。
* 节点列表为空时能够检测。
* 节点派生类型能够正确保存。
* 节点查找不存在时返回明确结果。
* 不同类型节点能够共存于同一列表。

具体的资产持久化测试应在 Unity 序列化环境中验证，不要仅凭 new 对象的测试就宣称 Unity Inspector 序列化已经通过。

#### 第五部分：Unity 操作

* 在 Project 窗口进入 `Assets/_Project/Scripts/Runtime/`。
* 创建 `Narrative` 文件夹。
* 等待 Unity 编译。
* 在 Project 窗口创建一个测试剧情资产。
* 检查 Inspector 中的节点列表。
* 尝试添加不同派生节点。
* 保存资产、关闭再重新打开，检查序列化结果。

本日不创建 GraphView，不安装任何新包。

#### 第六部分：今天验收

* `NarrativeGraphData` 创建完成。
* 七种基础节点数据结构明确。
* 节点具有稳定 `NodeId`。
* 节点查找通过 ID，而不是数组下标。
* 多态节点能够在资产中正确保存。
* 空 ID 与重复 ID 能被发现。
* EditMode 测试通过。

**建议提交：** `feat: 创建叙事图与节点数据模型（W5D30）`

### Day 31：GameContext 与条件系统

**主题：** 上下文封装、接口、多态、条件组合。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：为什么不让条件直接访问所有 Manager？**

错误设计：

```
HasItemCondition
    ├── 直接访问 InventoryManager
    ├── 直接访问 CharacterStats
    └── 直接访问 QuestManager
```

这会让每个条件知道游戏中大量模块的实现细节。

正确设计：

```
HasItemCondition
       ↓
   GameContext
       ↓
 InventoryManager
```

Condition 只调用 `GameContext` 提供的方法。

**知识点 B：条件接口**

统一定义：

```csharp
public interface ICondition
{
    bool Evaluate(GameContext context);
}
```

每个条件只回答一个问题：

「当前游戏状态是否满足要求？」

**知识点 C：条件组合**

例如：

```
Willpower >= 15
AND
拥有 encrypted_log
AND
任务 quest_village 已完成
```

这属于条件组合，而不是让每个 NPC 写一套判断代码。

本周第一版可以支持 AND / OR / NOT 组合，具体采用递归组合还是列表聚合，需要先确定空条件集合的语义。

**知识点 D：为什么条件必须是纯判断？**

条件不应该修改游戏状态。

例如检查是否拥有物品，只能返回 true 或 false，不应该在判断时消耗物品。

否则一个 Condition 被重复执行，就可能产生重复副作用。

#### 第二部分：计划新增文件

| 文件 | 职责 |
|---|---|
| `GameContext.cs` | 叙事访问游戏状态的唯一上下文 |
| `ICondition.cs` | 条件接口 |
| `AttributeCondition.cs` | 属性比较条件 |
| `HasItemCondition.cs` | 物品拥有条件 |
| `QuestStateCondition.cs` | 任务状态条件 |
| `StoryVariableCondition.cs` | 剧情变量条件 |
| `CompositeCondition.cs` | AND / OR / NOT 组合条件 |

如果 StoryVariable 需要独立的纯 C# 数据结构，可在当天设计并实现；不要直接在每个 Condition 内维护自己的剧情变量字典。

#### 第三部分：GameContext 第一版职责

`GameContext` 通过场景构造或显式配置获得必要依赖。

计划支持：

| 查询 | 数据来源 |
|---|---|
| 查询 Willpower | `CharacterStats` |
| 查询 Attack / Defense / Speed | `CharacterStats` |
| 检查是否拥有物品 | `InventoryManager` |
| 查询物品数量 | `InventoryManager` |
| 查询任务状态 | `QuestManager` |
| 查询剧情布尔变量 | `StoryVariables` |

注意：

* 不使用全局 Singleton。
* 不使用 `GameObject.Find`。
* 不使用 `FindObjectOfType`。
* 不允许 Condition 直接访问 Unity 场景。
* `GameContext` 不保存第二份 HP、背包或任务状态。

#### 第四部分：实现步骤

* 先检查 `CharacterStats` 的公开属性和方法。
* 检查 `InventoryManager` 的物品查询接口。
* 检查 `QuestManager` 的状态查询接口。
* 根据现有 API 设计 `GameContext`。
* 创建 `ICondition`。
* 实现属性比较条件。
* 实现物品拥有条件。
* 实现任务状态条件。
* 实现剧情变量条件。
* 实现 AND / OR / NOT。
* 统一处理空上下文和无效条件。

条件比较第一版建议支持：

* Equal
* NotEqual
* Greater
* GreaterOrEqual
* Less
* LessOrEqual

比较类型需要根据属性与变量的实际数据类型裁定，不要为了抽象而引入不必要的泛型系统。

#### 第五部分：测试任务

新增：

`NarrativeConditionTests.cs`

至少测试：

* Willpower 等于目标值。
* Willpower 大于目标值。
* 属性低于目标值。
* 玩家拥有指定物品。
* 玩家没有指定物品。
* 玩家持有数量满足要求。
* 任务状态为 `Completed`。
* 任务状态不匹配。
* 剧情变量为 true / false。
* AND 全部满足。
* OR 至少一个满足。
* NOT 结果反转。
* 空上下文不会引发 `NullReferenceException`。
* 条件判断不会修改玩家属性、背包或任务。

#### 第六部分：今天验收

* `GameContext` 创建完成。
* 所有状态查询经由 `GameContext`。
* `ICondition` 创建完成。
* 属性、物品、任务、剧情变量条件可用。
* AND / OR / NOT 可以组合。
* 条件判断没有副作用。
* EditMode 测试通过。

**建议提交：** `feat: 增加叙事上下文与条件系统（W5D31）`

### Day 32：StoryAction 游戏行为系统

**主题：** 命令模式、行为封装、副作用边界、事件通知。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：Condition 和 Action 的区别**

Condition：

```
玩家 Willpower >= 15？
    ↓
true / false
```

Action：

```
给玩家增加 Attack + 2
    ↓
真正修改角色属性
```

一个负责判断，一个负责执行。

两者不能混淆。

**知识点 B：什么是命令模式？**

假设剧情里需要：

* 增加物品。
* 修改角色属性。
* 设置剧情变量。
* 接取任务。
* 触发任务失败。

如果每个 `DialogueNode` 都自己实现这些行为，节点就会承担太多业务职责。

使用统一接口：

```csharp
public interface IStoryAction
{
    void Execute(GameContext context);
}
```

每种动作只负责一个明确行为。

**知识点 C：动作执行需要考虑失败**

例如：

* 玩家背包满了。
* 任务 ID 不存在。
* 物品 ID 未注册。
* 属性修正 ID 重复。

不能默认所有操作一定成功。

动作的返回结果需要根据实际接口能力确定；第一版可以统一返回明确的执行结果，而不是吞掉错误。

**知识点 D：为什么不能直接修改角色属性？**

项目已有约定：属性变化通过 `CharacterStats`，属性修正走 `StatModifier`。

因此叙事奖励增加 Attack，不能写：

```csharp
stats.Attack += 2;
```

应该走现有属性修正通道，保证可以识别来源并可逆移除。

#### 第二部分：计划新增文件

| 文件 | 职责 |
|---|---|
| `IStoryAction.cs` | 动作接口 |
| `AddItemAction.cs` | 增加物品 |
| `RemoveItemAction.cs` | 移除物品 |
| `AddStatModifierAction.cs` | 增加属性修正 |
| `RemoveStatModifierAction.cs` | 移除属性修正 |
| `SetStoryVariableAction.cs` | 设置剧情变量 |
| `AcceptQuestAction.cs` | 接取任务 |
| `FailQuestAction.cs` | 任务失败 |

以上是本周计划范围，最终文件数量可以依据现有 API 合并或调整，但不能把多个无关动作塞入一个巨型类。

#### 第三部分：实现步骤

* 创建 `IStoryAction`。
* 定义动作执行结果。
* 实现增加物品动作。
* 实现移除物品动作。
* 实现属性修正动作。
* 实现移除属性修正动作。
* 实现剧情变量修改动作。
* 实现任务接取动作。
* 实现任务失败动作。
* 确保所有动作只能通过 `GameContext` 访问游戏状态。

重要裁定：

* 物品增加以 `InventoryManager` 实际增加量为准。
* 移除物品必须检查实际移除量。
* 属性修正必须使用稳定 `ModifierId`。
* 剧情变量修改不能绕过 `GameContext`。
* 任务操作使用 `QuestOperationResult`，不自行模拟任务状态。
* 动作失败不能静默伪装成功。

#### 第四部分：测试任务

新增：

`NarrativeActionTests.cs`

测试：

* 增加物品成功。
* 背包满时增加物品失败或部分成功。
* 移除物品成功。
* 移除数量不足时返回正确结果。
* 增加属性修正成功。
* 移除属性修正后属性恢复。
* 重复 `ModifierId` 被正确处理。
* 设置剧情变量成功。
* 接取任务成功。
* 重复接取返回对应结果。
* 不存在的任务 ID 返回明确错误。
* 任务失败动作只影响合法状态。

#### 第五部分：今天验收

* `IStoryAction` 创建完成。
* 物品动作可以调用背包公开 API。
* 属性动作走 `StatModifier`。
* 剧情变量通过 `GameContext` 修改。
* 任务动作使用 `QuestManager`。
* 动作失败有明确结果。
* 没有复制现有业务规则。
* EditMode 测试通过。

**建议提交：** `feat: 增加叙事游戏行为动作系统（W5D32）`

### Day 33：NarrativeExecutor 叙事执行器

**主题：** 状态机、解释器、节点跳转、分支控制流。
**预计时间：** 3–4 小时。

这是第五周最核心的一天。

#### 第一部分：今天需要掌握的知识

**知识点 A：Executor 的职责是什么？**

Executor 不是对话框，也不是剧情编辑器。

它的核心职责是：

* 接收叙事启动请求。
* 找到叙事入口。
* 执行当前节点。
* 根据执行结果选择下一节点。
* 等待玩家输入。
* 处理玩家选择。
* 在 End 节点结束。

**知识点 B：节点执行是一个状态机**

节点执行需要考虑：

```
Idle
  ↓ StartNarrative
Running
  ├── 等待玩家输入
  ├── 自动执行下一节点
  ├── 条件判断
  ├── 行为执行
  ↓
Completed / Failed / Cancelled
```

其中 Running 还需要区分「正在自动执行」和「等待玩家输入」，避免对话还没读完就自动跳到下一节点。

**知识点 C：同步节点和等待节点**

例如：

* Start：自动执行。
* Condition：自动执行。
* Event：自动执行。
* Jump：自动执行。
* End：自动结束。
* Dialogue：显示后等待玩家推进。
* Choice：显示后等待玩家选择。

这是非常关键的设计，否则 Executor 可能陷入无限递归或一次性执行完整段剧情。

**知识点 D：循环与无限执行保护**

如果：

```
Node A → Node B → Node A
```

而且没有任何等待玩家输入的节点，Executor 就可能无限执行。

所以必须定义：

* 单次自动执行的最大节点数。
* 非法 `NodeId` 的处理。
* 不存在目标节点的处理。
* 无效跳转的处理。
* 节点循环检测策略。

第一版可采用单次推进步数上限，达到上限后中止并报告错误，不允许无限执行。

#### 第二部分：计划新增文件

| 文件 | 职责 |
|---|---|
| `NarrativeExecutionState.cs` | 执行状态枚举 |
| `NarrativeExecutionResult.cs` | 执行结果 |
| `NarrativeExecutor.cs` | 叙事执行器 |

如果后续确有必要，可以增加独立的执行会话类；本周先不要提前拆分。

#### 第三部分：计划支持的公开操作

最终 API 以现有节点模型为准，计划支持：

* `StartNarrative(...)`
* `Continue(...)`
* `SelectChoice(...)`
* `StopNarrative()`

必须先确定这些方法的输入、输出和合法调用状态。

例如：

* 没有运行中的剧情时不能 `Continue`。
* 处于 Choice 等待状态时不能 `Continue`。
* 不是 Choice 状态时不能 `SelectChoice`。
* 已完成的剧情不能重复推进。

#### 第四部分：实现步骤

* 创建执行状态枚举。
* 创建执行结果结构。
* 创建 `NarrativeExecutor`。
* 实现启动叙事。
* 实现 Start 节点。
* 实现 Dialogue 节点并进入等待状态。
* 实现玩家继续对话。
* 实现 Choice 节点。
* 实现玩家选择。
* 实现 Condition 分支。
* 实现 Event 动作执行。
* 实现 Jump 跳转。
* 实现 End 终止。
* 增加自动节点执行步数保护。

本日优先保证节点流转正确，不急着做 UI 美化。

#### 第五部分：测试任务

新增：

`NarrativeExecutorTests.cs`

至少覆盖：

* 合法叙事能够启动。
* 不存在的 `NarrativeId` 被拒绝。
* 找不到 Start 节点时执行失败。
* Start 能够进入下一个节点。
* Dialogue 节点能够暂停执行。
* `Continue` 能够推进下一节点。
* Choice 节点等待玩家选择。
* 非法选项 ID 被拒绝。
* Condition 满足走正确分支。
* Condition 不满足走另一个分支。
* Event 节点执行动作。
* Jump 节点跳转正确。
* End 节点结束叙事。
* 结束后不能继续执行。
* `StopNarrative` 能够终止当前执行。
* 不存在的 `NodeId` 能够被检测。
* 无限自动跳转会被步数上限阻止。
* 同一时间不能意外启动两段互相覆盖的剧情。

#### 第六部分：今天验收

* `NarrativeExecutor` 创建完成。
* 七种节点能够按规则执行。
* Dialogue 和 Choice 能正确暂停。
* `Continue` 与 `SelectChoice` 有状态校验。
* Condition 能正确分支。
* Event 能执行动作。
* Jump 能正确跳转。
* End 能正常终止。
* 有无限执行保护。
* EditMode 测试通过。

**建议提交：** `feat: 实现叙事节点执行器（W5D33）`

### Day 34：对话 UI 接入叙事运行时

**主题：** UI Presenter、事件通信、异步交互状态、选择界面。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：为什么不能让 DialogueUI 直接执行剧情？**

现在的 `DialogueUI` 主要做：

* 接收 `DialogueRequestedEvent`。
* 显示说话人。
* 显示当前文本。
* 按空格推进。
* 对话结束时关闭界面。

接入叙事系统后，它还要处理选择选项。

但它仍然不应该：

* 判断属性是否满足。
* 修改背包。
* 接取任务。
* 判断分支。
* 决定下一节点。

这些职责属于 `NarrativeExecutor` 和 `GameContext`。

**知识点 B：UI 如何与执行器通信？**

目标流程：

```
NarrativeExecutor
    ↓ DialogueRequested
DialogueUI
    ↓ 玩家按空格
NarrativeUI / Presenter
    ↓ Continue
NarrativeExecutor
```

Choice 流程：

```
NarrativeExecutor
    ↓ ChoiceRequested
ChoiceUI
    ↓ 玩家点击选项
NarrativeUI / Presenter
    ↓ SelectChoice
NarrativeExecutor
```

UI 负责收集玩家输入并转发命令。

**知识点 C：为什么保留现有对话系统的能力？**

第四周已经使用 `DialogueClosedEvent` 驱动 `TalkToNPC` 任务目标。

因此不能为了接入叙事系统而随意删除它。

本周必须考虑：

* 原有 NPC 对话入口。
* 对话打开时暂停移动。
* 对话关闭时恢复移动。
* 任务对话目标正确推进。
* 新叙事结束时不会重复发布完成事件。

#### 第二部分：计划新增或修改文件

| 文件 | 处理方式 |
|---|---|
| `DialogueUI.cs` | 修改：接入叙事对话与输入转发 |
| `ChoiceUI.cs` | 新增：选项显示和点击 |
| `NarrativePresenter.cs` | 视实际需要新增：连接 Executor 和 UI |
| `GameEvents.cs` | 增量增加叙事显示、选择等事件（若采用事件方案） |
| `NPCInteractable.cs` | 修改：通过稳定 `NarrativeId` 启动叙事 |

注意：不能同时建立一套互相重复的 `DialogueUI`、`NarrativeUI`、`ChoicePresenter` 和多个管理器。

先根据 Day33 的 Executor 接口决定最小连接方式。

#### 第三部分：Unity 场景操作

在现有 `TestPlayground` 中进行。

任务 A：检查现有 Dialogue UI

* 打开 `TestPlayground`。
* 在 Hierarchy 找到现有 Canvas。
* 找到 `DialoguePanel`。
* 检查 `SpeakerText` 和 `ContentText`。
* 保留现有 TMP 中文字体。
* 检查 `DialogueUI` 引用是否完整。

任务 B：创建选项区域

* 在 Canvas 下创建 `ChoicePanel`。
* 创建 `Vertical Layout Group`。
* 为选项准备 Button 模板。
* Button 内添加 `TMP_Text`。
* 设置选项文字自动换行。
* 设置面板默认隐藏。
* 将引用绑定到 `ChoiceUI`。

任务 C：测试交互

* NPC 触发叙事。
* `DialoguePanel` 显示。
* 空格推进。
* 到达 Choice 节点。
* `ChoicePanel` 显示选项。
* 点击选项。
* 叙事继续执行。
* 到 End 节点关闭界面。

保持现有 Canvas Scaler：

* UI Scale Mode：Scale With Screen Size。
* Reference Resolution：1920 × 1080。

#### 第四部分：测试任务

新增或扩展：

`NarrativeUITests.cs`

测试：

* 对话请求能正确显示文本。
* 对话推进能调用 `Continue`。
* Choice 节点显示正确选项。
* 点击选项能调用 `SelectChoice`。
* 选择后选项面板隐藏。
* End 后对话面板关闭。
* 叙事执行中不能重复打开另一段剧情。
* 对话关闭事件只在正确结束时发布。
* 原有移动暂停和恢复正常。
* 原有 NPC `TalkToNPC` 任务目标正常。
* 原有背包和任务 UI 无回归。

#### 第五部分：今天验收

* `DialogueUI` 已接入 `NarrativeExecutor`。
* 对话显示正常。
* 空格推进正常。
* `ChoiceUI` 正常。
* 玩家选项能够驱动执行器。
* 结束后 UI 正确关闭。
* 对话期间移动与交互输入暂停。
* 现有任务对话目标不回归。
* EditMode 测试通过。
* Play 模式可完整运行。

**建议提交：** `feat: 接入叙事对话与选择界面（W5D34）`

### Day 35：叙事系统整合、测试与复盘

**主题：** 模块集成、复杂分支验证、端到端调试、Git 交付。
**预计时间：** 3–4 小时。

#### 第一部分：今天需要掌握的知识

**知识点 A：单元测试与端到端测试的区别**

单元测试：

```
HasItemCondition
    ↓
GameContext
    ↓
判断 true / false
```

端到端测试：

```
NPC 交互
    ↓
NarrativeExecutor
    ↓
DialogueUI
    ↓
ChoiceUI
    ↓
GameContext
    ↓
Condition
    ↓
StoryAction
    ↓
Inventory / CharacterStats / QuestManager
    ↓
End
```

每个模块单独通过测试，不代表完整叙事流程一定正确。

**知识点 B：剧情错误如何定位？**

例如玩家拥有加密日志，却没有显示隐藏选项。

按以下顺序排查：

* NPC 是否正确触发叙事？
* `NarrativeId` 是否正确？
* `NarrativeGraphData` 是否注册或绑定？
* `StartNodeId` 是否正确？
* Dialogue 是否正常执行？
* Choice 节点是否进入？
* Condition 是否执行？
* `GameContext` 是否引用正确的 `InventoryManager`？
* `HasItemCondition` 是否使用正确 `ItemId`？
* `ChoiceUI` 是否收到选项？
* UI 是否正确隐藏不满足条件的选项？

不要一出现问题就直接修改 Condition。

**知识点 C：为什么需要一份真实剧情样例？**

仅用测试节点验证 Executor，无法证明整个系统对实际剧情作者足够友好。

本周需要完成至少一段有意义的剧情：

* 普通对话。
* 属性门槛。
* 物品门槛。
* 两条不同分支。
* 至少一个剧情动作。
* 正常结束。

#### 第二部分：端到端剧情验收

制作一段测试剧情：

剧情名称：遗迹守卫的秘密

剧情结构：

```
Start
  ↓
Dialogue：守卫询问来意
  ↓
Choice：你准备怎么回答？
  ├── 普通回答
  │      ↓
  │   Dialogue：守卫拒绝透露秘密
  │      ↓
  │     End
  │
  └── 询问遗迹秘密
         ↓
      Condition：Willpower >= 15
         ├── 不满足
         │      ↓
         │   Dialogue：守卫不信任你
         │      ↓
         │     End
         │
         └── 满足
                ↓
          Condition：拥有 encrypted_log
                ├── 不满足
                │      ↓
                │   Dialogue：缺少关键证据
                │      ↓
                │     End
                │
                └── 满足
                       ↓
                  Dialogue：守卫透露秘密
                       ↓
                  Event：设置剧情变量
                       ↓
                     End
```

测试数据：

* Willpower：分别设置 10 和 20。
* `encrypted_log`：分别测试拥有和没有。
* 选择普通回答和秘密回答。
* 检查不同路线能否到达正确的 End。

这段剧情不需要新增敌人、地图或复杂美术资源。

#### 第三部分：自动化测试总清单

数据模型

* `NarrativeId` 合法。
* `NodeId` 合法且唯一。
* `StartNodeId` 有效。
* 七种节点结构可序列化。
* 节点查找正常。

GameContext 与条件

* 属性条件正常。
* 物品条件正常。
* 任务条件正常。
* 剧情变量条件正常。
* AND / OR / NOT 正常。
* 条件判断无副作用。

StoryAction

* 增加物品正常。
* 移除物品正常。
* 属性修正正常。
* 剧情变量修改正常。
* 任务操作正常。
* 操作失败有明确结果。

NarrativeExecutor

* 正常启动。
* 节点跳转正确。
* Dialogue 等待输入。
* Choice 等待选择。
* Condition 分支正确。
* Event 动作执行正确。
* Jump 正常。
* End 正常。
* 非法 `NodeId` 被处理。
* 无限自动执行得到保护。
* 执行中止正常。

UI 与整合

* NPC 能启动叙事。
* `DialogueUI` 正常。
* `ChoiceUI` 正常。
* 玩家选择正确驱动剧情。
* 对话期间输入锁定。
* 结束后输入恢复。
* 现有任务系统不回归。

回归测试

* 原有移动正常。
* 原有 NPC 交互正常。
* 原有固定对话能力不回归。
* 角色属性正常。
* 背包正常。
* 战斗正常。
* 任务接取和提交正常。
* P2、P3、P4 自动化测试全部通过。

#### 第四部分：周末交付

预期目录：

```
Assets/_Project/Scripts/Runtime/Narrative/
├── NarrativeGraphData.cs
├── NarrativeNode.cs
├── NarrativeNodeType.cs
├── StartNode.cs
├── DialogueNode.cs
├── ChoiceNode.cs
├── ConditionNode.cs
├── EventNode.cs
├── JumpNode.cs
├── EndNode.cs
├── GameContext.cs
├── ICondition.cs
├── AttributeCondition.cs
├── HasItemCondition.cs
├── QuestStateCondition.cs
├── StoryVariableCondition.cs
├── CompositeCondition.cs
├── IStoryAction.cs
├── AddItemAction.cs
├── RemoveItemAction.cs
├── AddStatModifierAction.cs
├── RemoveStatModifierAction.cs
├── SetStoryVariableAction.cs
├── AcceptQuestAction.cs
├── FailQuestAction.cs
├── NarrativeExecutionState.cs
├── NarrativeExecutionResult.cs
└── NarrativeExecutor.cs
```

UI：

```
Assets/_Project/Scripts/Runtime/UI/
├── DialogueUI.cs
├── ChoiceUI.cs
└── NarrativePresenter.cs（确有需要时）
```

测试：

```
Assets/_Project/Tests/Editor/
├── NarrativeGraphDataTests.cs
├── NarrativeConditionTests.cs
├── NarrativeActionTests.cs
├── NarrativeExecutorTests.cs
└── NarrativeUITests.cs
```

实际文件以每日检查和代码职责为准，以上是计划清单，不要求为了凑齐文件而创建无用类。

最终交付：

* `NarrativeGraphData` 示例资产。
* 七种节点运行时。
* `GameContext`。
* 条件系统。
* 动作系统。
* `NarrativeExecutor`。
* 对话与选择 UI。
* 自动化测试。
* `TestPlayground` 端到端剧情。
* 第五周开发复盘。
* `AGENTS.md` 更新为 P5 完成。

**建议提交：** `docs: 完成第五周叙事运行时复盘（W5D35）`

## 五、本周范围红线

第五周只实现叙事运行时 V1。

以下内容明确不做：

| 不做的内容 | 原因 | 计划阶段 |
|---|---|---|
| GraphView 节点编辑器 | 属于编辑器工具 | P6 |
| 节点拖拽、连线、MiniMap | 属于 GraphView | P6 |
| JSON 导入导出 | 本周先使用 ScriptableObject | 后续按 P6 需求 |
| 存档与读档 | 需要统一持久化结构 | P7 |
| 多槽位存档 | 不属于叙事运行时 | P7 |
| LLM 动态对话 | 需要独立接口、超时和降级 | P8 |
| 在线生成剧情 | 超出本周范围 | P8 |
| 复杂剧情历史摘要 | 依赖持久化数据 | P7 / P8 |
| 任务编辑器 | 已有 QuestManager，只需运行时调用 | P6 或后续 |
| 多人联机剧情同步 | 项目不做联网 | 不在计划内 |

本周最重要的范围原则：先让一段数据驱动剧情完整、可靠地执行，再考虑编辑器和动态生成。

## 六、本周关键技术裁定

为了避免开发到 Day33 才发现架构不一致，本周提前确定以下规则。

### 6.1 配置与运行时严格分离

| 数据 | 所属位置 |
|---|---|
| NarrativeId、节点、文本、连接关系 | `NarrativeGraphData` |
| 当前执行节点 | `NarrativeExecutor` |
| 玩家当前选择 | `NarrativeExecutor` 的运行时状态 |
| 当前剧情变量 | `GameContext` 管理的运行时数据 |
| 玩家属性 | `CharacterStats` |
| 玩家物品 | `InventoryManager` |
| 任务状态 | `QuestManager` |

不允许把玩家运行时状态写入 ScriptableObject。

### 6.2 所有节点使用稳定 ID

例如：

```
narrative_village_intro
node_start
node_dialogue_001
node_choice_001
node_condition_001
node_event_001
node_end
```

节点之间通过 ID 连接，不依赖 List 下标。

### 6.3 条件和动作必须分开

| 类别 | 是否允许修改游戏状态 |
|---|---|
| `ICondition` | 不允许 |
| `IStoryAction` | 允许 |
| `NarrativeExecutor` | 负责调度，不直接实现游戏业务规则 |
| `DialogueUI` | 不允许，只负责表现和输入 |

### 6.4 事件语义保持统一

本周需要新增或调整叙事相关事件时：

* 使用 readonly struct。
* 统一放在 `Core/GameEvents.cs`。
* 事件只携带必要数据。
* 不传递 GameObject。
* 订阅和退订必须成对。

### 6.5 节点执行不能无限循环

必须有自动执行节点数量上限。

例如：

```
Condition → Jump → Condition → Jump
```

如果一直没有遇到 Dialogue、Choice 或 End，执行器必须能够发现异常并停止，而不是卡死游戏。

### 6.6 任务系统不能被叙事系统绕过

叙事系统需要接取任务时，调用 `QuestManager.AcceptQuest()`。

不能直接修改 `QuestRuntime.State`。

增加物品调用 `InventoryManager`，修改属性走 `StatModifier`。

这保证第五周的叙事系统是已有游戏系统的调用者，而不是另外建立一套平行的游戏状态管理系统。

## 七、本周最终验收标准

P5 完成标准

验收进度（开始开发后使用）

0 / 33

### 1. 数据模型

* NarrativeGraphData 可以保存七种节点
* 节点 ID 唯一且稳定
* 节点连接关系正确
* 多态序列化能够保存和恢复

### 2. 上下文与条件

* GameContext 统一访问已有系统
* 属性条件正确
* 物品条件正确
* 任务条件正确
* 剧情变量条件正确
* AND / OR / NOT 正确

### 3. 行为动作

* 物品增加与移除正常
* 属性修正正常
* 剧情变量修改正常
* 任务操作正常
* 失败结果明确

### 4. 叙事执行器

* Start 正常
* Dialogue 正常
* Choice 正常
* Condition 正常
* Event 正常
* Jump 正常
* End 正常
* 非法节点与无限循环有保护

### 5. Unity 整合

* NPC 可以启动指定叙事
* DialogueUI 正常
* ChoiceUI 正常
* 输入锁定与恢复正常
* 完整剧情分支跑通

### 6. 质量与交付

* 新增 EditMode 测试通过
* 原有 P2 / P3 / P4 测试无回归
* Play 模式端到端通过
* 无 Console 红色错误
* 第五周复盘与 AGENTS 更新完成

测试数量不预先强行规定。按照每个模块的实际分支和边界情况补充测试，重点是覆盖行为，而不是为了追求测试数量写重复用例。

## 八、第五周结束后，项目应该达到什么程度？

项目开发路线

* P1：核心框架 —— 完成；移动、交互、对话、事件总线。
* P2：角色属性与背包 —— 完成；属性、物品、背包、消耗品。
* P3：回合制战斗 —— 完成；战斗状态机、行动顺序、AI、伤害结算。
* P4：任务系统 —— 完成；任务生命周期、事件进度、奖励、UI。
* P5：叙事运行时 —— 本周计划；节点执行、条件判断、动作执行、分支对话。
* P6：可视化叙事编辑器 —— GraphView 节点创建、连线、Inspector、校验工具。
* P7：存档系统 —— 角色、背包、任务、剧情变量和历史记录。
* P8：LLM 动态对话 —— 模型接入、上下文构造、流式输出、超时和本地降级。

## 九、我对第五周的教学重点安排

这周有三个知识点需要特别认真学习：

第一：`[SerializeReference]`。

这是整个项目从普通 ScriptableObject 配置转向复杂叙事节点数据的关键技术。需要真正理解 Unity 如何保存多态对象、类型信息以及资产重载，而不只是知道怎么加特性。

第二：`GameContext`。

这是未来叙事系统与角色、背包、任务系统之间的边界。`GameContext` 设计不好，后面的条件和动作会变成大量 Manager 互相引用。

第三：`NarrativeExecutor`。

这是最能体现 Gameplay 工程能力的模块。它本质上是一个小型解释器，需要处理状态、控制流、等待输入、错误恢复和无限循环保护。

我建议第五周不要赶进度。尤其 Day31–33，宁可每天只完成一个清晰的功能闭环，也不要一次写完所有节点再一起调试。

## 十、Git 与每日教学约定

第五周继续遵守项目现有 Git 规范：

* 单人开发继续使用 main 主干。
* 每天完成一个可验证的功能后再提交。
* 提交格式：type: 中文描述。
* 提交信息不超过 30 字。
* 提交前确认没有 `Library/` 等生成目录。
* 新文件给完整路径和完整代码。
* 修改文件说明具体替换位置。
* Unity Inspector 操作给出点击级步骤。
* 每天都要有验证步骤、Console 预期和 Git 提交建议。

每天开始前，我会先检查最新 main、`AGENTS.md`、相关代码和测试，确认前一天的实现与当前计划一致，再进入当天教学。

第五周计划到此完整确定。

## 十一、每日实际结果与周末复盘填写

每日完成后在本节追加记录，周末汇总。

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 待填写 |
| 新增运行时代码 | 待填写 |
| 新增测试数量 | 待填写 |
| 测试通过数量 | 待填写 |
| 叙事端到端测试 | 待填写 |
| 发现的主要 Bug | 待填写 |
| 解决方式 | 待填写 |
| 未完成任务 | 待填写 |
| 技术债 | 待填写 |
| Git 提交记录 | 待填写 |

### 每日记录

| 日期 | 完成内容 | 测试结果 | 备注 |
|---|---|---|---|
| Day 29 | 待填写 | 待填写 | 待填写 |
| Day 30 | 待填写 | 待填写 | 待填写 |
| Day 31 | 待填写 | 待填写 | 待填写 |
| Day 32 | 待填写 | 待填写 | 待填写 |
| Day 33 | 待填写 | 待填写 | 待填写 |
| Day 34 | 待填写 | 待填写 | 待填写 |
| Day 35 | 待填写 | 待填写 | 待填写 |
