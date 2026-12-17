namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 叙事动作的统一执行接口
    /// </summary>
    public interface IStoryAction
    {
        void Execute(GameContext context);
    }
}