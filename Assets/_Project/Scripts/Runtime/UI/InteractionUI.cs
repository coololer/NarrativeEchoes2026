using NarrativeEchoes.Core;
using TMPro;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 交互提示 UI。只负责把「按 E + 动作短语」显示出来，不参与检测逻辑。
    /// 对话框由 DialogueUI 单独负责，两者互不引用。
    /// </summary>
    public class InteractionUI : MonoBehaviour
    {
        [SerializeField]
        private GameObject _interactionPanel;

        [SerializeField]
        private TMP_Text _interactionText;

        private void Awake()
        {
            HidePrompt();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<InteractTargetChangedEvent>(OnTargetChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InteractTargetChangedEvent>(OnTargetChanged);
        }

        private void OnTargetChanged(InteractTargetChangedEvent evt)
        {
            if (string.IsNullOrEmpty(evt.Prompt))
            {
                HidePrompt();
                return;
            }

            ShowPrompt(evt.Prompt);
        }

        private void ShowPrompt(string prompt)
        {
            if (_interactionText != null)
            {
                _interactionText.text = "按 E " + prompt;
            }

            if (_interactionPanel != null)
            {
                _interactionPanel.SetActive(true);
            }
        }

        private void HidePrompt()
        {
            if (_interactionText != null)
            {
                _interactionText.text = string.Empty;
            }

            if (_interactionPanel != null)
            {
                _interactionPanel.SetActive(false);
            }
        }
    }
}
