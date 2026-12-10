namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务目标的判定类型。事件驱动推进时先按类型对齐事件来源，再按
    /// TargetId 精确匹配对象，两者都命中才累加进度——只比对其中一项会把
    /// 「击败史莱姆」错算成「收集史莱姆掉落的物品」。
    /// </summary>
    public enum QuestObjectiveType
    {
        /// <summary>击败指定敌人。TargetId 填敌人稳定 ID。</summary>
        KillEnemy = 0,

        /// <summary>收集指定物品。TargetId 填物品稳定 ID。</summary>
        CollectItem = 1,

        /// <summary>与指定 NPC 对话。TargetId 填 NPC 稳定 ID。</summary>
        TalkToNPC = 2,

        /// <summary>到达指定地点。第一版只占位，没有区域触发器，不参与判定。</summary>
        ReachLocation = 3,
    }
}
