using System.Collections.Generic;
using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 背包数据与增删逻辑。纯 C# 类，不挂场景对象，便于单元测试与后续存档。
    /// 只维护「物品 ID → 数量」这一份数据，不负责表现；每次成功增删都通过 EventBus 广播。
    /// UI、任务、消耗品都从 Counts 读取，避免出现两份数据不一致。
    /// </summary>
    public class Inventory
    {
        private readonly int _capacity;

        public Inventory()
        {
            _capacity = Mathf.Max(1, 999);
        }

        public int Capacity => _capacity;

        // 唯一数据源：itemId -> 当前持有数量
        private readonly Dictionary<string, int> _counts =
            new Dictionary<string, int>();

        /// <summary>
        /// 只读快照入口，供 UI 遍历。外部无法通过它修改数量。
        /// </summary>
        public IReadOnlyDictionary<string, int> Counts => _counts;

        // itemId -> 堆叠上限
        private readonly Dictionary<string, int> _maxStacks =
            new Dictionary<string, int>();

        // itemId -> 标签集合
        private readonly Dictionary<string, IReadOnlyList<string>> _tags =
            new Dictionary<string, IReadOnlyList<string>>();

        /// <summary>
        /// 登记一种物品的可堆叠上限与标签。未登记的 ID 视为不存在，增删一律返回 0。
        /// </summary>
        public void Register(string itemId, int maxStack,
            IReadOnlyList<string> tags = null)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return;
            _maxStacks[itemId] = Mathf.Max(1, maxStack);
            _tags[itemId] = tags;
        }

        /// <summary>该 ID 是否已登记配置。</summary>
        public bool IsRegistered(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return false;
            return _maxStacks.ContainsKey(itemId);
        }

        /// <summary>查询当前持有数量，没有该物品时返回 0。</summary>
        public int GetCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;
            _counts.TryGetValue(itemId, out int count);
            return count;
        }

        /// <summary>是否持有至少 amount 个。</summary>
        public bool Has(string itemId, int amount = 1)
        {
            if (amount <= 0)
                return false;
            return GetCount(itemId) >= amount;
        }

        /// <summary>
        /// 当前持有物中是否存在带指定标签的物品。标签按大小写敏感精确匹配，
        /// 数量为 0 的物品不计入；空标签一律返回 false。
        /// 用途：叙事条件、任务目标判断「是否持有某类物品」。
        /// </summary>
        public bool HasTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return false;

            foreach (KeyValuePair<string, int> pair in _counts)
            {
                if (pair.Value <= 0)
                    continue;
                if (!_tags.TryGetValue(pair.Key, out IReadOnlyList<string> itemTags))
                    continue;
                if (itemTags == null)
                    continue;

                for (int i = 0; i < itemTags.Count; i++)
                {
                    if (string.Equals(itemTags[i], tag,
                        System.StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 增加物品，返回本次实际入包数量。
        /// 返回 0 表示未增加：ID 未登记、数量非法或已达堆叠上限。
        /// </summary>
        public int Add(string itemId, int amount)
        {
            if (!IsRegistered(itemId) || amount <= 0)
                return 0;

            int current = GetCount(itemId);
            int accepted = Mathf.Min(amount, _maxStacks[itemId] - current);
            if (accepted <= 0)
                return 0;

            int total = current + accepted;
            _counts[itemId] = total;
            EventBus.Raise(new ItemAddedEvent(itemId, accepted, total));
            return accepted;
        }

        /// <summary>
        /// 移除物品，返回本次实际移除数量。
        /// 返回 0 表示未移除：ID 未登记、数量非法或当前持有为 0。
        /// 请求量超过持有量时按持有量全部移除，剩余数量不会为负。
        /// 声明为 virtual：允许测试子类模拟「扣除失败」，验证使用时属性不被改动。
        /// </summary>
        public virtual int Remove(string itemId, int amount)
        {
            if (!IsRegistered(itemId) || amount <= 0)
                return 0;

            int current = GetCount(itemId);
            if (current <= 0)
                return 0;

            int removed = Mathf.Min(amount, current);
            int total = current - removed;
            if (total == 0)
                _counts.Remove(itemId);
            else
                _counts[itemId] = total;

            EventBus.Raise(new ItemRemovedEvent(itemId, removed, total));
            return removed;
        }
    }
}
