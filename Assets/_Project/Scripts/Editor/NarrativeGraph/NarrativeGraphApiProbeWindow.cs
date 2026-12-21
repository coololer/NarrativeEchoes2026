using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 验证 Unity 6.3 GraphView 基础 API 是否可用。
    /// </summary>
    public sealed class NarrativeGraphApiProbeWindow : EditorWindow
    {
        /// <summary>
        /// 打开 GraphView API 测试窗口。
        /// </summary>
        [MenuItem("Tools/Narrative Echoes/GraphView API Probe")]
        private static void Open()
        {
            GetWindow<NarrativeGraphApiProbeWindow>("GraphView API Probe");
        }

        private void CreateGUI()
        {
            rootVisualElement.Clear();

            ProbeGraphView graphView = new ProbeGraphView();
            graphView.style.flexGrow = 1f;

            rootVisualElement.Add(graphView);
            graphView.BuildTestGraph();
        }
    }

    /// <summary>
    /// 用于验证节点、端口和连线的最小画布。
    /// </summary>
    internal sealed class ProbeGraphView : GraphView
    {
        public ProbeGraphView()
        {
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

            // Unity 6.3：AddManipulator 是 VisualElementExtensions 上的扩展方法，必须显式写接收者
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            GridBackground grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();
            graphViewChanged += OnGraphViewChanged;
        }

        /// <summary>
        /// 创建两个测试节点，并连接它们的端口。
        /// </summary>
        public void BuildTestGraph()
        {
            // 创建节点 A，先添加一个 Output 端口。
            Node firstNode = CreateTestNode(
                "Test Node A", 
                Direction.Output, 
                new Vector2(100f, 100f));

            // 给节点 A 再添加一个 Input 端口。
            Port firstInput = firstNode.InstantiatePort(
                Orientation.Horizontal, 
                Direction.Input, 
                Port.Capacity.Multi, 
                typeof(float));

            firstInput.portName = "Input A";
            firstNode.inputContainer.Add(firstInput);

            firstNode.RefreshPorts();
            firstNode.RefreshExpandedState();

            // 创建节点 B，添加一个 Input 端口。
            Node secondNode = CreateTestNode("Test Node B", Direction.Input, new Vector2(450f, 100f));

            AddElement(firstNode);
            AddElement(secondNode);

            Debug.Log("[GraphView预研] 测试节点创建完成：A 有 Input 和 Output，B 有 Input。");
        }

        private Node CreateTestNode(string nodeTitle, Direction direction, Vector2 position)
        {
            Node node = new Node { title = nodeTitle };

            Port port = node.InstantiatePort(Orientation.Horizontal, direction, Port.Capacity.Multi, typeof(float));
            port.portName = direction == Direction.Input ? "Input" : "Output";

            if (direction == Direction.Input)
            {
                node.inputContainer.Add(port);
            }
            else
            {
                node.outputContainer.Add(port);
            }

            node.RefreshPorts();
            node.RefreshExpandedState();
            node.SetPosition(new Rect(position, new Vector2(220f, 150f)));

            return node;
        }
        //验证用户创建连线时的回调
        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (change.edgesToCreate != null)
            {
                foreach (Edge edge in change.edgesToCreate)
                {
                    Debug.Log($"创建连线：{edge.output.portName}");
                }
            }
            if (change.elementsToRemove != null)
            {
                Debug.Log($"删除元素数量：{change.elementsToRemove.Count}");
            }
            return change;
        }
        //限制连线只能连接不同节点 方向相反且类型相同的端口
        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            List<Port> compatiblePorts = new List<Port>();
            ports.ForEach(port =>
            {
                if (port == startPort)
                {
                    return;
                }
                if (port.node == startPort.node)
                {
                    return;
                }
                if (port.direction == startPort.direction)
                {
                    return;
                }
                if (port.portType != startPort.portType)
                {
                    return;
                }
                compatiblePorts.Add(port);
            });
            return compatiblePorts;
        }
    }
}