using System.Collections.Generic;
using System.Text;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using TMPro;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 背包面板：把背包的格子按容量铺成固定网格，每格显示物品名与本格数量。
    /// 只读数据，不持有任何数量；数量与格位的唯一来源是 Inventory。
    /// 未绑定格位模板时退回旧的文字列表，避免配置缺失导致面板全空。
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("数据")]
        [SerializeField]
        private InventoryManager _inventory;

        [Header("格位化视图")]
        [Tooltip("格子的父节点，格位按 4 列依次排在它的左上角")]
        [SerializeField]
        private RectTransform _gridRoot;

        [Tooltip("格位模板，保持未激活；运行时按容量复制")]
        [SerializeField]
        private GameObject _slotTemplate;

        [Header("降级显示（未绑定格位时生效）")]
        [SerializeField]
        private TMP_Text _listText;

        // 与场景中 380×430 的网格区域对应：4 列 5 行，每格 80，间距 6
        private const int Columns = 4;
        private const float CellSize = 80f;
        private const float CellSpacing = 6f;
        private const float PaddingLeft = 21f;
        private const float PaddingTop = 6f;

        private readonly List<InventorySlotView> _slotViews =
            new List<InventorySlotView>();
        private readonly StringBuilder _builder = new StringBuilder(256);

        private bool _usesGrid;

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            EnsureSlotViews();
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
        }

        private void OnInventoryChanged(InventoryChangedEvent evt)
        {
            Refresh();
        }

        /// <summary>
        /// 按容量生成格位。只在首次进入时执行；
        /// _slotViews 计数用于防止重复实例化。
        /// </summary>
        private void EnsureSlotViews()
        {
            if (_inventory == null)
            {
                // 数据源没绑，格位与文字都无从渲染，直接把降级标记清掉，避免空刷
                Debug.LogError("[背包UI] 未绑定 InventoryManager", this);
                _usesGrid = false;
                return;
            }

            _usesGrid = _gridRoot != null && _slotTemplate != null;
            if (!_usesGrid)
            {
                // 降级不是「正常路径」，必须留痕，否则又会回到「面板空白但没人知道为什么」
                if (_listText == null)
                    Debug.LogError("[背包UI] 未绑定格位模板，也没有文字列表可降级", this);
                else
                    Debug.LogWarning("[背包UI] 未绑定格位模板，退回文字列表显示", this);
                return;
            }

            if (_slotViews.Count > 0)
                return;

            int capacity = _inventory.Capacity;
            for (int i = 0; i < capacity; i++)
            {
                GameObject clone = Instantiate(_slotTemplate, _gridRoot);
                clone.name = "Slot_" + (i + 1).ToString("00");

                RectTransform rect = clone.GetComponent<RectTransform>();
                if (rect != null)
                {
                    int column = i % Columns;
                    int row = i / Columns;
                    // 左上角对齐、左上角为轴心，格子先向右排满一行再换行
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.sizeDelta = new Vector2(CellSize, CellSize);
                    rect.anchoredPosition = new Vector2(
                        PaddingLeft + column * (CellSize + CellSpacing),
                        -(PaddingTop + row * (CellSize + CellSpacing)));
                }

                InventorySlotView view = clone.GetComponent<InventorySlotView>();
                if (view == null)
                    view = clone.AddComponent<InventorySlotView>();
                _slotViews.Add(view);

                clone.SetActive(true);
            }

            // 模板本身不参与显示，否则会多出第 21 个格子
            _slotTemplate.SetActive(false);
            if (_listText != null)
                _listText.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (_inventory == null)
            {
                Debug.LogError("[背包UI] 未绑定 InventoryManager", this);
                return;
            }

            if (_usesGrid)
                RefreshGrid();
            else
                RefreshText();
        }

        private void RefreshGrid()
        {
            IReadOnlyList<InventorySlot> slots = _inventory.Slots;
            for (int i = 0; i < _slotViews.Count; i++)
            {
                if (i < slots.Count)
                {
                    InventorySlot slot = slots[i];
                    ItemData data = _inventory.GetItemData(slot.ItemId);
                    string displayName = data != null ? data.DisplayName : slot.ItemId;
                    _slotViews[i].ShowItem(displayName, slot.Amount);
                }
                else
                {
                    _slotViews[i].ShowEmpty();
                }
            }
        }

        /// <summary>降级路径：按 ID 聚合成多行文字，与格位化之前的行为一致。</summary>
        private void RefreshText()
        {
            if (_listText == null)
                return;

            _builder.Clear();
            int lineCount = 0;

            foreach (KeyValuePair<string, int> pair in _inventory.Counts)
            {
                if (pair.Value <= 0)
                    continue;

                ItemData data = _inventory.GetItemData(pair.Key);
                string displayName = data != null ? data.DisplayName : pair.Key;
                if (lineCount > 0)
                    _builder.Append('\n');
                _builder.Append(displayName).Append(" ×").Append(pair.Value);
                lineCount++;
            }

            if (lineCount == 0)
                _builder.Append("（空）");
            _listText.text = _builder.ToString();
        }
    }
}
