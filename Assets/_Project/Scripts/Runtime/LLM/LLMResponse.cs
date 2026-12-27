using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// OpenAI Chat Completions 响应 DTO。
    /// </summary>
    public sealed class LLMResponse
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("model")]
        public string Model { get; set; }

        [JsonProperty("choices")]
        public LLMChoice[] Choices { get; set; }

        /// <summary>
        /// 获取第一条候选回复文本。
        /// </summary>
        public bool TryGetContent(out string content)
        {
            content = null;

            if (Choices == null || Choices.Length == 0)
            {
                return false;
            }

            LLMMessage message = Choices[0]?.Message;

            if (message == null ||
                string.IsNullOrWhiteSpace(message.Content))
            {
                return false;
            }

            content = message.Content;
            return true;
        }
    }
}
