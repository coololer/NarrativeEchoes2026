using System;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 根据叙事节点的数据类型创建对应的视觉节点
    /// </summary>
    public static class NarrativeGraphViewFactory
    {
        //将runtime叙事节点转换为GraphView视觉节点
        public static NarrativeNodeView CreateNodeView(NarrativeNode nodeData)
        {
            if (nodeData == null)
            {
                throw new ArgumentNullException(nameof(nodeData));
            }
            switch (nodeData)
            {
                case StartNode startNode:
                    return new NarrativeNodeView(startNode);
                case DialogueNode dialogueNode:
                    return new NarrativeNodeView(dialogueNode);
                case ChoiceNode choiceNode:
                    return new NarrativeNodeView(choiceNode);
                case ConditionNode conditionNode:
                    return new NarrativeNodeView(conditionNode);
                case EventNode eventNode:
                    return new NarrativeNodeView(eventNode);
                case JumpNode jumpNode:
                    return new NarrativeNodeView(jumpNode);
                case EndNode endNode:
                    return new NarrativeNodeView(endNode);
                default:
                    throw new NotSupportedException($"不支持的叙事节点类型：{nodeData.GetType().Name}");
            }
        }
    }
}