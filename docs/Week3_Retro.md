# 第三周开发计划（P3 回合制战斗系统 V1）

> 项目：Narrative Echoes《叙事回响》
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17.3.0
> 开发语言：C# 9
> 周期：Day 15–21
> 每日投入：3–4 小时
> 本周总投入：约 21–28 小时
> 本周主题：从已有的战斗基础代码出发，完成一个可测试、可运行、可扩展的回合制战斗闭环。

注意：本文件先作为开发计划使用，每日完成后填写实际结果，周末再补充复盘。

---

## 一、本周最终目标

本周结束时，游戏应当能够运行下面这条完整流程：

```
玩家进入战斗
    ↓
创建玩家和敌方 BattleUnit
    ↓
BattleStateMachine 开始战斗
    ↓
TurnOrderService 根据 SPD 生成行动顺序
    ↓
判断当前行动者
    ↓
玩家回合
    ├── 选择攻击目标
    ├── 发起普通攻击
    └── CombatResolver 计算伤害
              ↓
        IDamageable 接收伤害
              ↓
        CharacterStats 修改 HP
              ↓
        发布属性变化事件
    ↓
检查战斗是否结束
    ↓
敌人回合
    ├── EnemyAI 选择目标
    ├── 发起普通攻击
    └── 结算伤害
    ↓
推进下一回合
    ↓
重复以上流程
    ↓
一方全部死亡
    ↓
Victory / Defeat
    ↓
结束战斗，清理战斗状态
```

本周要真正掌握的不是某几个 C# 类，而是以下开发能力：

1. 面向接口编程：不同受击对象如何使用统一接口。
2. 数据与行为分离：伤害数据不负责伤害结算。
3. 属性系统扩展：基础属性、运行时属性和属性修正之间的关系。
4. 业务流程协调：如何让多个已有模块协同工作，而不把所有逻辑塞进一个 Manager。
5. 回合制游戏设计：行动顺序、行动合法性、目标选择、回合推进、胜负判断。
6. 基础 AI：如何将决策与执行分离。
7. 自动化测试：如何验证复杂流程的边界情况。
8. Unity 工程整合：如何把纯 C# 逻辑连接到 MonoBehaviour、Inspector、UI 和场景。

## 二、本周已有代码与复用原则

我们不是从零开始写战斗系统。

| 已有文件 | 当前职责 | 本周处理方式 |
|---|---|---|
| Core/StateMachine.cs | 通用状态机 | 直接复用 |
| Character/CharacterStats.cs | HP、MP、基础属性 | 在现有实现上扩展 |
| Character/CharacterStatsData.cs | 角色初始属性配置 | 复用 |
| Core/EventBus.cs | 跨系统事件 | 复用 |
| Core/GameEvents.cs | 全局事件定义 | 需要时增量扩展 |
| Combat/BattleState.cs | 战斗状态枚举 | 复用 |
| Combat/BattleUnit.cs | 战斗单位 | 复用 |
| Combat/TurnOrderService.cs | SPD 行动顺序 | 复用 |
| Combat/CombatResolver.cs | 普通攻击伤害计算与应用 | 增量扩展 |
| Combat/BattleStateMachine.cs | 战斗流程状态机 | 增量扩展 |

已经通过的 StartBattle()、BeginNextTurn()、CompleteCurrentTurn() 等逻辑，不会为了教学重新实现。

**本周新增代码**

| 文件 | 预计职责 | 开发日 |
|---|---|---|
| Character/DamageType.cs | 伤害类型 | Day 16 |
| Character/DamageInfo.cs | 伤害数据 | Day 16 |
| Character/IDamageable.cs | 统一受伤接口 | Day 16 |
| Character/StatModifier.cs | 属性修正数据 | Day 17 |
| Combat/BattleController.cs | 战斗流程协调器 | Day 18 |
| Combat/EnemyAI.cs | 敌人基础 AI | Day 20 |
| Combat/SkillData.cs | 最小技能配置模型 | Day 20 |

对应测试文件：

- DamageInfoTests.cs
- StatModifierTests.cs
- BattleControllerTests.cs
- EnemyAITests.cs
- 根据实际情况补充 BattleStateMachineTests.cs 和 CombatResolverTests.cs

注意：实际目录和文件必须先检查仓库。已经存在的文件只做 Review 或扩展，不重复创建。

## 三、每日详细开发计划

### Day 15：战斗系统基础架构检查与收口

**主题：** 理解战斗系统的整体结构，检查已有实现是否真正可靠。

**预计时间：** 3–4 小时。

**1. 今天学习什么**

**知识点 A：什么是回合制战斗系统？**

先从最简单的战斗理解：一个玩家对一个敌人。玩家有 HP、Attack、Defense、Speed，敌人也有相同的数据。当玩家攻击敌人时：

```
玩家 Attack = 20
敌人 Defense = 10
伤害 = max(1, 20 - 10)
      = 10
敌人 HP = 100 - 10
        = 90
```

但是，真正的战斗系统不只是伤害计算。它还需要回答：

- 谁先行动？
- 当前是谁的回合？
- 当前行动者是否死亡？
- 能不能攻击已经死亡的目标？
- 玩家是否可以连续攻击？
- 敌人是否可以在玩家回合行动？
- 战斗什么时候结束？
- 战斗结束后还能不能继续执行攻击？

这些问题属于不同职责，不能全部塞进一个类。

**知识点 B：组合优于继承**

我们已经有 BattleStateMachine、TurnOrderService、CombatResolver、BattleUnit、CharacterStats，它们各自负责不同事情。BattleController 将来负责协调这些模块，而不是重新实现它们。这就是组合：

```
BattleController
    ├── BattleStateMachine
    ├── TurnOrderService
    ├── CombatResolver
    └── EnemyAI
```

