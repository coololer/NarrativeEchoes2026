using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NarrativeEchoes.LLM;
using StubHandler = NarrativeEchoes.Tests.LLMClientTestSupport.StubHttpMessageHandler;

namespace NarrativeEchoes.Tests
{
    public class LLMClientTests
    {
        [Test]
        public async Task SendAsync_ValidRequest_ShouldPostExpectedRequestAndParseResponse()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();
            config.BaseUrl = "https://api.example.com/v1/";

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            LLMClientTestSupport.ValidResponseJson,
                            "OK")));

            using (LLMClient client = new LLMClient(config, handler))
            {
                LLMResponse response =
                    await client.SendAsync(
                        LLMClientTestSupport.CreateRequest());

                Assert.IsNotNull(response);
                Assert.AreEqual("chatcmpl-test", response.Id);
                Assert.IsTrue(
                    response.TryGetContent(out string content));
                Assert.AreEqual("Hello, traveler.", content);
            }

            Assert.AreEqual(1, handler.CallCount);
            Assert.AreEqual("POST", handler.Method);
            Assert.AreEqual(
                "https://api.example.com/v1/chat/completions",
                handler.RequestUri.ToString());
            Assert.AreEqual("Bearer", handler.AuthorizationScheme);
            Assert.AreEqual("sk-test-key", handler.AuthorizationParameter);
            Assert.AreEqual("application/json", handler.AcceptHeader);
            Assert.AreEqual("application/json", handler.ContentMediaType);

            JObject body = JObject.Parse(handler.RequestBody);

            Assert.AreEqual("test-model", (string)body["model"]);
            Assert.AreEqual(
                0.7d,
                (double)body["temperature"],
                0.0001d);
            Assert.AreEqual(256, (int)body["max_tokens"]);

            JArray messages = (JArray)body["messages"];

            Assert.AreEqual(1, messages.Count);
            Assert.AreEqual("user", (string)messages[0]["role"]);
            Assert.AreEqual(
                "Hello, who are you?",
                (string)messages[0]["content"]);
        }

        [Test]
        public async Task SendAsync_OllamaProvider_ShouldNotSendAuthorizationHeader()
        {
            LLMConfig config = LLMClientTestSupport.CreateOllamaConfig();
            config.ApiKey = "should-not-send";

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            LLMClientTestSupport.ValidResponseJson,
                            "OK")));

            using (LLMClient client = new LLMClient(config, handler))
            {
                LLMResponse response =
                    await client.SendAsync(
                        LLMClientTestSupport.CreateRequest());

                Assert.IsNotNull(response);
                Assert.IsTrue(response.TryGetContent(out _));
            }

            Assert.IsNull(handler.AuthorizationScheme);
            Assert.AreEqual(
                "http://localhost:11434/v1/chat/completions",
                handler.RequestUri.ToString());
        }

        [Test]
        public async Task SendAsync_UnauthorizedResponse_ShouldThrowHttpExceptionWith401()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.Unauthorized,
                            "{\"error\":{\"message\":\"Invalid API key\"}}",
                            "Unauthorized")));

            LLMHttpException exception;

            using (LLMClient client = new LLMClient(config, handler))
            {
                exception =
                    await LLMClientTestSupport.CaptureHttpExceptionAsync(
                        client,
                        LLMClientTestSupport.CreateRequest());
            }

            Assert.IsNotNull(exception);
            Assert.AreEqual(LLMHttpErrorType.Http, exception.ErrorType);
            Assert.AreEqual(401, exception.StatusCode);
            StringAssert.Contains("401", exception.Message);
            StringAssert.DoesNotContain("sk-test-key", exception.Message);
        }

        [Test]
        public async Task SendAsync_ServerErrorResponse_ShouldThrowHttpExceptionWith500()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.InternalServerError,
                            "{\"error\":{\"message\":\"Server error\"}}",
                            "Internal Server Error")));

            LLMHttpException exception;

            using (LLMClient client = new LLMClient(config, handler))
            {
                exception =
                    await LLMClientTestSupport.CaptureHttpExceptionAsync(
                        client,
                        LLMClientTestSupport.CreateRequest());
            }

            Assert.IsNotNull(exception);
            Assert.AreEqual(LLMHttpErrorType.Http, exception.ErrorType);
            Assert.AreEqual(500, exception.StatusCode);
            StringAssert.Contains("500", exception.Message);
        }

        [Test]
        public async Task SendAsync_InvalidConfig_ShouldThrowConfigurationWithoutSending()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();
            config.ApiKey = string.Empty;

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            LLMClientTestSupport.ValidResponseJson,
                            "OK")));

            LLMHttpException exception;

            using (LLMClient client = new LLMClient(config, handler))
            {
                exception =
                    await LLMClientTestSupport.CaptureHttpExceptionAsync(
                        client,
                        LLMClientTestSupport.CreateRequest());
            }

            Assert.IsNotNull(exception);
            Assert.AreEqual(
                LLMHttpErrorType.Configuration,
                exception.ErrorType);
            Assert.AreEqual(0, exception.StatusCode);
            Assert.AreEqual(0, handler.CallCount);
        }

        [Test]
        public async Task SendAsync_JsonModeRequest_ShouldSerializeResponseFormat()
        {
            LLMConfig config = LLMClientTestSupport.CreateOllamaConfig();

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            LLMClientTestSupport.ValidResponseJson,
                            "OK")));

            LLMRequest request = LLMClientTestSupport.CreateRequest();
            request.ResponseFormat = LLMResponseFormat.JsonObject();

            using (LLMClient client = new LLMClient(config, handler))
            {
                await client.SendAsync(request);
            }

            JObject body = JObject.Parse(handler.RequestBody);

            Assert.IsNotNull(body["response_format"]);
            Assert.AreEqual(
                "json_object",
                (string)body["response_format"]["type"]);
        }

        [Test]
        public async Task SendAsync_WithoutJsonMode_ShouldOmitResponseFormat()
        {
            LLMConfig config = LLMClientTestSupport.CreateOllamaConfig();

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            LLMClientTestSupport.ValidResponseJson,
                            "OK")));

            using (LLMClient client = new LLMClient(config, handler))
            {
                await client.SendAsync(
                    LLMClientTestSupport.CreateRequest());
            }

            JObject body = JObject.Parse(handler.RequestBody);

            Assert.IsNull(body["response_format"]);
        }
    }
}
