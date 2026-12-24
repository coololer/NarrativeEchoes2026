using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;
using NarrativeEchoes.Save;
using System.Collections.Generic;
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
        private Dictionary<string, int> _storyVariables = new Dictionary<string, int>();
        //当前剧情整数变量的只读视图 供存档采集等系统读取
        public IReadOnlyDictionary<string, int> StoryVariables => _storyVariables;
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

        public void SetStoryVariable(string key,int value)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            _storyVariables[key] = value;
        }
        /// <summary>
        /// 整体恢复剧情整数变量。
        /// 先验证全部数据，再替换当前字典，失败时保持原状态。
        /// </summary>
        public bool RestoreStoryVariables(
            IReadOnlyList<StoryVariableSaveData> variables)
        {
            if (variables == null)
                return false;

            var restored = new Dictionary<string, int>();

            for (int i = 0; i < variables.Count; i++)
            {
                StoryVariableSaveData entry = variables[i];

                if (entry == null || string.IsNullOrWhiteSpace(entry.Key))
                    return false;

                if (restored.ContainsKey(entry.Key))
                    return false;

                restored.Add(entry.Key, entry.Value);
            }

            // 所有数据验证通过后，才整体替换。
            _storyVariables = restored;
            return true;
        }
        public bool TryGetStoryVariable(string key ,out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(key)) return false;
            return _storyVariables.TryGetValue(key, out value);
        }

        /// <summary>读取指定角色属性；角色属性上下文缺失时返回 false。</summary>
        public bool TryGetAttribute(NarrativeAttribute attribute, out int value)
        {
            value = 0;
            if (Stats == null) return false;

            switch (attribute)
            {
                case NarrativeAttribute.Willpower:
                    value = Stats.Willpower;
                    return true;
                case NarrativeAttribute.Attack:
                    value = Stats.Attack;
                    return true;
                case NarrativeAttribute.Defense:
                    value = Stats.Defense;
                    return true;
                case NarrativeAttribute.Speed:
                    value = Stats.Speed;
                    return true;
                default:
                    return false;
            }
        }
    }
}
