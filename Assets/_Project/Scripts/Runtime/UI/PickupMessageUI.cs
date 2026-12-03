using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 拾取提示。当前只输出到 Console，P2 接入背包时改为更新 TMP 文本。
    /// 只订阅事件，不持有任何逻辑层引用。
    /// </summary>
    public class PickupMessageUI : MonoBehaviour
    {
        private void OnEnable()
        {
            EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        private void OnItemPickedUp(ItemPickedUpEvent evt)
        {
            Debug.Log("[UI] 获得：" + evt.ItemId+" X"+evt.Amount, this);
        }
    }
}
