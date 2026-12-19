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
        [Tooltip("稳定 ID，任务等系统按它匹配，改名不影响。与 QuestObjectiveData.TargetId 保持一致。")]
        private string _npcId = string.Empty;

        [SerializeField]
        private string _npcName = "宝箱卫士";

        [SerializeField]
        [TextArea(2, 5)]
        private string[] _dialogueLines = { "此门非你所能开启。", "若执意向前，先证明你的意志。" };
        [SerializeField]
        [Tooltip("填写后优先启动对应叙事图；留空则使用原来的固定对话。")]
        private string _narrativeId = string.Empty;

        private string _prompt;

        private void Awake()
        {
            // 提示语只拼一次，InteractionPrompt 会被每帧读取
            _prompt = "与" + _npcName + "交谈";
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_npcId))
            {
                Debug.LogWarning(
                    $"[NPC 配置] {_npcName} 未填写 NpcId，TalkToNPC 目标无法匹配到它", this);
            }
        }

        public string InteractionPrompt => _prompt;

        public void Interact()
        {
            Debug.Log($"NpcId：{_npcId}，narrativeId：{_narrativeId}");
            if(!string.IsNullOrWhiteSpace(_narrativeId))
            {
                EventBus.Raise(new NarrativeRequestedEvent(_narrativeId, _npcId));
                return;
            }
            EventBus.Raise(new DialogueRequestedEvent(_npcName, _npcId, _dialogueLines));
        }
    }
}
