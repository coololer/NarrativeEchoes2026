using UnityEngine;
using TMPro;
using NarrativeEchoes.Core;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;
namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 显示叙事选择项 并将玩家选择转发给叙事系统
    /// </summary>
    public sealed class ChoiceUI : MonoBehaviour
    {
        // 档案条目一屏最多显示四项，超出的选项由内容侧收敛，避免界面溢出
        private const int MaxOptions = 4;
        private const string IndexNode = "Index";

        [SerializeField] 
        private GameObject _choicePanel;
        [SerializeField]
        private Transform _buttonContainer;
        [SerializeField]
        private Button _buttonPrefab;
        private readonly List<Button> _createdButtons = new List<Button>();
        private void Awake()
        {
            if (_choicePanel != null)
            {
                _choicePanel.SetActive(false);
            }
        }
        private void OnEnable()
        {
            EventBus.Subscribe<NarrativeChoicePresentedEvent>(OnChoicePresented);
            EventBus.Subscribe<NarrativeDialogueEndedEvent>(OnDialogueEnded);
        }
        private void OnDisable()
        {
            EventBus.Unsubscribe<NarrativeChoicePresentedEvent>(OnChoicePresented);
            EventBus.Unsubscribe<NarrativeDialogueEndedEvent>(OnDialogueEnded);
        }

        private void OnChoicePresented(NarrativeChoicePresentedEvent evt)
        {
            ClearButtons();
            if (_choicePanel == null || _buttonContainer == null || _buttonPrefab == null)
            {
                return;
            }
            int count = Mathf.Min(evt.OptionIds.Length, evt.DisplayTexts.Length);
            if (count > MaxOptions)
            {
                Debug.LogWarning(
                    $"[ChoiceUI] 选项数量 {count} 超过上限 {MaxOptions}，只显示前 {MaxOptions} 项。");
                count = MaxOptions;
            }
            for (int i = 0; i < count; i++)
            {
                string optionId = evt.OptionIds[i];
                string displayText = evt.DisplayTexts[i];
                if (string.IsNullOrWhiteSpace(optionId))
                {
                    Debug.LogWarning("忽略空 optionId");
                    return;
                }
                Button button = Instantiate(_buttonPrefab, _buttonContainer);
                TMP_Text label;
                TMP_Text index;
                FindTexts(button, out label, out index);
                if (label != null)
                {
                    label.text = displayText;
                }
                if (index != null)
                {
                    index.text = (i + 1).ToString("00");
                }
                button.onClick.AddListener(() =>
                {
                    // 先收起并清理自己再转发：若下一节点仍是 Choice，
                    // Presenter 会在本次 Raise 内重新展示新选项，不能事后再隐藏
                    Hide();
                    EventBus.Raise(new NarrativeChoiceSelectedEvent(optionId));
                });
                _createdButtons.Add(button);
            }
            _choicePanel.SetActive(_createdButtons.Count > 0);
        }
        private void OnDialogueEnded(NarrativeDialogueEndedEvent evt)
        {
            Hide();
        }

        /// <summary>区分档案条目左边的序号文本与正文标签，避免把选项文案写进序号节点。</summary>
        private static void FindTexts(Button button, out TMP_Text label, out TMP_Text index)
        {
            label = null;
            index = null;
            TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name == IndexNode)
                {
                    if (index == null)
                        index = texts[i];
                }
                else if (label == null)
                {
                    label = texts[i];
                }
            }
        }
        /// <summary>
        /// 隐藏选择面板并清理动态按钮
        /// </summary>
        private void Hide()
        {
            ClearButtons();
            if (_choicePanel != null)
            {
                _choicePanel.SetActive(false);
            }
        }
        private void ClearButtons()
        {
            foreach (Button button in _createdButtons)
            {
                if (button != null)
                {
                    // Destroy 延迟到帧末，先失活避免旧按钮在重建当帧残留显示
                    button.gameObject.SetActive(false);
                    Destroy(button.gameObject);
                }
            }
            _createdButtons.Clear();
        }

        private void Update()
        {
            // 选项显示期间对话框已收起，ESC 取消入口由本组件负责
            if (_choicePanel == null || !_choicePanel.activeSelf || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CancelCurrentChoice();
            }
        }
        /// <summary>
        /// 取消当前选项：隐藏面板并通知叙事系统中止
        /// </summary>
        private void CancelCurrentChoice()
        {
            Hide();
            EventBus.Raise(new DialogueAbortedEvent());
        }
    }
}