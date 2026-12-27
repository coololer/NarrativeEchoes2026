using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// OpenAI Chat Completions 响应中的单条候选回复。
    /// </summary>
    public sealed class LLMChoice
    {
        [JsonProperty("index")]
        public int Index { get; set; }

        [JsonProperty("message")]
        public LLMMessage Message { get; set; }

        [JsonProperty("finish_reason")]
        public string FinishReason { get; set; }
    }
}
