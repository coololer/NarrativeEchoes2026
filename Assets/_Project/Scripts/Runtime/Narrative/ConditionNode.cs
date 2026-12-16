using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 条件节点，根据判断结果选择不同的故事分支
    /// </summary>
    [Serializable]
    public sealed class ConditionNode : NarrativeNode
    {
        //条件成立，进入的节点ID
        public string TrueNodeId;
        //条件不成立，进入的节点ID
        public string FalseNodeId;
        [SerializeReference]
        public ICondition Condition;
    }
}
