using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.Tests
{
    /// <summary>
    /// LLMClient 测试共用工厂与可注入的 HttpMessageHandler 桩。
    /// </summary>
    internal static class LLMClientTestSupport
    {
        public const string ValidResponseJson = @"{
            ""id"": ""chatcmpl-test"",
            ""model"": ""test-model"",
            ""choices"": [
                {
                    ""index"": 0,
                    ""message"": {
                        ""role"": ""assistant"",
                        ""content"": ""Hello, traveler.""
                    },
                    ""finish_reason"": ""stop""
                }
            ]
        }";

        public static LLMConfig CreateOpenAIConfig()
        {
            LLMConfig config = LLMConfig.CreateDefault();
            config.Provider = LLMProviderType.OpenAICompatible;
            config.BaseUrl = "https://api.example.com/v1";
            config.Model = "test-model";
            config.ApiKey = "sk-test-key";
            config.TimeoutSeconds = 8;

            return config;
        }

        public static LLMConfig CreateOllamaConfig()
        {
            LLMConfig config = LLMConfig.CreateDefault();
            config.Provider = LLMProviderType.Ollama;
            config.BaseUrl = "http://localhost:11434/v1";
            config.Model = "test-model";
            config.ApiKey = string.Empty;
            config.TimeoutSeconds = 8;

            return config;
        }

        public static LLMRequest CreateRequest()
        {
            return new LLMRequest
            {
                Model = "test-model",
                Messages = new List<LLMMessage>
                {
                    LLMMessage.User("Hello, who are you?")
                },
                Temperature = 0.7f,
                MaxTokens = 256
            };
        }

        public static HttpResponseMessage JsonResponse(
            HttpStatusCode statusCode,
            string json,
            string reasonPhrase)
        {
            return new HttpResponseMessage(statusCode)
            {
                ReasonPhrase = reasonPhrase,
                Content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json")
            };
        }

        public static async Task<LLMHttpException> CaptureHttpExceptionAsync(
            LLMClient client,
            LLMRequest request,
            CancellationToken cancellationToken = default)
        {
            try
            {
                await client.SendAsync(request, cancellationToken);
            }
            catch (LLMHttpException exception)
            {
                return exception;
            }

            return null;
        }

        /// <summary>
        /// 记录请求内容并按测试委托返回响应或抛出异常的桩处理器。
        /// </summary>
        internal sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<
                HttpRequestMessage,
                CancellationToken,
                Task<HttpResponseMessage>> _responder;

            public StubHttpMessageHandler(
                Func<
                    HttpRequestMessage,
                    CancellationToken,
                    Task<HttpResponseMessage>> responder)
            {
                _responder = responder ??
                    throw new ArgumentNullException(nameof(responder));
            }

            public int CallCount { get; private set; }
            public string Method { get; private set; }
            public Uri RequestUri { get; private set; }
            public string AuthorizationScheme { get; private set; }
            public string AuthorizationParameter { get; private set; }
            public string AcceptHeader { get; private set; }
            public string ContentMediaType { get; private set; }
            public string RequestBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                CallCount++;
                Method = request.Method.Method;
                RequestUri = request.RequestUri;
                AuthorizationScheme =
                    request.Headers.Authorization?.Scheme;
                AuthorizationParameter =
                    request.Headers.Authorization?.Parameter;
                AcceptHeader = request.Headers.Accept.ToString();
                ContentMediaType =
                    request.Content?.Headers.ContentType?.MediaType;
                RequestBody = request.Content == null
                    ? null
                    : await request.Content.ReadAsStringAsync()
                        .ConfigureAwait(false);

                return await _responder(request, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }
}
