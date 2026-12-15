using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 叙事图的起始节点
    /// </summary>
    [Serializable]
    public sealed class StartNode : NarrativeNode
    {
        //起始节点执行后，进入下一个节点ID
        public string NextNodeId;
    }
}