using System;
using NarrativeEchoes.Core;
using NUnit.Framework;

namespace NarrativeEchoes.Inventory.Tests
{
    /// <summary>
    /// 背包容量与跨格堆叠的边界用例（第二周计划 7.4）。
    /// 与 InventoryTests 分开放：那边验证「数量增减与标签」的通用语义，
    /// 这边专门验证「一格放多少、能开几格、满了怎么拒绝」。
    /// 用例中的返回值统一按工程约定解释：Add 返回实际入包数量，Remove 返回实际移除数量。
    /// </summary>
    public class InventoryCapacityTests
    {
        private const string PotionId = "HealthPotion";
        private const string KeyId = "AncientKey";

        private Inventory _inventory;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            // 容量取 3：比 20 更容易在用例里占满，且不改变被测算法
            _inventory = new Inventory(3);
            _inventory.Register(PotionId, 20, new[] { "Healing" });
            _inventory.Register(KeyId, 1, new[] { "KeyItem" });
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        /// <summary>容量小于 1 时钳到 1；不传参数时用默认 20 格。</summary>
        [Test]
        public void Capacity_BelowOne_ClampsToOne()
        {
            Assert.AreEqual(1, new Inventory(0).Capacity);
            Assert.AreEqual(1, new Inventory(-5).Capacity);
            Assert.AreEqual(Inventory.DefaultCapacity, new Inventory().Capacity);
            Assert.AreEqual(20, Inventory.DefaultCapacity);
        }

        /// <summary>用例 2：Add(药水, 0) 返回 0，不占格、数量不变。</summary>
        [Test]
        public void Add_ZeroAmount_ReturnsZeroAndUsesNoSlot()
        {
            Assert.AreEqual(0, _inventory.Add(PotionId, 0));
            Assert.AreEqual(0, _inventory.GetCount(PotionId));
            Assert.AreEqual(0, _inventory.UsedSlots);
        }

        /// <summary>用例 3：Add(药水, -5) 返回 0，不占格、数量不变。</summary>
        [Test]
        public void Add_NegativeAmount_ReturnsZeroAndUsesNoSlot()
        {
            Assert.AreEqual(0, _inventory.Add(PotionId, -5));
            Assert.AreEqual(0, _inventory.GetCount(PotionId));
            Assert.AreEqual(0, _inventory.UsedSlots);
        }

        /// <summary>用例 4：空包放 1 个药水，占一格。</summary>
        [Test]
        public void Add_ToEmptyBag_UsesOneSlot()
        {
            Assert.AreEqual(1, _inventory.Add(PotionId, 1));
            Assert.AreEqual(1, _inventory.UsedSlots);
            Assert.AreEqual(PotionId, _inventory.Slots[0].ItemId);
            Assert.AreEqual(1, _inventory.Slots[0].Amount);
        }

        /// <summary>用例 5：再放 5 个，仍是同一格 ×6，不另开格。</summary>
        [Test]
        public void Add_SameItem_StacksIntoSameSlot()
        {
            _inventory.Add(PotionId, 1);
            Assert.AreEqual(5, _inventory.Add(PotionId, 5));

            Assert.AreEqual(1, _inventory.UsedSlots);
            Assert.AreEqual(6, _inventory.Slots[0].Amount);
        }

        /// <summary>用例 6：已有 18 个（上限 20），再放 5 个 → 第一格补到 20，第二格 3。</summary>
        [Test]
        public void Add_BeyondMaxStack_OpensSecondSlot()
        {
            _inventory.Add(PotionId, 18);

            Assert.AreEqual(5, _inventory.Add(PotionId, 5));

            Assert.AreEqual(2, _inventory.UsedSlots);
            Assert.AreEqual(20, _inventory.Slots[0].Amount);
            Assert.AreEqual(3, _inventory.Slots[1].Amount);
            Assert.AreEqual(23, _inventory.GetCount(PotionId));
        }

        /// <summary>用例 7：空包放 30 个 → 两格，20 + 10。</summary>
        [Test]
        public void Add_ThirtyPotions_FillsTwoSlots()
        {
            Assert.AreEqual(30, _inventory.Add(PotionId, 30));

            Assert.AreEqual(2, _inventory.UsedSlots);
            Assert.AreEqual(20, _inventory.Slots[0].Amount);
            Assert.AreEqual(10, _inventory.Slots[1].Amount);
        }

        /// <summary>用例 8：3 格全被药水占满后，再放钥匙返回 0，格数不变。</summary>
        [Test]
        public void Add_WhenCapacityFull_ReturnsZero()
        {
            _inventory.Add(PotionId, 60);
            Assert.AreEqual(3, _inventory.UsedSlots);

            Assert.AreEqual(0, _inventory.Add(KeyId, 1));

            Assert.AreEqual(3, _inventory.UsedSlots);
            Assert.AreEqual(0, _inventory.GetCount(KeyId));
            Assert.AreEqual(60, _inventory.GetCount(PotionId));
        }

