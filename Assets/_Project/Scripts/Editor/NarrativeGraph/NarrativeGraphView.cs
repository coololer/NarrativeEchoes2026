using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.Experimental.GraphView;
using NarrativeEchoes.Narrative;
using System.Collections.Generic;
using System.Linq;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 叙事图主画布 负责画布交互和视觉布局
    /// </summary>
    public sealed class NarrativeGraphView :GraphView
    {
        /// <summary>
        ///当前画布正在编辑的叙事图数据
        /// </summary>
        private NarrativeGraphData _graphData;
        //是否正在重建画布 避免清理旧元素时修改真实数据
        private bool _isPopulating;

        /// <summary>
        /// 初始化叙事图画布
        /// </summary>
        public NarrativeGraphView()
        {
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

            // Unity 6.3：AddManipulator 是 VisualElementExtensions 上的扩展方法，必须显式写接收者
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            graphViewChanged += OnGraphViewChanged;

            GridBackground grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();
        }
        /// <summary>
        /// 根据叙事图数据生成画布中的视觉节点
        /// </summary>
        public void PopulateView(NarrativeGraphData graphData)
        {
            _graphData = graphData;
            //重建画布时 禁止删除回调修改真实数据
            _isPopulating = true;
            try
            {
                DeleteElements(graphElements.ToList());
            }
            finally
            {
                _isPopulating = false;
            }
            if (graphData == null) return;//叙事图数据为空 无法加载节点
            int index = 0;
            foreach (NarrativeNode nodeData in graphData.Nodes)
            {
                if (nodeData == null)
                {
                    continue;
                }
                NarrativeNodeView nodeView = NarrativeGraphViewFactory.CreateNodeView(nodeData);
                //每行排列三个节点
                int column = index % 3;
                int row = index / 3;
                //计算节点在画布中的位置
                float x = column * 300f;
                float y = row * 200f;
                //设置节点的位置和初始尺寸
                nodeView.SetPosition(new Rect(x, y, 240f, 150f));          
                AddElement(nodeView);
                index++;
            }
        }
        //获取当前端口允许连接的目标端口
        //只允许连接不同节点 方向相反 数据类型相同的端口
        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            List<Port> compatiblePorts = new List<Port>();
            ports.ForEach(port =>
            {
                //不允许端口连接自身
                if (port == startPort)
                {
                    return;
                }
                //不允许同一个节点内部连接
                if (port.node == startPort.node)
                {
                    return;
                }
                //必须是相反方向 input  output
                if (port.direction == startPort.direction)
                {
                    return;
                }
                //端口数据类型必须一致
                if (port.portType != startPort.portType)
                {
                    return;
                }
                compatiblePorts.Add(port);
            });
            return compatiblePorts;
        }
        /// <summary>
        /// 处理 GraphView 画布变化。
        /// 当前阶段只处理新建连线。
        /// </summary>
        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (_isPopulating||_graphData== null)
            {
                return change;
            }
            //处理删除的连线
            if (change.elementsToRemove != null)
            {
                foreach (GraphElement element in change.elementsToRemove)
                {
                    Edge edge = element as Edge;
                    if (edge == null || edge.output == null || edge.input == null)
                    {
                        continue;
                    }
                    NarrativeNodeView sourceView = edge.output.node as NarrativeNodeView;
                    NarrativeNodeView targetView = edge.input.node as NarrativeNodeView;
                    if (sourceView == null || targetView == null)
                    {
                        continue;
                    }
                    string fieldName = edge.output.userData as string;

                    if (string.IsNullOrWhiteSpace(fieldName))
                    {
                        Debug.LogWarning("输出端口没有配置数据字段。");
                        continue;
                    }
                    bool success = TryClearOutputTarget(
                        sourceView.NodeData,
                        fieldName, 
                        targetView.NodeData.NodeId);

                    if (success)
                    {
                        EditorUtility.SetDirty(_graphData);

                        Debug.Log($"连线数据已清除：{sourceView.NodeData.NodeId} -> "
                            + $"字段：{fieldName}");
                    }
                }
            }
            if (change.edgesToCreate == null)
            {
                return change;
            }

            foreach (Edge edge in change.edgesToCreate)
            {
                if (edge.output == null || edge.input == null)
                {
                    continue;
                }

                NarrativeNodeView sourceView = edge.output.node as NarrativeNodeView;
                NarrativeNodeView targetView = edge.input.node as NarrativeNodeView;

                if (sourceView == null || targetView == null)
                {
                    continue;
                }

                string fieldName = edge.output.userData as string;

                if (string.IsNullOrWhiteSpace(fieldName))
                {
                    Debug.LogWarning("输出端口没有配置数据字段。");
                    continue;
                }

                bool success = TrySetOutputTarget(sourceView.NodeData, fieldName, targetView.NodeData.NodeId);

                if (success)
                {
                    EditorUtility.SetDirty(_graphData);

                    Debug.Log($"连线数据已更新：{sourceView.NodeData.NodeId} -> "
                        + $"{targetView.NodeData.NodeId}，字段：{fieldName}");
                }
                else
                {
                    Debug.LogError($"无法更新连线数据，节点：{sourceView.NodeData.NodeId}，"
                        + $"字段：{fieldName}");
                }
            }

            return change;
        }
        /// <summary>
        /// 根据输出端口记录的字段名称，
        /// 将目标节点 ID 写入对应的叙事节点数据。
        /// </summary>
        private bool TrySetOutputTarget(NarrativeNode sourceNode, string fieldName, string targetNodeId)
        {
            switch (sourceNode)
            {
                case StartNode startNode:
                    if (fieldName == "NextNodeId")
                    {
                        startNode.NextNodeId = targetNodeId;
                        return true;
                    }
                    break;

                case DialogueNode dialogueNode:
                    if (fieldName == "NextNodeId")
                    {
                        dialogueNode.NextNodeId = targetNodeId;
                        return true;
                    }
                    break;

                case EventNode eventNode:
                    if (fieldName == "NextNodeId")
                    {
                        eventNode.NextNodeId = targetNodeId;
                        return true;
                    }
                    break;

                case ConditionNode conditionNode:
                    if (fieldName == "TrueNodeId")
                    {
                        conditionNode.TrueNodeId = targetNodeId;
                        return true;
                    }

                    if (fieldName == "FalseNodeId")
                    {
                        conditionNode.FalseNodeId = targetNodeId;
                        return true;
                    }
                    break;

                case JumpNode jumpNode:
                    if (fieldName == "TargetNodeId")
                    {
                        jumpNode.TargetNodeId = targetNodeId;
                        return true;
                    }
                    break;

                case ChoiceNode choiceNode:
                    const string prefix = "Options[";
                    const string suffix = "].NextNodeId";

                    if (fieldName.StartsWith(prefix) && fieldName.EndsWith(suffix))
                    {
                        int indexEnd = fieldName.IndexOf(']');

                        if (indexEnd < 0)
                        {
                            return false;
                        }

                        string indexText = fieldName.Substring(prefix.Length, indexEnd - prefix.Length);

                        if (!int.TryParse(indexText, out int index))
                        {
                            return false;
                        }

                        if (choiceNode.Options == null || index < 0 || index >= choiceNode.Options.Count || choiceNode.Options[index] == null)
                        {
                            return false;
                        }

                        choiceNode.Options[index].NextNodeId = targetNodeId;
                        return true;
                    }
                    break;
            }

            return false;
        }

        /// <summary>
        /// 仅当字段仍然指向指定目标节点时，才清空连接。
        /// </summary>
        private bool TryClearOutputTarget(NarrativeNode sourceNode, string fieldName, string targetNodeId)
        {
            switch (sourceNode)
            {
                case StartNode startNode:
                    if (fieldName == "NextNodeId" && startNode.NextNodeId == targetNodeId)
                    {
                        startNode.NextNodeId = string.Empty;
                        return true;
                    }
                    break;

                case DialogueNode dialogueNode:
                    if (fieldName == "NextNodeId" && dialogueNode.NextNodeId == targetNodeId)
                    {
                        dialogueNode.NextNodeId = string.Empty;
                        return true;
                    }
                    break;

                case EventNode eventNode:
                    if (fieldName == "NextNodeId" && eventNode.NextNodeId == targetNodeId)
                    {
                        eventNode.NextNodeId = string.Empty;
                        return true;
                    }
                    break;

                case ConditionNode conditionNode:
                    if (fieldName == "TrueNodeId" && conditionNode.TrueNodeId == targetNodeId)
                    {
                        conditionNode.TrueNodeId = string.Empty;
                        return true;
                    }

                    if (fieldName == "FalseNodeId" && conditionNode.FalseNodeId == targetNodeId)
                    {
                        conditionNode.FalseNodeId = string.Empty;
                        return true;
                    }
                    break;

                case JumpNode jumpNode:
                    if (fieldName == "TargetNodeId" && jumpNode.TargetNodeId == targetNodeId)
                    {
                        jumpNode.TargetNodeId = string.Empty;
                        return true;
                    }
                    break;

                case ChoiceNode choiceNode:
                    const string prefix = "Options[";
                    const string suffix = "].NextNodeId";

                    if (!fieldName.StartsWith(prefix) || !fieldName.EndsWith(suffix))
                    {
                        break;
                    }

                    int indexEnd = fieldName.IndexOf(']');

                    if (indexEnd < 0)
                    {
                        return false;
                    }

                    string indexText = fieldName.Substring(prefix.Length, indexEnd - prefix.Length);

                    if (!int.TryParse(indexText, out int index))
                    {
                        return false;
                    }

                    if (choiceNode.Options == null || index < 0 || index >= choiceNode.Options.Count || choiceNode.Options[index] == null)
                    {
                        return false;
                    }

                    ChoiceOptionData option = choiceNode.Options[index];

                    if (option.NextNodeId != targetNodeId)
                    {
                        return false;
                    }

                    option.NextNodeId = string.Empty;
                    return true;
            }

            return false;
        }
    }
}