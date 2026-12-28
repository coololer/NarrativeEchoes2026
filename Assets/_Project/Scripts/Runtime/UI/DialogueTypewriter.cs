using System.Collections;
using TMPro;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 对话文本逐字显示组件（打字机效果）。
    /// 按 Time.unscaledDeltaTime 累加推进，高帧率与低帧率下速度一致，
    /// 不受顿帧或时间缩放影响；只负责文字表现，不处理网络、NPC 或游戏状态。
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

        /// <summary>是否正在播放逐字动画。</summary>
        public bool IsTyping => _isTyping;

        private void Awake()
        {
            // 组件挂在文本对象本身时，默认使用自身的 TMP_Text。
            if (_targetText == null)
            {
                _targetText = GetComponent<TMP_Text>();
            }
        }

        /// <summary>
        /// 开始显示一段新文本；新文本会立即停止上一段动画。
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

            // 对象未激活或关闭逐字效果时，直接完整显示。
            if (!isActiveAndEnabled || _charactersPerSecond <= 0f)
            {
                _targetText.maxVisibleCharacters = int.MaxValue;
                return;
            }

            _typingCoroutine = StartCoroutine(TypeRoutine());
        }

        /// <summary>
        /// 立即显示当前完整文本；未在播放动画时不执行任何操作。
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

            int totalCharacters = _targetText.textInfo.characterCount;
            _targetText.maxVisibleCharacters = 0;

            // 纯富文本标签或零宽字符时没有任何可见字符，直接结束。
            if (totalCharacters <= 0)
            {
                FinishTyping();
                yield break;
            }

            float charactersPerSecond = _charactersPerSecond;
            float accumulated = 0f;
            int shownCharacters = 0;

            // 按真实时间累加：每帧只增加“本帧时长 × 每秒字数”，
            // 不再强制每帧至少前进 1 个字，避免速度随帧率退化。
            while (shownCharacters < totalCharacters)
            {
                accumulated += Time.unscaledDeltaTime * charactersPerSecond;

                int targetCount = Mathf.FloorToInt(accumulated);

                if (targetCount > shownCharacters)
                {
                    shownCharacters = Mathf.Min(
                        targetCount,
                        totalCharacters);
                    _targetText.maxVisibleCharacters = shownCharacters;
                }

                yield return null;
            }

            FinishTyping();
        }

        private void FinishTyping()
        {
            if (_targetText != null)
            {
                _targetText.maxVisibleCharacters = int.MaxValue;
            }

            _isTyping = false;
            _typingCoroutine = null;
        }

        private void OnDisable()
        {
            StopTyping();
        }
    }
}