        /// <summary>用例 9：只剩 2 格时放 250 个 → 实际入包 40，剩 210 放不下。</summary>
        [Test]
        public void Add_OnlyTwoSlotsLeft_AcceptsWhatFits()
        {
            _inventory.Add(PotionId, 20);
            Assert.AreEqual(1, _inventory.UsedSlots);

            Assert.AreEqual(40, _inventory.Add(PotionId, 250));

            Assert.AreEqual(3, _inventory.UsedSlots);
            Assert.AreEqual(60, _inventory.GetCount(PotionId));
            Assert.AreEqual(20, _inventory.Slots[0].Amount);
            Assert.AreEqual(20, _inventory.Slots[1].Amount);
            Assert.AreEqual(20, _inventory.Slots[2].Amount);
        }

        /// <summary>用例 10：MaxStack 配 0 时按 1 处理，添加不卡死也不无限开格。</summary>
        [Test]
        public void Add_ZeroMaxStack_FallsBackToOne()
        {
            Inventory inventory = new Inventory(3);
            inventory.Register(PotionId, 0);

            Assert.AreEqual(1, inventory.Add(PotionId, 1));
            Assert.AreEqual(1, inventory.GetCount(PotionId));
            Assert.AreEqual(1, inventory.UsedSlots);

            // 上限 1 已满，第二格再放 1 个，循环能正常推进
            Assert.AreEqual(1, inventory.Add(PotionId, 1));
            Assert.AreEqual(2, inventory.UsedSlots);
            Assert.AreEqual(2, inventory.GetCount(PotionId));
        }

        /// <summary>容量不足导致部分入包时，事件里的数量应是实际入包数而非请求数。</summary>
        [Test]
        public void Add_PartialByCapacity_RaisesEventWithActualAmount()
        {
            _inventory.Add(PotionId, 20);

            ItemAddedEvent received = default;
            int receivedCount = 0;
            Action<ItemAddedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            _inventory.Add(PotionId, 250);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual(PotionId, received.ItemId);
            Assert.AreEqual(40, received.AddedAmount);
            Assert.AreEqual(60, received.TotalAmount);
        }

        /// <summary>跨格移除时先消耗前面的格子：20 / 3 拿掉 5 个 → 15 / 3。</summary>
        [Test]
        public void Remove_AcrossSlots_ConsumesFrontSlotFirst()
        {
            _inventory.Add(PotionId, 23);
            Assert.AreEqual(2, _inventory.UsedSlots);

            Assert.AreEqual(5, _inventory.Remove(PotionId, 5));

            Assert.AreEqual(2, _inventory.UsedSlots);
            Assert.AreEqual(15, _inventory.Slots[0].Amount);
            Assert.AreEqual(3, _inventory.Slots[1].Amount);
            Assert.AreEqual(18, _inventory.GetCount(PotionId));
        }

        /// <summary>跨格移除超过持有量：两格全清，腾出的格位归零。</summary>
        [Test]
        public void Remove_MoreThanOwned_ClearsAllSlots()
        {
            _inventory.Add(PotionId, 23);

            Assert.AreEqual(23, _inventory.Remove(PotionId, 30));

            Assert.AreEqual(0, _inventory.UsedSlots);
            Assert.AreEqual(0, _inventory.GetCount(PotionId));
            Assert.IsTrue(_inventory.Slots.Count == 0);
        }

        /// <summary>单一数据源：GetCount 与 Counts 聚合结果必须一致，格数与总数不能对不上。</summary>
        [Test]
        public void GetCount_And_Counts_AgreeAcrossSlots()
        {
            _inventory.Add(PotionId, 30);
            _inventory.Add(KeyId, 1);

            Assert.AreEqual(30, _inventory.GetCount(PotionId));
            Assert.IsTrue(_inventory.Counts.TryGetValue(PotionId, out int potionTotal));
            Assert.AreEqual(30, potionTotal);

            int slotTotal = 0;
            for (int i = 0; i < _inventory.Slots.Count; i++)
            {
                if (_inventory.Slots[i].ItemId == PotionId)
                    slotTotal += _inventory.Slots[i].Amount;
            }
            Assert.AreEqual(30, slotTotal);
        }

        /// <summary>清空后的格位能被新物品复用，列表不留空洞。</summary>
        [Test]
        public void Slots_AreReusedAfterRemoval()
        {
            Inventory inventory = new Inventory(2);
            inventory.Register(PotionId, 20);
            inventory.Register(KeyId, 1);

            inventory.Add(PotionId, 40);
            Assert.AreEqual(2, inventory.UsedSlots);

            inventory.Remove(PotionId, 40);
            Assert.AreEqual(0, inventory.UsedSlots);

            Assert.AreEqual(1, inventory.Add(KeyId, 1));
            Assert.AreEqual(1, inventory.UsedSlots);
            Assert.AreEqual(KeyId, inventory.Slots[0].ItemId);
            Assert.AreEqual(1, inventory.Slots[0].Amount);
        }

        /// <summary>移除事件里的剩余量应是跨格总数，而不是最后一格的余量。</summary>
        [Test]
        public void Remove_ReportsTotalRemainderAcrossSlots()
        {
            _inventory.Add(PotionId, 25);

            ItemRemovedEvent received = default;
            int receivedCount = 0;
            Action<ItemRemovedEvent> handler = evt =>
            {
                received = evt;
                receivedCount++;
            };
            EventBus.Subscribe(handler);

            _inventory.Remove(PotionId, 22);

            EventBus.Unsubscribe(handler);
            Assert.AreEqual(1, receivedCount);
            Assert.AreEqual(22, received.RemovedAmount);
            Assert.AreEqual(3, received.RemaingAmount);
        }
    }
}
