using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Quest.Tests
{
    /// <summary>
    /// 任务奖励发放的测试。核心断言只有两条不变式：
    /// ① 任务 Completed 当且仅当奖励已全部到账；
    /// ② 重复提交不会重复发放。
    /// 部分入包是背包的既有规则（只收能放下的），因此这里刻意构造「容量不足」，
    /// 验证的是「欠玩家的那部分被记住、下次只补发剩余」。
    /// </summary>
    public class QuestRewardTests
    {
        private readonly List<QuestData> _createdQuests = new List<QuestData>();
        private readonly List<ItemData> _createdItems = new List<ItemData>();

        private GameObject _managerObject;
        private QuestManager _questManager;
        private InventoryManager _inventoryManager;

        // EditMode 下 Unity 不驱动 OnEnable，订阅要显式建立（与 QuestEventIntegrationTests 同一手法）
        private static readonly MethodInfo EnableMethod =
            typeof(QuestManager).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _managerObject = new GameObject("QuestRewardTests");
            _questManager = _managerObject.AddComponent<QuestManager>();
            _inventoryManager = _managerObject.AddComponent<InventoryManager>();

            // 任务侧只认序列化引用，不靠查找；测试用 SerializedObject 模拟 Inspector 赋值
            SerializedObject serialized = new SerializedObject(_questManager);
            serialized.FindProperty("_inventoryManager").objectReferenceValue = _inventoryManager;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsNotNull(EnableMethod, "QuestManager 缺少 OnEnable");
            EnableMethod.Invoke(_questManager, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_managerObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_managerObject);
                _managerObject = null;
                _questManager = null;
                _inventoryManager = null;
            }

            for (int i = 0; i < _createdQuests.Count; i++)
            {
                if (_createdQuests[i] != null) UnityEngine.Object.DestroyImmediate(_createdQuests[i]);
            }

            for (int i = 0; i < _createdItems.Count; i++)
            {
                if (_createdItems[i] != null) UnityEngine.Object.DestroyImmediate(_createdItems[i]);
            }

            _createdQuests.Clear();
            _createdItems.Clear();
            EventBus.ClearAll();
        }

        // ---------- 造数 ----------

        /// <summary>配置背包的容量与物品目录。必须在第一次 AddItem 之前调用：初始化是惰性的且只做一次。</summary>
        private void SetupInventory(int capacity, params ItemData[] items)
        {
            SerializedObject serialized = new SerializedObject(_inventoryManager);
            serialized.FindProperty("_capacity").intValue = capacity;

            SerializedProperty catalog = serialized.FindProperty("_itemCatalog");
            catalog.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                catalog.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private ItemData MakeItem(string itemId, int maxStack)
        {
            ItemData data = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_itemId").stringValue = itemId;
            serialized.FindProperty("_displayName").stringValue = itemId;
            serialized.FindProperty("_maxStack").intValue = maxStack;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdItems.Add(data);
            return data;
        }

        /// <summary>
        /// 造一份带奖励的任务配置。目标固定为一个击杀目标，数量 1——
        /// 本文件测的是提交与发奖，目标怎么完成已由 QuestRuntimeTests 覆盖。
        /// </summary>
        private QuestData MakeQuest(
            string questId,
            params QuestItemRewardData[] rewards)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;
            serialized.FindProperty("_allowRepeat").boolValue = false;

            SerializedProperty objectives = serialized.FindProperty("_objectives");
            objectives.arraySize = 1;
            SerializedProperty objective = objectives.GetArrayElementAtIndex(0);
            objective.FindPropertyRelative("ObjectiveId").stringValue = "kill_enemy";
            objective.FindPropertyRelative("ObjectiveType").intValue =
                (int)QuestObjectiveType.KillEnemy;
            objective.FindPropertyRelative("TargetId").stringValue = "Enemy";
            objective.FindPropertyRelative("RequiredAmount").intValue = 1;
            objective.FindPropertyRelative("Description").stringValue = "击败敌人";

            SerializedProperty rewardList = serialized.FindProperty("_itemRewards");
            rewardList.arraySize = rewards.Length;
            for (int i = 0; i < rewards.Length; i++)
            {
                SerializedProperty element = rewardList.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("ItemId").stringValue = rewards[i].ItemId;
                element.FindPropertyRelative("Amount").intValue = rewards[i].Amount;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            _createdQuests.Add(data);
            return data;
        }

        private QuestData MakeQuestWithCollectObjective(string questId)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;

            SerializedProperty objectives = serialized.FindProperty("_objectives");
            objectives.arraySize = 1;
            SerializedProperty objective = objectives.GetArrayElementAtIndex(0);
            objective.FindPropertyRelative("ObjectiveId").stringValue = "collect_potion";
            objective.FindPropertyRelative("ObjectiveType").intValue =
                (int)QuestObjectiveType.CollectItem;
            objective.FindPropertyRelative("TargetId").stringValue = "HealthPotion";
            objective.FindPropertyRelative("RequiredAmount").intValue = 5;
            objective.FindPropertyRelative("Description").stringValue = "收集药水";

            serialized.ApplyModifiedPropertiesWithoutUndo();
            _createdQuests.Add(data);
            return data;
        }

        private static QuestItemRewardData Reward(string itemId, int amount)
        {
            return new QuestItemRewardData { ItemId = itemId, Amount = amount };
        }

        /// <summary>注册、接取，并把唯一目标推满，返回处于 ReadyToTurnIn 的运行时。</summary>
        private QuestRuntime StartQuestReadyToTurnIn(QuestData data)
        {
            Assert.IsTrue(_questManager.RegisterQuest(data), "注册应成功");
            Assert.AreEqual(
                QuestOperationResult.Success,
                _questManager.AcceptQuest(data.QuestId),
                "接取应成功");

            QuestRuntime runtime = _questManager.GetQuestRuntime(data.QuestId);
            Assert.IsNotNull(runtime, "接取后应能取到运行时");

            for (int i = 0; i < runtime.Objectives.Count; i++)
            {
                QuestObjectiveRuntime objective = runtime.Objectives[i];
                runtime.AddProgress(objective.Data.ObjectiveId, objective.RequiredAmount);
            }

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State, "目标推满后应待提交");
            return runtime;
        }

        // ---------- 1. 正常发放 ----------

        [Test]
        public void TurnIn_WithRewards_GrantsConfiguredAmount()
        {
            ItemData potion = MakeItem("HealthPotion", 99);
            SetupInventory(20, potion);

            QuestRuntime runtime = StartQuestReadyToTurnIn(
                MakeQuest("quest_reward", Reward("HealthPotion", 3)));

            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.TurnInQuest("quest_reward"));
            Assert.AreEqual(3, _inventoryManager.GetItemCount("HealthPotion"), "应按配置数量发放");
            Assert.AreEqual(QuestState.Completed, runtime.State);
        }

        [Test]
        public void TurnIn_Repeated_DoesNotGrantTwice()
        {
            ItemData potion = MakeItem("HealthPotion", 99);
            SetupInventory(20, potion);

            StartQuestReadyToTurnIn(MakeQuest("quest_repeat", Reward("HealthPotion", 3)));
            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.TurnInQuest("quest_repeat"));

            Assert.AreEqual(
                QuestOperationResult.AlreadyCompleted,
                _questManager.TurnInQuest("quest_repeat"),
                "已完成的任务再次提交应被状态拦下");
            Assert.AreEqual(3, _inventoryManager.GetItemCount("HealthPotion"), "不应重复发放");
        }

        [Test]
        public void TurnIn_NoRewards_Completes()
        {
            SetupInventory(20);

            QuestRuntime runtime = StartQuestReadyToTurnIn(MakeQuest("quest_no_reward"));

            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.TurnInQuest("quest_no_reward"));
            Assert.AreEqual(QuestState.Completed, runtime.State, "无奖励任务应能正常完成");
            Assert.IsTrue(runtime.AreAllRewardsGranted, "空奖励视为已满足");
        }

        [Test]
        public void TurnIn_MultipleRewards_GrantsEachAmount()
        {
            ItemData potion = MakeItem("HealthPotion", 99);
            ItemData key = MakeItem("AncientKey", 1);
            SetupInventory(20, potion, key);

            StartQuestReadyToTurnIn(MakeQuest("quest_multi",
                Reward("HealthPotion", 2),
                Reward("AncientKey", 1)));

            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.TurnInQuest("quest_multi"));
            Assert.AreEqual(2, _inventoryManager.GetItemCount("HealthPotion"));
            Assert.AreEqual(1, _inventoryManager.GetItemCount("AncientKey"));
        }

        // ---------- 2. 容量不足：停在待提交，只补发剩余 ----------

        [Test]
        public void TurnIn_CapacityInsufficient_KeepsReadyToTurnIn()
        {
            // 2 格 × 每格 2 个 = 最多 4 个，奖励要 5 个
            ItemData potion = MakeItem("HealthPotion", 2);
            SetupInventory(2, potion);

            QuestRuntime runtime = StartQuestReadyToTurnIn(
                MakeQuest("quest_capacity", Reward("HealthPotion", 5)));

            Assert.AreEqual(
                QuestOperationResult.RewardNotGranted,
                _questManager.TurnInQuest("quest_capacity"),
                "放不下时不能把任务判为完成");

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State, "应停在待提交");
            Assert.AreEqual(4, _inventoryManager.GetItemCount("HealthPotion"), "应发放能放下的部分");

            QuestRewardRuntime reward = runtime.FindReward("HealthPotion");
            Assert.IsNotNull(reward);
            Assert.AreEqual(4, reward.GrantedAmount, "已发数量要记账");
            Assert.AreEqual(1, reward.RemainingAmount, "剩余数量要可查");
        }

        [Test]
        public void TurnIn_AfterFreeingSpace_GrantsOnlyRemaining()
        {
            ItemData potion = MakeItem("HealthPotion", 2);
            SetupInventory(2, potion);

            QuestRuntime runtime = StartQuestReadyToTurnIn(
                MakeQuest("quest_refill", Reward("HealthPotion", 5)));

            Assert.AreEqual(
                QuestOperationResult.RewardNotGranted,
                _questManager.TurnInQuest("quest_refill"));

            // 玩家腾出空间：清掉一格（2 个），此时背包只剩 2 个 + 1 空格
            Assert.AreEqual(2, _inventoryManager.RemoveItem("HealthPotion", 2));

            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.TurnInQuest("quest_refill"),
                "空间够了应能完成");

            QuestRewardRuntime reward = runtime.FindReward("HealthPotion");
            Assert.AreEqual(5, reward.GrantedAmount, "累计发放量应正好等于要求，不多不少");
            Assert.AreEqual(0, reward.RemainingAmount);
            Assert.AreEqual(QuestState.Completed, runtime.State);

            // 发放累计 5 个，但玩家中途用掉 2 个，因此当前持有 3 个
            Assert.AreEqual(3, _inventoryManager.GetItemCount("HealthPotion"),
                "断言的是发放记账，不是玩家实际持有量");
        }

        [Test]
        public void TurnIn_WithoutInventoryManager_ReturnsRewardNotGranted()
        {
            // 模拟场景漏配：有奖励却没有发放通道，必须明确失败而不是静默丢奖
            SerializedObject serialized = new SerializedObject(_questManager);
            serialized.FindProperty("_inventoryManager").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            QuestRuntime runtime = StartQuestReadyToTurnIn(
                MakeQuest("quest_no_channel", Reward("HealthPotion", 1)));

            Assert.AreEqual(
                QuestOperationResult.RewardNotGranted,
                _questManager.TurnInQuest("quest_no_channel"));
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
            Assert.IsFalse(runtime.AreAllRewardsGranted);
        }

        // ---------- 3. 发奖不能串到其它任务的收集目标 ----------

        [Test]
        public void TurnIn_RewardGrant_DoesNotAdvanceOtherQuestCollectObjective()
        {
            ItemData potion = MakeItem("HealthPotion", 99);
            SetupInventory(20, potion);

            QuestData collector = MakeQuestWithCollectObjective("quest_collector");
            Assert.IsTrue(_questManager.RegisterQuest(collector));
            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.AcceptQuest("quest_collector"));

            StartQuestReadyToTurnIn(MakeQuest("quest_giver", Reward("HealthPotion", 2)));
            Assert.AreEqual(
                QuestOperationResult.Success, _questManager.TurnInQuest("quest_giver"));

            QuestRuntime runtime = _questManager.GetQuestRuntime("quest_collector");
            QuestObjectiveRuntime objective = runtime.FindObjective("collect_potion");

            // 奖励入包走的是 InventoryChangedEvent / ItemAddedEvent；
            // 收集目标只认 ItemPickedUpEvent，因此 A 任务的奖励不会推进 B 任务
            Assert.AreEqual(0, objective.CurrentAmount, "发奖不应推进其它任务的收集目标");
        }
    }
}
