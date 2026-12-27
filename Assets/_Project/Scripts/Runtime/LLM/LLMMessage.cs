using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 一条标准对话消息。
    /// </summary>
    public sealed class LLMMessage
    {
        [JsonProperty("role")]
        public string Role { get; private set; }

        [JsonProperty("content")]
        public string Content { get; private set; }

        [JsonConstructor]
        public LLMMessage(string role, string content)
        {
            Role = role;
            Content = content;
        }

        public static LLMMessage System(string content)
        {
            return new LLMMessage("system", content);
        }

        public static LLMMessage User(string content)
        {
            return new LLMMessage("user", content);
        }

        public static LLMMessage Assistant(string content)
        {
            return new LLMMessage("assistant", content);
        }
    }
}