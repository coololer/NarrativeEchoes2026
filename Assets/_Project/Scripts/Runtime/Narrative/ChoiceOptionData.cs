using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 选择节点的单个选项
    /// </summary>
    [Serializable]
    public sealed class ChoiceOptionData
    {
        public string OptionId;
        public string DisplayText;
        public string NextNodeId;
    }
}
