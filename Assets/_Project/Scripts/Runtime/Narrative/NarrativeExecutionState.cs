namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 描述一段叙事当前所处的执行阶段
    /// </summary>
    public enum NarrativeExecutionState
    {
        //当前没有执行叙事
        Idle,
        //正在自动执行节点
        Running,
        //等待玩家推进对话
        WaitingForDialogue,
        //等待玩家选择选项
        WaitingForChoice,
        //叙事正常结束
        Completed,
        //叙事因配置或执行错误而失败
        Failed,
        //叙事被主动中止
        Cancelled
    }
}