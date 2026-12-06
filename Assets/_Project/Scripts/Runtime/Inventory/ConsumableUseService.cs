using NarrativeEchoes.Character;

namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 使用消耗品的判定结果。除了成功，其余每种失败都对应一条具体原因，
    /// 供 UI 与日志显示，避免玩家只看到「没反应」而不知道是被哪条规则拒绝。
    /// </summary>
    public enum ConsumableUseResult
    {
        /// <summary>效果已应用，物品已扣除 1 个。</summary>
        Success,
        /// <summary>参数为空：物品配置、背包或属性对象缺失。</summary>
        InvalidArgument,
        /// <summary>该物品不是消耗品（任务物品、叙事物品）。</summary>
        NotConsumable,
        /// <summary>背包里没有这件物品。</summary>
        NotOwned,
        /// <summary>角色已死亡。</summary>
        Dead,
        /// <summary>属性已满或该物品没有配置任何可生效的效果。</summary>
        NoEffect,
        /// <summary>扣除失败（例如数量在判定后被其他流程取走）。</summary>
        RemoveFailed,
    }

    /// <summary>
    /// 消耗品使用规则。纯 C# 静态类，不依赖场景对象，可被单元测试直接构造。
    /// 只有「类型正确、持有物品、角色存活、至少一项效果能真正生效」时才扣除 1 个。
    /// </summary>
    public static class ConsumableUseService
    {
        /// <summary>
        /// 尝试使用一件消耗品。返回 true 表示效果已应用且物品已扣除；
        /// 返回 false 表示未发生任何变化（既不回血也不扣物品）。
        /// </summary>
        public static bool TryUse(ItemData data, Inventory inventory,
            CharacterStats stats)
        {
            return TryUseDetailed(data, inventory, stats) ==
                ConsumableUseResult.Success;
        }

        /// <summary>
        /// 与 TryUse 规则完全一致，但额外返回失败原因。
        /// 判定顺序固定：参数 → 类型 → 持有 → 存活 → 效果可生效 → 扣除。
        /// </summary>
        public static ConsumableUseResult TryUseDetailed(ItemData data,
            Inventory inventory, CharacterStats stats)
        {
            if (data == null || inventory == null || stats == null)
                return ConsumableUseResult.InvalidArgument;
            if (data.ItemType != ItemType.Consumable)
                return ConsumableUseResult.NotConsumable;
            if (!inventory.Has(data.ItemId, 1))
                return ConsumableUseResult.NotOwned;
            // 死亡时 Heal 会直接返回，扣了物品也不会生效，因此一律拒绝
            if (stats.IsDead)
                return ConsumableUseResult.Dead;

            bool canHeal = data.HealAmount > 0 && stats.CurrentHP < stats.MaxHP;
            bool canRestoreMana = data.ManaAmount > 0 &&
                stats.CurrentMP < stats.MaxMP;
            if (!canHeal && !canRestoreMana)
                return ConsumableUseResult.NoEffect;

            // 先扣除再应用效果：扣除失败则属性完全不动，不会出现「回了血却没扣药」
            if (inventory.Remove(data.ItemId, 1) != 1)
                return ConsumableUseResult.RemoveFailed;

            if (canHeal)
                stats.Heal(data.HealAmount);
            if (canRestoreMana)
                stats.RestoreMana(data.ManaAmount);
            return ConsumableUseResult.Success;
        }
    }
}
