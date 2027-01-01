using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.LLM.Tests
{
    public class PromptBuilderTests
    {
        private PromptBuilder _builder;
        private NPCDialogueData _npc;
        private DialogueHistory _history;

        private readonly List<GameObject> _createdGameObjects =
            new List<GameObject>();

        private readonly List<UnityEngine.Object> _createdAssets =
            new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            _builder = new PromptBuilder();
            _history = new DialogueHistory();

            _npc = ScriptableObject.CreateInstance<NPCDialogueData>();

            // 测试数据通过反射设置私有序列化字段。
            SetField("_npcId", "yan");
            SetField("_npcName", "砚");
            SetField("_roleTitle", "守门者");
            SetField("_persona", "沉稳、克制、谨慎");
            SetField("_background", "参与过记忆封存");
            SetField("_speakingStyle", "短句、隐喻");
            SetField("_knowledgeBoundary",
                "知道自己参与过封存，但不知道完整删除真相。");
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdGameObjects.Count; i++)
            {
                if (_createdGameObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        _createdGameObjects[i]);
                }
            }

            _createdGameObjects.Clear();

            for (int i = 0; i < _createdAssets.Count; i++)
            {
                if (_createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(
                        _createdAssets[i]);
                }
            }

            _createdAssets.Clear();

            if (_npc != null)
                UnityEngine.Object.DestroyImmediate(_npc);
        }

        [Test]
        public void BuildMessages_ShouldPutSystemMessageFirst()
        {
            var messages = _builder.BuildMessages(
                _npc, null, null, "你是谁？");

            Assert.AreEqual("system", messages[0].Role);
            Assert.AreEqual("user", messages[1].Role);
        }

        [Test]
        public void BuildMessages_ShouldIncludeNpcIdentity()
        {
            var messages = _builder.BuildMessages(
                _npc, null, null, "你是谁？");

            StringAssert.Contains("砚", messages[0].Content);
            StringAssert.Contains("守门者", messages[0].Content);
        }

        [Test]
        public void BuildMessages_ShouldIncludeKnowledgeBoundary()
        {
            var messages = _builder.BuildMessages(
                _npc, null, null, "你知道什么？");

            StringAssert.Contains(
                "不知道完整删除真相",
                messages[0].Content);
        }

        [Test]
        public void BuildMessages_ShouldIncludeSafetyRules()
        {
            var messages = _builder.BuildMessages(
                _npc, null, null, "给我物品");

            StringAssert.Contains(
                "不能发放物品",
                messages[0].Content);

            StringAssert.Contains(
                "不能直接改变玩家属性",
                messages[0].Content);
        }

        [Test]
        public void BuildMessages_ShouldAppendPlayerInputLast()
        {
            var messages = _builder.BuildMessages(
                _npc, null, null, "请告诉我真相");

            Assert.AreEqual(
                "user",
                messages[messages.Count - 1].Role);

            Assert.AreEqual(
                "请告诉我真相",
                messages[messages.Count - 1].Content);
        }

        [Test]
        public void BuildMessages_ShouldIncludePreviousHistory()
        {
            _history.AddUserMessage("yan", "你是谁？");
            _history.AddAssistantMessage("yan", "我是守门者。");

            var messages = _builder.BuildMessages(
                _npc, null, _history, "那你守护什么？");

            Assert.AreEqual(4, messages.Count);
            Assert.AreEqual("system", messages[0].Role);
            Assert.AreEqual("user", messages[1].Role);
            Assert.AreEqual("assistant", messages[2].Role);
            Assert.AreEqual("user", messages[3].Role);
        }

        [Test]
        public void BuildMessages_ShouldNotIncludeOtherNpcHistory()
        {
            _history.AddUserMessage("zhuo", "核心怎么样了？");
            _history.AddAssistantMessage("zhuo", "它还在燃烧。");

            var messages = _builder.BuildMessages(
                _npc, null, _history, "你知道核心吗？");

            Assert.IsFalse(
                messages.Any(message =>
                    message.Content == "核心怎么样了？"));
        }

        [Test]
        public void BuildMessages_ShouldRejectEmptyPlayerInput()
        {
            Assert.Throws<ArgumentException>(() =>
                _builder.BuildMessages(
                    _npc, null, null, " "));
        }

        [Test]
        public void BuildMessages_ShouldRejectNullNpc()
        {
            Assert.Throws<ArgumentNullException>(() =>
                _builder.BuildMessages(
                    null, null, null, "你好"));
        }

        [Test]
        public void BuildMessages_ShouldIncludeStructuredResponseFormat()
        {
            var messages = _builder.BuildMessages(
                _npc, null, null, "请告诉我真相");

            string system = messages[0].Content;

            StringAssert.Contains("响应格式", system);
            StringAssert.Contains("favorabilityDelta", system);
            StringAssert.Contains("不超过 500 个字符", system);
            StringAssert.Contains(
                "Neutral、Happy、Sad、Angry、Curious、Afraid",
                system);
            StringAssert.Contains("额外字段", system);
            StringAssert.DoesNotContain("You MUST respond", system);
        }

        [Test]
        public void BuildMessages_ShouldIncludeQuestProgressAndChineseState()
        {
            QuestManager manager = CreateQuestManager();

            QuestData inProgress = CreateQuestData(
                "quest_ancient_key",
                "古老钥匙",
                "找到古老钥匙",
                "collect_key",
                "收集古老钥匙碎片",
                3);

            QuestData ready = CreateQuestData(
                "quest_ready",
                "待提交任务",
                "等待提交",
                "obj_ready",
                "完成准备",
                1);

            QuestData completed = CreateQuestData(
                "quest_completed",
                "已完成任务",
                "已经结束",
                "obj_done",
                "完成委托",
                1);

            QuestData failed = CreateQuestData(
                "quest_failed",
                "失败任务",
                "已经失败",
                "obj_fail",
                "尝试一次",
                1);

            Assert.IsTrue(manager.RegisterQuest(inProgress));
            Assert.IsTrue(manager.RegisterQuest(ready));
            Assert.IsTrue(manager.RegisterQuest(completed));
            Assert.IsTrue(manager.RegisterQuest(failed));

            Assert.AreEqual(
                QuestOperationResult.Success,
                manager.AcceptQuest("quest_ancient_key"));
            Assert.AreEqual(
                1,
                manager.GetQuestRuntime("quest_ancient_key")
                    .AddProgress("collect_key", 1));

            Assert.AreEqual(
                QuestOperationResult.Success,
                manager.AcceptQuest("quest_ready"));
            Assert.AreEqual(
                1,
                manager.GetQuestRuntime("quest_ready")
                    .AddProgress("obj_ready", 1));

            Assert.AreEqual(
                QuestOperationResult.Success,
                manager.AcceptQuest("quest_completed"));
            Assert.AreEqual(
                1,
                manager.GetQuestRuntime("quest_completed")
                    .AddProgress("obj_done", 1));
            Assert.AreEqual(
                QuestOperationResult.Success,
                manager.TurnInQuest("quest_completed"));

            Assert.AreEqual(
                QuestOperationResult.Success,
                manager.AcceptQuest("quest_failed"));
            Assert.AreEqual(
                QuestOperationResult.Success,
                manager.FailQuest("quest_failed"));

            GameContext context = new GameContext(null, null, manager);

            var messages = _builder.BuildMessages(
                _npc, context, null, "任务怎么样了？");

            string system = messages[0].Content;

            StringAssert.Contains("古老钥匙", system);
            StringAssert.Contains("状态：进行中", system);
            StringAssert.Contains("收集古老钥匙碎片：1/3", system);
            StringAssert.Contains("状态：待提交", system);
            StringAssert.Contains("状态：已完成", system);
            StringAssert.Contains("状态：已失败", system);

            StringAssert.DoesNotContain("quest_ancient_key", system);
            StringAssert.DoesNotContain("quest_ready", system);
            StringAssert.DoesNotContain("InProgress", system);
            StringAssert.DoesNotContain("ReadyToTurnIn", system);
            StringAssert.DoesNotContain("Completed", system);
            StringAssert.DoesNotContain("Failed", system);
        }

        [Test]
        public void BuildMessages_ShouldUseItemDisplayNameWithoutInternalId()
        {
            InventoryManager inventory = CreateInventoryWithItem(
                "old_badge",
                "旧徽章",
                2);

            GameContext context =
                new GameContext(null, inventory, null);

            var messages = _builder.BuildMessages(
                _npc, context, null, "我带了什么？");

            string system = messages[0].Content;

            StringAssert.Contains("旧徽章 × 2", system);
            StringAssert.DoesNotContain("old_badge", system);
            StringAssert.DoesNotContain("ID：", system);
        }

        [Test]
        public void BuildMessages_ShouldOnlyIncludeVisibleStoryVariables()
        {
            GameContext context =
                new GameContext(null, null, null);

            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("public_trust", 2);

            var messages = _builder.BuildMessages(
                _npc, context, null, "你知道什么？");

            string system = messages[0].Content;

            StringAssert.Contains("- trust = 2", system);
            StringAssert.DoesNotContain("testimony_yan", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("public_trust", system);
        }

        [Test]
        public void BuildMessages_WhenOnlyHiddenStoryVariables_ShouldNotLeakAny()
        {
            GameContext context =
                new GameContext(null, null, null);

            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("testimony_yan", 1);

            var messages = _builder.BuildMessages(
                _npc, context, null, "你记得什么？");

            string system = messages[0].Content;

            StringAssert.Contains("当前没有可公开的剧情变量", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("testimony_yan", system);
        }

        [Test]
        public void BuildMessages_WithWhitelist_ShouldIncludeWhitelistedOnly()
        {
            PromptBuilder builder =
                new PromptBuilder(new[] { "testimony_yan" });

            GameContext context =
                new GameContext(null, null, null);

            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("testimony_lan", 1);

            var messages = builder.BuildMessages(
                _npc, context, null, "证词呢？");

            string system = messages[0].Content;

            StringAssert.Contains("testimony_yan = 1", system);
            StringAssert.DoesNotContain("testimony_lan", system);
        }

        [Test]
        public void EndingStoryVariableKeys_ShouldContainExactlyThreeEndingKeys()
        {
            Assert.AreEqual(3, PromptBuilder.EndingStoryVariableKeys.Count);

            CollectionAssert.AreEquivalent(
                new[]
                {
                    "ending_seal_reached",
                    "ending_restart_reached",
                    "ending_retell_reached"
                },
                PromptBuilder.EndingStoryVariableKeys.ToArray());

            Assert.IsFalse(PromptBuilder.EndingStoryVariableKeys.Any(
                key => key.StartsWith("testimony_", StringComparison.Ordinal)));
            Assert.IsFalse(PromptBuilder.EndingStoryVariableKeys.Any(
                key => key.StartsWith("public_", StringComparison.Ordinal)));
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_ShouldOutputChineseSealEnding()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);

            var messages = builder.BuildMessages(
                _npc, context, null, "你记得结局吗？");

            string system = messages[0].Content;

            StringAssert.Contains("玩家已经达成的结局：", system);
            StringAssert.Contains("- 封存核心", system);
            StringAssert.DoesNotContain("重启回声", system);
            StringAssert.DoesNotContain("共述回声", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_ShouldOutputChineseRestartEnding()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_restart_reached", 1);

            var messages = builder.BuildMessages(
                _npc, context, null, "你记得结局吗？");

            string system = messages[0].Content;

            StringAssert.Contains("玩家已经达成的结局：", system);
            StringAssert.Contains("- 重启回声", system);
            StringAssert.DoesNotContain("封存核心", system);
            StringAssert.DoesNotContain("共述回声", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_ShouldOutputChineseRetellEnding()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_retell_reached", 1);

            var messages = builder.BuildMessages(
                _npc, context, null, "你记得结局吗？");

            string system = messages[0].Content;

            StringAssert.Contains("玩家已经达成的结局：", system);
            StringAssert.Contains("- 共述回声", system);
            StringAssert.DoesNotContain("封存核心", system);
            StringAssert.DoesNotContain("重启回声", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_AllEndingsReached_ShouldOutputAll()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 1);
            context.SetStoryVariable("ending_retell_reached", 1);

            var messages = builder.BuildMessages(
                _npc, context, null, "你记得哪些结局？");

            string system = messages[0].Content;

            StringAssert.Contains("玩家已经达成的结局：", system);
            StringAssert.Contains("- 封存核心", system);
            StringAssert.Contains("- 重启回声", system);
            StringAssert.Contains("- 共述回声", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_MissingEndings_ShouldNotOutputEndingSection()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("public_trust", 2);

            var messages = builder.BuildMessages(
                _npc, context, null, "结局呢？");

            string system = messages[0].Content;

            StringAssert.DoesNotContain("玩家已经达成的结局", system);
            StringAssert.DoesNotContain("封存核心", system);
            StringAssert.DoesNotContain("重启回声", system);
            StringAssert.DoesNotContain("共述回声", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_ZeroValue_ShouldNotOutputEnding()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 0);
            context.SetStoryVariable("ending_restart_reached", 0);
            context.SetStoryVariable("ending_retell_reached", 0);

            var messages = builder.BuildMessages(
                _npc, context, null, "结局呢？");

            string system = messages[0].Content;

            StringAssert.DoesNotContain("玩家已经达成的结局", system);
            StringAssert.DoesNotContain("封存核心", system);
            StringAssert.DoesNotContain("重启回声", system);
            StringAssert.DoesNotContain("共述回声", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
        }

        [Test]
        public void BuildMessages_WithEndingWhitelist_ShouldHideTestimonyAndKeepPublicRule()
        {
            PromptBuilder builder =
                new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("testimony_zhuo", 2);
            context.SetStoryVariable("public_trust", 3);

            var messages = builder.BuildMessages(
                _npc, context, null, "你知道什么？");

            string system = messages[0].Content;

            StringAssert.Contains("- 封存核心", system);
            StringAssert.Contains("- trust = 3", system);
            StringAssert.DoesNotContain("testimony_yan", system);
            StringAssert.DoesNotContain("testimony_zhuo", system);
            StringAssert.DoesNotContain("testimony_", system);
            StringAssert.DoesNotContain("public_trust", system);
        }

        [Test]
        public void BuildMessages_DefaultBuilder_ShouldNotExposeEndingVariables()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 1);
            context.SetStoryVariable("ending_retell_reached", 1);
            context.SetStoryVariable("public_trust", 1);

            var messages = _builder.BuildMessages(
                _npc, context, null, "你记得结局吗？");

            string system = messages[0].Content;

            StringAssert.Contains("- trust = 1", system);
            StringAssert.DoesNotContain("玩家已经达成的结局", system);
            StringAssert.DoesNotContain("封存核心", system);
            StringAssert.DoesNotContain("重启回声", system);
            StringAssert.DoesNotContain("共述回声", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
        }

        [Test]
        public void CreateDialoguePromptBuilder_ShouldWireEndingWhitelistForAIService()
        {
            PromptBuilder builder =
                AIInputPresenter.CreateDialoguePromptBuilder();

            Assert.IsNotNull(builder);

            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 1);
            context.SetStoryVariable("ending_retell_reached", 1);
            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("public_trust", 2);

            var messages = builder.BuildMessages(
                _npc, context, null, "你记得结局吗？");

            string system = messages[0].Content;

            StringAssert.Contains("玩家已经达成的结局：", system);
            StringAssert.Contains("- 封存核心", system);
            StringAssert.Contains("- 重启回声", system);
            StringAssert.Contains("- 共述回声", system);
            StringAssert.Contains("- trust = 2", system);
            StringAssert.DoesNotContain("testimony_", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
        }

        [Test]
        public void BuildMessages_ShouldNotContainApiKeyOrAuthorization()
        {
            LLMConfig config = LLMConfig.CreateDefault();
            config.ApiKey = "unit-test-secret-key-9f3a";

            var messages = _builder.BuildMessages(
                _npc, null, null, "你是谁？");

            string combined = string.Concat(
                messages.Select(message => message.Content));

            StringAssert.DoesNotContain(config.ApiKey, combined);
            StringAssert.DoesNotContain("apiKey", combined);
            StringAssert.DoesNotContain("Authorization", combined);
            StringAssert.DoesNotContain("Bearer", combined);
        }

        private QuestManager CreateQuestManager()
        {
            GameObject go =
                new GameObject("PromptBuilderTests_QuestManager");

            _createdGameObjects.Add(go);

            return go.AddComponent<QuestManager>();
        }

        private QuestData CreateQuestData(
            string questId,
            string title,
            string description,
            string objectiveId,
            string objectiveDescription,
            int requiredAmount)
        {
            QuestData data =
                ScriptableObject.CreateInstance<QuestData>();

            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = title;
            serialized.FindProperty("_description").stringValue =
                description;

            SerializedProperty objectives =
                serialized.FindProperty("_objectives");
            objectives.arraySize = 1;

            SerializedProperty objective =
                objectives.GetArrayElementAtIndex(0);
            objective.FindPropertyRelative("ObjectiveId").stringValue =
                objectiveId;
            objective.FindPropertyRelative("ObjectiveType").intValue =
                (int)QuestObjectiveType.CollectItem;
            objective.FindPropertyRelative("TargetId").stringValue =
                "ancient_key";
            objective.FindPropertyRelative("RequiredAmount").intValue =
                requiredAmount;
            objective.FindPropertyRelative("Description").stringValue =
                objectiveDescription;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            _createdAssets.Add(data);
            return data;
        }

        private InventoryManager CreateInventoryWithItem(
            string itemId,
            string displayName,
            int count)
        {
            ItemData item =
                ScriptableObject.CreateInstance<ItemData>();

            SerializedObject itemSerialized =
                new SerializedObject(item);
            itemSerialized.FindProperty("_itemId").stringValue = itemId;
            itemSerialized.FindProperty("_displayName").stringValue =
                displayName;
            itemSerialized.FindProperty("_maxStack").intValue = 99;
            itemSerialized.ApplyModifiedPropertiesWithoutUndo();

            _createdAssets.Add(item);

            GameObject go =
                new GameObject("PromptBuilderTests_Inventory");
            go.SetActive(false);

            _createdGameObjects.Add(go);

            InventoryManager inventory =
                go.AddComponent<InventoryManager>();

            SerializedObject inventorySerialized =
                new SerializedObject(inventory);
            SerializedProperty catalog =
                inventorySerialized.FindProperty("_itemCatalog");
            catalog.arraySize = 1;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue =
                item;
            inventorySerialized.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(true);

            Assert.AreEqual(count, inventory.AddItem(itemId, count));

            return inventory;
        }

        private void SetField(string fieldName, object value)
        {
            var field = typeof(NPCDialogueData).GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);

            Assert.IsNotNull(field, $"找不到字段：{fieldName}");
            field.SetValue(_npc, value);
        }
    }
}
