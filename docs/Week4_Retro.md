# 第四周开发计划与复盘（P4 数据驱动任务系统）

> 周期：Day 22–28
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17.3.0
> 预计投入：每天 3–4 小时，共 21–28 小时
> 核心目标：实现事件驱动、数据驱动的任务系统
> 前置条件：P2 角色属性与背包完成；P3 基础战斗系统完成。

注意：本文件先作为开发计划使用，每日完成后填写实际结果，周末再补充复盘。

---

## 一、本周目标

完成任务系统 V1，使任务能够：

1. 通过 ScriptableObject 配置。
2. 有稳定 QuestId。
3. 支持任务接取、进行中、可提交、完成、失败等状态。
4. 支持多个任务目标。
5. 通过 EventBus 监听游戏行为。
6. 自动更新目标进度。
7. 支持任务奖励。
8. 提供任务列表与任务详情 UI。
9. 与现有背包、战斗、交互系统解耦。
10. 能够通过 EditMode 测试验证。

本周不实现复杂任务编辑器、任务树可视化、叙事条件编辑器和在线任务数据。

## 二、任务系统架构

任务系统遵循项目既有架构：

* QuestData：任务静态配置。
* QuestObjectiveData：目标配置。
* QuestManager：任务运行时管理与事件订阅。
* QuestRuntime：任务当前状态与进度。
* QuestObjectiveRuntime：目标当前进度。
* Quest UI：展示任务状态和目标进度。

逻辑关系：

EventBus
→ QuestManager
→ QuestRuntime
→ Quest UI

QuestManager 不直接引用战斗 UI、背包 UI 或对话 UI。

QuestManager 只处理游戏事件，不主动调用其他系统的内部方法。

## 三、每日开发任务

### Day 22：任务系统需求与数据模型

知识点

* ScriptableObject 配置与运行时数据分离
* 稳定 ID
* 数据驱动设计
* 配置验证 OnValidate

新增文件

* Quest/QuestData.cs
* Quest/QuestObjectiveData.cs
* Quest/QuestObjectiveType.cs

第一版任务目标类型

* KillEnemy：击败敌人
* CollectItem：收集物品
* TalkToNPC：与 NPC 对话
* ReachLocation：到达地点

第一版先完成 KillEnemy、CollectItem、TalkToNPC。ReachLocation 可以先定义类型，等区域触发器接入时再实现。

QuestData 配置

* QuestId
* Title
* Description
* Objectives
* 是否允许重复接取
* 奖励配置

QuestObjectiveData 配置

* ObjectiveId
* ObjectiveType
* TargetId
* RequiredAmount
* Description

验收

* 可以在 Project 窗口创建任务资产。
* Inspector 能配置任务基本信息。
* OnValidate 能检查空 ID、重复目标 ID、非法数量。
* 配置资产不保存运行时进度。

### Day 23：任务运行时模型

知识点

* 运行时状态对象
* 枚举状态
* List 与对象组合
* 配置数据与运行时数据的映射

新增文件

* Quest/QuestState.cs
* Quest/QuestRuntime.cs
* Quest/QuestObjectiveRuntime.cs

任务状态

* Locked：未解锁
* Available：可接取
* InProgress：进行中
* ReadyToTurnIn：目标完成，等待提交
* Completed：已完成
* Failed：失败

目标运行时数据

* 当前进度
* 目标数量
* 是否完成

运行时对象不能直接修改 ScriptableObject 资产。

测试

* 创建任务运行时对象。
* 目标初始进度为 0。
* 目标进度不能超过 RequiredAmount。
* 目标完成后状态正确。
* 多目标任务只有全部完成才能进入 ReadyToTurnIn。

验收

* 任务数据和运行时进度完全分离。
* 不修改原始配置资产。

### Day 24：QuestManager 接取与提交

知识点

* Manager 的职责边界
* 状态转换规则
* 数据查找
* 输入校验
* 任务生命周期

新增文件

* Quest/QuestManager.cs

第一版职责

* 注册任务配置。
* 根据 QuestId 查找任务。
* 接取任务。
* 查询任务状态。
* 提交可完成任务。
* 失败任务。
* 完成任务。
* 发布任务状态变化事件。

状态规则

* Available → InProgress
* InProgress → ReadyToTurnIn
* ReadyToTurnIn → Completed
* InProgress → Failed

不允许：

* Completed 再次接取（除非配置允许重复）。
* Failed 直接提交。
* 未完成目标时提交。
* 未接取任务时增加进度。

测试

* 正常接取。
* 重复接取。
* 不存在的 QuestId。
* 未完成任务提交。
* 完成任务提交。
* 已完成任务再次提交。
* 失败任务不能提交。

验收

* 所有状态转换均由 QuestManager 控制。
* UI 不直接修改 QuestRuntime。

### Day 25：EventBus 驱动任务进度

知识点

* Observer 模式
* 事件订阅与退订
* 事件过滤
* 多任务并行监听
* 事件数据契约

接入事件

* EnemyKilledEvent
* ItemAddedEvent
* DialogueFinishedEvent

具体事件结构以仓库 Core/GameEvents.cs 中实际定义为准。若缺少某个事件，先检查发布方，再补充事件定义与发布逻辑，不要凭空假设已有。

QuestManager 订阅规则

* OnEnable 订阅。
* OnDisable 退订。
* 禁止 Lambda 订阅。
* 不在 Update 中轮询背包或战斗状态。
* 根据 ObjectiveType 和 TargetId 过滤事件。
* 进度达到 RequiredAmount 后不再重复增加。

测试

