using UnityEngine;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 叙事节点的公共视觉表示。
    /// </summary>
    public class NarrativeNodeView : Node
    {
        /// <summary>
        /// 当前视觉节点对应的真实叙事数据。
        /// </summary>
        public NarrativeNode NodeData { get; }

        /// <summary>
        /// 创建叙事节点的基础视觉结构。
        /// </summary>
        /// 
        public NarrativeNodeView(NarrativeNode nodeData)
        {
            NodeData = nodeData;
            title = GetNodeTitle(nodeData);

            Label nodeIdLabel = new Label($"Node ID: {nodeData.NodeId}");
            Label summaryLabel = new Label(GetNodeSummary(nodeData));

            mainContainer.Add(nodeIdLabel);
            mainContainer.Add(summaryLabel);
            BuildPorts(nodeData);
            RefreshPorts();
            RefreshExpandedState();
        }
        private void BuildPorts(NarrativeNode nodeData)
        {
            switch (nodeData)
            {
                case StartNode:
                    Port startOutput = NarrativePortView.CreatePort(
                        this, Direction.Output,
                        "Next",
                        "NextNodeId");
                    outputContainer.Add(startOutput);
                    break;
                case DialogueNode:
                    Port dialogueInput = NarrativePortView.CreatePort(
                    this, Direction.Input,
                    "Input",
                    null);
                    Port dialogueOutput = NarrativePortView.CreatePort(
                    this, Direction.Output,
                    "Next",
                    "NextNodeId");
                    inputContainer.Add(dialogueInput);
                    outputContainer.Add(dialogueOutput);
                    break;
                case ChoiceNode choiceNode:
                    Port choiceInput = NarrativePortView.CreatePort(
                        this, Direction.Input,
                        "Input",
                        null);
                    inputContainer.Add(choiceInput);
                    if (choiceNode.Options != null)
                    {
                        for (int i = 0; i < choiceNode.Options.Count; i++)
                        {
                            ChoiceOptionData option = choiceNode.Options[i];
                            string portName = option != null && !string.IsNullOrWhiteSpace(option.DisplayText)
                                ? option.DisplayText
                                : $"Option {i + 1}";
                            Port optionOutput = NarrativePortView.CreatePort(
                                this, Direction.Output,
                                portName,
                                $"Options[{i}].NextNodeId");
                            outputContainer.Add(optionOutput);
                        }
                    }
                    break;
                case ConditionNode:
                    Port conditionInput = NarrativePortView.CreatePort(
                        this, Direction.Input,
                        "Input",
                        null);
                    Port trueOutput = NarrativePortView.CreatePort(
                        this, Direction.Output,
                        "True",
                        "TrueNodeId");
                    Port falseOutput = NarrativePortView.CreatePort(
                        this, Direction.Output,
                        "False",
                        "FalseNodeId");
                    inputContainer.Add(conditionInput);
                    outputContainer.Add(trueOutput);
                    outputContainer.Add(falseOutput);
                    break;
                case EventNode:
                    Port eventInput = NarrativePortView.CreatePort(
                        this, Direction.Input,
                        "Input",
                        null);
                    Port eventOutput = NarrativePortView.CreatePort(
                        this, Direction.Output,
                        "Next",
                        "NextNodeId");
                    inputContainer.Add(eventInput);
                    outputContainer.Add(eventOutput);
                    break;
                case JumpNode:
                    Port jumpInput = NarrativePortView.CreatePort(
                        this, Direction.Input,
                        "Input",
                        null);
                    Port jumpOutput = NarrativePortView.CreatePort(
                        this, Direction.Output,
                        "Next",
                        "TargetNodeId");
                    inputContainer.Add(jumpInput);
                    outputContainer.Add(jumpOutput);
                    break;
                case EndNode:
                    Port endInput = NarrativePortView.CreatePort(
                       this, Direction.Input,
                    "Input",
                    null);
                    inputContainer.Add(endInput);
                    break;
            }
        }

        /// <summary>
        /// 获取节点显示标题。
        /// </summary>
        private string GetNodeTitle(NarrativeNode nodeData)
        {
            return nodeData.GetType().Name.Replace("Node", string.Empty);
        }

        /// <summary>
        /// 根据节点真实数据生成摘要。
        /// </summary>
        private string GetNodeSummary(NarrativeNode nodeData)
        {
            switch (nodeData)
            {
                case StartNode startNode:
                    return $"Next: {startNode.NextNodeId}";

                case DialogueNode dialogueNode:
                    return $"Speaker: {dialogueNode.Speaker}\n"
                        + $"Text: {GetShortText(dialogueNode.Text)}";

                case ChoiceNode choiceNode:
                    int optionCount = choiceNode.Options == null ? 0 : choiceNode.Options.Count;
                    return $"Options: {optionCount}";

                case ConditionNode conditionNode:
                    string conditionName = conditionNode.Condition == null
                        ? "未配置"
                        : conditionNode.Condition.GetType().Name;
                    return $"Condition: {conditionName}\n"
                        + $"True: {conditionNode.TrueNodeId}\n"
                        + $"False: {conditionNode.FalseNodeId}";

                case EventNode eventNode:
                    int actionCount = eventNode.Actions == null ? 0 : eventNode.Actions.Count;
                    return $"Actions: {actionCount}";

                case JumpNode jumpNode:
                    return $"Target: {jumpNode.TargetNodeId}";

                case EndNode endNode:
                    return $"Ending: {endNode.EndingId}";

                default:
                    return "Unknown Node";
            }
        }

        /// <summary>
        /// 获取适合显示在节点卡片中的短文本。
        /// </summary>
        private string GetShortText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return "（空文本）";
            }

            const int maxLength = 40;

            if (text.Length <= maxLength)
            {
                return text;
            }

            return text.Substring(0, maxLength) + "...";
        }
    }
}