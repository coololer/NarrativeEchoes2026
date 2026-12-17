using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 向玩家背包增加指定物品
    /// </summary>
    [Serializable]
    public sealed class AddItemAction : IStoryAction
    {
        public string ItemId;
        public int Amount = 1;
        public void Execute(GameContext context)
        {
            if (context == null || context.Inventory == null) return;
            if (string.IsNullOrWhiteSpace(ItemId) || Amount <= 0) return;
            int actualAmount = context.Inventory.AddItem(ItemId, Amount);
            if (actualAmount < Amount)
            {
                Debug.LogWarning($"物品添加不完整 请求 {Amount}，实际增加{actualAmount}");
            }
        }
    }
}