* EnemyKilledEvent 推进击杀目标。
* ItemAddedEvent 推进收集目标。
* DialogueFinishedEvent 推进对话目标。
* 不匹配 TargetId 的事件不增加进度。
* 多个任务可以同时监听同一事件。
* 目标完成后不会无限累加。
* 禁用 QuestManager 后不再接收事件。
* 重新启用不会重复订阅。

验收

* 任务进度由游戏事件驱动。
* QuestManager 不引用 Combat / Inventory / UI 的具体实现类。

### Day 26：任务奖励与跨系统整合

知识点

* 业务命令与事件通知
* 奖励配置
* 幂等性
* 任务完成与奖励发放的顺序

第一版奖励

* 经验值（若角色经验系统尚未实现，先保留配置，不伪造经验系统）。
* 物品奖励。
* 后续可扩展叙事标记。

实现要求

* 任务奖励只能发放一次。
* 奖励配置通过 QuestData 管理。
* 物品奖励通过现有 InventoryManager 的公开接口发放。
* 不允许 QuestManager 直接修改 Inventory 内部 List。
* 奖励发放失败时需要有明确处理策略，不能出现任务已完成但奖励无提示的静默失败。

测试

* 完成任务后发放物品。
* 重复提交不重复发放奖励。
* 无奖励任务正常完成。
* 物品奖励数量正确。
* 背包容量不足时按 InventoryManager 当前的部分入包规则处理，并明确记录未发放数量或失败结果。

验收

* 任务奖励不会重复领取。
* 背包规则不被任务系统复制实现。

### Day 27：任务 UI

知识点

* uGUI 与 TextMeshPro
* 数据展示与逻辑分离
* 事件驱动刷新
* UI 生命周期

新增文件

* UI/QuestUI.cs
* 必要时增加 QuestEntryView.cs

UI 功能

* 显示任务列表。
* 显示任务名称和描述。
* 显示当前任务状态。
* 显示每个目标的进度。
* 完成目标后实时刷新。
* 接取任务后实时刷新。
* 提交任务后从进行中列表移除或显示完成状态。

约束

* 使用现有 uGUI + TMP。
* UI 只展示任务数据。
* UI 不负责计算目标进度。
* UI 通过事件刷新，不在 Update 中轮询。
* 不使用 UI Toolkit 作为运行时 UI。

验收

* 接取任务后显示在任务列表。
* 拾取物品后进度实时变化。
* 击败敌人后进度实时变化。
* 对话完成后进度实时变化。
* 任务完成后 UI 正确显示状态。

### Day 28：任务系统整合、测试与复盘

知识点

* 模块集成
* 事件驱动调试
* 单元测试与 Play 模式测试
* 系统边界
* Git 版本管理

端到端流程

接取任务
→ 与 NPC 对话
→ 拾取指定物品
→ 触发战斗
→ 击败指定敌人
→ 所有目标完成
→ 提交任务
→ 获得奖励
→ UI 显示完成

测试清单

* [ ] 任务资产可以创建。
* [ ] 任务 ID 唯一。
* [ ] 目标 ID 唯一。
* [ ] 任务可正常接取。
* [ ] 重复接取符合配置规则。
* [ ] 收集目标正确更新。
* [ ] 击杀目标正确更新。
* [ ] 对话目标正确更新。
* [ ] 不匹配事件不会推进进度。
* [ ] 多个任务可以并行推进。
* [ ] 任务目标全部完成后进入 ReadyToTurnIn。
* [ ] 提交后进入 Completed。
* [ ] 奖励只发放一次。
* [ ] UI 实时刷新。
* [ ] QuestManager 退订正确。
* [ ] 原有背包与战斗测试全部通过。

周末交付

* QuestData
* QuestObjectiveData
* QuestRuntime
* QuestObjectiveRuntime
* QuestManager
* Quest UI
* 任务系统 EditMode 测试
* 端到端流程演示
* 第四周复盘文档

## 四、本周范围红线

本周不实现：

* 任务编辑器
* GraphView
* 复杂任务依赖树
* 动态任务生成
* 多阶段大型剧情任务编辑工具
* LLM 自动生成任务
* 存档系统

任务系统只为后续 Narrative Runtime 提供稳定接口。

## 五、建议目录

Assets/_Project/Scripts/Runtime/

* Quest/QuestData.cs
* Quest/QuestObjectiveData.cs
* Quest/QuestObjectiveType.cs
* Quest/QuestState.cs
* Quest/QuestRuntime.cs
* Quest/QuestObjectiveRuntime.cs
* Quest/QuestManager.cs
* UI/QuestUI.cs
* UI/QuestEntryView.cs（确有需要时再创建）

Assets/_Project/Tests/Editor/

* QuestDataTests.cs
* QuestRuntimeTests.cs
* QuestManagerTests.cs
* QuestEventIntegrationTests.cs

所有文件创建前先检查仓库，避免重复实现。

## 六、周末复盘填写

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 待填写 |
| 新增运行时代码 | 待填写 |
| 新增测试数量 | 待填写 |
| 测试通过数量 | 待填写 |
| 任务端到端测试 | 待填写 |
| 发现的主要 Bug | 待填写 |
| 解决方式 | 待填写 |
| 未完成任务 | 待填写 |
| 技术债 | 待填写 |
| Git 提交记录 | 待填写 |

## 七、本周完成标准

只有满足以下条件，才算 P4 任务系统 V1 完成：

1. 任务由 ScriptableObject 配置。
2. 任务运行时数据与配置分离。
3. 任务状态转换合法。
4. 任务进度由 EventBus 驱动。
5. 至少支持击杀、收集、对话三种目标。
6. 多任务可同时推进。
7. 奖励不会重复领取。
8. 任务 UI 能实时展示进度。
9. EditMode 测试全部通过。
10. 完整任务流程能够在 Unity Play 模式运行。
