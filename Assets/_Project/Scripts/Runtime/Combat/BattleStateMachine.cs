using System;
using System.Collections.Generic;
using NarrativeEchoes.Core;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 战斗流程管理器。
    /// 负责管理战斗状态、参战单位和行动顺序。
    /// </summary>
    public class BattleStateMachine
    {
        private readonly StateMachine<BattleState> _stateMachine;
        private readonly List<BattleUnit> _playerUnits;
        private readonly List<BattleUnit> _enemyUnits;
        private List<BattleUnit> _turnOrder;
        private int _turnIndex;

        public BattleState CurrentState => _stateMachine.CurrentState;
        public BattleUnit CurrentUnit { get; private set; }

        /// <summary>
        /// 本轮行动顺序的只读视图：按速度从高到低排列，不含死亡单位。
        /// 队列在 StartBattle 时排定一次，之后按固定循环推进；供 UI 与敌人 AI 读取。
        /// </summary>
        public IReadOnlyList<BattleUnit> TurnOrder => _turnOrder;

        /// <summary>
        /// 玩家队伍只读视图。供上层的流程协调器判定阵营，
        /// 不提供增删入口——名单只能由 StartBattle 建立。
        /// </summary>
        public IReadOnlyList<BattleUnit> PlayerUnits => _playerUnits;

        /// <summary>敌方队伍只读视图，用途同 <see cref="PlayerUnits"/>。</summary>
        public IReadOnlyList<BattleUnit> EnemyUnits => _enemyUnits;

        public BattleStateMachine()
        {
            _stateMachine = new StateMachine<BattleState>();
            _playerUnits = new List<BattleUnit>();
            _enemyUnits = new List<BattleUnit>();
            _turnOrder = new List<BattleUnit>();
            // -1 表示还没有任何单位行动过，与 StartBattle 成功后的取值保持一致；
            // 若留默认值 0，会在尚未开始时指向一个空队列的「第 0 位」。
            _turnIndex = -1;
            _stateMachine.Initialize(BattleState.None);
        }

        /// <summary>
        /// 开始战斗并建立本轮行动顺序。
        /// 返回 false 表示战斗未能开始；此时本对象的状态与内部数据保持调用前的样子。
        /// 本方法只做准备：复制参战单位、生成顺序、推进状态，不执行任何攻击。
        /// </summary>
        public bool StartBattle(
            IReadOnlyList<BattleUnit> playerUnits,
            IReadOnlyList<BattleUnit> enemyUnits)
        {
            // 1. 只能从 None 状态开始战斗
            if (CurrentState != BattleState.None)
            {
                return false;
            }

            // 2. 检查队伍是否为 null 引用或空集合
            if (playerUnits == null || enemyUnits == null ||
                playerUnits.Count == 0 || enemyUnits.Count == 0)
            {
                return false;
            }

            // 3. 检查是否存在 null 单位
            if (ContainsNull(playerUnits) || ContainsNull(enemyUnits))
            {
                return false;
            }

            // 4. 单位身份必须唯一：同一单位不能出现两次，任意两个单位不能共用 UnitId。
            //    跨阵营重复的同一实例其 UnitId 必然相同，因此也被这一步拦住。
            //    同样放在写入字段之前，失败路径无需清理。
            if (HasDuplicateUnit(playerUnits, enemyUnits))
            {
                return false;
            }

            // 5. 双方都必须至少有一个存活单位。
            // 这一步刻意放在写入字段之前：所有拒绝条件先判完，
            // 失败路径就不会碰自身状态，也就不需要任何清理代码。
            if (!HasAliveUnit(playerUnits) || !HasAliveUnit(enemyUnits))
            {
                return false;
            }

            // 6. 复制参战单位，避免外部之后 Clear 传入列表影响正在进行的战斗
            List<BattleUnit> newPlayerUnits =
                new List<BattleUnit>(playerUnits.Count);
            newPlayerUnits.AddRange(playerUnits);
            List<BattleUnit> newEnemyUnits =
                new List<BattleUnit>(enemyUnits.Count);
            newEnemyUnits.AddRange(enemyUnits);

            // 7. 合并双方单位
            List<BattleUnit> allUnits =
                new List<BattleUnit>(newPlayerUnits.Count + newEnemyUnits.Count);
            allUnits.AddRange(newPlayerUnits);
            allUnits.AddRange(newEnemyUnits);

            // 8. 生成速度排序。排序规则归 TurnOrderService，此处不重复实现；
            //    该方法内部已过滤死亡单位，返回值是新列表。
            List<BattleUnit> newTurnOrder = TurnOrderService.BuildOrder(allUnits);

            // 9. 全部校验与计算通过后，才提交到自身字段
            _playerUnits.Clear();
            _playerUnits.AddRange(newPlayerUnits);
            _enemyUnits.Clear();
            _enemyUnits.AddRange(newEnemyUnits);
            _turnOrder = newTurnOrder;

            // 10. 初始化行动索引：-1 表示还没有任何单位行动过，下一步从 -1 推进到 0
            _turnIndex = -1;
            CurrentUnit = null;

            // 11. 推进战斗状态
            _stateMachine.ChangeState(BattleState.Initializing);
            _stateMachine.ChangeState(BattleState.TurnStarting);
            return true;
        }

        /// <summary>
        /// 从行动顺序中取出下一个可行动的单位，并进入对应的回合状态。
        /// 队列在 StartBattle 时排定一次，之后固定循环：走到末尾后回到 0。
        /// 已死亡的单位会被跳过；绕队列一整圈仍无存活单位时返回 false。
        /// 返回 false 时状态保持 TurnStarting 不变，CurrentUnit 置空。
        /// </summary>
        public bool BeginNextTurn()
        {
            // 只有「准备开始回合」的状态才允许选择行动者。
            // 这既是流程约束，也防止在 None 等状态下误调导致越界读取空队列。
            if (CurrentState != BattleState.TurnStarting)
            {
                return false;
            }

            if (_turnOrder.Count == 0)
            {
                return false;
            }

            // 最多走满一圈：既实现固定循环，又保证全员阵亡时不会死循环
            for (int step = 0; step < _turnOrder.Count; step++)
            {
                _turnIndex = (_turnIndex + 1) % _turnOrder.Count;

                BattleUnit candidate = _turnOrder[_turnIndex];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                CurrentUnit = candidate;
                // 阵营靠两份名单判定，BattleUnit 不新增阵营字段
                _stateMachine.ChangeState(
                    _playerUnits.Contains(candidate)
                        ? BattleState.PlayerTurn
                        : BattleState.EnemyTurn);
                return true;
            }

            // 队列里已无存活单位，把行动者清空，等胜负判定接管
            CurrentUnit = null;
            return false;
        }

        /// <summary>
        /// 当前行动完成后进行结算。
        /// 根据双方剩余存活单位判断胜负；若战斗未结束，则进入下一轮准备状态。
        /// </summary>
        /// <returns>成功完成结算返回 true；当前不处于玩家或敌人行动阶段时返回 false。</returns>
        public bool CompleteCurrentTurn()
        {
            // 只有玩家或敌人的行动阶段允许结束回合
            if (CurrentState != BattleState.PlayerTurn &&
                CurrentState != BattleState.EnemyTurn)
            {
                return false;
            }

            // 进入结算阶段
            _stateMachine.ChangeState(BattleState.Resolving);

            bool hasAlivePlayer = HasAliveUnit(_playerUnits);
            bool hasAliveEnemy = HasAliveUnit(_enemyUnits);

            // 清除当前行动者
            CurrentUnit = null;

            // 玩家队伍全灭，判定失败。
            // 顺序上先判玩家：双方同时全灭时算玩家失败，避免「同归于尽」被判成胜利。
            if (!hasAlivePlayer)
            {
                _stateMachine.ChangeState(BattleState.Defeat);
                return true;
            }

            // 敌人队伍全灭，判定胜利
            if (!hasAliveEnemy)
            {
                _stateMachine.ChangeState(BattleState.Victory);
                return true;
            }

            // 双方仍有存活单位，准备选择下一位行动者
            _stateMachine.ChangeState(BattleState.TurnStarting);
            return true;
        }

        /// <summary>
        /// 退出战斗，回到不在战斗中的常态。
        /// 只回收状态：参战名单与行动顺序按约定保留，
        /// 让结算界面、战报与调试面板在退出后仍能读到这场战斗发生过什么。
        /// 仅允许从终态退出；中途退出（逃跑）尚无业务定义，因此一律拒绝。
        /// </summary>
        /// <returns>成功退出返回 true；当前不处于胜利或失败状态时返回 false，且状态不变。</returns>
        public bool ExitBattle()
        {
            if (CurrentState != BattleState.Victory &&
                CurrentState != BattleState.Defeat)
            {
                return false;
            }

            // 终态时 CurrentUnit 已在 CompleteCurrentTurn 中置空；
            // _turnIndex 不必复位，下一次 StartBattle 的第 10 步会重新置为 -1。
            _stateMachine.ChangeState(BattleState.None);
            return true;
        }

        /// <summary>队伍中是否存在 null 元素。</summary>
        private static bool ContainsNull(IReadOnlyList<BattleUnit> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] == null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 参战名单内是否存在重复单位：同一实例被加入两次，或两个单位共用同一个 UnitId。
        /// 两种情况的后果一样——行动顺序与阵营判定都会失去唯一性
        /// （同一 UnitId 将无法区分属于玩家还是敌人），因此统一视为非法输入。
        /// 同一实例的 UnitId 恒定，所以实例重复也必然被 ID 检查捕获；
        /// 仍单独判实例，是为了将来 UnitId 变成可变字段时这条契约依旧成立。
        /// 调用方须先排除 null 元素。
        /// </summary>
        private static bool HasDuplicateUnit(
            IReadOnlyList<BattleUnit> playerUnits,
            IReadOnlyList<BattleUnit> enemyUnits)
        {
            HashSet<BattleUnit> seenUnits = new HashSet<BattleUnit>();
            HashSet<string> seenIds = new HashSet<string>();

            // 两份名单共用同一组集合，跨阵营重复因此能被发现
            return ContainsDuplicate(playerUnits, seenUnits, seenIds)
                || ContainsDuplicate(enemyUnits, seenUnits, seenIds);
        }

        /// <summary>逐个登记单位，任一次登记失败即说明重复。</summary>
        private static bool ContainsDuplicate(
            IReadOnlyList<BattleUnit> units,
            HashSet<BattleUnit> seenUnits,
            HashSet<string> seenIds)
        {
            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit unit = units[i];

                // HashSet 对未重写 Equals 的类按引用比较，正好对应「同一实例」
                if (!seenUnits.Add(unit))
                {
                    return true;
                }

                if (!seenIds.Add(unit.UnitId))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>队伍中是否存在至少一个存活单位。</summary>
        private static bool HasAliveUnit(IReadOnlyList<BattleUnit> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlive)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
