using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 可拾取物品。交互后把物品交给背包，全部入包才销毁自身。
    /// 背包、任务、UI 各自订阅事件，此处不直接调用任何其他系统。
    /// </summary>
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField]
        private ItemData _itemData;

        [SerializeField]
        private int _amount = 1;

        [SerializeField]
        private InventoryManager _inventory;

        private string _prompt;
        public string InteractionPrompt => _prompt;

        private void Awake()
        {
            RefreshPrompt();
        }

        /// <summary>
        /// 生成交互提示短语。数量大于 1 时带上数量，避免玩家不知道一次会捡走几个。
        /// </summary>
        private void RefreshPrompt()
        {
            if (_itemData == null)
            {
                _prompt = "拾取物品";
                return;
            }

            _prompt = _amount > 1
                ? $"拾取「{_itemData.DisplayName}」×{_amount}"
                : $"拾取「{_itemData.DisplayName}」";
        }

        public void Interact()
        {
            if (_itemData == null)
            {
                Debug.LogError("[拾取] 未配置物品数据", this);
                return;
            }
            if (_inventory == null)
            {
                Debug.LogError("[拾取] 未指定背包", this);
                return;
            }

            // AddItem 返回的是「本次实际入包数量」，不是剩余数量。
            int added = _inventory.AddItem(_itemData.ItemId, _amount);
            if (added <= 0)
            {
                // 一个都没进去（堆叠已满）：物品留在场景，不能销毁。
                Debug.LogWarning(
                    $"[拾取] {_itemData.DisplayName} 已达堆叠上限，未入包", this);
                return;
            }

            _amount -= added;
            // 入包成功才广播拾取结果，携带实际数量供 UI / 任务 / 统计订阅
            EventBus.Raise(new ItemPickedUpEvent(
                _itemData.ItemId, _itemData.DisplayName, added));
            if (_amount > 0)
            {
                // 只捡走一部分，物品留在原地并刷新提示上的剩余数量。
                RefreshPrompt();
                EventBus.Raise(new InteractTargetChangedEvent(_prompt));
                return;
            }

            Destroy(gameObject);
        }
    }
}
