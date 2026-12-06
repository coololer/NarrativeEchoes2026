using System;
using NarrativeEchoes.Core;
using NUnit.Framework;

namespace NarrativeEchoes.Inventory.Tests
{
    /// <summary>
    /// 背包增删逻辑与事件通知的编辑模式单元测试。
    /// 直接构造纯 C# 的 Inventory，不依赖场景对象。
    /// 测试内用 lambda 订阅后立即用同一委托退订，不属于 §4.2 禁止的运行时订阅写法。
    /// </summary>
    public class InventoryTests
    {
        private const string PotionId = "HealthPotion";
        private const string KeyId = "AncientKey";

        private Inventory _inventory;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _inventory = new Inventory();
            // 与两份资产保持一致：药水每格上限 99、钥匙 3；默认容量 20 格
            _inventory.Register(PotionId, 99, new[] { "Healing" });
            _inventory.Register(KeyId, 3, new[] { "KeyItem" });
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        [Test]
        public void Add_ReturnsAcceptedAmountAndAccumulates()
        {
            Assert.AreEqual(5, _inventory.Add(PotionId, 5));
            Assert.AreEqual(5, _inventory.GetCount(PotionId));

            Assert.AreEqual(2, _inventory.Add(PotionId, 2));
            Assert.AreEqual(7, _inventory.GetCount(PotionId));
        }

        [Test]
        public void Add_UnknownItemId_ReturnsZero()
        {
            Assert.AreEqual(0, _inventory.Add("Unknown", 1));
            Assert.AreEqual(0, _inventory.GetCount("Unknown"));
        }

        [Test]
        public void Add_InvalidAmount_ReturnsZero()
        {
            Assert.AreEqual(0, _inventory.Add(PotionId, 0));
            Assert.AreEqual(0, _inventory.Add(PotionId, -1));
            Assert.AreEqual(0, _inventory.GetCount(PotionId));
        }

        /// <summary>
        /// 单格上限 3、容量 1（只有一格）时，超出部分只接受能放下的。
        /// 容量放大后同种物品会另开一格，跨格行为的完整用例见 InventoryCapacityTests。
        /// </summary>
        [Test]
        public void Add_BeyondMaxStack_AcceptsOnlyRemainder()
        {
            Inventory inventory = new Inventory(1);
            inventory.Register(KeyId, 3);

            Assert.AreEqual(3, inventory.Add(KeyId, 5));
            Assert.AreEqual(3, inventory.GetCount(KeyId));

            Assert.AreEqual(0, inventory.Add(KeyId, 1));
            Assert.AreEqual(3, inventory.GetCount(KeyId));
        }

        /// <summary>持有 5 个，请求移除 2 个 → 实际 2 个，剩余 3 个。</summary>
        [Test]
        public void Remove_PartialAmount_LeavesRemainder()
        {
            _inventory.Add(PotionId, 5);

            Assert.AreEqual(2, _inventory.Remove(PotionId, 2));
            Assert.AreEqual(3, _inventory.GetCount(PotionId));
        }

        /// <summary>持有 5 个，请求移除 10 个 → 实际 5 个，剩余 0 个。</summary>
        [Test]
        public void Remove_MoreThanOwned_RemovesAllRemaining()
        {
            _inventory.Add(PotionId, 5);

            Assert.AreEqual(5, _inventory.Remove(PotionId, 10));
            Assert.AreEqual(0, _inventory.GetCount(PotionId));
        }

        /// <summary>持有 0 个，请求移除 1 个 → 返回 0。</summary>
        [Test]
        public void Remove_WhenEmpty_ReturnsZero()
        {
            Assert.AreEqual(0, _inventory.Remove(PotionId, 1));
            Assert.AreEqual(0, _inventory.GetCount(PotionId));
        }

        [Test]
        public void Remove_InvalidAmount_ReturnsZeroAndKeepsCount()
        {
            _inventory.Add(PotionId, 1);

            Assert.AreEqual(0, _inventory.Remove(PotionId, 0));
            Assert.AreEqual(0, _inventory.Remove(PotionId, -1));
            Assert.AreEqual(1, _inventory.GetCount(PotionId));
        }