Controller 负责组织流程，具体规则交给对应模块。

**知识点 C：为什么核心逻辑尽量使用纯 C#？**

Unity 的 MonoBehaviour 很方便，但它依赖 Unity 生命周期和场景环境。纯 C# 类则可以直接通过 new 创建对象，测试时不需要创建场景、GameObject 或进入 Play 模式。

我们希望：

- 战斗规则可以单独测试。
- 战斗状态可以单独测试。
- 伤害公式可以单独测试。
- AI 决策可以单独测试。

MonoBehaviour 主要负责连接 Unity 场景和核心逻辑。

**2. 今天检查哪些代码？**

逐个阅读：BattleState.cs、BattleUnit.cs、TurnOrderService.cs、CombatResolver.cs、BattleStateMachine.cs、StateMachine.cs。每个类都回答三个问题：

1. 它负责什么？
2. 它不应该负责什么？
3. 哪些类会调用它？

不要只看代码能不能运行，还要理解调用关系。

**3. 具体检查任务**

**任务 A：BattleUnit**

检查：

- UnitId 是否为空时有明确处理？
- DisplayName 是否合理？
- Stats 是否为 null 时会明确报错？
- IsAlive 是否完全依赖 CharacterStats.IsDead？

特别注意：不要在 BattleUnit 里面再维护一份 HP。HP 的唯一数据源仍然是 CharacterStats。

**任务 B：TurnOrderService**

检查：

- 是否根据 SPD 从高到低排序？
- SPD 相同的单位是否保持稳定顺序？
- 死亡单位是否应该参与行动顺序？
- null 单位如何处理？
- 同一单位是否可能重复进入队列？

稳定排序的意义：假设三个单位的 SPD 都是 10，分别是 Player、Enemy_A、Enemy_B。每次战斗都应该得到一致的结果，而不是随机变化。

**任务 C：BattleStateMachine**

检查：

- 能否正常开始战斗？
- 是否可以重复开始战斗？
- 是否能正确选择下一位行动者？
- 是否会跳过死亡单位？
- 是否会在所有单位死亡时进入错误循环？
- 战斗结束后是否还能继续推进回合？
- 是否存在结束战斗后的状态清理问题？

**任务 D：队伍合法性**

检查：

- 两个队伍能否包含同一个 BattleUnit？
- 同一个 UnitId 能否重复？
- 同一个单位能否同时属于玩家和敌人？
- 输入异常时是否会留下半初始化的战斗状态？

**4. 今天的代码练习**

在已有测试基础上补充缺失测试：重复 UnitId；同一单位同时出现在两个阵营；相同 SPD 的稳定排序；所有敌人死亡；所有玩家死亡；死亡单位跳过；战斗终态不能继续行动。

不要为了通过测试修改正确的已有代码。如果发现问题，先说明复现条件、根因和影响，再修改。

**5. Unity 操作**

今天主要使用 Rider / Visual Studio 和 Unity Test Runner。操作：

1. 打开 Unity 工程。
2. 等待编译完成。
3. 打开 Window → General → Test Runner。
4. 选择 EditMode。
5. 执行现有战斗测试。
6. 记录失败测试。
7. 修改后再次执行。

**6. 今天验收**

- [ ] 原有战斗代码已阅读。
- [ ] 能解释各类的职责。
- [ ] 行动顺序稳定。
- [ ] 死亡单位不会继续行动。
- [ ] 重复单位输入有明确规则。
- [ ] 战斗终态不能继续推进。
- [ ] 原有战斗测试全部通过。

交付：战斗基础架构检查结果和必要的测试补充。

提交建议：`test: 完善战斗基础架构边界测试（W3D15）`

### Day 16：DamageInfo / IDamageable 统一伤害接口

**主题：** 接口、多态、结构体、数据与行为分离。

**预计时间：** 3–4 小时。

**1. 今天学习什么**

**知识点 A：为什么需要接口？**

假设未来游戏里有普通敌人、玩家、可破坏的木箱、Boss、机关，它们都可能受到伤害。如果攻击系统直接依赖 CharacterStats，它就只能伤害持有 CharacterStats 的对象。接口的价值是：攻击系统不需要知道目标的具体类型，只需要知道目标能不能受到伤害。

```
CombatResolver
       │
       ▼
  IDamageable
       │
       ├── CharacterStats
       ├── DestructibleObject（未来）
       └── BossStats（未来）
```

这就是面向接口编程。

**知识点 B：什么是 readonly struct？**

DamageInfo 是一次伤害的数据描述，它不需要是一个复杂的类。使用 readonly struct 的原因：

- 数据规模小。
- 创建后不需要修改。
- 可以明确表达值类型语义。
- 减少不必要的堆分配。
- 让调用方知道这份数据不可修改。

**知识点 C：什么是 in 参数？**

```
void TakeDamage(in DamageInfo damageInfo);
```

in 表示只读引用传递。它不会让接收方修改参数，也避免结构体被按值复制。

**知识点 D：数据和行为为什么分开？**

DamageInfo 只描述：谁造成伤害？伤害是多少？伤害属于什么类型？CharacterStats 才负责：HP 减少、HP 下限钳制、触发属性事件。不能让两个类都负责扣血，否则以后容易出现重复结算。

**2. 新增文件**

路径：`Assets/_Project/Scripts/Runtime/Character/`，新增 DamageType.cs、DamageInfo.cs、IDamageable.cs。

DamageType 第一版：

```csharp
public enum DamageType
{
    Physical,
    Magical,
    True
}
```

DamageInfo 至少包含：Source（攻击者稳定 ID）、Amount（伤害数值）、DamageType（伤害类型）。IDamageable 定义：

