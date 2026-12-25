using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Save;
using System.Collections.Generic;
using TMPro;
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

        [Header("容量")]
        [Tooltip("背包总格数上限，同种物品超过单格上限会另开一格")]
        [SerializeField]
        private int _capacity = Inventory.DefaultCapacity;

        // itemId -> ItemData
        private readonly Dictionary<string, ItemData> _itemLookup =
            new Dictionary<string, ItemData>();
        public Inventory _inventory { get; private set; }

        [SerializeField]
        private TMP_Text _toastText;
        /// <summary>
        /// UI 读取用的只读数量表，内部保证已初始化。
        /// UI 只依赖这份数据和 GetItemData，不直接碰 Inventory 的内部字段。
        /// </summary>
        public IReadOnlyDictionary<string, int> Counts
        {
            get
            {
                EnsureInitialized();
                return _inventory.Counts;
            }
        }

        [SerializeField]
        private CharacterStatsController _statsController;

        /// <summary>背包总格数，供 UI 生成固定数量的格位。</summary>
        public int Capacity
        {
            get
            {
                EnsureInitialized();
                return _inventory.Capacity;
            }
        }

        /// <summary>只读格位视图，供 UI 逐格渲染；同种物品跨格时会出现多条。</summary>
        public IReadOnlyList<InventorySlot> Slots
        {
            get
            {
                EnsureInitialized();
                return _inventory.Slots;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// 惰性初始化：不依赖 Awake 的执行顺序，任何入口先调用都能拿到可用背包。
        /// </summary>
        private void EnsureInitialized()
        {
            if (_inventory != null)
                return;

            BuildItemLookup();
            _inventory = new Inventory(_capacity);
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
        /// 增加物品，返回本次实际入包数量；0 表示失败。
        /// 容量不足时接受能放下的部分，返回值即实际入包数，调用方据此决定剩余量。
        /// </summary>
        public int AddItem(string itemId, int amount)
        {
            EnsureInitialized();
            int added = _inventory.Add(itemId, amount);
            if (added <= 0)
            {
                // 容量满与堆叠满的处置方式不同，日志分开写，避免查错方向
                string reason = _inventory.UsedSlots >= _inventory.Capacity
                    ? $"背包已满（{_inventory.UsedSlots}/{_inventory.Capacity} 格）"
                    : "该物品已达堆叠上限";
                Debug.LogWarning(
                    $"[背包] 未添加：{itemId} ×{amount}（{reason}）" +
                    $"当前 {_inventory.GetCount(itemId)}");
                return 0;
            }
            EventBus.Raise(new InventoryChangedEvent());
            ShowToast("获得 " + Describe(itemId) + "x" + added);
            Debug.Log($"[背包] 获得 {Describe(itemId)} ×{added}，" +
                $"当前 {_inventory.GetCount(itemId)}" +
                $"（{_inventory.UsedSlots}/{_inventory.Capacity} 格）");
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

            // 与 AddItem 对称：数量变了就通知 UI，否则移除后背包面板仍显示旧数量
            EventBus.Raise(new InventoryChangedEvent());
            ShowToast("使用 " + Describe(itemId) + "x" + removed);
            Debug.Log($"[背包] 移除 {Describe(itemId)} ×{removed}，" +
                $"剩余 {_inventory.GetCount(itemId)}");
            return removed;
        }
        /// <summary>
        /// 已准备好的背包存档恢复状态。
        /// 必须由创建它的 InventoryManager 应用。
        /// </summary>
        public sealed class PreparedRestoreState
        {
            internal readonly InventoryManager Owner;
            internal readonly Inventory.PreparedRestoreState InventoryState;
            internal bool IsApplied;
            internal bool IsNotified;

            internal PreparedRestoreState(
                InventoryManager owner,
                Inventory.PreparedRestoreState inventoryState)
            {
                Owner = owner;
                InventoryState = inventoryState;
            }
        }

        /// <summary>
        /// 第一阶段：验证存档 DTO，并准备背包恢复数据。
        /// 不修改当前背包，也不触发任何事件。
        /// </summary>
        public bool TryPrepareRestore(
            InventorySaveData saveData,
            out PreparedRestoreState prepared,
            out string error)
        {
            prepared = null;
            error = null;

            EnsureInitialized();

            if (saveData == null)
            {
                error = "背包存档为空";
                return false;
            }

            if (saveData.Capacity != _inventory.Capacity)
            {
                error = "存档容量与当前背包配置不一致";
                return false;
            }

            if (saveData.Slots == null)
            {
                error = "存档格位列表为空";
                return false;
            }

            if (saveData.Slots.Count > _inventory.Capacity)
            {
                error = "存档格位数量超过背包容量";
                return false;
            }

            List<InventorySlot> restoredSlots =
                new List<InventorySlot>(saveData.Slots.Count);

            for (int i = 0; i < saveData.Slots.Count; i++)
            {
                InventorySlotSaveData savedSlot = saveData.Slots[i];

                if (savedSlot == null)
                {
                    error = $"存档第 {i} 个格位为空";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(savedSlot.ItemId))
                {
                    error = $"存档第 {i} 个格位的物品 ID 为空";
                    return false;
                }

                if (savedSlot.Amount <= 0)
                {
                    error = $"存档第 {i} 个格位的数量必须大于 0";
                    return false;
                }

                if (!_itemLookup.TryGetValue(
                    savedSlot.ItemId, out ItemData itemData))
                {
                    error = $"当前物品配置中不存在：{savedSlot.ItemId}";
                    return false;
                }

                if (savedSlot.Amount > itemData.MaxStack)
                {
                    error = $"物品超过单格堆叠上限：{savedSlot.ItemId}";
                    return false;
                }

                restoredSlots.Add(
                    new InventorySlot(savedSlot.ItemId, savedSlot.Amount));
            }

            if (!_inventory.TryPrepareRestoreSlots(
                restoredSlots,
                out Inventory.PreparedRestoreState inventoryState,
                out error))
            {
                return false;
            }

            prepared = new PreparedRestoreState(this, inventoryState);
            return true;
        }

        /// <summary>
        /// 第二阶段：应用已经准备好的背包状态。
        /// 不调用 AddItem，不广播物品获得、物品移除或背包变化事件。
        /// </summary>
        public bool ApplyPreparedRestore(PreparedRestoreState prepared)
        {
            if (prepared == null)
                return false;

            if (prepared.Owner != this)
                return false;

            if (prepared.IsApplied)
                return false;

            if (_inventory == null)
                return false;

            if (!_inventory.ApplyPreparedRestore(prepared.InventoryState))
                return false;

            prepared.IsApplied = true;
            return true;
        }

        /// <summary>
        /// 第三阶段：所有系统静默恢复完成后，单独通知背包观察者刷新。
        /// 只发背包变化事件供 UI 重绘，不发布物品获得 / 移除事件，
        /// 避免任务进度与拾取提示被重复触发。
        /// </summary>
        public bool NotifyPreparedRestore(PreparedRestoreState prepared)
        {
            if (prepared == null)
                return false;

            if (prepared.Owner != this)
                return false;

            if (!prepared.IsApplied || prepared.IsNotified)
                return false;

            prepared.IsNotified = true;
            EventBus.Raise(new InventoryChangedEvent());
            return true;
        }

        /// <summary>
        /// 兼容旧调用：准备、应用、通知一次完成。
        /// 全局读档协调器应分别调用三个阶段。
        /// </summary>
        public bool RestoreFromSave(InventorySaveData saveData)
        {
            if (!TryPrepareRestore(
                saveData,
                out PreparedRestoreState prepared,
                out _))
            {
                return false;
            }

            if (!ApplyPreparedRestore(prepared))
                return false;

            return NotifyPreparedRestore(prepared);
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

        /// <summary>
        /// 使用一件消耗品。规则在 ConsumableUseService 内，此处只做转调与事件广播；
        /// 未生效时（没有物品 / 属性已满 / 已死亡）不消耗物品、不发事件，
        /// 但会把具体原因写到 Console 与提示条，避免玩家误以为「用了没反应」。
        /// </summary>
        public bool UseConsumable(ItemData data)
        {
            EnsureInitialized();
            CharacterStats stats = _statsController != null
                ? _statsController.Stats
                : null;

            ConsumableUseResult result =
                ConsumableUseService.TryUseDetailed(data, _inventory, stats);
            if (result != ConsumableUseResult.Success)
            {
                string reason = DescribeFailure(result, data);
                Debug.LogWarning($"[背包] 使用失败：{reason}");
                ShowToast(reason);
                return false;
            }

            int remain = _inventory.GetCount(data.ItemId);
            string name = Describe(data.ItemId);
            EventBus.Raise(new InventoryChangedEvent());
            EventBus.Raise(new ItemUsedEvent(data.ItemId));
            ShowToast($"使用 {name}，剩余 {remain}");
            Debug.Log($"[背包] 使用 {name}，剩余 {remain}");
            return true;
        }

        /// <summary>
        /// 把失败枚举翻译成一句玩家能看懂的话。
        /// 文案与规则一一对应，改规则时同步改这里，避免提示与实际行为不符。
        /// </summary>
        private string DescribeFailure(ConsumableUseResult result, ItemData data)
        {
            string name = data != null ? data.DisplayName : "该物品";
            switch (result)
            {
                case ConsumableUseResult.NotConsumable:
                    return $"「{name}」不是消耗品，无法使用";
                case ConsumableUseResult.NotOwned:
                    return $"背包里没有「{name}」";
                case ConsumableUseResult.Dead:
                    return "角色已倒下，无法使用道具";
                case ConsumableUseResult.NoEffect:
                    return $"「{name}」当前用不上（生命 / 魔力已满）";
                case ConsumableUseResult.RemoveFailed:
                    return $"「{name}」扣除失败，请重试";
                default:
                    return "物品配置缺失，无法使用";
            }
        }

        /// <summary>
        /// 顶部提示条。HideSelf 靠 OnEnable 触发 2 秒计时，
        /// 因此文本已在显示时先关再开，让新提示重新计时而不是沿用上一次的倒计时。
        /// </summary>
        private void ShowToast(string message)
        {
            if (_toastText == null)
                return;

            _toastText.text = message;
            GameObject toast = _toastText.gameObject;
            if (toast.activeSelf)
                toast.SetActive(false);
            toast.SetActive(true);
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
