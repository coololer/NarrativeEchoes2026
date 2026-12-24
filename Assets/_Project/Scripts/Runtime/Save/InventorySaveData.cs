using System;
using System.Collections.Generic;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 背包存档。
    /// 保存容量和格位顺序，不保存 ItemData 配置资产引用。
    /// </summary>
    [Serializable]
    public class InventorySaveData
    {
        public int Capacity;
        public List<InventorySlotSaveData> Slots = new List<InventorySlotSaveData>();
    }

    /// <summary>
    /// 单个背包格位的存档数据。
    /// </summary>
    [Serializable]
    public class InventorySlotSaveData
    {
        public string ItemId;
        public int Amount;
    }
}