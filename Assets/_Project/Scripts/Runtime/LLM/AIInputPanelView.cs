using NarrativeEchoes.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话面板的显示层：面板显隐、说话者、回复文本与逐字动画、状态栏、
    /// 输入框和按钮的可用状态。只做表现更新，不读写会话状态、不发起请求。
    /// </summary>
    internal sealed class AIInputPanelView
    {
        private readonly GameObject _panel;
        private readonly TMP_Text _speakerText;
        private readonly TMP_Text _replyText;
        private readonly TMP_Text _statusText;
        private readonly TMP_InputField _inputField;
        private readonly Button _sendButton;
        private readonly Button _cancelButton;
        private readonly Button _closeButton;
        private readonly DialogueTypewriter _typewriter;

        public AIInputPanelView(
            GameObject panel,
            TMP_Text speakerText,
            TMP_Text replyText,
            TMP_Text statusText,
            TMP_InputField inputField,
            Button sendButton,
            Button cancelButton,
            Button closeButton,
            DialogueTypewriter typewriter)
        {
            _panel = panel;
            _speakerText = speakerText;
            _replyText = replyText;
            _statusText = statusText;
            _inputField = inputField;
            _sendButton = sendButton;
            _cancelButton = cancelButton;
            _closeButton = closeButton;

            // 未显式指定时，自动使用 ReplyText 对象上的逐字组件。
            _typewriter = typewriter != null
                ? typewriter
                : (replyText != null
                    ? replyText.GetComponent<DialogueTypewriter>()
                    : null);
        }

        /// <summary>当前是否正在播放逐字动画。</summary>
        public bool IsTyping =>
            _typewriter != null && _typewriter.IsTyping;

        /// <summary>绑定发送、取消、关闭按钮点击事件。</summary>
        public void BindButtons(
            UnityAction onSend,
            UnityAction onCancel,
            UnityAction onClose)
        {
            if (_sendButton != null)
                _sendButton.onClick.AddListener(onSend);
            if (_cancelButton != null)
                _cancelButton.onClick.AddListener(onCancel);
            if (_closeButton != null)
                _closeButton.onClick.AddListener(onClose);
        }

        /// <summary>解绑按钮点击事件，与 BindButtons 成对调用。</summary>
        public void UnbindButtons(
            UnityAction onSend,
            UnityAction onCancel,
            UnityAction onClose)
        {
            if (_sendButton != null)
                _sendButton.onClick.RemoveListener(onSend);
            if (_cancelButton != null)
                _cancelButton.onClick.RemoveListener(onCancel);
            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(onClose);
        }

        public void SetPanelVisible(bool visible)
        {
            if (_panel != null)
                _panel.SetActive(visible);
        }

        public void SetSpeaker(string speakerName)
        {
            if (_speakerText != null)
                _speakerText.text = speakerName ?? string.Empty;
        }

        public void SetStatus(string message)
        {
            if (_statusText != null)
                _statusText.text = message ?? string.Empty;
        }

        /// <summary>
        /// 显示一段回复：有逐字组件时逐字播放，否则直接整段显示。
        /// 新回复会自动停止上一段动画。传入 question 时在回复上方附一行「你：…」，
        /// 方便回看当前回复对应的问题；为空则保持只显示回复原文。
        /// </summary>
        public void ShowReply(string text, string question = null)
        {
            string content = ComposeReplyText(text, question);

            if (_typewriter != null)
            {
                _typewriter.Play(content);
                return;
            }

            if (_replyText != null)
                _replyText.text = content;
        }

        /// <summary>
        /// 回复区排版：提问用较弱的灰蓝色小字，并用 noparse 包住，
        /// 防止玩家输入的尖括号被 TMP 当成富文本标签。逐字动画按可见字符推进，富文本标签不影响。
        /// </summary>
        private static string ComposeReplyText(string text, string question)
        {
            string reply = text ?? string.Empty;
            if (string.IsNullOrWhiteSpace(question))
                return reply;

            return "<color=#A9B0BC><size=21>你：<noparse>" +
                question.Trim() +
                "</noparse></size></color>\n\n" + reply;
        }

        public void StopTyping()
        {
            if (_typewriter != null)
                _typewriter.StopTyping();
        }

        public void CompleteTyping()
        {
            if (_typewriter != null)
                _typewriter.CompleteImmediately();
        }

        public void ClearInput()
        {
            if (_inputField != null)
                _inputField.text = string.Empty;
        }

        public void SetInputInteractable(bool interactable)
        {
            if (_inputField != null)
                _inputField.interactable = interactable;
        }

        /// <summary>把键盘焦点还给输入框（仅在输入框可用且激活时）。</summary>
        public void FocusInput()
        {
            if (_inputField != null &&
                _inputField.interactable &&
                _inputField.isActiveAndEnabled)
            {
                _inputField.ActivateInputField();
            }
        }

        /// <summary>按“是否请求中 / 是否有当前 NPC”刷新发送与取消按钮。</summary>
        public void RefreshButtons(bool isRequesting, bool hasNpc)
        {
            if (_sendButton != null)
                _sendButton.interactable = !isRequesting && hasNpc;
            if (_cancelButton != null)
                _cancelButton.interactable = isRequesting;
        }
    }
}
