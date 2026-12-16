using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 判断玩家是否拥有指定数量的物品
    /// </summary>
    [Serializable]
    public sealed class HasItemCondition : ICondition
    {
        public string ItemId;
        public int Amout = 1;
        public bool Evalute(GameContext context)
        {
            return context != null &&
                context.HasItem(ItemId, Amout);
        }
    }
}
