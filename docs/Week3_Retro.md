# 第三周开发计划与复盘（P3 回合制战斗系统）

> 周期：Day 15–21
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17.3.0
> 预计投入：每天 3–4 小时，共 21–28 小时
> 核心目标：完成可运行的基础回合制战斗闭环
> 当前进度：BattleState、BattleUnit、TurnOrderService、CombatResolver、BattleStateMachine 已有实现；StartBattle、BeginNextTurn、CompleteCurrentTurn 已通过现有测试。

注意：本文件先作为开发计划使用，每日完成后填写实际结果，周末再补充复盘。

---

## 一、本周目标

完成一个基础回合制战斗系统：

1. 玩家和敌人能够作为 BattleUnit 参加战斗。
2. 根据 SPD 生成行动顺序。
3. 玩家能够选择敌人并执行普通攻击。
4. 敌人能够执行简单 AI 普通攻击。
5. 伤害统一通过 CharacterStats 修改 HP。
6. 行动完成后推进回合。
7. 一方全灭后正确进入 Victory / Defeat。
8. 战斗结果能够通过事件通知 UI 和其他系统。
9. 战斗系统可以通过 EditMode 测试验证，不依赖场景才能测试核心逻辑。

本周不做复杂技能、Buff、装备、动画演出和完整战斗场景美术。

## 二、当前已有基础（不要重复实现）

| 模块 | 已有实现 | 本周处理 |
|---|---|---|
| BattleState | 战斗状态枚举 | 复用 |
| BattleUnit | 战斗单位数据对象 | 复用 |
| TurnOrderService | 按 SPD 稳定排序 | 复用 |
| CombatResolver | 普通攻击伤害计算与应用 | 复用 |
| BattleStateMachine | 开始战斗、选择行动者、回合结算 | 复用并补充边界测试 |
| StateMachine | 通用状态机 | 复用，不重写 |
| CharacterStats | HP / MP / 基础属性 | 在现有实现上扩展 |
| EventBus | 跨系统事件 | 复用，不重写 |

已有类的公共 API 如需修改，必须先列出调用方和测试影响，不得直接覆盖。

## 三、每日开发任务

### Day 15：战斗基础架构检查与收口

知识点

* 状态机与业务流程的关系
* 组合优于继承
* 纯 C# 逻辑与 MonoBehaviour 的职责边界
* 稳定排序与行动队列

开发任务

* 检查 BattleStateMachine 的状态转换是否合法。
* 检查 BeginNextTurn 是否正确跳过死亡单位。
* 检查 TurnOrderService 的同速度稳定排序。
* 检查 BattleUnit 是否复用原有 CharacterStats 实例。
* 检查双方队伍是否可能重复加入同一个 BattleUnit。
* 检查重复 UnitId 和同一单位同时出现在两个阵营的情况。

代码练习

* 为重复 UnitId、跨阵营重复单位增加测试。
* 为速度相同的单位增加稳定排序测试。
* 为全员死亡、单方死亡、队列循环增加边界测试。

验收

* 不修改已经通过的核心实现，除非测试发现真实缺陷。
* 所有现有战斗测试继续通过。
* 输入异常时不留下半初始化的战斗状态。

### Day 16：统一伤害接口 DamageInfo / IDamageable

知识点

* 接口与多态
* readonly struct
* in 参数
* 伤害数据与伤害执行的区别
* 单一职责原则

新增文件

* Character/DamageType.cs
* Character/DamageInfo.cs
* Character/IDamageable.cs

实现要求

DamageInfo 至少包含：

* Source：攻击者稳定 ID
* Amount：伤害数值
* DamageType：伤害类型

IDamageable 定义：

* TakeDamage(in DamageInfo damageInfo)

CharacterStats 实现 IDamageable，但保留已有 TakeDamage(int) 方法，避免破坏原有调用方。

第一版 DamageType 只定义 Physical、Magical、True，不提前实现复杂抗性。

测试

