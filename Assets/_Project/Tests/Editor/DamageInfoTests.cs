using System;
using NarrativeEchoes.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Character.Tests
{
    /// <summary>
    /// 统一伤害入口 DamageInfo / IDamageable 的测试。
    /// 重点不是「能扣血」，而是三条容易被绕过的不变量：
    /// 血量不低于 0、非正数伤害不产生通知、一次扣血只发一次通知。
    /// 这三条若在重载里被重新实现一遍，迟早与 TakeDamage(int) 算出不同结果。
    /// </summary>
    public class DamageInfoTests
    {
        private CharacterStatsData _data;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _data = ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject serialized = new SerializedObject(_data);
            serialized.FindProperty("_characterId").stringValue = "Player";
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            if (_data != null)
                UnityEngine.Object.DestroyImmediate(_data);
            EventBus.ClearAll();
        }

        // ---------- DamageInfo 结构本身 ----------

        [Test]
        public void DamageInfo_Constructor_StoresAllFields()
        {
            DamageInfo info = new DamageInfo("Enemy_01", 27, DamageType.Magical);

            Assert.AreEqual("Enemy_01", info.Source);
            Assert.AreEqual(27, info.Amount);
            Assert.AreEqual(DamageType.Magical, info.DamageType);
        }

        /// <summary>环境伤害、脚本直接扣除没有攻击者，Source 传 null 时应收敛为空串而非保留 null。</summary>
        [Test]
        public void DamageInfo_NullSource_BecomesEmptyString()
        {
            DamageInfo info = new DamageInfo(null, 10, DamageType.True);

            Assert.AreEqual(string.Empty, info.Source);
        }

        /// <summary>default 值必须是「零物理伤害」这种安全哨兵，不能是 NaN 式的不确定状态。</summary>
        [Test]
        public void DamageInfo_DefaultValue_IsZeroPhysicalDamage()
        {
            DamageInfo info = default;

            Assert.AreEqual(string.Empty, info.Source);
            Assert.AreEqual(0, info.Amount);
            Assert.AreEqual(DamageType.Physical, info.DamageType);
        }

        // ---------- 通过 IDamageable 承伤 ----------

        [Test]
        public void IDamageable_TakeDamage_ReducesHP()
        {
            CharacterStats stats = new CharacterStats(_data);
            IDamageable target = stats;
            int expected = stats.CurrentHP - 30;

            target.TakeDamage(new DamageInfo("Enemy_01", 30, DamageType.Physical));

            Assert.AreEqual(expected, stats.CurrentHP);
        }

        /// <summary>溢出伤害不能让血量变成负数，否则 IsDead 判定与血条填充率都会出错。</summary>
        [Test]
        public void IDamageable_OverkillDamage_ClampsHPAtZero()
        {
            CharacterStats stats = new CharacterStats(_data);
            IDamageable target = stats;

            target.TakeDamage(new DamageInfo("Enemy_01", stats.MaxHP + 50, DamageType.Physical));

            Assert.AreEqual(0, stats.CurrentHP);
            Assert.IsTrue(stats.IsDead);
        }

        [Test]
        public void IDamageable_ZeroDamage_DoesNotRaiseEvent()
        {
            CharacterStats stats = new CharacterStats(_data);
            IDamageable target = stats;
            int localCount = 0;
            stats.HealthChanged += (current, max) => localCount++;

            int hpBefore = stats.CurrentHP;
            target.TakeDamage(new DamageInfo("Enemy_01", 0, DamageType.Physical));

            Assert.AreEqual(0, localCount);
            Assert.AreEqual(hpBefore, stats.CurrentHP);
        }

        [Test]
        public void IDamageable_NegativeDamage_DoesNotRaiseEvent()
        {
            CharacterStats stats = new CharacterStats(_data);
            IDamageable target = stats;
            int localCount = 0;
            stats.HealthChanged += (current, max) => localCount++;

            int hpBefore = stats.CurrentHP;
            target.TakeDamage(new DamageInfo("Enemy_01", -20, DamageType.Physical));

            Assert.AreEqual(0, localCount);
            Assert.AreEqual(hpBefore, stats.CurrentHP);
        }

        /// <summary>
        /// 一次扣血在「局部 C# event」与「全局 EventBus」两个通道各通知一次。
        /// 若重载里又发了一遍事件，这里会读到 2。
        /// </summary>
        [Test]
        public void IDamageable_TakeDamage_RaisesHealthChangedExactlyOnce()
        {
            CharacterStats stats = new CharacterStats(_data);
            IDamageable target = stats;

            int localCount = 0;
            stats.HealthChanged += (current, max) => localCount++;

            int busCount = 0;
            HealthChangedEvent received = default;
            Action<HealthChangedEvent> handler = evt =>
            {
                received = evt;
                busCount++;
            };
            EventBus.Subscribe(handler);

            target.TakeDamage(new DamageInfo("Enemy_01", 40, DamageType.Physical));

            EventBus.Unsubscribe(handler);

            Assert.AreEqual(1, localCount);
            Assert.AreEqual(1, busCount);
            Assert.AreEqual("Player", received.OwnerId);
            Assert.AreEqual(stats.CurrentHP, received.CurrentHP);
            Assert.AreEqual(stats.MaxHP, received.MaxHP);
        }

        /// <summary>已阵亡单位再受击不应重复派发事件，否则死亡结算会被触发多次。</summary>
        [Test]
        public void IDamageable_TakeDamage_WhenAlreadyDead_DoesNotRaiseEvent()
        {
            CharacterStats stats = new CharacterStats(_data);
            IDamageable target = stats;
            target.TakeDamage(new DamageInfo("Enemy_01", stats.MaxHP, DamageType.Physical));
            Assert.IsTrue(stats.IsDead);

            int localCount = 0;
            stats.HealthChanged += (current, max) => localCount++;

            target.TakeDamage(new DamageInfo("Enemy_01", 10, DamageType.Physical));

            Assert.AreEqual(0, localCount);
            Assert.AreEqual(0, stats.CurrentHP);
        }

        /// <summary>
        /// 旧接口 TakeDamage(int) 必须与新接口行为一致：
        /// 新接口是转调实现，这条用来守住「转调」没有被改成第二份平行逻辑。
        /// </summary>
        [Test]
        public void LegacyTakeDamage_AndInterface_ProduceSameResult()
        {
            CharacterStats legacy = new CharacterStats(_data);
            CharacterStats viaInterface = new CharacterStats(_data);

            legacy.TakeDamage(35);
            ((IDamageable)viaInterface).TakeDamage(new DamageInfo("Enemy_01", 35, DamageType.Physical));

            Assert.AreEqual(legacy.CurrentHP, viaInterface.CurrentHP);
        }
    }
}
