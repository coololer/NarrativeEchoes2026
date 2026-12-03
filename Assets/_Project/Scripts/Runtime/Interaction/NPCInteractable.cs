using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// NPC 可交互对象。交互后发布对话请求，由 DialogueUI 呈现，本类不引用任何 UI 类型。
    /// </summary>
    public class NPCInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField]
        private string _npcName = "宝箱卫士";

        [SerializeField]
        [TextArea(2, 5)]
        private string[] _dialogueLines = { "此门非你所能开启。", "若执意向前，先证明你的意志。" };

        private string _prompt;

        private void Awake()
        {
            // 提示语只拼一次，InteractionPrompt 会被每帧读取
            _prompt = "与" + _npcName + "交谈";
        }

        public string InteractionPrompt => _prompt;

        public void Interact()
        {
            EventBus.Raise(new DialogueRequestedEvent(_npcName, _dialogueLines));
        }
    }
}
