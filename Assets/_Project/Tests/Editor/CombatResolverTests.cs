using System;
using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Combat.Tests
{
    /// <summary>
    /// 普通攻击伤害结算测试。分两组：Calculate 只算不改，Apply 才真正扣血。
    /// 属性构造沿用 BattleUnitTest 的方式，只按需写入攻击 / 防御 / 生命上限。
    /// </summary>
    public class CombatResolverTests
    {
        private readonly List<CharacterStatsData> _created =
            new List<CharacterStatsData>();

        /// <summary>EditMode 下 EventBus 不会自动重置，必须逐例清空，否则事件计数会串到下一个用例。</summary>
        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
            EventBus.ClearAll();
        }

        /// <summary>
        /// 按指定数值造一个满血单位。CharacterStats 在构造时读取配置，
        /// 因此必须先写字段再 new，不能共用一份配置改完再建第二个。
        /// CharacterId 取 unitId，使 OwnerId 与 UnitId 同名——与真实用法一致，
        /// 也让事件断言能验证「通知里的归属方就是被打的那一个」。
        /// </summary>
        private BattleUnit MakeUnit(
            string unitId, int attack, int defense, int maxHP = 100)
        {
            CharacterStatsData data =
                ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_characterId").stringValue = unitId;
            serialized.FindProperty("_attack").intValue = attack;
            serialized.FindProperty("_defense").intValue = defense;
            serialized.FindProperty("_maxHP").intValue = maxHP;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);

            return new BattleUnit(unitId, unitId, new CharacterStats(data));
        }

        [Test]
        public void Calculate_DamageEqualsAttackMinusDefense()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 10, 10);

            int damage =
                CombatResolver.CalculateBasicAttackDamage(attacker, defender);

            Assert.AreEqual(10, damage);
        }

        /// <summary>攻击等于防御（差值 0）与攻击低于防御（差值为负）都必须保底 1 点。</summary>
        [Test]
        public void Calculate_MinimumDamageIsOne()
        {
            BattleUnit equalAttacker = MakeUnit("Equal", 10, 0);
            BattleUnit weakAttacker = MakeUnit("Weak", 5, 0);
            BattleUnit defender = MakeUnit("Defender", 0, 10);

            Assert.AreEqual(1, CombatResolver.CalculateBasicAttackDamage(
                equalAttacker, defender));
            Assert.AreEqual(1, CombatResolver.CalculateBasicAttackDamage(
                weakAttacker, defender));
        }

        [Test]
        public void Calculate_DeadAttackerReturnsZero()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            attacker.Stats.TakeDamage(attacker.Stats.MaxHP);
            BattleUnit defender = MakeUnit("Defender", 10, 10);

            int damage =
                CombatResolver.CalculateBasicAttackDamage(attacker, defender);

            Assert.AreEqual(0, damage);
        }

        [Test]
        public void Calculate_DeadDefenderReturnsZero()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 10, 10);
            defender.Stats.TakeDamage(defender.Stats.MaxHP);

            int damage =
                CombatResolver.CalculateBasicAttackDamage(attacker, defender);

            Assert.AreEqual(0, damage);
        }

        /// <summary>计算阶段是只读的：双方 HP 都不能变，连事件也不该因它而发。</summary>
        [Test]
        public void Calculate_DoesNotModifyHP()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 10, 10);

            CombatResolver.CalculateBasicAttackDamage(attacker, defender);

            Assert.AreEqual(100, attacker.Stats.CurrentHP);
            Assert.AreEqual(100, defender.Stats.CurrentHP);
        }

        [Test]
        public void Apply_AttackReducesTargetHP()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 10, 10);

            CombatResolver.ApplyBasicAttack(attacker, defender);

            Assert.AreEqual(90, defender.Stats.CurrentHP);
        }

        /// <summary>致死攻击也不能把 HP 扣成负数，下界由 CharacterStats.TakeDamage 保证。</summary>
        [Test]
        public void Apply_DoesNotReduceHPBelowZero()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 0, 0, maxHP: 10);

            CombatResolver.ApplyBasicAttack(attacker, defender);

            Assert.AreEqual(0, defender.Stats.CurrentHP);
            Assert.IsFalse(defender.IsAlive);
        }

        /// <summary>
        /// 溢出伤害时返回的是「实际扣除」而非公式伤害：
        /// 10 点血挨 20 点伤害，返回值必须是 10。
        /// </summary>
        [Test]
        public void Apply_ReturnsActualDamage()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 0, 0, maxHP: 10);

            int applied = CombatResolver.ApplyBasicAttack(attacker, defender);

            Assert.AreEqual(10, applied);
        }

        /// <summary>
        /// 收口「伤害入口统一」：攻击必须走 IDamageable → CharacterStats 这一条链，
        /// 因此属性通知由 CharacterStats 发出、OwnerId 是被打的那个单位、数值与扣血一致。
        /// 若有人在 ApplyBasicAttack 里叠加自己的派发，计数会变成 2。
        /// </summary>
        [Test]
        public void Apply_PublishesOneHealthChangedEventWithDefenderOwnerId()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            BattleUnit defender = MakeUnit("Defender", 10, 10);

            HealthChangedEvent received = default;
            int receivedCount = 0;
            Action<HealthChangedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            CombatResolver.ApplyBasicAttack(attacker, defender);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual("Defender", received.OwnerId);
            Assert.AreEqual(90, received.CurrentHP);
            Assert.AreEqual(100, received.MaxHP);
        }

        /// <summary>
        /// 三次攻击对应三次通知，用于排除「入口缓存了上一次结果」或「只派发首次」这类哑火。
        /// </summary>
        [Test]
        public void Apply_ThreeHits_PublishThreeEvents()
        {
            BattleUnit attacker = MakeUnit("Attacker", 5, 0);
            BattleUnit defender = MakeUnit("Defender", 0, 0);

            int receivedCount = 0;
            Action<HealthChangedEvent> handler = evt => receivedCount++;
            EventBus.Subscribe(handler);

            CombatResolver.ApplyBasicAttack(attacker, defender);
            CombatResolver.ApplyBasicAttack(attacker, defender);
            CombatResolver.ApplyBasicAttack(attacker, defender);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(3, receivedCount);
            Assert.AreEqual(85, defender.Stats.CurrentHP);
        }

        /// <summary>
        /// 攻击不成立（攻击者已阵亡）时必须在提交伤害前返回：
        /// 目标血量不变，也不该产生任何属性通知。
        /// </summary>
        [Test]
        public void Apply_RejectedAttack_PublishesNoEvent()
        {
            BattleUnit attacker = MakeUnit("Attacker", 20, 0);
            attacker.Stats.TakeDamage(attacker.Stats.MaxHP);
            BattleUnit defender = MakeUnit("Defender", 10, 10);

            int receivedCount = 0;
            Action<HealthChangedEvent> handler = evt => receivedCount++;
            EventBus.Subscribe(handler);

            int applied = CombatResolver.ApplyBasicAttack(attacker, defender);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(0, applied);
            Assert.AreEqual(0, receivedCount);
            Assert.AreEqual(100, defender.Stats.CurrentHP);
        }
    }
}
