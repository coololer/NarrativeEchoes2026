namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 请求打开指定 NPC 的 AI 对话。
    /// 携带的是只读配置资产，不携带场景 GameObject。
    /// </summary>
    public readonly struct AIDialogueRequestedEvent
    {
        public readonly NPCDialogueData NpcData;

        public AIDialogueRequestedEvent(NPCDialogueData npcData)
        {
            NpcData = npcData;
        }
    }
}