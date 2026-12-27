namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// LLM 服务提供者类型。
    /// 两种类型都使用 OpenAI 兼容的 Chat Completions 请求格式。
    /// </summary>
    public enum LLMProviderType
    {
        OpenAICompatible = 0,
        Ollama = 1
    }
}