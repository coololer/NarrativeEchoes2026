using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 地面可拾取物。Day 4 只输出拾取日志。
    /// Day 5 会由 Inventory 的 ItemPickup 取代，改为发布拾取事件。
    /// </summary>
    public class ItemInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField]
        private string itemName = "钥匙";

        public void Interact()
        {
            Debug.Log("拾取：" + itemName, this);
        }
    }
}
