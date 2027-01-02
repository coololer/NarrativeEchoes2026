using System.Text;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 物品标签的展示文案。配置资产里的标签是稳定的英文 ID（供 <c>HasTag</c> 等逻辑使用），
    /// 直接上屏会露出内部命名；这里只做显示层映射，不改动 <c>ItemData.Tags</c> 原数据。
    /// </summary>
    public static class ItemTagText
    {
        /// <summary>
        /// 单个标签的中文名。未登记的标签保留原文，空白标签返回空串。
        /// </summary>
        public static string Describe(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return string.Empty;

            switch (tag.Trim())
            {
                case "Healing": return "恢复";
                // 物品资产里的历史拼写，与 Consumable 一样翻译成消耗品
                case "Consumble": return "消耗品";
                case "Consumable": return "消耗品";
                case "QuestItem": return "任务物品";
                case "KeyItem": return "关键物品";
                case "Ancient": return "古旧";
                default: return tag.Trim();
            }
        }

        /// <summary>
        /// 把标签数组拼成一行中文标签；空数组或全部为空白时返回空串，由调用方决定整行不显示。
        /// </summary>
        public static string DescribeAll(string[] tags)
        {
            if (tags == null || tags.Length == 0) return string.Empty;

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < tags.Length; i++)
            {
                string label = Describe(tags[i]);
                if (label.Length == 0) continue;

                if (builder.Length > 0) builder.Append('、');
                builder.Append(label);
            }

            return builder.ToString();
        }
    }
}
