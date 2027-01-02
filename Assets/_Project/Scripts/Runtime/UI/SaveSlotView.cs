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
        private static readonly Color EmptyColor = new Color32(169, 176, 188, 255);
        private static readonly Color SavedColor = new Color32(214, 173, 98, 255);
        private static readonly Color InvalidColor = new Color32(201, 76, 76, 255);

        // 选中态：指示底板铺成不透明品牌金，文字统一切换为深色墨字。
        // 原来的金底叠金字只有约 3.2:1 对比度，发糊；切换后主文字 7.8:1、次要文字 6.0:1、损坏 5.0:1。
        private static readonly Color SelectedBackgroundColor = new Color32(214, 173, 98, 255);
        private static readonly Color SelectedTitleColor = new Color32(27, 31, 39, 255);
        private static readonly Color SelectedMutedColor = new Color32(58, 50, 41, 255);
        private static readonly Color SelectedInvalidColor = new Color32(122, 27, 27, 255);

        private enum SlotState
        {
            Empty,
            Valid,
            Invalid
        }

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

        // 选中指示底板上的 Image，首次选中时从 _selectedIndicator 取一次
        private Image _selectedIndicatorImage;

        // 未选中态的标题字色，首次刷新时记下，取消选中时原样还原
        private bool _hasBaseTitleColor;
        private Color _baseTitleColor = Color.white;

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
        /// 选中态切换为金底深字，未选中与损坏态沿用原有语义色。
        /// </summary>
        public void SetInfo(SaveSlotInfo info, bool isSelected)
        {
            if (info == null)
            {
                Debug.LogError("[SaveSlotView] 槽位信息为空，无法刷新显示。", this);
                return;
            }

            _slotIndex = info.SlotIndex;
            SlotState state = ResolveState(info);

            if (_slotTitleText != null)
            {
                if (!_hasBaseTitleColor)
                {
                    _baseTitleColor = _slotTitleText.color;
                    _hasBaseTitleColor = true;
                }

                _slotTitleText.text = $"存档槽位 {_slotIndex}";
                _slotTitleText.color = isSelected ? SelectedTitleColor : _baseTitleColor;
            }

            if (_statusText != null)
            {
                _statusText.text = DescribeStatus(state);
                _statusText.color = ResolveStatusColor(state, isSelected);
            }

            if (_saveTimeText != null)
            {
                _saveTimeText.text = DescribeSaveTime(info, state);
                _saveTimeText.color = ResolveSaveTimeColor(state, isSelected);
            }

            RefreshLocationAndPortrait(info, isSelected);
            RefreshSelectionVisual(isSelected);
        }

        /// <summary>
        /// 地点与记忆肖像只对有效存档显示；字段未绑定时静默跳过，保持旧卡片外观。
        /// 地点文字在选中态跟随主文本切换为深色，未选中维持品牌金。
        /// </summary>
        private void RefreshLocationAndPortrait(SaveSlotInfo info, bool isSelected)
        {
            bool showExtra = info.HasSave && info.IsValid;

            if (_locationText != null)
            {
                _locationText.text = showExtra &&
                    !string.IsNullOrWhiteSpace(info.LocationText)
                    ? "地点：" + info.LocationText
                    : string.Empty;
                _locationText.color = isSelected ? SelectedMutedColor : SavedColor;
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

        /// <summary>
        /// 选中指示的显隐与底板配色。选中时把底板覆盖为不透明品牌金，
        /// 与深色墨字形成高对比；未选中只隐藏指示，不改 Prefab 原色。
        /// </summary>
        private void RefreshSelectionVisual(bool isSelected)
        {
            if (_selectedIndicator == null)
                return;

            _selectedIndicator.SetActive(isSelected);
            if (!isSelected)
                return;

            if (_selectedIndicatorImage == null)
                _selectedIndicatorImage = _selectedIndicator.GetComponent<Image>();

            if (_selectedIndicatorImage != null)
                _selectedIndicatorImage.color = SelectedBackgroundColor;
        }

        private static SlotState ResolveState(SaveSlotInfo info)
        {
            if (!info.HasSave) return SlotState.Empty;
            return info.IsValid ? SlotState.Valid : SlotState.Invalid;
        }

        private static string DescribeStatus(SlotState state)
        {
            switch (state)
            {
                case SlotState.Empty: return "空槽位";
                case SlotState.Valid: return "已有存档";
                default: return InvalidStatusText;
            }
        }

        private static string DescribeSaveTime(SaveSlotInfo info, SlotState state)
        {
            switch (state)
            {
                case SlotState.Empty: return string.Empty;
                case SlotState.Valid: return info.SaveTimeText ?? string.Empty;
                default: return InvalidHintText;
            }
        }

        /// <summary>状态文字配色：未选中沿用原语义色，选中时全部换成能在品牌金上读清的深色。</summary>
        private static Color ResolveStatusColor(SlotState state, bool isSelected)
        {
            if (isSelected)
            {
                switch (state)
                {
                    case SlotState.Valid: return SelectedTitleColor;
                    case SlotState.Invalid: return SelectedInvalidColor;
                    default: return SelectedMutedColor;
                }
            }

            switch (state)
            {
                case SlotState.Valid: return SavedColor;
                case SlotState.Invalid: return InvalidColor;
                default: return EmptyColor;
            }
        }

        private static Color ResolveSaveTimeColor(SlotState state, bool isSelected)
        {
            if (isSelected)
                return state == SlotState.Invalid ? SelectedInvalidColor : SelectedMutedColor;

            return state == SlotState.Invalid ? InvalidColor : EmptyColor;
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
