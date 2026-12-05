using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 背包事件的可视化验证组件：只订阅并打日志，不参与任何游戏逻辑。
    /// 正式 UI 做完后删除。
    /// </summary>
    public class InventoryTestListener : MonoBehaviour
    {
        private void OnEnable()
        {
            EventBus.Subscribe<ItemAddedEvent>(OnItemAdded);
            EventBus.Subscribe<ItemRemovedEvent>(OnItemRemoved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ItemAddedEvent>(OnItemAdded);
            EventBus.Unsubscribe<ItemRemovedEvent>(OnItemRemoved);
        }

        private void OnItemAdded(ItemAddedEvent evt)
        {
            Debug.Log($"[InventoryTest] 获得物品: {evt.ItemId}" +
                $" + {evt.AddedAmount}, 当前总数: {evt.TotalAmount}", this);
        }

        private void OnItemRemoved(ItemRemovedEvent evt)
        {
            Debug.Log($"[InventoryTest] 移除物品: {evt.ItemId}" +
                $" - {evt.RemovedAmount}, 剩余总数: {evt.RemaingAmount}", this);
        }
    }
}
