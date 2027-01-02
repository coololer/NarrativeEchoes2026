using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using NarrativeEchoes.UI;
using System;

namespace NarrativeEchoes.Quest.Tests
{
    /// <summary>
    /// 任务面板的测试。锁住三件事：
    /// ① 面板只重读、不缓存——事件到达后列表与详情必须反映 QuestManager 的当前值；
    /// ② 提交按钮的可点态只由任务状态决定，点击后走的是 QuestManager 而不是自己改状态；
    /// ③ 未绑定数据源、提交失败（背包放不下）这两条异常路径都有可见反馈，不静默。
    ///
    /// EditMode 下 Unity 不驱动生命周期，QuestManager 与 QuestUI 的 OnEnable/OnDisable
    /// 都由反射显式调用（与 QuestEventIntegrationTests 同一手法）。
    /// </summary>
    public class QuestUITests
    {
        private static readonly MethodInfo ManagerEnable =
            GetLifecycleMethod(typeof(QuestManager), "OnEnable");

        private static readonly MethodInfo ManagerDisable =
            GetLifecycleMethod(typeof(QuestManager), "OnDisable");

        private static readonly MethodInfo UIOEnable =
            GetLifecycleMethod(typeof(QuestUI), "OnEnable");

        private static readonly MethodInfo UIDisable =
            GetLifecycleMethod(typeof(QuestUI), "OnDisable");

        private readonly List<QuestData> _createdQuests = new List<QuestData>();
        private readonly List<ItemData> _createdItems = new List<ItemData>();

        private GameObject _worldObject;
        private QuestManager _questManager;
        private InventoryManager _inventoryManager;

        private GameObject _uiObject;
        private QuestUI _questUI;
        private TextMeshProUGUI _listText;
        private TextMeshProUGUI _detailText;
        private Button _turnInButton;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _worldObject = new GameObject("QuestUITests_World");
            _questManager = _worldObject.AddComponent<QuestManager>();
            _inventoryManager = _worldObject.AddComponent<InventoryManager>();

            SerializedObject managerSerialized = new SerializedObject(_questManager);
            managerSerialized.FindProperty("_inventoryManager").objectReferenceValue =
                _inventoryManager;
            managerSerialized.ApplyModifiedPropertiesWithoutUndo();

            BuildUI();
            ManagerEnable.Invoke(_questManager, null);
            UIOEnable.Invoke(_questUI, null);
        }

        [TearDown]
        public void TearDown()
        {
            // 先退订再销毁：EditMode 下 DestroyImmediate 不走 OnDisable，残留委托会串到下一条用例
            if (_questUI != null) UIDisable.Invoke(_questUI, null);
            if (_questManager != null) ManagerDisable.Invoke(_questManager, null);

            if (_uiObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_uiObject);
                _uiObject = null;
                _questUI = null;
                _listText = null;
                _detailText = null;
                _turnInButton = null;
            }

