using System;
using UnityEngine;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 从玩家背包移除指定数量的物品。
    /// </summary>
    [Serializable]
    public sealed class RemoveItemAction : IStoryAction
    {
        public string ItemId;
        public int Amount = 1;

        public void Execute(GameContext context)
        {
            if (context == null || context.Inventory == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(ItemId) || Amount <= 0)
            {
                return;
            }

            int actualAmount = context.Inventory.RemoveItem(ItemId, Amount);

            if (actualAmount < Amount)
            {
                Debug.LogWarning($"[叙事] 物品移除不完整：请求 {Amount}，实际移除 {actualAmount}，ItemId={ItemId}");
            }
        }
    }
}