```csharp
void TakeDamage(in DamageInfo damageInfo);
```

**3. 修改已有代码**

修改 CharacterStats.cs：

```csharp
public class CharacterStats : IDamageable
```

新增统一入口：

```csharp
public void TakeDamage(in DamageInfo damageInfo)
{
    TakeDamage(damageInfo.Amount);
}
```

必须保留原有：

```csharp
TakeDamage(int damage)
```

原因：现有系统和测试可能已经依赖这个 API。今天不做破坏性 API 修改。

**4. 修改 CombatResolver**

原来：CombatResolver → CharacterStats.TakeDamage(int)。修改后：CombatResolver → IDamageable.TakeDamage(in DamageInfo) → CharacterStats → 原有 TakeDamage(int)。

这样伤害入口统一了，但 HP 结算逻辑仍然只有一份。普通攻击暂时使用 Physical。

今天不实现：物理抗性、魔法抗性、暴击、护盾、伤害随机浮动。

**5. 测试任务**

新增 DamageInfoTests.cs。至少覆盖：

1. 构造 DamageInfo 后字段正确。
2. CharacterStats 可以通过 IDamageable 接收伤害。
3. 伤害后 HP 正确减少。
4. 致死伤害后 HP 不低于 0。
5. 零伤害不触发事件。
6. 一次伤害只触发一次局部事件。
7. 原来的 TakeDamage(int) 仍然正常。
8. 通过 CombatResolver 执行普通攻击仍然正常。

另外检查全局 HealthChangedEvent 是否只发布一次。不要把局部 C# 事件与 EventBus 事件混为一谈。

**6. 今天验收**

- [ ] 三个新文件创建完成。
- [ ] CharacterStats 实现 IDamageable。
- [ ] 原有 TakeDamage(int) 保留。
- [ ] CombatResolver 使用统一入口。
- [ ] 新测试全部通过。
- [ ] 原有 CombatResolverTests 全部通过。
- [ ] CharacterStats 原有测试全部通过。
- [ ] 全部 EditMode Tests 没有回归。

提交建议：`feat: 增加统一伤害接口与伤害数据（W3D16）`

### Day 17：StatModifier 属性修正系统

**主题：** 基础属性、运行时属性、属性修正和可逆操作。

**预计时间：** 3–4 小时。

**1. 今天学习什么**

**知识点 A：基础属性与最终属性**

目前 CharacterStats 直接保存 Attack、Defense、Speed。但未来会出现：装备增加攻击力、Buff 增加速度、Debuff 降低防御、叙事选择永久增加某项属性。如果每个系统都直接修改 Attack，就会产生问题：装备系统修改 Attack，Buff 系统修改 Attack，任务系统修改 Attack，战斗系统也修改 Attack。最后很难知道 Attack 原本是多少，谁修改了它，以及效果结束时应该恢复多少。因此我们建立统一的属性修正系统。

**知识点 B：基础值与修正值**

```
基础 Attack = 20
装备 +5
Buff +10%
最终 Attack = (20 + 5) × (1 + 0.1)
            = 27.5
```

第一版按整数属性处理，最终取整规则需要明确并固定在实现与测试中。本周约定公式：

> 最终属性 =（基础值 + 所有加法修正之和）×（1 + 所有乘法修正之和）

**知识点 C：为什么 Modifier 需要 ID？**

每个修正都需要一个唯一标识，例如 Weapon_Attack_Bonus、Buff_Speed_01、Story_Attack_Bonus。有 ID 才能做到：避免重复添加、精确移除、区分不同来源、未来保存和恢复修正状态。

**知识点 D：什么是可逆操作？**

添加一个修正 Attack +5，移除这个修正则 Attack 恢复。这比直接写 `Attack -= 5` 更安全，因为直接减 5 并不知道这个 +5 是否真的添加过。

**2. 新增文件**

路径：`Assets/_Project/Scripts/Runtime/Character/StatModifier.cs`

第一版支持 ModifierId、StatType、ModifierType、Value。其中 StatType 为 Attack、Defense、Speed；ModifierType 为 Additive、Multiplicative。

具体序列化方式要先检查现有项目约定，避免为了这个类引入不必要的复杂结构。

**3. 修改 CharacterStats**

在 CharacterStats 内部维护基础值和修正集合，需要提供 AddModifier(...)、RemoveModifier(...)。外部不能直接修改最终属性。

注意：CharacterStatsData 仍然只负责提供初始基础属性，不应被运行时修正反向修改。HP 和 MP 上限第一版不参与修正。

**4. 实现顺序**

1. 明确 StatType。
2. 明确 ModifierType。
3. 创建 StatModifier。
4. 在 CharacterStats 中维护修正集合。
5. 实现 AddModifier。
6. 实现 RemoveModifier。
7. 实现最终属性计算。
8. 处理重复 ID。
9. 处理无效移除。
10. 补充测试。

不要一开始就加入 Buff 持续时间、叠层、回合结束自动移除等功能。

**5. 测试任务**

新增 StatModifierTests.cs。

- [ ] 没有修正时，最终属性等于基础值。
- [ ] 单个加法修正正确。
- [ ] 单个乘法修正正确。
- [ ] 多个加法修正正确。
- [ ] 多个乘法修正正确。
- [ ] 加法与乘法混合计算正确。
- [ ] 相同 ModifierId 不会重复添加。
- [ ] 移除修正后属性恢复。
- [ ] 移除不存在的修正不会破坏数据。
- [ ] 修改 Attack 不影响 Defense。
- [ ] CharacterStatsData 不会被修改。

**6. 回归检查**