* DamageInfo 字段正确保存。
* CharacterStats 能通过 IDamageable 接收伤害。
* HP 不低于 0。
* 零伤害不触发属性事件。
* 一次伤害只产生一次 HealthChanged 通知。
* 原有 TakeDamage(int) 测试不回归。

验收

* 旧接口仍然可用。
* 新接口可以独立调用。
* 原有属性、背包和 EventBus 测试全部通过。

### Day 17：StatModifier 属性修正系统

知识点

* 基础值与运行时最终值
* 加法修正与乘法修正
* Dictionary / List 的选择
* 修改器唯一 ID
* 可逆操作与状态恢复

目标

建立统一的属性修正通道，供未来 Buff、装备、叙事效果复用。

属性计算建议：

最终属性 =（基础属性 + 所有加法修正之和）×（1 + 所有乘法修正之和）

第一版只处理 Attack、Defense、Speed，HP/MP 上限暂不参与修正。

实现要求

* 新增 StatModifier 数据类型。
* 每个 Modifier 必须有稳定 ID。
* CharacterStats 提供 AddModifier / RemoveModifier。
* 同一个 Modifier ID 不允许重复添加。
* 移除不存在的 Modifier 不应破坏数据。
* CharacterStatsData 仍然是只读配置。
* 不允许外部直接修改最终属性。

测试

* 没有 Modifier 时属性等于基础值。
* 加法修正正确。
* 乘法修正正确。
* 多个 Modifier 叠加正确。
* 同 ID 重复添加不会重复计算。
* 移除 Modifier 后属性恢复。
* 不存在的 Modifier 移除不会改变属性。
* 修改一个属性不影响其他属性。

验收

* 原有 CombatResolver 测试继续通过。
* CharacterStats 仍是属性唯一修改入口。
* 不允许在 Buff 或战斗类里自行维护第二份攻击力。

### Day 18：BattleController 战斗流程协调器

知识点

* Controller / Service 职责划分
* 组合已有模块
* 依赖注入的基础思想
* 事件驱动通信

新增文件

* Combat/BattleController.cs

职责

* 接收玩家和敌人参战单位。
* 调用 BattleStateMachine 开始战斗。
* 根据 CurrentUnit 判断当前行动方。
* 接收玩家行动请求。
* 调用 CombatResolver 执行普通攻击。
* 行动完成后推进状态机。
* 战斗结束时发布结果事件。

BattleController 不负责：

* 自己计算伤害公式。
* 自己维护 HP。
* 自己实现 SPD 排序。
* 直接修改 UI。
* 复制 CharacterStats。

测试

* 合法队伍可以启动战斗。
* 玩家行动能够执行攻击。
* 攻击后目标 HP 正确减少。
* 行动完成后进入下一回合。
* 敌人全灭进入 Victory。
* 玩家全灭进入 Defeat。
* 终态下不能继续攻击。

验收

* BattleController 不重复实现已有业务逻辑。
* 依赖关系清晰。
* 核心流程能够在 EditMode 测试中运行。

### Day 19：玩家普通攻击

知识点

* 输入层与战斗逻辑层分离
* 目标选择
* 命令请求与执行结果
* UI 只负责展示和转发

实现任务

* 玩家回合时显示可攻击目标。
* 玩家选择一个敌人。
* 发起普通攻击请求。
* BattleController 验证当前是否为玩家回合。
* 验证攻击者和目标是否存活。
* 调用 CombatResolver。
* 攻击完成后推进回合。

第一版可以先用按键或简单按钮测试，不需要制作复杂战斗 UI。

测试

* 玩家回合可以攻击敌人。
* 敌人回合不能调用玩家攻击接口。
* 死亡目标不能被攻击。
* 非参战单位不能作为目标。
* 战斗结束后不能继续攻击。
* 一次输入只执行一次攻击。

验收

* 玩家可以完成至少一次完整攻击。
* HP、事件、状态机变化一致。

