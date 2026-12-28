using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.DebugTools
{
    /// <summary>
    /// 背包事件的可视化验证组件：只订阅并打日志，不参与任何游戏逻辑。
    /// 仅编辑器与开发构建生效：Release 构建剥离字段与生命周期，只保留空壳避免场景引用变成 Missing。
    /// </summary>
    public class InventoryTestListener : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
#endif
    }
}
