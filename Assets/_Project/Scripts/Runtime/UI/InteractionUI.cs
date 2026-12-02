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
        private GameObject interactionPanel;

        [SerializeField]
        private TMP_Text interactionText;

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
            if (interactionText != null)
            {
                interactionText.text = "按 E " + prompt;
            }

            if (interactionPanel != null)
            {
                interactionPanel.SetActive(true);
            }
        }

        private void HidePrompt()
        {
            if (interactionText != null)
            {
                interactionText.text = string.Empty;
            }

            if (interactionPanel != null)
            {
                interactionPanel.SetActive(false);
            }
        }
    }
}
