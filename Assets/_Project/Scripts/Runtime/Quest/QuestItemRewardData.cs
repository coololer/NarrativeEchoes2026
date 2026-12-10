using System;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 一条物品奖励配置。用稳定 ItemId 而不是物品资产引用，理由与背包一致：
    /// 存档只认 ID，资产被移动或替换时引用会断。发放逻辑在 QuestManager，
    /// 本类只承载「给什么、给多少」。
    /// </summary>
    [Serializable]
    public class QuestItemRewardData
    {
        /// <summary>奖励物品的稳定 ID，对应 ItemData.ItemId。</summary>
        public string ItemId = "";

        /// <summary>发放数量，至少为 1。</summary>
        [Min(1)] public int Amount = 1;
    }
}