重点执行 CharacterStats 测试、CombatResolver 测试、BattleStateMachine 测试。因为 CombatResolver 使用 Attack 和 Defense，属性计算改动可能影响战斗伤害。如果旧测试失败，先判断是预期数值变化还是实现错误，不要简单修改断言掩盖问题。

**7. 今天验收**

- [ ] 属性修正有统一入口。
- [ ] 添加和移除操作可逆。
- [ ] 修正 ID 有效。
- [ ] 属性计算有自动化测试。
- [ ] 旧属性逻辑没有回归。

提交建议：`feat: 增加统一属性修正系统（W3D17）`

### Day 18：BattleController 战斗流程协调器

**主题：** 业务流程、模块组合、依赖关系与事件驱动。

**预计时间：** 3–4 小时。

**1. 今天学习什么**

**知识点 A：为什么需要 Controller？**

目前我们有很多独立模块：BattleStateMachine、TurnOrderService、CombatResolver、BattleUnit、CharacterStats，但它们还没有完整串成一个战斗流程。如果让每个模块互相调用，很容易出现 CombatResolver 调 BattleStateMachine、BattleStateMachine 调 EnemyAI、EnemyAI 又调 CombatResolver，这会形成复杂依赖。BattleController 负责组织它们。

**知识点 B：Controller 不应该做什么？**

Controller 不应该：自己计算伤害；自己扣除 HP；自己重新排序 SPD；自己实现状态机；自己保存一份角色属性；直接操作所有 UI。它只负责协调流程。

**知识点 C：依赖方向**

目标结构：

```
Unity 场景
    │
    ▼
BattleController
    ├── BattleStateMachine
    ├── TurnOrderService
    ├── CombatResolver
    └── BattleUnit
              │
              ▼
        CharacterStats
```

Controller 依赖具体战斗模块，但各个基础模块不需要知道 UI 或场景管理器。

**2. 新增文件**

路径：`Assets/_Project/Scripts/Runtime/Combat/BattleController.cs`

第一版职责：

1. 接收玩家队伍。
2. 接收敌人队伍。
3. 初始化战斗。
4. 调用已有 BattleStateMachine。
5. 获取当前行动单位。
6. 接收玩家普通攻击请求。
7. 调用 CombatResolver。
8. 推进回合。
9. 检查胜负。
10. 发布战斗结果事件。

具体方法签名必须先根据现有 BattleStateMachine 的公共 API 确认，不允许凭空假设。

**3. 事件设计**

战斗结果属于跨系统信息。需要先检查 GameEvents.cs 是否已经有相应事件，如果没有，再考虑增量添加 BattleStartedEvent、BattleEndedEvent。事件使用 readonly struct，放在 Core/GameEvents.cs。事件中只携带必要数据，例如胜负结果，不携带 GameObject。

不要让 UI 直接依赖 BattleController 内部实现。

**4. 实现步骤**

1. 创建 BattleController。
2. 明确队伍输入和初始化规则。
3. 调用 BattleStateMachine 开始战斗。
4. 获取当前行动单位。
5. 实现玩家普通攻击请求。
6. 攻击结束后推进回合。
7. 统一检查胜负。
8. 处理重复开始、无效输入和终态。

每一步完成后都进行一次编译和测试，不要一次写完整个 Controller 再排错。

**5. 测试任务**

新增 BattleControllerTests.cs。至少覆盖：

- 合法队伍可以开始战斗。
- 非法队伍不能开始战斗。
- 玩家行动可以攻击敌人。
- 攻击后敌人 HP 正确减少。
- 一次攻击只执行一次。
- 攻击完成后推进回合。
- 敌人全灭进入 Victory。
- 玩家全灭进入 Defeat。
- 终态下不能继续攻击。
- 重复开始战斗有明确处理。
- 无效目标不会导致 HP 改变。

**6. 今天验收**

- [ ] BattleController 创建完成。
- [ ] 已有模块被正确组合。
- [ ] 没有重复实现伤害公式。
- [ ] 没有重复实现 SPD 排序。
- [ ] 没有第二份 HP 数据。
- [ ] 战斗流程能够在 EditMode 测试中运行。
- [ ] 战斗开始和结束事件语义清楚。

提交建议：`feat: 增加战斗流程协调器（W3D18）`

### Day 19：玩家普通攻击与目标选择

**主题：** 输入层、逻辑层分离，目标合法性和命令请求。

**预计时间：** 3–4 小时。

**1. 今天学习什么**

**知识点 A：输入不应该直接修改游戏数据**

错误思路：按下攻击键 → 直接修改敌人 HP。正确思路：玩家输入 → 发出攻击请求 → BattleController 检查是否合法 → CombatResolver 计算并执行 → CharacterStats 修改 HP。输入只是表达玩家意图，不能越过战斗规则。

**知识点 B：为什么要验证目标？**

玩家可能选择已经死亡的敌人、不在本次战斗中的敌人、null、自己、不属于敌方阵营的单位。这些输入都不能直接执行攻击。

**知识点 C：命令请求和命令执行结果**

攻击请求不等于攻击成功。例如 RequestAttack(Player, Enemy)，需要检查：当前是否为玩家回合？玩家是否存活？目标是否存活？目标是否属于敌方队伍？当前战斗是否已经结束？全部合法后才执行。

**2. 今天实现什么？**

玩家普通攻击的最小交互。第一版可以使用简单按键或者 uGUI Button，暂时不做复杂战斗 UI。功能：

1. 玩家回合时显示可攻击目标。
2. 玩家选择敌人。
3. 发出攻击请求。
4. BattleController 校验。
5. CombatResolver 执行。
6. 伤害事件刷新相关显示。
7. 推进回合。

**3. Unity 编辑器操作**

如果使用按钮：

