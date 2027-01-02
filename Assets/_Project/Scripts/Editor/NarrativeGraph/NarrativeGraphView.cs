using System;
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
    public sealed class NarrativeGraphView : GraphView
    {
        /// <summary>
        ///当前画布正在编辑的叙事图数据
        /// </summary>
        private NarrativeGraphData _graphData;
        //是否正在重建画布 避免清理旧元素时修改真实数据
        private bool _isPopulating;
        //节点搜索菜单及待创建节点的画布坐标
        private NarrativeNodeSearchWindow _searchWindow;
        private Vector2 _pendingNodePosition;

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

            //右键画布时追加“创建叙事节点”菜单
            RegisterCallback<ContextualMenuPopulateEvent>(OnContextualMenuPopulate);

            GridBackground grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();
        }
        /// <summary>
        /// 根据叙事图数据重建画布中的节点、位置和连线。
        /// </summary>
        public void PopulateView(NarrativeGraphData graphData)
        {
            _graphData = graphData;

            // 整个重建过程都禁止画布回调修改真实数据
            _isPopulating = true;

            try
            {
                // 清理画布旧元素
                DeleteElements(graphElements.ToList());

                if (graphData == null || graphData.Nodes == null)
                {
                    return;
                }

                // 根据 NodeId 保存节点视图，供后续恢复连线使用
                Dictionary<string, NarrativeNodeView> nodeViews = new Dictionary<string, NarrativeNodeView>();

                int index = 0;

                foreach (NarrativeNode nodeData in graphData.Nodes)
                {
                    if (nodeData == null)
                    {
                        continue;
                    }

                    NarrativeNodeView nodeView = NarrativeGraphViewFactory.CreateNodeView(nodeData, graphData, this);

                    // 默认网格位置
                    int column = index % 3;
                    int row = index / 3;

                    Vector2 nodePosition = new Vector2(column * 300f, row * 200f);

                    // 优先读取已保存的位置
                    if (graphData.NodePositions != null)
                    {
                        NarrativeNodePositionData savedPosition = graphData.NodePositions.Find(item => item != null && item.NodeId == nodeData.NodeId);

                        if (savedPosition != null)
                        {
                            nodePosition = savedPosition.Position;
                        }
                    }

                    nodeView.SetPosition(new Rect(nodePosition, new Vector2(240f, 150f)));

                    AddElement(nodeView);

                    // 建立 NodeId -> NodeView 映射
                    if (!string.IsNullOrWhiteSpace(nodeData.NodeId))
                    {
                        nodeViews[nodeData.NodeId] = nodeView;
                    }

                    index++;
                }

                // 所有节点创建完成后，再恢复它们之间的连线
                RestoreEdges(graphData, nodeViews);
            }
            finally
            {
                _isPopulating = false;
            }
        }

        /// <summary>
        /// 按当前叙事图数据重建画布，用于节点结构（如 Choice 选项增删）变化后刷新视图。
        /// </summary>
        public void RebuildFromData()
        {
            if (_graphData == null)
            {
                return;
            }

            PopulateView(_graphData);
        }

        /// <summary>
        /// 根据 NodeId 定位并选中对应的节点。
        /// </summary>
        public bool FocusNodeById(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                return false;
            }

            // 在当前画布中查找对应的节点视图
            NarrativeNodeView targetView = graphElements
                .OfType<NarrativeNodeView>()
                .FirstOrDefault(view => view.NodeData != null && view.NodeData.NodeId == nodeId);

            if (targetView == null)
            {
                Debug.LogWarning($"定位节点失败：找不到节点 {nodeId}");
                return false;
            }

            // 清除之前的选中状态，选中目标节点，并自动调整画布视野
            ClearSelection();
            AddToSelection(targetView);
            FrameSelection();

            Debug.Log($"已定位到叙事节点：{nodeId}");
            return true;
        }

        /// <summary>
        /// 判断当前画布中是否存在可排布的节点视图。
        /// </summary>
        public bool HasNodes
        {
            get
            {
                return graphElements != null
                    && graphElements.OfType<NarrativeNodeView>().Any(view => view != null);
            }
        }

        /// <summary>
        /// 适应视图：按全部节点的包围盒居中缩放，使图约占视口的 80%。
        /// 只改变视图变换，不修改叙事图数据。
        /// </summary>
        public bool FrameAllNodes(float viewportFill = 0.8f)
        {
            if (graphElements == null)
            {
                return false;
            }

            List<NarrativeNodeView> nodeViews = graphElements
                .OfType<NarrativeNodeView>()
                .Where(view => view != null)
                .ToList();

            if (nodeViews.Count == 0)
            {
                return false;
            }

            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;

            foreach (NarrativeNodeView nodeView in nodeViews)
            {
                Vector2 position = nodeView.GetPosition().position;
                Vector2 size = GetNodeSize(nodeView);
                minX = Mathf.Min(minX, position.x);
                minY = Mathf.Min(minY, position.y);
                maxX = Mathf.Max(maxX, position.x + size.x);
                maxY = Mathf.Max(maxY, position.y + size.y);
            }

            Rect bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
            if (bounds.width < 1f || bounds.height < 1f)
            {
                return false;
            }

            // 优先使用画布自身布局尺寸；尚未完成布局时退回到世界包围盒
            Rect viewport = layout;
            if (viewport.width < 10f || viewport.height < 10f)
            {
                Rect world = worldBound;
                viewport = new Rect(0f, 0f, world.width, world.height);
            }

            if (viewport.width < 10f || viewport.height < 10f)
            {
                return false;
            }

            float fill = Mathf.Clamp(viewportFill, 0.1f, 0.95f);
            float scale = Mathf.Min(
                viewport.width * fill / bounds.width,
                viewport.height * fill / bounds.height);
            scale = Mathf.Clamp(scale, MinFrameScale, 1f);

            float offsetX = viewport.width * 0.5f - bounds.center.x * scale;
            float offsetY = viewport.height * 0.5f - bounds.center.y * scale;

            UpdateViewTransform(
                new Vector3(offsetX, offsetY, 0f),
                new Vector3(scale, scale, 1f));
            return true;
        }

        /// <summary>
        /// 延迟到布局完成后再执行适应视图，用于刚切换资产或刚排布完的场景。
        /// </summary>
        public void ScheduleFrameAll(float viewportFill = 0.8f)
        {
            if (panel == null)
            {
                return;
            }

            schedule.Execute(() => FrameAllNodes(viewportFill)).ExecuteLater(40);
        }

        /// <summary>
        /// 自动排布：按拓扑层级从左到右重新分配节点位置。
        /// 只修改内存中的资产并记录 Undo，不保存资产文件；写入磁盘由用户点击「保存叙事图」完成。
        /// </summary>
        public bool ApplyAutoLayout()
        {
            if (_graphData == null || _graphData.Nodes == null || _graphData.Nodes.Count == 0)
            {
                return false;
            }

            List<NarrativeNodeView> nodeViews = graphElements
                .OfType<NarrativeNodeView>()
                .Where(view => view != null && view.NodeData != null)
                .ToList();

            if (nodeViews.Count == 0)
            {
                return false;
            }

            Dictionary<string, NarrativeNodeView> viewByNodeId = new Dictionary<string, NarrativeNodeView>();
            foreach (NarrativeNodeView nodeView in nodeViews)
            {
                string nodeId = nodeView.NodeData.NodeId;
                if (!string.IsNullOrWhiteSpace(nodeId))
                {
                    viewByNodeId[nodeId] = nodeView;
                }
            }

            Dictionary<string, Vector2> plannedPositions = NarrativeGraphLayout.Plan(
                _graphData.Nodes,
                node => viewByNodeId.TryGetValue(node.NodeId, out NarrativeNodeView view)
                    ? GetNodeSize(view)
                    : Vector2.zero);

            if (plannedPositions.Count == 0)
            {
                return false;
            }

            Undo.RecordObject(_graphData, "Auto Layout Narrative Graph");

            if (_graphData.NodePositions == null)
            {
                _graphData.NodePositions = new List<NarrativeNodePositionData>();
            }

            int movedCount = 0;
            foreach (NarrativeNode node in _graphData.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.NodeId))
                {
                    continue;
                }

                if (!plannedPositions.TryGetValue(node.NodeId, out Vector2 position))
                {
                    continue;
                }

                if (viewByNodeId.TryGetValue(node.NodeId, out NarrativeNodeView view))
                {
                    Rect current = view.GetPosition();
                    view.SetPosition(new Rect(position, current.size));
                }

                NarrativeNodePositionData entry = _graphData.NodePositions
                    .Find(item => item != null && item.NodeId == node.NodeId);

                if (entry == null)
                {
                    entry = new NarrativeNodePositionData
                    {
                        NodeId = node.NodeId,
                        Position = position
                    };
                    _graphData.NodePositions.Add(entry);
                }
                else
                {
                    entry.Position = position;
                }

                movedCount++;
            }

            EditorUtility.SetDirty(_graphData);
            ScheduleFrameAll();
            Debug.Log($"[NarrativeGraph] 自动排布完成：{movedCount} 个节点（尚未写入资产，点击「保存叙事图」落盘；Ctrl+Z 可撤销）");
            return true;
        }

        /// <summary>适应视图允许的最小缩放，与画布缩放范围保持一致的保守下限。</summary>
        private const float MinFrameScale = 0.08f;

        /// <summary>
        /// 读取节点卡片的显示尺寸：优先布局实测值，未布局时退回位置矩形或默认值。
        /// </summary>
        private static Vector2 GetNodeSize(NarrativeNodeView nodeView)
        {
            Vector2 storedSize = nodeView.GetPosition().size;
            float width = nodeView.layout.width > 1f ? nodeView.layout.width : storedSize.x;
            float height = nodeView.layout.height > 1f ? nodeView.layout.height : storedSize.y;

            if (width <= 1f)
            {
                width = NarrativeGraphLayout.DefaultNodeWidth;
            }

            if (height <= 1f)
            {
                height = NarrativeGraphLayout.DefaultNodeHeight;
            }

            return new Vector2(width, height);
        }

        /// <summary>
        /// 根据节点类型和输出字段，获取目标节点 ID。
        /// </summary>
        private string GetOutputTargetId(NarrativeNode node, string fieldName)
        {
            switch (node)
            {
                case StartNode startNode:
                    if (fieldName == "NextNodeId")
                        return startNode.NextNodeId;
                    break;

                case DialogueNode dialogueNode:
                    if (fieldName == "NextNodeId")
                        return dialogueNode.NextNodeId;
                    break;

                case EventNode eventNode:
                    if (fieldName == "NextNodeId")
                        return eventNode.NextNodeId;
                    break;

                case ConditionNode conditionNode:
                    if (fieldName == "TrueNodeId")
                        return conditionNode.TrueNodeId;

                    if (fieldName == "FalseNodeId")
                        return conditionNode.FalseNodeId;
                    break;

                case JumpNode jumpNode:
                    if (fieldName == "TargetNodeId")
                        return jumpNode.TargetNodeId;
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
                        return null;

                    string indexText = fieldName.Substring(prefix.Length, indexEnd - prefix.Length);

                    if (!int.TryParse(indexText, out int index))
                        return null;

                    if (choiceNode.Options == null || index < 0 || index >= choiceNode.Options.Count || choiceNode.Options[index] == null)
                    {
                        return null;
                    }

                    return choiceNode.Options[index].NextNodeId;
            }

            return null;
        }
        /// <summary>
        /// 根据节点模型中的目标 ID 恢复 GraphView 连线。
        /// </summary>
        private void RestoreEdges(NarrativeGraphData graphData, Dictionary<string, NarrativeNodeView> nodeViews)
        {
            foreach (NarrativeNode sourceNode in graphData.Nodes)
            {
                if (sourceNode == null || string.IsNullOrWhiteSpace(sourceNode.NodeId))
                {
                    continue;
                }

                if (!nodeViews.TryGetValue(sourceNode.NodeId, out NarrativeNodeView sourceView))
                {
                    continue;
                }

                // 遍历当前节点的所有输出端口
                foreach (Port outputPort in sourceView.outputContainer.Children().OfType<Port>())
                {
                    string fieldName = outputPort.userData as string;

                    if (string.IsNullOrWhiteSpace(fieldName))
                    {
                        continue;
                    }

                    string targetNodeId = GetOutputTargetId(sourceNode, fieldName);

                    if (string.IsNullOrWhiteSpace(targetNodeId))
                    {
                        continue;
                    }

                    // 查找目标节点视图
                    if (!nodeViews.TryGetValue(targetNodeId, out NarrativeNodeView targetView))
                    {
                        Debug.LogWarning($"恢复连线失败：找不到目标节点 {targetNodeId}");
                        continue;
                    }

                    // 查找目标节点的输入端口
                    Port inputPort = targetView.inputContainer.Children().OfType<Port>().FirstOrDefault();

                    if (inputPort == null)
                    {
                        Debug.LogWarning($"恢复连线失败：目标节点没有输入端口 {targetNodeId}");
                        continue;
                    }

                    // 创建并添加视觉连线
                    Edge edge = outputPort.ConnectTo(inputPort);
                    AddElement(edge);
                }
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
            if (_isPopulating || _graphData == null)
            {
                return change;
            }
            //处理节点移动 保存节点的新位置
            if (change.movedElements != null)
            {
                foreach (GraphElement element in change.movedElements)
                {
                    NarrativeNodeView nodeView = element as NarrativeNodeView;
                    if (nodeView == null)
                    {
                        continue;
                    }
                    SaveNodePosition(nodeView);
                }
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

                    Undo.RecordObject(_graphData, "Delete Narrative Edge");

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
            // 处理节点删除
            if (change.elementsToRemove != null)
            {
                foreach (GraphElement element in change.elementsToRemove)
                {
                    NarrativeNodeView nodeView = element as NarrativeNodeView;

                    if (nodeView == null || nodeView.NodeData == null)
                    {
                        continue;
                    }

                    string nodeId = nodeView.NodeData.NodeId;

                    bool hasNode = _graphData.Nodes != null && _graphData.Nodes.Exists(item => item != null && item.NodeId == nodeId);
                    bool hasPosition = _graphData.NodePositions != null && _graphData.NodePositions.Exists(item => item != null && item.NodeId == nodeId);

                    if (!hasNode && !hasPosition)
                    {
                        continue;
                    }

                    Undo.RecordObject(_graphData, "Delete Narrative Node");
                    //清理其它节点指向当前节点的引用
                    foreach (NarrativeNode otherNode in _graphData.Nodes)
                    {
                        if (otherNode == null || otherNode.NodeId == nodeId)
                        {
                            continue;
                        }
                        if (ClearReferencesToNode(otherNode, nodeId))
                        {
                            Debug.Log($"已清理悬空连接：{otherNode.NodeId}->{nodeId}");
                        }
                    }
                    // 从业务数据中删除节点
                    if (_graphData.Nodes != null)
                    {
                        _graphData.Nodes.RemoveAll(item => item != null && item.NodeId == nodeId);
                    }

                    // 从布局数据中删除节点位置
                    if (_graphData.NodePositions != null)
                    {
                        _graphData.NodePositions.RemoveAll(item => item != null && item.NodeId == nodeId);
                    }

                    EditorUtility.SetDirty(_graphData);

                    Debug.Log($"节点数据及位置已删除：{nodeId}");
                }
            }
            //节点或连线变化后刷新各节点摘要（Next / Target 等字段可能已改变）
            RefreshNodeSummaries();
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
                Undo.RecordObject(_graphData, "Create Narrative Edge");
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

            RefreshNodeSummaries();
            return change;
        }

        /// <summary>
        /// 右键画布时添加创建叙事节点菜单项。
        /// </summary>
        private void OnContextualMenuPopulate(ContextualMenuPopulateEvent evt)
        {
            if (_graphData == null)
            {
                return;
            }

            // 右键位置换算为画布内容坐标，避免缩放和平移影响落点
            Vector2 graphPosition = contentViewContainer.WorldToLocal(evt.mousePosition);
            Vector2 windowPosition = new Vector2(evt.mousePosition.x, evt.mousePosition.y);

            evt.menu.AppendAction("创建叙事节点", _ => OpenNodeSearchWindow(graphPosition, windowPosition));
            if (HasNodes)
            {
                evt.menu.AppendSeparator();
                evt.menu.AppendAction("适应视图（Frame All）", _ => FrameAllNodes());
            }
        }

        /// <summary>
        /// 记录节点落点并打开节点类型搜索菜单。
        /// </summary>
        private void OpenNodeSearchWindow(Vector2 graphPosition, Vector2 windowPosition)
        {
            _pendingNodePosition = graphPosition;
            if (_searchWindow == null)
            {
                _searchWindow = ScriptableObject.CreateInstance<NarrativeNodeSearchWindow>();
                _searchWindow.Initialize(CreateNodeFromSearch);
            }

            SearchWindow.Open(new SearchWindowContext(windowPosition), _searchWindow);
        }

        /// <summary>
        /// 搜索菜单选定节点类型后创建节点。
        /// </summary>
        private void CreateNodeFromSearch(Type nodeType)
        {
            CreateNode(nodeType, _pendingNodePosition);
        }

        /// <summary>
        /// 在指定画布坐标创建叙事节点，并同步写入资产数据。
        /// </summary>
        private void CreateNode(Type nodeType, Vector2 position)
        {
            if (_graphData == null || nodeType == null || !typeof(NarrativeNode).IsAssignableFrom(nodeType))
            {
                return;
            }

            if (nodeType == typeof(StartNode) && _graphData.Nodes != null && _graphData.Nodes.Exists(item => item is StartNode))
            {
                Debug.LogWarning("[NarrativeGraph] 叙事图只能有一个 StartNode。");
                return;
            }

            Undo.RecordObject(_graphData, "Create Narrative Node");

            NarrativeNode node = (NarrativeNode)Activator.CreateInstance(nodeType);
            node.NodeId = GenerateUniqueNodeId(nodeType);

            // 新建 Choice 节点时自带一个空选项，保证节点创建后即可直接编辑和连线
            if (node is ChoiceNode newChoiceNode)
            {
                if (newChoiceNode.Options == null)
                {
                    newChoiceNode.Options = new List<ChoiceOptionData>();
                }

                newChoiceNode.Options.Add(new ChoiceOptionData
                {
                    OptionId = "option_1",
                    DisplayText = string.Empty,
                    NextNodeId = string.Empty
                });
            }

            if (_graphData.Nodes == null)
            {
                _graphData.Nodes = new List<NarrativeNode>();
            }
            _graphData.Nodes.Add(node);

            if (_graphData.NodePositions == null)
            {
                _graphData.NodePositions = new List<NarrativeNodePositionData>();
            }
            _graphData.NodePositions.Add(new NarrativeNodePositionData
            {
                NodeId = node.NodeId,
                Position = position
            });

            NarrativeNodeView nodeView = NarrativeGraphViewFactory.CreateNodeView(node, _graphData, this);
            nodeView.SetPosition(new Rect(position, new Vector2(240f, 150f)));
            AddElement(nodeView);

            EditorUtility.SetDirty(_graphData);
            Debug.Log($"[NarrativeGraph] 已创建节点：{node.NodeId} ({nodeType.Name})");
        }

        /// <summary>
        /// 按节点类型生成不与现有节点或位置冲突的稳定 NodeId。
        /// </summary>
        private string GenerateUniqueNodeId(Type nodeType)
        {
            string prefix;
            if (nodeType == typeof(StartNode))
                prefix = "start";
            else if (nodeType == typeof(DialogueNode))
                prefix = "dialogue";
            else if (nodeType == typeof(ChoiceNode))
                prefix = "choice";
            else if (nodeType == typeof(ConditionNode))
                prefix = "condition";
            else if (nodeType == typeof(EventNode))
                prefix = "event";
            else if (nodeType == typeof(JumpNode))
                prefix = "jump";
            else if (nodeType == typeof(EndNode))
                prefix = "end";
            else
                prefix = "node";

            int suffix = 1;
            while (true)
            {
                string candidate = $"{prefix}_{suffix}";
                bool existsInNodes = _graphData.Nodes != null
                    && _graphData.Nodes.Exists(item => item != null && item.NodeId == candidate);
                bool existsInPositions = _graphData.NodePositions != null
                    && _graphData.NodePositions.Exists(item => item != null && item.NodeId == candidate);

                if (!existsInNodes && !existsInPositions)
                {
                    return candidate;
                }

                suffix++;
            }
        }

        /// <summary>
        /// 刷新画布中所有节点视图的摘要文本。
        /// </summary>
        private void RefreshNodeSummaries()
        {
            foreach (NarrativeNodeView nodeView in graphElements.OfType<NarrativeNodeView>())
            {
                nodeView.RefreshSummary();
            }
        }

        /// <summary>
        /// 保存节点在 GraphView 中的位置。
        /// </summary>
        private void SaveNodePosition(NarrativeNodeView nodeView)
        {
            if (_graphData == null || nodeView == null || nodeView.NodeData == null)
            {
                return;
            }

            string nodeId = nodeView.NodeData.NodeId;
            Vector2 position = nodeView.GetPosition().position;

            // 确保位置列表已经初始化
            if (_graphData.NodePositions == null)
            {
                _graphData.NodePositions = new List<NarrativeNodePositionData>();
            }

            // 根据稳定 NodeId 查找已有的位置记录
            NarrativeNodePositionData positionData = _graphData.NodePositions.Find(item => item != null && item.NodeId == nodeId);

            // 记录 Undo，允许撤销节点位置修改
            Undo.RecordObject(_graphData, "Move Narrative Node");

            if (positionData == null)
            {
                // 第一次移动该节点，创建位置记录
                positionData = new NarrativeNodePositionData { NodeId = nodeId, Position = position };
                _graphData.NodePositions.Add(positionData);
            }
            else
            {
                // 已有记录，直接更新位置
                positionData.Position = position;
            }

            EditorUtility.SetDirty(_graphData);

            Debug.Log($"节点位置已保存：{nodeId} -> {position}");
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
        /// 清理指定节点中指向目标节点的所有连接引用。
        /// </summary>
        private bool ClearReferencesToNode(NarrativeNode sourceNode, string targetNodeId)
        {
            bool changed = false;

            switch (sourceNode)
            {
                case StartNode startNode:
                    if (startNode.NextNodeId == targetNodeId)
                    {
                        startNode.NextNodeId = string.Empty;
                        changed = true;
                    }
                    break;

                case DialogueNode dialogueNode:
                    if (dialogueNode.NextNodeId == targetNodeId)
                    {
                        dialogueNode.NextNodeId = string.Empty;
                        changed = true;
                    }
                    break;

                case EventNode eventNode:
                    if (eventNode.NextNodeId == targetNodeId)
                    {
                        eventNode.NextNodeId = string.Empty;
                        changed = true;
                    }
                    break;

                case ConditionNode conditionNode:
                    if (conditionNode.TrueNodeId == targetNodeId)
                    {
                        conditionNode.TrueNodeId = string.Empty;
                        changed = true;
                    }

                    if (conditionNode.FalseNodeId == targetNodeId)
                    {
                        conditionNode.FalseNodeId = string.Empty;
                        changed = true;
                    }
                    break;

                case JumpNode jumpNode:
                    if (jumpNode.TargetNodeId == targetNodeId)
                    {
                        jumpNode.TargetNodeId = string.Empty;
                        changed = true;
                    }
                    break;

                case ChoiceNode choiceNode:
                    if (choiceNode.Options == null)
                    {
                        break;
                    }

                    foreach (ChoiceOptionData option in choiceNode.Options)
                    {
                        if (option == null)
                        {
                            continue;
                        }

                        if (option.NextNodeId == targetNodeId)
                        {
                            option.NextNodeId = string.Empty;
                            changed = true;
                        }
                    }
                    break;
            }

            return changed;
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