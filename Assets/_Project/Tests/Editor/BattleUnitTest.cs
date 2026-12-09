using NarrativeEchoes.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Combat.Tests
{
    /// <summary>
    /// BattleUnit 的职责测试。重点不是「字段能读到」，
    /// 而是验证它确实复用现有 CharacterStats：同一实例、不复制血量、死亡判定跟着属性走。
    /// </summary>
    public class BattleUnitTests
    {
        private CharacterStatsData _data;

        [SetUp]
        public void SetUp()
        {
            // 用默认值构造：CharacterStatsData 字段初始化为 HP 100 / MP 50。
            // 只补 CharacterId：留空会触发 OnValidate 警告，污染测试输出。
            _data = ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(_data);
            serialized.FindProperty("_characterId").stringValue = "Player";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            if (_data != null)
            {
                Object.DestroyImmediate(_data);
            }
        }

        [Test]
        public void NewUnit_IsAlive()
        {
            BattleUnit unit = new BattleUnit("Player", "旅人", new CharacterStats(_data));

            Assert.IsTrue(unit.IsAlive);
            Assert.AreEqual(100, unit.Stats.CurrentHP);
        }

        /// <summary>持有的是同一个属性对象，而不是快照：外部改属性，单位读数立即变化。</summary>
        [Test]
        public void Stats_IsSameInstance_NotCopy()
        {
            CharacterStats stats = new CharacterStats(_data);
            BattleUnit unit = new BattleUnit("Player", "旅人", stats);

            stats.TakeDamage(30);

            Assert.AreSame(stats, unit.Stats);
            Assert.AreEqual(70, unit.Stats.CurrentHP);
        }

        [Test]
        public void HpReachesZero_IsAliveBecomesFalse()
        {
            BattleUnit unit = new BattleUnit("Enemy", "腐蚀者", new CharacterStats(_data));

            unit.Stats.TakeDamage(100);

            Assert.IsFalse(unit.IsAlive);
        }

        /// <summary>缺少属性对象时立刻失败，不允许构造出「活着但无属性」的单位。</summary>
        [Test]
        public void NullStats_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => new BattleUnit("Player", "旅人", null));
        }
    }
}
