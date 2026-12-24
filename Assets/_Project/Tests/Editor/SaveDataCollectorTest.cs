using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;

namespace NarrativeEchoes.Save.Tests
{
    public class SaveDataCollectorTests
    {
        private readonly List<CharacterStatsData> _created = new List<CharacterStatsData>();
        private CharacterStatsData _statsData;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _statsData = MakeStatsData();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();

            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                    UnityEngine.Object.DestroyImmediate(_created[i]);
            }

            _created.Clear();
        }

        private CharacterStatsData MakeStatsData()
        {
            CharacterStatsData data = ScriptableObject.CreateInstance<CharacterStatsData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_characterId").stringValue = "SaveTestCharacter";
            serialized.FindProperty("_attack").intValue = 20;
            serialized.FindProperty("_defense").intValue = 10;
            serialized.FindProperty("_speed").intValue = 12;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _created.Add(data);
            return data;
        }

        [Test]
        public void CapturePlayer_SavesCurrentHealthAndMana()
        {
            CharacterStats stats = new CharacterStats(_statsData);
            stats.TakeDamage(30);
            stats.UseMana(10);

            GameObject player = new GameObject("SaveTestPlayer");

            try
            {
                PlayerSaveData data = SaveDataCollector.CapturePlayer(stats, player.transform);
                Assert.AreEqual(stats.CurrentHP, data.CurrentHP);
                Assert.AreEqual(stats.CurrentMP, data.CurrentMP);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void CapturePlayer_SavesModifiers()
        {
            CharacterStats stats = new CharacterStats(_statsData);
            stats.AddModifier(new StatModifier("Test_Attack_Bonus", StatType.Attack, ModifierType.Additive, 5));

            GameObject player = new GameObject("SaveTestPlayer");

            try
            {
                PlayerSaveData data = SaveDataCollector.CapturePlayer(stats, player.transform);
                Assert.AreEqual(1, data.Modifiers.Count);

                StatModifierSaveData modifier = data.Modifiers[0];
                Assert.AreEqual("Test_Attack_Bonus", modifier.ModifierId);
                Assert.AreEqual((int)StatType.Attack, modifier.StatType);
                Assert.AreEqual((int)ModifierType.Additive, modifier.ModifierType);
                Assert.AreEqual(5, modifier.Value);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void CapturePlayer_SavesPositionAndRotation()
        {
            CharacterStats stats = new CharacterStats(_statsData);
            GameObject player = new GameObject("SaveTestPlayer");

            try
            {
                player.transform.position = new Vector3(3, 4, 5);
                player.transform.rotation = Quaternion.Euler(0, 90, 0);

                PlayerSaveData data = SaveDataCollector.CapturePlayer(stats, player.transform);
                Assert.AreEqual(3f, data.PositionX);
                Assert.AreEqual(4f, data.PositionY);
                Assert.AreEqual(5f, data.PositionZ);
                Assert.AreEqual(90f, data.RotationY, 0.01f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void CapturePlayer_NullArguments_Throws()
        {
            GameObject player = new GameObject("SaveTestPlayer");

            try
            {
                Assert.Throws<ArgumentNullException>(() => SaveDataCollector.CapturePlayer(null, player.transform));

                CharacterStats stats = new CharacterStats(_statsData);
                Assert.Throws<ArgumentNullException>(() => SaveDataCollector.CapturePlayer(stats, null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void CaptureInventory_PreservesCapacityAndSlotOrder()
        {
            GameObject managerObject = new GameObject("SaveTestInventoryManager");

            try
            {
                InventoryManager manager = managerObject.AddComponent<InventoryManager>();

                // 通过反射设置容量与物品配置，沿用正式 InventoryManager 初始化逻辑。
                SerializedObject serialized = new SerializedObject(manager);
                serialized.FindProperty("_capacity").intValue = 5;

                ItemData potion = ScriptableObject.CreateInstance<ItemData>();
                ItemData key = ScriptableObject.CreateInstance<ItemData>();

                SerializedObject potionSerialized = new SerializedObject(potion);
                potionSerialized.FindProperty("_itemId").stringValue = "HealthPotion";
                potionSerialized.FindProperty("_maxStack").intValue = 10;
                potionSerialized.ApplyModifiedPropertiesWithoutUndo();

                SerializedObject keySerialized = new SerializedObject(key);
                keySerialized.FindProperty("_itemId").stringValue = "AncientKey";
                keySerialized.FindProperty("_maxStack").intValue = 3;
                keySerialized.ApplyModifiedPropertiesWithoutUndo();

                serialized.FindProperty("_itemCatalog").arraySize = 2;
                serialized.FindProperty("_itemCatalog").GetArrayElementAtIndex(0).objectReferenceValue = potion;
                serialized.FindProperty("_itemCatalog").GetArrayElementAtIndex(1).objectReferenceValue = key;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                // 先确保初始化完成，再添加测试物品。
                Assert.AreEqual(5, manager.Capacity);

                manager.AddItem("HealthPotion", 7);
                manager.AddItem("AncientKey", 2);
                manager.AddItem("HealthPotion", 4);

                InventorySaveData data = SaveDataCollector.CaptureInventory(manager);
                Assert.AreEqual(5, data.Capacity);
                Assert.AreEqual(3, data.Slots.Count);

                Assert.AreEqual("HealthPotion", data.Slots[0].ItemId);
                Assert.AreEqual(10, data.Slots[0].Amount);

                Assert.AreEqual("AncientKey", data.Slots[1].ItemId);
                Assert.AreEqual(2, data.Slots[1].Amount);

                Assert.AreEqual("HealthPotion", data.Slots[2].ItemId);
                Assert.AreEqual(1, data.Slots[2].Amount);

                UnityEngine.Object.DestroyImmediate(potion);
                UnityEngine.Object.DestroyImmediate(key);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(managerObject);
            }
        }

        [Test]
        public void CaptureInventory_DoesNotRaiseInventoryEvents()
        {
            GameObject managerObject = new GameObject("SaveTestInventoryManager");
            ItemData potion = ScriptableObject.CreateInstance<ItemData>();

            try
            {
                SerializedObject serialized = new SerializedObject(managerObject.AddComponent<InventoryManager>());

                SerializedObject potionSerialized = new SerializedObject(potion);
                potionSerialized.FindProperty("_itemId").stringValue = "HealthPotion";
                potionSerialized.FindProperty("_maxStack").intValue = 10;
                potionSerialized.ApplyModifiedPropertiesWithoutUndo();

                serialized.FindProperty("_itemCatalog").arraySize = 1;
                serialized.FindProperty("_itemCatalog").GetArrayElementAtIndex(0).objectReferenceValue = potion;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                InventoryManager manager = managerObject.GetComponent<InventoryManager>();
                manager.AddItem("HealthPotion", 3);

                int itemAddedCount = 0;
                int inventoryChangedCount = 0;

                Action<ItemAddedEvent> itemHandler = evt => itemAddedCount++;
                Action<InventoryChangedEvent> inventoryHandler = evt => inventoryChangedCount++;

                EventBus.Subscribe(itemHandler);
                EventBus.Subscribe(inventoryHandler);

                SaveDataCollector.CaptureInventory(manager);

                EventBus.Unsubscribe(itemHandler);
                EventBus.Unsubscribe(inventoryHandler);

                Assert.AreEqual(0, itemAddedCount);
                Assert.AreEqual(0, inventoryChangedCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(potion);
                UnityEngine.Object.DestroyImmediate(managerObject);
            }
        }
    }
}