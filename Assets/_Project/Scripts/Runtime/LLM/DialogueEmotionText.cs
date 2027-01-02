namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// NPC 情绪枚举的中文展示名。
    /// 只负责把枚举翻译成界面文案，不改变 <see cref="DialogueEmotion"/> 的定义与 LLM 的 JSON 协议。
    /// </summary>
    public static class DialogueEmotionText
    {
        /// <summary>
        /// 把情绪枚举映射为中文短词；未定义的值回退枚举原文，避免界面出现空白。
        /// </summary>
        public static string Describe(DialogueEmotion emotion)
        {
            switch (emotion)
            {
                case DialogueEmotion.Neutral: return "平静";
                case DialogueEmotion.Happy: return "开心";
                case DialogueEmotion.Sad: return "悲伤";
                case DialogueEmotion.Angry: return "愤怒";
                case DialogueEmotion.Curious: return "好奇";
                case DialogueEmotion.Afraid: return "害怕";
                default: return emotion.ToString();
            }
        }
    }
}
