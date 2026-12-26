using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;
using NarrativeEchoes.Save;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Save.Tests
{
    /// <summary>
    /// 存档协调器端到端恢复集成测试：
    /// 用真实运行时组件验证「全部 Prepare 通过才 Apply」，
    /// 失败时当前状态与事件完全不变，成功后不重复触发背包/任务业务逻辑。
    /// </summary>
    public class SaveLoadCoordinatorRestoreIntegrationTests
    {
        private const string QuestId = "quest_integration";
        private const string ObjectiveId = "kill_enemy";
        private const string SavedModifierId = "save_attack";

        private readonly List<UnityEngine.Object> _createdAssets =
            new List<UnityEngine.Object>();

        private string _testDirectory;
        private SaveManager _saveManager;

        private GameObject _world;
        private GameObject _playerObject;
        private GameObject _coordinatorObject;

        private CharacterStatsData _statsData;
        private QuestData _questConfig;
        private CharacterStatsController _statsController;
        private PlayerMovement _playerMovement;
        private InventoryManager _inventoryManager;
        private QuestManager _questManager;
        private NarrativePresenter _presenter;
        private GameContext _context;
        private SaveLoadCoordinator _coordinator;
        private bool _questEnabled;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "NarrativeEchoes_RestoreIntegrationTests_" +
                Guid.NewGuid().ToString("N"));
            _saveManager = new SaveManager(_testDirectory);

            _statsData = ScriptableObject.CreateInstance<CharacterStatsData>();
            _createdAssets.Add(_statsData);
            SerializedObject statsDataSerialized = new SerializedObject(_statsData);
            statsDataSerialized.FindProperty("_characterId").stringValue =
                "IntegrationHero";
            statsDataSerialized.FindProperty("_attack").intValue = 20;
            statsDataSerialized.FindProperty("_defense").intValue = 10;
            statsDataSerialized.FindProperty("_speed").intValue = 12;
            statsDataSerialized.ApplyModifiedPropertiesWithoutUndo();

            ItemData healthPotion = CreateItemData("HealthPotion", 10);
            ItemData manaPotion = CreateItemData("ManaPotion", 10);

            _world = new GameObject("RestoreIntegrationTests_World");

            _playerObject = new GameObject("RestoreIntegrationTests_Player");
            _playerObject.transform.SetParent(_world.transform, false);
            _playerObject.AddComponent<CharacterController>();

            _statsController = _playerObject.AddComponent<CharacterStatsController>();
            SerializedObject statsControllerSerialized =
                new SerializedObject(_statsController);
            statsControllerSerialized.FindProperty("_initialData").objectReferenceValue =
                _statsData;
            statsControllerSerialized.ApplyModifiedPropertiesWithoutUndo();
            _playerMovement = _playerObject.AddComponent<PlayerMovement>();

            _inventoryManager = _world.AddComponent<InventoryManager>();
            SerializedObject inventorySerialized =
                new SerializedObject(_inventoryManager);
            inventorySerialized.FindProperty("_capacity").intValue = 12;
            SerializedProperty catalog =
                inventorySerialized.FindProperty("_itemCatalog");
            catalog.arraySize = 2;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue = healthPotion;
            catalog.GetArrayElementAtIndex(1).objectReferenceValue = manaPotion;
            inventorySerialized.ApplyModifiedPropertiesWithoutUndo();

            _questManager = _world.AddComponent<QuestManager>();
            SerializedObject questManagerSerialized =
                new SerializedObject(_questManager);
            questManagerSerialized.FindProperty("_inventoryManager")
                .objectReferenceValue = _inventoryManager;
            questManagerSerialized.ApplyModifiedPropertiesWithoutUndo();

            _questConfig = CreateQuestConfig(QuestId);
            Assert.That(_questManager.RegisterQuest(_questConfig), Is.True);
            InvokeLifecycle(_questManager, "OnEnable");
            _questEnabled = true;

            _presenter = _world.AddComponent<NarrativePresenter>();
            SerializedObject presenterSerialized = new SerializedObject(_presenter);
            presenterSerialized.FindProperty("_statsController")
                .objectReferenceValue = _statsController;
            presenterSerialized.FindProperty("_inventoryManager")
                .objectReferenceValue = _inventoryManager;
            presenterSerialized.FindProperty("_questManager")
                .objectReferenceValue = _questManager;
            presenterSerialized.ApplyModifiedPropertiesWithoutUndo();

            _context = _presenter.GetOrCreateGameContext();
            Assert.That(_context, Is.Not.Null);

            _coordinatorObject =
                new GameObject("RestoreIntegrationTests_Coordinator");
            _coordinator = _coordinatorObject.AddComponent<SaveLoadCoordinator>();
            SetField(_coordinator, "_statsController", _statsController);
            SetField(_coordinator, "_playerMovement", _playerMovement);
            SetField(_coordinator, "_inventoryManager", _inventoryManager);
            SetField(_coordinator, "_questManager", _questManager);
            SetField(_coordinator, "_narrativePresenter", _presenter);
            SetField(_coordinator, "_saveManager", _saveManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (_questEnabled && _questManager != null)
                InvokeLifecycle(_questManager, "OnDisable");
            _questEnabled = false;

            if (_coordinatorObject != null)
                UnityEngine.Object.DestroyImmediate(_coordinatorObject);

            if (_world != null)
                UnityEngine.Object.DestroyImmediate(_world);

            for (int i = 0; i < _createdAssets.Count; i++)
            {
                if (_createdAssets[i] != null)
                    UnityEngine.Object.DestroyImmediate(_createdAssets[i]);
            }
            _createdAssets.Clear();

            if (Directory.Exists(_testDirectory))
                Directory.Delete(_testDirectory, true);

            EventBus.ClearAll();
        }

        [Test]
        public void TryLoad_ValidSave_RestoresAllSystemsWithoutReplayingBusinessLogic()
        {
            PrepareBaselineState();
            _saveManager.Save(1, CreateSavedState());

            EventSpy spy = new EventSpy();
            spy.Subscribe();

            try
            {
                bool loaded = _coordinator.TryLoad(1, out string error);

                Assert.That(loaded, Is.True, error);
                Assert.That(error, Is.Null);

                CharacterStats stats = _statsController.Stats;
                Assert.That(stats.CurrentHP, Is.EqualTo(45));
                Assert.That(stats.CurrentMP, Is.EqualTo(20));
                Assert.That(stats.Modifiers.Count, Is.EqualTo(2));
                Assert.That(stats.Modifiers[0].ModifierId, Is.EqualTo(SavedModifierId));
                Assert.That(stats.Modifiers[0].StatType, Is.EqualTo(StatType.Attack));
                Assert.That(
                    stats.Modifiers[0].ModifierType,
                    Is.EqualTo(ModifierType.Additive));
                Assert.That(stats.Modifiers[0].Value, Is.EqualTo(6));
                Assert.That(stats.Modifiers[1].ModifierId, Is.EqualTo("save_speed"));
                Assert.That(
                    stats.Modifiers[1].ModifierType,
                    Is.EqualTo(ModifierType.Multiplicative));

                Assert.That(
                    _playerObject.transform.position,
                    Is.EqualTo(new Vector3(7f, 8f, -9f)));
                Assert.That(
                    _playerObject.transform.eulerAngles.y,
                    Is.EqualTo(120f).Within(0.01f));

                Assert.That(_inventoryManager.GetItemCount("ManaPotion"), Is.EqualTo(3));
                Assert.That(_inventoryManager.GetItemCount("HealthPotion"), Is.EqualTo(1));
                Assert.That(_inventoryManager.Slots.Count, Is.EqualTo(2));

                QuestRuntime quest = _questManager.GetQuestRuntime(QuestId);
                Assert.That(quest, Is.Not.Null);
                Assert.That(quest.State, Is.EqualTo(QuestState.Completed));
                Assert.That(quest.Objectives[0].CurrentAmount, Is.EqualTo(5));
                Assert.That(quest.Rewards[0].GrantedAmount, Is.EqualTo(2));

                Assert.That(
                    _context.TryGetStoryVariable("guard_trust", out int trust),
                    Is.True);
                Assert.That(trust, Is.EqualTo(4));
                Assert.That(_context.StoryVariables.Count, Is.EqualTo(1));
                Assert.That(
                    _context.TryGetStoryVariable("current_only", out _),
                    Is.False);

                // 读档只通知 UI 重绘：不重播物品获得/移除、拾取、击杀或对话结束事件。
                Assert.That(spy.ItemAdded, Is.EqualTo(0));
                Assert.That(spy.ItemRemoved, Is.EqualTo(0));
                Assert.That(spy.ItemPickedUp, Is.EqualTo(0));
                Assert.That(spy.EnemyKilled, Is.EqualTo(0));
                Assert.That(spy.DialogueClosed, Is.EqualTo(0));
                Assert.That(spy.InventoryChanged, Is.EqualTo(1));
                Assert.That(spy.QuestChanged, Is.EqualTo(1));
            }
            finally
            {
                spy.Unsubscribe();
            }
        }

        [Test]
        public void TryLoad_DuplicateModifierIds_FailsDuringPrepareAndKeepsCurrentState()
        {
            PrepareBaselineState();

            SaveData saved = CreateSavedState();
            saved.PlayerData.Modifiers.Clear();
            saved.PlayerData.Modifiers.Add(new StatModifierSaveData
            {
                ModifierId = "duplicate_mod",
                StatType = (int)StatType.Attack,
                ModifierType = (int)ModifierType.Additive,
                Value = 1
            });
            saved.PlayerData.Modifiers.Add(new StatModifierSaveData
            {
                ModifierId = "duplicate_mod",
                StatType = (int)StatType.Defense,
                ModifierType = (int)ModifierType.Additive,
                Value = 2
            });
            _saveManager.Save(1, saved);
            string savedFileBefore = File.ReadAllText(_saveManager.GetSlotPath(1));

            RuntimeSnapshot before = CaptureSnapshot();
            EventSpy spy = new EventSpy();
            spy.Subscribe();

            try
            {
                bool loaded = _coordinator.TryLoad(1, out string error);

                Assert.That(loaded, Is.False);
                Assert.That(error, Does.Contain("重复"));
                Assert.That(error, Does.Contain("duplicate_mod"));

                AssertSnapshotUnchanged(before, CaptureSnapshot());
                Assert.That(spy.Total, Is.EqualTo(0));
                Assert.That(
                    File.ReadAllText(_saveManager.GetSlotPath(1)),
                    Is.EqualTo(savedFileBefore));
            }
            finally
            {
                spy.Unsubscribe();
            }
        }

        [Test]
        public void TryLoad_InventoryPrepareFailure_DoesNotApplyEarlierPreparedStats()
        {
            PrepareBaselineState();

            SaveData saved = CreateSavedState();
            saved.InventoryData.Capacity = 99;
            _saveManager.Save(1, saved);
            string savedFileBefore = File.ReadAllText(_saveManager.GetSlotPath(1));

            RuntimeSnapshot before = CaptureSnapshot();
            EventSpy spy = new EventSpy();
            spy.Subscribe();

            try
            {
                bool loaded = _coordinator.TryLoad(1, out string error);

                Assert.That(loaded, Is.False);
                Assert.That(error, Does.Contain("容量"));

                AssertSnapshotUnchanged(before, CaptureSnapshot());
                Assert.That(spy.Total, Is.EqualTo(0));
                Assert.That(
                    File.ReadAllText(_saveManager.GetSlotPath(1)),
                    Is.EqualTo(savedFileBefore));
            }
            finally
            {
                spy.Unsubscribe();
            }
        }

        [Test]
        public void TryLoad_NarrativePrepareFailure_KeepsEntireRuntimeStateUnchanged()
        {
            PrepareBaselineState();

            SaveData saved = CreateSavedState();
            saved.NarrativeData.Variables.Clear();
            saved.NarrativeData.Variables.Add(new StoryVariableSaveData
            {
                Key = "guard_trust",
                Value = 4
            });
            saved.NarrativeData.Variables.Add(new StoryVariableSaveData
            {
                Key = "guard_trust",
                Value = 5
            });
            _saveManager.Save(1, saved);
            string savedFileBefore = File.ReadAllText(_saveManager.GetSlotPath(1));

            RuntimeSnapshot before = CaptureSnapshot();
            EventSpy spy = new EventSpy();
            spy.Subscribe();

            try
            {
                bool loaded = _coordinator.TryLoad(1, out string error);

                Assert.That(loaded, Is.False);
                Assert.That(error, Does.Contain("重复"));
                Assert.That(error, Does.Contain("guard_trust"));

                AssertSnapshotUnchanged(before, CaptureSnapshot());
                Assert.That(spy.Total, Is.EqualTo(0));
                Assert.That(
                    File.ReadAllText(_saveManager.GetSlotPath(1)),
                    Is.EqualTo(savedFileBefore));
            }
            finally
            {
                spy.Unsubscribe();
            }
        }

        /// <summary>
        /// 建立与存档内容不同的当前游戏状态，用于验证失败时完整保留、成功时完整替换。
        /// </summary>
        private void PrepareBaselineState()
        {
            CharacterStats stats = _statsController.Stats;
            stats.TakeDamage(30);
            stats.UseMana(10);
            stats.AddModifier(
                new StatModifier(
                    "current_attack",
                    StatType.Attack,
                    ModifierType.Additive,
                    3));

            _inventoryManager.AddItem("HealthPotion", 2);
            _inventoryManager.AddItem("ManaPotion", 1);

            Assert.That(
                _questManager.AcceptQuest(QuestId),
                Is.EqualTo(QuestOperationResult.Success));
            QuestRuntime quest = _questManager.GetQuestRuntime(QuestId);
            Assert.That(quest, Is.Not.Null);
            quest.AddProgress(ObjectiveId, 1);

            _context.SetStoryVariable("guard_trust", 1);
            _context.SetStoryVariable("current_only", 7);

            _playerObject.transform.position = new Vector3(1f, 2f, 3f);
            _playerObject.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
        }

        private RuntimeSnapshot CaptureSnapshot()
        {
            CharacterStats stats = _statsController.Stats;
            QuestRuntime quest = _questManager.GetQuestRuntime(QuestId);

            return new RuntimeSnapshot
            {
                Hp = stats.CurrentHP,
                Mp = stats.CurrentMP,
                ModifierCount = stats.Modifiers.Count,
                ModifierId = stats.Modifiers.Count > 0
                    ? stats.Modifiers[0].ModifierId
                    : null,
                ModifierValue = stats.Modifiers.Count > 0
                    ? stats.Modifiers[0].Value
                    : 0,
                Position = _playerObject.transform.position,
                RotationY = _playerObject.transform.eulerAngles.y,
                HealthPotionCount = _inventoryManager.GetItemCount("HealthPotion"),
                ManaPotionCount = _inventoryManager.GetItemCount("ManaPotion"),
                InventorySlotCount = _inventoryManager.Slots.Count,
                QuestRuntime = quest,
                QuestState = quest != null ? quest.State : QuestState.Locked,
                QuestObjectiveAmount = quest != null
                    ? quest.Objectives[0].CurrentAmount
                    : -1,
                QuestRewardGranted = quest != null
                    ? quest.Rewards[0].GrantedAmount
                    : -1,
                StoryVariableCount = _context.StoryVariables.Count,
                GuardTrust = _context.TryGetStoryVariable("guard_trust", out int trust)
                    ? trust
                    : -1,
                HasCurrentOnly = _context.TryGetStoryVariable("current_only", out _)
            };
        }

        private static void AssertSnapshotUnchanged(
            RuntimeSnapshot before,
            RuntimeSnapshot after)
        {
            Assert.That(after.Hp, Is.EqualTo(before.Hp), "HP 不应改变");
            Assert.That(after.Mp, Is.EqualTo(before.Mp), "MP 不应改变");
            Assert.That(
                after.ModifierCount,
                Is.EqualTo(before.ModifierCount),
                "属性修正数量不应改变");
            Assert.That(
                after.ModifierId,
                Is.EqualTo(before.ModifierId),
                "属性修正内容不应改变");
            Assert.That(
                after.ModifierValue,
                Is.EqualTo(before.ModifierValue),
                "属性修正数值不应改变");

            Assert.That(
                (after.Position - before.Position).sqrMagnitude,
                Is.LessThan(1e-8f),
                "玩家位置不应改变");
            Assert.That(
                after.RotationY,
                Is.EqualTo(before.RotationY).Within(0.001f),
                "玩家朝向不应改变");

            Assert.That(
                after.HealthPotionCount,
                Is.EqualTo(before.HealthPotionCount),
                "HealthPotion 数量不应改变");
            Assert.That(
                after.ManaPotionCount,
                Is.EqualTo(before.ManaPotionCount),
                "ManaPotion 数量不应改变");
            Assert.That(
                after.InventorySlotCount,
                Is.EqualTo(before.InventorySlotCount),
                "背包格位数不应改变");

            Assert.That(
                after.QuestRuntime,
                Is.SameAs(before.QuestRuntime),
                "恢复失败后不应替换任务运行时对象");
            Assert.That(after.QuestState, Is.EqualTo(before.QuestState));
            Assert.That(
                after.QuestObjectiveAmount,
                Is.EqualTo(before.QuestObjectiveAmount));
            Assert.That(
                after.QuestRewardGranted,
                Is.EqualTo(before.QuestRewardGranted));

            Assert.That(
                after.StoryVariableCount,
                Is.EqualTo(before.StoryVariableCount),
                "剧情变量数量不应改变");
            Assert.That(after.GuardTrust, Is.EqualTo(before.GuardTrust));
            Assert.That(after.HasCurrentOnly, Is.EqualTo(before.HasCurrentOnly));
        }

        private ItemData CreateItemData(string itemId, int maxStack)
        {
            ItemData data = ScriptableObject.CreateInstance<ItemData>();
            _createdAssets.Add(data);

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_itemId").stringValue = itemId;
            serialized.FindProperty("_displayName").stringValue = itemId;
            serialized.FindProperty("_maxStack").intValue = maxStack;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        private QuestData CreateQuestConfig(string questId)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            _createdAssets.Add(data);

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;

            SerializedProperty objectives = serialized.FindProperty("_objectives");
            objectives.arraySize = 1;
            SerializedProperty objective = objectives.GetArrayElementAtIndex(0);
            objective.FindPropertyRelative("ObjectiveId").stringValue = ObjectiveId;
            objective.FindPropertyRelative("ObjectiveType").intValue =
                (int)QuestObjectiveType.KillEnemy;
            objective.FindPropertyRelative("TargetId").stringValue = "Enemy_Slime";
            objective.FindPropertyRelative("RequiredAmount").intValue = 5;
            objective.FindPropertyRelative("Description").stringValue = "击败史莱姆";

            SerializedProperty rewards = serialized.FindProperty("_itemRewards");
            rewards.arraySize = 1;
            SerializedProperty reward = rewards.GetArrayElementAtIndex(0);
            reward.FindPropertyRelative("ItemId").stringValue = "HealthPotion";
            reward.FindPropertyRelative("Amount").intValue = 2;

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        private static SaveData CreateSavedState()
        {
            SaveData data = new SaveData();

            data.PlayerData.CurrentHP = 45;
            data.PlayerData.CurrentMP = 20;
            data.PlayerData.PositionX = 7f;
            data.PlayerData.PositionY = 8f;
            data.PlayerData.PositionZ = -9f;
            data.PlayerData.RotationY = 120f;
            data.PlayerData.Modifiers.Add(new StatModifierSaveData
            {
                ModifierId = SavedModifierId,
                StatType = (int)StatType.Attack,
                ModifierType = (int)ModifierType.Additive,
                Value = 6
            });
            data.PlayerData.Modifiers.Add(new StatModifierSaveData
            {
                ModifierId = "save_speed",
                StatType = (int)StatType.Speed,
                ModifierType = (int)ModifierType.Multiplicative,
                Value = 10
            });

            data.InventoryData.Capacity = 12;
            data.InventoryData.Slots.Add(new InventorySlotSaveData
            {
                ItemId = "ManaPotion",
                Amount = 3
            });
            data.InventoryData.Slots.Add(new InventorySlotSaveData
            {
                ItemId = "HealthPotion",
                Amount = 1
            });

            data.QuestData.Quests.Add(new QuestEntrySaveData
            {
                QuestId = QuestId,
                State = (int)QuestState.Completed,
                Objectives = new List<QuestObjectiveSaveData>
                {
                    new QuestObjectiveSaveData
                    {
                        ObjectiveId = ObjectiveId,
                        CurrentAmount = 5
                    }
                },
                Rewards = new List<QuestRewardSaveData>
                {
                    new QuestRewardSaveData
                    {
                        ItemId = "HealthPotion",
                        GrantedAmount = 2
                    }
                }
            });

            data.NarrativeData.Variables.Add(new StoryVariableSaveData
            {
                Key = "guard_trust",
                Value = 4
            });

            return data;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
            field.SetValue(target, value);
        }

        private static void InvokeLifecycle(UnityEngine.Object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(
                method,
                Is.Not.Null,
                $"{target.GetType().Name} 缺少生命周期方法 {methodName}");
            method.Invoke(target, null);
        }

        private sealed class RuntimeSnapshot
        {
            public int Hp;
            public int Mp;
            public int ModifierCount;
            public string ModifierId;
            public int ModifierValue;
            public Vector3 Position;
            public float RotationY;
            public int HealthPotionCount;
            public int ManaPotionCount;
            public int InventorySlotCount;
            public QuestRuntime QuestRuntime;
            public QuestState QuestState;
            public int QuestObjectiveAmount;
            public int QuestRewardGranted;
            public int StoryVariableCount;
            public int GuardTrust;
            public bool HasCurrentOnly;
        }

        private sealed class EventSpy
        {
            public int ItemAdded;
            public int ItemRemoved;
            public int ItemPickedUp;
            public int InventoryChanged;
            public int QuestChanged;
            public int EnemyKilled;
            public int DialogueClosed;

            private Action<ItemAddedEvent> _onItemAdded;
            private Action<ItemRemovedEvent> _onItemRemoved;
            private Action<ItemPickedUpEvent> _onItemPickedUp;
            private Action<InventoryChangedEvent> _onInventoryChanged;
            private Action<QuestChangedEvent> _onQuestChanged;
            private Action<EnemyKilledEvent> _onEnemyKilled;
            private Action<DialogueClosedEvent> _onDialogueClosed;

            public int Total =>
                ItemAdded +
                ItemRemoved +
                ItemPickedUp +
                InventoryChanged +
                QuestChanged +
                EnemyKilled +
                DialogueClosed;

            public void Subscribe()
            {
                _onItemAdded = evt => ItemAdded++;
                _onItemRemoved = evt => ItemRemoved++;
                _onItemPickedUp = evt => ItemPickedUp++;
                _onInventoryChanged = evt => InventoryChanged++;
                _onQuestChanged = evt => QuestChanged++;
                _onEnemyKilled = evt => EnemyKilled++;
                _onDialogueClosed = evt => DialogueClosed++;

                EventBus.Subscribe(_onItemAdded);
                EventBus.Subscribe(_onItemRemoved);
                EventBus.Subscribe(_onItemPickedUp);
                EventBus.Subscribe(_onInventoryChanged);
                EventBus.Subscribe(_onQuestChanged);
                EventBus.Subscribe(_onEnemyKilled);
                EventBus.Subscribe(_onDialogueClosed);
            }

            public void Unsubscribe()
            {
                if (_onItemAdded != null)
                    EventBus.Unsubscribe(_onItemAdded);
                if (_onItemRemoved != null)
                    EventBus.Unsubscribe(_onItemRemoved);
                if (_onItemPickedUp != null)
                    EventBus.Unsubscribe(_onItemPickedUp);
                if (_onInventoryChanged != null)
                    EventBus.Unsubscribe(_onInventoryChanged);
                if (_onQuestChanged != null)
                    EventBus.Unsubscribe(_onQuestChanged);
                if (_onEnemyKilled != null)
                    EventBus.Unsubscribe(_onEnemyKilled);
                if (_onDialogueClosed != null)
                    EventBus.Unsubscribe(_onDialogueClosed);
            }
        }
    }
}
