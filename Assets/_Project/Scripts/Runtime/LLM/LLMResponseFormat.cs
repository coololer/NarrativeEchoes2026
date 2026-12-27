using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// Chat Completions 请求的 response_format 字段。
    /// 当前只使用 JSON 模式，要求模型输出单个 JSON 对象，
    /// 避免模型忽略提示词中的格式要求而返回纯文本。
    /// </summary>
    public sealed class LLMResponseFormat
    {
        public const string JsonObjectType = "json_object";

        [JsonProperty("type")]
        public string Type { get; set; } = JsonObjectType;

        /// <summary>
        /// 创建 JSON 对象模式配置。
        /// </summary>
        public static LLMResponseFormat JsonObject()
        {
            return new LLMResponseFormat();
        }
    }
}
