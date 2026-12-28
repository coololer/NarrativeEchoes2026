using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// LLM 返回的结构化 NPC 对话结果。
    ///
    /// 注意：
    /// 该对象只承载表现层建议，不具有修改游戏状态的权限。
    /// 好感变化采用严格契约：超出 [-5, 5] 直接抛出 ArgumentOutOfRangeException，
    /// 不做静默截断；LLMResponseParser 在解析阶段同样会拒绝超范围值。
    /// </summary>
    public sealed class LLMDialogueResponse
    {
        public const int MinFavorabilityDelta = -5;
        public const int MaxFavorabilityDelta = 5;

        [JsonProperty("text")]
        public string Text { get; private set; }

        [JsonProperty("emotion")]
        public DialogueEmotion Emotion { get; private set; }

        [JsonProperty("favorabilityDelta")]
        public int FavorabilityDelta { get; private set; }

        /// <summary>
        /// 构造结构化对话结果。
        /// favorabilityDelta 必须在 [-5, 5] 内，否则抛出 ArgumentOutOfRangeException。
        /// </summary>
        [JsonConstructor]
        public LLMDialogueResponse(
            string text,
            DialogueEmotion emotion,
            int favorabilityDelta)
        {
            if (favorabilityDelta < MinFavorabilityDelta ||
                favorabilityDelta > MaxFavorabilityDelta)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(favorabilityDelta),
                    favorabilityDelta,
                    $"好感变化必须在 {MinFavorabilityDelta} 到 " +
                    $"{MaxFavorabilityDelta} 之间。");
            }

            Text = text;
            Emotion = emotion;
            FavorabilityDelta = favorabilityDelta;
        }

        /// <summary>
        /// 序列化为写入对话历史的标准化 JSON 字符串，
        /// 字段与系统提示中的输出契约一致，供多轮请求作为 assistant 示例回传。
        /// </summary>
        public string ToHistoryJson()
        {
            JObject json = new JObject
            {
                ["text"] = Text ?? string.Empty,
                ["emotion"] = Emotion.ToString(),
                ["favorabilityDelta"] = FavorabilityDelta
            };

            return json.ToString(Formatting.None);
        }
    }
}
