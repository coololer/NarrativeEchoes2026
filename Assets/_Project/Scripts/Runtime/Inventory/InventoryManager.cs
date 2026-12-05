using System.Collections.Generic;
using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 背包的场景入口。负责登记物品配置、接收世界拾取事件，
    /// 具体增删逻辑交给纯 C# 的 Inventory；成功后由 Inventory 广播事件。
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        [Header("物品配置")]
        [SerializeField]
        private ItemData[] _itemCatalog;

        // itemId -> ItemData
        private readonly Dictionary<string, ItemData> _itemLookup =
            new Dictionary<string, ItemData>();

        private Inventory _inventory;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        /// <summary>
        /// 惰性初始化：不依赖 Awake 的执行顺序，任何入口先调用都能拿到可用背包。
        /// </summary>
        private void EnsureInitialized()
        {
            if (_inventory != null)
                return;

            BuildItemLookup();
            _inventory = new Inventory();
            foreach (KeyValuePair<string, ItemData> pair in _itemLookup)
            {
                _inventory.Register(pair.Key, pair.Value.MaxStack,
                    pair.Value.Tags);
            }
        }

        /// <summary>
        /// 建立物品 ID 到配置资产的查询表
        /// </summary>
        private void BuildItemLookup()
        {
            _itemLookup.Clear();
            if (_itemCatalog == null)
            {
                Debug.LogWarning("[背包] 物品配置表为空");
                return;
            }
            foreach (ItemData item in _itemCatalog)
            {
                if (item == null)
                    continue;
                if (string.IsNullOrWhiteSpace(item.ItemId))
                {
                    Debug.LogWarning("[背包] 物品 ID 不能为空");
                    continue;
                }
                if (_itemLookup.ContainsKey(item.ItemId))
                {
                    Debug.LogWarning($"[背包] 重复的物品 ID: {item.ItemId}");
                    continue;
                }
                _itemLookup.Add(item.ItemId, item);
            }
        }

        /// <summary>
        /// 接收世界中的物品拾取事件
        /// </summary>
        private void OnItemPickedUp(ItemPickedUpEvent evt)
        {
            AddItem(evt.ItemId, 1);
        }

        /// <summary>
        /// 增加物品，返回本次实际入包数量；0 表示失败。
        /// </summary>
        public int AddItem(string itemId, int amount)
        {
            EnsureInitialized();
            int added = _inventory.Add(itemId, amount);
            if (added <= 0)
            {
                Debug.LogWarning(
                    $"[背包] 添加失败：{itemId} ×{amount}（ID 未登记或已达堆叠上限）");
                return 0;
            }
            Debug.Log($"[背包] 获得 {Describe(itemId)} ×{added}，" +
                $"当前 {_inventory.GetCount(itemId)}");
            return added;
        }

        /// <summary>
        /// 移除物品，返回本次实际移除数量；0 表示失败（未持有或数量非法）。
        /// </summary>
        public int RemoveItem(string itemId, int amount)
        {
            EnsureInitialized();
            int removed = _inventory.Remove(itemId, amount);
            if (removed <= 0)
                return 0;

            Debug.Log($"[背包] 移除 {Describe(itemId)} ×{removed}，" +
                $"剩余 {_inventory.GetCount(itemId)}");
            return removed;
        }

        /// <summary>查询某种物品的当前数量。</summary>
        public int GetItemCount(string itemId)
        {
            EnsureInitialized();
            return _inventory.GetCount(itemId);
        }

        /// <summary>检查是否拥有指定数量的物品。</summary>
        public bool HasItem(string itemId, int amount = 1)
        {
            EnsureInitialized();
            return _inventory.Has(itemId, amount);
        }

        /// <summary>
        /// 当前持有物中是否存在带指定标签的物品。逻辑在 Inventory 内，
        /// 此处只做转调，避免两处各写一遍判断。
        /// </summary>
        public bool HasTag(string tag)
        {
            EnsureInitialized();
            return _inventory.HasTag(tag);
        }

        /// <summary>按 ID 取配置资产，供 UI 显示名称与图标；未登记返回 null。</summary>
        public ItemData GetItemData(string itemId)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(itemId))
                return null;
            _itemLookup.TryGetValue(itemId, out ItemData data);
            return data;
        }

        /// <summary>日志用显示名，缺配置时退回 ID。</summary>
        private string Describe(string itemId)
        {
            ItemData data = GetItemData(itemId);
            return data != null ? data.DisplayName : itemId;
        }
    }
}
