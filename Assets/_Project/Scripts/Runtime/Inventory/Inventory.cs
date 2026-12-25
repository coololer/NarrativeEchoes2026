using System.Collections.Generic;
using NarrativeEchoes.Core;

namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 背包数据与增删逻辑。纯 C# 类，不挂场景对象，便于单元测试与后续存档。
    /// 唯一数据源是 <see cref="_slots"/>：一个格子列表，同种物品可以占多格。
    /// 每次成功增删都通过 EventBus 广播，UI 读 Counts / Slots 的派生快照。
    /// </summary>
    public class Inventory
    {
        /// <summary>默认容量，与第二周计划 7.1 的 20 格一致。</summary>
        public const int DefaultCapacity = 20;

        private readonly int _capacity;

        public Inventory(int capacity = DefaultCapacity)
        {
            _capacity = System.Math.Max(1, capacity);
        }

        /// <summary>总格数上限，构造时定型，运行期不变。</summary>
        public int Capacity => _capacity;

        /// <summary>已占用的格数；等于 Slots.Count。</summary>
        public int UsedSlots => _slots.Count;

        // 唯一数据源：按格位顺序排列，同一 ID 可能出现在多个格子里
        private readonly List<InventorySlot> _slots = new List<InventorySlot>();

        /// <summary>只读格位视图，供 UI 显示格数与调试打印。</summary>
        public IReadOnlyList<InventorySlot> Slots => _slots;

        /// <summary>
        /// 按 ID 聚合的只读快照：同种物品跨格合并成一行，供 UI 显示「生命药水 ×21」。
        /// 每次访问都重新聚合，不要在 Update 里调用；事件驱动下每帧调用次数为 0 或 1。
        /// </summary>
        public IReadOnlyDictionary<string, int> Counts => BuildCounts();

        private IReadOnlyDictionary<string, int> BuildCounts()
        {
            Dictionary<string, int> counts =
                new Dictionary<string, int>(_slots.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                InventorySlot slot = _slots[i];
                counts.TryGetValue(slot.ItemId, out int total);
                counts[slot.ItemId] = total + slot.Amount;
            }
            return counts;
        }

        // itemId -> 每格堆叠上限
        private readonly Dictionary<string, int> _maxStacks =
            new Dictionary<string, int>();

        // itemId -> 标签集合
        private readonly Dictionary<string, IReadOnlyList<string>> _tags =
            new Dictionary<string, IReadOnlyList<string>>();

        /// <summary>
        /// 登记一种物品的可堆叠上限与标签。未登记的 ID 视为不存在，增删一律返回 0。
        /// 上限低于 1 时按 1 处理，避免「每格放 0 个」导致添加死循环。
        /// </summary>
        public void Register(string itemId, int maxStack,
            IReadOnlyList<string> tags = null)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return;
            _maxStacks[itemId] = System.Math.Max(1, maxStack);
            _tags[itemId] = tags;
        }

        /// <summary>该 ID 是否已登记配置。</summary>
        public bool IsRegistered(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return false;
            return _maxStacks.ContainsKey(itemId);
        }

        /// <summary>查询当前持有总数，没有该物品时返回 0。跨格自动累加。</summary>
        public int GetCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            int total = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (string.Equals(_slots[i].ItemId, itemId,
                    System.StringComparison.Ordinal))
                    total += _slots[i].Amount;
            }
            return total;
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
        /// 数量为 0 的物品不计入（空格会被移除，因此不存在）；空标签一律返回 false。
        /// 用途：叙事条件、任务目标判断「是否持有某类物品」。
        /// </summary>
        public bool HasTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return false;

            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_tags.TryGetValue(_slots[i].ItemId,
                    out IReadOnlyList<string> itemTags))
                    continue;
                if (itemTags == null)
                    continue;

                for (int j = 0; j < itemTags.Count; j++)
                {
                    if (string.Equals(itemTags[j], tag,
                        System.StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 增加物品，返回本次实际入包数量；0 表示未增加
        /// （ID 未登记、数量非法、已有格全满且没有空余格）。
        /// 两轮填充：先塞满已有的同种格，再开新格，直到容量用尽。
        /// 容量不足时接受能放下的部分，不会为了一次失败而丢弃全部。
        /// </summary>
        public int Add(string itemId, int amount)
        {
            if (!IsRegistered(itemId) || amount <= 0)
                return 0;

            int maxStack = _maxStacks[itemId];
            int remaining = amount;

            // 第一轮：优先填已有同种格，保持「先有的堆叠先补满」，显示顺序稳定
            for (int i = 0; i < _slots.Count && remaining > 0; i++)
            {
                InventorySlot slot = _slots[i];
                if (!string.Equals(slot.ItemId, itemId,
                    System.StringComparison.Ordinal))
                    continue;
                if (slot.Amount >= maxStack)
                    continue;

                int put = System.Math.Min(maxStack - slot.Amount, remaining);
                slot.Amount += put;
                remaining -= put;
            }

            // 第二轮：开新格，直到装满或放完。maxStack 已钳到 ≥1，循环必定推进
            while (remaining > 0 && _slots.Count < _capacity)
            {
                int put = System.Math.Min(maxStack, remaining);
                _slots.Add(new InventorySlot(itemId, put));
                remaining -= put;
            }

            int added = amount - remaining;
            if (added <= 0)
                return 0;

            EventBus.Raise(new ItemAddedEvent(itemId, added, GetCount(itemId)));
            return added;
        }

        /// <summary>
        /// 移除物品，返回本次实际移除数量。
        /// 返回 0 表示未移除：ID 未登记、数量非法或当前持有为 0。
        /// 请求量超过持有量时按持有量全部移除，剩余数量不会为负；
        /// 跨格时先消耗前面的格子，某格减到 0 立即从列表移除，腾出的格位可被后续添加复用。
        /// 声明为 virtual：允许测试子类模拟「扣除失败」，验证使用时属性不被改动。
        /// </summary>
        public virtual int Remove(string itemId, int amount)
        {
            if (!IsRegistered(itemId) || amount <= 0)
                return 0;

            int remaining = amount;

            for (int i = 0; i < _slots.Count && remaining > 0; i++)
            {
                InventorySlot slot = _slots[i];
                if (!string.Equals(slot.ItemId, itemId,
                    System.StringComparison.Ordinal))
                    continue;

                int take = System.Math.Min(slot.Amount, remaining);
                slot.Amount -= take;
                remaining -= take;

                if (slot.Amount == 0)
                {
                    // 删除后后续元素整体前移一位，下标同步回退，避免跳过下一格
                    _slots.RemoveAt(i);
                    i--;
                }
            }

            int removed = amount - remaining;
            if (removed <= 0)
                return 0;

            EventBus.Raise(new ItemRemovedEvent(itemId, removed,
                GetCount(itemId)));
            return removed;
        }
        /// <summary>
        /// 从已验证的格位快照恢复背包。
        /// 全部验证通过后才替换内部数据，不触发任何背包事件。
        /// </summary>
        /// <summary>
        /// 已准备好的背包恢复状态。
        /// 保存目标 Inventory 和经过深拷贝、验证的格位数据，
        /// 防止准备结果被应用到另一个背包实例。
        /// </summary>
        public sealed class PreparedRestoreState
        {
            internal readonly Inventory Owner;
            internal readonly List<InventorySlot> Slots;
            internal bool IsApplied;

            internal PreparedRestoreState(
                Inventory owner,
                List<InventorySlot> slots)
            {
                Owner = owner;
                Slots = slots;
            }
        }

        /// <summary>
        /// 第一阶段：验证并准备格位恢复数据。
        /// 不修改当前背包，不广播任何事件。
        /// </summary>
        public bool TryPrepareRestoreSlots(
            IReadOnlyList<InventorySlot> slots,
            out PreparedRestoreState prepared,
            out string error)
        {
            prepared = null;
            error = null;

            if (slots == null)
            {
                error = "格位列表为空";
                return false;
            }

            if (slots.Count > _capacity)
            {
                error = "格位数量超过背包容量";
                return false;
            }

            List<InventorySlot> restoredSlots =
                new List<InventorySlot>(slots.Count);

            for (int i = 0; i < slots.Count; i++)
            {
                InventorySlot slot = slots[i];

                if (slot == null)
                {
                    error = $"第 {i} 个格位为空";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(slot.ItemId))
                {
                    error = $"第 {i} 个格位的物品 ID 为空";
                    return false;
                }

                if (slot.Amount <= 0)
                {
                    error = $"第 {i} 个格位的数量必须大于 0";
                    return false;
                }

                if (!IsRegistered(slot.ItemId))
                {
                    error = $"物品未登记：{slot.ItemId}";
                    return false;
                }

                if (slot.Amount > _maxStacks[slot.ItemId])
                {
                    error = $"物品超过单格堆叠上限：{slot.ItemId}";
                    return false;
                }

                // 深拷贝，PreparedRestoreState 不持有调用方传入的格位对象。
                restoredSlots.Add(
                    new InventorySlot(slot.ItemId, slot.Amount));
            }

            prepared = new PreparedRestoreState(this, restoredSlots);
            return true;
        }

        /// <summary>
        /// 第二阶段：应用已经准备好的格位。
        /// 仅替换内部数据，不触发拾取、移除或背包变化事件。
        /// </summary>
        public bool ApplyPreparedRestore(PreparedRestoreState prepared)
        {
            if (prepared == null)
                return false;

            if (prepared.Owner != this)
                return false;

            if (prepared.IsApplied)
                return false;

            _slots.Clear();

            for (int i = 0; i < prepared.Slots.Count; i++)
            {
                InventorySlot slot = prepared.Slots[i];

                // 再次复制，避免外部保留的准备状态对象影响正式背包。
                _slots.Add(new InventorySlot(slot.ItemId, slot.Amount));
            }

            prepared.IsApplied = true;
            return true;
        }

        /// <summary>
        /// 兼容旧调用：准备成功后立即应用。
        /// </summary>
        public bool RestoreSlots(IReadOnlyList<InventorySlot> slots)
        {
            if (!TryPrepareRestoreSlots(
                slots,
                out PreparedRestoreState prepared,
                out _))
            {
                return false;
            }

            return ApplyPreparedRestore(prepared);
        }
    }
}
