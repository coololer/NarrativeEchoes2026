using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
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
        private const string InvalidStatusText = "存档损坏或无法读取";
        private const string InvalidHintText = "请删除该槽位";

        [Header("UI References")]
        [FormerlySerializedAs("slotTitleText")]
        [SerializeField] private TMP_Text _slotTitleText;

        [FormerlySerializedAs("statusText")]
        [SerializeField] private TMP_Text _statusText;

        [FormerlySerializedAs("saveTimeText")]
        [SerializeField] private TMP_Text _saveTimeText;

        [FormerlySerializedAs("selectButton")]
        [SerializeField] private Button _selectButton;

        [FormerlySerializedAs("selectedIndicator")]
        [SerializeField] private GameObject _selectedIndicator;

        public event Action<int> OnSelected;

        private int _slotIndex;

        private void Awake()
        {
            if (_selectButton != null)
                _selectButton.onClick.AddListener(HandleSelect);
        }

        private void OnDestroy()
        {
            if (_selectButton != null)
                _selectButton.onClick.RemoveListener(HandleSelect);
        }

        /// <summary>
        /// 更新槽位显示内容。
        /// 无效存档在卡片上只显示短提示，详细错误交给协调器的摘要信息。
        /// </summary>
        public void SetInfo(SaveSlotInfo info, bool isSelected)
        {
            if (info == null)
            {
                Debug.LogError("[SaveSlotView] 槽位信息为空，无法刷新显示。", this);
                return;
            }

            _slotIndex = info.SlotIndex;

            if (_slotTitleText != null)
                _slotTitleText.text = $"存档槽位 {_slotIndex}";

            if (_statusText != null)
            {
                if (!info.HasSave)
                {
                    _statusText.text = "空槽位";
                }
                else if (info.IsValid)
                {
                    _statusText.text = "已有存档";
                }
                else
                {
                    _statusText.text = InvalidStatusText;
                }
            }

            if (_saveTimeText != null)
            {
                if (!info.HasSave)
                {
                    _saveTimeText.text = string.Empty;
                }
                else if (info.IsValid)
                {
                    _saveTimeText.text = info.SaveTimeText ?? string.Empty;
                }
                else
                {
                    _saveTimeText.text = InvalidHintText;
                }
            }

            if (_selectedIndicator != null)
                _selectedIndicator.SetActive(isSelected);
        }

        private void HandleSelect()
        {
            OnSelected?.Invoke(_slotIndex);
        }
    }
}
