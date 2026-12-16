using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 为叙事条件与动作提供统一的游戏状态访问入口（只引用已有系统）
    /// </summary>
    public sealed class GameContext
    {
        public CharacterStats Stats { get; }
        public InventoryManager Inventory { get; }
        public QuestManager Quests { get; }
        public GameContext(
            CharacterStats stats,
            InventoryManager inventory,
            QuestManager quests)
        {
            Stats = stats;
            Inventory = inventory;
            Quests = quests;
        }
        public bool HasItem(string itemId, int amount = 1)
        {
            return Inventory != null && Inventory.HasItem(itemId, amount);
        }
        public bool HasQuestState(string questId,QuestState state)
        {
            return Quests != null &&
                Quests.TryGetQuestState(questId, out QuestState current) && current == state;
        }
    }
}
