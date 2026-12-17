using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;

namespace NarrativeEchoes.Narrative.Tests
{
    public class NarrativeConditionTests
    {
        private readonly List<Object> _created = new List<Object>();
        private readonly List<GameObject> _gameObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _gameObjects)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            foreach (Object obj in _created)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }

            _gameObjects.Clear();
            _created.Clear();
        }

        private CharacterStats CreateStats(int willpower)
        {
            CharacterStatsData data = ScriptableObject.CreateInstance<CharacterStatsData>();

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("_willpower").intValue = willpower;
            so.ApplyModifiedPropertiesWithoutUndo();

            _created.Add(data);
            return new CharacterStats(data);
        }

        private InventoryManager CreateInventory()
        {
            ItemData item = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject itemSo = new SerializedObject(item);
            itemSo.FindProperty("_itemId").stringValue = "old_badge";
            itemSo.FindProperty("_maxStack").intValue = 99;
            itemSo.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(item);

            GameObject go = new GameObject("TestInventory");
            go.SetActive(false);
            _gameObjects.Add(go);

            InventoryManager inventory = go.AddComponent<InventoryManager>();

            SerializedObject so = new SerializedObject(inventory);
            so.FindProperty("_itemCatalog").arraySize = 1;
            so.FindProperty("_itemCatalog").GetArrayElementAtIndex(0).objectReferenceValue = item;
            so.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(true);
            return inventory;
        }

        private QuestManager CreateQuestManager()
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject dataSo = new SerializedObject(data);
            dataSo.FindProperty("_questId").stringValue = "quest_ruins";
            dataSo.FindProperty("_questTitle").stringValue = "遗迹调查";
            dataSo.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);

            GameObject go = new GameObject("TestQuestManager");
            go.SetActive(false);
            _gameObjects.Add(go);

            QuestManager manager = go.AddComponent<QuestManager>();
            //测试中通过正式公开接口注册任务 不依赖Inspector初始化时机
            Assert.IsTrue(manager.RegisterQuest(data));
            go.SetActive(true);
            return manager;
        }

        [Test]
        public void WillpowerCondition_MeetsMinimum_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(18), null, null);
            var condition = new WillpowerCondition { MinimumValue = 15 };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void WillpowerCondition_BelowMinimum_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(CreateStats(10), null, null);
            var condition = new WillpowerCondition { MinimumValue = 15 };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void WillpowerCondition_NullContext_ReturnsFalse()
        {
            // Arrange
            var condition = new WillpowerCondition { MinimumValue = 10 };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(null));
        }

        [Test]
        public void HasItemCondition_HasEnoughItems_ReturnsTrue()
        {
            // Arrange
            InventoryManager inventory = CreateInventory();
            Assert.AreEqual(3, inventory.AddItem("old_badge", 3));

            var context = new GameContext(null, inventory, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 2
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void HasItemCondition_NotEnoughItems_ReturnsFalse()
        {
            // Arrange
            InventoryManager inventory = CreateInventory();
            inventory.AddItem("old_badge", 1);

            var context = new GameContext(null, inventory, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 2
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void HasItemCondition_NullInventory_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 1
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_MatchingState_ReturnsTrue()
        {
            // Arrange
            QuestManager quests = CreateQuestManager();
            Assert.AreEqual(QuestOperationResult.Success, quests.AcceptQuest("quest_ruins"));

            var context = new GameContext(null, null, quests);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_NotAccepted_ReturnsFalse()
        {
            // Arrange
            QuestManager quests = CreateQuestManager();

            var context = new GameContext(null, null, quests);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_NullQuestManager_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }
    }
}