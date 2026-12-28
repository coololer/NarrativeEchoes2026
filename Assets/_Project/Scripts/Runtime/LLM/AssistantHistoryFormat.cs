namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 助手回复写入 DialogueHistory 时采用的格式。
    /// 系统提示要求模型输出 JSON，历史中的 assistant 消息也会被模型当作示例，
    /// 因此默认写入标准化 JSON，避免小模型在多轮后退化为纯文本输出。
    /// </summary>
    public enum AssistantHistoryFormat
    {
        /// <summary>
        /// 写入与输出契约一致的标准化 JSON（text / emotion / favorabilityDelta）。
        /// 推荐默认值：历史示例与系统提示一致，可显著降低多轮格式漂移。
        /// </summary>
        StructuredJson = 0,

        /// <summary>
        /// 仅写入 dialogueResponse.Text 纯文本，保留旧行为。
        /// 仅在需要兼容旧测试或特殊调试场景时使用。
        /// </summary>
        PlainText = 1
    }
}
