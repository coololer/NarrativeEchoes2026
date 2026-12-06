# 第二周复盘（P2 角色属性与背包）

> 周期：Day 8–14｜引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17.3.0
> 规模：本周新增/改写 14 个运行时脚本、5 个测试类（62 例）；6 次提交
> 验收方式：EditMode 单元测试 62 例全绿 + Play 模式手动走查

## 一、产出概览

| 模块 | 文件 | 行数 | 职责 |
|---|---|---|---|
| Character | `CharacterStatsData.cs` | 30 | 角色数值配置资产（七项基础属性） |
| Character | `CharacterStats.cs` | 108 | 纯 C# 运行时属性，四条边界规则 + 双通道事件 |
| Character | `CharacterStatsController.cs` | 40 | 场景持有者，`Stats` 惰性创建 |
| Inventory | `ItemType.cs` | 11 | 消耗品 / 任务物品 / 叙事物品 |
| Inventory | `ItemData.cs` | 67 | 物品配置资产 + `OnValidate` 自校验 |
| Inventory | `Inventory.cs` | 222 | 纯 C# 背包：格子列表、两轮填充、跨格移除、标签 |
| Inventory | `InventorySlot.cs` | 22 | 一格：稳定 ID + 本格数量，数量仅 `Inventory` 可改 |
| Inventory | `InventoryManager.cs` | 255 | 场景门面：配置表、容量、转调、提示与事件广播 |
| Inventory | `ConsumableUseService.cs` | 78 | 纯 C# 使用规则，返回 7 种判定结果 |
| UI | `CharacterStatsUI.cs` | 83 | HP / MP 文本，订阅 C# 事件 |
| UI | `InventoryUI.cs` | 187 | 格位化背包：按容量铺格，未绑模板时降级为文字列表 |
| UI | `InventorySlotView.cs` | 78 | 单格显示：底色 + 名称 + 数量，不持有数据 |
| Interaction | `ItemPickup.cs` | 84 | 拾取：按实际入包数量扣减，受阻时留在原地 |

测试：`EventBusTest` 9 + `InventoryTest` 20 + `ConsumableUseServiceTest` 14 + `InventoryCapacityTest` 16 + `CharacterStatsEventTest` 3 = **62 例**。

## 二、本周验收项

《第二周开发计划》1.1 的七项目标全部达成：

| # | 目标 | 验收方式 | 结果 |
|---|---|---|---|
| 1 | 独立的角色属性数据 | `PlayerStats.asset` 七项；`Stats` 属性可读 | ✅ |
| 2 | HP / MP 有上下限 | `MaxHP` 配 0 构造后为 1；伤害 9999 后 HP 为 0；治疗不超上限 | ✅ |
| 3 | 属性变化走事件 | `HealthChanged` / `ManaChanged` + 总线事件，HUD 首帧主动渲染 | ✅ |
| 4 | 可创建不同物品配置 | 四个资产 ID 唯一、类型正确 | ✅ |
| 5 | 拾取入包与堆叠 | 同一 ID 一行「生命药水 ×N」 | ✅ |
| 6 | 可移除与可使用 | 满血使用失败不扣；残血生效减 1 | ✅ |
| 7 | 背包 UI | 名称 + 数量实时刷新，空包「（空）」 | ✅ |

## 三、三个真实缺陷与根因

### 1. `ItemPickup` 把「已入包数量」当成「剩余数量」

```csharp
int remaining = _inventory.AddItem(id, _amount);  // 实际返回的是已入包数
int added = _amount - remaining;                  // 3 - 3 = 0
if (added <= 0) return;                           // 永远提前返回 → 物体不销毁
```

`Editor.log` 里同一次拾取反复打印 `[背包] 获得 生命药水 ×3，当前 3 / 6 / … / 99`，物体始终不消失，观感是「捡不完」。同时 `RefreshPrompt()` 是空实现，`_prompt` 恒为 null，屏幕连「按 E」都不显示。

**根因**：跨层调用没有定义返回值语义。`Inventory.Add` 返回「实际入包数」，`ItemPickup` 按「剩余数」消费，两边都自认为正确。**修复**：统一为「返回实际处理量」，`ItemPickup` 直接用返回值、`_amount -= added`，并补全提示文案。

### 2. 初始化顺序：`Awake` 创建数据 vs `OnEnable` 订阅

`CharacterStatsController` 原在 `Awake` 里 `new CharacterStats(...)`，而 `CharacterStatsUI` 在 `OnEnable` 里订阅。Unity 不保证同一帧内两个组件的 `Awake` 早于另一个的 `OnEnable`，UI 先跑就拿到 null，订阅被静默跳过，HUD 从此永不刷新。

**根因**：把「对象可用」绑定在某个生命周期回调上，而消费方按另一个回调的时序访问。**修复**：`Stats` 改为惰性属性（首次访问即创建），`Awake` 里主动取一次让配置错误立刻暴露。这条经验对后续 `NarrativeExecutor`、`SaveManager` 同样适用。

### 3. 一个背包两份数据，UI 读的是没人写的那份

`Inventory` 同时存在 `Dictionary<string,int> _counts`（所有玩法写入）和 `List<InventoryItem> _items`（初始为空）。`InventoryUI` 遍历 `Items`，面板恒为空白；`InventoryUI.Refresh()` 还有第二个问题——字符串拼进 `StringBuilder` 后**从未赋值给 `_listText.text`**。

