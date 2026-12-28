using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 背包中的一格，只负责显示与点击转发，不持有任何数量。
    /// 文本节点按固定子节点名（SlotName / SlotAmount）查找，而不是序列化引用：
    /// 格位是 InventoryUI 在运行时从模板复制出来的，模板上不宜预先挂本组件，
    /// 避免场景必须依赖本脚本的 .meta guid。
    /// </summary>
    public class InventorySlotView : MonoBehaviour, IPointerClickHandler
    {
        private const string NameNode = "SlotName";
        private const string AmountNode = "SlotAmount";
        private const string IconNode = "SlotIcon";

        // 与全局深色面板配色一致：空格用次级背景，有物品稍亮，选中叠一层金色
        private static readonly Color EmptyColor = new Color(37f / 255f, 44f / 255f, 56f / 255f, 1f);
        private static readonly Color FilledColor = new Color(48f / 255f, 59f / 255f, 76f / 255f, 1f);
        private static readonly Color SelectedColor = new Color(214f / 255f, 173f / 255f, 98f / 255f, 0.55f);

        private Image _background;
        private Image _iconImage;
        private TMP_Text _nameText;
        private TMP_Text _amountText;

        private int _slotIndex = -1;
        private Action<int> _onClicked;
        private bool _hasItem;
        private bool _selected;

        private void Awake()
        {
            ResolveReferences();
        }

        /// <summary>绑定格位序号与点击回调，由 InventoryUI 在创建格位时调用。</summary>
        public void Bind(int slotIndex, Action<int> onClicked)
        {
            _slotIndex = slotIndex;
            _onClicked = onClicked;
        }

        /// <summary>点击格位：只把序号转给 InventoryUI，是否选中、如何展示详情由它决定。</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_onClicked != null)
                _onClicked(_slotIndex);
        }

        /// <summary>空格：只留底色，不显示任何文字与图标。</summary>
        public void ShowEmpty()
        {
            ResolveReferences();
            if (_nameText != null)
                _nameText.text = string.Empty;
            if (_amountText != null)
                _amountText.text = string.Empty;
            SetIcon(null);

            _hasItem = false;
            ApplyBackground();
        }

        /// <summary>有物品：显示名称与本格数量（没有图标时退化为纯文字格位）。</summary>
        public void ShowItem(string displayName, int amount)
        {
            ShowItem(displayName, amount, null);
        }

        /// <summary>有物品：显示小图形、名称与本格数量。</summary>
        public void ShowItem(string displayName, int amount, Sprite icon)
        {
            ResolveReferences();
            if (_nameText != null)
                _nameText.text = displayName ?? string.Empty;
            if (_amountText != null)
                _amountText.text = "×" + amount;
            SetIcon(icon);

            _hasItem = true;
            ApplyBackground();
        }

        private void SetIcon(Sprite icon)
        {
            if (_iconImage == null)
                return;
            _iconImage.sprite = icon;
            _iconImage.enabled = icon != null;
        }

        /// <summary>标记是否为当前查看详情的格子。</summary>
        public void SetSelected(bool selected)
        {
            if (_selected == selected)
                return;
            _selected = selected;
            ApplyBackground();
        }

        /// <summary>取不到引用时留空即可，不能让 UI 因一格缺节点而整体报错。</summary>
        private void ResolveReferences()
        {
            if (_background == null)
                _background = GetComponent<Image>();
            if (_iconImage == null)
                _iconImage = FindImage(IconNode);
            if (_nameText == null)
                _nameText = FindText(NameNode);
            if (_amountText == null)
                _amountText = FindText(AmountNode);
        }

        private TMP_Text FindText(string nodeName)
        {
            Transform node = transform.Find(nodeName);
            return node != null ? node.GetComponent<TMP_Text>() : null;
        }

        private Image FindImage(string nodeName)
        {
            Transform node = transform.Find(nodeName);
            return node != null ? node.GetComponent<Image>() : null;
        }

        private void ApplyBackground()
        {
            if (_background == null)
                return;

            // 空格也要能被看见，否则「20 格」与「0 格」在画面上没有区别
            _background.color = _selected ? SelectedColor : (_hasItem ? FilledColor : EmptyColor);
        }
    }
}
