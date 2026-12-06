using System;
using NarrativeEchoes.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Character.Tests
{
    /// <summary>
    /// 属性变化事件的 OwnerId 传递测试。
    /// 价值不在「字段能读到」，而在「多角色时能靠它过滤」——
    /// 所以必须验证事件携带的是配置里的 CharacterId，而不是空串或默认值。
    /// </summary>
    public class CharacterStatsEventTests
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

        [Test]
        public void TakeDamage_RaisesHealthChangedEventWithOwnerId()
        {
            CharacterStats stats = new CharacterStats(_data);

            HealthChangedEvent received = default;
            int receivedCount = 0;
            Action<HealthChangedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            stats.TakeDamage(30);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual("Player", received.OwnerId);
            Assert.AreEqual(70, received.CurrentHP);
            Assert.AreEqual(100, received.MaxHP);
        }

        [Test]
        public void RestoreMana_RaisesManaChangedEventWithOwnerId()
        {
            CharacterStats stats = new CharacterStats(_data);
            stats.UseMana(20);

            ManaChangedEvent received = default;
            int receivedCount = 0;
            Action<ManaChangedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            stats.RestoreMana(10);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual("Player", received.OwnerId);
            Assert.AreEqual(40, received.CurrentMP);
            Assert.AreEqual(50, received.MaxMP);
        }

        /// <summary>配置缺 ID 时不应抛异常，OwnerId 为空串，订阅方据此可知「未指定」。</summary>
        [Test]
        public void MissingCharacterId_ReportsEmptyOwnerId()
        {
            CharacterStatsData blank = ScriptableObject.CreateInstance<CharacterStatsData>();
            try
            {
                CharacterStats stats = new CharacterStats(blank);

                Assert.AreEqual(string.Empty, stats.OwnerId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(blank);
            }
        }
    }
}