**根因**：新增存储时没有删除旧存储，且「拼好字符串」被误当成「显示了字符串」。**修复**：删掉 `_items` / `Items` / `Add(ItemData,int)`，以 `_counts` 为唯一数据源并暴露 `Counts`；刷新函数补上赋值那一行。

### 4.（附带）死亡时喝药会白扣

`CharacterStats.Heal` 在 `IsDead` 时直接 return，而原流程是「先扣物品再回血」，结果是药没了、血没回。**修复**：`ConsumableUseService` 增加 `!stats.IsDead` 前置判定，并把「扣除失败则属性不动」的顺序固定为「先扣、成功后再生效」。

## 四、为可测性做的两次下沉

| 原本 | 下沉为 | 理由 |
|---|---|---|
| `InventoryManager` 里的增删规则 | `Inventory`（纯 C#） | MonoBehaviour 的私有序列化配置无法在 EditMode 构造，事件链路无法验证 |
| `InventoryManager.UseConsumable` 里的判定 | `ConsumableUseService`（纯 C# 静态） | 六条规则需要逐条断言，且要能模拟「扣除失败」这种真实环境构造不出的分支 |

为测「扣除失败」，`Inventory.Remove` 声明为 `public virtual`，测试用 `RemoveRefusingInventory` 覆盖为恒返回 0。这是本周唯一为测试开放的可扩展点。

## 五、技术债

| 项 | 影响 | 处理时机 |
|---|---|---|
| ~~容量与多格堆叠未实现~~（已补齐） | 收口时重构为 `List<InventorySlot>`：20 格上限、单格上限 + 跨格堆叠、容量满拒绝、容量不足时接受部分入包。计划 7.4 的 10 条用例落为 `InventoryCapacityTest` 16 例 | 已完成 |
| ~~背包 UI 仍是聚合行~~（已补齐） | 改为按容量铺固定格位（4 列 × 5 行，每格 80×80），每格显示名称与本格数量，空格保留底色；无图标资源，暂用底色区分有无物品 | 已完成；P3 换图标只改 `InventorySlotView` |
| 属性事件缺少角色标识 | `HealthChangedEvent` / `ManaChangedEvent` 不带 OwnerId，多角色时订阅方无法区分是谁掉血 | **已补**：`CharacterStatsData.CharacterId` → `OwnerId`，资产填 `Player` / `Enemy` |
| `ItemRemovedEvent.RemaingAmount` 拼写错误 | 字段名与语义不符，读代码易误解 | 与存档字段定稿时一起改（需迁移） |
| `EventBus.Raise` 每次分配 `Delegate[]` | 高频事件（战斗伤害）会有 GC 压力 | P3 命中率测试后再优化 |
| 无 `[FormerlySerializedAs]` | 本周字段改名靠人工比对场景 YAML 确认零丢失；后续改名有丢引用风险 | 下次动核心字段时补 |
| 调试脚本未清理 | `StatsTest.cs`（会脚本化打死玩家）、`CharacterStatsTestUI.cs`、`HealthEventBusListener.cs` 仍在工程但未挂场景 | P3 接入战斗 UI 时统一清理 |

## 六、与计划的一处口径冲突（已裁定）

计划 Day 13 验收写「移除 3 个但只有 2 个时，一个都不删」；实际按 **「移除 10 个只有 5 个则全部移走，返回 5」** 实现，并在 `InventoryTest` 中固化为用例。

**理由**：背包移除的主要调用方是「使用消耗品」（固定请求 1 个）和「任务提交」（请求量由配置决定）。前者永远只请求 1，不会触发差异；后者若按「不足则全不动」会让玩家卡在「差一个交不了、又不知道差哪个」的状态。返回实际移除量 + 由调用方判断是否足够，比「原子全删」更容易向上层表达失败原因。

此差异已记录在此，下周若战斗的「消耗品批量使用」需要原子语义，再在调用层做「先 `Has` 再 `Remove`」，不改底层。

## 七、下周（P3 战斗）需要提前准备的接口

1. **`IDamageable.TakeDamage(in DamageInfo)`**：`DamageInfo` 至少含 `Source`（攻击者 ID）、`Amount`、`DamageType`；`in` 传参避免结构体拷贝。
2. **`StatModifier` 统一通道**：Buff、装备、叙事加成共用一套「基础值 + 加法层 + 乘法层」，`CharacterStats` 只暴露 `AddModifier/RemoveModifier`，禁止外部直接改 `Attack`。
3. ~~`HealthChangedEvent` 补 `OwnerId`~~ —— 已在收口时完成（`CharacterStatsData.CharacterId` → `OwnerId`），P3 直接用；注意同一份属性配置复用给多个敌人时 ID 相同，需在控制器加覆盖。
4. **`StateMachine<T>` 复用**：战斗回合流转（玩家行动 → 结算 → 敌方行动 → 检查胜负）直接复用它，不新写状态机。
5. **`EventBus.Raise` 的分配**：先测再优化，不在没有数据前引入对象池。

## 八、每日自检六问（本周结论）

- 代码能编译吗 —— 是（`Run All` 与 Play 均通过）
- Console 有红色报错吗 —— 无
- 当天验收项逐条走过吗 —— Day 8–14 已走；收口时补齐容量与跨格堆叠，计划 7.4 的 10 条边界用例全部落测并通过
- 订阅与退订成对了吗 —— 是（`EventBus` 有 `SubsystemRegistration` 清空；C# 事件成对退订）
- 改动过的 Inspector 引用还在吗 —— 是（字段改名后逐条比对场景 `fileID` 与 `m_Bits`）
- 提交信息写清楚了吗 —— 是（`type: 中文描述（W2Dxx）`）
