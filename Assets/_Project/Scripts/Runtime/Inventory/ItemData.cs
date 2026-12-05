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
        private string _itemId;
        [SerializeField]
        private string _displayName;
        [SerializeField]
        private string _description;
        [Header("堆叠设置")]
        [SerializeField,Min(1)]
        private int _maxStack=99;
        [Header("物品标签")]
        [SerializeField]
        private string[] _tags = new string[0];

        /// <summary>标签集合，用于按类判断（如 KeyItem / Healing）。未配置时返回空数组，不会为 null。</summary>
        public string[] Tags => _tags ?? System.Array.Empty<string>();
        public string ItemId => _itemId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public int MaxStack =>Mathf.Max(1, _maxStack);
    }
}