1. 打开现有 TestPlayground.unity。
2. 找到现有 Canvas。
3. 创建一个简单的战斗测试区域。
4. 创建玩家攻击按钮。
5. 创建敌方目标按钮或简单目标列表。
6. 将 Button 的点击行为连接到场景中的表现层组件。
7. 表现层组件调用 BattleController 的公开请求方法。
8. 不允许 Button 自己扣 HP。

如果现有场景结构不适合承载战斗测试，先创建独立的测试场景，不要破坏已经完成的探索场景。

**4. 测试任务**

- 玩家回合可以攻击敌人。
- 敌人回合不能调用玩家攻击接口。
- 死亡目标不能被攻击。
- 非参战单位不能作为目标。
- 战斗结束后不能继续攻击。
- 一次输入只执行一次攻击。
- 无效攻击请求不能扣血。

**5. 今天验收**

- [ ] 玩家可以选择敌人。
- [ ] 玩家可以执行普通攻击。
- [ ] 非法目标被拒绝。
- [ ] 输入层不直接修改 HP。
- [ ] 战斗流程与属性事件一致。
- [ ] 原有探索、对话和背包功能不受影响。

提交建议：`feat: 实现玩家普通攻击与目标选择（W3D19）`

### Day 20：EnemyAI 与最小 SkillData

**主题：** AI 决策与执行分离，数据驱动配置。

**预计时间：** 3–4 小时。

**第一部分：EnemyAI**

**知识点 A：AI 不等于复杂算法**

第一版敌人 AI 不需要行为树，也不需要机器学习。它只需要回答：现在是不是敌人的回合？有没有存活玩家？选择哪个玩家？执行什么行动？

**知识点 B：决策与执行分离**

错误设计是 EnemyAI 同时负责选择目标、计算伤害、修改玩家 HP、推进战斗状态。正确设计是：

```
EnemyAI
    ↓
决定攻击目标
    ↓
BattleController / 战斗执行入口
    ↓
CombatResolver
    ↓
IDamageable
    ↓
CharacterStats
```

AI 只负责决定做什么，不应该自己修改 HP。

**知识点 C：为什么先不做行为树？**

行为树适合复杂决策。但目前只有普通攻击，直接使用简单规则更容易维护和测试。等未来出现低血量治疗、目标威胁判断、特殊技能、多种敌人性格，再判断是否需要更复杂的 AI 架构。

**EnemyAI 新增文件与规则**

路径：`Assets/_Project/Scripts/Runtime/Combat/EnemyAI.cs`

第一版规则：

1. 只有 EnemyTurn 才能执行。
2. 从存活玩家中选择目标。
3. 执行普通攻击请求。
4. 攻击完成后推进回合。
5. 没有存活目标时，交由战斗结果检查处理。

随机选择如果没有必要，第一版优先采用可预测规则，以便测试。

**EnemyAI 测试任务**

- 敌人回合能够攻击玩家。
- 玩家回合不会触发敌人 AI。
- 不会攻击死亡目标。
- 多个玩家时目标选择合法。
- 无合法目标时不会死循环。
- AI 不直接修改 HP。
- AI 不会绕过 BattleController 的战斗规则。

**第二部分：SkillData 最小配置模型**

**为什么本周要创建 SkillData？**

这是 AGENTS.md 已经明确要求的 P3 工作。它是后续技能系统的数据基础，但本周不实现完整技能系统。

**知识点 A：什么是数据驱动？**

如果技能名称、技能 ID、伤害数值全部写死在代码中，修改技能伤害就要修改 C# 代码并重新编译。如果把技能配置放到 ScriptableObject，运行时读取配置，以后调整数值不需要修改核心战斗代码。

**知识点 B：ScriptableObject 的职责**

ScriptableObject 负责保存配置，不负责保存某个角色当前的运行时状态。这与第二周的 CharacterStatsData、ItemData 是相同思路。

**SkillData 新增文件**

路径：`Assets/_Project/Scripts/Runtime/Combat/SkillData.cs`

第一版只需要 SkillId、技能名称、必要的数值字段、合理的 Inspector 配置与基础校验。字段具体命名和数值含义要根据后续技能设计确定，不在今天提前引入复杂机制。使用 `[CreateAssetMenu]`，沿用项目现有 ScriptableObject 命名约定。

**SkillData 的 Unity 操作**

1. 创建 SkillData.cs。
2. 等待 Unity 编译。
3. 在 Project 面板中右键。
4. 选择对应的 Create → ... → SkillData 菜单。
5. 创建一个测试技能资产。
6. 在 Inspector 中配置 SkillId 和数值。
7. 检查空 ID、异常数值的提示。
8. 确认配置资产可以正常读取。

**SkillData 今天不做**

不实现技能释放、技能伤害计算、MP 消耗、冷却、技能 UI、技能动画、Buff 和 Debuff。SkillData 只是为后续扩展建立配置基础。

**今天验收**

- [ ] EnemyAI 可以完成敌人普通攻击。
- [ ] AI 不直接修改 HP。
- [ ] AI 不绕过战斗合法性检查。
- [ ] SkillData 可以创建资产。
- [ ] SkillData 可以在 Inspector 中配置。
- [ ] SkillData 不承担战斗执行职责。

提交建议：`feat: 增加基础敌人AI与技能配置模型（W3D20）`

### Day 21：战斗系统整合、测试、性能检查与复盘

**主题：** 集成测试、Unity 场景连接、Bug 定位、性能意识和工程交付。

**预计时间：** 3–4 小时。

**1. 今天学习什么**

**知识点 A：单元测试与集成测试的区别**

单元测试只测试一个模块，例如 CombatResolver 输入攻击者与防御者，验证伤害数值。集成测试验证多个模块组合后是否正常，例如玩家攻击 → BattleController → CombatResolver → IDamageable → CharacterStats → HealthChangedEvent。单个模块测试通过，不代表组合后一定正常。

