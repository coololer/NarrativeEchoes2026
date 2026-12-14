namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务命令的返回结果。用枚举而不是 bool，是为了让调用方（UI / 测试 / 后续存档）
    /// 能按失败原因分支，而不是只能从 Console 日志猜发生了什么。
    /// </summary>
    public enum QuestOperationResult
    {
        /// <summary>操作成功。</summary>
        Success,

        /// <summary>该 QuestId 未注册：Inspector 清单里没有，代码也未调用 RegisterQuest。</summary>
        QuestNotFound,

        /// <summary>入参非法：QuestId 为空或只有空白字符。</summary>
        InvalidConfig,

        /// <summary>任务已在进行中或已可提交，不能重复接取。</summary>
        AlreadyAccepted,

        /// <summary>任务已完成。</summary>
        AlreadyCompleted,

        /// <summary>任务已失败。</summary>
        AlreadyFailed,

        /// <summary>目标尚未全部完成，不能提交。</summary>
        NotCompleted,

        /// <summary>当前状态不允许该操作，例如待提交的任务不能判失败。</summary>
        InvalidTransition,

        /// <summary>
        /// 奖励未全部到账（背包放不下、未配置背包管理器等），任务停在 ReadyToTurnIn。
        /// 玩家腾出空间后重新提交即可，已发部分不会重复发放；
        /// 剩余量查询 QuestRuntime.Rewards 里各条的 RemainingAmount。
        /// </summary>
        RewardNotGranted,
    }
}
