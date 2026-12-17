namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 叙事条件的统一判断接口
    /// </summary>
    public interface ICondition 
    {
        //根据游戏上下文判断条件是否成立
        bool Evaluate(GameContext context);
    }
}