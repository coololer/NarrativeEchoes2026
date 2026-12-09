using System.Collections.Generic;
using NarrativeEchoes.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Combat.Tests
{
    /// <summary>
    /// 行动顺序计算测试。重点在三条规则：速度降序、同速稳定、不改原列表。
    /// 属性构造沿用 BattleUnitTest 的方式，只为速度字段单独赋值。
    /// </summary>
    public class TurnOrderServiceTests
    {
        private readonly List<CharacterStatsData> _created =
            new List<CharacterStatsData>();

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

        /// <summary>按指定速度造一个满血单位。属性对象由 CharacterStats 构造时读取，故必须逐单位建。</summary>
        private BattleUnit MakeUnit(string unitId, int speed)
        {
            CharacterStatsData data =
                ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(data);
            // 填 ID 避免 OnValidate 警告；取 unitId 与真实用法一致
            serialized.FindProperty("_characterId").stringValue = unitId;
            serialized.FindProperty("_speed").intValue = speed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);

            return new BattleUnit(unitId, unitId, new CharacterStats(data));
        }

        [Test]
        public void BuildOrder_HigherSpeedActsFirst()
        {
            BattleUnit slow = MakeUnit("Slow", 10);
            BattleUnit fast = MakeUnit("Fast", 20);

            List<BattleUnit> order =
                TurnOrderService.BuildOrder(new[] { slow, fast });

            Assert.AreEqual(2, order.Count);
            Assert.AreSame(fast, order[0]);
            Assert.AreSame(slow, order[1]);
        }

        [Test]
        public void BuildOrder_EqualSpeedPreservesOriginalOrder()
        {
            BattleUnit first = MakeUnit("A", 12);
            BattleUnit second = MakeUnit("B", 12);
            BattleUnit third = MakeUnit("C", 12);

            List<BattleUnit> order =
                TurnOrderService.BuildOrder(new[] { first, second, third });

            Assert.AreSame(first, order[0]);
            Assert.AreSame(second, order[1]);
            Assert.AreSame(third, order[2]);
        }

        /// <summary>死亡单位在战斗开始就不进队列，且不影响其余单位的相对顺序。</summary>
        [Test]
        public void BuildOrder_DeadUnitsAreExcluded()
        {
            BattleUnit dead = MakeUnit("Dead", 30);
            dead.Stats.TakeDamage(dead.Stats.MaxHP);
            BattleUnit alive = MakeUnit("Alive", 5);

            List<BattleUnit> order =
                TurnOrderService.BuildOrder(new[] { dead, alive });

            Assert.AreEqual(1, order.Count);
            Assert.AreSame(alive, order[0]);
        }

        /// <summary>排序结果放新列表，调用者的列表顺序与内容都不能变。</summary>
        [Test]
        public void BuildOrder_DoesNotModifyOriginalList()
        {
            BattleUnit low = MakeUnit("Low", 5);
            BattleUnit high = MakeUnit("High", 30);
            BattleUnit mid = MakeUnit("Mid", 20);
            BattleUnit[] original = { low, high, mid };

            List<BattleUnit> order = TurnOrderService.BuildOrder(original);

            Assert.AreSame(low, original[0]);
            Assert.AreSame(high, original[1]);
            Assert.AreSame(mid, original[2]);

            // 结果确为降序，说明上面对原列表的断言不是「因为没排序」
            Assert.AreSame(high, order[0]);
            Assert.AreSame(mid, order[1]);
            Assert.AreSame(low, order[2]);
        }

        [Test]
        public void BuildOrder_NullListThrows()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => TurnOrderService.BuildOrder(null));
        }

        /// <summary>列表里有 null 属于调用方错误，必须立刻报错而不是静默跳过。</summary>
        [Test]
        public void BuildOrder_NullElementThrows()
        {
            BattleUnit unit = MakeUnit("Unit", 10);

            Assert.Throws<System.ArgumentException>(
                () => TurnOrderService.BuildOrder(new[] { unit, null }));
        }
    }
}
