using UnityEngine;

namespace NarrativeEchoes.Inventory
{
    /// <summary>
    /// 物品数据类。只保存物品的基本信息和属性，不保存玩家拥有的数量。
    /// </summary>
    [CreateAssetMenu(fileName = "NewItem",
        menuName = "NarrativeEchoes/Inventory/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("基础信息")]
        [SerializeField]
        private string _itemId="NewItem";
        [SerializeField]
        private string _displayName="未命名物品";
        [SerializeField]
        private string _description;
        [Header("堆叠设置")]
        [SerializeField]private ItemType _itemType = ItemType.Consumable;
        [SerializeField, Min(1)]
        private int _maxStack=99;

        [Header("消耗品效果")]
        [SerializeField ,Min(0)] private int _healAmount;
        [SerializeField, Min(0)] private int _manaAmount;

        [Header("物品标签")]
        [SerializeField]
        private string[] _tags = new string[0];

        [Header("档案展示")]
        [SerializeField]
        private Sprite _icon;

        [SerializeField]
        private string _purpose = string.Empty;

        /// <summary>标签集合，用于按类判断（如 KeyItem / Healing）。未配置时返回空数组，不会为 null。</summary>
        public string[] Tags => _tags ?? System.Array.Empty<string>();

        /// <summary>背包格位与详情里显示的小图形；未配置时为 null，界面会跳过图标。</summary>
        public Sprite Icon => _icon;

        /// <summary>一行用途说明；未配置时返回空串，由界面退回描述或效果文案。</summary>
        public string Purpose => _purpose ?? string.Empty;
        public string ItemId => _itemId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public ItemType ItemType => _itemType;
        public int MaxStack =>Mathf.Max(1, _maxStack);
        public int HealAmount =>  _healAmount;
        public int ManaAmount => _manaAmount;

        /// <summary>
        /// Inspector 改完值立即纠正非法配置，避免错误数据被保存进资产：
        /// 堆叠上限至少为 1，效果值不能为负。只在真正发生纠正时输出日志。
        /// </summary>
        private void OnValidate()
        {
            if (_maxStack < 1)
            {
                _maxStack = 1;
                Debug.LogWarning($"[物品] {name} 的堆叠上限小于 1，已纠正为 1", this);
            }
            if (_healAmount < 0)
            {
                _healAmount = 0;
                Debug.LogWarning($"[物品] {name} 的治疗量为负，已纠正为 0", this);
            }
            if (_manaAmount < 0)
            {
                _manaAmount = 0;
                Debug.LogWarning($"[物品] {name} 的魔力恢复为负，已纠正为 0", this);
            }
            if (string.IsNullOrWhiteSpace(_itemId))
                Debug.LogWarning($"[物品] {name} 的物品 ID 为空，无法被背包登记", this);
        }
    }
}