**知识点 B：如何定位跨模块 Bug？**

出现「玩家攻击敌人，敌人 HP 没变化」时，不要直接修改伤害公式，应该按调用链检查：

1. 输入是否触发？
2. 攻击请求是否到达 BattleController？
3. 当前回合是否合法？
4. 目标是否通过校验？
5. CombatResolver 是否执行？
6. DamageInfo 是否正确？
7. IDamageable 是否调用？
8. CharacterStats 是否扣血？
9. 事件是否发布？
10. UI 是否正确刷新？

这是一种沿着数据流和调用链定位问题的方法。

**知识点 C：性能优化必须先测量**

第二周复盘已经记录 EventBus.Raise 可能存在 Delegate 数组分配。第一周复盘还记录了交互检测的数组分配问题。第三周可以开始检查战斗中的 GC，但不能因为看到 new 就盲目优化。先确认：是否处于高频路径？是否真的产生 GC？是否影响目标帧率？是否能通过 Profiler 复现？有数据后再决定是否优化。

**知识点 D：为什么要检查 Windows Build？**

Unity Editor 和打包 Player 的运行环境并不完全相同。第一周已经遇到过打包后中文字体缺失的问题。所以本周也必须验证实际构建，而不能只依赖 Play 模式。

**2. 战斗场景整合**

使用现有场景或独立测试场景。最小展示：

- 一个玩家单位。
- 一个敌人单位。
- 双方 HP 显示。
- 当前行动者提示。
- 玩家普通攻击按钮。
- 战斗结果提示。

先保证流程正确，不追求美术质量。不要引入未经批准的新插件、素材包或依赖。

**3. 完整流程测试**

```
初始化战斗
    ↓
玩家和敌人加入队伍
    ↓
按 SPD 排序
    ↓
玩家行动
    ↓
玩家攻击
    ↓
敌人 HP 减少
    ↓
检查敌人是否死亡
    ↓
敌人行动
    ↓
敌人攻击
    ↓
玩家 HP 减少
    ↓
检查玩家是否死亡
    ↓
继续推进回合
    ↓
一方全灭
    ↓
Victory / Defeat
    ↓
战斗结束
```

**4. 自动化测试清单**

**战斗初始化**

- [ ] 合法队伍可以开始战斗。
- [ ] 空队伍处理正确。
- [ ] 重复开始战斗处理正确。
- [ ] 重复 UnitId 被正确处理。
- [ ] 跨阵营重复单位被正确处理。

**行动顺序**

- [ ] SPD 高的单位先行动。
- [ ] SPD 相同的单位稳定排序。
- [ ] 死亡单位跳过。
- [ ] 所有单位死亡不会死循环。

**伤害系统**

- [ ] 普通攻击伤害正确。
- [ ] 伤害通过 IDamageable。
- [ ] HP 不会小于 0。
- [ ] 零伤害不触发事件。
- [ ] 伤害事件只发布一次。
- [ ] 旧 TakeDamage(int) 仍然可用。

**属性修正**

- [ ] 加法修正正确。
- [ ] 乘法修正正确。
- [ ] 多个修正正确。
- [ ] 移除修正后属性恢复。
- [ ] 重复 ID 不会重复添加。

**玩家行动**

- [ ] 玩家回合可以攻击。
- [ ] 非玩家回合拒绝玩家攻击。
- [ ] 死亡目标不能攻击。
- [ ] 非参战目标不能攻击。
- [ ] 战斗结束后不能继续攻击。

**敌人 AI**

- [ ] 敌人回合可以攻击。
- [ ] 玩家回合不触发敌人 AI。
- [ ] 不攻击死亡目标。
- [ ] 没有合法目标时正确结束或等待结果检查。

**战斗结束**

- [ ] 敌人全灭进入 Victory。
- [ ] 玩家全灭进入 Defeat。
- [ ] 同归于尽有明确规则。
- [ ] 终态后不能继续行动。
- [ ] 退出战斗后状态得到清理。

**5. Unity 手动验收**

在 Play 模式中执行：

1. 启动游戏。
2. 初始化一场战斗。
3. 确认 SPD 决定行动顺序。
4. 玩家攻击敌人。
5. 确认敌人 HP 下降。
6. 确认属性事件正常。
7. 敌人 AI 攻击玩家。
8. 确认玩家 HP 下降。
9. 重复战斗直到敌人全灭。
10. 确认 Victory。
11. 重新开始一场战斗。
12. 让玩家全灭。
13. 确认 Defeat。
14. 检查 Console。
15. 检查原有探索、交互、对话和背包功能。

**6. Windows Build 验收**

使用 File → Build Profiles → Windows → Build And Run。检查：

- 是否正常启动。
- 是否出现 Missing Script。
- 是否存在 Inspector 引用丢失。
- 是否出现空引用。
- 是否能完成一次完整战斗。
- 是否正确显示中文。
- 是否可以正常结束战斗。

**7. 今天的交付**

- [ ] BattleController。
- [ ] EnemyAI。
- [ ] DamageInfo / IDamageable。
- [ ] StatModifier。
- [ ] SkillData 最小配置模型。
- [ ] 战斗 EditMode 测试。
- [ ] 战斗场景整合。
- [ ] Play 模式验收。
- [ ] Windows Build 验收。
- [ ] 第三周复盘文档更新。

提交建议：`test: 完成基础回合制战斗整合验收（W3D21）`

## 四、本周范围红线

为了保证一周能完成一个真正可运行的系统，本周不实现：