        [Test]
        public void Has_ComparesAgainstCurrentCount()
        {
            _inventory.Add(PotionId, 5);

            Assert.IsTrue(_inventory.Has(PotionId));
            Assert.IsTrue(_inventory.Has(PotionId, 5));
            Assert.IsFalse(_inventory.Has(PotionId, 6));
            Assert.IsFalse(_inventory.Has(PotionId, 0));
            Assert.IsFalse(_inventory.Has(KeyId));
        }

        /// <summary>验收 1：持有古旧钥匙时 HasTag("KeyItem") 为 true。</summary>
        [Test]
        public void HasTag_WhenHoldingTaggedItem_ReturnsTrue()
        {
            _inventory.Add(KeyId, 1);

            Assert.IsTrue(_inventory.HasTag("KeyItem"));
        }

        /// <summary>验收 2：没有该物品时为 false（配置已登记，只是未持有）。</summary>
        [Test]
        public void HasTag_WhenNotHoldingThatItem_ReturnsFalse()
        {
            Assert.IsFalse(_inventory.HasTag("KeyItem"));
        }

        /// <summary>验收 3：持有生命药水时 HasTag("Healing") 为 true。</summary>
        [Test]
        public void HasTag_HealingPotion_ReturnsTrue()
        {
            _inventory.Add(PotionId, 1);

            Assert.IsTrue(_inventory.HasTag("Healing"));
        }

        /// <summary>验收 4：同时持有多种物品时，任意一个符合标签即返回 true。</summary>
        [Test]
        public void HasTag_MultipleItems_AnyMatchReturnsTrue()
        {
            _inventory.Add(PotionId, 1);
            _inventory.Add(KeyId, 1);

            Assert.IsTrue(_inventory.HasTag("Healing"));
            Assert.IsTrue(_inventory.HasTag("KeyItem"));
        }

        /// <summary>验收 5：移除最后一个带该标签的物品后为 false，其余物品不受影响。</summary>
        [Test]
        public void HasTag_AfterRemovingLastTaggedItem_ReturnsFalse()
        {
            _inventory.Add(PotionId, 1);
            _inventory.Add(KeyId, 1);

            Assert.AreEqual(1, _inventory.Remove(KeyId, 1));

            Assert.IsFalse(_inventory.HasTag("KeyItem"));
            Assert.IsTrue(_inventory.HasTag("Healing"));
        }

        /// <summary>验收 6：不存在的标签返回 false。</summary>
        [Test]
        public void HasTag_UnknownTag_ReturnsFalse()
        {
            _inventory.Add(PotionId, 1);
            _inventory.Add(KeyId, 1);

            Assert.IsFalse(_inventory.HasTag("Weapon"));
        }

        /// <summary>验收 7：空标签返回 false（空串、纯空白、null）。</summary>
        [Test]
        public void HasTag_EmptyTag_ReturnsFalse()
        {
            _inventory.Add(KeyId, 1);

            Assert.IsFalse(_inventory.HasTag(""));
            Assert.IsFalse(_inventory.HasTag("   "));
            Assert.IsFalse(_inventory.HasTag(null));
        }

        /// <summary>补：标签按大小写敏感精确匹配，不做模糊或去空格。</summary>
        [Test]
        public void HasTag_IsExactMatch()
        {
            _inventory.Add(PotionId, 1);

            Assert.IsFalse(_inventory.HasTag("healing"));
            Assert.IsFalse(_inventory.HasTag("Healing "));
        }

        [Test]
        public void Add_Success_RaisesItemAddedEvent()
        {
            ItemAddedEvent received = default;
            int receivedCount = 0;
            Action<ItemAddedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            _inventory.Add(PotionId, 2);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual(PotionId, received.ItemId);
            Assert.AreEqual(2, received.AddedAmount);
            Assert.AreEqual(2, received.TotalAmount);
        }

        [Test]
        public void Remove_Success_RaisesItemRemovedEvent()
        {
            _inventory.Add(PotionId, 5);

            ItemRemovedEvent received = default;
            int receivedCount = 0;
            Action<ItemRemovedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            _inventory.Remove(PotionId, 2);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual(PotionId, received.ItemId);
            Assert.AreEqual(2, received.RemovedAmount);
            Assert.AreEqual(3, received.RemaingAmount);
        }

        [Test]
        public void Remove_Failure_DoesNotRaiseEvent()
        {
            int receivedCount = 0;
            Action<ItemRemovedEvent> handler = evt => receivedCount++;
            EventBus.Subscribe(handler);

            _inventory.Remove(PotionId, 1);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(0, receivedCount);
        }
    }
}
