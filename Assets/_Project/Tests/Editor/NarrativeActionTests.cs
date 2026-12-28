using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;


namespace NarrativeEchoes.Narrative.Tests
{
    /// <summary>
    /// 叙事动作测试：验证动作是否正确调用已有系统，
    /// 并以属性最终值、任务状态作为外部可观察结果。
    /// </summary>
    public class NarrativeActionTests
    {
        private readonly List<CharacterStatsData> _createdStatsData = new List<CharacterStatsData>();
        private readonly List<QuestData> _createdQuestData = new List<QuestData>();
        private readonly List<ItemData> _createdItemData = new List<ItemData>();

        private GameObject _managerObject;
        private QuestManager _questManager;

        private GameObject _inventoryObject;
        private InventoryManager _inventoryManager;

        private CharacterStats _stats;
        private GameContext _context;

        [SetUp]
        public void SetUp()
        {
            CharacterStatsData statsData = MakeStatsData(attack: 20, defense: 10, speed: 12);
            _stats = new CharacterStats(statsData);

            // EditMode 下 AddComponent 不会自动执行 Awake / OnEnable。
            // 本测试直接使用公开的 RegisterQuest，不依赖 Inspector 配置表。
            _managerObject = new GameObject("NarrativeActionTests_QuestManager");
            _questManager = _managerObject.AddComponent<QuestManager>();
            _inventoryManager = CreateInventory();

            _context = new GameContext(_stats, _inventoryManager, _questManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (_inventoryObject != null)
            {
                Object.DestroyImmediate(_inventoryObject);
                _inventoryObject = null;
                _inventoryManager = null;
            }

            if (_managerObject != null)
            {
                Object.DestroyImmediate(_managerObject);
                _managerObject = null;
                _questManager = null;
            }

            foreach (CharacterStatsData data in _createdStatsData)
            {
                if (data != null)
                {
                    Object.DestroyImmediate(data);
                }
            }
            _createdStatsData.Clear();

            foreach (QuestData data in _createdQuestData)
            {
                if (data != null)
                {
                    Object.DestroyImmediate(data);
                }
            }
            _createdQuestData.Clear();

            foreach (ItemData data in _createdItemData)
            {
                if (data != null)
                {
                    Object.DestroyImmediate(data);
                }
            }
            _createdItemData.Clear();
        }

        // =====================================================
        // 测试数据创建
        // =====================================================

        private CharacterStatsData MakeStatsData(int attack, int defense, int speed)
        {
            CharacterStatsData data = ScriptableObject.CreateInstance<CharacterStatsData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_characterId").stringValue = "NarrativeActionTestCharacter";
            serialized.FindProperty("_attack").intValue = attack;
            serialized.FindProperty("_defense").intValue = defense;
            serialized.FindProperty("_speed").intValue = speed;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdStatsData.Add(data);
            return data;
        }

        private QuestData MakeQuest(string questId)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;

            SerializedProperty objectives = serialized.FindProperty("_objectives");
            objectives.arraySize = 1;

            SerializedProperty objective = objectives.GetArrayElementAtIndex(0);
            objective.FindPropertyRelative("ObjectiveId").stringValue = "objective_test";
            objective.FindPropertyRelative("ObjectiveType").intValue = (int)QuestObjectiveType.KillEnemy;
            objective.FindPropertyRelative("TargetId").stringValue = "Enemy_Test";
            objective.FindPropertyRelative("RequiredAmount").intValue = 1;
            objective.FindPropertyRelative("Description").stringValue = "测试目标";

            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdQuestData.Add(data);
            return data;
        }

        private InventoryManager CreateInventory()
        {
            ItemData item = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject itemSo = new SerializedObject(item);
            itemSo.FindProperty("_itemId").stringValue = "old_badge";
            itemSo.FindProperty("_maxStack").intValue = 99;
            itemSo.ApplyModifiedPropertiesWithoutUndo();
            _createdItemData.Add(item);

            _inventoryObject = new GameObject("NarrativeActionTests_InventoryManager");
            _inventoryObject.SetActive(false);

            InventoryManager inventory = _inventoryObject.AddComponent<InventoryManager>();
            SerializedObject so = new SerializedObject(inventory);
            SerializedProperty catalog = so.FindProperty("_itemCatalog");
            catalog.arraySize = 1;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue = item;
            so.ApplyModifiedPropertiesWithoutUndo();

            _inventoryObject.SetActive(true);
            return inventory;
        }

