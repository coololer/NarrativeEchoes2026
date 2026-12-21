using UnityEngine;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    //负责创建叙事节点的输入与输出端口
    public static class NarrativePortView
    {
        public static Port CreatePort(
            NarrativeNodeView nodeView,
            Direction direction,
            string portName,
            string fieldName)
        {
            Port port = nodeView.InstantiatePort(
                Orientation.Horizontal,
                direction,
                Port.Capacity.Single,
                typeof(bool));
            port.portName = portName;
            port.userData = fieldName;
            return port;
        }
    }
}
