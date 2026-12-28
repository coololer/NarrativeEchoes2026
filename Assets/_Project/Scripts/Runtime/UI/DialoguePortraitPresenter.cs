using System;
using NarrativeEchoes.Core;
using NarrativeEchoes.LLM;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 根据对话所属 NPC 切换固定对话与 AI 对话面板中的记忆肖像。
    /// 只订阅事件和更新显示，不参与对话发送或叙事状态修改。
    /// </summary>
    public sealed class DialoguePortraitPresenter : MonoBehaviour
    {
        [Serializable]
        private sealed class PortraitBinding
        {
            [SerializeField]
            private string _npcId = string.Empty;

            [SerializeField]
            private Sprite _portrait;

            public string NpcId => _npcId;
            public Sprite Portrait => _portrait;
        }

        [Header("固定对话与数据叙事")]
        [SerializeField]
        private GameObject _classicPortraitRoot;

        [SerializeField]
        private Image _classicPortrait;

        [Header("AI 对话")]
        [SerializeField]
        private GameObject _aiPortraitRoot;

        [SerializeField]
        private Image _aiPortrait;

        [SerializeField]
        private PortraitBinding[] _portraits;

        private void Awake()
        {
            Hide(_classicPortraitRoot);
            Hide(_aiPortraitRoot);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<DialogueRequestedEvent>(
                OnDialogueRequested);
            EventBus.Subscribe<NarrativeDialoguePresentedEvent>(
                OnNarrativeDialoguePresented);
            EventBus.Subscribe<AIDialogueRequestedEvent>(
                OnAIDialogueRequested);
            EventBus.Subscribe<DialogueClosedEvent>(
                OnDialogueClosed);
            EventBus.Subscribe<DialogueAbortedEvent>(
                OnDialogueAborted);
            EventBus.Subscribe<NarrativeChoicePresentedEvent>(
                OnNarrativeChoicePresented);
            EventBus.Subscribe<NarrativeDialogueEndedEvent>(
                OnNarrativeDialogueEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueRequestedEvent>(
                OnDialogueRequested);
            EventBus.Unsubscribe<NarrativeDialoguePresentedEvent>(
                OnNarrativeDialoguePresented);
            EventBus.Unsubscribe<AIDialogueRequestedEvent>(
                OnAIDialogueRequested);
            EventBus.Unsubscribe<DialogueClosedEvent>(
                OnDialogueClosed);
            EventBus.Unsubscribe<DialogueAbortedEvent>(
                OnDialogueAborted);
            EventBus.Unsubscribe<NarrativeChoicePresentedEvent>(
                OnNarrativeChoicePresented);
            EventBus.Unsubscribe<NarrativeDialogueEndedEvent>(
                OnNarrativeDialogueEnded);
        }

        private void OnDialogueRequested(DialogueRequestedEvent evt)
        {
            Show(_classicPortraitRoot, _classicPortrait, evt.NpcId);
        }

        private void OnNarrativeDialoguePresented(
            NarrativeDialoguePresentedEvent evt)
        {
            Show(_classicPortraitRoot, _classicPortrait, evt.NpcId);
        }

        private void OnAIDialogueRequested(AIDialogueRequestedEvent evt)
        {
            string npcId = evt.NpcData == null
                ? string.Empty
                : evt.NpcData.NpcId;
            Show(_aiPortraitRoot, _aiPortrait, npcId);
        }

        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            Hide(_classicPortraitRoot);
        }

        private void OnDialogueAborted(DialogueAbortedEvent evt)
        {
            Hide(_classicPortraitRoot);
            Hide(_aiPortraitRoot);
        }

        private void OnNarrativeChoicePresented(
            NarrativeChoicePresentedEvent evt)
        {
            Hide(_classicPortraitRoot);
        }

        private void OnNarrativeDialogueEnded(
            NarrativeDialogueEndedEvent evt)
        {
            Hide(_classicPortraitRoot);
        }

        private void Show(GameObject root, Image image, string npcId)
        {
            if (root == null || image == null ||
                string.IsNullOrWhiteSpace(npcId))
            {
                Hide(root);
                return;
            }

            Sprite portrait = FindPortrait(npcId);

            if (portrait == null)
            {
                Hide(root);
                return;
            }

            image.sprite = portrait;
            image.preserveAspect = true;
            root.SetActive(true);
        }

        private Sprite FindPortrait(string npcId)
        {
            if (_portraits == null)
            {
                return null;
            }

            for (int i = 0; i < _portraits.Length; i++)
            {
                PortraitBinding binding = _portraits[i];

                if (binding != null &&
                    string.Equals(
                        binding.NpcId,
                        npcId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return binding.Portrait;
                }
            }

            return null;
        }

        private static void Hide(GameObject root)
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }
    }
}
