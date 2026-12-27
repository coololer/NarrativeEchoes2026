using NarrativeEchoes.Core;
using NarrativeEchoes.LLM;
using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// NPC 可交互对象。
    /// 根据配置选择叙事对话、AI 对话或原有固定对话。
    /// </summary>
    public class NPCInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField]
        [Tooltip("稳定 ID，任务等系统按它匹配，改名不影响。")]
        private string _npcId = string.Empty;

        [SerializeField]
        private string _npcName = "宝箱卫士";

        [SerializeField]
        [TextArea(2, 5)]
        private string[] _dialogueLines =
        {
            "此门非你所能开启。",
            "若执意向前，先证明你的意志。"
        };

        [SerializeField]
        [Tooltip("填写后优先启动对应叙事图。")]
        private string _narrativeId = string.Empty;

        [Header("AI Dialogue")]
        [SerializeField]
        [Tooltip("启用后，且未配置 NarrativeId 时，使用 AI 对话。")]
        private bool _useAIDialogue;

        [SerializeField]
        [Tooltip("该 NPC 对应的 AI 人设配置。")]
        private NPCDialogueData _aiDialogueData;

        private string _prompt;

        private void Awake()
        {
            _prompt = "与" + _npcName + "交谈";
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_npcId))
            {
                Debug.LogWarning(
                    $"[NPC 配置] {_npcName} 未填写 NpcId，" +
                    "TalkToNPC 目标无法匹配到它。",
                    this);
            }

            if (_useAIDialogue && _aiDialogueData == null)
            {
                Debug.LogWarning(
                    $"[NPC 配置] {_npcName} 启用了 AI 对话，" +
                    "但没有配置 NPCDialogueData。",
                    this);
            }

            if (_aiDialogueData != null &&
                !string.IsNullOrWhiteSpace(_npcId) &&
                _aiDialogueData.NpcId != _npcId)
            {
                Debug.LogWarning(
                    $"[NPC 配置] {_npcName} 的 NpcId 与 AI 人设资产不一致。",
                    this);
            }
        }

        public string InteractionPrompt => _prompt;

        public void Interact()
        {
            // 优先级 1：数据驱动叙事
            if (!string.IsNullOrWhiteSpace(_narrativeId))
            {
                EventBus.Raise(
                    new NarrativeRequestedEvent(_narrativeId, _npcId));
                return;
            }

            // 优先级 2：AI 动态对话
            if (_useAIDialogue)
            {
                if (_aiDialogueData == null)
                {
                    Debug.LogError(
                        $"[NPCInteractable] {_npcName} 缺少 AI 人设配置。",
                        this);
                    return;
                }

                if (_aiDialogueData.NpcId != _npcId)
                {
                    Debug.LogError(
                        $"[NPCInteractable] {_npcName} 的 NPC ID 与人设配置不一致。",
                        this);
                    return;
                }

                EventBus.Raise(
                    new AIDialogueRequestedEvent(_aiDialogueData));
                return;
            }

            // 优先级 3：原有固定对话
            EventBus.Raise(
                new DialogueRequestedEvent(
                    _npcName,
                    _npcId,
                    _dialogueLines));
        }
    }
}