using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Combat.Tests
{
    /// <summary>
    /// BattleController 的流程测试：起点是合法队伍，终点是战斗结果事件。
    /// 断言只看结果（HP、状态、事件），不检查它内部怎么调状态机——
    /// 那些细节已由 BattleStateMachineTests 覆盖，重复断言只会让改实现时更难改。
    /// </summary>
    public class BattleControllerTests
    {
        private readonly List<CharacterStatsData> _created =
            new List<CharacterStatsData>();

        private BattleController _controller;

        private int _startedCount;
        private int _startedPlayers;
        private int _startedEnemies;
        private int _endedCount;
        private bool _lastIsVictory;
        private int _killedCount;
        private string _lastKilledId;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _startedCount = 0;
            _startedPlayers = 0;
            _startedEnemies = 0;
            _endedCount = 0;
            _lastIsVictory = false;
            _killedCount = 0;
            _lastKilledId = null;

            // 用方法引用而非 lambda：EventBus 要求可退订
            EventBus.Subscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Subscribe<BattleEndedEvent>(OnBattleEnded);
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);

            _controller = new BattleController();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Unsubscribe<BattleEndedEvent>(OnBattleEnded);
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.ClearAll();

            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            _startedCount++;
            _startedPlayers = evt.PlayerCount;
            _startedEnemies = evt.EnemyCount;
        }

        private void OnBattleEnded(BattleEndedEvent evt)
        {
            _endedCount++;
            _lastIsVictory = evt.IsVictory;
        }

        private void OnEnemyKilled(EnemyKilledEvent evt)
        {
            _killedCount++;
            _lastKilledId = evt.EnemyId;
        }

        /// <summary>按指定数值造一个满血单位，CharacterId 取 unitId 与真实用法一致。</summary>
        private BattleUnit MakeUnit(
            string unitId, int attack, int defense, int speed, int maxHP = 100)
        {
            CharacterStatsData data =
                ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_characterId").stringValue = unitId;
            serialized.FindProperty("_attack").intValue = attack;
            serialized.FindProperty("_defense").intValue = defense;
            serialized.FindProperty("_speed").intValue = speed;
            serialized.FindProperty("_maxHP").intValue = maxHP;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);

            return new BattleUnit(unitId, unitId, new CharacterStats(data));
        }

        private List<BattleUnit> Team(params BattleUnit[] units)
        {
            return new List<BattleUnit>(units);
        }

        [Test]
        public void StartBattle_ValidTeams_ReturnsTrueAndEntersPlayerTurn()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 20);

            bool started = _controller.StartBattle(
                Team(player),
                Team(MakeUnit("Enemy", 10, 10, 8)));

            Assert.IsTrue(started);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreSame(player, _controller.CurrentUnit);
        }

        [Test]
        public void StartBattle_EmptyTeam_ReturnsFalse()
        {
            bool started = _controller.StartBattle(
                Team(),
                Team(MakeUnit("Enemy", 10, 10, 8)));

            Assert.IsFalse(started);
            Assert.AreEqual(BattleState.None, _controller.CurrentState);
            Assert.AreEqual(0, _startedCount);
        }

        /// <summary>重复开始既不能重启战斗，也不能再发一次开始事件。</summary>
        [Test]
        public void StartBattle_SecondTime_ReturnsFalseAndKeepsRunning()
        {
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(MakeUnit("Enemy", 10, 10, 8)));

            bool startedAgain = _controller.StartBattle(
                Team(MakeUnit("Player2", 20, 10, 20)),
                Team(MakeUnit("Enemy2", 10, 10, 8)));

            Assert.IsFalse(startedAgain);
            Assert.AreEqual(1, _startedCount);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
        }

        [Test]
        public void StartBattle_RaisesStartedEventWithTeamCounts()
        {
            _controller.StartBattle(
                Team(MakeUnit("P1", 20, 10, 20), MakeUnit("P2", 18, 10, 12)),
                Team(MakeUnit("E1", 10, 10, 8)));

            Assert.AreEqual(1, _startedCount);
            Assert.AreEqual(2, _startedPlayers);
            Assert.AreEqual(1, _startedEnemies);
        }

        [Test]
        public void RequestAttack_OnPlayerTurn_ReducesEnemyHP()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));

            bool attacked = _controller.RequestAttack(enemy);

            Assert.IsTrue(attacked);
            // 攻击 20 - 防御 10 = 10
            Assert.AreEqual(90, enemy.Stats.CurrentHP);
        }

        /// <summary>一次请求只结算一次伤害：重复结算会让伤害翻倍而不易察觉。</summary>
        [Test]
        public void RequestAttack_AppliesDamageExactlyOnce()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));

            _controller.RequestAttack(enemy);

            Assert.AreEqual(10, enemy.Stats.MaxHP - enemy.Stats.CurrentHP);
        }

        [Test]
        public void RequestAttack_AdvancesToNextUnit()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));

            _controller.RequestAttack(enemy);

            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
        }

        [Test]
        public void RequestAttack_AgainstOwnTeam_ReturnsFalseAndKeepsHP()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 20);
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8);
            _controller.StartBattle(Team(player), Team(enemy));

            bool attacked = _controller.RequestAttack(player);

            Assert.IsFalse(attacked);
            Assert.AreEqual(100, player.Stats.CurrentHP);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
        }

        /// <summary>非参战单位不能当目标：阵营只认名单，不靠「不在我方」反推敌方。</summary>
        [Test]
        public void RequestAttack_AgainstUnrelatedUnit_ReturnsFalseAndKeepsHP()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 20);
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8);
            BattleUnit outsider = MakeUnit("Outsider", 10, 10, 8);
            _controller.StartBattle(Team(player), Team(enemy));

            bool attacked = _controller.RequestAttack(outsider);

            Assert.IsFalse(attacked);
            Assert.AreEqual(100, outsider.Stats.CurrentHP);
            Assert.AreEqual(100, enemy.Stats.CurrentHP);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreSame(player, _controller.CurrentUnit);
        }

        [Test]
        public void RequestAttack_AgainstDeadTarget_ReturnsFalse()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8);
            BattleUnit player = MakeUnit("Player", 20, 10, 20);
            _controller.StartBattle(Team(player), Team(enemy));
            enemy.Stats.TakeDamage(enemy.Stats.MaxHP);

            bool attacked = _controller.RequestAttack(enemy);

            Assert.IsFalse(attacked);
            // 尸体不会被再扣一次，行动权也仍留在玩家身上
            Assert.AreEqual(0, enemy.Stats.CurrentHP);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreSame(player, _controller.CurrentUnit);
        }

        [Test]
        public void RequestAttack_KillingAllEnemies_RaisesVictoryEvent()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8, maxHP: 1);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));

            _controller.RequestAttack(enemy);

            Assert.AreEqual(BattleState.Victory, _controller.CurrentState);
            Assert.IsTrue(_controller.IsBattleOver);
            Assert.AreEqual(1, _endedCount);
            Assert.IsTrue(_lastIsVictory);
        }

        [Test]
        public void RequestAttack_AfterBattleOver_ReturnsFalseAndDoesNotRaiseAgain()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8, maxHP: 1);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));
            _controller.RequestAttack(enemy);

            bool attacked = _controller.RequestAttack(enemy);

            Assert.IsFalse(attacked);
            Assert.AreEqual(1, _endedCount);
        }

        /// <summary>
        /// 失败判定发生在敌人回合结束时：玩家被打死后由 EndCurrentTurn 结算。
        /// 这条同时验证「事件只在进入终态时发一次」。
        /// </summary>
        [Test]
        public void EndCurrentTurn_AfterPlayerDied_RaisesDefeatEvent()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 20);
            BattleUnit enemy = MakeUnit("Enemy", 5, 0, 8);
            _controller.StartBattle(Team(player), Team(enemy));

            // 玩家攻击一次，回合推进到敌人
            _controller.RequestAttack(enemy);
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            player.Stats.TakeDamage(player.Stats.MaxHP);
            bool ended = _controller.EndCurrentTurn();

            Assert.IsTrue(ended);
            Assert.AreEqual(BattleState.Defeat, _controller.CurrentState);
            Assert.AreEqual(1, _endedCount);
            Assert.IsFalse(_lastIsVictory);
        }

        [Test]
        public void RequestAttack_WhenEnemyActsFirst_ReturnsFalse()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 20);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 8)),
                Team(enemy));
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            bool attacked = _controller.RequestAttack(enemy);

            Assert.IsFalse(attacked);
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
        }

        /// <summary>
        /// 敌人回合请求「攻击玩家」也被拒：回合归属先于目标合法性。
        /// 目标换成我方存活单位，排除「因为目标不合法才失败」的解释。
        /// </summary>
        [Test]
        public void RequestAttack_WhenEnemyTurn_AgainstPlayer_ReturnsFalseAndKeepsPlayerHP()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 8);
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 20);
            _controller.StartBattle(Team(player), Team(enemy));
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            bool attacked = _controller.RequestAttack(player);

            Assert.IsFalse(attacked);
            Assert.AreEqual(100, player.Stats.CurrentHP);
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
        }
        [Test]
        public void RequestEnemyAttack_OnEnemyTurn_ReducesPlayerHPAndAdvancesTurn()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 20);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 8);
            _controller.StartBattle(Team(player), Team(enemy));
            //玩家速度高 开局先行动
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            bool playerAttacked = _controller.RequestAttack(enemy);
            Assert.IsTrue(playerAttacked);
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
            //现在轮到敌人攻击玩家
            bool enemyAttacked = _controller.RequestEnemyAttack(player);
            Assert.IsTrue(enemyAttacked);
            Assert.AreEqual(95, player.Stats.CurrentHP);

            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreSame(player, _controller.CurrentUnit);
        }
        [Test]
        public void RequestEnemyAttack_AgainstUnrelatedUnit_ReturnsFalseAndKeepsHP()
        {
            BattleUnit player = MakeUnit("Player", 20, 10, 8);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 20);
            BattleUnit outsider = MakeUnit("Outsider", 10, 5, 5);
            _controller.StartBattle(Team(player), Team(enemy));
            //速度高 开局先行动
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            bool attacked = _controller.RequestEnemyAttack(outsider);
            Assert.IsFalse(attacked);
            Assert.AreEqual(100, outsider.Stats.CurrentHP);
            Assert.AreEqual(100, player.Stats.CurrentHP);

            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
        }

        [Test]
        public void RequestEnemyAttack_KillsPlayer_EntersDefeatAndRaisesBattleEndedEvent()
        {
            BattleUnit player = MakeUnit("Player", 
                attack:20,
                defense:0,
                speed:5,
                maxHP:5);
            BattleUnit enemy = MakeUnit("Enemy",
                attack: 10,
                defense: 0,
                speed: 20);
            _controller.StartBattle(Team(player), Team(enemy));
            //速度高 开局先行动
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            bool attacked = _controller.RequestEnemyAttack(player);
            Assert.IsTrue(attacked);
            //玩家HP应归零
            Assert.AreEqual(0, player.Stats.CurrentHP);
            Assert.IsFalse(player.IsAlive);

            //战斗进入失败
            Assert.AreEqual(BattleState.Defeat, _controller.CurrentState);
            Assert.IsTrue(_controller.IsBattleOver);
            //发布战斗结束事件 结果为失败
            Assert.AreEqual(1, _endedCount);
            Assert.IsFalse(_lastIsVictory);
        }
        [Test]
        public void RequestEnemyAttack_AgainstDeadPlayer_ReturnsFalseAndKeepsTurn()
        {
            BattleUnit player = MakeUnit("Player",
                attack: 20,
                defense: 0,
                speed: 5);
            BattleUnit enemy = MakeUnit("Enemy",
                attack: 10,
                defense: 0,
                speed: 20);
            _controller.StartBattle(Team(player), Team(enemy));
            //速度高 开局先行动
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            //模拟玩家在敌人行动前死亡
            player.Stats.TakeDamage(100);
            Assert.IsFalse(player.IsAlive);

            bool attacked = _controller.RequestEnemyAttack(player);
            Assert.IsFalse(attacked);
            //玩家HP应不变
            Assert.AreEqual(0, player.Stats.CurrentHP);

            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
            //非法攻击
            Assert.AreEqual(0, _endedCount);
        }

        /// <summary>终态退出把状态推回 None，列表保留供战报读取，但 CurrentUnit 已空。</summary>
        [Test]
        public void ExitBattle_AfterVictory_ReturnsTrueAndEntersNone()
        {
            BattleUnit player = MakeUnit("Player", 30, 10, 20);
            BattleUnit enemy = MakeUnit("Enemy", 5, 0, 8, maxHP: 10);
            _controller.StartBattle(Team(player), Team(enemy));
            _controller.RequestAttack(enemy);
            Assert.AreEqual(BattleState.Victory, _controller.CurrentState);

            bool exited = _controller.ExitBattle();

            Assert.IsTrue(exited);
            Assert.AreEqual(BattleState.None, _controller.CurrentState);
            Assert.IsNull(_controller.CurrentUnit);
            Assert.AreEqual(2, _controller.TurnOrder.Count);
        }

        /// <summary>战斗进行中退出没有业务定义（逃跑未设计），必须拒绝且不动状态。</summary>
        [Test]
        public void ExitBattle_DuringBattle_ReturnsFalseAndKeepsState()
        {
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(MakeUnit("Enemy", 10, 10, 8)));

            bool exited = _controller.ExitBattle();

            Assert.IsFalse(exited);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.IsNotNull(_controller.CurrentUnit);
        }

        /// <summary>重开按钮的实际路径：退出后同一实例能再开一场，且开始事件会再发一次。</summary>
        [Test]
        public void ExitBattle_ThenStartBattle_Succeeds()
        {
            BattleUnit firstEnemy = MakeUnit("Enemy", 5, 0, 8, maxHP: 10);
            _controller.StartBattle(
                Team(MakeUnit("Player", 30, 10, 20)),
                Team(firstEnemy));
            _controller.RequestAttack(firstEnemy);
            _controller.ExitBattle();

            bool restarted = _controller.StartBattle(
                Team(MakeUnit("Player", 30, 10, 20)),
                Team(MakeUnit("Enemy", 5, 0, 8, maxHP: 10)));

            Assert.IsTrue(restarted);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreEqual(2, _startedCount);
        }

        // ---------- 击杀事件：任务系统推进 KillEnemy 目标的唯一发布源 ----------

        /// <summary>敌人被一击打死：只发一次击杀事件，并带上稳定 ID 供任务匹配。</summary>
        [Test]
        public void RequestAttack_KillsEnemy_RaisesEnemyKilledEventOnce()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8, maxHP: 10);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));

            _controller.RequestAttack(enemy);

            Assert.IsFalse(enemy.IsAlive);
            Assert.AreEqual(1, _killedCount, "一次击杀只能发一次事件");
            Assert.AreEqual("Enemy", _lastKilledId, "必须携带稳定 ID，任务按它匹配");
        }

        /// <summary>未致死伤害不能发击杀事件，否则「击败 3 只」打三下就完成了。</summary>
        [Test]
        public void RequestAttack_NonLethalDamage_DoesNotRaiseEnemyKilledEvent()
        {
            BattleUnit enemy = MakeUnit("Enemy", 10, 10, 8, maxHP: 100);
            _controller.StartBattle(
                Team(MakeUnit("Player", 20, 10, 20)),
                Team(enemy));

            _controller.RequestAttack(enemy);

            Assert.IsTrue(enemy.IsAlive);
            Assert.AreEqual(0, _killedCount);
        }

        /// <summary>玩家被打死不发布击杀事件：那是失败，由 BattleEndedEvent 表达。</summary>
        [Test]
        public void RequestEnemyAttack_KillsPlayer_DoesNotRaiseEnemyKilledEvent()
        {
            BattleUnit player = MakeUnit("Player", 20, 0, 5, maxHP: 5);
            BattleUnit enemy = MakeUnit("Enemy", 10, 0, 20);
            _controller.StartBattle(Team(player), Team(enemy));

            _controller.RequestEnemyAttack(player);

            Assert.IsFalse(player.IsAlive);
            Assert.AreEqual(0, _killedCount, "玩家阵亡不是击杀敌人");
        }
    }
}