### Day 20：敌人基础 AI

知识点

* Strategy 模式的基础应用
* AI 决策与执行分离
* 随机选择与可测试性
* 防止 AI 越权修改游戏状态

新增文件

* Combat/EnemyAI.cs

第一版规则

1. 只有 EnemyTurn 才能执行。
2. 从存活玩家中选择一个目标。
3. 执行普通攻击。
4. 攻击完成后推进回合。
5. 找不到存活目标时交由战斗结果检查处理。

第一版不做行为树、Utility AI、NavMesh 或复杂战术。

测试

* 敌人回合能够攻击玩家。
* 玩家回合不会触发敌人 AI。
* 不会攻击死亡目标。
* 多个玩家时目标选择合法。
* 无合法目标时不会死循环。
* AI 不直接修改 HP。

验收

* 玩家和敌人能够交替行动。
* 敌人 AI 可以独立测试。

### Day 21：战斗整合、测试与复盘

知识点

* 集成测试与单元测试
* 状态机全流程验证
* Unity 场景组件引用
* Console 日志与错误定位
* Git 提交与版本回退

整合流程

玩家进入战斗
→ 初始化双方队伍
→ 按 SPD 排序
→ 玩家行动
→ 普通攻击
→ 敌人行动
→ 敌人 AI 攻击
→ 回合循环
→ 一方全灭
→ Victory / Defeat
→ 退出战斗

测试清单

* [ ] 玩家单人对敌人单人
* [ ] 玩家多人对敌人多人
* [ ] 速度不同的行动顺序
* [ ] 速度相同的稳定排序
* [ ] 死亡单位跳过
* [ ] 玩家胜利
* [ ] 玩家失败
* [ ] 同归于尽的结果规则
* [ ] 重复开始战斗
* [ ] 终态后拒绝行动
* [ ] HP 事件通知正确
* [ ] EventBus 订阅与退订正常
* [ ] Play 模式无异常
* [ ] Windows Build 运行正常

周末交付

* 基础战斗系统源码
* BattleController
* EnemyAI
* DamageInfo / IDamageable
* StatModifier
* 战斗 EditMode 测试
* 战斗流程演示视频或截图
* 第三周复盘文档

## 四、本周范围红线

本周不实现：

* 技能系统
* Buff 持续时间与叠层
* 复杂敌人行为树
* 装备系统
* 战斗动画和特效
* 战斗数值平衡
* 联机战斗

以上功能不影响基础战斗闭环，后续按实际需要扩展。

## 五、建议目录

Assets/_Project/Scripts/Runtime/

* Character/DamageType.cs
* Character/DamageInfo.cs
* Character/IDamageable.cs
* Character/StatModifier.cs
* Combat/BattleController.cs
* Combat/EnemyAI.cs

Assets/_Project/Tests/Editor/

* DamageInfoTests.cs
* StatModifierTests.cs
* BattleControllerTests.cs
* EnemyAITests.cs

实际文件名与目录必须先检查仓库，避免重复创建。

## 六、周末复盘填写

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 待填写 |
| 新增运行时代码 | 待填写 |
| 新增测试数量 | 待填写 |
| 测试通过数量 | 待填写 |
| 手动整合测试 | 待填写 |
| 发现的主要 Bug | 待填写 |
| 解决方式 | 待填写 |
| 未完成任务 | 待填写 |
| 技术债 | 待填写 |
| Git 提交记录 | 待填写 |

## 七、本周完成标准

只有满足以下条件，才算 P3 基础战斗 V1 完成：

1. 玩家和敌人可以完整交替行动。
2. SPD 决定行动顺序。
3. 普通攻击通过统一伤害入口执行。
4. HP 由 CharacterStats 统一管理。
5. 死亡单位不能继续行动。
6. 胜利和失败能够正确判定。
7. BattleController 不重复实现现有模块职责。
8. 自动化测试全部通过。
9. Unity Play 模式与 Windows Build 均可运行。
