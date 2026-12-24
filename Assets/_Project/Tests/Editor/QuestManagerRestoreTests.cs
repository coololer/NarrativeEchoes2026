using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Save;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Quest.Tests
{
    public class QuestManagerRestoreTests
    {
        private readonly List<QuestData> _createdQuests =
            new List<QuestData>();

        private GameObject _managerObject;
        private QuestManager _questManager;

        private static readonly MethodInfo EnableMethod =
            typeof(QuestManager).GetMethod(
                "OnEnable",
                BindingFlags.Instance | BindingFlags.NonPublic);

        [SetUp]
        public void SetUp()
        {
            NarrativeEchoes.Core.EventBus.ClearAll();

            _managerObject = new GameObject("QuestManagerRestoreTests");
            _questManager = _managerObject.AddComponent<QuestManager>();

            Assert.IsNotNull(EnableMethod);
            EnableMethod.Invoke(_questManager, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_managerObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_managerObject);
            }

            for (int i = 0; i < _createdQuests.Count; i++)
            {
                if (_createdQuests[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdQuests[i]);
                }
            }

            _createdQuests.Clear();
            NarrativeEchoes.Core.EventBus.ClearAll();
        }

        private QuestData MakeQuest(string questId)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;

            SerializedProperty objectives =
                serialized.FindProperty("_objectives");

            objectives.arraySize = 1;

            SerializedProperty objective =
                objectives.GetArrayElementAtIndex(0);

            objective.FindPropertyRelative("ObjectiveId").stringValue =
                "kill_enemy";

            objective.FindPropertyRelative("ObjectiveType").intValue =
                (int)QuestObjectiveType.KillEnemy;

            objective.FindPropertyRelative("TargetId").stringValue =
                "Enemy_Slime";

            objective.FindPropertyRelative("RequiredAmount").intValue = 5;

            objective.FindPropertyRelative("Description").stringValue =
                "击败史莱姆";

            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdQuests.Add(data);
            return data;
        }

        private QuestEntrySaveData MakeEntry(
            string questId,
            int state,
            int progress)
        {
            return new QuestEntrySaveData
            {
                QuestId = questId,
                State = state,
                Objectives = new List<QuestObjectiveSaveData>
                {
                    new QuestObjectiveSaveData
                    {
                        ObjectiveId = "kill_enemy",
                        CurrentAmount = progress
                    }
                },
                Rewards = new List<QuestRewardSaveData>()
            };
        }

        private void RegisterQuest(string questId)
        {
            Assert.IsTrue(
                _questManager.RegisterQuest(MakeQuest(questId)));
        }

        [Test]
        public void RestoreFromSave_RestoresInProgressAndObjectiveAmount()
        {
            RegisterQuest("quest_restore");

            QuestSaveData save = new QuestSaveData();
            save.Quests.Add(MakeEntry(
                "quest_restore",
                (int)QuestState.InProgress,
                3));

            bool result = _questManager.RestoreFromSave(save);

            Assert.IsTrue(result);

            QuestRuntime runtime =
                _questManager.GetQuestRuntime("quest_restore");

            Assert.IsNotNull(runtime);
            Assert.AreEqual(QuestState.InProgress, runtime.State);
            Assert.AreEqual(3, runtime.Objectives[0].CurrentAmount);
        }

        [Test]
        public void RestoreFromSave_InvalidSecondEntry_KeepsOldRuntimeUnchanged()
        {
            RegisterQuest("quest_a");
            RegisterQuest("quest_b");

            Assert.AreEqual(
                QuestOperationResult.Success,
                _questManager.AcceptQuest("quest_a"));

            QuestRuntime oldRuntime =
                _questManager.GetQuestRuntime("quest_a");

            oldRuntime.AddProgress("kill_enemy", 1);

            QuestSaveData save = new QuestSaveData();

            // 第一条有效，但不能提前写入当前任务表。
            save.Quests.Add(MakeEntry(
                "quest_a",
                (int)QuestState.InProgress,
                3));

            // 第二条使用非法状态，必须导致整份恢复失败。
            save.Quests.Add(MakeEntry(
                "quest_b",
                999,
                2));

            bool result = _questManager.RestoreFromSave(save);

            Assert.IsFalse(result);

            QuestRuntime currentRuntime =
                _questManager.GetQuestRuntime("quest_a");

            Assert.AreSame(
                oldRuntime,
                currentRuntime,
                "恢复失败后不能替换旧运行时对象");

            Assert.AreEqual(
                1,
                currentRuntime.Objectives[0].CurrentAmount,
                "恢复失败后旧进度必须保持不变");

            Assert.IsNull(
                _questManager.GetQuestRuntime("quest_b"),
                "失败的恢复不能留下部分创建的任务");
        }

        [Test]
        public void RestoreFromSave_DuplicateQuestId_KeepsOldRuntimeUnchanged()
        {
            RegisterQuest("quest_duplicate");

            Assert.AreEqual(
                QuestOperationResult.Success,
                _questManager.AcceptQuest("quest_duplicate"));

            QuestRuntime oldRuntime =
                _questManager.GetQuestRuntime("quest_duplicate");

            oldRuntime.AddProgress("kill_enemy", 2);

            QuestSaveData save = new QuestSaveData();

            save.Quests.Add(MakeEntry(
                "quest_duplicate",
                (int)QuestState.InProgress,
                1));

            save.Quests.Add(MakeEntry(
                "quest_duplicate",
                (int)QuestState.InProgress,
                4));

            bool result = _questManager.RestoreFromSave(save);

            Assert.IsFalse(result);

            Assert.AreSame(
                oldRuntime,
                _questManager.GetQuestRuntime("quest_duplicate"));

            Assert.AreEqual(
                2,
                oldRuntime.Objectives[0].CurrentAmount);
        }
    }
}