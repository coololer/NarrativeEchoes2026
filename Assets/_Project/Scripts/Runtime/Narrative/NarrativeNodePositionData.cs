using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 保存叙事节点在graphView的编辑器位置
    /// </summary>
    [Serializable]
    public sealed class NarrativeNodePositionData
    {
        //对应叙事节点ID
        public string NodeId;
        //节点在graphView的位置
        public Vector2 Position;
    }
}