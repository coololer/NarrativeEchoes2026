using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// NPC 的 LLM 对话人设配置。
    /// 只描述角色身份、表达方式和知识边界，
    /// 不包含任何可直接执行的游戏操作。
    /// </summary>
    [CreateAssetMenu(
        fileName = "NPCDialogueData",
        menuName = "NarrativeEchoes/LLM/NPC Dialogue")]
    public sealed class NPCDialogueData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _npcId;
        [SerializeField] private string _npcName;
        [SerializeField] private string _roleTitle;

        [Header("Persona")]
        [TextArea(3, 6)]
        [SerializeField] private string _persona;

        [TextArea(3, 6)]
        [SerializeField] private string _background;

        [TextArea(3, 6)]
        [SerializeField] private string _speakingStyle;

        [Header("Knowledge Boundary")]
        [TextArea(4, 8)]
        [SerializeField] private string _knowledgeBoundary;

        [Header("Dialogue")]
        [TextArea(2, 4)]
        [SerializeField] private string _initialGreeting;

        [SerializeField]
        private List<string> _fallbackReplies =
            new List<string>();

        public string NpcId => _npcId;
        public string NpcName => _npcName;
        public string RoleTitle => _roleTitle;
        public string Persona => _persona;
        public string Background => _background;
        public string SpeakingStyle => _speakingStyle;
        public string KnowledgeBoundary => _knowledgeBoundary;
        public string InitialGreeting => _initialGreeting;

        public IReadOnlyList<string> FallbackReplies =>
            _fallbackReplies;

        /// <summary>
        /// 检查 NPC 配置是否完整。
        /// </summary>
        public bool Validate(out string error)
        {
            error = null;

            if (string.IsNullOrWhiteSpace(_npcId))
            {
                error = "NPC ID 不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_npcName))
            {
                error = "NPC 名称不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_roleTitle))
            {
                error = "NPC 身份不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_persona))
            {
                error = "NPC 人设不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_background))
            {
                error = "NPC 背景不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_speakingStyle))
            {
                error = "NPC 说话风格不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_knowledgeBoundary))
            {
                error = "NPC 知识边界不能为空。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_initialGreeting))
            {
                error = "NPC 初始问候不能为空。";
                return false;
            }

            if (_fallbackReplies == null ||
                _fallbackReplies.Count == 0)
            {
                error = "至少需要一条离线备用回复。";
                return false;
            }

            bool hasValidReply = false;

            foreach (string reply in _fallbackReplies)
            {
                if (!string.IsNullOrWhiteSpace(reply))
                {
                    hasValidReply = true;
                    break;
                }
            }

            if (!hasValidReply)
            {
                error = "至少需要一条非空的备用回复。";
                return false;
            }

            return true;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Validate(out string error))
            {
                Debug.LogWarning(
                    $"NPCDialogueData 配置不完整：{name} - {error}",
                    this);
            }
        }
#endif
    }
}