using System;
using System.Collections.Generic;
using NarrativeEchoes.Narrative;
using UnityEngine;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 叙事图自动排布：按拓扑深度从左到右分层，同层节点纵向错开并居中。
    /// 纯计算，不修改 NarrativeGraphData，也不读写资产文件，便于单独测试。
    /// </summary>
    public static class NarrativeGraphLayout
    {
        /// <summary>相邻两层之间的默认水平间距（像素）。</summary>
        public const float HorizontalGap = 88f;

        /// <summary>同层相邻节点之间的默认纵向间距（像素）。</summary>
        public const float VerticalGap = 40f;

        /// <summary>无法取得实测尺寸时使用的节点默认宽度。</summary>
        public const float DefaultNodeWidth = 300f;

        /// <summary>无法取得实测尺寸时使用的节点默认高度。</summary>
        public const float DefaultNodeHeight = 160f;

        /// <summary>
        /// 计算所有节点的目标左上角位置。
        /// sizeProvider 返回节点卡片的显示宽高，返回非法值时回退默认尺寸。
        /// </summary>
        public static Dictionary<string, Vector2> Plan(
            IList<NarrativeNode> nodes,
            Func<NarrativeNode, Vector2> sizeProvider = null,
            float horizontalGap = HorizontalGap,
            float verticalGap = VerticalGap)
        {
            Dictionary<string, Vector2> result = new Dictionary<string, Vector2>();
            if (nodes == null || nodes.Count == 0)
            {
                return result;
            }

            // 过滤空节点与重复 NodeId，保证后续下标运算稳定
            List<NarrativeNode> validNodes = new List<NarrativeNode>();
            Dictionary<string, int> indexById = new Dictionary<string, int>();
            for (int i = 0; i < nodes.Count; i++)
            {
                NarrativeNode node = nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.NodeId) || indexById.ContainsKey(node.NodeId))
                {
                    continue;
                }

                indexById[node.NodeId] = validNodes.Count;
                validNodes.Add(node);
            }

            int count = validNodes.Count;
            if (count == 0)
            {
                return result;
            }

            // 构建邻接表：只统计指向已存在节点的连线，并去重、忽略自环
            List<int>[] outgoing = new List<int>[count];
            List<int>[] incoming = new List<int>[count];
            for (int i = 0; i < count; i++)
            {
                outgoing[i] = new List<int>();
                incoming[i] = new List<int>();
            }

            for (int i = 0; i < count; i++)
            {
                List<string> targetIds = GetTargetIds(validNodes[i]);
                for (int t = 0; t < targetIds.Count; t++)
                {
                    if (!indexById.TryGetValue(targetIds[t], out int target) || target == i)
                    {
                        continue;
                    }

                    if (!outgoing[i].Contains(target))
                    {
                        outgoing[i].Add(target);
                        incoming[target].Add(i);
                    }
                }
            }

            int[] depth = ComputeDepth(validNodes, incoming, outgoing);
            List<List<int>> layers = GroupByDepth(depth);
            OrderLayers(layers, depth, incoming);

            // 节点尺寸：优先实测，无法取得时使用默认宽高
            Vector2[] sizes = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 size = sizeProvider != null ? sizeProvider(validNodes[i]) : Vector2.zero;
                if (size.x <= 1f)
                {
                    size.x = DefaultNodeWidth;
                }

                if (size.y <= 1f)
                {
                    size.y = DefaultNodeHeight;
                }

                sizes[i] = size;
            }

            float gapX = Mathf.Max(0f, horizontalGap);
            float gapY = Mathf.Max(0f, verticalGap);

            // 每层取最大节点宽度作为列宽，再依次排开
            float[] columnWidths = new float[layers.Count];
            float[] columnLefts = new float[layers.Count];
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                float maxWidth = 0f;
                foreach (int nodeIndex in layers[layerIndex])
                {
                    maxWidth = Mathf.Max(maxWidth, sizes[nodeIndex].x);
                }

                columnWidths[layerIndex] = maxWidth;
                columnLefts[layerIndex] = layerIndex == 0
                    ? 0f
                    : columnLefts[layerIndex - 1] + columnWidths[layerIndex - 1] + gapX;
            }

            // 以最高的一层为基准，其余层在纵向居中，减少连线交叉后的视觉倾斜
            float[] layerHeights = new float[layers.Count];
            float maxLayerHeight = 0f;
            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                List<int> layer = layers[layerIndex];
                float height = 0f;
                for (int k = 0; k < layer.Count; k++)
                {
                    height += sizes[layer[k]].y;
                    if (k > 0)
                    {
                        height += gapY;
                    }
                }

                layerHeights[layerIndex] = height;
                maxLayerHeight = Mathf.Max(maxLayerHeight, height);
            }

            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                List<int> layer = layers[layerIndex];
                float y = (maxLayerHeight - layerHeights[layerIndex]) * 0.5f;

                for (int k = 0; k < layer.Count; k++)
                {
                    int nodeIndex = layer[k];
                    float x = columnLefts[layerIndex] + (columnWidths[layerIndex] - sizes[nodeIndex].x) * 0.5f;
                    result[validNodes[nodeIndex].NodeId] = new Vector2(Mathf.Round(x), Mathf.Round(y));
                    y += sizes[nodeIndex].y + gapY;
                }
            }

            return result;
        }

        /// <summary>
        /// 收集一个节点全部输出字段指向的目标节点 ID（不判断目标是否存在）。
        /// </summary>
        public static List<string> GetTargetIds(NarrativeNode node)
        {
            List<string> targetIds = new List<string>();
            switch (node)
            {
                case StartNode startNode:
                    AddIfValid(targetIds, startNode.NextNodeId);
                    break;
                case DialogueNode dialogueNode:
                    AddIfValid(targetIds, dialogueNode.NextNodeId);
                    break;
                case ConditionNode conditionNode:
                    AddIfValid(targetIds, conditionNode.TrueNodeId);
                    AddIfValid(targetIds, conditionNode.FalseNodeId);
                    break;
                case EventNode eventNode:
                    AddIfValid(targetIds, eventNode.NextNodeId);
                    break;
                case JumpNode jumpNode:
                    AddIfValid(targetIds, jumpNode.TargetNodeId);
                    break;
                case ChoiceNode choiceNode:
                    if (choiceNode.Options != null)
                    {
                        foreach (ChoiceOptionData option in choiceNode.Options)
                        {
                            if (option != null)
                            {
                                AddIfValid(targetIds, option.NextNodeId);
                            }
                        }
                    }
                    break;
            }

            return targetIds;
        }

        private static void AddIfValid(List<string> targetIds, string nodeId)
        {
            if (!string.IsNullOrWhiteSpace(nodeId) && !targetIds.Contains(nodeId))
            {
                targetIds.Add(nodeId);
            }
        }

        /// <summary>
        /// 以入度为 0 的节点为起点做多源 BFS，按最短层级分层；
        /// 回边（如 Jump 跳回上游）因目标已有层级而被忽略，不会死循环。
        /// </summary>
        private static int[] ComputeDepth(
            List<NarrativeNode> nodes,
            List<int>[] incoming,
            List<int>[] outgoing)
        {
            int count = nodes.Count;
            int[] depth = new int[count];
            for (int i = 0; i < count; i++)
            {
                depth[i] = -1;
            }

            Queue<int> queue = new Queue<int>();
            for (int i = 0; i < count; i++)
            {
                if (incoming[i].Count == 0)
                {
                    depth[i] = 0;
                    queue.Enqueue(i);
                }
            }

            // 整张图都在环里时没有入度 0 的节点，退化为从 StartNode 或第一个节点开始
            if (queue.Count == 0)
            {
                int root = 0;
                for (int i = 0; i < count; i++)
                {
                    if (nodes[i] is StartNode)
                    {
                        root = i;
                        break;
                    }
                }

                depth[root] = 0;
                queue.Enqueue(root);
            }

            RunBfs(queue, outgoing, depth);

            // 与起点完全不连通的孤立环：逐个补充起点，保证每个节点都有层级
            for (int i = 0; i < count; i++)
            {
                if (depth[i] >= 0)
                {
                    continue;
                }

                depth[i] = 0;
                queue.Enqueue(i);
                RunBfs(queue, outgoing, depth);
            }

            return depth;
        }

        private static void RunBfs(Queue<int> queue, List<int>[] outgoing, int[] depth)
        {
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                List<int> nextNodes = outgoing[current];
                for (int i = 0; i < nextNodes.Count; i++)
                {
                    int next = nextNodes[i];
                    if (depth[next] >= 0)
                    {
                        continue;
                    }

                    depth[next] = depth[current] + 1;
                    queue.Enqueue(next);
                }
            }
        }

        private static List<List<int>> GroupByDepth(int[] depth)
        {
            int maxDepth = 0;
            for (int i = 0; i < depth.Length; i++)
            {
                if (depth[i] > maxDepth)
                {
                    maxDepth = depth[i];
                }
            }

            List<List<int>> layers = new List<List<int>>();
            for (int d = 0; d <= maxDepth; d++)
            {
                layers.Add(new List<int>());
            }

            for (int i = 0; i < depth.Length; i++)
            {
                layers[depth[i]].Add(i);
            }

            return layers;
        }

        /// <summary>
        /// 同层节点按上一层前驱的平均次序排序，减少连线交叉；无合适前驱的排在后面。
        /// </summary>
        private static void OrderLayers(List<List<int>> layers, int[] depth, List<int>[] incoming)
        {
            int[] orderInParentLayer = new int[depth.Length];
            float[] keys = new float[depth.Length];

            for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
            {
                List<int> layer = layers[layerIndex];
                if (layerIndex > 0)
                {
                    for (int k = 0; k < layer.Count; k++)
                    {
                        int nodeIndex = layer[k];
                        float sum = 0f;
                        int related = 0;
                        foreach (int predecessor in incoming[nodeIndex])
                        {
                            if (depth[predecessor] == layerIndex - 1)
                            {
                                sum += orderInParentLayer[predecessor];
                                related++;
                            }
                        }

                        keys[nodeIndex] = related > 0 ? sum / related : float.MaxValue;
                    }

                    layer.Sort((left, right) =>
                    {
                        int compare = keys[left].CompareTo(keys[right]);
                        return compare != 0 ? compare : left.CompareTo(right);
                    });
                }

                for (int k = 0; k < layer.Count; k++)
                {
                    orderInParentLayer[layer[k]] = k;
                }
            }
        }
    }
}
