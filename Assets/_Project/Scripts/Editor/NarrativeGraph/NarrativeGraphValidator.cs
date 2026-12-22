using System.Collections.Generic;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 负责检查叙事图结构，并生成错误和警告。
    /// </summary>
    public static class NarrativeGraphValidator
    {
        public enum Severity
        {
            Error,
            Warning
        }

        /// <summary>
        /// 单条校验结果。
        /// </summary>
        public sealed class Issue
        {
            public Severity Level { get; }
            public string NodeId { get; }
            public string Message { get; }

            public Issue(Severity level, string nodeId, string message)
            {
                Level = level;
                NodeId = nodeId;
                Message = message;
            }
        }

        /// <summary>
        /// 校验叙事图。
        /// </summary>
        public static List<Issue> Validate(NarrativeGraphData graphData)
        {
            List<Issue> issues = new List<Issue>();

            if (graphData == null)
            {
                issues.Add(new Issue(Severity.Error, null, "当前没有可校验的叙事图。"));
                return issues;
            }

            // 复用 Runtime 已有的基础配置校验
            List<string> configurationErrors = graphData.ValidateConfiguration();

            foreach (string error in configurationErrors)
            {
                issues.Add(new Issue(Severity.Error, null, error));
            }

            if (graphData.Nodes == null)
            {
                return issues;
            }

            // 建立有效节点 ID 集合，供连接引用检查使用
            HashSet<string> nodeIds = new HashSet<string>();

            foreach (NarrativeNode node in graphData.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.NodeId))
                {
                    continue;
                }

                nodeIds.Add(node.NodeId);
            }

            // 检查每种节点的连接目标
            foreach (NarrativeNode node in graphData.Nodes)
            {
                if (node == null)
                {
                    continue;
                }

                ValidateNode(node, nodeIds, issues);
            }
            //检查是否存在从Start无法到达的节点
            ValidateReachability(graphData,issues);
            return issues;
        }

        /// <summary>
        /// 根据节点类型检查其连接目标。
        /// </summary>
        private static void ValidateNode(NarrativeNode node, HashSet<string> nodeIds, List<Issue> issues)
        {
            switch (node)
            {
                case StartNode startNode:
                    ValidateTarget(issues, node.NodeId, "Start.NextNodeId", startNode.NextNodeId, nodeIds);
                    break;

                case DialogueNode dialogueNode:
                    ValidateTarget(issues, node.NodeId, "Dialogue.NextNodeId", dialogueNode.NextNodeId, nodeIds);
                    break;

                case ChoiceNode choiceNode:
                    ValidateChoice(choiceNode, nodeIds, issues);
                    break;

                case ConditionNode conditionNode:
                    if (conditionNode.Condition == null)
                    {
                        AddError(issues, node.NodeId, "Condition 节点没有配置判断条件。");
                    }

                    ValidateTarget(issues, node.NodeId, "Condition.TrueNodeId", conditionNode.TrueNodeId, nodeIds);
                    ValidateTarget(issues, node.NodeId, "Condition.FalseNodeId", conditionNode.FalseNodeId, nodeIds);
                    break;

                case EventNode eventNode:
                    ValidateTarget(issues, node.NodeId, "Event.NextNodeId", eventNode.NextNodeId, nodeIds);
                    break;

                case JumpNode jumpNode:
                    ValidateTarget(issues, node.NodeId, "Jump.TargetNodeId", jumpNode.TargetNodeId, nodeIds);
                    break;

                case EndNode:
                    // End 节点没有输出目标
                    break;
            }
        }

        /// <summary>
        /// 检查 Choice 节点的所有选项。
        /// </summary>
        private static void ValidateChoice(ChoiceNode choiceNode, HashSet<string> nodeIds, List<Issue> issues)
        {
            if (choiceNode.Options == null || choiceNode.Options.Count == 0)
            {
                AddError(issues, choiceNode.NodeId, "Choice 节点没有可用选项。");
                return;
            }

            for (int i = 0; i < choiceNode.Options.Count; i++)
            {
                ChoiceOptionData option = choiceNode.Options[i];

                if (option == null)
                {
                    AddError(issues, choiceNode.NodeId, $"Choice 的第 {i + 1} 个选项为空。");
                    continue;
                }

                ValidateTarget(issues, choiceNode.NodeId, $"Choice 选项 [{i + 1}] ({option.OptionId})", option.NextNodeId, nodeIds);
            }
        }

        /// <summary>
        /// 检查连接目标是否存在。
        /// </summary>
        private static void ValidateTarget(List<Issue> issues, string sourceNodeId, string fieldName, string targetNodeId, HashSet<string> nodeIds)
        {
            if (string.IsNullOrWhiteSpace(targetNodeId))
            {
                AddError(issues, sourceNodeId, $"{fieldName} 没有配置目标节点。");
                return;
            }

            if (!nodeIds.Contains(targetNodeId))
            {
                AddError(issues, sourceNodeId, $"{fieldName} 指向不存在的节点：{targetNodeId}。");
            }
        }
        private static void ValidateReachability(NarrativeGraphData graphData, List<Issue> issues)
        {
            if (graphData.Nodes == null)
                return;

            Dictionary<string, NarrativeNode> nodeLookup = new Dictionary<string, NarrativeNode>();

            foreach (NarrativeNode node in graphData.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.NodeId))
                    continue;

                // 重复 ID 已由 ValidateConfiguration 报错。
                // 这里保留第一个节点，避免 Dictionary 重复键异常。
                if (!nodeLookup.ContainsKey(node.NodeId))
                    nodeLookup.Add(node.NodeId, node);
            }

            // 必须存在有效的 Start 节点才能进行遍历
            if (!nodeLookup.TryGetValue(graphData.StartNodeId, out NarrativeNode startNode) || !(startNode is StartNode))
            {
                return;
            }

            Queue<string> pending = new Queue<string>();
            HashSet<string> visited = new HashSet<string>();

            pending.Enqueue(startNode.NodeId);

            while (pending.Count > 0)
            {
                string currentId = pending.Dequeue();

                if (!visited.Add(currentId))
                    continue;

                if (!nodeLookup.TryGetValue(currentId, out NarrativeNode currentNode))
                    continue;

                EnqueueTargets(currentNode, nodeLookup, pending);
            }

            // 找出没有被访问到的节点
            HashSet<string> reported = new HashSet<string>();

            foreach (NarrativeNode node in graphData.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.NodeId))
                    continue;

                if (visited.Contains(node.NodeId))
                    continue;

                if (!reported.Add(node.NodeId))
                    continue;

                issues.Add(new Issue(Severity.Warning, node.NodeId, "节点无法从 Start 到达，可能是孤立节点或断开的分支。"));
            }
        }

        private static void EnqueueTargets(NarrativeNode node, Dictionary<string, NarrativeNode> nodeLookup, Queue<string> pending)
        {
            switch (node)
            {
                case StartNode startNode:
                    EnqueueTarget(startNode.NextNodeId, nodeLookup, pending);
                    break;

                case DialogueNode dialogueNode:
                    EnqueueTarget(dialogueNode.NextNodeId, nodeLookup, pending);
                    break;

                case ChoiceNode choiceNode:
                    if (choiceNode.Options == null)
                        break;

                    foreach (ChoiceOptionData option in choiceNode.Options)
                    {
                        if (option == null)
                            continue;

                        EnqueueTarget(option.NextNodeId, nodeLookup, pending);
                    }
                    break;

                case ConditionNode conditionNode:
                    EnqueueTarget(conditionNode.TrueNodeId, nodeLookup, pending);
                    EnqueueTarget(conditionNode.FalseNodeId, nodeLookup, pending);
                    break;

                case EventNode eventNode:
                    EnqueueTarget(eventNode.NextNodeId, nodeLookup, pending);
                    break;

                case JumpNode jumpNode:
                    EnqueueTarget(jumpNode.TargetNodeId, nodeLookup, pending);
                    break;

                case EndNode:
                    // End 节点没有后继节点
                    break;
            }
        }

        private static void EnqueueTarget(string targetNodeId, Dictionary<string, NarrativeNode> nodeLookup, Queue<string> pending)
        {
            if (string.IsNullOrWhiteSpace(targetNodeId))
                return;

            if (!nodeLookup.ContainsKey(targetNodeId))
                return;

            pending.Enqueue(targetNodeId);
        }
        /// <summary>
        /// 添加一条错误。
        /// </summary>
        private static void AddError(List<Issue> issues, string nodeId, string message)
        {
            issues.Add(new Issue(Severity.Error, nodeId, message));
        }
    }
}