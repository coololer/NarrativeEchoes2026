using NarrativeEchoes.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 简易对话框：显示说话人名字与对话内容，空格键翻页，读完自动关闭。
    /// 只订阅对话事件，不引用任何交互或角色脚本，P5 接入叙事执行器时只需换发布方。
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [SerializeField]
        private GameObject _dialoguePanel;

        [SerializeField]
        private TMP_Text _speakerText;

        [SerializeField]
        private TMP_Text _contentText;

        private string[] _lines;
        private string _npcId;
        private int _lineIndex;
        private bool _isOpen;
        private bool _isNarrativeDialogue;//区分当前对话属于哪个系统 true表示叙事对话

        private void Awake()
        {
            // 进入场景先收起，避免开场就看到上一轮的残留内容
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<DialogueRequestedEvent>(OnDialogueRequested);
            EventBus.Subscribe<NarrativeDialoguePresentedEvent>(OnNarrativeDialoguePresented);
            EventBus.Subscribe<NarrativeChoicePresentedEvent>(OnNarrativeChoicePresented);
            EventBus.Subscribe<NarrativeDialogueEndedEvent>(OnNarrativeDialogueEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueRequestedEvent>(OnDialogueRequested);
            EventBus.Unsubscribe<NarrativeDialoguePresentedEvent>(OnNarrativeDialoguePresented);
            EventBus.Unsubscribe<NarrativeChoicePresentedEvent>(OnNarrativeChoicePresented);
            EventBus.Unsubscribe<NarrativeDialogueEndedEvent>(OnNarrativeDialogueEnded);
        }

        private void Update()
        {
            if (!_isOpen || Keyboard.current == null)
            {
                return;
            }
            // 用叙事对话按 ESC 退出
            if (_isNarrativeDialogue&& Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                EventBus.Raise(new DialogueAbortedEvent());
                return;
            }
            // 用空格推进，与交互键 E 分开，避免同一帧内关闭后又被检测器立刻触发
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Advance();
            }
        }

        private void OnDialogueRequested(DialogueRequestedEvent evt)
        {
            if (evt.Lines == null || evt.Lines.Length == 0)
            {
                return;
            }

            _lines = evt.Lines;
            _isNarrativeDialogue = false;
            // NPC 身份只在 UI 里过一手：结束事件要用它回报「谁谈完了」，
            // UI 自己不解释这个 ID 的含义
            _npcId = evt.NpcId;
            _lineIndex = 0;
            _isOpen = true;

            if (_speakerText != null)
            {
                _speakerText.text = evt.Speaker;
            }

            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }

            ShowCurrentLine();

            // 通知输入类系统让出控制权
            EventBus.Raise(new DialogueOpenedEvent());
        }
        /// <summary>
        /// 显示叙事系统发送过来的单个DialogueNode
        /// </summary>
        private void OnNarrativeDialoguePresented(NarrativeDialoguePresentedEvent evt)
        {
            _isNarrativeDialogue = true;
            _isOpen = true;
            _lines = null;
            _lineIndex = 0;
            _npcId = evt.NpcId;
            if(_speakerText!=null)
            {
                _speakerText.text = evt.Speaker;
            }
            if (_contentText != null)
            {
                _contentText.text = evt.Text;
            }
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }
        }
        /// <summary>
        /// 叙事进入选项节点时收起对话框面板，避免选项与上一句对话同屏；
        /// 不发布关闭事件，叙事输入锁与取消入口由 ChoiceUI 接管。
        /// </summary>
        private void OnNarrativeChoicePresented(NarrativeChoicePresentedEvent evt)
        {
            _isOpen = false;
            _isNarrativeDialogue = false;
            _lines = null;
            _lineIndex = 0;
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }
        /// <summary>
        /// 叙事正常结束关闭对话框
        /// </summary>
        private void OnNarrativeDialogueEnded(NarrativeDialogueEndedEvent evt)
        {
            _isNarrativeDialogue = false;
            _isOpen = false;
            _npcId = string.Empty;
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }
        private void Advance()
        {
            //叙事对话 请求Presenter推进节点
            if (_isNarrativeDialogue)
            {
                EventBus.Raise(new NarrativeContinueRequestedEvent());
                return;
            }
            _lineIndex++;

            if (_lineIndex < _lines.Length)
            {
                ShowCurrentLine();
                return;
            }

            Close();
        }

        private void ShowCurrentLine()
        {
            if (_contentText != null)
            {
                _contentText.text = _lines[_lineIndex];
            }
        }

        private void Close()
        {
            _isOpen = false;
            _lines = null;

            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }

            // 带上刚结束的 NPC 身份：任务系统的 TalkToNPC 目标靠它匹配
            EventBus.Raise(new DialogueClosedEvent(_npcId));
            _npcId = null;
        }
    }
}
