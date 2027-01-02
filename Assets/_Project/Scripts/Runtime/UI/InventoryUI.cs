using System.Collections.Generic;
using System.Text;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 背包面板：把背包的格子按容量铺成固定网格，每格显示物品名与本格数量。
    /// 点击格位后在右侧详情区显示该物品的名称、类型、描述与效果。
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

        [Header("物品详情（可留空）")]
        [Tooltip("点击格位后显示物品详情的文本")]
        [SerializeField]
        private TMP_Text _detailText;

        [Tooltip("详情区顶部的物品小图形，未绑定或有图标时由本组件切换显隐")]
        [SerializeField]
        private Image _detailIcon;

        [Tooltip("详情区的使用按钮，仅选中消耗品时显示；未绑定时不提供使用入口")]
        [SerializeField]
        private Button _useButton;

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
        private readonly StringBuilder _builder = new StringBuilder(512);

        private bool _usesGrid;

        // 当前查看详情的格位下标；-1 表示未选中
        private int _selectedIndex = -1;

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
            if (_useButton != null)
                _useButton.onClick.AddListener(OnUseClicked);
            EnsureSlotViews();
            // 每次打开面板回到未选中态，避免显示上次打开时残留的详情
            _selectedIndex = -1;
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
            if (_useButton != null)
                _useButton.onClick.RemoveListener(OnUseClicked);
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
                view.Bind(i, OnSlotClicked);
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
            RefreshDetail();
            RefreshUseButton();
        }

        /// <summary>
        /// 使用按钮只在选中「消耗品」时出现：钥匙、日志等物品不提供使用入口。
        /// 生命 / 魔力已满时仍保留按钮，点击后由 InventoryManager 给出具体失败原因。
        /// </summary>
        private void RefreshUseButton()
        {
            if (_useButton == null)
                return;

            bool usable = TryGetSelectedItem(out ItemData data) &&
                data.ItemType == ItemType.Consumable;
            if (_useButton.gameObject.activeSelf != usable)
                _useButton.gameObject.SetActive(usable);
        }

        /// <summary>点击使用：只把当前选中的物品转交给 InventoryManager，扣除与恢复规则在那里。</summary>
        private void OnUseClicked()
        {
            if (_inventory == null || !TryGetSelectedItem(out ItemData data))
                return;
            _inventory.UseConsumable(data);
        }

        /// <summary>取当前选中格子对应的物品配置；空格、越界或配置缺失时返回 false。</summary>
        private bool TryGetSelectedItem(out ItemData data)
        {
            data = null;
            if (_inventory == null || _selectedIndex < 0)
                return false;

            IReadOnlyList<InventorySlot> slots = _inventory.Slots;
            if (_selectedIndex >= slots.Count || slots[_selectedIndex].Amount <= 0)
                return false;

            data = _inventory.GetItemData(slots[_selectedIndex].ItemId);
            return data != null;
        }

        private void RefreshGrid()
        {
            IReadOnlyList<InventorySlot> slots = _inventory.Slots;

            // 物品被消耗或移走后，不能继续展示已不存在格子的详情
            if (_selectedIndex >= 0 &&
                (_selectedIndex >= slots.Count || slots[_selectedIndex].Amount <= 0))
            {
                _selectedIndex = -1;
            }

            for (int i = 0; i < _slotViews.Count; i++)
            {
                if (i < slots.Count)
                {
                    InventorySlot slot = slots[i];
                    ItemData data = _inventory.GetItemData(slot.ItemId);
                    string displayName = data != null ? data.DisplayName : slot.ItemId;
                    _slotViews[i].ShowItem(
                        displayName,
                        slot.Amount,
                        data != null ? data.Icon : null);
                }
                else
                {
                    _slotViews[i].ShowEmpty();
                }
                _slotViews[i].SetSelected(i == _selectedIndex);
            }
        }

        /// <summary>点击格位：有物品则选中查看详情，空格或越界则取消选中。</summary>
        private void OnSlotClicked(int index)
        {
            if (_inventory == null)
                return;

            IReadOnlyList<InventorySlot> slots = _inventory.Slots;
            if (index >= 0 && index < slots.Count && slots[index].Amount > 0)
                _selectedIndex = index;
            else
                _selectedIndex = -1;
            Refresh();
        }

        /// <summary>详情区只读当前选中格子的物品配置，不复制任何数据。</summary>
        private void RefreshDetail()
        {
            if (_detailText == null)
            {
                SetDetailIcon(null);
                return;
            }

            if (_inventory == null)
            {
                SetDetailIcon(null);
                _detailText.text = "未绑定背包数据";
                return;
            }

            IReadOnlyList<InventorySlot> slots = _inventory.Slots;
            if (_selectedIndex < 0 || _selectedIndex >= slots.Count ||
                slots[_selectedIndex].Amount <= 0)
            {
                SetDetailIcon(null);
                _detailText.text = "点击左侧格子查看物品详情";
                return;
            }

            InventorySlot slot = slots[_selectedIndex];
            ItemData data = _inventory.GetItemData(slot.ItemId);
            string displayName = data != null ? data.DisplayName : slot.ItemId;
            SetDetailIcon(data != null ? data.Icon : null);

            _builder.Clear();
            _builder.Append("<size=24><color=#D6AD62>").Append(displayName).Append("</color></size>\n\n");
            _builder.Append("数量：").Append(slot.Amount);
            if (data != null)
                _builder.Append(" / ").Append(data.MaxStack).Append("（单格上限）");
            _builder.Append('\n');
            _builder.Append("类型：")
                .Append(DescribeItemType(data != null ? data.ItemType : ItemType.Consumable))
                .Append('\n');
            _builder.Append("用途：")
                .Append(ResolvePurpose(data))
                .Append('\n');
            _builder.Append("描述：")
                .Append(data != null && !string.IsNullOrWhiteSpace(data.Description)
                    ? data.Description
                    : "暂无描述")
                .Append('\n');

            if (data != null)
            {
                string effectText = BuildEffectText(data);
                if (effectText.Length > 0)
                    _builder.Append("效果：").Append(effectText).Append('\n');

                string tagsText = ItemTagText.DescribeAll(data.Tags);
                if (tagsText.Length > 0)
                    _builder.Append("标签：").Append(tagsText).Append('\n');
            }

            _detailText.text = _builder.ToString();
        }

        private void SetDetailIcon(Sprite icon)
        {
            if (_detailIcon == null)
                return;
            _detailIcon.sprite = icon;
            _detailIcon.enabled = icon != null;
        }

        /// <summary>一行用途：优先用配置文案，未配置时退回效果或描述，避免详情区出现空行。</summary>
        private static string ResolvePurpose(ItemData data)
        {
            if (data == null)
                return "暂无说明";
            if (!string.IsNullOrWhiteSpace(data.Purpose))
                return data.Purpose;
            string effectText = BuildEffectText(data);
            if (effectText.Length > 0)
                return effectText;
            if (!string.IsNullOrWhiteSpace(data.Description))
                return data.Description;
            return "暂无说明";
        }

        private static string DescribeItemType(ItemType itemType)
        {
            switch (itemType)
            {
                case ItemType.Consumable: return "消耗品";
                case ItemType.QuestItem: return "任务物品";
                case ItemType.NarrativeKey: return "叙事关键物品";
                default: return itemType.ToString();
            }
        }

        private static string BuildEffectText(ItemData data)
        {
            if (data.HealAmount > 0 && data.ManaAmount > 0)
                return $"恢复生命 +{data.HealAmount}、恢复魔力 +{data.ManaAmount}";
            if (data.HealAmount > 0)
                return $"恢复生命 +{data.HealAmount}";
            if (data.ManaAmount > 0)
                return $"恢复魔力 +{data.ManaAmount}";
            return string.Empty;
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
