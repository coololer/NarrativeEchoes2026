using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.LLM;
using UnityEngine;

namespace NarrativeEchoes.Tests
{
    public class NPCDialogueDataTests
    {
        private NPCDialogueData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<NPCDialogueData>();

            SetField("_npcId", "yan");
            SetField("_npcName", "砚");
            SetField("_roleTitle", "守门者");
            SetField("_persona", "沉稳克制");
            SetField("_background", "参与过记忆封存");
            SetField("_speakingStyle", "语速缓慢");
            SetField("_knowledgeBoundary", "不能透露未知事实");
            SetField("_initialGreeting", "欢迎来到温室");
            SetField(
                "_fallbackReplies",
                new List<string> { "我只能告诉你我知道的部分。" });
        }

        [TearDown]
        public void TearDown()
        {
            if (_data != null)
            {
                Object.DestroyImmediate(_data);
            }
        }

        [Test]
        public void Validate_CompleteData_ShouldSucceed()
        {
            bool result = _data.Validate(out string error);

            Assert.IsTrue(result, error);
            Assert.IsNull(error);
        }

        [Test]
        public void Validate_EmptyNpcId_ShouldFail()
        {
            SetField("_npcId", string.Empty);

            Assert.IsFalse(_data.Validate(out string error));
            StringAssert.Contains("NPC ID", error);
        }

        [Test]
        public void Validate_EmptyPersona_ShouldFail()
        {
            SetField("_persona", string.Empty);

            Assert.IsFalse(_data.Validate(out string error));
            StringAssert.Contains("人设", error);
        }

        [Test]
        public void Validate_EmptyKnowledgeBoundary_ShouldFail()
        {
            SetField("_knowledgeBoundary", string.Empty);

            Assert.IsFalse(_data.Validate(out string error));
            StringAssert.Contains("知识边界", error);
        }

        [Test]
        public void Validate_EmptyGreeting_ShouldFail()
        {
            SetField("_initialGreeting", string.Empty);

            Assert.IsFalse(_data.Validate(out string error));
            StringAssert.Contains("问候", error);
        }

        [Test]
        public void Validate_EmptyFallbackReplies_ShouldFail()
        {
            SetField(
                "_fallbackReplies",
                new List<string>());

            Assert.IsFalse(_data.Validate(out string error));
            StringAssert.Contains("备用回复", error);
        }

        [Test]
        public void Validate_AllFallbackRepliesEmpty_ShouldFail()
        {
            SetField(
                "_fallbackReplies",
                new List<string> { "", "   " });

            Assert.IsFalse(_data.Validate(out string error));
            StringAssert.Contains("非空", error);
        }

        [Test]
        public void Properties_ShouldReturnConfiguredValues()
        {
            Assert.AreEqual("yan", _data.NpcId);
            Assert.AreEqual("砚", _data.NpcName);
            Assert.AreEqual("守门者", _data.RoleTitle);
            Assert.AreEqual("沉稳克制", _data.Persona);
            Assert.AreEqual("参与过记忆封存", _data.Background);
            Assert.AreEqual("语速缓慢", _data.SpeakingStyle);
            Assert.AreEqual(
                "不能透露未知事实",
                _data.KnowledgeBoundary);
            Assert.AreEqual("欢迎来到温室", _data.InitialGreeting);
            Assert.AreEqual(
                1,
                _data.FallbackReplies.Count);
        }

        private void SetField(string fieldName, object value)
        {
            FieldInfo field = typeof(NPCDialogueData).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(field, $"找不到字段：{fieldName}");
            field.SetValue(_data, value);
        }
    }
}