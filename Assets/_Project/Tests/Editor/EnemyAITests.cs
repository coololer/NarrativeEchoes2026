using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Combat.Tests
{
    public class EnemyAITests
    {
        private readonly List<CharacterStatsData> _createdAssets = new List<CharacterStatsData>();

        private BattleController _controller;
        private EnemyAI _enemyAI;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _controller = new BattleController();
            _enemyAI = new EnemyAI(_controller);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();

            foreach (var asset in _createdAssets)
            {
                if (asset != null)
                {
                    Object.DestroyImmediate(asset);
                }
            }

            _createdAssets.Clear();
        }

        /// <summary>
        /// 创建测试用的满血战斗单位。
        /// </summary>
        private BattleUnit MakeUnit(string unitId, int attack, int defense, int speed, int maxHP = 100)
        {
            CharacterStatsData data = ScriptableObject.CreateInstance<CharacterStatsData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_characterId").stringValue = unitId;
            serialized.FindProperty("_attack").intValue = attack;
            serialized.FindProperty("_defense").intValue = defense;
            serialized.FindProperty("_speed").intValue = speed;
            serialized.FindProperty("_maxHP").intValue = maxHP;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdAssets.Add(data);

            return new BattleUnit(unitId, unitId, new CharacterStats(data));
        }

        private List<BattleUnit> Team(params BattleUnit[] units)
        {
            return new List<BattleUnit>(units);
        }

        [Test]
        public void ExecuteTurn_OnPlayerTurn_ReturnsFalseAndDoesNothing()
        {
            // Arrange
            BattleUnit player = MakeUnit("Player", 20, 10, 20);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 8);

            _controller.StartBattle(Team(player), Team(enemy));

            int playerHPBefore = player.Stats.CurrentHP;
            int enemyHPBefore = enemy.Stats.CurrentHP;

            // Act
            bool executed = _enemyAI.ExecuteTurn();

            // Assert
            Assert.IsFalse(executed);
            Assert.AreEqual(playerHPBefore, player.Stats.CurrentHP);
            Assert.AreEqual(enemyHPBefore, enemy.Stats.CurrentHP);
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreSame(player, _controller.CurrentUnit);
        }
        [Test]
        public void ExecuteTurn_OnEnemyTurn_AttacksPlayerAndAdvancesTurn()
        {
            // Arrange
            BattleUnit player = MakeUnit("Player", 20, 10, 8);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 20);

            _controller.StartBattle(Team(player), Team(enemy));

            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            // Act
            bool executed = _enemyAI.ExecuteTurn();

            // Assert
            Assert.IsTrue(executed);

            // 敌人攻击力 15 - 玩家防御力 10 = 5
            Assert.AreEqual(95, player.Stats.CurrentHP);

            // AI 不应修改敌人的 HP
            Assert.AreEqual(100, enemy.Stats.CurrentHP);

            // 敌人行动结束后，应推进到玩家回合
            Assert.AreEqual(BattleState.PlayerTurn, _controller.CurrentState);
            Assert.AreSame(player, _controller.CurrentUnit);
        }
        [Test]
        public void ExecuteTurn_WhenPlayerIsDead_ReturnsFalseAndKeepsTurn()
        {
            // Arrange
            BattleUnit player = MakeUnit("Player", 20, 10, 8);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 20);

            _controller.StartBattle(Team(player), Team(enemy));

            // 敌人速度更高，开局进入敌人回合
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            // 模拟玩家已经死亡
            player.Stats.TakeDamage(100);

            int enemyHPBefore = enemy.Stats.CurrentHP;

            // Act
            bool executed = _enemyAI.ExecuteTurn();

            // Assert
            Assert.IsFalse(executed);
            Assert.AreEqual(0, player.Stats.CurrentHP);
            Assert.AreEqual(enemyHPBefore, enemy.Stats.CurrentHP);

            // 没有有效目标时，AI 不应发起攻击或推进回合
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
        }

        /// <summary>
        /// 多个玩家时按名单顺序选第一个存活者，不乱挑、不跳过。
        /// 第二个玩家满血未被触碰，用来证明只打了一个目标。
        /// </summary>
        [Test]
        public void ExecuteTurn_WithMultiplePlayers_AttacksFirstAlivePlayer()
        {
            BattleUnit first = MakeUnit("PlayerA", 20, 10, 8);
            BattleUnit second = MakeUnit("PlayerB", 18, 10, 8);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 20);

            _controller.StartBattle(Team(first, second), Team(enemy));
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            bool executed = _enemyAI.ExecuteTurn();

            Assert.IsTrue(executed);
            // 敌人攻击 15 - 玩家防御 10 = 5，只落在首选目标身上
            Assert.AreEqual(95, first.Stats.CurrentHP);
            Assert.AreEqual(100, second.Stats.CurrentHP);
        }

        /// <summary>
        /// 全员阵亡时 AI 扫完名单即退出，不发起攻击、不推进回合，也不会卡住。
        /// 补的是「无合法目标」在多人场景下的行为。
        /// </summary>
        [Test]
        public void ExecuteTurn_WhenAllPlayersDead_ReturnsFalseAndKeepsTurn()
        {
            BattleUnit first = MakeUnit("PlayerA", 20, 10, 8);
            BattleUnit second = MakeUnit("PlayerB", 18, 10, 8);
            BattleUnit enemy = MakeUnit("Enemy", 15, 5, 20);

            _controller.StartBattle(Team(first, second), Team(enemy));
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);

            first.Stats.TakeDamage(first.Stats.MaxHP);
            second.Stats.TakeDamage(second.Stats.MaxHP);

            bool executed = _enemyAI.ExecuteTurn();

            Assert.IsFalse(executed);
            Assert.AreEqual(0, first.Stats.CurrentHP);
            Assert.AreEqual(0, second.Stats.CurrentHP);
            Assert.AreEqual(100, enemy.Stats.CurrentHP);
            Assert.AreEqual(BattleState.EnemyTurn, _controller.CurrentState);
            Assert.AreSame(enemy, _controller.CurrentUnit);
        }
    }
}