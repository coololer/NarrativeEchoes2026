using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 背包中的一格，只负责显示，不持有任何数量。
    /// 文本节点按固定子节点名（SlotName / SlotAmount）查找，而不是序列化引用：
    /// 格位是 InventoryUI 在运行时从模板复制出来的，模板上不宜预先挂本组件，
    /// 避免场景必须依赖本脚本的 .meta guid。
    /// </summary>
    public class InventorySlotView : MonoBehaviour
    {
        private const string NameNode = "SlotName";
        private const string AmountNode = "SlotAmount";

        private static readonly Color EmptyColor = new Color(1f, 1f, 1f, 0.04f);
        private static readonly Color FilledColor = new Color(1f, 1f, 1f, 0.16f);

        private Image _background;
        private TMP_Text _nameText;
        private TMP_Text _amountText;

        private void Awake()
        {
            ResolveReferences();
        }

        /// <summary>空格：只留底色，不显示任何文字。</summary>
        public void ShowEmpty()
        {
            ResolveReferences();
            if (_nameText != null)
                _nameText.text = string.Empty;
            if (_amountText != null)
                _amountText.text = string.Empty;

            // 空格也要能被看见，否则「20 格」与「0 格」在画面上没有区别
            SetBackground(EmptyColor);
        }

        /// <summary>有物品：显示名称与本格数量。</summary>
        public void ShowItem(string displayName, int amount)
        {
            ResolveReferences();
            if (_nameText != null)
                _nameText.text = displayName ?? string.Empty;
            if (_amountText != null)
                _amountText.text = "×" + amount;

            SetBackground(FilledColor);
        }

        /// <summary>取不到引用时留空即可，不能让 UI 因一格缺节点而整体报错。</summary>
        private void ResolveReferences()
        {
            if (_background == null)
                _background = GetComponent<Image>();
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

        private void SetBackground(Color color)
        {
            if (_background != null)
                _background.color = color;
        }
    }
}