| 功能 | 原因 | 计划阶段 |
|---|---|---|
| 完整技能系统 | 先完成普通攻击闭环 | 后续战斗扩展 |
| 技能 MP 消耗与冷却 | 需要技能执行系统 | 后续战斗扩展 |
| Buff / Debuff 持续时间 | 先完成属性修正底层 | 后续战斗扩展 |
| 装备系统 | 不属于当前战斗闭环 | 后续阶段 |
| 复杂行为树 | 当前 AI 只需要普通攻击 | 后续战斗扩展 |
| 战斗动画与特效 | 先保证逻辑正确 | 后续表现阶段 |
| 复杂战斗 UI | 当前只需要最小可操作界面 | 后续表现阶段 |
| 联机战斗 | 与单人作品集目标无关 | 不在当前范围 |
| 任务系统 | P4 内容 | 第四周 |

特别说明：SkillData 只创建最小配置模型，不代表本周要做完整技能系统。

## 五、每日学习交付标准

每天不能只以「代码写完」为完成标准。每天都要经过以下流程：

```
1. 学习知识点
      ↓
2. 检查现有代码和调用关系
      ↓
3. 明确今天要解决的问题
      ↓
4. 设计类和接口
      ↓
5. 编写代码
      ↓
6. Unity 编译
      ↓
7. 自动化测试
      ↓
8. 手动验收（适用时）
      ↓
9. Review
      ↓
10. Git 提交
```

每日提交前检查：

- [ ] 代码能编译。
- [ ] Console 没有未处理的红色错误。
- [ ] 当天测试全部通过。
- [ ] 原有测试没有回归。
- [ ] Inspector 引用没有丢失。
- [ ] 没有引入不必要的新依赖。
- [ ] 没有重复实现已有功能。
- [ ] Git 提交信息清楚。

## 六、第三周结束时的能力目标

这一周结束后，你应该能够独立解释并实现以下内容：

| 知识领域 | 应达到的能力 |
|---|---|
| C# 接口 | 能设计统一的受击接口，理解多态 |
| C# 结构体 | 理解 readonly struct、值类型和 in 参数 |
| 集合 | 能使用 List / Dictionary 管理运行时数据 |
| 架构设计 | 能区分数据类、规则类、协调器 |
| Unity | 能将纯 C# 系统接入 MonoBehaviour 和场景 |
| ScriptableObject | 能创建数据配置资产 |
| 战斗系统 | 能理解并实现回合推进和胜负判定 |
| AI | 能把决策和执行分离 |
| 测试 | 能独立编写 EditMode 单元测试 |
| Debug | 能沿调用链定位跨模块问题 |
| 工程习惯 | 能完成测试、Review、提交和构建验收 |

## 七、第三周完成标准

以下条件全部满足，才算 P3 基础战斗 V1 完成：

1. 玩家和敌人可以完整交替行动。
2. SPD 决定行动顺序。
3. 普通攻击通过统一伤害接口执行。
4. HP 只由 CharacterStats 管理。
5. 属性修正通过 StatModifier 统一管理。
6. 死亡单位不能继续行动。
7. 敌人能够执行基础 AI 普通攻击。
8. 战斗胜利和失败能够正确判定。
9. 战斗终态能够正确清理。
10. SkillData 最小配置模型已经创建。
11. BattleController 不重复实现已有模块职责。
12. 自动化测试全部通过。
13. Unity Play 模式运行正常。
14. Windows Build 运行正常。
15. 原有移动、交互、对话、属性和背包功能没有回归。

**验收结论（2026-12-10）：15 条全部达成。** 186 例 EditMode 单测全通过；`TestPlayground` 手动走完探索、交互对话、拾取入包、消耗品使用与战斗全流程（含 Victory / Defeat / 终态禁用 / 重新开始）；`File → Build Profiles → Windows` 构建版实机运行正常，输入、中文显示与战斗均无回归。P3 回合制战斗 V1 收尾。

## 八、第四周衔接说明

第三周只负责战斗系统。第四周才开始任务系统：

```
QuestData
    ↓
QuestObjectiveData
    ↓
QuestRuntime
    ↓
QuestManager
    ↓
EventBus
    ↓
Quest UI
```

届时会让任务系统订阅战斗相关事件，例如敌人被击败事件，让任务目标能够自动更新。因此，第三周结束时战斗系统必须提供清晰的事件出口，但不提前实现 QuestManager。

## 九、教学执行约定

本计划是整周的路线图，不意味着每天一次性给出全部代码。每天正式开发时，按以下节奏进行：

1. 先检查 GitHub 当前项目文件和已有实现。
2. 先解释今天的知识点和实际使用场景。
3. 展示现有代码的调用关系。
4. 明确今天的架构设计和修改原因。
5. 按文件逐个给出完整路径和完整代码。
6. Unity Inspector 操作提供点击级步骤。
7. 每完成一个小模块就编译和测试。
8. 由用户提交代码或测试结果。
9. 对代码进行逐项 Review，指出设计问题、边界问题和可改进之处。
10. 通过验收后再进入下一个模块。

重要原则：不为了赶进度牺牲理解，不为了教学而重写已有代码，不为了代码量而增加不必要的系统。本周真正的目标是让开发者掌握一套可复用的 Gameplay 系统开发方法，而不只是得到一份能够运行的战斗代码。

## 十、每日实际结果与周末复盘填写

