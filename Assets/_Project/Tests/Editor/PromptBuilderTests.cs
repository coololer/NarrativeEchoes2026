using System;
using System.Linq;
using NUnit.Framework;

namespace NarrativeEchoes.LLM.Tests
{
    public class PromptBuilderTests
    {
        private PromptBuilder _builder;
        private NPCDialogueData _npc;
        private DialogueHistory _history;

        [SetUp]
        public void SetUp()
        {
            _builder = new PromptBuilder();
            _history = new DialogueHistory();

            _npc = UnityEngine.ScriptableObject
                .CreateInstance<NPCDialogueData>();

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

            StringAssert.Contains("Response Format", system);
            StringAssert.Contains("favorabilityDelta", system);
            StringAssert.Contains("at most 500 characters", system);
            StringAssert.Contains(
                "Neutral, Happy, Sad, Angry, Curious, Afraid",
                system);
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