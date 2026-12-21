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
        /// 初始化叙事图画布
        /// </summary>
        public NarrativeGraphView()
        {
            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);

            // Unity 6.3：AddManipulator 是 VisualElementExtensions 上的扩展方法，必须显式写接收者
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            GridBackground grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();
        }
        /// <summary>
        /// 根据叙事图数据生成画布中的视觉节点
        /// </summary>
        public void PopulateView(NarrativeGraphData graphData)
        {
            //清除画布中已有的节点和连线 避免重复加载
            DeleteElements(graphElements.ToList());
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
    }
}