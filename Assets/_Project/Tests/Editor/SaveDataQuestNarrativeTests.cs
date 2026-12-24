using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NarrativeEchoes.Quest;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Save;

namespace NarrativeEchoes.Tests
{
    public class SaveDataQuestNarrativeTests
    {
        private readonly List<QuestData> _createdQuests = new List<QuestData>();
        private GameObject _managerObject;
        private QuestManager _questManager;

        [SetUp]
        public void SetUp()
        {
            _managerObject = new GameObject("SaveDataQuestNarrativeTests");
            _questManager = _managerObject.AddComponent<QuestManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_managerObject != null)
                Object.DestroyImmediate(_managerObject);

            for (int i = 0; i < _createdQuests.Count; i++)
            {
                if (_createdQuests[i] != null)
                    Object.DestroyImmediate(_createdQuests[i]);
            }

            _createdQuests.Clear();
        }

        private QuestData MakeQuest(string questId, int objectiveCount = 2)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;

            SerializedProperty objectives =
                serialized.FindProperty("_objectives");

            objectives.arraySize = objectiveCount;

            for (int i = 0; i < objectiveCount; i++)
            {
                SerializedProperty objective =
                    objectives.GetArrayElementAtIndex(i);

                objective.FindPropertyRelative("ObjectiveId").stringValue =
                    "objective_" + i;

                objective.FindPropertyRelative("ObjectiveType").intValue =
                    (int)QuestObjectiveType.KillEnemy;

                objective.FindPropertyRelative("TargetId").stringValue =
                    "Enemy_" + i;

                objective.FindPropertyRelative("RequiredAmount").intValue =
                    5;

                objective.FindPropertyRelative("Description").stringValue =
                    "测试目标 " + i;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdQuests.Add(data);
            return data;
        }

        private QuestRuntime StartQuest(QuestData data)
        {
            Assert.IsTrue(_questManager.RegisterQuest(data));

            Assert.AreEqual(
                QuestOperationResult.Success,
                _questManager.AcceptQuest(data.QuestId));

            return _questManager.GetQuestRuntime(data.QuestId);
        }

        [Test]
        public void CaptureQuests_PreservesQuestStateAndObjectiveProgress()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_capture"));

            runtime.AddProgress("objective_0", 3);
            runtime.AddProgress("objective_1", 2);

            QuestSaveData snapshot =
                SaveDataCollector.CaptureQuests(_questManager);

            Assert.AreEqual(1, snapshot.Quests.Count);

            QuestEntrySaveData entry = snapshot.Quests[0];

            Assert.AreEqual("quest_capture", entry.QuestId);
            Assert.AreEqual((int)QuestState.InProgress, entry.State);

            Assert.AreEqual(2, entry.Objectives.Count);
            Assert.AreEqual("objective_0", entry.Objectives[0].ObjectiveId);
            Assert.AreEqual(3, entry.Objectives[0].CurrentAmount);
            Assert.AreEqual("objective_1", entry.Objectives[1].ObjectiveId);
            Assert.AreEqual(2, entry.Objectives[1].CurrentAmount);

            Assert.AreEqual(3, runtime.FindObjective("objective_0").CurrentAmount);
            Assert.AreEqual(2, runtime.FindObjective("objective_1").CurrentAmount);
        }

        [Test]
        public void CaptureQuests_PreservesReadyToTurnInState()
        {
            QuestRuntime runtime = StartQuest(
                MakeQuest("quest_ready", 1));

            runtime.AddProgress("objective_0", 5);

            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);

            QuestSaveData snapshot =
                SaveDataCollector.CaptureQuests(_questManager);

            Assert.AreEqual(
                (int)QuestState.ReadyToTurnIn,
                snapshot.Quests[0].State);
        }

        [Test]
        public void CaptureQuests_DoesNotChangeRuntimeState()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_unchanged"));

            runtime.AddProgress("objective_0", 4);

            QuestState stateBefore = runtime.State;
            int progressBefore =
                runtime.FindObjective("objective_0").CurrentAmount;

            SaveDataCollector.CaptureQuests(_questManager);

            Assert.AreEqual(stateBefore, runtime.State);
            Assert.AreEqual(
                progressBefore,
                runtime.FindObjective("objective_0").CurrentAmount);
        }

        [Test]
        public void CaptureNarrative_PreservesIntegerVariables()
        {
            GameContext context = new GameContext(null, null, null);

            context.SetStoryVariable("trust", 80);
            context.SetStoryVariable("chapter", 3);
            context.SetStoryVariable("secret_found", 1);

            NarrativeSaveData snapshot =
                SaveDataCollector.CaptureNarrative(context);

            Assert.AreEqual(3, snapshot.Variables.Count);

            Dictionary<string, int> values =
                new Dictionary<string, int>();

            foreach (StoryVariableSaveData variable in snapshot.Variables)
                values.Add(variable.Key, variable.Value);

            Assert.AreEqual(80, values["trust"]);
            Assert.AreEqual(3, values["chapter"]);
            Assert.AreEqual(1, values["secret_found"]);
        }

        [Test]
        public void CaptureNarrative_ReturnsIndependentSnapshot()
        {
            GameContext context = new GameContext(null, null, null);

            context.SetStoryVariable("trust", 10);

            NarrativeSaveData snapshot =
                SaveDataCollector.CaptureNarrative(context);

            context.SetStoryVariable("trust", 99);
            context.SetStoryVariable("new_variable", 5);

            Assert.AreEqual(1, snapshot.Variables.Count);
            Assert.AreEqual("trust", snapshot.Variables[0].Key);
            Assert.AreEqual(10, snapshot.Variables[0].Value);
        }

        [Test]
        public void CaptureNarrative_NullContext_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => SaveDataCollector.CaptureNarrative(null));
        }

        [Test]
        public void CaptureQuests_NullManager_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => SaveDataCollector.CaptureQuests(null));
        }
        [Test]
        public void CaptureQuests_PreservesGrantedRewardAmount()
        {
            QuestData data = MakeQuest("quest_reward", 1);

            SerializedObject serialized = new SerializedObject(data);
            SerializedProperty rewards = serialized.FindProperty("_itemRewards");
            rewards.arraySize = 1;

            SerializedProperty reward = rewards.GetArrayElementAtIndex(0);
            reward.FindPropertyRelative("ItemId").stringValue = "HealthPotion";
            reward.FindPropertyRelative("Amount").intValue = 5;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            QuestRuntime runtime = StartQuest(data);
            runtime.FindReward("HealthPotion").AddGranted(2);

            QuestSaveData snapshot = SaveDataCollector.CaptureQuests(_questManager);

            Assert.AreEqual(1, snapshot.Quests[0].Rewards.Count);
            Assert.AreEqual("HealthPotion", snapshot.Quests[0].Rewards[0].ItemId);
            Assert.AreEqual(2, snapshot.Quests[0].Rewards[0].GrantedAmount);

            // 采集不能改变运行时奖励发放状态
            Assert.AreEqual(2, runtime.FindReward("HealthPotion").GrantedAmount);
        }
    }
}