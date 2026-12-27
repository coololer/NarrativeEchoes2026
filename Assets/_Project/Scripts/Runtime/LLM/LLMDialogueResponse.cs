using Newtonsoft.Json;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// LLM 返回的结构化 NPC 对话结果。
    ///
    /// 注意：
    /// 该对象只承载表现层建议，不具有修改游戏状态的权限。
    /// </summary>
    public sealed class LLMDialogueResponse
    {
        [JsonProperty("text")]
        public string Text { get; private set; }

        [JsonProperty("emotion")]
        public DialogueEmotion Emotion { get; private set; }

        [JsonProperty("favorabilityDelta")]
        public int FavorabilityDelta { get; private set; }

        [JsonConstructor]
        public LLMDialogueResponse(
            string text,
            DialogueEmotion emotion,
            int favorabilityDelta)
        {
            Text = text;
            Emotion = emotion;
            FavorabilityDelta = ClampFavorabilityDelta(
                favorabilityDelta);
        }

        private static int ClampFavorabilityDelta(int value)
        {
            if (value < -5)
            {
                return -5;
            }

            if (value > 5)
            {
                return 5;
            }

            return value;
        }
    }
}