        // =====================================================
        // 一、属性动作测试
        // =====================================================

        [Test]
        public void AddStatModifierAction_AddsAttackBonus()
        {
            // Arrange：准备一个 +5 攻击力的叙事动作。
            var action = new AddStatModifierAction
            {
                ModifierId = "Story_Attack_Bonus",
                StatType = StatType.Attack,
                ModifierType = ModifierType.Additive,
                Value = 5
            };

            Assert.AreEqual(20, _stats.Attack);

            // Act：执行叙事动作。
            action.Execute(_context);

            // Assert：最终攻击力从 20 变为 25。
            Assert.AreEqual(25, _stats.Attack);
        }

        [Test]
        public void RemoveStatModifierAction_RemovesSpecifiedModifier()
        {
            // Arrange
            var addAction = new AddStatModifierAction
            {
                ModifierId = "Story_Attack_Bonus",
                StatType = StatType.Attack,
                ModifierType = ModifierType.Additive,
                Value = 5
            };
            addAction.Execute(_context);
            Assert.AreEqual(25, _stats.Attack);

            // Act：移除指定 ID 的修正。
            var removeAction = new RemoveStatModifierAction { ModifierId = "Story_Attack_Bonus" };
            removeAction.Execute(_context);

            // Assert：攻击力恢复到基础值。
            Assert.AreEqual(20, _stats.Attack);
        }

        [Test]
        public void RemoveStatModifierAction_UnknownId_DoesNotChangeStat()
        {
            // Arrange
            var addAction = new AddStatModifierAction
            {
                ModifierId = "Existing_Bonus",
                StatType = StatType.Attack,
                ModifierType = ModifierType.Additive,
                Value = 5
            };
            addAction.Execute(_context);

            // Act：移除一个不存在的 ID。
            var removeAction = new RemoveStatModifierAction { ModifierId = "Unknown_Bonus" };
            removeAction.Execute(_context);

            // Assert：攻击力不受影响。
            Assert.AreEqual(25, _stats.Attack);
        }

        [Test]
        public void AddStatModifierAction_DuplicateId_DoesNotStack()
        {
            // Arrange & Act：连续两次使用相同 ID 添加修正。
            var firstAction = new AddStatModifierAction
            {
                ModifierId = "Duplicate_Bonus",
                StatType = StatType.Attack,
                ModifierType = ModifierType.Additive,
                Value = 5
            };
            firstAction.Execute(_context);

            var secondAction = new AddStatModifierAction
            {
                ModifierId = "Duplicate_Bonus",
                StatType = StatType.Attack,
                ModifierType = ModifierType.Additive,
                Value = 5
            };
            secondAction.Execute(_context);

            // Assert：同一 ID 不允许重复添加，不能变成 30。
            Assert.AreEqual(25, _stats.Attack);
        }

        // =====================================================
        // 二、任务动作测试
        // =====================================================

        [Test]
        public void AcceptQuestAction_AcceptsRegisteredQuest()
        {
            // Arrange
            QuestData data = MakeQuest("quest_accept_action");
            Assert.IsTrue(_questManager.RegisterQuest(data));

            var action = new AcceptQuestAction { QuestId = "quest_accept_action" };

            // Act：通过叙事动作接取任务。
            action.Execute(_context);

            // Assert：任务进入 InProgress。
            Assert.IsTrue(_questManager.TryGetQuestState("quest_accept_action", out QuestState state));
            Assert.AreEqual(QuestState.InProgress, state);
        }

        [Test]
        public void AcceptQuestAction_AlreadyAccepted_KeepsQuestInProgress()
        {
            // Arrange：任务已在进行中时再次执行接取动作（重复交谈走到同一事件节点）
            QuestData data = MakeQuest("quest_accept_repeat");
            Assert.IsTrue(_questManager.RegisterQuest(data));
            var action = new AcceptQuestAction { QuestId = "quest_accept_repeat" };

            // Act
            action.Execute(_context);
            action.Execute(_context);

            // Assert：保持进行中且不产生新的运行时。
            Assert.IsTrue(_questManager.TryGetQuestState(
                "quest_accept_repeat", out QuestState state));
            Assert.AreEqual(QuestState.InProgress, state);
        }

