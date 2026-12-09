using System.Collections.Generic;
using NarrativeEchoes.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Combat.Tests
{
    /// <summary>
    /// StartBattle 的输入校验与状态流转测试。
    /// 只验证「能否开始」与「开始后处于什么状态」，不涉及行动与伤害。
    /// 属性构造沿用 CombatResolverTests 的方式，另按需写入速度供排序使用。
    /// </summary>
    public class BattleStateMachineTests
    {
        private readonly List<CharacterStatsData> _created =
            new List<CharacterStatsData>();

        private BattleStateMachine _battle;

        [SetUp]
        public void SetUp()
        {
            _battle = new BattleStateMachine();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        /// <summary>
        /// 按指定速度造一个满血单位。CharacterStats 在构造时读取配置，
        /// 因此每单位都要独立一份 CharacterStatsData。
        /// </summary>
        private BattleUnit MakeUnit(string unitId, int speed, int maxHP = 100)
        {
            CharacterStatsData data =
                ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(data);
            // 填 ID 避免 OnValidate 警告；取 unitId 与真实用法一致
            serialized.FindProperty("_characterId").stringValue = unitId;
            serialized.FindProperty("_speed").intValue = speed;
            serialized.FindProperty("_maxHP").intValue = maxHP;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);

            return new BattleUnit(unitId, unitId, new CharacterStats(data));
        }

        /// <summary>造一个已阵亡的单位：扣光生命上限，IsAlive 随之为 false。</summary>
        private BattleUnit MakeDeadUnit(string unitId, int speed)
        {
            BattleUnit unit = MakeUnit(unitId, speed);
            unit.Stats.TakeDamage(unit.Stats.MaxHP);
            return unit;
        }

        private List<BattleUnit> Team(params BattleUnit[] units)
        {
            return new List<BattleUnit>(units);
        }

        /// <summary>
        /// 把一场战斗推进到胜利：玩家先手，并在自己回合内打死敌人。
        /// 速度差保证玩家在第一位，避免用例依赖队列具体排序细节。
        /// </summary>
        private void PlayToVictory(BattleUnit player, BattleUnit enemy)
        {
            _battle.StartBattle(Team(player), Team(enemy));
            _battle.BeginNextTurn();
            enemy.Stats.TakeDamage(enemy.Stats.MaxHP);
            _battle.CompleteCurrentTurn();
        }

        /// <summary>把一场战斗推进到失败：玩家先手，但在自己回合内被打死。</summary>
        private void PlayToDefeat(BattleUnit player, BattleUnit enemy)
        {
            _battle.StartBattle(Team(player), Team(enemy));
            _battle.BeginNextTurn();
            player.Stats.TakeDamage(player.Stats.MaxHP);
            _battle.CompleteCurrentTurn();
        }

        [Test]
        public void StartBattle_ValidTeams_ReturnsTrue()
        {
            bool started = _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsTrue(started);
        }

        [Test]
        public void StartBattle_FromNone_ChangesToTurnStarting()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
        }

        /// <summary>拒绝 null 引用时，状态机必须停在 None，不能进入半开始状态。</summary>
        [Test]
        public void StartBattle_NullPlayerTeam_ReturnsFalse()
        {
            bool started = _battle.StartBattle(
                null,
                Team(MakeUnit("Enemy", 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        [Test]
        public void StartBattle_EmptyPlayerTeam_ReturnsFalse()
        {
            bool started = _battle.StartBattle(
                Team(),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        [Test]
        public void StartBattle_EmptyEnemyTeam_ReturnsFalse()
        {
            bool started = _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team());

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>队伍里混入 null 元素时整体拒绝，而不是跳过该元素继续。</summary>
        [Test]
        public void StartBattle_NullUnit_ReturnsFalse()
        {
            bool started = _battle.StartBattle(
                Team(MakeUnit("Player", 10), null),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        [Test]
        public void StartBattle_DeadPlayerTeam_ReturnsFalse()
        {
            bool started = _battle.StartBattle(
                Team(MakeDeadUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        [Test]
        public void StartBattle_DeadEnemyTeam_ReturnsFalse()
        {
            bool started = _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeDeadUnit("Enemy", 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>战斗已经进入 TurnStarting 后不允许再次开始，避免覆盖进行中的顺序。</summary>
        [Test]
        public void StartBattle_AlreadyStarted_ReturnsFalse()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            bool startedAgain = _battle.StartBattle(
                Team(MakeUnit("Player2", 99)),
                Team(MakeUnit("Enemy2", 99)));

            Assert.IsFalse(startedAgain);
            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
        }

        /// <summary>
        /// 校验失败不应留下脏状态：先被拒一次，再用合法队伍开始必须成功。
        /// 若失败路径污染了内部列表或状态，这里会暴露出来。
        /// </summary>
        [Test]
        public void StartBattle_FailureDoesNotBlockLaterStart()
        {
            _battle.StartBattle(Team(), Team(MakeUnit("Enemy", 8)));
            Assert.AreEqual(BattleState.None, _battle.CurrentState);

            bool started = _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsTrue(started);
            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
        }

        /// <summary>
        /// 行动顺序覆盖全部存活单位，并按速度从高到低排列。
        /// 用 AreSame 而非 AreEqual：比较的是同一实例，避免将来重写 Equals 造成假通过。
        /// </summary>
        [Test]
        public void TurnOrder_SortsAllAliveUnitsBySpeedDescending()
        {
            BattleUnit player = MakeUnit("Player", 10);
            BattleUnit fastEnemy = MakeUnit("FastEnemy", 14);
            BattleUnit slowEnemy = MakeUnit("SlowEnemy", 6);

            _battle.StartBattle(Team(player), Team(fastEnemy, slowEnemy));

            IReadOnlyList<BattleUnit> order = _battle.TurnOrder;
            Assert.AreEqual(3, order.Count);
            Assert.AreSame(fastEnemy, order[0]);
            Assert.AreSame(player, order[1]);
            Assert.AreSame(slowEnemy, order[2]);
        }

        /// <summary>已阵亡单位不进入行动顺序，即使它的速度最高。</summary>
        [Test]
        public void TurnOrder_ExcludesDeadUnits()
        {
            BattleUnit player = MakeUnit("Player", 10);
            BattleUnit deadEnemy = MakeDeadUnit("DeadEnemy", 99);
            BattleUnit aliveEnemy = MakeUnit("AliveEnemy", 8);

            _battle.StartBattle(Team(player), Team(deadEnemy, aliveEnemy));

            IReadOnlyList<BattleUnit> order = _battle.TurnOrder;
            Assert.AreEqual(2, order.Count);
            CollectionAssert.DoesNotContain(order, deadEnemy);
            Assert.AreSame(player, order[0]);
            Assert.AreSame(aliveEnemy, order[1]);
        }

        /// <summary>
        /// 开始之后调用方清空自己传入的列表，战斗内部的参战单位与行动顺序都不能受影响。
        /// </summary>
        [Test]
        public void TurnOrder_IsIsolatedFromCallerLists()
        {
            BattleUnit player = MakeUnit("Player", 10);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            List<BattleUnit> players = Team(player);
            List<BattleUnit> enemies = Team(enemy);

            _battle.StartBattle(players, enemies);
            players.Clear();
            enemies.Clear();

            IReadOnlyList<BattleUnit> order = _battle.TurnOrder;
            Assert.AreEqual(2, order.Count);
            Assert.AreSame(player, order[0]);
            Assert.AreSame(enemy, order[1]);
        }

        /// <summary>第一次推进应取到行动顺序的第 0 位，即速度最高的单位。</summary>
        [Test]
        public void BeginNextTurn_SelectsFastestUnitFirst()
        {
            BattleUnit player = MakeUnit("Player", 10);
            BattleUnit fastEnemy = MakeUnit("FastEnemy", 14);
            BattleUnit slowEnemy = MakeUnit("SlowEnemy", 6);
            _battle.StartBattle(Team(player), Team(fastEnemy, slowEnemy));

            bool began = _battle.BeginNextTurn();

            Assert.IsTrue(began);
            Assert.AreSame(fastEnemy, _battle.CurrentUnit);
        }

        /// <summary>轮到敌人时进入 EnemyTurn。阵营靠两份名单判定，不依赖 BattleUnit 字段。</summary>
        [Test]
        public void BeginNextTurn_EnemyUnit_EntersEnemyTurn()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 8)),
                Team(MakeUnit("Enemy", 14)));

            _battle.BeginNextTurn();

            Assert.AreEqual(BattleState.EnemyTurn, _battle.CurrentState);
        }

        [Test]
        public void BeginNextTurn_PlayerUnit_EntersPlayerTurn()
        {
            BattleUnit player = MakeUnit("Player", 20);
            _battle.StartBattle(Team(player), Team(MakeUnit("Enemy", 8)));

            _battle.BeginNextTurn();

            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
            Assert.AreSame(player, _battle.CurrentUnit);
        }

        /// <summary>战斗尚未开始就调用，必须被状态校验挡住，且不读取空队列。</summary>
        [Test]
        public void BeginNextTurn_BeforeStartBattle_ReturnsFalse()
        {
            Assert.IsFalse(_battle.BeginNextTurn());
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
            Assert.IsNull(_battle.CurrentUnit);
        }

        /// <summary>
        /// 队列在开场排定，之后不重排；此时若排头单位阵亡，推进必须跳过它。
        /// 这是「固定循环 + 运行时跳过已死」两条规则的共同验证。
        /// </summary>
        [Test]
        public void BeginNextTurn_SkipsUnitThatDiedAfterStart()
        {
            BattleUnit player = MakeUnit("Player", 10);
            BattleUnit deadEnemy = MakeUnit("DeadEnemy", 20);
            _battle.StartBattle(Team(player), Team(deadEnemy, MakeUnit("SlowEnemy", 6)));

            // 开场后速度最高的敌人阵亡，它仍留在队列里但不能再行动
            deadEnemy.Stats.TakeDamage(deadEnemy.Stats.MaxHP);

            bool began = _battle.BeginNextTurn();

            Assert.IsTrue(began);
            Assert.AreSame(player, _battle.CurrentUnit);
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
        }

        /// <summary>全员阵亡时不能死循环，绕满一圈后返回 false 并清空行动者。</summary>
        [Test]
        public void BeginNextTurn_AllUnitsDead_ReturnsFalse()
        {
            BattleUnit player = MakeUnit("Player", 10);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            _battle.StartBattle(Team(player), Team(enemy));

            player.Stats.TakeDamage(player.Stats.MaxHP);
            enemy.Stats.TakeDamage(enemy.Stats.MaxHP);

            Assert.IsFalse(_battle.BeginNextTurn());
            Assert.IsNull(_battle.CurrentUnit);
            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
        }

        /// <summary>已经进入某个回合后不能重复取行动者，必须等回到 TurnStarting。</summary>
        [Test]
        public void BeginNextTurn_AfterTurnStarted_ReturnsFalse()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));
            _battle.BeginNextTurn();

            Assert.IsFalse(_battle.BeginNextTurn());
        }

        [Test]
        public void CompleteCurrentTurn_BeforeBattle_ReturnsFalse()
        {
            Assert.IsFalse(_battle.CompleteCurrentTurn());
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>还没选出行动者就结算，属于流程错误，必须拒绝且不改状态。</summary>
        [Test]
        public void CompleteCurrentTurn_FromTurnStarting_ReturnsFalse()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsFalse(_battle.CompleteCurrentTurn());
            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
        }

        [Test]
        public void CompleteCurrentTurn_FromPlayerTurn_ReturnsTrue()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 20)),
                Team(MakeUnit("Enemy", 8)));
            _battle.BeginNextTurn();
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);

            Assert.IsTrue(_battle.CompleteCurrentTurn());
        }

        [Test]
        public void CompleteCurrentTurn_FromEnemyTurn_ReturnsTrue()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 8)),
                Team(MakeUnit("Enemy", 20)));
            _battle.BeginNextTurn();
            Assert.AreEqual(BattleState.EnemyTurn, _battle.CurrentState);

            Assert.IsTrue(_battle.CompleteCurrentTurn());
        }

        [Test]
        public void CompleteCurrentTurn_BattleContinues_EntersTurnStarting()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 20)),
                Team(MakeUnit("Enemy", 8)));
            _battle.BeginNextTurn();

            _battle.CompleteCurrentTurn();

            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
        }

        [Test]
        public void CompleteCurrentTurn_AllEnemiesDead_EntersVictory()
        {
            BattleUnit player = MakeUnit("Player", 20);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            _battle.StartBattle(Team(player), Team(enemy));
            _battle.BeginNextTurn();

            // 模拟玩家在这次行动中把敌人打死
            enemy.Stats.TakeDamage(enemy.Stats.MaxHP);

            _battle.CompleteCurrentTurn();

            Assert.AreEqual(BattleState.Victory, _battle.CurrentState);
        }

        [Test]
        public void CompleteCurrentTurn_AllPlayersDead_EntersDefeat()
        {
            BattleUnit player = MakeUnit("Player", 20);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            _battle.StartBattle(Team(player), Team(enemy));
            _battle.BeginNextTurn();

            // 模拟玩家在这次行动中被反伤打死
            player.Stats.TakeDamage(player.Stats.MaxHP);

            _battle.CompleteCurrentTurn();

            Assert.AreEqual(BattleState.Defeat, _battle.CurrentState);
        }

        /// <summary>
        /// 双方同时全灭时判玩家失败，而不是胜利：结算里先判玩家阵营。
        /// 单次普通攻击不会出现这种局面，但后续范围技能会，所以把这个约定固定下来。
        /// </summary>
        [Test]
        public void CompleteCurrentTurn_BothTeamsDead_EntersDefeat()
        {
            BattleUnit player = MakeUnit("Player", 20);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            _battle.StartBattle(Team(player), Team(enemy));
            _battle.BeginNextTurn();

            player.Stats.TakeDamage(player.Stats.MaxHP);
            enemy.Stats.TakeDamage(enemy.Stats.MaxHP);

            _battle.CompleteCurrentTurn();

            Assert.AreEqual(BattleState.Defeat, _battle.CurrentState);
        }

        [Test]
        public void CompleteCurrentTurn_ClearsCurrentUnit()
        {
            _battle.StartBattle(
                Team(MakeUnit("Player", 20)),
                Team(MakeUnit("Enemy", 8)));
            _battle.BeginNextTurn();
            // 先确认确实存在行动者，否则后面的断言可能空跑通过
            Assert.IsNotNull(_battle.CurrentUnit);

            _battle.CompleteCurrentTurn();

            Assert.IsNull(_battle.CurrentUnit);
        }

        /// <summary>
        /// 结算回到 TurnStarting 后，下一次推进必须接着队列往下走，而不是重头开始。
        /// 这条把 BeginNextTurn 与 CompleteCurrentTurn 串成真正的回合循环。
        /// </summary>
        [Test]
        public void CompleteCurrentTurn_ThenBeginNextTurn_AdvancesToNextUnit()
        {
            BattleUnit player = MakeUnit("Player", 20);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            _battle.StartBattle(Team(player), Team(enemy));

            _battle.BeginNextTurn();
            Assert.AreSame(player, _battle.CurrentUnit);

            _battle.CompleteCurrentTurn();
            _battle.BeginNextTurn();

            Assert.AreSame(enemy, _battle.CurrentUnit);
            Assert.AreEqual(BattleState.EnemyTurn, _battle.CurrentState);
        }

        /// <summary>
        /// 两个不同实例共用同一个 UnitId：行动顺序里会出现两个「Enemy」，
        /// 阵营判定与日志、UI 都无法区分，必须拒绝。
        /// </summary>
        [Test]
        public void StartBattle_DuplicateUnitIdAcrossTeams_ReturnsFalse()
        {
            BattleUnit playerSide = MakeUnit("Shared", 10);
            BattleUnit enemySide = MakeUnit("Shared", 8);

            bool started = _battle.StartBattle(
                Team(playerSide),
                Team(enemySide));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>
        /// 同一实例同时出现在两个阵营：用引用相等来判断，不能只看 UnitId。
        /// </summary>
        [Test]
        public void StartBattle_SameUnitInBothTeams_ReturnsFalse()
        {
            BattleUnit shared = MakeUnit("Enemy", 10);

            bool started = _battle.StartBattle(
                Team(shared),
                Team(shared));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>同一阵营内部重复加入同一个单位，同样非法。</summary>
        [Test]
        public void StartBattle_DuplicateUnitIdWithinTeam_ReturnsFalse()
        {
            BattleUnit first = MakeUnit("Unit", 10);
            BattleUnit second = MakeUnit("Unit", 8);

            bool started = _battle.StartBattle(
                Team(first, second),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>
        /// 被重复校验拒绝后不得留下脏状态：行动顺序为空，
        /// 且换成合法队伍仍能正常开始。
        /// </summary>
        [Test]
        public void StartBattle_DuplicateUnit_LeavesStateUntouched()
        {
            _battle.StartBattle(
                Team(MakeUnit("Shared", 10)),
                Team(MakeUnit("Shared", 8)));

            Assert.AreEqual(0, _battle.TurnOrder.Count);

            bool restarted = _battle.StartBattle(
                Team(MakeUnit("Player", 10)),
                Team(MakeUnit("Enemy", 8)));

            Assert.IsTrue(restarted);
            Assert.AreEqual(2, _battle.TurnOrder.Count);
        }

        [Test]
        public void ExitBattle_FromVictory_ReturnsTrueAndEntersNone()
        {
            PlayToVictory(MakeUnit("Player", 20), MakeUnit("Enemy", 8));
            Assert.AreEqual(BattleState.Victory, _battle.CurrentState);

            Assert.IsTrue(_battle.ExitBattle());
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        [Test]
        public void ExitBattle_FromDefeat_ReturnsTrueAndEntersNone()
        {
            PlayToDefeat(MakeUnit("Player", 20), MakeUnit("Enemy", 8));
            Assert.AreEqual(BattleState.Defeat, _battle.CurrentState);

            Assert.IsTrue(_battle.ExitBattle());
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>
        /// 三个列表是刻意保留的：退出后战报类界面仍要能读到参战单位与行动顺序。
        /// 这里连顺序一起断言，避免「保留」被实现成「保留但清空」。
        /// </summary>
        [Test]
        public void ExitBattle_KeepsUnitListsAndTurnOrder()
        {
            BattleUnit player = MakeUnit("Player", 20);
            BattleUnit enemy = MakeUnit("Enemy", 8);
            PlayToVictory(player, enemy);

            _battle.ExitBattle();

            Assert.AreEqual(2, _battle.TurnOrder.Count);
            Assert.AreSame(player, _battle.TurnOrder[0]);
            Assert.AreSame(enemy, _battle.TurnOrder[1]);
        }

        /// <summary>中途退出（逃跑）尚未定义，不能被当成正常退出而把战斗弄成半死状态。</summary>
        [Test]
        public void ExitBattle_DuringPlayerTurn_ReturnsFalseAndKeepsState()
        {
            BattleUnit player = MakeUnit("Player", 20);
            _battle.StartBattle(Team(player), Team(MakeUnit("Enemy", 8)));
            _battle.BeginNextTurn();
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);

            Assert.IsFalse(_battle.ExitBattle());
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
            Assert.AreSame(player, _battle.CurrentUnit);
        }

        [Test]
        public void ExitBattle_WithoutBattle_ReturnsFalse()
        {
            Assert.AreEqual(BattleState.None, _battle.CurrentState);

            Assert.IsFalse(_battle.ExitBattle());
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>重复退出：第二次已在 None，没有可退出的战斗，必须返回 false。</summary>
        [Test]
        public void ExitBattle_Twice_SecondCallReturnsFalse()
        {
            PlayToVictory(MakeUnit("Player", 20), MakeUnit("Enemy", 8));

            Assert.IsTrue(_battle.ExitBattle());
            Assert.IsFalse(_battle.ExitBattle());
            Assert.AreEqual(BattleState.None, _battle.CurrentState);
        }

        /// <summary>退出后必须能直接开下一场：这是 Day 18 BattleController 串多场战斗的前提。</summary>
        [Test]
        public void ExitBattle_ThenStartBattle_Succeeds()
        {
            PlayToVictory(MakeUnit("Player", 20), MakeUnit("Enemy", 8));
            _battle.ExitBattle();

            bool restarted = _battle.StartBattle(
                Team(MakeUnit("Player2", 10)),
                Team(MakeUnit("Enemy2", 8)));

            Assert.IsTrue(restarted);
            Assert.AreEqual(BattleState.TurnStarting, _battle.CurrentState);
            Assert.AreEqual(2, _battle.TurnOrder.Count);
        }
    }
}
