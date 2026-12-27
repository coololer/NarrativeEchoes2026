using System.Collections.Generic;
using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// OpenAI 兼容 Chat Completions 请求 DTO。
    /// </summary>
    public sealed class LLMRequest
    {
        [JsonProperty("model")]
        public string Model { get; set; }

        [JsonProperty("messages")]
        public List<LLMMessage> Messages { get; set; }
            = new List<LLMMessage>();

        [JsonProperty("temperature")]
        public float Temperature { get; set; } = 0.7f;

        [JsonProperty("max_tokens")]
        public int MaxTokens { get; set; } = 512;

        // 为 null 时不写入请求体，兼容不支持 JSON 模式的旧服务。
        [JsonProperty(
            "response_format",
            NullValueHandling = NullValueHandling.Ignore)]
        public LLMResponseFormat ResponseFormat { get; set; }
    }
}