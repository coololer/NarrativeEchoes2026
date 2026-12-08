using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Character.Tests
{
    /// <summary>
    /// StatModifier 的最终值计算与可逆性测试。
    /// 断言一律落在 CharacterStats 的最终属性上，而不是内部集合：
    /// 修正是手段，属性值才是战斗、行动顺序这些下游系统真正读到的契约。
    /// </summary>
    public class StatModifierTests
    {
        private readonly List<CharacterStatsData> _created =
            new List<CharacterStatsData>();

        private CharacterStatsData _data;
        private CharacterStats _stats;

        [SetUp]
        public void SetUp()
        {
            _data = MakeData(attack: 20, defense: 10, speed: 12);
            _stats = new CharacterStats(_data);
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
        /// 造一份只关心三项可修正属性的配置，其余字段用默认值。
        /// CharacterId 必须填：留空会触发 CharacterStatsData.OnValidate 的警告，
        /// 污染测试输出（本类不测事件，但配置仍应是一份合法资产）。
        /// </summary>
        private CharacterStatsData MakeData(int attack, int defense, int speed)
        {
            CharacterStatsData data =
                ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_characterId").stringValue = "TestCharacter";
            serialized.FindProperty("_attack").intValue = attack;
            serialized.FindProperty("_defense").intValue = defense;
            serialized.FindProperty("_speed").intValue = speed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);
            return data;
        }

        private static StatModifier Additive(string id, StatType statType, int value)
        {
            return new StatModifier(id, statType, ModifierType.Additive, value);
        }

        private static StatModifier Percent(string id, StatType statType, int value)
        {
            return new StatModifier(id, statType, ModifierType.Multiplicative, value);
        }

        [Test]
        public void NoModifier_AttackEqualsBaseValue()
        {
            Assert.AreEqual(20, _stats.Attack);
        }

        [Test]
        public void AdditiveModifier_IncreasesStat()
        {
            Assert.IsTrue(_stats.AddModifier(
                Additive("Weapon_Attack_Bonus", StatType.Attack, 5)));

            Assert.AreEqual(25, _stats.Attack);
        }

        [Test]
        public void MultiplicativeModifier_IncreasesStat()
        {
            Assert.IsTrue(_stats.AddModifier(
                Percent("Buff_Attack_10", StatType.Attack, 10)));

            // 20 × 1.10 = 22
            Assert.AreEqual(22, _stats.Attack);
        }

        [Test]
        public void MultipleAdditiveModifiers_SumBeforeMultiplying()
        {
            _stats.AddModifier(Additive("Weapon", StatType.Attack, 5));
            _stats.AddModifier(Additive("Story", StatType.Attack, 3));

            Assert.AreEqual(28, _stats.Attack);
        }

        /// <summary>
        /// 两个乘法修正的百分点先求和再乘一次（×1.3），不是连着乘两次（×1.1×1.2）。
        /// 这条把「修正可交换」固定下来：结果不受添加顺序影响。
        /// </summary>
        [Test]
        public void MultipleMultiplicativeModifiers_SumPercentFirst()
        {
            _stats.AddModifier(Percent("Buff_A", StatType.Attack, 10));
            _stats.AddModifier(Percent("Buff_B", StatType.Attack, 20));

            Assert.AreEqual(26, _stats.Attack);
        }

        /// <summary>加法先结算：(20 + 5) × 1.10 = 27.5 → 28。</summary>
        [Test]
        public void AdditiveAndMultiplicative_MultipliesAfterSumming()
        {
            _stats.AddModifier(Additive("Weapon", StatType.Attack, 5));
            _stats.AddModifier(Percent("Buff", StatType.Attack, 10));

            Assert.AreEqual(28, _stats.Attack);
        }

        /// <summary>取整规则是四舍五入且中点远离零：15 × 1.5 = 22.5 → 23，不是 22。</summary>
        [Test]
        public void HalfValue_RoundsAwayFromZero()
        {
            CharacterStatsData data = MakeData(attack: 15, defense: 10, speed: 12);
            CharacterStats stats = new CharacterStats(data);
            stats.AddModifier(Percent("Buff", StatType.Attack, 50));

            Assert.AreEqual(23, stats.Attack);
        }

        [Test]
        public void DuplicateModifierId_ReturnsFalseAndKeepsSingleBonus()
        {
            _stats.AddModifier(Additive("Buff_01", StatType.Attack, 5));

            bool addedAgain = _stats.AddModifier(
                Additive("Buff_01", StatType.Attack, 5));

            Assert.IsFalse(addedAgain);
            // 只生效一次，不是 30
            Assert.AreEqual(25, _stats.Attack);
        }

        [Test]
        public void RemoveModifier_RestoresBaseValue()
        {
            _stats.AddModifier(Additive("Weapon", StatType.Attack, 5));
            Assert.AreEqual(25, _stats.Attack);

            Assert.IsTrue(_stats.RemoveModifier("Weapon"));
            Assert.AreEqual(20, _stats.Attack);
        }

        [Test]
        public void RemoveUnknownModifier_ReturnsFalseAndKeepsStat()
        {
            _stats.AddModifier(Additive("Weapon", StatType.Attack, 5));

            Assert.IsFalse(_stats.RemoveModifier("NoSuchModifier"));
            Assert.AreEqual(25, _stats.Attack);
        }

        /// <summary>修正按属性隔离：改攻击不能顺带改防御。</summary>
        [Test]
        public void ModifyAttack_DoesNotAffectDefense()
        {
            _stats.AddModifier(Additive("Weapon", StatType.Attack, 10));

            Assert.AreEqual(30, _stats.Attack);
            Assert.AreEqual(10, _stats.Defense);
            Assert.AreEqual(12, _stats.Speed);
        }

        /// <summary>
        /// 配置资产只读：修正生效后回读配置，基础值必须还是 20。
        /// 否则「同一个 SO 生成多个角色」时，第一个角色的 Buff 会污染第二个。
        /// </summary>
        [Test]
        public void AddModifier_DoesNotWriteBackToData()
        {
            _stats.AddModifier(Percent("Buff", StatType.Attack, 50));

            Assert.AreEqual(20, _data.Attack);
            Assert.AreEqual(30, _stats.Attack);
        }

        [Test]
        public void EmptyModifierId_IsRejected()
        {
            Assert.IsFalse(_stats.AddModifier(
                Additive(string.Empty, StatType.Attack, 5)));
            Assert.AreEqual(20, _stats.Attack);
        }

        [Test]
        public void NullModifier_IsRejected()
        {
            Assert.IsFalse(_stats.AddModifier(null));
            Assert.AreEqual(20, _stats.Attack);
        }

        /// <summary>
        /// 负修正把属性压到 0 以下时钳到 0：负攻击会让伤害公式出现负值，
        /// 止步在属性层比把非法数值传给战斗结算更安全。
        /// </summary>
        [Test]
        public void NegativeResult_IsClampedToZero()
        {
            _stats.AddModifier(Additive("Curse", StatType.Attack, -30));

            Assert.AreEqual(0, _stats.Attack);
        }
    }
}
