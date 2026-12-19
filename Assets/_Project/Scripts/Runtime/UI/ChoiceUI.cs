using UnityEngine;
using TMPro;
using NarrativeEchoes.Core;
using UnityEngine.UI;
using System.Runtime.Serialization;
using System.Collections.Generic;
namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 显示叙事选择项 并将玩家选择转发给叙事系统
    /// </summary>
    public sealed class ChoiceUI : MonoBehaviour
    {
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
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = displayText;
                }
                button.onClick.AddListener(() =>
                { EventBus.Raise(new NarrativeChoiceSelectedEvent(optionId)); }
                );
                _createdButtons.Add(button);
            }
            _choicePanel.SetActive(_createdButtons.Count > 0);
        }
        private void OnDialogueEnded(NarrativeDialogueEndedEvent evt)
        {
            Hide();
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
                    Destroy(button.gameObject);
                }
            }
            _createdButtons.Clear();
        }
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {

        }

        // Update is called once per frame
        void Update()
        {

        }
    }
}