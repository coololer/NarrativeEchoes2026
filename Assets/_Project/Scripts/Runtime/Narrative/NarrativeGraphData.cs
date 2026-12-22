using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 保存一份完整的叙事图的静态配置
    /// </summary>
    [CreateAssetMenu(
        fileName = "NarrativeGraph",
        menuName = "NarrativeEchoes/NEData/Narrative Graph")]
    public class NarrativeGraphData : ScriptableObject
    {
        //叙事图的稳定ID
        public string NarrativeId;
        //叙事图的入口节点ID
        public string StartNodeId;
        //保存整个图的全部节点
        [SerializeReference]
        public List<NarrativeNode> Nodes = new List<NarrativeNode>();
        //保存叙事节点在graphView的布局位置

        public List<NarrativeNodePositionData> NodePositions = new List<NarrativeNodePositionData>();
        /// <summary>
        /// 根据稳定节点 ID 查找节点。
        /// </summary>
        public bool TryGetNode(string nodeId, out NarrativeNode node)
        {
            node = null;

            if (string.IsNullOrWhiteSpace(nodeId) || Nodes == null)
            {
                return false;
            }

            for (int i = 0; i < Nodes.Count; i++)
            {
                NarrativeNode candidate = Nodes[i];

                if (candidate == null || candidate.NodeId != nodeId)
                {
                    continue;
                }

                node = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// 检查叙事图配置，并返回发现的错误信息。
        /// </summary>
        public List<string> ValidateConfiguration()
        {
            List<string> errors = new List<string>();

            if (string.IsNullOrWhiteSpace(NarrativeId))
            {
                errors.Add("NarrativeId 不能为空。");
            }

            if (Nodes == null || Nodes.Count == 0)
            {
                errors.Add("Nodes 不能为空，至少需要一个节点。");
                return errors;
            }

            HashSet<string> nodeIds = new HashSet<string>();
            int startNodeCount = 0;

            for (int i = 0; i < Nodes.Count; i++)
            {
                NarrativeNode node = Nodes[i];

                if (node == null)
                {
                    errors.Add($"Nodes[{i}] 节点为空。");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(node.NodeId))
                {
                    errors.Add($"Nodes[{i}] 的 NodeId 不能为空。");
                }
                else if (!nodeIds.Add(node.NodeId))
                {
                    errors.Add($"NodeId 重复：{node.NodeId}");
                }

                if (node is StartNode)
                {
                    startNodeCount++;
                }
            }

            if (startNodeCount != 1)
            {
                errors.Add($"叙事图必须且只能有一个 StartNode，当前数量：{startNodeCount}。");
            }

            if (string.IsNullOrWhiteSpace(StartNodeId))
            {
                errors.Add("StartNodeId 不能为空。");
            }
            else if (!TryGetNode(StartNodeId, out NarrativeNode startNode) || !(startNode is StartNode))
            {
                errors.Add("StartNodeId 必须指向一个有效的 StartNode。");
            }

            return errors;
        }
    }
}
