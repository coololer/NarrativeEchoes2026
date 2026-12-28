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

        // 空槽位用次要灰、已有存档用暖金色强调、损坏用红色警示
        private static readonly Color32 EmptyColor = new Color32(169, 176, 188, 255);
        private static readonly Color32 SavedColor = new Color32(214, 173, 98, 255);
        private static readonly Color32 InvalidColor = new Color32(201, 76, 76, 255);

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

        [Header("地点与肖像（可留空）")]
        [SerializeField] private TMP_Text _locationText;

        [SerializeField] private Image _portraitImage;

        [SerializeField] private PortraitBinding[] _portraitBindings;

        public event Action<int> OnSelected;

        private int _slotIndex;

        [Serializable]
        private sealed class PortraitBinding
        {
            [SerializeField] private string _portraitId = string.Empty;

            [SerializeField] private Sprite _portrait;

            public string PortraitId => _portraitId;

            public Sprite Portrait => _portrait;
        }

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
                    _statusText.color = EmptyColor;
                }
                else if (info.IsValid)
                {
                    _statusText.text = "已有存档";
                    _statusText.color = SavedColor;
                }
                else
                {
                    _statusText.text = InvalidStatusText;
                    _statusText.color = InvalidColor;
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
                    _saveTimeText.color = EmptyColor;
                }
                else
                {
                    _saveTimeText.text = InvalidHintText;
                    _saveTimeText.color = InvalidColor;
                }
            }

            RefreshLocationAndPortrait(info);

            if (_selectedIndicator != null)
                _selectedIndicator.SetActive(isSelected);
        }

        /// <summary>
        /// 地点与记忆肖像只对有效存档显示；字段未绑定时静默跳过，保持旧卡片外观。
        /// </summary>
        private void RefreshLocationAndPortrait(SaveSlotInfo info)
        {
            bool showExtra = info.HasSave && info.IsValid;

            if (_locationText != null)
            {
                _locationText.text = showExtra &&
                    !string.IsNullOrWhiteSpace(info.LocationText)
                    ? "地点：" + info.LocationText
                    : string.Empty;
            }

            if (_portraitImage != null)
            {
                Sprite portrait = showExtra
                    ? FindPortrait(info.PortraitId)
                    : null;
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
            }
        }

        private Sprite FindPortrait(string portraitId)
        {
            if (_portraitBindings == null || string.IsNullOrWhiteSpace(portraitId))
                return null;

            for (int i = 0; i < _portraitBindings.Length; i++)
            {
                PortraitBinding binding = _portraitBindings[i];
                if (binding != null &&
                    string.Equals(
                        binding.PortraitId,
                        portraitId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return binding.Portrait;
                }
            }

            return null;
        }

        private void HandleSelect()
        {
            OnSelected?.Invoke(_slotIndex);
        }
    }
}