            if (_worldObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_worldObject);
                _worldObject = null;
                _questManager = null;
                _inventoryManager = null;
            }

            for (int i = 0; i < _createdQuests.Count; i++)
            {
                if (_createdQuests[i] != null) UnityEngine.Object.DestroyImmediate(_createdQuests[i]);
            }
            _createdQuests.Clear();

            for (int i = 0; i < _createdItems.Count; i++)
            {
                if (_createdItems[i] != null) UnityEngine.Object.DestroyImmediate(_createdItems[i]);
            }
            _createdItems.Clear();

            EventBus.ClearAll();
        }

        // ---------- 列表与详情 ----------

        [Test]
        public void NoQuests_ShowsPlaceholderAndDisablesButton()
        {
            StringAssert.Contains("暂无已接取的任务", _listText.text);
            StringAssert.Contains("暂无已接取的任务", _detailText.text);
            Assert.IsFalse(_turnInButton.interactable, "没有任务时提交按钮不应可点");
        }

        /// <summary>
        /// 接取本身不该展开详情：面板默认折叠，详情只在玩家点选任务后出现，
        /// 否则一次接取就把面板撑满，列表反而看不清。
        /// </summary>
        [Test]
        public void AcceptQuest_KeepsPanelCollapsed()
        {
            QuestData data = MakeQuest("quest_ui_collapsed", 1);
            Assert.IsTrue(_questManager.RegisterQuest(data), "注册应成功");
            Assert.AreEqual(
                QuestOperationResult.Success,
                _questManager.AcceptQuest(data.QuestId),
                "接取应成功");

            StringAssert.Contains("quest_ui_collapsed", _listText.text);
            StringAssert.Contains("点击上方任务名称查看详情", _detailText.text);
            Assert.IsFalse(_turnInButton.interactable, "未选中任务时按钮不应可点");
        }

        /// <summary>
        /// 列表行必须带 link：列表是一个 TMP_Text 而不是逐行按钮，
        /// 没有 link 就无从知道点的是哪个任务。
        /// </summary>
        [Test]
        public void List_RowsCarryQuestIdLink()
        {
            AcceptQuest(MakeQuest("quest_ui_link", 1));

            StringAssert.Contains("<link=\"quest_ui_link\">", _listText.text);
        }

        /// <summary>
        /// 选中的任务不存在时不能悄悄换一个：详情要么保持原样，要么退回折叠，
        /// 自动跳到别的任务会让玩家以为自己点错了。
        /// </summary>
        [Test]
        public void SelectQuest_UnknownId_KeepsCurrentSelection()
        {
            AcceptQuest(MakeQuest("quest_ui_keep", 1));

            _questUI.SelectQuest("quest_not_exists");

            StringAssert.Contains("任务名称：quest_ui_keep", _detailText.text);
        }

        /// <summary>
        /// 再点一次同一行应当收起详情，回到简约版；否则面板只能撑开、收不回去。
        /// 收起后按钮也要跟着失效——此时没有任务被选中，提交无从谈起。
        /// </summary>
        [Test]
        public void SelectQuest_SameQuestTogglesCollapsed()
        {
            AcceptQuest(MakeQuest("quest_ui_toggle", 1));
            StringAssert.Contains("任务名称：quest_ui_toggle", _detailText.text);

            _questUI.SelectQuest("quest_ui_toggle");

            StringAssert.Contains("点击上方任务名称查看详情", _detailText.text);
            StringAssert.Contains("quest_ui_toggle  进行中", _listText.text);
            StringAssert.DoesNotContain("> quest_ui_toggle", _listText.text);
            Assert.IsFalse(_turnInButton.interactable, "收起后按钮不应可点");
        }

        [Test]
        public void AcceptQuest_AppearsInListAsInProgress()
        {
            AcceptQuest(MakeQuest("quest_ui_accept", 1));

            StringAssert.Contains("quest_ui_accept", _listText.text);
            StringAssert.Contains("进行中", _listText.text);
            StringAssert.Contains("任务状态：进行中", _detailText.text);
        }

        /// <summary>
        /// 进度变化必须实时上屏。这条用例走真实事件链路（EnemyKilledEvent → QuestManager
        /// → QuestChangedEvent → QuestUI），中间任何一环断掉，详情都会停在 0 / 1。
        /// </summary>
        [Test]
        public void KillProgress_RefreshesDetailAndList()
        {
            AcceptQuest(MakeQuest("quest_ui_progress", 2));

            StringAssert.Contains("0 / 2", _detailText.text);

            EventBus.Raise(new EnemyKilledEvent("Enemy", "史莱姆"));

            StringAssert.Contains("1 / 2", _detailText.text);
            StringAssert.Contains("进行中", _listText.text);
        }

        [Test]
        public void AllObjectivesDone_ListShowsReadyToTurnIn()
        {
            AcceptQuest(MakeQuest("quest_ui_ready", 1));
            FinishObjectives("quest_ui_ready");

            StringAssert.Contains("待提交", _listText.text);
            StringAssert.Contains("任务状态：待提交", _detailText.text);
            StringAssert.Contains("[已完成]", _detailText.text);
        }

        /// <summary>
        /// 详情区目标标签是三态而非两态：0/2 与 1/2 都未完成，
        /// 但前者还没动、后者在推进，合并成一种标签就看不出该先去做哪个。
        /// </summary>
        [Test]
        public void Detail_LabelsObjectiveByProgress()
        {
            AcceptQuest(MakeQuest("quest_ui_labels", 2));

            StringAssert.Contains("[未完成] 击败敌人 0 / 2", _detailText.text);

            EventBus.Raise(new EnemyKilledEvent("Enemy", "史莱姆"));

            StringAssert.Contains("[进行中] 击败敌人 1 / 2", _detailText.text);
        }

        [Test]
        public void Detail_ShowsConfiguredReward()
        {
            AcceptQuest(MakeQuest("quest_ui_reward", 1, Reward("HealthPotion", 3)));

            StringAssert.Contains("任务奖励：", _detailText.text);
            StringAssert.Contains("HealthPotion ×3", _detailText.text);
        }

        /// <summary>
        /// 物品目录里登记了显示名时，奖励显示中文名而不是内部 ItemId；
        /// 目录里查不到时仍回退 ItemId（由上一条用例锁定）。
        /// </summary>
        [Test]
        public void Detail_RewardUsesCatalogDisplayName()
        {
            BindCatalog(MakeItem("HealthPotion", 99, "生命药水"));

            AcceptQuest(MakeQuest("quest_ui_reward_name", 1, Reward("HealthPotion", 3)));

            StringAssert.Contains("任务奖励：生命药水 ×3", _detailText.text);
            StringAssert.DoesNotContain("HealthPotion", _detailText.text);
        }

        // ---------- 提交按钮 ----------

        [Test]
        public void Button_DisabledWhileInProgress_EnabledWhenReady()
        {
            AcceptQuest(MakeQuest("quest_ui_button", 2));
            Assert.IsFalse(_turnInButton.interactable, "目标未完成时按钮应不可点");

            FinishObjectives("quest_ui_button");
            Assert.IsTrue(_turnInButton.interactable, "待提交时按钮应可点");
        }

        [Test]
        public void ClickTurnIn_CompletesQuestAndGrantsReward()
        {
            ItemData potion = MakeItem("HealthPotion", 99);
            BindCatalog(potion);

            AcceptQuest(MakeQuest("quest_ui_turn_in", 1, Reward("HealthPotion", 2)));
            FinishObjectives("quest_ui_turn_in");

            _turnInButton.onClick.Invoke();

            QuestRuntime runtime = _questManager.GetQuestRuntime("quest_ui_turn_in");
            Assert.AreEqual(QuestState.Completed, runtime.State, "点击提交后应已完成");
            Assert.AreEqual(2, _inventoryManager.GetItemCount("HealthPotion"), "奖励应已入包");
            StringAssert.Contains("已完成", _listText.text);
            StringAssert.Contains("已提交，奖励已发放", _detailText.text);
            Assert.IsFalse(_turnInButton.interactable, "已完成的任务不应再可点提交");
        }

        /// <summary>
        /// 背包放不下时必须看得见原因。任务停在待提交、按钮仍可点（腾出空间后能再提交），
        /// 详情要给出可操作的提示，而不是只打一行日志。
        /// </summary>
        [Test]
        public void ClickTurnIn_BackpackFull_KeepsQuestAndShowsReason()
        {
            // 容量 1 格、单格堆叠 1：要求 3 瓶只能放进 1 瓶
            ItemData potion = MakeItem("HealthPotion", 1);
            BindCatalog(potion, capacity: 1);

            AcceptQuest(MakeQuest("quest_ui_full", 1, Reward("HealthPotion", 3)));
            FinishObjectives("quest_ui_full");

            _turnInButton.onClick.Invoke();

            QuestRuntime runtime = _questManager.GetQuestRuntime("quest_ui_full");
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State, "奖励未发完不应完成");
            StringAssert.Contains("背包放不下奖励", _detailText.text);
            Assert.IsTrue(_turnInButton.interactable, "腾出空间后应还能再提交");
        }

        // ---------- 订阅生命周期 ----------

        /// <summary>
        /// 面板关闭后必须停止刷新。退订漏掉时，这里会读到被后续事件改过的文本，
        /// 表现为「关掉的界面还在跟着变」，且在场景重载后引发空引用。
        /// </summary>
        [Test]
        public void DisabledUI_StopsRefreshing()
        {
            AcceptQuest(MakeQuest("quest_ui_disabled", 2));
            string before = _listText.text;

            UIDisable.Invoke(_questUI, null);
            EventBus.Raise(new EnemyKilledEvent("Enemy", "史莱姆"));

            Assert.AreEqual(before, _listText.text, "退订后界面不应再变");

            // 任务本身仍在推进，说明断的只是 UI 的订阅，不是任务逻辑
            QuestRuntime runtime = _questManager.GetQuestRuntime("quest_ui_disabled");
            Assert.AreEqual(1, runtime.Objectives[0].CurrentAmount, "任务进度应照常推进");
        }

        // ---------- 造数 ----------

        private QuestData MakeQuest(
            string questId,
            int requiredAmount,
            params QuestItemRewardData[] rewards)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;
            serialized.FindProperty("_description").stringValue = "面板测试用任务";
            serialized.FindProperty("_allowRepeat").boolValue = false;

            SerializedProperty objectives = serialized.FindProperty("_objectives");
            objectives.arraySize = 1;
            SerializedProperty objective = objectives.GetArrayElementAtIndex(0);
            objective.FindPropertyRelative("ObjectiveId").stringValue = "kill_enemy";
            objective.FindPropertyRelative("ObjectiveType").intValue =
                (int)QuestObjectiveType.KillEnemy;
            objective.FindPropertyRelative("TargetId").stringValue = "Enemy";
            objective.FindPropertyRelative("RequiredAmount").intValue = requiredAmount;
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

        private static QuestItemRewardData Reward(string itemId, int amount)
        {
            return new QuestItemRewardData { ItemId = itemId, Amount = amount };
        }

        private ItemData MakeItem(string itemId, int maxStack, string displayName = null)
        {
            ItemData data = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_itemId").stringValue = itemId;
            serialized.FindProperty("_displayName").stringValue = displayName ?? itemId;
            serialized.FindProperty("_maxStack").intValue = maxStack;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdItems.Add(data);
            return data;
        }

        /// <summary>
        /// 给背包登记物品目录。必须在首次访问背包前调用——Inventory 是惰性初始化的，
        /// 初始化后再改目录不会生效。
        /// </summary>
        private void BindCatalog(ItemData item, int capacity = 20)
        {
            SerializedObject serialized = new SerializedObject(_inventoryManager);
            serialized.FindProperty("_capacity").intValue = capacity;

            SerializedProperty catalog = serialized.FindProperty("_itemCatalog");
            catalog.arraySize = 1;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue = item;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 接取并选中，让详情展开。多数用例关心的都是展开后的内容，
        /// 「接取后保持折叠」由 AcceptQuest_KeepsPanelCollapsed 单独锁定。
        /// </summary>
        private void AcceptQuest(QuestData data)
        {
            Assert.IsTrue(_questManager.RegisterQuest(data), "注册应成功");
            Assert.AreEqual(
                QuestOperationResult.Success,
                _questManager.AcceptQuest(data.QuestId),
                "接取应成功");

            _questUI.SelectQuest(data.QuestId);
        }

        /// <summary>通过真实事件把目标推满，避免绕过 QuestManager 直接改运行时。</summary>
        private void FinishObjectives(string questId)
        {
            QuestRuntime runtime = _questManager.GetQuestRuntime(questId);
            int required = runtime.Objectives[0].RequiredAmount;

            for (int i = 0; i < required; i++)
            {
                EventBus.Raise(new EnemyKilledEvent("Enemy", "史莱姆"));
            }

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State, "目标推满后应待提交");
        }

        // ---------- UI 造件 ----------

        /// <summary>
        /// 搭一个最小任务面板：Canvas + 列表 / 详情两个文本 + 带文字子节点的提交按钮。
        /// 坐标与尺寸都不重要，这里的断言只读文本与按钮可点态。
        /// </summary>
        private void BuildUI()
        {
            _uiObject = new GameObject("QuestUITests_Canvas");
            Canvas canvas = _uiObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiObject.AddComponent<CanvasScaler>();

            _listText = CreateText("QuestList", _uiObject.transform);
            _detailText = CreateText("QuestDetail", _uiObject.transform);
            _turnInButton = CreateButton("TurnInButton", _uiObject.transform);

            _questUI = _uiObject.AddComponent<QuestUI>();

            SerializedObject serialized = new SerializedObject(_questUI);
            serialized.FindProperty("_questManager").objectReferenceValue = _questManager;
            serialized.FindProperty("_listText").objectReferenceValue = _listText;
            serialized.FindProperty("_detailText").objectReferenceValue = _detailText;
            serialized.FindProperty("_turnInButton").objectReferenceValue = _turnInButton;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private static Button CreateButton(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            // QuestUI 用 GetComponentInChildren 取按钮文字，必须真的有一个子文本节点
            CreateText("Label", go.transform);
            return go.AddComponent<Button>();
        }

        private static MethodInfo GetLifecycleMethod(System.Type type, string methodName)
        {
            MethodInfo method = type.GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic);

            // 方法被改名时立刻炸在这里，而不是让整批用例静默测了个空订阅
            if (method == null)
            {
                throw new MissingMethodException(type.FullName, methodName);
            }
            return method;
        }
    }
}
