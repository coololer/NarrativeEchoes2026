using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NarrativeEchoes.Save;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 单个存档槽位的 UI 视图。
    /// 负责显示槽位状态，并向外通知选中操作。
    /// 不直接执行保存、读取或删除。
    /// </summary>
    public class SaveSlotView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text slotTitleText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text saveTimeText;
        [SerializeField] private Button selectButton;
        [SerializeField] private GameObject selectedIndicator;

        public event Action<int> OnSelected;

        private int _slotIndex;

        private void Awake()
        {
            if (selectButton != null)
                selectButton.onClick.AddListener(HandleSelect);
        }

        private void OnDestroy()
        {
            if (selectButton != null)
                selectButton.onClick.RemoveListener(HandleSelect);
        }

        /// <summary>
        /// 更新槽位显示内容。
        /// </summary>
        public void SetInfo(SaveSlotInfo info, bool isSelected)
        {
            if (info == null)
            {
                Debug.LogError(
                    "[SaveSlotView] Cannot display null slot info.",
                    this);
                return;
            }

            _slotIndex = info.SlotIndex;

            if (slotTitleText != null)
                slotTitleText.text = $"存档槽位 {_slotIndex}";

            if (statusText != null)
            {
                if (!info.HasSave)
                {
                    statusText.text = "空槽位";
                }
                else if (info.IsValid)
                {
                    statusText.text = "已有存档";
                }
                else
                {
                    statusText.text = "存档损坏或无法读取";
                }
            }

            if (saveTimeText != null)
            {
                if (!info.HasSave)
                {
                    saveTimeText.text = string.Empty;
                }
                else if (info.IsValid)
                {
                    saveTimeText.text = info.SaveTimeText;
                }
                else
                {
                    saveTimeText.text = info.ErrorMessage;
                }
            }

            if (selectedIndicator != null)
                selectedIndicator.SetActive(isSelected);
        }

        private void HandleSelect()
        {
            OnSelected?.Invoke(_slotIndex);
        }
    }
}