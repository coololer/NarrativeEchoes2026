namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// LLM HTTP 通信错误的分类。
    /// </summary>
    public enum LLMHttpErrorType
    {
        Configuration,
        Network,
        Timeout,
        Http,
        InvalidResponse
    }
}
