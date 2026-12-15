using System;
using System.Collections.Generic;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 选择节点，提供多个选项供玩家选择
    /// </summary>
    [Serializable]
    public sealed class ChoiceNode : NarrativeNode
    {
        public List<ChoiceOptionData> Options = new List<ChoiceOptionData>();
    }
}
