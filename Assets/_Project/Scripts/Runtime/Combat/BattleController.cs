using System.Collections.Generic;
using NarrativeEchoes.Core;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 战斗流程协调器。把状态机、行动顺序、伤害结算串成一条可执行的流程：
    /// 它不计算伤害、不扣 HP、不排序、不保存第二份属性，
    /// 也不会替 UI 决定「现在该显示什么」——那属于订阅事件的表现层。
    /// 纯 C# 类，Unity 侧由桥接组件驱动（Day 19 接输入）。
    /// </summary>
    public class BattleController
    {
        private readonly BattleStateMachine _stateMachine;

        public BattleState CurrentState => _stateMachine.CurrentState;

        /// <summary>当前行动单位。非行动阶段为 null。</summary>
        public BattleUnit CurrentUnit => _stateMachine.CurrentUnit;

        /// <summary>本轮行动顺序的只读视图。</summary>
        public IReadOnlyList<BattleUnit> TurnOrder => _stateMachine.TurnOrder;
        /// <summary>本场战斗的玩家名单 只读提供敌人目标选择。</summary>
        public IReadOnlyList<BattleUnit> PlayerUnits => _stateMachine.PlayerUnits;

        /// <summary>战斗是否已分出结果。终态下不再接受任何行动请求。</summary>
        public bool IsBattleOver =>
            CurrentState == BattleState.Victory ||
            CurrentState == BattleState.Defeat;

        public BattleController()
        {
            _stateMachine = new BattleStateMachine();
        }

        /// <summary>
        /// 开始一场战斗，并直接进入第一个行动者的回合。
        /// 返回 false 表示未能开始（队伍非法、重复开始），此时不发布任何事件。
        /// </summary>
        public bool StartBattle(
            IReadOnlyList<BattleUnit> playerUnits,
            IReadOnlyList<BattleUnit> enemyUnits)
        {
            if (!_stateMachine.StartBattle(playerUnits, enemyUnits))
            {
                return false;
            }

            // 开局时双方都至少有一名存活单位，行动顺序必然非空，
            // 因此这里不再为「推进失败」编造分支。
            _stateMachine.BeginNextTurn();

            EventBus.Raise(new BattleStartedEvent(
                _stateMachine.PlayerUnits.Count,
                _stateMachine.EnemyUnits.Count));
            return true;
        }

        /// <summary>
        /// 玩家普通攻击请求。只有「玩家回合」、且目标是敌方存活单位时才会执行。
        /// 任一校验不通过都返回 false，且不产生伤害、不推进回合。
        /// </summary>
        public bool RequestAttack(BattleUnit target)
        {
            return ExecuteBasicAttack(BattleState.PlayerTurn, target, false);
        }

        /// <summary>
        /// 敌人普通攻击请求。只有「敌人回合」、且目标是我方存活单位时才会执行。
        /// 与玩家攻击共用同一套校验与结算，仅「要求的回合」与「目标阵营」相反。
        /// </summary>
        public bool RequestEnemyAttack(BattleUnit target)
        {
            return ExecuteBasicAttack(BattleState.EnemyTurn, target, true);
        }

        /// <summary>
        /// 普通攻击的统一入口：回合归属、攻击者存活、目标存活、目标阵营依次校验，
        /// 全部通过才结算。失败路径不写任何字段，因此不需要回滚代码。
        /// </summary>
        /// <param name="requiredState">本次行动必须处于的回合状态。</param>
        /// <param name="target">被攻击的单位。</param>
        /// <param name="targetMustBePlayer">目标是否必须属于我方名单（否则必须属于敌方名单）。</param>
        private bool ExecuteBasicAttack(
            BattleState requiredState,
            BattleUnit target,
            bool targetMustBePlayer)
        {
            if (CurrentState != requiredState)
            {
                return false;
            }

            BattleUnit attacker = _stateMachine.CurrentUnit;
            if (attacker == null || !attacker.IsAlive)
            {
                return false;
            }

            if (target == null || !target.IsAlive)
            {
                return false;
            }

            // 阵营只认状态机保存的名单：既能排除「不在本场战斗中的单位」，
            // 也能排除误选本方单位。目标归属由名单唯一决定。
            IReadOnlyList<BattleUnit> expectedSide = targetMustBePlayer
                ? _stateMachine.PlayerUnits
                : _stateMachine.EnemyUnits;
            if (!ContainsUnit(expectedSide, target))
            {
                return false;
            }

            // 伤害公式、扣血下限、事件通知都在既有模块里，此处不重复实现
            CombatResolver.ApplyBasicAttack(attacker, target);

            // 击杀只在这里判一次：进入本方法时目标必然存活（上方已校验），
            // 因此「结算后已成死亡」等价于本次攻击造成的存活 → 死亡转移，
            // 一次击杀只发一次事件。玩家阵亡不发此事件，整场失败由 BattleEndedEvent 表达。
            if (!targetMustBePlayer && !target.IsAlive)
            {
                EventBus.Raise(new EnemyKilledEvent(target.UnitId, target.DisplayName));
            }

            // 一次攻击即一次行动：结算后立即推进
            EndCurrentTurn();
            return true;
        }
        /// <summary>
        /// 结束当前行动者的回合：判胜负，未分胜负则推进到下一个存活单位。
        /// 进入终态时发布 <see cref="BattleEndedEvent"/>；
        /// 终态后状态校验会挡住再次调用，因此同一场战斗只会发一次。
        /// </summary>
        public bool EndCurrentTurn()
        {
            if (!_stateMachine.CompleteCurrentTurn())
            {
                return false;
            }

            if (IsBattleOver)
            {
                EventBus.Raise(new BattleEndedEvent(
                    CurrentState == BattleState.Victory));
                return true;
            }

            _stateMachine.BeginNextTurn();
            return true;
        }

        /// <summary>
        /// 退出已结束的战斗，把状态推回 None，使同一实例可以再开一场。
        /// 只能从 Victory / Defeat 退出；参战名单与行动顺序会保留，供结算与战报读取。
        /// 重开前的状态恢复（满血、清 Buff）不在这里做，那是调用方与属性层的职责。
        /// </summary>
        public bool ExitBattle()
        {
            if (!_stateMachine.ExitBattle())
            {
                return false;
            }

            // 终态只是分出胜负，真正回到探索靠这次退出通知交互检测等系统恢复
            EventBus.Raise(new BattleExitedEvent());
            return true;
        }

        /// <summary>目标是否在给定名单中。用循环而非 LINQ：与项目内其他判定保持一致。</summary>
        private static bool ContainsUnit(
            IReadOnlyList<BattleUnit> units,
            BattleUnit target)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i] == target)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
