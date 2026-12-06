namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 背包中的一格：物品稳定 ID + 本格数量。
    /// 数量只能由 Inventory 改写（internal set），UI 与叙事层拿到格子也改不动，
    /// 想改数量必须回到 Inventory 的 Add / Remove，保证单一数据源。
    /// </summary>
    public class InventorySlot
    {
        internal InventorySlot(string itemId, int amount)
        {
            ItemId = itemId;
            Amount = amount;
        }

        /// <summary>物品稳定 ID，与 ItemData.ItemId 一致；存档只认这个值。</summary>
        public string ItemId { get; }

        /// <summary>本格数量，恒大于 0；减到 0 时该格会被 Inventory 整体移除。</summary>
        public int Amount { get; internal set; }
    }
}
