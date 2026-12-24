using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;
using System;
using System.Collections.Generic;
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

        /// <summary>
        /// 采集所有已进入运行时表的任务。
        /// 只读取运行时状态，不调用任务推进、接取或奖励发放逻辑。
        /// </summary>
        public static QuestSaveData CaptureQuests(QuestManager questManager)
        {
            if (questManager == null) throw new ArgumentNullException(nameof(questManager));

            QuestSaveData data = new QuestSaveData();

            foreach (QuestRuntime runtime in questManager.Quests)
            {
                if (runtime == null || runtime.Data == null) continue;

                QuestEntrySaveData entry = new QuestEntrySaveData
                {
                    QuestId = runtime.Data.QuestId,
                    State = (int)runtime.State
                };

                // 采集每个目标的当前进度，使用稳定 ObjectiveId。
                for (int i = 0; i < runtime.Objectives.Count; i++)
                {
                    QuestObjectiveRuntime objective = runtime.Objectives[i];
                    if (objective == null || objective.Data == null) continue;

                    entry.Objectives.Add(new QuestObjectiveSaveData
                    {
                        ObjectiveId = objective.Data.ObjectiveId,
                        CurrentAmount = objective.CurrentAmount
                    });
                }

                // 记录每条奖励实际发放数量，避免读档后重复发奖。
                for (int i = 0; i < runtime.Rewards.Count; i++)
                {
                    QuestRewardRuntime reward = runtime.Rewards[i];
                    if (reward == null || reward.Data == null) continue;

                    entry.Rewards.Add(new QuestRewardSaveData
                    {
                        ItemId = reward.Data.ItemId,
                        GrantedAmount = reward.GrantedAmount
                    });
                }

                data.Quests.Add(entry);
            }

            return data;
        }

        /// <summary>
        /// 采集当前整数剧情变量。
        /// 不保存 NarrativeExecutor 的执行过程状态。
        /// </summary>
        public static NarrativeSaveData CaptureNarrative(GameContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            NarrativeSaveData data = new NarrativeSaveData();

            foreach (KeyValuePair<string, int> pair in context.StoryVariables)
            {
                data.Variables.Add(new StoryVariableSaveData
                {
                    Key = pair.Key,
                    Value = pair.Value
                });
            }

            return data;
        }

    }
}