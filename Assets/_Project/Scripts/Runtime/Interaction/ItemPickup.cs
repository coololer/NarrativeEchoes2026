using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 可拾取物品。交互后发布拾取事件并销毁自身。
    /// 背包、任务、UI 各自订阅事件，此处不直接调用任何其他系统。
    /// </summary>
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField]
        private string _itemId = "AncientKey";

        [SerializeField]
        private string _displayName = "古旧钥匙";

        private string _prompt;

        private void Awake()
        {
            _prompt = "拾取「" + _displayName + "」";
        }


        public string InteractionPrompt => _prompt;
        public void Interact()
        {
            Debug.Log("[Interaction] 拾取物品：" + _itemId, this);
            EventBus.Raise(new ItemPickedUpEvent(_itemId));
            Destroy(gameObject);
        }
    }
}
