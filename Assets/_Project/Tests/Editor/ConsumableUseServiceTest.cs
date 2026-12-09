using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Inventory.Tests
{
    /// <summary>
    /// 消耗品使用规则的编辑模式单元测试。
    /// 逐条覆盖「回血 / 回蓝 / 满值不消耗 / 类型限制 / 未持有 / 死亡 / 扣除失败」七类分支。
    /// </summary>
    public class ConsumableUseServiceTests
    {
        private const string HealthId = "HealthPotion";
        private const string ManaId = "ManaPotion";
        private const string KeyId = "AncientKey";
        private const string LogId = "EncryptedLog";

        private Inventory _inventory;

        // 测试里创建的 SO 必须显式销毁，否则编辑器会报资源泄漏
        private readonly List<UnityEngine.Object> _createdAssets =
            new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _createdAssets.Clear();
            _inventory = new Inventory();
            _inventory.Register(HealthId, 99);
            _inventory.Register(ManaId, 99);
            _inventory.Register(KeyId, 1);
            _inventory.Register(LogId, 1);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            foreach (UnityEngine.Object asset in _createdAssets)
            {
                if (asset != null)
                    UnityEngine.Object.DestroyImmediate(asset);
            }
            _createdAssets.Clear();
        }

        /// <summary>用 SerializedObject 填私有序列化字段，避免为测试开 public 写口。</summary>
        private ItemData CreateItem(string itemId, ItemType type,
            int healAmount, int manaAmount)
        {
            ItemData data = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject so = new SerializedObject(data);
            so.FindProperty("_itemId").stringValue = itemId;
            so.FindProperty("_displayName").stringValue = itemId;
            so.FindProperty("_itemType").enumValueIndex = (int)type;
            so.FindProperty("_healAmount").intValue = healAmount;
            so.FindProperty("_manaAmount").intValue = manaAmount;
            so.ApplyModifiedPropertiesWithoutUndo();
            _createdAssets.Add(data);
            return data;
        }

        private CharacterStats CreateStats(int maxHP, int maxMP)
        {
            CharacterStatsData data =
                ScriptableObject.CreateInstance<CharacterStatsData>();
            SerializedObject so = new SerializedObject(data);
            // 填 ID 避免 OnValidate 警告；本文件只涉及单角色
            so.FindProperty("_characterId").stringValue = "Player";
            so.FindProperty("_maxHP").intValue = maxHP;
            so.FindProperty("_maxMP").intValue = maxMP;
            so.ApplyModifiedPropertiesWithoutUndo();
            _createdAssets.Add(data);
            return new CharacterStats(data);
        }

        /// <summary>1 同时恢复 HP 与 MP，只消耗 1 个。</summary>
        [Test]
        public void Use_RestoresBothHPAndMP()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 20, 10);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 1);
            stats.TakeDamage(40);   // HP 60
            stats.UseMana(30);      // MP 20

            bool used = ConsumableUseService.TryUse(potion, _inventory, stats);

            Assert.IsTrue(used);
            Assert.AreEqual(80, stats.CurrentHP);
            Assert.AreEqual(30, stats.CurrentMP);
            Assert.AreEqual(0, _inventory.GetCount(HealthId));
        }

        /// <summary>2a 只配置治疗：HP 上升，MP 不变。</summary>
        [Test]
        public void Use_OnlyHeals_LeavesMPUnchanged()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 1);
            stats.TakeDamage(40);   // HP 60，MP 50

            bool used = ConsumableUseService.TryUse(potion, _inventory, stats);

            Assert.IsTrue(used);
            Assert.AreEqual(90, stats.CurrentHP);
            Assert.AreEqual(50, stats.CurrentMP);
            Assert.AreEqual(0, _inventory.GetCount(HealthId));
        }

        /// <summary>2b 只配置回蓝：MP 上升，HP 不变。</summary>
        [Test]
        public void Use_OnlyRestoresMana_LeavesHPUnchanged()
        {
            ItemData potion = CreateItem(ManaId, ItemType.Consumable, 0, 20);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(ManaId, 1);
            stats.UseMana(30);      // MP 20，HP 100

            bool used = ConsumableUseService.TryUse(potion, _inventory, stats);

            Assert.IsTrue(used);
            Assert.AreEqual(100, stats.CurrentHP);
            Assert.AreEqual(40, stats.CurrentMP);
            Assert.AreEqual(0, _inventory.GetCount(ManaId));
        }

        /// <summary>3 两项效果都无效（满血满蓝）：不生效，也不扣物品。</summary>
        [Test]
        public void Use_NeitherEffectApplies_DoesNotConsume()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 20);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 2);

            bool used = ConsumableUseService.TryUse(potion, _inventory, stats);

            Assert.IsFalse(used);
            Assert.AreEqual(100, stats.CurrentHP);
            Assert.AreEqual(50, stats.CurrentMP);
            Assert.AreEqual(2, _inventory.GetCount(HealthId));
        }

        /// <summary>4 任务物品与叙事物品即使配了效果也不能使用。</summary>
        [Test]
        public void Use_QuestItemOrNarrativeKey_ReturnsFalse()
        {
            ItemData questItem = CreateItem(KeyId, ItemType.QuestItem, 30, 30);
            ItemData narrativeKey =
                CreateItem(LogId, ItemType.NarrativeKey, 30, 30);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(KeyId, 1);
            _inventory.Add(LogId, 1);
            stats.TakeDamage(40);   // HP 60
            stats.UseMana(30);      // MP 20

            Assert.IsFalse(
                ConsumableUseService.TryUse(questItem, _inventory, stats));
            Assert.IsFalse(
                ConsumableUseService.TryUse(narrativeKey, _inventory, stats));

            Assert.AreEqual(60, stats.CurrentHP);
            Assert.AreEqual(20, stats.CurrentMP);
            Assert.AreEqual(1, _inventory.GetCount(KeyId));
            Assert.AreEqual(1, _inventory.GetCount(LogId));
        }

        /// <summary>5 背包里没有该物品：不能使用，属性不变。</summary>
        [Test]
        public void Use_WithoutItem_ReturnsFalseAndKeepsStats()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 20);
            CharacterStats stats = CreateStats(100, 50);
            stats.TakeDamage(40);   // HP 60
            stats.UseMana(30);      // MP 20

            bool used = ConsumableUseService.TryUse(potion, _inventory, stats);

            Assert.IsFalse(used);
            Assert.AreEqual(60, stats.CurrentHP);
            Assert.AreEqual(20, stats.CurrentMP);
            Assert.AreEqual(0, _inventory.GetCount(HealthId));
        }

        /// <summary>6 死亡状态不使用：Heal 在死亡时无效，必须整体拒绝以免白扣。</summary>
        [Test]
        public void Use_WhenDead_ReturnsFalseAndKeepsItem()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 20);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 1);
            stats.TakeDamage(999);

            Assert.IsTrue(stats.IsDead);

            bool used = ConsumableUseService.TryUse(potion, _inventory, stats);

            Assert.IsFalse(used);
            Assert.AreEqual(0, stats.CurrentHP);
            Assert.AreEqual(1, _inventory.GetCount(HealthId));
        }

        /// <summary>7 扣除失败（模拟并发抢占）：属性完全不变，物品也不减。</summary>
        [Test]
        public void Use_WhenRemoveFails_LeavesStatsUnchanged()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 20);
            CharacterStats stats = CreateStats(100, 50);
            RemoveRefusingInventory inventory = new RemoveRefusingInventory();
            inventory.Register(HealthId, 99);
            inventory.Add(HealthId, 1);
            stats.TakeDamage(40);   // HP 60
            stats.UseMana(30);      // MP 20

            bool used = ConsumableUseService.TryUse(potion, inventory, stats);

            Assert.IsFalse(used);
            Assert.AreEqual(60, stats.CurrentHP);
            Assert.AreEqual(20, stats.CurrentMP);
            Assert.AreEqual(1, inventory.GetCount(HealthId));
        }

        /// <summary>8 详细结果：成功时返回 Success，供 UI 区分「真的用掉了」。</summary>
        [Test]
        public void TryUseDetailed_OnSuccess_ReturnsSuccess()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 1);
            stats.TakeDamage(40);

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(potion, _inventory, stats);

            Assert.AreEqual(ConsumableUseResult.Success, result);
            Assert.AreEqual(0, _inventory.GetCount(HealthId));
        }

        /// <summary>9 详细结果：满血满蓝时返回 NoEffect，界面据此提示「当前用不上」。</summary>
        [Test]
        public void TryUseDetailed_WhenStatsFull_ReturnsNoEffect()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 2);

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(potion, _inventory, stats);

            Assert.AreEqual(ConsumableUseResult.NoEffect, result);
            Assert.AreEqual(2, _inventory.GetCount(HealthId));
        }

        /// <summary>10 详细结果：未持有时返回 NotOwned。</summary>
        [Test]
        public void TryUseDetailed_WithoutItem_ReturnsNotOwned()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            stats.TakeDamage(40);

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(potion, _inventory, stats);

            Assert.AreEqual(ConsumableUseResult.NotOwned, result);
        }

        /// <summary>11 详细结果：死亡时返回 Dead。</summary>
        [Test]
        public void TryUseDetailed_WhenDead_ReturnsDead()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(HealthId, 1);
            stats.TakeDamage(999);

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(potion, _inventory, stats);

            Assert.AreEqual(ConsumableUseResult.Dead, result);
            Assert.AreEqual(1, _inventory.GetCount(HealthId));
        }

        /// <summary>12 详细结果：任务物品返回 NotConsumable。</summary>
        [Test]
        public void TryUseDetailed_QuestItem_ReturnsNotConsumable()
        {
            ItemData questItem = CreateItem(KeyId, ItemType.QuestItem, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            _inventory.Add(KeyId, 1);
            stats.TakeDamage(40);

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(questItem, _inventory, stats);

            Assert.AreEqual(ConsumableUseResult.NotConsumable, result);
            Assert.AreEqual(1, _inventory.GetCount(KeyId));
        }

        /// <summary>13 详细结果：扣除失败返回 RemoveFailed，属性不变。</summary>
        [Test]
        public void TryUseDetailed_WhenRemoveFails_ReturnsRemoveFailed()
        {
            ItemData potion = CreateItem(HealthId, ItemType.Consumable, 30, 0);
            CharacterStats stats = CreateStats(100, 50);
            RemoveRefusingInventory inventory = new RemoveRefusingInventory();
            inventory.Register(HealthId, 99);
            inventory.Add(HealthId, 1);
            stats.TakeDamage(40);   // HP 60

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(potion, inventory, stats);

            Assert.AreEqual(ConsumableUseResult.RemoveFailed, result);
            Assert.AreEqual(60, stats.CurrentHP);
            Assert.AreEqual(1, inventory.GetCount(HealthId));
        }

        /// <summary>Has 通过但 Remove 恒返回 0，用于构造「扣除失败」分支。</summary>
        private sealed class RemoveRefusingInventory : Inventory
        {
            public override int Remove(string itemId, int amount)
            {
                return 0;
            }
        }
    }
}