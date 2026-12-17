using System;
using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 事件节点，执行一组故事列表
    /// </summary>
    [Serializable]
    public sealed class EventNode : NarrativeNode
    {
        //当前节点需要执行的动作列表
        [SerializeReference]
        public List<IStoryAction> Actions = new List<IStoryAction>();
        //动作执行完成后进入的下一个节点 ID
        public string NextNodeId;
    }
}
