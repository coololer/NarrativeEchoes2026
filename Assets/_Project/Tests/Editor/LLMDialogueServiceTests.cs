using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NarrativeEchoes.LLM;
using NarrativeEchoes.Narrative;
using UnityEngine;
using StubHandler =
    NarrativeEchoes.Tests.LLMClientTestSupport.StubHttpMessageHandler;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace NarrativeEchoes.Tests
{
    public class LLMDialogueServiceTests
    {
        private const string NpcId = "yan";

        private const string ValidDialogueJson =
            "{\"text\":\"愿回声指引你。\",\"emotion\":\"Curious\"," +
            "\"favorabilityDelta\":2}";

        private NPCDialogueData _npc;
        private DialogueHistory _history;
        private LLMConfig _config;

        [SetUp]
        public void SetUp()
        {
            _history = new DialogueHistory();
            _config = LLMClientTestSupport.CreateOllamaConfig();

            _npc = ScriptableObject.CreateInstance<NPCDialogueData>();

            SetField("_npcId", NpcId);
            SetField("_npcName", "砚");
            SetField("_roleTitle", "守门者");
            SetField("_persona", "沉稳、克制、谨慎");
            SetField("_background", "参与过记忆封存");
            SetField("_speakingStyle", "短句、隐喻");
            SetField(
                "_knowledgeBoundary",
                "知道自己参与过封存，不知道完整真相。");
            SetField("_initialGreeting", "……你来了。");
            SetField(
                "_fallbackReplies",
                new List<string> { "……回声太远了。" });
        }

        [TearDown]
        public void TearDown()
        {
            if (_npc != null)
            {
                ScriptableObject.DestroyImmediate(_npc);
            }
        }

        [Test]
        public async Task SendDialogueAsync_ValidResponse_ShouldCommitHistoryAtomically()
        {
            StubHandler handler = DialogueHandler();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                LLMDialogueResponse response =
                    await service.SendDialogueAsync(
                        _npc,
                        null,
                        "  你是谁？  ");

                Assert.IsNotNull(response);
                Assert.AreEqual("愿回声指引你。", response.Text);
                Assert.AreEqual(
                    DialogueEmotion.Curious,
                    response.Emotion);
                Assert.AreEqual(2, response.FavorabilityDelta);
            }

            Assert.AreEqual(1, handler.CallCount);
            Assert.AreEqual(1, _history.GetTurnCount(NpcId));

            IReadOnlyList<LLMMessage> messages =
                _history.GetMessages(NpcId);

            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("user", messages[0].Role);
            Assert.AreEqual("你是谁？", messages[0].Content);
            Assert.AreEqual("assistant", messages[1].Role);

            bool historyParsed = LLMResponseParser.TryParse(
                messages[1].Content,
                out LLMDialogueResponse historyResponse,
                out string historyError);

            Assert.IsTrue(historyParsed, historyError);
            Assert.AreEqual("愿回声指引你。", historyResponse.Text);
            Assert.AreEqual(
                DialogueEmotion.Curious,
                historyResponse.Emotion);
            Assert.AreEqual(2, historyResponse.FavorabilityDelta);
        }

        [Test]
        public async Task SendDialogueAsync_UseJsonModeTrue_ShouldSendResponseFormat()
        {
            _config.UseJsonMode = true;
            StubHandler handler = DialogueHandler();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                await service.SendDialogueAsync(
                    _npc,
                    null,
                    "你是谁？");
            }

            JObject body = JObject.Parse(handler.RequestBody);

            Assert.IsNotNull(body["response_format"]);
            Assert.AreEqual(
                "json_object",
                (string)body["response_format"]["type"]);
            Assert.AreEqual(1, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_UseJsonModeFalse_ShouldOmitResponseFormat()
        {
            _config.UseJsonMode = false;
            StubHandler handler = DialogueHandler();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                LLMDialogueResponse response =
                    await service.SendDialogueAsync(
                        _npc,
                        null,
                        "你是谁？");

                Assert.IsNotNull(response);
                Assert.AreEqual("愿回声指引你。", response.Text);
            }

            JObject body = JObject.Parse(handler.RequestBody);

            Assert.IsNull(body["response_format"]);
            Assert.AreEqual(1, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_HttpClientError_ShouldNotCommitHistory()
        {
            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.Unauthorized,
                            "{\"error\":{\"message\":\"Invalid API key\"}}",
                            "Unauthorized")));

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                LLMHttpException exception =
                    await CatchAsync<LLMHttpException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？"));

                Assert.IsNotNull(exception);
                Assert.AreEqual(
                    LLMHttpErrorType.Http,
                    exception.ErrorType);
                Assert.AreEqual(401, exception.StatusCode);
            }

            Assert.AreEqual(1, handler.CallCount);
            Assert.AreEqual(0, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_HttpServerError_ShouldPreserveExistingHistory()
        {
            _history.TryAddCompletedTurn(
                NpcId,
                "先前的问题",
                "先前的回复");

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.InternalServerError,
                            "{\"error\":{\"message\":\"Server error\"}}",
                            "Internal Server Error")));

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                LLMHttpException exception =
                    await CatchAsync<LLMHttpException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？"));

                Assert.IsNotNull(exception);
                Assert.AreEqual(
                    LLMHttpErrorType.Http,
                    exception.ErrorType);
                Assert.AreEqual(500, exception.StatusCode);
            }

            Assert.AreEqual(1, _history.GetTurnCount(NpcId));

            IReadOnlyList<LLMMessage> messages =
                _history.GetMessages(NpcId);

            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("先前的问题", messages[0].Content);
            Assert.AreEqual("先前的回复", messages[1].Content);
        }

        [Test]
        public async Task SendDialogueAsync_NetworkFailure_ShouldNotCommitHistory()
        {
            StubHandler handler =
                new StubHandler((request, token) =>
                {
                    throw new HttpRequestException(
                        "Connection refused");
                });

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                LLMHttpException exception =
                    await CatchAsync<LLMHttpException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？"));

                Assert.IsNotNull(exception);
                Assert.AreEqual(
                    LLMHttpErrorType.Network,
                    exception.ErrorType);
                Assert.AreEqual(0, exception.StatusCode);
            }

            Assert.AreEqual(0, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_Timeout_ShouldNotCommitHistory()
        {
            _config.TimeoutSeconds = 1;

            StubHandler handler =
                new StubHandler(
                    async (request, token) =>
                    {
                        await Task.Delay(
                                TimeSpan.FromSeconds(5),
                                token)
                            .ConfigureAwait(false);

                        return LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            ChatCompletionWithContent(
                                ValidDialogueJson),
                            "OK");
                    });

            LLMHttpException exception;
            Stopwatch stopwatch = Stopwatch.StartNew();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                exception =
                    await CatchAsync<LLMHttpException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？"));
            }

            stopwatch.Stop();

            Assert.IsNotNull(exception);
            Assert.AreEqual(
                LLMHttpErrorType.Timeout,
                exception.ErrorType);
            Assert.AreEqual(0, exception.StatusCode);
            Assert.IsTrue(
                stopwatch.Elapsed < TimeSpan.FromSeconds(4),
                $"超时耗时过长：{stopwatch.Elapsed}");
            Assert.AreEqual(0, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_CallerCancels_ShouldNotCommitHistory()
        {
            _config.TimeoutSeconds = 8;

            StubHandler handler =
                new StubHandler(
                    async (request, token) =>
                    {
                        await Task.Delay(
                                TimeSpan.FromSeconds(5),
                                token)
                            .ConfigureAwait(false);

                        return LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            ChatCompletionWithContent(
                                ValidDialogueJson),
                            "OK");
                    });

            using (CancellationTokenSource source =
                   new CancellationTokenSource())
            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                source.CancelAfter(TimeSpan.FromMilliseconds(100));

                OperationCanceledException canceled =
                    await CatchAsync<OperationCanceledException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？",
                            source.Token));

                Assert.IsNotNull(canceled);
                Assert.AreEqual(
                    source.Token,
                    canceled.CancellationToken);
            }

            Assert.AreEqual(0, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_InvalidDialogueJson_ShouldNotCommitHistory()
        {
            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            ChatCompletionWithContent("这不是 JSON"),
                            "OK")));

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                InvalidOperationException exception =
                    await CatchAsync<InvalidOperationException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？"));

                Assert.IsNotNull(exception);
                StringAssert.Contains("解析失败", exception.Message);
            }

            Assert.AreEqual(1, handler.CallCount);
            Assert.AreEqual(0, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_InvalidOuterJson_ShouldNotCommitHistory()
        {
            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            "not-json",
                            "OK")));

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                LLMHttpException exception =
                    await CatchAsync<LLMHttpException>(
                        () => service.SendDialogueAsync(
                            _npc,
                            null,
                            "你是谁？"));

                Assert.IsNotNull(exception);
                Assert.AreEqual(
                    LLMHttpErrorType.InvalidResponse,
                    exception.ErrorType);
                Assert.AreEqual(200, exception.StatusCode);
            }

            Assert.AreEqual(0, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_ShouldNotModifyGameContext()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);

            StubHandler handler = DialogueHandler();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                await service.SendDialogueAsync(
                    _npc,
                    context,
                    "你是谁？");
            }

            Assert.AreEqual(1, context.StoryVariables.Count);
            Assert.AreEqual(
                1,
                context.StoryVariables["ending_seal_reached"]);
            Assert.IsNull(context.Stats);
            Assert.IsNull(context.Inventory);
            Assert.IsNull(context.Quests);
            Assert.AreEqual(1, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_WithAIEndingWhitelist_ShouldIncludeReachedEndingInChinese()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 0);
            context.SetStoryVariable("ending_retell_reached", 1);
            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("public_trust", 2);

            StubHandler handler = DialogueHandler();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service = new LLMDialogueService(
                _config,
                _history,
                client,
                AIInputPresenter.CreateDialoguePromptBuilder()))
            {
                await service.SendDialogueAsync(
                    _npc,
                    context,
                    "你记得结局吗？");
            }

            JObject body = JObject.Parse(handler.RequestBody);
            JArray sentMessages = (JArray)body["messages"];
            string system = (string)sentMessages[0]["content"];

            Assert.AreEqual("system", (string)sentMessages[0]["role"]);
            StringAssert.Contains("玩家已经达成的结局：", system);
            StringAssert.Contains("- 封存核心", system);
            StringAssert.Contains("- 共述回声", system);
            StringAssert.Contains("- trust = 2", system);
            StringAssert.DoesNotContain("重启回声", system);
            StringAssert.DoesNotContain("ending_seal_reached", system);
            StringAssert.DoesNotContain("ending_restart_reached", system);
            StringAssert.DoesNotContain("ending_retell_reached", system);
            StringAssert.DoesNotContain("testimony_yan", system);

            Assert.AreEqual(5, context.StoryVariables.Count);
            Assert.AreEqual(
                1,
                context.StoryVariables["ending_seal_reached"]);
            Assert.AreEqual(
                0,
                context.StoryVariables["ending_restart_reached"]);
            Assert.AreEqual(
                1,
                context.StoryVariables["ending_retell_reached"]);
            Assert.AreEqual(1, context.StoryVariables["testimony_yan"]);
            Assert.AreEqual(2, context.StoryVariables["public_trust"]);
            Assert.AreEqual(1, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_SecondTurn_ShouldSendStructuredHistory()
        {
            List<string> requestBodies = new List<string>();
            StubHandler handler = null;

            handler = new StubHandler(
                (request, token) =>
                {
                    requestBodies.Add(handler.RequestBody);

                    return Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            ChatCompletionWithContent(
                                ValidDialogueJson),
                            "OK"));
                });

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(_config, _history, client))
            {
                await service.SendDialogueAsync(
                    _npc, null, "第一问");
                await service.SendDialogueAsync(
                    _npc, null, "第二问");
            }

            Assert.AreEqual(2, requestBodies.Count);

            JObject secondBody = JObject.Parse(requestBodies[1]);
            JArray sentMessages =
                (JArray)secondBody["messages"];

            Assert.AreEqual(4, sentMessages.Count);
            Assert.AreEqual("system", (string)sentMessages[0]["role"]);
            Assert.AreEqual("user", (string)sentMessages[1]["role"]);
            Assert.AreEqual("第一问", (string)sentMessages[1]["content"]);
            Assert.AreEqual("assistant", (string)sentMessages[2]["role"]);
            Assert.AreEqual("user", (string)sentMessages[3]["role"]);
            Assert.AreEqual("第二问", (string)sentMessages[3]["content"]);

            string assistantContent =
                (string)sentMessages[2]["content"];

            bool historyParsed = LLMResponseParser.TryParse(
                assistantContent,
                out LLMDialogueResponse historyResponse,
                out string historyError);

            Assert.IsTrue(historyParsed, historyError);
            Assert.AreEqual("愿回声指引你。", historyResponse.Text);
            Assert.AreEqual(
                DialogueEmotion.Curious,
                historyResponse.Emotion);
            Assert.AreEqual(2, historyResponse.FavorabilityDelta);
            Assert.AreEqual(2, _history.GetTurnCount(NpcId));
        }

        [Test]
        public async Task SendDialogueAsync_PlainTextHistoryOption_ShouldStorePlainText()
        {
            StubHandler handler = DialogueHandler();

            using (LLMClient client = new LLMClient(_config, handler))
            using (LLMDialogueService service =
                   new LLMDialogueService(
                       _config,
                       _history,
                       client,
                       assistantHistoryFormat:
                           AssistantHistoryFormat.PlainText))
            {
                await service.SendDialogueAsync(
                    _npc, null, "你是谁？");
            }

            IReadOnlyList<LLMMessage> messages =
                _history.GetMessages(NpcId);

            Assert.AreEqual(2, messages.Count);
            Assert.AreEqual("assistant", messages[1].Role);
            Assert.AreEqual("愿回声指引你。", messages[1].Content);
        }

        [Test]
        public void Constructor_InvalidHistoryFormat_ShouldThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new LLMDialogueService(
                    _config,
                    _history,
                    promptBuilder: null,
                    assistantHistoryFormat:
                        (AssistantHistoryFormat)99));
        }

        [Test]
        public async Task Dispose_InjectedClientNotOwned_ShouldKeepClientUsable()
        {
            StubHandler handler = DialogueHandler();
            LLMClient client = new LLMClient(_config, handler);
            LLMDialogueService service =
                new LLMDialogueService(_config, _history, client);

            try
            {
                service.Dispose();

                await CatchAsync<ObjectDisposedException>(
                    () => service.SendDialogueAsync(
                        _npc,
                        null,
                        "你是谁？"));

                LLMResponse response = await client.SendAsync(
                    LLMClientTestSupport.CreateRequest());

                Assert.IsNotNull(response);
                Assert.AreEqual(1, handler.CallCount);
            }
            finally
            {
                service.Dispose();
                client.Dispose();
            }
        }

        [Test]
        public async Task Dispose_InjectedClientOwned_ShouldDisposeClient()
        {
            StubHandler handler = DialogueHandler();
            LLMClient client = new LLMClient(_config, handler);
            LLMDialogueService service =
                new LLMDialogueService(
                    _config,
                    _history,
                    client,
                    ownsClient: true);

            service.Dispose();
            service.Dispose();

            await CatchAsync<ObjectDisposedException>(
                () => client.SendAsync(
                    LLMClientTestSupport.CreateRequest()));
        }

        [Test]
        public async Task Dispose_WithoutInjectedClient_ShouldRejectFurtherCalls()
        {
            LLMDialogueService service =
                new LLMDialogueService(_config, _history);

            service.Dispose();
            service.Dispose();

            await CatchAsync<ObjectDisposedException>(
                () => service.SendDialogueAsync(
                    _npc,
                    null,
                    "你是谁？"));
        }

        [Test]
        public void Constructor_NullClient_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new LLMDialogueService(
                    _config,
                    _history,
                    (LLMClient)null));
        }

        /// <summary>
        /// 以 await 方式捕获指定异常。
        /// 不使用 Assert.ThrowsAsync / Assert.CatchAsync：它们在 NUnit 内部
        /// 同步阻塞等待任务，而 async lambda 的续体会排回 Unity 主线程
        /// SynchronizationContext，遇到真正异步（如 Task.Delay）的用例会死锁。
        /// </summary>
        private static async Task<TException> CatchAsync<TException>(
            Func<Task> action)
            where TException : Exception
        {
            try
            {
                await action();
            }
            catch (TException exception)
            {
                return exception;
            }

            Assert.Fail(
                $"预期抛出 {typeof(TException).Name}，但调用正常返回。");
            return null;
        }

        private static StubHandler DialogueHandler()
        {
            return new StubHandler(
                (request, token) => Task.FromResult(
                    LLMClientTestSupport.JsonResponse(
                        HttpStatusCode.OK,
                        ChatCompletionWithContent(
                            ValidDialogueJson),
                        "OK")));
        }

        private static string ChatCompletionWithContent(
            string content)
        {
            JObject body = new JObject
            {
                ["id"] = "chatcmpl-test",
                ["model"] = "test-model",
                ["choices"] = new JArray
                {
                    new JObject
                    {
                        ["index"] = 0,
                        ["message"] = new JObject
                        {
                            ["role"] = "assistant",
                            ["content"] = content
                        },
                        ["finish_reason"] = "stop"
                    }
                }
            };

            return body.ToString(Formatting.None);
        }

        private void SetField(string fieldName, object value)
        {
            FieldInfo field = typeof(NPCDialogueData).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(field, $"找不到字段：{fieldName}");
            field.SetValue(_npc, value);
        }
    }
}
