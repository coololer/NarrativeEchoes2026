using UnityEngine;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 叙事节点的公共视觉表示
    /// </summary>
    public class NarrativeNodeView : Node
    {
        //当前视觉节点对应的真实叙事数据
        public NarrativeNode NodeData { get; }
        /// <summary>
        /// 创建叙述节点的基础视觉结构
        /// </summary>
        /// <param name="nodeData"></param>
        public NarrativeNodeView(NarrativeNode nodeData)
        {
            NodeData = nodeData;
            title = nodeData.GetType().Name;
            Label nodeIdLabel = new Label(
                $"Node ID：{nodeData.NodeId}");
            mainContainer.Add(nodeIdLabel);
        }
    }
}
