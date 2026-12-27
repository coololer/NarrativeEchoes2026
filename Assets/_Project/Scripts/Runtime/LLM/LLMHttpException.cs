using System;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// LLM HTTP 通信异常。
    /// 主动取消请求不会包装成此异常。
    /// </summary>
    public sealed class LLMHttpException : Exception
    {
        public LLMHttpErrorType ErrorType { get; }
        public long StatusCode { get; }

        public LLMHttpException(
            LLMHttpErrorType errorType,
            string message,
            long statusCode = 0,
            Exception innerException = null)
            : base(message, innerException)
        {
            ErrorType = errorType;
            StatusCode = statusCode;
        }
    }
}
