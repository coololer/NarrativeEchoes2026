using System;
using System.Collections.Generic;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Inventory.Tests
{
    public class InventoryRestoreTests
    {
        private const string PotionId = "HealthPotion";
        private const string KeyId = "AncientKey";

        private GameObject _gameObject;
        private InventoryManager _manager;
        private ItemData _potion;
        private ItemData _key;

        private int _addedEventCount;
        private int _removedEventCount;
        private int _changedEventCount;

        private void OnItemAdded(ItemAddedEvent evt)
            => _addedEventCount++;

        private void OnItemRemoved(ItemRemovedEvent evt)
            => _removedEventCount++;

        private void OnInventoryChanged(InventoryChangedEvent evt)
            => _changedEventCount++;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _addedEventCount = 0;
            _removedEventCount = 0;
            _changedEventCount = 0;

            _potion = CreateItem(PotionId, 20);
            _key = CreateItem(KeyId, 1);

            // 先禁用对象，避免 AddComponent 时 Awake 使用未配置的数据。
            _gameObject = new GameObject("InventoryRestoreTest");
            _gameObject.SetActive(false);

            _manager = _gameObject.AddComponent<InventoryManager>();

            SerializedObject serializedObject =
                new SerializedObject(_manager);

            serializedObject.FindProperty("_capacity").intValue = 5;

            // _itemCatalog 是数组属性，只能先设置长度再逐项赋值，
            // 直接对数组属性写 objectReferenceValue 会产生 "type is not a supported pptr value" 错误日志。
            SerializedProperty catalog = serializedObject.FindProperty("_itemCatalog");
            catalog.arraySize = 2;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue = _potion;
            catalog.GetArrayElementAtIndex(1).objectReferenceValue = _key;

            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            _gameObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<ItemAddedEvent>(OnItemAdded);
            EventBus.Unsubscribe<ItemRemovedEvent>(OnItemRemoved);
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            EventBus.ClearAll();

            if (_gameObject != null)
                UnityEngine.Object.DestroyImmediate(_gameObject);

            if (_potion != null)
                UnityEngine.Object.DestroyImmediate(_potion);

            if (_key != null)
                UnityEngine.Object.DestroyImmediate(_key);
        }

        private ItemData CreateItem(string itemId, int maxStack)
        {
            ItemData item = ScriptableObject.CreateInstance<ItemData>();

            SerializedObject serializedObject = new SerializedObject(item);
            serializedObject.FindProperty("_itemId").stringValue = itemId;
            serializedObject.FindProperty("_displayName").stringValue = itemId;
            serializedObject.FindProperty("_maxStack").intValue = maxStack;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            return item;
        }

        private InventorySaveData CreateSave(params InventorySlotSaveData[] slots)
        {
            return new InventorySaveData
            {
                Capacity = 5,
                Slots = new List<InventorySlotSaveData>(slots)
            };
        }

        private void SubscribeInventoryEvents()
        {
            EventBus.Subscribe<ItemAddedEvent>(OnItemAdded);
            EventBus.Subscribe<ItemRemovedEvent>(OnItemRemoved);
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
        }

        [Test]
        public void Restore_ValidData_PreservesSlotOrderAndAmounts()
        {
            InventorySaveData data = CreateSave(
                new InventorySlotSaveData { ItemId = PotionId, Amount = 8 },
                new InventorySlotSaveData { ItemId = KeyId, Amount = 1 },
                new InventorySlotSaveData { ItemId = PotionId, Amount = 3 }
            );

            Assert.IsTrue(_manager.RestoreFromSave(data));

            Assert.AreEqual(3, _manager.Slots.Count);
            Assert.AreEqual(PotionId, _manager.Slots[0].ItemId);
            Assert.AreEqual(8, _manager.Slots[0].Amount);
            Assert.AreEqual(KeyId, _manager.Slots[1].ItemId);
            Assert.AreEqual(1, _manager.Slots[1].Amount);
            Assert.AreEqual(PotionId, _manager.Slots[2].ItemId);
            Assert.AreEqual(3, _manager.Slots[2].Amount);
        }

        [Test]
        public void Restore_ReplacesExistingInventory_DoesNotMerge()
        {
            _manager.AddItem(PotionId, 5);

            InventorySaveData data = CreateSave(
                new InventorySlotSaveData { ItemId = KeyId, Amount = 1 }
            );

            Assert.IsTrue(_manager.RestoreFromSave(data));

            Assert.AreEqual(1, _manager.Slots.Count);
            Assert.AreEqual(KeyId, _manager.Slots[0].ItemId);
            Assert.AreEqual(1, _manager.GetItemCount(KeyId));
            Assert.AreEqual(0, _manager.GetItemCount(PotionId));
        }

        [Test]
        public void Restore_EmptySlots_ClearsInventory()
        {
            _manager.AddItem(PotionId, 5);

            Assert.IsTrue(_manager.RestoreFromSave(CreateSave()));

            Assert.AreEqual(0, _manager.Slots.Count);
        }

        [Test]
        public void Restore_NullData_ReturnsFalse()
        {
            Assert.IsFalse(_manager.RestoreFromSave(null));
        }

        [Test]
        public void Restore_NullSlots_ReturnsFalseAndPreservesInventory()
        {
            _manager.AddItem(PotionId, 5);

            InventorySaveData data = new InventorySaveData
            {
                Capacity = 5,
                Slots = null
            };

            Assert.IsFalse(_manager.RestoreFromSave(data));
            Assert.AreEqual(5, _manager.GetItemCount(PotionId));
        }

        [Test]
        public void Restore_CapacityMismatch_ReturnsFalse()
        {
            InventorySaveData data = new InventorySaveData
            {
                Capacity = 4,
                Slots = new List<InventorySlotSaveData>()
            };

            Assert.IsFalse(_manager.RestoreFromSave(data));
        }

        [Test]
        public void Restore_TooManySlots_ReturnsFalse()
        {
            InventorySaveData data = new InventorySaveData
            {
                Capacity = 5,
                Slots = new List<InventorySlotSaveData>
                {
                    new InventorySlotSaveData { ItemId = PotionId, Amount = 1 },
                    new InventorySlotSaveData { ItemId = PotionId, Amount = 1 },
                    new InventorySlotSaveData { ItemId = PotionId, Amount = 1 },
                    new InventorySlotSaveData { ItemId = PotionId, Amount = 1 },
                    new InventorySlotSaveData { ItemId = PotionId, Amount = 1 },
                    new InventorySlotSaveData { ItemId = PotionId, Amount = 1 }
                }
            };

            Assert.IsFalse(_manager.RestoreFromSave(data));
        }

        [Test]
        public void Restore_UnknownItem_ReturnsFalse()
        {
            InventorySaveData data = CreateSave(
                new InventorySlotSaveData { ItemId = "MissingItem", Amount = 1 }
            );

            Assert.IsFalse(_manager.RestoreFromSave(data));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(21)]
        public void Restore_InvalidAmount_ReturnsFalse(int amount)
        {
            InventorySaveData data = CreateSave(
                new InventorySlotSaveData { ItemId = PotionId, Amount = amount }
            );

            Assert.IsFalse(_manager.RestoreFromSave(data));
        }

        [Test]
        public void Restore_NullSlot_ReturnsFalse()
        {
            // 注意：CreateSave(null) 会把整个 params 数组传成 null，
            // 这里显式包成含一个 null 元素的数组，测的是「格位条目为空」。
            InventorySaveData data = CreateSave(
                new InventorySlotSaveData[] { null });

            Assert.IsFalse(_manager.RestoreFromSave(data));
        }

        [Test]
        public void Restore_RaisesOnlyInventoryChangedEvent()
        {
            SubscribeInventoryEvents();

            InventorySaveData data = CreateSave(
                new InventorySlotSaveData { ItemId = PotionId, Amount = 5 }
            );

            Assert.IsTrue(_manager.RestoreFromSave(data));

            // 读档不能模拟「获得 / 移除物品」，否则任务进度与拾取提示会被重复触发。
            Assert.AreEqual(0, _addedEventCount);
            Assert.AreEqual(0, _removedEventCount);
            // 但必须广播一次背包变化，让 InventoryUI 等观察者刷新读档后的内容。
            Assert.AreEqual(1, _changedEventCount);
        }

        [Test]
        public void NotifyPreparedRestore_RepeatedCall_RaisesInventoryChangedOnce()
        {
            InventorySaveData data = CreateSave(
                new InventorySlotSaveData { ItemId = PotionId, Amount = 5 }
            );

            Assert.IsTrue(_manager.TryPrepareRestore(
                data,
                out InventoryManager.PreparedRestoreState prepared,
                out string error), error);
            Assert.IsTrue(_manager.ApplyPreparedRestore(prepared));

            SubscribeInventoryEvents();

            Assert.IsTrue(_manager.NotifyPreparedRestore(prepared));
            Assert.IsFalse(_manager.NotifyPreparedRestore(prepared));

            Assert.AreEqual(0, _addedEventCount);
            Assert.AreEqual(0, _removedEventCount);
            Assert.AreEqual(1, _changedEventCount);
        }

        [Test]
        public void Restore_InvalidData_PreservesPreviousInventory()
        {
            _manager.AddItem(PotionId, 7);

            InventorySaveData invalidData = CreateSave(
                new InventorySlotSaveData { ItemId = "MissingItem", Amount = 1 }
            );

            Assert.IsFalse(_manager.RestoreFromSave(invalidData));

            Assert.AreEqual(1, _manager.Slots.Count);
            Assert.AreEqual(PotionId, _manager.Slots[0].ItemId);
            Assert.AreEqual(7, _manager.Slots[0].Amount);
        }
        [Test]
        public void TryPrepareRestore_DoesNotModifyCurrentInventory()
        {
            _manager.AddItem(PotionId, 7);

            InventorySaveData data = CreateSave(
                new InventorySlotSaveData
                {
                    ItemId = KeyId,
                    Amount = 1
                }
            );

            bool success = _manager.TryPrepareRestore(
                data,
                out InventoryManager.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(success, error);
            Assert.IsNotNull(prepared);

            // Prepare 阶段只准备数据，不能改变当前背包。
            Assert.AreEqual(1, _manager.Slots.Count);
            Assert.AreEqual(PotionId, _manager.Slots[0].ItemId);
            Assert.AreEqual(7, _manager.Slots[0].Amount);
        }

        [Test]
        public void ApplyPreparedRestore_ReplacesInventoryWithoutEvents()
        {
            _manager.AddItem(PotionId, 7);

            InventorySaveData data = CreateSave(
                new InventorySlotSaveData
                {
                    ItemId = KeyId,
                    Amount = 1
                },
                new InventorySlotSaveData
                {
                    ItemId = PotionId,
                    Amount = 3
                }
            );

            Assert.IsTrue(_manager.TryPrepareRestore(
                data,
                out InventoryManager.PreparedRestoreState prepared,
                out string error), error);

            SubscribeInventoryEvents();

            Assert.IsTrue(_manager.ApplyPreparedRestore(prepared));

            Assert.AreEqual(2, _manager.Slots.Count);
            Assert.AreEqual(KeyId, _manager.Slots[0].ItemId);
            Assert.AreEqual(1, _manager.Slots[0].Amount);
            Assert.AreEqual(PotionId, _manager.Slots[1].ItemId);
            Assert.AreEqual(3, _manager.Slots[1].Amount);

            Assert.AreEqual(0, _addedEventCount);
            Assert.AreEqual(0, _removedEventCount);
            Assert.AreEqual(0, _changedEventCount);
        }

        [Test]
        public void TryPrepareRestore_InvalidData_PreservesCurrentInventory()
        {
            _manager.AddItem(PotionId, 7);

            InventorySaveData data = CreateSave(
                new InventorySlotSaveData
                {
                    ItemId = "MissingItem",
                    Amount = 1
                }
            );

            bool success = _manager.TryPrepareRestore(
                data,
                out InventoryManager.PreparedRestoreState prepared,
                out string error);

            Assert.IsFalse(success);
            Assert.IsNull(prepared);
            Assert.IsNotEmpty(error);

            Assert.AreEqual(1, _manager.Slots.Count);
            Assert.AreEqual(PotionId, _manager.Slots[0].ItemId);
            Assert.AreEqual(7, _manager.Slots[0].Amount);
        }

        [Test]
        public void ApplyPreparedRestore_CannotApplySameStateTwice()
        {
            InventorySaveData data = CreateSave(
                new InventorySlotSaveData
                {
                    ItemId = KeyId,
                    Amount = 1
                }
            );

            Assert.IsTrue(_manager.TryPrepareRestore(
                data,
                out InventoryManager.PreparedRestoreState prepared,
                out string error), error);

            Assert.IsTrue(_manager.ApplyPreparedRestore(prepared));

            Assert.IsFalse(_manager.ApplyPreparedRestore(prepared));

            Assert.AreEqual(1, _manager.Slots.Count);
            Assert.AreEqual(KeyId, _manager.Slots[0].ItemId);
        }
    }
}