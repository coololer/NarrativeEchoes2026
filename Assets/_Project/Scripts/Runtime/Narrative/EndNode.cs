using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 叙事图的结束节点
    /// </summary>
    [Serializable]
    public sealed class EndNode : NarrativeNode
    {
        //本次叙事结束时的结局标识， 可选。
        public string EndingId;
    }
}