        [Test]
        public void TurnInQuestAction_TurnsInCompletedQuest()
        {
            // Arrange
            QuestData data = MakeQuest("quest_turn_in_action");
            Assert.IsTrue(_questManager.RegisterQuest(data));
            _questManager.AcceptQuest("quest_turn_in_action");

            // 直接推进运行时目标，准备待提交状态。
            QuestRuntime runtime = _questManager.GetQuestRuntime("quest_turn_in_action");
            Assert.IsNotNull(runtime);
            runtime.AddProgress("objective_test", 1);
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);

            var action = new TurnInQuestAction { QuestId = "quest_turn_in_action" };

            // Act：通过叙事动作提交任务。
            action.Execute(_context);

            // Assert：无物品奖励的任务可以直接完成。
            Assert.AreEqual(QuestState.Completed, runtime.State);
        }

        [Test]
        public void FailQuestAction_FailsInProgressQuest()
        {
            // Arrange
            QuestData data = MakeQuest("quest_fail_action");
            Assert.IsTrue(_questManager.RegisterQuest(data));
            _questManager.AcceptQuest("quest_fail_action");

            var action = new FailQuestAction { QuestId = "quest_fail_action" };

            // Act：通过叙事动作使任务失败。
            action.Execute(_context);

            // Assert：任务进入 Failed。
            Assert.IsTrue(_questManager.TryGetQuestState("quest_fail_action", out QuestState state));
            Assert.AreEqual(QuestState.Failed, state);
        }

        [Test]
        public void AcceptQuestAction_UnknownQuest_DoesNotCreateRuntime()
        {
            // Arrange & Act：接取一个未注册的任务。
            var action = new AcceptQuestAction { QuestId = "quest_not_registered" };
            action.Execute(_context);

            // Assert：未注册的任务不能凭空创建运行时对象。
            Assert.IsNull(_questManager.GetQuestRuntime("quest_not_registered"));
        }

        // =====================================================
        // 三、物品动作测试
        // =====================================================

        [Test]
        public void RemoveItemAction_RemovesRequestedAmount()
        {
            // Arrange
            Assert.AreEqual(3, _inventoryManager.AddItem("old_badge", 3));
            var action = new RemoveItemAction { ItemId = "old_badge", Amount = 2 };

            // Act：通过叙事动作移除 2 个物品。
            action.Execute(_context);

            // Assert：背包只剩 1 个。
            Assert.AreEqual(1, _inventoryManager.GetItemCount("old_badge"));
        }

        [Test]
        public void RemoveItemAction_RequestMoreThanOwned_RemovesOnlyOwnedAmount()
        {
            // Arrange
            Assert.AreEqual(2, _inventoryManager.AddItem("old_badge", 2));
            var action = new RemoveItemAction { ItemId = "old_badge", Amount = 5 };

            // Act：请求移除 5 个，但只持有 2 个。
            action.Execute(_context);

            // Assert：按持有量全部移除，不会出现负数或残留。
            Assert.AreEqual(0, _inventoryManager.GetItemCount("old_badge"));
        }

        [Test]
        public void RemoveItemAction_InvalidArguments_DoNotChangeInventory()
        {
            // Arrange
            Assert.AreEqual(2, _inventoryManager.AddItem("old_badge", 2));

            // Act
            new RemoveItemAction { ItemId = "old_badge", Amount = 0 }.Execute(_context);
            new RemoveItemAction { ItemId = "old_badge", Amount = -1 }.Execute(_context);
            new RemoveItemAction { ItemId = "  ", Amount = 1 }.Execute(_context);

            // Assert
            Assert.AreEqual(2, _inventoryManager.GetItemCount("old_badge"));
        }

        [Test]
        public void RemoveItemAction_NullInventory_DoesNotThrow()
        {
            // Arrange
            var contextWithoutInventory = new GameContext(_stats, null, _questManager);
            var action = new RemoveItemAction { ItemId = "old_badge", Amount = 1 };

            // Act & Assert
            Assert.DoesNotThrow(() => action.Execute(contextWithoutInventory));
        }
    }
}