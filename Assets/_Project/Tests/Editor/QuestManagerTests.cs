using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Quest.Tests
{
    /// <summary>
    /// 任务生命周期的状态转移测试。断言一律落在「操作返回的结果枚举」与「运行时的状态」两件事上：
    /// 前者是调用方（UI / 存档）真正读的契约，后者是状态机有没有被绕过。
    /// </summary>
    public class QuestManagerTests
    {
        private readonly List<QuestData> _created = new List<QuestData>();
        private GameObject _managerObject;
        private QuestManager _manager;

        [SetUp]
        public void SetUp()
        {
            _managerObject = new GameObject("QuestManagerTests");
            _manager = _managerObject.AddComponent<QuestManager>();
        }

        [TearDown]
        public void TearDown()
        {
            // DestroyImmediate 会走 OnDisable，QuestManager 在那里退订事件，避免污染后续测试
            if (_managerObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_managerObject);
                _managerObject = null;
                _manager = null;
            }

            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        // ---------- 造数 ----------

        /// <summary>造一份任务配置。QuestId 必填：留空会触发 OnValidate 警告，污染测试输出。</summary>
        private QuestData MakeQuest(
            string questId,
            bool allowRepeat,
            params QuestObjectiveData[] objectives)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;
            serialized.FindProperty("_allowRepeat").boolValue = allowRepeat;

            SerializedProperty list = serialized.FindProperty("_objectives");
            list.arraySize = objectives.Length;
            for (int i = 0; i < objectives.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("ObjectiveId").stringValue = objectives[i].ObjectiveId;
                element.FindPropertyRelative("ObjectiveType").intValue = (int)objectives[i].ObjectiveType;
                element.FindPropertyRelative("TargetId").stringValue = objectives[i].TargetId;
                element.FindPropertyRelative("RequiredAmount").intValue = objectives[i].RequiredAmount;
                element.FindPropertyRelative("Description").stringValue = objectives[i].Description;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);
            return data;
        }

        private static QuestObjectiveData Objective(
            string objectiveId,
            QuestObjectiveType type,
            string targetId,
            int requiredAmount)
        {
            return new QuestObjectiveData
            {
                ObjectiveId = objectiveId,
                ObjectiveType = type,
                TargetId = targetId,
                RequiredAmount = requiredAmount,
                Description = objectiveId,
            };
        }

        /// <summary>把运行时的全部目标推满，使状态进入 ReadyToTurnIn。</summary>
        private static void CompleteAllObjectives(QuestRuntime runtime)
        {
            for (int i = 0; i < runtime.Objectives.Count; i++)
            {
                QuestObjectiveRuntime objective = runtime.Objectives[i];
                runtime.AddProgress(objective.Data.ObjectiveId, objective.RequiredAmount);
            }
        }

        // ---------- 1. 注册与查询 ----------

        [Test]
        public void RegisterQuest_ValidConfig_ReturnsTrueAndIsQueryable()
        {
            QuestData data = MakeQuest("quest_register", false,
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3));

            Assert.IsTrue(_manager.RegisterQuest(data));
            Assert.AreSame(data, _manager.GetQuestData("quest_register"));
        }

        [Test]
        public void GetQuestData_UnknownId_ReturnsNull()
        {
            Assert.IsNull(_manager.GetQuestData("quest_never_registered"));
            Assert.IsNull(_manager.GetQuestData(string.Empty));
        }

        [Test]
        public void RegisterQuest_NullOrEmptyId_ReturnsFalse()
        {
            QuestData withoutId = MakeQuest(string.Empty, false,
                Objective("any", QuestObjectiveType.CollectItem, "HealthPotion", 1));

            Assert.IsFalse(_manager.RegisterQuest(null));
            Assert.IsFalse(_manager.RegisterQuest(withoutId));
        }

        [Test]
        public void RegisterQuest_DuplicateId_KeepsFirstConfig()
        {
            QuestData first = MakeQuest("quest_duplicate", false,
                Objective("first", QuestObjectiveType.CollectItem, "HealthPotion", 1));
            QuestData second = MakeQuest("quest_duplicate", false,
                Objective("second", QuestObjectiveType.CollectItem, "HealthPotion", 5));

            Assert.IsTrue(_manager.RegisterQuest(first));
            Assert.IsFalse(_manager.RegisterQuest(second));
            Assert.AreSame(first, _manager.GetQuestData("quest_duplicate"));
        }

        // ---------- 2. 接取 ----------

        [Test]
        public void AcceptQuest_Registered_ReturnsSuccessAndInProgress()
        {
            RegisterSingle("quest_accept");

            Assert.AreEqual(QuestOperationResult.Success, _manager.AcceptQuest("quest_accept"));

            QuestRuntime runtime = _manager.GetQuestRuntime("quest_accept");
            Assert.IsNotNull(runtime);
            Assert.AreEqual(QuestState.InProgress, runtime.State);
            Assert.AreEqual(0, runtime.Objectives[0].CurrentAmount);
        }

        [Test]
        public void AcceptQuest_Twice_ReturnsAlreadyAccepted()
        {
            RegisterSingle("quest_accept_twice");

            Assert.AreEqual(QuestOperationResult.Success, _manager.AcceptQuest("quest_accept_twice"));
            Assert.AreEqual(QuestOperationResult.AlreadyAccepted,
                _manager.AcceptQuest("quest_accept_twice"));
        }

        [Test]
        public void AcceptQuest_UnknownId_ReturnsQuestNotFound()
        {
            Assert.AreEqual(QuestOperationResult.QuestNotFound,
                _manager.AcceptQuest("quest_absent"));
        }

        [Test]
        public void AcceptQuest_EmptyId_ReturnsInvalidConfig()
        {
            Assert.AreEqual(QuestOperationResult.InvalidConfig, _manager.AcceptQuest(string.Empty));
            Assert.AreEqual(QuestOperationResult.InvalidConfig, _manager.AcceptQuest("  "));
        }

        [Test]
        public void GetQuestRuntime_NotAccepted_ReturnsNull()
        {
            RegisterSingle("quest_not_accepted");

            Assert.IsNull(_manager.GetQuestRuntime("quest_not_accepted"));
        }

        [Test]
        public void TryGetQuestState_NotAccepted_ReturnsFalse()
        {
            RegisterSingle("quest_state_absent");

            Assert.IsFalse(_manager.TryGetQuestState("quest_state_absent", out QuestState state));
            Assert.AreEqual(QuestState.Locked, state);
        }

        // ---------- 3. 提交 ----------

        [Test]
        public void TurnInQuest_ObjectivesUnfinished_ReturnsNotCompleted()
        {
            RegisterSingle("quest_unfinished");
            _manager.AcceptQuest("quest_unfinished");

            Assert.AreEqual(QuestOperationResult.NotCompleted,
                _manager.TurnInQuest("quest_unfinished"));
            Assert.AreEqual(QuestState.InProgress,
                _manager.GetQuestRuntime("quest_unfinished").State);
        }

        [Test]
        public void TurnInQuest_AllObjectivesCompleted_ReturnsSuccessAndCompleted()
        {
            RegisterSingle("quest_finish");
            Assert.AreEqual(QuestOperationResult.Success, _manager.AcceptQuest("quest_finish"));

            CompleteAllObjectives(_manager.GetQuestRuntime("quest_finish"));
            Assert.AreEqual(QuestOperationResult.Success, _manager.TurnInQuest("quest_finish"));
            Assert.AreEqual(QuestState.Completed, _manager.GetQuestRuntime("quest_finish").State);
        }

        [Test]
        public void TurnInQuest_AlreadyCompleted_ReturnsAlreadyCompleted()
        {
            RegisterSingle("quest_turn_in_twice");
            _manager.AcceptQuest("quest_turn_in_twice");
            CompleteAllObjectives(_manager.GetQuestRuntime("quest_turn_in_twice"));
            _manager.TurnInQuest("quest_turn_in_twice");

            Assert.AreEqual(QuestOperationResult.AlreadyCompleted,
                _manager.TurnInQuest("quest_turn_in_twice"));
        }

        [Test]
        public void TurnInQuest_NotAccepted_ReturnsQuestNotFound()
        {
            RegisterSingle("quest_never_accepted");

            Assert.AreEqual(QuestOperationResult.QuestNotFound,
                _manager.TurnInQuest("quest_never_accepted"));
        }

        // ---------- 4. 失败 ----------

        [Test]
        public void FailQuest_InProgress_ReturnsSuccessAndFailed()
        {
            RegisterSingle("quest_fail");
            _manager.AcceptQuest("quest_fail");

            Assert.AreEqual(QuestOperationResult.Success, _manager.FailQuest("quest_fail"));

            QuestRuntime runtime = _manager.GetQuestRuntime("quest_fail");
            Assert.AreEqual(QuestState.Failed, runtime.State);

            // 失败后不再累加进度：状态已被 AddProgress 的前置条件挡住
            Assert.AreEqual(0, runtime.AddProgress("kill_slime", 1));
        }

        [Test]
        public void TurnInQuest_FailedQuest_ReturnsAlreadyFailed()
        {
            RegisterSingle("quest_failed_turn_in");
            _manager.AcceptQuest("quest_failed_turn_in");
            _manager.FailQuest("quest_failed_turn_in");

            Assert.AreEqual(QuestOperationResult.AlreadyFailed,
                _manager.TurnInQuest("quest_failed_turn_in"));
        }

        [Test]
        public void FailQuest_ReadyToTurnIn_ReturnsInvalidTransition()
        {
            RegisterSingle("quest_ready_cannot_fail");
            _manager.AcceptQuest("quest_ready_cannot_fail");
            QuestRuntime runtime = _manager.GetQuestRuntime("quest_ready_cannot_fail");
            CompleteAllObjectives(runtime);

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
            Assert.AreEqual(QuestOperationResult.InvalidTransition,
                _manager.FailQuest("quest_ready_cannot_fail"));
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
        }

        // ---------- 5. 重复接取规则 ----------

        [Test]
        public void AcceptQuest_CompletedWithoutRepeat_ReturnsAlreadyCompleted()
        {
            RegisterSingle("quest_no_repeat");
            _manager.AcceptQuest("quest_no_repeat");
            QuestRuntime first = _manager.GetQuestRuntime("quest_no_repeat");
            CompleteAllObjectives(first);
            _manager.TurnInQuest("quest_no_repeat");

            Assert.AreEqual(QuestOperationResult.AlreadyCompleted,
                _manager.AcceptQuest("quest_no_repeat"));
            Assert.AreSame(first, _manager.GetQuestRuntime("quest_no_repeat"));
        }

        [Test]
        public void AcceptQuest_CompletedWithRepeat_StartsFreshRuntime()
        {
            QuestData data = MakeQuest("quest_repeatable", true,
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3));
            _manager.RegisterQuest(data);

            _manager.AcceptQuest("quest_repeatable");
            QuestRuntime first = _manager.GetQuestRuntime("quest_repeatable");
            CompleteAllObjectives(first);
            _manager.TurnInQuest("quest_repeatable");
            Assert.AreEqual(QuestState.Completed, first.State);

            Assert.AreEqual(QuestOperationResult.Success, _manager.AcceptQuest("quest_repeatable"));

            QuestRuntime second = _manager.GetQuestRuntime("quest_repeatable");
            Assert.AreNotSame(first, second);
            Assert.AreEqual(QuestState.InProgress, second.State);
            Assert.AreEqual(0, second.Objectives[0].CurrentAmount);
        }

        [Test]
        public void AcceptQuest_FailedWithoutRepeat_ReturnsAlreadyFailed()
        {
            RegisterSingle("quest_failed_no_repeat");
            _manager.AcceptQuest("quest_failed_no_repeat");
            _manager.FailQuest("quest_failed_no_repeat");

            Assert.AreEqual(QuestOperationResult.AlreadyFailed,
                _manager.AcceptQuest("quest_failed_no_repeat"));
        }

        // ---------- 6. 查询视图 ----------

        [Test]
        public void Quests_ReflectsAcceptedRuntimesOnly()
        {
            RegisterSingle("quest_view_a");
            QuestData b = MakeQuest("quest_view_b", false,
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 1));
            _manager.RegisterQuest(b);

            Assert.AreEqual(0, _manager.Quests.Count);

            _manager.AcceptQuest("quest_view_a");

            Assert.AreEqual(1, _manager.Quests.Count);
        }

        // ---------- 辅助 ----------

        /// <summary>注册一份单目标任务，目标为击败 Enemy_Slime × 3。</summary>
        private void RegisterSingle(string questId)
        {
            QuestData data = MakeQuest(questId, false,
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3));
            _manager.RegisterQuest(data);
        }
    }
}
