using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Quest.Tests
{
    /// <summary>
    /// 任务运行时模型的边界测试。断言一律落在「运行时对象自己算出来的状态与进度」
    /// 以及「配置资产有没有被改动」两件事上：前者是下游（QuestManager / UI）真正读的契约，
    /// 后者是配置与运行时分离的底线。
    /// </summary>
    public class QuestRuntimeTests
    {
        private readonly List<QuestData> _created = new List<QuestData>();

        [TearDown]
        public void TearDown()
        {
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

        /// <summary>
        /// 造一份任务配置。QuestId 必填：留空会触发 OnValidate 警告，污染测试输出。
        /// 空目标列表只用于「空任务」用例，其余用例都应至少给一个目标。
        /// </summary>
        private QuestData MakeData(string questId, params QuestObjectiveData[] objectives)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;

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

        private static QuestRuntime StartedRuntime(QuestData data)
        {
            QuestRuntime runtime = new QuestRuntime(data);
            runtime.Start();
            return runtime;
        }

        // ---------- 1. 创建 ----------

        [Test]
        public void NewRuntime_StartsAvailableWithAllObjectives()
        {
            QuestData data = MakeData(
                "quest_two_objectives",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3),
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 2));

            QuestRuntime runtime = new QuestRuntime(data);

            Assert.AreSame(data, runtime.Data);
            Assert.AreEqual(QuestState.Available, runtime.State);
            Assert.AreEqual(2, runtime.Objectives.Count);
            Assert.AreEqual("kill_slime", runtime.Objectives[0].Data.ObjectiveId);
            Assert.AreEqual("collect_potion", runtime.Objectives[1].Data.ObjectiveId);
        }

        [Test]
        public void NewRuntime_NullData_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new QuestRuntime(null));
        }

        // ---------- 2. 初始进度 ----------

        [Test]
        public void NewRuntime_AllObjectivesAtZero()
        {
            QuestData data = MakeData(
                "quest_zero",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3),
                Objective("talk_chief", QuestObjectiveType.TalkToNPC, "Chief", 1));

            QuestRuntime runtime = new QuestRuntime(data);

            for (int i = 0; i < runtime.Objectives.Count; i++)
            {
                Assert.AreEqual(0, runtime.Objectives[i].CurrentAmount);
                Assert.IsFalse(runtime.Objectives[i].IsCompleted);
            }

            Assert.IsFalse(runtime.AreAllObjectivesCompleted);
        }

        // ---------- 3. 进度增加与边界 ----------

        [Test]
        public void AddProgress_IncreasesCurrentAmount()
        {
            QuestData data = MakeData(
                "quest_progress",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            QuestRuntime runtime = StartedRuntime(data);

            Assert.AreEqual(2, runtime.AddProgress("collect_potion", 2));
            Assert.AreEqual(2, runtime.FindObjective("collect_potion").CurrentAmount);
        }

        [Test]
        public void AddProgress_CannotExceedRequiredAmount()
        {
            QuestData data = MakeData(
                "quest_overflow",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("collect_potion", 2);

            // 还差 1，给 5 只应生效 1
            Assert.AreEqual(1, runtime.AddProgress("collect_potion", 5));
            Assert.AreEqual(3, runtime.FindObjective("collect_potion").CurrentAmount);
        }

        [Test]
        public void AddProgress_NegativeOrZeroAmount_ReturnsZero()
        {
            QuestData data = MakeData(
                "quest_non_positive",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            QuestRuntime runtime = StartedRuntime(data);

            Assert.AreEqual(0, runtime.AddProgress("collect_potion", 0));
            Assert.AreEqual(0, runtime.AddProgress("collect_potion", -2));
            Assert.AreEqual(0, runtime.FindObjective("collect_potion").CurrentAmount);
        }

        [Test]
        public void AddProgress_UnknownObjectiveId_ReturnsZero()
        {
            QuestData data = MakeData(
                "quest_unknown_objective",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            QuestRuntime runtime = StartedRuntime(data);

            Assert.AreEqual(0, runtime.AddProgress("no_such_objective", 1));
            Assert.IsNull(runtime.FindObjective("no_such_objective"));
            Assert.IsFalse(runtime.IsObjectiveCompleted("no_such_objective"));
        }

        // ---------- 4. 状态推进 ----------

        [Test]
        public void Start_FromAvailable_EntersInProgress()
        {
            QuestData data = MakeData(
                "quest_start",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 1));

            QuestRuntime runtime = new QuestRuntime(data);

            Assert.IsTrue(runtime.Start());
            Assert.AreEqual(QuestState.InProgress, runtime.State);
            Assert.IsFalse(runtime.Start(), "重复接取应被拒绝");
        }

        [Test]
        public void AddProgress_BeforeStart_IsIgnored()
        {
            QuestData data = MakeData(
                "quest_before_start",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            QuestRuntime runtime = new QuestRuntime(data);

            Assert.AreEqual(0, runtime.AddProgress("collect_potion", 1));
            Assert.AreEqual(0, runtime.FindObjective("collect_potion").CurrentAmount);
            Assert.AreEqual(QuestState.Available, runtime.State);
        }

        [Test]
        public void SingleObjectiveCompleted_EntersReadyToTurnIn()
        {
            QuestData data = MakeData(
                "quest_single",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 2));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("collect_potion", 2);

            Assert.IsTrue(runtime.IsObjectiveCompleted("collect_potion"));
            Assert.IsTrue(runtime.AreAllObjectivesCompleted);
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
        }

        // ---------- 5. 多目标判定 ----------

        [Test]
        public void MultiObjective_OneCompleted_StaysInProgress()
        {
            QuestData data = MakeData(
                "quest_multi_one",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 1),
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 2));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("kill_slime", 1);

            Assert.IsTrue(runtime.IsObjectiveCompleted("kill_slime"));
            Assert.IsFalse(runtime.AreAllObjectivesCompleted);
            Assert.AreEqual(QuestState.InProgress, runtime.State, "单目标完成不得提前结束任务");
        }

        [Test]
        public void MultiObjective_AllCompleted_EntersReadyToTurnIn()
        {
            QuestData data = MakeData(
                "quest_multi_all",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3),
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 2),
                Objective("talk_chief", QuestObjectiveType.TalkToNPC, "Chief", 1));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("kill_slime", 3);
            runtime.AddProgress("collect_potion", 2);

            Assert.AreEqual(QuestState.InProgress, runtime.State, "还剩对话目标未完成");

            runtime.AddProgress("talk_chief", 1);

            Assert.IsTrue(runtime.AreAllObjectivesCompleted);
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
        }

        [Test]
        public void QuestWithoutObjectives_NeverReportedCompleted()
        {
            QuestData data = MakeData("quest_empty");

            QuestRuntime runtime = new QuestRuntime(data);

            Assert.AreEqual(0, runtime.Objectives.Count);
            Assert.IsFalse(runtime.AreAllObjectivesCompleted, "空目标属配置错误，不能视为已完成");
            Assert.IsTrue(runtime.Start());
            Assert.AreEqual(QuestState.InProgress, runtime.State);
        }

        // ---------- 6. 已完成目标与配置隔离 ----------

        [Test]
        public void CompletedObjective_IgnoresFurtherProgress()
        {
            QuestData data = MakeData(
                "quest_completed_objective",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 2));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("collect_potion", 2);

            Assert.AreEqual(0, runtime.AddProgress("collect_potion", 5), "已完成目标不得继续累加");
            Assert.AreEqual(2, runtime.FindObjective("collect_potion").CurrentAmount);
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
        }

        [Test]
        public void AddProgress_DoesNotMutateQuestData()
        {
            QuestData data = MakeData(
                "quest_isolation",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            int requiredBefore = data.GetObjectiveAt(0).RequiredAmount;
            string descriptionBefore = data.GetObjectiveAt(0).Description;

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("collect_potion", 2);

            Assert.AreEqual(3, runtime.FindObjective("collect_potion").RequiredAmount);
            Assert.AreEqual(2, runtime.FindObjective("collect_potion").CurrentAmount);
            Assert.AreEqual(requiredBefore, data.GetObjectiveAt(0).RequiredAmount, "配置要求不得被进度改写");
            Assert.AreEqual(descriptionBefore, data.GetObjectiveAt(0).Description);
        }

        // ---------- 状态转移（W4D24 打开 Completed / Failed） ----------

        [Test]
        public void Complete_FromReadyToTurnIn_ReturnsTrue()
        {
            QuestData data = MakeData(
                "quest_complete_ok",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 1));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("collect_potion", 1);

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
            Assert.IsTrue(runtime.Complete());
            Assert.AreEqual(QuestState.Completed, runtime.State);
        }

        [Test]
        public void Complete_FromInProgress_ReturnsFalse()
        {
            QuestData data = MakeData(
                "quest_complete_too_early",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 3));

            QuestRuntime runtime = StartedRuntime(data);

            Assert.IsFalse(runtime.Complete(), "目标未完成时不得提交");
            Assert.AreEqual(QuestState.InProgress, runtime.State);
        }

        [Test]
        public void Fail_FromReadyToTurnIn_ReturnsFalse()
        {
            QuestData data = MakeData(
                "quest_fail_too_late",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "HealthPotion", 1));

            QuestRuntime runtime = StartedRuntime(data);
            runtime.AddProgress("collect_potion", 1);

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
            Assert.IsFalse(runtime.Fail(), "目标已完成却判失败会让玩家进度作废");
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);
        }
    }
}
