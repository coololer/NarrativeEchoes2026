namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务生命周期状态。只回答「这个任务处在哪一步」，不承载进度与奖励。
    /// 状态推进只能由 QuestRuntime 的方法发起，UI 与外部系统只读取。
    /// </summary>
    public enum QuestState
    {
        /// <summary>尚未解锁，不可接取。</summary>
        Locked = 0,

        /// <summary>可以接取。</summary>
        Available = 1,

        /// <summary>已接取，目标进行中。</summary>
        InProgress = 2,

        /// <summary>目标全部完成，等待玩家提交。</summary>
        ReadyToTurnIn = 3,

        /// <summary>已提交并入账，不再推进。</summary>
        Completed = 4,

        /// <summary>已失败，不可再提交。</summary>
        Failed = 5,
    }
}
