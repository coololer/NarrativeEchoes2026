using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 跳转节点，直接跳转到指定节点
    /// </summary>
    [Serializable]
    public sealed class JumpNode : NarrativeNode
    {
        //目标节点ID
        public string TargetNodeId;
    }
}