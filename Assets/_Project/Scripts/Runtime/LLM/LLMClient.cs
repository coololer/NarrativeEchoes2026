using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 基于 HttpClient 的 OpenAI 兼容 Chat Completions 客户端。
    /// 复用单个 HttpClient，超时与取消通过 CancellationToken 控制。
    /// </summary>
    public sealed class LLMClient : IDisposable
    {
        private readonly LLMConfig _config;
        private readonly HttpClient _httpClient;
        private bool _disposed;

        public LLMClient(LLMConfig config)
            : this(config, null)
        {
        }

        /// <summary>
        /// 使用自定义 HttpMessageHandler 创建客户端，便于单元测试注入桩。
        /// 注入的 handler 由调用方负责释放。
        /// </summary>
        public LLMClient(
            LLMConfig config,
            HttpMessageHandler handler)
        {
            _config = config ??
                throw new ArgumentNullException(nameof(config));

            _httpClient = handler == null
                ? new HttpClient()
                : new HttpClient(handler, false);

            // 超时改由每次请求的 CancellationToken 控制，
            // 避免 HttpClient 默认 100 秒超时与配置不一致。
            _httpClient.Timeout = Timeout.InfiniteTimeSpan;
        }

        /// <summary>
        /// 发送聊天补全请求并解析模型回复。
        /// 主动取消抛出 OperationCanceledException，
        /// 其余失败抛出带分类的 LLMHttpException。
        /// </summary>
        public async Task<LLMResponse> SendAsync(
            LLMRequest request,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();

            if (!_config.Validate(out string configError))
            {
                throw new LLMHttpException(
                    LLMHttpErrorType.Configuration,
                    $"LLM 配置无效：{configError}");
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (request.Messages == null ||
                request.Messages.Count == 0)
            {
                throw new LLMHttpException(
                    LLMHttpErrorType.Configuration,
                    "LLM 请求至少需要一条消息。");
            }

            string json;

            try
            {
                json = JsonConvert.SerializeObject(request);
            }
            catch (Exception exception)
            {
                throw new LLMHttpException(
                    LLMHttpErrorType.Configuration,
                    "无法序列化 LLM 请求。",
                    0,
                    exception);
            }

            Uri endpoint = BuildEndpoint(_config.BaseUrl);
            string responseJson;
            long statusCode;

            using (HttpRequestMessage httpRequest =
                   CreateRequest(endpoint, json))
            using (CancellationTokenSource timeoutSource =
                   CancellationTokenSource.CreateLinkedTokenSource(
                       cancellationToken))
            {
                timeoutSource.CancelAfter(
                    TimeSpan.FromSeconds(_config.TimeoutSeconds));

                try
                {
                    using (HttpResponseMessage response =
                           await _httpClient.SendAsync(
                                   httpRequest,
                                   HttpCompletionOption.ResponseContentRead,
                                   timeoutSource.Token)
                               .ConfigureAwait(false))
                    {
                        statusCode = (long)response.StatusCode;

                        if (!response.IsSuccessStatusCode)
                        {
                            throw new LLMHttpException(
                                LLMHttpErrorType.Http,
                                BuildHttpErrorMessage(
                                    statusCode,
                                    response.ReasonPhrase),
                                statusCode);
                        }

                        responseJson =
                            await response.Content.ReadAsStringAsync()
                                .ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException exception)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw new OperationCanceledException(
                            "LLM 请求已取消。",
                            exception,
                            cancellationToken);
                    }

                    throw new LLMHttpException(
                        LLMHttpErrorType.Timeout,
                        $"LLM 请求超时（{_config.TimeoutSeconds} 秒）。",
                        0,
                        exception);
                }
                catch (LLMHttpException)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw new OperationCanceledException(
                            "LLM 请求已取消。",
                            exception,
                            cancellationToken);
                    }

                    throw new LLMHttpException(
                        LLMHttpErrorType.Network,
                        $"LLM 网络连接失败：{exception.Message}",
                        0,
                        exception);
                }
            }

            return ParseResponse(responseJson, statusCode);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _httpClient.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(LLMClient));
            }
        }

        private HttpRequestMessage CreateRequest(
            Uri endpoint,
            string json)
        {
            StringContent content = new StringContent(
                json,
                Encoding.UTF8);

            content.Headers.ContentType =
                new MediaTypeHeaderValue("application/json");

            HttpRequestMessage request = new HttpRequestMessage(
                HttpMethod.Post,
                endpoint);

            request.Content = content;
            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            if (_config.Provider ==
                    LLMProviderType.OpenAICompatible &&
                !string.IsNullOrWhiteSpace(_config.ApiKey))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        _config.ApiKey);
            }

            return request;
        }

        private static Uri BuildEndpoint(string baseUrl)
        {
            return new Uri(
                $"{baseUrl.TrimEnd('/')}/chat/completions",
                UriKind.Absolute);
        }

        private static string BuildHttpErrorMessage(
            long statusCode,
            string reasonPhrase)
        {
            if (string.IsNullOrWhiteSpace(reasonPhrase))
            {
                return $"LLM HTTP 请求失败：{statusCode}";
            }

            return $"LLM HTTP 请求失败：{statusCode}，{reasonPhrase}";
        }

        private static LLMResponse ParseResponse(
            string responseJson,
            long statusCode)
        {
            if (string.IsNullOrWhiteSpace(responseJson))
            {
                throw new LLMHttpException(
                    LLMHttpErrorType.InvalidResponse,
                    "LLM 服务返回了空响应。",
                    statusCode);
            }

            LLMResponse response;

            try
            {
                response = JsonConvert.DeserializeObject<LLMResponse>(
                    responseJson);
            }
            catch (Exception exception)
            {
                throw new LLMHttpException(
                    LLMHttpErrorType.InvalidResponse,
                    "LLM 响应不是有效的 JSON。",
                    statusCode,
                    exception);
            }

            if (response == null ||
                !response.TryGetContent(out _))
            {
                throw new LLMHttpException(
                    LLMHttpErrorType.InvalidResponse,
                    "LLM 响应中没有有效的候选回复内容。",
                    statusCode);
            }

            return response;
        }
    }
}