每日完成后在本节追加记录，周末汇总。

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 7 天（Day 15–21，2026-12-07 ~ 2026-12-10 实际两天跑完） |
| 新增运行时代码 | `Assets/_Project/Scripts` 42 个文件，+1564 / −9 行，全部落在 `Runtime/`；`Editor/` 本周无改动 |
| 新增测试数量 | 124 例（62 → 186），`Assets/_Project/Tests/Editor` 增量 +2364 行，现 14 个测试文件 |
| 测试通过数量 | 186 / 186（EditMode 全量 Run All） |
| 手动整合测试 | 探索 → 交互对话 → 拾取入包 → 消耗品使用；战斗全流程（胜利、失败、终态禁用按钮、重新开始）；Windows Build 版实机运行 |
| 发现的主要 Bug | ① `Heal(MaxHP)` 对已阵亡单位直接返回，重开时打不回来；② `RequestAttack` / `RequestEnemyAttack` 各写一份四步校验，重复 35 行；③ `EnemyAITests` 类名与文件名不一致、方法名 `Agains` 拼写错误；④ 9 处测试造数漏填 `CharacterId`，触发 `OnValidate` 警告刷屏；⑤ 属性取整默认走银行家舍入，27.5 得 27；⑥ 用户提交 `d4e3fea` 只含事件与 Quest，`BattleController` 缺失；⑦ 已推送提交被 amend 后分支分叉、信息拼接带字面 `\n`；⑧ `Skill_BasicSlash.asset` 三字段为空 |
| 解决方式 | ① 新增 `ResetToFull()` 逐字段赋值，`Heal` 保持原语义；② 收敛为私有 `ExecuteBasicAttack(requiredState, target, targetMustBePlayer)`；③ 文件改名并同步 meta、修正方法名；④ 逐文件补 `CharacterId`，全工程 9 处造数点复查；⑤ 指定 `MidpointRounding.AwayFromZero`；⑥ 补写 183 行协调器；⑦ `git reset --mixed` 后拆成 feat + docs 两条重推；⑧ Inspector 补值保存并复查已写盘 |
| 未完成任务 | 无。§七 的 15 条完成标准全部达成，含第 14 条 Windows Build 验收 |
| 技术债 | ① `ItemRemovedEvent.RemaingAmount` 字段名拼写错误，改名需同步存档字段与迁移；② `CharacterStats.OwnerId` 取自配置资产，多个敌人复用同一 `CharacterStatsData` 时 ID 重名；③ 序列化字段普遍缺 `[FormerlySerializedAs]`；④ 背包格位无图标，靠底色 + 名称 + 数量表达；⑤ 字体资产走本地 `skip-worktree` 烘焙方案；⑥ `SkillData.Power` 尚未被 `CombatResolver` 消费（技能释放不在本周范围）；⑦ `EnemyAI` 只会普攻，无技能选择与站位概念 |
| Git 提交记录 | 33 条，区间 `eeae07e..eb3bef1`（feat 17 / test 4 / docs 12），已推送 `origin/main` |

### 每日记录

| 日期 | 完成内容 | 测试结果 | 备注 |
|---|---|---|---|
| Day 15（2026-12-07） | `StateMachine<T>`（7 例）、`BattleState` 枚举与 `BattleUnit`、`TurnOrderService` 速度降序同速稳定、`CombatResolver` 普攻结算（8 例）、`BattleStateMachine` 骨架（20 例）、回合结算与胜负判定 | 117 例全通过 | 基线 62 → 117，本周起点 |
| Day 16（2026-12-08） | `DamageInfo` / `IDamageable` / `DamageType` 与 10 例单测，已提交 `2e919ee`；收口时 `CombatResolver.ApplyBasicAttack` 改经 `IDamageable` 提交伤害并补 3 例 | 127 例全通过，当日收口后 130 例 | 基线 117 → 130，伤害入口收敛为唯一实现 |
| Day 17（2026-12-08） | `StatModifier` / `StatType` / `ModifierType`（15 例），`CharacterStats` 改为「基础值 + 修正集合」；`StartBattle` 补单位身份唯一性校验（`BattleStateMachineTests` 30 → 41）；新增 `ExitBattle()`；补齐 9 处造数的 `CharacterId` 消除 `OnValidate` 警告 | 156 例全通过 | 基线 130 → 141 → 156；裁定取整 `AwayFromZero`、结果钳 0、乘法百分点先求和 |
| Day 18（2026-12-09） | 新增 `BattleController` 协调器与 `BattleStartedEvent` / `BattleEndedEvent`；`BattleStateMachine` 补 `PlayerUnits` / `EnemyUnits` 只读视图；临时 `BattleManualTestDriver` 手动验收四条（HP 归零、进 Victory、按钮禁用、终态拒绝攻击） | 169 例全通过 | 基线 156 → 169；驱动工具当日验收后删除 |
| Day 19（2026-12-09） | 新增 `BattleInputPresenter`（按钮选目标、非玩家回合与战斗结束自动置灰）；补 5 个边界场景（打死亡目标、打非参战单位、敌人回合请求、战斗后请求、一次攻击一次伤害） | 171 例全通过 | 基线 169 → 171；断言对象区分「玩家回合拒绝」与「终态拒绝」 |
| Day 20（2026-12-09） | 新增 `EnemyAI`（按名单序选首个存活玩家，只决策不结算）与 `BattleController.RequestEnemyAttack`，与 `RequestAttack` 收敛为 `ExecuteBasicAttack`；`EnemyAITests` 5 例（含多玩家择目标、全员阵亡不死循环） | 180 例全通过 | 基线 171 → 180；三处代码瑕疵同批修完 |
| Day 21（2026-12-10） | 新增 `SkillData` 最小配置模型与示例资产 `Skill_BasicSlash`；补战斗重开链路（`CharacterStats.ResetToFull`、`BattleController.ExitBattle` 透传、`RestartButton` 仅终态可点、终态中文结果提示）；`EnemyStats` 改正式 ID `Enemy`，`PlayerStats` 数值入库 | 186 例全通过；Windows Build 实机验收通过 | 基线 180 → 186；P3 回合制战斗 V1 收官 |
