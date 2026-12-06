using System.Collections.Generic;
using System.Text;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using TMPro;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 文字版背包面板：订阅 InventoryChangedEvent，把背包数量表拼成多行文本。
    /// 只读数据，不持有物品数量；数量的唯一来源是 Inventory。
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [SerializeField]
        private InventoryManager _inventory;

        [SerializeField]
        private TMP_Text _listText;        
        private readonly StringBuilder _builder = new StringBuilder(256);

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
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

        private void Refresh()
        {
            if (_inventory == null)
            {
                Debug.LogError("[背包UI] 未绑定 InventoryManager", this);
                return;
            }
            if (_listText == null)
            {
                Debug.LogError("[背包UI] 未绑定列表文本", this);
                return;
            }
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
            // 关键一行：拼好的文本必须写回 TMP，否则面板永远是空的
            _listText.text = _builder.ToString();
        }
    }
}
