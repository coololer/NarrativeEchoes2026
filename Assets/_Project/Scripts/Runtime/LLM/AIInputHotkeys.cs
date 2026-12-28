using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话面板的键盘与鼠标输入规则：
    /// ESC 关闭、任意键或左键点击跳过逐字动画、Enter 提交。
    /// 输入法组合输入期间以及 Shift+Enter 都不算提交。
    /// 只负责每帧给出意图标志，不直接操作面板或会话。
    /// </summary>
    internal sealed class AIInputHotkeys
    {
        private Keyboard _keyboard;
        private int _imeCompositionLength;
        private int _lastImeCompositionFrame = -1;
        private bool _refocusRequested;

        /// <summary>本帧是否按下 ESC。</summary>
        public bool EscapePressed { get; private set; }

        /// <summary>本帧是否有按键或鼠标左键点击（用于跳过逐字动画）。</summary>
        public bool SkipPressed { get; private set; }

        /// <summary>
        /// 本帧是否按下可提交的 Enter（已排除输入法组合与 Shift+Enter）。
        /// </summary>
        public bool SubmitPressed { get; private set; }

        /// <summary>开始监听输入法组合状态；传入 null 等效于 Detach。</summary>
        public void Attach(Keyboard keyboard)
        {
            Detach();

            _keyboard = keyboard;

            if (_keyboard != null)
            {
                _keyboard.onIMECompositionChange += OnImeCompositionChanged;
            }
        }

        /// <summary>停止监听并清空全部输入意图。</summary>
        public void Detach()
        {
            if (_keyboard != null)
            {
                _keyboard.onIMECompositionChange -= OnImeCompositionChanged;
            }

            _keyboard = null;
            _imeCompositionLength = 0;
            _lastImeCompositionFrame = -1;
            _refocusRequested = false;
            EscapePressed = false;
            SkipPressed = false;
            SubmitPressed = false;
        }

        /// <summary>请求在下一个 LateUpdate 把焦点还给输入框。</summary>
        public void RequestRefocus()
        {
            _refocusRequested = true;
        }

        /// <summary>取出并清除聚焦请求。</summary>
        public bool TakeRefocusRequest()
        {
            bool requested = _refocusRequested;
            _refocusRequested = false;
            return requested;
        }

        /// <summary>
        /// 每帧调用一次，刷新本帧的关闭 / 跳过 / 提交意图。
        /// </summary>
        public void Poll()
        {
            EscapePressed = false;
            SkipPressed = false;
            SubmitPressed = false;

            if (_keyboard == null && Keyboard.current != null)
            {
                Attach(Keyboard.current);
            }

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            EscapePressed = keyboard.escapeKey.wasPressedThisFrame;

            bool click = Mouse.current != null &&
                         Mouse.current.leftButton.wasPressedThisFrame;
            SkipPressed = keyboard.anyKey.wasPressedThisFrame || click;

            bool enterPressed = keyboard.enterKey.wasPressedThisFrame ||
                                keyboard.numpadEnterKey.wasPressedThisFrame;

            if (!enterPressed)
            {
                return;
            }

            if (keyboard.shiftKey.isPressed)
            {
                // Shift+Enter 不提交；单行输入框可能因此失焦，稍后恢复聚焦。
                _refocusRequested = true;
                return;
            }

            if (IsImeComposing())
            {
                return;
            }

            SubmitPressed = true;
        }

        private void OnImeCompositionChanged(
            IMECompositionString composition)
        {
            _imeCompositionLength = composition.Count;
            _lastImeCompositionFrame = Time.frameCount;
        }

        private bool IsImeComposing()
        {
            // 组合输入进行中，或输入法刚在本帧更新/提交了组合串（回车确认候选词时
            // 组合串会在同一帧变空），都不视为提交。
            return _imeCompositionLength > 0 ||
                   _lastImeCompositionFrame == Time.frameCount;
        }
    }
}
