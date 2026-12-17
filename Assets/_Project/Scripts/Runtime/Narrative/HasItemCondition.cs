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
        public int Amount = 1;
        public bool Evaluate(GameContext context)
        {
            return context != null &&
                context.HasItem(ItemId, Amount);
        }
    }
}
