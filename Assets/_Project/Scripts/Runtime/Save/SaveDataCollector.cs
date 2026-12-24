using System;
using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using UnityEngine;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 从当前运行时对象采集存档数据。
    /// 只负责导出，不修改游戏状态，也不触发游戏事件。
    /// </summary>
    public static class SaveDataCollector
    {
        /// <summary>
        /// 采集角色属性、修正列表和玩家位置朝向。
        /// </summary>
        public static PlayerSaveData CapturePlayer(CharacterStats stats, Transform playerTransform)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            if (playerTransform == null) throw new ArgumentNullException(nameof(playerTransform));

            PlayerSaveData data = new PlayerSaveData
            {
                CurrentHP = stats.CurrentHP,
                CurrentMP = stats.CurrentMP,
                PositionX = playerTransform.position.x,
                PositionY = playerTransform.position.y,
                PositionZ = playerTransform.position.z,
                RotationY = playerTransform.eulerAngles.y
            };

            for (int i = 0; i < stats.Modifiers.Count; i++)
            {
                StatModifier modifier = stats.Modifiers[i];
                if (modifier == null) continue;

                data.Modifiers.Add(new StatModifierSaveData
                {
                    ModifierId = modifier.ModifierId,
                    StatType = (int)modifier.StatType,
                    ModifierType = (int)modifier.ModifierType,
                    Value = modifier.Value
                });
            }

            return data;
        }

        /// <summary>
        /// 采集背包容量和每个格位的数据。
        /// 保留格位顺序，不聚合相同物品。
        /// </summary>
        public static InventorySaveData CaptureInventory(InventoryManager inventoryManager)
        {
            if (inventoryManager == null) throw new ArgumentNullException(nameof(inventoryManager));

            InventorySaveData data = new InventorySaveData
            {
                Capacity = inventoryManager.Capacity
            };

            for (int i = 0; i < inventoryManager.Slots.Count; i++)
            {
                InventorySlot slot = inventoryManager.Slots[i];
                data.Slots.Add(new InventorySlotSaveData
                {
                    ItemId = slot.ItemId,
                    Amount = slot.Amount
                });
            }

            return data;
        }
    }
}