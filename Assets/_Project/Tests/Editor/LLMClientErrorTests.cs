using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using NarrativeEchoes.LLM;
using StubHandler = NarrativeEchoes.Tests.LLMClientTestSupport.StubHttpMessageHandler;

namespace NarrativeEchoes.Tests
{
    public class LLMClientErrorTests
    {
        [Test]
        public async Task SendAsync_NetworkFailure_ShouldThrowNetworkException()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();

            StubHandler handler =
                new StubHandler((request, token) =>
                {
                    throw new HttpRequestException(
                        "Cannot connect to destination host");
                });

            LLMHttpException exception;

            using (LLMClient client = new LLMClient(config, handler))
            {
                exception =
                    await LLMClientTestSupport.CaptureHttpExceptionAsync(
                        client,
                        LLMClientTestSupport.CreateRequest());
            }

            Assert.IsNotNull(exception);
            Assert.AreEqual(LLMHttpErrorType.Network, exception.ErrorType);
            Assert.AreEqual(0, exception.StatusCode);
            StringAssert.Contains("网络连接失败", exception.Message);
            StringAssert.Contains(
                "Cannot connect to destination host",
                exception.Message);
            StringAssert.DoesNotContain("sk-test-key", exception.Message);
            Assert.IsInstanceOf<HttpRequestException>(
                exception.InnerException);
        }

        [Test]
        public async Task SendAsync_RequestExceedsTimeout_ShouldThrowTimeoutException()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();
            config.TimeoutSeconds = 1;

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
                            LLMClientTestSupport.ValidResponseJson,
                            "OK");
                    });

            LLMHttpException exception;
            Stopwatch stopwatch = Stopwatch.StartNew();

            using (LLMClient client = new LLMClient(config, handler))
            {
                exception =
                    await LLMClientTestSupport.CaptureHttpExceptionAsync(
                        client,
                        LLMClientTestSupport.CreateRequest());
            }

            stopwatch.Stop();

            Assert.IsNotNull(exception);
            Assert.AreEqual(LLMHttpErrorType.Timeout, exception.ErrorType);
            Assert.AreEqual(0, exception.StatusCode);
            StringAssert.Contains("超时", exception.Message);
            Assert.IsTrue(
                stopwatch.Elapsed < TimeSpan.FromSeconds(4),
                $"超时耗时过长：{stopwatch.Elapsed}");
        }

        [Test]
        public async Task SendAsync_CallerCancels_ShouldThrowOperationCanceledException()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();
            config.TimeoutSeconds = 8;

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
                            LLMClientTestSupport.ValidResponseJson,
                            "OK");
                    });

            using (CancellationTokenSource source =
                   new CancellationTokenSource())
            {
                source.CancelAfter(TimeSpan.FromMilliseconds(100));

                OperationCanceledException canceled = null;
                LLMHttpException httpException = null;
                Stopwatch stopwatch = Stopwatch.StartNew();

                using (LLMClient client = new LLMClient(config, handler))
                {
                    try
                    {
                        await client.SendAsync(
                            LLMClientTestSupport.CreateRequest(),
                            source.Token);
                    }
                    catch (OperationCanceledException exception)
                    {
                        canceled = exception;
                    }
                    catch (LLMHttpException exception)
                    {
                        httpException = exception;
                    }
                }

                stopwatch.Stop();

                Assert.IsNull(httpException);
                Assert.IsNotNull(canceled);
                Assert.IsTrue(source.IsCancellationRequested);
                Assert.AreEqual(
                    source.Token,
                    canceled.CancellationToken);
                StringAssert.Contains("取消", canceled.Message);
                Assert.IsTrue(
                    stopwatch.Elapsed < TimeSpan.FromSeconds(4),
                    $"取消响应过慢：{stopwatch.Elapsed}");
            }
        }

        [Test]
        public async Task SendAsync_InvalidJsonResponse_ShouldThrowInvalidResponse()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            "not-json",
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
                LLMHttpErrorType.InvalidResponse,
                exception.ErrorType);
            Assert.AreEqual(200, exception.StatusCode);
            StringAssert.Contains("JSON", exception.Message);
        }

        [Test]
        public async Task SendAsync_ResponseWithoutContent_ShouldThrowInvalidResponse()
        {
            LLMConfig config = LLMClientTestSupport.CreateOpenAIConfig();

            StubHandler handler =
                new StubHandler(
                    (request, token) => Task.FromResult(
                        LLMClientTestSupport.JsonResponse(
                            HttpStatusCode.OK,
                            "{\"id\":\"chatcmpl-empty\",\"choices\":[]}",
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
                LLMHttpErrorType.InvalidResponse,
                exception.ErrorType);
            Assert.AreEqual(200, exception.StatusCode);
            StringAssert.Contains("候选", exception.Message);
        }
    }
}
