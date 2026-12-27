using System.Collections;
using TMPro;
using UnityEngine;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话文本逐字显示组件。
    /// 只负责文字表现，不处理网络、NPC 或游戏状态。
    /// </summary>
    public sealed class DialogueTypewriter : MonoBehaviour
    {
        [Header("Display")]
        [SerializeField]
        private TMP_Text _targetText;

        [Header("Settings")]
        [SerializeField]
        [Min(0f)]
        private float _charactersPerSecond = 35f;

        private Coroutine _typingCoroutine;
        private string _currentText = string.Empty;
        private bool _isTyping;

        public bool IsTyping => _isTyping;

        /// <summary>
        /// 开始显示一段新文本。
        /// 新文本会自动停止上一段动画。
        /// </summary>
        public void Play(string content)
        {
            StopTyping();

            _currentText = content ?? string.Empty;

            if (_targetText == null)
            {
                Debug.LogWarning(
                    "[DialogueTypewriter] Target Text 未配置。",
                    this);
                return;
            }

            _targetText.text = _currentText;
            _targetText.maxVisibleCharacters = 0;

            if (_currentText.Length == 0)
            {
                _targetText.maxVisibleCharacters = int.MaxValue;
                return;
            }

            _typingCoroutine = StartCoroutine(TypeRoutine());
        }

        /// <summary>
        /// 立即显示当前完整文本。
        /// 如果没有正在播放动画，则不执行任何操作。
        /// </summary>
        public void CompleteImmediately()
        {
            if (!_isTyping)
            {
                return;
            }

            StopTyping();

            if (_targetText != null)
            {
                _targetText.maxVisibleCharacters = int.MaxValue;
            }
        }

        /// <summary>
        /// 停止当前动画并清理协程状态。
        /// </summary>
        public void StopTyping()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            _isTyping = false;
        }

        /// <summary>
        /// 清空当前显示内容。
        /// </summary>
        public void Clear()
        {
            StopTyping();

            _currentText = string.Empty;

            if (_targetText != null)
            {
                _targetText.text = string.Empty;
                _targetText.maxVisibleCharacters = int.MaxValue;
            }
        }

        private IEnumerator TypeRoutine()
        {
            _isTyping = true;

            _targetText.ForceMeshUpdate();

            int totalCharacters =
                _targetText.textInfo.characterCount;

            _targetText.maxVisibleCharacters = 0;

            if (_charactersPerSecond <= 0f)
            {
                _targetText.maxVisibleCharacters = int.MaxValue;
                _isTyping = false;
                _typingCoroutine = null;
                yield break;
            }

            float interval = 1f / _charactersPerSecond;
            float elapsed = 0f;

            for (int i = 1; i <= totalCharacters; i++)
            {
                elapsed += Time.unscaledDeltaTime;

                while (elapsed >= interval)
                {
                    elapsed -= interval;
                    _targetText.maxVisibleCharacters = i;
                }

                if (_targetText.maxVisibleCharacters < i)
                {
                    _targetText.maxVisibleCharacters = i;
                }

                yield return null;
            }

            _targetText.maxVisibleCharacters = int.MaxValue;
            _isTyping = false;
            _typingCoroutine = null;
        }

        private void OnDisable()
        {
            StopTyping();
        }
    }
}
