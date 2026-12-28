using System.Threading;
using NUnit.Framework;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.Tests
{
    public class DialogueHistoryTests
    {
        private DialogueHistory _history;

        [SetUp]
        public void SetUp()
        {
            _history = new DialogueHistory();
        }

        [Test]
        public void AddMessages_ShouldPreserveConversationOrder()
        {
            _history.AddUserMessage("yan", "你是谁？");
            _history.AddAssistantMessage("yan", "我是砚。");

            var messages = _history.GetMessages("yan");

            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("user", messages[0].Role);
            Assert.AreEqual("你是谁？", messages[0].Content);
            Assert.AreEqual("assistant", messages[1].Role);
            Assert.AreEqual("我是砚。", messages[1].Content);
        }

        [Test]
        public void AddMoreThanSixTurns_ShouldRemoveOldestTurn()
        {
            for (int i = 1; i <= 7; i++)
            {
                _history.AddUserMessage("yan", $"问题{i}");
                _history.AddAssistantMessage("yan", $"回答{i}");
            }

            var messages = _history.GetMessages("yan");

            Assert.AreEqual(6, _history.GetTurnCount("yan"));
            Assert.AreEqual(12, messages.Count);

            Assert.AreEqual("问题2", messages[0].Content);
            Assert.AreEqual("回答2", messages[1].Content);
            Assert.AreEqual("问题7", messages[10].Content);
            Assert.AreEqual("回答7", messages[11].Content);
        }

        [Test]
        public void DifferentNpcs_ShouldHaveIndependentHistory()
        {
            _history.AddUserMessage("yan", "你好，砚。");
            _history.AddAssistantMessage("yan", "你好，旅人。");

            _history.AddUserMessage("lan", "你好，澜。");
            _history.AddAssistantMessage("lan", "我在听。");

            var yanMessages = _history.GetMessages("yan");
            var lanMessages = _history.GetMessages("lan");

            Assert.AreEqual(2, yanMessages.Count);
            Assert.AreEqual(2, lanMessages.Count);

            Assert.AreEqual("你好，砚。", yanMessages[0].Content);
            Assert.AreEqual("你好，澜。", lanMessages[0].Content);
        }

        [Test]
        public void ClearNpc_ShouldOnlyClearTargetNpc()
        {
            _history.AddUserMessage("yan", "砚的问题");
            _history.AddAssistantMessage("yan", "砚的回答");

            _history.AddUserMessage("lan", "澜的问题");
            _history.AddAssistantMessage("lan", "澜的回答");

            _history.ClearNpc("yan");

            Assert.AreEqual(0, _history.GetMessages("yan").Count);
            Assert.AreEqual(2, _history.GetMessages("lan").Count);
        }

        [Test]
        public void ClearAll_ShouldClearEveryNpc()
        {
            _history.AddUserMessage("yan", "问题");
            _history.AddUserMessage("lan", "问题");

            _history.ClearAll();

            Assert.AreEqual(0, _history.GetTurnCount("yan"));
            Assert.AreEqual(0, _history.GetTurnCount("lan"));
        }

        [Test]
        public void InvalidMessages_ShouldBeRejected()
        {
            Assert.IsFalse(_history.AddUserMessage("yan", ""));
            Assert.IsFalse(_history.AddUserMessage("", "你好"));
            Assert.IsFalse(_history.AddAssistantMessage("yan", "回答"));

            Assert.AreEqual(0, _history.GetMessages("yan").Count);
        }

        [Test]
        public void PendingUserMessage_ShouldRemainInHistory()
        {
            _history.AddUserMessage("yan", "你知道出口在哪里吗？");

            var messages = _history.GetMessages("yan");

            Assert.AreEqual(1, messages.Count);
            Assert.AreEqual("user", messages[0].Role);
            Assert.AreEqual(1, _history.GetTurnCount("yan"));
        }

        [Test]
        public void AddAssistantTwice_ShouldRejectSecondReply()
        {
            _history.AddUserMessage("yan", "你好");

            Assert.IsTrue(
                _history.AddAssistantMessage("yan", "你好，旅人。"));

            Assert.IsFalse(
                _history.AddAssistantMessage("yan", "另一条回复"));

            Assert.AreEqual(2, _history.GetMessages("yan").Count);
        }

        [Test]
        public void TryAddCompletedTurn_ShouldAddUserAndAssistantTogether()
        {
            bool result = _history.TryAddCompletedTurn(
                "yan",
                "你是谁？",
                "我是砚。");

            var messages = _history.GetMessages("yan");

            Assert.IsTrue(result);
            Assert.AreEqual(1, _history.GetTurnCount("yan"));
            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("user", messages[0].Role);
            Assert.AreEqual("你是谁？", messages[0].Content);
            Assert.AreEqual("assistant", messages[1].Role);
            Assert.AreEqual("我是砚。", messages[1].Content);
        }

        [Test]
        public void TryAddCompletedTurn_WhenCancelled_ShouldNotAddAnything()
        {
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();

                bool result = _history.TryAddCompletedTurn(
                    "yan",
                    "你是谁？",
                    "我是砚。",
                    cts.Token);

                Assert.IsFalse(result);
            }

            Assert.AreEqual(0, _history.GetTurnCount("yan"));
            Assert.AreEqual(0, _history.GetMessages("yan").Count);
        }

        [Test]
        public void TryAddCompletedTurn_WithInvalidInput_ShouldReject()
        {
            Assert.IsFalse(
                _history.TryAddCompletedTurn(
                    "yan", "", "回答"));

            Assert.IsFalse(
                _history.TryAddCompletedTurn(
                    "yan", "问题", ""));

            Assert.IsFalse(
                _history.TryAddCompletedTurn(
                    "", "问题", "回答"));

            Assert.AreEqual(0, _history.GetTurnCount("yan"));
        }

        [Test]
        public void TryAddCompletedTurn_ShouldTrimOldestCompletedTurn()
        {
            for (int i = 1; i <= 7; i++)
            {
                _history.TryAddCompletedTurn(
                    "yan",
                    $"问题{i}",
                    $"回答{i}");
            }

            var messages = _history.GetMessages("yan");

            Assert.AreEqual(6, _history.GetTurnCount("yan"));
            Assert.AreEqual(12, messages.Count);
            Assert.AreEqual("问题2", messages[0].Content);
            Assert.AreEqual("回答2", messages[1].Content);
            Assert.AreEqual("问题7", messages[10].Content);
            Assert.AreEqual("回答7", messages[11].Content);
        }

        [Test]
        public void TryAddCompletedTurn_ShouldKeepNpcHistoriesIndependent()
        {
            _history.TryAddCompletedTurn(
                "yan", "砚的问题", "砚的回答");

            _history.TryAddCompletedTurn(
                "lan", "澜的问题", "澜的回答");

            var yanMessages = _history.GetMessages("yan");
            var lanMessages = _history.GetMessages("lan");

            Assert.AreEqual(2, yanMessages.Count);
            Assert.AreEqual(2, lanMessages.Count);
            Assert.AreEqual("砚的问题", yanMessages[0].Content);
            Assert.AreEqual("澜的问题", lanMessages[0].Content);
        }

        [Test]
        public void TryAddCompletedTurn_StructuredJsonAssistant_ShouldKeepContentIntact()
        {
            const string json =
                "{\"text\":\"愿回声指引你。\",\"emotion\":\"Curious\",\"favorabilityDelta\":2}";

            _history.TryAddCompletedTurn("yan", "你是谁？", json);

            var messages = _history.GetMessages("yan");

            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("assistant", messages[1].Role);
            Assert.AreEqual(json, messages[1].Content);
        }

        [Test]
        public void TryAddCompletedTurn_ShouldTrimWhitespace()
        {
            _history.TryAddCompletedTurn(
                " yan ",
                "  你好？  ",
                "  你好，旅人。  ");

            var messages = _history.GetMessages("yan");

            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("你好？", messages[0].Content);
            Assert.AreEqual("你好，旅人。", messages[1].Content);
        }
    }
}